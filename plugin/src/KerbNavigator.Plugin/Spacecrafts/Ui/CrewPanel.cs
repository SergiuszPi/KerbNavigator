using System.Collections.Generic;
using KerbNavigator.Domain.Spacecrafts;
using KerbNavigator.Spacecrafts.Bridge;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Spacecrafts.Ui
{
    /// <summary>
    /// Экипаж аппарата с переименованием (2026-12-22) - вместо списка аппаратов, как справка: назад ведут стрелка в
    /// заголовке и кнопка внизу. Как везде в окне, отрисовка только ставит намерения, применяет их <see cref="Update"/>.
    /// </summary>
    internal sealed class CrewPanel
    {
        private const string FieldName = "KerbNavigatorCrewName";
        private const float RefreshInterval = 1f;
        private const float RowHeight = 30f;

        private struct Member
        {
            public ProtoCrewMember Crew;
            public string Name;
            public string Trait;
            public bool InContract;
        }

        private readonly List<Member> _members = new List<Member>();
        private readonly Dictionary<string, bool> _contracts = new Dictionary<string, bool>();
        private string _vesselId;
        private string _title;
        private float _next;
        private Vector2 _scroll;

        private ProtoCrewMember _editing;
        private string _text = string.Empty;
        private string _error = string.Empty;
        private bool _focus;
        private bool _typing;

        private ProtoCrewMember _pendingEdit;
        private bool _pendingSave;
        private bool _pendingCancel;
        private bool _pendingClose;

        public bool Open
        {
            get { return _vesselId != null; }
        }

        public bool Typing
        {
            get { return Open && _typing; }
        }

        public void Show(string vesselId)
        {
            Close();
            _vesselId = vesselId;
        }

        public void Close()
        {
            _vesselId = null;
            _members.Clear();
            _contracts.Clear();
            _scroll = Vector2.zero;
            _next = 0f;
            _pendingClose = false;
            _pendingEdit = null;
            StopEditing();
        }

        public void RequestClose()
        {
            _pendingClose = true;
        }

        private void StopEditing()
        {
            _editing = null;
            _error = string.Empty;
            _typing = false;
            _pendingSave = false;
            _pendingCancel = false;
        }

        public void Update(IDictionary<string, Vessel> vessels)
        {
            if (!Open)
            {
                return;
            }
            if (_pendingClose)
            {
                Close();
                return;
            }
            if (_pendingCancel)
            {
                StopEditing();
            }
            if (_pendingEdit != null)
            {
                StopEditing();
                _editing = _pendingEdit;
                _text = _editing.name;
                _focus = true;
                _pendingEdit = null;
            }
            if (_pendingSave)
            {
                _pendingSave = false;
                Save();
            }

            if (Time.unscaledTime < _next)
            {
                return;
            }
            _next = Time.unscaledTime + RefreshInterval;
            Refresh(vessels);
        }

        private void Refresh(IDictionary<string, Vessel> vessels)
        {
            Vessel v;
            vessels.TryGetValue(_vesselId, out v);
            ProtoVessel saved = v == null ? CrewRename.Saved(_vesselId) : null;
            if (v == null && saved == null)
            {
                // Аппарата больше нет.
                Close();
                return;
            }

            _title = v != null ? v.GetDisplayName() : saved.GetDisplayName();
            _members.Clear();
            foreach (ProtoCrewMember crew in CrewRename.Crew(v, saved))
            {
                bool inContract;
                if (!_contracts.TryGetValue(crew.name, out inContract))
                {
                    inContract = CrewRename.InContract(crew.name);
                    _contracts[crew.name] = inContract;
                }
                _members.Add(new Member
                {
                    Crew = crew,
                    Name = crew.name,
                    Trait = crew.GetLocalizedTrait(),
                    InContract = inContract,
                });
            }
        }

        private void Save()
        {
            if (_editing == null)
            {
                return;
            }
            string name = CrewName.Clean(_text);
            switch (CrewName.Check(name, _editing.name, CrewRename.Exists))
            {
                case CrewNameError.None:
                    if (CrewRename.Rename(_editing, name))
                    {
                        _contracts.Clear();
                        StopEditing();
                        _next = 0f;
                    }
                    break;
                case CrewNameError.Unchanged:
                    StopEditing();
                    break;
                case CrewNameError.Empty:
                    _error = Strings.T("crewNameEmpty");
                    break;
                case CrewNameError.BadSymbol:
                    _error = Strings.T("crewNameBad");
                    break;
                case CrewNameError.TooLong:
                    _error = string.Format(Strings.T("crewNameLong"), CrewName.MaxLength);
                    break;
                case CrewNameError.Taken:
                    _error = Strings.T("crewNameTaken");
                    break;
            }
        }

        public void Draw(WindowStyles styles)
        {
            Event e = Event.current;

            // Enter и Escape - до поля: поле само забирает нажатия.
            if (_editing != null && e.type == EventType.KeyDown && GUI.GetNameOfFocusedControl() == FieldName)
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                {
                    _pendingSave = true;
                    e.Use();
                }
                else if (e.keyCode == KeyCode.Escape)
                {
                    _pendingCancel = true;
                    e.Use();
                }
            }

            GUILayout.Label(_title ?? string.Empty, styles.SectionHeader);
            _scroll = GUILayout.BeginScrollView(_scroll, false, false,
                GUIStyle.none, styles.VerticalScrollbar, GUILayout.ExpandHeight(true));
            if (_members.Count == 0)
            {
                GUILayout.Label(Strings.T("crewEmpty"), styles.MutedLabel);
            }
            foreach (Member member in _members)
            {
                DrawMember(styles, member);
            }
            GUILayout.EndScrollView();

            styles.DrawSeparator();
            if (GUILayout.Button(TabHelp.BackText, styles.Button))
            {
                RequestClose();
            }

            if (e.type == EventType.Repaint)
            {
                _typing = _editing != null && GUI.GetNameOfFocusedControl() == FieldName;
            }
        }

        private void DrawMember(WindowStyles styles, Member member)
        {
            bool editing = member.Crew == _editing;
            GUILayout.BeginHorizontal(styles.Row, GUILayout.Height(RowHeight));
            if (editing)
            {
                GUI.SetNextControlName(FieldName);
                _text = GUILayout.TextField(_text, CrewName.MaxLength, styles.TextField,
                    GUILayout.ExpandWidth(true), GUILayout.MinWidth(0f));
                if (Event.current.type == EventType.Repaint)
                {
                    if (GUI.GetNameOfFocusedControl() == FieldName)
                    {
                        styles.FieldFocus.Draw(GUILayoutUtility.GetLastRect(), false, false, false, false);
                    }
                    if (_focus)
                    {
                        GUI.FocusControl(FieldName);
                        _focus = false;
                    }
                }
                if (GUILayout.Button("OK", styles.Button, GUILayout.Width(50f)))
                {
                    _pendingSave = true;
                }
                if (GUILayout.Button(Strings.T("crewCancel"), styles.Button, GUILayout.MinWidth(90f)))
                {
                    _pendingCancel = true;
                }
            }
            else
            {
                GUILayout.Label(member.Name, styles.ListLabel, GUILayout.ExpandWidth(true), GUILayout.MinWidth(0f));
                GUILayout.Label(member.Trait, styles.MutedLabel, GUILayout.Width(110f));
                Rect pencil = GUILayoutUtility.GetRect(PencilIcon.Size + 6f, RowHeight - 6f,
                    GUILayout.Width(PencilIcon.Size + 6f), GUILayout.Height(RowHeight - 6f));
                Event e = Event.current;
                if (!member.InContract)
                {
                    bool over = GUI.enabled && pencil.Contains(e.mousePosition);
                    if (GUI.Button(pencil, GUIContent.none, GUIStyle.none))
                    {
                        _pendingEdit = member.Crew;
                    }
                    if (e.type == EventType.Repaint)
                    {
                        Texture2D icon = over ? PencilIcon.Hover : PencilIcon.Normal;
                        GUI.DrawTexture(new Rect(pencil.x + 3f, pencil.y + (pencil.height - PencilIcon.Size) / 2f,
                            PencilIcon.Size, PencilIcon.Size), icon);
                    }
                }
            }
            GUILayout.EndHorizontal();

            if (editing && _error.Length > 0)
            {
                GUILayout.Label(_error, styles.MutedLabel);
            }
            else if (member.InContract)
            {
                GUILayout.Label(Strings.T("crewInContract"), styles.MutedLabel);
            }
        }
    }
}
