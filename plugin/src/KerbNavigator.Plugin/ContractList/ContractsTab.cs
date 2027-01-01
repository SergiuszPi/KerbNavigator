using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using KerbNavigator.Domain.ContractList;
using KerbNavigator.Domain.Spacecrafts;
using KerbNavigator.Spacecrafts.Bridge;
using KerbNavigator.Ui;
using UnityEngine;
using StarIcon = KerbNavigator.Spacecrafts.Ui.StarIcon;
using StarTexts = KerbNavigator.Spacecrafts.Ui.Strings;

namespace KerbNavigator.ContractList
{
    /// <summary>
    /// Вкладка Contracts - принятые контракты одним списком (2026-12-10, просьба автора: в самой игре
    /// читать их неудобно). Строка - название и награда деньгами, клик разворачивает весь текст.
    /// Поиск по словам и переключатель архива. Только показ: принять или отменить здесь нельзя.
    /// С 2027-01-01 - звёздочка избранного (такие сверху списка) и отбор по планете, с которым вкладку
    /// открывают окна запуска (<see cref="ShowBody"/>).
    /// </summary>
    internal sealed class ContractsTab : NavigatorTab
    {
        private const float WindowHeight = 600f;
        private const float PriceWidth = 100f;
        private const int TaskIndent = 4;
        private const float StarWidth = StarIcon.Size + 6f;

        /// <summary>Высота строки отбора по телу: надпись и кнопка «Все контракты».</summary>
        private const float FilterHeight = 26f;

        private const long SlowReadMs = 20;

        private const string SearchField = "KerbNavigator.contracts.search";

        private WindowStyles _styles;
        private GUIStyle _search;
        private GUIStyle _rowTitle;
        private GUIStyle _price;

        // --- Список: собирается в Update, отрисовка только читает.
        private List<ContractCard> _all = new List<ContractCard>();
        private List<ContractCard> _shown = new List<ContractCard>();
        private readonly Dictionary<Guid, string> _details = new Dictionary<Guid, string>();
        private readonly HashSet<Guid> _open = new HashSet<Guid>();
        private string _message;
        private bool _dirty = true;
        private bool _watching;
        private bool _waiting;
        private Lang _builtLang;
        private Vector2 _scroll;

        /// <summary>Отбор по телу: само тело, оно со спутниками (<c>null</c> - отбора нет) и надпись над списком.</summary>
        private string _bodyId;
        private List<string> _family;
        private string _filterLabel;

        /// <summary>Есть куда записать звёздочку - сохранение загружено.</summary>
        private bool _stars;

        // --- Намерения из отрисовки.
        private string _field = "";
        private string _query = "";
        private bool _archive;
        private bool _wantArchive;
        private Guid? _toggle;
        private bool _typing;
        private Guid? _star;
        private bool _showAll;
        private string _tip;

        private readonly TabHelp _help = new TabHelp(ContractsHelp.Texts);

        public override string Title
        {
            get { return KerbNavigator.Ui.TabNames.ContractsTab; }
        }

        public override float Height
        {
            get { return WindowHeight; }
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
            get { return _typing; }
        }

        /// <summary>
        /// Оставить только контракты этих тел (2027-01-01, значок у планеты в окнах запуска). Поиск и архив
        /// сбрасываются: на экране должно быть то, что посчитал значок. Зовётся из <c>Update</c>.
        /// </summary>
        internal void ShowBody(string bodyId, IList<string> family)
        {
            _bodyId = bodyId;
            _family = new List<string>(family);
            _field = _query = "";
            _archive = _wantArchive = false;
            _scroll = Vector2.zero;
            _help.Request(false);
            _dirty = true;
        }

        /// <summary>Контракты другой игры или другого сохранения - с прежними ничего общего.</summary>
        public override void OnSceneChange(GameScenes scene)
        {
            _all = new List<ContractCard>();
            _shown = new List<ContractCard>();
            _details.Clear();
            _message = null;
            _toggle = null;
            _typing = false;
            ContractReader.Forget();
            _star = null;
            _showAll = false;
            _dirty = true;
            if (scene == GameScenes.MAINMENU)
            {
                _open.Clear();
                _field = _query = "";
                _archive = _wantArchive = false;
                _bodyId = null;
                _family = null;
                _filterLabel = null;
            }
        }

        public override void OnShow(bool windowOpened)
        {
            ContractReader.Forget();
            _star = null;
            _showAll = false;
            _dirty = true;
        }

        public override void OnHide()
        {
            _typing = false;
        }

        public override void Update()
        {
            if (_help.Update())
            {
                _typing = false;
            }
            if (!Shown)
            {
                return;
            }

            bool select = false;
            if (_toggle.HasValue)
            {
                if (!_open.Remove(_toggle.Value))
                {
                    _open.Add(_toggle.Value);
                }
                _toggle = null;
                select = true;
            }

            if (_star.HasValue)
            {
                VesselMarks marks = Marks;
                if (marks != null)
                {
                    marks.Toggle(_star.Value.ToString());
                }
                _star = null;
                select = true;
            }

            if (_showAll)
            {
                _showAll = false;
                _bodyId = null;
                _family = null;
                _scroll = Vector2.zero;
                select = true;
            }

            // Архив читается только когда он на экране.
            _dirty |= _wantArchive != _archive;

            if (_field != _query || _wantArchive != _archive)
            {
                _query = _field;
                _archive = _wantArchive;
                _scroll = Vector2.zero;
                select = true;
            }

            // По таймеру не перечитываем (2026-12-10, замечание автора): новые контракты появляются только после
            // Центра управления, а задачи и сроки меняет сама игра и сообщает об этом событием.
            Watch();
            _dirty |= _waiting && ContractReader.Ready;
            if (_dirty || _builtLang != ModLanguage.Current)
            {
                Read();
                select = true;
            }

            if (select)
            {
                Select();
            }
        }

        /// <summary>Подписка на всю игру: вкладка живёт до выхода из неё, отписываться незачем.</summary>
        private void Watch()
        {
            if (_watching)
            {
                return;
            }

            _watching = true;
            GameEvents.Contract.onAccepted.Add(Changed);
            GameEvents.Contract.onFinished.Add(Changed);
            GameEvents.Contract.onParameterChange.Add(TaskChanged);
            GameEvents.Contract.onContractsLoaded.Add(Loaded);
        }

        private void Changed(Contracts.Contract contract)
        {
            _dirty = true;
        }

        private void TaskChanged(Contracts.Contract contract, Contracts.ContractParameter parameter)
        {
            _dirty = true;
        }

        private void Loaded()
        {
            _dirty = true;
        }

        private void Read()
        {
            _dirty = false;
            _builtLang = ModLanguage.Current;
            _waiting = ContractReader.Career && !ContractReader.Ready;
            _details.Clear();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            _all = ContractReader.Career && ContractReader.Ready ? ContractReader.Read(_wantArchive) : new List<ContractCard>();

            // Долгое чтение - заминка всей игры: пусть в журнале будет число, а не догадка.
            if (watch.ElapsedMilliseconds >= SlowReadMs)
            {
                Debug.Log("[KerbNavigator] контракты читались " + watch.ElapsedMilliseconds + " мс: " + _all.Count
                          + (_wantArchive ? ", с архивом" : ""));
            }
        }

        /// <summary>Избранные контракты этого сохранения; <c>null</c> - записать некуда.</summary>
        private static VesselMarks Marks
        {
            get
            {
                KerbSpaceCraftsFinderScenario scenario = KerbSpaceCraftsFinderScenario.Instance;
                return scenario != null ? scenario.FavoriteContracts : null;
            }
        }

        private void Select()
        {
            VesselMarks marks = Marks;
            _stars = marks != null;
            foreach (ContractCard card in _all)
            {
                card.Favorite = marks != null && marks.Contains(card.Id.ToString());
            }
            _shown = ContractBook.Select(_all, _query, _archive, _family);

            ContractsStrings s = ContractsStrings.Current;
            _message = !ContractReader.Career ? s.CareerOnly
                : !ContractReader.Ready ? s.Loading
                : _shown.Count > 0 ? null
                : _query.Trim().Length > 0 || _family != null ? s.NothingFound : s.NoActive;
            _filterLabel = null;
            if (_family != null)
            {
                string name;
                if (!VesselScan.BodyNames().TryGetValue(_bodyId, out name))
                {
                    name = _bodyId;
                }
                _filterLabel = s.OnlyBody(name, _family.Count > 1);
            }

            foreach (ContractCard card in _shown)
            {
                if (_open.Contains(card.Id) && !_details.ContainsKey(card.Id))
                {
                    _details[card.Id] = Details(card, s);
                }
            }
        }

        // -------------------------------------------------------------------
        // Отрисовка: только читает состояние и ставит намерения
        // -------------------------------------------------------------------

        public override void Draw()
        {
            if (_styles == null || _styles.IsStale)
            {
                _styles = new WindowStyles();
                _search = new GUIStyle(_styles.TextField) { alignment = TextAnchor.MiddleLeft };
                _rowTitle = new GUIStyle(_styles.ListLabel)
                {
                    wordWrap = true,
                    alignment = TextAnchor.UpperLeft,
                    clipping = TextClipping.Overflow,
                };
                _price = new GUIStyle(_styles.ListValue) { alignment = TextAnchor.UpperRight };
            }

            if (_help.Open)
            {
                _help.Draw(_styles, Host);
                return;
            }

            // Ввод в поле кончается на Enter и Esc - иначе клавиши так и остались бы у окна, а не у игры.
            Event e = Event.current;
            if (_typing && e.type == EventType.KeyDown
                && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Escape))
            {
                GUIUtility.keyboardControl = 0;
                e.Use();
            }

            ContractsStrings s = ContractsStrings.Current;
            RectOffset pad = _styles.Window.padding;
            float width = Host.WindowWidth - pad.left - pad.right - Host.ScrollbarWidth - 2f;
            float starWidth = _stars ? StarWidth : 0f;
            float titleWidth = width - PriceWidth - starWidth - _styles.Row.padding.left - _styles.Row.padding.right;

            GUILayout.BeginHorizontal();
            _styles.Caption(s.Search);
            GUI.SetNextControlName(SearchField);
            _field = GUILayout.TextField(_field, 60, _search, GUILayout.ExpandWidth(true), GUILayout.MinWidth(0f));
            if (_typing)
            {
                _styles.FieldFocus.Draw(GUILayoutUtility.GetLastRect(), false, false, false, false);
            }
            GUILayout.Space(10f);
            _wantArchive = _styles.Check(_wantArchive, s.Archive);
            GUILayout.EndHorizontal();

            if (_filterLabel != null)
            {
                GUILayout.BeginHorizontal(GUILayout.Width(width));
                GUILayout.Label(_filterLabel, _styles.ListLabel, GUILayout.Height(FilterHeight), GUILayout.ExpandWidth(true),
                    GUILayout.MinWidth(0f));
                if (GUILayout.Button(s.ShowAll, _styles.Button, GUILayout.Height(FilterHeight),
                        GUILayout.ExpandWidth(false)))
                {
                    _showAll = true;
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.BeginHorizontal();
            GUILayout.Space(_styles.Row.padding.left + starWidth);
            GUILayout.Label(s.Name, _styles.MutedLabel, GUILayout.Width(titleWidth));
            GUILayout.FlexibleSpace();
            GUILayout.Label(s.Reward, _styles.MutedLabel);
            GUILayout.Space(Host.ScrollbarWidth + _styles.Row.padding.right);
            GUILayout.EndHorizontal();

            _scroll = GUILayout.BeginScrollView(_scroll, false, false,
                GUIStyle.none, _styles.VerticalScrollbar, GUILayout.ExpandHeight(true));
            if (_message != null)
            {
                GUILayout.Label(_message, _styles.Paragraph, GUILayout.Width(width));
            }
            for (int i = 0; i < _shown.Count; i++)
            {
                // Избранные отделены пустым местом высотой в строку (2027-01-01, просьба автора). Смотрится смена
                // отметки, а не конец первой группы: в архиве избранные стоят после неизбранных активных.
                if (i > 0 && _shown[i].Favorite != _shown[i - 1].Favorite)
                {
                    GUILayout.Space(_rowTitle.lineHeight);
                }
                DrawCard(_shown[i], s, width, titleWidth);
            }
            GUILayout.EndScrollView();

            // Подсказка строки, ушедшей под обрез прокрутки, иначе всплывала бы под списком.
            if (e.type == EventType.Repaint && !GUILayoutUtility.GetLastRect().Contains(e.mousePosition))
            {
                _tip = null;
            }

            // «Закрыть» внизу, как у Kerb Atlas (2026-12-23, просьба автора).
            _styles.DrawSeparator();
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(s.Close, _styles.Button, GUILayout.Height(WindowStyles.CloseHeight),
                    GUILayout.MinWidth(WindowStyles.CloseWidth)))
            {
                Host.Close();
            }
            GUILayout.EndHorizontal();

            if (e.type == EventType.Repaint)
            {
                if (_tip != null && GUI.enabled)
                {
                    HoverTip.Draw(_tip, _styles, Host.WindowRect);
                }
                _tip = null;
                _typing = GUI.GetNameOfFocusedControl() == SearchField;
            }
        }

        private void DrawCard(ContractCard card, ContractsStrings s, float width, float titleWidth)
        {
            bool open = _open.Contains(card.Id);

            GUILayout.BeginHorizontal(open ? _styles.RowActive : _styles.Row, GUILayout.Width(width));
            if (_stars)
            {
                DrawStar(card);
            }
            string title = (open ? "- " : "+ ") + card.Title;
            if (card.Status != ContractStatus.Active)
            {
                title += "  <color=#9EA3AD>(" + StatusName(card.Status, s) + ")</color>";
            }
            GUILayout.Label(title, _rowTitle, GUILayout.Width(titleWidth));
            GUILayout.FlexibleSpace();
            GUILayout.Label(Number(card.ListFunds), _price, GUILayout.Width(PriceWidth));
            GUILayout.EndHorizontal();

            // Кнопка без вида поверх строки: нажимается вся, вместе с ценой.
            if (GUI.Button(GUILayoutUtility.GetLastRect(), GUIContent.none, GUIStyle.none))
            {
                _toggle = card.Id;
                GUIUtility.keyboardControl = 0;
            }

            string details;
            if (open && _details.TryGetValue(card.Id, out details))
            {
                GUILayout.Label(details, _styles.Paragraph, GUILayout.Width(width));
            }
        }

        /// <summary>
        /// Звёздочка в начале строки. Кнопка объявлена раньше кнопки всей строки, поэтому щелчок достаётся ей и
        /// контракт не разворачивается.
        /// </summary>
        private void DrawStar(ContractCard card)
        {
            Rect area = GUILayoutUtility.GetRect(StarWidth, StarIcon.Size, GUILayout.Width(StarWidth),
                GUILayout.Height(StarIcon.Size));
            if (GUI.Button(area, GUIContent.none, GUIStyle.none))
            {
                _star = card.Id;
                GUIUtility.keyboardControl = 0;
            }
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            bool over = GUI.enabled && area.Contains(Event.current.mousePosition);
            GUI.DrawTexture(new Rect(area.x, area.y, StarIcon.Size, StarIcon.Size),
                card.Favorite ? StarIcon.Filled : over ? StarIcon.OutlineHover : StarIcon.Outline);
            if (over)
            {
                _tip = StarTexts.T(card.Favorite ? "rowUnfavorite" : "rowFavorite");
            }
        }

        // -------------------------------------------------------------------
        // Текст развёрнутого контракта - один абзац, собирается в Update
        // -------------------------------------------------------------------

        private static string Details(ContractCard card, ContractsStrings s)
        {
            var text = new StringBuilder();
            Block(text, card.Agent);
            Block(text, card.Description);
            Block(text, card.Synopsis);

            if (card.Tasks.Count > 0)
            {
                text.Append("<color=#FF991A>").Append(s.Tasks).Append("</color>\n");
                foreach (ContractTask task in card.Tasks)
                {
                    // Отступ пробелами: абзац один, а вложенность видна.
                    string indent = new string(' ', task.Depth * TaskIndent);
                    string mark = task.Mark == TaskMark.Done ? "<color=#73E073>[+]</color> "
                        : task.Mark == TaskMark.Failed ? "<color=#FF6666>[x]</color> " : "[ ] ";
                    text.Append(indent).Append(mark).Append(task.Title);
                    if (task.Optional)
                    {
                        text.Append(" (").Append(s.Optional).Append(')');
                    }
                    string price = Price(task.Funds, task.Science, task.Reputation, s);
                    if (price.Length > 0)
                    {
                        text.Append("   ").Append(price);
                    }
                    text.Append('\n');
                    if (task.Notes.Length > 0)
                    {
                        text.Append(indent).Append("    ").Append(task.Notes.Trim()).Append('\n');
                    }
                }
                text.Append('\n');
            }

            Block(text, card.Notes);

            string forTasks = Price(card.TaskFunds, card.TaskScience, card.TaskReputation, s);
            if (forTasks.Length == 0)
            {
                Line(text, s.Funds, card.Funds);
                Line(text, s.Advance, card.Advance);
                Line(text, s.Science, card.Science);
                Line(text, s.Reputation, card.Reputation);
            }
            else
            {
                // Две суммы, а не одна: за задачи платят по каждой, и не всегда все.
                string forContract = Price(card.Funds, card.Science, card.Reputation, s);
                if (forContract.Length > 0)
                {
                    text.Append(s.ForContract).Append(": ").Append(forContract).Append('\n');
                }
                text.Append(s.ForTasks).Append(": ").Append(forTasks).Append('\n');
                Line(text, s.Advance, card.Advance);
            }
            if (card.Deadline > 0)
            {
                text.Append(s.Deadline).Append(": ").Append(Date(card.Deadline)).Append('\n');
            }
            if (card.Status != ContractStatus.Active && card.Finished > 0)
            {
                text.Append(StatusName(card.Status, s)).Append(": ").Append(Date(card.Finished)).Append('\n');
            }

            return text.ToString().TrimEnd();
        }

        private static void Block(StringBuilder text, string block)
        {
            if (!string.IsNullOrEmpty(block) && block.Trim().Length > 0)
            {
                text.Append(block.Trim()).Append("\n\n");
            }
        }

        /// <summary>Награда одной строкой: «91,000 · Наука 5 · Репутация 2». Нулевое пропускается.</summary>
        private static string Price(double funds, double science, double reputation, ContractsStrings s)
        {
            var parts = new List<string>(3);
            if (Math.Abs(funds) >= 0.5)
            {
                parts.Add(Colored(funds));
            }
            if (Math.Abs(science) >= 0.5)
            {
                parts.Add(s.Science + " " + Colored(science));
            }
            if (Math.Abs(reputation) >= 0.5)
            {
                parts.Add(s.Reputation + " " + Colored(reputation));
            }
            return string.Join(" · ", parts.ToArray());
        }

        private static string Colored(double value)
        {
            return "<color=#8CD9FF>" + Number(value) + "</color>";
        }

        private static void Line(StringBuilder text, string name, double value)
        {
            if (Math.Abs(value) >= 0.5)
            {
                text.Append(name).Append(": <color=#8CD9FF>").Append(Number(value)).Append("</color>\n");
            }
        }

        private static string Number(double value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        private static string Date(double time)
        {
            return KSPUtil.dateTimeFormatter.PrintDateCompact(time, false, false);
        }

        private static string StatusName(ContractStatus status, ContractsStrings s)
        {
            switch (status)
            {
                case ContractStatus.Completed: return s.Completed;
                case ContractStatus.Failed: return s.Failed;
                case ContractStatus.Cancelled: return s.Cancelled;
                case ContractStatus.Expired: return s.Expired;
                default: return "";
            }
        }
    }
}
