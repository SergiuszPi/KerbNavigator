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
    /// <para>
    /// Когда кнопка мода «Игни» убрана настройкой
    /// (<see cref="IgniLink.ReplacesWindow"/>, 2026-12-23, просьба автора), буква не
    /// прорезана, а залита лавой со светлой точкой-кратером, и справа
    /// спутником нарисован Игни - та же планета, что на кнопке самого мода
    /// (<c>tools/MapGen/WindowIcons.cs</c> в KerbIgni). Спутник стоит так,
    /// чтобы букву не закрывать: первые два места резали её ножку. Картинку
    /// мода не берём: там планета во всю кнопку, а здесь нужна вдвое меньше.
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

        private static readonly Color Lava = new Color(1f, 0.42f, 0.05f, 1f);
        private static readonly Color Crater = new Color(1f, 0.95f, 0.6f, 1f);
        private static readonly Color Atmosphere = new Color(1f, 0.75f, 0.25f, 1f);

        /// <summary>Спутник-Игни: середина (ось Y вверх, как у текстуры), радиус и зазор до остального.</summary>
        private static readonly Vector2 MoonCentre = new Vector2(30.2f, 16f);
        private const float MoonRadius = 7.8f;
        private const float MoonGap = 1.6f;

        /// <param name="igni">Кнопка «Игни» убрана: вид со спутником.</param>
        public static Texture2D Create(bool igni)
        {
            var icon = new Texture2D(Size, Size, TextureFormat.ARGB32, false);
            for (int x = 0; x < Size; x++)
            {
                for (int y = 0; y < Size; y++)
                {
                    icon.SetPixel(x, y, Pixel(new Vector2(x + 0.5f, y + 0.5f), igni));
                }
            }

            icon.Apply();
            // Иначе иконка исчезнет с панели после первой смены сцены -
            // ровно как фоны окна, см. WindowStyles.Solid.
            icon.hideFlags = HideFlags.HideAndDontSave;
            return icon;
        }

        private static Color Pixel(Vector2 p, bool igni)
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
            if (igni)
            {
                c = Over(c, Lava, Cover(Letter(p)));
                c = Over(c, Crater, Cover((p - new Vector2(Centre.x, 25f)).magnitude - 1.05f));
            }
            else
            {
                c = Cut(c, Cover(Letter(p)));
            }
            if (front)
            {
                c = Cut(c, Cover(ring - RingGap));
                c = Over(c, Ring, Cover(ring));
            }
            if (igni)
            {
                // Зазор вокруг спутника букву не трогает: она ближе к нему, чем зазор.
                if (Letter(p) > 0.5f)
                {
                    c = Cut(c, Cover((p - MoonCentre).magnitude - MoonRadius - MoonGap));
                }
                c = Moon(c, p);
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

        /// <summary>Игни поверх значка: среднее по 6×6 точкам пикселя.</summary>
        private static Color Moon(Color under, Vector2 p)
        {
            const int sub = 6;
            float r = 0f, g = 0f, b = 0f, a = 0f;
            for (int i = 0; i < sub; i++)
            {
                for (int j = 0; j < sub; j++)
                {
                    Vector2 d = p - MoonCentre + new Vector2((i + 0.5f) / sub - 0.5f, (j + 0.5f) / sub - 0.5f);
                    // Рисунок Игни задан с осью Y вниз.
                    Color s = Igni(d.x / MoonRadius, -d.y / MoonRadius);
                    r += s.r * s.a;
                    g += s.g * s.a;
                    b += s.b * s.a;
                    a += s.a;
                }
            }

            return a <= 0f ? under : Over(under, new Color(r / a, g / a, b / a, 1f), a / (sub * sub));
        }

        /// <summary>
        /// Планета Игни в долях радиуса: слева день с лавовым морем и кратером, справа ночь с трещиной, по дневному
        /// краю кромка атмосферы.
        /// </summary>
        private static Color Igni(float x, float y)
        {
            float radius = Mathf.Sqrt(x * x + y * y);
            if (radius > 1f)
            {
                Color rim = Atmosphere;
                rim.a = radius < 1.12f ? Mathf.Clamp01(0.55f - x * 0.55f) : 0f;
                return rim;
            }

            var fromCrater = new Vector2(x + 0.35f, y - 0.05f);
            float near = fromCrater.magnitude;
            float turn = Mathf.Atan2(fromCrater.y, fromCrater.x);
            float shore = 0.57f + 0.12f * Mathf.Sin(3f * turn + 1f) + 0.11f * Mathf.Sin(5f * turn + 2.2f) +
                0.09f * Mathf.Sin(8f * turn + 0.5f);
            if (near < 0.08f)
            {
                return Crater;
            }
            if (near < 0.19f)
            {
                return new Color(0.32f, 0.13f, 0.08f, 1f);
            }
            if (near < shore)
            {
                return new Color(1f, 0.42f - 0.18f * near / shore, 0.05f, 1f);
            }
            if (Mathf.Abs(y - 0.3f * Mathf.Sin(3.2f * x) + 0.12f) < 0.055f && x > 0.1f && x < 0.8f)
            {
                return new Color(0.95f, 0.35f, 0.05f, 1f);
            }

            float day = Mathf.Clamp01((0.25f - x) / 0.5f);
            return new Color(0.13f + 0.37f * day, 0.14f + 0.16f * day, 0.19f - 0.05f * day, 1f);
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
