using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>Что показать до запуска посадки (<see cref="LandingPilot.Preview"/>): сколько нужно Δv и хватит ли.</summary>
    internal sealed class LandingPreview
    {
        /// <summary>Сход, м/с; у посадки в точку - с боком.</summary>
        public double Deorbit;

        /// <summary>Поворот плоскости перед сходом, м/с; ноль - не нужен.</summary>
        public double Turn;

        /// <summary>Угол поворота, °.</summary>
        public double TurnAngle;

        /// <summary>Торможение, последние метры и запас, м/с; с воздухом - ноль: тормозит воздух.</summary>
        public double Brake;

        public double Total;

        /// <summary>Δv аппарата по игре, м/с; бесконечность - игра не сказала.</summary>
        public double Budget;

        /// <summary>Промах по расчёту, м; <c>NaN</c> - не в точку.</summary>
        public double Miss;

        /// <summary>Тяга двигателей, которые расчёт видит, кН.</summary>
        public double Thrust;

        public bool Air;

        /// <summary>Ждать, пока точка сама подойдёт к плоскости, вместо поворота.</summary>
        public bool Waits;

        /// <summary>Уже спускаемся: сход не нужен.</summary>
        public bool Descending;

        /// <summary>Двигателей включено, но в flameout: игра их не считает работающими, пока им не дадут тягу (2026-12-05, Мохо).</summary>
        public int Flameout;

        public bool Enough
        {
            get { return Total <= Budget; }
        }
    }

    /// <summary>Настройки посадки - из полей подвкладки «Посадка».</summary>
    internal sealed class LandingSettings
    {
        /// <summary>Скорость касания, м/с.</summary>
        public double Touchdown = 1.0;

        public bool AutoStage = true;

        /// <summary>Выпустить опоры - группа действий «Шасси» игры.</summary>
        public bool Gear = true;

        /// <summary>Взвести парашюты в атмосфере: раскроет их игра, когда безопасно.</summary>
        public bool Chutes = true;

        /// <summary>Сесть в точку (2026-10-31) - <see cref="Latitude"/>, <see cref="Longitude"/>; иначе где угодно.</summary>
        public bool ToPoint;

        /// <summary>Широта и долгота точки посадки, °.</summary>
        public double Latitude;
        public double Longitude;
    }

    /// <summary>
    /// Автопилот «Посадка» вкладки Kerb Maneuvers (2026-10-30) - посадка где
    /// придётся, математика - <see cref="Descent"/>:
    /// <list type="number">
    /// <item>Сход с орбиты: горизонтальный импульс против хода, пока перицентр
    /// не опустится до <see cref="Descent.DeorbitPeriapsis"/>, - тягой, как у
    /// исполнителя узла: полная, под конец убывает, ось дальше 5° - убывает. Тяга и конец
    /// схода - от одного числа, остатка импульса (<see cref="Descent.DeorbitLeft"/>).</item>
    /// <item>Снижение: тяга ноль, нос против скорости относительно
    /// поверхности. Время ускоряется - до 30 с и ещё разворота перед торможением,
    /// рассчитанным над высшей точкой рельефа тела, или перед входом в атмосферу. В
    /// атмосфере парашюты взводятся: раскроет их игра, когда безопасно, - по
    /// настройке самого парашюта.</item>
    /// <item>Торможение: раз в 0,1 с - где остановится аппарат на полной тяге
    /// (<see cref="Descent.Brake"/>) с рельефом по пути, сопротивлением по
    /// замеру и тягой у поверхности; тяга - по запасу над рельефом
    /// (<see cref="Descent.BrakeThrottle"/>): нужный запас - от времени, за которое аппарат
    /// встанет вертикально (<see cref="Descent.TurnReserve"/>), нос против скорости. У тела с
    /// атмосферой - только в ней и когда сопротивление замерено: над
    /// атмосферой расчёт без него велел бы гасить всю орбитальную скорость
    /// двигателями. Кончается, когда скорость ниже 10 м/с, а боковая почти
    /// погашена (<see cref="Descent.BrakeOver"/>).</item>
    /// <item>Плавный спуск (<see cref="Descent.Final"/>):
    /// вертикальная скорость по высоте над рельефом, к касанию - заданная,
    /// горизонтальная гасится наклоном тяги; нос далеко от нужного - тяга убывает
    /// (<see cref="Descent.NoseShare"/>): она ушла бы вбок. Опоры выпускаются ниже 1,5 км
    /// над рельефом или с началом спуска.</item>
    /// <item>Касание (<c>Vessel.LandedOrSplashed</c>) - тяга ноль, SAS держит
    /// положение; на суше ещё несколько секунд смотрит крен и выравнивает на RCS (<see cref="Phase.Level"/>).</item>
    /// </list>
    /// <para>
    /// В точку (2026-10-31, <see cref="PointLanding"/>):
    /// сход - узлом, который исполняет «Выполнить манёвр», в такой момент и с
    /// таким боком, чтобы аппарат остановился у цели; после него - поправки
    /// тоже узлами, пока промах больше <see cref="PointTolerance"/> и до
    /// торможения не меньше <see cref="CorrectionStop"/>. После торможения аппарат
    /// садится там, где остановился (2026-12-22): прежде он летел к цели на высоте
    /// 30 м, и это тратило топливо почти севшего аппарата ради метров.
    /// </para>
    /// <para>
    /// В точку с воздухом (2026-11-03, <see cref="LandingAtmosphere"/>): место считается с
    /// сопротивлением - до входа по кубам деталей, в воздухе по замеру. Сход без бока, в
    /// витке, где путь ближе к цели, с прицелом за неё; поправка узлом - за
    /// <see cref="EntryLead"/> до входа; в верхней атмосфере - короткая тяга
    /// (<see cref="Phase.Trim"/>, <see cref="PointLanding.Trim"/>); торможение наклоняется к
    /// цели (<see cref="PointLanding.BrakeDirection"/>). Парашюты взводятся только ниже
    /// <see cref="ChuteHeight"/>: под куполом аппарат не управляется.
    /// Всё это только в этом режиме: посадка «где придётся» считает как прежде.
    /// </para>
    /// <para>
    /// Ориентацию держит свой регулятор, как у взлёта (<see cref="AttitudeHold"/>, 2026-11-03,
    /// «Рудовоз» на Айке), SAS на это время выключен: штатный, с поворотом и направлением на
    /// каждом шаге, далёкую цель догонял медленно, после ускорения времени аппарат так и не
    /// успокоился. Нос - кратчайшим путём, вращение вокруг оси гасится. Узлы исполняет
    /// «Выполнить манёвр» со своим SAS. Ступени - общими правилами на ходу
    /// (<see cref="StageWatch"/>). Работает и при закрытом окне - вкладка зовёт его каждый
    /// кадр. С отладкой (<see cref="DebugMode"/>) в журнал идёт строка раз в секунду
    /// (<see cref="Record"/>).
    /// </para>
    /// <para>
    /// Плоскость орбиты (2026-11-03, <see cref="LandingPlane"/>; автор: «автопилот посадки должен
    /// сам выровнять плоскость с целью»): точка дальше в стороне, чем достаёт бок схода, - узел
    /// поворота, его исполняет «Выполнить манёвр», и сход считается заново по настоящей орбите;
    /// или сход позже, когда точка сама подойдёт; поворот не по карману - отказ с ценой. Только
    /// у тел без атмосферы: <see cref="LandingPlane"/> считает без воздуха.
    /// </para>
    /// </summary>
    internal sealed class LandingPilot
    {
        public enum Phase { Idle, Deorbit, Node, Coast, Trim, Brake, Final, Level }

        /// <summary>Поворотов плоскости за посадку - не больше: второй только добирает, если первый исполнен неточно.</summary>
        private const int MaxTurns = 2;

        /// <summary>Сход и поправки в точку - не раньше чем через столько секунд: исполнителю развернуть аппарат.</summary>
        private const double NodeLead = 90.0;

        /// <summary>Поправки - пока до торможения дольше стольких секунд; ближе - уже никаких.</summary>
        private const double CorrectionStop = 150.0;

        /// <summary>Промах меньше - поправок не нужно, м: топливо на них не окупится.</summary>
        private const double PointTolerance = 50.0;

        /// <summary>Поправок подряд - не больше.</summary>
        private const int MaxCorrections = 3;

        /// <summary>С воздухом: поправка узлом - за столько секунд до входа. 1 м/с там сдвигает место на километры, вбок - на R/v.</summary>
        private const double EntryLead = 60.0;

        /// <summary>С воздухом: до входа меньше стольких секунд - поправка узлом поздно.</summary>
        private const double EntryMin = 30.0;

        /// <summary>С воздухом: промах меньше - поправка узлом не нужна, м: остальное - короткой тягой в воздухе.</summary>
        private const double AirTolerance = 300.0;

        /// <summary>Подрезать тягой - при сопротивлении от стольких м/с²: слабее замер шумит.</summary>
        private const double TrimDrag = 0.2;

        /// <summary>Подрезать тягой - когда замер идёт уже столько секунд.</summary>
        private const double TrimMeasure = 2.0;

        /// <summary>Считать подрезание - раз в столько секунд игрового времени.</summary>
        private const double TrimEvery = 0.5;

        /// <summary>Подрезание: остаток погасить примерно за столько секунд - чтобы не перейти цель.</summary>
        private const double TrimTime = 2.0;

        /// <summary>Замер к расчёту сглаживается за столько секунд.</summary>
        private const double ScaleTime = 2.0;

        /// <summary>Нос дальше стольких градусов от встречного потока - замер к расчёту не годится: площадь другая.</summary>
        private const double ScaleAngle = 10.0;

        /// <summary>
        /// Замер к расчёту устоялся - за <see cref="ScaleWindow"/> секунд замера сдвинулся не больше этой доли (2026-12-08).
        /// Дюна, 20 т: первая поправка тягой ушла по замеру 0,988 на 32 км, через 2 с он стал 1,130, и 7,3 м/с из 17,8
        /// вернули сделанное назад. Поправки тягой ждут, пока замер устоится.
        /// </summary>
        private const double ScaleSteady = 0.03;

        /// <summary>Окно, за которое судится, устоялся ли замер, с замера.</summary>
        private const double ScaleWindow = 2.0;

        /// <summary>С воздухом: парашюты - ниже стольких метров над рельефом. Выше они унесли бы аппарат от цели.</summary>
        private const double ChuteHeight = 3000.0;

        /// <summary>Сход с орбиты: тяга полная, пока ось ближе стольких градусов к импульсу; к <see cref="DriftAngle"/> - ноль.</summary>
        private const double BurnAngle = 5.0;
        private const double DriftAngle = 10.0;

        /// <summary>
        /// Торможение: ось ближе - тяга полная, к <see cref="BrakeDrift"/> - ноль.
        /// Шире, чем у разгона: падаем, и тормозить хоть как-то лучше, чем никак.
        /// </summary>
        private const double BrakeAngle = 10.0;
        private const double BrakeDrift = 30.0;

        /// <summary>Ниже стольких метров над рельефом - опоры.</summary>
        private const double GearHeight = 1500.0;

        /// <summary>Расчёт торможения - раз в столько секунд игрового времени.</summary>
        private const double PredictEvery = 0.1;

        /// <summary>Выбор места на склоне: рельеф пути - ячейками, м.</summary>
        private const double TerrainCell = 10.0;

        /// <summary>Выбор места на склоне: до торможения дольше этого, с, - реже.</summary>
        private const double SlopeLead = 60.0;

        /// <summary>Ускорение кончается за столько секунд до торможения или входа в атмосферу.</summary>
        private const double WarpMargin = 30.0;

        /// <summary>Ускорять, только если до конца ускорения больше стольких секунд.</summary>
        private const double WarpRun = 30.0;

        /// <summary>Игра отказала в ускорении - просить снова через столько секунд реального времени.</summary>
        private const float WarpRetry = 2f;

        /// <summary>Просить - не больше стольких раз: дальше ускорять игроку.</summary>
        private const int WarpTries = 5;

        /// <summary>Ускорять - когда нос ближе стольких градусов к нужному: при ускорении он не поворачивается.</summary>
        private const double WarpAim = 5.0;

        /// <summary>За ускорение направление против скорости уходит: разворот на столько радиан - в запас к <see cref="WarpMargin"/>.</summary>
        private const double WarpDrift = 1.0;

        /// <summary>Разворот в запас ускорению - не дольше, с: кому мало, тот успеет доворачиваться и под тягой.</summary>
        private const double WarpTurnMax = 60.0;

        /// <summary>После ускорения - столько секунд без доворота, если до торможения есть время: упаковка оставила аппарат изогнутым.</summary>
        private const double SettleTime = 3.0;

        /// <summary>Строка журнала с отладкой - раз в столько секунд игрового времени.</summary>
        private const double RecordStep = 1.0;

        /// <summary>Замер сопротивления сглаживается за столько секунд.</summary>
        private const double DragTime = 1.0;

        /// <summary>Сопротивление слабее, м/с², - не замер: шум ускорения больше него.</summary>
        private const double DragFloor = 0.05;

        /// <summary>
        /// Ниже этой доли высоты атмосферы тормозить можно и без замера
        /// сопротивления: аппарат начал посадку уже медленным, в плотном воздухе.
        /// </summary>
        private const double LowInAtmosphere = 0.25;

        private const int DensitySamples = 64;

        /// <summary>Парашюты проверяются раз в столько секунд: какой-то мог выйти из-под обтекателя.</summary>
        private const float ChuteEvery = 2f;

        /// <summary>Перицентр выше цели схода на столько метров - сход нужен; ниже - уже падаем как надо.</summary>
        private const double DeorbitSlack = 1000.0;

        internal const double KpaToAtmospheres = 1.0 / 101.325;

        private readonly ManeuverExecutor _executor;
        private readonly StageWatch _stages = new StageWatch();
        private readonly AttitudeHold _hold = new AttitudeHold();
        private readonly List<ModuleEngines> _engines = new List<ModuleEngines>();
        private readonly List<ModuleEngines> _pending = new List<ModuleEngines>();
        private LandingSettings _settings;
        private Vessel _vessel;
        private CelestialBody _body;
        private float _enginesAt;
        private float _throttle;
        private double _want;
        private double _brakeWant;

        // Для журнала посадки в точку: сколько до цели вдоль хода и сколько тормозить расчётной тягой, м.
        private double _range;
        private double _brakeDistance;
        private double _brakeTime;
        /// <summary>Когда начнётся торможение, по расчёту (время игры); <c>NaN</c> - неизвестно. И когда считать снова.</summary>
        private double _brakeAt = double.NaN;
        /// <summary>Уровень, над которым идти к точке без атмосферы, м: <see cref="Descent.ApproachTop"/>.</summary>
        private double _top;
        private float _brakeAtNext;
        /// <summary>Сколько плавный спуск уже держит высоту, подходя к точке, с.</summary>
        private double _held;
        private double _predictedAt;
        private double _deorbitTarget;

        /// <summary>Сколько импульса схода ещё нужно по последнему шагу физики, м/с; ноль - сход кончен (<see cref="Descent.DeorbitLeft"/>).</summary>
        private double _deorbitLeft;

        private double _bottom;
        private double _dragK;
        private bool _dragReady;
        private double[] _density;
        private bool _warpAsked;
        private bool _warping;
        private float _chutesAt;
        private double _lastSpeed;
        private double _lastSide;
        private double _lastLean;

        /// <summary>Ускорение вращения без тяги, рад/с² (<see cref="AttitudeHold.QuietAccel"/>).</summary>
        private double _quiet;

        /// <summary>Нужный запас над рельефом по последнему расчёту, м (<see cref="Descent.TurnReserve"/>).</summary>
        private double _reserve;

        /// <summary>Как далеко нос от нужного направления, °.</summary>
        private double _noseOff;

        /// <summary>Место касания на склоне (<see cref="LandingSlope.Choose"/>): выбрано ли и какое.</summary>
        private SlopeSite _site;
        private bool _slopePlanned;

        /// <summary>Выбор места больше не меняется: торможение началось или пора тормозить без сдвига.</summary>
        private bool _slopeFrozen;

        /// <summary>Когда выбирать место снова: до торможения далеко - реже.</summary>
        private double _slopeNext;

        /// <summary>Выбранное место - широта и долгота: аппарат летит, путь до места считается заново на каждом шаге.</summary>
        private double _siteLatitude;
        private double _siteLongitude;

        /// <summary>Половина размера аппарата, м: на ней меряется уклон (<see cref="LandingSlope.Half"/>).</summary>
        private double _half;

        /// <summary>Сколько раз просили ускорение и когда попросить снова, если игра отказала.</summary>
        private int _warpTried;
        private float _warpAgainAt;

        /// <summary>Успокоился ли аппарат перед ускорением.</summary>
        private CalmWatch _calm;

        /// <summary>Докуда можно ускорять время вручную; <c>NaN</c> - ещё не считали.</summary>
        private double _warpLimit;

        private bool _warpStopSaid;

        /// <summary>Был упакован на прошлом кадре и до какого момента не доворачивать после ускорения.</summary>
        private bool _wasPacked;
        private double _settleUntil;

        // --- Выравнивание после касания (Phase.Level).
        private LandingLevel _level;
        private string _landedOutcome;
        private string _levelEnd;
        private double _levelUntil;
        private bool _levelLogged;

        /// <summary>RCS включили мы: в конце выключить.</summary>
        private bool _levelRcs;

        private double _startedAt;
        private double _recordAt;

        /// <summary>Высота площадки цели над уровнем моря, м.</summary>
        private double _siteHeight;

        /// <summary>Сколько поправок уже было.</summary>
        private int _corrections;

        /// <summary>Воздух для расчёта места: в точку на теле с атмосферой; иначе <c>null</c>.</summary>
        private LandingAtmosphere _atmosphere;

        /// <summary>Прицел дальше цели вдоль пути, м.</summary>
        private double _ahead;

        /// <summary>Поправка тягой по последнему расчёту и когда он был.</summary>
        private AirTrim _trim;
        private double _trimAt;

        /// <summary>Сколько секунд идёт замер к расчёту и сопротивление по последнему, м/с².</summary>
        private double _measured;
        private double _dragNow;
        private bool _scaleLogged;

        // Устоялся ли замер к расчёту (ScaleSteady): значение и время замера в начале окна.
        private bool _scaleSteady;
        private double _scaleMark;
        private double _scaleMarkAt;

        /// <summary>Замер сопротивления - только через секунду после тяги (<see cref="ThrustQuiet"/>, 2026-12-08).</summary>
        private ThrustQuiet _thrustQuiet = new ThrustQuiet();

        /// <summary>Торможение по последнему расчёту с воздухом: чем кончится и где остановится.</summary>
        private BrakeStop _stop;
        private Vec3 _stopPoint;

        /// <summary>Сколько было деталей, когда считались кубы: отпала ступень - считать заново.</summary>
        private int _partCount;

        /// <summary>Сколько поворотов плоскости уже было.</summary>
        private int _turns;

        /// <summary>Сход после поворота - не раньше этого момента (<see cref="PlaneChoice.From"/>).</summary>
        private double _deorbitFrom;

        public LandingPilot(ManeuverExecutor executor)
        {
            _executor = executor;
        }

        public Phase Current { get; private set; }

        /// <summary>Садимся в точку.</summary>
        public bool ToPoint
        {
            get { return Current != Phase.Idle && _settings != null && _settings.ToPoint; }
        }

        /// <summary>Узел, который сейчас исполняет «Выполнить манёвр», - поправка, а не сход.</summary>
        public bool Correcting { get; private set; }

        /// <summary>Узел, который сейчас исполняет «Выполнить манёвр», - поворот плоскости к точке.</summary>
        public bool Turning { get; private set; }

        /// <summary>Сход отложен: точка сама подойдёт к плоскости.</summary>
        public bool Waiting { get; private set; }

        /// <summary>Что решено про плоскость орбиты: цена поворота, ожидание, отказ - для надписей.</summary>
        public PlaneChoice Plane { get; private set; }

        /// <summary>Тяга к весу у поверхности на полной тяге - для отказа «тяги мало» (<see cref="NoPlan"/>).</summary>
        public double ThrustWeight { get; private set; }

        /// <summary>С какого апоцентра путь садится, м над уровнем моря; <c>NaN</c> - ни с какого (<see cref="NoPlan"/>).</summary>
        public double NeedApoapsis { get; private set; }

        /// <summary>Сколько Δv было у аппарата, когда решали про плоскость, м/с; бесконечность - игра ещё не посчитала.</summary>
        public double Budget { get; private set; }

        /// <summary>Промах по расчёту, м: где остановится аппарат от цели; <c>NaN</c> - не считали.</summary>
        public double PointMiss { get; private set; }

        /// <summary>От аппарата до цели по поверхности, м - на плавном спуске и после касания.</summary>
        public double PointDistance { get; private set; }

        /// <summary>Почему исполнитель не выполнил узел посадки - его ключ строки.</summary>
        public string ExecError { get; private set; }

        /// <summary>Сколько узлу не хватило до плана, м/с, когда исполнитель встал: 2026-12-05 в окне оставалось «осталось {0}».</summary>
        public double ExecRemaining { get; private set; }

        public bool Running
        {
            get { return Current != Phase.Idle; }
        }

        /// <summary>Идёт выравнивание после касания.</summary>
        public bool Leveling
        {
            get { return Current == Phase.Level && _level.Leveling; }
        }

        /// <summary>Крен после касания, ° (<see cref="LandingLevel.Lean"/>).</summary>
        public double Lean { get; private set; }

        /// <summary>Чем кончилась последняя посадка - ключ строки; <c>null</c> - не было.</summary>
        public string Outcome { get; private set; }

        /// <summary>Что со ступенями - ключ строки; <c>null</c> - ничего.</summary>
        public string Staging
        {
            get { return _stages.Staging; }
        }

        /// <summary>Двигатели ещё не включены: их включит ступень.</summary>
        public bool Igniting
        {
            get { return _stages.Igniting; }
        }

        /// <summary>Высота низа аппарата над рельефом, м.</summary>
        public double Height { get; private set; }

        /// <summary>Скорость относительно поверхности, её вертикальная (вверх - плюс) и горизонтальная части, м/с.</summary>
        public double Speed { get; private set; }
        public double Vertical { get; private set; }
        public double Horizontal { get; private set; }

        /// <summary>Перицентр сейчас, м над уровнем моря.</summary>
        public double Periapsis { get; private set; }

        /// <summary>Перицентр, до которого сходить с орбиты, м над уровнем моря.</summary>
        public double DeorbitTarget
        {
            get { return _deorbitTarget; }
        }

        /// <summary>Запас над рельефом в конце торможения на полной тяге - по последнему расчёту, м.</summary>
        public double Clearance { get; private set; }

        /// <summary>
        /// Посадка «где придётся» заметила склон там, где сядет (<see cref="LandingSlope"/>): строка в окне. Место сдвинуто
        /// или ровного нет - <see cref="SlopeSite.Found"/>.
        /// </summary>
        public bool SlopeSeen
        {
            get { return Current != Phase.Idle && _slopePlanned && _site.Steep; }
        }

        /// <summary>Выбор места на склоне по последнему расчёту.</summary>
        public SlopeSite Site
        {
            get { return _site; }
        }

        /// <summary>Скорость касания, м/с - после посадки.</summary>
        public double TouchdownSpeed { get; private set; }

        public bool GearOut { get; private set; }
        public bool ChutesArmed { get; private set; }

        /// <summary>Аппарат в атмосфере тела.</summary>
        public bool InAtmosphere
        {
            get { return _vessel != null && _body.atmosphere && _vessel.altitude < _body.atmosphereDepth; }
        }

        /// <summary>
        /// Почему посадку сейчас не начать - ключ строки; <c>null</c> - можно:
        /// в полёте, аппарат управляем, он не на поверхности, у тела
        /// есть поверхность, аппарат не уходит от тела, и есть чем тормозить -
        /// двигатели работают или их включит ступень; без двигателей - только
        /// на парашютах, уже входя в атмосферу. SAS не нужен: ось ведёт свой регулятор.
        /// </summary>
        public static string Blocker()
        {
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (vessel == null)
            {
                return "apFlight";
            }
            if (!vessel.IsControllable)
            {
                return "execNoControl";
            }
            if (vessel.LandedOrSplashed || vessel.situation == Vessel.Situations.PRELAUNCH)
            {
                return "lndLanded";
            }
            CelestialBody body = vessel.mainBody;
            if (body == null || body.pqsController == null)
            {
                return "lndNoSurface";
            }
            double target = Descent.DeorbitPeriapsis(body.atmosphere, body.atmosphereDepth, body.Radius);
            if (vessel.orbit.eccentricity >= 1.0 && vessel.orbit.PeA > target)
            {
                return "lndEscape";
            }

            double thrust, isp;
            AutoStaging.Engines(vessel, null, out thrust, out isp);
            if (thrust > 0.0)
            {
                return null;
            }
            string ignite = AutoStaging.IgniteBlocker(vessel);
            if (ignite == null)
            {
                return null;
            }
            if (body.atmosphere && vessel.orbit.PeA < body.atmosphereDepth && HasChutes(vessel))
            {
                return null;
            }
            return ignite == "execNoEngine" ? "lndNoEngines" : ignite;
        }

        /// <summary>
        /// Почему не сесть с этими настройками: всё, что у <see cref="Blocker()"/>,
        /// а в точку - ещё узлы открыты и SAS умеет «на узел»: сход и поправки
        /// исполняет «Выполнить манёвр».
        /// </summary>
        public static string Blocker(LandingSettings settings)
        {
            string blocker = Blocker();
            if (blocker != null || settings == null || !settings.ToPoint)
            {
                return blocker;
            }
            Vessel vessel = FlightGlobals.ActiveVessel;
            string nodes = NodePlanner.Blocker();
            if (nodes != null)
            {
                return nodes;
            }
            if (!ManeuverExecutor.HoldsNode(vessel))
            {
                return "execNoSas";
            }
            double thrust, isp;
            AutoStaging.Engines(vessel, null, out thrust, out isp);
            return thrust > 0.0 || AutoStaging.IgniteBlocker(vessel) == null ? null : "lndNoEngines";
        }

        /// <summary>
        /// Расчёт без запуска (2026-12-05, просьба автора: сначала показать, сколько нужно Δv, и только потом «Выполнить»).
        /// Ничего не ставит на карту, не берёт управление и не трогает узлы; поля пилота, которые читают расчёты места,
        /// заполняются так же, как в <see cref="Start"/>, и тот перезаписывает их при запуске. <c>null</c> и ключ
        /// строки в <paramref name="trouble"/> - расчёт не вышел.
        /// </summary>
        public LandingPreview Preview(LandingSettings settings, out string trouble)
        {
            trouble = Running ? "execBusy" : Blocker(settings);
            if (trouble != null)
            {
                return null;
            }
            _settings = settings;
            _vessel = FlightGlobals.ActiveVessel;
            _body = _vessel.mainBody;
            // Таблица плотности - и для расчёта (2026-12-08): её строил только Start, и на Дюне после посадки на Мохо
            // расчёт шёл в «воздухе» нулевой плотности - путь без торможения воздухом не садился, «сход в точку не нашёлся»
            // при тяге к весу 2,12. Модель домена с нулевой плотностью этот отказ повторяет на любой долготе цели.
            _density = DensityTable(_body);
            _deorbitTarget = Descent.DeorbitPeriapsis(_body.atmosphere, _body.atmosphereDepth, _body.Radius);
            _bottom = Bottom(_vessel);
            _atmosphere = null;
            double thrust, isp;
            AutoStaging.Engines(_vessel, _engines, out thrust, out isp);
            Pending(_vessel, _pending);
            _siteHeight = settings.ToPoint ? _body.TerrainAltitude(settings.Latitude, settings.Longitude, !_body.ocean) : 0.0;

            var preview = new LandingPreview { Budget = DeltaVLeft(), Miss = double.NaN, Thrust = thrust, Air = _body.atmosphere };
            foreach (ModuleEngines engine in _vessel.FindPartModulesImplementing<ModuleEngines>())
            {
                preview.Flameout += engine.EngineIgnited && engine.flameout ? 1 : 0;
            }
            double now = Planetarium.GetUniversalTime();
            OrbitShape shape = NodePlanner.Shape(_vessel.orbit, now);
            if (settings.ToPoint)
            {
                Aside(shape);
                LookBefore();
            }
            double radius = _body.Radius;
            double gravity = _body.gravParameter / (radius * radius);
            if (_vessel.orbit.PeA <= _deorbitTarget + DeorbitSlack)
            {
                preview.Descending = true;
                return preview;
            }

            if (settings.ToPoint && !_body.atmosphere)
            {
                PlaneChoice choice = LandingPlane.Choose(shape, now + NodeLead, NodeLead, now, Axis(), Rate(), radius, LanderNow(),
                    Ground(), TargetAxes(), radius + _deorbitTarget, preview.Budget);
                if (choice.Way == PlaneWay.TooDear)
                {
                    trouble = "lndPointDear";
                    Plane = choice;
                    return null;
                }
                if (choice.Way == PlaneWay.NoPlan || !choice.PathLands)
                {
                    // Причина - и в журнал (2026-12-08): при «Рассчитать» её не писали, отказ на Мохо пришлось
                    // восстанавливать по сохранению.
                    Plane = choice;
                    LogCraft();
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "[KerbNavigator] посадка: расчёт: сход в точку не нашёлся: {0}; путь {1}",
                        choice.Way == PlaneWay.NoPlan ? choice.Why : "сход прямо найден", choice.PathLands ? "садится" : "не садится"));
                    trouble = NoPlan(shape, now);
                    return null;
                }
                preview.Deorbit = choice.Deorbit.DeltaV.Length;
                preview.Turn = choice.Way == PlaneWay.Turn ? choice.Cost : 0.0;
                preview.Brake = Math.Max(0.0, choice.Landing - choice.PathRetro);
                preview.Miss = choice.Deorbit.Miss;
                preview.Waits = choice.Way == PlaneWay.Wait;
                preview.TurnAngle = choice.Way == PlaneWay.Turn ? choice.Angle : 0.0;
            }
            else if (settings.ToPoint)
            {
                // С воздухом сход идёт без бока: сходит и затормозит воздух, а двигатели нужны только у земли.
                _atmosphere = new LandingAtmosphere(_body, Density);
                _atmosphere.Mass = _vessel.totalMass;
                _atmosphere.Measure(_vessel);
                _atmosphere.Engines(ThrustAt);
                DeorbitPlan plan = PointLanding.Deorbit(shape, now + NodeLead, now, Axis(), Rate(), radius, LanderNow(), Ground(),
                    TargetAxes(), radius + _deorbitTarget, AirNow());
                double dragSurface = _atmosphere.Unscaled(_siteHeight, 100.0);
                double thrustTop = _atmosphere.Air.Thrust(_body.atmosphereDepth);
                _atmosphere = null;
                if (!plan.Found && plan.DeltaV.Length <= 0.0)
                {
                    // Что видел расчёт - в журнал (2026-12-08): отказ на Дюне при тяге к весу 2,12 журнал не записал,
                    // и причину (нулевую плотность) пришлось искать моделью.
                    LogCraft();
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "[KerbNavigator] посадка: расчёт: сход в точку с воздухом не нашёлся: плотность у площадки {0:0.0000} кг/м³, "
                        + "на половине атмосферы {1:0.000000}, K у площадки на 100 м/с {2:0.0e0} м²/кг, тяга вверху атмосферы {3:0} кН, "
                        + "масса {4:0.0} т",
                        Density(_siteHeight), Density(0.5 * _body.atmosphereDepth), dragSurface, thrustTop, _vessel.totalMass));
                    trouble = "lndPointNoPlan";
                    return null;
                }
                preview.Deorbit = plan.DeltaV.Length;
                preview.Miss = plan.Miss;
            }
            else
            {
                // Где угодно: сход в ближайшей точке орбиты, торможение - скорость у перицентра схода и последние метры.
                Vec3 r, v, dv;
                shape.StateAt(now + NodeLead, out r, out v);
                if (OrbitBurn.ToPeriapsis(r, v, shape.Mu, radius + _deorbitTarget, out dv) != PlanTrouble.None)
                {
                    trouble = "lndPointNoPlan";
                    return null;
                }
                preview.Deorbit = dv.Length;
                if (!_body.atmosphere)
                {
                    Vec3 after = v + dv;
                    double rp = radius + _deorbitTarget;
                    double a = 1.0 / (2.0 / r.Length - after.Length * after.Length / shape.Mu);
                    preview.Brake = Math.Sqrt(Math.Max(0.0, shape.Mu * (2.0 / rp - 1.0 / a))) + 30.0 * gravity;
                }
            }
            preview.Total = preview.Deorbit + preview.Turn + preview.Brake;
            return preview;
        }

        /// <summary>Начать; <c>null</c> - начали, иначе ключ строки, почему нет.</summary>
        public string Start(LandingSettings settings)
        {
            string blocker = Blocker(settings);
            if (blocker != null)
            {
                return blocker;
            }

            _settings = settings;
            _vessel = FlightGlobals.ActiveVessel;
            _body = _vessel.mainBody;
            _density = DensityTable(_body);
            _deorbitTarget = Descent.DeorbitPeriapsis(_body.atmosphere, _body.atmosphereDepth, _body.Radius);
            _deorbitLeft = double.PositiveInfinity;
            _bottom = Bottom(_vessel);
            _dragK = 0.0;
            _dragReady = false;

            double thrust, isp;
            AutoStaging.Engines(_vessel, _engines, out thrust, out isp);
            Pending(_vessel, _pending);
            _enginesAt = Time.realtimeSinceStartup;
            _stages.Reset(thrust <= 0.0);
            bool engines = thrust > 0.0 || AutoStaging.IgniteBlocker(_vessel) == null;

            _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            _hold.Reset();
            double quiet = _hold.QuietAccel(_vessel);
            _quiet = double.IsNaN(quiet) ? 0.0 : quiet;
            _reserve = Descent.Reserve;
            _noseOff = 180.0;
            _site = new SlopeSite();
            _slopePlanned = false;
            _held = 0.0;
            _brakeAt = double.NaN;
            _brakeAtNext = 0f;
            _slopeFrozen = false;
            _slopeNext = 0.0;
            _half = LandingSlope.Half(_vessel.vesselSize.x, _vessel.vesselSize.z);
            _vessel.OnFlyByWire += Steer;
            _vessel.OnFlyByWire += Drive;
            ThrustReference.Take(this, _vessel);

            _throttle = 0f;
            _want = 0.0;
            _brakeWant = 0.0;
            _predictedAt = double.NegativeInfinity;
            _warpAsked = false;
            _warping = false;
            _warpTried = 0;
            _warpAgainAt = 0f;
            _warpLimit = double.NaN;
            _warpStopSaid = false;
            _calm = new CalmWatch();
            _wasPacked = _vessel.packed;
            _settleUntil = double.NegativeInfinity;
            _startedAt = Planetarium.GetUniversalTime();
            _recordAt = 0.0;
            _chutesAt = -100f;
            _lastSpeed = _vessel.srfSpeed;
            GearOut = false;
            ChutesArmed = false;
            Outcome = null;
            TouchdownSpeed = double.NaN;
            Clearance = double.NaN;
            Periapsis = _vessel.orbit.PeA;
            Current = engines && Periapsis > _deorbitTarget + DeorbitSlack ? Phase.Deorbit : Phase.Coast;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] посадка на {0}: перицентр {1:0.0} км, цель схода {2:0.0} км, касание {3:0.0} м/с, "
                + "до низа {4:0.0} м, {5}{6}",
                _body.bodyName, Periapsis / 1000.0, _deorbitTarget / 1000.0, _settings.Touchdown, _bottom,
                Current == Phase.Deorbit ? "сход с орбиты" : "снижение",
                engines ? (thrust > 0.0 ? string.Empty : ", двигатели включит ступень") : ", без двигателей - на парашютах"));

            _corrections = 0;
            _atmosphere = null;
            _ahead = 0.0;
            _trim = new AirTrim();
            _trimAt = double.NegativeInfinity;
            _measured = 0.0;
            _dragNow = 0.0;
            _scaleLogged = false;
            _scaleSteady = false;
            _scaleMark = double.NaN;
            _scaleMarkAt = 0.0;
            _thrustQuiet = new ThrustQuiet();
            _stop = new BrakeStop();
            Correcting = false;
            PointMiss = double.NaN;
            PointDistance = double.NaN;
            ExecError = null;
            _turns = 0;
            _deorbitFrom = double.NegativeInfinity;
            Turning = false;
            Waiting = false;
            if (_settings.ToPoint)
            {
                string trouble = PointStart();
                if (trouble != null)
                {
                    NodePlanner.RemoveAll(_vessel);
                    Abandon();
                    return trouble;
                }
            }
            return null;
        }

        /// <summary>
        /// В точку: узлы аппарата снимаются; на орбите - сход узлом в момент и с
        /// боком, чтобы остановиться у цели (<see cref="PointLanding.Deorbit"/>),
        /// а если боком не достать - <see cref="PointPlane"/>; уже падаем - сразу
        /// поправка. <c>null</c> - пошло, иначе ключ строки.
        /// </summary>
        private string PointStart()
        {
            _siteHeight = _body.TerrainAltitude(_settings.Latitude, _settings.Longitude, !_body.ocean);
            NodePlanner.RemoveAll(_vessel);
            double now = Planetarium.GetUniversalTime();
            OrbitShape shape = NodePlanner.Shape(_vessel.orbit, now);
            Aside(shape);
            LookBefore();
            if (_body.atmosphere)
            {
                _atmosphere = new LandingAtmosphere(_body, Density);
                _atmosphere.Mass = _vessel.totalMass;
                _atmosphere.Measure(_vessel);
                _partCount = _vessel.parts.Count;
                _atmosphere.Engines(ThrustAt);
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] посадка в точку: сопротивление по кубам K(M 0,5) {0:0.00e0}, K(M 1,05) {1:0.00e0}, K(M 5) {2:0.00e0} м²/кг",
                    _atmosphere.AtMach(0.5), _atmosphere.AtMach(1.05), _atmosphere.AtMach(5.0)));
            }
            if (Periapsis <= _deorbitTarget + DeorbitSlack)
            {
                if (_atmosphere != null)
                {
                    _ahead = PointLanding.Margin(shape, now, now, Axis(), Rate(), _body.Radius, LanderNow(), Ground(), AirNow());
                }
                return Correct();
            }

            DeorbitPlan plan = PointLanding.Deorbit(shape, now + NodeLead, now, Axis(), Rate(), _body.Radius, LanderNow(),
                Ground(), TargetAxes(), _body.Radius + _deorbitTarget, AirNow());
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] посадка в точку {0:0.000}°, {1:0.000}° (площадка {2:0} м): {3}",
                _settings.Latitude, _settings.Longitude, _siteHeight,
                plan.Found
                    ? string.Format(CultureInfo.InvariantCulture,
                        "сход через {0:0} с, {1:0.0} м/с, бок {2:0.0} м/с, промах по расчёту {3:0} м, остановка через {4:0} с, "
                        + "прицел за цель {5:0} м, путь в стороне {6:0} м",
                        plan.Time - now, plan.DeltaV.Length, plan.Normal, plan.Miss, plan.StopAt - now, plan.Ahead, plan.Across)
                    : "сход не нашёлся"));
            if (!plan.Found || !LandingPlane.Fits(plan, shape))
            {
                return PointPlane();
            }
            _ahead = plan.Ahead;
            PointMiss = plan.Miss;
            return PlaceNode(plan.Time, plan.DeltaV, false);
        }

        /// <summary>
        /// Сход напрямую не вышел, или узел поворота уже исполнен: что делать с плоскостью
        /// (<see cref="LandingPlane.Choose"/>) - сход сейчас или позже, когда точка сама подойдёт,
        /// узел поворота, отказ. <c>null</c> - пошло, иначе ключ строки.
        /// </summary>
        private string PointPlane()
        {
            // С воздухом сход идёт без бока, а поворот считался бы по пути без сопротивления.
            if (_atmosphere != null)
            {
                return "lndPointNoPlan";
            }
            double now = Planetarium.GetUniversalTime();
            Budget = DeltaVLeft();
            LogCraft();
            Plane = LandingPlane.Choose(NodePlanner.Shape(_vessel.orbit, now), Math.Max(now + NodeLead, _deorbitFrom), NodeLead, now,
                Axis(), Rate(), _body.Radius, LanderNow(), Ground(), TargetAxes(), _body.Radius + _deorbitTarget, Budget);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] посадка в точку: широта {0:0.0}°, орбита доходит до {1:0.0}°, у аппарата {2:0} м/с: {3}",
                Plane.Latitude, Plane.Reach, Budget, PlaneLine(now)));
            switch (Plane.Way)
            {
                case PlaneWay.Direct:
                case PlaneWay.Wait:
                    Waiting = Plane.Way == PlaneWay.Wait;
                    PointMiss = Plane.Deorbit.Miss;
                    return PlaceNode(Plane.Deorbit.Time, Plane.Deorbit.DeltaV, false);
                case PlaneWay.Turn:
                    if (_turns >= MaxTurns)
                    {
                        return "lndPointNoPlan";
                    }
                    _turns++;
                    _deorbitFrom = Plane.From;
                    string error = PlaceNode(Plane.Time, Plane.DeltaV, false);
                    Turning = error == null;
                    return error;
                case PlaneWay.TooDear:
                    return "lndPointDear";
                default:
                    return NoPlan(NodePlanner.Shape(_vessel.orbit, now), now);
            }
        }

        /// <summary>
        /// Сход в точку не нашёлся (<see cref="Plane"/> уже решён): виновата ли слабая тяга (2026-12-08, Мохо, тяга к весу
        /// 1,24 на круговой 29 км - «сход не нашёлся», а чем помочь, окно не говорило). Путь не садится, а с апоцентра выше
        /// нынешнего сел бы - <c>lndPointLowThrust</c> с этим апоцентром; не сел бы ни с какого - <c>lndPointNoStop</c>;
        /// иначе прежний <c>lndPointNoPlan</c>. Тяга к весу - на полной тяге, как её показывает игра.
        /// </summary>
        private string NoPlan(OrbitShape shape, double now)
        {
            Lander lander = LanderNow();
            double radius = _body.Radius;
            ThrustWeight = lander.Acceleration / (_body.gravParameter / (radius * radius));
            NeedApoapsis = double.NaN;
            if (Plane.PathLands || !shape.Closed || shape.Periapsis < radius + Ground())
            {
                return "lndPointNoPlan";
            }
            NeedApoapsis = LandingPlane.NeededApoapsis(shape, now + NodeLead, Axis(), Rate(), radius, lander, Ground(),
                radius + _deorbitTarget, _body.sphereOfInfluence - radius);
            string key = double.IsNaN(NeedApoapsis) ? "lndPointNoStop"
                : NeedApoapsis > shape.Apoapsis - radius + LandingPlane.ApoapsisStep ? "lndPointLowThrust"
                : "lndPointNoPlan";
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] посадка в точку: тяга к весу {0:0.00}, апоцентр {1:0} м, путь садится с апоцентра {2} - {3}",
                ThrustWeight, shape.Apoapsis - radius,
                double.IsNaN(NeedApoapsis) ? "никакого" : NeedApoapsis.ToString("0", CultureInfo.InvariantCulture) + " м", key));
            return key;
        }

        /// <summary>
        /// Какой аппарат видит расчёт схода (2026-12-05): тяга, масса, ускорение, откуда двигатели - работающие или
        /// ступени, которая их включит. Мохо, 238 т по сохранению и 24 двигателя: «сход не нашёлся и с поворотом»,
        /// а в журнале не было ни тяги, ни массы, и модель нельзя было повторить.
        /// </summary>
        private void LogCraft()
        {
            Lander lander = LanderNow();
            bool running = AutoStaging.MaxThrust(_engines) > 0.0;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] посадка в точку: аппарат для расчёта: тяга {0:0} кН, масса {1:0.0} т, {2:0.00} м/с², Isp {3:0} с, "
                + "двигатели {4} ({5} шт.; работающих {6}, ступени {7}), g тела {8:0.00}, радиус площадки {9:0} м",
                lander.Thrust, lander.Mass, lander.Acceleration, lander.Isp, running ? "работают" : "ступень включит",
                running ? _engines.Count : _pending.Count, _engines.Count, _pending.Count,
                _body.gravParameter / (_body.Radius * _body.Radius), Ground()));

            // Все двигатели аппарата по состоянию (2026-12-05): у «Рудовоза» 20 из 24 были включены, но без топлива на входе
            // (flameout), игра не считает их работающими, а в журнале было видно только «работающих 0».
            int total = 0, ignited = 0, flameout = 0, off = 0, disabled = 0, independent = 0;
            foreach (ModuleEngines engine in _vessel.FindPartModulesImplementing<ModuleEngines>())
            {
                total++;
                ignited += engine.EngineIgnited ? 1 : 0;
                flameout += engine.flameout ? 1 : 0;
                off += engine.EngineIgnited ? 0 : 1;
                disabled += engine.isEnabled ? 0 : 1;
                independent += engine.independentThrottle ? 1 : 0;
            }
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] посадка в точку: двигателей на аппарате {0}: включено {1}, выключено {2}, без топлива на входе (flameout) {3}, "
                + "отключено {4}, с отдельной тягой {5}",
                total, ignited, off, flameout, disabled, independent));
        }

        /// <summary>Что решено про плоскость - для журнала.</summary>
        private string PlaneLine(double now)
        {
            DeorbitPlan plan = Plane.Deorbit;
            string deorbit = string.Format(CultureInfo.InvariantCulture,
                "сход через {0:0} с, {1:0.0} м/с, бок {2:0.0} м/с, промах по расчёту {3:0} м, остановка через {4:0} с",
                plan.Time - now, plan.DeltaV.Length, plan.Normal, plan.Miss, plan.StopAt - now);
            switch (Plane.Way)
            {
                case PlaneWay.Direct:
                    return deorbit;
                case PlaneWay.Wait:
                    return string.Format(CultureInfo.InvariantCulture, "точка сама подойдёт к плоскости, поворот стоил бы {0:0.0} м/с; {1}",
                        Plane.Saved, deorbit);
                case PlaneWay.Turn:
                    return string.Format(CultureInfo.InvariantCulture, "поворот плоскости {0:0.0}° за {1:0.0} м/с через {2:0} с, потом {3}",
                        Plane.Angle, Plane.Cost, Plane.Time - now, deorbit);
                case PlaneWay.TooDear:
                    return string.Format(CultureInfo.InvariantCulture,
                        "поворот не по карману: от {0:0.0} м/с, сход и торможение {1:0} м/с, точка в плоскости {2}", Plane.Cost, Plane.Landing,
                        double.IsNaN(Plane.NextPass)
                            ? "никогда"
                            : string.Format(CultureInfo.InvariantCulture, "через {0:0} с", Plane.NextPass - now));
                default:
                    return string.Format(CultureInfo.InvariantCulture,
                        "сход не нашёлся и с поворотом: {0}; путь {1}, дуга {2:0.0}°, сход {3:0} м/с, торможение {4:0} м/с, вариантов {5}, проверено {6}, остаётся {7:0} м/с",
                        Plane.Why, Plane.PathLands ? "садится" : "не садится", Plane.PathArc * 180.0 / Math.PI, Plane.PathRetro, Plane.PathBrake,
                        Plane.Options, Plane.Tried, Plane.Spare);
            }
        }

        /// <summary>Сколько Δv у аппарата по расчёту игры, м/с; не досчитала или ноль - бесконечность: отказывать не по чему.</summary>
        private double DeltaVLeft()
        {
            VesselDeltaV data = _vessel.VesselDeltaV;
            double total = data != null && data.IsReady ? data.TotalDeltaVActual : 0.0;
            return total > 0.0 ? total : double.PositiveInfinity;
        }

        /// <summary>
        /// Поправка после узла: промах по расчёту больше <see cref="PointTolerance"/>,
        /// до торможения не меньше <see cref="CorrectionStop"/> и поправок было
        /// меньше <see cref="MaxCorrections"/> - узел поправки
        /// (<see cref="PointLanding.Correction"/>) через <see cref="NodeLead"/>;
        /// иначе - снижение. С воздухом - другие пороги, узел - за
        /// <see cref="EntryLead"/> до входа, а цель - за прицелом. <c>null</c> - пошло, иначе ключ
        /// строки исполнителя.
        /// </summary>
        private string Correct()
        {
            Current = Phase.Coast;
            Correcting = false;
            // Сход с боком повернул путь: рельеф перед точкой - по настоящей орбите, а не по той, что была до схода.
            LookBefore();
            double now = Planetarium.GetUniversalTime();
            double at = now + NodeLead;
            Vec3 axis = Axis();
            double rate = Rate();
            Lander lander = LanderNow();
            LandingAir air = AirNow();
            if (air != null)
            {
                LandingSpot coming = PointLanding.Predict(NodePlanner.Shape(_vessel.orbit, now), now, now, axis, rate,
                    _body.Radius, lander, Ground(), air);
                if (coming.Lands && coming.EntryAt - EntryLead > at)
                {
                    at = coming.EntryAt - EntryLead;
                }
            }
            OrbitShape shape = NodePlanner.Shape(_vessel.orbit, at);
            // Цель - в осях тела на момент поправки: за это время оно повернётся.
            Vec3 target = PointLanding.Rotate(TargetAxes(), axis, rate * (at - now));
            LandingSpot spot = PointLanding.Predict(shape, at, at, axis, rate, _body.Radius, lander, Ground(), air);
            if (air != null && spot.Lands)
            {
                target = PointLanding.Ahead(target, spot.Heading, _ahead / _body.Radius);
            }
            double miss, left;
            Vec3 dv = PointLanding.Correction(shape, axis, rate, _body.Radius, lander, Ground(), target, out miss, out left, air);
            PointMiss = miss;
            bool late = !spot.Lands
                        || (air != null ? spot.EntryAt - at < EntryMin : spot.BrakeAt - at < CorrectionStop);
            bool none = double.IsNaN(miss) || miss < (air != null ? AirTolerance : PointTolerance) || late
                        || _corrections >= MaxCorrections || dv.Length < PointLanding.LeastCorrection;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] посадка в точку: промах по расчёту {0:0} м, торможение через {1:0} с{2}", miss,
                spot.BrakeAt - now,
                none
                    ? " - поправок не нужно или поздно"
                    : string.Format(CultureInfo.InvariantCulture, " - поправка {0:0.00} м/с через {1:0} с, после неё {2:0} м",
                        dv.Length, at - now, left)));
            if (none)
            {
                return null;
            }
            _corrections++;
            return PlaceNode(at, dv, true);
        }

        /// <summary>Узел в <paramref name="time"/> с импульсом <paramref name="dv"/> (оси орбит игры) - и исполнителю.</summary>
        private string PlaceNode(double time, Vec3 dv, bool correction)
        {
            Vec3 r, v;
            NodePlanner.StateOf(_vessel.orbit)(time, out r, out v);
            NodePlanner.RemoveAll(_vessel);
            NodePlanner.Place(_vessel, new List<NodePlan> { new NodePlan(time, r, v, dv) });
            _executor.AllowSurface = true;
            string error = _executor.Start();
            _executor.AllowSurface = false;
            if (error != null)
            {
                NodePlanner.RemoveAll(_vessel);
                return error;
            }
            Correcting = correction;
            Current = Phase.Node;
            return null;
        }

        /// <summary>Узел исполняется - ждать; выполнен - дальше поправка или снижение, после поворота - сход; нет - стоп с причиной.</summary>
        private void UpdateNode()
        {
            if (_executor.Running)
            {
                return;
            }
            if (!_executor.Done)
            {
                ExecError = _executor.Outcome;
                ExecRemaining = _executor.Remaining;
                Finish("lndPointExec");
                return;
            }
            bool turned = Turning;
            Turning = false;
            string error = turned ? PointPlane() : Correct();
            if (error != null)
            {
                // Отказ после поворота - со своей надписью: узел-то выполнен.
                ExecError = error;
                Finish(error.StartsWith("lndPoint", StringComparison.Ordinal) ? error : "lndPointExec");
            }
        }

        /// <summary>Ось вращения тела на север - в осях орбит игры, как у <see cref="NodePlanner.North"/>.</summary>
        private Vec3 Axis()
        {
            return NodePlanner.North(_vessel.orbit);
        }

        /// <summary>Угловая скорость тела, рад/с.</summary>
        private double Rate()
        {
            return _body.rotates && Math.Abs(_body.rotationPeriod) > 0.0 ? 2.0 * Math.PI / _body.rotationPeriod : 0.0;
        }

        /// <summary>
        /// Точка цели не на аппарате у цели (2026-12-08, <see cref="PointLanding.Aside"/>): сдвигает
        /// <see cref="_settings"/> назад по ходу орбиты <paramref name="shape"/>, если рядом с точкой стоит
        /// аппарат или флаг, и пересчитывает высоту площадки. Поля окна остаются как были.
        /// </summary>
        private void Aside(OrbitShape shape)
        {
            Vector3d site = TargetWorld();
            var others = new List<Vec3>();
            var reaches = new List<double>();
            foreach (Vessel other in FlightGlobals.Vessels)
            {
                if (other == null || other == _vessel || other.mainBody != _body
                    || !(other.LandedOrSplashed || other.situation == Vessel.Situations.PRELAUNCH))
                {
                    continue;
                }
                Vector3d at = _body.GetWorldSurfacePosition(other.latitude, other.longitude, other.altitude);
                if ((at - site).magnitude > PointLanding.AsideMost + 500.0)
                {
                    continue;
                }
                Vector3d w = at - _body.position;
                others.Add(new Vec3(w.x, w.z, w.y));
                reaches.Add(RendezvousPilot.Reach(other));
            }
            if (others.Count == 0)
            {
                return;
            }
            Vec3 axes = TargetAxes();
            Vec3 heading = Vec3.Cross(shape.Normal, axes);
            double own = RendezvousPilot.Reach(_vessel);
            double shift;
            Vec3 point = PointLanding.Aside(axes, heading, others.ToArray(), reaches.ToArray(), own, out shift);
            if (shift == 0.0)
            {
                return;
            }
            if (double.IsNaN(shift))
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] посадка в точку: у цели {0} аппаратов, свободного места за {1:0} м назад по ходу нет - точка прежняя",
                    others.Count, PointLanding.AsideMost));
                return;
            }
            Vector3d world = _body.position + new Vector3d(point.X, point.Z, point.Y);
            double latitude = _body.GetLatitude(world, false), longitude = _body.GetLongitude(world, false);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] посадка в точку: у цели аппаратов {0}, точка сдвинута назад по ходу на {1:0} м: {2:0.0000}°, {3:0.0000}° вместо "
                + "{4:0.0000}°, {5:0.0000}° (зазор {6:0} м, свой размах {7:0.0} м)",
                others.Count, shift, latitude, longitude, _settings.Latitude, _settings.Longitude, PointLanding.AsideGap, own));
            _settings.Latitude = latitude;
            _settings.Longitude = longitude;
            _siteHeight = _body.TerrainAltitude(latitude, longitude, !_body.ocean);
        }

        /// <summary>Площадка цели в осях орбит игры - мировые с перестановкой xzy, как у <c>Orbit.getPositionAtUT</c>.</summary>
        private Vec3 TargetAxes()
        {
            Vector3d w = TargetWorld() - _body.position;
            return new Vec3(w.x, w.z, w.y);
        }

        /// <summary>Рельеф перед точкой по ходу орбиты - для расчёта без атмосферы; иначе уровень площадки.</summary>
        private void LookBefore()
        {
            _top = _siteHeight;
            if (!_settings.ToPoint || _body.atmosphere)
            {
                return;
            }
            Vector3d radial = _vessel.CoMD - _body.position;
            Vector3d up = (TargetWorld() - _body.position).normalized;
            Vector3d forward = Vector3d.Cross(Vector3d.Cross(radial, _vessel.obt_velocity), up).normalized;
            _top = Descent.ApproachTop(_siteHeight, back =>
            {
                double angle = back / _body.Radius;
                Vector3d point = _body.position + (up * Math.Cos(angle) - forward * Math.Sin(angle)) * _body.Radius;
                return _body.TerrainAltitude(_body.GetLatitude(point, false), _body.GetLongitude(point, false), !_body.ocean);
            });
            // Уже ниже этого уровня - подниматься над ним нечем: рельеф по пути торможение видит и так.
            if (_vessel.altitude < _top)
            {
                _top = _siteHeight;
            }
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] посадка в точку: площадка {0:0} м, рельеф перед ней до {1:0} м - скорость гашу над ним",
                _siteHeight, _top));
        }

        /// <summary>Площадка цели в мировых осях.</summary>
        private Vector3d TargetWorld()
        {
            return _body.GetWorldSurfacePosition(_settings.Latitude, _settings.Longitude, _siteHeight);
        }

        /// <summary>Высота центра масс при касании площадки, м над уровнем моря.</summary>
        private double Ground()
        {
            return Math.Max(_siteHeight, _top) + _bottom;
        }

        /// <summary>
        /// Аппарат для расчёта места: работающие двигатели или те, что включит ступень. Тяга - в
        /// пустоте, а с воздухом - у площадки: удельный импульс у неё тот, по которому считать расход.
        /// </summary>
        private Lander LanderNow()
        {
            double pressure = _atmosphere != null ? _body.GetPressure(Math.Max(0.0, _siteHeight)) * KpaToAtmospheres : 0.0;
            double isp;
            double thrust = SurfaceThrust(pressure, out isp);
            return Craft(thrust, _vessel.totalMass, isp, 0.0);
        }

        /// <summary>Воздух для расчёта места - с нынешней массой; без него <c>null</c>.</summary>
        private LandingAir AirNow()
        {
            if (_atmosphere == null)
            {
                return null;
            }
            _atmosphere.Mass = _vessel.totalMass;
            return _atmosphere.Air;
        }

        private double ThrustAt(double pressure)
        {
            double isp;
            return SurfaceThrust(pressure, out isp);
        }

        /// <summary>От аппарата до площадки цели по горизонтали, мировые оси.</summary>
        private Vector3d PointOffset(Vector3d up)
        {
            Vector3d offset = TargetWorld() - _vessel.CoMD;
            return offset - up * Vector3d.Dot(offset, up);
        }

        /// <summary>
        /// Остановить по кнопке: тяга ноль, SAS держит нынешнее положение. В
        /// точку - и исполнитель узла останавливается, узлы посадки снимаются.
        /// </summary>
        public void Stop()
        {
            if (Current == Phase.Node && _executor.Running)
            {
                _executor.Stop();
            }
            if (_settings != null && _settings.ToPoint && _vessel != null && _vessel == FlightGlobals.ActiveVessel)
            {
                NodePlanner.RemoveAll(_vessel);
            }
            // Уже сели: останавливается только выравнивание.
            Finish(Current == Phase.Level ? _landedOutcome : "lndStopped");
        }

        /// <summary>
        /// Смена сцены: аппарата больше нет - отцепиться и забыть итог, и у стоящего автопилота
        /// тоже (2026-11-03, как у <see cref="ManeuverExecutor.Abandon"/>).
        /// </summary>
        public void Abandon()
        {
            if (Current != Phase.Idle)
            {
                Detach();
                _vessel = null;
                Current = Phase.Idle;
                _levelRcs = false;
            }
            ClearOutcome();
        }

        /// <summary>Забыть итог прошлой посадки.</summary>
        public void ClearOutcome()
        {
            if (Current == Phase.Idle)
            {
                Outcome = null;
            }
        }

        private bool Lost()
        {
            return !HighLogic.LoadedSceneIsFlight || _vessel == null || FlightGlobals.ActiveVessel != _vessel
                || _vessel.mainBody != _body;
        }

        private static bool HasRcs(Vessel vessel)
        {
            foreach (ModuleRCS rcs in vessel.FindPartModulesImplementing<ModuleRCS>())
            {
                if (rcs.isEnabled && rcs.rcsEnabled && !rcs.flameout)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Касание на суше (2026-12-10, <see cref="LandingLevel"/>): тяга ноль, SAS держит, как раньше, а посадка
        /// кончается не сразу - несколько секунд смотрим крен.
        /// </summary>
        private void StartLevel(string outcome)
        {
            _landedOutcome = outcome;
            _level = new LandingLevel();
            _levelRcs = false;
            _levelEnd = null;
            _levelLogged = false;
            // Запас на случай, когда шагов физики с вводом нет: аппарат неуправляем.
            _levelUntil = Planetarium.GetUniversalTime() + LandingLevel.Watch + LandingLevel.MaxHold + 2.0;
            _recordAt = 0.0;
            Current = Phase.Level;
            _vessel.OnFlyByWire -= Drive;
            _throttle = 0f;
            _want = 0.0;
            FlightInputHandler.state.mainThrottle = 0f;
            _vessel.ctrlState.mainThrottle = 0f;
            StopWarp();
            _hold.Reset();
            HoldSas();
        }

        private void UpdateLevel()
        {
            string why = _levelEnd;
            if (Lost())
            {
                why = "аппарат сменился";
            }
            else if (_vessel.packed)
            {
                why = "ускорение времени";
            }
            else if (why == null && Planetarium.GetUniversalTime() > _levelUntil)
            {
                why = "вышел срок";
            }
            if (why == null)
            {
                return;
            }
            if (_level.Leveling)
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] посадка: выравнивание окончено ({0}) через {1:0.0} с, крен {2:0.0}°, наибольший был {3:0.0}°",
                    why, _level.Held, Lean, _level.Peak));
            }
            else
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] посадка: RCS не понадобился ({0}), наибольший крен {1:0.0}°", why, _level.Peak));
            }
            Finish(_landedOutcome);
        }

        /// <summary>
        /// Шаг физики после касания: крен, а дошёл до порога - RCS и свой регулятор носом к вертикали. SAS на это
        /// время выключен: удержание сбрасывает цель, когда ему кажется, что оно уже на ней (KSP-PLUGIN-LESSONS.md).
        /// Игрок взялся за управление - дальше он.
        /// </summary>
        private void Level(FlightCtrlState state)
        {
            if (_levelEnd != null)
            {
                return;
            }
            Vector3d up = (_vessel.CoMD - _body.position).normalized;
            Vector3d nose = _vessel.ReferenceTransform.up;
            Vector3d ground = _vessel.terrainNormal;
            Lean = LandingLevel.Lean(Vector3d.Angle(nose, up),
                ground.sqrMagnitude > 0.5 ? Vector3d.Angle(nose, ground) : double.NaN);
            Vector3d spin = _vessel.angularVelocityD;
            double rate = Math.Sqrt(spin.x * spin.x + spin.z * spin.z) * 180.0 / Math.PI;
            Record(rate);

            FlightCtrlState input = FlightInputHandler.state;
            if (input.mainThrottle > 0.01f || Math.Abs(input.pitch - input.pitchTrim) >= 0.1f
                || Math.Abs(input.yaw - input.yawTrim) >= 0.1f || Math.Abs(input.roll - input.rollTrim) >= 0.1f)
            {
                _levelEnd = "управление у игрока";
                return;
            }
            if (_level.Leveling && _vessel.ActionGroups[KSPActionGroup.SAS])
            {
                _levelEnd = "включён SAS";
                return;
            }
            if (_levelRcs && !_vessel.ActionGroups[KSPActionGroup.RCS])
            {
                _levelRcs = false;
                _levelEnd = "RCS выключен";
                return;
            }

            LandingLevel.Step step = _level.Next(TimeWarp.fixedDeltaTime, Lean, rate);
            if (step == LandingLevel.Step.End)
            {
                _levelEnd = _level.Leveling && Lean >= LandingLevel.Done ? "дольше нельзя" : "ровно";
                return;
            }
            if (step != LandingLevel.Step.Level)
            {
                return;
            }
            if (!_levelLogged)
            {
                _levelLogged = true;
                _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
                _levelRcs = !_vessel.ActionGroups[KSPActionGroup.RCS];
                if (_levelRcs)
                {
                    _vessel.ActionGroups.SetGroup(KSPActionGroup.RCS, true);
                }
                _hold.Reset();
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] посадка: крен {0:0.0}° после касания - выравниваю, RCS {1}",
                    Lean, _levelRcs ? "включён" : "уже был включён"));
            }
            Vector3d belly = Quaternion.FromToRotation(nose, up) * _vessel.ReferenceTransform.forward;
            _hold.Drive(_vessel, V(up), V(belly), state);
        }

        /// <summary>Строка после касания раз в секунду, с отладкой: крен, вращение поперёк носа, идёт ли выравнивание.</summary>
        private void Record(double rate)
        {
            double now = Planetarium.GetUniversalTime();
            if (now < _recordAt || !DebugMode.On)
            {
                return;
            }
            _recordAt = now + RecordStep;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] посадка касание: крен {0:0.0}°, вращение {1:0.0}°/с, выравнивание {2:0.0} с, RCS {3}",
                Lean, rate, _level.Held, _vessel.ActionGroups[KSPActionGroup.RCS] ? "вкл" : "выкл"));
        }

        /// <summary>SAS держит там, где аппарат сейчас, а не крутится к последней цели.</summary>
        private void HoldSas()
        {
            if (_vessel.Autopilot != null && _vessel.Autopilot.SAS != null && _vessel.ReferenceTransform != null
                && _vessel.Autopilot.CanSetMode(VesselAutopilot.AutopilotMode.StabilityAssist))
            {
                _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, true);
                _vessel.Autopilot.SetMode(VesselAutopilot.AutopilotMode.StabilityAssist);
                _vessel.Autopilot.SAS.LockRotation(_vessel.ReferenceTransform.rotation);
                _vessel.Autopilot.SAS.SetTargetOrientation(_vessel.ReferenceTransform.up, false);
            }
        }

        /// <summary>Каждый кадр: касание, фазы, ускорение времени, опоры, парашюты, ступени.</summary>
        public void Update()
        {
            if (Current == Phase.Idle)
            {
                return;
            }
            if (Current == Phase.Level)
            {
                UpdateLevel();
                return;
            }
            if (Lost())
            {
                if (Current == Phase.Node && _executor.Running)
                {
                    _executor.Stop();
                }
                Finish("lndLost");
                return;
            }
            if (_vessel.LandedOrSplashed)
            {
                TouchdownSpeed = _lastSpeed;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] посадка: касание на {0:0.0} м/с, вбок {1:0.0} м/с, нос от вертикали {2:0}°",
                    _lastSpeed, _lastSide, _lastLean));
                if (_settings.ToPoint)
                {
                    Vector3d up = (_vessel.CoMD - _body.position).normalized;
                    PointDistance = PointOffset(up).magnitude;
                }
                string landed = _settings.ToPoint ? "lndDonePoint" : "lndDone";
                // Удар посреди узла - исполнитель ещё ведёт аппарат; на воде выравнивать нечего.
                if (Current != Phase.Node && !_vessel.Splashed && HasRcs(_vessel))
                {
                    StartLevel(landed);
                }
                else
                {
                    Finish(landed);
                }
                return;
            }

            // Узел схода или поправки исполняет «Выполнить манёвр»: тягой и SAS правит он.
            if (Current == Phase.Node)
            {
                UpdateNode();
                return;
            }

            // SAS выключен, пока идёт посадка: его могли включить, а ось ведёт регулятор.
            if (_vessel.ActionGroups[KSPActionGroup.SAS])
            {
                _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            }

            // Ускорение кончилось: сперва успокоиться, потом доворачивать (Steer).
            if (_wasPacked && !_vessel.packed)
            {
                _settleUntil = Planetarium.GetUniversalTime() + SettleTime;
                _hold.Reset();
            }
            _wasPacked = _vessel.packed;

            if (Time.realtimeSinceStartup - _enginesAt > 1f)
            {
                double ignoredThrust, ignoredIsp;
                AutoStaging.Engines(_vessel, _engines, out ignoredThrust, out ignoredIsp);
                Pending(_vessel, _pending);
                ThrustReference.Take(this, _vessel);
                _enginesAt = Time.realtimeSinceStartup;
                double quiet = _hold.QuietAccel(_vessel);
                if (!double.IsNaN(quiet))
                {
                    _quiet = quiet;
                }
                if (_atmosphere != null)
                {
                    _atmosphere.Engines(ThrustAt);
                    if (_vessel.parts.Count != _partCount)
                    {
                        _atmosphere.Measure(_vessel);
                        _partCount = _vessel.parts.Count;
                    }
                }
            }

            Periapsis = _vessel.orbit.PeA;
            switch (Current)
            {
                case Phase.Deorbit:
                    // По тому же числу, что гасит тягу (DeorbitBurn): иначе тяга уже ноль, а фаза ждёт перицентр (2026-11-04).
                    if (_deorbitLeft <= 0.0)
                    {
                        Current = Phase.Coast;
                        _want = 0.0;
                        Debug.Log(string.Format(CultureInfo.InvariantCulture,
                            "[KerbNavigator] посадка: сход окончен, перицентр {0:0} м, цель {1:0} м, с начала посадки {2:0.0} с",
                            Periapsis, _deorbitTarget, Planetarium.GetUniversalTime() - _startedAt));
                    }
                    break;

                case Phase.Coast:
                    Warp();
                    UpdateBrakeAt();
                    if (_brakeWant > 0.0 && HasEngines())
                    {
                        Current = Phase.Brake;
                        StopWarp();
                        LogBrake();
                    }
                    else if (TrimDue() && HasEngines())
                    {
                        Current = Phase.Trim;
                        StopWarp();
                        Debug.Log(string.Format(CultureInfo.InvariantCulture,
                            "[KerbNavigator] посадка в точку: поправка тягой на высоте {0:0} м: дальше цели {1:0} м, вбок {2:0} м, "
                            + "{3:0.0} м/с; замер к расчёту {4:0.000}", _vessel.altitude, _trim.Long, _trim.Side, _trim.DeltaV,
                            _atmosphere.Scale));
                    }
                    break;

                case Phase.Trim:
                    if (_brakeWant > 0.0)
                    {
                        Current = Phase.Brake;
                        LogBrake();
                    }
                    else if (!TrimDue())
                    {
                        Current = Phase.Coast;
                        _want = 0.0;
                        Debug.Log(string.Format(CultureInfo.InvariantCulture,
                            "[KerbNavigator] посадка в точку: поправка тягой окончена на высоте {0:0} м: дальше цели {1:0} м, вбок {2:0} м",
                            _vessel.altitude, _trim.Long, _trim.Side));
                    }
                    break;

                case Phase.Brake:
                    if (Descent.BrakeOver(Speed, Horizontal, Height, _reserve))
                    {
                        Current = Phase.Final;
                        _bottom = Bottom(_vessel);
                        Debug.Log(string.Format(CultureInfo.InvariantCulture,
                            "[KerbNavigator] посадка: плавный спуск с {0:0} м над рельефом, вниз {1:0.0} м/с, вбок {2:0.0} м/с, "
                            + "нос от вертикали {3:0}°, встанет за {4:0.0} с",
                            Height, -Vertical, Horizontal, NoseFromUp(),
                            AttitudeRegulator.TurnTime(NoseFromUp() * Math.PI / 180.0, _quiet)));
                        if (_settings.ToPoint)
                        {
                            Vector3d up = (_vessel.CoMD - _body.position).normalized;
                            PointDistance = PointOffset(up).magnitude;
                            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                                "[KerbNavigator] посадка в точку: до цели {0:0} м - сажусь здесь", PointDistance));
                        }
                    }
                    break;
            }

            if (_settings.Gear && !GearOut && Current != Phase.Deorbit
                && (Current == Phase.Final || Height < GearHeight))
            {
                _vessel.ActionGroups.SetGroup(KSPActionGroup.Gear, true);
                GearOut = true;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] посадка: опоры на высоте {0:0} м над рельефом", Height));
            }
            if (_settings.Chutes && Current != Phase.Deorbit && InAtmosphere
                && (_atmosphere == null || Height < ChuteHeight)
                && Time.realtimeSinceStartup - _chutesAt > ChuteEvery)
            {
                _chutesAt = Time.realtimeSinceStartup;
                if (ArmChutes(_vessel) && !ChutesArmed)
                {
                    ChutesArmed = true;
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "[KerbNavigator] посадка: парашюты взведены на высоте {0:0} м", _vessel.altitude));
                }
            }

            if (_settings.AutoStage && Current != Phase.Coast)
            {
                bool staged;
                string stop = _stages.Check(_vessel, _engines, _throttle, out staged);
                if (stop != null)
                {
                    Finish(LandingKey(stop));
                    return;
                }
                if (staged)
                {
                    // Двигатели новой ступени - с нуля тяги, а не ударом.
                    _throttle = 0f;
                    _enginesAt = -100f;
                }
            }

            if (_vessel == FlightGlobals.ActiveVessel)
            {
                FlightInputHandler.state.mainThrottle = _throttle;
            }
        }

        private void LogBrake()
        {
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] посадка: торможение на высоте {0:0} м над рельефом, скорость {1:0.0} м/с, "
                + "запас у остановки {2:0} м из нужных {3:0} м, нос от нужного {4:0}°, разворот {5:0.00} °/с²",
                Height, Speed, Clearance, _reserve, _noseOff, _quiet * 180.0 / Math.PI));
            if (_settings.ToPoint && !_body.atmosphere)
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] посадка в точку: до цели вдоль хода {0:0} м, путь торможения расчётной тягой {1:0} м",
                    _range, _brakeDistance));
            }
        }

        /// <summary>Как далеко нос от вертикали, °.</summary>
        private double NoseFromUp()
        {
            return Vector3d.Angle(_vessel.ReferenceTransform.up, (_vessel.CoMD - _body.position).normalized);
        }

        /// <summary>
        /// Шаг физики: где аппарат, куда смотреть и какую тягу дать. Ось ведёт
        /// регулятор, как у взлёта (<see cref="AttitudeHold"/>): нос - кратчайшим путём
        /// от нынешнего, нужный «низ» - нынешний после этого поворота, поэтому
        /// крен ему не задаётся, а вращение вокруг оси гасится.
        /// </summary>
        private void Steer(FlightCtrlState state)
        {
            // Узел исполняет «Выполнить манёвр» - SAS ведёт он.
            if (Current == Phase.Idle || Current == Phase.Node || _vessel == null || _vessel.ReferenceTransform == null)
            {
                return;
            }
            if (Current == Phase.Level)
            {
                Level(state);
                return;
            }

            Vector3d com = _vessel.CoMD;
            Vector3d radial = com - _body.position;
            Vector3d up = radial.normalized;
            Vector3d surface = _vessel.srf_velocity;
            double vertical = Vector3d.Dot(surface, up);
            Vector3d horizontal = surface - up * vertical;
            double speed = surface.magnitude;
            double terrain = TerrainBelow();
            Height = _vessel.altitude - terrain - _bottom;
            Speed = speed;
            Vertical = vertical;
            Horizontal = horizontal.magnitude;
            if (!_vessel.LandedOrSplashed)
            {
                // Скорость до касания: в шаге касания она уже погашена ударом.
                _lastSpeed = speed;
                _lastSide = Horizontal;
                _lastLean = NoseFromUp();
            }

            double mass = _vessel.totalMass;
            double pressure = _body.atmosphere ? _body.GetPressure(Math.Max(0.0, terrain)) * KpaToAtmospheres : 0.0;
            double isp;
            double thrust = SurfaceThrust(pressure, out isp);
            double accel = mass > 0.0 ? thrust / mass : 0.0;
            double gravity = _body.gravParameter / radial.sqrMagnitude;
            Vector3d nose = _vessel.ReferenceTransform.up;
            MeasureDrag(surface, speed);
            if (_atmosphere != null)
            {
                _atmosphere.Mass = mass;
            }

            Vector3d desired;
            switch (Current)
            {
                case Phase.Deorbit:
                    desired = DeorbitBurn(radial, nose);
                    break;

                case Phase.Final:
                {
                    Vec3 direction;
                    double dragUp = _density != null ? _dragK * Density(_vessel.altitude) * speed * -vertical : 0.0;
                    // 2027-01-01, просьба автора: в точку без атмосферы - подойти к ней в спуске, а над ней - отвесно.
                    Vector3d drift = horizontal;
                    // Чем поворачивать сейчас: тяга добавляет подвес, без неё - маховики и RCS.
                    double turn = Math.Max(_quiet, Math.Min(_hold.Accel.X, _hold.Accel.Z));
                    double height = Height;
                    if (Aimed)
                    {
                        Vector3d offset = PointOffset(up);
                        PointDistance = offset.magnitude;
                        drift -= W(Descent.Approach(V(offset), Height, turn));
                        if (PointDistance > Descent.ApproachDone && PointDistance <= Descent.ApproachRange
                            && Height < 2.0 * Descent.HoldHeight && _held < Descent.HoldTime)
                        {
                            _held += TimeWarp.fixedDeltaTime;
                            height = Math.Max(0.0, height - Descent.HoldHeight);
                        }
                    }
                    _want = Descent.Final(height, vertical, V(drift), V(up), V(nose), gravity, dragUp, accel,
                        _settings.Touchdown, Height, turn, _throttle * accel, out direction);
                    desired = W(direction);
                    // Нос далеко от нужного: тяга ушла бы вбок (Descent.NoseShare).
                    _want *= Descent.NoseShare(Vector3d.Angle(nose, desired), _quiet);
                    break;
                }

                default:
                {
                    // Снижение и торможение: нос против скорости; вверх - пока почти отвесно поднимаемся.
                    bool falling = vertical < 0.0 && speed > 1.0;
                    bool rising = vertical > 0.0 && Horizontal < vertical;
                    desired = speed > 1.0 && !rising ? -surface / speed : up;
                    double now = Planetarium.GetUniversalTime();
                    if (!falling || thrust <= 0.0 || !CanBrake())
                    {
                        _brakeWant = 0.0;
                    }
                    else if (now - _predictedAt >= PredictEvery)
                    {
                        _predictedAt = now;
                        // Нос ещё не лёг, как после ручного ускорения: столько секунд тяги не будет.
                        double late = Descent.Late(Vector3d.Angle(nose, desired) * Math.PI / 180.0,
                            BrakeAngle * Math.PI / 180.0, _quiet);
                        if (AirBraking)
                        {
                            PredictInAir(now, vertical, horizontal, up, thrust, isp, mass, late);
                        }
                        else
                        {
                            Predict(vertical, horizontal, up, thrust, isp, mass, late);
                        }
                    }
                    UpdateTrim(now);
                    if (Current == Phase.Trim && _trim.Due)
                    {
                        desired = Axes(_trim.Direction);
                        _want = Math.Min(1.0, accel > 0.0 ? _trim.DeltaV / (accel * TrimTime) : 1.0)
                                * Burn.AngleShare(Vector3d.Angle(nose, desired), BurnAngle, DriftAngle);
                        break;
                    }
                    if (Current == Phase.Brake && falling && AirBraking && _stop.Clearance >= 0.0)
                    {
                        // Запас есть - наклонить тягу к цели; нет - прямо против потока.
                        Vec3 target = TargetAxes();
                        desired = Axes(PointLanding.BrakeDirection(Axes(surface), _stop, _stopPoint, _body.Radius,
                            target / target.Length, Axis(), Rate(), accel));
                    }
                    if (Current == Phase.Brake && falling && Aimed)
                    {
                        desired = SteerToPoint(desired, horizontal, up, accel);
                    }
                    _want = Current == Phase.Brake && falling
                        ? Burn.AngleShare(Vector3d.Angle(nose, desired), BrakeAngle, BrakeDrift)
                          * Descent.BrakeShare(_brakeWant, speed, accel)
                        : 0.0;
                    _noseOff = Vector3d.Angle(nose, desired);
                    // Только что из ускорения, а до торможения есть время: сперва успокоиться.
                    if (Current == Phase.Coast && now < _settleUntil)
                    {
                        desired = nose;
                    }
                    break;
                }
            }

            if (_vessel.LandedOrSplashed)
            {
                _hold.Reset();
            }
            else
            {
                Vector3d belly = Quaternion.FromToRotation(nose, desired) * _vessel.ReferenceTransform.forward;
                _hold.Drive(_vessel, V(desired), V(belly), state);
            }
            Record(up, desired);
        }

        /// <summary>
        /// Строка в журнал раз в секунду игрового времени, с отладкой: t - с начала посадки, с;
        /// h - высота над рельефом, м; v, вниз, вбок - скорости, м/с; наклон - нос от
        /// вертикали, °; к_цели - нос от нужного, °; рычаг - нужная и нынешняя доля тяги,
        /// торм - доля по запасу; запас и нужно - запас у остановки и нужный, м; разворот -
        /// ускорение вращения без тяги, °/с²; ε, доля, ω - как у взлёта, по осям
        /// тангаж/крен/рыскание: наибольшее ускорение вращения, °/с², доля момента, скорость
        /// вращения, °/с; масса, т; тяга, кН; перицентр, м; импульс - сколько его ещё нужно на
        /// сходе, м/с (2026-11-04: застревание у Дюны пришлось восстанавливать по снимку).
        /// </summary>
        private void Record(Vector3d up, Vector3d desired)
        {
            double now = Planetarium.GetUniversalTime();
            if (now < _recordAt || !DebugMode.On)
            {
                return;
            }
            _recordAt = now + RecordStep;

            const double deg = 180.0 / Math.PI;
            Vector3d nose = _vessel.ReferenceTransform.up;
            Vector3d rate = _vessel.angularVelocityD;
            var values = new object[]
            {
                now - _startedAt, Current, Height, Speed, -Vertical, Horizontal,
                Vector3d.Angle(nose, up), Vector3d.Angle(nose, desired),
                _want, _throttle, _brakeWant, Clearance, _reserve, _quiet * deg,
                _hold.Accel.X * deg, _hold.Accel.Y * deg, _hold.Accel.Z * deg,
                _hold.Demand.X, _hold.Demand.Y, _hold.Demand.Z,
                rate.x * deg, rate.y * deg, rate.z * deg,
                _vessel.totalMass, AutoStaging.Thrust(_engines), Periapsis, Current == Phase.Deorbit ? _deorbitLeft : 0.0,
            };
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] посадка: t={0:0.0} {1} h={2:0} v={3:0.0} вниз={4:0.0} вбок={5:0.0} наклон={6:0.0} к_цели={7:0.0} "
                + "рычаг={8:0.00}/{9:0.00} торм={10:0.00} запас={11:0} нужно={12:0} разворот={13:0.00} "
                + "ε={14:0.00}/{15:0.00}/{16:0.00} доля={17:0.00}/{18:0.00}/{19:0.00} ω={20:0.00}/{21:0.00}/{22:0.00} "
                + "масса={23:0.0} тяга={24:0} перицентр={25:0} импульс={26:0.000}", values));
        }

        /// <summary>
        /// Тормозить двигателями можно: у тела без атмосферы - всегда; с ней -
        /// в атмосфере и когда сопротивление замерено, а без замера - только
        /// низко, в нижней четверти атмосферы.
        /// </summary>
        private bool CanBrake()
        {
            if (!_body.atmosphere)
            {
                return true;
            }
            return InAtmosphere && (_dragReady || _vessel.altitude < LowInAtmosphere * _body.atmosphereDepth);
        }

        /// <summary>
        /// Сход: горизонтальный импульс до перицентра схода (<see cref="Descent.DeorbitLeft"/>),
        /// тяга - как у исполнителя узла. Работающих двигателей нет - рычаг вверх,
        /// когда ось легла, чтобы ступень включилась.
        /// </summary>
        private Vector3d DeorbitBurn(Vector3d radial, Vector3d nose)
        {
            Vector3d velocity = _vessel.obt_velocity;
            Vector3d up = radial.normalized;
            Vector3d horizontal = velocity - up * Vector3d.Dot(velocity, up);
            Vec3 dv;
            _deorbitLeft = Descent.DeorbitLeft(V(radial), V(velocity), _body.gravParameter, _body.Radius + _deorbitTarget, out dv);
            if (_deorbitLeft <= 0.0)
            {
                // Импульс выполнен - дальше не тормозить; Update сменит фазу.
                _want = 0.0;
                return horizontal.magnitude > 1e-3 ? -horizontal.normalized : nose;
            }

            Vector3d desired = W(dv).normalized;
            double angle = Vector3d.Angle(nose, desired);
            double maxThrust = AutoStaging.MaxThrust(_engines);
            double mass = _vessel.totalMass;
            _want = maxThrust > 0.0 && mass > 0.0
                ? Burn.Throttle(_deorbitLeft, maxThrust / mass) * Burn.AngleShare(angle, BurnAngle, DriftAngle)
                : (angle < BurnAngle ? 1.0 : 0.0);
            return desired;
        }

        /// <summary>
        /// Расчёт торможения из нынешнего состояния: рельеф - по пути вдоль
        /// горизонтальной скорости, сопротивление - по замеру, тяга - у
        /// поверхности. Итог - тяга торможения и запас.
        /// </summary>
        /// <param name="late">Через сколько секунд нос ляжет и пойдёт тяга: без неё уходит вертикальная скорость за это время.</param>
        private void Predict(double vertical, Vector3d horizontal, Vector3d up, double thrust, double isp, double mass, double late)
        {
            double speed = horizontal.magnitude;
            bool sideways = speed > 0.1;
            Vector3d along = sideways ? horizontal / speed : Vector3d.zero;
            double here = TerrainBelow();
            Func<double, double> terrain = x => sideways && x > 0.0 ? TerrainAlong(up, along, x) : here;
            Func<double, double> density = _density != null ? (Func<double, double>)Density : null;
            double altitude = _vessel.altitude - _bottom;
            Lander craft = Craft(thrust, mass, isp, _dragK);
            if (sideways && !_settings.ToPoint && Current == Phase.Coast && !_slopeFrozen)
            {
                PlanSlope(altitude, vertical, speed, up, along, craft, density, here);
            }
            // Место сдвинуто: за ним стена в рельефе, позже - и тормозить сильнее (LandingSlope, 2026-12-08).
            Func<double, double> seen = terrain;
            Lander braking = craft;
            if (Aimed)
            {
                // Тот же уровень, что в расчёте места: иначе торможение начнётся не там.
                seen = x => Math.Max(terrain(x), _top);
            }
            if (sideways && _site.Found && !_settings.ToPoint)
            {
                seen = LandingSlope.Walled(terrain, SiteAlong(up, along));
                if (_site.Later)
                {
                    braking = LandingSlope.Shared(craft, LandingSlope.LateShare);
                }
            }
            // В точку без атмосферы тяга ещё и целится по дальности (Descent.PointBrake, 2026-12-10): без этого
            // аппарат улетал на километры дальше расчёта.
            if (_settings.ToPoint && !_body.atmosphere && sideways)
            {
                Vector3d target = (TargetWorld() - _body.position).normalized;
                _range = _body.Radius * Math.Atan2(Vector3d.Dot(target, along), Vector3d.Dot(target, up));
                BrakeStop aimed;
                _brakeWant = Descent.PointBrake(altitude, vertical, speed, _body.Radius, _body.gravParameter, braking, seen, _range,
                    late, Current == Phase.Brake, out aimed);
                _brakeDistance = aimed.Distance;
                _brakeTime = aimed.Time;
                _reserve = aimed.Reserve;
                Clearance = aimed.Clearance;
                return;
            }
            BrakeStop stop = Descent.Brake(altitude, vertical, speed, _body.Radius, _body.gravParameter, braking, density, seen);
            _reserve = stop.Reserve;
            Clearance = stop.Clearance - late * Math.Abs(vertical);
            _brakeWant = Descent.BrakeThrottle(Clearance, vertical, stop.Reserve);
        }

        /// <summary>
        /// Посадка «где придётся» не на склон (2026-12-08): куда сядет без сдвига (<see cref="LandingSlope.Touchdown"/>), уклон
        /// там и ближайшее ровное место вдоль хода (<see cref="LandingSlope.Choose"/>). Вбок не рулит. До торможения дальше
        /// минуты - снова через половину остатка сверх неё: расчёт дорог, а место ещё уедет.
        /// </summary>
        private void PlanSlope(double altitude, double vertical, double speed, Vector3d up, Vector3d along, Lander craft,
            Func<double, double> density, double here)
        {
            double now = Planetarium.GetUniversalTime();
            if (now < _slopeNext)
            {
                return;
            }
            // Рельеф пути - с памятью на этот расчёт: торможение из разных точек спрашивает одни и те же места.
            var memo = new Dictionary<long, double>();
            Func<double, double> ground = x =>
            {
                if (x <= 0.0)
                {
                    return here;
                }
                double cell = x / TerrainCell;
                long low = (long)Math.Floor(cell);
                double share = cell - low;
                return (1.0 - share) * Cell(memo, up, along, low) + share * Cell(memo, up, along, low + 1);
            };
            double start;
            double natural = LandingSlope.Touchdown(altitude, vertical, speed, _body.Radius, _body.gravParameter, craft, density,
                ground, Descent.Share, out start);
            if (double.IsNaN(natural))
            {
                return;
            }
            _slopeNext = start > SlopeLead ? now + 0.5 * (start - SlopeLead) : 0.0;
            double earliest = Descent.Brake(altitude, vertical, speed, _body.Radius, _body.gravParameter, craft, density, ground)
                .Distance;
            Func<double, double> slope = x => SlopeAt(up, along, x);
            SlopeSite site = LandingSlope.Choose(natural, earliest, double.NaN, slope);
            if (site.Steep)
            {
                double lateStart;
                double latest = LandingSlope.Touchdown(altitude, vertical, speed, _body.Radius, _body.gravParameter, craft, density,
                    ground, LandingSlope.LateShare, out lateStart);
                site = LandingSlope.Choose(natural, earliest, latest, slope);
            }

            bool changed = !_slopePlanned || site.Steep != _site.Steep || site.Found != _site.Found
                || (site.Found && Math.Abs(site.Distance - SiteAlong(up, along)) > LandingSlope.Keep);
            if (changed)
            {
                if (site.Found)
                {
                    Vector3d point = AlongPoint(up, along, site.Distance);
                    _siteLatitude = _body.GetLatitude(point, false);
                    _siteLongitude = _body.GetLongitude(point, false);
                }
                if (site.Steep || _site.Steep)
                {
                    LogSlope(site);
                }
                _site = site;
            }
            else
            {
                _site.Natural = site.Natural;
                _site.NaturalSlope = site.NaturalSlope;
            }
            _slopePlanned = true;
            // Пора тормозить без сдвига: дальше «куда сядет» - это «тормозить сейчас», и выбор уехал бы за ним.
            _slopeFrozen = start <= 0.0;
        }

        private void LogSlope(SlopeSite site)
        {
            string text;
            if (!site.Steep)
            {
                text = string.Format(CultureInfo.InvariantCulture, "место без сдвига: там уклон {0:0.0}°", site.NaturalSlope);
            }
            else if (site.Found)
            {
                text = string.Format(CultureInfo.InvariantCulture,
                    "склон {0:0.0}° там, где сядет ({1:0} м пути), место сдвинуто {2} на {3:0} м, уклон там {4:0.0}°",
                    site.NaturalSlope, site.Natural, site.Shift < 0.0 ? "раньше" : "позже", Math.Abs(site.Shift), site.Slope);
            }
            else
            {
                text = string.Format(CultureInfo.InvariantCulture,
                    "склон {0:0.0}° там, где сядет ({1:0} м пути), ровного места в {2:0} м вдоль хода нет - садимся как есть",
                    site.NaturalSlope, site.Natural, LandingSlope.Search);
            }
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "[KerbNavigator] посадка: {0}; половина аппарата {1:0.0} м",
                text, _half));
        }

        /// <summary>Рельеф в ячейке пути <paramref name="index"/> (по <see cref="TerrainCell"/> м), один раз на расчёт.</summary>
        private double Cell(Dictionary<long, double> memo, Vector3d up, Vector3d along, long index)
        {
            double value;
            if (!memo.TryGetValue(index, out value))
            {
                value = TerrainAlong(up, along, index * TerrainCell);
                memo[index] = value;
            }
            return value;
        }

        /// <summary>Точка поверхности в <paramref name="distance"/> м по большому кругу вдоль <paramref name="along"/>, мировая.</summary>
        private Vector3d AlongPoint(Vector3d up, Vector3d along, double distance)
        {
            double angle = distance / _body.Radius;
            return _body.position + (up * Math.Cos(angle) + along * Math.Sin(angle)) * _body.Radius;
        }

        /// <summary>
        /// Уклон, °, в <paramref name="distance"/> м вдоль хода: высоты в <see cref="_half"/> м впереди, сзади и по бокам.
        /// Бок - поперёк плоскости хода, он один на весь большой круг.
        /// </summary>
        private double SlopeAt(Vector3d up, Vector3d along, double distance)
        {
            double angle = distance / _body.Radius;
            Vector3d radial = up * Math.Cos(angle) + along * Math.Sin(angle);
            Vector3d forward = along * Math.Cos(angle) - up * Math.Sin(angle);
            Vector3d side = Vector3d.Cross(up, along).normalized;
            return LandingSlope.Slope(TerrainAt(radial, forward), TerrainAt(radial, -forward), TerrainAt(radial, -side),
                TerrainAt(radial, side), _half);
        }

        /// <summary>Рельеф в <see cref="_half"/> м от точки <paramref name="radial"/> в сторону <paramref name="direction"/>.</summary>
        private double TerrainAt(Vector3d radial, Vector3d direction)
        {
            Vector3d point = _body.position + (radial * _body.Radius + direction * _half).normalized * _body.Radius;
            return _body.TerrainAltitude(_body.GetLatitude(point, false), _body.GetLongitude(point, false), !_body.ocean);
        }

        /// <summary>Путь до выбранного места по ходу, м: проекция на плоскость хода, вбок не считается.</summary>
        private double SiteAlong(Vector3d up, Vector3d along)
        {
            Vector3d site = (_body.GetWorldSurfacePosition(_siteLatitude, _siteLongitude, 0.0) - _body.position).normalized;
            return _body.Radius * Math.Atan2(Vector3d.Dot(site, along), Vector3d.Dot(site, up));
        }

        /// <summary>Посадка в точку без атмосферы: тормозить над точкой и садиться отвесно.</summary>
        private bool Aimed
        {
            get { return _settings.ToPoint && !_body.atmosphere; }
        }

        /// <summary>Наклонить тягу торможения к точке (<see cref="Descent.SideAccel"/>); по дальности целится тяга.</summary>
        private Vector3d SteerToPoint(Vector3d desired, Vector3d horizontal, Vector3d up, double accel)
        {
            if (horizontal.magnitude < Descent.FinalSpeed || _range <= 0.0)
            {
                return desired;
            }
            Vector3d target = (TargetWorld() - _body.position).normalized;
            Vector3d aside = Vector3d.Cross(up, horizontal.normalized).normalized;
            double side = _body.Radius * Math.Asin(Math.Max(-1.0, Math.Min(1.0, Vector3d.Dot(target, aside))));
            return (desired * accel + aside * Descent.SideAccel(side, _brakeTime, accel)).normalized;
        }

        /// <summary>Аппарат для расчётов - с тем, чем он встанет вертикально.</summary>
        private Lander Craft(double thrust, double mass, double isp, double dragK)
        {
            return new Lander(thrust, mass, isp, dragK) { TurnAccel = _quiet, Gate = Aimed ? Descent.PointGate : 0.0 };
        }

        /// <summary>Торможение считать с воздухом: в точку, и парашюты не раскрыты - их кубы расчёт не знает.</summary>
        private bool AirBraking
        {
            get { return _atmosphere != null && !ChutesArmed; }
        }

        /// <summary>
        /// Расчёт торможения с воздухом (<see cref="Descent.BrakeInAir"/>): рельеф - по пути
        /// вдоль горизонтальной скорости, тяга - на своей высоте, а доля такая, как в расчёте
        /// места (<see cref="Descent.PointThrottle"/>).
        /// </summary>
        private void PredictInAir(double now, double vertical, Vector3d horizontal, Vector3d up, double thrust, double isp,
            double mass, double late)
        {
            double speed = horizontal.magnitude;
            bool sideways = speed > 0.1;
            Vector3d along = sideways ? horizontal / speed : Vector3d.zero;
            double here = TerrainBelow();
            Func<double, double> terrain = x => (sideways && x > 0.0 ? TerrainAlong(up, along, x) : here) + _bottom;
            OrbitShape shape = NodePlanner.Shape(_vessel.orbit, now);
            _stop = Descent.BrakeInAir(shape.Position, shape.Velocity, Axis() * Rate(), _body.Radius, _body.gravParameter,
                Craft(thrust, mass, isp, 0.0), _atmosphere.Air, terrain, out _stopPoint);
            _reserve = _stop.Reserve;
            Clearance = _stop.Clearance - late * Math.Abs(vertical);
            _brakeWant = Descent.PointThrottle(Clearance, vertical, _stop.Reserve);
        }

        /// <summary>Подрезать тягой: расчёт велит, замер готов, а парашюты не раскрыты.</summary>
        private bool TrimDue()
        {
            return _atmosphere != null && !ChutesArmed && _trim.Due && _measured >= TrimMeasure && _dragNow >= TrimDrag
                && _scaleSteady;
        }

        /// <summary>Снижение в воздухе: где сядет по замеру и нужна ли короткая тяга (<see cref="PointLanding.Trim"/>).</summary>
        private void UpdateTrim(double now)
        {
            if (_atmosphere == null || ChutesArmed || !InAtmosphere || (Current != Phase.Coast && Current != Phase.Trim)
                || now - _trimAt < TrimEvery)
            {
                return;
            }
            _trimAt = now;
            OrbitShape shape = NodePlanner.Shape(_vessel.orbit, now);
            _trim = PointLanding.Trim(shape, Axis(), Rate(), _body.Radius, LanderNow(), Ground(), TargetAxes(), _atmosphere.Air,
                Current == Phase.Trim);
            if (_trim.Known)
            {
                PointMiss = Math.Sqrt(_trim.Long * _trim.Long + _trim.Side * _trim.Side);
            }
            if (!_scaleLogged && _measured >= TrimMeasure && _dragNow >= TrimDrag)
            {
                // Два числа, на которых всё держится: верны ли кубы и те ли оси у расчёта, что у игры.
                _scaleLogged = true;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] посадка в точку: замер к расчёту {0:0.000} на высоте {1:0} м, сопротивление {2:0.00} м/с², "
                    + "скорость {3:0.0} м/с (по орбите {4:0.0}), дальше цели {5:0} м, вбок {6:0} м",
                    _atmosphere.Scale, _vessel.altitude, _dragNow, _vessel.srfSpeed,
                    (shape.Velocity - Vec3.Cross(Axis() * Rate(), shape.Position)).Length, _trim.Long, _trim.Side));
            }
        }

        /// <summary>Шаг физики: тяга, плавно вверх (<see cref="Burn.Rise"/>), вниз - сразу.</summary>
        private void Drive(FlightCtrlState state)
        {
            // Узел исполняет «Выполнить манёвр» - тягу ставит он, здесь не трогать.
            if (Current == Phase.Node)
            {
                return;
            }
            if (Current == Phase.Idle || _vessel == null)
            {
                state.mainThrottle = 0f;
                return;
            }
            _throttle = (float)Burn.Rise(_throttle, Math.Max(0.0, Math.Min(1.0, _want)), TimeWarp.fixedDeltaTime);
            state.mainThrottle = _throttle;
        }

        /// <summary>
        /// Ускорение времени - только вне атмосферы, когда нос лёг и аппарат качается меньше чем на 1°:
        /// при ускорении он не поворачивается и замирает как есть (<see cref="CalmWatch"/>). До
        /// <see cref="WarpLeadTime"/> перед торможением над высшей точкой рельефа
        /// (<see cref="Descent.BrakeTime"/>) или перед входом в атмосферу. Игра может отказать:
        /// 2026-11-03 сразу после схода «Max Rate Allowed: 1.0x», она не ускоряет при перегрузке,
        /// а прежде просили один раз, и ускорять пришлось вручную. Поэтому просим снова. Игрок
        /// ускоряет сам или ускорение пошло - больше не просить, только следить за
        /// торможением (<see cref="GuardWarp"/>). Игрок прервал - дальше без нас.
        /// </summary>
        private void Warp()
        {
            if (TimeWarp.fetch == null)
            {
                return;
            }
            if (TimeWarp.CurrentRateIndex > 0 || _vessel.packed)
            {
                _warpAsked = true;
                GuardWarp();
                return;
            }
            _warpLimit = double.NaN;
            float real = Time.realtimeSinceStartup;
            if (real >= _warpAgainAt)
            {
                _warping = false;
            }
            if (_warpAsked)
            {
                return;
            }
            if (InAtmosphere)
            {
                _warpAsked = true;
                Debug.Log("[KerbNavigator] посадка: без ускорения времени: аппарат уже в атмосфере");
                return;
            }
            if (_noseOff > WarpAim)
            {
                _calm.Disturb();
            }
            SwingProbe.Feed(_vessel, _calm);
            bool calm = _calm.Step(Time.deltaTime);
            if (!calm || real < _warpAgainAt)
            {
                return;
            }

            double now = Planetarium.GetUniversalTime();
            double until = WarpTarget(now);
            double to = until - WarpLeadTime();
            if (double.IsNaN(until) || to - now <= WarpRun)
            {
                _warpAsked = true;
                // Иначе в журнале не отличить «незачем» от «забыли» (2026-11-04).
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] посадка: без ускорения времени: до торможения или входа в атмосферу {0:0} с, а кончить надо за {1:0} с",
                    until - now, WarpLeadTime()));
                return;
            }
            TimeWarp.fetch.WarpTo(to, 8.0, 2.5);
            _warping = true;
            _warpAgainAt = real + WarpRetry;
            _warpTried++;
            _warpAsked = _warpTried >= WarpTries;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] посадка: ускоряю время на {0:0} с, просьба {1}, размах: ось {2:0.00}°, изгиб {3:0.00}°",
                to - now, _warpTried, _calm.QuietAxis, _calm.QuietBend));
        }

        /// <summary>
        /// За сколько секунд до торможения кончить ускорение: <see cref="WarpMargin"/> и разворот
        /// на столько, насколько уйдёт направление против скорости.
        /// </summary>
        private double WarpLeadTime()
        {
            return WarpMargin + Math.Min(WarpTurnMax, AttitudeRegulator.TurnTime(WarpDrift, _quiet));
        }

        /// <summary>
        /// Идёт ускорение, чаще всего ручное: торможение за это время не считается, и пропустить его легко -
        /// на ускорении аппарат уходит в грунт, не успев развернуться. Поэтому кончаем за
        /// <see cref="WarpLeadTime"/> до него, с поправкой на то, что кратность гаснет секунду.
        /// </summary>
        private void GuardWarp()
        {
            if (TimeWarp.WarpMode != TimeWarp.Modes.HIGH || TimeWarp.CurrentRateIndex <= 0)
            {
                return;
            }
            double now = Planetarium.GetUniversalTime();
            if (double.IsNaN(_warpLimit))
            {
                double until = WarpTarget(now);
                _warpLimit = double.IsNaN(until) ? double.PositiveInfinity : until;
            }
            if (now + WarpLeadTime() + 0.5 * TimeWarp.CurrentRate < _warpLimit)
            {
                return;
            }
            TimeWarp.SetRate(0, false, true);
            if (!_warpStopSaid)
            {
                _warpStopSaid = true;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] посадка: ручное ускорение остановлено за {0:0} с до торможения", _warpLimit - now));
            }
        }

        private void StopWarp()
        {
            if (_warping && TimeWarp.fetch != null && TimeWarp.CurrentRateIndex > 0)
            {
                TimeWarp.fetch.CancelAutoWarp(0, false);
            }
            _warping = false;
        }

        /// <summary>Когда кончить ускорение: торможение над высшей точкой рельефа или вход в атмосферу - что раньше.</summary>
        private double WarpTarget(double now)
        {
            // По орбите, а не по скорости аппарата: считается и при ускорении, а упакован он или нет - всё равно.
            OrbitShape shape = NodePlanner.Shape(_vessel.orbit, now);
            double highest = Math.Max(0.0, _body.pqsController.radiusMax - _body.Radius);
            double isp;
            double thrust = SurfaceThrust(0.0, out isp);
            return Descent.WarpEnd(shape, Axis() * Rate(), _body.Radius, Craft(thrust, _vessel.totalMass, isp, 0.0), highest, _bottom,
                _body.atmosphere ? _body.atmosphereDepth : 0.0, now);
        }

        /// <summary>
        /// Тяга у поверхности, кН, и удельный импульс там же: у каждого
        /// двигателя тяга растёт с удельным импульсом от давления, как у игры.
        /// Работающих нет - двигатели ступени, которая их включит.
        /// </summary>
        private double SurfaceThrust(double pressure, out double isp)
        {
            List<ModuleEngines> engines = AutoStaging.MaxThrust(_engines) > 0.0 ? _engines : _pending;
            double thrust = 0.0;
            double flow = 0.0;
            foreach (ModuleEngines engine in engines)
            {
                if (engine == null || engine.atmosphereCurve == null)
                {
                    continue;
                }
                double vacuum = engine.atmosphereCurve.Evaluate(0f);
                double here = engine.atmosphereCurve.Evaluate((float)pressure);
                if (vacuum <= 0.0 || here <= 0.0)
                {
                    continue;
                }
                double force = engine.maxThrust * engine.thrustPercentage / 100.0 * here / vacuum;
                thrust += force;
                flow += force / here;
            }
            isp = flow > 0.0 ? thrust / flow : 0.0;
            return thrust;
        }

        /// <summary>Сколько секунд до начала торможения, по расчёту; <c>NaN</c> - с воздухом или неизвестно.</summary>
        public double BrakeIn
        {
            get
            {
                double left = _brakeAt - Planetarium.GetUniversalTime();
                return left > 0.0 ? left : double.NaN;
            }
        }

        /// <summary>
        /// Срок торможения для окна (2027-01-01, просьба автора: видеть, через сколько включатся двигатели). Тот же расчёт,
        /// что у места посадки (<see cref="Descent.BrakeTime"/>); рельеф не в точку - под аппаратом, поэтому «примерно».
        /// </summary>
        private void UpdateBrakeAt()
        {
            if (_body.atmosphere || Time.realtimeSinceStartup < _brakeAtNext)
            {
                return;
            }
            _brakeAtNext = Time.realtimeSinceStartup + 2f;
            double now = Planetarium.GetUniversalTime();
            OrbitShape shape = NodePlanner.Shape(_vessel.orbit, now);
            double ground = _settings.ToPoint ? Ground() : TerrainBelow() + _bottom;
            double until = shape.NextDescent(_body.Radius + ground, now);
            _brakeAt = double.IsNaN(until)
                ? double.NaN
                : Descent.BrakeTime(shape, Axis() * Rate(), _body.Radius, LanderNow(), ground, now, until);
        }

        /// <summary>Есть чем тормозить: двигатели работают или их включит ступень.</summary>
        private bool HasEngines()
        {
            return AutoStaging.MaxThrust(_engines) > 0.0 || (_settings.AutoStage && _pending.Count > 0);
        }

        /// <summary>
        /// Двигатели ближайшей ступени, где они есть, - ещё не включённые: их
        /// тягу ждём, пока работающих нет.
        /// </summary>
        private static void Pending(Vessel vessel, List<ModuleEngines> into)
        {
            into.Clear();
            int stage = -1;
            List<ModuleEngines> all = vessel.FindPartModulesImplementing<ModuleEngines>();
            foreach (ModuleEngines engine in all)
            {
                if (!engine.EngineIgnited && engine.isEnabled && !engine.independentThrottle && engine.part != null
                    && engine.part.inverseStage < vessel.currentStage)
                {
                    stage = Math.Max(stage, engine.part.inverseStage);
                }
            }
            foreach (ModuleEngines engine in all)
            {
                if (!engine.EngineIgnited && engine.isEnabled && !engine.independentThrottle && engine.part != null
                    && engine.part.inverseStage == stage)
                {
                    into.Add(engine);
                }
            }
        }

        /// <summary>
        /// Замер сопротивления, пока тяги нет: ускорение не от тяжести
        /// (<c>Vessel.perturbation</c>) против скорости делится на ρ·v² и
        /// сглаживается за секунду. Слабее <see cref="DragFloor"/> - не замер:
        /// шум больше него. При тяге - прежнее: двигатель мешает замеру.
        /// </summary>
        private void MeasureDrag(Vector3d surface, double speed)
        {
            double density = _vessel.atmDensity;
            // Сперва тишина после тяги: ручка нуль, а двигатель и сглаженное ускорение игры ещё тянут (ThrustQuiet).
            if (!_thrustQuiet.Step(TimeWarp.fixedDeltaTime, _throttle, AutoStaging.Thrust(_engines)))
            {
                _scaleSteady = false;
                _scaleMark = double.NaN;
                return;
            }
            if (density <= 1e-6 || speed < 1.0)
            {
                return;
            }
            double along = -Vector3d.Dot(_vessel.perturbation, surface / speed);
            if (along < DragFloor)
            {
                return;
            }
            double k = along / (density * speed * speed);
            _dragK = _dragReady ? _dragK + (k - _dragK) * Math.Min(1.0, TimeWarp.fixedDeltaTime / DragTime) : k;
            _dragReady = true;
            if (_atmosphere != null)
            {
                MeasureScale(along, surface, speed);
            }
        }

        /// <summary>
        /// Замер к расчёту места: во сколько раз сопротивление больше, чем по кубам. Плотность -
        /// по таблице, как в расчёте: у настоящей поправка на температуру (солнце, широта) до
        /// 8 %, и пусть она войдёт в замер. Нос не против потока или парашюты - не замер:
        /// площадь не та, что в кубах.
        /// </summary>
        private void MeasureScale(double along, Vector3d surface, double speed)
        {
            if (ChutesArmed || Vector3d.Angle(_vessel.ReferenceTransform.up, -surface) > ScaleAngle)
            {
                return;
            }
            double model = _atmosphere.Unscaled(_vessel.altitude, speed) * Density(_vessel.altitude) * speed * speed;
            if (model <= 0.0)
            {
                return;
            }
            double scale = along / model;
            double step = TimeWarp.fixedDeltaTime;
            _atmosphere.Scale = _measured > 0.0
                ? _atmosphere.Scale + (scale - _atmosphere.Scale) * Math.Min(1.0, step / ScaleTime)
                : scale;
            _measured += step;
            _dragNow = along;

            // Устоялся ли: сравнение с началом окна раз в ScaleWindow секунд замера. Не устоялся - ждём следующего окна.
            if (double.IsNaN(_scaleMark))
            {
                _scaleMark = _atmosphere.Scale;
                _scaleMarkAt = _measured;
            }
            else if (_measured - _scaleMarkAt >= ScaleWindow)
            {
                bool steady = Math.Abs(_atmosphere.Scale - _scaleMark) <= ScaleSteady * Math.Abs(_scaleMark);
                if (steady != _scaleSteady)
                {
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "[KerbNavigator] посадка в точку: замер к расчёту {0} - {1:0.000} (за {2:0} с было {3:0.000}), высота {4:0} м",
                        steady ? "устоялся" : "снова меняется", _atmosphere.Scale, ScaleWindow, _scaleMark, _vessel.altitude));
                }
                _scaleSteady = steady;
                _scaleMark = _atmosphere.Scale;
                _scaleMarkAt = _measured;
            }
        }

        /// <summary>Рельеф под аппаратом, м над уровнем моря: по поверхности тела, а у земли - и по лучу вниз, с постройками.</summary>
        private double TerrainBelow()
        {
            double pqs = _body.TerrainAltitude(_vessel.latitude, _vessel.longitude, !_body.ocean);
            float ray = _vessel.heightFromTerrain;
            if (ray > 0f && ray < 1000f && _vessel.vesselTransform != null)
            {
                return Math.Max(pqs, _body.GetAltitude(_vessel.vesselTransform.position) - ray);
            }
            return pqs;
        }

        /// <summary>Рельеф в <paramref name="distance"/> метрах по большому кругу вдоль <paramref name="along"/>.</summary>
        private double TerrainAlong(Vector3d up, Vector3d along, double distance)
        {
            double angle = distance / _body.Radius;
            Vector3d point = _body.position + (up * Math.Cos(angle) + along * Math.Sin(angle)) * _body.Radius;
            return _body.TerrainAltitude(_body.GetLatitude(point, false), _body.GetLongitude(point, false), !_body.ocean);
        }

        /// <summary>Плотность воздуха по таблице тела, кг/м³: между точками - по логарифму.</summary>
        private double Density(double altitude)
        {
            if (_density == null || altitude >= _body.atmosphereDepth)
            {
                return 0.0;
            }
            double position = Math.Max(0.0, altitude) / _body.atmosphereDepth * (DensitySamples - 1);
            int i = Math.Min(DensitySamples - 2, (int)position);
            double share = position - i;
            double a = _density[i];
            double b = _density[i + 1];
            return a > 0.0 && b > 0.0 ? a * Math.Pow(b / a, share) : a + (b - a) * share;
        }

        private static double[] DensityTable(CelestialBody body)
        {
            if (!body.atmosphere || body.atmosphereDepth <= 0.0)
            {
                return null;
            }
            var table = new double[DensitySamples];
            for (int i = 0; i < DensitySamples; i++)
            {
                double altitude = body.atmosphereDepth * i / (DensitySamples - 1);
                table[i] = body.GetDensity(body.GetPressure(altitude), body.GetTemperature(altitude));
            }
            return table;
        }

        /// <summary>
        /// От центра масс до низа аппарата вдоль оси, м: по коробкам коллайдеров
        /// деталей (<c>PartGeometryUtil.GetPartColliderBounds</c> - в осях мира),
        /// а не меньше чем полметра от центра детали.
        /// </summary>
        private static double Bottom(Vessel vessel)
        {
            Vector3d com = vessel.CoMD;
            Vector3d down = -(Vector3d)vessel.ReferenceTransform.up;
            double bottom = 0.0;
            foreach (Part part in vessel.parts)
            {
                if (part == null)
                {
                    continue;
                }
                double reach = Vector3d.Dot((Vector3d)part.transform.position - com, down) + 0.5;
                Bounds[] boxes = PartGeometryUtil.GetPartColliderBounds(part);
                if (boxes != null)
                {
                    foreach (Bounds box in boxes)
                    {
                        reach = Math.Max(reach, Vector3d.Dot((Vector3d)box.center - com, down)
                            + Math.Abs(box.extents.x * down.x) + Math.Abs(box.extents.y * down.y)
                            + Math.Abs(box.extents.z * down.z));
                    }
                }
                bottom = Math.Max(bottom, reach);
            }
            return bottom;
        }

        private static bool HasChutes(Vessel vessel)
        {
            foreach (ModuleParachute chute in vessel.FindPartModulesImplementing<ModuleParachute>())
            {
                if (chute.deploymentState != ModuleParachute.deploymentStates.CUT)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Взвести сложенные парашюты, не закрытые от потока: раскроет их игра,
        /// когда безопасно, - по настройке парашюта. <c>true</c> - хоть один
        /// взведён или раскрыт.
        /// </summary>
        private static bool ArmChutes(Vessel vessel)
        {
            bool any = false;
            foreach (ModuleParachute chute in vessel.FindPartModulesImplementing<ModuleParachute>())
            {
                if (chute.deploymentState == ModuleParachute.deploymentStates.STOWED && chute.part != null
                    && !chute.part.ShieldedFromAirstream)
                {
                    chute.Deploy();
                }
                if (chute.deploymentState != ModuleParachute.deploymentStates.STOWED
                    && chute.deploymentState != ModuleParachute.deploymentStates.CUT)
                {
                    any = true;
                }
            }
            return any;
        }

        /// <summary>Ключи исполнителя про ступени - в ключи посадки: там «узел оставлен», здесь его нет.</summary>
        private static string LandingKey(string blocker)
        {
            switch (blocker)
            {
                case "execNoStage":
                    return "lndNoStage";
                case "execStageEngines":
                    return "lndStageEngines";
                case "execStageChute":
                    return "lndStageChute";
                default:
                    return blocker;
            }
        }

        private void Finish(string outcome)
        {
            if (_vessel != null)
            {
                Detach();
                // RCS включали мы - вернуть выключенным, и у брошенного аппарата тоже.
                if (_levelRcs)
                {
                    _vessel.ActionGroups.SetGroup(KSPActionGroup.RCS, false);
                    Debug.Log("[KerbNavigator] посадка: RCS выключен");
                }
                if (_vessel == FlightGlobals.ActiveVessel)
                {
                    FlightInputHandler.state.mainThrottle = 0f;
                    StopWarp();
                    // Регулятор отцеплен: держит SAS, если он есть.
                    HoldSas();
                }
                else
                {
                    // Сменили аппарат посреди посадки (2026-11-06): газ неактивного - в его ctrlState, игра его
                    // не обнуляет, и брошенный аппарат, по коду игры, тормозил бы дальше без руля
                    // (KSP-PLUGIN-LESSONS.md, «Неактивный аппарат держит газ»).
                    _vessel.ctrlState.mainThrottle = 0f;
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "[KerbNavigator] посадка: «{0}» уже не активный - газ в ноль", _vessel.GetDisplayName()));
                }
            }
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "[KerbNavigator] посадка: {0}{1}", outcome,
                outcome == "lndDone"
                    ? string.Format(CultureInfo.InvariantCulture, ", касание {0:0.0} м/с", TouchdownSpeed)
                    : string.Empty));
            Outcome = outcome;
            Current = Phase.Idle;
            _vessel = null;
            _throttle = 0f;
            _want = 0.0;
            _warping = false;
            _levelRcs = false;
        }

        private void Detach()
        {
            ThrustReference.Give(this);
            if (_vessel != null)
            {
                _vessel.OnFlyByWire -= Steer;
                _vessel.OnFlyByWire -= Drive;
            }
        }

        private static Vec3 V(Vector3d v)
        {
            return new Vec3(v.x, v.y, v.z);
        }

        /// <summary>Вектор из мировых осей в оси орбит игры: перестановка xzy, как у <see cref="TargetAxes"/>.</summary>
        private static Vec3 Axes(Vector3d v)
        {
            return new Vec3(v.x, v.z, v.y);
        }

        /// <summary>Вектор из осей орбит игры в мировые: та же перестановка.</summary>
        private static Vector3d Axes(Vec3 v)
        {
            return new Vector3d(v.X, v.Z, v.Y);
        }

        private static Vector3d W(Vec3 v)
        {
            return new Vector3d(v.X, v.Y, v.Z);
        }
    }
}
