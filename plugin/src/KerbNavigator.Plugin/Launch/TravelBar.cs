using System;
using KerbNavigator.Domain.Launch;
using UnityEngine;

namespace KerbNavigator.Launch
{
    /// <summary>
    /// Ряд «Лететь» с запасом корабля справа и правило под ним - один рисунок на две вкладки (2026-12-23). Стили у
    /// вкладок свои, поэтому приходят снаружи. Щелчок только ставит намерение.
    /// </summary>
    internal static class TravelBar
    {
        private static readonly TravelMode[] Modes = { TravelMode.Economy, TravelMode.Fast, TravelMode.Full };

        /// <summary>Рисует ряд. <c>true</c> - курсор над бледным режимом: вкладке пора показать подсказку.</summary>
        public static bool Draw(float width, GUIStyle toggle, GUIStyle label, GUIStyle muted)
        {
            bool known = TravelState.Budget.Known;
            bool hover = false;
            string stock = known ? TravelStrings.Format("stock", TravelState.Budget.Stock) : null;
            float used = Width(label, TravelStrings.T("fly")) + 6f;

            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(TravelStrings.T("fly"), label, GUILayout.ExpandWidth(false));
            GUILayout.Space(6f);
            foreach (TravelMode mode in Modes)
            {
                var content = new GUIContent(Name(mode));
                float size = Mathf.Ceil(Width(label, content.text) + toggle.padding.horizontal + toggle.contentOffset.x);
                used += size + toggle.margin.right;
                Rect rect = GUILayoutUtility.GetRect(size, toggle.CalcHeight(content, size), toggle, GUILayout.ExpandWidth(false));

                bool enabled = GUI.enabled;
                bool pale = !known && mode != TravelMode.Economy;
                bool on = mode == TravelState.Mode;
                GUI.enabled = enabled && !pale;
                if (GUI.Toggle(rect, on, content, toggle) && !on)
                {
                    TravelState.Pick(mode);
                }
                GUI.enabled = enabled;
                hover |= pale && enabled && Event.current.type == EventType.Repaint
                         && rect.Contains(Event.current.mousePosition);
            }
            GUILayout.FlexibleSpace();
            // Длинные названия (немецкий, французский) вместе с запасом в ряд не входят - тогда запас строкой ниже.
            bool beside = stock != null && used + Width(label, stock) + 8f <= width;
            if (beside)
            {
                GUILayout.Label(stock, label, GUILayout.ExpandWidth(false));
            }
            GUILayout.EndHorizontal();

            if (stock != null && !beside)
            {
                GUILayout.Label(stock, label, GUILayout.Width(width));
            }
            GUILayout.Label(TravelStrings.Rule(), muted, GUILayout.Width(width));
            return hover;
        }

        public static string Name(TravelMode mode)
        {
            return TravelStrings.T(mode == TravelMode.Fast ? "fast" : mode == TravelMode.Full ? "full" : "economy");
        }

        /// <summary>Почему показан не выбранный режим, или <c>null</c>.</summary>
        /// <param name="withReturn">Обратный путь в расчёте: «не хватит на обратный путь» о нём сказать нельзя.</param>
        public static string Verdict(TravelVerdict verdict, double shortage, bool withReturn)
        {
            switch (verdict)
            {
                case TravelVerdict.TooFar:
                    return TravelStrings.Format("short", Math.Ceiling(shortage));
                case TravelVerdict.NoReturn:
                    return TravelStrings.T(withReturn ? "overHalf" : "noReturn");
                case TravelVerdict.NoFaster:
                    return TravelStrings.T("noFaster");
                default:
                    return null;
            }
        }

        private static float Width(GUIStyle style, string text)
        {
            return style.CalcSize(new GUIContent(text)).x;
        }
    }
}
