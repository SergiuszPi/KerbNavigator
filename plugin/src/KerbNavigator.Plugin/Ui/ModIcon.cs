using System;
using System.Collections.Generic;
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
    /// <para>
    /// Мод KerbRelic - контур его звездолёта с разломом (2026-12-23, просьба автора), правило то же: только когда
    /// кнопка самого мода убрана. Один он стоит справа, на месте Игни; вдвоём - слева вверху и мельче. Обвод тот же,
    /// что на кнопке мода (<c>tools/Icons</c> в KerbRelic), цвета - металл и медь самого корабля.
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

        private static readonly Color ShipOutline = new Color(0.96f, 0.95f, 0.90f, 1f);
        private static readonly Color ShipHull = new Color(0.50f, 0.52f, 0.56f, 1f);
        private static readonly Color ShipEngine = new Color(0.90f, 0.52f, 0.28f, 1f);
        private static readonly Color ShipLetter = new Color(0.22f, 0.24f, 0.30f, 1f);

        /// <summary>Звездолёт: наклон носа вправо и зазор до остального. Метров в половине длины - вместе с двигателями.</summary>
        private const float ShipTilt = 20f;
        private const float ShipGap = 1.4f;
        private const float ShipHalfMetres = 91f;

        /// <summary>Место звездолёта на значке; половина длины и ширина контура в пикселях.</summary>
        private sealed class ShipPlace
        {
            public ShipPlace(float x, float y, float half, float line)
            {
                Centre = new Vector2(x, y);
                Half = half;
                Line = line;
            }

            public readonly Vector2 Centre;
            public readonly float Half;
            public readonly float Line;
        }

        private static readonly ShipPlace ShipAlone = new ShipPlace(29.6f, 18.5f, 14.5f, 1.1f);
        private static readonly ShipPlace ShipWithIgni = new ShipPlace(8.2f, 28.4f, 10.6f, 0.9f);

        private static readonly List<Vector2[]> ShipParts = BuildShip();

        /// <param name="igni">Кнопка «Игни» убрана: вид со спутником.</param>
        /// <param name="relic">Кнопка KerbRelic убрана: вид со звездолётом.</param>
        public static Texture2D Create(bool igni, bool relic)
        {
            var icon = new Texture2D(Size, Size, TextureFormat.ARGB32, false);
            for (int x = 0; x < Size; x++)
            {
                for (int y = 0; y < Size; y++)
                {
                    icon.SetPixel(x, y, Pixel(new Vector2(x + 0.5f, y + 0.5f), igni, relic));
                }
            }

            icon.Apply();
            // Иначе иконка исчезнет с панели после первой смены сцены -
            // ровно как фоны окна, см. WindowStyles.Solid.
            icon.hideFlags = HideFlags.HideAndDontSave;
            return icon;
        }

        private static Color Pixel(Vector2 p, bool igni, bool relic)
        {
            ShipPlace ship = !relic ? null : igni ? ShipWithIgni : ShipAlone;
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
            else if (relic)
            {
                c = Over(c, ShipLetter, Cover(Letter(p)));
                c = Over(c, ShipOutline, Cover((p - new Vector2(Centre.x, 25f)).magnitude - 1.05f));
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
                c = Sampled(c, p, MoonPoint);
            }
            if (ship != null)
            {
                float distance = ShipDistance(p, ship);
                // Как у спутника: букву зазор не режет.
                if (Letter(p) > 0.5f)
                {
                    c = Cut(c, Cover(distance - ShipGap));
                }
                // Только у корабля и на нём: по всем точкам значок считался 0,4 с, и игра замирала бы.
                if (distance < 0.8f)
                {
                    c = Sampled(c, p, at => ShipPoint(at, ship));
                }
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

        private static Color MoonPoint(Vector2 p)
        {
            // Рисунок Игни задан с осью Y вниз.
            return Igni((p.x - MoonCentre.x) / MoonRadius, (MoonCentre.y - p.y) / MoonRadius);
        }

        /// <summary>
        /// Обвод звездолёта сверху по его модели (<c>ShipModel</c>), в метрах: X вбок, Y к носу. Нос, корма и три
        /// двигателя - отдельные фигуры. Край разлома упрощён: в значке метр - меньше пятой доли пикселя.
        /// </summary>
        private static List<Vector2[]> BuildShip()
        {
            var bow = new List<Vector2>();
            for (int z = 2; z <= 82; z += 4)
            {
                bow.Add(new Vector2(ShipHalfWidth(z), z));
            }
            for (int z = 82; z >= 2; z -= 4)
            {
                bow.Add(new Vector2(-ShipHalfWidth(z), z));
            }
            bow.AddRange(new[] { new Vector2(-24f, 9f), new Vector2(-8f, -3f), new Vector2(9f, 8f), new Vector2(25f, -2f) });

            var stern = new List<Vector2>
            {
                new Vector2(40f, -17f), new Vector2(25f, -19f), new Vector2(9f, -9f),
                new Vector2(-8f, -20f), new Vector2(-24f, -8f), new Vector2(-40f, -17f)
            };
            for (int z = -18; z >= -70; z -= 4)
            {
                stern.Add(new Vector2(-ShipHalfWidth(z), z));
            }
            for (int z = -70; z <= -18; z += 4)
            {
                stern.Add(new Vector2(ShipHalfWidth(z), z));
            }

            var parts = new List<Vector2[]> { bow.ToArray(), stern.ToArray() };
            for (int x = -20; x <= 20; x += 20)
            {
                parts.Add(new[] { new Vector2(x - 4f, -76f), new Vector2(x + 4f, -76f), new Vector2(x + 8f, -100f), new Vector2(x - 8f, -100f) });
            }
            return parts;
        }

        private static float ShipHalfWidth(float z)
        {
            if (z > 34f)
            {
                return 40f * Mathf.Max(0.02f, Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow((z - 34f) / 48f, 1.65f)), 0.82f));
            }
            return z < -40f ? 40f * (1f - 0.236f * Mathf.SmoothStep(0f, 1f, (-40f - z) / 30f)) : 40f;
        }

        /// <summary>Точка значка в метрах корабля. Его середина с двигателями - на 9 м ближе к корме, чем ноль модели.</summary>
        private static Vector2 ShipLocal(Vector2 p, ShipPlace place)
        {
            float tilt = ShipTilt * Mathf.Deg2Rad;
            float cos = Mathf.Cos(tilt);
            float sin = Mathf.Sin(tilt);
            Vector2 d = (p - place.Centre) * (ShipHalfMetres / place.Half);
            return new Vector2(d.x * cos - d.y * sin, d.x * sin + d.y * cos - 9f);
        }

        /// <summary>Расстояние до звездолёта в пикселях, внутри меньше нуля.</summary>
        private static float ShipDistance(Vector2 p, ShipPlace place)
        {
            Vector2 local = ShipLocal(p, place);
            float best = float.MaxValue;
            foreach (Vector2[] part in ShipParts)
            {
                best = Mathf.Min(best, Polygon(local, part));
            }
            return best * place.Half / ShipHalfMetres;
        }

        private static Color ShipPoint(Vector2 p, ShipPlace place)
        {
            float distance = ShipDistance(p, place);
            if (distance > 0f)
            {
                return Color.clear;
            }
            if (ShipLocal(p, place).y < -73f)
            {
                return ShipEngine;
            }
            return distance > -place.Line ? ShipOutline : ShipHull;
        }

        private static float Polygon(Vector2 p, Vector2[] shape)
        {
            float best = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
            {
                Vector2 a = shape[i];
                Vector2 edge = shape[j] - a;
                float length = edge.sqrMagnitude;
                float t = length > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, edge) / length) : 0f;
                best = Mathf.Min(best, (p - a - edge * t).sqrMagnitude);
                if (a.y > p.y != shape[j].y > p.y && p.x < edge.x * (p.y - a.y) / edge.y + a.x)
                {
                    inside = !inside;
                }
            }
            return inside ? -Mathf.Sqrt(best) : Mathf.Sqrt(best);
        }

        /// <summary>Рисунок поверх значка: среднее по 6×6 точкам пикселя.</summary>
        private static Color Sampled(Color under, Vector2 p, Func<Vector2, Color> picture)
        {
            const int sub = 6;
            float r = 0f, g = 0f, b = 0f, a = 0f;
            for (int i = 0; i < sub; i++)
            {
                for (int j = 0; j < sub; j++)
                {
                    Color s = picture(p + new Vector2((i + 0.5f) / sub - 0.5f, (j + 0.5f) / sub - 0.5f));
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
