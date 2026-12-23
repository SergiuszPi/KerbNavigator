using System;
using System.Collections.Generic;
using KerbNavigator.Spacecrafts.Bridge;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Domain.Spacecrafts;
using KerbNavigator.Spacecrafts.Ui;
using KerbNavigator.Ui;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbNavigator.Spacecrafts
{
    /// <summary>
    /// Вкладка Kerb Spacecrafts Finder - список аппаратов, бывший плагин
    /// KerbSpaceCraftsFinder.
    /// <para>
    /// Код окна перенесён как был. Кнопка, место окна, заголовок с крестиком,
    /// блокировка ввода и заставка загрузки - теперь у
    /// <see cref="KerbNavigatorLauncher"/>; здесь - колонка тел, список, подвал,
    /// подсказки и справка о теле.
    /// </para>
    /// <para>
    /// Доступна во всех игровых сценах. В цехе и ангаре - с 2026-12-22: переходить там не к чему, и переход погашен,
    /// но избранное и экипаж нужны и там.
    /// </para>
    /// <para>
    /// ГЛАВНОЕ ПРАВИЛО ОКНА: всё, что влияет на разметку, меняется в
    /// <see cref="Update"/>, а не в отрисовке. IMGUI вызывает окно несколько
    /// раз за кадр - раскладка, события, перерисовка - и сверяет проходы.
    /// Клик по звёздочке на вкладке «Избранное» убирает строку; сделай это
    /// прямо в обработке клика, и следующий проход того же кадра увидел бы
    /// другой список. Поэтому клики только ставят намерение (<c>_pending*</c>),
    /// а применяет их Update.
    /// </para>
    /// </summary>
    internal sealed class SpacecraftsTab : NavigatorTab
    {
        private const string Tag = "[KerbNavigator]";

        private const float WindowHeight = 560f;

        /// <summary>
        /// Колонка тел слева, а не вкладки в строку: с планетным паком занятых
        /// тел больше, чем влезает в ширину окна, а колонка выдерживает хоть
        /// сорок и читается как сама система - спутники с отступом под планетой.
        /// </summary>
        private const float BaseColumnWidth = 180f;
        private const float IndentPerLevel = 16f;

        /// <summary>
        /// Колонка тел шире на полосу прокрутки, и окно шире на столько же: полоса
        /// забирала эту ширину у названий и значков тел, а список справа остаётся
        /// прежней ширины (решено 2026-10-25).
        /// </summary>
        private float ColumnWidth
        {
            get { return BaseColumnWidth + Host.ScrollbarWidth; }
        }

        private const float RowHeight = 30f;
        private const float FooterHeight = 40f;

        /// <summary>Кнопка-значок в подвале: квадрат по высоте подвала.</summary>
        private const float IconButtonSize = TrackingIcons.ButtonSize;

        /// <summary>
        /// На сколько ниже места, что дала раскладка, рисуются значки подвала (2026-12-04, снимок автора: верх значков
        /// был выше верха «Закрыть»). Значок берёт место через <c>GetRect</c> без стиля, у него нет отступа, а «Закрыть» -
        /// <c>GUILayout.Button</c> со стилем скина, и раскладка сдвигает его на верхний отступ этого стиля. Величину
        /// скина не знаем (у разных скинов и масштабов разная), поэтому берём её из самой раскладки: после «Закрыть»
        /// сравниваем его верх с верхом значков и со следующего кадра рисуем значки на этой же высоте. Меняется
        /// только место рисования и нажатия, а размер и порядок в раскладке прежние, так что кадр не рассинхронизируется.
        /// </summary>
        private float _footerShift;

        /// <summary>Верх значков по раскладке в последнем кадре; меньше нуля - ещё не рисовались.</summary>
        private float _iconRowTop = -1f;

        /// <summary>
        /// Список пересобирается раз в секунду, пока окно открыто, а не по
        /// событиям игры. Так он сам переживает всё сразу: переименование,
        /// смену сферы влияния, стыковку, разрушение, - без подписки на десяток
        /// событий с разными сигнатурами. Сотня судов собирается за доли
        /// миллисекунды.
        /// </summary>
        private const float RefreshInterval = 1f;

        /// <summary>Подсказка появляется не сразу: иначе мелькает, пока курсор едет по списку.</summary>
        private const float TipDelay = 0.35f;

        /// <summary>Как часто обновлять подсказку под курсором: в полёте запасы меняются на глазах.</summary>
        private const float TipRefresh = 1f;

        private WindowStyles _styles;

        // --- Данные списка. Пересобираются в Update, отрисовка их только читает.

        private readonly FilterOptions _filter = new FilterOptions();
        private readonly Dictionary<string, Vessel> _vessels = new Dictionary<string, Vessel>();
        private readonly Dictionary<string, VesselRecord> _recordById = new Dictionary<string, VesselRecord>();
        private List<BodyGroup> _groups = new List<BodyGroup>();
        private List<VesselRecord> _shown = new List<VesselRecord>();
        private Dictionary<string, string> _bodyNames = new Dictionary<string, string>();
        private Dictionary<string, int> _depths = new Dictionary<string, int>();
        private Dictionary<string, string> _bodyParents = new Dictionary<string, string>();
        private List<BodyRow> _column = new List<BodyRow>();
        private float _nextRefresh;
        private bool _listDirty = true;

        /// <summary>Сколько аппаратов скрыто - для подписи переключателя «Показать скрытые аппараты».</summary>
        private int _hiddenCount;

        /// <summary>
        /// Обрезанные названия: название → ширина, под которую резали, и
        /// результат. Строк сотни, а замер шрифтом не бесплатен - режем заново,
        /// только когда сменилась ширина строки.
        /// </summary>
        private readonly Dictionary<string, KeyValuePair<float, string>> _fitted =
            new Dictionary<string, KeyValuePair<float, string>>();

        // --- Что показано.

        /// <summary>Тело открытой вкладки. <c>null</c> - «Избранное».</summary>
        private string _tabBody;
        private string _selectedId;
        private VesselRecord _selected;

        // Состояние кнопок подвала. Считается в Update: надпись под курсором и
        // доступность должны быть одинаковыми во всех проходах кадра.
        private bool _goToEnabled;
        private string _goToHint = string.Empty;
        private TerminateAction _terminate = TerminateAction.None;
        private string _terminateHint = string.Empty;

        /// <summary>Сколько мусора уберёт метла. Ноль - кнопка погашена.</summary>
        private int _debrisCount;
        private string _debrisHint = string.Empty;

        /// <summary>Сколько сохранений удалит дискета. Ноль - кнопка погашена.</summary>
        private int _savesCount;
        private string _savesHint = string.Empty;

        /// <summary>
        /// Когда снова прочитать папку сохранений. Это обращение к диску, а не к
        /// памяти игры, - не каждую секунду с пересборкой списка, а раз в
        /// <see cref="SavesRescan"/> секунд и сразу после очистки.
        /// </summary>
        private float _savesNext;

        private const float SavesRescan = 5f;

        /// <summary>
        /// Значки центра отслеживания, если сняты. <c>null</c> - рисуем свои
        /// (<see cref="ActionIcons"/>). Берутся в Update: первое обращение читает
        /// файлы, и делать это посреди отрисовки незачем.
        /// </summary>
        private ButtonFace _flyFace;
        private ButtonFace _terminateFace;

        /// <summary>Захват значков в этой сцене уже сделан или не удался - до следующей сцены не пытаемся.</summary>
        private bool _iconCaptureDone;

        /// <summary>Когда проверить кнопки центра отслеживания снова, если они пока скрыты.</summary>
        private float _iconCaptureNext;
        private Vector2 _scrollBodies;
        private Vector2 _scrollList;

        // --- Намерения из отрисовки, применяются в Update.

        private bool _pendingTabSet;
        private string _pendingTab;
        private string _pendingSelect;
        private string _pendingToggle;
        private string _pendingHide;
        private bool _pendingShowHiddenSet;
        private bool _pendingShowHidden;
        private bool _pendingGoTo;
        private bool _pendingTerminate;
        private bool _pendingDebris;
        private bool _pendingSaves;
        private bool _pendingClose;
        private string _pendingRename;
        private string _pendingTarget;
        private string _pendingBodyTarget;
        private string _pendingInfo;
        private bool _pendingInfoDismiss;

        /// <summary>
        /// Текущая цель и активное судно - Guid строкой; вне полёта <c>null</c>.
        /// Читаются в Update каждый кадр: цель меняется и мимо окна - с карты,
        /// клавишами, - а подсветка прицела должна быть одной во всех проходах
        /// кадра.
        /// </summary>
        private string _targetId;
        private string _activeId;

        /// <summary>
        /// Тело-цель и тело, в сфере влияния которого активное судно, -
        /// внутренние имена тел; вне полёта <c>null</c>. Читаются там же и так
        /// же, как цель-аппарат.
        /// </summary>
        private string _targetBodyId;
        private string _mainBodyId;

        /// <summary>Открытый игровой диалог переименования. Пока он есть, окна мода нет - см. <see cref="HidesWindow"/>.</summary>
        private VesselRenameDialog _renameDialog;
        private bool _renameWasOpen;

        // --- Подсказка.

        /// <summary>Аппарат под курсором. Пишется только в проходе перерисовки.</summary>
        private string _hoverId;
        private float _hoverSince;
        private TipData _tip;
        private float _tipAt;
        private readonly List<KeyValuePair<string, string>> _tipLines =
            new List<KeyValuePair<string, string>>();

        /// <summary>Первая строка подсказки - название аппарата целиком: в списке длинное обрезано.</summary>
        private string _tipTitle;

        /// <summary>Судно, подсказка которого упала: второй раз не пробуем, чтобы не сыпать в лог.</summary>
        private string _tipFailedId;

        // --- Справка о теле (§17): открывается значком «!» в строке тела.

        /// <summary>Тело открытой справки. <c>null</c> - справка закрыта.</summary>
        private string _infoBody;
        private readonly List<KeyValuePair<string, string>> _infoLines =
            new List<KeyValuePair<string, string>>();

        /// <summary>
        /// Строка тела открытой справки и сама справка - в координатах окна, из
        /// последней перерисовки. По первой справка встаёт у своей строки, по
        /// второй клик по справке не проваливается в список под ней.
        /// </summary>
        private Rect _infoAnchor;
        private Rect _infoRect;

        /// <summary>
        /// Подсказка кнопки-значка под курсором: у значка нет надписи, и только
        /// так видно, что кнопка сделает или почему она погашена. Пишется в
        /// перерисовке и рисуется в ней же.
        /// </summary>
        private string _buttonHint;
        private Rect _buttonHintRect;

        /// <summary>Открытый диалог подтверждения уничтожения. Пока он есть, окно не принимает кликов.</summary>
        private PopupDialog _dialog;

        /// <summary>
        /// Открыт диалог игры - уничтожения или переименования. Объекты Unity
        /// после уничтожения сравниваются с null, поэтому закрытый диалог
        /// здесь сам становится «нет».
        /// </summary>
        private bool StockDialogOpen
        {
            get { return _dialog != null || _renameDialog != null; }
        }

        private static VesselMarks Favorites
        {
            get
            {
                KerbSpaceCraftsFinderScenario scenario = KerbSpaceCraftsFinderScenario.Instance;
                return scenario != null ? scenario.Favorites : null;
            }
        }

        private static VesselMarks Hidden
        {
            get
            {
                KerbSpaceCraftsFinderScenario scenario = KerbSpaceCraftsFinderScenario.Instance;
                return scenario != null ? scenario.Hidden : null;
            }
        }

        public override string Title
        {
            get { return KerbNavigator.Ui.TabNames.SpacecraftsFinder; }
        }

        public override float Height
        {
            get { return WindowHeight; }
        }

        private readonly TabHelp _help = new TabHelp(SpacecraftsHelp.Texts);

        /// <summary>Экипаж аппарата - вместо списка, открывается значком кербонавта в строке (2026-12-22).</summary>
        private readonly CrewPanel _crew = new CrewPanel();
        private string _pendingCrew;

        public override bool HasHelp
        {
            get { return true; }
        }

        public override bool HelpOpen
        {
            // Панель экипажа закрывается той же стрелкой в заголовке, что и справка.
            get { return _help.Open || _crew.Open; }
            set
            {
                if (!value && !_help.Open && _crew.Open)
                {
                    _crew.RequestClose();
                }
                else
                {
                    _help.Request(value);
                }
            }
        }

        public override bool Typing
        {
            get { return _crew.Typing && Shown; }
        }

        /// <summary>
        /// Открыт диалог игры - уничтожения или переименования. IMGUI
        /// рисуется после всего интерфейса игры, и окно, окажись оно в центре
        /// экрана, закрыло бы собой диалог. Поэтому, пока диалог открыт, окна
        /// нет вовсе - с любой вкладкой.
        /// </summary>
        public override bool HidesWindow
        {
            get { return StockDialogOpen; }
        }

        /// <summary>
        /// Смена сцены. Окно остаётся открытым - после перехода к аппарату
        /// список под рукой, - но судна прежней сцены уже уничтожены, и всё,
        /// что на них ссылается, сбрасывается. Заставку загрузки и уход в
        /// редактор или главное меню ведёт хозяин окна.
        /// </summary>
        public override void OnSceneChange(GameScenes scene)
        {
            _vessels.Clear();
            _recordById.Clear();
            _hoverId = null;
            _tip = null;
            _tipFailedId = null;
            OpenInfo(null);
            _pendingInfo = null;
            _pendingInfoDismiss = false;
            _listDirty = true;
            _iconCaptureDone = false;
            _crew.Close();
            _iconCaptureNext = 0f;
        }

        /// <summary>
        /// Во всех игровых сценах; в цехе и ангаре - с 2026-12-22, переход там погашен. Карта - режим полёта,
        /// поэтому здесь её нет: она входит во <c>FLIGHT</c>.
        /// </summary>
        public override bool AvailableIn(GameScenes scene)
        {
            return scene == GameScenes.SPACECENTER
                   || scene == GameScenes.EDITOR
                   || scene == GameScenes.FLIGHT
                   || scene == GameScenes.TRACKSTATION;
        }

        /// <summary>
        /// Вкладка на экране. Окно открывает панель кнопок из своей обработки
        /// ввода, а не из OnGUI, ярлык переключает Update - поэтому
        /// пересобрать список здесь можно сразу.
        /// </summary>
        public override void OnShow(bool windowOpened)
        {
            // Папку сохранений - заново: пока вкладки не было на экране, игрок
            // мог сохраниться или загрузить другую игру.
            _savesNext = 0f;
            Rebuild();
        }

        public override void OnHide()
        {
            _hoverId = null;
            _tip = null;
            OpenInfo(null);
            _pendingInfo = null;
            _pendingInfoDismiss = false;
        }

        // -------------------------------------------------------------------
        // Состояние: всё меняется здесь
        // -------------------------------------------------------------------

        public override void Update()
        {
            TryCaptureIcons();

            // Справка закрывает собой список: подсказка и справка о теле над
            // ним больше не к месту.
            if (_help.Update())
            {
                _hoverId = null;
                _tip = null;
                OpenInfo(null);
                _pendingInfo = null;
                _pendingInfoDismiss = false;
            }

            if (!Shown)
            {
                return;
            }

            _flyFace = TrackingIcons.Fly;
            _terminateFace = TrackingIcons.Terminate;
            UpdateTargetState();
            ApplyPending();

            // Переход к далёкому аппарату только что начал смену сцены: суда
            // этой сцены доживают последние кадры, собирать из них список
            // незачем.
            if (Host.LoadingNow)
            {
                return;
            }

            // Диалог переименования закрылся - пересобрать список сразу: имя
            // или тип могли смениться, и строке незачем ждать секунду.
            bool renameOpen = _renameDialog != null;
            if (_renameWasOpen && !renameOpen)
            {
                _listDirty = true;
            }
            _renameWasOpen = renameOpen;

            if (_listDirty || Time.unscaledTime >= _nextRefresh)
            {
                Rebuild();
            }

            _crew.Update(_vessels);
            if (_crew.Open)
            {
                _hoverId = null;
                _tip = null;
            }

            UpdateTip();
        }

        /// <summary>
        /// В центре отслеживания - снять значки с его кнопок, если их ещё нет
        /// или они старого формата. Независимо от того, открыто ли окно: значки
        /// нужны и в других сценах, а снять их можно только здесь.
        /// <para>
        /// Через полторы секунды после загрузки сцены: раньше интерфейс ещё не
        /// разложен, и у кнопок нулевой размер. И только когда кнопки видны:
        /// панель действий центра отслеживания может прятаться, пока не выбран
        /// аппарат, а у скрытой кнопки не собрать ни одного слоя. Тогда захват
        /// ждёт и проверяет снова раз в секунду.
        /// </para>
        /// </summary>
        private void TryCaptureIcons()
        {
            if (_iconCaptureDone || HighLogic.LoadedScene != GameScenes.TRACKSTATION
                || Time.timeSinceLevelLoad < 1.5f || Time.unscaledTime < _iconCaptureNext)
            {
                return;
            }

            SpaceTracking ts = SpaceTracking.Instance;
            if (ts == null)
            {
                return;
            }

            if (!TrackingIconCapture.Needed)
            {
                _iconCaptureDone = true;
                return;
            }

            if (ts.FlyButton == null || ts.DeleteButton == null
                || !ts.FlyButton.gameObject.activeInHierarchy
                || !ts.DeleteButton.gameObject.activeInHierarchy)
            {
                _iconCaptureNext = Time.unscaledTime + 1f;
                return;
            }

            // Одна попытка на сцену: удачная или нет. Повторять неудачную
            // каждый кадр - это сыпать в лог одним и тем же.
            _iconCaptureDone = true;

            try
            {
                TrackingIconCapture.Capture(ts);
            }
            catch (Exception e)
            {
                // Значки - оформление: из-за них нельзя ронять центр
                // отслеживания. Не вышло - остаются нарисованные, а в логе
                // видно почему.
                Debug.LogError(Tag + " значки центра отслеживания снять не удалось: " + e);
            }
            TrackingIcons.Reload();
        }

        private void ApplyPending()
        {
            // Закрытие - первым и вместо всего остального: что бы ещё ни
            // нажали в том же кадре, окна уже нет.
            if (_pendingClose)
            {
                _pendingClose = false;
                Host.Close();
                return;
            }

            if (_pendingTabSet)
            {
                _tabBody = _pendingTab;
                _pendingTabSet = false;
                _scrollList = Vector2.zero;
                _listDirty = true;
            }

            // «!» открывает справку своего тела, повторный клик закрывает, «!»
            // другого тела - переключает. Любой другой клик в окне справку
            // закрывает (см. DrawWindow).
            if (_pendingInfo != null)
            {
                OpenInfo(_pendingInfo == _infoBody ? null : _pendingInfo);
            }
            else if (_pendingInfoDismiss)
            {
                OpenInfo(null);
            }
            _pendingInfo = null;
            _pendingInfoDismiss = false;

            if (_pendingSelect != null)
            {
                _selectedId = _pendingSelect;
                _pendingSelect = null;
                _listDirty = true;
            }

            if (_pendingToggle != null)
            {
                VesselMarks favorites = Favorites;
                if (favorites != null)
                {
                    favorites.Toggle(_pendingToggle);
                }
                _pendingToggle = null;
                _listDirty = true;
            }

            if (_pendingHide != null)
            {
                VesselMarks hidden = Hidden;
                if (hidden != null)
                {
                    hidden.Toggle(_pendingHide);
                }
                _pendingHide = null;
                _listDirty = true;
            }

            if (_pendingShowHiddenSet)
            {
                _filter.ShowHidden = _pendingShowHidden;
                _pendingShowHiddenSet = false;
                _listDirty = true;
            }

            if (_pendingGoTo)
            {
                _pendingGoTo = false;
                GoToSelected();
            }

            if (_pendingTerminate)
            {
                _pendingTerminate = false;
                TerminateSelected();
            }

            if (_pendingDebris)
            {
                _pendingDebris = false;
                CleanDebris();
            }

            if (_pendingSaves)
            {
                _pendingSaves = false;
                CleanSaves();
            }

            if (_pendingRename != null)
            {
                string id = _pendingRename;
                _pendingRename = null;
                OpenRename(id);
            }

            if (_pendingCrew != null)
            {
                _crew.Show(_pendingCrew);
                _pendingCrew = null;
                OpenInfo(null);
            }

            if (_pendingTarget != null)
            {
                string id = _pendingTarget;
                _pendingTarget = null;
                ToggleTarget(id);
                UpdateTargetState();
            }

            if (_pendingBodyTarget != null)
            {
                string id = _pendingBodyTarget;
                _pendingBodyTarget = null;
                ToggleBodyTarget(id);
                UpdateTargetState();
            }
        }

        private void UpdateTargetState()
        {
            _targetId = null;
            _activeId = null;
            _targetBodyId = null;
            _mainBodyId = null;
            if (!HighLogic.LoadedSceneIsFlight || FlightGlobals.fetch == null)
            {
                return;
            }

            Vessel active = FlightGlobals.ActiveVessel;
            _activeId = active != null ? active.id.ToString() : null;
            _mainBodyId = active != null && active.mainBody != null ? active.mainBody.bodyName : null;

            // Целью может быть и стыковочный узел судна - тогда целью считается
            // его судно: так прицел в строке подсвечен, когда игрок навёлся на
            // узел станции перед стыковкой.
            ITargetable target = FlightGlobals.fetch.VesselTarget;
            Vessel targetVessel = target != null ? target.GetVessel() : null;
            _targetId = targetVessel != null ? targetVessel.id.ToString() : null;

            // Тело и карта, и мы ставим целью само (OrbitDriver.Targetable
            // отдаёт celestialBody), так что цель-тело - это CelestialBody.
            CelestialBody targetBody = target as CelestialBody;
            _targetBodyId = targetBody != null ? targetBody.bodyName : null;
        }

        /// <summary>
        /// Назначить аппарат целью или снять цель - как пункт карты «Назначить
        /// целью» (<c>SetAsTarget.OnSelect</c>): повторный выбор снимает цель.
        /// <para>
        /// Второй аргумент - <c>true</c>, а не <c>false</c>, как у карты.
        /// <c>SetVesselTarget</c> первым делом проверяет блокировку ввода, а
        /// окно мода, пока над ним курсор, блокирует весь ввод игры: без
        /// этого клик по прицелу молча ничего бы не делал.
        /// </para>
        /// </summary>
        private void ToggleTarget(string id)
        {
            Vessel v;
            if (!HighLogic.LoadedSceneIsFlight || FlightGlobals.fetch == null
                || !_vessels.TryGetValue(id, out v) || v == null || v == FlightGlobals.ActiveVessel)
            {
                return;
            }

            bool isTarget = _targetId == id;
            FlightGlobals.fetch.SetVesselTarget(isTarget ? null : v, true);
        }

        /// <summary>
        /// Прицел - только в полёте и не у самого активного судна: цель
        /// назначают относительно аппарата, которым управляют, а в центре
        /// управления и центре отслеживания такого нет.
        /// </summary>
        private bool Targetable(VesselRecord record)
        {
            return _activeId != null && record.Id != _activeId;
        }

        /// <summary>
        /// Назначить целью тело или снять цель - тем же <c>SetVesselTarget</c>,
        /// что и аппарат (<see cref="ToggleTarget"/>). Карта ставит целью само
        /// тело: <c>OrbitDriver.Targetable</c> отдаёт <c>celestialBody</c>.
        /// </summary>
        private void ToggleBodyTarget(string bodyId)
        {
            if (!HighLogic.LoadedSceneIsFlight || FlightGlobals.fetch == null || !BodyTargetable(bodyId))
            {
                return;
            }

            CelestialBody body = FlightGlobals.GetBodyByName(bodyId);
            if (body == null)
            {
                return;
            }

            bool isTarget = _targetBodyId == bodyId;
            FlightGlobals.fetch.SetVesselTarget(isTarget ? null : body, true);
        }

        /// <summary>
        /// Прицел у тела - только в полёте и не у тела аппарата и тел выше
        /// него: с них игра цель снимает сама (<see cref="BodyTargeting"/>).
        /// </summary>
        private bool BodyTargetable(string bodyId)
        {
            return _activeId != null && BodyTargeting.Allowed(_bodyParents, _mainBodyId, bodyId);
        }

        /// <summary>
        /// Игровой диалог «Переименовать аппарат» - тот же, что по правой
        /// кнопке на кабине. <c>Vessel.RenameVessel</c> сам открывает его,
        /// блокирует ввод игры, пока диалог открыт, а по «OK» меняет имя и
        /// тип, обновляет имя в детали, давшей аппарату имя, и шлёт
        /// <c>onVesselRename</c> для других модов.
        /// <para>
        /// Работает и с выгруженным судном: тип для диалога он берёт по
        /// снимкам деталей, а новое имя и тип <c>BackupVessel</c> перенесёт в
        /// снимок при сохранении игры. Проверено инспектором по обоим методам.
        /// </para>
        /// </summary>
        private void OpenRename(string id)
        {
            Vessel v;
            if (!_vessels.TryGetValue(id, out v) || v == null)
            {
                return;
            }

            try
            {
                v.RenameVessel();
            }
            catch (Exception e)
            {
                // Тип для диалога игра выводит по деталям судна; деталь чужого
                // мода без образца могла бы её уронить. Окно от этого ломаться
                // не должно - одна строка в логе.
                Debug.LogWarning(Tag + " диалог переименования для «" + v.GetDisplayName()
                                 + "» не открылся: " + e);
                return;
            }

            // Диалог создаётся тут же, синхронно (VesselRenameDialog.Spawn), -
            // ссылка нужна, чтобы прятать окно мода, пока он открыт.
            _renameDialog = UnityEngine.Object.FindObjectOfType<VesselRenameDialog>();
        }

        /// <summary>
        /// Карандаш - только у своих аппаратов и не у кербалов на EVA: игра
        /// сама не предлагает переименовывать ни астероиды, ни кербалов.
        /// </summary>
        private bool Renamable(VesselRecord record)
        {
            // Диалогу игры нужен объект аппарата, а в цехе и ангаре их нет.
            return record.CanFly && record.Kind != CraftKind.Eva && _vessels.ContainsKey(record.Id);
        }

        private void Rebuild()
        {
            List<VesselRecord> records = VesselScan.Vessels(_vessels);
            _recordById.Clear();
            foreach (VesselRecord r in records)
            {
                _recordById[r.Id] = r;
            }

            // Скрытые - из сохранения, а оно сменилось бы вместе со сценой:
            // берутся заново при каждой пересборке.
            _filter.Hidden = Hidden;
            _hiddenCount = 0;
            foreach (VesselRecord r in records)
            {
                if (_filter.Hidden != null && _filter.Hidden.Contains(r.Id) && CraftFilter.Shown(r.Kind, _filter))
                {
                    _hiddenCount++;
                }
            }

            List<BodyNode> bodies = VesselScan.Bodies();
            List<string> order = BodyOrder.Build(bodies);
            _depths = BodyOrder.Depths(bodies);
            _bodyParents = BodyOrder.Parents(bodies);
            _bodyNames = VesselScan.BodyNames();
            _groups = VesselGrouping.ByBody(records, order, _filter);
            _column = VesselGrouping.Column(order, _groups);

            // Последний аппарат улетел с тела - вкладки больше нет, и окно
            // возвращается в «Избранное», а не показывает пустоту без названия.
            BodyGroup open = null;
            if (_tabBody != null)
            {
                open = _groups.Find(g => g.BodyId == _tabBody);
                if (open == null)
                {
                    _tabBody = null;
                }
            }

            _shown = open != null
                ? open.Vessels
                : VesselGrouping.FavoritesOf(records, Favorites, _filter);

            // Скрытый аппарат при выключенном «Показать скрытые» перестаёт быть
            // выбранным: кнопкам подвала не место действовать на невидимый.
            if (_selectedId != null && (!_recordById.TryGetValue(_selectedId, out _selected)
                                        || !CraftFilter.Shown(_selected, _filter)))
            {
                _selectedId = null;
            }
            if (_selectedId == null)
            {
                _selected = null;
            }

            UpdateActions();
            _nextRefresh = Time.unscaledTime + RefreshInterval;
            _listDirty = false;
        }

        /// <summary>
        /// Доступность кнопок подвала и их подсказки. Кнопка гаснет заранее там,
        /// где игра всё равно откажет: переход - у астероидов и текущего судна,
        /// уничтожение - у текущего и загруженного рядом.
        /// </summary>
        private void UpdateActions()
        {
            // Уборка мусора и сохранений от выбора в списке не зависит.
            UpdateDebris();
            UpdateSaves();

            _goToEnabled = false;
            // Кербонавт за бортом - тоже аппарат для игры, но не для игрока:
            // «перейти к аппарату» при выбранном Вале читалось как ошибка (2026-12-22).
            bool kerbal = _selected != null && _selected.Kind == CraftKind.Eva;
            _goToHint = Strings.T(kerbal ? "goToKerbal" : "goTo");
            _terminate = TerminateAction.None;
            _terminateHint = Strings.T("terminate");

            Vessel v;
            if (_selected != null && HighLogic.LoadedSceneIsEditor)
            {
                _goToHint = Strings.T(kerbal ? "goToEditorKerbal" : "goToEditor");
                _terminateHint = Strings.T("terminateEditor");
                return;
            }

            if (_selected == null || !_vessels.TryGetValue(_selected.Id, out v) || v == null)
            {
                _goToHint = _terminateHint = Strings.T("selectFirst");
                return;
            }

            if (!_selected.CanFly)
            {
                _goToHint = Strings.T("goToTrackOnly");
            }
            else if (HighLogic.LoadedSceneIsFlight && v == FlightGlobals.ActiveVessel)
            {
                _goToHint = Strings.T(kerbal ? "goToCurrentKerbal" : "goToCurrent");
            }
            else
            {
                _goToEnabled = true;
            }

            _terminate = VesselTerminate.Check(v);
            switch (_terminate)
            {
                case TerminateAction.StopTracking:
                    _terminateHint = Strings.T("stopTracking");
                    break;
                case TerminateAction.BlockedActive:
                    _terminateHint = Strings.T("terminateActive");
                    break;
                case TerminateAction.BlockedLoaded:
                    _terminateHint = Strings.T("terminateLoaded");
                    break;
                case TerminateAction.None:
                    _terminateHint = Strings.T("terminateNone");
                    break;
            }
        }

        private bool TerminateEnabled
        {
            get
            {
                return _terminate == TerminateAction.Terminate
                       || _terminate == TerminateAction.StopTracking;
            }
        }

        /// <summary>
        /// Сколько мусора уберёт кнопка-метла и что сказать в подсказке. Число
        /// то же, что назовёт диалог: оба считает <see cref="DebrisCleanup.Scan"/>.
        /// Кнопка гаснет, когда убирать нечего, - и подсказка говорит почему.
        /// </summary>
        private void UpdateDebris()
        {
            if (HighLogic.LoadedSceneIsEditor)
            {
                _debrisCount = 0;
                _debrisHint = Strings.T("debrisEditor");
                return;
            }

            DebrisPlan plan = DebrisCleanup.Scan();
            _debrisCount = plan.Destroy.Count;
            if (_debrisCount > 0)
            {
                _debrisHint = string.Format(Strings.T("debrisClean"), _debrisCount);
            }
            else if (plan.Nearby + plan.Crewed > 0)
            {
                _debrisHint = Strings.T("debrisKept");
            }
            else
            {
                _debrisHint = Strings.T("debrisNone");
            }
        }

        private void CleanDebris()
        {
            // Пересборка - сразу после уборки, как после корзины.
            _dialog = DebrisCleanup.Request(delegate { _listDirty = true; });
        }

        /// <summary>
        /// Сколько сохранений удалит дискета и что сказать в подсказке. Число и
        /// размер те же, что назовёт диалог: оба считает <see cref="SaveCleanup.Scan"/>.
        /// </summary>
        private void UpdateSaves()
        {
            if (Time.unscaledTime < _savesNext)
            {
                return;
            }
            _savesNext = Time.unscaledTime + SavesRescan;

            if (!SaveCleanup.Available)
            {
                _savesCount = 0;
                _savesHint = Strings.T("savesUnavailable");
                return;
            }

            SavePlan plan = SaveCleanup.Scan();
            _savesCount = plan.Delete.Count;
            _savesHint = _savesCount > 0
                ? string.Format(Strings.T("savesClean"), _savesCount, SaveCleanup.Size(plan.Bytes))
                : string.Format(Strings.T("savesNone"), SaveSweep.KeepLatest);
        }

        private void CleanSaves()
        {
            // После очистки - перечитать папку сразу, а не через пять секунд.
            _dialog = SaveCleanup.Request(delegate
            {
                _savesNext = 0f;
                _listDirty = true;
            });
        }

        private void GoToSelected()
        {
            Vessel v;
            if (_selectedId == null || !_vessels.TryGetValue(_selectedId, out v) || v == null)
            {
                return;
            }
            VesselSwitch.Request(v);
        }

        private void TerminateSelected()
        {
            Vessel v;
            if (_selectedId == null || !_vessels.TryGetValue(_selectedId, out v) || v == null)
            {
                return;
            }

            // Пересборка - сразу после уничтожения, а не через секунду: иначе
            // строка мёртвого судна ещё секунду висела бы в списке.
            _dialog = VesselTerminate.Request(v, delegate { _listDirty = true; });
        }

        /// <summary>
        /// Подсказка собирается здесь, а не в отрисовке: обход деталей судна
        /// дважды за кадр стоил бы дорого. Только для судна под курсором и не
        /// чаще раза в секунду.
        /// </summary>
        private void UpdateTip()
        {
            if (_hoverId == null)
            {
                _tip = null;
                return;
            }

            if (_tip != null && _tip.VesselId == _hoverId && Time.unscaledTime < _tipAt + TipRefresh)
            {
                return;
            }

            Vessel v;
            if (HighLogic.LoadedSceneIsEditor)
            {
                BuildSavedTip();
                return;
            }

            if (_hoverId == _tipFailedId || !_vessels.TryGetValue(_hoverId, out v) || v == null)
            {
                _tip = null;
                return;
            }

            try
            {
                _tip = VesselTip.Read(v);
                _tipAt = Time.unscaledTime;
                BuildTipLines();
            }
            catch (Exception e)
            {
                // Подсказка - побочная функция: из-за неё нельзя ронять окно.
                // Сломался один аппарат (например, деталь чужого мода с
                // необычным двигателем) - для него подсказки не будет.
                Debug.LogWarning(Tag + " подсказка для «" + v.GetDisplayName() + "» не собралась: " + e);
                _tipFailedId = _hoverId;
                _tip = null;
            }
        }

        private void BuildTipLines()
        {
            _tipLines.Clear();
            TipData tip = _tip;

            VesselRecord record;
            bool known = _recordById.TryGetValue(tip.VesselId, out record);
            _tipTitle = known ? record.Name : null;

            // Масса - первой строкой (по просьбе автора, 2026-10-29): по ней
            // прикидывают, хватит ли тяги и чем тащить, - и у астероида тоже.
            if (tip.Mass > 0.0)
            {
                Line("tipMass", string.Format(Strings.T("mass"),
                    tip.Mass.ToString(tip.Mass < 100.0 ? "N2" : "N1")));
            }

            // Тело - только на вкладке «Избранное»: на вкладке тела оно и так
            // в названии вкладки, а в избранном аппараты со всех тел вперемешку.
            if (_tabBody == null && known)
            {
                Line("tipBody", BodyName(record.BodyId));
            }

            // Орбита - по просьбе автора, 2026-11-11: до этого высоты в подсказке не было вовсе, хотя её ищут
            // первой. Целые километры, как в названии будильника: десятые у орбиты в подсказке - шум.
            if (tip.OrbitKind == TipOrbitKind.Closed)
            {
                Line("tipOrbit", string.Format(Strings.T("orbitPeAp"), tip.Periapsis / 1000.0, tip.Apoapsis / 1000.0));
            }
            else if (tip.OrbitKind == TipOrbitKind.Escape)
            {
                Line("tipOrbit", string.Format(Strings.T("orbitEscape"), tip.Periapsis / 1000.0));
            }

            if (tip.SpaceObject)
            {
                _tipLines.Add(new KeyValuePair<string, string>(Strings.T("spaceObject"), string.Empty));
                return;
            }

            Line("tipDv", FormatDv(tip.DeltaV));
            Line("tipCrew", tip.Crew > 0 ? tip.Crew.ToString() : Strings.T("crewNone"));

            // Строки ресурсов только там, где есть ёмкость: «0 / 0» у ровера без
            // монотоплива - шум, а не сведения.
            if (tip.ChargeMax > 0.0)
            {
                Line("tipCharge", string.Format(Strings.T("amount"), tip.Charge, tip.ChargeMax));
            }
            if (tip.MonoMax > 0.0)
            {
                Line("tipMono", string.Format(Strings.T("amount"), tip.Mono, tip.MonoMax));
            }

            Line("tipComms", FormatComms(tip));
            Line("tipMission", tip.MissionTime < 0.0
                ? Strings.T("notLaunched")
                : KSPUtil.PrintDateDeltaCompact(tip.MissionTime, true, false, true));
        }

        /// <summary>Подсказка в цехе и ангаре - из записи сохранения: название, тело и экипаж.</summary>
        private void BuildSavedTip()
        {
            VesselRecord record;
            if (!_recordById.TryGetValue(_hoverId, out record))
            {
                _tip = null;
                return;
            }

            _tip = new TipData { VesselId = _hoverId };
            _tipAt = Time.unscaledTime;
            _tipLines.Clear();
            _tipTitle = record.Name;
            Line("tipBody", BodyName(record.BodyId));
            int crew = CrewRename.Crew(null, CrewRename.Saved(_hoverId)).Count;
            Line("tipCrew", crew > 0 ? crew.ToString() : Strings.T("crewNone"));
        }

        private void Line(string key, string value)
        {
            _tipLines.Add(new KeyValuePair<string, string>(Strings.T(key), value));
        }

        /// <summary>
        /// Открыть справку тела (<c>null</c> - закрыть) и собрать её строки.
        /// Собираются один раз, при открытии: тела за сцену не меняются.
        /// </summary>
        private void OpenInfo(string bodyId)
        {
            _infoBody = null;
            _infoLines.Clear();
            _infoRect = new Rect();
            if (bodyId == null)
            {
                return;
            }

            BodyFacts facts;
            try
            {
                facts = BodyScan.Facts(bodyId);
            }
            catch (Exception e)
            {
                // Справка - побочная функция: тело чужого планетного пака с
                // необычным рельефом не должно ронять окно.
                Debug.LogWarning(Tag + " справка о теле «" + bodyId + "» не собралась: " + e);
                return;
            }
            if (facts == null)
            {
                return;
            }

            BodyCard card = BodyCards.Build(facts);
            _infoBody = bodyId;
            InfoLine("tipBody", BodyName(bodyId));
            InfoLine("infoAtmosphere", Strings.T(facts.Atmosphere ? "infoYes" : "infoNo"));
            if (facts.Atmosphere)
            {
                InfoLine("infoAtmosphereTop", Km(facts.AtmosphereDepth));
            }
            InfoLine("infoRadius", Km(facts.Radius));
            InfoLine("infoLowOrbit", Km(card.LowOrbitAltitude));

            if (!card.Ascent.HasValue)
            {
                InfoLine("infoLanding", Strings.T("infoNoSurface"));
                return;
            }

            // Число карты Δv - без «~», как стоковая Δv аппарата; оценка - с ней.
            string ascent = string.Format(Strings.T(card.AscentFromMap ? "dvStock" : "dvApprox"),
                card.Ascent.Value);
            InfoLine("infoLanding", card.LandsByAtmosphere ? Strings.T("infoAerobrake") : ascent);
            InfoLine("infoAscent", ascent);
        }

        private void InfoLine(string key, string value)
        {
            _infoLines.Add(new KeyValuePair<string, string>(Strings.T(key), value));
        }

        private static string Km(double meters)
        {
            return string.Format(Strings.T("km"), meters / 1000.0);
        }

        private static string FormatDv(DeltaVEstimate dv)
        {
            if (dv == null)
            {
                return Strings.T("none");
            }

            switch (dv.Source)
            {
                case DeltaVSource.Stock:
                    return string.Format(Strings.T("dvStock"), dv.Dv);
                case DeltaVSource.OneGroup:
                case DeltaVSource.SeveralGroups:
                    return string.Format(Strings.T("dvApprox"), dv.Dv);
                case DeltaVSource.JetOnly:
                    return Strings.T("dvJet");
                default:
                    return Strings.T("none");
            }
        }

        private static string FormatComms(TipData tip)
        {
            switch (tip.Comms)
            {
                case CommsState.NotSimulated:
                    return Strings.T("commsOff");
                case CommsState.Unknown:
                    return Strings.T("none");
            }

            string link = tip.Comms == CommsState.Connected
                ? string.Format(Strings.T("commsOk"), tip.Signal)
                : Strings.T("commsNo");

            string control;
            switch (tip.Control)
            {
                case ControlAmount.Full:
                    control = Strings.T("controlFull");
                    break;
                case ControlAmount.Partial:
                    control = Strings.T("controlPartial");
                    break;
                default:
                    control = Strings.T("controlNone");
                    break;
            }
            return link + " · " + control;
        }

        private string BodyName(string bodyId)
        {
            string name;
            return bodyId != null && _bodyNames.TryGetValue(bodyId, out name) ? name : bodyId;
        }

        // -------------------------------------------------------------------
        // Окно: только читает состояние
        // -------------------------------------------------------------------

        /// <summary>
        /// Содержимое вкладки. Заголовок, крестик, выбор языка, разделитель под
        /// ярлыками и перетаскивание окна - у хозяина. Пока открыт диалог
        /// игры, окно не рисуется вовсе (<see cref="HidesWindow"/>).
        /// </summary>
        public override void Draw()
        {
            Event e = Event.current;
            Vector2 mouse = e.mousePosition;

            if (_styles == null || _styles.IsStale)
            {
                _styles = new WindowStyles();
                _fitted.Clear();
            }

            if (_help.Open)
            {
                if (e.type == EventType.Repaint)
                {
                    SetHover(null);
                }
                _help.Draw(_styles, Host);
                return;
            }

            if (_crew.Open)
            {
                if (e.type == EventType.Repaint)
                {
                    SetHover(null);
                }
                _crew.Draw(_styles);
                return;
            }

            // Хозяин гасит содержимое, пока открыто меню языков; значки и
            // кнопки ниже меняют GUI.enabled сами и в конце должны вернуть
            // именно его.
            bool enabled = GUI.enabled;

            // Справка открыта - любой клик в окне её закрывает, а клик по ней
            // самой ещё и не проваливается в список под ней. «!» тела ставит
            // своё намерение позже и перебивает это (ApplyPending). Заголовок
            // и ярлыки - исключение: за заголовок окно перетаскивают, а
            // переключение вкладки справку и так закроет.
            if (_infoBody != null && e.type == EventType.MouseDown && mouse.y > Host.ContentTop)
            {
                _pendingInfoDismiss = true;
                if (_infoRect.Contains(mouse))
                {
                    e.Use();
                }
            }

            // Подсказку ставят и значки строк, и кнопки подвала - сброс один, до
            // списка.
            if (e.type == EventType.Repaint)
            {
                _buttonHint = null;
            }

            GUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));
            DrawBodies();
            GUILayout.Space(8f);
            string hovered = DrawList(mouse);
            GUILayout.EndHorizontal();

            DrawHiddenToggle();
            _styles.DrawSeparator();
            DrawFooter();

            GUI.enabled = enabled;

            if (e.type == EventType.Repaint)
            {
                // Строка под курсором определяется только в перерисовке: в
                // проходе раскладки прямоугольники ещё не посчитаны, и
                // GetLastRect возвращает мусор. Под открытой справкой список не
                // виден - и подсказок аппаратов из-под неё нет.
                if (_infoBody != null && _infoRect.Contains(mouse))
                {
                    hovered = null;
                    _buttonHint = null;
                }
                SetHover(hovered);
                DrawInfo();
                DrawTip(mouse);
                DrawButtonHint();
            }
        }

        private void DrawBodies()
        {
            GUILayout.BeginVertical(GUILayout.Width(ColumnWidth), GUILayout.ExpandHeight(true));
            _scrollBodies = GUILayout.BeginScrollView(_scrollBodies, false, false,
                GUIStyle.none, _styles.VerticalScrollbar, GUILayout.ExpandHeight(true));

            BodyItem(null, Strings.T("tabFavorites"), 0, true, true);
            foreach (BodyRow row in _column)
            {
                int depth;
                _depths.TryGetValue(row.BodyId, out depth);
                // Светило и планеты - без отступа, спутники - со ступенькой
                // под своей планетой.
                BodyItem(row.BodyId, BodyName(row.BodyId), Mathf.Max(0, depth - 1), false, row.Group != null);
            }

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        /// <summary>
        /// Строка колонки: надпись и значки справа - «!» справки (§17) у каждого
        /// тела в любой сцене и левее него, в полёте, прицел (§16). Место под
        /// прицел берётся у всех строк тел, даже где прицела нет, - как у строк
        /// аппаратов: длинные имена обрезаются по одной границе, а не по-разному
        /// при каждой смене сферы влияния. У «Избранного» значков не бывает, и
        /// места под них нет: с полосой прокрутки надпись и так впритык.
        /// <para>
        /// Разметке строка отдаёт одну ячейку, а подложка, надпись и значки
        /// рисуются в её частях: значки стоят на подложке выбранной вкладки, а
        /// не рядом с ней, и клик по ним вкладку не переключает. Строка тела
        /// без аппаратов - бледная надпись, вкладки у неё нет.
        /// </para>
        /// </summary>
        private void BodyItem(string bodyId, string title, int indent, bool favorites, bool hasTab)
        {
            bool active = hasTab && _tabBody == bodyId;
            GUILayout.BeginHorizontal();
            if (indent > 0)
            {
                GUILayout.Space(indent * IndentPerLevel);
            }

            if (favorites)
            {
                Rect icon = GUILayoutUtility.GetRect(StarIcon.Size, RowHeight,
                    GUILayout.Width(StarIcon.Size + 4f), GUILayout.Height(RowHeight));
                if (Event.current.type == EventType.Repaint)
                {
                    GUI.DrawTexture(Centered(icon, StarIcon.Size), StarIcon.Filled);
                }
            }

            // MinWidth(0) - по той же причине, что у строк списка: длинное имя
            // тела из планетного пака обрезается, а не распирает колонку.
            Rect cell = GUILayoutUtility.GetRect(GUIContent.none, _styles.BodyItem,
                GUILayout.Height(RowHeight), GUILayout.ExpandWidth(true), GUILayout.MinWidth(0f));
            GUILayout.EndHorizontal();

            Rect text = cell;
            Rect info = new Rect(cell.xMax, cell.y, 0f, cell.height);
            Rect aim = info;
            if (bodyId != null)
            {
                float slot = TargetIcon.Size + 6f;
                info = new Rect(cell.xMax - slot, cell.y, slot, cell.height);
                aim = new Rect(info.x, cell.y, 0f, cell.height);
                if (HighLogic.LoadedSceneIsFlight)
                {
                    aim = new Rect(info.x - slot, cell.y, slot, cell.height);
                }
                text.width = Mathf.Max(0f, aim.x - cell.x);
            }

            Event e = Event.current;
            bool targetable = bodyId != null && BodyTargetable(bodyId);
            bool overAim = targetable && aim.Contains(e.mousePosition);
            bool overInfo = bodyId != null && info.Contains(e.mousePosition);
            bool infoOpen = bodyId != null && bodyId == _infoBody;

            if (e.type == EventType.Repaint)
            {
                if (active)
                {
                    _styles.BodyItemActive.Draw(cell, GUIContent.none, false, false, false, false);
                }

                if (targetable)
                {
                    Texture2D sight = bodyId == _targetBodyId
                        ? TargetIcon.Active
                        : overAim && GUI.enabled ? TargetIcon.Hover : TargetIcon.Normal;
                    GUI.DrawTexture(Centered(aim, TargetIcon.Size), sight);
                }

                if (bodyId != null)
                {
                    GUI.DrawTexture(Centered(info, InfoIcon.Size),
                        infoOpen || overInfo && GUI.enabled ? InfoIcon.Hover : InfoIcon.Normal);
                }

                if (infoOpen)
                {
                    // Справка встаёт у своей строки, а строка сейчас - в
                    // координатах прокрутки колонки: переводим в координаты окна.
                    Vector2 corner = GUIUtility.GUIToScreenPoint(cell.position) - Host.WindowRect.position;
                    _infoAnchor = new Rect(corner, cell.size);
                }
            }
            else if ((overAim || overInfo) && e.type == EventType.MouseDown && e.button == 0 && GUI.enabled)
            {
                if (overInfo)
                {
                    _pendingInfo = bodyId;
                }
                else
                {
                    _pendingBodyTarget = bodyId;
                }
                e.Use();
            }

            if (!hasTab)
            {
                GUI.Label(text, title, _styles.BodyItemEmpty);
            }
            else if (GUI.Button(text, title, _styles.BodyItem))
            {
                _pendingTab = bodyId;
                _pendingTabSet = true;
            }
        }

        /// <summary>Список аппаратов открытой вкладки. Возвращает аппарат под курсором.</summary>
        private string DrawList(Vector2 windowMouse)
        {
            string hovered = null;
            GUILayout.BeginVertical(GUILayout.ExpandHeight(true));
            _scrollList = GUILayout.BeginScrollView(_scrollList, false, false,
                GUIStyle.none, _styles.VerticalScrollbar, GUILayout.ExpandHeight(true));

            if (_shown.Count == 0)
            {
                GUILayout.Label(Strings.T(_tabBody == null ? "noFavorites" : "noVessels"),
                    _styles.MutedLabel);
            }

            VesselMarks favorites = Favorites;
            VesselMarks hidden = Hidden;
            foreach (VesselRecord record in _shown)
            {
                if (DrawRow(record, favorites, hidden))
                {
                    hovered = record.Id;
                }
            }

            GUILayout.EndScrollView();
            Rect view = GUILayoutUtility.GetLastRect();
            GUILayout.EndVertical();

            // Курсор над подвалом окна в координатах прокрутки может попасть на
            // строку, которая сейчас скрыта под обрезом. Подсказка только для
            // видимых строк.
            if (Event.current.type == EventType.Repaint && !view.Contains(windowMouse))
            {
                hovered = null;
                _buttonHint = null;
            }
            return hovered;
        }

        /// <summary>
        /// Строка: имя и значки справа - цель, правка, избранное, скрыть. Клик
        /// по значку делает своё, по остальной строке - выбирает аппарат. Клик
        /// ловится по всей строке, а не только по тексту: пользователи ждут
        /// именно этого. Скрытый аппарат (виден только с «Показать скрытые
        /// аппараты») - бледной надписью и перечёркнутым глазом.
        /// </summary>
        private bool DrawRow(VesselRecord record, VesselMarks favorites, VesselMarks hiddenMarks)
        {
            bool selected = record.Id == _selectedId;
            bool favorite = favorites != null && favorites.Contains(record.Id);
            bool hidden = hiddenMarks != null && hiddenMarks.Contains(record.Id);

            GUILayout.BeginHorizontal(selected ? _styles.RowActive : _styles.Row,
                GUILayout.Height(RowHeight));
            // MinWidth(0): иначе надпись требует ширину всего имени, и при
            // появлении полосы прокрутки строка не сужается - звёздочки уезжали
            // под полосу. Само имя рисуется ниже, по готовому прямоугольнику:
            // многоточие зависит от ширины, а она известна только после раскладки.
            Rect name = GUILayoutUtility.GetRect(GUIContent.none, _styles.ListLabel,
                GUILayout.Height(RowHeight - 6f), GUILayout.ExpandWidth(true), GUILayout.MinWidth(0f));
            // Место под прицел и карандаш берётся у всех строк, даже где их нет:
            // иначе значки стояли бы не в одну колонку. Порядок - цель, экипаж, правка,
            // избранное, скрыть.
            Rect target = GUILayoutUtility.GetRect(TargetIcon.Size, RowHeight - 6f,
                GUILayout.Width(TargetIcon.Size + 6f), GUILayout.Height(RowHeight - 6f));
            Rect crew = GUILayoutUtility.GetRect(StarIcon.Size, RowHeight - 6f,
                GUILayout.Width(StarIcon.Size + 6f), GUILayout.Height(RowHeight - 6f));
            Rect pencil = GUILayoutUtility.GetRect(PencilIcon.Size, RowHeight - 6f,
                GUILayout.Width(PencilIcon.Size + 6f), GUILayout.Height(RowHeight - 6f));
            Rect star = GUILayoutUtility.GetRect(StarIcon.Size, RowHeight - 6f,
                GUILayout.Width(StarIcon.Size + 6f), GUILayout.Height(RowHeight - 6f));
            Rect eye = GUILayoutUtility.GetRect(EyeIcon.Size, RowHeight - 6f,
                GUILayout.Width(EyeIcon.Size + 6f), GUILayout.Height(RowHeight - 6f));
            GUILayout.EndHorizontal();
            Rect row = GUILayoutUtility.GetLastRect();

            Event e = Event.current;
            bool renamable = Renamable(record);
            bool targetable = Targetable(record);
            bool overRow = row.Contains(e.mousePosition);
            bool overStar = star.Contains(e.mousePosition);
            bool overEye = eye.Contains(e.mousePosition);
            bool overPencil = renamable && pencil.Contains(e.mousePosition);
            bool overTarget = targetable && target.Contains(e.mousePosition);
            bool overCrew = record.HasCrew && crew.Contains(e.mousePosition);

            if (e.type == EventType.Repaint)
            {
                Color tint = GUI.color;
                if (hidden)
                {
                    GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * 0.5f);
                }
                GUI.Label(name, FitName(record.Name, name.width), _styles.ListLabel);
                GUI.color = tint;

                if (targetable)
                {
                    Texture2D aim = record.Id == _targetId
                        ? TargetIcon.Active
                        : overTarget && GUI.enabled ? TargetIcon.Hover : TargetIcon.Normal;
                    GUI.DrawTexture(Centered(target, TargetIcon.Size), aim);
                }

                if (renamable)
                {
                    GUI.DrawTexture(Centered(pencil, PencilIcon.Size),
                        overPencil && GUI.enabled ? PencilIcon.Hover : PencilIcon.Normal);
                }

                if (record.HasCrew)
                {
                    GUI.DrawTexture(Centered(crew, StarIcon.Size),
                        VisitIcons.Get(Visit.Crew, false, overCrew && GUI.enabled));
                }

                Texture2D icon = favorite
                    ? StarIcon.Filled
                    : overStar && GUI.enabled ? StarIcon.OutlineHover : StarIcon.Outline;
                GUI.DrawTexture(Centered(star, StarIcon.Size), icon);

                bool lit = overEye && GUI.enabled;
                Texture2D look = hidden
                    ? lit ? EyeIcon.CrossedHover : EyeIcon.Crossed
                    : lit ? EyeIcon.OpenHover : EyeIcon.Open;
                GUI.DrawTexture(Centered(eye, EyeIcon.Size), look);

                // Над значком - что сделает клик по нему, вместо сведений об
                // аппарате: 2026-12-23 они всплывали и на значках, а что
                // значит сам значок, узнать было негде.
                if (GUI.enabled)
                {
                    if (overTarget)
                    {
                        RowHint(target, record.Id == _targetId ? "rowUntarget" : "rowTarget");
                    }
                    else if (overCrew)
                    {
                        RowHint(crew, "rowCrew");
                    }
                    else if (overPencil)
                    {
                        RowHint(pencil, "rowRename");
                    }
                    else if (overStar && favorites != null)
                    {
                        RowHint(star, favorite ? "rowUnfavorite" : "rowFavorite");
                    }
                    else if (overEye && hiddenMarks != null)
                    {
                        RowHint(eye, hidden ? "rowUnhide" : "rowHide");
                    }
                }
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && GUI.enabled && overRow)
            {
                // Звёздочка и глаз невозможны без сценарного модуля: пока
                // сохранение не загрузилось, отметку некуда записать. Клики по
                // значкам выбор не меняют.
                if (overStar)
                {
                    if (favorites != null)
                    {
                        _pendingToggle = record.Id;
                    }
                }
                else if (overEye)
                {
                    if (hiddenMarks != null)
                    {
                        _pendingHide = record.Id;
                    }
                }
                else if (overPencil)
                {
                    _pendingRename = record.Id;
                }
                else if (overCrew)
                {
                    _pendingCrew = record.Id;
                }
                else if (overTarget)
                {
                    _pendingTarget = record.Id;
                }
                else
                {
                    _pendingSelect = record.Id;
                }
                e.Use();
            }
            return overRow && !(overTarget || overCrew || overPencil || overStar || overEye);
        }

        /// <summary>
        /// Подсказка значка строки - та же, что у кнопок подвала. Значок стоит в
        /// координатах прокрутки списка, а рисуется подсказка в координатах окна.
        /// </summary>
        private void RowHint(Rect icon, string key)
        {
            Vector2 corner = GUIUtility.GUIToScreenPoint(icon.position) - Host.WindowRect.position;
            _buttonHint = Strings.T(key);
            _buttonHintRect = new Rect(corner, icon.size);
        }

        /// <summary>Название по ширине строки, с многоточием, если не влезло; полностью - первой строкой подсказки.</summary>
        private string FitName(string name, float width)
        {
            KeyValuePair<float, string> cached;
            if (name != null && _fitted.TryGetValue(name, out cached) && Mathf.Abs(cached.Key - width) < 0.5f)
            {
                return cached.Value;
            }

            GUIStyle style = _styles.ListLabel;
            string fitted = NameFit.Fit(name, width, s => style.CalcSize(new GUIContent(s)).x);
            if (name != null)
            {
                _fitted[name] = new KeyValuePair<float, string>(width, fitted);
            }
            return fitted;
        }

        /// <summary>
        /// «Показать скрытые аппараты» - над чертой подвала. По умолчанию
        /// выключено и не запоминается: скрытое на то и скрыто. Число
        /// скрытых - в скобках, когда они есть. Клик лишь ставит намерение -
        /// фильтр меняется в Update.
        /// </summary>
        private void DrawHiddenToggle()
        {
            string label = Strings.T("showHidden");
            if (_hiddenCount > 0)
            {
                label += " (" + _hiddenCount + ")";
            }

            GUILayout.BeginHorizontal();
            bool show = _styles.Check(_filter.ShowHidden, label);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            if (show != _filter.ShowHidden)
            {
                _pendingShowHidden = show;
                _pendingShowHiddenSet = true;
            }
        }

        private void DrawFooter()
        {
            GUILayout.BeginHorizontal(GUILayout.Height(FooterHeight));
            if (_selected != null)
            {
                GUILayout.Label(_selected.Name, _styles.Label,
                    GUILayout.Height(FooterHeight), GUILayout.ExpandWidth(true), GUILayout.MinWidth(0f));
            }
            else
            {
                GUILayout.Label(Strings.T("selectHint"), _styles.MutedLabel,
                    GUILayout.Height(FooterHeight), GUILayout.ExpandWidth(true), GUILayout.MinWidth(0f));
            }

            if (IconButton(ActionIcons.Fly, _flyFace, _goToEnabled, _goToHint))
            {
                _pendingGoTo = true;
            }
            GUILayout.Space(6f);
            if (IconButton(ActionIcons.Terminate, _terminateFace, TerminateEnabled, _terminateHint))
            {
                _pendingTerminate = true;
            }
            GUILayout.Space(6f);
            // Метла - после корзины: уничтожает весь мусор сохранения, а не
            // выбранный аппарат. Своего значка у центра отслеживания для этого
            // нет, поэтому всегда наш, поверх кнопки скина.
            if (IconButton(ActionIcons.Debris, null, _debrisCount > 0, _debrisHint))
            {
                _pendingDebris = true;
            }
            GUILayout.Space(6f);
            // Дискета - за метлой: удаляет старые сохранения игры с диска.
            if (IconButton(ActionIcons.Saves, null, _savesCount > 0, _savesHint))
            {
                _pendingSaves = true;
            }

            // «Закрыть» внизу - рядом с кнопками действий, чтобы не вести мышь
            // через всё окно к крестику. Надписью, а не значком: крестик рядом с
            // корзиной читался бы как «удалить».
            GUILayout.Space(14f);
            if (GUILayout.Button(Strings.T("close"), _styles.Button,
                    GUILayout.Height(WindowStyles.CloseHeight), GUILayout.MinWidth(WindowStyles.CloseWidth)))
            {
                _pendingClose = true;
            }

            // Верх «Закрыть» по раскладке - образец для значков (см. _footerShift). Только в Repaint:
            // в проходе Layout прямоугольники ещё не расставлены.
            if (Event.current.type == EventType.Repaint && _iconRowTop >= 0f)
            {
                _footerShift = GUILayoutUtility.GetLastRect().y - _iconRowTop;
            }
            GUILayout.EndHorizontal();
        }

        /// <summary>
        /// Кнопка-значок. Место под неё берётся из раскладки одинаково при
        /// любой доступности и любом источнике значка, а сама кнопка рисуется
        /// по прямоугольнику: так ни погашенная кнопка, ни снятый значок не
        /// меняют разметку между проходами кадра.
        /// </summary>
        /// <param name="glyph">Свой значок - поверх рамки скина.</param>
        /// <param name="face">Снятый с центра отслеживания - кнопка целиком; <c>null</c>, если не снят.</param>
        private bool IconButton(Texture2D glyph, ButtonFace face, bool enabled, string hint)
        {
            Rect rect = GUILayoutUtility.GetRect(IconButtonSize, IconButtonSize,
                GUILayout.Width(IconButtonSize), GUILayout.Height(IconButtonSize));
            if (Event.current.type == EventType.Repaint)
            {
                _iconRowTop = rect.y;
            }
            rect.y += _footerShift;

            bool was = GUI.enabled;
            GUI.enabled = was && enabled;
            Event e = Event.current;
            bool over = rect.Contains(e.mousePosition);

            // Сама кнопка вызывается всегда, при любом значке: у IMGUI номер
            // элемента должен совпадать во всех проходах кадра.
            bool clicked = GUI.Button(rect, GUIContent.none, face != null ? GUIStyle.none : _styles.Button);

            if (e.type == EventType.Repaint)
            {
                Color tint = GUI.color;
                if (face != null)
                {
                    // Значок центра отслеживания - со своим фоном и
                    // состояниями, рамка скина ему не нужна.
                    FaceImage image;
                    if (!GUI.enabled)
                    {
                        image = face.Disabled ?? face.Normal;
                        if (face.Disabled == null)
                        {
                            GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * 0.35f);
                        }
                    }
                    else if (over && Input.GetMouseButton(0))
                    {
                        image = face.Pressed;
                    }
                    else
                    {
                        image = over ? face.Hover : face.Normal;
                    }

                    // Не весь файл на всё место: 2026-11-05 так кнопка выходила 30×35
                    // рядом с рамкой соседей 37×37, а под ней лежала тень. Место кнопки
                    // и нажатие прежние, 40×40.
                    GUI.DrawTextureWithTexCoords(image.On(rect), image.Texture, image.Coords, true);
                }
                else
                {
                    // Рамку погашенной кнопки скин тушит сам, а наш значок - нет.
                    if (!GUI.enabled)
                    {
                        GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * 0.35f);
                    }
                    GUI.DrawTexture(Centered(rect, ActionIcons.Size), glyph);
                }
                GUI.color = tint;

                // Подсказка - и у погашенной кнопки: именно там она объясняет,
                // почему нажать нельзя. Но не под открытым диалогом.
                if (was && over)
                {
                    _buttonHint = hint;
                    _buttonHintRect = rect;
                }
            }

            GUI.enabled = was;
            return clicked;
        }

        /// <summary>
        /// Подсказка кнопки - над ней, прижатая к правому краю кнопки и внутрь
        /// окна: подвал внизу, и снизу места нет.
        /// </summary>
        private void DrawButtonHint()
        {
            if (string.IsNullOrEmpty(_buttonHint))
            {
                return;
            }

            var content = new GUIContent(_buttonHint);
            Vector2 size = _styles.TipText.CalcSize(content);
            RectOffset pad = _styles.TipBox.padding;
            float width = size.x + pad.left + pad.right;
            float height = size.y + pad.top + pad.bottom;

            float x = Mathf.Clamp(_buttonHintRect.xMax - width, 6f,
                Mathf.Max(6f, Host.WindowRect.width - 6f - width));
            float y = Mathf.Max(6f, _buttonHintRect.y - height - 6f);

            GUI.Box(new Rect(x, y, width, height), GUIContent.none, _styles.TipBox);
            GUI.Label(new Rect(x + pad.left, y + pad.top, size.x, size.y), content, _styles.TipText);
        }

        private void SetHover(string id)
        {
            if (id != _hoverId)
            {
                _hoverId = id;
                _hoverSince = Time.unscaledTime;
            }
        }

        /// <summary>
        /// Подсказка рисуется абсолютными GUI.Box и GUI.Label, а не GUILayout:
        /// в раскладке её нет, и проходы кадра не расходятся. Содержимое окна
        /// обрезается его прямоугольником, поэтому подсказка прижимается внутрь
        /// окна, а у нижнего края - уходит вверх от курсора.
        /// </summary>
        private void DrawTip(Vector2 mouse)
        {
            if (_hoverId == null || _tip == null || _tip.VesselId != _hoverId
                || _tipLines.Count == 0 || Time.unscaledTime - _hoverSince < TipDelay)
            {
                return;
            }

            LinesLayout layout = MeasureLines(_tipLines, _tipTitle);
            float x = mouse.x + 18f;
            float y = mouse.y + 20f;
            if (x + layout.Size.x > Host.WindowRect.width - 6f)
            {
                x = Mathf.Max(6f, Host.WindowRect.width - 6f - layout.Size.x);
            }
            if (y + layout.Size.y > Host.WindowRect.height - 6f)
            {
                y = Mathf.Max(6f, mouse.y - layout.Size.y - 8f);
            }

            DrawLines(_tipLines, layout, new Vector2(x, y), _tipTitle);
        }

        /// <summary>
        /// Справка о теле (§17) - у строки своего тела, справа от колонки,
        /// поверх списка, прижатая внутрь окна. Рамка та же, что у подсказки
        /// аппарата, но стоит до клика, а не до ухода курсора.
        /// </summary>
        private void DrawInfo()
        {
            if (_infoBody == null || _infoLines.Count == 0)
            {
                return;
            }

            LinesLayout layout = MeasureLines(_infoLines, null);
            float x = Mathf.Clamp(_infoAnchor.xMax + 8f, 6f,
                Mathf.Max(6f, Host.WindowRect.width - 6f - layout.Size.x));
            float y = Mathf.Clamp(_infoAnchor.y, Host.ContentTop,
                Mathf.Max(Host.ContentTop, Host.WindowRect.height - 6f - layout.Size.y));
            _infoRect = new Rect(x, y, layout.Size.x, layout.Size.y);
            DrawLines(_infoLines, layout, _infoRect.position, null);
        }

        /// <summary>Между столбцом названий и столбцом значений.</summary>
        private const float LinesGap = 12f;

        /// <summary>
        /// Рамка строк «название - значение»: ширины столбцов, высота строки,
        /// строка-заголовок над ними (на всю ширину), размер с полями.
        /// </summary>
        private struct LinesLayout
        {
            public float Label;
            public float Value;
            public float Line;
            public Vector2 Title;
            public Vector2 Size;
        }

        /// <param name="title">Заголовок над строками - на всю ширину рамки; <c>null</c> - без него.</param>
        private LinesLayout MeasureLines(List<KeyValuePair<string, string>> lines, string title)
        {
            var layout = new LinesLayout();
            foreach (KeyValuePair<string, string> line in lines)
            {
                Vector2 l = _styles.TipLabel.CalcSize(new GUIContent(line.Key));
                Vector2 v = _styles.TipValue.CalcSize(new GUIContent(line.Value));
                layout.Label = Mathf.Max(layout.Label, l.x);
                layout.Value = Mathf.Max(layout.Value, v.x);
                layout.Line = Mathf.Max(layout.Line, Mathf.Max(l.y, v.y));
            }
            if (!string.IsNullOrEmpty(title))
            {
                layout.Title = _styles.TipTitle.CalcSize(new GUIContent(title));
            }

            RectOffset pad = _styles.TipBox.padding;
            float width = Mathf.Max(layout.Label + LinesGap + layout.Value, layout.Title.x);
            layout.Size = new Vector2(pad.left + width + pad.right,
                pad.top + layout.Title.y + layout.Line * lines.Count + pad.bottom);
            return layout;
        }

        private void DrawLines(List<KeyValuePair<string, string>> lines, LinesLayout layout, Vector2 at, string title)
        {
            RectOffset pad = _styles.TipBox.padding;
            GUI.Box(new Rect(at, layout.Size), GUIContent.none, _styles.TipBox);
            float row = at.y + pad.top;
            if (!string.IsNullOrEmpty(title))
            {
                GUI.Label(new Rect(at.x + pad.left, row, layout.Title.x, layout.Title.y), title, _styles.TipTitle);
                row += layout.Title.y;
            }
            foreach (KeyValuePair<string, string> line in lines)
            {
                GUI.Label(new Rect(at.x + pad.left, row, layout.Label, layout.Line), line.Key, _styles.TipLabel);
                GUI.Label(new Rect(at.x + pad.left + layout.Label + LinesGap, row, layout.Value, layout.Line),
                    line.Value, _styles.TipValue);
                row += layout.Line;
            }
        }

        private static Rect Centered(Rect outer, float size)
        {
            return new Rect(outer.x + (outer.width - size) / 2f, outer.y + (outer.height - size) / 2f,
                size, size);
        }
    }
}
