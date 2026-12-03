using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Spacecrafts
{
    /// <summary>
    /// Картинка RGBA: по четыре числа на пиксель, строки снизу вверх - так же,
    /// как у <c>Texture2D.GetPixels</c>, чтобы мост копировал без переворотов.
    /// </summary>
    public sealed class RgbaImage
    {
        public readonly int Width;
        public readonly int Height;
        public readonly float[] Data;

        public RgbaImage(int width, int height)
        {
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);
            Data = new float[Width * Height * 4];
        }

        public void Set(int x, int y, float r, float g, float b, float a)
        {
            int i = (y * Width + x) * 4;
            Data[i] = r;
            Data[i + 1] = g;
            Data[i + 2] = b;
            Data[i + 3] = a;
        }

        public float At(int x, int y, int channel)
        {
            return Data[(y * Width + x) * 4 + channel];
        }
    }

    /// <summary>
    /// Слой значка: картинка, куда её положить, оттенок и растяжка - ровно то,
    /// что у элемента <c>Image</c> интерфейса Unity.
    /// </summary>
    public sealed class IconLayer
    {
        public RgbaImage Image;

        /// <summary>Место в пикселях результата, ось Y вверх.</summary>
        public float X;
        public float Y;
        public float Width;
        public float Height;

        /// <summary>Оттенок: умножается на цвет картинки, как <c>Graphic.color</c>.</summary>
        public float TintR = 1f;
        public float TintG = 1f;
        public float TintB = 1f;
        public float TintA = 1f;

        /// <summary>
        /// Растяжка по девяти частям (<c>Image.Type.Sliced</c>): углы не тянутся,
        /// края тянутся вдоль, середина - во все стороны. Так рисуются фоны
        /// кнопок со скруглёнными углами.
        /// </summary>
        public bool Sliced;

        /// <summary>Поля в пикселях исходника: как <c>Sprite.border</c> - левое, нижнее, правое, верхнее.</summary>
        public float BorderLeft;
        public float BorderBottom;
        public float BorderRight;
        public float BorderTop;

        /// <summary>Пикселей результата на пиксель исходника в полях.</summary>
        public float BorderScale = 1f;
    }

    /// <summary>
    /// Сборка значка из слоёв на процессоре.
    /// <para>
    /// Не через видеокарту, хотя там это было бы короче, - намеренно. Ориентация
    /// осей у отрисовки в RenderTexture зависит от графического API, и это
    /// узнаётся только в игре, перезапуском. Здесь же вся математика -
    /// растяжка, наложение, оттенок - проверяется консольным прогоном. С
    /// видеокартой остаётся одна операция: скопировать спрайт как есть.
    /// </para>
    /// </summary>
    public static class IconComposer
    {
        /// <summary>
        /// Слои - от нижнего к верхнему, как в иерархии интерфейса: родитель
        /// рисуется раньше детей. Наложение - «поверх» с обычной (не
        /// предумноженной) прозрачностью, как у спрайтов интерфейса.
        /// </summary>
        public static RgbaImage Compose(int width, int height, IList<IconLayer> layers)
        {
            var result = new RgbaImage(width, height);
            if (layers == null)
            {
                return result;
            }

            foreach (IconLayer layer in layers)
            {
                if (layer == null || layer.Image == null || layer.Width <= 0f || layer.Height <= 0f)
                {
                    continue;
                }
                Draw(result, layer);
            }
            return result;
        }

        /// <summary>
        /// Вписать картинку в прямоугольник с сохранением пропорций и по центру -
        /// как <c>Image.preserveAspect</c>.
        /// </summary>
        public static void Fit(float x, float y, float width, float height, float sourceWidth,
            float sourceHeight, out float fx, out float fy, out float fw, out float fh)
        {
            fx = x;
            fy = y;
            fw = width;
            fh = height;
            if (sourceWidth <= 0f || sourceHeight <= 0f || width <= 0f || height <= 0f)
            {
                return;
            }

            float scale = Math.Min(width / sourceWidth, height / sourceHeight);
            fw = sourceWidth * scale;
            fh = sourceHeight * scale;
            fx = x + (width - fw) / 2f;
            fy = y + (height - fh) / 2f;
        }

        /// <summary>Прозрачнее этого - ещё не рисунок: почти пустая кайма спрайта.</summary>
        private const float InkAlpha = 1f / 16f;

        /// <summary>
        /// Значок нужного размера из большого спрайта (2026-11-02, значки карты
        /// игры для Kerb Atlas): обрезать по рисунку и вписать в квадрат по
        /// центру, с сохранением пропорций. Усреднение по площади, а не выборка,
        /// как у <see cref="Compose"/>: при сжатии вчетверо выборка теряет тонкие
        /// линии - мачту ровера, рамку шлема. С весом прозрачности: иначе цвет
        /// пустых пикселей дал бы тёмную кайму.
        /// </summary>
        public static RgbaImage Shrink(RgbaImage source, int size)
        {
            var result = new RgbaImage(size, size);
            int x0 = source.Width, y0 = source.Height, x1 = 0, y1 = 0;
            for (int y = 0; y < source.Height; y++)
            {
                for (int x = 0; x < source.Width; x++)
                {
                    if (source.At(x, y, 3) > InkAlpha)
                    {
                        x0 = Math.Min(x0, x);
                        y0 = Math.Min(y0, y);
                        x1 = Math.Max(x1, x + 1);
                        y1 = Math.Max(y1, y + 1);
                    }
                }
            }
            if (x1 <= x0)
            {
                return result;
            }

            float fx, fy, fw, fh;
            Fit(0f, 0f, result.Width, result.Height, x1 - x0, y1 - y0, out fx, out fy, out fw, out fh);
            float step = (x1 - x0) / fw;
            for (int y = 0; y < result.Height; y++)
            {
                float v = y0 + (y - fy) * step;
                for (int x = 0; x < result.Width; x++)
                {
                    float u = x0 + (x - fx) * step;
                    Average(source, u, v, step, x0, y0, x1, y1, result, x, y);
                }
            }
            return result;
        }

        /// <summary>
        /// Пиксель значка - среднее по участку исходника со стороной
        /// <paramref name="step"/>, начиная с (<paramref name="u"/>,
        /// <paramref name="v"/>). За охватом рисунка - пусто: участок на краю
        /// рисунка выходит полупрозрачным.
        /// </summary>
        private static void Average(RgbaImage source, float u, float v, float step, int x0, int y0, int x1,
            int y1, RgbaImage result, int x, int y)
        {
            float r = 0f, g = 0f, b = 0f, a = 0f;
            int xa = Math.Max(x0, (int)Math.Floor(u));
            int xb = Math.Min(x1, (int)Math.Ceiling(u + step));
            int ya = Math.Max(y0, (int)Math.Floor(v));
            int yb = Math.Min(y1, (int)Math.Ceiling(v + step));
            for (int sy = ya; sy < yb; sy++)
            {
                float rows = Math.Min(v + step, sy + 1f) - Math.Max(v, sy);
                for (int sx = xa; sx < xb; sx++)
                {
                    float share = (Math.Min(u + step, sx + 1f) - Math.Max(u, sx)) * rows * source.At(sx, sy, 3);
                    r += source.At(sx, sy, 0) * share;
                    g += source.At(sx, sy, 1) * share;
                    b += source.At(sx, sy, 2) * share;
                    a += share;
                }
            }
            if (a > 0f)
            {
                result.Set(x, y, r / a, g / a, b / a, Math.Min(1f, a / (step * step)));
            }
        }

        /// <summary>
        /// Значок в цвете состояния (2026-11-02): самый светлый пиксель рисунка
        /// становится ровно этим цветом, остальные - темнее по своей яркости,
        /// прозрачность умножается на <paramref name="a"/>. От самого светлого, а
        /// не от белого: тема может перекрасить значки игры (у автора светлое в
        /// них серое), а цвет отметки от темы зависеть не должен. Тёмные детали -
        /// стекло шлема - остаются тёмными.
        /// </summary>
        public static RgbaImage Tinted(RgbaImage source, float r, float g, float b, float a)
        {
            float top = 0f;
            for (int y = 0; y < source.Height; y++)
            {
                for (int x = 0; x < source.Width; x++)
                {
                    if (source.At(x, y, 3) > InkAlpha)
                    {
                        top = Math.Max(top, Luma(source, x, y));
                    }
                }
            }

            var result = new RgbaImage(source.Width, source.Height);
            for (int y = 0; y < source.Height; y++)
            {
                for (int x = 0; x < source.Width; x++)
                {
                    float k = top > 0f ? Math.Min(1f, Luma(source, x, y) / top) : 1f;
                    result.Set(x, y, r * k, g * k, b * k, a * source.At(x, y, 3));
                }
            }
            return result;
        }

        private static float Luma(RgbaImage image, int x, int y)
        {
            return 0.299f * image.At(x, y, 0) + 0.587f * image.At(x, y, 1) + 0.114f * image.At(x, y, 2);
        }

        private static void Draw(RgbaImage dst, IconLayer layer)
        {
            int x0 = Math.Max(0, (int)Math.Floor(layer.X));
            int y0 = Math.Max(0, (int)Math.Floor(layer.Y));
            int x1 = Math.Min(dst.Width, (int)Math.Ceiling(layer.X + layer.Width));
            int y1 = Math.Min(dst.Height, (int)Math.Ceiling(layer.Y + layer.Height));
            RgbaImage src = layer.Image;

            for (int y = y0; y < y1; y++)
            {
                float cy = y + 0.5f;
                if (cy < layer.Y || cy >= layer.Y + layer.Height)
                {
                    continue;
                }
                float sy = Source(cy - layer.Y, layer.Height, src.Height,
                    layer.Sliced ? layer.BorderBottom : 0f, layer.Sliced ? layer.BorderTop : 0f,
                    layer.BorderScale);

                for (int x = x0; x < x1; x++)
                {
                    float cx = x + 0.5f;
                    if (cx < layer.X || cx >= layer.X + layer.Width)
                    {
                        continue;
                    }
                    float sx = Source(cx - layer.X, layer.Width, src.Width,
                        layer.Sliced ? layer.BorderLeft : 0f, layer.Sliced ? layer.BorderRight : 0f,
                        layer.BorderScale);

                    float r, g, b, a;
                    Sample(src, sx, sy, out r, out g, out b, out a);
                    Over(dst, x, y, r * layer.TintR, g * layer.TintG, b * layer.TintB, a * layer.TintA);
                }
            }
        }

        /// <summary>
        /// Координата в исходнике (в пикселях, непрерывная) для точки результата.
        /// Без полей - растяжка целиком. С полями - как у Unity: поля переносятся
        /// в масштабе <paramref name="scale"/>, а если им не хватает места, оба
        /// сжимаются пропорционально; середина тянется на остаток.
        /// </summary>
        private static float Source(float d, float size, int sourceSize, float border0, float border1,
            float scale)
        {
            if (border0 <= 0f && border1 <= 0f)
            {
                return d / size * sourceSize;
            }

            float b0 = border0 * scale;
            float b1 = border1 * scale;
            float shrink = 1f;
            if (b0 + b1 > size)
            {
                shrink = size / (b0 + b1);
                b0 *= shrink;
                b1 *= shrink;
            }

            if (d < b0)
            {
                return d / (scale * shrink);
            }
            if (d > size - b1)
            {
                return sourceSize - (size - d) / (scale * shrink);
            }

            float middle = size - b0 - b1;
            float sourceMiddle = sourceSize - border0 - border1;
            return border0 + (middle > 0f ? (d - b0) / middle * sourceMiddle : 0f);
        }

        /// <summary>Билинейная выборка с прижатием к краю, как у текстуры с Clamp.</summary>
        private static void Sample(RgbaImage src, float sx, float sy, out float r, out float g,
            out float b, out float a)
        {
            float fx = sx - 0.5f;
            float fy = sy - 0.5f;
            int ix = (int)Math.Floor(fx);
            int iy = (int)Math.Floor(fy);
            float tx = fx - ix;
            float ty = fy - iy;

            int xa = Clamp(ix, src.Width);
            int xb = Clamp(ix + 1, src.Width);
            int ya = Clamp(iy, src.Height);
            int yb = Clamp(iy + 1, src.Height);

            r = Lerp2(src, xa, xb, ya, yb, tx, ty, 0);
            g = Lerp2(src, xa, xb, ya, yb, tx, ty, 1);
            b = Lerp2(src, xa, xb, ya, yb, tx, ty, 2);
            a = Lerp2(src, xa, xb, ya, yb, tx, ty, 3);
        }

        private static float Lerp2(RgbaImage src, int xa, int xb, int ya, int yb, float tx, float ty,
            int c)
        {
            float bottom = src.At(xa, ya, c) * (1f - tx) + src.At(xb, ya, c) * tx;
            float top = src.At(xa, yb, c) * (1f - tx) + src.At(xb, yb, c) * tx;
            return bottom * (1f - ty) + top * ty;
        }

        private static int Clamp(int i, int size)
        {
            return i < 0 ? 0 : (i >= size ? size - 1 : i);
        }

        /// <summary>Наложение «поверх» с обычной прозрачностью.</summary>
        private static void Over(RgbaImage dst, int x, int y, float r, float g, float b, float a)
        {
            if (a <= 0f)
            {
                return;
            }

            float dr = dst.At(x, y, 0);
            float dg = dst.At(x, y, 1);
            float db = dst.At(x, y, 2);
            float da = dst.At(x, y, 3);

            float outA = a + da * (1f - a);
            if (outA <= 0f)
            {
                dst.Set(x, y, 0f, 0f, 0f, 0f);
                return;
            }

            float keep = da * (1f - a);
            dst.Set(x, y,
                (r * a + dr * keep) / outA,
                (g * a + dg * keep) / outA,
                (b * a + db * keep) / outA,
                outA);
        }
    }
}
