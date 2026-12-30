using System.Collections.Generic;
using KerbNavigator.Spacecrafts.Ui;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Красный колпак с помпоном на левом верхнем углу окна, рисуется кодом (2026-12-30, выбран автором по наброску).
    /// Фигуры заданы стоя, вокруг середины меха, с осью Y вниз, как в наброске, и повёрнуты на <see cref="Tilt"/>.
    /// </summary>
    internal static class SantaHat
    {
        public const int Width = 86;
        public const int Height = 68;

        /// <summary>Левый верхний угол картинки от левого верхнего угла окна: середина меха на 18 правее и 4 ниже.</summary>
        public static readonly Vector2 Offset = new Vector2(18f - CentreX, 4f - CentreY);

        /// <summary>Середина меха внутри картинки.</summary>
        private const float CentreX = 52f;
        private const float CentreY = 46f;

        /// <summary>Наклон против часовой, градусы.</summary>
        private const float Tilt = 22f;

        private static readonly Color Red = new Color(0.83f, 0.15f, 0.18f, 1f);
        private static readonly Color DarkRed = new Color(0.56f, 0.08f, 0.11f, 1f);
        private static readonly Color Fur = Color.white;
        private static readonly Color FurEdge = new Color(0.73f, 0.76f, 0.81f, 1f);

        private static readonly Vector2[] Cap = BuildCap();

        private static Texture2D _texture;

        public static Texture2D Texture
        {
            get { return _texture != null ? _texture : (_texture = Create()); }
        }

        /// <summary>Колпак: две кубические кривые от меха через кончик и обратно.</summary>
        private static Vector2[] BuildCap()
        {
            var points = new List<Vector2>();
            Curve(points, new Vector2(-24f, -3f), new Vector2(-22f, -22f), new Vector2(-30f, -32f), new Vector2(-40f, -14f));
            Curve(points, new Vector2(-40f, -14f), new Vector2(-40f, -46f), new Vector2(8f, -50f), new Vector2(24f, -3f));
            points.Add(new Vector2(24f, -3f));
            return points.ToArray();
        }

        private static void Curve(List<Vector2> points, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            const int steps = 16;
            for (int i = 0; i < steps; i++)
            {
                float t = (float)i / steps;
                float s = 1f - t;
                points.Add(a * (s * s * s) + b * (3f * s * s * t) + c * (3f * s * t * t) + d * (t * t * t));
            }
        }

        private static Texture2D Create()
        {
            const int sub = 4;
            float tilt = Tilt * Mathf.Deg2Rad;
            float cos = Mathf.Cos(tilt);
            float sin = Mathf.Sin(tilt);

            var texture = new Texture2D(Width, Height, TextureFormat.ARGB32, false);
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    float r = 0f, g = 0f, b = 0f;
                    int hit = 0;
                    for (int i = 0; i < sub; i++)
                    {
                        for (int j = 0; j < sub; j++)
                        {
                            float dx = x + (i + 0.5f) / sub - CentreX;
                            float dy = y + (j + 0.5f) / sub - CentreY;
                            Color c = Point(new Vector2(dx * cos - dy * sin, dx * sin + dy * cos));
                            if (c.a > 0f)
                            {
                                r += c.r;
                                g += c.g;
                                b += c.b;
                                hit++;
                            }
                        }
                    }

                    // Строки текстуры идут снизу вверх.
                    texture.SetPixel(x, Height - 1 - y, hit == 0
                        ? Color.clear
                        : new Color(r / hit, g / hit, b / hit, (float)hit / (sub * sub)));
                }
            }

            texture.Apply();
            texture.wrapMode = TextureWrapMode.Clamp;
            // Без этого текстура умрёт при первой смене сцены, см. WindowStyles.Solid.
            texture.hideFlags = HideFlags.HideAndDontSave;
            return texture;
        }

        /// <summary>Цвет точки колпака: сверху помпон, под ним мех, под ним сам колпак.</summary>
        private static Color Point(Vector2 p)
        {
            float pompom = (p - new Vector2(-40f, -12f)).magnitude - 8f;
            if (pompom <= 0.5f)
            {
                return pompom > -0.5f ? FurEdge : Fur;
            }

            // Мех - прямоугольник 58×15 со скруглёнными краями.
            var q = new Vector2(Mathf.Abs(p.x) - 21.5f, Mathf.Abs(p.y + 0.5f));
            float brim = new Vector2(Mathf.Max(q.x, 0f), q.y).magnitude - 7.5f;
            if (brim <= 0.5f)
            {
                return brim > -0.5f ? FurEdge : Fur;
            }

            float cap = Sdf.Polygon(p, Cap);
            if (cap <= 0.75f)
            {
                return cap > -0.75f ? DarkRed : Red;
            }
            return Color.clear;
        }
    }
}
