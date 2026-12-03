using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Точка маршрута ровера: широта и долгота, °.</summary>
    public struct RoverPoint
    {
        public double Latitude;
        public double Longitude;

        public RoverPoint(double latitude, double longitude)
        {
            Latitude = latitude;
            Longitude = longitude;
        }
    }

    /// <summary>Что известно о ровере до поездки: из расположения колёс и центра масс.</summary>
    public struct RoverShape
    {
        /// <summary>Половина колеи, м.</summary>
        public double HalfTrack;

        /// <summary>Центр масс над низом колёс, м.</summary>
        public double ComHeight;

        /// <summary>База: от передних колёс до задних, м.</summary>
        public double WheelBase;

        /// <summary>Наибольшая скорость мотор-колёс, м/с; ноль - неизвестна.</summary>
        public double TopSpeed;

        /// <summary>Радиус самого маленького колеса, м; ноль - неизвестен. По нему - какой камень переедет (2026-11-11).</summary>
        public double WheelRadius;

        /// <summary>Устойчивость: опрокинет, когда боковое ускорение станет таким в долях тяжести.</summary>
        public double Stability
        {
            get { return HalfTrack / Math.Max(0.1, ComHeight); }
        }
    }

    /// <summary>
    /// Препятствие на поверхности (2026-11-11, просьба автора): объект, который можно сканировать, - камень,
    /// кратер, дерево (<c>ROC</c> игры), - если ровер его не переедет. Рельеф тела таких не знает
    /// (<c>CelestialBody.TerrainAltitude</c>), поэтому мост мерит их сам, по коллайдеру.
    /// </summary>
    public struct RoverObstacle
    {
        /// <summary>Середина, °.</summary>
        public double Latitude;
        public double Longitude;

        /// <summary>
        /// Радиус по горизонту той части, что выше <see cref="RoverDriver.Clearance"/>, м: от середины до дальней такой
        /// точки. Ноль - такой части нет, ровер его переедет.
        /// </summary>
        public double Radius;

        /// <summary>Высшая точка над рельефом, м.</summary>
        public double Height;
    }

    /// <summary>Что ровер видит на этом шаге физики.</summary>
    public struct RoverSensors
    {
        /// <summary>Где он, °.</summary>
        public double Latitude;
        public double Longitude;

        /// <summary>Куда смотрит нос, ° по часовой от севера.</summary>
        public double Heading;

        /// <summary>Как быстро поворачивает, °/с; по часовой - плюс.</summary>
        public double YawRate;

        /// <summary>Скорость вдоль носа, м/с; задним ходом - минус.</summary>
        public double Speed;

        /// <summary>Нос над горизонтом, °.</summary>
        public double Pitch;

        /// <summary>Крен, °: правый борт выше - плюс.</summary>
        public double Roll;

        /// <summary>Косинус между «верхом» ровера и вертикалью: 1 - стоит ровно, ниже нуля - на крыше.</summary>
        public double Upright;

        /// <summary>Доля колёс на земле, 0–1.</summary>
        public double Grounded;

        /// <summary>Тяжесть, м/с².</summary>
        public double Gravity;

        /// <summary>Радиус тела, м.</summary>
        public double Radius;

        /// <summary>Заряд, доля от полного, 0–1.</summary>
        public double Power;
    }

    /// <summary>Что делает ровер.</summary>
    public enum RoverState
    {
        Driving,
        Airborne,
        Backing,
        NoPower,
        Arrived,
        Stuck,
        Overturned,
        Lost,
        Blocked,
    }

    /// <summary>Что сейчас ограничивает скорость: показывается на подвкладке и в журнале.</summary>
    public enum RoverLimit
    {
        Setting,
        Wheels,
        Target,
        Corner,
        Turn,
        Crest,
        Downhill,
        Hazard,
        Tilt,
    }

    /// <summary>Управление на этот шаг.</summary>
    public struct RoverCommand
    {
        /// <summary>Руль, −1…1. Плюс - влево: так у игры (<c>FlightCtrlState.wheelSteer</c>, сверено по IL).</summary>
        public double Steer;

        /// <summary>Тяга колёс, −1…1; плюс - вперёд.</summary>
        public double Throttle;

        /// <summary>Тормоза включить.</summary>
        public bool Brake;

        /// <summary>Выравниваться: в прыжке или на опасном крене.</summary>
        public bool Level;
    }

    /// <summary>Сфера: расстояния и направления для ровера.</summary>
    public static class RoverMath
    {
        private const double Deg = Math.PI / 180.0;

        /// <summary>Расстояние по большому кругу, м.</summary>
        public static double Distance(double latitude1, double longitude1, double latitude2, double longitude2, double radius)
        {
            double f1 = latitude1 * Deg;
            double f2 = latitude2 * Deg;
            double sinF = Math.Sin(0.5 * (f2 - f1));
            double sinL = Math.Sin(0.5 * (longitude2 - longitude1) * Deg);
            double a = sinF * sinF + Math.Cos(f1) * Math.Cos(f2) * sinL * sinL;
            return 2.0 * radius * Math.Atan2(Math.Sqrt(a), Math.Sqrt(Math.Max(0.0, 1.0 - a)));
        }

        /// <summary>Направление на вторую точку, ° по часовой от севера, 0–360.</summary>
        public static double Bearing(double latitude1, double longitude1, double latitude2, double longitude2)
        {
            double f1 = latitude1 * Deg;
            double f2 = latitude2 * Deg;
            double l = (longitude2 - longitude1) * Deg;
            double y = Math.Sin(l) * Math.Cos(f2);
            double x = Math.Cos(f1) * Math.Sin(f2) - Math.Sin(f1) * Math.Cos(f2) * Math.Cos(l);
            double bearing = Math.Atan2(y, x) / Deg;
            return bearing < 0.0 ? bearing + 360.0 : bearing;
        }

        /// <summary>Куда придёшь, пройдя <paramref name="distance"/> метров по этому направлению.</summary>
        public static void Ahead(double latitude, double longitude, double bearing, double distance, double radius,
            out double latitude2, out double longitude2)
        {
            double angle = distance / radius;
            double f1 = latitude * Deg;
            double b = bearing * Deg;
            double sinF = Math.Sin(f1) * Math.Cos(angle) + Math.Cos(f1) * Math.Sin(angle) * Math.Cos(b);
            double f2 = Math.Asin(Math.Max(-1.0, Math.Min(1.0, sinF)));
            double l = Math.Atan2(Math.Sin(b) * Math.Sin(angle) * Math.Cos(f1), Math.Cos(angle) - Math.Sin(f1) * sinF);
            latitude2 = f2 / Deg;
            longitude2 = longitude + l / Deg;
        }

        /// <summary>
        /// Где луч входит в круг, м от начала (2026-11-11, препятствия ровера). Плоскость у ровера: x - на восток,
        /// y - на север, ровер в нуле. Круг дальше <paramref name="length"/> или мимо - бесконечность. Начало уже в
        /// круге - ноль, если луч идёт глубже, к середине, и бесконечность, если из него: выехать можно.
        /// </summary>
        /// <param name="x">Середина круга на восток, м.</param>
        /// <param name="y">Середина круга на север, м.</param>
        /// <param name="radius">Радиус круга, м.</param>
        /// <param name="bearing">Луч, ° по часовой от севера.</param>
        /// <param name="length">Длина луча, м.</param>
        public static double RayHit(double x, double y, double radius, double bearing, double length)
        {
            double ux = Math.Sin(bearing * Deg);
            double uy = Math.Cos(bearing * Deg);
            double along = x * ux + y * uy;
            double centre2 = x * x + y * y;
            double r2 = radius * radius;
            if (centre2 < r2)
            {
                return along > 0.0 ? 0.0 : double.PositiveInfinity;
            }
            if (along <= 0.0)
            {
                return double.PositiveInfinity;
            }
            double miss2 = centre2 - along * along;
            if (miss2 >= r2)
            {
                return double.PositiveInfinity;
            }
            double entry = along - Math.Sqrt(r2 - miss2);
            return entry <= length ? entry : double.PositiveInfinity;
        }

        /// <summary>Угол в −180…180°.</summary>
        public static double Wrap(double degrees)
        {
            double d = degrees % 360.0;
            if (d > 180.0)
            {
                return d - 360.0;
            }
            return d < -180.0 ? d + 360.0 : d;
        }
    }

    /// <summary>
    /// Список точек подвкладки «Ровер» по ходу поездки (2026-11-13, сообщение автора). Пройденные точки уходят из него.
    /// Прежде список не менялся: после «Остановить» на полпути ко второй точке «Ехать» отдавало водителю весь маршрут,
    /// и ровер разворачивался к первой точке, уже проеханной. Последняя точка не уходит и после «Приехал»: она цель
    /// поездки, водитель её не проезжает, а «Ехать» у самой цели кончается сразу.
    /// </summary>
    public static class RoverRoute
    {
        /// <summary>
        /// Убрать из начала списка точки, пройденные с прошлого раза; вернуть, сколько убрано. <paramref name="passed"/> -
        /// сколько точек поездки пройдено (<see cref="RoverDriver.Index"/>), <paramref name="dropped"/> - сколько уже убрано
        /// за эту поездку, при старте ноль. Точка из полей идёт в поездку последней, а последнюю водитель не проходит,
        /// поэтому убираются только точки списка.
        /// </summary>
        public static int DropPassed(IList<RoverPoint> list, int passed, ref int dropped)
        {
            int count = Math.Min(passed - dropped, list.Count);
            for (int i = 0; i < count; i++)
            {
                list.RemoveAt(0);
            }
            dropped = Math.Max(dropped, passed);
            return Math.Max(0, count);
        }
    }

    /// <summary>
    /// Маршруты ровера по телам (2026-12-03, сообщение автора со снимком). Широта и долгота - на теле, а страница держала один
    /// список и брала тело у активного аппарата: точка, поставленная на Дюне, после смены аппарата на другое тело рисовалась
    /// крестиком «1» на его поверхности (на карте звёздного неба - у значка Кербина), «422 км» считались по его радиусу, а
    /// «Ехать» повёз бы другой ровер к чужим координатам. Теперь список с полями широты и долготы принадлежит телу: смена тела
    /// убирает их на полку, а возврат на то же тело (другой ровер на Дюне, тот же снова) их возвращает.
    /// </summary>
    public sealed class RouteShelf
    {
        private sealed class Saved
        {
            public List<RoverPoint> Route;
            public string Latitude;
            public string Longitude;
        }

        private readonly Dictionary<string, Saved> _saved = new Dictionary<string, Saved>();
        private string _body;

        /// <summary>
        /// Аппарат теперь у тела <paramref name="body"/>. Это то же тело, что и прошлый раз, или первое - ничего не меняется,
        /// <c>false</c>. Иначе список и поля прежнего тела уходят на полку, а на их место встаёт то, что лежало у нового
        /// (или пусто), и <c>true</c>.
        /// </summary>
        public bool Switch(string body, List<RoverPoint> route, ref string latitude, ref string longitude)
        {
            if (body == null || body == _body)
            {
                return false;
            }
            string was = _body;
            _body = body;
            if (was == null)
            {
                return false;
            }
            _saved[was] = new Saved { Route = new List<RoverPoint>(route), Latitude = latitude, Longitude = longitude };
            route.Clear();
            latitude = string.Empty;
            longitude = string.Empty;
            Saved back;
            if (_saved.TryGetValue(body, out back))
            {
                route.AddRange(back.Route);
                latitude = back.Latitude;
                longitude = back.Longitude;
                _saved.Remove(body);
            }
            return true;
        }
    }

    /// <summary>
    /// Автопилот ровера (2026-11-03, просьба автора: ездить по планетам без ручного управления, а
    /// чужим автопилотом он недоволен). Ровер едет по точкам маршрута; всё, что здесь, - математика,
    /// мост к игре - <c>RoverPilot</c>.
    /// <list type="number">
    /// <item>Скорость - наименьшая из заданной, наибольшей у колёс и пределов: успеть остановиться у
    /// цели и сбросить скорость перед поворотом маршрута, не опрокинуться в повороте, не взлететь на
    /// гребне, не разогнаться под гору, крен. Пределы считаются от тяжести: на Минмусе те же 15 м/с
    /// значат прыжки и кувырки, поэтому никаких скоростей «вообще», только доли g.</item>
    /// <item>Руль - два контура: ошибка курса задаёт скорость поворота (не больше той, что даёт
    /// допустимое боковое ускорение), а руль держит эту скорость поворота по замеру. Поэтому
    /// коэффициенты не зависят от того, сколько градусов у колёс и какая у них кривая по скорости.</item>
    /// <item>Тяга - пропорция и интеграл по скорости; выше заданной - тормоза импульсами, и моторы против
    /// хода, если этого мало. На низкой тяжести резкая тяга подбрасывает нос: она растёт не быстрее
    /// <see cref="ThrottleRate"/>.</item>
    /// <item>Рельеф впереди (<see cref="Scan"/>): высоты по лучу от носа, дальше чем тормозной путь.
    /// Обход: веер лучей; если путь на цель упирается в склон - вверх круче <see cref="SlopeLimit"/>, вниз
    /// круче <see cref="DownLimit"/> или поперёк так, что опасен крен, - берётся ближайшее направление, где
    /// такого нет, в крайнем случае и назад. Смотреть только вдоль луча нельзя: ровер идёт наискось по
    /// склону в 40°, вдоль хода видит 20°, а в конце заваливается. Не вытянул подъём - этот подъём и
    /// станет пределом. Вода и стены - стоп перед ними.</item>
    /// <item>Сторожа: в воздухе тяга и руль ноль, выровняться; завяз - задним ходом и снова; перевернулся,
    /// нет заряда, нет продвижения - стоп с причиной. Руль наоборот (своя догадка о знаке или странная
    /// постройка) видно по замеру: рулим влево, а едем вправо - знак меняется.</item>
    /// </list>
    /// </summary>
    public sealed class RoverDriver
    {
        /// <summary>Ползком, м/с: медленнее цель не приблизить.</summary>
        public const double Crawl = 0.7;

        /// <summary>Приехал: ближе стольких метров к последней точке.</summary>
        public const double ArriveRadius = 4.0;

        /// <summary>Если проехал мимо, ближе стольких метров, - тоже приехал: иначе кружил бы вокруг.</summary>
        public const double PassRadius = 15.0;

        /// <summary>Подъём круче, °, - ехать в обход, если можно.</summary>
        public const double SlopeLimit = 20.0;

        /// <summary>Спуск круче, °, - тоже: скорость он ограничит сам, но и съехать надо суметь.</summary>
        public const double DownLimit = 30.0;

        /// <summary>Самый малый предел подъёма, °: ниже и слабый ровер уже не снижает.</summary>
        private const double MinClimb = 8.0;

        /// <summary>Предел подъёма - на столько ниже склона, на котором ровер не вытянул, °.</summary>
        private const double ClimbMargin = 4.0;

        /// <summary>Склон круче, °, - стена: по рельефу тела такое редко и не проехать.</summary>
        public const double WallSlope = 45.0;

        /// <summary>Перед водой и стеной остановиться за столько метров.</summary>
        public const double HazardMargin = 15.0;

        /// <summary>Тяга растёт не быстрее, доля в секунду: 0,3 + 0,1 на 1 м/с² тяжести.</summary>
        public const double ThrottleRate = 0.3;

        /// <summary>Боковое ускорение: не больше этой доли тяжести - запас по сцеплению.</summary>
        private const double Grip = 0.6;

        /// <summary>...и не больше этой доли той, что опрокинет.</summary>
        private const double RollShare = 0.5;

        /// <summary>Торможение в расчётах, доля тяжести: не на пределе сцепления.</summary>
        private const double BrakeShare = 0.3;

        /// <summary>...но не меньше, м/с²: иначе на Минмусе остановка на сотни метров.</summary>
        private const double MinBrake = 0.15;

        /// <summary>На гребне: столько от тяжести отдаём на кривизну, остальное прижимает к земле.</summary>
        private const double CrestShare = 0.6;

        /// <summary>Спуск положе, °, не ограничивает.</summary>
        private const double DownFree = 8.0;

        /// <summary>На спуске - успеть остановиться на стольких метрах.</summary>
        private const double SlopeRoom = 60.0;

        /// <summary>Сцепление на спуске при торможении, доля тяжести.</summary>
        private const double SlopeGrip = 0.5;

        /// <summary>Курс: скорость поворота на градус ошибки, 1/с.</summary>
        private const double YawGain = 0.8;

        /// <summary>Скорость поворота - не больше, °/с.</summary>
        private const double MaxYawRate = 30.0;

        /// <summary>Руль: на °/с ошибки скорости поворота и его накопление за секунду.</summary>
        private const double SteerP = 0.03;
        private const double SteerI = 0.02;
        private const double SteerIMax = 0.7;

        /// <summary>Рулить интегралом - с этой скорости: стоя руль не меняет курс.</summary>
        private const double SteerFrom = 1.0;

        /// <summary>Тяга: на м/с ошибки скорости и её накопление за секунду.</summary>
        private const double SpeedP = 0.5;
        private const double SpeedI = 0.15;

        /// <summary>Моторы против хода - не сильнее: они для того, чего не хватает тормозам.</summary>
        private const double MaxReverse = 0.5;

        /// <summary>Тормоза - импульсами с таким периодом, с: сплошные на малой тяжести опрокидывают.</summary>
        private const double BrakePeriod = 0.5;

        /// <summary>Тормоза - не больше этой доли периода.</summary>
        private const double BrakeDuty = 0.8;

        /// <summary>Смотреть вперёд на столько секунд хода...</summary>
        private const double LookTime = 6.0;

        /// <summary>...но не ближе и не дальше, м.</summary>
        private const double MinLook = 30.0;
        private const double MaxLook = 600.0;

        private const int RaySamples = 8;
        private const int FanSamples = 5;

        /// <summary>Лучи веера для обхода, через столько градусов, вкруговую: ближние к цели проверяются первыми.</summary>
        private const double FanStep = 15.0;
        private const int FanRays = 24;

        /// <summary>Все лучи плохи: другой брать, только если он лучше на столько - иначе ровер мечется между ними.</summary>
        private const double FanBetter = 0.2;

        /// <summary>Менять обход - не чаще, с: иначе ровер рыскает между двумя лучами.</summary>
        private const double OffsetHold = 3.0;

        /// <summary>Ближе к точке обход не нужен, м: она сама может быть на склоне.</summary>
        private const double NearPoint = 40.0;

        /// <summary>В воздухе - считается, когда колёса над землёй столько секунд.</summary>
        private const double AirTime = 0.2;

        /// <summary>Завяз: тяга есть, скорости нет столько секунд.</summary>
        private const double StuckTime = 6.0;

        /// <summary>Задний ход при завязании, с.</summary>
        private const double BackTime = 3.0;

        /// <summary>Завязаний подряд - потом стоп.</summary>
        private const int MaxStuck = 3;

        /// <summary>Близко к последней точке столько секунд и не приближается - приехал.</summary>
        private const double NearTime = 20.0;

        /// <summary>Лежит на боку или на крыше столько секунд - перевернулся.</summary>
        private const double OverturnTime = 3.0;

        /// <summary>Заряд ниже - стоять, выше - снова ехать: столько, чтобы панели успели зарядить.</summary>
        private const double PowerLow = 0.02;
        private const double PowerGood = 0.15;

        /// <summary>Нет продвижения к концу маршрута столько секунд - стоп: ищет и не находит дорогу.</summary>
        private const double ProgressTime = 300.0;

        /// <summary>Продвижением считается столько метров.</summary>
        private const double ProgressStep = 20.0;

        /// <summary>Руль наоборот: столько секунд подряд поворот не в ту сторону.</summary>
        private const double WrongTime = 2.0;

        /// <summary>
        /// Какую ступень колесо берёт, в долях его радиуса (2026-11-11, препятствия): въехать на ступень высотой h колесу
        /// радиуса r можно, пока сцепление μ не меньше тангенса угла упора, cos α = (r − h)/r, то есть
        /// h = r·(1 − 1/√(1 + μ²)); при μ = 1 это 0,29·r. Что выше - препятствие, его объезжать.
        /// </summary>
        public const double StepShare = 0.3;

        /// <summary>Зазор от борта до препятствия при объезде, м, сверх половины колеи.</summary>
        public const double ObstacleMargin = 1.5;

        /// <summary>
        /// Насколько плох луч в препятствие: хуже любого склона (там на пределе 1), лучше воды - и ближе хуже, чтобы
        /// при всех плохих взять тот, где препятствие дальше.
        /// </summary>
        private const double ObstacleWorst = 10.0;

        private const double Deg = Math.PI / 180.0;

        /// <summary>Препятствие рядом, в плоскости у ровера на этот <see cref="Scan"/>: x на восток, y на север, м.</summary>
        private struct Near
        {
            public double X;
            public double Y;

            /// <summary>Круг, куда середине ровера нельзя: препятствие, половина колеи и зазор, м.</summary>
            public double Keep;
        }

        private readonly List<RoverObstacle> _obstacles = new List<RoverObstacle>();
        private readonly List<Near> _near = new List<Near>();

        private readonly List<RoverPoint> _route;
        private readonly double _setSpeed;
        private readonly RoverShape _shape;
        private readonly bool _avoid;

        private int _index;
        private double _steerI;
        private double _speedI;
        private double _throttle;
        private double _steerSign = 1.0;
        private int _flips;
        private double _time;
        private double _airFor;
        private double _stuckFor;
        private int _stuckCount;
        private double _backUntil;
        private double _overFor;
        private double _wrongFor;
        private double _brakePhase;
        private double _nearFor;
        private double _climbLimit = SlopeLimit;
        private double _closest = double.PositiveInfinity;
        private double _bestEnd = double.PositiveInfinity;
        private double _bestAt;
        private bool _waitingPower;

        private double _terrainSpeed = double.PositiveInfinity;
        private RoverLimit _terrainReason = RoverLimit.Setting;
        private double _hazard = double.PositiveInfinity;
        private double _offset;
        private double _offsetAt = double.NegativeInfinity;
        private bool _offsetClear = true;

        /// <param name="route">Точки по порядку, хотя бы одна.</param>
        /// <param name="speed">Заданная скорость, м/с.</param>
        /// <param name="avoid">Обходить крутые склоны.</param>
        public RoverDriver(IList<RoverPoint> route, double speed, RoverShape shape, bool avoid)
        {
            _route = new List<RoverPoint>(route);
            _setSpeed = speed;
            _shape = shape;
            _avoid = avoid;
        }

        public RoverState State { get; private set; }

        /// <summary>Что ограничивает скорость.</summary>
        public RoverLimit Limit { get; private set; }

        /// <summary>К какой точке едет, с нуля; оно же - сколько точек пройдено.</summary>
        public int Index
        {
            get { return _index; }
        }

        public int Count
        {
            get { return _route.Count; }
        }

        /// <summary>До точки и до конца маршрута, м.</summary>
        public double ToPoint { get; private set; }
        public double ToEnd { get; private set; }

        /// <summary>Какую скорость держит, м/с.</summary>
        public double TargetSpeed { get; private set; }

        /// <summary>Отклонение от направления на точку, °: обход склона.</summary>
        public double Offset
        {
            get { return _offset; }
        }

        /// <summary>Руль оказался наоборот - сколько раз менялся знак.</summary>
        public int Flips
        {
            get { return _flips; }
        }

        /// <summary>Что колёса переедут, м: ступень <see cref="StepShare"/> радиуса колеса; радиус неизвестен - 5 см.</summary>
        public double Clearance
        {
            get { return Math.Max(0.05, StepShare * _shape.WheelRadius); }
        }

        /// <summary>Сколько препятствий рядом мешает - на прошлом <see cref="Scan"/>, без того, к которому едем.</summary>
        public int NearObstacles
        {
            get { return _near.Count; }
        }

        /// <summary>
        /// Препятствия у ровера (2026-11-11): мост мерит их реже, чем смотрит рельеф, и отдаёт сюда целиком. Объезжаются
        /// при любой галочке обхода: та - о склонах, а в камень въезжать не нужно никогда. Точка маршрута внутри
        /// препятствия (едут к камню сканировать) - его не объезжать, а приехать к его краю.
        /// </summary>
        public void SetObstacles(IList<RoverObstacle> obstacles)
        {
            _obstacles.Clear();
            if (obstacles == null)
            {
                return;
            }
            foreach (RoverObstacle obstacle in obstacles)
            {
                if (obstacle.Radius > 0.0 && obstacle.Height > Clearance)
                {
                    _obstacles.Add(obstacle);
                }
            }
        }

        /// <summary>Круг, куда середине ровера нельзя, м: препятствие, половина колеи и зазор.</summary>
        private double KeepOut(RoverObstacle obstacle)
        {
            return obstacle.Radius + _shape.HalfTrack + ObstacleMargin;
        }

        /// <summary>Препятствие, внутри которого точка маршрута, - к нему и едут; -1 - такого нет.</summary>
        private int GoalOf(RoverPoint point, double radius)
        {
            for (int i = 0; i < _obstacles.Count; i++)
            {
                RoverObstacle o = _obstacles[i];
                if (RoverMath.Distance(point.Latitude, point.Longitude, o.Latitude, o.Longitude, radius) < KeepOut(o))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>До точки, м; точка внутри препятствия - до края его круга: ближе не подъехать.</summary>
        private double PointDistance(RoverSensors s, RoverPoint point)
        {
            double distance = RoverMath.Distance(s.Latitude, s.Longitude, point.Latitude, point.Longitude, s.Radius);
            int goal = GoalOf(point, s.Radius);
            if (goal < 0)
            {
                return distance;
            }
            RoverObstacle o = _obstacles[goal];
            double centre = RoverMath.Distance(s.Latitude, s.Longitude, o.Latitude, o.Longitude, s.Radius);
            return Math.Max(0.0, Math.Min(distance, centre - KeepOut(o)));
        }

        /// <summary>Препятствия рядом - в плоскость у ровера, без того, к которому едут, и не дальше <paramref name="range"/>.</summary>
        private void FindNear(RoverSensors s, int goal, double range)
        {
            _near.Clear();
            for (int i = 0; i < _obstacles.Count; i++)
            {
                if (i == goal)
                {
                    continue;
                }
                RoverObstacle o = _obstacles[i];
                double keep = KeepOut(o);
                double d = RoverMath.Distance(s.Latitude, s.Longitude, o.Latitude, o.Longitude, s.Radius);
                if (d - keep > range)
                {
                    continue;
                }
                double b = RoverMath.Bearing(s.Latitude, s.Longitude, o.Latitude, o.Longitude) * Deg;
                _near.Add(new Near { X = d * Math.Sin(b), Y = d * Math.Cos(b), Keep = keep });
            }
        }

        /// <summary>Где луч упирается в ближнее препятствие, м; не упирается - бесконечность.</summary>
        private double ObstacleEntry(double bearing, double length)
        {
            double entry = double.PositiveInfinity;
            foreach (Near n in _near)
            {
                entry = Math.Min(entry, RoverMath.RayHit(n.X, n.Y, n.Keep, bearing, length));
            }
            return entry;
        }

        /// <summary>Поездка кончилась: дальше только тормоза.</summary>
        public bool Finished
        {
            get
            {
                return State == RoverState.Arrived || State == RoverState.Stuck || State == RoverState.Overturned
                       || State == RoverState.Lost || State == RoverState.Blocked;
            }
        }

        /// <summary>Боковое ускорение, которое можно, м/с²: меньшее из сцепления и опрокидывания, на боковом склоне меньше.</summary>
        public double LateralLimit(double gravity, double roll)
        {
            double angle = Math.Abs(roll) * Deg;
            double share = Math.Min(Grip, RollShare * _shape.Stability) * Math.Cos(angle) - Math.Sin(angle);
            return gravity * Math.Max(0.05, share);
        }

        /// <summary>Торможение в расчётах, м/с².</summary>
        public static double BrakeAccel(double gravity)
        {
            return Math.Max(MinBrake, BrakeShare * gravity);
        }

        /// <summary>
        /// Посмотреть на рельеф впереди: сначала, куда ехать (обход), потом, с какой скоростью. Высота
        /// - по широте и долготе, м; вода - <c>NaN</c>. Зовётся реже шага физики: высоты тела недешевы.
        /// </summary>
        public void Scan(RoverSensors sensors, Func<double, double, double> height)
        {
            if (Finished)
            {
                return;
            }
            RoverPoint point = _route[_index];
            double distance = RoverMath.Distance(sensors.Latitude, sensors.Longitude, point.Latitude, point.Longitude, sensors.Radius);
            double bearing = RoverMath.Bearing(sensors.Latitude, sensors.Longitude, point.Latitude, point.Longitude);
            double speed = Math.Abs(sensors.Speed);
            double brake = BrakeAccel(sensors.Gravity);
            double reach = Math.Min(MaxLook, Math.Max(MinLook, Math.Max(speed * LookTime, speed * speed / (2.0 * brake) + 2.0 * HazardMargin)));
            double here = height(sensors.Latitude, sensors.Longitude);
            if (double.IsNaN(here))
            {
                // Стоит у самой воды, на отметке ниже нуля.
                here = 0.0;
            }

            // Препятствия - и у самой точки: прежде ближе NearPoint обхода не было вовсе, а камень в 20 м перед точкой
            // ровер бы протаранил. Склоны там по-прежнему не смотрим.
            FindNear(sensors, GoalOf(point, sensors.Radius), Math.Max(reach, 2.0 * MinLook));
            bool terrain = _avoid && distance > NearPoint;
            if (terrain || _near.Count > 0)
            {
                ChooseOffset(sensors, height, here, bearing, reach, terrain, distance);
            }
            else
            {
                _offset = 0.0;
                _offsetClear = true;
            }

            ScanRay(sensors, height, here, bearing + _offset, Math.Min(reach, distance + 2.0 * HazardMargin), brake, distance);
        }

        /// <param name="terrain">Смотреть и склоны; нет - только препятствия.</param>
        /// <param name="toPoint">До точки, м: препятствия за ней не мешают.</param>
        private void ChooseOffset(RoverSensors sensors, Func<double, double, double> height, double here, double bearing, double reach,
            bool terrain, double toPoint)
        {
            double look = Math.Max(reach, 2.0 * MinLook);
            double length = Math.Min(look, toPoint);
            double step = look / FanSamples;
            double sideLimit = Math.Min(SlopeLimit, Math.Atan(RollShare * _shape.Stability) / Deg);
            var heights = new double[FanRays, FanSamples];
            var known = new bool[FanRays];

            // Лучи - по близости к цели; равные - сначала в ту сторону, куда уже объезжаем. Высоты
            // считаются, только когда луч понадобился: на ровном месте хватает трёх лучей из 24.
            int side0 = _offset < 0.0 ? -1 : 1;
            double best = double.NaN;
            double least = 0.0;
            double leastWorst = double.PositiveInfinity;
            for (int size = 0; size <= FanRays / 2 && double.IsNaN(best); size++)
            {
                for (int turn = 0; turn < (size == 0 || size == FanRays / 2 ? 1 : 2); turn++)
                {
                    int signed = size * (turn == 0 ? side0 : -side0);
                    double worst = RayWorst(sensors, height, heights, known, signed, here, bearing, step, sideLimit, terrain, length);
                    double offset = signed * FanStep;
                    if (worst < leastWorst)
                    {
                        leastWorst = worst;
                        least = offset;
                    }
                    if (worst <= 1.0)
                    {
                        best = offset;
                        break;
                    }
                }
            }

            _offsetClear = !double.IsNaN(best);
            double wanted = _offsetClear ? best : least;
            if (wanted == _offset)
            {
                return;
            }
            // Нынешний обход ещё годится - держать его какое-то время; не годится - менять сразу. Все плохи
            // - менять, только если другой заметно лучше.
            double current = RayWorst(sensors, height, heights, known, (int)Math.Round(_offset / FanStep), here, bearing, step, sideLimit,
                terrain, length);
            if ((current <= 1.0 && _time - _offsetAt < OffsetHold) || (!_offsetClear && current <= leastWorst + FanBetter))
            {
                return;
            }
            _offset = wanted;
            _offsetAt = _time;
        }

        /// <summary>
        /// Насколько плох луч: 1 - на пределе. Вдоль хода: вверх - против <see cref="_climbLimit"/>, вниз -
        /// против <see cref="DownLimit"/>. Поперёк - против склона, где опасен крен; поперечный уклон - по
        /// высотам соседних лучей. Вода - бесконечно плохо. Препятствие на луче (2026-11-11) - хуже любого склона,
        /// <see cref="ObstacleWorst"/>, и высоты такому лучу не нужны.
        /// </summary>
        /// <param name="terrain">Смотреть склоны; нет - только препятствия.</param>
        /// <param name="length">Докуда луч смотрит препятствия, м.</param>
        private double RayWorst(RoverSensors sensors, Func<double, double, double> height, double[,] heights, bool[] known, int signed,
            double here, double bearing, double step, double sideLimit, bool terrain, double length)
        {
            double entry = ObstacleEntry(bearing + signed * FanStep, length);
            if (!double.IsInfinity(entry))
            {
                return ObstacleWorst + ObstacleWorst / (1.0 + entry);
            }
            if (!terrain)
            {
                return 0.0;
            }

            int k = Index24(signed);
            int lower = Index24(signed - 1);
            int upper = Index24(signed + 1);
            FillRay(sensors, height, heights, known, k, signed, bearing, step);
            FillRay(sensors, height, heights, known, lower, signed - 1, bearing, step);
            FillRay(sensors, height, heights, known, upper, signed + 1, bearing, step);

            double worst = 0.0;
            double previous = here;
            for (int i = 0; i < FanSamples; i++)
            {
                double h = heights[k, i];
                if (double.IsNaN(h))
                {
                    return double.PositiveInfinity;
                }
                double along = Math.Atan2(h - previous, step) / Deg;
                worst = Math.Max(worst, along >= 0.0 ? along / _climbLimit : -along / DownLimit);

                double a = heights[lower, i];
                double b = heights[upper, i];
                if (!double.IsNaN(a) && !double.IsNaN(b))
                {
                    double width = 2.0 * FanStep * Deg * (i + 1) * step;
                    worst = Math.Max(worst, Math.Atan2(Math.Abs(b - a), width) / Deg / sideLimit);
                }
                previous = h;
            }
            return worst;
        }

        private static int Index24(int signed)
        {
            return ((signed % FanRays) + FanRays) % FanRays;
        }

        private static void FillRay(RoverSensors sensors, Func<double, double, double> height, double[,] heights, bool[] known, int k, int signed,
            double bearing, double step)
        {
            if (known[k])
            {
                return;
            }
            known[k] = true;
            for (int i = 0; i < FanSamples; i++)
            {
                double lat, lon;
                RoverMath.Ahead(sensors.Latitude, sensors.Longitude, bearing + signed * FanStep, (i + 1) * step, sensors.Radius, out lat, out lon);
                heights[k, i] = height(lat, lon);
            }
        }

        private void ScanRay(RoverSensors sensors, Func<double, double, double> height, double here, double bearing, double reach, double brake,
            double toPoint)
        {
            double step = Math.Max(3.0, reach / RaySamples);
            int samples = (int)Math.Ceiling(reach / step);
            double limit = double.PositiveInfinity;
            RoverLimit reason = RoverLimit.Setting;
            double hazard = double.PositiveInfinity;
            double previous = here;
            double previousSlope = Math.Tan(sensors.Pitch * Deg);
            double g = sensors.Gravity;
            for (int i = 1; i <= samples; i++)
            {
                double along = i * step;
                double lat, lon;
                RoverMath.Ahead(sensors.Latitude, sensors.Longitude, bearing, along, sensors.Radius, out lat, out lon);
                double h = height(lat, lon);
                if (double.IsNaN(h))
                {
                    hazard = Math.Min(hazard, along - step);
                    break;
                }
                double slope = (h - previous) / step;
                double theta = Math.Atan(slope);
                double thetaDeg = theta / Deg;
                double middle = along - 0.5 * step;
                if (Math.Abs(thetaDeg) >= WallSlope)
                {
                    hazard = Math.Min(hazard, along - step);
                    break;
                }

                if (thetaDeg < -DownFree)
                {
                    // Под гору: успеть остановиться. Тормозит то, что осталось от сцепления за вычетом скатывания.
                    double a = g * Math.Max(0.1, SlopeGrip * Math.Cos(theta) - Math.Sin(-theta));
                    double v = Math.Sqrt(2.0 * a * SlopeRoom + 2.0 * brake * middle);
                    if (v < limit)
                    {
                        limit = v;
                        reason = RoverLimit.Downhill;
                    }
                }

                // Гребень: на выпуклости ровно столько, чтобы тяжесть прижимала к земле.
                double bend = (slope - previousSlope) / step;
                if (bend < 0.0)
                {
                    double v = Math.Sqrt(g * Math.Cos(theta) * CrestShare / -bend + 2.0 * brake * middle);
                    if (v < limit)
                    {
                        limit = v;
                        reason = RoverLimit.Crest;
                    }
                }
                previous = h;
                previousSlope = slope;
            }

            // Препятствие по курсу (2026-11-11) - как стена: успеть встать перед ним. Только до точки: камень сразу за
            // ней не мешает, а без обхода склонов ровер встал бы «Объехать нечем» в 15 м от него.
            hazard = Math.Min(hazard, ObstacleEntry(bearing, Math.Min(reach, toPoint)));
            _terrainSpeed = limit;
            _terrainReason = reason;
            _hazard = hazard;
        }

        /// <summary>Один шаг физики.</summary>
        public RoverCommand Step(RoverSensors s, double dt)
        {
            var command = new RoverCommand();
            if (Finished)
            {
                command.Brake = true;
                return command;
            }
            _time += dt;

            RoverPoint point = _route[_index];
            double distance = PointDistance(s, point);
            double aLat = LateralLimit(s.Gravity, s.Roll);
            double brake = BrakeAccel(s.Gravity);
            double speed = Math.Abs(s.Speed);

            // Следующая точка - раньше самой точки, чтобы успеть повернуть.
            while (_index < _route.Count - 1 && distance <= CornerRadius(s, aLat, speed))
            {
                _index++;
                point = _route[_index];
                distance = PointDistance(s, point);
                _closest = double.PositiveInfinity;
                _offset = 0.0;
                _offsetClear = true;
            }
            bool last = _index == _route.Count - 1;
            ToPoint = distance;
            ToEnd = distance + Remaining(s.Radius);
            if (ToEnd < _bestEnd - ProgressStep)
            {
                _bestEnd = ToEnd;
                _bestAt = _time;
            }

            if (last)
            {
                _closest = Math.Min(_closest, distance);
                _nearFor = distance <= PassRadius ? _nearFor + dt : 0.0;
                if (distance <= ArriveRadius || (_closest <= PassRadius && distance > _closest + 3.0) || _nearFor >= NearTime)
                {
                    State = RoverState.Arrived;
                    command.Brake = true;
                    return command;
                }
            }

            // Перевернулся: стоит и не на колёсах.
            if (s.Upright < 0.3 && speed < 2.0)
            {
                _overFor += dt;
                if (_overFor >= OverturnTime)
                {
                    State = RoverState.Overturned;
                    command.Brake = true;
                    return command;
                }
            }
            else
            {
                _overFor = 0.0;
            }

            // Заряд: стоять, пока панели не зарядят; время продвижения не считается.
            if (_waitingPower ? s.Power < PowerGood : s.Power < PowerLow)
            {
                _waitingPower = true;
                _bestAt = _time;
                State = RoverState.NoPower;
                _speedI = 0.0;
                _throttle = 0.0;
                command.Brake = true;
                return command;
            }
            _waitingPower = false;

            // В воздухе: тяга и руль ни к чему, колёса раскрутятся и ударят о землю.
            _airFor = s.Grounded <= 0.0 ? _airFor + dt : 0.0;
            if (_airFor >= AirTime)
            {
                State = RoverState.Airborne;
                _throttle = 0.0;
                _speedI = Math.Min(_speedI, 0.0);
                _stuckFor = 0.0;
                command.Level = true;
                return command;
            }

            if (_time < _backUntil)
            {
                State = RoverState.Backing;
                _throttle = Math.Max(-0.6, _throttle - 2.0 * dt);
                command.Throttle = _throttle;
                return command;
            }

            State = RoverState.Driving;
            if (_time - _bestAt > ProgressTime)
            {
                State = RoverState.Lost;
                command.Brake = true;
                return command;
            }

            // Вода или стена прямо перед носом, и обойти нечем.
            if (_hazard <= HazardMargin && (!_avoid || !_offsetClear))
            {
                State = RoverState.Blocked;
                command.Brake = true;
                return command;
            }

            double bearing = RoverMath.Bearing(s.Latitude, s.Longitude, point.Latitude, point.Longitude);
            double error = RoverMath.Wrap(bearing + _offset - s.Heading);
            double want = WantedSpeed(s, last, distance, error, aLat, brake);
            TargetSpeed = want;

            command.Steer = Steering(s, error, aLat, speed, dt);
            Throttle(s, want, speed, dt, ref command);

            double dangerRoll = 0.6 * Math.Atan(_shape.Stability) / Deg;
            command.Level = Math.Abs(s.Roll) > dangerRoll;

            // Завяз: тяга почти полная, а стоим.
            if (want > 1.0 && _throttle > 0.7 && speed < 0.3)
            {
                _stuckFor += dt;
                if (_stuckFor >= StuckTime)
                {
                    _stuckFor = 0.0;
                    _stuckCount++;
                    if (_stuckCount > MaxStuck)
                    {
                        State = RoverState.Stuck;
                        command.Brake = true;
                        command.Throttle = 0.0;
                        return command;
                    }
                    _backUntil = _time + BackTime;
                    _speedI = 0.0;
                    // Не вытянул подъём: дальше обходить такие.
                    if (s.Pitch > MinClimb + ClimbMargin)
                    {
                        _climbLimit = Math.Max(MinClimb, Math.Min(_climbLimit, s.Pitch - ClimbMargin));
                    }
                }
            }
            else if (speed > 1.0)
            {
                _stuckFor = 0.0;
            }
            return command;
        }

        /// <summary>Скорость, которую можно сейчас, и что её ограничивает.</summary>
        private double WantedSpeed(RoverSensors s, bool last, double distance, double error, double aLat, double brake)
        {
            double limit = _setSpeed;
            RoverLimit reason = RoverLimit.Setting;

            if (_shape.TopSpeed > 0.0 && 0.95 * _shape.TopSpeed < limit)
            {
                limit = 0.95 * _shape.TopSpeed;
                reason = RoverLimit.Wheels;
            }

            // Успеть остановиться у цели или сбросить скорость до поворота маршрута.
            double stopAt = last
                ? Math.Sqrt(2.0 * brake * Math.Max(0.0, distance - ArriveRadius)) + Crawl
                : Math.Sqrt(CornerSpeedSquared(s, aLat) + 2.0 * brake * Math.Max(0.0, distance - PassRadius));
            if (stopAt < limit)
            {
                limit = stopAt;
                reason = last ? RoverLimit.Target : RoverLimit.Corner;
            }

            // Попасть в точку: окружность через неё имеет радиус d/(2·sin e), и по ней ровер должен успевать
            // и по боковому ускорению, и по скорости поворота, которую даёт ошибка курса.
            double angle = Math.Abs(error) * Deg;
            double sine = angle >= 0.5 * Math.PI ? 1.0 : Math.Max(0.05, Math.Sin(angle));
            double circle = distance / (2.0 * sine);
            double yaw = Math.Min(MaxYawRate * Deg, YawGain * Math.Max(angle, 0.05));
            double turn = Math.Min(Math.Sqrt(aLat * circle), yaw * circle);
            if (turn < limit)
            {
                limit = turn;
                reason = RoverLimit.Turn;
            }

            if (_terrainSpeed < limit)
            {
                limit = _terrainSpeed;
                reason = _terrainReason;
            }
            if (!_offsetClear && limit > 3.0)
            {
                limit = 3.0;
                reason = RoverLimit.Hazard;
            }
            if (!double.IsInfinity(_hazard))
            {
                double hazard = Math.Sqrt(2.0 * brake * Math.Max(0.0, _hazard - HazardMargin)) + 0.5 * Crawl;
                if (hazard < limit)
                {
                    limit = hazard;
                    reason = RoverLimit.Hazard;
                }
            }

            double dangerRoll = 0.6 * Math.Atan(_shape.Stability) / Deg;
            if (Math.Abs(s.Roll) > dangerRoll && limit > 0.5 * Math.Abs(s.Speed))
            {
                limit = 0.5 * Math.Abs(s.Speed);
                reason = RoverLimit.Tilt;
            }

            if (limit < Crawl)
            {
                limit = Crawl;
            }
            Limit = reason;
            return limit;
        }

        /// <summary>Поворачивать на следующую точку заранее - на расстоянии входа в поворот, м.</summary>
        private double CornerRadius(RoverSensors s, double aLat, double speed)
        {
            double radius = speed * speed / aLat;
            return Math.Max(PassRadius, Math.Min(200.0, radius * Math.Tan(0.5 * CornerAngle(s) * Deg)));
        }

        /// <summary>На сколько поворачивает маршрут в этой точке, ° (0 у последней).</summary>
        private double CornerAngle(RoverSensors s)
        {
            if (_index >= _route.Count - 1)
            {
                return 0.0;
            }
            RoverPoint a = _route[_index];
            RoverPoint b = _route[_index + 1];
            double arrive = RoverMath.Bearing(s.Latitude, s.Longitude, a.Latitude, a.Longitude);
            double leave = RoverMath.Bearing(a.Latitude, a.Longitude, b.Latitude, b.Longitude);
            return Math.Min(120.0, Math.Abs(RoverMath.Wrap(leave - arrive)));
        }

        /// <summary>Скорость в самой точке поворота, в квадрате: чем круче поворот, тем меньше.</summary>
        private double CornerSpeedSquared(RoverSensors s, double aLat)
        {
            double angle = CornerAngle(s);
            if (angle < 5.0)
            {
                return double.PositiveInfinity;
            }
            // Вписаться с радиусом не больше того, на котором принимается точка.
            return aLat * PassRadius / Math.Tan(0.5 * angle * Deg);
        }

        private double Remaining(double radius)
        {
            double sum = 0.0;
            for (int i = _index; i < _route.Count - 1; i++)
            {
                sum += RoverMath.Distance(_route[i].Latitude, _route[i].Longitude, _route[i + 1].Latitude, _route[i + 1].Longitude, radius);
            }
            return sum;
        }

        /// <summary>
        /// Руль: ошибка курса задаёт скорость поворота, руль её держит. Предел скорости поворота -
        /// допустимое боковое ускорение на этой скорости. Если долго рулим в одну сторону, а едем в
        /// другую, знак неверен, и он меняется: у странно собранного ровера лучше так, чем спираль.
        /// </summary>
        private double Steering(RoverSensors s, double error, double aLat, double speed, double dt)
        {
            double maxRate = Math.Min(MaxYawRate, aLat / Math.Max(speed, 0.5) / Deg);
            double wanted = Math.Max(-maxRate, Math.Min(maxRate, YawGain * error));
            double rateError = wanted - s.YawRate;
            double right = SteerP * rateError + _steerI;
            bool saturated = Math.Abs(right) >= 1.0 && Math.Sign(rateError) == Math.Sign(right);
            if (speed >= SteerFrom && !saturated)
            {
                _steerI = Math.Max(-SteerIMax, Math.Min(SteerIMax, _steerI + SteerI * rateError * dt));
                right = SteerP * rateError + _steerI;
            }
            right = Math.Max(-1.0, Math.Min(1.0, right));

            bool opposite = Math.Abs(right) >= 0.3 && Math.Abs(s.YawRate) >= 3.0 && speed >= 2.0 && s.Grounded >= 0.5
                            && Math.Sign(s.YawRate) != Math.Sign(right);
            _wrongFor = opposite ? _wrongFor + dt : 0.0;
            if (_wrongFor >= WrongTime && _flips < 3)
            {
                _steerSign = -_steerSign;
                _flips++;
                _wrongFor = 0.0;
                _steerI = 0.0;
                right = 0.0;
            }

            // Плюс у игры - влево; задним ходом руль действует наоборот.
            double direction = s.Speed < -0.5 ? -1.0 : 1.0;
            return -right * _steerSign * direction;
        }

        /// <summary>Тяга и тормоза: интеграл для подъёма, импульсы тормоза для лишней скорости.</summary>
        private void Throttle(RoverSensors s, double want, double speed, double dt, ref RoverCommand command)
        {
            double along = s.Speed;
            double error = want - along;
            double output = SpeedP * error + _speedI;
            if (Math.Abs(output) < 1.0)
            {
                _speedI = Math.Max(-MaxReverse, Math.Min(1.0, _speedI + SpeedI * error * dt));
                output = SpeedP * error + _speedI;
            }
            output = Math.Max(-MaxReverse, Math.Min(1.0, output));
            if (along < 0.5 && output < 0.0)
            {
                // Против хода - только пока едем вперёд: иначе поедет назад.
                output = 0.0;
            }

            double rate = ThrottleRate + 0.1 * s.Gravity;
            _throttle = output > _throttle ? Math.Min(output, _throttle + rate * dt) : output;
            command.Throttle = _throttle;

            double margin = Math.Max(0.5, 0.05 * speed);
            double over = -error - margin;
            if (over > 0.0)
            {
                double duty = Math.Min(BrakeDuty, over / (1.0 + 0.2 * speed));
                _brakePhase += dt / BrakePeriod;
                if (_brakePhase >= 1.0)
                {
                    _brakePhase -= 1.0;
                }
                command.Brake = _brakePhase < duty;
                if (command.Brake && _throttle > 0.0)
                {
                    _throttle = 0.0;
                    command.Throttle = 0.0;
                }
            }
            else
            {
                _brakePhase = 0.0;
            }
        }
    }
}
