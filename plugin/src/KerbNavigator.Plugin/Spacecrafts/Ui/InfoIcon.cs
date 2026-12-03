using UnityEngine;

namespace KerbNavigator.Spacecrafts.Ui
{
    /// <summary>
    /// Значок справки в строке тела - справка о теле по клику (§17): «!» в
    /// кружке. Был «?» (заменён 2026-10-25 по просьбе). Серый, как прицел и
    /// карандаш; под курсором и у открытой справки - светлый.
    /// <para>
    /// Кружок залитый, а знак в нём вырезан: контурное кольцо сделало бы
    /// значок двойником прицела, который стоит рядом в полёте, - прицел и есть
    /// кольцо с точкой.
    /// </para>
    /// </summary>
    internal static class InfoIcon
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

        /// <summary>Под курсором и у открытой справки.</summary>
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
        /// Залитый круг, из которого вырезаны черта и точка «!». У текстуры ось
        /// Y смотрит вверх: черта - выше центра, точка - ниже. Для «i» вместо
        /// «!» достаточно поменять их местами: точку наверх (Y 13,9), черту
        /// вниз (Y 8,1).
        /// </summary>
        private static float Shape(Vector2 p)
        {
            var c = new Vector2(Size / 2f, Size / 2f);
            float disc = (p - c).magnitude - 7.6f;
            float stem = Sdf.Box(p, new Vector2(Size / 2f, 11.9f), new Vector2(1.15f, 3.1f));
            float dot = (p - new Vector2(Size / 2f, 6.1f)).magnitude - 1.45f;
            return Mathf.Max(disc, -Mathf.Min(stem, dot));
        }
    }
}
