using KerbNavigator.Spacecrafts.Ui;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Крестик закрытия в заголовке окна, нарисованный кодом (2026-12-25). Был
    /// глифом «×»: надпись центрирует строку шрифта, а знак умножения стоит в
    /// ней ниже середины, и крестик сидел в квадрате не по центру.
    /// </summary>
    internal static class CrossIcon
    {
        public const int Size = 16;

        /// <summary>Цвет глифов заголовка, как у <see cref="GearIcon"/>.</summary>
        private static readonly Color Glyph = new Color(0.95f, 0.95f, 0.95f, 1f);

        /// <summary>Насколько конец черты отходит от центра по каждой оси.</summary>
        private const float Arm = 4.8f;

        private const float HalfWidth = 1.3f;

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

        private static float Shape(Vector2 p)
        {
            Vector2 d = p - new Vector2(Size / 2f, Size / 2f);
            float down = Sdf.Segment(d, new Vector2(-Arm, -Arm), new Vector2(Arm, Arm));
            float up = Sdf.Segment(d, new Vector2(-Arm, Arm), new Vector2(Arm, -Arm));
            return Mathf.Min(down, up) - HalfWidth;
        }
    }
}
