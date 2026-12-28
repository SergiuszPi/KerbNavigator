using System.Collections.Generic;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Ряд вкладок внутри окна: настройки, «Перелёты», «Kerb Моды». Выделен из <see cref="SettingsMenu"/> 2026-12-28.
    /// </summary>
    internal static class TabStrip
    {
        private const float Gap = 4f;

        /// <summary>Высота ряда подвкладок.</summary>
        public const float Height = 30f;

        /// <summary>
        /// Ширина по подписям, лишняя поровну, как у ярлыков окна. Возвращает номер нажатой, <c>-1</c> - ничего;
        /// нажатие по открытой ничего не меняет.
        /// </summary>
        public static int Draw(WindowStyles styles, List<string> labels, int current, float width, float height = Height)
        {
            var widths = new float[labels.Count];
            float extra = width - Gap * (labels.Count - 1);
            for (int i = 0; i < widths.Length; i++)
            {
                // Меряется жирным: им пишется открытая.
                widths[i] = styles.TabActive.CalcSize(new GUIContent(labels[i])).x;
                extra -= widths[i];
            }

            int pressed = -1;
            GUILayout.BeginHorizontal(GUILayout.Width(width), GUILayout.Height(height));
            for (int i = 0; i < widths.Length; i++)
            {
                if (i > 0)
                {
                    GUILayout.Space(Gap);
                }
                if (GUILayout.Button(labels[i], i == current ? styles.TabActive : styles.Tab,
                        GUILayout.Width(widths[i] + extra / widths.Length), GUILayout.Height(height)) && i != current)
                {
                    pressed = i;
                }
            }
            GUILayout.EndHorizontal();
            return pressed;
        }
    }
}
