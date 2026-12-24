using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Domain.Spacecrafts;
using KerbNavigator.Spacecrafts.Bridge;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Atlas
{
    /// <summary>
    /// Вкладка Kerb Atlas - справочник по телам системы Кербола.
    /// <para>
    /// Слева - колонка тел в порядке системы, как у Kerb Spacecrafts Finder:
    /// светило, планеты по удалению, спутники с отступом под своей планетой.
    /// Справа - статья выбранного тела: первым абзацем основные параметры,
    /// прочитанные из игры, за ними - текст статьи.
    /// </para>
    /// <para>
    /// Параметры из игры, а не из таблицы: с планетным паком тело могло
    /// сменить размер или орбиту, и цифры должны быть про игру игрока. Текст
    /// статьи - про исходное тело; если игра с ним разошлась, под статьёй
    /// пометка (<see cref="BodyArticles.Difference"/>).
    /// </para>
    /// <para>
    /// Доступна во всех сценах окна: справочник нужен и в ангаре, когда
    /// решаешь, куда лететь.
    /// </para>
    /// <para>
    /// У каждого тела в колонке - отметки «Посещено» (2026-10-30): с
    /// 2026-11-01 вместо одной галочки три значка - космонавт, ровер, зонд,
    /// с 2026-11-02 они с карты игры (<see cref="VisitIcons"/>, снимает
    /// <see cref="VisitIconCapture"/>). Клик ставит и снимает отметку своего вида,
    /// тело при этом не выбирается. Отметки - в сохранении, их же показывает
    /// Kerb Window Finder; в ангаре - в записи игры о модуле сохранения, с
    /// 2026-11-01 и там меняются (<see cref="Visited"/>).
    /// </para>
    /// </summary>
    internal sealed class AtlasTab : NavigatorTab
    {
        private const string Tag = "[KerbNavigator]";

        private const float WindowHeight = 600f;

        /// <summary>
        /// Колонка тел - уже, чем у списка аппаратов: месту справа нужна ширина
        /// под таблицу параметров с переносом. В строке - три значка
        /// «Посещено» (с 2026-11-01; при одной галочке колонка была 150 px). С
        /// 2026-11-02 они 24 px, а колонка та же: названиям - 112 px вместо 124,
        /// стоковым телам и телам Outer Planets Mod этого хватает.
        /// </summary>
        private const float BaseColumnWidth = 190f;

        /// <summary>Место значка «Посещено» в строке: сам значок и по пикселю с боков.</summary>
        private const float VisitSlot = VisitIcons.Size + 2f;

        private const float IndentPerLevel = 14f;
        private const float RowHeight = 28f;

        /// <summary>Ширина столбца названий в таблице параметров. Значения переносятся в своём столбце.</summary>
        private const float LabelWidth = 180f;

        /// <summary>Между колонкой тел и статьёй.</summary>
        private const float ColumnGap = 8f;

        /// <summary>
        /// Подсказка значка появляется не сразу - как подсказка аппарата у Kerb
        /// Spacecrafts Finder: значки стоят столбиками, и курсор, идущий вдоль
        /// колонки, иначе мелькал бы подсказками.
        /// </summary>
        private const float HintDelay = 0.35f;

        /// <summary>
        /// Колонка тел шире на полосу прокрутки - как у списка аппаратов: окно
        /// шире на столько же, и полоса не отнимает ширину у названий тел.
        /// </summary>
        private float ColumnWidth
        {
            get { return BaseColumnWidth + Host.ScrollbarWidth; }
        }

        /// <summary>
        /// Ширина текста статьи: окно без полей, колонки, зазора и полосы
        /// прокрутки самой статьи. Задана явно: абзац с переносом без ширины
        /// IMGUI раскладывает по самой длинной строке и уводит вправо.
        /// </summary>
        private float TextWidth
        {
            get
            {
                RectOffset pad = _styles.Window.padding;
                return Host.WindowWidth - pad.left - pad.right - ColumnWidth - ColumnGap
                       - Host.ScrollbarWidth - 2f;
            }
        }

        private WindowStyles _styles;

        // --- Колонка тел. Собирается в Update, отрисовка только читает.
        private List<string> _order = new List<string>();
        private Dictionary<string, int> _depths = new Dictionary<string, int>();

        /// <summary>
        /// Какие значки «Посещено» у тела есть - бит на вид (<see cref="Visited.Applies"/>,
        /// 2026-11-02): у светила только зонд, у газового гиганта нет ровера.
        /// Собирается с колонкой.
        /// </summary>
        private Dictionary<string, int> _kinds = new Dictionary<string, int>();
        private Dictionary<string, string> _names = new Dictionary<string, string>();
        private Vector2 _scrollBodies;

        // --- Отметки «Посещено»: берутся в Update, клик по значку - намерение.
        private VisitedBodies _visited = new VisitedBodies();
        private bool _visitedEditable;
        private string _pendingVisit;
        private Visit _pendingKind;

        /// <summary>Тело и значок под курсором, и с какого времени. Пишется в перерисовке.</summary>
        private string _hintBody;
        private Visit _hintKind;
        private float _hintSince;

        /// <summary>Значки в этой сцене сняты или снимать их незачем: одна попытка на сцену.</summary>
        private bool _iconCaptureDone;

        // --- Статья выбранного тела.
        private string _selected;
        private string _pendingSelect;
        private Vector2 _scrollArticle;
        private string _title;
        private List<Fact> _facts = new List<Fact>();
        private string[] _paragraphs = new string[0];
        private readonly List<string> _notes = new List<string>();

        /// <summary>История Игни из её мода (2026-12-23): заголовок, бывает пустым, и текст. У других тел - <c>null</c>.</summary>
        private List<KeyValuePair<string, string>> _story;
        private string _storyStage;
        private float _nextStoryCheck;

        /// <summary>С каким языком и для какого тела собрана статья: сменился любой - собрать заново.</summary>
        private Lang _builtLang;
        private string _builtFor;
        private bool _dirty = true;

        public override string Title
        {
            get { return KerbNavigator.Ui.TabNames.AtlasTab; }
        }

        public override float Height
        {
            get { return WindowHeight; }
        }

        private readonly TabHelp _help = new TabHelp(AtlasHelp.Texts);

        public override bool HasHelp
        {
            get { return true; }
        }

        public override bool HelpOpen
        {
            get { return _help.Open; }
            set { _help.Request(value); }
        }

        /// <summary>
        /// Язык окна → язык справочника. Перечисления совпадают по составу и
        /// порядку, но сопоставлены явно: домен не знает про плагин, и сдвиг
        /// одного из них не должен тихо перепутать языки.
        /// </summary>
        internal static AtlasLang Language
        {
            get
            {
                switch (ModLanguage.Current)
                {
                    case Lang.Russian: return AtlasLang.Russian;
                    case Lang.Polish: return AtlasLang.Polish;
                    case Lang.German: return AtlasLang.German;
                    case Lang.French: return AtlasLang.French;
                    case Lang.Spanish: return AtlasLang.Spanish;
                    case Lang.Italian: return AtlasLang.Italian;
                    case Lang.Portuguese: return AtlasLang.Portuguese;
                    case Lang.Japanese: return AtlasLang.Japanese;
                    case Lang.Chinese: return AtlasLang.Chinese;
                    default: return AtlasLang.English;
                }
            }
        }

        /// <summary>
        /// Тела другой сессии ушли вместе с ней: при следующем показе колонка
        /// соберётся заново. Клик по значку, не успевший примениться, - тоже:
        /// модуля сохранения, куда его записать, уже нет.
        /// </summary>
        public override void OnSceneChange(GameScenes scene)
        {
            _dirty = true;
            _pendingVisit = null;
            _hintBody = null;
            _iconCaptureDone = false;
            if (scene == GameScenes.MAINMENU)
            {
                _selected = null;
            }
        }

        public override void OnHide()
        {
            _hintBody = null;
        }

        /// <summary>
        /// При открытии окна - тело, у которого игрок сейчас: в полёте - тело
        /// аппарата, иначе - родная планета. При переключении с другой
        /// вкладки выбор остаётся прежним.
        /// </summary>
        public override void OnShow(bool windowOpened)
        {
            _dirty = true;
            if (windowOpened || _selected == null)
            {
                _pendingSelect = CurrentBody();
            }
        }

        public override void Update()
        {
            _help.Update();
            TryCaptureIcons();
            if (!Shown)
            {
                return;
            }

            // Отметку переключает Update, отрисовка только ставит намерение. В
            // ангаре модуля сохранения нет - отметка пишется в запись игры о
            // нём (Visited, 2026-11-01).
            if (_pendingVisit != null)
            {
                Visited.Toggle(_pendingVisit, _pendingKind);
                _pendingVisit = null;
            }
            _visited = Visited.Marks;
            _visitedEditable = Visited.Editable;

            if (!AtlasScan.Ready)
            {
                return;
            }

            if (_pendingSelect != null)
            {
                if (_pendingSelect != _selected)
                {
                    _selected = _pendingSelect;
                    _scrollArticle = Vector2.zero;
                }
                _pendingSelect = null;
            }

            // История звездолёта открывается по ходу игры, и окно в это время может быть открыто.
            // Смотрим и у статьи без разделов о корабле: находка или перенос могли добавить их как раз в неё.
            if (Time.unscaledTime >= _nextStoryCheck)
            {
                _nextStoryCheck = Time.unscaledTime + 1f;
                _dirty |= RelicLink.StoryStage() != _storyStage;
            }

            if (_dirty || _builtLang != ModLanguage.Current || _builtFor != _selected)
            {
                Rebuild();
            }
        }

        /// <summary>
        /// Снять значки «Посещено» из игры, если их ещё нет (2026-11-02), - в
        /// первой же сцене игры, независимо от того, открыто ли окно. Через
        /// полторы секунды после загрузки сцены, как значки центра отслеживания:
        /// к этому времени тема интерфейса успевает подменить текстуры. Одна
        /// попытка на сцену: повторять неудачную каждый кадр - сыпать в лог.
        /// </summary>
        private void TryCaptureIcons()
        {
            if (_iconCaptureDone || !HighLogic.LoadedSceneIsGame || Time.timeSinceLevelLoad < 1.5f)
            {
                return;
            }

            _iconCaptureDone = true;
            if (VisitIcons.Captured)
            {
                return;
            }

            try
            {
                VisitIconCapture.Capture();
            }
            catch (Exception e)
            {
                // Значки - оформление: из-за них нельзя ронять окно. Не вышло -
                // остаются нарисованные, а в логе видно почему.
                Debug.LogError(Tag + " значки снять не удалось: " + e);
            }
            VisitIcons.Reload();
        }

        private static string CurrentBody()
        {
            CelestialBody body = null;
            if (HighLogic.LoadedSceneIsFlight && FlightGlobals.ActiveVessel != null)
            {
                body = FlightGlobals.ActiveVessel.mainBody;
            }
            if (body == null)
            {
                body = FlightGlobals.GetHomeBody();
            }
            return body != null ? body.bodyName : null;
        }

        /// <summary>
        /// Колонка и статья - разом: тел десятки, собираются за доли
        /// миллисекунды, а названия зависят от языка окна, как и статья.
        /// </summary>
        private void Rebuild()
        {
            _dirty = false;
            _builtLang = ModLanguage.Current;
            _builtFor = _selected;

            List<BodyNode> bodies = VesselScan.Bodies();
            _order = BodyOrder.Build(bodies);
            _depths = BodyOrder.Depths(bodies);
            _names = VesselScan.BodyNames();
            _kinds = new Dictionary<string, int>();
            foreach (string id in _order)
            {
                int mask = 0;
                foreach (Visit kind in VisitedBodies.Kinds)
                {
                    if (Visited.Applies(id, kind))
                    {
                        mask |= 1 << (int)kind;
                    }
                }
                _kinds[id] = mask;
            }

            if (_selected == null || !_order.Contains(_selected))
            {
                _selected = _order.Count > 0 ? _order[0] : null;
                _builtFor = _selected;
            }

            BuildArticle();
        }

        private void BuildArticle()
        {
            _title = null;
            _facts = new List<Fact>();
            _paragraphs = new string[0];
            _notes.Clear();
            _story = null;
            _storyStage = RelicLink.StoryStage();
            if (_selected == null)
            {
                return;
            }

            AtlasLang lang = Language;
            BodyProfile profile;
            try
            {
                profile = AtlasScan.Profile(_selected, _names);
            }
            catch (Exception e)
            {
                // Справочник - побочная функция: тело чужого планетного пака с
                // необычными данными не должно ронять окно.
                Debug.LogWarning(Tag + " статья о теле «" + _selected + "» не собралась: " + e);
                return;
            }
            if (profile == null)
            {
                return;
            }

            _title = profile.Name;
            _facts = FactSheet.Build(profile, lang, AtlasScan.Calendar());

            // У Игни история из её мода (2026-12-23, просьба автора). Разделы о корабле - в статье того тела, где он
            // лежит (2026-12-24): KerbRelic кладёт его на случайное, а они всё ещё писались у Игни.
            _story = profile.Id == IgniLink.BodyId ? IgniLink.Story() : RelicLink.Story(profile.Id);

            BodyArticle article = BodyArticles.Find(profile.Id);
            if (article == null)
            {
                // Тела нет в справочнике - остаётся его описание из самой игры, а без истории ещё и пометка об этом.
                if (_story == null)
                {
                    _notes.Add(AtlasText.T(lang, "noArticle"));
                }
                if (!string.IsNullOrEmpty(profile.GameDescription))
                {
                    _paragraphs = new[] { profile.GameDescription };
                }
                return;
            }

            _paragraphs = BodyArticle.Paragraphs(article.Text(lang));
            string difference = BodyArticles.Difference(article, profile, lang);
            if (difference != null)
            {
                _notes.Add(difference);
            }
        }

        // -------------------------------------------------------------------
        // Отрисовка: только читает состояние
        // -------------------------------------------------------------------

        public override void Draw()
        {
            Event e = Event.current;
            Vector2 mouse = e.mousePosition;

            if (_styles == null || _styles.IsStale)
            {
                _styles = new WindowStyles();
            }

            if (_help.Open)
            {
                if (e.type == EventType.Repaint)
                {
                    SetHint(null, Visit.Crew);
                }
                _help.Draw(_styles, Host);
                return;
            }

            GUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));
            DrawBodies(mouse);
            GUILayout.Space(ColumnGap);
            DrawArticle();
            GUILayout.EndHorizontal();

            // «Закрыть» внизу, как у Kerb Spacecrafts Finder: не вести мышь
            // через всё окно к крестику.
            _styles.DrawSeparator();
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(AtlasText.T(Language, "close"), _styles.Button, GUILayout.Height(WindowStyles.CloseHeight),
                    GUILayout.MinWidth(WindowStyles.CloseWidth)))
            {
                Host.Close();
            }
            GUILayout.EndHorizontal();

            // Подсказка - последней, поверх статьи и подвала.
            if (e.type == EventType.Repaint)
            {
                DrawHint(mouse);
            }
        }

        /// <param name="windowMouse">Курсор в координатах окна - снят до прокрутки колонки.</param>
        private void DrawBodies(Vector2 windowMouse)
        {
            string hovered = null;
            Visit hoveredKind = Visit.Crew;
            GUILayout.BeginVertical(GUILayout.Width(ColumnWidth), GUILayout.ExpandHeight(true));
            _scrollBodies = GUILayout.BeginScrollView(_scrollBodies, false, false,
                GUIStyle.none, _styles.VerticalScrollbar, GUILayout.ExpandHeight(true));

            foreach (string id in _order)
            {
                int depth;
                _depths.TryGetValue(id, out depth);

                // Светило и планеты - без отступа, спутники - ступенькой под
                // своей планетой, спутник спутника - ещё одной.
                Visit kind;
                if (BodyItem(id, Mathf.Max(0, depth - 1), out kind))
                {
                    hovered = id;
                    hoveredKind = kind;
                }
            }

            GUILayout.EndScrollView();
            Rect view = GUILayoutUtility.GetLastRect();
            GUILayout.EndVertical();

            // Значок под курсором - только в перерисовке, как строка под
            // курсором у Kerb Spacecrafts Finder: в раскладке прямоугольников
            // ещё нет. И только у видимой строки: курсор над подвалом в
            // координатах прокрутки попадает на строку под обрезом.
            if (Event.current.type == EventType.Repaint)
            {
                SetHint(view.Contains(windowMouse) ? hovered : null, hoveredKind);
            }
        }

        /// <summary>
        /// Строка колонки: название и справа значки «Посещено» - космонавт,
        /// ровер, зонд (с 2026-11-01; до того - одна галочка), как значки в
        /// колонке тел Kerb Spacecrafts Finder. Разметке строка отдаёт одну
        /// ячейку, а подложка, надпись и значки рисуются в её частях: значки
        /// стоят на подложке выбранного тела, у всех строк в одних столбцах, а
        /// клик по значку тело не выбирает. Возвращает, что курсор над значком,
        /// и <paramref name="hovered"/> - над каким.
        /// </summary>
        private bool BodyItem(string id, int indent, out Visit hovered)
        {
            GUILayout.BeginHorizontal();
            if (indent > 0)
            {
                GUILayout.Space(indent * IndentPerLevel);
            }
            // MinWidth(0): длинное имя тела из планетного пака обрезается, а не
            // распирает колонку.
            Rect cell = GUILayoutUtility.GetRect(GUIContent.none, _styles.BodyItem,
                GUILayout.Height(RowHeight), GUILayout.ExpandWidth(true), GUILayout.MinWidth(0f));
            GUILayout.EndHorizontal();

            float icons = VisitSlot * VisitedBodies.Kinds.Length;
            Rect text = cell;
            text.width = Mathf.Max(0f, cell.width - icons);

            Event e = Event.current;
            bool over = false;
            hovered = Visit.Crew;
            foreach (Visit kind in VisitedBodies.Kinds)
            {
                var slot = new Rect(cell.xMax - icons + (int)kind * VisitSlot, cell.y, VisitSlot, cell.height);
                if (Has(id, kind) && GUI.enabled && slot.Contains(e.mousePosition))
                {
                    over = true;
                    hovered = kind;
                }
            }

            if (e.type == EventType.Repaint)
            {
                if (id == _selected)
                {
                    _styles.BodyItemActive.Draw(cell, GUIContent.none, false, false, false, false);
                }

                // Пока отметку некуда записать - сохранение ещё не загружено, -
                // значки не нажимаются и не светлеют под курсором. Неприменимого
                // значка нет, а его место пусто: остальные стоят в своих столбцах.
                foreach (Visit kind in VisitedBodies.Kinds)
                {
                    if (!Has(id, kind))
                    {
                        continue;
                    }
                    var slot = new Rect(cell.xMax - icons + (int)kind * VisitSlot, cell.y, VisitSlot, cell.height);
                    bool lit = over && hovered == kind && _visitedEditable;
                    Texture2D icon = VisitIcons.Get(kind, _visited.Contains(id, kind), lit);
                    GUI.DrawTexture(Centered(slot, icon.width), icon);
                }
            }
            else if (over && e.type == EventType.MouseDown && e.button == 0)
            {
                // Клик по значку тело не выбирает, даже когда отметку некуда
                // записать.
                if (_visitedEditable)
                {
                    _pendingVisit = id;
                    _pendingKind = hovered;
                }
                e.Use();
            }

            if (GUI.Button(text, Name(id), _styles.BodyItem))
            {
                _pendingSelect = id;
            }
            return over;
        }

        /// <summary>Значок этого вида у тела есть; тела нет в собранной колонке - есть.</summary>
        private bool Has(string id, Visit kind)
        {
            int mask;
            return !_kinds.TryGetValue(id, out mask) || (mask & (1 << (int)kind)) != 0;
        }

        private void SetHint(string bodyId, Visit kind)
        {
            if (bodyId != _hintBody || kind != _hintKind)
            {
                _hintBody = bodyId;
                _hintKind = kind;
                _hintSince = Time.unscaledTime;
            }
        }

        /// <summary>Подсказка значка - чем посещено (2026-11-01; у галочки была «Посещено»).</summary>
        private static string HintKey(Visit kind)
        {
            switch (kind)
            {
                case Visit.Crew:
                    return "visitedCrew";
                case Visit.Rover:
                    return "visitedRover";
                default:
                    return "visitedProbe";
            }
        }

        /// <summary>
        /// Подсказка значка - «Посещено экипажем», «…ровером», «…зондом», одной
        /// строкой (до 2026-11-01 в ангаре была вторая - где отметку меняют:
        /// там она не менялась). У курсора, как подсказка аппарата у Kerb
        /// Spacecrafts Finder, и так же абсолютными GUI.Box и GUI.Label, а не
        /// раскладкой: проходы кадра не расходятся. Содержимое окна обрезается
        /// его прямоугольником, поэтому подсказка прижимается внутрь окна.
        /// </summary>
        private void DrawHint(Vector2 mouse)
        {
            if (_hintBody == null || Time.unscaledTime - _hintSince < HintDelay)
            {
                return;
            }

            var title = new GUIContent(AtlasText.T(Language, HintKey(_hintKind)));
            Vector2 size = _styles.TipText.CalcSize(title);

            RectOffset pad = _styles.TipBox.padding;
            float width = pad.left + size.x + pad.right;
            float height = pad.top + size.y + pad.bottom;
            float x = mouse.x + 18f;
            float y = mouse.y + 20f;
            if (x + width > Host.WindowRect.width - 6f)
            {
                x = Mathf.Max(6f, Host.WindowRect.width - 6f - width);
            }
            if (y + height > Host.WindowRect.height - 6f)
            {
                y = Mathf.Max(6f, mouse.y - height - 8f);
            }

            GUI.Box(new Rect(x, y, width, height), GUIContent.none, _styles.TipBox);
            GUI.Label(new Rect(x + pad.left, y + pad.top, size.x, size.y), title, _styles.TipText);
        }

        private static Rect Centered(Rect outer, float size)
        {
            return new Rect(outer.x + (outer.width - size) / 2f, outer.y + (outer.height - size) / 2f,
                size, size);
        }

        private void DrawArticle()
        {
            GUILayout.BeginVertical(GUILayout.ExpandHeight(true));
            _scrollArticle = GUILayout.BeginScrollView(_scrollArticle, false, false,
                GUIStyle.none, _styles.VerticalScrollbar, GUILayout.ExpandHeight(true));

            if (_title == null)
            {
                GUILayout.Label(string.Empty, _styles.MutedLabel);
            }
            else
            {
                AtlasLang lang = Language;
                // Кнопка справа от названия (2026-12-22, место нарисовал автор): тело статьи уходит к вопросу ИИ, и
                // называть его словами не надо.
                GUILayout.BeginHorizontal(GUILayout.Width(TextWidth));
                GUILayout.Label(_title, _styles.SectionHeader);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(AiStrings.T("title"), _styles.Button, GUILayout.ExpandWidth(false)))
                {
                    Host.AskAi(_builtFor);
                }
                GUILayout.EndHorizontal();

                // Первый абзац - основные параметры: таблица, а не текст, чтобы
                // нужная цифра находилась взглядом.
                GUILayout.Label(AtlasText.T(lang, "factsHeader"), _styles.MutedLabel, GUILayout.Width(TextWidth));
                GUILayout.BeginVertical(_styles.Panel, GUILayout.Width(TextWidth));
                float valueWidth = TextWidth - LabelWidth - _styles.Panel.padding.left - _styles.Panel.padding.right - 6f;
                foreach (Fact fact in _facts)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(fact.Label, _styles.FactLabel, GUILayout.Width(LabelWidth));
                    GUILayout.Label(fact.Value, _styles.FactValue, GUILayout.Width(valueWidth));
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndVertical();

                if (_paragraphs.Length > 0)
                {
                    GUILayout.Space(6f);
                    GUILayout.Label(AtlasText.T(lang, "aboutHeader"), _styles.MutedLabel, GUILayout.Width(TextWidth));
                    foreach (string paragraph in _paragraphs)
                    {
                        GUILayout.Label(paragraph, _styles.Paragraph, GUILayout.Width(TextWidth));
                    }
                }

                if (_story != null)
                {
                    foreach (KeyValuePair<string, string> part in _story)
                    {
                        if (part.Key != null)
                        {
                            GUILayout.Label(part.Key, _styles.SectionHeader, GUILayout.Width(TextWidth));
                        }
                        GUILayout.Label(part.Value, part.Key != null ? _styles.Paragraph : _styles.MutedLabel, GUILayout.Width(TextWidth));
                    }
                }

                foreach (string note in _notes)
                {
                    GUILayout.Label(note, _styles.MutedLabel, GUILayout.Width(TextWidth));
                }
            }

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private string Name(string bodyId)
        {
            string name;
            return _names.TryGetValue(bodyId, out name) ? name : bodyId;
        }
    }
}
