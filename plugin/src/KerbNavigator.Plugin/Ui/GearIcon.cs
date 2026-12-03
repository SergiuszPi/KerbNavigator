using KerbNavigator.Spacecrafts.Ui;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Шестерёнка в заголовке окна - меню настроек (2026-10-30). Нарисована
    /// кодом, как и остальные значки (<see cref="Sdf"/>): глифа «⚙» в шрифте
    /// игры может не оказаться, и вместо него вышел бы пустой квадрат.
    /// </summary>
    internal static class GearIcon
    {
        public const int Size = 18;

        /// <summary>Цвет глифов заголовка - крестика, «?», кода языка.</summary>
        private static readonly Color Glyph = new Color(0.95f, 0.95f, 0.95f, 1f);

        private const int Teeth = 8;
        private const float Rim = 5.6f;
        private const float ToothCentre = 6.5f;
        private const float ToothHalfLength = 1.9f;
        private const float ToothHalfWidth = 1.45f;
        private const float Hole = 2.4f;

        private static Texture2D _texture;

        public static Texture2D Texture
        {
            get
            {
                if (_texture == null)
                {
                    _texture = Sdf.Raster(Size, Glyph, Shape);
                }
                return _texture;
            }
        }

        /// <summary>
        /// Обод с зубьями и отверстие посередине. Зуб - прямоугольник на оси
        /// ближайшего к точке зуба: точка поворачивается к этой оси, и все
        /// восемь зубьев считаются одним.
        /// </summary>
        private static float Shape(Vector2 p)
        {
            Vector2 d = p - new Vector2(Size / 2f, Size / 2f);
            float r = d.magnitude;

            float step = 2f * Mathf.PI / Teeth;
            float axis = Mathf.Round(Mathf.Atan2(d.y, d.x) / step) * step;
            float cos = Mathf.Cos(axis);
            float sin = Mathf.Sin(axis);
            var q = new Vector2(d.x * cos + d.y * sin, -d.x * sin + d.y * cos);

            float rim = r - Rim;
            float tooth = Sdf.Box(q, new Vector2(ToothCentre, 0f), new Vector2(ToothHalfLength, ToothHalfWidth));
            float hole = Hole - r;
            return Mathf.Max(Mathf.Min(rim, tooth), hole);
        }
    }
}
