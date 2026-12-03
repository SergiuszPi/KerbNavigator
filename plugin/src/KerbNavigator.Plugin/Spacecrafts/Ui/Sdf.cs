using UnityEngine;

namespace KerbNavigator.Spacecrafts.Ui
{
    /// <summary>
    /// Значки, нарисованные кодом, - по знаковому расстоянию до фигуры: меньше
    /// нуля - внутри. Край сглаживается на полпикселя в обе стороны, и значок
    /// чист в любом размере без растровых файлов.
    /// <para>
    /// Общее для кнопок подвала (<see cref="ActionIcons"/>), строки списка
    /// (<see cref="PencilIcon"/>, <see cref="EyeIcon"/>) и иконки мода на панели
    /// (<see cref="KerbNavigator.Ui.ModIcon"/>). Звёздочка (<see cref="StarIcon"/>) рисуется
    /// своим способом - контуром по расстоянию до ломаной - и сюда не входит.
    /// </para>
    /// </summary>
    internal static class Sdf
    {
        public delegate float Shape(Vector2 p);

        /// <summary>Растеризация фигуры в квадратную текстуру одного цвета.</summary>
        public static Texture2D Raster(int size, Color color, Shape shape)
        {
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    float d = shape(new Vector2(x + 0.5f, y + 0.5f));
                    float alpha = Mathf.Clamp01(0.5f - d);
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
        /// Точка значка в координатах фигуры, построенной стоя: начало - в
        /// центре значка, поворот на 45° против часовой. Тогда «верх» фигуры
        /// смотрит вправо-вверх. Деление на <paramref name="scale"/> - фигура
        /// во столько раз крупнее.
        /// </summary>
        public static Vector2 Diagonal(Vector2 p, Vector2 centre, float scale)
        {
            const float s = 0.70710678f;
            Vector2 d = p - centre;
            return new Vector2(d.x * s - d.y * s, d.x * s + d.y * s) / scale;
        }

        public static float Box(Vector2 p, Vector2 centre, Vector2 half)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - centre.x), Mathf.Abs(p.y - centre.y)) - half;
            Vector2 outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
            return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f);
        }

        /// <summary>
        /// Расстояние до эллипса - приближение Иниго Килеса: точное у самой
        /// границы, а дальше и не нужно - сглаживание берёт полпикселя.
        /// </summary>
        public static float Ellipse(Vector2 p, Vector2 r)
        {
            float k0 = new Vector2(p.x / r.x, p.y / r.y).magnitude;
            float k1 = new Vector2(p.x / (r.x * r.x), p.y / (r.y * r.y)).magnitude;
            return k1 < 1e-6f ? -Mathf.Min(r.x, r.y) : k0 * (k0 - 1f) / k1;
        }

        /// <summary>Расстояние до отрезка; минус полутолщина - черта со скруглёнными концами.</summary>
        public static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        public static float Polygon(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            float best = float.MaxValue;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j];
                Vector2 b = poly[i];
                if ((b.y > p.y) != (a.y > p.y)
                    && p.x < (a.x - b.x) * (p.y - b.y) / (a.y - b.y) + b.x)
                {
                    inside = !inside;
                }

                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
            }
            return inside ? -best : best;
        }
    }
}
