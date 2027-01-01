using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// «Выполнить манёвр» (2026-10-27): ближайший узел аппарата исполняется
    /// сам.
    /// <list type="number">
    /// <item>Разворот: штатный SAS в режиме «на узел» - он сам ведёт ось, и
    /// свой регулятор ориентации не нужен; цель ему задаёт <see cref="Steer"/>,
    /// поворачивает он со своей скоростью, как в игре (<see cref="Settle"/>).</item>
    /// <item>Ускорение времени: <c>TimeWarp.WarpTo</c>, как кнопка у навбола
    /// игры, - когда аппарат развернулся и качается меньше чем на 1° (<see cref="CalmWatch"/>,
    /// 2026-10-30), до 35 секунд перед началом разгона плюс запас на
    /// разворот; после него ось 5 с стоит, потом SAS доворачивает. Снова
    /// смотрит на цель и качается так же мало - ещё одно ускорение, до 5 с перед началом
    /// (<see cref="LastWarpWatch"/>, 2026-11-03).</item>
    /// <item>Разгон: начинается за время, нужное на половину Δv, - тогда узел
    /// приходится на середину. Время - по ступеням, как у навбола игры
    /// (<see cref="Burn.StagedDuration"/> по <c>VesselDeltaV</c>): текущей
    /// ступени может не хватить, и хвост доделывает следующая. Тягу задаёт
    /// обработчик <c>OnFlyByWire</c> на каждом шаге физики по остатку от узла
    /// (<c>ManeuverNode.GetBurnVector</c>, он
    /// пересчитывается по текущей орбите): полная, под конец убывает
    /// (<see cref="Burn.Throttle"/>); ось ушла дальше 5° - тяга убывает и к
    /// 10° сходит на ноль, пока SAS не вернёт (<see cref="Burn.AngleShare"/>).
    /// Растёт тяга плавно, от нуля до полной за 2 с (<see cref="Burn.Rise"/>):
    /// в начале разгона, после смены ступени и после ухода оси (2026-10-29).</item>
    /// <item>Конец (2026-10-30, <see cref="BurnWatch"/>): остаток меньше
    /// 0,02 м/с или развернулся (узел проскочили) - выполнен; остаток уже
    /// меньше четверти и растёт - выполнен, ближе не подойти; тяга идёт, а
    /// остаток 30 с не уменьшается, - стоп, узел остаётся. Прежде «остаток вырос на 1 м/с» в
    /// любой момент значило «выполнен» - и узел снимался посреди разгона.</item>
    /// <item>Хвост - последний 1 м/с (<see cref="Burn.FinalRemaining"/>,
    /// 2026-10-30): тяга по доле остатка вдоль оси, без ожидания разворота;
    /// вдоль оси осталось меньше 0,02 м/с - выполнен, остаток вбок доберёт
    /// коррекция. Станция с 0,2 м/с почти поперёк оси прежде стояла без тяги
    /// и без конца ждала, пока SAS её развернёт.</item>
    /// <item>Долгий разгон (2026-10-30): за половину его аппарат проходит у узла больше 10° - тогда
    /// направление узла в мировых осях на месте разгона неверно: 20-минутный
    /// разгон станции с низкой орбиты начался за 120° до узла, где это
    /// направление на 120° от «по ходу», - тяга наполовину тормозила, и
    /// перицентр ушёл в атмосферу. Такой разгон тянет направлением узла
    /// относительно нынешней орбиты (те же доли «наружу, нормаль, по ходу»;
    /// <see cref="Ejection.FromNode"/>), ориентацию держит SAS в режиме «на
    /// узел» с подменённой целью (<see cref="Steer"/>; в удержании большая
    /// станция металась), а кончается разгон, когда энергия орбиты
    /// дошла до плановой (<see cref="LongBurnWatch"/>): остаток игры у долгого
    /// разгона растёт и при верной тяге. Начинается он не за половину Δv до
    /// узла, а по модели (<see cref="LongBurn.Plan"/>) - так, чтобы орбита
    /// после разгона смотрела «вдаль» туда же, куда план: иначе выход станции
    /// ушёл бы вперёд на 49°.</item>
    /// <item>Долгое торможение с гиперболы (2026-12-23) - по <see cref="CaptureBurn"/>: начало и угол тяги по модели, в
    /// разгоне доля тяги и угол уточняются раз в 5 с.</item>
    /// <item>Ступени: посреди разгона выгорели все двигатели под общим
    /// рычагом - переключает ступень сам, с запретами: не сбрасывает
    /// работающие и ещё не включённые двигатели, не
    /// раскрывает парашют, который остаётся на аппарате, ждёт чужой блокировки
    /// ступеней (<see cref="AutoStaging.Blocker"/>).</item>
    /// <item>Двигатели не включены (2026-10-28): ступень с ними включается сама
    /// в начале разгона, с теми же запретами, -
    /// твердотопливные ускорители нельзя включить заранее, они сразу горят на
    /// полную.</item>
    /// <item>До начала разгона больше часа (2026-11-11, просьба автора): сперва не разворот, а ускорение времени с
    /// нынешней осью до часа до начала (<see cref="Phase.Coast"/>, <see cref="Burn.TurnLead"/>), потом всё, как выше.
    /// Прежде аппарат разворачивался к узлу сразу, даже если до разгона были дни.</item>
    /// <item>Будильник-пауза (2026-11-06) - с 2026-11-10 только кнопкой «Напомнить» (просьба автора): сам исполнитель
    /// будильников не ставит. Пока он ждёт узел, своё напоминание к этому узлу идёт за его началом разгона
    /// (<see cref="NodeReminder.Watch"/> по <see cref="Node"/> и <see cref="BurnStart"/>).</item>
    /// <item>Будильник посреди ускорения (2027-01-02, <see cref="AlarmBreak"/>): подойдя к нему, игра сама снимает
    /// ускорение и ставит паузу. Будильник этого аппарата остаётся, а после паузы исполнитель ускоряет снова.</item>
    /// </list>
    /// Работает и при закрытом окне - вкладка зовёт его каждый кадр.
    /// </summary>
    internal sealed class ManeuverExecutor
    {
        public enum Phase { Idle, Coast, Align, Warp, Wait, Burn }

        /// <summary>Ускорений до часа (<see cref="Phase.Coast"/>) за узел - не больше: дальше разворот сразу, как прежде.</summary>
        private const int CoastTries = 3;

        /// <summary>Разворот меньше стольких градусов - доводка, по нему скорость разворота не мерить.</summary>
        private const double MeasureTurn = 10.0;

        /// <summary>Сколько точек орбиты смотреть, считая, сколько ускорения пройдёт во вращающейся системе.</summary>
        private const int FrameSamples = 100;

        /// <summary>Ступеней игры нет столько секунд - долгий ли разгон, решать по прикидке по двигателям.</summary>
        private const float ProvisionalWait = 3f;

        /// <summary>Развёрнут - до направления разгона меньше стольких градусов.</summary>
        private const double AlignedAngle = 2.0;

        /// <summary>Разгон начинается, когда до направления меньше стольких градусов; до них же тяга полная.</summary>
        private const double BurnAngle = 5.0;

        /// <summary>Ось ушла так далеко - тяги нет, пока SAS не вернёт; между этим и <see cref="BurnAngle"/> тяга убывает.</summary>
        private const double DriftAngle = 10.0;

        /// <summary>Двигатели работают, а тяги нет столько секунд при открытом дросселе - стоп.</summary>
        private const double NoThrustWait = 3.0;

        /// <summary>Работающих двигателей нет столько секунд - ступень выгорела, а не мигнула.</summary>
        private const double StagePreDelay = 0.5;

        /// <summary>После переключения ступени столько секунд ждём, пока включатся её двигатели.</summary>
        private const double StagePostDelay = 1.0;

        /// <summary>
        /// Переключений подряд без тяги - не больше: ступень сброса, ступень
        /// двигателей и запас на пустые ступени в последовательности.
        /// </summary>
        private const int MaxStagings = 5;

        /// <summary>До разгона время и начало пересчитываются раз в столько секунд: игра досчитывает ступени не сразу.</summary>
        private const double EstimateEvery = 1.0;

        private Vessel _vessel;
        private ManeuverNode _node;
        private List<ModuleEngines> _engines = new List<ModuleEngines>();
        private float _enginesAt;
        private float _throttle;
        private bool _finished;
        private bool _stalled;
        private float _warpAt;

        /// <summary>
        /// Ускорение не дала высота: аппарат ниже предела ×5 у этого тела (<c>TimeWarp.GetMaxRateForAltitude</c> = 0).
        /// 2026-12-09: взлёт с Мохо, узел скругления через 678 с, просьба ускорить на высоте около 10 км - игра ответила
        /// «Max Rate Allowed: 1.0x» и сразу вернула обычное время, а исполнитель ждал узел 10 минут без ускорения: второй
        /// попытки не было до последней, за секунды до разгона. Теперь ждём высоты и просим снова.
        /// </summary>
        private bool _altitudeWait;

        /// <summary>До какого UT просили ускорить последним <c>WarpTo</c> (<see cref="GuardWarp"/>).</summary>
        private double _warpTarget = double.NaN;

        /// <summary>С какого UT начато это ускорение: будильники раньше ему не помеха.</summary>
        private double _warpFrom;

        /// <summary>Когда <see cref="GuardWarp"/> может снова просить ускорение заново, время с запуска игры: не чаще раза в секунду.</summary>
        private float _guardAt;
        private float _noThrustAt = -1f;
        private float _stagedAt = -100f;
        private int _stagings;
        private float _estimatedAt;

        /// <summary>Начало и длительность хоть раз посчитаны по ступеням игры, а не прикидкой по двигателям.</summary>
        private bool _staged;

        /// <summary>Когда нажали «Выполнить», секунды реального времени, - для <see cref="ProvisionalWait"/>.</summary>
        private float _startedAt;
        private BurnWatch _watch;
        private LongBurnWatch _longWatch;

        /// <summary>Причина, по которой модели долгого разгона нет, - последняя названная в журнале (SayLongWhy).</summary>
        private string _longWhy;

        /// <summary>
        /// Узел - поворот плоскости, и разгон долгий (2026-12-04, вылет «Рудовоза»): тяга по остатку скорости до плоскости
        /// цели (<see cref="PlaneBurn.ToGo"/>), а не по долям узла относительно орбиты. Плоскость цели, энергия и момент
        /// плана - орбиты после узла, в осях орбит игры.
        /// </summary>
        private bool _turn;

        /// <summary>
        /// Узел может вести в поверхность (2026-12-05): сход и посадка (<c>LandingPilot</c>) для того и строят узлы. У остальных
        /// такой узел не исполняется (<see cref="SurfaceBlocker"/>). Ставит автопилот на время <see cref="Start"/>.
        /// </summary>
        public bool AllowSurface { get; set; }
        /// <summary>
        /// Долгое торможение с гиперболы (2026-12-23, <see cref="CaptureBurn"/>): угол тяги от направления узла относительно
        /// орбиты и скорость его изменения. До разгона вместе с углом подбирается начало, в разгоне угол пересчитывается
        /// раз в <see cref="CaptureEvery"/> (и доля тяги тоже) из настоящего положения.
        /// </summary>
        private bool _capture;
        private OrbitShape _capturePlan;
        private List<BurnStage> _captureStages;
        private double _captureStart;
        private double _captureTime;

        /// <summary>
        /// Для чего торможение посчитано: Δv и время узла, запас Δv, орбита. Не изменились - расчёт тот же: он идёт десятки
        /// миллисекунд на Mono, а оценка до разгона повторяется раз в несколько секунд.
        /// </summary>
        private string _captureFor;
        private double _captureShare;
        private double _pitch;
        private double _pitchRate;
        private double _pitchAt;
        private double _correctAt;

        /// <summary>Как часто пересчитывать угол торможения, секунды игрового времени.</summary>
        private const double CaptureEvery = 5.0;

        private Vec3 _turnNormal;
        private double _turnEnergy;
        private double _turnMomentum;

        /// <summary>Скорость в точке узла до долгого разгона, м/с: по ней остаток показывается в Δv узла.</summary>
        private double _nodeSpeed;

        /// <summary>Угол до направления разгона и время, когда начался разворот к нему, - чтобы измерить скорость разворота.</summary>
        private double _alignFrom;
        private double _alignAt;

        /// <summary>
        /// Скорость разворота аппарата, °/с, - средняя по первому развороту к
        /// узлу; <c>NaN</c> - ещё не мерили. Помнится для аппарата между узлами:
        /// следующий узел цепочки обычно уже почти по оси, и мерить там нечего.
        /// </summary>
        private static double _turnRate = double.NaN;
        private static Guid _turnRateOf;

        /// <summary>Хоть раз встал на цель: скорость разворота и запас ускорения посчитаны.</summary>
        private bool _aligned;

        /// <summary>За сколько секунд до начала кончить ускорение - посчитано, когда встал на цель.</summary>
        private double _lead;

        private readonly CalmWatch _calm = new CalmWatch();
        private readonly LastWarpWatch _lastWarp = new LastWarpWatch();
        private readonly AlarmBreak _alarmBreak = new AlarmBreak();

        /// <summary>Когда писать следующую строку о размахе, с реального времени (с отладкой).</summary>
        private float _swingRecordAt;

        /// <summary>До этого игрового времени цель SAS стоит на месте - выдержка после ускорения.</summary>
        private double _settleUntil;

        /// <summary>
        /// Режим с направлением, который стоит вместо «на узел», пока игра его не даёт из-за малого остатка
        /// (<see cref="SasModes.NodeRefused"/>, 2026-12-09); <c>null</c> - запасного нет. Направление и в нём подменяет
        /// <see cref="Steer"/>.
        /// </summary>
        private VesselAutopilot.AutopilotMode? _standIn;

        /// <summary>Строка журнала о запасном режиме уже есть - у этого узла одна.</summary>
        private bool _standInLogged;

        /// <summary>Режимы с направлением, годные вместо «на узел»: какой первым разрешит игра.</summary>
        private static readonly VesselAutopilot.AutopilotMode[] StandIns =
        {
            VesselAutopilot.AutopilotMode.Prograde, VesselAutopilot.AutopilotMode.Normal,
            VesselAutopilot.AutopilotMode.RadialOut, VesselAutopilot.AutopilotMode.Target,
            VesselAutopilot.AutopilotMode.Retrograde, VesselAutopilot.AutopilotMode.Antinormal,
            VesselAutopilot.AutopilotMode.RadialIn, VesselAutopilot.AutopilotMode.AntiTarget,
        };

        /// <summary>Ось, которую SAS держит при ускорении и выдержке после него (<see cref="Settle"/>); ноль - взять нынешнюю.</summary>
        private Vector3d _steerAim;

        /// <summary>
        /// Длина аппарата по центрам деталей, м, - при запуске. <see cref="_longVessel"/> - безопасный поворот включён
        /// (<see cref="SafeTurnChoice"/>, 2026-12-08): до переключателя - сама длина от <see cref="LongVessel.MinLength"/>.
        /// </summary>
        private double _span;
        private bool _longVessel;

        /// <summary>Длинная связка только что распакована: ось стоит, пока не успокоится (<see cref="LongVessel"/>).</summary>
        private bool _holdCalm;

        /// <summary>После распаковки длинной связки цель SAS идёт к узлу не быстрее <see cref="LongVessel.Rate"/>.</summary>
        private bool _slowTurn;

        /// <summary>Покой после распаковки - свой, не <see cref="_calm"/>: тот решает следующее ускорение.</summary>
        private readonly CalmWatch _unpackCalm = new CalmWatch();
        private double _unpackedAt = double.NaN;
        private float _unpackRecordAt;

        /// <summary>Куда смотрит разгон - последнее, что видел <see cref="Settle"/>; для журнала после распаковки.</summary>
        private Vector3d _lastAim;

        /// <summary>Идёт ускорение до часа до разгона (<see cref="Phase.Coast"/>); сколько раз его просили.</summary>
        private bool _coastWarping;
        private int _coastTries;

        /// <summary>
        /// Исполнение, что идёт сейчас, - для навбола (<see cref="NavballPatch"/>);
        /// <c>null</c> - ничего не исполняется.
        /// </summary>
        internal static ManeuverExecutor Active { get; private set; }

        public Phase Current { get; private set; }

        /// <summary>Развёрнут и смотрит на размах колебаний (<see cref="CalmWatch"/>) - потом ускорение времени.</summary>
        public bool Calming { get; private set; }

        /// <summary>Размах колебаний аппарата перед ускорением, °: ось или изгиб - что больше (<see cref="CalmWatch.Swing"/>).</summary>
        public double Swing { get; private set; }

        /// <summary>
        /// Ускорение отложено: рядом распакован длинный чужой аппарат (<see cref="WarpNeighbours"/>, 2026-12-08) - его имя;
        /// <c>null</c> - не мешает никто. <see cref="WarpHeldLength"/> - его длина, м.
        /// </summary>
        public string WarpHeldBy { get; private set; }
        public double WarpHeldLength { get; private set; }

        /// <summary>
        /// Двигатели ещё не давали тяги: при нажатии ни один не работал, и
        /// ступень с ними включится в начале разгона.
        /// </summary>
        public bool Igniting { get; private set; }

        /// <summary>
        /// На аппарате нет электричества (2026-12-05): маховики не работают, SAS не поворачивает, и окно молча стояло на
        /// «Разворот к узлу: 159,2°» (Space-Hotel-20 в тени, заряд 0 из 40965). Проверяется раз в секунду.
        /// </summary>
        public bool NoPower { get; private set; }

        /// <summary>
        /// Что с выгоревшей ступенью - ключ строки: <c>execStage</c> - переключаю,
        /// <c>execStageLocked</c> - жду, пока снимут блокировку; <c>null</c> - тяга есть.
        /// </summary>
        public string Staging { get; private set; }

        /// <summary>Хватает ли ступеням Δv на весь узел - по расчёту игры.</summary>
        public bool Enough { get; private set; }

        /// <summary>Сколько осталось разогнаться, м/с; у долгого разгона - по энергии орбиты.</summary>
        public double Remaining { get; private set; }

        /// <summary>Когда в следующий раз писать строку разгона с отладкой (<see cref="BurnProbe"/>).</summary>
        private double _probeAt;

        /// <summary>Угол между осью аппарата и направлением разгона, °.</summary>
        public double Angle { get; private set; }

        /// <summary>Когда начинается разгон, секунды игрового времени.</summary>
        public double BurnStart { get; private set; }

        /// <summary>Сколько секунд проработают двигатели.</summary>
        public double Duration { get; private set; }

        /// <summary>Разгон долгий: тянет направлением узла относительно орбиты, кончается по энергии.</summary>
        public bool Long { get; private set; }

        /// <summary>Сколько градусов орбиты пройдёт аппарат за разгон - по угловой скорости у узла; у незамкнутой - <c>NaN</c>.</summary>
        public double Arc { get; private set; }

        /// <summary>Сколько Δv отдали двигатели в долгом разгоне, м/с, - по тяге и массе.</summary>
        public double Delivered { get; private set; }

        /// <summary>Δv узла в начале разгона, м/с.</summary>
        public double Planned { get; private set; }

        /// <summary>Сколько Δv потратит долгий разгон по модели, м/с; <c>NaN</c> - модели нет.</summary>
        public double Predicted { get; private set; }

        /// <summary>Чем кончилось последнее исполнение - ключ строки; <c>null</c> - ничего не было.</summary>
        public string Outcome { get; private set; }

        public bool Running
        {
            get { return Current != Phase.Idle; }
        }

        /// <summary>Узел, который выполняется; <c>null</c> - исполнитель стоит. По нему «Напомнить» и её будильник.</summary>
        public ManeuverNode Node
        {
            get { return Current != Phase.Idle ? _node : null; }
        }

        /// <summary>Последний узел выполнен - обычным разгоном или долгим.</summary>
        public bool Done
        {
            get { return Outcome == "execDone" || Outcome == "execDoneLong"; }
        }

        /// <summary>
        /// Почему сейчас не выполнить - ключ строки; <c>null</c> - можно: в
        /// полёте, у аппарата есть узел, он управляем, SAS умеет держать
        /// направление на узел, двигатели работают или их включит ступень
        /// (<see cref="AutoStaging.IgniteBlocker"/>).
        /// </summary>
        public static string Blocker()
        {
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (vessel == null)
            {
                return "execFlight";
            }
            if (NextNode(vessel) == null)
            {
                return "execNoNode";
            }
            if (!vessel.IsControllable)
            {
                return "execNoControl";
            }
            if (vessel.Autopilot == null || !vessel.Autopilot.CanSetMode(VesselAutopilot.AutopilotMode.Maneuver))
            {
                return "execNoSas";
            }
            double thrust, isp;
            AutoStaging.Engines(vessel, null, out thrust, out isp);
            return thrust > 0.0 ? null : AutoStaging.IgniteBlocker(vessel);
        }

        /// <summary>
        /// SAS аппарата умеет «на узел» - по уровню пилота или зонда, есть узел
        /// или нет (2026-11-01). Для проверки заранее <c>CanSetMode(Maneuver)</c>
        /// не годится: без узла с Δv он отвечает «нельзя» при любом уровне
        /// (<c>VesselAutopilot.ManeuverLockInvalid</c>, сверено инспектором). А
        /// сближение и посадка в точку строят узлы сами - их кнопки были бледными
        /// с надписью про пилота 3-го уровня, хотя зонд с полным SAS на месте.
        /// </summary>
        public static bool HoldsNode(Vessel vessel)
        {
            return vessel.Autopilot != null
                   && APSkillExtensions.AvailableAtLevel(VesselAutopilot.AutopilotMode.Maneuver, vessel);
        }

        /// <summary>
        /// Орбита после узла уходит в поверхность (<see cref="SurfaceCheck"/>) - <c>execSurface</c>, узел не исполняется,
        /// пока автопилот не разрешил (<see cref="AllowSurface"/>). Участок плана игры сразу после узла; нет участка -
        /// проверять нечего.
        /// </summary>
        public static string SurfaceBlocker(bool allow)
        {
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            ManeuverNode node = vessel != null ? NextNode(vessel) : null;
            Orbit plan = node != null ? node.nextPatch : null;
            if (allow || plan == null || plan.referenceBody == null)
            {
                return null;
            }
            double periapsis;
            if (!SurfaceCheck.Hits(V(plan.getRelativePositionAtUT(node.UT)), V(plan.getOrbitalVelocityAtUT(node.UT)),
                plan.referenceBody.gravParameter, plan.referenceBody.Radius, out periapsis))
            {
                return null;
            }
            return "execSurface";
        }

        /// <summary>Начать; <c>null</c> - начали, иначе ключ строки, почему нет.</summary>
        public string Start()
        {
            string blocker = Blocker();
            if (blocker != null)
            {
                return blocker;
            }
            blocker = SurfaceBlocker(AllowSurface);
            if (blocker != null)
            {
                Debug.Log("[KerbNavigator] узел не исполняется: орбита после него уходит в поверхность (" + blocker + ")");
                return blocker;
            }
            _vessel = FlightGlobals.ActiveVessel;
            _node = NextNode(_vessel);
            double thrust, isp;
            AutoStaging.Engines(_vessel, _engines, out thrust, out isp);
            _enginesAt = Time.realtimeSinceStartup;

            Vector3d burn = BurnVector();
            double deltaV = burn.magnitude;
            Long = false;
            _turn = false;
            _capture = false;
            _captureFor = null;
            _staged = false;
            _startedAt = Time.realtimeSinceStartup;
            Estimate(deltaV);
            Remaining = deltaV;

            _vessel.OnFlyByWire += Drive;
            _vessel.OnPreAutopilotUpdate += Steer;
            ThrustReference.Take(this, _vessel);
            HoldMode();
            Angle = Vector3d.Angle(_vessel.ReferenceTransform.up, Aim(burn));
            _alignFrom = Angle;
            _alignAt = Planetarium.GetUniversalTime();
            if (_turnRateOf != _vessel.id)
            {
                _turnRate = double.NaN;
            }
            _aligned = false;
            // Не встанет на цель до ожидания - запас так и останется таким, без ухода.
            _lead = Burn.WarpLead(0.0, double.NaN);
            _lastWarp.Reset();
            _alarmBreak.Reset();
            _calm.Reset();
            _settleUntil = 0.0;
            _steerAim = Vector3d.zero;
            _standIn = null;
            _standInLogged = false;
            Calming = false;
            Swing = 0.0;
            WarpHeldBy = null;
            _holdCalm = false;
            _slowTurn = false;
            _unpackedAt = double.NaN;
            _span = SafeTurnChoice.Length(_vessel);
            _longVessel = SafeTurnChoice.On(_vessel);
            LogSafeTurn("при запуске");

            _throttle = 0f;
            _finished = false;
            _stalled = false;
            _altitudeWait = false;
            _watch = null;
            _longWatch = null;
            _longWhy = null;
            Delivered = 0.0;
            Planned = deltaV;
            _noThrustAt = -1f;
            _stagedAt = -100f;
            _stagings = 0;
            Igniting = thrust <= 0.0;
            Staging = null;
            Outcome = null;
            _coastWarping = false;
            _coastTries = 0;
            // До разгона больше часа - сперва ускорение с нынешней осью, разворот потом (2026-11-11, просьба автора).
            Current = Burn.CoastFirst(BurnStart - Planetarium.GetUniversalTime()) ? Phase.Coast : Phase.Align;
            Active = this;
            Debug.Log(string.Format("[KerbNavigator] выполняю узел: Δv {0:0.0} м/с, разгон {1:0} с, начало через {2:0} с{3}{4}{5}{6}",
                deltaV, Duration, BurnStart - Planetarium.GetUniversalTime(),
                Enough ? string.Empty : ", ступеням Δv не хватит",
                Igniting ? ", двигатели включит ступень" : string.Empty,
                Long && _turn ? string.Format(", разгон долгий - {0:0}° витка, поворот плоскости: тяга по остатку до плоскости цели", Arc)
                : Long ? string.Format(", разгон долгий - {0:0}° витка, потратит {1}: тяга по орбите, конец по энергии",
                    Arc, double.IsNaN(Predicted) ? "не посчитано (причина ниже)" : Predicted.ToString("0", CultureInfo.InvariantCulture) + " м/с") : string.Empty,
                Current == Phase.Coast ? ", разворот - за час до начала, до того ускорение с нынешней осью" : string.Empty));
            return null;
        }

        /// <summary>
        /// Ускорение до часа кончилось (<see cref="Phase.Coast"/>, 2026-11-11): дальше разворот, как прежде. Сперва ось
        /// <see cref="Burn.SettleTime"/> стоит - только что распакованный аппарат, детали улягутся (<see cref="Settle"/>).
        /// Скорость разворота меряется с конца выдержки: иначе в неё попали бы дни ожидания (<see cref="MeasureTurnRate"/>).
        /// </summary>
        private void EndCoast(double now, string why)
        {
            _coastWarping = false;
            _settleUntil = now + Burn.SettleTime;
            _steerAim = Vector3d.zero;
            _alignFrom = Angle;
            _alignAt = now + Burn.SettleTime;
            _aligned = false;
            _calm.Reset();
            Calming = false;
            Current = Phase.Align;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] {0}: до начала разгона {1:0} с - разворачиваюсь к узлу, до него {2:0.0}°", why, BurnStart - now, Angle));
        }

        /// <summary>Забыть итог прошлого исполнения: под кнопками теперь другое.</summary>
        public void ClearOutcome()
        {
            if (Current == Phase.Idle)
            {
                Outcome = null;
            }
        }

        /// <summary>Остановить по кнопке: тяга ноль, узел остаётся.</summary>
        public void Stop()
        {
            Finish("execStopped", false);
        }

        /// <summary>
        /// «Остановить» подвкладки автопилота (2026-11-03): как <see cref="Stop"/>, и SAS держит нынешнее положение,
        /// как после остановки самого автопилота. Узел остаётся, а в режиме «на узел» SAS поворачивал бы к нему и
        /// дальше, хотя управление просили вернуть.
        /// </summary>
        public void StopAndHold()
        {
            Finish("execStopped", false, true);
        }

        /// <summary>
        /// Смена сцены: аппарата больше нет - отцепиться и забыть итог, он про прежний
        /// полёт. Итог забывается и у стоящего исполнителя (2026-11-03): выход здесь стоял
        /// раньше стирания, и после загрузки сохранения у ракеты на старте оставалось
        /// «Ступень выгорела…» - загрузка тоже смена сцены.
        /// </summary>
        public void Abandon()
        {
            if (Current != Phase.Idle)
            {
                Detach();
                _vessel = null;
                _node = null;
                Current = Phase.Idle;
                Igniting = false;
                Long = false;
                _turn = false;
                _capture = false;
                _captureFor = null;
                if (Active == this)
                {
                    Active = null;
                }
            }
            ClearOutcome();
        }

        /// <summary>Исполняется ли узел <paramref name="node"/> аппарата, которым сейчас управляют, - навболу.</summary>
        internal bool Shows(ManeuverNode node)
        {
            return Current != Phase.Idle && node != null && node == _node && _vessel != null
                   && _vessel == FlightGlobals.ActiveVessel;
        }

        /// <summary>
        /// Направление разгона для навбола длиной в остаток (<see cref="Remaining"/>):
        /// у обычного разгона - остаток узла, как у самого навбола, у долгого -
        /// направление узла относительно орбиты (<see cref="LongAim"/>), куда
        /// исполнитель и ведёт нос.
        /// </summary>
        internal Vector3d NavballDirection()
        {
            return Aim(BurnVector()).normalized * Remaining;
        }

        /// <summary>Каждый кадр: фазы, ускорение времени, проверки.</summary>
        public void Update()
        {
            if (Current == Phase.Idle)
            {
                return;
            }
            if (!HighLogic.LoadedSceneIsFlight || _vessel == null || FlightGlobals.ActiveVessel != _vessel
                || _vessel.patchedConicSolver == null || !_vessel.patchedConicSolver.maneuverNodes.Contains(_node))
            {
                Finish("execLost", false);
                return;
            }
            double now = Planetarium.GetUniversalTime();
            Vector3d burn = BurnVector();
            if (Current != Phase.Burn)
            {
                // В разгоне остаток считает шаг физики - у долгого он по энергии.
                Remaining = burn.magnitude;
            }
            Angle = Vector3d.Angle(_vessel.ReferenceTransform.up, Aim(burn));
            if (double.IsNaN(_alignFrom))
            {
                // Разгон стал долгим - разворот теперь к другой цели, мерить с этой минуты.
                _alignFrom = Angle;
                _alignAt = now;
            }
            if (_finished)
            {
                Finish(Long ? "execDoneLong" : "execDone", true);
                return;
            }
            if (_stalled)
            {
                Finish("execStalled", false);
                return;
            }

            if (Time.realtimeSinceStartup - _enginesAt > 1f)
            {
                double ignoredThrust, ignoredIsp;
                AutoStaging.Engines(_vessel, _engines, out ignoredThrust, out ignoredIsp);
                ThrustReference.Take(this, _vessel);
                double charge, chargeMax;
                _vessel.GetConnectedResourceTotals(PartResourceLibrary.ElectricityHashcode, out charge, out chargeMax, true);
                bool noPower = chargeMax > 0.0 && charge < 0.01;
                if (noPower && !NoPower)
                {
                    Debug.Log("[KerbNavigator] нет электричества: заряд " + charge.ToString("0.0", CultureInfo.InvariantCulture)
                        + " из " + chargeMax.ToString("0", CultureInfo.InvariantCulture) + ", маховики не повернут аппарат");
                }
                NoPower = noPower;
                _enginesAt = Time.realtimeSinceStartup;
            }

            // До разгона - по свежему расчёту игры; во время разгона срок и
            // длительность уже не нужны, а ступени меняются на ходу.
            if (Current != Phase.Burn && Time.realtimeSinceStartup - _estimatedAt > EstimateEvery)
            {
                Estimate(Remaining);
            }
            HoldMode();
            SyncSafeTurn();
            WatchUnpack(now);

            switch (Current)
            {
                case Phase.Coast:
                    // До разгона больше часа (2026-11-11, просьба автора): SAS держит нынешнюю ось (Settle), аппарат
                    // успокаивается, как перед любым ускорением, и время идёт до часа до начала; разворот - потом.
                    if (_coastWarping)
                    {
                        GuardWarp(now);
                        if (Burn.WarpOver(Time.realtimeSinceStartup - _warpAt, TimeWarp.CurrentRateIndex == 0, _vessel.packed,
                            now >= BurnStart - Burn.TurnLead))
                        {
                            _coastWarping = false;
                            Unpacked(now);
                            _calm.Reset();
                            if (!Burn.CoastFirst(BurnStart - now))
                            {
                                EndCoast(now, "ускорение до часа кончилось");
                            }
                            else
                            {
                                // Ускорение сбросили раньше (игра, переход в другую сферу, сам игрок) - ещё раз, но не без
                                // конца: CoastTries.
                                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                                    "[KerbNavigator] ускорение до часа прервано: до начала разгона {0:0} с", BurnStart - now));
                            }
                        }
                        break;
                    }
                    if (!Burn.CoastFirst(BurnStart - now) || _coastTries >= CoastTries)
                    {
                        EndCoast(now, _coastTries >= CoastTries ? "ускорение до часа не вышло" : "до часа почти дошли");
                        break;
                    }
                    SwingProbe.Feed(_vessel, _calm);
                    if (_holdCalm)
                    {
                        // Длинная связка только что распакована (LongVessel): сперва покой, потом снова ускорение.
                        Calming = false;
                    }
                    else if (WarpHeld())
                    {
                        // Ускорение упаковало бы и распакованного соседа (WarpNeighbours): ждём обычным ходом времени.
                        Calming = false;
                        _calm.Disturb();
                    }
                    else if (now >= _settleUntil && _calm.Step(Time.deltaTime))
                    {
                        _coastTries++;
                        Debug.Log(string.Format(CultureInfo.InvariantCulture,
                            "[KerbNavigator] до начала разгона {0:0} с - ускоряю до часа без разворота, просьба {1}: ось {2:0.00}°, изгиб {3:0.00}°",
                            BurnStart - now, _coastTries, _calm.QuietAxis, _calm.QuietBend));
                        Calming = false;
                        StartWarp(BurnStart - Burn.TurnLead, now);
                        _coastWarping = true;
                    }
                    else
                    {
                        Calming = true;
                        RecordSwing();
                    }
                    Swing = _calm.Swing;
                    break;

                case Phase.Align:
                    Calming = false;
                    if (Angle < AlignedAngle && _vessel.angularVelocity.magnitude < 0.05f)
                    {
                        if (!_aligned)
                        {
                            // Встал на цель впервые: скорость разворота и запас
                            // ускорения - один раз, а не каждый кадр ожидания.
                            _aligned = true;
                            MeasureTurnRate(now);
                            _lead = WarpLead(now);
                            _calm.Reset();
                        }
                        SwingProbe.Feed(_vessel, _calm);
                        if (BurnStart - now <= _lead + Burn.WarpMinRun)
                        {
                            Current = Phase.Wait;
                        }
                        else if (_holdCalm || WarpHeld())
                        {
                            Calming = false;
                            _calm.Disturb();
                        }
                        else if (_calm.Step(Time.deltaTime))
                        {
                            // Упаковка на ускорение замораживает аппарат как есть -
                            // и изогнутым, если он сильно качался (CalmWatch).
                            Debug.Log(_calm.GaveUp
                                ? string.Format(CultureInfo.InvariantCulture,
                                    "[KerbNavigator] аппарат не успокоился за {0:0} с (размах {1:0.00}°, скорость {2:0.00}°/с) - ускоряю как есть",
                                    CalmWatch.MaxWait, _calm.Swing, SwingRate())
                                : string.Format(CultureInfo.InvariantCulture,
                                    "[KerbNavigator] размах меньше {0:0}° - ускоряю, ждал {1:0} с: ось {2:0.00}°, изгиб {3:0.00}°, скорость {4:0.00}°/с{5}",
                                    CalmWatch.Limit, _calm.Waited, _calm.QuietAxis, _calm.QuietBend, SwingRate(),
                                    _calm.Flexed ? string.Format(CultureInfo.InvariantCulture, ", прежде размах {0:0.00}°", _calm.Swing) : string.Empty));
                            if (AltitudeBlocks())
                            {
                                _altitudeWait = true;
                                Current = Phase.Wait;
                            }
                            else
                            {
                                StartWarp(BurnStart - _lead, now);
                                Current = Phase.Warp;
                            }
                        }
                        else
                        {
                            Calming = true;
                            RecordSwing();
                        }
                        Swing = _calm.Swing;
                    }
                    else
                    {
                        if (_aligned)
                        {
                            _calm.Disturb();
                        }
                        if (now >= BurnStart - Burn.WarpMargin)
                        {
                            Current = Phase.Wait;
                        }
                    }
                    break;

                case Phase.Warp:
                    GuardWarp(now);
                    _alarmBreak.See(NodeReminder.FirstStop(_vessel, _warpFrom, _warpTarget));
                    if (Burn.WarpOver(Time.realtimeSinceStartup - _warpAt, TimeWarp.CurrentRateIndex == 0, _vessel.packed,
                        now >= BurnStart))
                    {
                        // Только что распакован: держать нынешнюю ось, пока детали
                        // улягутся, потом доворачивать (Settle).
                        Unpacked(now);
                        Current = Phase.Wait;
                        if (_alarmBreak.Ended(now, BurnStart - now, _lead))
                        {
                            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                                "[KerbNavigator] ускорение остановил будильник, до разгона {0:0} с - после него ускорю снова",
                                BurnStart - now));
                        }
                    }
                    break;

                case Phase.Wait:
                    if (now >= BurnStart && Angle < BurnAngle)
                    {
                        _watch = new BurnWatch(Remaining);
                        Planned = Remaining;
                        if (Long && !_turn)
                        {
                            // Предел - с запасом от расхода по модели: долгий разгон
                            // тратит больше Δv узла, и это не поломка.
                            double expected = double.IsNaN(Predicted) ? Planned : Math.Max(Planned, Predicted);
                            _longWatch = new LongBurnWatch(Energy(), PlanEnergy(), _node.DeltaV.magnitude,
                                _vessel.obt_speed, LongBurnWatch.Overrun * expected);
                            // По времени узла (UT). Прежде - getOrbitalSpeedAt(UT), а
                            // он ждёт время от перицентра (getRelativePositionAtT):
                            // на круговой орбите разницы нет, а на вытянутой
                            // 80 × 8 963 км отлёт показал «осталось 3 032 м/с» при
                            // узле 1 774 и 1 709 на навболе (2026-10-30).
                            _nodeSpeed = _vessel.orbit.getOrbitalVelocityAtUT(_node.UT).magnitude;
                            _pitchRate = 0.0;
                            _pitchAt = now;
                            _correctAt = now;
                        }
                        ThrustReference.Take(this, _vessel);
                        BurnProbe.Start(_vessel, Remaining, Angle);
                        // Тяга растёт от нуля, а не встаёт сразу на полную.
                        _throttle = 0f;
                        WarpHeldBy = null;
                        Current = Phase.Burn;
                    }
                    else if (_alarmBreak.Pending)
                    {
                        // Будильник снял ускорение. Второе тем временем не спрашивать: оно сочло бы первое отменённым и
                        // больше не пробовало бы.
                        if (AlarmBreakOver(now))
                        {
                            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                                "[KerbNavigator] будильник отзвонил - ускоряю снова, до разгона {0:0} с", BurnStart - now));
                            if (AltitudeBlocks())
                            {
                                _altitudeWait = true;
                            }
                            else
                            {
                                StartWarp(BurnStart - _lead, now);
                                Current = Phase.Warp;
                            }
                        }
                    }
                    else if (_altitudeWait && !_longVessel && !WarpHeld() && BurnStart - now > _lead + Burn.WarpMinRun
                        && TimeWarp.fetch.GetMaxRateForAltitude(_vessel.altitude, _vessel.mainBody) > 0)
                    {
                        _altitudeWait = false;
                        Debug.Log(string.Format(CultureInfo.InvariantCulture,
                            "[KerbNavigator] высота {0:0.0} км позволяет ускорение - ускоряю, до разгона {1:0} с",
                            _vessel.altitude / 1000.0, BurnStart - now));
                        StartWarp(BurnStart - _lead, now);
                        Current = Phase.Warp;
                    }
                    else if (!_longVessel && !WarpHeld() && LastWarpDue(now))
                    {
                        Debug.Log(string.Format(CultureInfo.InvariantCulture,
                            "[KerbNavigator] развёрнут и спокоен за {0:0} с до разгона - ускоряю ещё раз, до {1:0} с: ось {2:0.00}°, изгиб {3:0.00}°",
                            BurnStart - now, LastWarpWatch.Lead, _lastWarp.Calm.QuietAxis, _lastWarp.Calm.QuietBend));
                        StartWarp(BurnStart - LastWarpWatch.Lead, now);
                        Current = Phase.Warp;
                    }
                    break;

                case Phase.Burn:
                    if (_capture && now >= _correctAt)
                    {
                        _correctAt = now + CaptureEvery;
                        CorrectCapture(now);
                    }
                    if (DebugMode.On && now >= _probeAt)
                    {
                        _probeAt = now + 1.0;
                        BurnProbe.Tick(_vessel, Remaining, Angle, _throttle);
                    }
                    if (!CheckThrust())
                    {
                        return;
                    }
                    break;
            }

            if (_vessel == FlightGlobals.ActiveVessel)
            {
                FlightInputHandler.state.mainThrottle = _throttle;
            }
        }

        /// <summary>
        /// Шаг физики: тяга по остатку. Вне разгона - ноль: пока разворот и
        /// ожидание, двигатели не должны работать, что бы ни стояло на рычаге.
        /// </summary>
        private void Drive(FlightCtrlState state)
        {
            if (Current != Phase.Burn || _finished || _stalled || _node == null || _vessel == null)
            {
                state.mainThrottle = 0f;
                return;
            }

            double mass = _vessel.totalMass;
            double maxThrust = AutoStaging.MaxThrust(_engines);
            double step = TimeWarp.fixedDeltaTime;
            Vector3d facing = _vessel.ReferenceTransform.up;
            Vector3d aim;
            double remaining;
            BurnVerdict verdict;

            // Хвост обычного разгона (Burn.FinalRemaining) - доля остатка вдоль
            // оси. У долгого хвоста нет: остаток - по энергии, ось держит Steer.
            double tail = double.NaN;
            if (Long && !_turn && _longWatch != null)
            {
                aim = LongAim();
                double energy = Energy();
                double speed = _vessel.obt_speed;
                double delivered = mass > 0.0 ? AutoStaging.Thrust(_engines) / mass * step : 0.0;
                verdict = _longWatch.Step(energy, delivered, step, _throttle);
                remaining = _longWatch.Remaining(energy, speed);
                Delivered = _longWatch.Delivered;
                // Тяга - по недостаче на нынешнюю скорость, а показ - в Δv узла:
                // в начале он равен узлу, как на навболе (LongBurnWatch.Equivalent).
                Remaining = _longWatch.Equivalent(energy, _nodeSpeed);
            }
            else
            {
                Vector3d burn = BurnVector();
                aim = burn;
                remaining = burn.magnitude;
                verdict = _watch.Step(V(burn), V(facing), _throttle, step);
                if (remaining < Burn.FinalRemaining)
                {
                    tail = Vector3d.Dot(burn, facing);
                }
                Remaining = remaining;
            }

            if (verdict == BurnVerdict.Done)
            {
                _throttle = 0f;
                _finished = true;
            }
            else if (verdict == BurnVerdict.Stalled)
            {
                _throttle = 0f;
                _stalled = true;
            }
            else
            {
                // Работающих двигателей нет - ступень выгорела или их ещё не
                // включали: рычаг вверх, чтобы Update увидел, что тяги при
                // открытом рычаге нет (при нуле выгорание не заметить), и
                // переключил ступень. Её двигатели начнут с нуля: при
                // переключении тяга сбрасывается (CheckThrust).
                double target;
                if (maxThrust <= 0.0 || mass <= 0.0)
                {
                    target = 1.0;
                }
                else if (!double.IsNaN(tail))
                {
                    // Хвост - без ожидания разворота: то, что вбок, тяга по оси
                    // не выберет и не испортит, а разворот ради десятых м/с у
                    // станции шёл без конца (2026-10-30).
                    target = Burn.Throttle(tail, maxThrust / mass);
                }
                else
                {
                    double angle = Vector3d.Angle(facing, aim);
                    target = Burn.Throttle(remaining, maxThrust / mass) * Burn.AngleShare(angle, BurnAngle, DriftAngle);
                    if (_capture)
                    {
                        // Торможение задумано не на полной тяге: остальное - резерв на опоздание (CaptureBurn.Margin).
                        target *= _captureShare;
                    }
                }
                _throttle = (float)Burn.Rise(_throttle, target, step);
            }
            state.mainThrottle = _throttle;
        }

        /// <summary>
        /// Шаг физики, до SAS: цель SAS. У обычного разгона - остаток узла, как
        /// у самого режима «на узел», у долгого - направление узла относительно
        /// нынешней орбиты (<see cref="LongAim"/>); после ускорения цель
        /// немного стоит (<see cref="Settle"/>). Прежде (до 2026-10-30) цель
        /// подменялась только у долгого. SAS при этом в режиме «на узел» (<see cref="HoldMode"/>),
        /// а его цель - метку узла - игра ставит раз в кадр
        /// (<c>VesselAutopilot.Update</c>); здесь она подменяется перед каждым
        /// расчётом SAS: тот висит на <c>OnAutopilotUpdate</c>, а он идёт после
        /// <c>OnPreAutopilotUpdate</c>.
        /// <para>
        /// Прежде (до 2026-10-30) SAS стоял на удержании, а ему на каждом шаге
        /// задавался поворот к цели (<c>LockRotation</c>). Удержание далёкую цель
        /// не догоняет: в его режиме (<c>lockedMode</c>) направление
        /// <c>targetOrientation</c> не читается вовсе, а подойдя к повороту,
        /// оно сдаётся (<c>StabilityDecay</c>: фиксирует нынешний поворот, гасит
        /// вращение, сбрасывает регуляторы). Большая станция так и «бестолково
        /// вращалась», а вручную «на узел» шла ровно: в режимах с целью
        /// (<c>lockedMode = false</c>) тангаж и рыскание SAS ведёт к
        /// <c>targetOrientation</c> своим разворотом с выбегом.
        /// </para>
        /// </summary>
        private void Steer(FlightCtrlState state)
        {
            if (Current == Phase.Idle || _vessel == null || _node == null || _vessel.Autopilot == null
                || _vessel.ReferenceTransform == null)
            {
                return;
            }
            Vector3d aim = Long && !_turn ? LongAim() : BurnVector();
            if (Current != Phase.Burn)
            {
                aim = Settle(aim);
            }
            if (aim.sqrMagnitude > 1e-12)
            {
                _vessel.Autopilot.SAS.SetTargetOrientation(aim, false);
            }
        }

        /// <summary>
        /// Цель SAS до разгона (2026-10-30). Пока идёт ускорение, цель -
        /// нынешняя ось: после распаковки она не должна оказаться в стороне на
        /// угол ухода. После ускорения цель <see cref="Burn.SettleTime"/> с стоит
        /// на месте - детали улягутся. Дальше - направление разгона сразу:
        /// поворачивает SAS со своей скоростью, как в игре. С 2026-10-30 у
        /// аппарата тяжелее 100 т цель шла к направлению не быстрее 0,4°/с -
        /// большая станция дважды развалилась, когда SAS после ускорения
        /// доворачивал её во всю силу. Снято 2026-11-01 по просьбе автора:
        /// «Дюнолет» (196 т) поворачивал к узлу так долго, что автор заснул.
        /// </summary>
        private Vector3d Settle(Vector3d aim)
        {
            // До часа до разгона (Phase.Coast, 2026-11-11) - тоже нынешняя ось: в ожидании ускорения взята один раз и
            // держится, чтобы аппарат успокоился, а в самом ускорении идёт за аппаратом, как в Phase.Warp.
            bool warping = Current == Phase.Warp || (Current == Phase.Coast && _coastWarping);
            if (_steerAim.sqrMagnitude < 0.25 || warping)
            {
                _steerAim = _vessel.ReferenceTransform.up;
            }
            if (aim.sqrMagnitude > 1e-12)
            {
                _lastAim = aim.normalized;
            }
            if (warping || Current == Phase.Coast || Planetarium.GetUniversalTime() < _settleUntil || _holdCalm
                || aim.sqrMagnitude < 1e-12)
            {
                return _steerAim;
            }
            if (_slowTurn)
            {
                // Длинная связка после распаковки (LongVessel, 2026-12-08): цель SAS идёт к узлу не быстрее 0,4°/с,
                // и SAS видит малую ошибку, а не весь уход за ускорение сразу.
                Vector3d to = aim.normalized;
                float step = (float)(LongVessel.Step(Time.deltaTime) * Math.PI / 180.0);
                _steerAim = ((Vector3d)Vector3.RotateTowards(_steerAim, to, step, 0f)).normalized;
                if (Vector3d.Angle(_steerAim, to) < 0.05)
                {
                    _slowTurn = false;
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "[KerbNavigator] доворот после ускорения кончился через {0:0} с после распаковки, до узла {1:0.0}°",
                        Planetarium.GetUniversalTime() - _unpackedAt, Angle));
                }
                return _steerAim;
            }
            _steerAim = aim.normalized;
            return _steerAim;
        }

        /// <summary>
        /// Переключатель «Безопасный поворот» (<see cref="SafeTurnChoice"/>, 2026-12-08) читается каждый кадр: автор
        /// меняет его и на ходу. Выключил посреди покоя или медленного доворота - оба снимаются, цель SAS сразу на узле.
        /// Включил - действует со следующей распаковки.
        /// </summary>
        private void SyncSafeTurn()
        {
            bool on = SafeTurnChoice.On(_vessel);
            if (on == _longVessel)
            {
                return;
            }
            _longVessel = on;
            if (!on)
            {
                _holdCalm = false;
                _slowTurn = false;
            }
            LogSafeTurn("переключатель");
        }

        /// <summary>Строка журнала: включён ли безопасный поворот и что он делает.</summary>
        private void LogSafeTurn(string why)
        {
            Debug.Log(_longVessel
                ? string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] безопасный поворот ({0}): {1:0.0} м, деталей {2} - после ускорения ось стоит до покоя "
                    + "(не дольше {3:0} с), доворот не быстрее {4:0.0}°/с, второго ускорения нет",
                    why, _span, _vessel.parts.Count, LongVessel.HoldMax, LongVessel.Rate)
                : string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] безопасный поворот выключен ({0}): {1:0.0} м, деталей {2} - поворот со скоростью SAS",
                    why, _span, _vessel.parts.Count));
        }

        /// <summary>
        /// Аппарат только что распакован после ускорения: ось стоит <see cref="Burn.SettleTime"/>, а при безопасном
        /// повороте (<see cref="LongVessel"/>, 2026-12-08) - пока не успокоится, потом доворот медленный.
        /// </summary>
        private void Unpacked(double now)
        {
            SyncSafeTurn();
            _settleUntil = now + Burn.SettleTime;
            _steerAim = Vector3d.zero;
            if (!_longVessel)
            {
                return;
            }
            _holdCalm = true;
            _slowTurn = true;
            _unpackCalm.Reset();
            _unpackedAt = now;
            _unpackRecordAt = 0f;
        }

        /// <summary>
        /// Длинная связка после распаковки: покой (не меньше <see cref="Burn.SettleTime"/>, не дольше
        /// <see cref="LongVessel.HoldMax"/>) и строка журнала раз в секунду <see cref="LongVessel.Record"/> с.
        /// </summary>
        private void WatchUnpack(double now)
        {
            if (double.IsNaN(_unpackedAt) || now - _unpackedAt > LongVessel.Record + LongVessel.HoldMax || _vessel.packed)
            {
                return;
            }
            SwingProbe.Feed(_vessel, _unpackCalm);
            bool calm = _unpackCalm.Step(Time.deltaTime);
            double since = now - _unpackedAt;
            if (_holdCalm && now >= _settleUntil && (calm || since >= LongVessel.HoldMax))
            {
                _holdCalm = false;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] после распаковки {0}: {1:0} с, размах {2:0.00}° (ось {3:0.00}°, изгиб {4:0.00}°) - доворачиваю не быстрее {5:0.0}°/с, до узла {6:0.0}°",
                    calm ? "успокоился" : "не успокоился, доворачиваю как есть", since, _unpackCalm.Swing, _unpackCalm.QuietAxis,
                    _unpackCalm.QuietBend, LongVessel.Rate, Angle));
            }
            if (since <= LongVessel.Record && Time.realtimeSinceStartup >= _unpackRecordAt)
            {
                _unpackRecordAt = Time.realtimeSinceStartup + 1f;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] после распаковки {0:0.0} с: размах {1:0.00}° (ось {2:0.00}°, изгиб {3:0.00}°), скорость {4:0.00}°/с, "
                    + "до узла {5:0.0}°, цель SAS от узла {6:0.0}°, {7}",
                    since, _unpackCalm.Swing, _unpackCalm.QuietAxis, _unpackCalm.QuietBend, SwingRate(), Angle,
                    _lastAim.sqrMagnitude > 0.5 && _steerAim.sqrMagnitude > 0.5 ? Vector3d.Angle(_steerAim, _lastAim) : double.NaN,
                    _holdCalm ? "ось стоит" : _slowTurn ? "доворачиваю" : "на узле"));
            }
        }

        /// <summary>
        /// Ускорение само не сбавляется к цели (2026-12-09, станция Дюнолет, 1056 деталей): «Warping to UT» до часа до разгона,
        /// а строки «Real-time resumed» нет - ускорение игры (<c>autoWarpTo</c>) прервалось, кратность осталась высокой,
        /// и время ушло на 3534 с дальше цели, до 66 с до разгона; станция с безопасным поворотом (не быстрее 0,4°/с) не
        /// успела развернуться на 22°. Почему прервалось, журнал не говорит. Теперь: до цели меньше полсекунды хода на
        /// нынешней кратности - нормальное ускорение так близко уже идёт медленнее, значит его никто не ведёт: просим
        /// <c>WarpTo</c> заново, он сбавит сам. Цель пройдена, а ускорение идёт - останавливаем.
        /// </summary>
        private void GuardWarp(double now)
        {
            if (TimeWarp.fetch == null || double.IsNaN(_warpTarget) || TimeWarp.CurrentRateIndex == 0
                || TimeWarp.WarpMode != TimeWarp.Modes.HIGH)
            {
                return;
            }
            double left = _warpTarget - now;
            if (left <= 0.0)
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] ускорение ×{0:0} прошло цель на {1:0} с - останавливаю", TimeWarp.CurrentRate, -left));
                TimeWarp.fetch.CancelAutoWarp(0, false);
                if (TimeWarp.CurrentRateIndex > 0)
                {
                    TimeWarp.SetRate(0, false, true);
                }
                return;
            }
            if (left < TimeWarp.CurrentRate * 0.5 && Time.realtimeSinceStartup >= _guardAt)
            {
                _guardAt = Time.realtimeSinceStartup + 1f;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] ускорение ×{0:0} не сбавляется, до цели {1:0} с - прошу ускорение заново", TimeWarp.CurrentRate,
                    left));
                TimeWarp.fetch.WarpTo(_warpTarget, 8.0, 2.5);
            }
        }

        /// <summary>Попросить игру ускорить время до <paramref name="target"/> (UT).</summary>
        private void StartWarp(double target, double now)
        {
            _warpFrom = now;
            _warpTarget = target;
            _alarmBreak.Reset();
            TimeWarp.fetch.WarpTo(target, 8.0, 2.5);
            _warpAt = Time.realtimeSinceStartup;
        }

        /// <summary>
        /// Пора ли ускорить снова после будильника (<see cref="AlarmBreak"/>): пауза снята, аппарат на узле и спокоен, -
        /// те же условия, что у первого ускорения.
        /// </summary>
        private bool AlarmBreakOver(double now)
        {
            bool busy = FlightDriver.Pause || _vessel.packed || TimeWarp.CurrentRateIndex != 0 || _holdCalm
                        || Angle >= AlignedAngle || _vessel.angularVelocity.magnitude >= 0.05f || WarpHeld();
            if (!busy)
            {
                SwingProbe.Feed(_vessel, _alarmBreak.Calm);
            }
            return _alarmBreak.Step(busy, now, BurnStart - now, _lead, Time.deltaTime);
        }

        /// <summary>
        /// Высота не даёт ускорения времени (<see cref="_altitudeWait"/>): строка журнала с высотой и пределом ×5.
        /// </summary>
        private bool AltitudeBlocks()
        {
            if (TimeWarp.fetch == null || TimeWarp.fetch.GetMaxRateForAltitude(_vessel.altitude, _vessel.mainBody) > 0)
            {
                return false;
            }
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] не ускоряю время: высота {0:0.0} км, у {1} ускорение с {2:0.0} км - жду высоты",
                _vessel.altitude / 1000.0, _vessel.mainBody.bodyName,
                TimeWarp.fetch.GetAltitudeLimit(1, _vessel.mainBody) / 1000.0));
            return true;
        }

        /// <summary>
        /// Рядом распакован длинный чужой аппарат - ускорять нельзя (<see cref="WarpNeighbours"/>, 2026-12-08): ускорение
        /// упаковало бы и его, а распаковка рывком ломает слабые соединения. Станция DSM-Dres-People развалилась так у
        /// сближения через 8 с после второго ускорения. Смену соседа пишет в журнал один раз. Длину соседа помнит
        /// <see cref="SafeTurnChoice.Length"/>: замер по всем парам деталей каждый кадр дорог.
        /// </summary>
        private bool WarpHeld()
        {
            Vessel near = null;
            List<Vessel> loaded = FlightGlobals.VesselsLoaded;
            for (int i = 0; i < loaded.Count; i++)
            {
                Vessel v = loaded[i];
                if (v != null && v != _vessel && !v.packed && WarpNeighbours.Blocks(SafeTurnChoice.Length(v), v.packed))
                {
                    near = v;
                    break;
                }
            }
            string name = near != null ? near.GetDisplayName() : null;
            if (name != WarpHeldBy)
            {
                Debug.Log(near != null
                    ? string.Format(CultureInfo.InvariantCulture,
                        "[KerbNavigator] не ускоряю время: рядом распакован «{0}», длина {1:0.0} м, деталей {2}, до него {3:0} м - ускорение упаковало бы и его",
                        name, SafeTurnChoice.Length(near), near.parts.Count, Vector3d.Distance(near.GetWorldPos3D(), _vessel.GetWorldPos3D()))
                    : "[KerbNavigator] длинного соседа рядом больше нет - ускорять можно");
            }
            WarpHeldBy = name;
            WarpHeldLength = near != null ? SafeTurnChoice.Length(near) : 0.0;
            return near != null;
        }

        /// <summary>
        /// Пора ли второе ускорение (<see cref="LastWarpWatch"/>). Аппарат упакован
        /// или кратность не сброшена - в ожидании это ускорение вручную. В атмосфере
        /// игра ускоряет физикой (<c>Modes.LOW</c>).
        /// </summary>
        private bool LastWarpDue(double now)
        {
            if (_lastWarp.Over)
            {
                return false;
            }
            bool warping = _vessel.packed || TimeWarp.CurrentRateIndex != 0;
            if (!warping)
            {
                SwingProbe.Feed(_vessel, _lastWarp.Calm);
            }
            return _lastWarp.Step(warping, TimeWarp.WarpMode != TimeWarp.Modes.HIGH, BurnStart - now, _lead,
                Angle < AlignedAngle, Time.deltaTime);
        }

        /// <summary>
        /// Наибольшая скорость качания сейчас, °/с: вращение аппарата или изгиб. Решает размах, а скорость только в
        /// журнале: из двух чисел виден период качания, около π · размах / скорость. Его ещё ни разу не записывали.
        /// </summary>
        private double SwingRate()
        {
            return Math.Max(_vessel.angularVelocity.magnitude, Flex(_vessel)) * 180.0 / Math.PI;
        }

        /// <summary>С отладкой - раз в секунду, пока ждёт: как менялся размах за всё ожидание.</summary>
        private void RecordSwing()
        {
            if (!DebugMode.On || Time.realtimeSinceStartup < _swingRecordAt)
            {
                return;
            }
            _swingRecordAt = Time.realtimeSinceStartup + 1f;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] покой: ждал {0:0} с, размах {1:0.00}°, в окне ось {2:0.00}°, изгиб {3:0.00}°, скорость {4:0.00}°/с, изгиб выходил за предел: {5}",
                _calm.Waited, _calm.Swing, _calm.QuietAxis, _calm.QuietBend, SwingRate(), _calm.Flexed));
        }

        /// <summary>
        /// Изгиб аппарата - наибольшее вращение детали относительно корневой,
        /// рад/с: качается связка - её детали вращаются друг относительно друга,
        /// даже когда аппарат в целом стоит. Решает не он, а размах
        /// (<see cref="CalmWatch"/>, 2026-11-04); эта скорость - для журнала.
        /// </summary>
        internal static double Flex(Vessel vessel)
        {
            Part root = vessel.rootPart;
            if (root == null || root.rb == null)
            {
                return 0.0;
            }
            Vector3 baseRate = root.rb.angularVelocity;
            double max = 0.0;
            foreach (Part part in vessel.parts)
            {
                if (part != null && part.rb != null)
                {
                    max = Math.Max(max, (part.rb.angularVelocity - baseRate).magnitude);
                }
            }
            return max;
        }

        /// <summary>
        /// Долгий ли разгон - по свежей длительности (<see cref="Burn.IsLong"/>).
        /// Обычный SAS ведёт к остатку узла, долгий - к направлению узла
        /// относительно орбиты (<see cref="Steer"/>). Долгим разгон только
        /// становится: туда-обратно у порога ось металась бы между двумя
        /// направлениями. С этой минуты разворот идёт к другой цели - и скорость
        /// разворота, запас ускорения и покой считаются заново.
        /// </summary>
        private void CheckLong()
        {
            if (!Long && Burn.IsLong(Burn.LongerSide(_node.UT - BurnStart, Duration), NodeRate()))
            {
                Long = true;
                DetectTurn();
                _alignFrom = double.NaN;
                _aligned = false;
            }
        }

        /// <summary>
        /// Угловая скорость аппарата у узла, рад/с: |r × v| / r². У вытянутой
        /// орбиты в перицентре она в десятки раз больше средней по витку - по
        /// ней, а не по периоду, разгон в перицентре и долгий. У незамкнутой
        /// орбиты - <c>NaN</c>: долгое торможение с неё - своё (<see cref="EstimateCapture"/>, 2026-12-23).
        /// </summary>
        private double NodeRate()
        {
            Orbit orbit = _vessel.orbit;
            if (orbit.eccentricity >= 1.0)
            {
                return double.NaN;
            }
            Vector3d r = orbit.getRelativePositionAtUT(_node.UT);
            Vector3d v = orbit.getOrbitalVelocityAtUT(_node.UT);
            return Vector3d.Cross(r, v).magnitude / r.sqrMagnitude;
        }

        /// <summary>
        /// Скорость разворота - по первому развороту к узлу, средняя, с набором
        /// и гашением вращения: так аппарат и будет доворачивать после
        /// ускорения. Разворот меньше 10° - доводка, его не мерить.
        /// </summary>
        private void MeasureTurnRate(double now)
        {
            double turned = _alignFrom - Angle;
            double elapsed = now - _alignAt;
            if (double.IsNaN(turned) || turned < MeasureTurn || elapsed <= 0.0)
            {
                return;
            }
            _turnRate = turned / elapsed;
            _turnRateOf = _vessel.id;
        }

        /// <summary>
        /// За сколько секунд до начала кончить ускорение времени (2026-10-30):
        /// выдержка, 30 с на доводку и разворот на угол, на который аппарат
        /// уйдёт за ускорение (<see cref="Burn.WarpLead"/>), - со скоростью,
        /// измеренной на первом развороте. Ниже высоты, где система отсчёта
        /// вращается с телом
        /// (<c>CelestialBody.inverseRotThresholdAltitude</c>, у Кербина 100 км),
        /// упакованный аппарат поворачивается вместе с планетой: станция с 80 км
        /// после 2 000 с ускорения ушла на 33° и за 30 с довернуть не успевала.
        /// </summary>
        private double WarpLead(double now)
        {
            CelestialBody body = _vessel.mainBody;
            double drift = Burn.FrameDrift(RotatingSeconds(now, BurnStart - Burn.WarpMargin), body.rotationPeriod);
            double rate = _turnRate;
            // Длинная связка (LongVessel, 2026-12-08): после распаковки ждёт покоя до 30 с и доворачивает не быстрее 0,4°/с.
            double lead = _longVessel ? LongVessel.WarpLead(drift, rate) : Burn.WarpLead(drift, rate);
            if (lead > Burn.SettleTime + Burn.WarpMargin + 1.0)
            {
                Debug.Log(string.Format("[KerbNavigator] ускорение закончу за {0:0} с до разгона: за него аппарат уйдёт на " +
                                        "{1:0}° (ниже {2:0} км система отсчёта вращается с {3}), разворот {4}",
                    lead, drift, body.inverseRotThresholdAltitude / 1000.0, body.bodyName,
                    double.IsNaN(rate) ? "не измерен" : rate.ToString("0.00") + "°/с"));
            }
            return lead;
        }

        /// <summary>
        /// Сколько секунд из [<paramref name="from"/>, <paramref name="to"/>]
        /// аппарат проведёт ниже высоты, где система отсчёта вращается с телом, -
        /// по точкам нынешней орбиты.
        /// </summary>
        private double RotatingSeconds(double from, double to)
        {
            CelestialBody body = _vessel.mainBody;
            if (!body.rotates || to <= from)
            {
                return 0.0;
            }
            double step = (to - from) / FrameSamples;
            int below = 0;
            for (int i = 0; i < FrameSamples; i++)
            {
                double altitude = _vessel.orbit.getRelativePositionAtUT(from + (i + 0.5) * step).magnitude - body.Radius;
                if (altitude < body.inverseRotThresholdAltitude)
                {
                    below++;
                }
            }
            return below * step;
        }

        /// <summary>
        /// Долгий разгон по модели (<see cref="LongBurn.Plan"/>): начало
        /// сдвинуто так, чтобы орбита после разгона смотрела «вдаль» туда же,
        /// куда план узла, - за половину Δv до узла выход ушёл бы вперёд на
        /// десятки градусов; длительность и расход - с потерями долгого
        /// разгона. Не подобрать - остаётся по половине Δv.
        /// </summary>
        private void EstimateLong(List<BurnStage> stages)
        {
            Orbit plan = _node.nextPatch;
            if (plan == null)
            {
                SayLongWhy("у узла нет следующего участка орбиты");
                return;
            }
            double now = Planetarium.GetUniversalTime();
            Orbit orbit = _vessel.orbit;
            OrbitShape shape = OrbitShape.Of(V(orbit.getRelativePositionAtUT(now)), V(orbit.getOrbitalVelocityAtUT(now)),
                _vessel.mainBody.gravParameter, now);
            double start, duration, used;
            string why;
            if (!LongBurn.Plan(shape, V(plan.getRelativePositionAtUT(_node.UT)), V(plan.getOrbitalVelocityAtUT(_node.UT)),
                V(_node.DeltaV), stages, BurnStart, out start, out duration, out used, out why))
            {
                SayLongWhy(why);
                return;
            }
            double lag = Burn.SpoolLag(duration);
            BurnStart = start - lag;
            Duration = duration + lag;
            Predicted = used;
        }

        /// <summary>
        /// Долгое торможение с гиперболы (2026-12-23): начало и угол по модели (<see cref="CaptureBurn.Plan"/>). Прежде такой
        /// разгон долгим не считался, начинался за половину Δv и тянул по остатку узла: с 6 км/с у Дреса вместо круговой
        /// 100 км выходило 48 × 209. Не подобрать - остаётся как прежде, причина в журнале. Пока аппарат не вошёл в сферу
        /// тела, у которого узел, считать не от чего.
        /// </summary>
        private void EstimateCapture(List<BurnStage> stages)
        {
            PlanCapture(stages);
            if (_capture)
            {
                BurnStart = _captureStart;
                Duration = _captureTime;
            }
        }

        private void PlanCapture(List<BurnStage> stages)
        {
            Orbit after = _node.nextPatch;
            if (after == null || _node.patch == null || after.referenceBody != _vessel.mainBody
                || _node.patch.referenceBody != _vessel.mainBody)
            {
                return;
            }
            double now = Planetarium.GetUniversalTime();
            double mu = _vessel.mainBody.gravParameter;
            Orbit orbit = _vessel.orbit;
            OrbitShape shape = OrbitShape.Of(V(orbit.getRelativePositionAtUT(now)), V(orbit.getOrbitalVelocityAtUT(now)), mu, now);
            OrbitShape plan = OrbitShape.Of(V(after.getRelativePositionAtUT(_node.UT)), V(after.getOrbitalVelocityAtUT(_node.UT)),
                mu, _node.UT);
            if (!CaptureBurn.Applies(shape, plan)
                || !_capture && !Burn.IsLong(Burn.LongerSide(_node.UT - BurnStart, Duration), CaptureBurn.Rate(plan)))
            {
                return;
            }

            double stock = 0.0;
            foreach (BurnStage stage in stages)
            {
                stock += stage.DeltaV;
            }
            string key = string.Format(CultureInfo.InvariantCulture, "{0:0.0} {1:0} {2:0} {3:0} {4:0.0000}",
                _node.DeltaV.magnitude, _node.UT, stock, shape.Periapsis / 100.0, shape.Eccentricity);
            if (key == _captureFor)
            {
                return;
            }
            _captureFor = key;

            double start, pitch;
            CaptureBurn.End end;
            string why;
            if (CaptureBurn.Plan(shape, plan, V(_node.DeltaV), stages, BurnStart, out start, out pitch, out end, out why))
            {
                double lag = Burn.SpoolLag(end.Duration);
                _capturePlan = plan;
                _captureStages = stages;
                _captureStart = start - lag;
                _captureTime = end.Duration + lag;
                _pitch = pitch;
                _pitchRate = 0.0;
                _captureShare = CaptureBurn.Margin;
                Predicted = end.Used;
                Arc = end.Arc * 180.0 / Math.PI;
                if (!_capture)
                {
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "[KerbNavigator] торможение с гиперболы: начало за {0:0} с до узла (за половину Δv - {1:0}), длится {2:0} с, "
                        + "угол {3:0.0}°, потратит {4:0} м/с при узле {5:0}, пройдёт {6:0}°, не ниже {7:0.0} км",
                        _node.UT - _captureStart, _node.UT - BurnStart, _captureTime, pitch * 180.0 / Math.PI, end.Used,
                        _node.DeltaV.magnitude, Arc, (end.Lowest - _vessel.mainBody.Radius) / 1000.0));
                    // Как в CheckLong: разворот с этой минуты - к другой цели.
                    _capture = true;
                    Long = true;
                    _alignFrom = double.NaN;
                    _aligned = false;
                }
            }
            else
            {
                // Уже подобранное раньше остаётся: ступени и орбита те же, не сошёлся только этот раз.
                SayLongWhy(why);
            }
        }

        /// <summary>
        /// Угол торможения заново из настоящего положения: ступени - те, что были в начале, за вычетом отданного (расчёт игры
        /// после каждой ступени какое-то время не готов).
        /// </summary>
        private void CorrectCapture(double now)
        {
            double pitch = _pitch + _pitchRate * (now - _pitchAt);
            double rate = _pitchRate;
            double share = _captureShare;
            double left;
            Orbit orbit = _vessel.orbit;
            bool found = CaptureBurn.Correct(V(orbit.getRelativePositionAtUT(now)), V(orbit.getOrbitalVelocityAtUT(now)),
                _capturePlan, V(_node.DeltaV), Burn.After(_captureStages, Delivered), ref share, ref pitch, ref rate, out left);
            if (found)
            {
                _captureShare = share;
                _pitch = pitch;
                _pitchRate = rate;
                _pitchAt = now;
            }
            if (DebugMode.On)
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] торможение: тяга {4:0.0} %, угол {0:0.0}°, {1:0.000}°/с, ещё {2:0} с{3}", pitch * 180.0 / Math.PI,
                    rate * 180.0 / Math.PI, left, found ? string.Empty : ", всё прежнее", 100.0 * _captureShare));
            }
        }

        /// <summary>
        /// Почему модели долгого разгона нет (2026-12-06): «потратит NaN м/с» в строке запуска ничего не объясняло. Оценка
        /// повторяется раз в несколько секунд, поэтому строка - только когда причина новая.
        /// </summary>
        private void SayLongWhy(string why)
        {
            if (why == _longWhy)
            {
                return;
            }
            _longWhy = why;
            Debug.Log("[KerbNavigator] долгий разгон: модели нет, начало " + (_capture ? "прежнее" : "по половине Δv") + " - " + why);
        }

        private static Vec3 V(Vector3d v)
        {
            return new Vec3(v.x, v.y, v.z);
        }

        /// <summary>
        /// Режим SAS - «на узел», и у долгого разгона тоже: его цель подменяет
        /// <see cref="Steer"/>. Держится, пока идёт исполнение: SAS могли
        /// выключить или переключить.
        /// </summary>
        private void HoldMode()
        {
            const VesselAutopilot.AutopilotMode mode = VesselAutopilot.AutopilotMode.Maneuver;
            VesselAutopilot autopilot = _vessel.Autopilot;
            bool sas = _vessel.ActionGroups[KSPActionGroup.SAS];
            if (autopilot.Mode == mode && sas)
            {
                _standIn = null;
                return;
            }
            if (autopilot.CanSetMode(mode))
            {
                _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, true);
                autopilot.SetMode(mode);
                _standIn = null;
                return;
            }

            // Игра не даёт «на узел»: узел больше 1 м/с, а остаток меньше (SasModes.NodeRefused, 2026-12-09). Она сама
            // переводит SAS на удержание, а удержание направления не читает: прежде нос так и стоял в 10,9° от узла
            // после начала разгона. До разгона ставим режим с направлением - его подменяет Steer, как и «на узел». В
            // разгоне - как было: удержание держит ось хвоста, а направление малого остатка к концу мечется.
            double node = _node.DeltaV.magnitude;
            if (Current == Phase.Burn || !SasModes.NodeRefused(node, Remaining))
            {
                if (_standIn.HasValue && autopilot.Mode == _standIn.Value
                    && autopilot.CanSetMode(VesselAutopilot.AutopilotMode.StabilityAssist))
                {
                    autopilot.SetMode(VesselAutopilot.AutopilotMode.StabilityAssist);
                }
                _standIn = null;
                return;
            }
            if (_standIn.HasValue && autopilot.Mode == _standIn.Value && sas)
            {
                return;
            }
            foreach (VesselAutopilot.AutopilotMode standIn in StandIns)
            {
                if (!autopilot.CanSetMode(standIn))
                {
                    continue;
                }
                _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, true);
                autopilot.SetMode(standIn);
                _standIn = standIn;
                if (!_standInLogged)
                {
                    _standInLogged = true;
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "[KerbNavigator] игра не даёт SAS «на узел»: узел {0:0.00} м/с, остаток {1:0.00} м/с меньше 1 - SAS в режиме {2}, направление на узел ведёт исполнитель, до оси {3:0.0}°",
                        node, Remaining, standIn, Angle));
                }
                return;
            }
        }

        /// <summary>
        /// Остаток разгона, мировые оси: у узла - остаток игры (<c>ManeuverNode.GetBurnVector</c>), у долгого поворота
        /// плоскости (<see cref="_turn"/>) - скорость до плоскости цели (<see cref="PlaneBurn.ToGo"/>) в точке орбиты:
        /// нынешней в разгоне, на начало разгона до него, как у <see cref="LongAim"/>. Осей орбит игры в мировые -
        /// перестановкой xzy.
        /// </summary>
        private Vector3d BurnVector()
        {
            if (!_turn)
            {
                return _node.GetBurnVector(_vessel.orbit);
            }
            double now = Planetarium.GetUniversalTime();
            double ut = Current == Phase.Burn ? now : Math.Max(now, BurnStart);
            Vec3 left;
            if (!PlaneBurn.ToGo(V(_vessel.orbit.getRelativePositionAtUT(ut)), V(_vessel.orbit.getOrbitalVelocityAtUT(ut)),
                _turnNormal, _vessel.mainBody.gravParameter, _turnEnergy, _turnMomentum, out left))
            {
                return _node.GetBurnVector(_vessel.orbit);
            }
            return new Vector3d(left.X, left.Z, left.Y);
        }

        /// <summary>
        /// Разгон стал долгим: если узел только поворачивает плоскость (<see cref="PlaneBurn.IsTurn"/>), цель - плоскость
        /// плана, а не доли узла. Вылет «Рудовоза» у Мохо 2026-12-04: поворот на 72,57° за 199 с вёл тягу «как узел
        /// относительно орбиты», скорость упала с 793 до 320 м/с, и аппарат упал на поверхность.
        /// </summary>
        private void DetectTurn()
        {
            Orbit plan = _node.nextPatch;
            if (plan == null || _node.patch == null)
            {
                return;
            }
            Vec3 position = V(plan.getRelativePositionAtUT(_node.UT));
            Vec3 before = V(_node.patch.getOrbitalVelocityAtUT(_node.UT));
            Vec3 after = V(plan.getOrbitalVelocityAtUT(_node.UT));
            if (!PlaneBurn.IsTurn(position, before, after))
            {
                return;
            }
            _turn = true;
            _turnNormal = PlaneBurn.Normal(position, after);
            _turnEnergy = PlaneBurn.Energy(position, after, _vessel.mainBody.gravParameter);
            _turnMomentum = PlaneBurn.Momentum(position, after);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] узел - поворот плоскости: долгий разгон ведётся по остатку скорости до плоскости плана, "
                + "энергия {0:0} Дж/кг, момент {1:0} м²/с", _turnEnergy, _turnMomentum));
        }

        /// <summary>Куда тянуть: у обычного разгона - остаток узла, у долгого - направление узла относительно орбиты.</summary>
        private Vector3d Aim(Vector3d burn)
        {
            return Long && !_turn ? LongAim() : burn;
        }

        /// <summary>
        /// Направление узла относительно нынешней орбиты: те же доли «наружу,
        /// нормаль, по ходу» (<c>ManeuverNode.DeltaV</c>), что у узла, - в
        /// осях положения и скорости аппарата (<see cref="Ejection.FromNode"/>).
        /// Оси - орбит игры; в мировые - перестановкой xzy, как у самой игры в
        /// <c>ManeuverNode.GetBurnVector</c>. До разгона - направление на его
        /// начало: при ускорении времени ось стоит на месте, а «по ходу»
        /// поворачивается с аппаратом, и после ускорения пришлось бы
        /// доворачивать на угол пройденного пути.
        /// </summary>
        private Vector3d LongAim()
        {
            double now = Planetarium.GetUniversalTime();
            double ut = Current == Phase.Burn ? now : Math.Max(now, BurnStart);
            Vector3d r = _vessel.orbit.getRelativePositionAtUT(ut);
            Vector3d v = _vessel.orbit.getOrbitalVelocityAtUT(ut);
            Vector3d node = _node.DeltaV;
            if (_capture)
            {
                double pitch = _pitch + (Current == Phase.Burn ? _pitchRate * (now - _pitchAt) : 0.0);
                Vec3 brake = CaptureBurn.Aim(V(r), V(v), V(node), pitch);
                return new Vector3d(brake.X, brake.Z, brake.Y).normalized;
            }
            Vec3 d = Ejection.FromNode(new Vec3(r.x, r.y, r.z), new Vec3(v.x, v.y, v.z), new Vec3(node.x, node.y, node.z));
            return new Vector3d(d.X, d.Z, d.Y).normalized;
        }

        /// <summary>Удельная энергия нынешней орбиты −μ/2a, Дж/кг: орбиту аппарата игра пересчитывает на каждом шаге физики.</summary>
        private double Energy()
        {
            return -_vessel.mainBody.gravParameter / (2.0 * _vessel.orbit.semiMajorAxis);
        }

        /// <summary>Удельная энергия орбиты по плану узла - −μ/2a его следующего участка; участка нет - нынешняя плюс v·Δv.</summary>
        private double PlanEnergy()
        {
            Orbit plan = _node.nextPatch;
            if (plan != null && plan.referenceBody != null && Math.Abs(plan.semiMajorAxis) > 1.0)
            {
                return -plan.referenceBody.gravParameter / (2.0 * plan.semiMajorAxis);
            }
            return Energy() + _vessel.obt_speed * _node.DeltaV.magnitude;
        }

        private void Detach()
        {
            ThrustReference.Give(this);
            if (_vessel != null)
            {
                _vessel.OnFlyByWire -= Drive;
                _vessel.OnPreAutopilotUpdate -= Steer;
            }
        }

        private void Finish(string outcome, bool removeNode, bool hold = false)
        {
            // И ускорение до часа (Phase.Coast, 2026-11-11): узел сняли или аппарат сменили посреди него.
            bool warping = Current == Phase.Warp || (Current == Phase.Coast && _coastWarping);
            bool steered = Long;
            if (_vessel != null)
            {
                Detach();
                if (_vessel == FlightGlobals.ActiveVessel)
                {
                    FlightInputHandler.state.mainThrottle = 0f;
                    if (warping && TimeWarp.fetch != null)
                    {
                        TimeWarp.fetch.CancelAutoWarp(0, false);
                    }
                    // Запасной режим (SasModes.NodeRefused) без исполнителя повёл бы нос, например, по ходу.
                    if (_standIn.HasValue && _vessel.Autopilot != null && _vessel.Autopilot.Mode == _standIn.Value
                        && _vessel.Autopilot.CanSetMode(VesselAutopilot.AutopilotMode.StabilityAssist))
                    {
                        _vessel.Autopilot.SetMode(VesselAutopilot.AutopilotMode.StabilityAssist);
                    }
                    _standIn = null;
                    if (removeNode && _node != null && _vessel.patchedConicSolver != null
                        && _vessel.patchedConicSolver.maneuverNodes.Contains(_node))
                    {
                        _node.RemoveSelf();
                        _vessel.Autopilot.SetMode(VesselAutopilot.AutopilotMode.StabilityAssist);
                    }
                    // Долгий разгон вёл ось сам: держать, где сейчас, а не
                    // крутиться к метке узла, - SAS «на узел» туда бы и повернул.
                    // С 2026-10-30 по 2026-11-01 так держал и тяжёлый аппарат:
                    // его вели плавно, и посреди разворота SAS довернул бы его во
                    // всю силу. Плавный разворот снят - снято и это. С 2026-11-03 -
                    // и по «Остановить» подвкладки автопилота (StopAndHold).
                    if ((steered || hold) && _vessel.Autopilot != null && _vessel.Autopilot.SAS != null
                        && _vessel.ReferenceTransform != null)
                    {
                        if (_vessel.Autopilot.CanSetMode(VesselAutopilot.AutopilotMode.StabilityAssist))
                        {
                            _vessel.Autopilot.SetMode(VesselAutopilot.AutopilotMode.StabilityAssist);
                        }
                        _vessel.Autopilot.SAS.LockRotation(_vessel.ReferenceTransform.rotation);
                        _vessel.Autopilot.SAS.SetTargetOrientation(_vessel.ReferenceTransform.up, false);
                    }
                }
                else
                {
                    // Сменили аппарат посреди узла (2026-11-06). Неактивному игра газ не обнуляет, а
                    // двигатели берут его из ctrlState (KSP-PLUGIN-LESSONS.md, «Неактивный аппарат держит
                    // газ»). Прежде ноль ставился только активному, и брошенный посреди разгона аппарат, по
                    // коду игры, тянул бы дальше с последним газом и без руля.
                    _vessel.ctrlState.mainThrottle = 0f;
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "[KerbNavigator] узел: «{0}» уже не активный - газ в ноль", _vessel.GetDisplayName()));
                }
            }
            Debug.Log(string.Format("[KerbNavigator] узел: {0}, осталось {1:0.00} м/с{2}", outcome, Remaining,
                steered ? string.Format(", отдано {0:0.0} м/с из {1:0.0} по узлу", Delivered, Planned) : string.Empty));
            Outcome = outcome;
            Current = Phase.Idle;
            Igniting = false;
            Staging = null;
            Long = false;
            _turn = false;
            _capture = false;
            _captureFor = null;
            _vessel = null;
            _node = null;
            _throttle = 0f;
            if (Active == this)
            {
                Active = null;
            }
        }

        /// <summary>
        /// Время разгона и его начало - по ступеням, как у навбола игры: узел
        /// приходится на середину Δv, а не времени. Игра ещё не досчитала
        /// ступени - по работающим двигателям и массе аппарата, как раньше.
        /// <para>
        /// Прикидка по двигателям - только пока по ступеням не считали ни разу
        /// (2026-10-30). Ступени игра пересчитывает после каждого разгона и
        /// смены ступени, и на это время <c>VesselDeltaV</c> не готов: сразу
        /// после поворота плоскости станция получила «разгон 3 944 с, 1 033°
        /// витка» вместо 530 с, начало долгого разгона прыгнуло на полчаса
        /// раньше, а с ним и ось. Теперь прежний расчёт по ступеням остаётся,
        /// пока игра не досчитает новый, а долгим разгон становится только по
        /// ступеням - по прикидке не раньше чем через 3 с, если ступеней так и нет.
        /// </para>
        /// </summary>
        private void Estimate(double deltaV)
        {
            _estimatedAt = Time.realtimeSinceStartup;
            List<BurnStage> stages = Stages(_vessel);
            bool enough, halfEnough;
            double full = Burn.StagedDuration(deltaV, stages, out enough);
            double half = Burn.StagedDuration(0.5 * deltaV, stages, out halfEnough);
            bool staged = !double.IsNaN(full) && !double.IsNaN(half);
            if (!staged && _staged)
            {
                // Игра пересчитывает ступени - прежний расчёт по ним остаётся.
                return;
            }
            if (!staged)
            {
                double thrust, isp;
                AutoStaging.Engines(_vessel, null, out thrust, out isp);
                full = Burn.Duration(deltaV, _vessel.totalMass, thrust, isp);
                half = Burn.Duration(0.5 * deltaV, _vessel.totalMass, thrust, isp);
                enough = true;
            }
            // Тяга набирается плавно, и разгон отстаёт от мгновенного - на
            // столько он раньше начинается и дольше длится.
            double lag = Burn.SpoolLag(full);
            Duration = double.IsNaN(full) ? full : full + lag;
            BurnStart = _node.UT - (double.IsNaN(half) ? 0.0 : half + lag);
            Enough = enough;
            _staged |= staged;

            if (staged || Time.realtimeSinceStartup - _startedAt > ProvisionalWait)
            {
                CheckLong();
            }
            if (!_capture)
            {
                Predicted = double.NaN;
                Arc = Duration * NodeRate() * 180.0 / Math.PI;
            }
            if (_capture || !Long && staged)
            {
                EstimateCapture(stages);
            }
            else if (Long && !_turn && stages != null)
            {
                EstimateLong(stages);
                Arc = Duration * NodeRate() * 180.0 / Math.PI;
            }
        }

        /// <summary>
        /// Ступени с Δv по расчёту игры (<c>VesselDeltaV</c>) в порядке работы:
        /// номер ступени убывает, текущая первой. В пустоте - числа для пустоты,
        /// в атмосфере - для текущего давления, как у навбола. Расчёт не готов -
        /// <c>null</c>.
        /// </summary>
        internal static List<BurnStage> Stages(Vessel vessel)
        {
            VesselDeltaV data = vessel.VesselDeltaV;
            if (data == null || !data.IsReady || data.OperatingStageInfo == null)
            {
                return null;
            }
            bool vacuum = vessel.atmDensity <= 0.0;
            var infos = new List<DeltaVStageInfo>();
            foreach (DeltaVStageInfo info in data.OperatingStageInfo)
            {
                if (info == null)
                {
                    continue;
                }
                double deltaV = vacuum ? info.deltaVinVac : info.deltaVActual;
                double thrust = vacuum ? info.thrustVac : info.thrustActual;
                double isp = vacuum ? info.ispVac : info.ispActual;
                if (deltaV > 0.0 && thrust > 0.0 && isp > 0.0 && info.startMass > 0f)
                {
                    infos.Add(info);
                }
            }
            infos.Sort((a, b) => b.stage.CompareTo(a.stage));

            var stages = new List<BurnStage>(infos.Count);
            foreach (DeltaVStageInfo info in infos)
            {
                stages.Add(vacuum
                    ? new BurnStage(info.deltaVinVac, info.stageBurnTime, info.startMass, info.thrustVac, info.ispVac)
                    : new BurnStage(info.deltaVActual, info.stageBurnTime, info.startMass, info.thrustActual, info.ispActual));
            }
            return stages;
        }

        /// <summary>
        /// Тяга во время разгона. Работающих двигателей под общим рычагом не
        /// осталось - ступень выгорела: переключить, если можно (<see cref="AutoStaging.Blocker"/>),
        /// не больше <see cref="MaxStagings"/> раз подряд. Двигатели ещё не
        /// включали - первая ступень включается сразу, без ожидания выгорания.
        /// Двигатели работают, а тяги нет 3 с - стоп. <c>false</c> - исполнение
        /// кончилось.
        /// </summary>
        private bool CheckThrust()
        {
            float now = Time.realtimeSinceStartup;
            if (_throttle <= 0f || AutoStaging.Thrust(_engines) > 0.0)
            {
                _noThrustAt = -1f;
                if (_throttle > 0f)
                {
                    _stagings = 0;
                    Staging = null;
                    Igniting = false;
                }
                return true;
            }
            if (_noThrustAt < 0f)
            {
                _noThrustAt = now;
            }

            double running, ignoredIsp;
            AutoStaging.Engines(_vessel, null, out running, out ignoredIsp);
            if (running > 0.0)
            {
                // Двигатели есть - либо только что включились и набирают тягу,
                // либо им не из чего: ждём, потом стоп.
                if (now - _noThrustAt > NoThrustWait)
                {
                    Finish("execNoThrust", false);
                    return false;
                }
                return true;
            }

            double preDelay = Igniting && _stagings == 0 ? 0.0 : StagePreDelay;
            if (now - _noThrustAt < preDelay || now - _stagedAt < StagePostDelay || !StageManager.CanSeparate)
            {
                return true;
            }
            string blocker = _stagings >= MaxStagings ? "execNoStage" : AutoStaging.Blocker(_vessel);
            if (blocker == "execStageLocked")
            {
                // Блокировку ставил игрок или другой мод - ждём, пока снимут.
                Staging = blocker;
                return true;
            }
            if (blocker != null)
            {
                Finish(blocker, false);
                return false;
            }

            Debug.Log(string.Format("[KerbNavigator] {0}, осталось {1:0.0} м/с: переключаю на {2}",
                Igniting ? "начало разгона" : "ступень выгорела", Remaining, _vessel.currentStage - 1));
            StageManager.ActivateNextStage();
            // Двигатели новой ступени набирают тягу с нуля: рычаг стоял на
            // полной, и они включились бы ударом во всю силу.
            _throttle = 0f;
            _stagings++;
            _stagedAt = now;
            _noThrustAt = now;
            _enginesAt = -100f;
            Staging = Igniting ? "execIgnite" : "execStage";
            return true;
        }

        /// <summary>Ближайший по времени узел аппарата.</summary>
        private static ManeuverNode NextNode(Vessel vessel)
        {
            PatchedConicSolver solver = vessel != null ? vessel.patchedConicSolver : null;
            if (solver == null || solver.maneuverNodes == null)
            {
                return null;
            }
            ManeuverNode next = null;
            foreach (ManeuverNode node in solver.maneuverNodes)
            {
                if (node != null && (next == null || node.UT < next.UT))
                {
                    next = node;
                }
            }
            return next;
        }
    }
}
