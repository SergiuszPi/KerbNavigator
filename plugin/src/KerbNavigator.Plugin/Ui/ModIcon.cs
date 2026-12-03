using KerbNavigator.Spacecrafts.Ui;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Иконка кнопки на панели, 38×38, рисуется кодом: голубая планета с
    /// наклонным кольцом, в планете прорезана буква «i». Выбрана 2026-10-26 из
    /// шести вариантов (вариант B) вместо наложения иконок двух прежних
    /// плагинов, когда мод звался Kerb Info, - «i» была его названием
    /// буквально. После переименования в Kerb Navigator (2026-10-29) иконка
    /// осталась: «i» читается и как знак справки.
    /// <para>
    /// Слои снизу вверх: задняя половина кольца, планета, прорезь «i», зазор
    /// вокруг передней половины кольца, сама передняя половина. Прорезь и
    /// зазор - прозрачность, а не тёмная краска: сквозь них видна подложка
    /// кнопки, какой бы она ни была. Края сглажены по расстоянию до фигуры
    /// (<see cref="Sdf"/>).
    /// </para>
    /// </summary>
    internal static class ModIcon
    {
        private const int Size = 38;

        private static readonly Color Planet = new Color(0.42f, 0.72f, 1f, 1f);
        private static readonly Color Ring = new Color(0.85f, 0.85f, 0.9f, 1f);

        private static readonly Vector2 Centre = new Vector2(Size / 2f, Size / 2f);
        private const float PlanetRadius = 10.8f;

        /// <summary>Кольцо: полуоси, наклон против часовой, толщина линии и зазор до планеты.</summary>
        private static readonly Vector2 RingRadii = new Vector2(17.6f, 6f);
        private const float RingTilt = 18f;
        private const float RingWidth = 1.4f;
        private const float RingGap = 1.1f;

        public static Texture2D Create()
        {
            var icon = new Texture2D(Size, Size, TextureFormat.ARGB32, false);
            for (int x = 0; x < Size; x++)
            {
                for (int y = 0; y < Size; y++)
                {
                    icon.SetPixel(x, y, Pixel(new Vector2(x + 0.5f, y + 0.5f)));
                }
            }

            icon.Apply();
            // Иначе иконка исчезнет с панели после первой смены сцены -
            // ровно как фоны окна, см. WindowStyles.Solid.
            icon.hideFlags = HideFlags.HideAndDontSave;
            return icon;
        }

        private static Color Pixel(Vector2 p)
        {
            // Точка в осях кольца: ось X - вдоль большой полуоси.
            float tilt = RingTilt * Mathf.Deg2Rad;
            float cos = Mathf.Cos(tilt);
            float sin = Mathf.Sin(tilt);
            Vector2 d = p - Centre;
            var local = new Vector2(d.x * cos + d.y * sin, -d.x * sin + d.y * cos);

            float ring = Mathf.Abs(Sdf.Ellipse(local, RingRadii)) - RingWidth / 2f;
            bool front = local.y < 0f;

            Color c = Color.clear;
            if (!front)
            {
                c = Over(c, Ring, Cover(ring));
            }
            c = Over(c, Planet, Cover((p - Centre).magnitude - PlanetRadius));
            c = Cut(c, Cover(Letter(p)));
            if (front)
            {
                c = Cut(c, Cover(ring - RingGap));
                c = Over(c, Ring, Cover(ring));
            }
            return c;
        }

        /// <summary>Буква «i»: столбик и точка над ним, по центру планеты.</summary>
        private static float Letter(Vector2 p)
        {
            float stem = Sdf.Box(p, new Vector2(Centre.x, 18.3f), new Vector2(1.7f, 3.9f));
            float dot = (p - new Vector2(Centre.x, 25f)).magnitude - 2f;
            return Mathf.Min(stem, dot);
        }

        /// <summary>Доля пикселя под фигурой: сглаживание на полпикселя в обе стороны.</summary>
        private static float Cover(float distance)
        {
            return Mathf.Clamp01(0.5f - distance);
        }

        /// <summary>Слой цвета <paramref name="colour"/> с покрытием <paramref name="cover"/> поверх <paramref name="under"/>.</summary>
        private static Color Over(Color under, Color colour, float cover)
        {
            if (cover <= 0f)
            {
                return under;
            }

            float alpha = cover + under.a * (1f - cover);
            float keep = under.a * (1f - cover);
            return new Color(
                (colour.r * cover + under.r * keep) / alpha,
                (colour.g * cover + under.g * keep) / alpha,
                (colour.b * cover + under.b * keep) / alpha,
                alpha);
        }

        /// <summary>Прорезь: всё под фигурой становится прозрачным.</summary>
        private static Color Cut(Color c, float cover)
        {
            c.a *= 1f - cover;
            return c;
        }
    }
}
