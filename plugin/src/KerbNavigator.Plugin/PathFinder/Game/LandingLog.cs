using System.Collections.Generic;
using System.Globalization;

namespace KerbNavigator.PathFinder.Game
{
    /// <summary>
    /// Что игрок выбрал в окне: маршрут и режимы. Хранится вместе с кораблём,
    /// чтобы план пережил закрытие окна, переключение судов и перезапуск игры.
    /// </summary>
    public sealed class MissionPlan
    {
        public string From;
        public string To;

        /// <summary>Остановка. Пустая строка - без остановки.</summary>
        public string Via;

        public bool Ascent;
        public bool Landing;
        public bool Aerobraking;
        public bool ReturnTrip;
        public bool ViaLanding;

        /// <summary>
        /// Одной строкой в ConfigNode: полей девять, и заводить под них
        /// вложенный узел ради читаемости сохранения незачем.
        /// </summary>
        public override string ToString()
        {
            return string.Join("|", new[]
            {
                From ?? string.Empty,
                To ?? string.Empty,
                Via ?? string.Empty,
                Ascent ? "1" : "0",
                Landing ? "1" : "0",
                Aerobraking ? "1" : "0",
                ReturnTrip ? "1" : "0",
                ViaLanding ? "1" : "0",
            });
        }

        /// <summary><c>null</c>, если строка не разбирается.</summary>
        public static MissionPlan Parse(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            string[] parts = value.Split('|');
            if (parts.Length < 8 || string.IsNullOrEmpty(parts[0])
                || string.IsNullOrEmpty(parts[1]))
            {
                return null;
            }

            return new MissionPlan
            {
                From = parts[0],
                To = parts[1],
                Via = parts[2],
                Ascent = parts[3] == "1",
                Landing = parts[4] == "1",
                Aerobraking = parts[5] == "1",
                ReturnTrip = parts[6] == "1",
                ViaLanding = parts[7] == "1",
            };
        }
    }

    /// <summary>
    /// Судовой журнал: где корабль садился и сколько Δv потратил. Хранится
    /// вместе с ним в файле сохранения.
    /// <para>
    /// Отметки о посадках нужны ради единственного вопроса, на который
    /// состояние корабля ответа не даёт: низкая орбита Муны по дороге туда и
    /// она же по дороге обратно выглядят одинаково, а разница в маршруте -
    /// больше тысячи Δv. Отличает их только факт состоявшейся посадки.
    /// </para>
    /// <para>
    /// Расход считается интегрированием тяги и служит другому: показать рядом
    /// с планом, во что этап обошёлся на самом деле. Ради этого плагин и
    /// задумывался - сверить расчёт с игрой.
    /// </para>
    /// <para>
    /// Имя класса становится именем узла в сохранении, поэтому оно осталось
    /// прежним, хотя журнал давно шире посадок. Переименование стёрло бы уже
    /// записанное.
    /// </para>
    /// <para>
    /// KSP сама цепляет наследников <c>VesselModule</c> к каждому кораблю.
    /// Наблюдением модуль не занимается - это делает плагин для активного
    /// судна; здесь только хранение.
    /// </para>
    /// </summary>
    public class LandingLog : VesselModule
    {
        private const string BodyKey = "landedOn";
        private const string SpentKey = "spent";
        private const string SignatureKey = "routeSignature";
        private const string BaseKey = "boundaryBase";
        private const string BoundaryKey = "stepSpent";
        private const string PlanKey = "plan";

        /// <summary>Расход на шаге неизвестен: прогресс перескочил через него.</summary>
        public const double Unknown = -1.0;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private readonly HashSet<string> _bodies = new HashSet<string>();
        private readonly List<double> _boundaries = new List<double>();

        /// <summary>Суммарно израсходовано Δv за полёт, м/с.</summary>
        public double Spent { get; set; }

        /// <summary>
        /// Слепок маршрута, под который записаны границы шагов. Маршрут
        /// сменился - привязка по номерам шагов больше не значит ничего, и
        /// границы молча выбрасываются.
        /// </summary>
        public string RouteSignature { get; set; }

        /// <summary>
        /// План миссии этого корабля: откуда, куда, через что и с какими
        /// режимами. <c>null</c> - плана нет, корабль ещё ничего не летит.
        /// <para>
        /// Маршрут принадлежит КОРАБЛЮ, а не текущему положению. Раньше окно
        /// при каждом открытии подставляло в «Откуда» тело, у которого судно
        /// находится, - и на полпути к Минмусу через Муну план превращался в
        /// «лечу с Муны», теряя и остановку, и всю накопленную статистику
        /// расхода. Положение выражается прогрессом по плану, а не подменяет
        /// его начало.
        /// </para>
        /// </summary>
        public MissionPlan Plan { get; set; }

        public bool Contains(string bodyId)
        {
            return !string.IsNullOrEmpty(bodyId) && _bodies.Contains(bodyId);
        }

        /// <summary>Добавляет тело. Возвращает true, если отметка новая.</summary>
        public bool Remember(string bodyId)
        {
            return !string.IsNullOrEmpty(bodyId) && _bodies.Add(bodyId);
        }

        /// <summary>Сколько границ шагов уже записано.</summary>
        public int BoundaryCount
        {
            get { return _boundaries.Count; }
        }

        /// <summary>
        /// Суммарный расход на момент завершения шага, или <see cref="Unknown"/>.
        /// </summary>
        public double BoundaryAt(int index)
        {
            return index >= 0 && index < _boundaries.Count ? _boundaries[index] : Unknown;
        }

        public void AddBoundary(double cumulative)
        {
            _boundaries.Add(cumulative);
        }

        /// <summary>
        /// Расход на момент сброса границ. Первый этап нового маршрута
        /// отсчитывается отсюда, а не от нуля.
        /// <para>
        /// Без этого в журнал попадала чушь: игрок менял цель посреди полёта,
        /// границы сбрасывались, а расход - нет, и первый же записанный этап
        /// получал в «факт» весь налёт миссии. В собранных данных такая строка
        /// есть: отлётный манёвр с планом 160 и «фактом» 6696.
        /// </para>
        /// </summary>
        public double BoundaryBase { get; set; }

        public void ResetBoundaries(string signature)
        {
            _boundaries.Clear();
            RouteSignature = signature;
            BoundaryBase = Spent;
        }

        protected override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            _bodies.Clear();
            _boundaries.Clear();
            Spent = 0.0;
            RouteSignature = null;
            BoundaryBase = 0.0;
            Plan = null;

            if (node == null)
            {
                return;
            }

            foreach (string value in node.GetValues(BodyKey))
            {
                if (!string.IsNullOrEmpty(value))
                {
                    _bodies.Add(value);
                }
            }

            double spent;
            if (double.TryParse(node.GetValue(SpentKey), NumberStyles.Float, Inv, out spent))
            {
                Spent = spent;
            }

            RouteSignature = node.GetValue(SignatureKey);
            Plan = MissionPlan.Parse(node.GetValue(PlanKey));

            double boundaryBase;
            if (double.TryParse(node.GetValue(BaseKey), NumberStyles.Float, Inv,
                    out boundaryBase))
            {
                BoundaryBase = boundaryBase;
            }

            foreach (string value in node.GetValues(BoundaryKey))
            {
                double boundary;
                _boundaries.Add(
                    double.TryParse(value, NumberStyles.Float, Inv, out boundary)
                        ? boundary
                        : Unknown);
            }
        }

        protected override void OnSave(ConfigNode node)
        {
            base.OnSave(node);

            if (node == null)
            {
                return;
            }

            foreach (string body in _bodies)
            {
                node.AddValue(BodyKey, body);
            }

            // Инвариантная культура: у русской локали разделитель - запятая,
            // и число из сохранения потом не прочиталось бы.
            node.AddValue(SpentKey, Spent.ToString("R", Inv));

            if (!string.IsNullOrEmpty(RouteSignature))
            {
                node.AddValue(SignatureKey, RouteSignature);
                node.AddValue(BaseKey, BoundaryBase.ToString("R", Inv));
            }

            if (Plan != null)
            {
                node.AddValue(PlanKey, Plan.ToString());
            }

            foreach (double boundary in _boundaries)
            {
                node.AddValue(BoundaryKey, boundary.ToString("R", Inv));
            }
        }
    }
}
