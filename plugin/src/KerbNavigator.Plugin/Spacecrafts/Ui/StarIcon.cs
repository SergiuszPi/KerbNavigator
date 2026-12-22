using UnityEngine;

namespace KerbNavigator.Spacecrafts.Ui
{
    /// <summary>
    /// Звёздочка избранного: контур - не в избранном, жёлтая - в избранном.
    /// <para>
    /// Рисуется кодом, а не символами ☆ и ★: у шрифта скина игры этих глифов
    /// может не оказаться, и вместо звезды вышел бы квадрат. Крестик «×»
    /// в KerbPathFinder работал, потому что он из Latin-1; звёзды - из блока
    /// Miscellaneous Symbols, на них рассчитывать нельзя.
    /// </para>
    /// </summary>
    internal static class StarIcon
    {
        public const int Size = 20;

        private static readonly Color Gray = new Color(0.62f, 0.64f, 0.68f, 1f);
        private static readonly Color GrayHover = new Color(0.90f, 0.91f, 0.94f, 1f);
        private static readonly Color Yellow = new Color(1f, 0.80f, 0.18f, 1f);

        private static Texture2D _outline;
        private static Texture2D _outlineHover;
        private static Texture2D _filled;

        public static Texture2D Outline
        {
            get { return Ensure(ref _outline, false, Gray); }
        }

        public static Texture2D OutlineHover
        {
            get { return Ensure(ref _outlineHover, false, GrayHover); }
        }

        public static Texture2D Filled
        {
            get { return Ensure(ref _filled, true, Yellow); }
        }

        /// <summary>
        /// Сплошная звезда для крупной кнопки (окно оценки): растянутая из 20 пикселей мылится. Каждый вызов
        /// создаёт новую текстуру, хранит её вызывающий.
        /// </summary>
        public static Texture2D BigFilled(int size)
        {
            return Make(true, Yellow, size);
        }

        /// <summary>
        /// Пересоздаёт текстуру, если её не стало. Страховка того же рода, что
        /// <c>WindowStyles.IsStale</c>: объект Unity сравнивается с null
        /// по-своему и после уничтожения становится «null».
        /// </summary>
        private static Texture2D Ensure(ref Texture2D texture, bool filled, Color color)
        {
            if (texture == null)
            {
                texture = Make(filled, color);
            }
            return texture;
        }

        private static Texture2D Make(bool filled, Color color, int size = Size)
        {
            Vector2[] star = Points(size);
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, false);

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    bool inside = Inside(p, star);
                    float edge = EdgeDistance(p, star);

                    float alpha;
                    if (filled)
                    {
                        // Сплошная заливка со сглаженным краем в полпикселя.
                        alpha = inside ? 1f : Mathf.Clamp01(1f - edge * 2f);
                    }
                    else
                    {
                        // Контур толщиной около 1.4 пикселя по самой границе.
                        alpha = Mathf.Clamp01(1.2f - edge);
                    }

                    tex.SetPixel(x, y, new Color(color.r, color.g, color.b, color.a * alpha));
                }
            }

            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            // Без этого текстура умрёт при первой смене сцены, см. WindowStyles.Solid.
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }

        /// <summary>
        /// Десять вершин пятиконечной звезды, начиная с верхнего луча. У
        /// текстуры ось Y смотрит вверх, поэтому верхний луч - угол 90°.
        /// </summary>
        private static Vector2[] Points(int size)
        {
            float scale = size / (float)Size;
            float outer = 9.2f * scale;
            float inner = 3.9f * scale;
            var centre = new Vector2(size / 2f, size / 2f - 0.4f * scale);
            var points = new Vector2[10];

            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.Deg2Rad * (90f + i * 36f);
                float radius = i % 2 == 0 ? outer : inner;
                points[i] = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
            return points;
        }

        private static bool Inside(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y)
                    && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        private static float EdgeDistance(Vector2 p, Vector2[] poly)
        {
            float best = float.MaxValue;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j];
                Vector2 b = poly[i];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                float d = (p - (a + ab * t)).magnitude;
                if (d < best)
                {
                    best = d;
                }
            }
            return best;
        }
    }
}
