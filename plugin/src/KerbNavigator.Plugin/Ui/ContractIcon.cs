using KerbNavigator.Spacecrafts.Ui;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Лист с загнутым углом и строками - значок контрактов у планеты в окнах запуска (2027-01-01, просьба автора).
    /// Рисуется кодом, как остальные значки окна.
    /// </summary>
    internal static class ContractIcon
    {
        public const int Size = 16;

        private static readonly Color Amber = new Color(0.96f, 0.68f, 0.22f, 1f);
        private static readonly Color AmberHover = new Color(1f, 0.86f, 0.52f, 1f);

        /// <summary>Половина толщины черты.</summary>
        private const float Stroke = 0.8f;

        /// <summary>Края листа и длина стороны загнутого угла, в пикселях значка.</summary>
        private const float Left = 3f;
        private const float Right = 13f;
        private const float Bottom = 1.5f;
        private const float Top = 14.5f;
        private const float Fold = 3.5f;

        private static Texture2D _normal;
        private static Texture2D _hover;

        public static Texture2D Normal
        {
            get { return Ensure(ref _normal, Amber); }
        }

        public static Texture2D Hover
        {
            get { return Ensure(ref _hover, AmberHover); }
        }

        private static Texture2D Ensure(ref Texture2D texture, Color color)
        {
            if (texture == null)
            {
                texture = Sdf.Raster(Size, color, Shape);
            }
            return texture;
        }

        /// <summary>Ось y - снизу вверх, как у текстуры.</summary>
        private static float Shape(Vector2 p)
        {
            var bottomLeft = new Vector2(Left, Bottom);
            var bottomRight = new Vector2(Right, Bottom);
            var foldRight = new Vector2(Right, Top - Fold);
            var foldTop = new Vector2(Right - Fold, Top);
            var topLeft = new Vector2(Left, Top);

            float d = Sdf.Segment(p, bottomLeft, bottomRight);
            d = Mathf.Min(d, Sdf.Segment(p, bottomRight, foldRight));
            d = Mathf.Min(d, Sdf.Segment(p, foldRight, foldTop));
            d = Mathf.Min(d, Sdf.Segment(p, foldTop, topLeft));
            d = Mathf.Min(d, Sdf.Segment(p, topLeft, bottomLeft));

            // Три строки текста.
            d = Mathf.Min(d, Sdf.Segment(p, new Vector2(5.5f, 10f), new Vector2(8.5f, 10f)));
            d = Mathf.Min(d, Sdf.Segment(p, new Vector2(5.5f, 7f), new Vector2(10.5f, 7f)));
            d = Mathf.Min(d, Sdf.Segment(p, new Vector2(5.5f, 4f), new Vector2(10.5f, 4f)));
            return d - Stroke;
        }
    }
}
