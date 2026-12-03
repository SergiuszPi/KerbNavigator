using UnityEngine;

namespace KerbNavigator.Spacecrafts.Ui
{
    /// <summary>
    /// Прицел в строке списка - «назначить целью», первым из трёх значков:
    /// цель, правка, избранное. Серый, как карандаш и контур звёздочки;
    /// у текущей цели - фиолетовый, как метка цели на навболе.
    /// </summary>
    internal static class TargetIcon
    {
        public const int Size = StarIcon.Size;

        private static readonly Color Gray = new Color(0.62f, 0.64f, 0.68f, 1f);
        private static readonly Color GrayHover = new Color(0.90f, 0.91f, 0.94f, 1f);
        private static readonly Color Purple = new Color(0.85f, 0.45f, 1f, 1f);

        private static Texture2D _normal;
        private static Texture2D _hover;
        private static Texture2D _active;

        public static Texture2D Normal
        {
            get
            {
                if (_normal == null)
                {
                    _normal = Sdf.Raster(Size, Gray, Shape);
                }
                return _normal;
            }
        }

        public static Texture2D Hover
        {
            get
            {
                if (_hover == null)
                {
                    _hover = Sdf.Raster(Size, GrayHover, Shape);
                }
                return _hover;
            }
        }

        /// <summary>Аппарат - текущая цель.</summary>
        public static Texture2D Active
        {
            get
            {
                if (_active == null)
                {
                    _active = Sdf.Raster(Size, Purple, Shape);
                }
                return _active;
            }
        }

        /// <summary>Кольцо, четыре риски наружу и точка в центре.</summary>
        private static float Shape(Vector2 p)
        {
            var c = new Vector2(Size / 2f, Size / 2f);
            float ring = Mathf.Abs((p - c).magnitude - 5.6f) - 0.8f;
            float up = Sdf.Box(p, c + new Vector2(0f, 8.0f), new Vector2(0.8f, 1.6f));
            float down = Sdf.Box(p, c + new Vector2(0f, -8.0f), new Vector2(0.8f, 1.6f));
            float left = Sdf.Box(p, c + new Vector2(-8.0f, 0f), new Vector2(1.6f, 0.8f));
            float right = Sdf.Box(p, c + new Vector2(8.0f, 0f), new Vector2(1.6f, 0.8f));
            float dot = (p - c).magnitude - 1.5f;
            return Mathf.Min(ring, Mathf.Min(Mathf.Min(up, down), Mathf.Min(Mathf.Min(left, right), dot)));
        }
    }
}
