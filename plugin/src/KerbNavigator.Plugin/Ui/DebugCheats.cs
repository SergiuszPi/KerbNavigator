using KerbNavigator.Domain.Diagnostics;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Поля «Наука» и «Деньги» под «Включить отладку» (2026-12-23, просьба автора). Число правят в поле; когда
    /// поле потеряло фокус и число не то, что в игре, рядом появляется «Сохранить», а она сначала спрашивает.
    /// <para>
    /// Рисование только запоминает, что под фокусом и что нажато, - кнопка и значения меняются в
    /// <see cref="Update"/>: иначе разметка разошлась бы между проходами кадра.
    /// </para>
    /// </summary>
    internal sealed class DebugCheats
    {
        private const string DialogName = "KerbNavigatorCheat";
        private const float CaptionWidth = 90f;
        private const float FieldWidth = 150f;
        private const float RowHeight = 28f;

        private sealed class Field
        {
            public string Name;
            public string Label;
            public string Unavailable;
            public bool Science;

            public string Text = string.Empty;
            public bool Edited;
            public bool Available;
            public bool ShowSave;
            public bool Bad;
            public Rect Rect;

            public double Current
            {
                get { return Science ? ResearchAndDevelopment.Instance.Science : Funding.Instance.Funds; }
            }
        }

        private readonly Field[] _fields =
        {
            new Field
            {
                Name = "KerbNavigator.cheat.science", Label = "cheatScience",
                Unavailable = "cheatScienceUnavailable", Science = true,
            },
            new Field
            {
                Name = "KerbNavigator.cheat.funds", Label = "cheatFunds", Unavailable = "cheatFundsUnavailable",
            },
        };

        private string _focused = string.Empty;
        private Field _pendingSave;
        private PopupDialog _dialog;

        /// <summary>Пока спрашиваем, окна мода нет: IMGUI рисуется поверх диалогов игры.</summary>
        public bool DialogOpen
        {
            get { return _dialog != null; }
        }

        public bool Typing
        {
            get { return Find(_focused) != null; }
        }

        /// <summary>Панель закрыли, отладку выключили или сменилась сцена. Не из отрисовки.</summary>
        public void Reset()
        {
            if (_dialog != null)
            {
                _dialog.Dismiss();
                _dialog = null;
            }
            _pendingSave = null;
            _focused = string.Empty;
            foreach (Field field in _fields)
            {
                field.Edited = false;
                field.ShowSave = false;
                field.Bad = false;
            }
        }

        public void Update()
        {
            foreach (Field field in _fields)
            {
                // Вне карьеры денег нет, а в песочнице нет и науки.
                field.Available = field.Science ? ResearchAndDevelopment.Instance != null : Funding.Instance != null;
                if (!field.Available)
                {
                    field.Text = string.Empty;
                    field.Edited = false;
                }
                else if (!field.Edited && _focused != field.Name)
                {
                    field.Text = CheatAmount.Format(field.Current);
                }

                double value;
                bool left = field.Edited && _focused != field.Name;
                bool parsed = CheatAmount.TryParse(field.Text, out value);
                field.ShowSave = left && parsed;
                field.Bad = left && !parsed;
            }

            if (_pendingSave != null)
            {
                Ask(_pendingSave);
                _pendingSave = null;
            }
        }

        public void Draw(WindowStyles styles, float width, float indent)
        {
            Event e = Event.current;
            Field focused = Find(_focused);
            if (focused != null)
            {
                // IMGUI сам фокус с поля не снимает: клик мимо него по окну и Enter - снимаем здесь,
                // Escape ещё и возвращает число игры.
                bool cancel = e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape;
                bool enter = e.type == EventType.KeyDown
                             && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
                if (cancel || enter || e.rawType == EventType.MouseDown && !focused.Rect.Contains(e.mousePosition))
                {
                    GUIUtility.keyboardControl = 0;
                    if (cancel)
                    {
                        focused.Edited = false;
                    }
                    if (cancel || enter)
                    {
                        e.Use();
                    }
                }
            }

            foreach (Field field in _fields)
            {
                bool was = GUI.enabled;
                GUILayout.BeginHorizontal(GUILayout.Width(width));
                GUILayout.Space(indent);
                GUILayout.Label(SettingsStrings.T(field.Label), styles.Label,
                    GUILayout.Width(CaptionWidth), GUILayout.Height(RowHeight));
                GUI.enabled = was && field.Available;
                GUI.SetNextControlName(field.Name);
                string text = GUILayout.TextField(field.Text, 16, styles.TextField,
                    GUILayout.Width(FieldWidth), GUILayout.Height(RowHeight));
                if (e.type == EventType.Repaint)
                {
                    field.Rect = GUILayoutUtility.GetLastRect();
                    if (_focused == field.Name)
                    {
                        styles.FieldFocus.Draw(field.Rect, false, false, false, false);
                    }
                }
                if (text != field.Text)
                {
                    field.Text = text;
                    field.Edited = true;
                }
                if (field.ShowSave)
                {
                    GUILayout.Space(8f);
                    if (GUILayout.Button(SettingsStrings.T("cheatSave"), styles.Button,
                            GUILayout.ExpandWidth(false), GUILayout.Height(RowHeight)))
                    {
                        _pendingSave = field;
                    }
                }
                GUI.enabled = was;
                GUILayout.EndHorizontal();

                string note = !field.Available ? field.Unavailable : field.Bad ? "cheatBadNumber" : null;
                if (note != null)
                {
                    GUILayout.BeginHorizontal(GUILayout.Width(width));
                    GUILayout.Space(indent);
                    GUILayout.Label(SettingsStrings.T(note), styles.MutedLabel, GUILayout.Width(width - indent));
                    GUILayout.EndHorizontal();
                }
            }

            if (e.type == EventType.Repaint)
            {
                _focused = GUI.GetNameOfFocusedControl();
            }
        }

        private Field Find(string name)
        {
            foreach (Field field in _fields)
            {
                if (field.Name == name)
                {
                    return field;
                }
            }
            return null;
        }

        private void Ask(Field field)
        {
            double value;
            if (_dialog != null || !CheatAmount.TryParse(field.Text, out value))
            {
                return;
            }

            var dialog = new MultiOptionDialog(
                DialogName,
                SettingsStrings.T("cheatText") + "\n\n" + SettingsStrings.T(field.Label) + ": "
                + CheatAmount.Format(value),
                SettingsStrings.T("cheatTitle"),
                UISkinManager.defaultSkin,
                new DialogGUIButton(SettingsStrings.T("cheatYes"), delegate { Apply(field, value); }),
                new DialogGUIButton(SettingsStrings.T("cheatNo"), delegate { field.Edited = false; }));

            _dialog = PopupDialog.SpawnPopupDialog(
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                dialog, false, UISkinManager.defaultSkin, true, string.Empty);
        }

        private static void Apply(Field field, double value)
        {
            // Диалог мог пережить сохранение, в котором его открыли.
            if (field.Science ? ResearchAndDevelopment.Instance == null : Funding.Instance == null)
            {
                return;
            }

            double before = field.Current;
            if (field.Science)
            {
                ResearchAndDevelopment.Instance.SetScience((float)value, TransactionReasons.Cheating);
            }
            else
            {
                Funding.Instance.SetFunds(value, TransactionReasons.Cheating);
            }
            field.Edited = false;
            Debug.Log("[KerbNavigator] отладка: " + (field.Science ? "наука " : "деньги ")
                      + CheatAmount.Format(before) + " -> " + CheatAmount.Format(field.Current));
        }
    }
}
