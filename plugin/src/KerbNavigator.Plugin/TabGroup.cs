using System;
using System.Collections.Generic;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator
{
    /// <summary>
    /// Вкладка с подвкладками (2026-12-28, просьба автора): «Окна запуска» и «Маршруты» стали «Перелётами» - оба про
    /// перелёт, а в полосе освободилось место под «Kerb Моды». Сами вкладки не менялись: группа зовёт их так же, как
    /// хозяин окна. Компактного окна и рисования поверх игры у них нет: появятся - передать и здесь.
    /// </summary>
    internal sealed class TabGroup : NavigatorTab
    {
        /// <summary>Ряд подвкладок и черта под ним.</summary>
        private const float StripSpace = TabStrip.Height + 13f;

        private readonly Func<string> _title;
        private readonly NavigatorTab[] _tabs;
        private readonly List<string> _labels = new List<string>();
        private WindowStyles _styles;
        private int _current;
        private int _pending = -1;

        public TabGroup(Func<string> title, params NavigatorTab[] tabs)
        {
            _title = title;
            _tabs = tabs;
        }

        private NavigatorTab Current
        {
            get { return _tabs[_current]; }
        }

        public override KerbNavigatorLauncher Host
        {
            set
            {
                base.Host = value;
                foreach (NavigatorTab tab in _tabs)
                {
                    tab.Host = value;
                }
            }
        }

        public override string Title
        {
            get { return _title(); }
        }

        public override float Height
        {
            get { return Current.Height + StripSpace; }
        }

        public override bool Holds(NavigatorTab tab)
        {
            return tab == this || tab == Current;
        }

        /// <summary>Вкладка группы по типу; <c>null</c> - такой в ней нет.</summary>
        public T Find<T>() where T : NavigatorTab
        {
            foreach (NavigatorTab tab in _tabs)
            {
                var found = tab as T;
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        /// <summary>Открыть свою вкладку, переключит Update; <c>false</c> - она не из этой группы.</summary>
        public bool Select(NavigatorTab tab)
        {
            int index = Array.IndexOf(_tabs, tab);
            if (index < 0)
            {
                return false;
            }
            _pending = index;
            return true;
        }

        public override bool HidesWindow
        {
            get
            {
                foreach (NavigatorTab tab in _tabs)
                {
                    if (tab.HidesWindow)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public override bool HasHelp
        {
            get { return Current.HasHelp; }
        }

        public override bool HelpOpen
        {
            get { return Current.HelpOpen; }
            set { Current.HelpOpen = value; }
        }

        public override bool Typing
        {
            get { return Current.Typing; }
        }

        // Таймер пускового окна виден при любой подвкладке.
        private NavigatorTab Noted
        {
            get
            {
                foreach (NavigatorTab tab in _tabs)
                {
                    if (!string.IsNullOrEmpty(tab.HeaderNote))
                    {
                        return tab;
                    }
                }
                return null;
            }
        }

        public override string HeaderNote
        {
            get { return Noted != null ? Noted.HeaderNote : null; }
        }

        public override string HeaderNoteContracts
        {
            get { return Noted != null ? Noted.HeaderNoteContracts : null; }
        }

        public override bool HeaderNoteLit
        {
            get { return Noted != null && Noted.HeaderNoteLit; }
        }

        public override void OnSceneChange(GameScenes scene)
        {
            foreach (NavigatorTab tab in _tabs)
            {
                tab.OnSceneChange(scene);
            }
        }

        public override void OnShow(bool windowOpened)
        {
            Current.OnShow(windowOpened);
        }

        public override void OnHide()
        {
            Current.OnHide();
        }

        public override void Update()
        {
            if (_pending >= 0)
            {
                Switch(_pending);
                _pending = -1;
            }
            foreach (NavigatorTab tab in _tabs)
            {
                try
                {
                    tab.Update();
                }
                catch (Exception e)
                {
                    // Как у хозяина: упавшая не должна останавливать соседнюю.
                    Host.ReportError(tab.Title, e);
                }
            }
        }

        public override void FixedUpdate()
        {
            foreach (NavigatorTab tab in _tabs)
            {
                tab.FixedUpdate();
            }
        }

        private void Switch(int index)
        {
            if (index == _current)
            {
                return;
            }
            bool shown = Shown;
            if (shown)
            {
                Current.OnHide();
            }
            _current = index;
            // Поле под фокусом с закрытой подвкладки держало бы клавиатуру.
            GUIUtility.keyboardControl = 0;
            if (shown)
            {
                Current.OnShow(false);
            }
        }

        public override void Draw()
        {
            if (_styles == null || _styles.IsStale)
            {
                _styles = new WindowStyles();
            }

            _labels.Clear();
            foreach (NavigatorTab tab in _tabs)
            {
                _labels.Add(tab.Title);
            }
            RectOffset pad = _styles.Window.padding;
            int pressed = TabStrip.Draw(_styles, _labels, _current, Host.WindowWidth - pad.left - pad.right);
            if (pressed >= 0)
            {
                _pending = pressed;
            }
            _styles.DrawSeparator();
            // Вкладки размечаются от низа ярлыков - теперь это низ нашего ряда.
            if (Event.current.type == EventType.Repaint)
            {
                Host.ContentTop = GUILayoutUtility.GetLastRect().yMax;
            }

            Current.Draw();
        }
    }
}
