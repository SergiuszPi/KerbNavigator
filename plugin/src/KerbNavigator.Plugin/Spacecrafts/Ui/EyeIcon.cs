using UnityEngine;

namespace KerbNavigator.Spacecrafts.Ui
{
    /// <summary>
    /// Глаз в строке списка - «скрыть аппарат» (2026-10-27), правее звёздочки.
    /// Открытый серый - аппарат виден, клик прячет его; перечёркнутый
    /// оранжевый - аппарат скрыт (такие видны только с «Показать скрытые
    /// аппараты»), клик возвращает. Размер и серый - как у звёздочки.
    /// </summary>
    internal static class EyeIcon
    {
        public const int Size = StarIcon.Size;

        private static readonly Color Gray = new Color(0.62f, 0.64f, 0.68f, 1f);
        private static readonly Color GrayHover = new Color(0.90f, 0.91f, 0.94f, 1f);
        private static readonly Color Orange = new Color(1f, 0.62f, 0.22f, 1f);
        private static readonly Color OrangeHover = new Color(1f, 0.80f, 0.55f, 1f);

        /// <summary>Глаз - линза из двух дуг: полуширина и полувысота, пиксели.</summary>
        private const float HalfWidth = 8.6f;
        private const float HalfHeight = 5.2f;

        private const float Stroke = 1.5f;
        private const float Pupil = 2.5f;
        private const float Slash = 0.85f;

        /// <summary>Зазор между чертой и глазом: без него перечёркнутый глаз сливается в пятно.</summary>
        private const float SlashGap = 1.3f;

        private static Texture2D _open;
        private static Texture2D _openHover;
        private static Texture2D _crossed;
        private static Texture2D _crossedHover;

        public static Texture2D Open
        {
            get { return Ensure(ref _open, Gray, OpenShape); }
        }

        public static Texture2D OpenHover
        {
            get { return Ensure(ref _openHover, GrayHover, OpenShape); }
        }

        public static Texture2D Crossed
        {
            get { return Ensure(ref _crossed, Orange, CrossedShape); }
        }

        public static Texture2D CrossedHover
        {
            get { return Ensure(ref _crossedHover, OrangeHover, CrossedShape); }
        }

        private static Texture2D Ensure(ref Texture2D texture, Color color, Sdf.Shape shape)
        {
            if (texture == null)
            {
                texture = Sdf.Raster(Size, color, shape);
            }
            return texture;
        }

        /// <summary>
        /// Контур линзы и зрачок. Линза - пересечение двух кругов: радиус и
        /// сдвиг центров подобраны так, чтобы концы стояли на полуширине, а
        /// дуги поднимались на полувысоту.
        /// </summary>
        private static float OpenShape(Vector2 p)
        {
            var c = new Vector2(Size / 2f, Size / 2f);
            float sum = HalfWidth * HalfWidth / HalfHeight;
            float radius = (sum + HalfHeight) / 2f;
            float shift = (sum - HalfHeight) / 2f;

            float lens = Mathf.Max((p - (c + new Vector2(0f, shift))).magnitude - radius,
                (p - (c - new Vector2(0f, shift))).magnitude - radius);
            float outline = Mathf.Abs(lens + Stroke / 2f) - Stroke / 2f;
            float pupil = (p - c).magnitude - Pupil;
            return Mathf.Min(outline, pupil);
        }

        /// <summary>Тот же глаз, перечёркнутый слева сверху вправо вниз, с зазором вдоль черты.</summary>
        private static float CrossedShape(Vector2 p)
        {
            float line = Sdf.Segment(p, new Vector2(3.5f, Size - 3f), new Vector2(Size - 3.5f, 3f));
            float eye = Mathf.Max(OpenShape(p), -(line - Slash - SlashGap));
            return Mathf.Min(eye, line - Slash);
        }
    }
}
