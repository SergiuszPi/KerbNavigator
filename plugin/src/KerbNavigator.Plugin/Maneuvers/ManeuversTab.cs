using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Atlas;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Domain.Spacecrafts;
using KerbNavigator.Launch;
using KerbNavigator.Spacecrafts.Bridge;
using KerbNavigator.Ui;
using UnityEngine;
using Entry = KerbNavigator.Launch.WindowStore.Entry;
using ManeuverAction = KerbNavigator.Domain.PathFinder.ManeuverAction;
using NextManeuver = KerbNavigator.Domain.PathFinder.NextManeuver;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Вкладка Kerb Maneuvers - управление манёврами
    /// (2026-10-29). Подвкладки: «Построить манёвр», «Взлёт», «Посадка»,
    /// «Сближение», «Стыковка», с 2026-11-03 - «Ровер»; все, кроме первой, - автопилоты (2026-10-30):
    /// <see cref="AscentPage"/>, <see cref="LandingPage"/>,
    /// <see cref="RendezvousPage"/>, <see cref="DockingPage"/>, <see cref="RoverPage"/>. Тягой и SAS
    /// правит кто-то один: пока занят исполнитель или автопилот, другие ждут
    /// (<see cref="Busy"/>).
    /// <para>
    /// «Построить манёвр» - список операций слева, параметры выбранной справа,
    /// под ними кнопки: «Построить узел», «Выполнить манёвр», «Удалить узлы»,
    /// «Закрыть». Операции: гомановский переход (к цели или на высоту),
    /// скругление, апоцентр, перицентр, наклонение - счёт в домене
    /// (<see cref="OrbitBurn"/>, <see cref="Hohmann"/>), узлы ставит
    /// <see cref="NodePlanner"/> после последнего узла аппарата, - и переход к
    /// другой планете: он переехал сюда из Kerb Window Finder вместе с
    /// «Исправить траекторию» и «Выполнить манёвр» (<see cref="ManeuverBuilder"/>,
    /// <see cref="ManeuverExecutor"/>). Кнопка «Построить манёвр» у Kerb Window
    /// Finder открывает эту вкладку с той же парой тел.
    /// </para>
    /// <para>
    /// Только в полёте: узлы есть лишь у летящего аппарата. Исполнитель
    /// работает и при закрытом окне - его зовёт <see cref="Update"/> каждый кадр.
    /// </para>
    /// <para>
    /// Компактное окно у автопилота даёт его подвкладка, у «Выполнить манёвр» - сама вкладка
    /// (<see cref="ICompactPage"/>, 2026-11-04): отдельного класса у «Построить манёвр» нет.
    /// </para>
    /// </summary>
    internal sealed class ManeuversTab : NavigatorTab, ICompactPage
    {
        private const string Tag = "[KerbNavigator]";

        private const float WindowHeight = 660f;

        private const float PageHeight = 28f;

        private const float PageGap = 4f;

        /// <summary>Плашка переключателя транспорта: уже ряда, чтобы меню отличалось от подвкладок над ним.</summary>
        private const float VehicleWidth = 140f;

        /// <summary>Мельче подписи подвкладок не ужимаются: дальше их не прочесть.</summary>
        private const int MinPageFont = 12;

        /// <summary>Колонка операций: «Переход к другой планете» - 190 px шрифтом игры.</summary>
        private const float ListWidth = 214f;

        private const float OperationHeight = 30f;
        private const float FieldWidth = 96f;
        private const float UnitWidth = 28f;
        private const float AfterWidth = 64f;
        private const float OptionHeight = 26f;

        /// <summary>Столбец названий в подробностях перехода - уже, чем у Kerb Window Finder: колонка вдвое уже.</summary>
        private const float LabelWidth = 130f;

        private const float FormLabelWidth = 80f;
        private const float FormButtonWidth = 160f;

        /// <summary>Имена полей чисел: по ним видно, что фокус на нашем поле, а не на чужом.</summary>
        internal const string FieldPrefix = "KerbNavigator.Maneuvers.";

        internal enum Page
        {
            Build,
            Ascent,
            Landing,
            Rendezvous,
            Docking,

            /// <summary>
            /// Транспорт, что ездит и летает над поверхностью (2026-12-11, просьба автора): прежние подвкладки
            /// «Ровер» и «Вертолёт», с самолётом - переключателем <see cref="Vehicle"/> внутри.
            /// </summary>
            Transport,
        }

        internal enum Vehicle
        {
            Rover,
            Helicopter,
            Plane,
        }

        internal enum Operation
        {
            Hohmann,
            Circularize,
            Heights,
            Inclination,
            Transfer,
            Return,
            Home,
        }

        private enum Moment
        {
            Apoapsis,
            Periapsis,

            /// <summary>Лучшая точка для новых высот орбиты: какая - решают поля.</summary>
            Best,
            After,
        }

        private enum NodeChoice
        {
            Nearest,
            Cheapest,
        }

        private static readonly string[] PageKeys =
            { "pageBuild", "pageAscent", "pageLanding", "pageRendezvous", "pageDocking", "pageTransport" };

        /// <summary>Какая функция на какой подвкладке - в порядке <see cref="Page"/>; <c>null</c> - наукой не закрыта (транспорт: закрыт только ровер внутри).</summary>
        private static readonly PluginFeature?[] PageFeatures =
        {
            PluginFeature.Nodes, PluginFeature.Ascent, PluginFeature.Landing, PluginFeature.Rendezvous,
            PluginFeature.Docking, null,
        };

        private static readonly string[] VehicleKeys = { "pageRover", "pageHeli", "pagePlane" };


        /// <summary>Подпись ярлыка подвкладки, закрытой наукой.</summary>
        private static readonly Color LockedTab = new Color(1f, 1f, 1f, 0.45f);

        private static readonly string[] OperationKeys =
            { "opHohmann", "opCircularize", "opHeights", "opInclination", "opTransfer", "opReturn", "opHome" };

        /// <summary>Строка подробностей перехода - как у Kerb Window Finder.</summary>
        private sealed class Line
        {
            public string Label;
            public string Value;
            public bool Lit;
        }

        /// <summary>Что построено последним - для надписи, где срок до узла идёт.</summary>
        private sealed class Built
        {
            public double First;
            public double FirstDv;
            public double Second = double.NaN;
            public double SecondDv;

            /// <summary>Встреча с целью - у гомановского перехода к цели.</summary>
            public double Meet = double.NaN;

            /// <summary>Высота перицентра у цели-тела, м.</summary>
            public double Periapsis = double.NaN;

            public bool Rough;
            public bool BelowSurface;

            /// <summary>Цель-тело, если она к прибытию вне плоскости и один из узлов поворачивает плоскость.</summary>
            public string TurnBody;

            /// <summary>Гомановский переход: цель, для надписи «что это за манёвр» (<see cref="NodeNotes"/>).</summary>
            public string NoteTarget;

            /// <summary>Наклон орбиты у цели-тела, °, когда один узел ведёт мимо неё вне плоскости; <c>NaN</c> - не так.</summary>
            public double Lean = double.NaN;

            /// <summary>Гомановский переход и возврат с луны: из-за какого спутника узел перенесён и на сколько секунд.</summary>
            public string Avoided;
            public double Shift;

            /// <summary>Гомановский переход и возврат с луны: через сферу какого спутника путь идёт и так.</summary>
            public string Crossed;

            /// <summary>Гомановский переход: аппарат уже летит на высоту цели, узел - поправка пути.</summary>
            public bool Underway;

            /// <summary>
            /// Новые высоты не в выбранный момент или двумя узлами - ключ пояснения
            /// (<see cref="HeightsNote"/>) и нужная высота, м; <c>null</c> - как выбрано.
            /// </summary>
            public string Apsis;
            public double ApsisHeight;

            /// <summary>Первый узел отлёта со спутника: свой план, спутник и планета для надписи.</summary>
            public MoonDeparturePlan Moon;
            public string MoonBody;
            public string PlanetBody;

            /// <summary>Узел перехода к планете или коррекции - надпись как была у Kerb Window Finder.</summary>
            public EjectionPlan Plan;
            public bool Correction;
            public string Target;

            /// <summary>Узлы отлёта к планете - один или цепочка (<see cref="KickChain"/>).</summary>
            public KickChain Chain;

            /// <summary>Возврат с луны: к какой планете, перицентр над её уровнем моря, м, и наклонение там, °.</summary>
            public string ReturnBody;
            public double ReturnPeriapsis;
            public double ReturnInclination;

            /// <summary>Возврат к планете: к какой, перицентр над её уровнем моря, м, и когда вход в её сферу.</summary>
            public string HomeBody;
            public double HomePeriapsis;
            public double HomeEntry;

            /// <summary>Аппарат и его узлы, о которых надпись (<see cref="Stamp"/>).</summary>
            public Guid Vessel;
            public readonly List<NodeStamp> Nodes = new List<NodeStamp>();
        }

        private WindowStyles _styles;
        private Vector2 _scroll;
        private readonly TabHelp _help = new TabHelp(ManeuverHelp.Texts);
        private readonly ManeuverExecutor _executor = new ManeuverExecutor();

        /// <summary>Подвкладка «Взлёт» - со своим автопилотом; исполнитель узла общий: он скругляет орбиту.</summary>
        private readonly AscentPage _ascentPage;

        /// <summary>Подвкладка «Посадка» - со своим автопилотом; в точку сход и поправки исполняет общий исполнитель.</summary>
        private readonly LandingPage _landingPage;

        /// <summary>Подвкладка «Сближение»: её узлы исполняет общий исполнитель.</summary>
        private readonly RendezvousPage _rendezvousPage;

        /// <summary>Подвкладка «Стыковка» - со своим автопилотом на двигателях ориентации.</summary>
        private readonly DockingPage _dockingPage;

        /// <summary>«Транспорт» - «Ровер», со своим автопилотом на колёсах.</summary>
        private readonly RoverPage _roverPage;

        // --- Компактное окно (2026-11-03): пока автопилот ведёт манёвр, с 2026-11-04 - и пока исполнитель выполняет узел.
        private readonly CompactWindow _compact = new CompactWindow();
        private ICompactPage _compactPage;
        private bool _pendingExpand;
        private bool _pendingCollapse;
        private bool _pendingStop;

        // --- Выбор. Отрисовка ставит намерения, Update применяет.
        private Page _page;
        private Page? _pendingPage;
        private Vehicle _vehicle;
        private Vehicle? _pendingVehicle;
        private readonly HeliPage _heliPage;
        private readonly PlanePage _planePage;
        private readonly HeliProbe _heliProbe = new HeliProbe();
        private bool _pendingProbe;
        private string _probeBlocker;
        private Operation _op;
        private Operation? _pendingOp;
        private bool _toTarget = true;
        private bool? _pendingToTarget;
        private Moment _circWhen = Moment.Apoapsis;
        private Moment _heightsWhen = Moment.Best;
        private Moment? _pendingWhen;
        private NodeChoice _incWhere = NodeChoice.Cheapest;
        private NodeChoice? _pendingWhere;

        /// <summary>"Взять по цели" у наклонения (2026-12-10): поворот в плоскость цели, а не к числу из поля.</summary>
        private bool _incToTarget;
        private bool? _pendingIncToTarget;
        private string _targetInclination = "-";
        private bool _all;
        private bool? _pendingAll;
        private bool? _pendingSafeTurn;

        /// <summary>Раскрыто ли пояснение «Безопасного поворота» по «?»; нажатие применяет <c>Update</c>.</summary>
        private bool _safeTurnHelp;
        private bool _pendingSafeTurnHelp;

        // --- Возврат с луны (2026-11-01): перицентр у планеты и «Наклонение 0°».
        private bool _returnFlat;
        private bool? _pendingReturnFlat;
        private string _returnPe = string.Empty;
        private string _returnPeFor;

        /// <summary>Обе цены возврата - обычная и с наклонением 0 - и для чего посчитаны: раз в 2 с или при смене полей, вторая раз в 30 с.</summary>
        private ReturnPlan _returnPlain;
        private ReturnPlan _returnLevel;
        private string _returnKey;
        private float _returnAt = -100f;
        private float _returnLevelAt = -100f;

        // --- Возврат к планете (2026-11-01): перицентр, варианты по срокам и выбранный срок.
        private string _homePe = string.Empty;
        private string _homePeFor;

        /// <summary>Выбранная строка возврата; <c>null</c> - предложенная (<see cref="PlanetReturn.Default"/>).</summary>
        private HomeKind? _homeKind;
        private HomeKind? _pendingHomeKind;

        /// <summary>Варианты и для чего посчитаны: перебор - десятки миллисекунд, поэтому раз в 30 с или при смене полей.</summary>
        private List<HomeOption> _homeOptions;
        private string _homeBody;
        private double _homeRadius;
        private string _homeKey;
        private float _homeAt = -100f;

        // --- Поля чисел - строки как набраны. Пишет их отрисовка, читает Update.
        private string _altitude = string.Empty;
        private string _apoapsis = string.Empty;
        private string _periapsis = string.Empty;
        private string _inclination = string.Empty;
        private string _after = "60";
        private bool _typing;

        /// <summary>Подсказка ярлыка подвкладки, закрытой наукой, под курсором: снята при перерисовке.</summary>
        private string _tabTip;

        // --- Что плагин сам поставил в поля: другое в поле - значит, поправил игрок (2026-11-03, Prefill).
        private string _altitudeFilled = string.Empty;
        private string _apoapsisFilled = string.Empty;
        private string _periapsisFilled = string.Empty;
        private string _inclinationFilled = string.Empty;
        private Guid _filledFor;
        private string _filledBody;
        private long _filledAt;

        /// <summary>Подпись первого варианта «Когда» у новых высот: какая точка выходит по полям.</summary>
        private string _heightsBest;

        // --- Переход к планете: пара тел, как у Kerb Window Finder.
        private readonly BodyPicker _form = new BodyPicker();
        private Dictionary<string, LaunchBody> _bodies;
        private Dictionary<string, string> _names = new Dictionary<string, string>();
        private Lang _namesLang;
        private GameCalendar _calendar = GameCalendar.Kerbin;
        private TransferRoute _route;
        private string _routeKey;
        private string _routeFor;

        // Окно, пришедшее из Window Finder не «ближайшим» (2026-12-16): его ключ в хранилище и для какой пары.
        // Без этого «Построить манёвр» у дешёвого окна ставил бы узел в ближайшее. Действует, пока пара та же и
        // окно не закрылось; дальше - снова ближайшее.
        private string _pickedKey;
        private int _storeVersion = -1;

        // --- Цепочка отлёта (2026-10-30): после каждого её узла остальные строятся
        // заново по фактической орбите - к тому же сроку и прибытию.
        /// <summary>
        /// Отлёт со спутника (2026-11-04): план в подробностях. Считается при смене орбиты, окна или
        /// когда прошёл его момент, как возврат к планете, - десятки миллисекунд.
        /// </summary>
        private MoonDeparturePlan _moonPlan;
        private EjectionTrouble _moonTrouble;
        private string _moonKey;
        private float _moonAt = -100f;

        /// <summary>
        /// Что кнопка поставила у спутника: подробности показывают числа этого узла, пока он стоит (2026-11-04),
        /// а второй из двух поставит та же кнопка, когда аппарат выйдет из сферы спутника, - от момента и к
        /// прибытию этого плана. Живёт, пока верен (<see cref="WatchMoon"/>). Не в сохранении: после
        /// перезапуска игры подробности считают заново, кнопка - от окна, и второй узел может быть на витке позже.
        /// </summary>
        private MoonPlacement _moonPlaced;

        /// <summary>Какой решатель узлов и с какого момента видели: новому ещё не верить (<see cref="NodesSettled"/>).</summary>
        private PatchedConicSolver _moonSolver;
        private float _moonSolverAt;

        private TransferRoute _chainRoute;
        private Guid _chainVessel;
        private double _chainDeparture;
        private double _chainArrival;

        /// <summary>Предел быстрого окна цепочки: перенацеленная без него, она стала бы экономной.</summary>
        private double _chainLimit;
        private WindowCost _chainLimitBy;

        // --- Поворот плоскости гомановского перехода (2026-11-02): после разгона его
        // узел строится заново по фактической орбите - к той же цели и прибытию.
        private string _turnBody;
        private Guid _turnVessel;
        private double _turnTime;
        private double _turnArrival;

        // --- Нажатия.
        private bool _pendingCreate;
        /// <summary>Пара тел, ради которой нажали «Построить манёвр» в другой вкладке: ждём, пока посчитается её окно.</summary>
        private string _createPair;
        private bool _pendingExecute;
        private bool _pendingRemove;
        private bool _pendingCorrect;
        private bool _wasRunning;

        // --- «Напомнить» (2026-11-01; с 2026-11-10 - пауза за минуту до манёвра у любого узла, только по кнопке):
        // одна на «Построить манёвр», компактное окно и «Сближение». Своё напоминание - его строка, пока оно есть.
        private readonly RemindButton _remind = new RemindButton();

        /// <summary>К этому узлу или этапу напоминание не поставилось - строка «см. KSP.log», пока он следующий.</summary>
        private object _remindFailed;

        // --- Надписи - собираются в Update раз в игровую секунду.
        private string _orbitLine;
        private string _targetLine;
        private string _note;
        private string _warning;
        private readonly List<Line> _details = new List<Line>();
        private readonly List<string> _transferNotes = new List<string>();
        private string _transferMessage;
        private string _createHint;
        private string _executeHint;
        private string _removeHint;
        private string _correctHint;
        private string _execStatus;

        /// <summary>Что за манёвр у ближайшего узла (<see cref="NodeNotes"/>); <c>null</c> - узел не наш.</summary>
        private string _execNote;
        private string _execSettings;
        private string _status;
        private string _statusText;

        // --- Варианты «Исправить траекторию» (2026-12-24): показаны под кнопкой, пока не выбран один.
        private List<ManeuverBuilder.CorrectionChoice> _choices;
        private readonly List<string> _choiceTexts = new List<string>();
        private Guid _choiceVessel;
        private string _choiceTarget;
        private int _pendingChoice = -1;

        /// <summary>О какой встрече на дальнем витке уже сказано: повторное «Построить» ставит узел.</summary>
        private string _waitShown;
        private Built _built;
        private int _hovered = -1;

        /// <summary>«Исправить траекторию» под курсором - в этой отрисовке и в прошлой, как <see cref="_hovered"/>.</summary>
        private bool _correctUnder;
        private bool _correctHovered;
        private long _shownSecond = long.MinValue;
        private Lang _shownLang;
        private bool _dirty = true;

        // --- Ширины подписей подвкладок: заново - когда сменились язык, ширина или стили.
        private float[] _pageWidths;
        private float _pageWidthsFor;
        private int _pageRow;
        private Lang _pageLang;
        private WindowStyles _pageStylesFor;
        private bool _pageGrab;

        /// <summary>Управляют с клешни: у подвкладки «Стыковка» ярлык «Захват» (2027-01-01). Ставит <c>Update</c>.</summary>
        private bool _grabPage;

        public ManeuversTab()
        {
            _ascentPage = new AscentPage(_executor, RequestCollapse);
            _landingPage = new LandingPage(_executor, RequestCollapse);
            _rendezvousPage = new RendezvousPage(_executor, RequestCollapse, _remind);
            _dockingPage = new DockingPage(RequestCollapse);
            _roverPage = new RoverPage(RequestCollapse);
            _heliPage = new HeliPage(RequestCollapse);
            _planePage = new PlanePage(RequestCollapse);
        }

        public override string Title
        {
            get { return KerbNavigator.Ui.TabNames.ManeuversTab; }
        }

        public override float Height
        {
            get { return WindowHeight; }
        }

        public override bool AvailableIn(GameScenes scene)
        {
            return scene == GameScenes.FLIGHT;
        }

        public override bool HasHelp
        {
            get { return true; }
        }

        public override bool HelpOpen
        {
            get { return _help.Open; }
            set { _help.Request(value); }
        }

        public override bool Typing
        {
            get { return _typing && Shown; }
        }

        public override bool Compact
        {
            get { return _compact.Shown && _compactPage != null; }
        }

        /// <summary>Ширина содержимого: окно без полей и без полосы прокрутки.</summary>
        private float TextWidth
        {
            get
            {
                RectOffset pad = _styles.Window.padding;
                return Host.WindowWidth - pad.left - pad.right - Host.ScrollbarWidth - 2f;
            }
        }

        /// <summary>
        /// «Построить манёвр» у Kerb Window Finder: открыть переход к планете с
        /// той же парой тел и построить узел. Зовёт Update той вкладки, поэтому
        /// состояние меняется сразу; узел строит наш Update - в том же кадре.
        /// </summary>
        public void OpenTransfer(string origin, string target, string windowKey = null)
        {
            _pickedKey = windowKey;
            _page = Page.Build;
            _op = Operation.Transfer;
            _form.Choose(origin, target);
            _routeFor = null;
            _pendingCreate = true;
            _createPair = origin + "|" + target;
            _dirty = true;
        }

        /// <summary>
        /// «Построить манёвр» в «Маршрутах»: выбрать операцию и тела следующего этапа и поставить узел -
        /// так же, как <see cref="OpenTransfer"/> из «Окон запуска». Взлёт и посадка узлов не имеют,
        /// кнопка на них бледная.
        /// </summary>
        public void OpenFor(NextManeuver next, LaunchWindow window = null)
        {
            // Маршрут называет тела по-своему (kerbin), форма и игра - по-своему (Kerbin).
            List<string> names = FlightGlobals.Bodies.ConvertAll(b => b.bodyName);
            string from = NextManeuver.GameName(next.From, names);
            string to = NextManeuver.GameName(next.To, names);
            _createPair = null;
            if (next.Action == ManeuverAction.Transfer)
            {
                if (from != null && to != null)
                {
                    TransferRoute route = window != null ? TransferRoute.Resolve(_bodies ?? WindowStore.Bodies(), from, to) : null;
                    OpenTransfer(from, to, route != null && route.Kind == RouteKind.Transfer
                        ? WindowStore.KeyOf(route, window) : null);
                }
                return;
            }

            _form.Collapse();
            _page = Page.Build;
            switch (next.Action)
            {
                case ManeuverAction.Circularize:
                    // У захвата орбита ещё пролётная, апоцентра у неё нет.
                    _op = Operation.Circularize;
                    _circWhen = Moment.Periapsis;
                    break;
                case ManeuverAction.Return:
                    _op = Operation.Return;
                    break;
                case ManeuverAction.ToMoon:
                    _op = Operation.Hohmann;
                    _toTarget = true;
                    CelestialBody moon = FlightGlobals.GetBodyByName(to);
                    if (moon != null && FlightGlobals.fetch != null)
                    {
                        // С обходом блокировки ввода: мышь стоит на нашем окне, а оно может держать замок.
                        FlightGlobals.fetch.SetVesselTarget(moon, true);
                    }
                    break;
                default:
                    return;
            }
            _pendingCreate = true;
            _dirty = true;
        }

        /// <summary>
        /// Окно открыли: скорость вертолёта снова 30 (2026-12-15, просьба автора). Что игрок ввёл, не запоминается: поле жило
        /// в памяти до смены сцены, и после закрытия и открытия окна там оставалось введённое.
        /// </summary>
        public override void OnShow(bool windowOpened)
        {
            if (windowOpened)
            {
                _heliPage.ResetSpeed();
            }
        }

        /// <summary>
        /// Смена сцены: аппарат прежней сцены исполнителю не нужен, итоги - про
        /// него же. Выход в главное меню - конец игры: тела и выбор забываются.
        /// <para>
        /// Загрузка сохранения - тоже смена сцены («From FLIGHT to FLIGHT»), а аппарат в
        /// ней тот же по id (2026-11-03). Цены возврата посчитаны для прежнего положения:
        /// варианты держались бы ещё до 30 с. Цепочка отлёта и поворот плоскости остаются:
        /// космический центр им не помеха, а чужие узлы они не трогают
        /// (<see cref="Retarget"/>, <see cref="RetargetTurn"/>).
        /// </para>
        /// </summary>
        public override void OnSceneChange(GameScenes scene)
        {
            _executor.Abandon();
            _ascentPage.OnSceneChange();
            _landingPage.OnSceneChange();
            _rendezvousPage.OnSceneChange();
            _dockingPage.OnSceneChange();
            _roverPage.OnSceneChange();
            _heliPage.OnSceneChange();
            _planePage.OnSceneChange();
            _heliProbe.Stop("heliProbeAborted");
            _compact.Update(false);
            _compactPage = null;
            _pendingExpand = false;
            _pendingCollapse = false;
            _pendingStop = false;
            _wasRunning = false;
            _pendingCreate = false;
            _pendingExecute = false;
            _pendingRemove = false;
            _pendingCorrect = false;
            _remind.Forget();
            _remindFailed = null;
            NodeReminder.Forget();
            _status = null;
            _built = null;
            _returnKey = null;
            _homeKey = null;
            _moonKey = null;
            _moonPlan = null;
            _filledFor = Guid.Empty;
            _dirty = true;
            _form.Refollow();
            if (scene != GameScenes.MAINMENU)
            {
                return;
            }

            _bodies = null;
            _form.Clear();
            _route = null;
            _routeKey = null;
            _routeFor = null;
            _pickedKey = null;
            _moonPlaced = null;
        }

        public override void Update()
        {
            _help.Update();
            _ascentPage.Run();
            _landingPage.Run();
            _rendezvousPage.Run();
            _dockingPage.Run();
            _roverPage.Run();
            _heliPage.Run();
            _planePage.Run();
            _heliProbe.Run();
            RunHeliProbe();
            // Выбор точки ровера на карте ждёт щелчка каждый кадр и сам отменяется, когда подвкладку не видно (2026-11-06).
            // То же у посадки в точку (2026-12-05).
            _landingPage.Pick(Shown && _page == Page.Landing && !_help.Open && !Compact,
                Host != null && Host.WindowRect.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y)));
            _heliPage.Pick(Shown && HeliShown && !_help.Open && !Compact,
                Host != null && Host.WindowRect.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y)));
            _planePage.Pick(Shown && PlaneShown && !_help.Open && !Compact,
                Host != null && Host.WindowRect.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y)));
            _roverPage.Pick(Shown && RoverShown && !_help.Open && !Compact,
                Host != null && Host.WindowRect.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y)));
            RunExecutor();
            RunCompact();
            // Свои напоминания - за исполнителем и узлами при любом состоянии окна (2026-11-10).
            NodeReminder.Watch(_executor, _rendezvousPage.Underway);
            // 2026-12-15: у самолёта замер дрожания только засорял журнал (сотни строк «ш»/«к» между строками автопилота), а
            // картинка у него не дрожит: он без ракетных двигателей и гибких стыков. Остальным пилотам замер нужен по-прежнему.
            JitterProbe.Pilot = DebugMode.On && PilotPage() != _planePage ? PilotName() : null;

            if (Host == null || !Host.WindowVisible || !HighLogic.LoadedSceneIsFlight || !LaunchScan.Ready)
            {
                return;
            }
            if (_bodies == null && !LoadSystem())
            {
                return;
            }
            if (_namesLang != ModLanguage.Current)
            {
                _names = VesselScan.BodyNames();
                _namesLang = ModLanguage.Current;
                _dirty = true;
            }

            if (_form.FollowVessel(_bodies))
            {
                _dirty = true;
            }
            ApplyPending();
            PrepareRoute();
            Prefill();
            _ascentPage.Update(_bodies, _typing, _execStatus, Name, Busy(_ascentPage), Duration);
            _landingPage.Update(Busy(_landingPage), _execStatus, Duration);
            _rendezvousPage.Update(Busy(_rendezvousPage), _execStatus, Duration);
            _dockingPage.Update(Busy(_dockingPage));
            _grabPage = _dockingPage.Grabbing;
            _roverPage.Update(Busy(_roverPage));
            _heliPage.Update(Busy(_heliPage));
            _planePage.Update(Busy(_planePage));

            double now = LaunchScan.Now;
            WindowStore.Pump();
            if (WindowStore.Version != _storeVersion)
            {
                _storeVersion = WindowStore.Version;
                _dirty = true;
            }
            // Выбранное окно закрылось или время пошло назад - дальше ближайшее. До просьбы ниже: она посчитала
            // бы ближайшее под ключом выбранного.
            // Второй узел со спутника ставится по плану, выбранное окно до него не забываем.
            bool halfway = Halfway();
            if (_pickedKey != null && _routeKey == _pickedKey && !halfway)
            {
                Entry picked = WindowStore.Find(_pickedKey);
                if (picked == null || picked.Window != null && LaunchClock.Stale(picked.Window, now))
                {
                    _pickedKey = null;
                    _routeFor = null;
                    PrepareRoute();
                }
            }
            if (_routeKey != null && _routeKey != _pickedKey && _page == Page.Build && _op == Operation.Transfer)
            {
                WindowStore.Want(_routeKey, _route, WindowCost.Total, now);
            }

            // Из «Маршрутов» узел просят раньше, чем посчитано окно пары (2026-12-25): ждём его. Игрок выбрал другое -
            // просьба забыта.
            if (_pendingCreate && _createPair != null)
            {
                Entry asked = WindowStore.Find(_routeKey);
                if (_page != Page.Build || _op != Operation.Transfer || _routeFor != _createPair)
                {
                    _pendingCreate = false;
                    _createPair = null;
                }
                else if (_routeKey != null && (asked == null || asked.Window != null && LaunchClock.Stale(asked.Window, now)))
                {
                    if (_status != T("buildWait"))
                    {
                        _status = T("buildWait");
                        _dirty = true;
                    }
                }
                else
                {
                    _createPair = null;
                }
            }
            if (_pendingCreate && _createPair == null)
            {
                _pendingCreate = false;
                Create(now);
                _dirty = true;
            }
            if (_choices != null && !ChoicesHold())
            {
                _choices = null;
                _status = null;
                _dirty = true;
            }
            if (_pendingChoice >= 0)
            {
                int index = _pendingChoice;
                _pendingChoice = -1;
                PickCorrection(index);
                _dirty = true;
            }
            if (_pendingCorrect)
            {
                _pendingCorrect = false;
                CorrectNode();
                _dirty = true;
            }
            if (_pendingExecute)
            {
                _pendingExecute = false;
                ToggleExecute();
                _dirty = true;
            }
            if (_pendingRemove)
            {
                _pendingRemove = false;
                RemoveNodes();
                _dirty = true;
            }
            if (_remind.Take())
            {
                Remind(now);
                _dirty = true;
            }

            var second = (long)Math.Floor(now);
            if (_dirty || second != _shownSecond || _shownLang != ModLanguage.Current)
            {
                Refresh(now, second);
            }
        }

        /// <summary>
        /// Исполнитель - каждый кадр, при любом состоянии окна. За выполненным
        /// узлом цепочки остальные перестраиваются по фактической орбите, а с
        /// «Выполнять все узлы подряд» сразу берётся следующий.
        /// </summary>
        private void RunExecutor()
        {
            try
            {
                _executor.Update();
            }
            catch (Exception e)
            {
                Debug.LogError(Tag + " выполнение манёвра: " + e);
                _executor.Stop();
            }

            // Узел выполнен. Если он из цепочки, оставшиеся перестраиваются по
            // фактической орбите - с галочкой «подряд» и без неё. Прежде
            // перестройка шла только вместе с «подряд», и узлы, запущенные по
            // одному кнопкой, оставались по старому плану (2026-10-30). Пока
            // узлами распоряжается автопилот (сближение), не трогаем.
            if (_wasRunning && !_executor.Running && _executor.Done && Busy(_executor) == null)
            {
                _status = null;
                Retarget();
                RetargetTurn();
                if (_all)
                {
                    string blocker = ManeuverExecutor.Blocker();
                    if (blocker == null)
                    {
                        string error = _executor.Start();
                        if (error != null)
                        {
                            _status = T(error);
                        }
                    }
                    else if (blocker != "execNoNode")
                    {
                        // Почему подряд дальше не пошли - под кнопки и в журнал.
                        _status = T(blocker);
                        Debug.Log(Tag + " подряд дальше не иду: " + blocker);
                    }
                }

                // Причина - вместе с итогом узла (2026-11-04): под кнопками итог исполнителя заслоняет _status
                // (DrawButtons), и основное окно вернулось бы с «Манёвр выполнен», не сказав, почему нет следующего.
                if (_status != null && !_executor.Running)
                {
                    _status = ExecStatus(Planetarium.GetUniversalTime()) + " " + _status;
                    _built = null;
                    _executor.ClearOutcome();
                }
                _dirty = true;
            }
            if (_wasRunning != _executor.Running)
            {
                _dirty = true;
            }
            _wasRunning = _executor.Running;
        }

        /// <summary>
        /// Какое окно на экране - каждый кадр, при любом состоянии окна: манёвр мог кончиться и
        /// при скрытых кнопкой на панели окнах. Намерения кнопок - здесь же, раньше проверки
        /// окна в <see cref="Update"/>: «Остановить» не должна от неё зависеть.
        /// </summary>
        private void RunCompact()
        {
            if (_pendingStop)
            {
                _pendingStop = false;
                if (_compactPage != null)
                {
                    _compactPage.StopUnderway();
                }
            }
            if (_pendingExpand)
            {
                _pendingExpand = false;
                _compact.Expand();
            }
            if (_pendingCollapse)
            {
                _pendingCollapse = false;
                _compact.Collapse();
            }

            ICompactPage underway = UnderwayPage();
            if (underway != null)
            {
                _compactPage = underway;
            }
            bool was = _compact.Shown;
            _compact.Update(underway != null);
            if (_compact.Shown != was)
            {
                _typing = false;

                // Надписи - в этом же кадре: «Остановить» разбирается здесь, позже исполнителя, и основное окно
                // вернулось бы на кадр со старым ходом. Под курсором в нём пока ничего: подсказка прошлого кадра
                // (_hovered) относилась бы к кнопке, нажатой ещё до компактного окна, и заслонила бы итог.
                _dirty = true;
                _hovered = -1;
                _correctHovered = false;
                Debug.Log(Tag + (_compact.Shown ? " окно: компактное" : " окно: основное"));
            }
        }

        /// <summary>Чей манёвр идёт; <c>null</c> - ничей.</summary>
        private ICompactPage UnderwayPage()
        {
            ICompactPage pilot = PilotPage();
            switch (CompactWindow.Owner(pilot != null, _executor.Running))
            {
                case CompactOwner.Pilot:
                    return pilot;
                case CompactOwner.Executor:
                    return this;
                default:
                    return null;
            }
        }

        /// <summary>Чей автопилот ведёт манёвр; <c>null</c> - ничей. Тягой правит кто-то один, поэтому первый и единственный.</summary>
        private ICompactPage PilotPage()
        {
            if (_ascentPage.Underway)
            {
                return _ascentPage;
            }
            if (_landingPage.Underway)
            {
                return _landingPage;
            }
            if (_planePage.Underway)
            {
                return _planePage;
            }
            if (_heliPage.Underway)
            {
                return _heliPage;
            }
            if (_roverPage.Underway)
            {
                return _roverPage;
            }
            if (_dockingPage.Underway)
            {
                return _dockingPage;
            }
            return _rendezvousPage.Underway ? _rendezvousPage : null;
        }

        /// <summary>Кто рулит - подпись для замера дрожания (<see cref="JitterProbe"/>).</summary>
        private string PilotName()
        {
            ICompactPage pilot = PilotPage();
            if (pilot != null)
            {
                return pilot.GetType().Name;
            }
            return _executor.Running ? typeof(ManeuverExecutor).Name : null;
        }

        private void RequestCollapse()
        {
            _pendingCollapse = true;
        }

        // --- «Выполнить манёвр» в компактном окне (2026-11-04, просьба автора). Узел, запущенный кнопкой, и следующие
        // узлы подряд: автопилоты исполняют свои узлы тем же исполнителем, но окно тогда их (CompactWindow.Owner).
        bool ICompactPage.Underway
        {
            get { return _executor.Running; }
        }

        string ICompactPage.CompactTitle
        {
            get { return T("execute"); }
        }

        string ICompactPage.CompactSettings
        {
            get { return _execSettings; }
        }

        string ICompactPage.CompactStatus
        {
            get { return _execStatus; }
        }

        /// <summary>
        /// Как «Остановить» в основном окне: тяга ноль, узел остаётся, следующий узел не начнётся, ускорение времени
        /// снято (<see cref="StopWarp"/>).
        /// </summary>
        void ICompactPage.StopUnderway()
        {
            if (_executor.Running)
            {
                _executor.Stop();
                StopWarp("выполнение манёвра");
            }
        }

        void ICompactPage.DrawCompactExtras(float width, WindowStyles styles)
        {
            DrawExecAll(styles, width);
            DrawSafeTurn(styles, width);
        }

        private bool LoadSystem()
        {
            Dictionary<string, LaunchBody> bodies = WindowStore.Bodies();
            if (bodies == null)
            {
                return false;
            }
            _bodies = bodies;
            List<BodyNode> nodes = VesselScan.Bodies();
            _form.SetBodies(BodyOrder.Build(nodes), BodyOrder.Depths(nodes));
            _names = VesselScan.BodyNames();
            _namesLang = ModLanguage.Current;
            _calendar = AtlasScan.Calendar();

            // Тело аппарата ставит FollowVessel следом (2026-11-01; прежде -
            // здесь, раз за игру); родная планета - если он не поставит:
            // аппарат на орбите светила.
            if (_form.Origin == null || !_bodies.ContainsKey(_form.Origin))
            {
                CelestialBody home = FlightGlobals.GetHomeBody();
                _form.Origin = home != null ? home.bodyName : null;
            }
            if (_form.Target != null && !_bodies.ContainsKey(_form.Target))
            {
                _form.Target = null;
            }
            _routeFor = null;
            _dirty = true;
            return true;
        }

        private void ApplyPending()
        {
            if (_pendingPage.HasValue)
            {
                _page = _pendingPage.Value;
                _pendingPage = null;
                _dirty = true;
            }
            if (_pendingVehicle.HasValue)
            {
                _vehicle = _pendingVehicle.Value;
                _pendingVehicle = null;
                _dirty = true;
            }
            if (_pendingOp.HasValue)
            {
                _op = _pendingOp.Value;
                _pendingOp = null;
                _form.Collapse();
                _dirty = true;
            }
            if (_pendingToTarget.HasValue)
            {
                _toTarget = _pendingToTarget.Value;
                _pendingToTarget = null;
                _dirty = true;
            }
            if (_pendingWhen.HasValue)
            {
                switch (_op)
                {
                    case Operation.Circularize:
                        _circWhen = _pendingWhen.Value;
                        break;
                    case Operation.Heights:
                        _heightsWhen = _pendingWhen.Value;
                        break;
                }
                _pendingWhen = null;
                _dirty = true;
            }
            if (_pendingWhere.HasValue)
            {
                _incWhere = _pendingWhere.Value;
                _pendingWhere = null;
                _dirty = true;
            }
            if (_pendingIncToTarget.HasValue)
            {
                _incToTarget = _pendingIncToTarget.Value;
                _pendingIncToTarget = null;
                _dirty = true;
            }
            if (_pendingReturnFlat.HasValue)
            {
                _returnFlat = _pendingReturnFlat.Value;
                _pendingReturnFlat = null;
                _dirty = true;
            }
            if (_pendingHomeKind.HasValue)
            {
                _homeKind = _pendingHomeKind;
                _pendingHomeKind = null;
                _dirty = true;
            }
            if (_pendingSafeTurnHelp)
            {
                _safeTurnHelp = !_safeTurnHelp;
                _pendingSafeTurnHelp = false;
            }
            if (_pendingSafeTurn.HasValue)
            {
                Vessel safeVessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
                if (safeVessel != null)
                {
                    SafeTurnChoice.Set(safeVessel, _pendingSafeTurn.Value);
                }
                _pendingSafeTurn = null;
            }
            if (_pendingAll.HasValue)
            {
                _all = _pendingAll.Value;
                _pendingAll = null;
            }
            if (_form.Apply())
            {
                _dirty = true;
            }
        }

        /// <summary>
        /// Первый узел со спутника уже поставлен по выбранному окну, второй - впереди (2026-12-23). У быстрого окна при
        /// тесном пределе ширина бывает меньше суток, и к выходу из сферы спутника оно успевает закрыться.
        /// </summary>
        private bool Halfway()
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            return _pickedKey != null && _moonPlaced != null && _moonPlaced.Route == _pickedKey
                   && vessel != null && _moonPlaced.Vessel == vessel.id;
        }

        /// <summary>Перелёт формы - заново только при смене «откуда» или «куда».</summary>
        private void PrepareRoute()
        {
            string key = _form.Origin + "|" + _form.Target;
            if (key == _routeFor)
            {
                return;
            }
            _routeFor = key;
            _route = _form.Origin != null && _form.Target != null
                ? TransferRoute.Resolve(_bodies, _form.Origin, _form.Target)
                : null;
            _routeKey = _route != null && _route.Kind == RouteKind.Transfer ? _route.From.Id + ">" + _route.To.Id : null;
            // Выбранное окно держится, пока пара планет та же: «Откуда» сменили с планеты на её спутник - окно прежнее.
            // Раньше оно забывалось при любой смене формы, и вместо «Бомж-тура» выходило ближайшее, дороже (2027-01-02).
            if (_pickedKey != null && _routeKey != null
                && (_pickedKey.StartsWith(_routeKey + "@", StringComparison.Ordinal)
                    || _pickedKey.StartsWith(_routeKey + "~", StringComparison.Ordinal)))
            {
                _routeKey = _pickedKey;
            }
            else
            {
                _pickedKey = null;
            }
            if (_built != null && (_built.Plan != null || _built.Moon != null))
            {
                _built = null;
            }
            _dirty = true;
        }

        /// <summary>
        /// Поля - за орбитой (2026-11-03, замечание автора: на Мохо в поле стояло −129,9 км, перицентр с
        /// Айка). Прежде пустое поле заполнялось один раз и так оставалось до конца запуска игры, через все
        /// аппараты и тела. Теперь поле, которое игрок не трогал, всегда показывает орбиту, от неё и правят;
        /// поправленное остаётся, пока орбита не придёт к нему. Другой аппарат или другое тело - поправленное
        /// тоже забывается: оно было про прежнюю орбиту. Раз в секунду, как и надписи. Пока в поле вводят,
        /// его не трогаем - IMGUI держит свою копию.
        /// </summary>
        private void Prefill()
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || _typing)
            {
                return;
            }
            var second = (long)Math.Floor(LaunchScan.Now);
            if (vessel.id == _filledFor && second == _filledAt)
            {
                return;
            }
            _filledAt = second;
            if (vessel.id != _filledFor)
            {
                _filledFor = vessel.id;
                _filledBody = null;
                ClearFields();
            }
            if (NodePlanner.Blocker() != null)
            {
                return;
            }

            double earliest, last;
            int nodes;
            Orbit orbit = NodePlanner.Base(vessel, out earliest, out last, out nodes);
            if (orbit.referenceBody.bodyName != _filledBody)
            {
                _filledBody = orbit.referenceBody.bodyName;
                ClearFields();
            }
            Follow(ref _apoapsis, ref _apoapsisFilled,
                orbit.eccentricity < 1.0 ? Number(orbit.ApA / 1000.0, "0.#") : string.Empty);
            Follow(ref _periapsis, ref _periapsisFilled, Number(orbit.PeA / 1000.0, "0.#"));
            Follow(ref _inclination, ref _inclinationFilled, Number(orbit.inclination, "0.#"));
            Follow(ref _altitude, ref _altitudeFilled,
                Number(Math.Round((orbit.eccentricity < 1.0 ? orbit.ApA : orbit.PeA) / 1000.0), "0"));
        }

        private void ClearFields()
        {
            _apoapsis = string.Empty;
            _periapsis = string.Empty;
            _inclination = string.Empty;
            _altitude = string.Empty;
        }

        private void Follow(ref string field, ref string filled, string fresh)
        {
            if (!Touched(field, filled))
            {
                field = fresh;
            }
            if (filled != fresh)
            {
                filled = fresh;
                _dirty = true;
            }
        }

        /// <summary>
        /// Поле поправил игрок: в нём другое число, чем поставил плагин. Числом, а не строкой: 37.1 и 37,1 -
        /// одно и то же. Пустое - не поправил: снова покажет орбиту.
        /// </summary>
        private static bool Touched(string field, string filled)
        {
            double a, b;
            return field.Length > 0 && field != filled
                && !(Parse(field, out a) && Parse(filled, out b) && Math.Abs(a - b) < 0.05);
        }

        // -------------------------------------------------------------------
        // Узлы
        // -------------------------------------------------------------------

        /// <summary>Нажата «Построить узел»: узел выбранной операции.</summary>
        private void Create(double now)
        {
            _status = null;
            _built = null;
            _executor.ClearOutcome();
            try
            {
                if (_op == Operation.Transfer)
                {
                    BuildTransfer(now);
                }
                else
                {
                    BuildOrbital();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning(Tag + " узел не построился: " + e);
                _status = T("buildFailed");
            }

            // Орбита после узла уже другая: поля - за ней сразу, а не через секунду. Иначе
            // в эту секунду кнопка построила бы ещё один узел по тем же числам.
            _filledAt = long.MinValue;

            // Цепочку забыть, только если узлы и правда построены заново:
            // отлёт запоминает её сам (Keep), другие операции её заменяют. Не
            // построилось (например, «уже есть узлы») - узлы цепочки на месте,
            // и после следующего разгона их надо перестроить, как прежде.
            if (_built != null && _built.Chain == null)
            {
                _chainRoute = null;
            }
            if (_built != null && _built.TurnBody == null)
            {
                _turnBody = null;
            }
        }

        /// <summary>Запомнить, зачем поставлены узлы кнопки «Построить манёвр».</summary>
        private void NoteNodes(Vessel vessel, List<NodePlan> plans, Built built)
        {
            for (int i = 0; i < plans.Count; i++)
            {
                if (built.NoteTarget == null)
                {
                    NodeNotes.Add(vessel, plans[i].Time, "nodeOp", OperationKeys[(int)_op]);
                    continue;
                }
                string key = i == 0 ? (built.Underway ? "nodeCorrection" : "nodeTo")
                    : built.TurnBody != null ? "nodeTurn" : "nodeMatch";
                NodeNotes.Add(vessel, plans[i].Time, key, built.NoteTarget);
            }
        }

        /// <summary>
        /// Узлы операций у своего тела. Предусловия проверяются ещё раз: с
        /// последней надписи могла пройти секунда, а аппарат - смениться.
        /// </summary>
        private void BuildOrbital()
        {
            string blocker = NodePlanner.Blocker();
            if (blocker != null)
            {
                _status = T(blocker);
                return;
            }

            Vessel vessel = FlightGlobals.ActiveVessel;
            double earliest, last;
            int nodes;
            Orbit orbit = NodePlanner.Base(vessel, out earliest, out last, out nodes);
            CelestialBody body = orbit.referenceBody;
            OrbitShape shape = NodePlanner.Shape(orbit, earliest);
            var plans = new List<NodePlan>();
            var built = new Built();
            string error = Plan(vessel, orbit, shape, earliest, last, plans, built);
            if (error != null)
            {
                _status = error;
                return;
            }
            if (plans.Count == 0)
            {
                _status = T("buildFailed");
                return;
            }

            double end = NodePlanner.End(orbit);
            foreach (NodePlan plan in plans)
            {
                if (plan.Time > end)
                {
                    _status = string.Format(T("beyondPatch"), Name(body.bodyName));
                    return;
                }
            }

            NodePlanner.Place(vessel, plans);
            NoteNodes(vessel, plans, built);
            built.First = plans[0].Time;
            built.FirstDv = plans[0].DeltaV.Length;
            if (plans.Count > 1)
            {
                built.Second = plans[1].Time;
                built.SecondDv = plans[1].DeltaV.Length;
            }
            _built = built;
            Stamp();
            // Поле сделало своё, снова за орбитой (2026-11-04): иначе на новой орбите 62,4 × 62,4 км то же
            // «62» попросило бы ещё два узла, уже ради самой разницы.
            if (built.Apsis == "apKept")
            {
                _apoapsis = string.Empty;
            }
            else if (built.Apsis == "peKept")
            {
                _periapsis = string.Empty;
            }
            // Под фокусом поля не заполняются (Prefill), а клик по кнопке фокус не снимает. 2026-12-22, снимок
            // автора: ввёл апоцентр ниже перицентра, построил узлы, а «Перицентр» сменился только от клика мимо
            // поля, будто его переписал этот клик.
            GUIUtility.keyboardControl = 0;
            _typing = false;
            if (built.TurnBody != null)
            {
                // Без поворота плоскости встречи не будет - как у цепочки, подряд.
                _all = true;
                _turnBody = built.TurnBody;
                _turnVessel = vessel.id;
                _turnTime = plans[1].Time;
                _turnArrival = built.Meet;
            }

            Vec3 north = NodePlanner.North(orbit);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] {0}: узлов {1}, первый через {2:0} с, Δv {3:0.0} м/с{4}; наклонение по осям {5:0.000}°, у игры {6:0.000}°",
                _op, plans.Count, plans[0].Time - Planetarium.GetUniversalTime(), plans[0].DeltaV.Length,
                plans.Count > 1 ? string.Format(CultureInfo.InvariantCulture, ", второй Δv {0:0.0} м/с", plans[1].DeltaV.Length) : "",
                shape.Inclination(north), orbit.inclination));
        }

        /// <summary>
        /// Узлы операции в <paramref name="plans"/>; <c>null</c> - посчитаны,
        /// иначе готовая надпись, почему нет.
        /// </summary>
        private string Plan(Vessel vessel, Orbit orbit, OrbitShape shape, double earliest, double last,
            List<NodePlan> plans, Built built)
        {
            CelestialBody body = orbit.referenceBody;
            Vec3 r, v, dv;
            PlanTrouble trouble;
            double value, t;
            string error;

            switch (_op)
            {
                case Operation.Hohmann:
                    if (_toTarget)
                    {
                        return PlanTarget(orbit, shape, earliest, plans, built);
                    }
                    error = Radius(_altitude, T("altitude"), body, out value);
                    if (error != null)
                    {
                        return error;
                    }
                    NodePlan first, second;
                    bool both;
                    trouble = Hohmann.ToAltitude(shape, value, earliest, out first, out second, out both);
                    if (trouble != PlanTrouble.None)
                    {
                        return Trouble(trouble, shape, double.NaN, body.Radius);
                    }
                    plans.Add(first);
                    if (both)
                    {
                        plans.Add(second);
                    }
                    return null;

                case Operation.Circularize:
                    error = When(shape, _circWhen, earliest, last, out t);
                    if (error != null)
                    {
                        return error;
                    }
                    shape.StateAt(t, out r, out v);
                    trouble = OrbitBurn.Circularize(r, v, shape.Mu, out dv);
                    break;

                case Operation.Heights:
                {
                    double apoapsis, periapsis;
                    t = double.NaN;
                    error = HeightFields(body, out apoapsis, out periapsis);
                    if (error == null && _heightsWhen == Moment.After)
                    {
                        error = When(shape, Moment.After, earliest, last, out t);
                    }
                    if (error != null)
                    {
                        return error;
                    }
                    HeightsPlan heights = OrbitBurn.Heights(shape, t, earliest, apoapsis, periapsis, AirTop(body));
                    if (heights.Trouble != PlanTrouble.None)
                    {
                        return Trouble(heights.Trouble, shape, t, body.Radius);
                    }
                    plans.Add(heights.First);
                    if (heights.Both)
                    {
                        plans.Add(heights.Second);
                    }
                    built.Apsis = HeightsNote(heights, _heightsWhen == Moment.After, double.IsNaN(periapsis));
                    built.ApsisHeight = heights.Periapsis - body.Radius;
                    built.BelowSurface = heights.Periapsis < body.Radius;
                    return null;
                }

                case Operation.Inclination:
                    if (_incToTarget)
                    {
                        ITargetable planeTarget = PlaneTarget(orbit, out error);
                        if (planeTarget == null)
                        {
                            return error;
                        }
                        if (OnSurface(planeTarget))
                        {
                            OverPoint over;
                            error = OverNode(orbit, shape, planeTarget, earliest, out over);
                            if (error != null)
                            {
                                return error;
                            }
                            Vessel craft = planeTarget.GetVessel();
                            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                                "{0} поворот над цель {1}: широта {2:0.00}°, долгота {3:0.00}°, поворот {4:0.00}°, пролёт через {5:0} с после узла",
                                Tag, TargetName(planeTarget), craft.latitude, craft.longitude, over.Angle, over.Pass - over.Time));
                            t = over.Time;
                            shape.StateAt(t, out r, out v);
                            dv = over.DeltaV;
                            trouble = PlanTrouble.None;
                            break;
                        }
                        Vec3 rt, vt;
                        NodePlanner.StateOf(planeTarget.GetOrbit())(Planetarium.GetUniversalTime(), out rt, out vt);
                        Vec3 targetNormal = Vec3.Cross(rt, vt);
                        error = PlaneNodeTime(shape, targetNormal, earliest, out t);
                        if (error != null)
                        {
                            return error;
                        }
                        shape.StateAt(t, out r, out v);
                        trouble = Rendezvous.ToPlane(r, v, targetNormal, out dv);
                        break;
                    }
                    if (!Parse(_inclination, out value) || value < 0.0 || value > 180.0)
                    {
                        return T("badInclination");
                    }
                    Vec3 north = NodePlanner.North(orbit);
                    error = NodeTime(shape, north, earliest, out t);
                    if (error != null)
                    {
                        return error;
                    }
                    shape.StateAt(t, out r, out v);
                    trouble = OrbitBurn.ToInclination(r, v, north, value, out dv);
                    break;

                case Operation.Return:
                {
                    if (!Parse(_returnPe, out value) || value < 0.0)
                    {
                        return string.Format(T("badNumber"), T("retPe"));
                    }
                    ReturnLeg leg = ReturnLegFor(orbit, value * 1000.0, out error);
                    if (leg == null)
                    {
                        return error;
                    }
                    ReturnPlan back = MoonReturn.Plan(leg, earliest, _returnFlat);
                    if (back == null)
                    {
                        return T("retNoPlan");
                    }
                    t = back.BurnTime;
                    NodePlanner.StateOf(orbit)(t, out r, out v);
                    dv = back.DeltaV;
                    CelestialBody planet = body.referenceBody;
                    built.ReturnBody = planet.bodyName;
                    built.ReturnPeriapsis = back.Periapsis - planet.Radius;
                    built.ReturnInclination = back.Inclination;
                    built.Avoided = back.Avoided;
                    built.Shift = back.Shift;
                    built.Crossed = back.Crossed;
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "{0} возврат к {1}: {2:0.0} м/с, перицентр {3:0.0} км, наклонение {4:0.0}°{5}{6}",
                        Tag, planet.bodyName, back.DeltaV.Length, built.ReturnPeriapsis / 1000.0, back.Inclination,
                        back.Avoided != null ? string.Format(CultureInfo.InvariantCulture,
                            ", перенесён на {0:0} с из-за {1}", back.Shift, back.Avoided) : "",
                        back.Crossed != null ? ", путь через сферу " + back.Crossed : ""));
                    trouble = PlanTrouble.None;
                    break;
                }

                case Operation.Home:
                {
                    if (!Parse(_homePe, out value) || value < 0.0)
                    {
                        return string.Format(T("badNumber"), T("retPe"));
                    }
                    bool targeted;
                    CelestialBody home = HomeBody(orbit, out targeted);
                    if (home == null)
                    {
                        return string.Format(T("homeNoBody"), Name(body.bodyName));
                    }
                    List<HomeOption> options = PlanetReturn.Plan(HomeLegFor(orbit, home, value * 1000.0), earliest);
                    HomeOption pick = Chosen(options);
                    if (pick == null)
                    {
                        return string.Format(T("homeNoPlan"), Name(home.bodyName));
                    }
                    t = pick.BurnTime;
                    NodePlanner.StateOf(orbit)(t, out r, out v);
                    dv = pick.DeltaV;
                    built.HomeBody = home.bodyName;
                    built.HomePeriapsis = pick.Periapsis - home.Radius;
                    built.HomeEntry = pick.Entry;
                    trouble = PlanTrouble.None;
                    break;
                }

                default:
                    return T("buildFailed");
            }

            if (trouble != PlanTrouble.None)
            {
                return Trouble(trouble, shape, t, body.Radius);
            }
            plans.Add(new NodePlan(t, r, v, dv));
            return null;
        }

        /// <summary>
        /// Какие высоты просят поля «Апоцентр» и «Перицентр», от центра, м. Поле, которое не трогали, -
        /// <c>NaN</c>: эта высота останется как есть, с точностью до метра, а не до десятой километра в поле.
        /// <c>null</c> - поля годятся, иначе надпись, почему нет.
        /// </summary>
        private string HeightFields(CelestialBody body, out double apoapsis, out double periapsis)
        {
            apoapsis = double.NaN;
            periapsis = double.NaN;
            bool ap = Touched(_apoapsis, _apoapsisFilled);
            bool pe = Touched(_periapsis, _periapsisFilled);
            if (!ap && !pe)
            {
                return T("heightsSame");
            }
            string error = ap ? Radius(_apoapsis, T("heightsAp"), body, out apoapsis) : null;
            return error ?? (pe ? Altitude(_periapsis, T("heightsPe"), body, out periapsis) : null);
        }

        /// <summary>
        /// Пояснение в итог, если узлы встали не так, как можно было ждать: <c>null</c> - как выбрано.
        /// <paramref name="chosen"/> - момент выбрал игрок, <paramref name="ap"/> - задан только апоцентр.
        /// </summary>
        private static string HeightsNote(HeightsPlan heights, bool chosen, bool ap)
        {
            if (heights.Kept)
            {
                return ap ? "apKept" : "peKept";
            }
            if (heights.Rounded && heights.Both)
            {
                return ap ? "apTwice" : "peTwice";
            }
            if (!chosen)
            {
                return null;
            }
            switch (heights.Way)
            {
                case HeightsWay.AtPeriapsis:
                    return "apMoved";
                case HeightsWay.AtApoapsis:
                    return "peMoved";
                case HeightsWay.Twice:
                    return "heightsTwice";
                default:
                    return null;
            }
        }

        /// <summary>Подпись первого варианта «Когда»: где встанут новые высоты.</summary>
        private static string BestKey(HeightsWay way)
        {
            switch (way)
            {
                case HeightsWay.AtPeriapsis:
                    return "atPe";
                case HeightsWay.AtApoapsis:
                    return "atAp";
                case HeightsWay.PeriapsisFirst:
                    return "atPeAp";
                case HeightsWay.ApoapsisFirst:
                    return "atApPe";
                case HeightsWay.Soon:
                    return "atSoon";
                default:
                    return "atBest";
            }
        }

        /// <summary>
        /// Гомановский переход к цели игры: спутнику - с прицелом на перицентр
        /// на его низкой орбите, а если он к прибытию вне плоскости орбиты, -
        /// со вторым узлом, который в пути её поворачивает; аппарату - со
        /// вторым узлом, который в момент встречи уравнивает скорости.
        /// </summary>
        private string PlanTarget(Orbit orbit, OrbitShape shape, double earliest, List<NodePlan> plans, Built built)
        {
            string error;
            ITargetable target = Target(orbit, out error);
            if (target == null)
            {
                return error;
            }

            var body = target as CelestialBody;
            double targetMu = body != null ? body.gravParameter : 0.0;
            double periapsis = body != null ? LowOrbitRadius(body) : 0.0;
            double sphere = body != null ? body.sphereOfInfluence : 0.0;
            TargetTransfer transfer;
            PlanTrouble trouble = Hohmann.ToTarget(shape, NodePlanner.StateOf(target.GetOrbit()), targetMu, periapsis,
                sphere, body == null, earliest, out transfer, ManeuverBuilder.Satellites(orbit.referenceBody, body));
            if (trouble != PlanTrouble.None)
            {
                return Trouble(trouble, shape, earliest, orbit.referenceBody.Radius);
            }
            if (transfer.Underway && transfer.Departure.DeltaV.Length < ManeuverBuilder.NoCorrection)
            {
                return T("corrNone");
            }

            // Встреча и так будет, только не на этом витке (2026-12-24): первое нажатие говорит об этом и узла не ставит,
            // второе - ставит.
            if (!double.IsNaN(transfer.WaitArrival))
            {
                string wait = TargetName(target) + "|" + Math.Round(transfer.WaitArrival / 60.0);
                if (_waitShown != wait)
                {
                    _waitShown = wait;
                    double dv = transfer.Departure.DeltaV.Length + (transfer.Turn != null ? transfer.Turn.Node.DeltaV.Length : 0.0);
                    return string.Format(T("waitTurns"), Duration(transfer.WaitArrival - Planetarium.GetUniversalTime()),
                        transfer.WaitTurn, Dv(dv));
                }
            }
            _waitShown = null;

            plans.Add(transfer.Departure);
            if (transfer.Matches)
            {
                plans.Add(transfer.Arrival);
            }
            if (transfer.Turn != null)
            {
                plans.Add(transfer.Turn.Node);
                built.TurnBody = body.bodyName;
            }
            built.NoteTarget = body != null ? body.bodyName : target.GetDisplayName();
            built.Meet = transfer.ArrivalTime;
            built.Rough = !transfer.Aimed;
            if (body != null && !double.IsNaN(transfer.Periapsis))
            {
                built.Periapsis = transfer.Periapsis - body.Radius;
            }
            if (transfer.Leaning)
            {
                built.Lean = OrbitShape.Angle(transfer.Flyby, NodePlanner.North(orbit));
            }
            built.Avoided = transfer.Avoided;
            built.Shift = transfer.Shift;
            built.Crossed = transfer.Crossed;
            built.Underway = transfer.Underway;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "{0} переход к {1}: наведение {2} (промах {3:0.0} км), прибытие через {4:0.0} ч, перицентр {5:0.0} км{6}{7}{8}{9}{10}",
                Tag, TargetName(target), transfer.Aimed ? "сошлось" : "не сошлось", transfer.Miss / 1000.0,
                (transfer.ArrivalTime - Planetarium.GetUniversalTime()) / 3600.0, built.Periapsis / 1000.0,
                transfer.Turn != null ? ", цель вне плоскости: второй узел её поворачивает" : "",
                transfer.Avoided != null ? string.Format(CultureInfo.InvariantCulture,
                    ", перенесён на {0:0} с из-за {1}", transfer.Shift, transfer.Avoided) : "",
                transfer.Crossed != null ? ", путь через сферу " + transfer.Crossed : "",
                transfer.Underway ? ", аппарат уже в пути: узел - поправка" : "",
                transfer.Leaning ? string.Format(CultureInfo.InvariantCulture,
                    ", цель вне плоскости: один узел, наклон прибытия {0:0}°", built.Lean) : ""));
            return null;
        }

        /// <summary>
        /// Цель игры, если гомановский переход к ней возможен: она есть и
        /// обращается вокруг того же тела. Нет - <c>null</c> и надпись почему.
        /// </summary>
        private ITargetable Target(Orbit orbit, out string error)
        {
            error = null;
            ITargetable target = FlightGlobals.fetch != null ? FlightGlobals.fetch.VesselTarget : null;
            Orbit targetOrbit = target != null ? target.GetOrbit() : null;
            if (targetOrbit == null)
            {
                error = T("noTarget");
                return null;
            }
            if (targetOrbit.referenceBody != orbit.referenceBody)
            {
                error = string.Format(T("targetOther"), TargetName(target), Name(orbit.referenceBody.bodyName));
                return null;
            }
            return target;
        }

        /// <summary>Цель, чью плоскость можно взять: есть и обращается вокруг того же тела. Нет - надпись почему.</summary>
        private ITargetable PlaneTarget(Orbit orbit, out string error)
        {
            error = null;
            ITargetable target = FlightGlobals.fetch != null ? FlightGlobals.fetch.VesselTarget : null;
            Orbit targetOrbit = target != null ? target.GetOrbit() : null;
            if (targetOrbit == null)
            {
                error = T("noTarget");
                return null;
            }
            if (targetOrbit.referenceBody != orbit.referenceBody)
            {
                error = string.Format(T("incTargetOther"), TargetName(target), Name(orbit.referenceBody.bodyName));
                return null;
            }
            return target;
        }

        /// <summary>
        /// Узел на пересечении с плоскостью цели: ближайший или тот, где дешевле. Плоскости совпадают -
        /// поворачивать нечего; встречные (180°) линии пересечения не имеют - годится любая точка.
        /// </summary>
        private string PlaneNodeTime(OrbitShape shape, Vec3 targetNormal, double earliest, out double time)
        {
            time = earliest;
            double tilt = Rendezvous.RelativeInclination(shape.Normal, targetNormal);
            if (tilt < 0.01)
            {
                return T("incSamePlane");
            }
            if (tilt > 179.99)
            {
                return null;
            }
            time = Rendezvous.NextRelativeNode(shape, targetNormal, earliest, _incWhere == NodeChoice.Cheapest);
            return double.IsNaN(time) ? T("tNoNode") : null;
        }

        private static bool OnSurface(ITargetable target)
        {
            Vessel craft = target.GetVessel();
            return craft != null && (craft.LandedOrSplashed || craft.situation == Vessel.Situations.PRELAUNCH);
        }

        /// <summary>
        /// Цель стоит на поверхности (2026-12-10): плоскости у неё нет, поворот - так, чтобы орбита прошла над ней
        /// (<see cref="LandingPlane.TurnOver"/>). Нет узла - надпись почему.
        /// </summary>
        private string OverNode(Orbit orbit, OrbitShape shape, ITargetable target, double earliest, out OverPoint over)
        {
            Vessel craft = target.GetVessel();
            CelestialBody body = orbit.referenceBody;
            // Оси орбит - мировые с перестановкой xzy, как у посадки в точку.
            Vector3d w = body.GetWorldSurfacePosition(craft.latitude, craft.longitude, craft.altitude) - body.position;
            double rate = body.rotates && Math.Abs(body.rotationPeriod) > 0.0 ? 2.0 * Math.PI / body.rotationPeriod : 0.0;
            if (!LandingPlane.TurnOver(shape, earliest, NodePlanner.North(orbit), rate, new Vec3(w.x, w.z, w.y),
                Planetarium.GetUniversalTime(), _incWhere == NodeChoice.Cheapest, out over))
            {
                return T("tNeedClosed");
            }
            return over.DeltaV.Length < 1.0 ? T("incOverAlready") : null;
        }

        private string TargetName(ITargetable target)
        {
            var body = target as CelestialBody;
            return body != null ? Name(body.bodyName) : target.GetDisplayName();
        }

        /// <summary>Низкая орбита тела - как у окон запуска и справочника: 10 км над атмосферой или рельефом.</summary>
        private double LowOrbitRadius(CelestialBody body)
        {
            LaunchBody found;
            if (_bodies != null && _bodies.TryGetValue(body.bodyName, out found) && found.LowOrbitRadius > body.Radius)
            {
                return found.LowOrbitRadius;
            }
            return AirTop(body) + 10000.0;
        }

        /// <summary>Верх атмосферы, а без неё поверхность, от центра, м.</summary>
        private static double AirTop(CelestialBody body)
        {
            return body.Radius + (body.atmosphere ? body.atmosphereDepth : 0.0);
        }

        /// <summary>
        /// Момент узла: апоцентр, перицентр или через сколько-то секунд - от
        /// последнего узла, а без узлов - от «сейчас». Апсида - не раньше
        /// <paramref name="earliest"/>, иначе на следующем витке.
        /// </summary>
        private string When(OrbitShape shape, Moment moment, double earliest, double last, out double time)
        {
            time = double.NaN;
            switch (moment)
            {
                case Moment.Apoapsis:
                    time = shape.NextApoapsis(earliest);
                    return double.IsNaN(time) ? T("tNeedClosed") : null;
                case Moment.Periapsis:
                    time = shape.NextPeriapsis(earliest);
                    return double.IsNaN(time) ? T("tNoPeriapsis") : null;
                default:
                    double seconds;
                    if (!Parse(_after, out seconds) || seconds < 0.0)
                    {
                        return T("badAfter");
                    }
                    double from = double.IsNaN(last) ? Planetarium.GetUniversalTime() : last;
                    time = from + Math.Max(1.0, seconds);
                    return null;
            }
        }

        /// <summary>
        /// Узел на экваторе для наклонения: ближайший или тот, где аппарат дальше
        /// от тела, - там он медленнее и поворот дешевле. У экваториальной
        /// орбиты узлов нет - тогда любая точка, через минуту.
        /// </summary>
        private string NodeTime(OrbitShape shape, Vec3 north, double earliest, out double time)
        {
            double ascending = shape.NextNode(north, true, earliest);
            double descending = shape.NextNode(north, false, earliest);
            if (double.IsNaN(ascending) && double.IsNaN(descending))
            {
                time = earliest;
                return Vec3.Cross(north, shape.Normal).Length <= 1e-9 * north.Length * shape.Normal.Length
                    ? null
                    : T("tNoNode");
            }
            if (double.IsNaN(ascending) || double.IsNaN(descending))
            {
                time = double.IsNaN(ascending) ? descending : ascending;
                return null;
            }

            time = Math.Min(ascending, descending);
            if (_incWhere == NodeChoice.Cheapest)
            {
                Vec3 ra, va, rd, vd;
                shape.StateAt(ascending, out ra, out va);
                shape.StateAt(descending, out rd, out vd);
                if (Math.Abs(ra.Length - rd.Length) > 1e-3 * ra.Length)
                {
                    time = ra.Length > rd.Length ? ascending : descending;
                }
            }
            return null;
        }

        /// <summary>Радиус по высоте поля, м; выше сферы влияния - нельзя.</summary>
        private string Radius(string text, string field, CelestialBody body, out double radius)
        {
            string error = Altitude(text, field, body, out radius);
            if (error != null)
            {
                return error;
            }
            if (radius >= body.sphereOfInfluence)
            {
                return string.Format(T("aboveSphere"), Km(radius - body.Radius), Name(body.bodyName),
                    Km(body.sphereOfInfluence - body.Radius));
            }
            return null;
        }

        /// <summary>Радиус по высоте поля в километрах, м; не ниже центра тела.</summary>
        private string Altitude(string text, string field, CelestialBody body, out double radius)
        {
            double km;
            radius = double.NaN;
            if (!Parse(text, out km) || body.Radius + km * 1000.0 <= 0.0)
            {
                return string.Format(T("badNumber"), field);
            }
            radius = body.Radius + km * 1000.0;
            return null;
        }

        private string Trouble(PlanTrouble trouble, OrbitShape shape, double time, double radius)
        {
            switch (trouble)
            {
                case PlanTrouble.Radial:
                    return T("tRadial");
                case PlanTrouble.BelowBurn:
                case PlanTrouble.AboveBurn:
                    Vec3 r, v;
                    shape.StateAt(double.IsNaN(time) ? shape.Time : time, out r, out v);
                    return string.Format(T(trouble == PlanTrouble.BelowBurn ? "tBelowBurn" : "tAboveBurn"),
                        Km(r.Length - radius));
                case PlanTrouble.Escape:
                    return T("tEscape");
                case PlanTrouble.NoPeriapsis:
                    return T("tNoPeriapsis");
                case PlanTrouble.NeedClosed:
                    return T("tNeedClosed");
                case PlanTrouble.NoNode:
                case PlanTrouble.Equatorial:
                    return T("tNoNode");
                case PlanTrouble.TargetOpen:
                    return T("tTargetOpen");
                case PlanTrouble.NoPhase:
                    return T("tNoPhase");
                case PlanTrouble.Crossed:
                    return T("tCrossed");
                default:
                    return T("buildFailed");
            }
        }

        /// <summary>
        /// Переход к другой планете - узел разгона в окно по сумме на орбите
        /// текущего аппарата, как было у Kerb Window Finder (<see cref="ManeuverBuilder.Build"/>).
        /// </summary>
        private void BuildTransfer(double now)
        {
            Entry entry = WindowStore.Find(_routeKey);
            if (_route == null || _route.Kind != RouteKind.Transfer || !Usable(entry, now) && !(Halfway() && entry != null && entry.Window != null))
            {
                _status = T("buildWait");
                return;
            }

            string body;
            MoonFormView moon = WatchMoon(now, out body);
            if (moon.Blocker != null)
            {
                _status = string.Format(T(moon.Blocker), Name(body));
                return;
            }

            if (ManeuverBuilder.AtMoon(FlightGlobals.ActiveVessel, _route))
            {
                BuildFromMoon(entry.Window, body);
                return;
            }

            // Второй из двух узлов со спутника - от момента и к прибытию его плана: дата окна могла
            // бы отложить узел на несколько витков, а через дни аппарат вернётся к спутнику.
            KickChain chain = null;
            string error = null;
            if (moon.Phase == MoonFormPhase.Second)
            {
                error = ManeuverBuilder.Build(_route, moon.Plan.SecondAround, moon.Plan.Arrival, out chain,
                    entry.Window.Limit, entry.Window.LimitBy);
            }

            // Обычный узел с планеты: план этого аппарата кончился. Чужой план он не трогает: тот узел стоит у другого.
            if (_moonPlaced != null && _moonPlaced.Vessel == FlightGlobals.ActiveVessel.id)
            {
                _moonPlaced = null;
            }
            if (chain == null)
            {
                error = ManeuverBuilder.Build(_route, entry.Window, out chain);
            }
            if (error != null)
            {
                _status = string.Format(T(error), Name(body));
                return;
            }
            Keep(chain, _route);
            _chainLimit = entry.Window.Limit;
            _chainLimitBy = entry.Window.LimitBy;
            if (chain.IsChain)
            {
                _all = true;
            }
        }

        /// <summary>
        /// Отлёт со спутника: первый узел плана. Считается заново, а не берётся из подробностей: с
        /// последней надписи могло пройти время. Два узла - второй поставит эта же кнопка
        /// после выхода из сферы спутника (<see cref="_moonPlaced"/>).
        /// </summary>
        private void BuildFromMoon(LaunchWindow window, string moonBody)
        {
            EjectionTrouble trouble;
            MoonDeparturePlan plan = ManeuverBuilder.MoonPlan(_route, window, out trouble);
            if (plan == null)
            {
                _status = string.Format(T(trouble == EjectionTrouble.Plane ? "buildPlane" : "buildFailed"), Name(moonBody));
                return;
            }
            ManeuverBuilder.PlaceMoon(_route, plan);
            Vessel vessel = FlightGlobals.ActiveVessel;
            _moonPlaced = new MoonPlacement { Plan = plan, Vessel = vessel.id, Route = _routeKey, Moon = moonBody };
            _moonSolver = vessel.patchedConicSolver;
            _moonSolverAt = -100f;
            _moonKey = null;
            _built = new Built
            {
                First = plan.BurnTime,
                FirstDv = plan.DeltaV.Length,
                Moon = plan,
                MoonBody = moonBody,
                PlanetBody = _route.From.Id,
                Target = _route.To.Id,
            };
            Stamp();
        }

        /// <summary>
        /// План отлёта со спутника для подробностей: при смене аппарата, окна, цели, числа узлов или
        /// орбиты, когда прошёл его момент, а если плана нет - раз в 30 с.
        /// </summary>
        private void RefreshMoon(Entry entry, double now)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            Orbit orbit = vessel.orbit;

            // Грубее, чем у возврата к планете: на активном аппарате орбита чуть дышит каждый кадр,
            // а план дороже надписи. Цене это не мешает, момент уточнит нажатие кнопки.
            string key = vessel.id + "|" + _routeKey + "|" + Math.Round(entry.Window.Departure) + "|"
                         + Math.Round(orbit.semiMajorAxis / 100.0) + "|" + Math.Round(orbit.eccentricity, 4) + "|"
                         + Math.Round(orbit.inclination, 2);
            bool passed = _moonPlan != null && _moonPlan.BurnTime < now + 60.0;
            bool retry = _moonPlan == null && Time.realtimeSinceStartup - _moonAt > 30f;
            if (key != _moonKey || passed || retry)
            {
                _moonKey = key;
                _moonAt = Time.realtimeSinceStartup;
                _moonPlan = ManeuverBuilder.MoonPlan(_route, entry.Window, out _moonTrouble);
            }
        }

        /// <summary>
        /// Что форма говорит об отлёте со спутника и почему бледна «Построить узел» (<see cref="MoonForm"/>);
        /// <paramref name="body"/> - тело для подстановки в строку. Здесь же забывается всё, что больше
        /// не верно: план, когда он ни о чём, и надпись «Узел построен», когда узла нет. Иначе она
        /// сменилась бы только новым нажатием: «через 0 с» после выполненного руками, чужая на другом аппарате.
        /// План от настоящей орбиты считается только для формы: на других операциях его не показывают.
        /// </summary>
        private MoonFormView WatchMoon(double now, out string body)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            Entry entry = WindowStore.Find(_routeKey);
            string blocker = ManeuverBuilder.Blocker(_route, out body);
            MoonDeparturePlan placed = _moonPlaced != null ? _moonPlaced.Plan : null;
            var facts = new MoonFormFacts
            {
                Blocker = blocker,
                AtMoon = ManeuverBuilder.AtMoon(vessel, _route),
                Vessel = vessel != null ? vessel.id : Guid.Empty,
                Body = vessel != null && vessel.mainBody != null ? vessel.mainBody.bodyName : null,
                Route = _routeKey,
                Planet = _route.From.Id,
                WindowReady = Usable(entry, now) || Halfway() && entry != null && entry.Window != null,
                FromMoon = _route.From.Id != _form.Origin,
                Placement = _moonPlaced,
                NodeStands = placed != null && NodePlanner.HasNode(vessel, placed.BurnTime, placed.DeltaV.Length),
                Now = now,
            };
            if (_op == Operation.Transfer && MoonForm.PhaseOf(facts) == MoonFormPhase.Fresh)
            {
                RefreshMoon(entry, now);
            }

            MoonFormView view = MoonForm.View(facts, _moonPlan, _moonTrouble);
            if (view.Forget && NodesSettled(vessel))
            {
                _moonPlaced = null;
            }
            if (_built != null && _built.Moon != null && view.Phase != MoonFormPhase.Placed)
            {
                _built = null;
            }
            return view;
        }

        /// <summary>
        /// Можно ли верить, что узла нет. Новый <c>PatchedConicSolver</c> - смена сцены, возврат на аппарат -
        /// поднимает узлы из файла сопрограммой <c>Start</c>, по одному за кадр (сверено инспектором
        /// 2026-11-04), а до этого список узлов пуст. Забудь план в такой кадр - кнопка потеряла бы второй
        /// узел. Поэтому первые 3 с после нового решателя отсутствие узла ничего не значит.
        /// </summary>
        private bool NodesSettled(Vessel vessel)
        {
            PatchedConicSolver solver = vessel != null ? vessel.patchedConicSolver : null;
            if (solver != _moonSolver)
            {
                _moonSolver = solver;
                _moonSolverAt = Time.realtimeSinceStartup;
            }
            return solver != null && Time.realtimeSinceStartup - _moonSolverAt > 3f;
        }

        /// <summary>
        /// Построенные узлы отлёта - в надпись; у цепочки - запомнить её, чтобы
        /// перенацеливать после каждого узла (<see cref="Retarget"/>).
        /// </summary>
        private void Keep(KickChain chain, TransferRoute route)
        {
            _built = new Built
            {
                First = chain.Nodes[0].Time,
                FirstDv = chain.Nodes[0].DeltaV.Length,
                Plan = chain.Ejection,
                Target = route.To.Id,
                Chain = chain,
            };
            Stamp();
            Vessel vessel = FlightGlobals.ActiveVessel;
            _chainRoute = chain.IsChain && vessel != null ? route : null;
            _chainVessel = vessel != null ? vessel.id : Guid.Empty;
            _chainDeparture = chain.Departure;
            _chainArrival = chain.Ejection.Arrival;
        }

        /// <summary>
        /// Цепочка отлёта после выполненного узла: разгон не мгновенный, и
        /// орбита после него чуть не та, - оставшиеся узлы снимаются и строятся
        /// заново по фактической орбите к тому же сроку и прибытию, как
        /// «Исправить траекторию», но сами. Узлов не осталось или аппарат
        /// сменился - цепочка кончилась.
        /// <para>
        /// Узла отлёта нет - тоже (2026-11-03): узлы на аппарате не её, снимать их нельзя.
        /// Так бывает после загрузки сохранения: аппарат тот же по id, а первый же
        /// выполненный узел снял бы все узлы из файла и поставил прежние.
        /// </para>
        /// </summary>
        private void Retarget()
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (_chainRoute == null)
            {
                return;
            }
            if (vessel == null || vessel.id != _chainVessel || NodePlanner.Count(vessel) == 0
                || !NodePlanner.HasAt(vessel, _chainDeparture))
            {
                Debug.Log(Tag + " цепочка кончилась: " + (vessel == null ? "нет аппарата"
                    : vessel.id != _chainVessel ? "другой аппарат"
                    : NodePlanner.Count(vessel) == 0 ? "узлов не осталось" : "узла отлёта нет, узлы остаются"));
                _chainRoute = null;
                return;
            }
            TransferRoute route = _chainRoute;
            NodePlanner.RemoveAll(vessel);
            string body;
            string error = ManeuverBuilder.Blocker(route, out body);
            KickChain chain = null;
            try
            {
                error = error ?? ManeuverBuilder.Build(route, _chainDeparture, _chainArrival, out chain, _chainLimit,
                    _chainLimitBy);
            }
            catch (Exception e)
            {
                Debug.LogWarning(Tag + " цепочка не перенацелилась: " + e);
                error = "buildFailed";
            }
            if (error != null)
            {
                _chainRoute = null;
                _status = string.Format(T("chainLost"), string.Format(T(error), Name(body)));
                Debug.Log(Tag + " цепочка отлёта не перенацелилась: " + error);
                return;
            }
            Keep(chain, route);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "{0} цепочка перенацелена: узлов {1}, отлёт через {2:0.0} ч", Tag, chain.Nodes.Count,
                (chain.Departure - Planetarium.GetUniversalTime()) / 3600.0));
        }

        /// <summary>
        /// Поворот плоскости после разгона гомановского перехода (2026-11-02):
        /// разгон не мгновенный, и путь после него чуть не тот, - узел строится
        /// заново по фактической орбите к той же цели и тому же прибытию, как у
        /// <see cref="Retarget"/>. Не сошлось - прежний узел остаётся: он близок
        /// к нужному. Первым стоит не узел поворота - разгон ещё не выполнен.
        /// </summary>
        private void RetargetTurn()
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (_turnBody == null || vessel == null || vessel.id != _turnVessel)
            {
                return;
            }
            ManeuverNode node = NodeReminder.FirstNode(vessel);
            if (node == null)
            {
                _turnBody = null;
                return;
            }
            if (Math.Abs(node.UT - _turnTime) > 1.0)
            {
                return;
            }

            CelestialBody body = FlightGlobals.GetBodyByName(_turnBody);
            _turnBody = null;
            PlaneTurn turn = null;
            try
            {
                double earliest = Planetarium.GetUniversalTime() + NodePlanner.Lead;
                if (body != null && body.referenceBody == vessel.orbit.referenceBody)
                {
                    turn = Hohmann.TurnPlane(NodePlanner.Shape(vessel.orbit, earliest), NodePlanner.StateOf(body.orbit),
                        body.gravParameter, LowOrbitRadius(body), body.sphereOfInfluence, earliest, _turnArrival);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning(Tag + " поворот плоскости не перестроился: " + e);
            }
            if (turn == null)
            {
                Debug.Log(Tag + " поворот плоскости не перестроился: остаётся прежний узел");
                return;
            }

            node.RemoveSelf();
            NodePlanner.Place(vessel, new[] { turn.Node });
            NodeNotes.Add(vessel, turn.Node.Time, "nodeTurn", body.bodyName);
            _built = new Built
            {
                First = turn.Node.Time,
                FirstDv = turn.Node.DeltaV.Length,
                Meet = turn.Arrival,
                Periapsis = turn.Periapsis - body.Radius,
                TurnBody = body.bodyName,
            };
            Stamp();
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "{0} поворот плоскости перестроен: Δv {1:0.0} м/с через {2:0.0} ч, промах {3:0.0} км, прибытие через {4:0.0} ч, перицентр {5:0.0} км",
                Tag, turn.Node.DeltaV.Length, (turn.Node.Time - Planetarium.GetUniversalTime()) / 3600.0, turn.Miss / 1000.0,
                (turn.Arrival - Planetarium.GetUniversalTime()) / 3600.0, _built.Periapsis / 1000.0));
        }

        /// <summary>
        /// Нажата «Исправить траекторию»: узел коррекции через 3 минуты. Курс и
        /// так верный - узла нет, об этом и надпись.
        /// </summary>
        private void CorrectNode()
        {
            _status = null;
            _choices = null;
            _built = null;
            _executor.ClearOutcome();
            if (_route == null || _route.Kind != RouteKind.Transfer)
            {
                return;
            }

            string target;
            string blocker = ManeuverBuilder.CorrectBlocker(_route, out target);
            if (blocker != null)
            {
                _status = string.Format(T(blocker), Name(target));
                return;
            }

            try
            {
                List<ManeuverBuilder.CorrectionChoice> choices;
                string error = ManeuverBuilder.Correct(_route, out choices);
                if (error != null)
                {
                    _status = string.Format(T(error), Name(target));
                    return;
                }
                if (choices.Count == 1)
                {
                    PlaceCorrection(choices[0].Plan);
                    return;
                }

                // Вариантов несколько - узел поставит щелчок по строке.
                _choices = choices;
                _choiceVessel = FlightGlobals.ActiveVessel.id;
                _choiceTarget = _route.To.Id;
                double now = Planetarium.GetUniversalTime();
                _choiceTexts.Clear();
                foreach (ManeuverBuilder.CorrectionChoice choice in choices)
                {
                    _choiceTexts.Add(string.Format(T("corrOption"), TravelBar.Name(choice.Tariff),
                        FineDv(choice.Plan.DeltaV.Length), Duration(choice.Plan.Arrival - now), Dv(choice.Plan.Capture)));
                }
                _status = T("corrPick");
            }
            catch (Exception e)
            {
                Debug.LogWarning(Tag + " узел коррекции не построился: " + e);
                _status = T("corrFailed");
            }
        }

        private void PlaceCorrection(EjectionPlan plan)
        {
            ManeuverBuilder.PlaceCorrection(FlightGlobals.ActiveVessel, _route.To.Id, plan);
            _built = new Built
            {
                First = plan.BurnTime,
                FirstDv = plan.DeltaV.Length,
                Plan = plan,
                Correction = true,
                Target = _route.To.Id,
            };
            Stamp();
            // Узел коррекции построен - цепочки отлёта больше нет.
            _chainRoute = null;
            _turnBody = null;
        }

        /// <summary>Щелчок по варианту поправки. Момент узла уже близко или прошёл - варианты считаются заново.</summary>
        private void PickCorrection(int index)
        {
            if (_choices == null || index >= _choices.Count || !ChoicesHold())
            {
                return;
            }
            EjectionPlan plan = _choices[index].Plan;
            if (plan.BurnTime < Planetarium.GetUniversalTime() + 30.0)
            {
                CorrectNode();
                return;
            }
            _choices = null;
            _status = null;
            PlaceCorrection(plan);
        }

        /// <summary>Варианты посчитаны для этого аппарата и этой цели.</summary>
        private bool ChoicesHold()
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            return _choices != null && vessel != null && vessel.id == _choiceVessel
                && _route != null && _route.Kind == RouteKind.Transfer && _route.To.Id == _choiceTarget;
        }

        /// <summary>
        /// Кто из исполнителя и автопилотов занят, кроме <paramref name="except"/>, -
        /// ключ строки «сначала остановите»; <c>null</c> - никто. Тягой и SAS
        /// правит кто-то один.
        /// </summary>
        private string Busy(object except)
        {
            if (_rendezvousPage.Running && except != _rendezvousPage)
            {
                return "rdvBusy";
            }
            if (_ascentPage.Running && except != _ascentPage)
            {
                return "ascBusy";
            }
            if (_landingPage.Running && except != _landingPage)
            {
                return "lndBusy";
            }
            if (_dockingPage.Running && except != _dockingPage)
            {
                return _dockingPage.Grabbing ? "grbBusy" : "dckBusy";
            }
            if (_heliProbe.Running && except != _heliProbe)
            {
                return "heliBusy";
            }
            if (_planePage.Running && except != _planePage)
            {
                return "planeFlying";
            }
            if (_heliPage.Running && except != _heliPage)
            {
                return "heliFlying";
            }
            if (_roverPage.Running && except != _roverPage)
            {
                return "rvrBusy";
            }
            if (_executor.Running && except != _executor)
            {
                return "execBusy";
            }
            return null;
        }

        /// <summary>Нажата «Выполнить манёвр» - начать; во время исполнения та же кнопка - «Остановить».</summary>
        private void ToggleExecute()
        {
            if (_executor.Running)
            {
                _executor.Stop();
                StopWarp("выполнение манёвра");
                return;
            }

            // Итог прошлого узла заслонил бы причину отказа: под кнопками он важнее _status (DrawButtons).
            _executor.ClearOutcome();
            string busy = Busy(_executor);
            if (busy != null)
            {
                _status = T(busy);
                return;
            }
            string error = _executor.Start();
            _built = null;
            _status = error != null ? T(error) : null;
        }

        /// <summary>Нажата «Удалить узлы»: исполнитель сначала останавливается - его узла не станет.</summary>
        private void RemoveNodes()
        {
            _choices = null;
            if (_executor.Running)
            {
                _executor.Stop();
            }
            _executor.ClearOutcome();
            _built = null;
            _chainRoute = null;
            _turnBody = null;
            int removed = NodePlanner.RemoveAll(FlightGlobals.ActiveVessel);
            _status = removed > 0 ? string.Format(T("removed"), removed) : T("noNodes");
        }

        /// <summary>
        /// Нажата «Напомнить» - здесь или на «Сближении»: пауза в «Будильнике» игры за минуту до
        /// начала манёвра, без окна правки и без сигнала - к узлу (<see cref="NodeReminder.Create"/>) или, между этапами
        /// сближения, к следующему этапу по плану (<see cref="NodeReminder.CreateStage"/>). Узел не трогается и не
        /// выполняется. Итог - строкой напоминания (<see cref="RefreshRemind"/>), а не <c>_status</c>: в компактном
        /// окне и на «Сближении» его не видно.
        /// </summary>
        private void Remind(double now)
        {
            double burnStart;
            bool offered;
            RendezvousPlan stage;
            string why;
            ManeuverNode node = RemindTarget(now, out burnStart, out offered, out why, out stage);
            Vessel vessel = FlightGlobals.ActiveVessel;
            // Кнопку показали секунду назад, а теперь её нет или напоминание уже есть - строка скажет сама.
            if (!offered)
            {
                return;
            }
            if (stage != null)
            {
                if (NodeReminder.MineStage(vessel) == null)
                {
                    string title = AlarmTitle(vessel, RendezvousPage.StageText(stage.Step));
                    _remindFailed = NodeReminder.CreateStage(vessel, burnStart, title) == null ? stage : null;
                }
                return;
            }
            if (node != null && NodeReminder.Find(node) == null)
            {
                // Узел этапа сближения - названием этапа: по траектории «Переход по Гоману» был бы просто новой орбитой.
                string what = _rendezvousPage.Underway && _executor.Node == node
                    ? RendezvousPage.StageText(_rendezvousPage.Step)
                    : NodeWhat(node);
                _remindFailed = NodeReminder.Create(vessel, node, burnStart, AlarmTitle(vessel, what)) == null ? node : null;
            }
        }

        /// <summary>
        /// Название будильника «Напомнить» (2026-11-11, просьба автора): «аппарат -> что делает манёвр», а не «Манёвр» игры, -
        /// в списке «Будильника» видно, чей и зачем. Стрелка - два знака «->», как просил автор; что делает - коротко, чтобы
        /// строка списка читалась целиком.
        /// </summary>
        private static string AlarmTitle(Vessel vessel, string what)
        {
            return vessel.GetDisplayName() + " -> " + what;
        }

        /// <summary>
        /// Что делает узел - по траектории после него (<see cref="PauseReminder.Effect"/>): встреча с другим телом -
        /// «перелёт: Кербин», уход из сферы - «отлёт: Дюна», сход, поворот плоскости - новое наклонение, иначе новая
        /// орбита, перицентр и апоцентр в км. Смотрим до встречи, выхода или следующего узла, не дальше 6 участков: дальше
        /// - уже не этот узел.
        /// </summary>
        private string NodeWhat(ManeuverNode node)
        {
            Orbit before = node.patch;
            Orbit after = node.nextPatch;
            if (before == null || after == null)
            {
                return string.Format(T("alarmBurn"), Dv(node.DeltaV.magnitude));
            }
            CelestialBody met = null;
            bool escape = after.patchEndTransition == Orbit.PatchTransitionType.ESCAPE;
            Orbit patch = after;
            for (int i = 0; i < 6 && patch != null; i++)
            {
                if (patch.patchEndTransition == Orbit.PatchTransitionType.ENCOUNTER && patch.nextPatch != null)
                {
                    met = patch.nextPatch.referenceBody;
                    break;
                }
                if (patch.patchEndTransition != Orbit.PatchTransitionType.ESCAPE)
                {
                    break;
                }
                patch = patch.nextPatch;
            }
            switch (PauseReminder.Effect(met != null, escape, before.PeA, before.ApA, before.inclination, after.PeA, after.ApA,
                after.inclination))
            {
                case ManeuverEffect.Encounter:
                    return string.Format(T("alarmTo"), Name(met.bodyName));
                case ManeuverEffect.Escape:
                    return string.Format(T("alarmLeave"), Name(before.referenceBody.bodyName));
                case ManeuverEffect.Deorbit:
                    return T("alarmDeorbit");
                case ManeuverEffect.Inclination:
                    return string.Format(T("alarmIncl"), after.inclination.ToString("0.0", Numbers));
                default:
                    // Коротко: целые км без пробелов между тысячами - строка списка должна читаться целиком.
                    return string.Format(T("alarmOrbit"), (after.PeA / 1000.0).ToString("0", CultureInfo.InvariantCulture),
                        (after.ApA / 1000.0).ToString("0", CultureInfo.InvariantCulture));
            }
        }

        /// <summary>
        /// К чему «Напомнить» (2026-11-10, просьба автора): исполнитель ждёт узел - к его узлу, по его началу манёвра
        /// (<paramref name="burnStart"/>); стоит - на «Построить манёвр» к ближайшему узлу аппарата, по оценке игры, а на
        /// «Сближении» между этапами (2026-11-11, автор: «была во время первого этапа, а после него нет») - к следующему
        /// этапу (<paramref name="stage"/>), по плану: его узел автопилот ставит только по «Выполнить». Кнопка есть
        /// (<paramref name="offered"/>), если узел ведёт сам игрок или «Сближение», с галочкой «все узлы» или «все этапы» и
        /// без неё (2026-12-09, <see cref="PauseReminder.Offered"/>). Узлы взлёта и посадки - без кнопки: их не просили.
        /// Есть цель, а напомнить нельзя - <paramref name="why"/>, ключ причины (2026-12-08): кнопка тогда видна бледной.
        /// Возвращает узел; <c>null</c> - узла нет: это этап, автопилот ещё не поставил узел или узлов у аппарата нет.
        /// </summary>
        private ManeuverNode RemindTarget(double now, out double burnStart, out bool offered, out string why,
            out RendezvousPlan stage)
        {
            burnStart = double.NaN;
            offered = false;
            why = null;
            stage = null;
            ICompactPage pilot = PilotPage();
            if (_executor.Running)
            {
                burnStart = _executor.BurnStart;
                bool burning = _executor.Current == ManeuverExecutor.Phase.Burn;
                if (pilot == null || pilot == _rendezvousPage)
                {
                    why = PauseReminder.Refusal(burning, burnStart - now);
                    offered = why == null;
                }
                return _executor.Node;
            }
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (pilot != null || vessel == null)
            {
                return null;
            }
            if (_page == Page.Rendezvous)
            {
                stage = _rendezvousPage.NextStage;
                if (stage != null)
                {
                    double thrust, isp;
                    AutoStaging.Engines(vessel, null, out thrust, out isp);
                    burnStart = PauseReminder.StageStart(stage.Node.Time, stage.Node.DeltaV.Length, vessel.totalMass, thrust,
                        isp);
                    why = PauseReminder.Refusal(false, burnStart - now);
                    offered = why == null;
                }
                return null;
            }
            if (_page != Page.Build)
            {
                return null;
            }
            ManeuverNode first = NodeReminder.FirstNode(vessel);
            why = first != null ? PauseReminder.Refusal(false, NodeReminder.BurnIn(first, now)) : null;
            offered = first != null && why == null;
            return first;
        }

        /// <summary>
        /// Кнопка и строка «Напомнить» - раз в секунду, для всех трёх мест. Своё напоминание к узлу или этапу - когда
        /// сработает; чужое (кнопкой у узла на карте) - что оно уже есть, кнопка бледная; не поставилось - «см. KSP.log».
        /// </summary>
        private void RefreshRemind(double now)
        {
            double burnStart;
            bool offered;
            RendezvousPlan stage;
            string why;
            ManeuverNode node = RemindTarget(now, out burnStart, out offered, out why, out stage);
            AlarmTypeBase own = stage != null ? NodeReminder.MineStage(FlightGlobals.ActiveVessel) : NodeReminder.Mine(node);
            bool any = own != null || node != null && NodeReminder.Find(node) != null;
            object target = stage != null ? (object)stage : node;
            // Нельзя напомнить - кнопка всё равно видна, бледная, с причиной (2026-12-08, автор: «должна быть видна, но не
            // активна»): с «Выполнять все узлы подряд» она пропадала, и было непонятно, куда делась.
            _remind.Visible = offered || why != null;
            _remind.Hint = why != null ? T(why) : any ? T("remindExists") : null;
            _remind.Line = own != null
                ? string.Format(T("remindSet"),
                    LaunchClock.Countdown(own.ut - now, _calendar.Day, W("dayUnit"), W("gap"), false))
                : offered && any ? T("remindExists")
                : offered && target != null && target == _remindFailed ? T("remindFailed")
                : null;
        }

        // -------------------------------------------------------------------
        // Надписи
        // -------------------------------------------------------------------

        private void Refresh(double now, long second)
        {
            _dirty = false;
            _shownSecond = second;
            _shownLang = ModLanguage.Current;

            _orbitLine = null;
            _targetLine = null;
            _note = null;
            _warning = null;
            _heightsBest = null;
            _createHint = null;
            _correctHint = null;

            Vessel vessel = FlightGlobals.ActiveVessel;
            string blocker = NodePlanner.Blocker();
            Orbit orbit = null;
            double earliest = double.NaN;
            if (blocker == null)
            {
                double last;
                int nodes;
                orbit = NodePlanner.Base(vessel, out earliest, out last, out nodes);
                _orbitLine = OrbitLine(orbit, nodes);
            }
            else if (blocker == "onGround")
            {
                _orbitLine = T("onGround");
            }

            if (_op == Operation.Transfer)
            {
                RefreshTransfer(now);
            }
            else
            {
                _createHint = blocker != null ? T(blocker) : null;
                RefreshOperation(orbit, earliest);
                if (_route != null && _route.Kind == RouteKind.Transfer)
                {
                    // Надпись об узле со спутника видна и здесь: снять её, если узла больше нет.
                    string moonBody;
                    WatchMoon(now, out moonBody);
                }
            }

            string exec = _executor.Running ? null : Busy(_executor) ?? ManeuverExecutor.Blocker() ?? ManeuverExecutor.SurfaceBlocker(false);
            _executeHint = exec != null ? T(exec) : null;
            _removeHint = NodePlanner.Count(vessel) > 0 ? null : T("noNodes");
            _execStatus = ExecStatus(now);
            _execSettings = ExecSettings();
            string noteKey, noteSubject;
            _execNote = NodeNotes.Next(vessel, out noteKey, out noteSubject)
                ? string.Format(T(noteKey), noteKey == "nodeOp" ? T(noteSubject) : Name(noteSubject))
                : null;

            // Строка своего напоминания теперь отдельная (2026-11-10): итог нажатий её не сменяет, она стоит, пока
            // напоминание не сработало, - прежде её стирала любая следующая кнопка.
            RefreshRemind(now);
            // Надпись о построенном - пока стоят её узлы и выбран тот же аппарат (2026-12-25).
            NoteState note = _built == null
                ? NoteState.Drop
                : NodeNote.State(vessel != null && vessel.id == _built.Vessel, _built.Nodes, NodePlanner.Stamps(vessel));
            if (note == NoteState.Drop)
            {
                _built = null;
            }
            _statusText = note == NoteState.Show ? BuiltText(now) : _status;
        }

        /// <summary>
        /// Запомнить, о каких узлах надпись: по ним видно, стоят ли они ещё (<see cref="NodeNote"/>). Берутся сами
        /// узлы аппарата у моментов надписи: их импульс у игры может отличаться от плана.
        /// </summary>
        private void Stamp()
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (_built == null || vessel == null)
            {
                return;
            }
            var times = new List<double> { _built.First };
            if (!double.IsNaN(_built.Second))
            {
                times.Add(_built.Second);
            }
            if (_built.Chain != null)
            {
                foreach (var kick in _built.Chain.Nodes)
                {
                    times.Add(kick.Time);
                }
            }
            _built.Vessel = vessel.id;
            _built.Nodes.Clear();
            foreach (NodeStamp node in NodePlanner.Stamps(vessel))
            {
                if (times.Exists(time => Math.Abs(time - node.Time) <= 1.0))
                {
                    _built.Nodes.Add(node);
                }
            }
        }

        /// <summary>
        /// Узел дальше чем через полвитка там, где точку называет клик или сам плагин: скругление, наклонение «где дешевле»,
        /// переход на высоту (2027-01-01, просьба автора, как у новых высот). Узлы считаются так же, как по кнопке.
        /// </summary>
        private void RefreshWait(Orbit orbit, double earliest)
        {
            bool hohmann = _op == Operation.Hohmann && !_toTarget;
            bool circ = _op == Operation.Circularize && _circWhen != Moment.After;
            bool inc = _op == Operation.Inclination && _incWhere == NodeChoice.Cheapest;
            if (inc && _incToTarget)
            {
                // Над целью на поверхности момент задаёт вращение тела: ждать - часть манёвра.
                string none;
                ITargetable target = PlaneTarget(orbit, out none);
                inc = target != null && !OnSurface(target);
            }
            if (!hohmann && !circ && !inc)
            {
                return;
            }

            Vessel vessel = FlightGlobals.ActiveVessel;
            OrbitShape shape = NodePlanner.Shape(orbit, earliest);
            var plans = new List<NodePlan>();
            if (Plan(vessel, orbit, shape, earliest, double.NaN, plans, new Built()) != null || plans.Count == 0
                || !OrbitBurn.NextOrbit(shape, plans[0].Time, earliest))
            {
                return;
            }

            double now = Planetarium.GetUniversalTime();
            double cost = 0.0;
            foreach (NodePlan plan in plans)
            {
                cost += plan.DeltaV.Length;
            }
            string warning = string.Format(T("nextOrbit"), Duration(plans[0].Time - now), FineDv(cost));
            if (circ)
            {
                Vec3 r, v, dv;
                shape.StateAt(earliest, out r, out v);
                if (OrbitBurn.Circularize(r, v, shape.Mu, out dv) == PlanTrouble.None)
                {
                    warning += " " + string.Format(T("nextOrbitCirc"), FineDv(dv.Length),
                        NodePlanner.Lead.ToString("0", CultureInfo.InvariantCulture), Km(r.Length - orbit.referenceBody.Radius));
                }
            }
            else if (inc)
            {
                var nearest = new List<NodePlan>();
                _incWhere = NodeChoice.Nearest;
                string error = Plan(vessel, orbit, shape, earliest, double.NaN, nearest, new Built());
                _incWhere = NodeChoice.Cheapest;
                // Дешёвый узел и есть ближайший: раньше всё равно нечем, предупреждать не о чем.
                if (error != null || nearest.Count == 0 || plans[0].Time - nearest[0].Time < 1.0)
                {
                    return;
                }
                warning += " " + string.Format(T("nextOrbitNode"), T("nodeNearest"), Duration(nearest[0].Time - now),
                    FineDv(nearest[0].DeltaV.Length));
            }
            _warning = warning;
        }

        /// <summary>Пояснение к операции и почему узел не построить - до нажатия, по полям.</summary>
        private void RefreshOperation(Orbit orbit, double earliest)
        {
            CelestialBody body = orbit != null ? orbit.referenceBody : null;
            string error = null;
            double value;
            switch (_op)
            {
                case Operation.Hohmann:
                    if (_toTarget)
                    {
                        if (orbit != null)
                        {
                            // Цели нет или она не там - сразу в колонке параметров,
                            // а не только под курсором у бледной кнопки.
                            ITargetable target = Target(orbit, out error);
                            if (target != null)
                            {
                                _targetLine = string.Format(T("target"), TargetName(target));
                                var targetBody = target as CelestialBody;
                                _note = targetBody != null
                                    ? string.Format(T("targetBody"), Km(LowOrbitRadius(targetBody) - targetBody.Radius))
                                    : T("targetVessel");
                            }
                            else
                            {
                                _note = error;
                            }
                        }
                    }
                    else
                    {
                        _note = T("altitudeNote");
                        if (body != null)
                        {
                            error = Radius(_altitude, T("altitude"), body, out value);
                        }
                    }
                    break;
                case Operation.Circularize:
                    _note = T("circNote");
                    error = AfterError(_circWhen);
                    break;
                case Operation.Heights:
                    _note = T(_heightsWhen == Moment.After ? "heightsNoteAfter" : "heightsNote");
                    error = orbit != null ? RefreshHeights(orbit, earliest) : null;
                    error = error ?? AfterError(_heightsWhen);
                    break;
                case Operation.Inclination:
                    _note = T("incNote");
                    if (_incToTarget)
                    {
                        _note = T("incTargetNote");
                        ITargetable planeTarget = orbit != null ? PlaneTarget(orbit, out error) : null;
                        _targetInclination = "-";
                        // Чью плоскость берём - названием под переключателем (2026-12-10, просьба автора): без него
                        // видно только в самой игре, а цель могли сменить.
                        if (planeTarget != null)
                        {
                            _targetLine = string.Format(T("target"), TargetName(planeTarget));
                        }
                        if (planeTarget != null && OnSurface(planeTarget))
                        {
                            // У цели на поверхности своего наклонения нет: в поле - то, что выйдет после узла.
                            _note = T("incOverNote");
                            double now = Planetarium.GetUniversalTime();
                            OrbitShape shape = NodePlanner.Shape(orbit, now);
                            OverPoint over;
                            error = OverNode(orbit, shape, planeTarget, Math.Max(earliest, now), out over);
                            if (error == null)
                            {
                                Vec3 r, v;
                                shape.StateAt(over.Time, out r, out v);
                                _targetInclination = Number(OrbitShape.Of(r, v + over.DeltaV, shape.Mu, over.Time)
                                    .Inclination(NodePlanner.North(orbit)), "0.#");
                            }
                        }
                        else if (planeTarget != null)
                        {
                            _targetInclination = Number(planeTarget.GetOrbit().inclination, "0.#");
                        }
                        if (error != null)
                        {
                            _note = error;
                        }
                    }
                    else if (!Parse(_inclination, out value) || value < 0.0 || value > 180.0)
                    {
                        error = T("badInclination");
                    }
                    break;
                case Operation.Return:
                    _note = T("retNote");
                    error = orbit != null ? RefreshReturn(orbit) : null;
                    break;
                case Operation.Home:
                    _note = T("homeNote");
                    error = orbit != null ? RefreshHome(orbit) : null;
                    break;
            }
            if (error == null && orbit != null)
            {
                RefreshWait(orbit, earliest);
            }
            _createHint = _createHint ?? error;
        }

        /// <summary>
        /// Новые высоты: что просят поля и где встанут узлы - первый вариант «Когда» называет эту точку
        /// сам (2026-11-03). <c>null</c> - узел построить можно.
        /// </summary>
        private string RefreshHeights(Orbit orbit, double earliest)
        {
            double apoapsis, periapsis;
            string error = HeightFields(orbit.referenceBody, out apoapsis, out periapsis);
            if (error != null)
            {
                return error;
            }
            OrbitShape shape = NodePlanner.Shape(orbit, earliest);
            double radius = orbit.referenceBody.Radius;
            HeightsPlan best = OrbitBurn.Heights(shape, double.NaN, earliest, apoapsis, periapsis, AirTop(orbit.referenceBody));
            if (best.Trouble == PlanTrouble.None)
            {
                _heightsBest = T(BestKey(best.Way));
                if (best.Kept)
                {
                    // Сказать до кнопки (2026-11-04): только здесь выйдет не то, что в полях. Разница меньше
                    // десятой километра в окне не видна, и «ровно столько же» звучало бы странно.
                    bool ap = double.IsNaN(periapsis);
                    string kept = Km(best.Periapsis - radius);
                    string asked = Km((ap ? apoapsis : periapsis) - radius);
                    _note = string.Format(T(ap ? "apKept" : "peKept"), kept);
                    if (asked != kept)
                    {
                        _note += " " + string.Format(T(ap ? "apKeptExact" : "peKeptExact"), asked);
                    }
                }
                else if (best.Rounded)
                {
                    // 2026-12-22, автор: задал апоцентр ниже перицентра, а окно писало «как в полях», хотя
                    // перицентр в поле оставался прежним. Что изменится и он, было видно только после постройки.
                    _note = string.Format(T(double.IsNaN(periapsis) ? "heightsAlsoPe" : "heightsAlsoAp"),
                        Km(best.Periapsis - radius));
                }
                if (_heightsWhen == Moment.Best && best.NextOrbit)
                {
                    _warning = string.Format(T("nextOrbit"),
                        Duration(best.First.Time - Planetarium.GetUniversalTime()), FineDv(best.Cost));
                    if (!double.IsNaN(best.NowCost))
                    {
                        _warning += " " + string.Format(T("nextOrbitNow"), FineDv(best.NowCost),
                            NodePlanner.Lead.ToString("0", CultureInfo.InvariantCulture));
                    }
                }
                return null;
            }
            return _heightsWhen == Moment.Best || best.Trouble == PlanTrouble.Crossed
                ? Trouble(best.Trouble, shape, double.NaN, radius)
                : null;
        }

        /// <summary>
        /// Возврат с луны (2026-11-01): куда, перицентр по умолчанию - раз на
        /// планету, и обе цены - обычная и с наклонением 0. Считаются раз в 2
        /// секунды или при смене поля, орбиты и узлов: это десятки уточнений
        /// по коническим сечениям. <c>null</c> - узел построить можно.
        /// </summary>
        private string RefreshReturn(Orbit orbit)
        {
            CelestialBody moon = orbit.referenceBody;
            CelestialBody planet = moon != null ? moon.referenceBody : null;
            if (planet != null && planet != moon && !_typing && _returnPeFor != planet.bodyName)
            {
                _returnPeFor = planet.bodyName;
                _returnPe = Number(ReturnDefault(planet) / 1000.0, "0");
            }
            double altitude;
            if (!Parse(_returnPe, out altitude) || altitude < 0.0)
            {
                _returnPlain = null;
                _returnLevel = null;
                return string.Format(T("badNumber"), T("retPe"));
            }
            string error;
            ReturnLeg leg = ReturnLegFor(orbit, altitude * 1000.0, out error);
            if (leg == null)
            {
                _returnPlain = null;
                _returnLevel = null;
                return error;
            }
            _targetLine = Name(moon.bodyName) + " → " + Name(planet.bodyName);

            Vessel vessel = FlightGlobals.ActiveVessel;
            double earliest, last;
            int nodes;
            NodePlanner.Base(vessel, out earliest, out last, out nodes);
            string key = vessel.id + "|" + moon.bodyName + "|" + _returnPe + "|" + nodes + "|"
                         + Math.Round(orbit.semiMajorAxis) + "|" + Math.Round(orbit.inclination, 2);
            if (key != _returnKey || Time.realtimeSinceStartup - _returnAt > 2f)
            {
                // С наклонением 0 расчёт в несколько раз дольше обычного (2026-11-04), а
                // найденный вылет годен, пока не прошёл его момент: кнопка считает заново сама.
                bool level = key != _returnKey || _returnLevel == null || _returnLevel.BurnTime < earliest
                             || Time.realtimeSinceStartup - _returnLevelAt > 30f;
                _returnKey = key;
                _returnAt = Time.realtimeSinceStartup;
                _returnPlain = MoonReturn.Plan(leg, earliest, false);
                if (level)
                {
                    _returnLevelAt = Time.realtimeSinceStartup;
                    _returnLevel = MoonReturn.Plan(leg, earliest, true);
                }
            }
            return _returnFlat ? (_returnLevel == null ? T("retNoPlan") : null)
                : (_returnPlain == null ? T("retNoPlan") : null);
        }

        /// <summary>
        /// Перицентр возврата по умолчанию, м над уровнем моря: у планеты с
        /// атмосферой - половина её высоты (Кербин - 35 км: вход и посадка), без
        /// неё - низкая орбита, как у справочника.
        /// </summary>
        private double ReturnDefault(CelestialBody planet)
        {
            return planet.atmosphere && planet.atmosphereDepth > 0.0
                ? 0.5 * planet.atmosphereDepth
                : LowOrbitRadius(planet) - planet.Radius;
        }

        /// <summary>
        /// Возврат с луны для домена: орбита аппарата вокруг луны, луна вокруг
        /// планеты, ось планеты - в осях орбит игры. Не у луны или орбита не
        /// замкнута - <c>null</c> и надпись.
        /// </summary>
        private ReturnLeg ReturnLegFor(Orbit orbit, double altitude, out string error)
        {
            error = null;
            CelestialBody moon = orbit.referenceBody;
            CelestialBody planet = moon != null ? moon.referenceBody : null;
            if (moon == null || planet == null || planet == moon || moon.orbit == null
                || planet == Planetarium.fetch.Sun)
            {
                error = T("retNotMoon");
                return null;
            }
            if (orbit.eccentricity >= 1.0)
            {
                error = string.Format(T("retOpen"), Name(moon.bodyName));
                return null;
            }
            return new ReturnLeg
            {
                Parking = NodePlanner.StateOf(orbit),
                ParkingPeriod = orbit.period,
                MoonMu = moon.gravParameter,
                MoonSphere = moon.sphereOfInfluence,

                // Низкая орбита - на 10 км выше вершин или атмосферы: путь не ниже 5 км над ними.
                MoonSurface = LowOrbitRadius(moon) - 5000.0,
                Moon = NodePlanner.StateOf(moon.orbit),
                PlanetMu = planet.gravParameter,
                Axis = NodePlanner.North(moon.orbit),
                Periapsis = planet.Radius + altitude,
                Satellites = ManeuverBuilder.Satellites(planet, moon),
            };
        }

        /// <summary>Строка цены возврата: обычного или с наклонением 0; не построить - <c>null</c>.</summary>
        private string ReturnLine(ReturnPlan plan, bool flat, double now)
        {
            if (plan == null)
            {
                return null;
            }
            string degrees = Number(plan.Inclination, "0.0") + "°";
            if (!flat)
            {
                return string.Format(T("retPlain"), FineDv(plan.DeltaV.Length), Duration(plan.BurnTime - now), degrees);
            }
            return plan.Converged
                ? string.Format(T("retLevel"), FineDv(plan.DeltaV.Length), Duration(plan.BurnTime - now))
                : string.Format(T("retLevelOff"), FineDv(plan.DeltaV.Length), degrees);
        }

        /// <summary>
        /// Возврат к планете (2026-11-01): куда, перицентр по умолчанию - раз на
        /// тело, и варианты по срокам. Перебор - десятки миллисекунд, поэтому
        /// раз в 30 секунд или при смене поля, тела, орбиты и узлов.
        /// <c>null</c> - узел построить можно.
        /// </summary>
        private string RefreshHome(Orbit orbit)
        {
            CelestialBody center = orbit.referenceBody;
            bool targeted;
            CelestialBody home = HomeBody(orbit, out targeted);
            if (home == null)
            {
                _homeOptions = null;
                return string.Format(T("homeNoBody"), Name(center.bodyName));
            }
            _targetLine = string.Format(T(targeted ? "homeTarget" : "homeNearest"), Name(home.bodyName));
            if (!_typing && _homePeFor != home.bodyName)
            {
                _homePeFor = home.bodyName;
                _homePe = Number(ReturnDefault(home) / 1000.0, "0");
            }
            double altitude;
            if (!Parse(_homePe, out altitude) || altitude < 0.0)
            {
                _homeOptions = null;
                return string.Format(T("badNumber"), T("retPe"));
            }

            Vessel vessel = FlightGlobals.ActiveVessel;
            double earliest, last;
            int nodes;
            NodePlanner.Base(vessel, out earliest, out last, out nodes);
            string key = vessel.id + "|" + home.bodyName + "|" + _homePe + "|" + nodes + "|"
                         + Math.Round(orbit.semiMajorAxis) + "|" + Math.Round(orbit.eccentricity, 5) + "|"
                         + Math.Round(orbit.inclination, 3);
            if (key != _homeKey || Time.realtimeSinceStartup - _homeAt > 30f)
            {
                _homeKey = key;
                _homeAt = Time.realtimeSinceStartup;
                _homeBody = home.bodyName;
                _homeRadius = home.Radius;
                _homeOptions = PlanetReturn.Plan(HomeLegFor(orbit, home, altitude * 1000.0), earliest);
            }
            return Chosen(_homeOptions) == null ? string.Format(T("homeNoPlan"), Name(home.bodyName)) : null;
        }

        /// <summary>
        /// Куда возвращаться: цель игры, если это тело вокруг того же центра,
        /// что и аппарат, иначе - ближайшее из таких тел сейчас.
        /// </summary>
        private static CelestialBody HomeBody(Orbit orbit, out bool targeted)
        {
            targeted = false;
            CelestialBody center = orbit.referenceBody;
            if (center == null)
            {
                return null;
            }
            var target = (FlightGlobals.fetch != null ? FlightGlobals.fetch.VesselTarget : null) as CelestialBody;
            if (target != null && target != center && target.orbit != null && target.referenceBody == center)
            {
                targeted = true;
                return target;
            }

            double now = Planetarium.GetUniversalTime();
            Vector3d here = orbit.getRelativePositionAtUT(now);
            CelestialBody nearest = null;
            double closest = double.MaxValue;
            foreach (CelestialBody child in center.orbitingBodies)
            {
                if (child == null || child.orbit == null)
                {
                    continue;
                }
                double distance = (child.orbit.getRelativePositionAtUT(now) - here).magnitude;
                if (distance < closest)
                {
                    closest = distance;
                    nearest = child;
                }
            }
            return nearest;
        }

        /// <summary>Возврат к телу <paramref name="home"/> для домена: оси орбит игры, перицентр - над уровнем моря.</summary>
        private static HomeLeg HomeLegFor(Orbit orbit, CelestialBody home, double altitude)
        {
            return new HomeLeg
            {
                Vessel = NodePlanner.StateOf(orbit),
                CenterMu = orbit.referenceBody.gravParameter,
                Planet = NodePlanner.StateOf(home.orbit),
                PlanetPeriod = home.orbit.period,
                PlanetMu = home.gravParameter,
                PlanetSphere = home.sphereOfInfluence,
                Periapsis = home.Radius + altitude,
            };
        }

        /// <summary>Выбранная строка, а не выбрана или такой уже нет - предложенная; вариантов нет - <c>null</c>.</summary>
        private HomeOption Chosen(List<HomeOption> options)
        {
            if (options == null || options.Count == 0)
            {
                return null;
            }
            foreach (HomeOption option in options)
            {
                if (option.Kind == _homeKind)
                {
                    return option;
                }
            }
            return options[PlanetReturn.Default(options)];
        }

        private string AfterError(Moment moment)
        {
            double seconds;
            return moment == Moment.After && (!Parse(_after, out seconds) || seconds < 0.0) ? T("badAfter") : null;
        }

        /// <summary>Подробности перехода к планете - окно по сумме, как в форме Kerb Window Finder.</summary>
        private void RefreshTransfer(double now)
        {
            _details.Clear();
            _transferNotes.Clear();
            _transferMessage = null;

            if (_route == null)
            {
                _transferMessage = T("pickTo");
                _createHint = _transferMessage;
                return;
            }
            switch (_route.Kind)
            {
                case RouteKind.Same:
                    _transferMessage = W("same");
                    break;
                case RouteKind.Unknown:
                    _transferMessage = W("unknown");
                    break;
                case RouteKind.Nested:
                    string outer = _route.Center.Id;
                    string inner = outer == _form.Origin ? _form.Target : _form.Origin;
                    _transferMessage = string.Format(W("nested"), Name(inner), Name(outer));
                    break;
            }
            if (_transferMessage != null)
            {
                _createHint = _transferMessage;
                return;
            }

            Entry entry = WindowStore.Find(_routeKey);
            string body;
            MoonFormView moon = WatchMoon(now, out body);

            // С орбиты спутника сверху его числа - те, по которым встанет узел, - а окно планеты ниже под своей
            // подписью (2027-01-02, снимок автора: Минмус, а в таблице «Кербин → Игни» и его 3 828 м/с главными).
            // Числа - самого плана: у стоящего узла заново не считаются (2026-11-04, MoonForm).
            if (moon.Lines)
            {
                MoonDeparturePlan plan = moon.Plan;
                Add("dRoute", Name(body) + " → " + Name(_route.To.Id), false);
                if (moon.NodeIn)
                {
                    _details.Add(new Line { Label = T("dMoonIn"), Value = Duration(plan.BurnTime - now) });
                }
                Add("dEject", plan.TwoNodes
                    ? string.Format(T("moonTwo"), Dv(plan.DeltaV.Length), Dv(plan.SecondDv))
                    : string.Format(T("moonOne"), Dv(plan.DeltaV.Length)), false);
                Add("dCapture", Dv(plan.CaptureDv), false);
                Add("dTotal", Dv(plan.Total), false);
                _details.Add(new Line { Label = string.Format(T("dLowOrbit"), Name(_route.From.Id)) });
            }
            else
            {
                Add("dRoute", Name(_route.From.Id) + " → " + Name(_route.To.Id), false);
            }

            bool lit;
            Add("dIn", When(entry, now, out lit), lit);
            if (Usable(entry, now))
            {
                LaunchWindow w = entry.Window;
                Add("dEject", Dv(w.DepartureDv), false);
                Add("dCapture", Dv(w.ArrivalDv), false);
                Add("dTotal", Dv(w.Cost), false);
            }

            _createHint = moon.Blocker != null ? string.Format(T(moon.Blocker), Name(body)) : null;
            string target;
            string correct = ManeuverBuilder.CorrectBlocker(_route, out target);
            _correctHint = correct != null ? string.Format(T(correct), Name(target)) : null;

            switch (moon.Note)
            {
                case MoonForm.NoteOne:
                case MoonForm.NoteTwo:
                    _transferNotes.Add(string.Format(T(moon.Note), Name(_route.From.Id), Name(body)));
                    break;
                case MoonForm.NoteSecond:
                    // Вышел из сферы спутника с первым узлом за плечами: теперь разгон в перицентре.
                    _transferNotes.Add(string.Format(T(moon.Note), Duration(moon.Plan.SecondTime - now), Dv(moon.Plan.SecondDv)));
                    break;
                case MoonForm.NoteEject:
                    _transferNotes.Add(string.Format(W(moon.Note), Name(_route.From.Id), Name(_form.Origin)));
                    break;
            }
            if (_route.To.Id != _form.Target)
            {
                _transferNotes.Add(string.Format(W("captureNote"), Name(_route.To.Id), Name(_form.Target)));
            }
        }

        /// <summary>Орбита, на которую встанет узел: тело, апсиды, наклонение - числами игры.</summary>
        private string OrbitLine(Orbit orbit, int nodes)
        {
            string body = Name(orbit.referenceBody.bodyName);
            string inclination = orbit.inclination.ToString("0.0", Numbers) + "°";
            string line = orbit.eccentricity < 1.0
                ? string.Format(T("orbitClosed"), body, Km(orbit.ApA), Km(orbit.PeA), inclination)
                : string.Format(T("orbitOpen"), body, Km(orbit.PeA), inclination);
            return nodes > 0 ? string.Format(T("afterNodes"), nodes, line) : line;
        }

        /// <summary>Что построено: срок и импульс узлов, встреча с целью и перицентр у неё.</summary>
        private string BuiltText(double now)
        {
            Built b = _built;
            if (b.Moon != null)
            {
                return MoonText(b, now);
            }
            if (b.Plan != null)
            {
                return TransferText(b, now);
            }

            string line = double.IsNaN(b.Second)
                ? string.Format(T("builtOne"), Duration(b.First - now), FineDv(b.FirstDv))
                : string.Format(T("builtTwo"), Duration(b.First - now), FineDv(b.FirstDv),
                    Duration(b.Second - now), FineDv(b.SecondDv));
            if (b.Apsis != null)
            {
                line += " " + string.Format(T(b.Apsis), Km(b.ApsisHeight));
            }
            if (!double.IsNaN(b.Meet))
            {
                line += " " + string.Format(T("builtMeet"), Duration(b.Meet - now));
            }
            if (!double.IsNaN(b.Periapsis))
            {
                line += " " + string.Format(T("builtPe"), Km(b.Periapsis));
            }
            if (b.TurnBody != null)
            {
                line += " " + T("builtTurn");
            }
            if (!double.IsNaN(b.Lean))
            {
                line += " " + string.Format(T("builtLean"), b.Lean.ToString("0", CultureInfo.CurrentCulture));
            }
            if (b.Underway)
            {
                line += " " + T("builtUnderway");
            }
            if (b.Avoided != null)
            {
                line += " " + string.Format(T("buildMoved"), Name(b.Avoided), Duration(b.Shift));
            }
            if (b.Crossed != null)
            {
                line += " " + string.Format(T("buildCrossed"), Name(b.Crossed));
            }
            if (b.ReturnBody != null)
            {
                line += " " + string.Format(T("builtReturn"), Name(b.ReturnBody), Km(b.ReturnPeriapsis),
                    Number(b.ReturnInclination, "0.0") + "°");
            }
            if (b.HomeBody != null)
            {
                line += " " + string.Format(T("builtHome"), Name(b.HomeBody), Duration(b.HomeEntry - now),
                    Km(b.HomePeriapsis));
            }
            if (b.Rough)
            {
                line += " " + T("builtRough");
            }
            if (b.BelowSurface)
            {
                line += " " + T("belowSurface");
            }
            return line;
        }

        /// <summary>Надпись после первого узла отлёта со спутника: срок и разгон, что дальше, пометки о других спутниках.</summary>
        private string MoonText(Built b, double now)
        {
            MoonDeparturePlan plan = b.Moon;
            string line = plan.TwoNodes
                ? string.Format(T("moonBuiltTwo"), Duration(b.First - now), Dv(b.FirstDv), Name(b.MoonBody), Name(b.PlanetBody),
                    Dv(plan.SecondDv))
                : string.Format(T("moonBuiltOne"), Duration(b.First - now), Dv(b.FirstDv), Name(b.Target), Name(b.MoonBody));
            if (!plan.Aimed)
            {
                line += " " + T("builtRough");
            }
            if (plan.Avoided != null)
            {
                line += " " + string.Format(T("buildMoved"), Name(plan.Avoided), Duration(plan.Shift));
            }
            if (plan.Crossed != null)
            {
                line += " " + string.Format(T("buildCrossed"), Name(plan.Crossed));
            }
            return line;
        }

        /// <summary>
        /// Надпись после узла перехода к планете или коррекции: срок и разгон,
        /// затем - если узел перенесли из-за спутника или обойти его не вышло.
        /// </summary>
        private string TransferText(Built b, double now)
        {
            EjectionPlan plan = b.Plan;
            if (b.Correction)
            {
                return string.Format(T(plan.Aimed ? "corrDone" : "corrRough"),
                    Duration(b.First - now), FineDv(b.FirstDv), Name(b.Target), Duration(plan.Arrival - now));
            }
            string line;
            KickChain chain = b.Chain;
            if (chain != null && chain.IsChain)
            {
                // Цепочка: сколько узлов до отлёта, когда первый и отлёт, цена с
                // потерями долгого разгона - против одного долгого узла.
                line = string.Format(T("chainBuilt"), chain.Nodes.Count - 1, Duration(b.First - now),
                    Duration(chain.Departure - now), Dv(plan.DeltaV.Length),
                    Dv(double.IsNaN(chain.TotalLong) ? chain.Total : chain.TotalLong),
                    Dv(double.IsNaN(chain.SingleLong) ? chain.Single : chain.SingleLong));
                if (chain.Plane)
                {
                    line += " " + T("chainPlane");
                }
                line += " " + T("chainAll");
                if (!plan.Aimed)
                {
                    line += " " + T("builtRough");
                }
            }
            else
            {
                line = string.Format(T(plan.Aimed ? "buildDone" : "buildRough"),
                    Duration(b.First - now), Dv(b.FirstDv), Name(b.Target));
            }
            if (chain != null)
            {
                line += MissNote(chain);
            }
            if (plan.Avoided != null)
            {
                line += " " + string.Format(T("buildMoved"), Name(plan.Avoided), Duration(plan.Shift));
            }
            if (plan.Crossed != null)
            {
                line += " " + string.Format(T("buildCrossed"), Name(plan.Crossed));
            }
            return line;
        }

        /// <summary>
        /// Промах долгого разгона после отлёта (2026-12-09): без этих слов станция улетела по узлу, чей разгон увёл
        /// вылет на 28°. Второе - когда выбрана цепочка, хотя один узел по топливу дешевле: цены выше это не объясняют.
        /// </summary>
        private string MissNote(KickChain chain)
        {
            string note = string.Empty;
            if (chain.OffSpeed >= Kicks.NotableMiss)
            {
                note += " " + string.Format(T("buildMiss"), Math.Round(chain.Off), Dv(chain.OffSpeed));
            }
            if (chain.IsChain && chain.SingleOffSpeed >= Kicks.NotableMiss && chain.SingleLong < chain.TotalLong)
            {
                note += " " + string.Format(T("chainMiss"), Math.Round(chain.SingleOff), Dv(chain.SingleOffSpeed));
            }
            return note;
        }

        /// <summary>
        /// Что делает исполнитель или чем кончил; <c>null</c> - не запускали.
        /// До разгона, если двигатели не включены, - ещё и что их включит ступень.
        /// </summary>
        private string ExecStatus(double now)
        {
            string note = (_executor.Igniting ? T("execWillIgnite") : string.Empty) + LongNote()
                + (_executor.NoPower ? T("execNoPower") : string.Empty)
                // Почему время не ускоряется (2026-12-08): иначе окно молча ждало бы минутами при обычном ходе.
                + (_executor.WarpHeldBy != null && _executor.Current != ManeuverExecutor.Phase.Burn
                    ? string.Format(T("execHeld"), _executor.WarpHeldBy, _executor.WarpHeldLength) : string.Empty);
            switch (_executor.Current)
            {
                case ManeuverExecutor.Phase.Coast:
                    // До часа до манёвра (2026-11-11): разворота ещё нет - успокоение и ускорение, готовыми строками.
                    return (_executor.Calming
                        ? string.Format(T("execCalm"), _executor.Swing.ToString("0.00", Numbers))
                          + string.Format(T("execIn"), Duration(_executor.BurnStart - now))
                        : _executor.WarpHeldBy != null
                        ? string.Format(T("execWait"), Duration(_executor.BurnStart - now), Duration(_executor.Duration))
                        : string.Format(T("execWarp"), Duration(_executor.BurnStart - now))) + note;
                case ManeuverExecutor.Phase.Align:
                    // Через сколько манёвр - и здесь (2026-11-04): ускорение и ожидание это называют, а разворот нет,
                    // и в компактном окне срока больше негде было бы увидеть.
                    return (_executor.Calming
                        ? string.Format(T("execCalm"), _executor.Swing.ToString("0.00", Numbers))
                        : string.Format(T("execAlign"), _executor.Angle.ToString("0.0", Numbers)))
                        + string.Format(T("execIn"), Duration(_executor.BurnStart - now)) + note;
                case ManeuverExecutor.Phase.Warp:
                    return string.Format(T("execWarp"), Duration(_executor.BurnStart - now)) + note;
                case ManeuverExecutor.Phase.Wait:
                    return (now < _executor.BurnStart
                        ? string.Format(T("execWait"), Duration(_executor.BurnStart - now), Duration(_executor.Duration))
                        : string.Format(T("execTurn"), _executor.Angle.ToString("0.0", Numbers))) + note;
                case ManeuverExecutor.Phase.Burn:
                    // Ступень выгорела - переключаю или жду снятия блокировки.
                    // С правкой навбола остаток на нём тот же, что здесь.
                    return string.Format(T(_executor.Staging ?? (!_executor.Long ? "execBurn"
                            : NavballPatch.Active ? "execBurnLongNav" : "execBurnLong")),
                        FineDv(_executor.Remaining));
            }
            switch (_executor.Outcome)
            {
                case null:
                    return null;
                case "execDone":
                case "execStalled":
                    return string.Format(T(_executor.Outcome), FineDv(_executor.Remaining));
                case "execDoneLong":
                    return string.Format(T("execDoneLong"), Dv(_executor.Delivered), Dv(_executor.Planned));
                default:
                    return T(_executor.Outcome);
            }
        }

        /// <summary>
        /// Строка настроек компактного окна: Δv узла и сколько проработают двигатели. Над кнопками, поэтому срок до
        /// манёвра не здесь, а в ходе: она менялась бы от двух строк к одной, и «Остановить» прыгала бы под курсором.
        /// </summary>
        private string ExecSettings()
        {
            return _executor.Running
                ? string.Format(T("execCompact"), FineDv(_executor.Planned), Duration(_executor.Duration))
                : null;
        }

        /// <summary>Долгий разгон до его начала: сколько витка он займёт и сколько Δv потратит по модели.</summary>
        private string LongNote()
        {
            if (!_executor.Long)
            {
                return string.Empty;
            }
            double spend = double.IsNaN(_executor.Predicted) ? _executor.Planned : _executor.Predicted;
            return string.Format(T(NavballPatch.Active ? "execLongNav" : "execLong"), _executor.Arc.ToString("0", Numbers),
                Dv(spend));
        }

        private void Add(string key, string value, bool lit)
        {
            _details.Add(new Line { Label = W(key), Value = value, Lit = lit });
        }

        /// <summary>Окно найдено и ещё действует: закрытое или найденное «в будущем» ждёт пересчёта.</summary>
        private static bool Usable(Entry entry, double now)
        {
            return entry != null && entry.Window != null && !LaunchClock.Stale(entry.Window, now);
        }

        /// <summary>Отсчёт до лучшего момента отлёта - как в форме Kerb Window Finder.</summary>
        private string When(Entry entry, double now, out bool lit)
        {
            lit = false;
            if (entry == null || (entry.Window != null && LaunchClock.Stale(entry.Window, now)))
            {
                return W("computing");
            }
            if (entry.Window == null)
            {
                return W("noWindow");
            }

            LaunchWindow w = entry.Window;
            switch (LaunchClock.Phase(w, now))
            {
                case WindowPhase.Waiting:
                    return Countdown(w.Departure - now);
                case WindowPhase.Open:
                    lit = true;
                    return string.Format(W("rowOpen"), Countdown(w.Departure - now));
                case WindowPhase.PastBest:
                    lit = true;
                    return string.Format(W("openLeft"), Countdown(w.ClosesAt - now));
                default:
                    return W("computing");
            }
        }

        private string Countdown(double seconds)
        {
            return LaunchClock.Countdown(seconds, _calendar.Day, W("dayUnit"), W("gap"));
        }

        /// <summary>Срок по календарю игры - так же, как у Kerb Window Finder и справочника.</summary>
        private string Duration(double seconds)
        {
            return FactSheet.Duration(AtlasTab.Language, Math.Max(0.0, seconds), _calendar);
        }

        private static string Dv(double value)
        {
            return string.Format(Numbers, W("dv"), value);
        }

        /// <summary>Δv с десятыми - для небольших узлов и остатка разгона, где «0 м/с» ничего не говорит.</summary>
        private static string FineDv(double value)
        {
            return string.Format(Numbers, W("dv").Replace("{0:N0}", "{0:N1}"), value);
        }

        /// <summary>Высота в километрах с десятыми, м → «85,3 км».</summary>
        internal static string Km(double meters)
        {
            return string.Format(Numbers, W("km").Replace("{0:N0}", "{0:N1}"), meters / 1000.0);
        }

        /// <summary>Число для поля - с запятой или точкой, как в справочнике на этом языке.</summary>
        internal static string Number(double value, string format)
        {
            return value.ToString(format, Numbers);
        }

        /// <summary>
        /// Число из поля: запятая и точка - дробная часть, пробелы и разделители
        /// разрядов не в счёт. Пустое или не число - <c>false</c>.
        /// </summary>
        internal static bool Parse(string text, out double value)
        {
            value = double.NaN;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            var clean = new System.Text.StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (c == ',')
                {
                    clean.Append('.');
                }
                else if (!char.IsWhiteSpace(c) && c != ' ' && c != ' ')
                {
                    clean.Append(c);
                }
            }
            return double.TryParse(clean.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                   && !double.IsNaN(value) && !double.IsInfinity(value);
        }

        /// <summary>Разряды и запятая - как в справочнике на том же языке.</summary>
        private static NumberFormatInfo Numbers
        {
            get { return AtlasText.Numbers(AtlasTab.Language); }
        }

        private static string T(string key)
        {
            return ManeuverStrings.T(key);
        }

        /// <summary>Строки про окна - у Kerb Window Finder: это его числа.</summary>
        private static string W(string key)
        {
            return LaunchStrings.T(key);
        }

        private string Name(string bodyId)
        {
            string name;
            return bodyId != null && _names.TryGetValue(bodyId, out name) ? name : bodyId;
        }

        // -------------------------------------------------------------------
        // Отрисовка: только читает состояние
        // -------------------------------------------------------------------

        /// <summary>Метки ровера на карте и подсказка у курсора, пока выбирают точку (2026-11-06).</summary>
        public override void DrawOverlay()
        {
            if ((!RoverShown && !HeliShown && !PlaneShown && _page != Page.Landing) || _help.Open)
            {
                return;
            }
            if (_styles == null || _styles.IsStale)
            {
                _styles = new WindowStyles();
            }
            if (_page == Page.Landing)
            {
                _landingPage.DrawOverlay(_styles, 0.55f * Host.WindowWidth);
                return;
            }
            if (HeliShown)
            {
                _heliPage.DrawOverlay(_styles, 0.55f * Host.WindowWidth);
                return;
            }
            if (PlaneShown)
            {
                _planePage.DrawOverlay(_styles, 0.55f * Host.WindowWidth);
                return;
            }
            _roverPage.DrawOverlay(_styles, 0.55f * Host.WindowWidth);
        }

        public override void Draw()
        {
            if (_styles == null || _styles.IsStale)
            {
                _styles = new WindowStyles();
            }

            // Enter и Esc в поле - конец ввода: фокус снят, клавиши снова игре.
            Event e = Event.current;
            if (_typing && e.type == EventType.KeyDown
                && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Escape))
            {
                GUIUtility.keyboardControl = 0;
                e.Use();
            }

            if (_help.Open)
            {
                _help.Draw(_styles, Host);
                _typing = false;
                return;
            }

            float width = TextWidth;
            // Ярлыки - во всю ширину окна, как ярлыки вкладок над ними: место под полосу прокрутки нужно только
            // тому, что под ними, и ряд кончался заметно раньше правого края (2026-12-11, замечание автора).
            DrawPages(width + Host.ScrollbarWidth + 2f);
            GUILayout.Space(4f);

            // Закрытая наукой подвкладка открывается: кнопки и переключатели видны, но не работают,
            // прокрутка и «Закрыть» - работают (2026-11-03, по просьбе автора).
            bool was = GUI.enabled;
            // Переключатель - над прокруткой и до выключения: закрытый наукой ровер не запирает остальные виды.
            if (_page == Page.Transport)
            {
                GUILayout.Space(4f);
                _styles.DrawSeparator();
                GUILayout.Space(8f);
                DrawVehicles(width);
                GUILayout.Space(8f);
            }
            string locked = _page == Page.Transport ? Locked(_vehicle) : Locked(_page);
            _scroll = GUILayout.BeginScrollView(_scroll, false, false,
                GUIStyle.none, _styles.VerticalScrollbar, GUILayout.ExpandHeight(true));
            GUI.enabled = was && locked == null;
            if (_page == Page.Build)
            {
                DrawBuild(width);
            }
            else if (_page == Page.Ascent)
            {
                _ascentPage.Draw(width, _styles, Host);
            }
            else if (_page == Page.Landing)
            {
                _landingPage.Draw(width, _styles, Host);
            }
            else if (_page == Page.Rendezvous)
            {
                _rendezvousPage.Draw(width, _styles, Host);
            }
            else if (_page == Page.Docking)
            {
                _dockingPage.Draw(width, _styles, Host);
            }
            else if (_vehicle == Vehicle.Rover)
            {
                _roverPage.Draw(width, _styles, Host);
            }
            else if (_vehicle == Vehicle.Helicopter)
            {
                _heliPage.Draw(width, _styles, Host);
                if (DebugMode.On)
                {
                    DrawHeliProbe(width);
                }
            }
            else
            {
                _planePage.Draw(width, _styles, Host);
            }
            GUI.enabled = was;
            GUILayout.EndScrollView();
            Rect area = GUILayoutUtility.GetLastRect();
            // Кнопка поправки может быть под обрезом прокрутки, а курсор над подвалом в её координатах - на ней
            // (2026-12-24, как у строк «Окон запуска»).
            if (Event.current.type == EventType.Repaint && !area.Contains(Event.current.mousePosition))
            {
                _correctUnder = false;
            }
            GUI.enabled = was && locked == null;
            DrawFooter(width + Host.ScrollbarWidth + 2f);
            GUI.enabled = was;
            if (Event.current.type == EventType.Repaint)
            {
                _typing = GUI.GetNameOfFocusedControl().StartsWith(FieldPrefix, StringComparison.Ordinal);

                // Почему закрыто и как открыть - у курсора: над ярлыком или над самой подвкладкой.
                string tip = _tabTip;
                if (tip == null && locked != null && area.Contains(Event.current.mousePosition))
                {
                    tip = locked;
                }
                if (was && tip != null)
                {
                    HoverTip.Draw(tip, _styles, Host.WindowRect);
                }
            }
        }

        /// <summary>
        /// Компактное окно: название, настройки строкой, «Остановить» и «Развернуть», под
        /// ними - что делает автопилот. Кнопки выше хода, как и на подвкладках: ход меняет
        /// число строк, а «Остановить» не должна прыгать под курсором. Под ходом - строка
        /// своего напоминания; кнопки «Напомнить» здесь нет с 2026-12-09.
        /// </summary>
        public override void DrawCompact(float width, WindowStyles styles)
        {
            ICompactPage page = _compactPage;
            if (page == null)
            {
                return;
            }

            GUILayout.Label(page.CompactTitle, styles.SectionHeader, GUILayout.Width(width));
            if (page.CompactSettings != null)
            {
                GUILayout.Label(page.CompactSettings, styles.MutedLabel, GUILayout.Width(width));
            }
            GUILayout.Space(4f);

            GUILayout.BeginHorizontal(GUILayout.Width(width));
            // У вертолёта свои кнопки полёта, в этом же ряду (замечание автора, 2026-12-11), и «Остановить» повторяла бы
            // «Стоп».
            HeliPage heli = page as HeliPage;
            if (heli != null)
            {
                heli.DrawCompactButtons(styles);
            }
            else if (GUILayout.Button(T("stop"), styles.Button))
            {
                _pendingStop = true;
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(T("expand"), styles.Button))
            {
                _pendingExpand = true;
            }
            GUILayout.EndHorizontal();

            page.DrawCompactExtras(width, styles);
            if (page.CompactStatus != null)
            {
                GUILayout.Space(4f);
                GUILayout.Label(page.CompactStatus, styles.Paragraph, GUILayout.Width(width));
            }
            // Кнопки «Напомнить» здесь нет (2026-12-09, просьба автора: компактному окну она не нужна, напомнить можно
            // из развёрнутого), а строка своего напоминания осталась: когда оно сработает.
            if (_remind.Line != null)
            {
                GUILayout.Label(_remind.Line, styles.MutedLabel, GUILayout.Width(width));
            }
        }

        /// <summary>Почему подвкладка закрыта наукой и как открыть; <c>null</c> - открыта.</summary>
        private static string Locked(Page page)
        {
            PluginFeature? feature = PageFeatures[(int)page];
            return feature.HasValue ? ResearchGate.Hint(feature.Value) : null;
        }

        /// <summary>«Проба» под пояснением вертолёта, только при отладке (<see cref="HeliProbe"/>): намерение и применение.</summary>
        private void RunHeliProbe()
        {
            _probeBlocker = Busy(_heliProbe);
            if (!_pendingProbe)
            {
                return;
            }
            _pendingProbe = false;
            if (_heliProbe.Running)
            {
                _heliProbe.Stop("heliProbeAborted");
            }
            else if (_probeBlocker == null)
            {
                _heliProbe.Start();
            }
        }

        private void DrawHeliProbe(float width)
        {
            GUILayout.Space(8f);
            if (GUILayout.Button(T(_heliProbe.Running ? "stop" : "heliProbe"), _styles.Button, GUILayout.Width(width)))
            {
                _pendingProbe = true;
            }
            string status = _heliProbe.Running ? "heliProbeRunning" : _probeBlocker ?? _heliProbe.Outcome;
            if (status != null)
            {
                GUILayout.Label(T(status), _styles.MutedLabel, GUILayout.Width(width));
            }
        }

        /// <summary>То же для вида транспорта: наукой закрыт только ровер, у остальных закрывать нечего.</summary>
        private static string Locked(Vehicle vehicle)
        {
            return vehicle == Vehicle.Rover ? ResearchGate.Hint(PluginFeature.Rover) : null;
        }

        private bool HeliShown
        {
            get { return _page == Page.Transport && _vehicle == Vehicle.Helicopter; }
        }

        private bool PlaneShown
        {
            get { return _page == Page.Transport && _vehicle == Vehicle.Plane; }
        }

        private bool RoverShown
        {
            get { return _page == Page.Transport && _vehicle == Vehicle.Rover; }
        }

        /// <summary>
        /// Переключатель «Ровер - Вертолёт - Самолёт»: отдельное меню под чертой, три равные плашки посередине с
        /// подписями по центру. Строками списка во всю ширину, слева, они не читались как меню (2026-12-11).
        /// </summary>
        private void DrawVehicles(float width)
        {
            float each = Mathf.Min(VehicleWidth, (width - PageGap * (VehicleKeys.Length - 1)) / VehicleKeys.Length);
            GUILayout.BeginHorizontal(GUILayout.Width(width), GUILayout.Height(OperationHeight));
            GUILayout.FlexibleSpace();
            for (int i = 0; i < VehicleKeys.Length; i++)
            {
                if (i > 0)
                {
                    GUILayout.Space(PageGap);
                }
                string locked = Locked((Vehicle)i);
                Color color = GUI.contentColor;
                if (locked != null)
                {
                    GUI.contentColor = LockedTab;
                }
                if (GUILayout.Button(T(VehicleKeys[i]), (int)_vehicle == i ? _styles.TabActive : _styles.Tab,
                        GUILayout.Width(each), GUILayout.Height(OperationHeight)) && (int)_vehicle != i)
                {
                    _pendingVehicle = (Vehicle)i;
                }
                GUI.contentColor = color;
                if (locked != null && Event.current.type == EventType.Repaint
                    && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
                {
                    _tabTip = locked;
                }
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private string PageLabel(int page)
        {
            return T(page == (int)Page.Docking && _grabPage ? "pageGrab" : PageKeys[page]);
        }

        /// <summary>
        /// Подвкладки - плашками, как ярлыки окна: по ширине подписей, лишняя
        /// ширина поровну. Подписи - на языке окна, в отличие от ярлыков: это
        /// действия, а не названия вкладок. Не влезли в один ряд полным шрифтом -
        /// два ряда: раньше шрифт ужимался, и по-русски семь подписей читались
        /// заметно мельче ярлыков (2026-12-10, просьба автора).
        /// </summary>
        private void DrawPages(float width)
        {
            FitPages(width);
            string tip = null;
            for (int first = 0; first < PageKeys.Length; first += _pageRow)
            {
                if (first > 0)
                {
                    GUILayout.Space(PageGap);
                }
                GUILayout.BeginHorizontal(GUILayout.Width(width), GUILayout.Height(PageHeight));
                for (int i = first; i < Math.Min(first + _pageRow, PageKeys.Length); i++)
                {
                    if (i > first)
                    {
                        GUILayout.Space(PageGap);
                    }
                    string locked = Locked((Page)i);
                    Color color = GUI.contentColor;
                    if (locked != null)
                    {
                        GUI.contentColor = LockedTab;
                    }
                    if (GUILayout.Button(PageLabel(i), (int)_page == i ? _styles.TabActive : _styles.Tab,
                            GUILayout.Width(_pageWidths[i]), GUILayout.Height(PageHeight)) && (int)_page != i)
                    {
                        _pendingPage = (Page)i;
                    }
                    GUI.contentColor = color;
                    if (locked != null && Event.current.type == EventType.Repaint
                        && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
                    {
                        tip = locked;
                    }
                }
                GUILayout.EndHorizontal();
            }
            if (Event.current.type == EventType.Repaint)
            {
                _tabTip = tip;
            }
        }

        private void FitPages(float width)
        {
            if (_pageWidths != null && _pageStylesFor == _styles && _pageLang == ModLanguage.Current
                && Mathf.Approximately(_pageWidthsFor, width) && _pageGrab == _grabPage)
            {
                return;
            }
            _pageStylesFor = _styles;
            _pageLang = ModLanguage.Current;
            _pageWidthsFor = width;
            _pageGrab = _grabPage;
            _pageWidths = new float[PageKeys.Length];

            // Полный размер - как у мелких надписей: у самих Tab он после подгонки
            // остаётся ужатым и при смене языка назад не вырос бы.
            int size = _styles.MutedLabel.fontSize;
            _pageRow = PageKeys.Length;
            if (!FitRows(size))
            {
                // Первый ряд длиннее на одну: «Построить манёвр» и три автопилота.
                _pageRow = (PageKeys.Length + 1) / 2;
                while (!FitRows(size) && size > MinPageFont)
                {
                    size--;
                }
            }
        }

        /// <summary>Ставит шрифт и ширины рядами по <see cref="_pageRow"/>; <c>false</c> - какой-то ряд не влез.</summary>
        private bool FitRows(int size)
        {
            _styles.Tab.fontSize = size;
            _styles.TabActive.fontSize = size;
            bool fits = true;
            for (int first = 0; first < PageKeys.Length; first += _pageRow)
            {
                int end = Math.Min(first + _pageRow, PageKeys.Length);
                float available = _pageWidthsFor - PageGap * (end - first - 1);
                float needed = 0f;
                for (int i = first; i < end; i++)
                {
                    _pageWidths[i] = _styles.TabActive.CalcSize(new GUIContent(PageLabel(i))).x;
                    needed += _pageWidths[i];
                }
                fits &= needed <= available;
                float extra = Mathf.Max(0f, (available - needed) / (end - first));
                for (int i = first; i < end; i++)
                {
                    _pageWidths[i] += extra;
                }
            }
            return fits;
        }

        /// <summary>Кнопки подвкладки внизу окна, под прокруткой: <paramref name="width"/> - вся ширина, с местом полосы прокрутки.</summary>
        private void DrawFooter(float width)
        {
            switch (_page)
            {
                case Page.Build:
                    DrawButtons(width);
                    break;
                case Page.Ascent:
                    _ascentPage.DrawFooter(width, _styles, Host);
                    break;
                case Page.Landing:
                    _landingPage.DrawFooter(width, _styles, Host);
                    break;
                case Page.Rendezvous:
                    _rendezvousPage.DrawFooter(width, _styles, Host);
                    break;
                case Page.Docking:
                    _dockingPage.DrawFooter(width, _styles, Host);
                    break;
                default:
                    if (_vehicle == Vehicle.Rover)
                    {
                        _roverPage.DrawFooter(width, _styles, Host);
                    }
                    else if (_vehicle == Vehicle.Helicopter)
                    {
                        _heliPage.DrawFooter(width, _styles, Host);
                    }
                    else
                    {
                        _planePage.DrawFooter(width, _styles, Host);
                    }
                    break;
            }
        }

        private void DrawBuild(float width)
        {
            if (_orbitLine != null)
            {
                GUILayout.Label(_orbitLine, _styles.MutedLabel, GUILayout.Width(width));
                GUILayout.Space(4f);
            }

            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.BeginVertical(GUILayout.Width(ListWidth));
            for (int i = 0; i < OperationKeys.Length; i++)
            {
                if (GUILayout.Button(T(OperationKeys[i]), (int)_op == i ? _styles.BodyItemActive : _styles.BodyItem,
                        GUILayout.Width(ListWidth), GUILayout.Height(OperationHeight)) && (int)_op != i)
                {
                    _pendingOp = (Operation)i;
                }
            }
            GUILayout.EndVertical();
            GUILayout.Space(10f);
            float side = width - ListWidth - 10f;
            GUILayout.BeginVertical(GUILayout.Width(side));
            DrawParameters(side);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            _styles.DrawSeparator();
            DrawBuildNotes(width);
        }

        private void DrawParameters(float width)
        {
            switch (_op)
            {
                case Operation.Hohmann:
                    DrawOption(T("toTarget"), _toTarget, () => _pendingToTarget = true, width);
                    DrawOption(T("toAltitude"), !_toTarget, () => _pendingToTarget = false, width);
                    GUILayout.Space(6f);
                    if (_toTarget)
                    {
                        if (_targetLine != null)
                        {
                            GUILayout.Label(_targetLine, _styles.Label, GUILayout.Width(width));
                        }
                    }
                    else
                    {
                        _altitude = DrawField(_styles, "altitude", T("altitude"), _altitude, W("km").Replace("{0:N0}", "").Trim(), width);
                    }
                    break;

                case Operation.Circularize:
                    DrawMoments(_circWhen, width);
                    break;

                case Operation.Heights:
                    _apoapsis = DrawField(_styles, "apoapsis", T("heightsAp"), _apoapsis, W("km").Replace("{0:N0}", "").Trim(), width);
                    _periapsis = DrawField(_styles, "periapsis", T("heightsPe"), _periapsis, W("km").Replace("{0:N0}", "").Trim(), width);
                    GUILayout.Space(4f);
                    GUILayout.Label(T("when"), _styles.Label, GUILayout.Width(width));
                    DrawOption(_heightsBest ?? T("atBest"), _heightsWhen == Moment.Best, () => _pendingWhen = Moment.Best, width);
                    DrawAfter(_heightsWhen, width);
                    break;

                case Operation.Inclination:
                    // С "Взять по цели" поле бледное и показывает наклонение цели; набранное число ждёт.
                    bool enabled = GUI.enabled;
                    GUI.enabled = enabled && !_incToTarget;
                    if (_incToTarget)
                    {
                        DrawField(_styles, "inclination", T("newInc"), _targetInclination, "°", width);
                    }
                    else
                    {
                        _inclination = DrawField(_styles, "inclination", T("newInc"), _inclination, "°", width);
                    }
                    GUI.enabled = enabled;
                    bool toTarget = _styles.Check(_incToTarget, T("incToTarget"), width);
                    if (toTarget != _incToTarget)
                    {
                        _pendingIncToTarget = toTarget;
                    }
                    if (_incToTarget && _targetLine != null)
                    {
                        GUILayout.Label(_targetLine, _styles.Label, GUILayout.Width(width));
                    }
                    GUILayout.Space(4f);
                    GUILayout.Label(T("where"), _styles.Label, GUILayout.Width(width));
                    DrawOption(T("nodeNearest"), _incWhere == NodeChoice.Nearest,
                        () => _pendingWhere = NodeChoice.Nearest, width);
                    DrawOption(T("nodeCheapest"), _incWhere == NodeChoice.Cheapest,
                        () => _pendingWhere = NodeChoice.Cheapest, width);
                    break;

                case Operation.Transfer:
                    DrawTransfer(width);
                    return;

                case Operation.Return:
                {
                    if (_targetLine != null)
                    {
                        GUILayout.Label(_targetLine, _styles.Label, GUILayout.Width(width));
                    }
                    _returnPe = DrawField(_styles, "returnPe", T("retPe"), _returnPe,
                        W("km").Replace("{0:N0}", "").Trim(), width);
                    bool flat = _styles.Check(_returnFlat, T("retFlat"), width);
                    if (flat != _returnFlat)
                    {
                        _pendingReturnFlat = flat;
                    }
                    // Обе цены - чтобы было видно, во что обходится наклонение 0.
                    double now = Planetarium.GetUniversalTime();
                    string plain = ReturnLine(_returnPlain, false, now);
                    string level = ReturnLine(_returnLevel, true, now);
                    if (plain != null)
                    {
                        GUILayout.Label(plain, _returnFlat ? _styles.MutedLabel : _styles.Label, GUILayout.Width(width));
                    }
                    if (level != null)
                    {
                        GUILayout.Label(level, _returnFlat ? _styles.Label : _styles.MutedLabel, GUILayout.Width(width));
                    }
                    break;
                }

                case Operation.Home:
                {
                    if (_targetLine != null)
                    {
                        GUILayout.Label(_targetLine, _styles.MutedLabel, GUILayout.Width(width));
                    }
                    _homePe = DrawField(_styles, "homePe", T("retPe"), _homePe,
                        W("km").Replace("{0:N0}", "").Trim(), width);
                    HomeOption chosen = Chosen(_homeOptions);
                    if (chosen != null)
                    {
                        // Таблица: до 2026-12-22 строками были сроки «53 д», и
                        // их читали как время возврата.
                        GUILayout.Label(T("homeWhen"), _styles.Label, GUILayout.Width(width));
                        DrawHomeRow(null, false, width, T("homeColKind"), T("homeColEntry"), T("homeColDv"),
                            T("homeColExtra"));
                        foreach (HomeOption option in _homeOptions)
                        {
                            HomeKind kind = option.Kind;
                            DrawHomeRow(() => _pendingHomeKind = kind, option == chosen, width,
                                T("home" + kind), Duration(option.Entry - Planetarium.GetUniversalTime()),
                                Dv(option.DeltaV.Length),
                                kind == HomeKind.Cheapest ? "-" : "+" + Dv(option.Extra));
                        }
                        double now = Planetarium.GetUniversalTime();
                        GUILayout.Label(string.Format(T("homeChosen"), Duration(chosen.BurnTime - now),
                                Name(_homeBody), Duration(chosen.Entry - now), Km(chosen.Periapsis - _homeRadius),
                                Number(chosen.Speed, "0")),
                            _styles.MutedLabel, GUILayout.Width(width));
                    }
                    break;
                }
            }

            if (_note != null)
            {
                GUILayout.Space(4f);
                GUILayout.Label(_note, _styles.MutedLabel, GUILayout.Width(width));
            }
            if (_warning != null)
            {
                GUILayout.Space(4f);
                GUILayout.Label(_warning, _styles.WarningNote, GUILayout.Width(width));
            }
        }

        /// <summary>Доли ширины колонок таблицы возврата: вариант, вход, Δv, переплата.</summary>
        private static readonly float[] HomeColumns = { 0.31f, 0.33f, 0.18f, 0.18f };

        /// <summary>Строка таблицы возврата; без <paramref name="pick"/> - шапка.</summary>
        private void DrawHomeRow(Action pick, bool active, float width, params string[] cells)
        {
            Rect row = GUILayoutUtility.GetRect(width, OptionHeight, GUILayout.Width(width));
            if (pick != null && GUI.Button(row, GUIContent.none, active ? _styles.BodyItemActive : _styles.BodyItem)
                && !active)
            {
                pick();
            }
            float x = row.x + 4f;
            for (int i = 0; i < cells.Length; i++)
            {
                float cell = (row.width - 4f) * HomeColumns[i];
                GUI.Label(new Rect(x, row.y + 3f, cell, row.height - 3f), cells[i],
                    pick != null ? _styles.Label : _styles.MutedLabel);
                x += cell;
            }
        }

        /// <summary>«Когда»: апоцентр, перицентр или через сколько секунд - строками, как выбор тела.</summary>
        private void DrawMoments(Moment current, float width)
        {
            GUILayout.Label(T("when"), _styles.Label, GUILayout.Width(width));
            DrawOption(T("atAp"), current == Moment.Apoapsis, () => _pendingWhen = Moment.Apoapsis, width);
            DrawOption(T("atPe"), current == Moment.Periapsis, () => _pendingWhen = Moment.Periapsis, width);
            DrawAfter(current, width);
        }

        /// <summary>Вариант «Когда»: через сколько секунд.</summary>
        private void DrawAfter(Moment current, float width)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(width), GUILayout.Height(OptionHeight + 4f));
            if (GUILayout.Button(T("after"), current == Moment.After ? _styles.BodyItemActive : _styles.BodyItem,
                    GUILayout.ExpandWidth(false), GUILayout.Height(OptionHeight)))
            {
                _pendingWhen = Moment.After;
            }
            GUI.SetNextControlName(FieldPrefix + "after");
            _after = GUILayout.TextField(_after, 8, _styles.TextField, GUILayout.Width(AfterWidth),
                GUILayout.Height(OptionHeight));
            MarkFocus(_styles, "after");
            GUILayout.Label(T("sec"), _styles.Label, GUILayout.ExpandWidth(false), GUILayout.Height(OptionHeight));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Набирают секунды - значит, их и выбрали.
            if (Event.current.type == EventType.Repaint && current != Moment.After
                && GUI.GetNameOfFocusedControl() == FieldPrefix + "after")
            {
                _pendingWhen = Moment.After;
            }
        }

        /// <summary>Вариант выбора - строкой, выбранный с подложкой, как тело в выборе «откуда - куда».</summary>
        private void DrawOption(string label, bool active, Action pick, float width)
        {
            if (GUILayout.Button(label, active ? _styles.BodyItemActive : _styles.BodyItem,
                    GUILayout.Width(width), GUILayout.Height(OptionHeight)) && !active)
            {
                pick();
            }
        }

        /// <summary>«Закрыть» подвкладки: работает и на закрытой наукой - окно должно закрываться всегда.</summary>
        /// <summary>«Закрыть»: закрывает окно. <c>true</c> - нажата (2026-12-09: взлёт по ней сбрасывает поля).</summary>
        internal static bool DrawClose(WindowStyles styles, KerbNavigatorLauncher host)
        {
            bool was = GUI.enabled;
            GUI.enabled = !host.MenuOpen;
            bool pressed = GUILayout.Button(T("close"), styles.FooterButton, GUILayout.MinWidth(WindowStyles.CloseWidth));
            if (pressed)
            {
                host.Close();
            }
            GUI.enabled = was;
            return pressed;
        }

        /// <summary>
        /// «Остановить» подвкладки: видна, пока идёт её манёвр, и работает, как «Закрыть», и на закрытой наукой:
        /// остановить начатое должно быть можно всегда. <c>true</c> - нажата.
        /// </summary>
        internal static bool DrawStop(WindowStyles styles, KerbNavigatorLauncher host)
        {
            bool was = GUI.enabled;
            GUI.enabled = !host.MenuOpen;
            bool pressed = GUILayout.Button(T("stop"), styles.FooterButton);
            GUI.enabled = was;
            return pressed;
        }

        /// <summary>
        /// «Остановить» при ускорении времени - снова ×1 (2026-11-10, просьба автора), у всех: подвкладки автопилотов,
        /// компактное окно, «Выполнить манёвр». Зовут только нажатия, через <c>StopUnderway</c> и <see cref="ToggleExecute"/>.
        /// Прежде ускорение снимал только <c>CancelAutoWarp</c> - исполнитель в фазе ускорения, взлёт в ожидании плоскости,
        /// посадка своё, - а он по коду игры действует, лишь пока идёт <c>WarpTo</c> (<c>autoWarpEngaged</c>, IL). Ускорение,
        /// включённое игроком или оставшееся после <c>WarpTo</c>, шло дальше уже без автопилота. <c>CancelAutoWarp</c> -
        /// первым: он снимает и блокировку управления <c>WarpTo</c>; остальное - <c>SetRate(0)</c>, не мгновенно,
        /// как и внутри него.
        /// </summary>
        /// <param name="who">Что остановили - для журнала.</param>
        internal static void StopWarp(string who)
        {
            if (TimeWarp.fetch == null)
            {
                return;
            }
            int index = TimeWarp.CurrentRateIndex;
            float rate = TimeWarp.CurrentRate;
            TimeWarp.fetch.CancelAutoWarp(0, false);
            if (TimeWarp.CurrentRateIndex > 0)
            {
                TimeWarp.SetRate(0, false, true);
            }
            if (index > 0)
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "{0} «Остановить», {1}: ускорение времени снято, было {2:0.##}x, ступень {3}", Tag, who, rate, index));
            }
        }

        /// <summary>Как <see cref="DrawField"/>, с "?" после подписи; <paramref name="info"/> - нажата.</summary>
        internal static string DrawInfoField(WindowStyles styles, string name, string label, string value, string unit,
            float width, out bool info)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(label, styles.Label, GUILayout.ExpandWidth(false), GUILayout.Height(OptionHeight));
            GUILayout.Space(6f);
            // Пояснение открывается и тогда, когда поле заперто: на ходу или наукой.
            bool was = GUI.enabled;
            GUI.enabled = true;
            info = GUILayout.Button("?", styles.Button, GUILayout.Width(26f), GUILayout.Height(OptionHeight));
            GUI.enabled = was;
            GUILayout.FlexibleSpace();
            GUI.SetNextControlName(FieldPrefix + name);
            string result = GUILayout.TextField(value, 12, styles.TextField, GUILayout.Width(FieldWidth),
                GUILayout.Height(OptionHeight));
            MarkFocus(styles, name);
            GUILayout.Label(unit, styles.Label, GUILayout.Width(28f), GUILayout.Height(OptionHeight));
            GUILayout.EndHorizontal();
            return result;
        }

        /// <summary>Подпись, поле числа и единица - одной строкой.</summary>
        internal static string DrawField(WindowStyles styles, string name, string label, string value, string unit,
            float width)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(label, styles.Label, GUILayout.ExpandWidth(false), GUILayout.Height(OptionHeight));
            GUILayout.FlexibleSpace();
            GUI.SetNextControlName(FieldPrefix + name);
            string result = GUILayout.TextField(value, 12, styles.TextField, GUILayout.Width(FieldWidth),
                GUILayout.Height(OptionHeight));
            MarkFocus(styles, name);
            GUILayout.Label(unit, styles.Label, GUILayout.Width(28f), GUILayout.Height(OptionHeight));
            GUILayout.EndHorizontal();
            return result;
        }

        /// <summary>
        /// Подпись и два поля с единицами и словом между ними - одной строкой:
        /// второе поле там же, где единственное в других строках (2026-11-02).
        /// </summary>
        internal static void DrawFieldPair(WindowStyles styles, string label, string firstName, ref string first,
            string between, string secondName, ref string second, string unit, float width)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(label, styles.Label, GUILayout.ExpandWidth(false), GUILayout.Height(OptionHeight));
            GUILayout.FlexibleSpace();
            GUI.SetNextControlName(FieldPrefix + firstName);
            first = GUILayout.TextField(first, 12, styles.TextField, GUILayout.Width(FieldWidth),
                GUILayout.Height(OptionHeight));
            MarkFocus(styles, firstName);
            GUILayout.Label(between, styles.Label, GUILayout.ExpandWidth(false), GUILayout.Height(OptionHeight));
            GUI.SetNextControlName(FieldPrefix + secondName);
            second = GUILayout.TextField(second, 12, styles.TextField, GUILayout.Width(FieldWidth),
                GUILayout.Height(OptionHeight));
            MarkFocus(styles, secondName);
            GUILayout.Label(unit, styles.Label, GUILayout.Width(28f), GUILayout.Height(OptionHeight));
            GUILayout.EndHorizontal();
        }

        /// <summary>
        /// Подпись, переключатель, поле и единица - одной строкой (2026-12-09): «Наклонение», поле у правого края, а
        /// «В плоскость цели» перед ним, ближе к полю. Поле рисуется с текущим <c>GUI.enabled</c>, переключатель - с
        /// <paramref name="toggleEnabled"/>. Возвращает состояние переключателя.
        /// </summary>
        internal static bool DrawFieldToggle(WindowStyles styles, string name, string label, ref string value, string unit,
            string toggleLabel, bool on, float width, bool toggleEnabled)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(label, styles.Label, GUILayout.ExpandWidth(false), GUILayout.Height(OptionHeight));
            GUILayout.FlexibleSpace();
            bool was = GUI.enabled;
            GUI.enabled = toggleEnabled;
            // Кружок и подпись раздельно (2026-12-09): IMGUI отводил переключателю с текстом ширину в одно слово
            // (ни ExpandWidth, ни расчёт по тексту, ни отмена переноса не помогли - автор видел то же в игре), и подпись
            // ложилась на поле. Подпись - обычная надпись, её ширина считается верно; щелчок по ней тоже переключает.
            bool result = GUILayout.Toggle(on, GUIContent.none, styles.Toggle, GUILayout.Width(26f),
                GUILayout.Height(OptionHeight));
            GUILayout.Label(toggleLabel, styles.Label, GUILayout.ExpandWidth(false), GUILayout.Height(OptionHeight));
            Event click = Event.current;
            if (toggleEnabled && click.type == EventType.MouseDown && click.button == 0
                && GUILayoutUtility.GetLastRect().Contains(click.mousePosition))
            {
                result = !on;
                click.Use();
            }
            GUI.enabled = was;
            GUILayout.Space(6f);
            GUI.SetNextControlName(FieldPrefix + name);
            value = GUILayout.TextField(value, 12, styles.TextField, GUILayout.Width(FieldWidth),
                GUILayout.Height(OptionHeight));
            MarkFocus(styles, name);
            GUILayout.Label(unit, styles.Label, GUILayout.Width(UnitWidth), GUILayout.Height(OptionHeight));
            GUILayout.EndHorizontal();
            return result;
        }

        /// <summary>
        /// Строка «Доп. параметры» (2026-12-09): подпись и «?» слева, справа Ω и ω; поле ω - у правого края, как у
        /// остальных строк. Возвращает, нажата ли «?».
        /// </summary>
        internal static bool DrawExtraRow(WindowStyles styles, string label, ref string lan, bool lanEnabled,
            ref string argument, bool argumentEnabled, float width)
        {
            bool was = GUI.enabled;
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(label, styles.Label, GUILayout.ExpandWidth(false), GUILayout.Height(OptionHeight));
            GUILayout.Space(6f);
            bool info = GUILayout.Button("?", styles.Button, GUILayout.Width(26f), GUILayout.Height(OptionHeight));
            GUILayout.FlexibleSpace();
            GUI.enabled = lanEnabled;
            GUILayout.Label("Ω", styles.Label, GUILayout.ExpandWidth(false), GUILayout.Height(OptionHeight));
            GUI.SetNextControlName(FieldPrefix + "ascLan");
            lan = GUILayout.TextField(lan, 12, styles.TextField, GUILayout.Width(FieldWidth),
                GUILayout.Height(OptionHeight));
            MarkFocus(styles, "ascLan");
            GUILayout.Label("°", styles.Label, GUILayout.Width(14f), GUILayout.Height(OptionHeight));
            GUI.enabled = argumentEnabled;
            GUILayout.Label("ω", styles.Label, GUILayout.ExpandWidth(false), GUILayout.Height(OptionHeight));
            GUI.SetNextControlName(FieldPrefix + "ascArgument");
            argument = GUILayout.TextField(argument, 12, styles.TextField, GUILayout.Width(FieldWidth),
                GUILayout.Height(OptionHeight));
            MarkFocus(styles, "ascArgument");
            GUILayout.Label("°", styles.Label, GUILayout.Width(UnitWidth), GUILayout.Height(OptionHeight));
            GUI.enabled = was;
            GUILayout.EndHorizontal();
            return info;
        }

        /// <summary>
        /// «Высота орбиты» (2026-12-09): подпись и два поля, перицентр и апоцентр, одной строкой; поле апоцентра - у
        /// правого края, единица за ним.
        /// </summary>
        internal static void DrawOrbitRow(WindowStyles styles, string label, string labelA, ref string a, string labelB,
            ref string b, string unit, float width)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(label, styles.Label, GUILayout.ExpandWidth(false), GUILayout.Height(OptionHeight));
            GUILayout.FlexibleSpace();
            GUILayout.Label(labelA, styles.Label, GUILayout.ExpandWidth(false), GUILayout.Height(OptionHeight));
            GUI.SetNextControlName(FieldPrefix + "ascPeriapsis");
            a = GUILayout.TextField(a, 12, styles.TextField, GUILayout.Width(FieldWidth), GUILayout.Height(OptionHeight));
            MarkFocus(styles, "ascPeriapsis");
            GUILayout.Space(6f);
            GUILayout.Label(labelB, styles.Label, GUILayout.ExpandWidth(false), GUILayout.Height(OptionHeight));
            GUI.SetNextControlName(FieldPrefix + "ascApoapsis");
            b = GUILayout.TextField(b, 12, styles.TextField, GUILayout.Width(FieldWidth), GUILayout.Height(OptionHeight));
            MarkFocus(styles, "ascApoapsis");
            GUILayout.Label(unit, styles.Label, GUILayout.Width(UnitWidth), GUILayout.Height(OptionHeight));
            GUILayout.EndHorizontal();
        }

        /// <summary>
        /// Рамка вокруг только что нарисованного поля, если фокус у него (<see cref="WindowStyles.FieldFocus"/>).
        /// Только при отрисовке и без своего номера элемента: разметка в обоих проходах IMGUI та же.
        /// </summary>
        private static void MarkFocus(WindowStyles styles, string name)
        {
            if (Event.current.type == EventType.Repaint && GUI.GetNameOfFocusedControl() == FieldPrefix + name)
            {
                styles.FieldFocus.Draw(GUILayoutUtility.GetLastRect(), false, false, false, false);
            }
        }

        /// <summary>
        /// Переход к планете: «Откуда» и «Куда» - строками, выбор тела под ними,
        /// подробности окна и «Исправить траекторию».
        /// </summary>
        private void DrawTransfer(float width)
        {
            DrawFormRow(W("from"), BodyPicker.Field.From, _form.Origin, width);
            DrawFormRow(W("to"), BodyPicker.Field.To, _form.Target, width);
            _form.DrawPanel(width, _styles, Name);
            GUILayout.Space(4f);

            if (_transferMessage != null)
            {
                GUILayout.Label(_transferMessage, _styles.MutedLabel, GUILayout.Width(width));
                return;
            }

            float valueWidth = width - LabelWidth - _styles.Panel.padding.left - _styles.Panel.padding.right - 6f;
            GUILayout.BeginVertical(_styles.Panel, GUILayout.Width(width));
            foreach (Line line in _details)
            {
                // Подзаголовок без значения - во всю ширину: в колонке названий он переносился бы.
                if (line.Value == null)
                {
                    GUILayout.Space(6f);
                    GUILayout.Label(line.Label, _styles.MutedLabel, GUILayout.Width(width - _styles.Panel.padding.horizontal));
                    continue;
                }
                GUILayout.BeginHorizontal();
                GUILayout.Label(line.Label, _styles.FactLabel, GUILayout.Width(LabelWidth));
                GUILayout.Label(line.Value, line.Lit ? _styles.FactValueLit : _styles.FactValue,
                    GUILayout.Width(valueWidth));
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();

            GUILayout.Space(4f);
            bool was = GUI.enabled;
            GUI.enabled = was && _correctHint == null;
            if (GUILayout.Button(T("correct"), _styles.Button))
            {
                _pendingCorrect = true;
            }
            GUI.enabled = was;
            if (_choices != null)
            {
                for (int i = 0; i < _choiceTexts.Count; i++)
                {
                    if (GUILayout.Button(_choiceTexts[i], _styles.Button, GUILayout.Width(width)))
                    {
                        _pendingChoice = i;
                    }
                }
            }
            // Почему бледна - в строке итогов под кнопками, как у остальных.
            if (Event.current.type == EventType.Repaint)
            {
                _correctUnder = GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition);
            }
            foreach (string note in _transferNotes)
            {
                GUILayout.Label(note, _styles.MutedLabel, GUILayout.Width(width));
            }
        }

        private void DrawFormRow(string label, BodyPicker.Field field, string body, float width)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(label, _styles.Label, GUILayout.Width(FormLabelWidth));
            if (GUILayout.Button(body != null ? Name(body) : "-", _styles.Button, GUILayout.Width(FormButtonWidth)))
            {
                _form.Request(field);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        /// <summary>
        /// Кнопки в два ряда внизу окна: «Построить узел» и «Выполнить манёвр», под ними
        /// «Удалить узлы» и «Напомнить» (2026-11-01; с 2026-11-10 - у любого узла
        /// дальше двух минут, без «Выполнять все узлы подряд»); столбцы - по самой
        /// длинной подписи в них, не влезли - столбиком. «Закрыть» - справа в нижнем
        /// ряду и по своей подписи, как на остальных страницах вкладки (2026-11-01,
        /// по просьбе автора: была шириной с «Выполнить манёвр» и стояла вторым
        /// столбцом). Над ними, под прокруткой, - «Выполнять все узлы подряд» и строка итогов: ход
        /// исполнения, почему бледна кнопка под курсором, что вышло после нажатия;
        /// если и этого нет и бледны обе кнопки первого ряда - почему не построить
        /// узел. Под ней - строка своего напоминания. На ходу под «Выполнить манёвр» -
        /// «Свернуть» (2026-11-04), а «Напомнить» - рядом с ней в том же ряду.
        /// </summary>
        private void DrawButtons(float width)
        {
            _styles.DrawSeparator();
            GUILayout.Space(4f);
            string execute = _executor.Running ? T("stop") : T("execute");
            var labels = new[] { T("createNode"), execute, T("removeNodes"), T("close"), T("remind"), T("collapse") };
            string[] hints = Hints();

            // Что под «Выполнить манёвр»; -1 - ничего. На ходу там «Свернуть», а «Напомнить» - за ней (next).
            int under = _executor.Running ? 5 : _remind.Visible ? 4 : -1;
            int next = _executor.Running && _remind.Visible ? 4 : -1;

            GUIStyle style = _styles.Button;
            float left = Mathf.Max(ButtonWidth(T("createNode")), ButtonWidth(T("removeNodes")));
            float right = Mathf.Max(Mathf.Max(ButtonWidth(T("execute")), ButtonWidth(T("stop"))),
                under >= 0 ? ButtonWidth(labels[under]) : 0f);
            float extra = next >= 0 ? ButtonWidth(labels[next]) + style.margin.horizontal : 0f;
            float close = Mathf.Max(ButtonWidth(T("close")), WindowStyles.CloseWidth);
            bool grid = left + Mathf.Max(right, close) + 2f * style.margin.horizontal <= width
                && left + right + extra + 2f * style.margin.horizontal <= width;
            float column = Mathf.Max(left, right);

            // «Напомнить» или «Свернуть» - под «Выполнить манёвр», во втором столбце; не
            // влезает с ними в ряд «Закрыть» - та ниже, тоже справа.
            bool closeInRow = grid && (under < 0 || left + right + extra + close + 3f * style.margin.horizontal <= width);

            int hovered = -1;
            if (grid)
            {
                GUILayout.BeginHorizontal(GUILayout.Width(width));
                DrawButton(0, labels, hints, left, ref hovered);
                DrawButton(1, labels, hints, right, ref hovered);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal(GUILayout.Width(width));
                DrawButton(2, labels, hints, left, ref hovered);
                if (under >= 0)
                {
                    DrawButton(under, labels, hints, right, ref hovered);
                }
                if (next >= 0)
                {
                    DrawButton(next, labels, hints, 0f, ref hovered);
                }
                GUILayout.FlexibleSpace();
                if (closeInRow)
                {
                    DrawButton(3, labels, hints, 0f, ref hovered);
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                DrawButton(0, labels, hints, column, ref hovered);
                DrawButton(1, labels, hints, column, ref hovered);
                DrawButton(2, labels, hints, column, ref hovered);
                if (under >= 0)
                {
                    DrawButton(under, labels, hints, column, ref hovered);
                }
                if (next >= 0)
                {
                    DrawButton(next, labels, hints, column, ref hovered);
                }
            }

            if (!closeInRow)
            {
                GUILayout.BeginHorizontal(GUILayout.Width(width));
                GUILayout.FlexibleSpace();
                DrawButton(3, labels, hints, 0f, ref hovered);
                GUILayout.EndHorizontal();
            }

            if (Event.current.type == EventType.Repaint)
            {
                _hovered = hovered;
            }
        }

        /// <summary>Что под параметрами «Построить манёвр»: переключатели, строка итогов и напоминания. Кнопки - внизу окна (<see cref="DrawButtons"/>).</summary>
        private void DrawBuildNotes(float width)
        {
            string[] hints = Hints();
            DrawExecAll(_styles, width);
            DrawSafeTurn(_styles, width);

            // Подсказка - по кнопке под курсором в прошлом кадре: в разметке и в
            // отрисовке одного кадра текст тот же. Ходу исполнения она уступает,
            // итогу нажатия - нет: иначе после «Узел построен» не узнать, почему
            // бледна «Выполнить манёвр».
            string line = _executor.Running ? _execStatus : null;
            if (line == null && _hovered >= 0 && _hovered < hints.Length)
            {
                line = hints[_hovered];
            }
            if (line == null && _correctHovered && _op == Operation.Transfer)
            {
                line = _correctHint;
            }
            line = line ?? _execStatus ?? _statusText;
            if (line == null && hints[0] != null && hints[1] != null)
            {
                line = hints[0];
            }
            if (line != null)
            {
                GUILayout.Label(line, _styles.MutedLabel, GUILayout.Width(width));
            }
            // Своё напоминание - отдельной строкой, пока не сработало (2026-11-10): итог нажатий её не сменяет.
            if (_remind.Line != null && _remind.Line != line)
            {
                GUILayout.Label(_remind.Line, _styles.MutedLabel, GUILayout.Width(width));
            }

            if (Event.current.type == EventType.Repaint)
            {
                _correctHovered = _correctUnder;
                _correctUnder = false;
            }
        }

        /// <summary>Почему бледны кнопки «Построить манёвр», по номерам <see cref="DrawButton"/>.</summary>
        private string[] Hints()
        {
            return new[] { _createHint, _executor.Running ? null : _executeHint, _removeHint, null, _remind.Hint, null };
        }

        /// <summary>«Выполнять все узлы подряд»: исполнитель читает её в конце каждого узла, поэтому менять можно и на ходу.</summary>
        private void DrawExecAll(WindowStyles styles, float width)
        {
            if (_execNote != null)
            {
                GUILayout.Label(_execNote, styles.Paragraph, GUILayout.Width(width));
            }

            bool all = styles.Check(_all, T("execAll"), width);
            if (all != _all)
            {
                _pendingAll = all;
            }
        }

        /// <summary>
        /// «Безопасный поворот» (<see cref="SafeTurnChoice"/>, 2026-12-08, просьба автора): у станции 67,8 м разворот
        /// к узлу на 92° по 0,4°/с шёл около 4 минут игрового времени, автор хочет решать сам. В подписи - длина
        /// аппарата, от неё зависит, включён ли он сам; у короткого его нет вовсе (<see cref="SafeTurnChoice.Shown"/>).
        /// Пояснение открывается кнопкой «?» за подписью (2026-12-10, просьба автора; прежде висело под переключателем
        /// всегда, а в компактном окне его не было). Исполнитель читает переключатель каждый кадр.
        /// </summary>
        private void DrawSafeTurn(WindowStyles styles, float width)
        {
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (vessel == null || !SafeTurnChoice.Shown(vessel))
            {
                return;
            }
            bool on = SafeTurnChoice.On(vessel);
            string label = string.Format(T("safeTurn"), SafeTurnChoice.Length(vessel));
            // Строка одним прямоугольником (2026-12-10, снимок автора): в раскладке "?" отставала от подписи
            // на отступы переключателя и стояла ниже её середины. Теперь кнопка - сразу за текстом, а середины
            // переключателя и кнопки - на одной высоте.
            Rect row = GUILayoutUtility.GetRect(width, OptionHeight, GUILayout.Width(width));
            var content = new GUIContent(label);
            float textStart = styles.Toggle.padding.left + styles.Toggle.contentOffset.x;
            float textWidth = styles.Label.CalcSize(content).x - styles.Label.padding.horizontal;
            float checkWidth = Mathf.Min(Mathf.Ceil(textStart + textWidth + styles.Toggle.padding.right), width - 32f);
            float checkHeight = styles.Toggle.CalcHeight(content, checkWidth);
            bool want = GUI.Toggle(new Rect(row.x, row.y + (row.height - checkHeight) * 0.5f, checkWidth, checkHeight),
                on, content, styles.Toggle);
            if (GUI.Button(new Rect(row.x + checkWidth + 2f, row.y + 2f, 22f, row.height - 4f), "?", styles.InfoButton))
            {
                _pendingSafeTurnHelp = true;
            }
            if (_safeTurnHelp)
            {
                GUILayout.Label(T("safeTurnNote"), styles.MutedLabel, GUILayout.Width(width));
            }
            if (want != on)
            {
                _pendingSafeTurn = want;
            }
        }

        private float ButtonWidth(string label)
        {
            return _styles.Button.CalcSize(new GUIContent(label)).x;
        }

        /// <summary>
        /// Кнопка рядов: бледна, если есть почему; курсор над ней - в
        /// <paramref name="hovered"/>. Ширина 0 - по подписи.
        /// </summary>
        private void DrawButton(int i, string[] labels, string[] hints, float buttonWidth, ref int hovered)
        {
            bool was = GUI.enabled;

            // «Закрыть» работает и на закрытой наукой подвкладке: окно должно закрываться всегда.
            GUI.enabled = i == 3 ? !Host.MenuOpen : was && hints[i] == null;
            bool pressed = i == 3
                ? GUILayout.Button(labels[i], _styles.FooterButton, GUILayout.MinWidth(WindowStyles.CloseWidth))
                : buttonWidth > 0f
                ? GUILayout.Button(labels[i], _styles.FooterButton, GUILayout.Width(buttonWidth))
                : GUILayout.Button(labels[i], _styles.FooterButton);
            if (pressed)
            {
                Press(i);
            }
            GUI.enabled = was;
            if (Event.current.type == EventType.Repaint
                && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
            {
                hovered = i;
            }
        }

        /// <summary>Нажатие - флагом: дело делает Update. «Закрыть» хозяин и так закрывает отложенно.</summary>
        private void Press(int button)
        {
            switch (button)
            {
                case 0:
                    _pendingCreate = true;
                    _createPair = null;
                    break;
                case 1:
                    _pendingExecute = true;
                    break;
                case 2:
                    _pendingRemove = true;
                    break;
                case 4:
                    _remind.Press();
                    break;
                case 5:
                    RequestCollapse();
                    break;
                default:
                    Host.Close();
                    break;
            }
        }
    }
}
