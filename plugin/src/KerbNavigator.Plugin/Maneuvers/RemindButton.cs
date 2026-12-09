using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// «Напомнить» (2026-11-10, просьба автора) - одна на вкладку: на «Построить манёвр», в компактном окне и на
    /// «Сближении», под «Остановить». К какому узлу и есть ли кнопка, вкладка решает раз в игровую секунду
    /// (<c>ManeuversTab.RefreshRemind</c>); нажатие - намерение, его применяет Update вкладки, как у остальных кнопок.
    /// </summary>
    internal sealed class RemindButton
    {
        private bool _pressed;

        // Курсор над кнопкой: замер - на отрисовке, а читается со следующей раскладки, чтобы оба прохода кадра рисовали
        // одну и ту же строку (IMGUI сверяет разметку между проходами).
        private bool _hover;
        private bool _hoverNext;

        /// <summary>
        /// Кнопка видна: напомнить можно (<see cref="KerbNavigator.Domain.Maneuvers.PauseReminder.Offered"/>) или нельзя, но
        /// цель есть - тогда бледная, с причиной (2026-12-08).
        /// </summary>
        public bool Visible { get; set; }

        /// <summary>Почему бледна: напоминание к узлу уже есть или напомнить нельзя; <c>null</c> - активна.</summary>
        public string Hint { get; set; }

        /// <summary>Строка под кнопками: когда сработает своё напоминание, что у узла уже есть чужое или что не вышло.</summary>
        public string Line { get; set; }

        /// <summary>
        /// Внутри функции окна: кнопка своим рядом, если она есть; бледная - с <see cref="Hint"/>, его видно под курсором
        /// (<see cref="DrawLine"/>). Своим рядом, а не
        /// рядом с «Остановить»: при шрифте 18 и полях кнопки 12 «Остановить», «Напомнить» и «Развернуть» не встают в
        /// 312 точек компактного окна, а у «Сближения» пятая кнопка - в 560 точек основного (по-русски около 580).
        /// </summary>
        public void DrawRow(WindowStyles styles, float width)
        {
            if (Event.current.type == EventType.Layout)
            {
                _hover = _hoverNext;
            }
            if (!Visible)
            {
                _hoverNext = false;
                return;
            }
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            DrawButton(styles);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        /// <summary>
        /// Кнопка в уже начатом ряду, рядом с другими (2026-12-09: у «Взлёта» - в одном ряду с «Рассчитать»,
        /// «Выполнить» и «Закрыть»). Подсказка бледной кнопки - тем же <see cref="DrawLine"/>.
        /// </summary>
        public void DrawInline(WindowStyles styles)
        {
            if (Event.current.type == EventType.Layout)
            {
                _hover = _hoverNext;
            }
            if (!Visible)
            {
                _hoverNext = false;
                return;
            }
            DrawButton(styles);
        }

        private void DrawButton(WindowStyles styles)
        {
            bool was = GUI.enabled;
            GUI.enabled = was && Hint == null;
            if (GUILayout.Button(ManeuverStrings.T("remind"), styles.Button))
            {
                Press();
            }
            if (Event.current.type == EventType.Repaint)
            {
                _hoverNext = GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition);
            }
            GUI.enabled = was;
        }

        /// <summary>Строка напоминания, если она есть; курсор над бледной кнопкой - почему она бледна.</summary>
        public void DrawLine(WindowStyles styles, float width)
        {
            string line = _hover && Visible && Hint != null ? Hint : Line;
            if (line != null)
            {
                GUILayout.Label(line, styles.MutedLabel, GUILayout.Width(width));
            }
        }

        /// <summary>Нажата - здесь или кнопкой рядов «Построить манёвр».</summary>
        public void Press()
        {
            _pressed = true;
        }

        /// <summary>Нажата ли с прошлого раза.</summary>
        public bool Take()
        {
            bool pressed = _pressed;
            _pressed = false;
            return pressed;
        }

        /// <summary>Смена сцены: прежние надписи - о прежнем полёте.</summary>
        public void Forget()
        {
            _pressed = false;
            Visible = false;
            Hint = null;
            Line = null;
        }
    }
}
