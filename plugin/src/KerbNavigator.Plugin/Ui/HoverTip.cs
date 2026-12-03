using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Подсказка у курсора (2026-11-03: почему функция закрыта наукой). Рисуется по абсолютным координатам и
    /// последней, поверх всего, поэтому звать её надо в координатах окна - вне прокрутки - и на перерисовке:
    /// раскладка её не видит, и ничего под ней не прыгает. Прямоугольник прижимается к краям окна, иначе подсказка
    /// у нижней строки уезжала бы за его границу.
    /// </summary>
    internal static class HoverTip
    {
        /// <summary>Доля ширины окна: окно растёт с масштабом интерфейса, подсказка вместе с ним.</summary>
        private const float WidthShare = 0.55f;

        public static void Draw(string text, WindowStyles styles, Rect window)
        {
            Draw(text, styles, window, window.width * WidthShare);
        }

        /// <summary>
        /// Подсказка заданной ширины в области <paramref name="area"/> с началом в нуле. Так её рисует и выбор точки
        /// ровера на карте (2026-11-06) - на весь экран, но шириной по окну.
        /// </summary>
        public static void Draw(string text, WindowStyles styles, Rect area, float width)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            // Рядом с заблокированной кнопкой GUI.enabled ещё мог быть снят: подсказка бледной быть не должна.
            bool was = GUI.enabled;
            GUI.enabled = true;
            var content = new GUIContent(text);
            RectOffset pad = styles.TipBox.padding;
            float inner = width - pad.horizontal;
            float textHeight = styles.TipParagraph.CalcHeight(content, inner);
            float height = textHeight + pad.vertical;

            Vector2 mouse = Event.current.mousePosition;
            float x = Mathf.Clamp(mouse.x + 14f, 4f, area.width - width - 4f);
            float y = Mathf.Clamp(mouse.y + 18f, 4f, area.height - height - 4f);
            GUI.Box(new Rect(x, y, width, height), GUIContent.none, styles.TipBox);
            GUI.Label(new Rect(x + pad.left, y + pad.top, inner, textHeight), content, styles.TipParagraph);
            GUI.enabled = was;
        }
    }
}
