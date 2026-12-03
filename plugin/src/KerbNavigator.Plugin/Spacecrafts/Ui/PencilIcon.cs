using UnityEngine;

namespace KerbNavigator.Spacecrafts.Ui
{
    /// <summary>
    /// Карандаш в строке списка - «переименовать», слева от звёздочки. Того же
    /// размера и серого, что контур звёздочки, чтобы они читались одной парой.
    /// </summary>
    internal static class PencilIcon
    {
        public const int Size = StarIcon.Size;

        private static readonly Color Gray = new Color(0.62f, 0.64f, 0.68f, 1f);
        private static readonly Color GrayHover = new Color(0.90f, 0.91f, 0.94f, 1f);

        private static Texture2D _normal;
        private static Texture2D _hover;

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

        /// <summary>
        /// Остриём влево-вниз: корпус, заточка и колпачок, отделённые зазорами.
        /// На 15 % крупнее исходной фигуры - без этого рядом со звёздочкой
        /// карандаш терялся.
        /// </summary>
        private static float Shape(Vector2 p)
        {
            Vector2 q = Sdf.Diagonal(p, new Vector2(Size / 2f, Size / 2f), 1.15f);

            float body = Sdf.Box(q, new Vector2(0f, 1.0f), new Vector2(2.0f, 4.6f));
            float tip = Sdf.Polygon(q, new[] { new Vector2(-2.0f, -4.3f), new Vector2(2.0f, -4.3f), new Vector2(0f, -8.0f) });
            float cap = Sdf.Box(q, new Vector2(0f, 7.1f), new Vector2(2.0f, 0.9f));
            return Mathf.Min(body, Mathf.Min(tip, cap));
        }
    }
}
