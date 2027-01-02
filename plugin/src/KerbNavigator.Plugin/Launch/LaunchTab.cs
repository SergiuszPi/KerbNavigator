using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Atlas;
using KerbNavigator.ContractList;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Domain.ContractList;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Domain.PathFinder;
using KerbNavigator.Domain.Spacecrafts;
using KerbNavigator.Maneuvers;
using KerbNavigator.PathFinder.Game;
using KerbNavigator.Spacecrafts.Bridge;
using KerbNavigator.Ui;
using UnityEngine;
using Entry = KerbNavigator.Launch.WindowStore.Entry;

namespace KerbNavigator.Launch
{
    /// <summary>
    /// Вкладка Kerb Window Finder - пусковые окна и обратный отсчёт до них.
    /// <para>
    /// Сверху - список: соседи тела отлёта (для Кербина - остальные планеты),
    /// а у спутника за ними ещё и окна его планеты (2026-11-04); для каждого -
    /// через сколько лучший момент отлёта и во что обойдётся
    /// перелёт. По умолчанию тело отлёта - то, у которого сейчас аппарат, вне
    /// полёта - родная планета (с 2026-11-01; прежде - всегда родная). Ниже - форма
    /// «Откуда - куда» с любыми двумя телами и подробностями окна: дата,
    /// время в пути, разгон, поворот плоскости, торможение. «Откуда» в форме
    /// задаёт и список.
    /// </para>
    /// <para>
    /// Старт - круговая орбита 0° на высоте низкой орбиты тела отлёта, у
    /// Кербина 80 км; цена - разгон с поворотом плоскости плюс торможение на
    /// низкую орбиту цели (решено 2026-10-25). Окно ищет домен
    /// (<see cref="WindowFinder"/>) по настоящим орбитам задачей Ламберта.
    /// </para>
    /// <para>
    /// Окно списка - сначала открытое (2026-11-04), затем то, чей лучший момент
    /// ближе всего к «сейчас» (прошёл он или
    /// впереди; в пределах суток - то, что закроется раньше,
    /// <see cref="LaunchClock.HeaderFirst"/>), - видно и в заголовке окна, при
    /// любой вкладке (<see cref="NavigatorTab.HeaderNote"/>), поэтому окна
    /// считаются, пока окно на экране, а не только пока открыта эта вкладка.
    /// </para>
    /// <para>
    /// Строка списка и форма показывают ближайшее окно. Есть в пределах года окно дешевле на
    /// <see cref="WindowChoice.Worth"/> (2026-12-17) - под строкой вторая, «дешевле»; щелчок по ней отдаёт это
    /// окно форме и «Построить манёвр». Ближайшие окна ищутся первыми, дешёвые досчитываются после них, поэтому
    /// «считаю...» их не ждёт.
    /// </para>
    /// <para>
    /// Окна ищет и хранит <see cref="WindowStore"/> - общий с Kerb Path
    /// Finder, который считает по ним перелёт между планетами, и с Kerb
    /// Maneuvers.
    /// </para>
    /// <para>
    /// Названия тел в списке - обычным цветом: зелёный здесь только у открытого
    /// окна. Посещённые в Kerb Atlas тела были зелёными с 2026-10-30, автор
    /// попросил убрать (2026-11-02).
    /// </para>
    /// <para>
    /// Узлы здесь больше не строятся (2026-10-29): «Построить манёвр»
    /// открывает Kerb Maneuvers - «Переход к другой планете» с той же парой
    /// тел - и строит узел там; там же «Исправить траекторию» и «Выполнить
    /// манёвр».
    /// </para>
    /// <para>
    /// «Откуда» или «куда» - спутник (2026-10-30, по вопросу автора о Кербин →
    /// Овок): окно задают их планеты, а цена в подробностях - как у Kerb Path
    /// Finder, тем же маршрутом по карте Δv с перелётом по окну
    /// (<see cref="Chain"/>). Где карта ведёт к спутнику с вытянутой орбиты
    /// планеты (Джул, Сарнус, Дюна), захват - на неё, а не на низкую: одна
    /// строка «Торможение 1 912 м/с» у Сарнуса против «Торможение для
    /// захвата 372» у планировщика выглядела ошибкой, хотя считала
    /// скругление, которое по пути к Овоку не нужно.
    /// </para>
    /// <para>
    /// Строка списка со спутника считается тем же маршрутом, и её цена равна
    /// «Всего» формы (2026-11-04): под строкой «Старт: Айк» нельзя писать цену от
    /// низкой орбиты Дюны. Откуда старт, строка старта говорит сама; маршрута нет -
    /// цена окна со звёздочкой, и под списком сказано, откуда она.
    /// </para>
    /// <para>
    /// Переключатель «Показать окна от Кербина» рядом с заголовком списка
    /// (2026-11-04, <see cref="HomeWindows"/>): включённый считает всю вкладку от родной
    /// планеты, и список, и форму, и заголовок окна. Поэтому ниже всё читает
    /// <see cref="_origin"/> и <see cref="_target"/>, а не выбор формы: тот остаётся
    /// нетронутым, и выключенный переключатель возвращает всё как было.
    /// </para>
    /// </summary>
    internal sealed class LaunchTab : NavigatorTab
    {
        private const string Tag = "[KerbNavigator]";

        /// <summary>Выше справочника: список, форма и подробности окна - без прокрутки на обычном экране.</summary>
        private const float WindowHeight = 740f;

        private const float RowHeight = 28f;

        /// <summary>
        /// <summary>
        /// Столбцы строк тарифов: срок, время в пути и цена. Остальное - названию тарифа. До 2026-12-24 срок занимал 343 px:
        /// в нём стояли и лучший момент, и остаток открытого окна, теперь это пишет строка планеты.
        /// </summary>
        private const float WhenWidth = 180f;
        private const float FlightWidth = 130f;
        private const float DvWidth = 100f;

        private const float OfferIndent = 12f;

        /// <summary>Видимость строк, до которых запаса не хватает.</summary>
        private const float GreyAlpha = 0.45f;

        /// <summary>Между названием планеты и пометками в её строке.</summary>
        private const float StatusGap = 14f;

        /// <summary>Значок контрактов с числом: отступ от названия планеты и ширина.</summary>
        private const float ContractsGap = 8f;
        private const float ContractsWidth = 38f;

        /// <summary>Столбец названий в подробностях окна - как в справочнике.</summary>
        private const float LabelWidth = 200f;

        private const float PickerButtonWidth = 180f;

        /// <summary>Между заголовком списка и переключателем.</summary>
        private const float FromHomeGap = 20f;

        /// <summary>
        /// Пара тел перелёта с ключами для хранилища окон: по сумме разгона и
        /// торможения и по одному разгону.
        /// </summary>
        private sealed class Pair
        {
            public string TargetId;
            public TransferRoute Route;
            public string Key;
            public string EjectionKey;

            // Маршрут карты Δv от окна не зависит: ищется раз на пару. Цена по нему
            // - раз на окно: при ускорении времени строки пересобираются каждый
            // кадр, а граф при каждом пересчёте обходится заново.
            public bool ChainSought;
            public Route ChainBase;
            // Окон у пары несколько (ближайшее, по разгону, дешёвое), и с одним запомненным они вытесняли бы друг друга.
            public readonly Dictionary<LaunchWindow, Route> Priced = new Dictionary<LaunchWindow, Route>();

            public readonly Quick Premium = new Quick();
            public readonly Quick Full = new Quick();
        }

        /// <summary>Планета в списке - готовые надписи: отрисовка только читает.</summary>
        private sealed class Row
        {
            public string Id;
            public string Name;

            /// <summary>Статус в две строки - строка планеты выше.</summary>
            public bool Tall;

            /// <summary>Сколько принятых контрактов связано с планетой и её спутниками; <c>null</c> - значка нет.</summary>
            public string Contracts;

            /// <summary>Тела, по которым они посчитаны, - их получает вкладка контрактов.</summary>
            public List<string> Family;

            public string ContractsTip;

            /// <summary>Справа от названия: открытое окно, нехватка запаса, поиск. Обычно <c>null</c>.</summary>
            public string Status;

            /// <summary>Окно эконома открыто - зелёным.</summary>
            public bool Lit;

            /// <summary>Не долететь вовсе: строки серые.</summary>
            public bool Grey;

            public readonly List<Offer> Offers = new List<Offer>(4);

            /// <summary>Подзаголовок над строкой: с неё начинаются окна планеты. Иначе <c>null</c>.</summary>
            public string Section;
        }

        /// <summary>Строка тарифа под планетой.</summary>
        private sealed class Offer
        {
            public Tariff Tariff;
            public TravelMode Mode;
            public LaunchWindow Window;
            public string Name;
            public string When;

            /// <summary>Отсчёт с секундами - подсказкой: в строке он короткий.</summary>
            public string Tip;

            public string Flight;
            public string Dv;
            public bool Lit;
        }

        /// <summary>Поиск быстрого окна одного режима: что просить и что показано, пока новое ищется.</summary>
        private sealed class Quick
        {
            public string Key;
            public LaunchWindow From;
            public double Limit;
            public Entry Last;
            public string LastKey;

            // Сколько снять с предела, если цена по маршруту вышла выше доли, и для какого счёта это снято.
            public double Cut;
            public int Cuts;
            public string CutFor;
        }

        /// <summary>
        /// Строка подробностей окна. <c>Lit</c> - окно открыто, зелёным.
        /// Без значения - подзаголовок во всю ширину.
        /// </summary>
        private sealed class Line
        {
            public string Label;
            public string Value;
            public bool Lit;
        }

        /// <summary>
        /// Окна по сумме и по одному разгону, чьи лучшие даты ближе этого, -
        /// одно и то же окно: второй раз его не расписываем.
        /// </summary>
        private const double SameWindowDays = 2.0;

        private WindowStyles _styles;
        private Vector2 _scroll;

        // --- Система: снимок тел, собирается в Update.
        private Dictionary<string, LaunchBody> _bodies;
        private Dictionary<string, string> _names = new Dictionary<string, string>();
        private Lang _namesLang;
        private GameCalendar _calendar = GameCalendar.Kerbin;

        // --- Выбор «откуда - куда». Отрисовка ставит намерения, Update применяет.
        private readonly BodyPicker _form = new BodyPicker();

        // --- Переключатель «Показать окна от Кербина»: щелчок ставит намерение, Update применяет.
        // Держится при смене сцены, забывается в главном меню; между запусками игры не хранится:
        // автор не просил.
        private string _homeId;
        private bool _fromHome;
        private bool? _pendingFromHome;

        private bool _infoOpen;
        private bool _pendingInfo;
        private bool _fromHomeOffered;
        private string _fromHomeLabel;

        // --- Дешёвое окно вместо ближайшего: для какой пары («откуда|куда») оно выбрано щелчком. Отрисовка ставит
        // намерение, Update применяет.
        private string _cheaperFor;
        private string _pendingCheaper;
        private bool _cheaperClicked;
        private bool _formCheaper;

        /// <summary>Окно формы: его строка тарифа подсвечена.</summary>
        private LaunchWindow _formWindow;

        /// <summary>Курсор над строкой тарифа: подсказка рисуется после прокрутки, поверх всего.</summary>
        private string _rowTip;
        private readonly List<string> _seriesKeys = new List<string>();
        private readonly List<LaunchWindow> _series = new List<LaunchWindow>();

        /// <summary>Ключ окна формы: его получает «Построить манёвр».</summary>
        private string _formKey;

        // --- От какого тела и к какому считает вкладка: выбор формы или, если переключатель
        // включён, родная планета. Выбор игрока - _form.Origin и _form.Target - здесь не меняется.
        private string _origin;
        private string _target;

        // --- Пары: строки списка и форма. Пересобираются при смене выбора.
        private readonly List<Pair> _listPairs = new List<Pair>();
        private Pair _formPair;
        private string _pairsFor;

        // --- Окна - в общем хранилище; здесь только сколько из него уже показано.
        private int _storeVersion = -1;

        // --- Надписи - собираются в Update раз в игровую секунду.
        private readonly List<Row> _rows = new List<Row>();
        private readonly List<Line> _details = new List<Line>();
        private readonly List<string> _notes = new List<string>();
        private string _startLine;
        private string _listMessage;

        /// <summary>Под списком: откуда цена со звёздочкой. Обычно <c>null</c>.</summary>
        private string _listNote;

        // --- Цены со спутника по плану отлёта (2026-12-16, MoonPrice): считаются по одной за кадр.
        private readonly MoonPriceCache _moonPrices = new MoonPriceCache();
        private int _moonVersion;
        private int _travelVersion = -1;

        /// <summary>По какому режиму собраны надписи: столбцы меняются вместе со строками, а не посреди кадра.</summary>
        private TravelMode _shownMode;

        private string _formMessage;
        private string _headerNote;
        private bool _headerLit;
        private string _headerContracts;

        // --- Цена через спутник посчитана маршрутом карты Δv (Chain): какие у
        // него концы - для пометок под подробностями.
        private bool _chained;
        private bool _chainLeavesStretched;
        private bool _chainArrivesStretched;

        // --- Кнопка «Построить манёвр»: видна у перелёта с окном; подсказка -
        // почему нельзя. Нажатие передаёт пару Kerb Maneuvers.
        private bool _buildVisible;
        private string _buildHint;
        private bool _pendingBuild;

        /// <summary>Щелчок по значку контрактов у планеты: переключает Update.</summary>
        private Row _pendingContracts;

        /// <summary>Узлы закрыты наукой и курсор над кнопкой: подсказка рисуется после прокрутки, поверх всего.</summary>
        private string _buildTip;

        private long _shownSecond = long.MinValue;
        private Lang _shownLang;
        private bool _dirty = true;

        public override string Title
        {
            get { return KerbNavigator.Ui.TabNames.WindowFinder; }
        }

        public override float Height
        {
            get { return WindowHeight; }
        }

        public override string HeaderNote
        {
            get { return _headerNote; }
        }

        private readonly TabHelp _help = new TabHelp(LaunchHelp.Texts);

        public override bool HasHelp
        {
            get { return true; }
        }

        public override bool HelpOpen
        {
            get { return _help.Open; }
            set { _help.Request(value); }
        }

        public override string HeaderNoteContracts
        {
            get { return _headerContracts; }
        }

        public override bool HeaderNoteLit
        {
            get { return _headerLit; }
        }

        /// <summary>Ширина содержимого: окно без полей и без полосы прокрутки - как статья справочника.</summary>
        private float TextWidth
        {
            get
            {
                RectOffset pad = _styles.Window.padding;
                return Host.WindowWidth - pad.left - pad.right - Host.ScrollbarWidth - 2f;
            }
        }

        /// <summary>
        /// Выход в главное меню - конец игры: следующая может быть с другим
        /// планетным паком и другим временем. Окна, выбор и тела забываются.
        /// Смена сцены внутри игры их не трогает: орбиты те же, а загрузку
        /// сохранения с другим временем ловит <see cref="LaunchClock.Stale"/>.
        /// Только «Откуда» снова ставится по аппарату (<see cref="BodyPicker.FollowVessel"/>).
        /// </summary>
        public override void OnSceneChange(GameScenes scene)
        {
            _pendingBuild = false;
            _pendingContracts = null;
            _pendingFromHome = null;
            _cheaperClicked = false;
            _form.Refollow();
            if (scene != GameScenes.MAINMENU)
            {
                return;
            }

            WindowStore.Reset();
            _moonPrices.Clear();
            _bodies = null;
            _form.Clear();
            _homeId = null;
            _fromHome = false;
            _fromHomeOffered = false;
            _cheaperFor = null;
            _origin = null;
            _target = null;
            _pairsFor = null;
            _listPairs.Clear();
            _formPair = null;
            _rows.Clear();
            _headerNote = null;
            _headerContracts = null;
            _headerLit = false;
            _dirty = true;
        }

        public override void Update()
        {
            _help.Update();
            if (_pendingInfo)
            {
                _pendingInfo = false;
                _infoOpen = !_infoOpen;
            }

            if (Host == null || !Host.WindowVisible || !LaunchScan.Ready)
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
            if (_form.Apply())
            {
                _dirty = true;
            }
            ApplyFromHome();
            PreparePairs();
            if (_cheaperClicked)
            {
                _cheaperClicked = false;
                _cheaperFor = _pendingCheaper;
                _dirty = true;
            }
            // Ушли на другую пару - выбор забыт: вернувшись, игрок увидит ближайшее.
            if (_cheaperFor != null && _cheaperFor != _pairsFor)
            {
                _cheaperFor = null;
                _dirty = true;
            }

            double now = LaunchScan.Now;
            WindowStore.Pump();
            if (WindowStore.Version != _storeVersion)
            {
                _storeVersion = WindowStore.Version;
                _dirty = true;
            }
            TravelState.Update();
            if (TravelState.Version != _travelVersion)
            {
                _travelVersion = TravelState.Version;
                _dirty = true;
            }
            Schedule(now);

            if (Shown && !_help.Open)
            {
                _moonPrices.Pump(now, Time.realtimeSinceStartup);
            }
            if (_moonPrices.Version != _moonVersion)
            {
                _moonVersion = _moonPrices.Version;
                _dirty = true;
            }

            if (_pendingBuild)
            {
                _pendingBuild = false;
                HandOver();
            }
            if (_pendingContracts != null)
            {
                ShowContracts(_pendingContracts);
                _pendingContracts = null;
            }

            var second = (long)Math.Floor(now);
            if (_dirty || second != _shownSecond || _shownLang != ModLanguage.Current)
            {
                Refresh(now, second);
            }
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

            CelestialBody home = FlightGlobals.GetHomeBody();
            _homeId = home != null && _bodies.ContainsKey(home.bodyName) ? home.bodyName : null;

            // Тело аппарата ставит FollowVessel следом; родная планета - если
            // он не поставит: аппарат на орбите светила.
            if (_form.Origin == null || !_bodies.ContainsKey(_form.Origin))
            {
                _form.Origin = _homeId;
            }
            if (_form.Target != null && !_bodies.ContainsKey(_form.Target))
            {
                _form.Target = null;
            }
            _pairsFor = null;
            _dirty = true;
            return true;
        }

        /// <summary>
        /// Положение переключателя и от чего считает вкладка. Каждый кадр: «Откуда» меняют и аппарат
        /// (<see cref="BodyPicker.FollowVessel"/>), и форма, а заголовок окна идёт за ними. Новое
        /// тело пересоберёт пары: <see cref="PreparePairs"/> смотрит на <see cref="_origin"/> и
        /// <see cref="_target"/>.
        /// </summary>
        private void ApplyFromHome()
        {
            _fromHome = HomeWindows.Next(_fromHome, _pendingFromHome, _form.TakeOriginPick());
            _pendingFromHome = null;
            _fromHomeOffered = HomeWindows.Offered(_form.Origin, _homeId);
            _origin = HomeWindows.Origin(_form.Origin, _homeId, _fromHome);
            _target = HomeWindows.Target(_form.Target, _form.Origin, _homeId, _fromHome);
        }

        /// <summary>Пары списка и формы - заново только при смене «откуда» или «куда».</summary>
        private void PreparePairs()
        {
            string key = _origin + "|" + _target;
            if (key == _pairsFor)
            {
                return;
            }

            _pairsFor = key;
            _listPairs.Clear();
            foreach (string id in TransferRoute.ListTargets(_bodies, _origin))
            {
                _listPairs.Add(MakePair(id));
            }
            _formPair = _target != null ? MakePair(_target) : null;
            _dirty = true;
        }

        private Pair MakePair(string targetId)
        {
            TransferRoute route = TransferRoute.Resolve(_bodies, _origin, targetId);
            string key = route.Kind == RouteKind.Transfer ? route.From.Id + ">" + route.To.Id : null;
            return new Pair
            {
                TargetId = targetId,
                Route = route,
                Key = key,
                EjectionKey = key != null ? key + "|ejection" : null,
            };
        }

        // -------------------------------------------------------------------
        // Поиск окон в фоне
        // -------------------------------------------------------------------

        /// <summary>
        /// Окна, которые нужно найти, по важности: сначала форма - её смотрят
        /// прямо сейчас, по сумме и по одному разгону, - затем строки списка
        /// сверху вниз, только по сумме, и последним - окно формы, следующее за
        /// ближайшим. Хранилище берёт первое недостающее.
        /// </summary>
        private void Schedule(double now)
        {
            if (_formPair != null)
            {
                WindowStore.Want(_formPair.Key, _formPair.Route, WindowCost.Total, now);
                WindowStore.Want(_formPair.EjectionKey, _formPair.Route, WindowCost.Ejection, now);
            }
            foreach (Pair pair in _listPairs)
            {
                WindowStore.Want(pair.Key, pair.Route, WindowCost.Total, now);
            }

            // Быстрые - после экономных: ищутся от них.
            if (TravelState.Budget.Known)
            {
                if (_formPair != null)
                {
                    WantFast(_formPair, now);
                }
                foreach (Pair pair in _listPairs)
                {
                    WantFast(pair, now);
                }
            }

            double after;
            string nextKey = NextKey(now, out after);
            if (nextKey != null)
            {
                WindowStore.Want(nextKey, _formPair.Route, WindowCost.Total, now, after);
            }

            // Дешёвые в пределах года - после всего, что видно сразу.
            if (_formPair != null)
            {
                Series(_formPair, now, true);
            }
            foreach (Pair pair in _listPairs)
            {
                Series(pair, now, true);
            }
        }

        private void WantFast(Pair pair, double now)
        {
            WantFast(pair, pair.Premium, now);
            WantFast(pair, pair.Full, now);
        }

        private static void WantFast(Pair pair, Quick quick, double now)
        {
            if (quick.Key == null || quick.From == null)
            {
                return;
            }
            Entry found;
            WindowStore.WantFast(quick.Key, pair.Route, quick.From, quick.Limit, WindowCost.Total, now, now, out found);
        }

        /// <summary>
        /// Окно пары по режиму (2026-12-23) и его ключ. Предел - доля остатка (запас без коррекций, взлёта и
        /// посадки на эту цель); у пары со спутником в него входит и остальная дорога, поэтому окну достаётся разница
        /// между долей и ценой экономного маршрута сверх цены его окна. Не уложиться или выигрыша нет - экономное, а
        /// почему - в <paramref name="verdict"/>. <c>null</c> - ещё ищется, <paramref name="searching"/>.
        /// </summary>
        private Entry Pick(Pair pair, TravelMode mode, double now, out string key, out TravelVerdict verdict,
            out double shortage, out bool searching)
        {
            key = pair.Key;
            verdict = TravelVerdict.Chosen;
            shortage = 0.0;
            searching = false;
            Entry cheap = Find(pair);
            if (mode == TravelMode.Economy || !TravelState.Budget.Known || !Usable(cheap, now))
            {
                return cheap;
            }

            Quick quick = mode == TravelMode.Full ? pair.Full : pair.Premium;
            quick.Key = null;
            double rest = TravelState.Budget.Rest(TravelState.Surface(pair.TargetId));
            double price = Price(pair, cheap.Window);
            double allowed = TravelBudget.Limit(mode, price, rest);
            verdict = TravelChoice.Check(price, allowed, rest, out shortage);
            shortage *= 1.0 + DvMargin.Planets;   // не хватает топлива вместе с запасом на ошибки
            if (verdict != TravelVerdict.Chosen)
            {
                return cheap;
            }

            string state = Math.Round(allowed) + "|" + Math.Round(cheap.Window.Departure);
            if (quick.CutFor != state)
            {
                quick.CutFor = state;
                quick.Cut = 0.0;
                quick.Cuts = 0;
            }

            double limit = cheap.Window.Cost + allowed - price - quick.Cut;
            if (limit <= cheap.Window.Cost)
            {
                verdict = TravelVerdict.NoFaster;
                return cheap;
            }
            string fastKey = WindowStore.FastKey(pair.Key, limit, WindowCost.Total);
            quick.Key = fastKey;
            quick.From = cheap.Window;
            quick.Limit = limit;
            Entry fast = Find(fastKey);
            bool ready = fast != null && fast.Economy == cheap.Window
                         && (fast.Window == null || !LaunchClock.Stale(fast.Window, now));
            if (ready && !TravelChoice.Faster(fast.Window, cheap.Window))
            {
                verdict = TravelVerdict.NoFaster;
                return cheap;
            }
            if (ready)
            {
                // Отлёт со спутника считает план, и с ростом скорости его цена расходится с ценой окна: вышло дороже
                // доли - предел меньше.
                double over = Price(pair, fast.Window) - allowed;
                if (over <= 1.0)
                {
                    quick.Last = fast;
                    quick.LastKey = fastKey;
                    key = fastKey;
                    return fast;
                }
                if (quick.Cuts >= MaxCuts)
                {
                    verdict = TravelVerdict.NoFaster;
                    return cheap;
                }
                quick.Cuts++;
                quick.Cut += over + 10.0;
                _dirty = true;
            }

            // Пока ищется - прежние числа того же режима: запас меняется после каждого разгона.
            if (Usable(quick.Last, now))
            {
                key = quick.LastKey;
                return quick.Last;
            }
            searching = true;
            return null;
        }

        /// <summary>Сколько раз снижать предел, если дорога вышла дороже доли.</summary>
        private const int MaxCuts = 3;

        /// <summary>Цена дороги для сравнения с запасом - верх диапазона, если он есть.</summary>
        private double Price(Pair pair, LaunchWindow window)
        {
            MoonDeparturePlan plan;
            bool ship, waiting;
            Route chain = Chain(pair, window, out plan, out ship, out waiting);
            return chain != null ? chain.TotalMax : window.Cost;
        }

        /// <summary>
        /// Ключ окна, следующего за ближайшим окном формы, и с какого момента
        /// его искать. <c>null</c> - ближайшее ещё не найдено или его нет.
        /// </summary>
        private string NextKey(double now, out double after)
        {
            after = 0.0;
            Entry current = _formPair != null && _formPair.Key != null ? Find(_formPair) : null;
            if (!Usable(current, now))
            {
                return null;
            }

            after = WindowFinder.After(current.Window);
            return WindowStore.Key(_formPair.Route, now, after);
        }

        /// <summary>
        /// Окна пары на год вперёд по порядку, начиная с ближайшего, - в <see cref="_series"/>, их ключи - в
        /// <see cref="_seriesKeys"/>. <c>true</c> - найдены все. <paramref name="want"/> - первое недостающее
        /// просить у хранилища.
        /// </summary>
        private bool Series(Pair pair, double now, bool want)
        {
            return WindowStore.Series(pair.Route, pair.Key, now, _calendar.Year, want, _series, _seriesKeys);
        }

        /// <summary>
        /// Дешёвое окно пары (<see cref="WindowChoice.Cheaper"/>) и его ключ; <c>null</c> - такого нет или окна
        /// года ещё ищутся: по части ряда вторая строчка прыгала бы.
        /// </summary>
        private Entry Cheaper(Pair pair, double now, out string key)
        {
            key = null;
            if (!Series(pair, now, false))
            {
                return null;
            }

            int index = WindowChoice.Cheaper(_series, now, _calendar.Year);
            if (index < 0)
            {
                return null;
            }
            key = _seriesKeys[index];
            return Find(key);
        }

        // -------------------------------------------------------------------
        // Надписи
        // -------------------------------------------------------------------

        private void Refresh(double now, long second)
        {
            _dirty = false;
            _shownSecond = second;
            _shownLang = ModLanguage.Current;
            _shownMode = TravelState.Mode;
            _formWindow = null;

            RefreshList(now);
            RefreshForm(now);
        }

        private void RefreshList(double now)
        {
            _rows.Clear();
            _listMessage = null;
            _listNote = null;
            _startLine = null;
            _headerNote = null;
            _headerContracts = null;
            _headerLit = false;
            _fromHomeLabel = _homeId != null ? LaunchStrings.FromHome(Name(_homeId)) : null;

            LaunchBody origin;
            if (_origin == null || !_bodies.TryGetValue(_origin, out origin))
            {
                return;
            }

            if (origin.ParentId == null)
            {
                _listMessage = string.Format(T("star"), Name(_origin));
                return;
            }

            // Строка старта обещает, откуда цена. Первые строки - окна планеты, значит
            // своих соседей нет: прежнее «разгон и торможение» здесь было бы неправдой.
            string orbit = string.Format(Numbers, T("km"), (origin.LowOrbitRadius - origin.Radius) / 1000.0);
            string owner = _listPairs.Count > 0 ? WindowOwner(_listPairs[0]) : null;
            _startLine = owner == null
                ? string.Format(T("start"), Name(_origin), orbit)
                : string.Format(T("startMoon"), Name(_origin), orbit) + " "
                  + string.Format(T("parentWindows"), Name(owner));
            if (_listPairs.Count == 0)
            {
                _listMessage = string.Format(T("noNeighbours"), Name(_origin));
                return;
            }

            var windows = new List<LaunchWindow>(_listPairs.Count);
            List<List<string>> contracts = ContractReader.ActiveBodies();
            foreach (Pair pair in _listPairs)
            {
                Row row = MakeRow(pair, now);
                AddContracts(row, contracts);
                string rowOwner = WindowOwner(pair);
                if (rowOwner != null && rowOwner != owner)
                {
                    owner = rowOwner;
                    row.Section = string.Format(T("parentWindows"), Name(owner));
                }
                Entry entry = Find(pair);
                _rows.Add(row);
                windows.Add(Usable(entry, now) ? entry.Window : null);
            }

            // В заголовок - сначала открытое окно, затем то, чей лучший момент
            // ближе к «сейчас», прошёл он или впереди; в пределах суток - то, что
            // закроется раньше (LaunchClock.HeaderFirst, 2026-11-01 и 2026-11-04).
            int first = LaunchClock.HeaderRow(windows, now, _calendar.Day);
            if (first >= 0)
            {
                double wait = LaunchClock.Wait(windows[first], now);
                _headerNote = wait > 0.0
                    ? string.Format(T("headerWait"), _rows[first].Name, Countdown(wait))
                    : string.Format(T("headerOpen"), _rows[first].Name);
                _headerLit = _rows[first].Lit;
                _headerContracts = _rows[first].Contracts;
            }
        }

        /// <summary>
        /// Значок контрактов у планеты (2027-01-01, просьба автора): принятые, связанные с ней или с её спутниками -
        /// лететь к ним по тому же окну.
        /// </summary>
        private void AddContracts(Row row, List<List<string>> contracts)
        {
            if (contracts.Count == 0)
            {
                return;
            }

            List<string> family = TransferRoute.Family(_bodies, row.Id);
            int count = 0;
            foreach (List<string> bodies in contracts)
            {
                if (ContractBook.Relates(bodies, family))
                {
                    count++;
                }
            }
            if (count == 0)
            {
                return;
            }

            row.Family = family;
            row.Contracts = count.ToString(CultureInfo.InvariantCulture);
            row.ContractsTip = ContractsStrings.Current.ShowTip(row.Name, family.Count > 1);
        }

        /// <summary>Планета с её тарифами (2026-12-24, <see cref="Tariffs.Lines"/>).</summary>
        private Row MakeRow(Pair pair, double now)
        {
            var row = new Row { Id = pair.TargetId, Name = Name(pair.TargetId) };
            Entry economy = Find(pair);
            if (!Usable(economy, now))
            {
                bool lit;
                row.Status = When(economy, now, out lit);
                return row;
            }

            string key;
            TravelVerdict verdict;
            double shortage;
            bool searching;
            Entry premium = Pick(pair, TravelMode.Fast, now, out key, out verdict, out shortage, out searching);
            bool looking = searching;
            string lack = null;
            if (TravelState.Budget.Known)
            {
                // Дороже половины остатка - назад не на чем: это стоит сказать, хотя «Премиуму» половина уже не предел.
                double rest = TravelState.Budget.Rest(TravelState.Surface(pair.TargetId));
                TravelVerdict way = TravelChoice.Check(Price(pair, economy.Window), TravelBudget.FastShare * rest, rest,
                    out shortage);
                double missing = shortage * (1.0 + DvMargin.Planets);
                lack = way == TravelVerdict.Chosen ? null
                    : way == TravelVerdict.TooFar
                        ? TravelStrings.Format("shortTotal", Math.Ceiling(TravelState.Budget.Stock + missing), Math.Ceiling(missing))
                        : TravelBar.Verdict(way, missing);
                row.Grey = way == TravelVerdict.TooFar;
            }
            Entry full = Pick(pair, TravelMode.Full, now, out key, out verdict, out shortage, out searching);
            looking |= searching;

            foreach (TariffLine line in Lines(pair, economy, premium, full, now))
            {
                row.Offers.Add(MakeOffer(pair, line, now));
            }

            LaunchWindow w = economy.Window;
            WindowPhase phase = LaunchClock.Phase(w, now);
            row.Lit = phase == WindowPhase.Open || phase == WindowPhase.PastBest;
            var status = new List<string>(3);
            if (row.Lit)
            {
                status.Add(string.Format(T("openLeft"),
                    LaunchClock.Left(w.ClosesAt - now, _calendar.Day, T("dayUnit"), T("gap"))));
            }
            if (phase == WindowPhase.Open)
            {
                status.Add(string.Format(T("minIn"), Short(w.Departure - now)));
            }
            if (lack != null)
            {
                status.Add(lack);
            }
            else if (looking)
            {
                status.Add(TravelStrings.T("searching"));
            }
            // Открытое окно и нехватка вместе в одну строку не влезают: нехватка уходит на вторую.
            row.Tall = row.Lit && lack != null;
            if (row.Tall)
            {
                status.RemoveAt(status.Count - 1);
            }
            row.Status = status.Count > 0 ? string.Join(" · ", status.ToArray()) : null;
            if (row.Tall)
            {
                row.Status += "\n" + lack;
            }
            return row;
        }

        private List<TariffLine> Lines(Pair pair, Entry economy, Entry premium, Entry full, double now)
        {
            string cheaperKey;
            Entry cheaper = Cheaper(pair, now, out cheaperKey);
            bool fast = TravelState.Budget.Known;
            return Tariffs.Lines(Quote(pair, cheaper, now), Quote(pair, economy, now),
                fast ? Quote(pair, premium, now) : new TariffLine(), fast ? Quote(pair, full, now) : new TariffLine());
        }

        /// <summary>Окно с ценой для порядка строк; нет окна - пустая строка тарифа.</summary>
        private TariffLine Quote(Pair pair, Entry entry, double now)
        {
            return Usable(entry, now)
                ? new TariffLine { Window = entry.Window, Dv = Price(pair, entry.Window) }
                : new TariffLine();
        }

        private Offer MakeOffer(Pair pair, TariffLine line, double now)
        {
            LaunchWindow w = line.Window;
            WindowPhase phase = LaunchClock.Phase(w, now);
            return new Offer
            {
                Tariff = line.Tariff,
                Mode = line.Mode,
                Window = w,
                Name = TravelBar.Name(line.Tariff),
                When = phase == WindowPhase.PastBest ? T("now") : Short(w.Departure - now),
                Tip = phase == WindowPhase.PastBest
                    ? string.Format(T("openLeft"), Countdown(w.ClosesAt - now))
                    : Countdown(w.Departure - now),
                Lit = phase == WindowPhase.Open || phase == WindowPhase.PastBest,
                Flight = Duration(w.FlightTime),
                Dv = RowDv(pair, w),
            };
        }

        private string Short(double seconds)
        {
            return LaunchClock.Short(seconds, _calendar.Day, T("dayUnit"), T("hourUnit"), T("gap"));
        }

        /// <summary>
        /// Чьё окно в строке, если не самого тела «откуда»: спутник летит вместе с
        /// планетой, и окно к другой планете задаёт она. <c>null</c> - своё окно.
        /// </summary>
        private string WindowOwner(Pair pair)
        {
            TransferRoute route = pair.Route;
            return route.Kind == RouteKind.Transfer && route.From.Id != _origin ? route.From.Id : null;
        }

        /// <summary>
        /// Цена в строке списка - от тела «откуда», как обещает строка старта
        /// (2026-11-04): та же, что «Всего» формы. Маршрута от спутника нет (тела нет
        /// на карте, граф не построился, строка к соседям планеты-спутника) - цена
        /// окна, но со звёздочкой, и под списком сказано, откуда она. Диапазона в
        /// этих строках не бывает (проверки: все спутники стока и Outer Planets Mod),
        /// столбец его и не вместил бы.
        /// </summary>
        private string RowDv(Pair pair, LaunchWindow window)
        {
            MoonDeparturePlan plan;
            bool ship, waiting;
            Route chain = Chain(pair, window, out plan, out ship, out waiting);
            if (chain != null)
            {
                string total = Range(chain.TotalMin, chain.TotalMax);
                if (!FromMoon(pair))
                {
                    return total;
                }
                if (plan == null)
                {
                    _listNote = "* " + T(waiting ? "moonPriceWait" : "moonPriceNone");
                    return total + " *";
                }
                // Без аппарата на спутнике орбиту называет строка старта; с аппаратом цена - с его орбиты.
                if (ship && _listNote == null)
                {
                    _listNote = string.Format(T("moonPriceShip"), Name(_origin));
                }
                return total;
            }
            if (!TransferWindows.NeedsChain(pair.Route, _origin, pair.TargetId))
            {
                return Dv(window.Cost);
            }

            _listNote = "* " + string.Format(T("ejectNote"), Name(pair.Route.From.Id), Name(_origin));
            return Dv(window.Cost) + " *";
        }

        private void RefreshForm(double now)
        {
            _details.Clear();
            _notes.Clear();
            _formMessage = null;
            _buildVisible = false;
            _buildHint = null;
            _formKey = null;
            _formCheaper = false;
            _chained = false;
            _chainLeavesStretched = false;
            _chainArrivesStretched = false;
            string moonNote = null;

            if (_formPair == null)
            {
                _formMessage = T("pickTarget");
                return;
            }

            TransferRoute route = _formPair.Route;
            switch (route.Kind)
            {
                case RouteKind.Same:
                    _formMessage = T("same");
                    return;
                case RouteKind.Unknown:
                    _formMessage = T("unknown");
                    return;
                case RouteKind.Nested:
                    string outer = route.Center.Id;
                    string inner = outer == _origin ? _target : _origin;
                    _formMessage = string.Format(T("nested"), Name(inner), Name(outer));
                    return;
            }

            bool economy = _shownMode == TravelMode.Economy;
            TravelVerdict verdict;
            double shortage;
            bool searching;
            // Название и окно - те, что в строке планеты: быстрый вариант бывает один и зовётся «Премиум».
            TravelMode mode = _shownMode;
            Tariff shownTariff = mode == TravelMode.Full ? Tariff.Full : Tariff.Premium;
            Entry cheapEntry = Find(_formPair);
            if (mode != TravelMode.Economy && Usable(cheapEntry, now))
            {
                string key;
                Entry premium = Pick(_formPair, TravelMode.Fast, now, out key, out verdict, out shortage, out searching);
                Entry full = Pick(_formPair, TravelMode.Full, now, out key, out verdict, out shortage, out searching);
                TariffLine line;
                if (Tariffs.Find(Lines(_formPair, cheapEntry, premium, full, now), mode, out line))
                {
                    shownTariff = line.Tariff;
                    mode = line.Mode;
                }
            }
            Entry entry = Pick(_formPair, mode, now, out _formKey, out verdict, out shortage, out searching);
            if (_cheaperFor != null && economy && _formKey != null)
            {
                string cheaperKey;
                Entry cheaper = Cheaper(_formPair, now, out cheaperKey);
                if (Usable(cheaper, now))
                {
                    entry = cheaper;
                    _formKey = cheaperKey;
                    _formCheaper = true;
                }
            }
            bool lit;
            string when = When(entry, now, out lit);
            Add("dRoute", Name(route.From.Id) + " → " + Name(route.To.Id), false);
            Add("dIn", when, lit);
            if (!economy)
            {
                _details.Add(new Line
                {
                    Label = TravelStrings.T("mode"),
                    Value = searching ? TravelStrings.T("searching")
                        : TravelBar.Verdict(verdict, shortage) ?? TravelBar.Name(shownTariff),
                });
            }

            if (Usable(entry, now))
            {
                LaunchWindow w = entry.Window;
                _formWindow = w;
                if (_formCheaper)
                {
                    Add("dPicked", T("pickedCheaper"), false);
                }
                Add("dOpen", Span(w, now), lit);
                Add("dFlight", Duration(w.FlightTime), false);
                MoonDeparturePlan plan;
                bool ship, waiting;
                Route chain = Chain(_formPair, w, out plan, out ship, out waiting);
                if (chain != null)
                {
                    AddChain(chain, w, true, plan);
                    _chained = true;
                    Ends(chain);
                    if (FromMoon(_formPair))
                    {
                        moonNote = plan != null
                            ? string.Format(T(ship ? "moonPriceShip" : "moonPriceLow"), Name(_origin))
                            : T(waiting ? "moonPriceWait" : "moonPriceNone");
                        // Разгон по плану идёт с орбиты самого спутника: пометка о вытянутой орбите не о нём.
                        _chainLeavesStretched &= plan == null;
                    }
                }
                else
                {
                    Add("dEject", Dv(w.DepartureDv), false);
                    Add("dIncl", Inclination(w), false);
                    Add("dCapture", Dv(w.ArrivalDv), false);
                    Add("dTotal", Dv(w.Cost), false);
                }
                if (!_formCheaper && economy)
                {
                    Add("dNext", Following(now), false);
                }
            }
            if (!_formCheaper && economy)
            {
                AddEjectionOnly(entry, Find(_formPair.EjectionKey), now);
            }

            // Кнопка - для того окна, что показано (по сумме: ближайшее или выбранное «дешевле»).
            // Почему узел не встанет - скажет Kerb Maneuvers; здесь только то,
            // без чего туда незачем: полёт и посчитанное окно.
            _buildVisible = true;
            if (!HighLogic.LoadedSceneIsFlight || FlightGlobals.ActiveVessel == null)
            {
                _buildHint = T("buildFlight");
            }
            else if (!Usable(entry, now))
            {
                _buildHint = T("buildWait");
            }

            // Окно задают тела вокруг общего центра; если отлёт или цель -
            // их спутники, это сказано прямо. Цена посчитана маршрутом карты Δv -
            // с какой орбиты разгон и на какую захват; нет - цифры окна про
            // сами планеты.
            if (_chained)
            {
                _notes.Add(moonNote ?? T("chainNote"));
                if (_chainLeavesStretched)
                {
                    _notes.Add(string.Format(T("chainEjectNote"), Name(route.From.Id), Name(_origin)));
                }
                if (_chainArrivesStretched)
                {
                    _notes.Add(string.Format(T("chainCaptureNote"), Name(route.To.Id), Name(_target)));
                }
            }
            else
            {
                if (route.From.Id != _origin)
                {
                    _notes.Add(string.Format(T("ejectNote"), Name(route.From.Id), Name(_origin)));
                }
                if (route.To.Id != _target)
                {
                    _notes.Add(string.Format(T("captureNote"), Name(route.To.Id), Name(_target)));
                }
            }
            if (route.To.CanAerobrake)
            {
                _notes.Add(string.Format(T("aero"), Name(route.To.Id)));
            }
        }

        /// <summary>
        /// Окно по одному разгону - так его ищет игра. У Мохо оно
        /// через 156 суток, когда окно по сумме уже открыто: дешёвый разгон
        /// там оборачивается торможением на 1,7 км/с дороже (2026-10-26).
        /// Показаны оба, чтобы цифры вкладки не спорили с игрой. Совпали -
        /// одна строка об этом.
        /// </summary>
        private void AddEjectionOnly(Entry total, Entry ejection, double now)
        {
            if (Usable(total, now) && Usable(ejection, now)
                && Math.Abs(ejection.Window.Departure - total.Window.Departure) < SameWindowDays * _calendar.Day)
            {
                _details.Add(new Line { Label = T("ejSame") });
                return;
            }

            _details.Add(new Line { Label = T("ejHeader") });
            bool lit;
            Add("dIn", When(ejection, now, out lit), lit);
            if (!Usable(ejection, now))
            {
                return;
            }

            LaunchWindow w = ejection.Window;
            MoonDeparturePlan plan;
            bool ship, waiting;
            Route chain = Chain(_formPair, w, out plan, out ship, out waiting);
            if (chain != null)
            {
                AddChain(chain, w, false, plan);
                return;
            }
            Add("dEject", Dv(w.DepartureDv), false);
            Add("dCapture", Dv(w.ArrivalDv), false);
            Add("dTotal", Dv(w.Cost), false);
        }

        /// <summary>
        /// Цена пары, где «откуда» или «куда» - спутник (2026-10-30; в строках
        /// списка - с 2026-11-04), - как у
        /// Kerb Path Finder, до м/с: тот же маршрут по карте Δv
        /// (<see cref="PathGraph"/>) с низкой орбиты на низкую, без
        /// аэроторможения - как у планировщика без галочек, - а межпланетный
        /// участок по окну <paramref name="window"/>
        /// (<see cref="TransferWindows"/>). Так, где карта ведёт к спутнику с
        /// вытянутой орбиты планеты, захват - на неё: окно тормозит на низкую,
        /// и её доля, скругление, вычитается. Пара планет, графа или
        /// маршрута нет, участков не один - <c>null</c>: строки по окну, как
        /// было.
        /// <para>
        /// Со спутника отлёт с 2026-12-16 - по плану (<see cref="MoonPrice"/>), тому же, по которому ставится
        /// узел: карта расходилась с ним до тысячи м/с. Пока план не посчитан или его нет, <paramref name="plan"/>
        /// пуст и остаётся маршрут по карте; <paramref name="waiting"/> - ещё считается.
        /// <paramref name="ship"/> - план с орбиты аппарата, а не с низкой круговой.
        /// </para>
        /// </summary>
        private Route Chain(Pair pair, LaunchWindow window, out MoonDeparturePlan plan, out bool ship,
            out bool waiting)
        {
            plan = null;
            ship = false;
            waiting = false;
            Route chain = MapChain(pair, window);
            if (chain == null || !FromMoon(pair))
            {
                return chain;
            }

            LaunchBody origin = _bodies[_origin];
            MoonDeparturePlan found;
            bool done = WindowStore.MoonPlan(_moonPrices, _origin, pair.Route, origin.LowOrbitRadius, window,
                out found, out ship);

            Route planned = MoonPrice.Apply(chain, found, window, pair.Route.To.Id);
            plan = planned != null ? found : null;
            waiting = !done;
            return planned ?? chain;
        }

        /// <summary>«Откуда» - спутник той планеты, от которой идёт окно: цена - по плану отлёта.</summary>
        private bool FromMoon(Pair pair)
        {
            LaunchBody origin;
            return pair != null && _origin != null && _bodies.TryGetValue(_origin, out origin)
                   && MoonDeparture.Applies(pair.Route, _origin, origin.ParentId);
        }

        private Route MapChain(Pair pair, LaunchWindow window)
        {
            if (pair == null || window == null
                || !TransferWindows.NeedsChain(pair.Route, _origin, pair.TargetId))
            {
                return null;
            }
            Graph graph = PathGraph.Get();
            if (graph == null)
            {
                return null;
            }

            if (!pair.ChainSought)
            {
                pair.ChainSought = true;
                pair.ChainBase = TransferWindows.ChainRoute(graph, _origin, pair.TargetId);
            }
            Route priced;
            if (!pair.Priced.TryGetValue(window, out priced))
            {
                priced = TransferWindows.ByWindow(pair.ChainBase, graph, pair.Route, window);
                pair.Priced[window] = priced;
            }
            return priced;
        }

        /// <summary>
        /// Строки цены по маршруту <see cref="Chain"/>, как таблица Kerb Path
        /// Finder: шаги до разгона - уход со спутника, разгон по окну (и
        /// поворот плоскости, если <paramref name="inclination"/>), шаги после
        /// - захват у планеты, переход к спутнику, захват у него; «Всего» -
        /// сумма маршрута. Коррекция наклонения перед захватом у того же тела
        /// сворачивается в его строку: платится она там, и пока её не знают -
        /// диапазоном.
        /// </summary>
        private void AddChain(Route route, LaunchWindow window, bool inclination, MoonDeparturePlan plan)
        {
            IReadOnlyList<Step> steps = route.Steps;
            for (int i = 0; i < steps.Count; i++)
            {
                Step step = steps[i];
                if (step.Kind == ManeuverKind.TransferBurn)
                {
                    // Два узла - оба импульса; поворот плоскости окна к плану не относится.
                    Add("dEject", plan != null && plan.TwoNodes
                        ? string.Format(Numbers, "{0:N0}", plan.DeltaV.Length) + " + " + Dv(plan.SecondDv)
                        : Dv(step.Dv), false);
                    if (inclination && plan == null)
                    {
                        Add("dIncl", Inclination(window), false);
                    }
                    continue;
                }
                if (MergesIntoNext(steps, i))
                {
                    continue;
                }
                Step merged = i > 0 && MergesIntoNext(steps, i - 1) ? steps[i - 1] : null;
                double min = step.Dv + (merged != null ? merged.Dv : 0.0);
                double max = step.DvMax + (merged != null ? merged.DvMax : 0.0);
                _details.Add(new Line { Label = StepLabel(step), Value = Range(min, max) });
            }
            _details.Add(new Line { Label = T("dTotal"), Value = Range(route.TotalMin, route.TotalMax) });
        }

        /// <summary>
        /// Концы маршрута для пометок: разгон с вытянутой орбиты (аппарат
        /// пришёл к планете со спутника) и захват на неё (дальше к спутнику).
        /// </summary>
        private void Ends(Route route)
        {
            string planet = _formPair.Route.To.Id.ToLowerInvariant();
            bool burned = false;
            foreach (Step step in route.Steps)
            {
                if (step.Kind == ManeuverKind.TransferBurn)
                {
                    burned = true;
                    _chainLeavesStretched = step.From.HasValue && step.From.Value.Kind == NodeKind.Elliptical;
                }
                else if (burned && step.Kind == ManeuverKind.Capture && step.BodyId == planet)
                {
                    _chainArrivesStretched = step.To.HasValue
                        && (step.To.Value.Kind == NodeKind.Elliptical || step.To.Value.BodyId != planet);
                    return;
                }
            }
        }

        /// <summary>Коррекция наклонения перед захватом у того же тела - в его строку, как у Kerb Path Finder.</summary>
        private static bool MergesIntoNext(IReadOnlyList<Step> steps, int index)
        {
            return index + 1 < steps.Count
                && steps[index].Kind == ManeuverKind.PlaneChange
                && steps[index + 1].Kind == ManeuverKind.Capture
                && steps[index].BodyId == steps[index + 1].BodyId;
        }

        /// <summary>
        /// Подпись шага: что и у какого тела. Имена - в именительном падеже,
        /// как их отдаёт игра, поэтому «Захват: Сарнус», а не «Захват у
        /// Сарнуса». Переход между телами - «Переход: Сарнус → Овок».
        /// </summary>
        private string StepLabel(Step step)
        {
            switch (step.Kind)
            {
                case ManeuverKind.Capture:
                    return string.Format(T("lCapture"), PathName(step.BodyId));
                case ManeuverKind.Circularize:
                    return string.Format(T("lCircularize"), PathName(step.BodyId));
                case ManeuverKind.OrbitRaise:
                    return string.Format(T("lRaise"), PathName(step.BodyId));
                case ManeuverKind.PlaneChange:
                    return string.Format(T("lPlane"), PathName(step.BodyId));
                default:
                    if (step.From.HasValue && step.To.HasValue && step.From.Value.BodyId != step.To.Value.BodyId)
                    {
                        return string.Format(T("lTransfer"), PathName(step.From.Value.BodyId),
                            PathName(step.To.Value.BodyId));
                    }
                    return string.Format(T("lLeave"), PathName(step.BodyId));
            }
        }

        /// <summary>Название тела по имени Kerb Path Finder - имени игры в нижнем регистре.</summary>
        private string PathName(string id)
        {
            if (id != null && _bodies != null)
            {
                foreach (string key in _bodies.Keys)
                {
                    if (string.Equals(key, id, StringComparison.OrdinalIgnoreCase))
                    {
                        return Name(key);
                    }
                }
            }
            return id;
        }

        /// <summary>Цена или диапазон - как у Kerb Path Finder: «480 – 590 м/с», если верх выше низа.</summary>
        private static string Range(double min, double max)
        {
            return max > min ? string.Format(Numbers, "{0:N0}", min) + " – " + Dv(max) : Dv(min);
        }

        private static string Inclination(LaunchWindow window)
        {
            return window.EjectionInclination.ToString("0.0", Numbers) + "°";
        }

        /// <summary>Всего за окно: у пары со спутником - сумма маршрута карты Δv, иначе - цена окна.</summary>
        private string Total(LaunchWindow window)
        {
            MoonDeparturePlan plan;
            bool ship, waiting;
            Route chain = Chain(_formPair, window, out plan, out ship, out waiting);
            return chain != null ? Range(chain.TotalMin, chain.TotalMax) : Dv(window.Cost);
        }

        /// <summary>
        /// Когда откроется окно после ближайшего и во что обойдётся (добавлено
        /// 2026-10-27): у Плоцка соседние окна почти равны, у Мохо и Дреса
        /// расходятся на сотни метров в секунду.
        /// </summary>
        private string Following(double now)
        {
            double after;
            Entry next = Find(NextKey(now, out after));
            if (next == null || now < next.ComputedAt)
            {
                return T("computing");
            }
            if (next.Window == null)
            {
                return T("noWindow");
            }
            // 2026-12-15: торможение у цели от окна к окну расходится на сотни м/с (Мохо → Кербин 1 585 и 2 377), а у
            // следующего окна была видна одна сумма, и дешёвое по торможению не отличить. У пары с цепочкой через
            // другие тела торможение отдельным числом не выделить - там строка прежняя.
            if (MapChain(_formPair, next.Window) == null)
            {
                return string.Format(T("nextOpensBraking"), Duration(next.Window.OpensAt - now), Total(next.Window),
                    Dv(next.Window.ArrivalDv));
            }
            return string.Format(T("nextOpens"), Duration(next.Window.OpensAt - now), Total(next.Window));
        }

        /// <summary>
        /// Нажата «Построить манёвр»: пара формы уходит в Kerb Maneuvers -
        /// «Переход к другой планете», - та открывается и строит узел сама.
        /// </summary>
        private void HandOver()
        {
            ManeuversTab maneuvers = Host.Find<ManeuversTab>();
            if (maneuvers == null || _formPair == null || _formPair.Route.Kind != RouteKind.Transfer)
            {
                return;
            }
            // Ключ - и у быстрого окна (2026-12-23): без него Kerb Maneuvers взяла бы ближайшее дешёвое.
            maneuvers.OpenTransfer(_origin, _target, _formKey != _formPair.Key ? _formKey : null);
            Host.Show(maneuvers);
        }

        /// <summary>Открыть вкладку контрактов с фильтром по этой планете.</summary>
        private void ShowContracts(Row row)
        {
            ContractsTab tab = Host.Find<ContractsTab>();
            if (tab == null)
            {
                return;
            }
            tab.ShowBody(row.Id, row.Family);
            Host.Show(tab);
        }

        private void Add(string key, string value, bool lit)
        {
            _details.Add(new Line { Label = T(key), Value = value, Lit = lit });
        }

        private Entry Find(Pair pair)
        {
            return Find(pair.Key);
        }

        private static Entry Find(string key)
        {
            return WindowStore.Find(key);
        }

        /// <summary>Окно найдено и ещё действует: закрытое или найденное «в будущем» ждёт пересчёта.</summary>
        private static bool Usable(Entry entry, double now)
        {
            return entry != null && entry.Window != null && !LaunchClock.Stale(entry.Window, now);
        }

        /// <summary>
        /// Отсчёт до лучшего момента отлёта. Окно уже открыто - тот же отсчёт
        /// с пометкой; лучший момент прошёл - сколько окну ещё быть открытым.
        /// </summary>
        private string When(Entry entry, double now, out bool lit)
        {
            lit = false;
            if (entry == null)
            {
                return T("computing");
            }
            if (entry.Window == null)
            {
                return T("noWindow");
            }
            if (LaunchClock.Stale(entry.Window, now))
            {
                return T("computing");
            }

            LaunchWindow w = entry.Window;
            switch (LaunchClock.Phase(w, now))
            {
                case WindowPhase.Waiting:
                    return Countdown(w.Departure - now);
                case WindowPhase.Open:
                    lit = true;
                    return string.Format(T("rowOpen"), Countdown(w.Departure - now));
                case WindowPhase.PastBest:
                    lit = true;
                    return string.Format(T("openLeft"), Countdown(w.ClosesAt - now));
                default:
                    return T("computing");
            }
        }

        private string Countdown(double seconds)
        {
            return LaunchClock.Countdown(seconds, _calendar.Day, T("dayUnit"), T("gap"));
        }

        /// <summary>
        /// Когда окно открыто - сроками от «сейчас», а не датами календаря
        /// (решено 2026-10-26): «откроется через 582 д 3 ч, закроется через
        /// 678 д 1 ч», а открытое - «открыто, закроется через 31 д 1 ч».
        /// </summary>
        private string Span(LaunchWindow w, double now)
        {
            return now < w.OpensAt
                ? string.Format(T("winOpens"), Duration(w.OpensAt - now), Duration(w.ClosesAt - now))
                : string.Format(T("winCloses"), Duration(w.ClosesAt - now));
        }

        /// <summary>Срок по календарю игры - так же, как время в пути и сроки справочника.</summary>
        private string Duration(double seconds)
        {
            return FactSheet.Duration(AtlasTab.Language, Math.Max(0.0, seconds), _calendar);
        }

        private static string Dv(double value)
        {
            return string.Format(Numbers, T("dv"), value);
        }

        /// <summary>Разряды и запятая - как в справочнике на том же языке.</summary>
        private static NumberFormatInfo Numbers
        {
            get { return AtlasText.Numbers(AtlasTab.Language); }
        }

        private static string T(string key)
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

        public override void Draw()
        {
            if (_styles == null || _styles.IsStale)
            {
                _styles = new WindowStyles();
            }

            if (_help.Open)
            {
                _help.Draw(_styles, Host);
                return;
            }

            float width = TextWidth;
            _scroll = GUILayout.BeginScrollView(_scroll, false, false,
                GUIStyle.none, _styles.VerticalScrollbar, GUILayout.ExpandHeight(true));

            if (_bodies == null)
            {
                GUILayout.Label(T("computing"), _styles.MutedLabel, GUILayout.Width(width));
            }
            else
            {
                DrawListTitle(width);
                if (_listMessage != null)
                {
                    GUILayout.Label(_listMessage, _styles.MutedLabel, GUILayout.Width(width));
                }
                else
                {
                    DrawList(width);
                    if (_listNote != null)
                    {
                        GUILayout.Label(_listNote, _styles.MutedLabel, GUILayout.Width(width));
                    }
                }

                GUILayout.Space(10f);
                DrawFormTitle(width);
                _form.DrawForm(width, PickerButtonWidth, _styles, Name, T("from"), T("to"), _origin, _target);
                _form.DrawPanel(width, _styles, Name, _origin, _target);
                DrawDetails(width);
            }

            GUILayout.EndScrollView();

            // 2026-12-24, снимок автора: над подвалом всплывала подсказка строки, ушедшей под обрез прокрутки. В её
            // координатах курсор там попадает на скрытую строку.
            if (Event.current.type == EventType.Repaint
                && !GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
            {
                _rowTip = null;
            }

            // Подвал - под прокруткой, а не в ней (2026-12-23, замечание автора: «Закрыть» уезжала вместе со списком).
            // Ширина - с местом полосы прокрутки, как у Kerb Maneuvers.
            _styles.DrawSeparator();
            DrawBuild(width + Host.ScrollbarWidth + 2f);

            if (Event.current.type == EventType.Repaint)
            {
                if (_rowTip != null && GUI.enabled)
                {
                    HoverTip.Draw(_rowTip, _styles, Host.WindowRect);
                }
                _rowTip = null;
                if (_buildTip != null && GUI.enabled)
                {
                    HoverTip.Draw(_buildTip, _styles, Host.WindowRect);
                }
                _buildTip = null;
            }
        }

        /// <summary>
        /// Заголовок списка и справа от него переключатель (2026-11-04: автор обвёл это место на снимке:
        /// «в тайтл рядом с "окно запуска"»). Щелчок только ставит намерение: разметку меняет Update.
        /// </summary>
        private void DrawListTitle(float width)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(T("listTitle"), _styles.SectionHeader, GUILayout.ExpandWidth(false));
            GUILayout.Space(8f);
            if (GUILayout.Button("?", _styles.InfoButton, GUILayout.Width(22f), GUILayout.Height(22f)))
            {
                _pendingInfo = true;
            }
            if (_fromHomeOffered)
            {
                GUILayout.Space(FromHomeGap);
                bool on = _styles.Check(_fromHome, _fromHomeLabel);
                if (on != _fromHome)
                {
                    _pendingFromHome = on;
                }
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // 2026-12-24, снимок автора: правило тарифов и состав Δv стояли над списком всегда и занимали пять строк.
            if (_infoOpen)
            {
                GUILayout.Label(TravelState.Budget.Known ? TravelStrings.Rule() : TravelStrings.T("noShip"),
                    _styles.MutedLabel, GUILayout.Width(width));
                if (_startLine != null)
                {
                    GUILayout.Label(_startLine, _styles.MutedLabel, GUILayout.Width(width));
                }
            }
        }

        /// <summary>Заголовок формы и в той же строке запас корабля - число под столбцом Δv (2026-12-24).</summary>
        private void DrawFormTitle(float width)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(T("formTitle"), _styles.SectionHeader, GUILayout.ExpandWidth(true), GUILayout.MinWidth(0f));
            if (TravelState.Budget.Known)
            {
                GUILayout.Label(TravelStrings.T("stockWord"), _styles.HeaderValue, GUILayout.MinWidth(FlightWidth),
                    GUILayout.ExpandWidth(false));
                GUILayout.Label(Dv(TravelState.Budget.Stock), _styles.HeaderValue,
                    GUILayout.Width(DvWidth));
                GUILayout.Space(_styles.Row.padding.right);
            }
            GUILayout.EndHorizontal();
        }

        private void DrawList(float width)
        {
            float whenWidth = WhenWidth;
            // Подписи столбцов - с отступами строки, чтобы стоять над своими значениями.
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Space(_styles.Row.padding.left);
            GUILayout.Label(T("colTarget"), _styles.ColumnHeader, GUILayout.ExpandWidth(true), GUILayout.MinWidth(0f));
            GUILayout.Label(T("colWhen"), _styles.ColumnHeader, GUILayout.Width(whenWidth));
            GUILayout.Label(TravelStrings.T("colFlight"), _styles.ColumnHeader, GUILayout.Width(FlightWidth));
            GUILayout.Label(T("colDv"), _styles.ColumnHeader, GUILayout.Width(DvWidth));
            GUILayout.Space(_styles.Row.padding.right);
            GUILayout.EndHorizontal();

            foreach (Row row in _rows)
            {
                if (row.Section != null)
                {
                    GUILayout.Label(row.Section, _styles.MutedLabel, GUILayout.Width(width));
                }
                DrawPlanet(row, width);
                foreach (Offer offer in row.Offers)
                {
                    DrawOffer(row, offer, width);
                }
            }
        }

        /// <summary>Строка планеты: название и то, что у всех её тарифов общее, - открытое окно или нехватка запаса.</summary>
        private void DrawPlanet(Row row, float width)
        {
            GUILayout.BeginHorizontal(row.Id == _target && row.Offers.Count == 0 ? _styles.RowActive : _styles.Row,
                GUILayout.Width(width), GUILayout.Height(row.Tall ? RowHeight * 1.6f : RowHeight));
            Color color = GUI.color;
            if (row.Grey)
            {
                GUI.color = new Color(color.r, color.g, color.b, GreyAlpha * color.a);
            }
            GUILayout.Label(row.Name, _styles.ListLabel, GUILayout.Height(RowHeight - 6f), GUILayout.ExpandWidth(false));
            if (row.Contracts != null)
            {
                DrawContracts(row, color);
            }
            if (row.Status != null)
            {
                GUILayout.Space(StatusGap);
                GUILayout.Label(row.Status, row.Lit ? _styles.ListValueLit : _styles.TipLabel,
                    GUILayout.Height((row.Tall ? RowHeight * 1.6f : RowHeight) - 6f), GUILayout.ExpandWidth(true), GUILayout.MinWidth(0f));
            }
            else
            {
                GUILayout.FlexibleSpace();
            }
            GUI.color = color;
            GUILayout.EndHorizontal();

            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && GUI.enabled
                && GUILayoutUtility.GetLastRect().Contains(e.mousePosition))
            {
                _form.PickTarget(row.Id);
                _pendingCheaper = null;
                _cheaperClicked = true;
            }
        }

        /// <summary>
        /// Значок с числом в строке планеты. Кнопка забирает щелчок себе, поэтому строка планеты под ней цель не
        /// меняет. У серой строки значок яркий: контракт есть, даже если сейчас туда не долететь.
        /// </summary>
        private void DrawContracts(Row row, Color color)
        {
            GUILayout.Space(ContractsGap);
            Rect area = GUILayoutUtility.GetRect(ContractsWidth, RowHeight - 6f,
                GUILayout.Width(ContractsWidth), GUILayout.Height(RowHeight - 6f));
            if (GUI.Button(area, GUIContent.none, GUIStyle.none))
            {
                _pendingContracts = row;
            }
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            bool over = GUI.enabled && area.Contains(Event.current.mousePosition);
            Color was = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(area.x, area.y + (area.height - ContractIcon.Size) / 2f, ContractIcon.Size,
                ContractIcon.Size), over ? ContractIcon.Hover : ContractIcon.Normal);
            GUI.Label(new Rect(area.x + ContractIcon.Size + 3f, area.y, area.width - ContractIcon.Size - 3f,
                area.height), row.Contracts, _styles.TipLabel);
            GUI.color = was;
            if (over)
            {
                _rowTip = row.ContractsTip;
            }
        }

        /// <summary>Строка тарифа. Щелчок отдаёт это окно форме и «Построить манёвр».</summary>
        private void DrawOffer(Row row, Offer offer, float width)
        {
            bool active = row.Id == _target && offer.Window == _formWindow;
            GUILayout.BeginHorizontal(active ? _styles.RowActive : _styles.Row,
                GUILayout.Width(width), GUILayout.Height(RowHeight));
            Color color = GUI.color;
            if (row.Grey)
            {
                GUI.color = new Color(color.r, color.g, color.b, GreyAlpha * color.a);
            }
            GUILayout.Space(OfferIndent);
            GUIStyle value = row.Grey ? _styles.ListValue : _styles.ListValueStrong;
            GUIStyle lit = row.Grey ? _styles.ListValueLit : _styles.ListValueLitStrong;
            GUILayout.Label(offer.Name, row.Grey ? _styles.TipLabel : _styles.ListName,
                GUILayout.Height(RowHeight - 6f), GUILayout.ExpandWidth(true), GUILayout.MinWidth(0f));
            GUILayout.Label(offer.When, offer.Lit ? lit : value,
                GUILayout.Width(WhenWidth), GUILayout.Height(RowHeight - 6f));
            GUILayout.Label(offer.Flight, value, GUILayout.Width(FlightWidth),
                GUILayout.Height(RowHeight - 6f));
            GUILayout.Label(offer.Dv, value, GUILayout.Width(DvWidth), GUILayout.Height(RowHeight - 6f));
            GUI.color = color;
            GUILayout.EndHorizontal();

            Event e = Event.current;
            Rect rect = GUILayoutUtility.GetLastRect();
            if (e.type == EventType.Repaint && offer.Tip != null && rect.Contains(e.mousePosition))
            {
                _rowTip = offer.Tip;
            }
            if (e.type == EventType.MouseDown && e.button == 0 && GUI.enabled && rect.Contains(e.mousePosition))
            {
                _form.PickTarget(row.Id);
                TravelState.Pick(offer.Tariff == Tariff.Premium || offer.Tariff == Tariff.Full
                    ? offer.Mode : TravelMode.Economy);
                _pendingCheaper = offer.Tariff == Tariff.Bum ? _origin + "|" + row.Id : null;
                _cheaperClicked = true;
                e.Use();
            }
        }

        private void DrawDetails(float width)
        {
            GUILayout.Space(4f);
            if (_formMessage != null)
            {
                GUILayout.Label(_formMessage, _styles.MutedLabel, GUILayout.Width(width));
                return;
            }

            float valueWidth = width - LabelWidth - _styles.Panel.padding.left - _styles.Panel.padding.right - 6f;
            GUILayout.BeginVertical(_styles.Panel, GUILayout.Width(width));
            foreach (Line line in _details)
            {
                if (line.Value == null)
                {
                    GUILayout.Space(6f);
                    GUILayout.Label(line.Label, _styles.FactLabel, GUILayout.Width(LabelWidth + valueWidth));
                    continue;
                }

                GUILayout.BeginHorizontal();
                GUILayout.Label(line.Label, _styles.FactLabel, GUILayout.Width(LabelWidth));
                GUILayout.Label(line.Value, line.Lit ? _styles.FactValueLit : _styles.FactValue,
                    GUILayout.Width(valueWidth));
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();

            foreach (string note in _notes)
            {
                GUILayout.Label(note, _styles.MutedLabel, GUILayout.Width(width));
            }
        }

        /// <summary>
        /// Кнопки внизу окна, под прокруткой: «Построить манёвр» - только у формы
        /// перелёта - и «Закрыть». Первая открывает Kerb Maneuvers и строит
        /// узел там (2026-10-29); бледная - под рядом почему.
        /// </summary>
        private void DrawBuild(float width)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            if (_buildVisible)
            {
                // Узлы закрыты наукой - кнопка та же, что в Kerb Maneuvers: видна, но не работает.
                string locked = ResearchGate.Hint(PluginFeature.Nodes);
                bool was = GUI.enabled;
                GUI.enabled = was && _buildHint == null && locked == null;
                if (GUILayout.Button(T("build"), _styles.FooterButton))
                {
                    _pendingBuild = true;
                }
                GUI.enabled = was;
                if (locked != null && Event.current.type == EventType.Repaint
                    && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
                {
                    _buildTip = locked;
                }
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(T("close"), _styles.Button, GUILayout.Height(WindowStyles.CloseHeight),
                    GUILayout.MinWidth(WindowStyles.CloseWidth)))
            {
                Host.Close();
            }
            GUILayout.EndHorizontal();

            if (_buildVisible && _buildHint != null)
            {
                GUILayout.Label(_buildHint, _styles.MutedLabel, GUILayout.Width(width));
            }
        }
    }
}
