using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using KerbNavigator.Atlas;
using KerbNavigator.ContractList;
using KerbNavigator.Domain;
using KerbNavigator.Domain.Diagnostics;
using KerbNavigator.Launch;
using KerbNavigator.Maneuvers;
using KerbNavigator.PathFinder;
using KerbNavigator.Spacecrafts;
using KerbNavigator.Tours;
using KerbNavigator.Ui;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbNavigator
{
    /// <summary>
    /// Кнопка на панели инструментов и окно KerbNavigator с пятью вкладками:
    /// Kerb Spacecrafts Finder, Kerb Path Finder, Kerb Window Finder, Kerb
    /// Maneuvers, Kerb Atlas. В заголовке между названием и кнопками - таймер
    /// ближайшего пускового окна (<see cref="NavigatorTab.HeaderNote"/>).
    /// <para>
    /// Первые две были отдельными плагинами - KerbSpaceCraftsFinder и
    /// KerbPathFinder - каждый со своей кнопкой и окном. Теперь кнопка одна,
    /// окно одно, а их содержимое стало вкладками (<see cref="NavigatorTab"/>).
    /// Здесь собрано то, что у обоих было общим: кнопка, место и размер
    /// окна, заголовок, блокировка ввода, глубина среди чужих окон, заставка
    /// загрузки и язык.
    /// </para>
    /// <para>
    /// Запускается один раз в главном меню и переживает смену сцен
    /// (<c>DontDestroyOnLoad</c>) - устройство то же, что было у обоих плагинов.
    /// </para>
    /// <para>
    /// ГЛАВНОЕ ПРАВИЛО ОКНА (из KerbSpaceCraftsFinder): всё, что влияет на
    /// разметку, меняется в <see cref="Update"/>, а не в отрисовке. IMGUI
    /// вызывает окно несколько раз за кадр и сверяет проходы, поэтому клик по
    /// ярлыку только ставит намерение, а переключает вкладку Update.
    /// </para>
    /// </summary>
    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public class KerbNavigatorLauncher : MonoBehaviour
    {
        private const string Tag = "[KerbNavigator]";
        private const string LockId = "KerbNavigatorWindow";

        /// <summary>
        /// Ширина одна на все вкладки: окно, меняющее ширину при каждом
        /// переключении, прыгало бы под курсором. Основа взята по шире из двух
        /// прежних окон (580 и 600).
        /// </summary>
        private const float BaseWidth = 600f;

        /// <summary>
        /// Ширина окна: основа плюс полоса прокрутки. Полоса в колонке тел
        /// отнимала ширину у названий, и на неё окно шире, а колонки тел
        /// списка аппаратов и справочника получают эту ширину себе - правая
        /// часть остаётся прежней (решено 2026-10-25). Ширину полосы задаёт
        /// скин игры, поэтому она узнаётся из стилей, а не вписана числом.
        /// </summary>
        public float WindowWidth
        {
            get { return BaseWidth + ScrollbarWidth; }
        }

        /// <summary>Сколько ширины забирает вертикальная полоса прокрутки - см. <see cref="WindowStyles.ScrollbarWidth"/>.</summary>
        public float ScrollbarWidth
        {
            get { return Styles.ScrollbarWidth; }
        }

        /// <summary>
        /// Стили окна. Собираются и вне OnGUI - место окна считается при
        /// нажатии кнопки, а ширина зависит от скина; создавать GUIStyle вне
        /// отрисовки можно, нельзя только рисовать.
        /// </summary>
        private WindowStyles Styles
        {
            get
            {
                if (_styles == null || _styles.IsStale)
                {
                    _styles = new WindowStyles();
                }
                return _styles;
            }
        }

        /// <summary>
        /// Поле у края экрана: на столько от края окно встаёт при первом
        /// открытии, а выше экрана без двух полей не бывает. Kerb Path Finder по
        /// нему ужимает таблицу шагов.
        /// </summary>
        public const float ScreenMargin = 12f;

        /// <summary>Окно таскается только за заголовок: иначе клик по строке мог бы сдвинуть окно.</summary>
        public const float TitleBarHeight = 44f;

        /// <summary>
        /// Кнопки справа в заголовке - ИИ, шестерёнка, язык, «?», крестик -
        /// занимают столько от правого края: за них окно не таскается.
        /// </summary>
        private const float HeaderButtonsWidth = 176f;

        /// <summary>
        /// Сколько заголовка, за который можно взять, остаётся на экране, когда
        /// окно утащили за край (2026-10-30).
        /// </summary>
        private const float Grip = 60f;

        /// <summary>
        /// Ширина компактного окна автопилота (2026-11-03): чуть больше половины
        /// основного. Шрифт тот же, крупный, а две кнопки должны встать в ряд на любом языке.
        /// </summary>
        private const float CompactWidth = 340f;

        /// <summary>Полоса ярлыков вкладок с отступами - на столько окно выше, чем были прежние.</summary>
        public const float TabStripHeight = 36f;

        private const float TabHeight = 30f;

        private static KerbNavigatorLauncher _instance;

        private ApplicationLauncherButton _button;
        private readonly Texture2D[] _icons = new Texture2D[4];
        private int _iconKind;
        private float _nextIconCheck;
        private WindowStyles _styles;

        private bool _windowOpen;
        private Rect _windowRect;
        private bool _rectInitialised;

        /// <summary>Выбранное место, на котором окно сейчас стоит; <see cref="_dragged"/> - его оттуда утащили.</summary>
        private WindowPlace _place;
        private bool _dragged;

        // Куда место вставало при последней перестановке и в какой сцене (<see cref="PlaceMoved"/>).
        private Vector2 _anchor;
        private GameScenes _anchorScene;
        private bool _inputLocked;

        /// <summary>От щелчков по деталям за окном: они замка ввода не спрашивают (2026-12-23).</summary>
        private ClickShield _shield;

        private void Shield(Rect window)
        {
            if (_shield == null)
            {
                _shield = ClickShield.Create(transform);
            }
            _shield.Cover(window);
        }

        /// <summary>
        /// Низ окна утащили за нижний край экрана нарочно: выросши, оно тогда не
        /// поднимается. Решает только перетаскивание, смена высоты - нет.
        /// </summary>
        private bool _parkedBelow;

        // --- Компактное окно автопилота (2026-11-03). Место своё и живёт, как у основного.
        private Rect _compactRect;
        private bool _compactPlaced;
        private WindowPlace _compactPlace;
        private bool _compactDragged;
        private bool _compactParkedBelow;

        /// <summary>Компактное окно уже на экране: смена на него снимает фокус с поля основного.</summary>
        private bool _compactOn;

        /// <summary>
        /// Номер окна для IMGUI. Свой у каждого мода: совпади он с чужим, Unity
        /// перепутает окна при перетаскивании и выводе наверх.
        /// </summary>
        private readonly int _windowId =
            ("KerbNavigator".GetHashCode() & 0x7FFFFFFF) % 100000 + 10000;

        /// <summary>Номер компактного окна - следом за основным.</summary>
        private int CompactId
        {
            get { return _windowId + 1; }
        }

        /// <summary>
        /// Порядок ярлыков - по просьбе: аппараты, манёвры, окна запуска, маршрут
        /// (2026-12-10 манёвры и маршрут поменяны местами; до того манёвры стояли за
        /// окнами с 2026-10-29); справочник - последним (2026-10-27).
        /// </summary>
        private readonly List<NavigatorTab> _tabs = new List<NavigatorTab>
        {
            new SpacecraftsTab(),
            new ManeuversTab(),
            // «Окна запуска» и «Маршруты» - подвкладки «Перелётов» (2026-12-28): полосе нужно место под «Kerb Моды».
            new TabGroup(() => TabNames.Flights, new LaunchTab(), new PathFinderTab()),
            new ContractsTab(),
            new AtlasTab(),
            // Последней: ярлык есть, только когда кнопка одного из модов убрана.
            new ModsTab(),
        };

        /// <summary>Вкладки, чьи ярлыки сейчас в полосе.</summary>
        private readonly List<NavigatorTab> _strip = new List<NavigatorTab>();

        /// <summary>
        /// Ширины ярлыков и для какой ширины полосы и каких стилей они
        /// посчитаны: заново - только когда сменилось одно из двух.
        /// </summary>
        private float[] _tabWidths;
        private float _tabWidthsFor;
        private Lang _tabLangFor;
        private WindowStyles _tabStylesFor;

        /// <summary>Мельче ярлыки не ужимаются: дальше их не прочесть.</summary>
        private const int MinTabFont = 12;

        private int _current;

        // Намерения из отрисовки, применяются в Update.
        private int _pendingTab = -1;
        private bool _pendingClose;

        private bool _langPickerOpen;

        /// <summary>Панель настроек под шестерёнкой (меню с 2026-10-30, панель с 2026-12-10).</summary>
        private readonly SettingsMenu _settings = new SettingsMenu();

        /// <summary>«Спросить ИИ» (2026-12-10): вместо содержимого вкладки, кнопка в заголовке.</summary>
        private readonly AiPanel _ai = new AiPanel();

        /// <summary>«Спросить ИИ» про это тело - из статьи Атласа (2026-12-22).</summary>
        public void AskAi(string body)
        {
            _ai.Ask(body);
        }

        /// <summary>
        /// Идёт смена сцены: от запроса загрузки до готовности интерфейса новой
        /// сцены. Всё это время на экране заставка загрузки, и окна нет.
        /// Заставка держится и дольше - её смотрит <see cref="Loading"/>.
        /// </summary>
        private bool _sceneLoading;

        /// <summary>
        /// <see cref="Loading"/>, снятый в начале Update. OnGUI смотрит на
        /// снимок, а не на заставку: игра гасит её из своей корутины уже после
        /// нашего Update, и в этом кадре окно вышло бы с несобранным списком.
        /// </summary>
        private bool _loadingNow;

        /// <summary>Прямоугольник окна на экране - вкладкам для абсолютной разметки поверх содержимого.</summary>
        public Rect WindowRect
        {
            get { return _windowRect; }
        }

        /// <summary>
        /// Где в окне начинается содержимое вкладки - под ярлыками и
        /// разделителем. Снимается в перерисовке: в проходе раскладки
        /// прямоугольники ещё не посчитаны.
        /// </summary>
        public float ContentTop { get; internal set; }

        /// <summary>На экране заставка загрузки или идёт смена сцены - окна нет.</summary>
        public bool LoadingNow
        {
            get { return _loadingNow; }
        }

        internal bool IsShown(NavigatorTab tab)
        {
            return WindowVisible && _tabs[_current].Holds(tab) && tab.AvailableIn(HighLogic.LoadedScene);
        }

        /// <summary>
        /// Окно на экране - с любой вкладкой. Строку заголовка
        /// (<see cref="NavigatorTab.HeaderNote"/>) видно при любой, и вкладка,
        /// которая её пишет, работает по этому признаку, а не по своему показу.
        /// </summary>
        public bool WindowVisible
        {
            get { return _windowOpen && !_loadingNow && SceneAllowed(HighLogic.LoadedScene); }
        }

        /// <summary>Открыто меню языков: всё под ним бледное и не нажимается.</summary>
        public bool MenuOpen
        {
            get { return _langPickerOpen; }
        }

        /// <summary>Закрыть окно изнутри вкладки. Применяется в Update, кнопка на панели гаснет тоже.</summary>
        public void Close()
        {
            _pendingClose = true;
        }

        /// <summary>Вкладка окна по типу - одной вкладке, чтобы передать дело другой.</summary>
        internal T Find<T>() where T : NavigatorTab
        {
            foreach (NavigatorTab tab in _tabs)
            {
                var group = tab as TabGroup;
                T found = tab as T ?? (group != null ? group.Find<T>() : null);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        /// <summary>
        /// Открыть вкладку изнутри другой - как клик по её ярлыку: намерение,
        /// переключает Update. Звать из Update вкладки: переключение - в
        /// следующем кадре, как и после клика.
        /// </summary>
        internal void Show(NavigatorTab tab)
        {
            for (int index = 0; index < _tabs.Count; index++)
            {
                var group = _tabs[index] as TabGroup;
                if (_tabs[index] != tab && (group == null || !group.Select(tab)))
                {
                    continue;
                }
                if (index != _current)
                {
                    _pendingTab = index;
                }
                return;
            }
        }

        private void Awake()
        {
            if (_instance != null)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            SupportLink.CountLaunch();
            RatingPrompt.Reserve();
            ContentTop = TitleBarHeight + TabStripHeight + 13f;

            foreach (NavigatorTab tab in _tabs)
            {
                tab.Host = this;
            }

            GameEvents.onGUIApplicationLauncherReady.Add(AddButton);
            GameEvents.onGUIApplicationLauncherDestroyed.Add(RemoveButton);
            GameEvents.onGameSceneLoadRequested.Add(OnSceneChange);
            GameEvents.onLevelWasLoadedGUIReady.Add(OnSceneReady);
            TourFilter.Attach();
            TourPatch.Apply();
            NavballPatch.Apply();

            Debug.Log(Tag + " загружен, " + BuildStamp());

            // 2026-12-15: отладка живёт до конца запуска игры. Настройка общая для всех сохранений и переживает
            // перезапуск, поэтому её забывали включённой после поиска ошибки (журнал рос, игра тормозила).
            // 2026-12-11 для этого было окно-напоминание; теперь отладку при запуске просто выключают, без окон.
            if (DebugMode.On)
            {
                DebugMode.On = false;
                Debug.Log(Tag + " отладка была включена в прошлый раз: выключена при запуске игры");
            }

            StartCoroutine(WarnIfDebug());
        }

        /// <summary>
        /// Напоминание об отладке, включённой самим игроком (2026-12-11, <see cref="DebugWarning"/>): раз в 5
        /// секунд смотрим, не продержалась ли она 15 минут. Диалогу нужен готовый интерфейс, а в Awake главного
        /// меню его ещё нет, поэтому первый вызов - через пару секунд.
        /// </summary>
        private System.Collections.IEnumerator WarnIfDebug()
        {
            yield return new WaitForSecondsRealtime(2f);
            while (true)
            {
                DebugWarning.Tick();
                yield return new WaitForSecondsRealtime(5f);
            }
        }

        /// <summary>
        /// Версия с коммитом (её вшивает .NET SDK: «0.1.0+7666c1e…») и время
        /// файла DLL. По этой строке видно, свежая ли сборка загружена.
        /// <para>
        /// Таблица хэшей сборок в начале KSP.log для этого не годится: это кэш
        /// ModuleManager («Loading from Cache»), и после пересборки он
        /// показывает прежний хэш. Однажды это уже сбило с толку.
        /// </para>
        /// </summary>
        private static string BuildStamp()
        {
            Assembly assembly = typeof(KerbNavigatorLauncher).Assembly;
            var info = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(
                assembly, typeof(AssemblyInformationalVersionAttribute));
            string version = info != null ? info.InformationalVersion : assembly.GetName().Version.ToString();

            try
            {
                if (!string.IsNullOrEmpty(assembly.Location))
                {
                    return "версия " + version + ", файл от "
                           + File.GetLastWriteTime(assembly.Location).ToString("yyyy-MM-dd HH:mm:ss",
                               CultureInfo.InvariantCulture);
                }
            }
            catch (Exception)
            {
                // Время файла - подсказка, а не условие загрузки.
            }
            return "версия " + version;
        }

        private void OnDestroy()
        {
            GameEvents.onGUIApplicationLauncherReady.Remove(AddButton);
            GameEvents.onGUIApplicationLauncherDestroyed.Remove(RemoveButton);
            GameEvents.onGameSceneLoadRequested.Remove(OnSceneChange);
            GameEvents.onLevelWasLoadedGUIReady.Remove(OnSceneReady);
            // Фильтр общий: двойник, убитый в Awake, не должен снять его подписки.
            if (_instance == this)
            {
                TourFilter.Detach();
            }
            RemoveButton();
            Unlock();
        }

        /// <summary>
        /// Новая сцена загружена, её интерфейс готов. Заставка загрузки при этом
        /// ещё на экране: окно вернётся, когда игра её погасит, - см.
        /// <see cref="Loading"/>. Игра шлёт это событие для любой сцены, так
        /// что флаг не залипнет.
        /// </summary>
        private void OnSceneReady(GameScenes scene)
        {
            _sceneLoading = false;
        }

        /// <summary>
        /// Смена сцены. Окно переживает её открытым - после перехода к
        /// аппарату список под рукой, - но на заставке загрузки его нет, а уход
        /// в главное меню закрывает окно: кнопки там нет, а окно рисует наш
        /// OnGUI, и он об этом не знает.
        /// <para>
        /// Вкладке, недоступной в новой сцене (список аппаратов в редакторе),
        /// окно не показывается: Update переключит на первую доступную.
        /// </para>
        /// </summary>
        private void OnSceneChange(GameScenes scene)
        {
            foreach (NavigatorTab tab in _tabs)
            {
                tab.OnSceneChange(scene);
            }

            // Снимок - сразу: смену сцены мог начать наш же Update (переход к
            // аппарату), а OnGUI этого кадра идёт после него.
            _sceneLoading = true;
            _loadingNow = true;
            _langPickerOpen = false;
            _settings.Close();
            _ai.Reset();
            Unlock();

            if (!SceneAllowed(scene))
            {
                CloseFromWindow();
            }
        }

        /// <summary>
        /// Сцены, где окно живёт. Карта - не отдельная сцена, а режим полёта,
        /// поэтому её здесь нет: она входит во <c>FLIGHT</c>. Редактор -
        /// ради Kerb Path Finder: главный его сценарий - ангар.
        /// </summary>
        private static bool SceneAllowed(GameScenes scene)
        {
            return scene == GameScenes.SPACECENTER
                   || scene == GameScenes.FLIGHT
                   || scene == GameScenes.TRACKSTATION
                   || scene == GameScenes.EDITOR;
        }

        // -------------------------------------------------------------------
        // Кнопка
        // -------------------------------------------------------------------

        private void AddButton()
        {
            if (_button != null || ApplicationLauncher.Instance == null)
            {
                return;
            }

            // Перечислено явно, а не ALWAYS: ALWAYS включает и главное меню, а
            // там игра не загружена и окну делать нечего.
            const ApplicationLauncher.AppScenes scenes =
                ApplicationLauncher.AppScenes.SPACECENTER
                | ApplicationLauncher.AppScenes.FLIGHT
                | ApplicationLauncher.AppScenes.MAPVIEW
                | ApplicationLauncher.AppScenes.VAB
                | ApplicationLauncher.AppScenes.SPH
                | ApplicationLauncher.AppScenes.TRACKSTATION;

            _button = ApplicationLauncher.Instance.AddModApplication(
                OpenWindow, CloseWindow,
                null, null, null, null,
                scenes,
                Icon());

            // Панель пересоздаётся в каждой сцене, а окно переживает переход
            // открытым. Без этого кнопка новой сцены стояла бы выключенной при
            // открытом окне, и первый клик по ней ничего бы не делал.
            if (_windowOpen)
            {
                _button.SetTrue(false);
            }

            // Панель кнопок появляется только в загруженной сцене - запасной
            // знак на случай, если OnSceneReady почему-то не пришёл. Заставка
            // к этому времени ещё может висеть, её смотрит Loading.
            _sceneLoading = false;
        }

        private void RemoveButton()
        {
            if (_button == null || ApplicationLauncher.Instance == null)
            {
                return;
            }

            ApplicationLauncher.Instance.RemoveModApplication(_button);
            _button = null;
        }

        /// <summary>
        /// Идёт загрузка, окна нет. От запроса смены сцены до готовности новой;
        /// потом - пока на экране заставка загрузки (<see cref="LoadingMask"/>):
        /// игра гасит её намного позже, в полёте - когда активное судно уже
        /// распаковано. В полёте - ещё и пока FlightGlobals не готов: активное
        /// судно не назначено, и список аппаратов собрался бы из полузагруженных.
        /// </summary>
        private bool Loading
        {
            get
            {
                return _sceneLoading || LoadingMask.Shown
                       || (HighLogic.LoadedSceneIsFlight && !FlightGlobals.ready);
            }
        }

        /// <summary>
        /// Вызывается панелью кнопок из её собственной обработки ввода, а не из
        /// OnGUI, поэтому вкладка может пересобрать своё сразу.
        /// </summary>
        private void OpenWindow()
        {
            // 2026-12-17: окно оценки (RatingPrompt) приходит только когда новостей нет. 2026-12-15: первый раз после смены версии сначала окно «Что нового», и только после его кнопки
            // «Закрыть» - окно плагина. Кнопка на панели пока остаётся нажатой.
            if (RatingPrompt.Pending)
            {
                RatingPrompt.Run(delegate(int score)
                {
                    if (_button != null)
                    {
                        _button.SetTrue(false);
                    }
                    OpenWindowNow();
                    // После открытия: закрытое окно страницу бы сбросило.
                    if (score > 0)
                    {
                        _settings.ShowReview(score);
                    }
                });
                return;
            }

            if (StartNotices.Pending)
            {
                StartNotices.Run(delegate
                {
                    if (_button != null)
                    {
                        _button.SetTrue(false);
                    }
                    OpenWindowNow();
                });
                return;
            }

            OpenWindowNow();
        }

        private void OpenWindowNow()
        {
            // Вкладка выбирается до открытия: в ангаре список аппаратов
            // недоступен, и показ ему не нужен даже на мгновение.
            EnsureTabAvailable();
            PlaceWindow();
            _windowOpen = true;
            _tabs[_current].OnShow(true);
        }

        private void CloseWindow()
        {
            if (_windowOpen)
            {
                _tabs[_current].OnHide();
            }
            _windowOpen = false;
            _ai.Close();
            _langPickerOpen = false;
            _settings.Close();
            _settings.ClearFeedback();
            RelicLink.LeaveWindow();
            Unlock();
        }

        /// <summary>Закрытие изнутри окна: кнопку на панели тоже надо погасить.</summary>
        private void CloseFromWindow()
        {
            if (_button != null)
            {
                // Вызовет CloseWindow через обработчик выключения кнопки.
                _button.SetFalse();
            }
            else
            {
                CloseWindow();
            }
        }

        /// <summary>
        /// Первое открытие - на месте из настроек (прежде всегда справа сверху). Дальше окно остаётся там, куда его
        /// утащили, хоть за краем экрана, - лишь бы заголовок был под рукой (<see cref="KeepReachable"/>):
        /// разрешение между открытиями могло смениться.
        /// </summary>
        private void PlaceWindow()
        {
            if (!_rectInitialised)
            {
                _windowRect = new Rect(0f, 0f, WindowWidth, _tabs[_current].Height + TabStripHeight);
                _rectInitialised = true;
                MoveToPlace();
            }

            KeepReachable();
        }

        /// <summary>Место из настроек (<see cref="SettingsMenu.WindowPlace"/>), одно для обоих окон.</summary>
        private static WindowPlace Place()
        {
            return SettingsMenu.WindowPlace;
        }

        private void MoveToPlace()
        {
            _place = Place();
            _dragged = false;
            _parkedBelow = false;
            _anchor = Spot(_place, WindowWidth, 0f);
            _anchorScene = HighLogic.LoadedScene;
            _windowRect.position = Spot(_place, WindowWidth, _windowRect.height);
        }

        /// <summary>
        /// Не пора ли переставить окно, которое не таскали: сменилась сцена, экран или отступы (окно живёт между
        /// сценами и после ангара оставалось на тамошнем месте). Высота окна сюда не входит: от неё верх не прыгает
        /// при смене вкладки.
        /// </summary>
        private bool PlaceMoved()
        {
            return _anchorScene != HighLogic.LoadedScene || _anchor != Spot(_place, WindowWidth, 0f);
        }

        /// <summary>
        /// Угол окна по выбранному месту, так, чтобы не лечь на кнопки игры (<see cref="WindowPlaces.Margins"/>).
        /// <c>IsPositionedAtTop</c> у панели кнопок - это колонка справа, как в полёте (игра при нём зовёт
        /// <c>SpawnVertical</c>), а не полоса сверху: прежде читалось наоборот.
        /// </summary>
        private static Vector2 Spot(WindowPlace place, float width, float height)
        {
            bool column = ApplicationLauncher.Instance != null
                ? ApplicationLauncher.Instance.IsPositionedAtTop
                : HighLogic.LoadedSceneIsFlight;
            GameScreen screen = HighLogic.LoadedSceneIsFlight ? GameScreen.Flight
                : HighLogic.LoadedSceneIsEditor ? GameScreen.Editor
                : HighLogic.LoadedScene == GameScenes.TRACKSTATION ? GameScreen.Tracking
                : GameScreen.Other;
            ScreenMargins margins = WindowPlaces.Margins(screen, column, GameSettings.UI_SCALE, GameSettings.UI_SCALE_APPS,
                GameSettings.UI_SCALE_STAGINGSTACK);
            double x;
            double y;
            WindowPlaces.Spot(place, Screen.width, Screen.height, width, height, margins, out x, out y);
            return new Vector2((float)x, (float)y);
        }

        /// <summary>
        /// Окно можно утащить за край экрана (2026-10-30, просьба автора:
        /// отпущенное за краем, оно возвращалось к краю), но заголовок остаётся
        /// под рукой - иначе окно не вернуть. По горизонтали на экране не меньше
        /// <see cref="Grip"/> пикселей заголовка, за которые можно взять: у
        /// правого края - начало заголовка с названием, у левого - полоса перед
        /// кнопками. По вертикали заголовок весь на экране: выше верхнего края
        /// его было бы не достать. Выросшее окно поднимается, чтобы низ остался
        /// на экране (2026-10-29), - если низ не утащили за край нарочно
        /// (<see cref="_parkedBelow"/>).
        /// </summary>
        private void KeepReachable()
        {
            KeepReachable(ref _windowRect, Grip + HeaderButtonsWidth, _parkedBelow);
        }

        /// <param name="grip">Сколько окна от левого края нужно, чтобы взять его за заголовок.</param>
        private static void KeepReachable(ref Rect rect, float grip, bool parkedBelow)
        {
            rect.x = Mathf.Clamp(rect.x, Mathf.Min(0f, grip - rect.width), Screen.width - Grip);
            float lowest = Screen.height - TitleBarHeight;
            if (!parkedBelow)
            {
                lowest = Mathf.Min(lowest, Screen.height - rect.height);
            }
            rect.y = Mathf.Clamp(rect.y, 0f, Mathf.Max(0f, lowest));
        }

        private Texture2D Icon()
        {
            _iconKind = IconKind;
            if (_icons[_iconKind] == null)
            {
                _icons[_iconKind] = ModIcon.Create((_iconKind & 1) != 0, (_iconKind & 2) != 0);
            }
            return _icons[_iconKind];
        }

        /// <summary>Чьи кнопки убраны с панели и нарисованы на нашей: 1 - Игни, 2 - KerbRelic, 3 - обе.</summary>
        private static int IconKind
        {
            get { return (IgniLink.ReplacesWindow ? 1 : 0) | (RelicReplaced ? 2 : 0); }
        }

        private static bool RelicReplaced
        {
            get { return RelicLink.ReplacesWindow; }
        }

        /// <summary>
        /// Значок с чужим модом - только пока кнопки этого мода на панели нет (просьба автора 2026-12-23): иначе он на ней
        /// нарисован дважды. Настройку меняют на ходу, поэтому проверка раз в полсекунды, как у самого Игни.
        /// </summary>
        private void UpdateIcon()
        {
            if (_button == null || Time.unscaledTime < _nextIconCheck)
            {
                return;
            }
            _nextIconCheck = Time.unscaledTime + 0.5f;
            if (IconKind != _iconKind)
            {
                _button.SetTexture(Icon());
            }
        }

        // -------------------------------------------------------------------
        // Состояние: всё меняется здесь
        // -------------------------------------------------------------------

        private void Update()
        {
            _loadingNow = Loading;
            UpdateIcon();

            // Закрытие - первым: что бы ещё ни нажали в том же кадре, окна уже нет.
            if (_pendingClose)
            {
                _pendingClose = false;
                _pendingTab = -1;
                CloseFromWindow();
            }

            if (_pendingTab >= 0)
            {
                _ai.Request(false);
                _settings.Request(false);
                SwitchTo(_pendingTab);
                _pendingTab = -1;
            }

            if (_windowOpen && SceneAllowed(HighLogic.LoadedScene))
            {
                EnsureTabAvailable();
            }

            // После переключения вкладки: клик по ярлыку закрывает панель ИИ.
            try
            {
                _ai.Update(_windowOpen && !_loadingNow);
            }
            catch (Exception e)
            {
                ReportError("ИИ", e);
            }

            // Каждой вкладке, а не только открытой: у них есть фоновая работа -
            // журнал посадок, расход Δv, снятие значков центра отслеживания.
            foreach (NavigatorTab tab in _tabs)
            {
                try
                {
                    tab.Update();
                }
                catch (Exception e)
                {
                    // Упавшая вкладка не должна останавливать остальные:
                    // каждый кадр они независимы.
                    ReportError(tab.Title, e);
                }
            }

            // Не вкладка, а правило карьеры - и при закрытом окне тоже.
            // Каждое под своим именем: общий перехват подписывал любую из этих ошибок «фильтр туров» (2026-12-16).
            string step = "настройки";
            try
            {
                _settings.Update();
                step = "ссылка поддержки";
                SupportLink.Update();
                IgniOffer.Update();
                step = "фильтр туров";
                TourFilter.Update();
                // Панель SAS игры с пустым списком режимов выключает SAS, и автопилоты стоят (SasModes, 2026-12-08).
                step = "панель SAS";
                SasPanel.Update();
            }
            catch (Exception e)
            {
                ReportError(step, e);
            }
        }

        private readonly LogThrottle _errors = new LogThrottle();

        /// <summary>Ошибка из <c>Update</c>: повторяется каждый кадр, поэтому пишется не чаще раза в минуту.</summary>
        internal void ReportError(string source, Exception e)
        {
            int skipped;
            if (_errors.Allow(source + " " + e.GetType().Name, Time.realtimeSinceStartup, out skipped))
            {
                Debug.LogError(Tag + " " + source + ": " + (skipped > 0 ? "(повторов без записи: " + skipped + ") " : "") + e);
            }
        }

        private void FixedUpdate()
        {
            foreach (NavigatorTab tab in _tabs)
            {
                tab.FixedUpdate();
            }
        }

        private void SwitchTo(int index)
        {
            if (index == _current || index < 0 || index >= _tabs.Count || !Open(_tabs[index]))
            {
                return;
            }

            if (_windowOpen)
            {
                _tabs[_current].OnHide();
            }
            _current = index;
            if (_windowOpen)
            {
                _tabs[_current].OnShow(false);
            }
        }

        /// <summary>Можно ли сейчас открыть вкладку: ярлык есть, и в этой сцене она работает.</summary>
        private static bool Open(NavigatorTab tab)
        {
            return tab.Listed && tab.AvailableIn(HighLogic.LoadedScene);
        }

        /// <summary>
        /// Открытая вкладка недоступна в этой сцене - например, список
        /// аппаратов в редакторе. Тогда на экране первая доступная.
        /// </summary>
        private void EnsureTabAvailable()
        {
            if (Open(_tabs[_current]))
            {
                return;
            }

            for (int i = 0; i < _tabs.Count; i++)
            {
                if (Open(_tabs[i]))
                {
                    SwitchTo(i);
                    return;
                }
            }
        }

        // -------------------------------------------------------------------
        // Окно: только читает состояние
        // -------------------------------------------------------------------

        private void OnGUI()
        {
            if (!_windowOpen || !SceneAllowed(HighLogic.LoadedScene))
            {
                return;
            }

            // На заставке загрузки и пока открыт диалог игры, вызванный
            // вкладкой, окна нет вовсе, а его блокировка ввода снята.
            if (_loadingNow || WindowHidden())
            {
                Unlock();
                return;
            }

            if (_styles == null || _styles.IsStale)
            {
                _styles = new WindowStyles();
            }

            // Метки поверх игры - до окон, чтобы окна ложились сверху (2026-11-06, точки ровера на карте).
            if (_tabs[_current].AvailableIn(HighLogic.LoadedScene))
            {
                _tabs[_current].DrawOverlay();
            }

            // Автопилот ведёт манёвр: вместо основного окна - компактное (2026-11-03).
            if (CompactTab() != null)
            {
                DrawCompactWindow();
                return;
            }
            _compactOn = false;

            NavigatorTab tab = _tabs[_current];

            // Высота задаётся здесь, а не внутри отрисовки: справке Kerb Path
            // Finder нужен полный экран, маршруту - ровно столько, сколько
            // заняли шаги. Ширина - одна на все вкладки.
            _windowRect.width = WindowWidth;
            _windowRect.height = Mathf.Min(((_ai.Open ? AiPanel.Height : _settings.Open ? SettingsMenu.Height : tab.Height)) + TabStripHeight, Screen.height - 2f * ScreenMargin);

            // Выбранное в настройках место (2026-12-10). Сменили - окно переезжает сразу. В нижних углах низ
            // держится у края и после смены вкладки; в остальных местах верх не двигается, чтобы ярлыки не
            // прыгали под курсором.
            if (_place != Place() || (!_dragged && (WindowPlaces.AtBottom(_place) || PlaceMoved())))
            {
                MoveToPlace();
            }

            // Высота меняется - со вкладкой, с числом шагов маршрута, - и низ
            // не должен уезжать за край экрана: тогда окно поднимается
            // (2026-10-29). Раньше место поправлялось только при открытии.
            // Утащенное за край так и остаётся, с заголовком на экране (2026-10-30).
            KeepReachable();

            // Праздничный колпак (2026-12-30) торчит за край окна, а окно всё за своим краем обрезает: поэтому это
            // второе окно, без фона, всегда над основным.
            bool hat = HolidayHat.Shows(DateTime.Now) && !SettingsMenu.HatHidden;
            var hatArea = new Rect(_windowRect.position + SantaHat.Offset, new Vector2(SantaHat.Width, SantaHat.Height));
            bool overWindow = _windowRect.Contains(MouseGui()) || (hat && hatArea.Contains(MouseGui()));

            // Глубина решает, кто получит клик, когда окна разных модов
            // перекрываются. Рисуется сверху тот, чей OnGUI вызвали позже, а
            // клик достаётся тому, чей OnGUI вызвали раньше, и порядок между
            // модами произвольный. Глубина разрывает эту связь: Unity
            // сортирует по ней и отрисовку, и доставку событий. Занижаем
            // только пока курсор над окном - иначе мы бы навсегда встали
            // поверх всех чужих окон.
            GUI.depth = overWindow ? -100 : 0;
            if (overWindow)
            {
                GUI.BringWindowToFront(_windowId);
            }

            // Заголовок передаётся пустым и рисуется вручную в DrawWindow:
            // через стиль окна его положение управляется плохо. Размеров в
            // параметрах нет: прямоугольник задаёт размер, а содержимое,
            // которому мало места, раздвигает окно, а не обрезается.
            Vector2 placed = _windowRect.position;
            _windowRect = GUILayout.Window(_windowId, _windowRect, DrawWindow,
                string.Empty, _styles.Window);

            // Сдвинуть окно может только перетаскивание за заголовок: им и
            // решается, оставлен ли низ за нижним краем нарочно.
            if (_windowRect.position != placed)
            {
                _parkedBelow = _windowRect.yMax > Screen.height;
                _dragged = true;
            }

            if (hat)
            {
                DrawHat(overWindow);
            }

            // Поле числа под фокусом (2026-10-29, Kerb Maneuvers) - клавиши его,
            // где бы ни был курсор: иначе цифры и пробел ушли бы в игру -
            // группы действий, ступень. Клик мимо окна снимает с поля фокус.
            bool typing = _ai.Open ? _ai.Typing : _settings.Open ? _settings.Typing : tab.Typing;
            Event e = Event.current;
            if (typing && e.type == EventType.MouseDown && !_windowRect.Contains(e.mousePosition))
            {
                GUIUtility.keyboardControl = 0;
                typing = false;
            }

            // Блокировка штатного ввода: иначе клик по окну проваливается в
            // игру - в центре управления открывает здание, в ангаре ставит
            // деталь, в полёте крутит камеру. Прямоугольник берётся после
            // отрисовки: окно могли утащить мышью.
            HoldInput(_windowRect.Contains(MouseGui()) || (hat && hatArea.Contains(MouseGui())) || typing);
            Shield(_windowRect);
        }

        /// <summary>
        /// Колпак на углу окна. За него тоже можно таскать: он накрывает часть заголовка, и иначе взявшийся там
        /// не сдвинул бы ничего.
        /// </summary>
        private void DrawHat(bool overWindow)
        {
            int id = CompactId + 1;
            Vector2 at = _windowRect.position + SantaHat.Offset;
            Rect shown = GUI.Window(id, new Rect(at.x, at.y, SantaHat.Width, SantaHat.Height), DrawHatContent,
                GUIContent.none, GUIStyle.none);
            if (overWindow)
            {
                GUI.BringWindowToFront(id);
            }
            if (shown.position != at)
            {
                _windowRect.position += shown.position - at;
                _parkedBelow = _windowRect.yMax > Screen.height;
                _dragged = true;
            }
        }

        private static void DrawHatContent(int id)
        {
            GUI.DrawTexture(new Rect(0f, 0f, SantaHat.Width, SantaHat.Height), SantaHat.Texture);
            GUI.DragWindow();
        }

        private void HoldInput(bool hovering)
        {
            if (hovering && !_inputLocked)
            {
                InputLockManager.SetControlLock(ControlTypes.All, LockId);
                _inputLocked = true;
            }
            else if (!hovering && _inputLocked)
            {
                Unlock();
            }
        }

        private bool WindowHidden()
        {
            if (_settings.HidesWindow)
            {
                return true;
            }
            foreach (NavigatorTab tab in _tabs)
            {
                if (tab.HidesWindow)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Вкладка, которой нужно компактное окно; <c>null</c> - на экране основное.</summary>
        private NavigatorTab CompactTab()
        {
            foreach (NavigatorTab tab in _tabs)
            {
                if (tab.Compact)
                {
                    return tab;
                }
            }
            return null;
        }

        /// <summary>
        /// Компактное окно автопилота (2026-11-03, просьба автора). Первый раз - у правого
        /// верхнего угла основного, дальше там, куда утащили. Правила места, глубины и
        /// блокировки ввода - те же, что у основного окна.
        /// <para>
        /// Высоту окно берёт по содержимому: строка хода меняет число строк. Для этого
        /// в раскладке прямоугольник задаётся нулевой высоты, а настоящая приходит только
        /// в следующих событиях. Запомнить ноль нельзя: курсор каждый кадр оказывался бы
        /// то над окном, то вне его, и блокировка ввода мигала бы.
        /// </para>
        /// <para>
        /// Место, наоборот, берётся при любом событии (2026-11-03, автор: окно «приклеено»).
        /// Сдвиг от перетаскивания игра отдаёт при следующем вызове окна, а это раскладка:
        /// пока из раскладки не брали ничего, сдвиг терялся, и окно возвращалось на прежнее
        /// место, сколько его ни тащи. Вне раскладки просим настоящую высоту, иначе за каждым
        /// шагом перетаскивания шёл бы кадр с нулевой.
        /// </para>
        /// </summary>
        private void DrawCompactWindow()
        {
            if (!_compactOn)
            {
                // Поле основного окна могло остаться под фокусом. Каждый кадр снимать
                // нельзя: у чужого окна рядом могут набирать текст.
                _compactOn = true;
                GUIUtility.keyboardControl = 0;
            }
            if (!_compactPlaced || _compactPlace != Place())
            {
                _compactPlaced = true;
                _compactPlace = Place();
                _compactDragged = false;
                _compactParkedBelow = false;
                _compactRect.width = CompactWidth;
            }
            if (_compactDragged)
            {
                KeepReachable(ref _compactRect, Grip, _compactParkedBelow);
            }
            else
            {
                // Высота меняется со строкой хода: пока окно не утащили, оно держится у выбранного места.
                _compactRect.position = Spot(_compactPlace, CompactWidth, _compactRect.height);
            }

            bool overWindow = _compactRect.Contains(MouseGui());
            GUI.depth = overWindow ? -100 : 0;
            if (overWindow)
            {
                GUI.BringWindowToFront(CompactId);
            }

            Vector2 placed = _compactRect.position;
            bool layout = Event.current.type == EventType.Layout;
            var asked = new Rect(placed.x, placed.y, CompactWidth, layout ? 0f : _compactRect.height);
            Rect shown = GUILayout.Window(CompactId, asked, DrawCompact, string.Empty, _styles.Window);
            _compactRect.position = shown.position;
            if (!layout)
            {
                _compactRect.size = shown.size;
            }
            if (_compactRect.position != placed)
            {
                _compactParkedBelow = _compactRect.yMax > Screen.height;
                _compactDragged = true;
            }

            HoldInput(_compactRect.Contains(MouseGui()));
            Shield(_compactRect);
        }

        private void DrawCompact(int id)
        {
            NavigatorTab tab = CompactTab();
            if (tab != null)
            {
                RectOffset pad = _styles.Window.padding;
                tab.DrawCompact(CompactWidth - pad.left - pad.right, _styles);
            }

            // За любое свободное место: строк, которые можно задеть, здесь нет, а кнопки
            // нарисованы раньше и свой клик забирают сами.
            GUI.DragWindow();
        }

        /// <summary>Курсор в координатах IMGUI: у них ось Y направлена вниз.</summary>
        private static Vector2 MouseGui()
        {
            return new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
        }

        private void Unlock()
        {
            if (!_inputLocked)
            {
                return;
            }
            InputLockManager.RemoveControlLock(LockId);
            _inputLocked = false;
        }

        private void DrawWindow(int id)
        {
            Event e = Event.current;
            NavigatorTab tab = _tabs[_current];

            // Меню языков открыто - клик забирает оно, где бы он ни был: по
            // пункту - выбор, мимо - закрытие. Раньше всех остальных: в IMGUI
            // клик достаётся тому, кто нарисован РАНЬШЕ, а меню рисуется
            // последним, поверх содержимого. Так было в KerbPathFinder, и клик
            // по языку уходил в список тел под меню.
            if (_langPickerOpen && e.type == EventType.MouseDown)
            {
                int picked = PickerItemAt(e.mousePosition);
                if (picked >= 0)
                {
                    ModLanguage.Current = (Lang)picked;
                }
                _langPickerOpen = false;
                e.Use();
            }

            GUILayout.Label("Kerb.Navigator", _styles.WindowTitle);

            // Кнопки заголовка - пустые, глиф отдельной надписью поверх: у кнопки
            // скина свои отступы. Крестик - картинкой (CrossIcon).
            var closeRect = new Rect(_windowRect.width - 36f, 10f, 26f, 26f);
            if (GUI.Button(closeRect, GUIContent.none, _styles.CloseButton))
            {
                _pendingClose = true;
            }
            GUI.DrawTexture(new Rect(closeRect.center.x - CrossIcon.Size / 2f, closeRect.center.y - CrossIcon.Size / 2f,
                CrossIcon.Size, CrossIcon.Size), CrossIcon.Texture);

            // Справка - у той вкладки, что её написала. Место под неё
            // держится и без неё: кнопка языка не прыгает при переключении.
            if (!_settings.Open && (tab.HasHelp || _ai.Open))
            {
                var helpRect = new Rect(_windowRect.width - 68f, 10f, 26f, 26f);
                if (GUI.Button(helpRect, GUIContent.none, _styles.CloseButton))
                {
                    // При открытой панели ИИ «?» - её справка, а не вкладки (2026-12-10).
                    if (_ai.Open)
                    {
                        _ai.HelpOpen = !_ai.HelpOpen;
                    }
                    else
                    {
                        tab.HelpOpen = !tab.HelpOpen;
                    }
                }
                GUI.Label(helpRect, (_ai.Open ? _ai.HelpOpen : tab.HelpOpen) ? "←" : "?", _styles.CloseGlyph);
            }

            // Язык - один на всё окно. Игра знает девять языков, польского
            // среди них нет, поэтому автоопределения недостаточно.
            var langRect = new Rect(_windowRect.width - 112f, 10f, 44f, 26f);
            if (GUI.Button(langRect, GUIContent.none, _styles.CloseButton))
            {
                _langPickerOpen = true;
            }
            GUI.Label(langRect, ModLanguage.ShortName, LanguageGlyph());

            // Шестерёнка - панель настроек (2026-10-30), левее всех: язык, «?» и
            // крестик остались на своих местах.
            var gearRect = new Rect(_windowRect.width - 144f, 10f, 26f, 26f);
            if (GUI.Button(gearRect, GUIContent.none, _styles.CloseButton))
            {
                _settings.Request(!_settings.Open);
                _ai.Request(false);
            }
            if (_settings.Open)
            {
                GUI.Label(gearRect, "←", _styles.CloseGlyph);
            }
            else
            {
                GUI.DrawTexture(new Rect(gearRect.center.x - GearIcon.Size / 2f, gearRect.center.y - GearIcon.Size / 2f,
                    GearIcon.Size, GearIcon.Size), GearIcon.Texture);
            }

            // ИИ - левее всех (2026-12-10): остальные кнопки остались на местах.
            var aiRect = new Rect(_windowRect.width - HeaderButtonsWidth, 10f, 28f, 26f);
            if (GUI.Button(aiRect, GUIContent.none, _styles.CloseButton))
            {
                _ai.Request(!_ai.Open);
                _settings.Request(false);
            }
            GUI.Label(aiRect, _ai.Open ? "←" : AiStrings.Short, AiGlyph());

            // Пока меню языков открыто, всё под ним бледное и не нажимается.
            GUI.enabled = !_langPickerOpen;

            DrawHeaderNote(aiRect.x);

            DrawTabStrip();
            _styles.DrawSeparator();
            if (e.type == EventType.Repaint)
            {
                ContentTop = GUILayoutUtility.GetLastRect().yMax;
            }

            if (_ai.Open)
            {
                _ai.Draw(_styles, this);
            }
            else if (_settings.Open)
            {
                _settings.Draw(_styles, this);
            }
            else
            {
                tab.Draw();
            }

            GUI.enabled = true;
            DrawLanguagePicker();

            GUI.DragWindow(new Rect(0f, 0f, _windowRect.width, TitleBarHeight));
        }

        /// <summary>
        /// Строка вкладки в заголовке - между названием окна и кнопками:
        /// таймер ближайшего пускового окна. Пишет первая вкладка, у которой
        /// строка есть.
        /// <para>
        /// Просто надпись, а не кнопка (решено 2026-10-26): кнопка забирала
        /// клик, и окно таскалось только за слово «Kerb Navigator». Надпись клик
        /// пропускает, и за заголовок можно взять везде, кроме кнопок справа.
        /// </para>
        /// </summary>
        /// <param name="right">Левый край первой кнопки заголовка - дальше строке нельзя.</param>
        private void DrawHeaderNote(float right)
        {
            foreach (NavigatorTab tab in _tabs)
            {
                string note = tab.HeaderNote;
                if (string.IsNullOrEmpty(note))
                {
                    continue;
                }

                float left = _styles.Window.padding.left
                             + _styles.WindowTitle.CalcSize(new GUIContent("Kerb.Navigator")).x + 12f;
                var rect = new Rect(left, 10f, right - 8f - left, 26f);
                if (rect.width > 40f)
                {
                    GUIStyle style = tab.HeaderNoteLit ? _styles.TitleNoteLit : _styles.TitleNote;
                    string contracts = tab.HeaderNoteContracts;
                    if (contracts == null)
                    {
                        GUI.Label(rect, note, style);
                    }
                    else
                    {
                        DrawHeaderContracts(rect, note, style, contracts);
                    }
                }
                return;
            }
        }

        /// <summary>
        /// Строка заголовка со значком контрактов: вместе они стоят посередине, а когда места мало, обрезается
        /// строка, значок остаётся. Не кнопка, как и сама строка: за заголовок таскают окно.
        /// </summary>
        private void DrawHeaderContracts(Rect rect, string note, GUIStyle style, string contracts)
        {
            const float gap = 8f;
            const float numberGap = 3f;
            float number = _styles.TipLabel.CalcSize(new GUIContent(contracts)).x;
            float badge = ContractIcon.Size + numberGap + number;
            float text = Mathf.Max(0f, Mathf.Min(style.CalcSize(new GUIContent(note)).x, rect.width - gap - badge));
            float x = rect.x + Mathf.Max(0f, (rect.width - text - gap - badge) / 2f);

            GUI.Label(new Rect(x, rect.y, text, rect.height), note, style);
            x += text + gap;
            GUI.DrawTexture(new Rect(x, rect.y + (rect.height - ContractIcon.Size) / 2f, ContractIcon.Size,
                ContractIcon.Size), ContractIcon.Normal);
            GUI.Label(new Rect(x + ContractIcon.Size + numberGap, rect.y, number, rect.height), contracts,
                _styles.TipLabel);
        }

        /// <summary>
        /// Ярлыки вкладок - по ширине названий: пять поровну не влезали,
        /// «Spacecrafts Finder» втрое длиннее «Atlas». Лишняя ширина
        /// делится поровну; не хватает - шрифт ярлыков мельче, пока не влезет.
        /// Недоступная в этой сцене вкладка бледная и не нажимается, но место
        /// своё держит: ярлыки не прыгают при входе в редактор.
        /// </summary>
        private void DrawTabStrip()
        {
            const float gap = 4f;
            float inner = _windowRect.width - _styles.Window.padding.left - _styles.Window.padding.right;
            _strip.Clear();
            foreach (NavigatorTab listed in _tabs)
            {
                if (listed.Listed)
                {
                    _strip.Add(listed);
                }
            }
            FitTabs(inner - gap * (_strip.Count - 1));

            GUILayout.BeginHorizontal(GUILayout.Height(TabHeight));
            bool was = GUI.enabled;
            for (int i = 0; i < _strip.Count; i++)
            {
                if (i > 0)
                {
                    GUILayout.Space(gap);
                }

                NavigatorTab tab = _strip[i];
                int index = _tabs.IndexOf(tab);
                GUI.enabled = was && tab.AvailableIn(HighLogic.LoadedScene);
                if (GUILayout.Button(tab.Title, index == _current ? _styles.TabActive : _styles.Tab,
                        GUILayout.Width(_tabWidths[i]), GUILayout.Height(TabHeight)))
                {
                    // Клик по ярлыку открытой вкладки закрывает панель ИИ и возвращает к ней.
                    _ai.Request(false);
                    _settings.Request(false);
                    if (index != _current)
                    {
                        _pendingTab = index;
                    }
                }
            }
            GUI.enabled = was;
            GUILayout.EndHorizontal();
        }

        /// <summary>
        /// Ширины ярлыков под <paramref name="available"/>. Меряется жирным
        /// начертанием - им пишется открытая вкладка, и ярлык не должен
        /// обрезаться, когда её открывают. Названия на языке окна (с 2026-12-17), поэтому
        /// при смене языка ширины пересчитываются.
        /// </summary>
        private void FitTabs(float available)
        {
            if (_tabWidths != null && _tabWidths.Length == _strip.Count && _tabStylesFor == _styles && _tabLangFor == ModLanguage.Current
                && Mathf.Approximately(_tabWidthsFor, available))
            {
                return;
            }

            _tabStylesFor = _styles;
            _tabWidthsFor = available;
            _tabLangFor = ModLanguage.Current;
            _tabWidths = new float[_strip.Count];

            for (int size = _styles.Tab.fontSize; ; size--)
            {
                _styles.Tab.fontSize = size;
                _styles.TabActive.fontSize = size;

                float needed = 0f;
                for (int i = 0; i < _strip.Count; i++)
                {
                    _tabWidths[i] = _styles.TabActive.CalcSize(new GUIContent(_strip[i].Title)).x;
                    needed += _tabWidths[i];
                }

                if (needed <= available || size <= MinTabFont)
                {
                    float extra = Mathf.Max(0f, (available - needed) / _strip.Count);
                    for (int i = 0; i < _strip.Count; i++)
                    {
                        _tabWidths[i] += extra;
                    }
                    return;
                }
            }
        }

        private const float PickerItemHeight = 28f;
        private const float PickerWidth = 170f;

        private Rect PickerRect()
        {
            return new Rect(_windowRect.width - PickerWidth - 12f, 42f,
                PickerWidth, ModLanguage.Names.Length * PickerItemHeight + 8f);
        }

        private Rect PickerItem(Rect list, int i)
        {
            return new Rect(list.x + 4f, list.y + 4f + i * PickerItemHeight,
                list.width - 8f, PickerItemHeight - 2f);
        }

        private int PickerItemAt(Vector2 point)
        {
            Rect list = PickerRect();
            for (int i = 0; i < ModLanguage.Names.Length; i++)
            {
                if (PickerItem(list, i).Contains(point))
                {
                    return i;
                }
            }
            return -1;
        }

        private GUIStyle _aiGlyph;
        private WindowStyles _aiGlyphOf;

        /// <summary>Подпись из двух букв: кегль глифов заголовка для неё велик.</summary>
        private GUIStyle AiGlyph()
        {
            if (_aiGlyph == null || _aiGlyphOf != _styles)
            {
                _aiGlyph = new GUIStyle(_styles.CloseGlyph);
                _aiGlyph.fontSize = 16;
                _aiGlyphOf = _styles;
            }
            return _aiGlyph;
        }

        private GUIStyle _languageGlyph;
        private WindowStyles _languageGlyphOf;

        /// <summary>
        /// Стиль подписи кнопки языка. Два иероглифа жирным кеглем 22 занимают все 44 пикселя кнопки, поэтому для них
        /// кегль меньше; латиница и кириллица - обычный <see cref="WindowStyles.CloseGlyph"/>. Копия стиля заводится один
        /// раз на набор стилей окна: новый <see cref="GUIStyle"/> каждый кадр - лишний мусор.
        /// </summary>
        private GUIStyle LanguageGlyph()
        {
            if (ModLanguage.Current != Lang.Japanese && ModLanguage.Current != Lang.Chinese)
            {
                return _styles.CloseGlyph;
            }
            if (_languageGlyph == null || _languageGlyphOf != _styles)
            {
                _languageGlyph = new GUIStyle(_styles.CloseGlyph);
                _languageGlyph.fontSize = 17;
                _languageGlyphOf = _styles;
            }
            return _languageGlyph;
        }

        /// <summary>
        /// Выпадающий список языков. Рисуется абсолютными координатами и
        /// ПОСЛЕДНИМ - поверх содержимого вкладки. Клики по нему разбирает
        /// начало DrawWindow, здесь только картинка.
        /// </summary>
        private void DrawLanguagePicker()
        {
            if (!_langPickerOpen || Event.current.type != EventType.Repaint)
            {
                return;
            }

            Rect list = PickerRect();
            GUI.Box(list, GUIContent.none, _styles.Panel);

            Vector2 mouse = Event.current.mousePosition;
            for (int i = 0; i < ModLanguage.Names.Length; i++)
            {
                Rect item = PickerItem(list, i);

                // Текущий язык подсвечен той же плашкой, что и выбранная
                // строка в списках, - связь читается без подписи.
                if (i == (int)ModLanguage.Current)
                {
                    _styles.RowActive.Draw(item, GUIContent.none, false, false, false, false);
                }
                else if (item.Contains(mouse))
                {
                    _styles.Row.Draw(item, GUIContent.none, false, false, false, false);
                }
                GUI.Label(item, ModLanguage.Names[i], _styles.ListItem);
            }
        }
    }
}
