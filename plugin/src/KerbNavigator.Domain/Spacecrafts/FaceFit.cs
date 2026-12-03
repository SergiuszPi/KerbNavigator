using System;

namespace KerbNavigator.Domain.Spacecrafts
{
    /// <summary>Прямоугольник: в пикселях картинки, в долях текстуры или на месте кнопки.</summary>
    public struct IconBox
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Width;
        public readonly float Height;

        public IconBox(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }
    }

    /// <summary>
    /// Как кнопке, снятой с центра отслеживания, лечь на место кнопки подвала
    /// вровень с рамкой соседних.
    /// <para>
    /// 2026-11-05, снимок автора: запуск и удаление рисовались файлом целиком
    /// на место 40×40 и выходили 30×35, прижатые к верху, а рамка метлы и
    /// дискеты - 37×37. В файле 128×128 у них поля 16 слева и справа и 17 снизу,
    /// в полях тень. Поля зависят от темы: без неё сплошная часть 112×104, а рамка
    /// 39×39. Поэтому они меряются по файлам, а не заданы числами.
    /// </para>
    /// </summary>
    public static class FaceFit
    {
        /// <summary>
        /// Сплошным считается всё, что не прозрачнее этой доли от самого плотного
        /// пикселя. От него, а не от единицы: у темы кнопка может быть
        /// полупрозрачной целиком, а рамка без темы и так 0,97. Тень не дотягивает: у
        /// ZTheme у самой кнопки прозрачность 1, а тень - 0,2 сбоку и 0,32 снизу;
        /// строка на границе 0,54.
        /// </summary>
        private const float SolidShare = 0.75f;

        /// <summary>
        /// Во сколько раз сплошная часть может быть вытянута, чтобы ещё считаться
        /// квадратной кнопкой. При снятии плотный участок спрайта растягивается на
        /// квадрат: 127,89×106,85, у нажатой 127,89×102,9, поэтому квадратный рисунок
        /// темы в файле вытянут в 1,2 раза, а у нажатой в 1,24. Дальше это уже не
        /// кнопка, а значок без подложки: тянуть его нельзя.
        /// </summary>
        private const float SquareStretch = 1.3f;

        /// <summary>
        /// Охват сплошной части в пикселях картинки, ось Y вверх, как у
        /// <see cref="RgbaImage"/>. Пустая картинка - вся целиком.
        /// </summary>
        public static IconBox Solid(RgbaImage image)
        {
            float top = 0f;
            for (int i = 3; i < image.Data.Length; i += 4)
            {
                top = Math.Max(top, image.Data[i]);
            }

            int x0 = image.Width, y0 = image.Height, x1 = 0, y1 = 0;
            if (top > 0f)
            {
                float solid = top * SolidShare;
                for (int y = 0; y < image.Height; y++)
                {
                    for (int x = 0; x < image.Width; x++)
                    {
                        if (image.At(x, y, 3) >= solid)
                        {
                            x0 = Math.Min(x0, x);
                            y0 = Math.Min(y0, y);
                            x1 = Math.Max(x1, x + 1);
                            y1 = Math.Max(y1, y + 1);
                        }
                    }
                }
            }

            return x1 > x0
                ? new IconBox(x0, y0, x1 - x0, y1 - y0)
                : new IconBox(0f, 0f, image.Width, image.Height);
        }

        /// <summary>
        /// Рамка кнопки скина на месте кнопки: от левого верхнего угла места, ось
        /// Y вниз, как у IMGUI. Прозрачные поля фона переносятся один к одному:
        /// скин рисует края фона без растяжки. Так и на снимке 2026-11-05: фон
        /// ZTheme 64×64 с полями 2 слева и сверху и 1 справа и снизу, на месте
        /// 40×40 рамка 37×37. Фона нет или поля не оставляют места - всё место.
        /// </summary>
        public static IconBox Frame(RgbaImage background, float placeWidth, float placeHeight)
        {
            var place = new IconBox(0f, 0f, placeWidth, placeHeight);
            if (background == null)
            {
                return place;
            }

            IconBox solid = Solid(background);
            float left = solid.X;
            float right = background.Width - solid.X - solid.Width;
            float bottom = solid.Y;
            float top = background.Height - solid.Y - solid.Height;
            float width = placeWidth - left - right;
            float height = placeHeight - top - bottom;
            return width > 0f && height > 0f ? new IconBox(left, top, width, height) : place;
        }

        /// <summary>
        /// Какую часть текстуры рисовать - в долях, ось Y вверх, как у
        /// <c>GUI.DrawTextureWithTexCoords</c>.
        /// </summary>
        public static IconBox Coords(IconBox solid, int imageWidth, int imageHeight)
        {
            return new IconBox(solid.X / imageWidth, solid.Y / imageHeight,
                solid.Width / imageWidth, solid.Height / imageHeight);
        }

        /// <summary>
        /// Куда её рисовать. Почти квадратная ложится на всю рамку: заодно уходит
        /// растяжка спрайта, описанная у <see cref="SquareStretch"/>. Вытянутая
        /// сильнее - по центру рамки, с сохранением пропорций, иначе у темы со
        /// значком без подложки значок исказится.
        /// </summary>
        public static IconBox Place(IconBox solid, IconBox frame)
        {
            float tall = solid.Height / solid.Width;
            if (tall <= SquareStretch && tall >= 1f / SquareStretch)
            {
                return frame;
            }

            float x, y, width, height;
            IconComposer.Fit(frame.X, frame.Y, frame.Width, frame.Height, solid.Width, solid.Height,
                out x, out y, out width, out height);
            return new IconBox(x, y, width, height);
        }
    }
}
