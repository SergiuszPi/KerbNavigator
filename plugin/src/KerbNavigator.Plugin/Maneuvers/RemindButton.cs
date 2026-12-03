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

        /// <summary>Кнопка есть (<see cref="KerbNavigator.Domain.Maneuvers.PauseReminder.Offered"/>).</summary>
        public bool Visible { get; set; }

        /// <summary>Почему бледна - напоминание к узлу уже есть; <c>null</c> - активна.</summary>
        public string Hint { get; set; }

        /// <summary>Строка под кнопками: когда сработает своё напоминание, что у узла уже есть чужое или что не вышло.</summary>
        public string Line { get; set; }

        /// <summary>
        /// Внутри функции окна: кнопка своим рядом, если она есть; бледная - с <see cref="Hint"/>. Своим рядом, а не
        /// рядом с «Остановить»: при шрифте 18 и полях кнопки 12 «Остановить», «Напомнить» и «Развернуть» не встают в
        /// 312 точек компактного окна, а у «Сближения» пятая кнопка - в 560 точек основного (по-русски около 580).
        /// </summary>
        public void DrawRow(WindowStyles styles, float width)
        {
            if (!Visible)
            {
                return;
            }
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            bool was = GUI.enabled;
            GUI.enabled = was && Hint == null;
            if (GUILayout.Button(ManeuverStrings.T("remind"), styles.Button))
            {
                Press();
            }
            GUI.enabled = was;
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        /// <summary>Строка напоминания, если она есть.</summary>
        public void DrawLine(WindowStyles styles, float width)
        {
            if (Line != null)
            {
                GUILayout.Label(Line, styles.MutedLabel, GUILayout.Width(width));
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
