using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.PathFinder;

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

        /// <summary>Перелёт для счёта расхода: галочки его не меняют.</summary>
        public string Trip
        {
            get { return TripSpend.KeyOf(From, Via, To); }
        }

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
        private const string LedgerKey = "stages";
        private const string PlanKey = "plan";
        private const string TripKey = "trip";

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private readonly HashSet<string> _bodies = new HashSet<string>();

        /// <summary>Суммарно израсходовано Δv за полёт, м/с.</summary>
        public double Spent { get; set; }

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

        /// <summary>
        /// Учёт расхода по этапам маршрута, или <c>null</c>, пока маршрута не было. Живёт
        /// вместе с кораблём и идёт при закрытом окне.
        /// </summary>
        public StageLedger Ledger { get; set; }

        /// <summary>Расход на выбранный перелёт. Идёт при закрытом окне, как и этапы.</summary>
        public TripSpend Trip { get; private set; } = new TripSpend();

        public bool Contains(string bodyId)
        {
            return !string.IsNullOrEmpty(bodyId) && _bodies.Contains(bodyId);
        }

        /// <summary>Добавляет тело. Возвращает true, если отметка новая.</summary>
        public bool Remember(string bodyId)
        {
            return !string.IsNullOrEmpty(bodyId) && _bodies.Add(bodyId);
        }

        protected override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            _bodies.Clear();
            Spent = 0.0;
            Ledger = null;
            Plan = null;
            Trip = new TripSpend();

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

            Plan = MissionPlan.Parse(node.GetValue(PlanKey));
            Ledger = StageLedger.Decode(node.GetValue(LedgerKey));
            Trip = TripSpend.Decode(node.GetValue(TripKey));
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
            node.AddValue(TripKey, Trip.Encode());

            if (Ledger != null)
            {
                node.AddValue(LedgerKey, Ledger.Encode());
            }

            if (Plan != null)
            {
                node.AddValue(PlanKey, Plan.ToString());
            }
        }
    }
}
