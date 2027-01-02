using System.Collections.Generic;
using KerbNavigator.Atlas;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Launch;
using KerbNavigator.PathFinder.Export;
using KerbNavigator.Domain.PathFinder;
using KerbNavigator.PathFinder.Game;
using KerbNavigator.PathFinder.Ui;
using UnityEngine;

namespace KerbNavigator.PathFinder
{
    /// <summary>
    /// Вкладка Kerb Path Finder - планировщик Δv, бывший плагин KerbPathFinder.
    /// <para>
    /// Код окна перенесён как был. Кнопка, место окна, заголовок с крестиком,
    /// выбором языка и кнопкой справки, блокировка ввода - теперь у
    /// <see cref="KerbNavigatorLauncher"/>; здесь - содержимое и вся фоновая работа:
    /// журнал посадок, расход Δv, прогресс по маршруту. Она идёт при любой
    /// открытой вкладке и при закрытом окне, как шла при закрытом окне раньше.
    /// </para>
    /// <para>
    /// Доступна во всех сценах окна, включая ангар: главный сценарий - строишь
    /// ракету и сразу видишь, хватает ли ей на задуманную миссию.
    /// </para>
    /// </summary>
    internal sealed class PathFinderTab : NavigatorTab
    {
        private const string Tag = "[KerbNavigator]";

        /// <summary>
        /// Высота окна без списка шагов: заголовок, списки тел, итоги, - пока
        /// её не измерила первая отрисовка (<see cref="_frame"/>).
        /// </summary>
        private const float WindowChromeHeight = 540f;

        /// <summary>Ниже этого таблица шагов не ужимается и на маленьком экране: три строки - ещё таблица.</summary>
        private const float MinStepAreaHeight = 3f * StepRowHeight + 16f;

        /// <summary>Высота одной строки таблицы шагов.</summary>
        private const float StepRowHeight = 27f;

        /// <summary>
        /// Предел высоты списка шагов. Дальше появится прокрутка: маршрут
        /// туда-обратно через систему Sarnus даёт больше двадцати шагов, и
        /// окно во весь экран было бы неудобнее прокрутки.
        /// </summary>
        private const float MaxStepAreaHeight = 420f;

        /// <summary>Высота справки - почти весь экран: текста много, а окно и так поверх игры.</summary>
        private const float HelpHeight = 820f;

        /// <summary>Высота строки списка. Кружок и подпись выравниваются по ней.</summary>
        private const float RowHeight = 28f;

        /// <summary>Подпись под таблицей - по какому окну запуска посчитан перелёт.</summary>
        private const float WindowNoteHeight = 22f;

        /// <summary>Строка суммы выделенных этапов - с кнопкой «×», поэтому выше строки таблицы.</summary>
        private const float PickedSumHeight = 34f;

        private WindowStyles _styles;

        private KspBodySet _bodies;
        private List<BodyRow> _rows;
        private Vector2 _scrollFrom;
        private Vector2 _scrollTo;
        private int _fromIndex = -1;
        private int _toIndex = -1;
        /// <summary>
        /// Все четыре режима включены по умолчанию: показывается самый полный
        /// маршрут, и лишнее снимается. Обратный порядок хуже - из неполной
        /// таблицы не видно, чего в ней не хватает.
        /// <para>
        /// Это описание МАРШРУТА, а не положения корабля. Пройденные этапы из
        /// маршрута не выбрасываются - они помечаются, см.
        /// <see cref="_countProgress"/>.
        /// </para>
        /// </summary>
        private bool _ascent = true;

        /// <summary>Посадка на цели, а не выход на низкую орбиту.</summary>
        private bool _landing = true;

        private bool _aerobraking = true;

        /// <summary>
        /// Обратный путь. Возвращается туда же, откуда стартовали: был взлёт -
        /// будет и посадка, поэтому своей галочки на это не нужно.
        /// </summary>
        private bool _returnTrip = true;

        /// <summary>
        /// Учитывать пройденное. Включено: маршрут показан целиком, но этапы,
        /// которые корабль уже прошёл, помечены зелёным и в «Итого» не входят -
        /// видно, сколько осталось ОТСЮДА. Снять галочку - и «Итого» снова
        /// считает весь маршрут от старта до возврата.
        /// <para>
        /// Отдельная галочка, а не автоматика по ситуации корабля: у полного
        /// маршрута свой смысл, ради него плагин и задумывался - прикинуть в
        /// ангаре, сколько Δv закладывать в ракету.
        /// </para>
        /// <para>
        /// В ангаре и центре управления не действует и не показывается:
        /// проходить там нечего.
        /// </para>
        /// </summary>
        private bool _countProgress = true;

        /// <summary>
        /// Сколько первых шагов маршрута корабль уже выполнил. Считается
        /// каждый кадр в <see cref="Update"/>, потому что ситуация меняется
        /// прямо во время манёвра, а окно при этом открыто.
        /// </summary>
        private int _passedSteps;

        /// <summary>
        /// Было ли судно на поверхности в прошлом кадре. Записывается ПЕРЕХОД,
        /// а не само состояние: на стартовом столе корабль тоже «на
        /// поверхности», но это не посадка, а исходное положение.
        /// <para>
        /// Сами отметки о посадках живут не здесь, а в <see cref="LandingLog"/>
        /// - вместе с кораблём в файле сохранения. Тут только предыдущий кадр,
        /// его хранить незачем.
        /// </para>
        /// </summary>
        private readonly Dictionary<System.Guid, bool> _wasLanded =
            new Dictionary<System.Guid, bool>();

        /// <summary>
        /// Ручная отметка прогресса: столько шагов игрок пометил пройденными
        /// сам. −1 - автоматика.
        /// <para>
        /// Нужна там, где никакая эвристика не спасёт: полёт, начатый до
        /// установки мода, откат сохранения, странная стыковка. Правый клик по
        /// строке решает любой такой случай за секунду.
        /// </para>
        /// <para>
        /// Правый, а не левый: левый отдан сумме этапов (<see cref="_picked"/>).
        /// Сумма нужна часто и во всех сценах, отметка - редко и только в
        /// полёте (решено 2026-10-29).
        /// </para>
        /// </summary>
        private int _manualPassed = -1;

        /// <summary>
        /// Калькулятор: шаги, выделенные кликом по строке, - под таблицей их
        /// сумма.
        /// <para>
        /// Хранятся номера ШАГОВ маршрута, а не видимых строк: строка
        /// торможения со свёрнутой коррекцией - это два шага, и выделяются они
        /// вместе. Разойдись они потом по прогрессу - обе строки останутся
        /// выделенными.
        /// </para>
        /// <para>
        /// Живёт, пока не сменился состав маршрута. Окна запуска меняют только
        /// числа, и сумма пересчитывается вслед за ними; новый маршрут - уже
        /// другие строки, и выделение снимается. В сохранение не пишется: это
        /// черновик.
        /// </para>
        /// </summary>
        private readonly HashSet<int> _picked = new HashSet<int>();

        /// <summary>Корабль, под который сейчас настроено окно.</summary>
        private System.Guid _shownVessel;

        /// <summary>Тело, у которого был этот корабль, - см. <see cref="FollowVesselSwitch"/>.</summary>
        private string _shownBody;

        /// <summary>
        /// Слепок текущего маршрута: последовательность манёвров и тел.
        /// Считается один раз при пересборке, а не каждый кадр - иначе строка
        /// собиралась бы заново шестьдесят раз в секунду.
        /// </summary>
        private string _routeSignature = string.Empty;

        /// <summary>
        /// Корабль, которому принадлежит построенный маршрут.
        /// <para>
        /// Прогресс считается и при закрытом окне, а маршрут при этом не
        /// пересобирается - пересборка живёт в отрисовке. Переключись игрок на
        /// другое судно, и замеры чужого полёта легли бы в его журнал. Отсюда
        /// проверка: считаем только для того корабля, под который маршрут и
        /// построен.
        /// </para>
        /// </summary>
        private System.Guid _routeVessel;

        private bool _exported;

        private Graph _graph;

        /// <summary>Маршрут по графу - как его нашла Дейкстра, числами карты Δv.</summary>
        private Route _baseRoute;

        /// <summary>
        /// Показанный маршрут: перелёты между планетами - одной строкой
        /// разгона и по окнам запуска (<see cref="TransferWindows"/>). Состав
        /// строк от окон не зависит - меняются только числа.
        /// </summary>
        private Route _route;

        /// <summary>Межпланетные участки маршрута и их окна - для подписи под таблицей.</summary>
        private readonly List<WindowLeg> _windowLegs = new List<WindowLeg>();

        /// <summary>Подписи под таблицей: по какому окну посчитан каждый перелёт.</summary>
        private readonly List<string> _windowNotes = new List<string>();

        // --- Тарифы перелёта (2026-12-24; до этого переключатель «Лететь»): строки под разгоном каждого участка, выбор
        // один на весь маршрут. Собираются вместе с маршрутом: строки под таблицей меняются только с ним.
        private readonly Dictionary<TravelMode, RouteTravel> _travels = new Dictionary<TravelMode, RouteTravel>();
        private Route _travelBase;
        private int _travelVersion = -1;
        private int _travelPassed;
        private string _travelNote;
        private bool _fastAero;

        /// <summary>Выбран «Бомж-тур»: первый участок - по дешёвому окну года.</summary>
        private bool _bum;
        private bool? _pendingBum;

        /// <summary>Номер шага разгона → строки тарифов под ним.</summary>
        private readonly Dictionary<int, List<Offer>> _offers = new Dictionary<int, List<Offer>>();
        private int _offerRows;

        private sealed class Offer
        {
            public Tariff Tariff;
            public TravelMode Mode;
            public string Name;
            public string Dv;
            public string Flight;
            public bool Picked;
        }

        /// <summary>Быстрое окно ещё ищется: просьба повторяется каждый кадр.</summary>
        private bool _travelSearching;

        private int _windowVersion = -1;
        /// <summary>«Построить манёвр»: этап, причина бледной кнопки и есть ли она вообще. Считается в Update.</summary>
        private NextManeuver _nextManeuver;
        private bool _pendingManeuver;
        private bool _buildShown;
        private string _buildHint;

        private bool _pendingAeroInfo;
        private bool _aeroInfo;

        /// <summary>Планы отлёта со спутника - те же расчёты, что у Kerb Window Finder.</summary>
        private readonly MoonPriceCache _moonPrices = new MoonPriceCache();
        private int _moonVersion;
        private readonly List<KeyValuePair<string, string>> _moonStates = new List<KeyValuePair<string, string>>();
        private long _windowSecond = long.MinValue;
        private KerbNavigator.Ui.Lang _windowLang;
        private bool _routeDirty = true;
        private Vector2 _scrollSteps;
        private string _buildError;
        /// <summary>Строка промежуточной остановки в списке тел. −1 - остановки нет.</summary>
        private int _waypointIndex = -1;

        /// <summary>
        /// Садиться ли на остановке. Своя галочка, а не общая с целью: пролёт
        /// мимо и посадка с последующим взлётом отличаются на добрую тысячу Δv.
        /// </summary>
        private bool _waypointLanding = true;
        private bool _waypointPickerOpen;
        private Vector2 _scrollWaypoint;

        private bool _helpOpen;
        private Vector2 _scrollHelp;

        public override string Title
        {
            get { return KerbNavigator.Ui.TabNames.PathFinder; }
        }

        public override bool HasHelp
        {
            get { return true; }
        }

        /// <summary>
        /// Справка вместо основного содержимого, а не поверх него: окно и так
        /// высокое, а всплывающая панель перекрыла бы то, о чём объясняет.
        /// Кнопка «?» - в заголовке окна, у хозяина.
        /// </summary>
        public override bool HelpOpen
        {
            get { return _helpOpen; }
            set { _helpOpen = value; }
        }

        /// <summary>Справке - полный экран, расчёту - ровно столько, сколько заняли шаги.</summary>
        public override float Height
        {
            get { return _helpOpen ? HelpHeight : DesiredHeight(); }
        }

        /// <summary>
        /// При выходе в главное меню набор тел сбрасывается (окно закрывает
        /// хозяин).
        /// <para>
        /// Игра там не загружена: <c>FlightGlobals.Bodies</c> относится уже к
        /// другой сессии, и держать прежний набор нельзя - при загрузке другого
        /// сохранения он оказался бы устаревшим.
        /// </para>
        /// <para>
        /// Прошлый кадр и ручная отметка - про полёт, который кончился (2026-11-03).
        /// Загрузка сохранения - тоже смена сцены, а корабль в ней тот же по id: летел,
        /// загрузились на старт - и «в воздухе → на поверхности» записывалось посадкой на
        /// Кербин, а маршрут с возвратом разом становился пройденным. В полёт же окно
        /// настраивается заново, иначе смены оно не заметит и останется при маршруте, которого
        /// в загруженном журнале нет. В ангар - нет: там корабля нет, а выбор игрока остаётся.
        /// </para>
        /// </summary>
        public override void OnSceneChange(GameScenes scene)
        {
            _wasLanded.Clear();
            _manualPassed = -1;
            if (scene == GameScenes.FLIGHT)
            {
                _shownVessel = System.Guid.Empty;
            }

            if (scene != GameScenes.MAINMENU)
            {
                // Заход в игру: тела уже есть, можно выгружать. Окно для
                // этого открывать не требуется.
                _exported = false;
                return;
            }

            _bodies = null;
            _rows = null;
            _graph = null;
            _baseRoute = null;
            _route = null;
            _travels.Clear();
            _travelBase = null;
            _travelNote = null;
            _fastAero = false;
            _windowLegs.Clear();
            _windowNotes.Clear();
            _moonStates.Clear();
            _moonPrices.Clear();
            _picked.Clear();
            _buildError = null;
            _fromIndex = -1;
            _toIndex = -1;
            _waypointIndex = -1;
            _waypointPickerOpen = false;
            _exported = false;
        }

        /// <summary>
        /// Вкладка на экране. У корабля с планом восстанавливается план, у
        /// остального - текущее тело. Заново при КАЖДОМ открытии окна, а не
        /// один раз за сессию: между открытиями меняется и активное судно, и
        /// его план.
        /// <para>
        /// Но не при переключении с другой вкладки: в ангаре игрок выбрал
        /// «Откуда», заглянул в справочник тел и вернулся - выбор должен
        /// остаться. Смену судна при открытом окне ловит
        /// <see cref="FollowVesselSwitch"/>.
        /// </para>
        /// </summary>
        public override void OnShow(bool windowOpened)
        {
            EnsureBodies();

            if (windowOpened && !RestorePlan())
            {
                SelectCurrentBody();
            }
        }

        /// <summary>
        /// Строит набор тел и граф один раз за сессию. Вызывается и при
        /// открытии окна, и при заходе в игровую сцену - выгрузка не должна
        /// зависеть от того, открывал ли игрок планировщик.
        /// </summary>
        private void EnsureBodies()
        {
            if (_graph != null || FlightGlobals.Bodies == null)
            {
                return;
            }

            // Условие по _graph, а не по _bodies: если построение упадёт,
            // повторная попытка должна состояться. Иначе окно навсегда
            // остаётся со списками, но без маршрутов.
            try
            {
                var bodies = new KspBodySet();
                Graph graph = GraphBuilder.Build(bodies, new KspDeltaVSource(bodies));

                _bodies = bodies;
                _rows = BodyTree.Build(bodies);
                _graph = graph;
                SelectCurrentBody();
                _routeDirty = true;
            }
            catch (System.Exception e)
            {
                Debug.LogError(Tag + " не удалось построить граф: " + e);
                _buildError = e.Message;
                return;
            }

            ExportBodies();
        }

        /// <summary>
        /// Восстанавливает план корабля, если он есть. Иначе - <c>false</c>, и
        /// звавший подставляет текущее тело.
        /// <para>
        /// План старше положения. Летишь с Кербина на Минмус с остановкой у
        /// Муны - открыв окно у Муны, ты должен увидеть тот же маршрут с
        /// зелёными пройденными этапами, а не «лечу с Муны». Иначе теряются и
        /// остановка, и вся накопленная статистика расхода: она привязана к
        /// слепку маршрута.
        /// </para>
        /// </summary>
        private bool RestorePlan()
        {
            if (_rows == null || !HighLogic.LoadedSceneIsFlight)
            {
                return false;
            }

            LandingLog log = Log(FlightGlobals.ActiveVessel);
            MissionPlan plan = log != null ? log.Plan : null;
            if (plan == null)
            {
                return false;
            }

            int from = BodyTree.IndexOf(_rows, plan.From);
            int to = BodyTree.IndexOf(_rows, plan.To);
            if (from < 0 || to < 0)
            {
                // Тела из плана в этой сборке нет - например, снят пак.
                return false;
            }

            _fromIndex = from;
            _toIndex = to;
            _waypointIndex = string.IsNullOrEmpty(plan.Via)
                ? -1
                : BodyTree.IndexOf(_rows, plan.Via);

            _ascent = plan.Ascent;
            _landing = plan.Landing;
            _aerobraking = plan.Aerobraking;
            _returnTrip = plan.ReturnTrip;
            _waypointLanding = plan.ViaLanding;

            _routeDirty = true;
            return true;
        }

        /// <summary>
        /// Запоминает выбор игрока за кораблём. Вызывается после пересборки
        /// маршрута - то есть тогда, когда выбор уже полон и осмыслен.
        /// </summary>
        private void SavePlan()
        {
            if (_rows == null || !HighLogic.LoadedSceneIsFlight
                || _fromIndex < 0 || _toIndex < 0)
            {
                return;
            }

            LandingLog log = Log(FlightGlobals.ActiveVessel);
            if (log == null)
            {
                return;
            }

            log.Plan = new MissionPlan
            {
                From = _rows[_fromIndex].Body.Id,
                To = _rows[_toIndex].Body.Id,
                Via = _waypointIndex >= 0 && _waypointIndex < _rows.Count
                    ? _rows[_waypointIndex].Body.Id
                    : string.Empty,
                Ascent = _ascent,
                Landing = _landing,
                Aerobraking = _aerobraking,
                ReturnTrip = _returnTrip,
                ViaLanding = _waypointLanding,
            };
        }

        /// <summary>
        /// «Откуда» - тело, у которого игрок сейчас находится. Только для
        /// кораблей БЕЗ плана: у остальных начало маршрута задал игрок, и
        /// подменять его текущим положением нельзя.
        /// </summary>
        private void SelectCurrentBody()
        {
            if (_rows == null)
            {
                return;
            }

            CelestialBody current = FlightGlobals.currentMainBody;

            if (current == null && FlightGlobals.ActiveVessel != null)
            {
                current = FlightGlobals.ActiveVessel.mainBody;
            }
            if (current == null)
            {
                current = FlightGlobals.GetHomeBody();
            }
            if (current == null)
            {
                return;
            }

            _fromIndex = BodyTree.IndexOf(_rows, current.bodyName.ToLowerInvariant());
            _routeDirty = true;
        }

        /// <summary>
        /// Узлы графа, в которых корабль может находиться сейчас, - от самого
        /// продвинутого к самому осторожному. Пустой список означает, что
        /// сказать нечего.
        /// <para>
        /// Вариантов может быть два, потому что «низкая орбита» и «точка
        /// перехвата» - разные узлы одного и того же положения в пространстве:
        /// корабль после отлётного манёвра всё ещё числится на орбите тела, но
        /// манёвр уже оплачен. Который из узлов верен, решает маршрут: берётся
        /// первый, который в нём вообще встречается.
        /// </para>
        /// <para>
        /// FLYING и SUB_ORBITAL не дают ничего: корабль в середине подъёма,
        /// приписывать ему пройденный этап рано.
        /// </para>
        /// </summary>
        private static List<NodeId> CurrentNodes()
        {
            var found = new List<NodeId>(2);

            Vessel vessel = FlightGlobals.ActiveVessel;
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.mainBody == null)
            {
                return found;
            }

            string body = vessel.mainBody.bodyName.ToLowerInvariant();

            switch (vessel.situation)
            {
                case Vessel.Situations.LANDED:
                case Vessel.Situations.SPLASHED:
                case Vessel.Situations.PRELAUNCH:
                    found.Add(new NodeId(body, NodeKind.Surface));
                    return found;

                case Vessel.Situations.ORBITING:
                case Vessel.Situations.DOCKED:
                case Vessel.Situations.ESCAPING:
                    // Ближний узел важнее дальнего прогноза. Корабль, вошедший
                    // в сферу влияния цели по пролётной траектории, находится
                    // в ЕЁ точке перехвата - даже если солвер уже видит за
                    // следующим витком встречу с домом. Прогноз описывает,
                    // куда он полетит, а не где он есть; принимать одно за
                    // другое значило объявлять миссию почти законченной в тот
                    // момент, когда не сделан ещё и захват.
                    if (vessel.orbit != null
                        && vessel.orbit.patchEndTransition
                            == Orbit.PatchTransitionType.ESCAPE)
                    {
                        found.Add(new NodeId(body, NodeKind.Intercept));
                    }

                    // Прогноз по цепочке - следом. Он нужен там, где ближнего
                    // узла в маршруте нет: отлёт к другой планете идёт через
                    // общий узел межпланетного пространства.
                    NodeId? intercept = InterceptAhead(vessel);
                    if (intercept.HasValue && !found.Contains(intercept.Value))
                    {
                        found.Add(intercept.Value);
                    }

                    found.Add(new NodeId(body, NodeKind.Low));
                    return found;

                // FLYING и SUB_ORBITAL - не узел маршрута. Раньше набор высоты засчитывался
                // поверхностью: сход с орбиты, пока корабль ещё чуть поднимался, считался
                // состоявшейся посадкой, а подскок после касания - взлётом (2026-12-10).
                // Что позади в полёте, знают отметки о посадках и учёт этапов.
                default:
                    return found;
            }
        }

        /// <summary>
        /// Точка перехвата, к которой корабль уже летит, если она есть.
        /// Берётся из патчей самой игры - того же расчёта, который рисует
        /// линии перелёта на карте. Своего порога «низкая орбита кончилась»
        /// выдумывать не приходится.
        /// <para>
        /// ENCOUNTER - траектория входит в сферу влияния другого тела. Значит
        /// отлётный манёвр сделан и оплачен, дальше корабль летит даром, и
        /// узел перехвата принадлежит тому телу, куда он попадёт.
        /// </para>
        /// <para>
        /// ESCAPE - корабль покидает нынешнюю сферу влияния. В графе это тот
        /// же узел перехвата, только своего тела: «в сфере влияния родителя,
        /// но ещё не захвачен».
        /// </para>
        /// <para>
        /// Учитывается только ближайший переход. Дальше по цепочке патчей игра
        /// считает всё менее уверенно, а ошибка вперёд опаснее, чем назад.
        /// </para>
        /// </summary>
        private static NodeId? InterceptAhead(Vessel vessel)
        {
            Orbit orbit = vessel.orbit;
            bool interplanetary = false;

            // Цепочка патчей обходится, а не читается только первый: отлёт к
            // другой планете начинается с выхода из сферы влияния своей, и
            // встреча с целью лежит уже в следующем звене. Ограничение по
            // числу шагов - от зацикливания на испорченных данных.
            for (int hop = 0; hop < 4 && orbit != null; hop++)
            {
                if (orbit.patchEndTransition == Orbit.PatchTransitionType.ENCOUNTER)
                {
                    Orbit next = orbit.nextPatch;
                    return next != null && next.referenceBody != null
                        ? new NodeId(next.referenceBody.bodyName.ToLowerInvariant(),
                            NodeKind.Intercept)
                        : (NodeId?)null;
                }

                if (orbit.patchEndTransition != Orbit.PatchTransitionType.ESCAPE
                    || orbit.referenceBody == null)
                {
                    break;
                }

                Orbit next2 = orbit.nextPatch;
                CelestialBody landing = next2 != null ? next2.referenceBody : null;

                if (landing == null)
                {
                    // Уходим из сферы влияния, а куда - игра не досчитала.
                    return new NodeId(orbit.referenceBody.bodyName.ToLowerInvariant(),
                        NodeKind.Intercept);
                }

                // Звезда ссылается сама на себя - так домен и определяет корень.
                bool toStar = landing.referenceBody == null || landing.referenceBody == landing;
                if (!toStar)
                {
                    // Уходим со спутника в сферу влияния планеты - это точка
                    // перехвата самого спутника.
                    return new NodeId(orbit.referenceBody.bodyName.ToLowerInvariant(),
                        NodeKind.Intercept);
                }

                // Вышли в межпланетное пространство. Может, дальше уже есть
                // встреча с целью - смотрим следующее звено.
                interplanetary = true;
                orbit = next2;
            }

            // Встречи впереди нет, но корабль уже на межпланетной траектории:
            // это общий узел перелёта. Без него отлёт к другой планете
            // выглядел бы невыполненным - в маршруте нет узла «перехват
            // Кербина», есть переход в межпланетное пространство.
            return interplanetary ? (NodeId?)NodeId.TransferHub : null;
        }

        /// <summary>
        /// Сколько шагов маршрута уже позади. Из вариантов, где корабль может
        /// быть (см. <see cref="CurrentNodes"/>), берётся первый, который в
        /// маршруте встречается; в нём ищется ПЕРВЫЙ шаг, приводящий в этот
        /// узел, - всё до него включительно считается пройденным.
        /// <para>
        /// Первый, а не последний, из-за обратного пути: низкая орбита старта
        /// встречается в маршруте дважды - сразу после взлёта и перед посадкой
        /// в самом конце. Отличить полёт «туда» от «обратно» по состоянию
        /// корабля нельзя, поэтому берётся осторожный вариант: осталось будет
        /// показано с запасом, а не меньше настоящего.
        /// </para>
        /// <para>
        /// Корабль в стартовом узле маршрута - отдельный случай: пройдено
        /// ничего. Без этой проверки стоянка на стартовом столе совпала бы с
        /// финальной посадкой обратного пути и весь маршрут пометился бы
        /// выполненным.
        /// </para>
        /// </summary>
        private void UpdateProgress()
        {
            _passedSteps = 0;

            // Пока идёт загрузка, корабль ещё прежний или не распакован.
            if (_route == null || !HighLogic.LoadedSceneIsFlight || Host == null || Host.LoadingNow)
            {
                return;
            }

            // Маршрут построен для другого судна - считать по нему нечего, и
            // тем более нельзя писать замеры в чужой журнал.
            Vessel active = FlightGlobals.ActiveVessel;
            if (active == null || active.id != _routeVessel)
            {
                return;
            }

            LandingLog log = Log(active);
            int seen = SeenSteps();

            // Учёт этапов идёт и без галочки «Учитывать пройденное», и при ручной отметке:
            // столбец «факт» спросят потом, а задним числом его не восстановить.
            if (log != null)
            {
                if (log.Ledger == null || log.Ledger.Signature != _routeSignature)
                {
                    // Маршрут другой - прежний учёт по номерам шагов ничего не значит.
                    log.Ledger = StageLedger.Start(_routeSignature, log.Spent, seen);
                }
                WriteFlightLog(active, log, seen);
            }

            if (!_countProgress)
            {
                return;
            }

            // Ручная отметка старше любой автоматики: игрок видит свой полёт,
            // а плагин только догадывается о нём по состоянию корабля.
            if (_manualPassed >= 0)
            {
                _passedSteps = System.Math.Min(_manualPassed, _route.Steps.Count);
                return;
            }

            _passedSteps = log != null && log.Ledger != null
                ? System.Math.Max(seen, log.Ledger.PassedSteps)
                : seen;
        }

        /// <summary>Сколько шагов позади по тому, где корабль сейчас и где уже садился.</summary>
        private int SeenSteps()
        {
            // Посадка, которая уже была, снимает двусмысленность обратного
            // пути: одна и та же орбита встречается в маршруте дважды, и
            // теперь известно, какая из двух.
            int floor = LandingFloor();

            foreach (NodeId here in CurrentNodes())
            {
                if (floor == 0 && here.Equals(_route.From))
                {
                    // Корабль в самом начале маршрута. Остальные варианты
                    // смотреть незачем: они заведомо дальше по пути.
                    return 0;
                }

                for (int i = floor; i < _route.Steps.Count; i++)
                {
                    NodeId? to = _route.Steps[i].To;
                    if (to.HasValue && to.Value.Equals(here))
                    {
                        return i + 1;
                    }
                }
            }

            return floor;
        }

        /// <summary>
        /// Дописывает завершённые этапы в журнал полётов - план против факта. Этап завершён,
        /// когда начался следующий; последнему начинаться нечему, и он пишется, когда пройден и
        /// двигатели смолкли: орбита замыкается ещё посреди скругления.
        /// </summary>
        private void WriteFlightLog(Vessel vessel, LandingLog log, int seen)
        {
            StageLedger ledger = log.Ledger;
            int first, last, face;
            double? actual;

            while (ledger.TryGetStage(ledger.Logged, log.Spent, out first, out last, out face, out actual)
                   && (ledger.Logged < ledger.ClosedStages
                       || last == _route.Steps.Count - 1 && seen == _route.Steps.Count
                       && !ledger.InBurn && actual.HasValue))
            {
                ledger.Logged++;

                // Этапы, начала которых никто не видел, писать нечем.
                if (!actual.HasValue || face >= _route.Steps.Count || _rows == null)
                {
                    continue;
                }

                double min = 0.0;
                double max = 0.0;
                for (int i = first; i <= last && i < _route.Steps.Count; i++)
                {
                    min += _route.Steps[i].Dv;
                    max += _route.Steps[i].DvMax;
                }

                string from = _fromIndex >= 0 && _fromIndex < _rows.Count
                    ? _rows[_fromIndex].Body.Id : null;
                string to = _toIndex >= 0 && _toIndex < _rows.Count
                    ? _rows[_toIndex].Body.Id : null;

                MissionLog.Append(vessel.vesselName, from, to, face, _route.Steps[face],
                    min, max, actual.Value);
            }
        }

        /// <summary>
        /// Фактический расход в строке шага, если он измерен.
        /// </summary>
        private double? SpentOn(int index)
        {
            LandingLog log = Log(FlightGlobals.ActiveVessel);
            return log != null && log.Ledger != null && log.Ledger.Signature == _routeSignature
                ? log.Ledger.SpentAt(index, log.Spent)
                : null;
        }

        /// <summary>
        /// Итог по шагам, которые ещё предстоят. Диапазон - из-за коррекции
        /// наклонения: она может не понадобиться вовсе.
        /// </summary>
        /// <summary>Впереди - с запасом на ошибки (<see cref="DvMargin"/>); <paramref name="margin"/> - он один.</summary>
        private void RemainingTotals(out double min, out double max, out double margin)
        {
            min = 0.0;
            max = 0.0;
            margin = 0.0;
            double[] rates = DvMargin.Rates(_route, _bodies);

            for (int i = _passedSteps; i < _route.Steps.Count; i++)
            {
                double dv, dvMax;
                bool atmospheric;
                RemainingStep(i, out dv, out dvMax, out atmospheric);
                min += dv * (1.0 + rates[i]);
                max += dvMax * (1.0 + rates[i]);
                margin += dvMax * rates[i];
            }
        }

        /// <summary>
        /// Всё окно, кроме таблицы шагов, - мерено в последней отрисовке
        /// (<see cref="MeasureFrame"/>), в единицах <see cref="Height"/>: без полосы
        /// ярлыков. Ноль - ещё не мерили.
        /// <para>
        /// Раньше это было число 540, а под таблицей набирается много строк,
        /// которых оно не знало: подсказка про ASL, израсходованное, запас ракеты
        /// с пояснением, «Не хватает». У маршрута Кербин → Овок с возвратом окно
        /// вышло выше экрана, и низ - «Не хватает» и кнопки - уехал за край
        /// (2026-10-29).
        /// </para>
        /// </summary>
        private float _frame;

        /// <summary>Какой высоты таблицу шагов нарисовала эта отрисовка; ноль - её не было.</summary>
        private float _stepsDrawn;

        /// <summary>
        /// Высота списка шагов под текущий маршрут: столько, чтобы всё было
        /// видно без прокрутки, но не выше предела - и так, чтобы окно влезло в
        /// экран (2026-10-29). Остальное окно мерено, поэтому таблица отдаёт
        /// ровно столько, сколько не хватает, и прокручивается, а итоги и
        /// кнопки остаются на экране. Совсем маленький экран - не ниже трёх строк.
        /// </summary>
        private float StepAreaHeight()
        {
            if (_route == null)
            {
                return 120f;
            }

            // Плюс строка «Обратный путь», если он есть.
            int rows = _route.Steps.Count + (_returnTrip ? 1 : 0) + _offerRows;
            float natural = Mathf.Clamp(rows * StepRowHeight + 16f, 120f, MaxStepAreaHeight);
            if (_frame <= 0f)
            {
                return natural;
            }

            float room = Screen.height - 2f * KerbNavigatorLauncher.ScreenMargin
                         - KerbNavigatorLauncher.TabStripHeight - _frame;
            return Mathf.Max(Mathf.Min(natural, room), Mathf.Min(natural, MinStepAreaHeight));
        }

        /// <summary>
        /// Высота окна целиком. Мерили - остальное окно и таблица шагов; нет -
        /// прежняя прикидка. Предел по экрану ставит и хозяин окна.
        /// </summary>
        private float DesiredHeight()
        {
            if (_frame > 0f)
            {
                return _frame + (_route != null ? StepAreaHeight() : 0f);
            }
            return WindowChromeHeight + StepAreaHeight()
                   + (_waypointPickerOpen ? 160f : 0f)
                   + (_picked.Count > 0 ? PickedSumHeight : 0f)
                   + _windowNotes.Count * WindowNoteHeight;
        }

        /// <summary>
        /// Обмер окна в перерисовке: где кончились итоги - до растяжки перед
        /// кнопками - плюс сами кнопки с разделителем и нижнее поле окна.
        /// Растяжка в счёт не идёт: она занимает лишнее, когда окно выше
        /// нужного, и мерить с ней - значит мерить само окно. Высота таблицы
        /// шагов вычитается: её считает <see cref="StepAreaHeight"/>. Меряется
        /// в одной перерисовке, а действует со следующего кадра - оба прохода
        /// IMGUI одного кадра видят одно число.
        /// </summary>
        private void MeasureFrame(float resultBottom, Rect footerTop, Rect footerBottom)
        {
            float needed = resultBottom + _styles.Separator.margin.top
                           + (footerBottom.yMax - footerTop.yMin) + _styles.Window.padding.bottom;
            _frame = Mathf.Max(0f, needed - KerbNavigatorLauncher.TabStripHeight - _stepsDrawn);
        }

        // -------------------------------------------------------------------
        // Окно
        // -------------------------------------------------------------------

        /// <summary>
        /// Прогресс пересчитывается здесь, а не в отрисовке: IMGUI вызывает
        /// окно дважды за кадр (раскладка и перерисовка), и значение обязано
        /// быть одним и тем же в обоих проходах - иначе Unity ругается на
        /// несовпадение раскладки.
        /// </summary>
        /// <summary>
        /// Расход считается здесь, а не в <see cref="Update"/>: физика идёт
        /// своим шагом, и интегрировать ускорение надо по нему же, иначе
        /// результат поедет вместе с частотой кадров.
        /// </summary>
        public override void FixedUpdate()
        {
            TrackSpend();
        }

        /// <summary>
        /// Интеграл ускорения от двигателей: сколько Δv корабль потратил на
        /// самом деле.
        /// <para>
        /// Считается именно тяга, а не убыль запаса Δv из стокового
        /// калькулятора. Убыль показывает не только прожиги: сброс ступени с
        /// остатком топлива тоже её уменьшает, а сброс пустой - увеличивает.
        /// Тяга делённая на массу - это ускорение, а его интеграл и есть Δv.
        /// </para>
        /// <para>
        /// РСУ не учитывается: доли метра в секунду на её манёврах утонут в
        /// точности самих карточных чисел, а перебирать ещё и её модули каждый
        /// физический шаг - лишняя работа на ровном месте.
        /// </para>
        /// </summary>
        private void TrackSpend()
        {
            if (!HighLogic.LoadedSceneIsFlight || Host == null || Host.LoadingNow)
            {
                return;
            }

            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || vessel.parts == null || vessel.totalMass <= 0.0
                || vessel.mainBody == null || vessel.orbit == null)
            {
                return;
            }

            LandingLog log = Log(vessel);
            if (log == null)
            {
                return;
            }

            double thrust = 0.0;
            for (int i = 0; i < vessel.parts.Count; i++)
            {
                Part part = vessel.parts[i];
                if (part == null || part.Modules == null)
                {
                    continue;
                }

                for (int j = 0; j < part.Modules.Count; j++)
                {
                    var engine = part.Modules[j] as ModuleEngines;
                    if (engine != null && engine.EngineIgnited && !engine.flameout)
                    {
                        thrust += engine.finalThrust;
                    }
                }
            }

            // Тяга в килоньютонах, масса в тоннах - частное сразу в м/с².
            if (thrust > 0.0)
            {
                log.Spent += thrust / vessel.totalMass * TimeWarp.fixedDeltaTime;
            }

            if (log.Ledger != null)
            {
                log.Ledger.Observe(Sample(vessel, log.Spent, thrust > 0.0));
            }
        }

        private static FlightSample Sample(Vessel vessel, double spent, bool burning)
        {
            CelestialBody body = vessel.mainBody;
            Orbit orbit = vessel.orbit;
            Vessel.Situations situation = vessel.situation;
            return new FlightSample
            {
                Body = body.bodyName.ToLowerInvariant(),
                Grounded = vessel.LandedOrSplashed || situation == Vessel.Situations.PRELAUNCH,
                InOrbit = situation == Vessel.Situations.ORBITING
                          || situation == Vessel.Situations.ESCAPING
                          || situation == Vessel.Situations.DOCKED,
                Leaving = orbit.patchEndTransition == Orbit.PatchTransitionType.ESCAPE
                          || orbit.patchEndTransition == Orbit.PatchTransitionType.ENCOUNTER,
                Burning = burning,
                Spent = spent,
                Time = Planetarium.GetUniversalTime(),
                ApR = orbit.eccentricity < 1.0 ? orbit.ApR : -1.0,
                PeR = orbit.PeR,
                Floor = body.Radius + (body.atmosphere ? body.atmosphereDepth : 0.0),
            };
        }

        public override void Update()
        {
            // Посадки отслеживаются ВСЕГДА, а не только при открытой вкладке:
            // окно во время посадки обычно закрыто, а узнать о ней потом
            // будет уже неоткуда.
            TrackLanding();

            if (_pendingAeroInfo)
            {
                _pendingAeroInfo = false;
                _aeroInfo = !_aeroInfo;
            }

            if (Shown)
            {
                FollowVesselSwitch();
                TravelState.Update();
                RefreshWindows();
            }

            // Прогресс считается и при закрытом окне: этап заканчивается, пока
            // игрок смотрит на ракету, а не в таблицу, - а именно в этот момент
            // надо запомнить, сколько к нему было потрачено.
            UpdateProgress();

            if (_pendingManeuver)
            {
                _pendingManeuver = false;
                GoToManeuver();
            }
            RefreshBuild();
        }

        private void RefreshBuild()
        {
            _nextManeuver = null;
            _buildHint = null;
            _buildShown = Shown && _route != null;
            if (!_buildShown)
            {
                return;
            }
            if (!HighLogic.LoadedSceneIsFlight || FlightGlobals.ActiveVessel == null)
            {
                _buildHint = Strings.T("buildFlight");
                return;
            }

            _buildHint = global::KerbNavigator.Maneuvers.ResearchGate.Hint(PluginFeature.Nodes);
            if (_buildHint != null)
            {
                return;
            }

            _nextManeuver = FindNextManeuver();
            if (_nextManeuver == null)
            {
                _buildHint = Strings.T("buildDone");
            }
            else if (_nextManeuver.Action == ManeuverAction.Ascent || _nextManeuver.Action == ManeuverAction.Landing)
            {
                _buildHint = Strings.T("buildStep");
            }
        }

        private NextManeuver FindNextManeuver()
        {
            if (_route == null || _bodies == null || !HighLogic.LoadedSceneIsFlight || Host == null || Host.LoadingNow)
            {
                return null;
            }

            Vessel active = FlightGlobals.ActiveVessel;
            if (active == null || active.id != _routeVessel)
            {
                return null;
            }

            // Без «Учитывать пройденное» все этапы показаны впереди, а открывать взлёт аппарату на орбите незачем.
            int passed = _passedSteps;
            if (!_countProgress)
            {
                LandingLog log = Log(active);
                int closed = log != null && log.Ledger != null && log.Ledger.Signature == _routeSignature
                    ? log.Ledger.PassedSteps
                    : 0;
                passed = System.Math.Max(SeenSteps(), closed);
            }
            return NextManeuver.Of(_route.Steps, passed, _bodies, active.mainBody.bodyName.ToLowerInvariant());
        }

        private void GoToManeuver()
        {
            var maneuvers = Host.Find<global::KerbNavigator.Maneuvers.ManeuversTab>();
            if (maneuvers == null || _nextManeuver == null)
            {
                return;
            }
            // Окно участка - то, что выбрано тарифом: без него «Манёвры» брали ближайшее, и после «Бомж-тура» цена
            // выходила дороже показанной (2027-01-02, замечание автора).
            WindowLeg leg = _windowLegs.Find(l => l.Window != null && _nextManeuver.Serves(l.FromId, l.ToId, _bodies));
            maneuvers.OpenFor(_nextManeuver, leg != null ? leg.Window : null);
            Host.Show(maneuvers);
        }

        /// <summary>
        /// Переключился корабль при открытом окне - «Откуда» идёт за ним.
        /// Иначе окно продолжало бы считать маршрут от тела, у которого стоит
        /// уже совсем другое судно.
        /// <para>
        /// Корабль без плана перешёл к другому телу - тоже (2026-11-01, по
        /// просьбе автора): «Откуда» по умолчанию - тело, у которого он сейчас,
        /// как у Kerb Window Finder и Kerb Maneuvers. И, как там, кроме
        /// светила: ушёл с планеты на орбиту вокруг него - «Откуда» остаётся
        /// планетой. План не трогаем: маршрут принадлежит кораблю
        /// (<see cref="LandingLog.Plan"/>).
        /// </para>
        /// </summary>
        private void FollowVesselSwitch()
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            System.Guid id = vessel != null ? vessel.id : System.Guid.Empty;
            CelestialBody where = vessel != null ? vessel.mainBody : null;
            string body = where != null ? where.bodyName : null;

            if (id == _shownVessel)
            {
                if (body != _shownBody)
                {
                    _shownBody = body;
                    LandingLog log = Log(vessel);
                    bool star = where != null && (where.referenceBody == null || where.referenceBody == where);
                    if (_rows != null && body != null && !star && (log == null || log.Plan == null))
                    {
                        // Тело самого корабля, а не currentMainBody: игра могла
                        // ещё не догнать переход в этом кадре.
                        _fromIndex = BodyTree.IndexOf(_rows, body.ToLowerInvariant());
                        _routeDirty = true;
                    }
                }
                return;
            }

            _shownVessel = id;
            _shownBody = body;
            _manualPassed = -1;

            if (!RestorePlan())
            {
                SelectCurrentBody();
            }
        }

        /// <summary>
        /// Запоминает переход «в воздухе → на поверхности» для текущего
        /// корабля. См. <see cref="_landedOn"/>.
        /// </summary>
        private void TrackLanding()
        {
            // Пока идёт загрузка - ни прежний корабль: он ещё жив и снова записал бы себя в
            // _wasLanded, - ни новый: он ещё не распакован (2026-11-03).
            if (!HighLogic.LoadedSceneIsFlight || Host == null || Host.LoadingNow)
            {
                return;
            }

            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || vessel.mainBody == null)
            {
                return;
            }

            // Стоянка на столе - не посадка: при распаковке корабль на кадр «отрывается» и
            // касается снова (2026-12-22).
            if (vessel.situation == Vessel.Situations.PRELAUNCH)
            {
                _wasLanded[vessel.id] = true;
                return;
            }

            bool landed = vessel.LandedOrSplashed;
            bool was;
            bool seen = _wasLanded.TryGetValue(vessel.id, out was);
            _wasLanded[vessel.id] = landed;

            if (!seen)
            {
                // Первое знакомство с кораблём: перехода мы не видели, но если
                // он уже где-то стоит и это не космодром - сюда он сел, иначе
                // бы не оказался. Так подхватываются и переключение на
                // прилунившийся модуль, и загрузка сохранения.
                //
                // Стартовый стол исключается явно, иначе взлёт с Кербина
                // засчитался бы посадкой на него и весь маршрут разом стал бы
                // пройденным.
                if (landed && !vessel.LandedInKSC)
                {
                    RecordLanding(vessel);
                }
                return;
            }

            // Дальше - только переход «в воздухе → на поверхности».
            if (landed && !was)
            {
                RecordLanding(vessel);
            }
        }

        private static void RecordLanding(Vessel vessel)
        {
            LandingLog log = Log(vessel);
            if (log != null)
            {
                log.Remember(vessel.mainBody.bodyName.ToLowerInvariant());
            }
        }

        /// <summary>
        /// Журнал посадок корабля. Модуль создаёт сама игра; <c>null</c> может
        /// прийти только на несобранном судне, и это не повод падать.
        /// </summary>
        private static LandingLog Log(Vessel vessel)
        {
            return vessel != null ? vessel.FindVesselModuleImplementing<LandingLog>() : null;
        }

        /// <summary>Шаги, позади которых состоявшаяся посадка, см. <see cref="StageLedger.LandingFloor"/>.</summary>
        private int LandingFloor()
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            LandingLog log = Log(vessel);
            if (log == null)
            {
                return 0;
            }

            CelestialBody home = FlightGlobals.GetHomeBody();
            return StageLedger.LandingFloor(_route.Steps, log.Contains, _route.From.BodyId,
                home != null ? home.bodyName.ToLowerInvariant() : null,
                log.Ledger != null && log.Ledger.Signature == _routeSignature ? log.Ledger.PassedSteps : 0,
                vessel.LandedOrSplashed);
        }

        /// <summary>
        /// Содержимое вкладки. Заголовок, крестик, справка «?», выбор языка и
        /// перетаскивание окна - у хозяина; разделитель под ярлыками рисует он же.
        /// </summary>
        public override void Draw()
        {
            if (_styles == null || _styles.IsStale)
            {
                _styles = new WindowStyles();
            }

            if (_helpOpen)
            {
                DrawHelp();
                return;
            }

            if (_rows == null || _rows.Count == 0)
            {
                GUILayout.Label(_buildError != null
                    ? Strings.T("graphFailed") + _buildError
                    : Strings.T("bodiesLoading"), _styles.WarningLabel);
                return;
            }

            GUILayout.BeginHorizontal();
            _fromIndex = BodyColumn(Strings.T("from"), _fromIndex, ref _scrollFrom);
            GUILayout.Space(10f);
            _toIndex = BodyColumn(Strings.T("to"), _toIndex, ref _scrollTo);
            GUILayout.EndHorizontal();

            DrawWaypoint();
            GUILayout.Space(4f);
            DrawOptions();
            if (_aeroInfo)
            {
                GUILayout.Label(Strings.T("aeroInfo"), _styles.MutedLabel);
            }

            _styles.DrawSeparator();
            _stepsDrawn = 0f;
            DrawResult();
            bool repaint = Event.current.type == EventType.Repaint;
            float resultBottom = repaint ? GUILayoutUtility.GetLastRect().yMax : 0f;

            GUILayout.FlexibleSpace();


            _styles.DrawSeparator();
            Rect footerTop = repaint ? GUILayoutUtility.GetLastRect() : new Rect();

            GUILayout.BeginHorizontal();

            // Слева, вровень с текстом вкладки, как «Закрыть» справа.
            if (_buildShown)
            {
                bool was = GUI.enabled;
                GUI.enabled = was && _buildHint == null;
                if (GUILayout.Button(Strings.T("buildNode"), _styles.Button,
                        GUILayout.Height(global::KerbNavigator.Ui.WindowStyles.CloseHeight)))
                {
                    _pendingManeuver = true;
                }
                GUI.enabled = was;
                // Бледная кнопка свою подсказку не показывает: кладём сами, рисует DrawTooltip.
                if (_buildHint != null && Event.current.type == EventType.Repaint
                    && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
                {
                    GUI.tooltip = _buildHint;
                }
            }

            // Справа и своей ширины, а не растянутой на остаток ряда: как на остальных вкладках.
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(Strings.T("close"), _styles.Button,
                    GUILayout.Height(global::KerbNavigator.Ui.WindowStyles.CloseHeight),
                    GUILayout.MinWidth(global::KerbNavigator.Ui.WindowStyles.CloseWidth)))
            {
                Host.Close();
            }

            GUILayout.EndHorizontal();
            if (repaint)
            {
                MeasureFrame(resultBottom, footerTop, GUILayoutUtility.GetLastRect());
            }

            // Последней: подсказка должна лечь поверх всего остального.
            DrawTooltip();
        }

        /// <summary>
        /// Переключатели режима. Каждому задана явная ширина: у скина игры
        /// переключатель узкий, и без этого подписи наезжают друг на друга.
        /// </summary>
        /// <summary>
        /// Промежуточная остановка: маршрут пойдёт «откуда → остановка → куда».
        /// <para>
        /// Раскрывающимся списком, а не третьей колонкой: колонка потребовала
        /// бы расширить окно почти в полтора раза ради поля, которое чаще
        /// всего пустое.
        /// </para>
        /// </summary>
        /// <summary>
        /// Система тела: для спутника - его планета, для планеты - она сама.
        /// </summary>
        private IBodyData SystemOf(IBodyData body)
        {
            if (body == null || _bodies == null || _bodies.Root == null)
            {
                return body;
            }
            if (body.ParentId == null || body.ParentId == _bodies.Root.Id)
            {
                return body;
            }
            return _bodies.ById(body.ParentId) ?? body;
        }

        /// <summary>
        /// Тела, в которых осмысленно останавливаться по дороге.
        /// <para>
        /// Только внутри одной системы: «Kerbin → Mun → Minmus» - живой
        /// сценарий, а «на Duna через Ike» - нет, потому что Ike лежит внутри
        /// системы Duna, и попадают в него ПОСЛЕ прилёта, а не по пути.
        /// Если кандидатов нет, строка выбора не показывается вовсе.
        /// </para>
        /// </summary>
        private List<int> WaypointCandidates()
        {
            var result = new List<int>();
            if (_fromIndex < 0 || _toIndex < 0 || _rows == null)
            {
                return result;
            }

            IBodyData system = SystemOf(_rows[_fromIndex].Body);
            if (system == null || SystemOf(_rows[_toIndex].Body) != system)
            {
                // Маршрут покидает систему - промежуточных остановок в ней нет.
                return result;
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                if (i == _fromIndex || i == _toIndex)
                {
                    continue;
                }

                IBodyData body = _rows[i].Body;
                if (body == system || SystemOf(body) == system)
                {
                    result.Add(i);
                }
            }
            return result;
        }

        private void DrawWaypoint()
        {
            List<int> candidates = WaypointCandidates();
            if (candidates.Count == 0)
            {
                _waypointIndex = -1;
                _waypointPickerOpen = false;
                return;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label(Strings.T("stopover"), _styles.ListLabel,
                GUILayout.Width(125f), GUILayout.Height(30f));

            bool hasWaypoint = _waypointIndex >= 0 && _waypointIndex < _rows.Count;
            string current = hasWaypoint
                ? _rows[_waypointIndex].Body.Name
                : Strings.T("noStopover");

            if (GUILayout.Button(current + "   ▾", _styles.Button,
                    GUILayout.Width(WaypointWidth), GUILayout.Height(30f)))
            {
                _waypointPickerOpen = !_waypointPickerOpen;
            }

            // Своя галочка посадки - только когда есть где садиться. У газовых
            // гигантов её прятать обязательно: поверхности у них нет, и
            // переключатель ничего бы не менял.
            if (hasWaypoint && _rows[_waypointIndex].Body.CanLand)
            {
                GUILayout.Space(8f);
                bool wasWaypointLanding = _waypointLanding;
                _waypointLanding = GUILayout.Toggle(_waypointLanding,
                    Strings.T("withLanding"), _styles.Toggle,
                    GUILayout.Width(190f), GUILayout.Height(30f));

                if (wasWaypointLanding != _waypointLanding)
                {
                    _routeDirty = true;
                }
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            if (!_waypointPickerOpen)
            {
                return;
            }

            // 2026-12-24, снимки автора: список шёл во всю ширину окна, потом сидел в рамке с отступами и пункты выходили уже
            // поля. Пункты той же ширины и стиля, что само поле, и без рамки - тогда отступы совпадают; прокрутка - только
            // когда пунктов больше, чем влезает.
            GUILayout.BeginHorizontal();
            GUILayout.Label(string.Empty, _styles.ListLabel, GUILayout.Width(125f));
            bool scrolls = candidates.Count + 1 > WaypointRows;
            if (scrolls)
            {
                _scrollWaypoint = GUILayout.BeginScrollView(_scrollWaypoint, GUIStyle.none,
                    GUILayout.Width(WaypointWidth + 24f), GUILayout.Height(WaypointRows * 34f));
            }
            else
            {
                GUILayout.BeginVertical();
            }

            if (GUILayout.Button(Strings.T("noStopover"), _styles.Button,
                    GUILayout.Width(WaypointWidth), GUILayout.Height(30f)))
            {
                _waypointIndex = -1;
                _waypointPickerOpen = false;
                _routeDirty = true;
            }

            foreach (int i in candidates)
            {
                BodyRow row = _rows[i];
                string label = (row.Depth > 0 ? "    " : "") + row.Body.Name;

                if (GUILayout.Button(label, _styles.Button, GUILayout.Width(WaypointWidth), GUILayout.Height(30f)))
                {
                    _waypointIndex = i;
                    _waypointPickerOpen = false;
                    _routeDirty = true;
                }
            }

            if (scrolls)
            {
                GUILayout.EndScrollView();
            }
            else
            {
                GUILayout.EndVertical();
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        /// <summary>Ширина поля «Остановка» и пунктов его списка.</summary>
        private const float WaypointWidth = 220f;

        private const int WaypointRows = 5;

        private void DrawOptions()
        {
            GUILayout.BeginHorizontal();
            bool wasAscent = _ascent;
            bool wasLanding = _landing;
            bool wasAero = _aerobraking;
            bool wasReturn = _returnTrip;
            _ascent = GUILayout.Toggle(_ascent, Strings.T("optAscent"), _styles.Toggle,
                GUILayout.Width(95f));
            _landing = GUILayout.Toggle(_landing, Strings.T("optLanding"), _styles.Toggle,
                GUILayout.Width(115f));
            DrawAerobrakeToggle();
            _returnTrip = GUILayout.Toggle(_returnTrip, Strings.T("optReturn"), _styles.Toggle,
                GUILayout.Width(115f));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            if (wasAscent != _ascent || wasLanding != _landing || wasAero != _aerobraking
                || wasReturn != _returnTrip)
            {
                _routeDirty = true;
            }

            // Отдельной строкой и только в полёте: в ангаре проходить нечего,
            // а в общий ряд пятая галочка уже не влезает.
            if (!HighLogic.LoadedSceneIsFlight)
            {
                return;
            }

            GUILayout.BeginHorizontal();
            _countProgress = GUILayout.Toggle(_countProgress, Strings.T("optProgress"),
                _styles.Toggle, GUILayout.Width(260f));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // Пересчёт не здесь: _passedSteps меняет разметку строк, а менять
            // её посреди кадра нельзя - Unity сверяет проходы между собой.
            // Update подхватит на следующем кадре, задержки не видно.
        }

        /// <summary>
        /// «Аэроторможение» и «?» сразу за подписью, одним прямоугольником, как «Безопасный разворот» в Kerb
        /// Maneuvers: в раскладке кнопка отстаёт от подписи на ширину и отступы переключателя (2026-12-16).
        /// </summary>
        private void DrawAerobrakeToggle()
        {
            var content = new GUIContent(Strings.T("optAerobrake"));
            float textStart = _styles.Toggle.padding.left + _styles.Toggle.contentOffset.x;
            float textWidth = _styles.Label.CalcSize(content).x - _styles.Label.padding.horizontal;
            float checkWidth = Mathf.Ceil(textStart + textWidth + _styles.Toggle.padding.right);
            Rect row = GUILayoutUtility.GetRect(content, _styles.Toggle, GUILayout.Width(checkWidth + 24f));
            _aerobraking = GUI.Toggle(new Rect(row.x, row.y, checkWidth, row.height), _aerobraking, content,
                _styles.Toggle);
            if (GUI.Button(new Rect(row.x + checkWidth + 2f, row.y + 1f, 22f, row.height - 2f), "?", _styles.InfoButton))
            {
                _pendingAeroInfo = true;
            }
        }

        private int BodyColumn(string title, int selected, ref Vector2 scroll)
        {
            GUILayout.BeginVertical(GUILayout.Width(266f));
            GUILayout.Label(title, _styles.SectionHeader);

            scroll = GUILayout.BeginScrollView(scroll, _styles.Panel,
                GUILayout.Height(210f));

            for (int i = 0; i < _rows.Count; i++)
            {
                BodyRow row = _rows[i];
                bool isSelected = i == selected;

                // Подложка строки - отдельной обёрткой, а не через стиль
                // переключателя: там background означает графику флажка.
                GUILayout.BeginHorizontal(isSelected ? _styles.RowActive : _styles.Row,
                    GUILayout.Height(RowHeight));

                if (row.Depth > 0)
                {
                    // Отступ для спутников: видно, кто вокруг кого летает.
                    GUILayout.Space(row.Depth * 18f);
                }

                string label = row.Body.CanLand
                    ? row.Body.Name
                    : row.Body.Name + Strings.T("noLanding");

                // Кружок и подпись - раздельно, обе на всю высоту строки:
                // иначе подпись съезжает ниже центра кружка.
                if (GUILayout.Toggle(isSelected, GUIContent.none, _styles.Radio,
                        GUILayout.Height(RowHeight)) && !isSelected)
                {
                    selected = i;
                    _routeDirty = true;
                }
                GUILayout.Space(6f);
                GUILayout.Label(label, _styles.ListLabel, GUILayout.Height(RowHeight));

                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();

                // Клик по всей строке, а не только по кружку. GetLastRect даёт
                // прямоугольник только что нарисованной обёртки.
                Rect rowRect = GUILayoutUtility.GetLastRect();
                if (Event.current.type == EventType.MouseDown
                    && rowRect.Contains(Event.current.mousePosition))
                {
                    selected = i;
                    _routeDirty = true;
                    Event.current.Use();
                }
            }

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            return selected;
        }

        private void DrawResult()
        {
            if (_fromIndex < 0 || _toIndex < 0)
            {
                GUILayout.Label(Strings.T("pickBodies"), _styles.WarningLabel);
                return;
            }

            IBodyData from = _rows[_fromIndex].Body;
            IBodyData to = _rows[_toIndex].Body;

            GUILayout.Label(from.Name + "  →  " + to.Name, _styles.SectionHeader);

            RecomputeRouteIfNeeded(from, to);

            if (_route == null)
            {
                GUILayout.Label(Strings.T("noRoute"), _styles.WarningLabel);
                return;
            }

            DrawSteps();
        }

        /// <summary>
        /// Пересчитывает маршрут, когда изменился выбор или галочки.
        /// Каждый кадр считать незачем - Дейкстра дешёвая, но и не бесплатная.
        /// </summary>
        private void RecomputeRouteIfNeeded(IBodyData from, IBodyData to)
        {
            if (!_routeDirty || _graph == null)
            {
                return;
            }

            var options = new RouteOptions
            {
                Aerobraking = _aerobraking,
                ReturnTrip = _returnTrip,
            };

            var chain = new List<NodeId> { new NodeId(from.Id, StartNode(from)) };

            if (_waypointIndex >= 0 && _waypointIndex < _rows.Count)
            {
                IBodyData via = _rows[_waypointIndex].Body;
                chain.Add(new NodeId(via.Id, WaypointNode(via)));
            }

            chain.Add(new NodeId(to.Id, TargetNode(to)));

            _baseRoute = RouteFinder.Find(_graph, chain, options);
            // Пройденное считалось по прежнему маршруту, у нового оно ещё не известно.
            _passedSteps = 0;
            _route = WithWindows();

            // Остановка могла совпасть с только что выбранным телом - тогда она
            // теряет смысл и снимается молча.
            if (_waypointIndex == _fromIndex || _waypointIndex == _toIndex
                || !WaypointCandidates().Contains(_waypointIndex))
            {
                _waypointIndex = -1;
            }

            _routeDirty = false;

            _routeSignature = StageLedger.SignatureOf(_route.Steps);
            _routeVessel = FlightGlobals.ActiveVessel != null
                ? FlightGlobals.ActiveVessel.id
                : System.Guid.Empty;

            // Выбор игрока запоминается за кораблём: маршрут - это план
            // миссии, а не следствие того, где судно оказалось сейчас.
            SavePlan();

            // Ручная отметка была сделана для другого набора шагов и теперь
            // указывает не туда. Автоматика разберётся заново.
            _manualPassed = -1;

            // Выделение - тоже по номерам шагов прежнего маршрута.
            _picked.Clear();

            // Прогресс считался для прежнего маршрута - в новом столько шагов
            // может и не быть. Иначе кадр рисуется с чужой отметкой.
            UpdateProgress();
        }

        /// <summary>
        /// Маршрут с перелётами между планетами по окнам запуска - общим с
        /// Kerb Window Finder (решено 2026-10-26): разгон с низкой круговой
        /// орбиты 0° и торможение на низкую орбиту цели в ближайшее окно, у
        /// следующих перелётов - в первое окно после прилёта.
        /// </summary>
        private Route WithWindows()
        {
            _travelNote = null;
            _fastAero = false;
            if (_baseRoute == null || _graph == null)
            {
                _windowLegs.Clear();
                _windowNotes.Clear();
                return _baseRoute;
            }

            double now = LaunchScan.Now;
            TravelMode mode = TravelState.Mode;
            _travelPassed = PassedForTravel();
            if (_travelBase != _baseRoute)
            {
                _travels.Clear();
                _travelBase = _baseRoute;
                _bum = false;
            }

            // Все тарифы считаются разом: строки стоят рядом.
            var variants = new Dictionary<TravelMode, RouteTravel>();
            bool again = false;
            bool searching = false;
            foreach (TravelMode each in new[] { TravelMode.Economy, TravelMode.Fast, TravelMode.Full })
            {
                if (each != TravelMode.Economy && !TravelState.Budget.Known)
                {
                    continue;
                }
                RouteTravel made = Travel(each, now, null);

                // Быстрое окно ищется заново (сменился запас) - пока прежние числа, а не скачок к экономным и обратно.
                bool fastOnly = made.Pending && !made.Legs.Exists(leg => leg.Source == LegSource.Pending);
                again |= made.Pending;
                RouteTravel old;
                if (!made.Pending)
                {
                    _travels[each] = made;
                }
                else if (fastOnly && _travels.TryGetValue(each, out old))
                {
                    made = old;
                }
                else if (each == mode)
                {
                    searching = fastOnly;
                }
                variants[each] = made;
            }
            _travelSearching = again;

            RouteTravel bum = null;
            WindowLeg first = variants[TravelMode.Economy].Legs.Find(leg => leg.First && !leg.IsReturn);
            if (first != null && first.Window != null)
            {
                LaunchWindow cheaper = CheaperWindow(first, now);
                if (cheaper != null)
                {
                    bum = Travel(TravelMode.Economy, now, cheaper);
                }
            }

            List<List<TariffLine>> offers = OfferLines(variants, bum);
            // «На все 100!» выбраны, а такой строки нет ни у одного участка - быстрый вариант один и зовётся «Премиум».
            if (mode == TravelMode.Full && variants.ContainsKey(TravelMode.Fast)
                && !offers.Exists(leg => leg.Exists(l => l.Tariff == Tariff.Full))
                && offers.Exists(leg => leg.Exists(l => l.Tariff == Tariff.Premium && l.Mode == TravelMode.Fast)))
            {
                mode = TravelMode.Fast;
            }
            RouteTravel travel = _bum && bum != null ? bum : variants[mode];
            BuildOffers(offers, travel);

            _windowLegs.Clear();
            _windowLegs.AddRange(travel.Legs);
            Route route = WithMoonPlans(travel.Route, _windowLegs);
            if (mode != TravelMode.Economy && travel != bum)
            {
                _travelNote = searching ? TravelStrings.T("searching")
                    : travel.Pending ? null
                    : travel.Verdict == TravelVerdict.TooFar
                        ? TravelStrings.ShortRoute(travel.Shortage)
                        : TravelBar.Verdict(travel.Verdict, travel.Shortage, _returnTrip);
                _fastAero = _windowLegs.Exists(leg => leg.Window != null && leg.Window.Limit > 0.0
                                                     && leg.Window.LimitBy == WindowCost.Ejection);
            }
            _travelVersion = TravelState.Version;
            _windowVersion = WindowStore.Version;
            _windowSecond = (long)System.Math.Floor(now);
            RefreshWindowNotes(now);
            return route;
        }

        /// <summary>Маршрут одного режима. <paramref name="cheaper"/> - окно первого участка вместо ближайшего.</summary>
        private RouteTravel Travel(TravelMode mode, double now, LaunchWindow cheaper)
        {
            int leg = 0;
            return RouteTravel.Apply(_baseRoute, _graph, now,
                (string fromId, string toId, double notBefore, out LaunchWindow window) =>
                {
                    if (cheaper != null && leg++ == 0)
                    {
                        window = cheaper;
                        return true;
                    }
                    return WindowStore.Planets(fromId, toId, now, notBefore, out window);
                },
                (string fromId, string toId, double notBefore, LaunchWindow economy, double limit, WindowCost by,
                        out LaunchWindow window) =>
                    WindowStore.FastPlanets(fromId, toId, now, notBefore, economy, limit, by, out window),
                TravelState.Budget, mode, _travelPassed, WithMoonPlans);
        }

        /// <summary>Тарифы каждого участка; у участка без окна - пусто.</summary>
        private List<List<TariffLine>> OfferLines(Dictionary<TravelMode, RouteTravel> variants, RouteTravel bum)
        {
            RouteTravel economy = variants[TravelMode.Economy];
            var all = new List<List<TariffLine>>();
            for (int k = 0; k < economy.Legs.Count; k++)
            {
                all.Add(economy.Legs[k].Window == null
                    ? new List<TariffLine>()
                    : Tariffs.Lines(
                        k == 0 ? Quote(bum, k) : new TariffLine(), Quote(economy, k),
                        Quote(Variant(variants, TravelMode.Fast), k), Quote(Variant(variants, TravelMode.Full), k)));
            }
            return all;
        }

        /// <summary>Строки тарифов под разгоном каждого участка, где есть из чего выбирать.</summary>
        private void BuildOffers(List<List<TariffLine>> all, RouteTravel picked)
        {
            _offers.Clear();
            _offerRows = 0;
            GameCalendar calendar = AtlasScan.Calendar();
            var steps = new List<int>();
            for (int i = 0; picked.Route != null && i < picked.Route.Steps.Count; i++)
            {
                if (picked.Route.Steps[i].Kind == ManeuverKind.TransferBurn)
                {
                    steps.Add(i);
                }
            }

            for (int k = 0; k < steps.Count && k < picked.Legs.Count && k < all.Count; k++)
            {
                List<TariffLine> lines = all[k];
                if (lines.Count < 2)
                {
                    continue;
                }
                var offers = new List<Offer>(lines.Count);
                foreach (TariffLine line in lines)
                {
                    offers.Add(new Offer
                    {
                        Tariff = line.Tariff,
                        Mode = line.Mode,
                        Name = TravelBar.Name(line.Tariff),
                        Dv = Number("{0:N0}", line.Dv),
                        Flight = Duration(line.Window.FlightTime, calendar),
                        Picked = line.Window == picked.Legs[k].Window,
                    });
                }
                _offers[steps[k]] = offers;
                _offerRows += offers.Count;
            }
        }

        private static RouteTravel Variant(Dictionary<TravelMode, RouteTravel> variants, TravelMode mode)
        {
            RouteTravel found;
            return variants.TryGetValue(mode, out found) ? found : null;
        }

        /// <summary>Цена участка по тарифу: разгон и всё торможение у его цели.</summary>
        private TariffLine Quote(RouteTravel travel, int index)
        {
            var line = new TariffLine();
            if (travel == null || index >= travel.Legs.Count || travel.Legs[index].Window == null)
            {
                return line;
            }
            Route route = WithMoonPlans(travel.Route, travel.Legs);
            int leg = -1;
            double dv = 0.0;
            foreach (Step step in route.Steps)
            {
                if (step.Kind == ManeuverKind.TransferBurn)
                {
                    if (++leg == index)
                    {
                        dv = step.DvMax;
                    }
                    continue;
                }
                if (leg != index)
                {
                    continue;
                }
                if (step.BodyId != travel.Legs[index].ToId
                    || step.Kind != ManeuverKind.PlaneChange && step.Kind != ManeuverKind.Capture
                    && step.Kind != ManeuverKind.Circularize)
                {
                    break;
                }
                dv += step.DvMax;
            }
            line.Window = travel.Legs[index].Window;
            line.Dv = dv;
            return line;
        }

        /// <summary>
        /// Сколько шагов позади для расчёта запаса. Без галочки «Учитывать пройденное» маршрут показан целиком, но корабль
        /// на орбите тела старта взлёт уже оплатил, и вычитать его из остатка нельзя.
        /// </summary>
        private int PassedForTravel()
        {
            if (_passedSteps > 0 || _baseRoute.Steps.Count == 0 || _baseRoute.Steps[0].Kind != ManeuverKind.Ascent
                || !HighLogic.LoadedSceneIsFlight || TravelState.Budget.Ground != null)
            {
                return _passedSteps;
            }
            Vessel vessel = FlightGlobals.ActiveVessel;
            return vessel != null && vessel.situation == Vessel.Situations.ORBITING
                   && vessel.mainBody.bodyName.ToLowerInvariant() == _baseRoute.From.BodyId
                ? 1
                : 0;
        }

        /// <summary>
        /// Отлёт со спутника к другой планете - по плану отлёта, тому же, что у Kerb Window Finder и у узла
        /// (2026-12-16). Строки те же, что по карте, меняются только числа: прогресс полёта не сбивается.
        /// </summary>
        private Route WithMoonPlans(Route route, List<WindowLeg> legs)
        {
            _moonStates.Clear();
            _moonVersion = _moonPrices.Version;
            if (route == null)
            {
                return null;
            }

            foreach (MoonStart start in MoonPrice.Starts(route, legs, _graph.Bodies))
            {
                MoonDeparturePlan plan;
                bool ship;
                bool done = WindowStore.MoonPlan(_moonPrices, start.MoonId, start.Leg.ToId, start.Leg.Window, out plan,
                    out ship);
                if (plan != null)
                {
                    route = MoonPrice.InRows(route, start, plan);
                }
                _moonStates.Add(new KeyValuePair<string, string>(start.MoonId,
                    plan != null ? (ship ? "winMoonShip" : "winMoonLow") : done ? "winMoonNone" : "winMoonWait"));
            }
            return route;
        }

        /// <summary>
        /// Окна досчитались или время ушло - числа и подписи перелётов заново.
        /// Состав строк при этом прежний, поэтому маршрут меняется здесь, а
        /// не в отрисовке, без вреда для разметки IMGUI. Пока окно ищется,
        /// просьба повторяется каждый кадр: хранилище берёт её, когда свободно.
        /// </summary>
        private void RefreshWindows()
        {
            if (_baseRoute == null || _windowLegs.Count == 0)
            {
                return;
            }

            WindowStore.Pump();
            double now = LaunchScan.Now;
            _moonPrices.Pump(now, Time.realtimeSinceStartup);
            bool picked = _pendingBum.HasValue;
            if (picked)
            {
                _bum = _pendingBum.Value;
                _pendingBum = null;
            }
            bool waiting = picked || _travelSearching || TravelState.Version != _travelVersion
                || TravelState.Mode != TravelMode.Economy && _travelPassed != PassedForTravel()
                || _windowLegs.Exists(leg => leg.Source == LegSource.Pending);
            if (waiting || WindowStore.Version != _windowVersion || _moonPrices.Version != _moonVersion
                || (long)System.Math.Floor(now) != _windowSecond
                // Строки тарифов хранят готовый текст. Без пересборки они держали прежний язык до следующей
                // секунды игры, а на паузе и дольше (2026-12-25: японское окно с португальскими тарифами).
                || _windowLang != Strings.Current)
            {
                _route = WithWindows();
            }
        }

        /// <summary>Подписи под таблицей: по какому окну посчитан каждый перелёт и когда оно.</summary>
        private void RefreshWindowNotes(double now)
        {
            _windowNotes.Clear();
            _windowLang = Strings.Current;
            if (_windowLegs.Count == 0)
            {
                return;
            }

            // 2026-12-24, снимок автора: по строке на участок и на спутник, шесть почти одинаковых фраз. Теперь сроки - одной
            // строкой, спутники с одинаковой оговоркой - одной; «с другой орбиты цена другая» ушло в справку.
            GameCalendar calendar = AtlasScan.Calendar();
            var dated = new List<string>();
            foreach (WindowLeg leg in _windowLegs)
            {
                string pair = BodyName(leg.FromId) + " → " + BodyName(leg.ToId);
                LaunchWindow w = leg.Window;
                switch (leg.Source)
                {
                    case LegSource.Pending:
                        _windowNotes.Add(string.Format(Strings.T("winPending"), pair));
                        break;
                    case LegSource.NoWindow:
                        _windowNotes.Add(string.Format(Strings.T("winNone"), pair));
                        break;
                    default:
                        bool open = leg.First && now >= w.OpensAt;
                        double left = open ? w.ClosesAt - now
                            : leg.First ? w.Departure - now : System.Math.Max(w.Departure, leg.NotBefore) - now;
                        dated.Add(string.Format(Strings.T(open ? "winOpen" : "winIn"), pair, Duration(left, calendar)));
                        break;
                }
            }
            if (dated.Count > 0)
            {
                _windowNotes.Insert(0, string.Format(Strings.T("windows"), string.Join(", ", dated.ToArray())));
            }

            var moons = new SortedDictionary<string, List<string>>(System.StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> moon in _moonStates)
            {
                List<string> names;
                if (!moons.TryGetValue(moon.Value, out names))
                {
                    moons[moon.Value] = names = new List<string>();
                }
                names.Add(BodyName(moon.Key));
            }
            foreach (KeyValuePair<string, List<string>> group in moons)
            {
                _windowNotes.Add(string.Format(Strings.T(group.Key), string.Join(", ", group.Value.ToArray())));
            }
        }

        /// <summary>Дешёвое окно года для первого участка - «Бомж-тур»; <c>null</c> - нет или ещё ищется.</summary>
        private LaunchWindow CheaperWindow(WindowLeg leg, double now)
        {
            IBodyData target = _graph.Bodies.ById(leg.ToId);
            // Только _baseRoute: зовётся изнутри WithWindows, когда _route ещё не присвоен. С _route 0.8.5
            // падала, если окно к первому счёту уже было в хранилище, и вкладка рассыпалась (2026-12-18).
            bool byAir = _baseRoute.Options != null && _baseRoute.Options.Aerobraking && target != null
                && target.CanAerobrake();
            return WindowStore.CheaperPlanets(leg.FromId, leg.ToId, now, AtlasScan.Calendar().Year, byAir);
        }

        /// <summary>Срок по календарю игры - как в Kerb Window Finder и справочнике.</summary>
        private static string Duration(double seconds, GameCalendar calendar)
        {
            return FactSheet.Duration(AtlasTab.Language, System.Math.Max(0.0, seconds), calendar);
        }

        /// <summary>
        /// Откуда стартуем.
        /// <para>
        /// Взлёт и посадка - РАЗНЫЕ галочки: старт может быть с поверхности,
        /// а цель орбитальной, и наоборот. Одна общая галочка на оба конца
        /// делала невозможным частый случай «станция уже на орбите» и
        /// выбрасывала из таблицы шаг взлёта - самую дорогую часть бюджета.
        /// </para>
        /// <para>
        /// Обратный путь отдельной галочки не требует: он возвращается в ту
        /// же точку, откуда стартовали. Если был взлёт - значит и садится.
        /// </para>
        /// </summary>
        private NodeKind StartNode(IBodyData body)
        {
            return body.CanLand && _ascent ? NodeKind.Surface : NodeKind.Low;
        }

        /// <summary>Куда прилетаем: на поверхность или на низкую орбиту.</summary>
        private NodeKind TargetNode(IBodyData body)
        {
            return body.CanLand && _landing ? NodeKind.Surface : NodeKind.Low;
        }

        /// <summary>
        /// Куда прилетаем НА ОСТАНОВКЕ - со своей галочкой, отдельной от
        /// конечной цели.
        /// <para>
        /// Раньше обе точки подчинялись одной галочке «Посадка», и это
        /// оказалось слишком грубо: «сесть на Муну, взлететь и лететь дальше на
        /// Минмус» и «пройти мимо Муны, сесть на Минмусе» - разные миссии с
        /// разной ценой, а выразить обе одним переключателем нельзя.
        /// </para>
        /// </summary>
        private NodeKind WaypointNode(IBodyData body)
        {
            return body.CanLand && _waypointLanding ? NodeKind.Surface : NodeKind.Low;
        }

        /// <summary>
        /// Справка вместо основного содержимого, а не поверх него: окно и так
        /// высокое, а всплывающая панель перекрыла бы то, о чём объясняет.
        /// Разделитель над ней рисует хозяин окна - под ярлыками вкладок.
        /// </summary>
        private void DrawHelp()
        {
            // Под прокруткой - разделитель, кнопка «назад» и нижнее поле окна.
            _scrollHelp = GUILayout.BeginScrollView(_scrollHelp, _styles.Panel,
                GUILayout.Height(Host.WindowRect.height - Host.ContentTop - 93f));

            foreach (HelpText.Section section in HelpText.Sections)
            {
                GUILayout.Label(section.Title, _styles.SectionHeader);
                GUILayout.Label(section.Body, _styles.Paragraph);
                GUILayout.Space(4f);
            }
            global::KerbNavigator.Ui.SupportLink.DrawInHelp(_styles.SectionHeader, _styles.Paragraph, _styles.Button);

            GUILayout.EndScrollView();

            _styles.DrawSeparator();
            if (GUILayout.Button(Strings.T("backToRoute"), _styles.Button))
            {
                _helpOpen = false;
            }
        }

        private void DrawSteps()
        {
            // Окно подгоняется под число шагов и под экран (2026-10-29), поэтому
            // прокрутка появляется только на очень длинных маршрутах - или когда
            // иначе низ окна ушёл бы за край экрана.


            _stepsDrawn = StepAreaHeight();
            _scrollSteps = GUILayout.BeginScrollView(_scrollSteps, _styles.Panel,
                GUILayout.Height(_stepsDrawn));

            float maneuverWidth, valueWidth, bodyWidth;
            bool marks;
            ColumnWidths(out maneuverWidth, out valueWidth, out bodyWidth, out marks);
            bool returnHeaderShown = false;
            bool partialAscent = false;
            for (int i = 0; i < _route.Steps.Count; i++)
            {
                Step step = _route.Steps[i];
                if (step.IsReturn && !returnHeaderShown)
                {
                    GUILayout.Label(Strings.T("returnLeg"), _styles.SectionHeader);
                    returnHeaderShown = true;

                    // Клик по заголовку - весь обратный путь в сумму: сколько
                    // оставить на возвращение, видно одним щелчком.
                    Rect headerRect = GUILayoutUtility.GetLastRect();
                    if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                        && headerRect.Contains(Event.current.mousePosition))
                    {
                        PickReturnLeg();
                        Event.current.Use();
                    }
                }

                // Коррекция наклонения не рисуется своей строкой, а
                // сворачивается в следующее за ней торможение. Платится она
                // там: плоскость, не выправленная в пути, приходит лишней
                // скоростью на подлёте и целиком падает в цену захвата.
                // Отдельная строка «0 – 2520» выглядела необязательной, и
                // игрок закладывал на торможение только нижнюю границу.
                if (MergesIntoNext(i))
                {
                    continue;
                }

                // Пройденный этап остаётся в таблице: без него не видно, из
                // чего вообще состоит полёт и что уже сделано.
                bool passed = i < _passedSteps;
                Step merged = MergedPlaneChange(i);
                GUIStyle text = passed ? _styles.PassedLabel : _styles.Label;
                GUIStyle value = passed ? _styles.PassedLabel : _styles.ValueLabel;

                // У начатого подъёма в таблице стоит остаток, а не полная
                // цена: иначе строки не сходятся с «Итого» под ними.
                double? started = passed ? null : AscentRemaining(i);
                partialAscent |= started.HasValue;

                // Подложка без отступов: строка обязана остаться высотой
                // StepRowHeight, иначе таблица перестанет помещаться в
                // отведённую ей высоту и начнёт прокручиваться.
                GUILayout.BeginHorizontal(_picked.Contains(i) ? _styles.StepPicked : _styles.StepRow);
                // Манёвр первым: читается как «что делаем - сколько стоит».
                GUILayout.Label(ManeuverLabel(step.Kind), text, GUILayout.Width(maneuverWidth));
                GUILayout.Label(StepValue(i), value, GUILayout.Width(valueWidth));

                // Значок сразу за числом: пояснение относится к диапазону, а
                // не к строке целиком. Слот отводится всегда, пустой тоже, -
                // иначе на строках без значка столбцы правее разъезжались бы.
                // По окну запуска поворот плоскости уже в разгоне: коррекция
                // нулевая, диапазона нет - и пояснять нечего.
                if (marks)
                {
                    GUILayout.Label(
                        merged != null && merged.DvMax > 0.0
                            ? new GUIContent("?", Strings.T("planeChangeNote"))
                            : GUIContent.none,
                        _styles.HintMark, GUILayout.Width(20f));
                }

                // Ширина у названия тела фиксирована, чтобы столбец факта
                // начинался на одном месте у всех строк.
                GUILayout.Label(BodyName(step.BodyId), text, GUILayout.Width(bodyWidth));

                if (passed)
                {
                    double? spent = SpentOn(i);

                    GUILayout.Label(
                        spent.HasValue
                            ? Number(Strings.T("actualSpent"), spent.Value)
                            : Strings.T("passed"),
                        _styles.PassedNote);
                }
                else if (step.Aerobraked && step.DvBeforeAerobraking > 0.0)
                {
                    // 2026-12-24, автор: цена двигателем у каждой строки «0 (аэро)». Раньше порог был 1 500 м/с, и у Джула приписка была,
                    // а у Дюны, где на посадку воздуха не хватает, - нет.
                    // Цена двигателем - в конце строки, а не в столбце чисел: вместе с «0 (аэро)»
                    // она раздувала столбец, и таблица получала горизонтальную прокрутку
                    // (автор, 2026-12-22).
                    GUILayout.Label(
                        Number(Strings.T("aeroEngine"), step.DvBeforeAerobraking),
                        _styles.WarningNote);
                }


                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();

                Rect rowRect = GUILayoutUtility.GetLastRect();
                Event e = Event.current;
                if (e.type == EventType.MouseDown && rowRect.Contains(e.mousePosition))
                {
                    if (e.button == 0)
                    {
                        // Левый клик - в сумму или из неё, в любой сцене.
                        // Строка суммы появится со следующего кадра: после
                        // Use() остаток прохода раскладку не сверяет.
                        TogglePick(i);
                        e.Use();
                    }
                    else if (e.button == 1 && HighLogic.LoadedSceneIsFlight && _countProgress)
                    {
                        // Правый клик - ручная отметка: всё до строки
                        // включительно пройдено. Повторный правый клик по той
                        // же строке возвращает автоматику, поэтому испортить
                        // ничего нельзя. Пересчёт не здесь: _passedSteps
                        // меняет разметку строк, а менять её посреди кадра
                        // нельзя. Update подхватит.
                        _manualPassed = _manualPassed == i + 1 ? -1 : i + 1;
                        e.Use();
                    }
                }
                List<Offer> offers;
                if (!passed && _offers.TryGetValue(i, out offers))
                {
                    foreach (Offer offer in offers)
                    {
                        DrawOffer(offer, maneuverWidth, valueWidth);
                    }
                }
            }

            GUILayout.EndScrollView();

            // Сразу под таблицей с её «0 (аэро)»: предупреждение - о том, чему этот ноль верит.
            if (_fastAero)
            {
                GUILayout.Label(TravelStrings.T("aeroFast"), _styles.WarningLabel);
            }

            DrawPickedSum();

            foreach (string note in _windowNotes)
            {
                GUILayout.Label(note, _styles.WarningLabel);
            }

            // Вне прокрутки: высота области рассчитана по числу шагов, и лишняя
            // строка внутри неё заставила бы таблицу прокручиваться.
            if (partialAscent)
            {
                GUILayout.Label(Strings.T("ascentPartial"), _styles.WarningLabel);
            }

            if (_manualPassed >= 0)
            {
                GUILayout.Label(Strings.T("manualProgress"), _styles.WarningLabel);
            }


            DrawStageHint();

            double totalMin, totalMax, margin;
            RemainingTotals(out totalMin, out totalMax, out margin);

            if (margin >= 0.5)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(TravelStrings.T("reserve"), _styles.Label, GUILayout.Width(235f));
                GUILayout.Label(Number("{0:N0} ", margin), _styles.ValueLabel);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label(Strings.T("total"), _styles.SectionHeader, GUILayout.Width(235f));
            GUILayout.Label(
                totalMax > totalMin
                    ? Number("{0:N0} – {1:N0} ", totalMin, totalMax)
                    : Number("{0:N0} ", totalMin),
                _styles.SectionHeader);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            string included = Included();
            if (included != null)
            {
                GUILayout.Label(included, _styles.MutedLabel, GUILayout.Width(TravelWidth));
            }
            if (_travelNote != null)
            {
                GUILayout.Label(_travelNote, _styles.WarningLabel);
            }

            DrawVesselComparison();


            if (_route.Approximate)
            {
                GUILayout.Label(Strings.T("approximate"), _styles.WarningLabel);
            }
        }

        /// <summary>Строка тарифа под разгоном: название, цена участка и время в пути. Щелчок выбирает тариф маршрута.</summary>
        private void DrawOffer(Offer offer, float maneuverWidth, float valueWidth)
        {
            GUILayout.BeginHorizontal(offer.Picked ? _styles.StepPicked : _styles.StepRow);
            GUILayout.Space(OfferIndent);
            GUILayout.Label(offer.Name, _styles.Label, GUILayout.Width(maneuverWidth - OfferIndent));
            GUILayout.Label(offer.Dv, _styles.ValueLabel, GUILayout.Width(valueWidth));
            GUILayout.Label(offer.Flight, _styles.OfferNote);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && GUILayoutUtility.GetLastRect().Contains(e.mousePosition))
            {
                TravelState.Pick(offer.Tariff == Tariff.Premium || offer.Tariff == Tariff.Full
                    ? offer.Mode : TravelMode.Economy);
                _pendingBum = offer.Tariff == Tariff.Bum;
                e.Use();
            }
        }

        private const float OfferIndent = 16f;

        /// <summary>Ширина подписей о тарифах: две колонки тел с зазором.</summary>
        private const float TravelWidth = 542f;

        /// <summary>Что входит в «Итого» при нынешних галочках (2026-12-23): число на «Окнах запуска» считается иначе.</summary>
        private string Included()
        {
            var counted = new List<string> { TravelStrings.T("transfer") };
            var skipped = new List<string>();
            (_ascent ? counted : skipped).Add(Strings.T("optAscent"));
            (_landing ? counted : skipped).Add(Strings.T("optLanding"));
            (_aerobraking ? counted : skipped).Add(Strings.T("optAerobrake"));
            (_returnTrip ? counted : skipped).Add(Strings.T("optReturn"));
            // Всё отмечено - перечислять нечего.
            if (skipped.Count == 0)
            {
                return null;
            }
            string with = string.Join(", ", counted.ToArray());
            string without = string.Join(", ", skipped.ToArray());
            // Немецкие существительные - с большой буквы и посреди фразы.
            return Strings.Current == global::KerbNavigator.Ui.Lang.German
                ? string.Format(TravelStrings.T("included"), with, without)
                : string.Format(TravelStrings.T("included"), with.ToLower(), without.ToLower());
        }

        /// <summary>
        /// Подытоги по среде, в которой работает двигатель.
        /// <para>
        /// Нужны для проектирования ступеней: у двигателя удельный импульс в
        /// атмосфере ниже вакуумного примерно на треть, поэтому стартовые
        /// ступени считаются по ASL, а верхние - по вакууму. Из одного общего
        /// числа этого не видно, из разбивки - видно.
        /// </para>
        /// </summary>
        private void DrawStageHint()
        {
            double inAtmosphere, inVacuum;
            RemainingByEnvironment(out inAtmosphere, out inVacuum, out _);

            if (inAtmosphere <= 0.0)
            {
                return;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label(Strings.T("inAtmosphere"), _styles.Label, GUILayout.Width(235f));
            GUILayout.Label(Number("{0:N0} ", inAtmosphere), _styles.ValueLabel);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Label(Strings.T("aslHint"),
                _styles.WarningLabel);

            GUILayout.BeginHorizontal();
            GUILayout.Label(Strings.T("inVacuum"), _styles.Label, GUILayout.Width(235f));
            GUILayout.Label(Number("{0:N0} ", inVacuum), _styles.ValueLabel);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        /// <summary>
        /// Тяговооружённость стартовой ступени - проверка вместо совета.
        /// <para>
        /// Окно и раньше писало «тяговооружённость больше 1.2», но проверить
        /// это игрок должен был сам. Число лежит в данных игры: тяга ступени и
        /// масса ракеты на момент её включения.
        /// </para>
        /// <para>
        /// Считается своей формулой, а не берётся готовое <c>TWRASL</c>:
        /// стоковое значение привязано к выбранной в игре ситуации, а взлетать
        /// можно и не с Кербина. Тяжесть берётся у того тела, с которого
        /// маршрут стартует, и тяга - по его атмосфере.
        /// </para>
        /// <para>
        /// Показывается, только если подъём ещё предстоит: у корабля на орбите
        /// стартовой ступени уже нет, и разговор про отрыв от земли бессмыслен.
        /// </para>
        /// </summary>
        private void DrawLaunchTwr()
        {
            if (_passedSteps >= _route.Steps.Count
                || _route.Steps[_passedSteps].Kind != ManeuverKind.Ascent)
            {
                return;
            }

            DeltaVStageInfo launch = VesselDv.LaunchStage();
            IBodyData from = _bodies != null
                ? _bodies.ById(_route.Steps[_passedSteps].BodyId)
                : null;

            if (launch == null || from == null || launch.startMass <= 0.0f
                || from.Radius <= 0.0)
            {
                return;
            }

            double gravity = from.GravParameter / (from.Radius * from.Radius);
            double thrust = from.CanAerobrake() ? launch.thrustASL : launch.thrustVac;
            double twr = thrust / (launch.startMass * gravity);

            // Ниже единицы ракета просто не сдвинется с места. Заодно это
            // единственный случай, когда разбивке по среде верить нельзя:
            // «нижние ступени закрывают взлёт» перестаёт быть правдой.
            if (twr < 1.0)
            {
                GUILayout.Label(Number(Strings.T("twrCannotLift"), twr),
                    _styles.WarningLabel);
                return;
            }

            if (twr < 1.2)
            {
                GUILayout.Label(Number(Strings.T("twrLow"), twr),
                    _styles.WarningLabel);
            }
        }

        /// <summary>
        /// Сколько от подъёма реально осталось, если корабль уже в воздухе.
        /// <c>null</c> - поправка неприменима, берётся полная цена шага.
        /// <para>
        /// Пока апоцентр не дотянут до низкой орбиты, корабль в той части
        /// подъёма, где правят потери на тяжесть и сопротивление. Считать её
        /// формулой нельзя, там честнее эмпирическое число из карты. Но как
        /// только апоцентр выше - остаток это обычное довыведение у апоцентра,
        /// и вот оно считается точно.
        /// </para>
        /// <para>
        /// Без поправки плагин на шестидесяти километрах продолжал требовать
        /// полные 3400 и объявлял нехватку там, где запаса вдвое больше нужного.
        /// </para>
        /// </summary>
        private double? AscentRemaining(int index)
        {
            // Только БЛИЖАЙШИЙ предстоящий шаг. Без этой проверки поправка
            // цеплялась к взлёту обратного пути: корабль после захвата висит на
            // эллипсе вокруг Муны, апоцентр высокий - условие «апоцентр дотянут»
            // выполняется, и будущий взлёт с поверхности объявлялся начатым.
            // Он не начат: до него ещё садиться.
            if (index != _passedSteps)
            {
                return null;
            }

            Step step = _route.Steps[index];
            if (step.Kind != ManeuverKind.Ascent || !HighLogic.LoadedSceneIsFlight)
            {
                return null;
            }

            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || vessel.mainBody == null || vessel.orbit == null
                || vessel.LandedOrSplashed)
            {
                return null;
            }

            if (vessel.mainBody.bodyName.ToLowerInvariant() != step.BodyId)
            {
                return null;
            }

            IBodyData body = _bodies != null ? _bodies.ById(step.BodyId) : null;
            if (body == null || body.GravParameter <= 0.0)
            {
                return null;
            }

            double rAp = vessel.orbit.ApR;
            double axis = vessel.orbit.semiMajorAxis;
            if (axis <= 0.0 || rAp < body.Radius + body.LowOrbitAltitude())
            {
                return null;
            }

            double mu = body.GravParameter;
            double atApoapsis = System.Math.Sqrt(mu * (2.0 / rAp - 1.0 / axis));
            double circular = System.Math.Sqrt(mu / rAp);
            double left = circular - atApoapsis;

            return left > 0.0 ? left : 0.0;
        }

        /// <summary>
        /// Цена предстоящего шага и среда, в которой она платится. Обычно это
        /// цена из маршрута, но у начатого подъёма - только его остаток, и он
        /// выполняется у апоцентра, то есть уже в вакууме.
        /// </summary>
        private void RemainingStep(int index, out double dv, out double dvMax,
            out bool atmospheric)
        {
            Step step = _route.Steps[index];
            double? started = AscentRemaining(index);

            if (started.HasValue)
            {
                dv = started.Value;
                dvMax = started.Value;
                atmospheric = false;
                return;
            }

            dv = step.Dv;
            dvMax = step.DvMax;
            atmospheric = AirBudget.InAir(step, _bodies);
        }

        /// <summary>
        /// Предстоящее, разложенное по среде. Пройденное не в счёт: ступень на
        /// уже отработанный взлёт закладывать поздно.
        /// </summary>
        /// <param name="launch">Что из этого отработают стартовые ступени у земли - см. <see cref="AirBudget.Leading"/>.</param>
        private void RemainingByEnvironment(out double inAtmosphere, out double inVacuum, out double launch)
        {
            inAtmosphere = 0.0;
            inVacuum = 0.0;


            var costs = new List<double>();
            var air = new List<bool>();
            double[] rates = DvMargin.Rates(_route, _bodies);
            for (int i = _passedSteps; i < _route.Steps.Count; i++)
            {
                double dv, dvMax;
                bool atmospheric;
                RemainingStep(i, out dv, out dvMax, out atmospheric);
                dvMax *= 1.0 + rates[i];

                costs.Add(dvMax);
                air.Add(atmospheric);
                if (atmospheric)
                {
                    inAtmosphere += dvMax;
                }
                else
                {
                    inVacuum += dvMax;
                }
            }
            launch = AirBudget.Leading(costs, air);
        }

        /// <summary>
        /// Сравнение запаса ракеты с ценой маршрута - то, ради чего плагин и
        /// нужен в ангаре: видно сразу, хватает ли, и сколько не хватает.
        /// </summary>
        private void DrawVesselComparison()
        {
            if (!VesselDv.Available())
            {
                return;
            }

            // Запас считается по среде: маршрут уже разложен на атмосферную и
            // вакуумную части, ракета раскладывается по ним же. Сравнивать
            // вакуумный итог с маршрутом, где треть бюджета уходит на взлёт,
            // значило врать в оптимистичную сторону.
            double inAtmosphere, inVacuum, launch;
            RemainingByEnvironment(out inAtmosphere, out inVacuum, out launch);

            double available = VesselDv.InSpace() ? VesselDv.Actual() : VesselDv.Mixed(launch);
            if (available <= 0.0)
            {
                return;
            }

            // В космосе это число игры (2026-12-25, просьба автора): оно настоящее, и расхождение с панелью читается как
            // ошибка. Свой расчёт по среде - на земле, в воздухе и в ангаре.
            // 2026-12-24, снимок автора: тут стояло число игры, а под ним и над таблицей - посчитанное по среде (2 522 и
            // 2 498). Теперь одно: по нему идут «Не хватает» и «Окна запуска».
            GUILayout.BeginHorizontal();
            GUILayout.Label(Strings.T("vesselHas"), _styles.Label, GUILayout.Width(235f));
            GUILayout.Label(Number("{0:N0} ", available), _styles.ValueLabel);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            DrawLaunchTwr();

            // Сравниваем с ВЕРХНЕЙ границей: если коррекция наклонения
            // понадобится полностью, запаса должно хватить и на неё.
            double totalMin, totalMax, margin;
            RemainingTotals(out totalMin, out totalMax, out margin);
            double shortfall = totalMax - available;

            GUILayout.BeginHorizontal();
            if (shortfall > 0.0)
            {
                GUILayout.Label(Strings.T("shortBy"), _styles.SectionHeader, GUILayout.Width(235f));
                GUILayout.Label(Number("{0:N0} ", shortfall), _styles.WarningLabel);
            }
            else
            {
                GUILayout.Label(Strings.T("margin"), _styles.SectionHeader, GUILayout.Width(235f));
                GUILayout.Label(Number("+{0:N0} ", -shortfall), _styles.ValueLabel);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        /// <summary>
        /// Сворачивается ли этот шаг в следующий. Так ведёт себя коррекция
        /// наклонения перед торможением у того же тела.
        /// <para>
        /// Не сворачиваем, если прогресс прошёл ровно между ними: тогда одна
        /// половина строки была бы пройденной, а другая нет, и число в ней не
        /// сошлось бы с «Итого».
        /// </para>
        /// </summary>
        private bool MergesIntoNext(int index)
        {
            if (index + 1 >= _route.Steps.Count)
            {
                return false;
            }

            Step step = _route.Steps[index];
            Step next = _route.Steps[index + 1];

            return step.Kind == ManeuverKind.PlaneChange
                && next.Kind == ManeuverKind.Capture
                && step.BodyId == next.BodyId
                && (index < _passedSteps) == (index + 1 < _passedSteps);
        }

        /// <summary>
        /// Всплывающая подсказка от значка, на который наведён курсор.
        /// <para>
        /// Рисуется по абсолютным координатам и последней, поверх всего.
        /// Через раскладку нельзя: <c>GUI.tooltip</c> заполняется только на
        /// перерисовке, и проход раскладки увидел бы другое число элементов.
        /// </para>
        /// <para>
        /// Прямоугольник прижимается к краям окна, иначе подсказка у нижней
        /// строки уезжала бы за его границу.
        /// </para>
        /// </summary>
        private void DrawTooltip()
        {
            if (Event.current.type != EventType.Repaint
                || string.IsNullOrEmpty(GUI.tooltip))
            {
                return;
            }

            var content = new GUIContent(GUI.tooltip);
            const float width = 330f;
            float height = _styles.Tooltip.CalcHeight(content, width);

            Vector2 mouse = Event.current.mousePosition;
            float x = Mathf.Clamp(mouse.x + 14f, 4f, Host.WindowRect.width - width - 4f);
            float y = Mathf.Clamp(mouse.y + 18f, 4f, Host.WindowRect.height - height - 4f);

            GUI.Label(new Rect(x, y, width, height), content, _styles.Tooltip);
        }

        /// <summary>Коррекция, свёрнутая в этот шаг, или <c>null</c>.</summary>
        private Step MergedPlaneChange(int index)
        {
            return index > 0 && MergesIntoNext(index - 1) ? _route.Steps[index - 1] : null;
        }

        /// <summary>
        /// Строка в сумму или из неё. Свёрнутая в торможение коррекция идёт
        /// вместе с ним: в строке одно число на оба шага.
        /// </summary>
        private void TogglePick(int index)
        {
            bool on = !_picked.Contains(index);
            SetPicked(index, on);
            if (MergedPlaneChange(index) != null)
            {
                SetPicked(index - 1, on);
            }
        }

        /// <summary>Весь обратный путь в сумму, а если он уже весь там - из неё.</summary>
        private void PickReturnLeg()
        {
            bool all = true;
            for (int i = 0; i < _route.Steps.Count; i++)
            {
                if (_route.Steps[i].IsReturn && !_picked.Contains(i))
                {
                    all = false;
                    break;
                }
            }

            for (int i = 0; i < _route.Steps.Count; i++)
            {
                if (_route.Steps[i].IsReturn)
                {
                    SetPicked(i, !all);
                }
            }
        }

        private void SetPicked(int index, bool on)
        {
            if (on)
            {
                _picked.Add(index);
            }
            else
            {
                _picked.Remove(index);
            }
        }

        /// <summary>
        /// Сумма выделенных шагов и число их строк в таблице. Числа те же,
        /// что стоят в строках (<see cref="StepValue"/>): у начатого подъёма -
        /// остаток, у остальных - цена из маршрута, у пройденных тоже по плану.
        /// </summary>
        private int PickedTotals(out double min, out double max)
        {
            min = 0.0;
            max = 0.0;
            int rows = 0;

            for (int i = 0; i < _route.Steps.Count; i++)
            {
                if (!_picked.Contains(i))
                {
                    continue;
                }

                if (!MergesIntoNext(i))
                {
                    rows++;
                }

                Step step = _route.Steps[i];
                double? started = i < _passedSteps ? null : AscentRemaining(i);
                min += started ?? step.Dv;
                max += started ?? step.DvMax;
            }
            return rows;
        }

        /// <summary>
        /// Строка суммы под таблицей - только когда что-то выделено. Рядом с
        /// таблицей, а не у «Итого»: результат должен быть там, куда смотрит
        /// глаз, пока щёлкаешь по строкам.
        /// </summary>
        private void DrawPickedSum()
        {
            if (_picked.Count == 0)
            {
                return;
            }

            double min, max;
            int rows = PickedTotals(out min, out max);

            GUILayout.BeginHorizontal();
            GUILayout.Label(string.Format(Strings.T("picked"), rows), _styles.Label,
                GUILayout.Width(235f), GUILayout.Height(26f));
            GUILayout.Label(
                max > min
                    ? Number("{0:N0} – {1:N0}", min, max)
                    : Number("{0:N0}", min),
                _styles.ValueLabel, GUILayout.Height(26f));
            GUILayout.FlexibleSpace();

            // Button отдаёт true на отпускании и сам гасит событие - менять
            // состояние после него разметке не вредит.
            if (GUILayout.Button(new GUIContent("×", Strings.T("pickedClear")), _styles.Button,
                    GUILayout.Width(34f), GUILayout.Height(26f)))
            {
                _picked.Clear();
            }
            GUILayout.EndHorizontal();
        }

        /// <summary>
        /// Число в строке шага. У начатого подъёма - остаток, а не полная
        /// цена: иначе строки не сходятся с «Итого» под ними.
        /// </summary>
        private string StepValue(int index)
        {
            double? started = index < _passedSteps ? null : AscentRemaining(index);
            return started.HasValue
                ? Number("{0:N0}", started.Value)
                : FormatDv(_route.Steps[index], MergedPlaneChange(index));
        }

        /// <summary>
        /// Ширина столбцов по самой длинной подписи в каждом: постоянные 235 и 110 вместе с
        /// длинным числом не помещались в окно. «?» занимает место, только если он где-то есть.
        /// </summary>
        private void ColumnWidths(out float maneuver, out float value, out float body, out bool marks)
        {
            maneuver = 0f;
            value = 70f;
            body = 0f;
            marks = false;
            for (int i = 0; i < _route.Steps.Count; i++)
            {
                if (MergesIntoNext(i)) continue;
                Step step = _route.Steps[i];
                Step merged = MergedPlaneChange(i);
                marks |= merged != null && merged.DvMax > 0.0;
                maneuver = Mathf.Max(maneuver, TextWidth(_styles.Label, ManeuverLabel(step.Kind)));
                value = Mathf.Max(value, TextWidth(_styles.ValueLabel, StepValue(i)));
                body = Mathf.Max(body, TextWidth(_styles.Label, BodyName(step.BodyId)));
            }
            // Строки тарифов стоят в тех же столбцах, с отступом. Пока считались одни этапы, японское «エコノミー»
            // наезжало на число: названия этапов там короче названий тарифов (2026-12-25).
            foreach (List<Offer> offers in _offers.Values)
            {
                foreach (Offer offer in offers)
                {
                    maneuver = Mathf.Max(maneuver, OfferIndent + TextWidth(_styles.Label, offer.Name));
                    value = Mathf.Max(value, TextWidth(_styles.ValueLabel, offer.Dv));
                }
            }
        }

        private static float TextWidth(GUIStyle style, string text)
        {
            return style.CalcSize(new GUIContent(text)).x + 6f;
        }


        private static string FormatDv(Step step)
        {
            return FormatDv(step, null);
        }

        private static string FormatDv(Step step, Step merged)
        {
            double min = step.Dv;
            double max = step.DvMax;
            if (merged != null)
            {
                min += merged.Dv;
                max += merged.DvMax;
            }

            // Тормозит атмосфера, но свёрнутую коррекцию наклонения платят
            // двигателем - до входа в неё. Строка «0 (аэро)» прятала у Текто
            // до 840 м/с, хотя «Итого» их учитывало (2026-10-29).
            if (step.Aerobraked)
            {
                // Один проход атмосферы гасит сотни м/с, а не километры, поэтому в конце строки показана и цена двигателем
                // (см. DrawSteps).
                return max > 0.0
                    ? Number(Strings.T("aeroRange"), min, max)
                    : Strings.T("aeroZero");
            }

            if (max > min)
            {
                return Number("{0:N0} – {1:N0}", min, max);
            }
            return Number("{0:N0}", min);
        }

        /// <summary>
        /// Числа - по языку окна, как в «Окнах запуска». Без него в русском окне стояло «10,675», и читалось
        /// это как дробь (2026-12-25).
        /// </summary>
        private static string Number(string format, params object[] args)
        {
            return string.Format(AtlasText.Numbers(AtlasTab.Language), format, args);
        }

        private string BodyName(string bodyId)
        {
            IBodyData body = _bodies != null ? _bodies.ById(bodyId) : null;
            return body != null ? body.Name : bodyId;
        }

        internal static string ManeuverLabel(ManeuverKind kind)
        {
            switch (kind)
            {
                case ManeuverKind.Ascent: return Strings.T("mAscent");
                case ManeuverKind.Descent: return Strings.T("mDescent");
                case ManeuverKind.Ejection: return Strings.T("mEjection");
                case ManeuverKind.Capture: return Strings.T("mCapture");
                case ManeuverKind.Circularize: return Strings.T("mCircularize");
                case ManeuverKind.Transfer: return Strings.T("mTransfer");
                case ManeuverKind.TransferBurn: return Strings.T("mTransferBurn");
                case ManeuverKind.OrbitRaise: return Strings.T("mOrbitRaise");
                case ManeuverKind.PlaneChange: return Strings.T("mPlaneChange");
                default: return kind.ToString();
            }
        }

        /// <summary>
        /// Выгружает набор тел в JSON - автоматически и молча, один раз за
        /// сессию.
        /// <para>
        /// Кнопки под это нет намеренно: файл нужен для сверки расчётов, а не
        /// игроку. Просить нажимать её значило бы навязывать чужую задачу -
        /// и получать данные только от тех, кто догадался нажать.
        /// </para>
        /// </summary>
        private void ExportBodies()
        {
            if (_exported || _bodies == null)
            {
                return;
            }
            _exported = true;

            try
            {
                // Выгружаем и посчитанные Δv - ради сверки с картой.
                var source = new KspDeltaVSource(_bodies);
                BodyExport.DeltaV = source;
                BodyExport.DeltaVComputed = source.ComputedOnly();
                BodyExport.GameLanguage = GameLanguage();
                string path = BodyExport.Write(_bodies, KspVersion(), LoadedMods());
                Debug.Log(Tag + " набор тел выгружен: " + path);
            }
            catch (System.Exception e)
            {
                // Молча: игрок выгрузку не запрашивал, и жаловаться ему не на
                // что. Диагностика уходит в лог.
                Debug.LogError(Tag + " выгрузка не удалась: " + e);
            }
        }

        /// <summary>Язык интерфейса игры - как его сообщает сама KSP.</summary>
        private static string GameLanguage()
        {
            try { return KSP.Localization.Localizer.CurrentLanguage; }
            catch { return "unknown"; }
        }

        private static string KspVersion()
        {
            return Versioning.version_major + "." + Versioning.version_minor
                   + "." + Versioning.Revision;
        }

        /// <summary>
        /// Список загруженных модов. Нужен для происхождения данных: набор
        /// тел от установки с OPM и от стоковой - это разные наборы, и путать
        /// их нельзя.
        /// </summary>
        private static List<string> LoadedMods()
        {
            var names = new List<string>();
            foreach (AssemblyLoader.LoadedAssembly a in AssemblyLoader.loadedAssemblies)
            {
                if (!string.IsNullOrEmpty(a.name))
                {
                    names.Add(a.name);
                }
            }
            names.Sort();
            return names;
        }
    }
}
