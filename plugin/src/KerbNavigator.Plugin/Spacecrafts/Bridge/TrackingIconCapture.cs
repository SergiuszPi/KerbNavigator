using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using KerbNavigator.Domain.Spacecrafts;
using KerbNavigator.Spacecrafts.Ui;
using KSP.UI.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace KerbNavigator.Spacecrafts.Bridge
{
    /// <summary>
    /// Снимает значки с кнопок центра отслеживания и кладёт копию в
    /// PluginData. Вызывается, когда сцена центра отслеживания загружена.
    /// <para>
    /// Почему так, а не из файлов: значки центра отслеживания лежат в ресурсах
    /// его сцены, отдельных файлов в игре нет, а вне сцены их нет и в памяти.
    /// Копия остаётся в установке игрока и в мод не входит.
    /// </para>
    /// <para>
    /// Как устроена кнопка внутри - одна картинка или фон и рисунок, - заранее
    /// неизвестно, поэтому снимается всё: каждая картинка поддерева кнопки как
    /// слой, с её местом, оттенком и растяжкой, а состояния кнопки - по её
    /// переходу (смена спрайта или оттенка). Рядом пишется разбор
    /// <c>capture.txt</c> и сырые спрайты в <c>raw/</c>: если сборка выйдет
    /// неверной, по ним видно, что там на самом деле.
    /// </para>
    /// <para>
    /// С видеокартой - одна операция: скопировать спрайт как есть. Сборка
    /// слоёв - на процессоре, в домене (<see cref="IconComposer"/>), и проверена
    /// консольным прогоном.
    /// </para>
    /// </summary>
    internal static class TrackingIconCapture
    {
        private const string Tag = "[KerbNavigator]";

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly string[] States = { "normal", "hover", "pressed", "disabled" };

        /// <summary>Снять значки, если их нет или они старого формата.</summary>
        public static bool Needed
        {
            get { return !TrackingIcons.Current; }
        }

        /// <summary>Возвращает true, если обе кнопки сняты.</summary>
        public static bool Capture(SpaceTracking ts)
        {
            string folder = TrackingIcons.Folder;
            Directory.CreateDirectory(folder);
            Directory.CreateDirectory(Path.Combine(folder, "raw"));

            var report = new StringBuilder();
            report.AppendLine("# Значки центра отслеживания - разбор захвата");
            report.AppendLine("utc = " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", Inv));
            report.AppendLine("ksp = " + Versioning.VersionString);
            report.AppendLine("format = " + TrackingIcons.FormatVersion.ToString(Inv));
            report.AppendLine("colorSpace = " + QualitySettings.activeColorSpace);
            report.AppendLine("screen = " + Screen.width.ToString(Inv) + "x" + Screen.height.ToString(Inv));
            report.AppendLine();

            bool fly = CaptureButton(ts.FlyButton, "fly", report);
            bool terminate = CaptureButton(ts.DeleteButton, "terminate", report);

            // UTF-8 без метки порядка байтов: разбор читают и люди, и программы.
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(folder, "capture.txt"), report.ToString(), utf8);

            if (fly && terminate)
            {
                File.WriteAllText(Path.Combine(folder, TrackingIcons.FormatFile),
                    TrackingIcons.FormatVersion.ToString(Inv), utf8);
            }

            Debug.Log(Tag + " значки центра отслеживания: «полёт» " + (fly ? "снят" : "НЕ снят")
                      + ", «уничтожить» " + (terminate ? "снят" : "НЕ снят") + "; разбор - " + folder);
            return fly && terminate;
        }

        /// <summary>Часть кнопки, ставшая слоем значка.</summary>
        private sealed class Part
        {
            public Image Image;
            public Rect Local;
            public bool IsTarget;
        }

        private static bool CaptureButton(Button button, string name, StringBuilder report)
        {
            report.AppendLine("=== " + name + " ===");
            if (button == null)
            {
                report.AppendLine("кнопки нет");
                report.AppendLine();
                return false;
            }

            var root = button.transform as RectTransform;
            if (root == null)
            {
                report.AppendLine("у кнопки нет RectTransform");
                report.AppendLine();
                return false;
            }

            Rect rootRect = root.rect;
            ColorBlock colors = button.colors;
            SpriteState swap = button.spriteState;
            report.AppendLine("путь = " + PathOf(button.transform, null));
            report.AppendLine("размер = " + F(rootRect.width) + " x " + F(rootRect.height));
            report.AppendLine("interactable = " + button.interactable);
            report.AppendLine("переход = " + button.transition);
            report.AppendLine("цвета: normal " + C(colors.normalColor) + ", highlighted " + C(colors.highlightedColor)
                              + ", pressed " + C(colors.pressedColor) + ", disabled " + C(colors.disabledColor)
                              + ", multiplier " + F(colors.colorMultiplier));
            report.AppendLine("спрайты состояний: highlighted " + N(swap.highlightedSprite)
                              + ", pressed " + N(swap.pressedSprite) + ", disabled " + N(swap.disabledSprite));
            report.AppendLine("targetGraphic = " + (button.targetGraphic != null
                ? PathOf(button.targetGraphic.transform, button.transform) : "нет"));

            report.AppendLine("поддерево:");
            foreach (Transform t in button.GetComponentsInChildren<Transform>(true))
            {
                var names = new List<string>();
                foreach (Component c in t.GetComponents<Component>())
                {
                    if (c != null && !(c is Transform))
                    {
                        names.Add(c.GetType().Name);
                    }
                }
                report.AppendLine("  " + PathOf(t, button.transform) + (t.gameObject.activeInHierarchy ? "" : " (неактивен)")
                                  + ": " + string.Join(", ", names.ToArray()));
            }

            var copies = new Dictionary<Sprite, RgbaImage>();
            var parts = new List<Part>();
            int index = 0;

            foreach (Image image in button.GetComponentsInChildren<Image>(true))
            {
                Sprite sprite = image.sprite;
                Rect local = LocalRect(root, image.rectTransform);
                report.AppendLine("картинка " + index.ToString(Inv) + ": " + PathOf(image.transform, button.transform)
                                  + ", видна " + image.isActiveAndEnabled
                                  + ", спрайт " + N(sprite)
                                  + (sprite != null ? " (" + Describe(sprite) + ")" : "")
                                  + ", тип " + image.type
                                  + ", цвет " + C(image.color)
                                  + ", preserveAspect " + image.preserveAspect
                                  + ", место " + F(local.x) + "," + F(local.y) + " " + F(local.width) + "x" + F(local.height)
                                  + ", pixelsPerUnit " + F(image.pixelsPerUnit)
                                  + " x" + F(image.pixelsPerUnitMultiplier));

                if (image.isActiveAndEnabled && sprite != null)
                {
                    RgbaImage pixels = Copy(sprite, copies);
                    if (pixels != null)
                    {
                        SavePng(Path.Combine(Path.Combine(TrackingIcons.Folder, "raw"),
                            name + "-" + index.ToString(Inv) + "-" + Safe(sprite.name) + ".png"), pixels);
                        parts.Add(new Part
                        {
                            Image = image,
                            Local = local,
                            IsTarget = button.targetGraphic == image,
                        });
                    }
                }
                index++;
            }

            if (parts.Count == 0)
            {
                report.AppendLine("слоёв нет - значок не собран");
                report.AppendLine();
                return false;
            }

            float scale = Density(parts);
            int width = Mathf.Clamp(Mathf.CeilToInt(rootRect.width * scale), 4, 512);
            int height = Mathf.Clamp(Mathf.CeilToInt(rootRect.height * scale), 4, 512);
            report.AppendLine("сборка = " + width.ToString(Inv) + "x" + height.ToString(Inv) + ", масштаб " + F(scale)
                              + ", слоёв " + parts.Count.ToString(Inv));

            bool visible = false;
            foreach (string state in States)
            {
                var layers = new List<IconLayer>();
                foreach (Part part in parts)
                {
                    IconLayer layer = Layer(part, state, button, scale, copies);
                    if (layer != null)
                    {
                        layers.Add(layer);
                    }
                }

                RgbaImage composed = IconComposer.Compose(width, height, layers);
                string file = state == "normal" ? name + ".png" : name + "-" + state + ".png";
                SavePng(Path.Combine(TrackingIcons.Folder, file), composed);

                if (state == "normal")
                {
                    visible = HasInk(composed);
                    report.AppendLine("видимые пиксели в обычном состоянии: " + (visible ? "есть" : "НЕТ"));
                }
            }

            report.AppendLine();
            return visible;
        }

        /// <summary>
        /// Слой для одного состояния. Переход кнопки действует только на её
        /// targetGraphic: остальные картинки поддерева рисуются как есть.
        /// </summary>
        private static IconLayer Layer(Part part, string state, Button button, float scale,
            Dictionary<Sprite, RgbaImage> copies)
        {
            Image image = part.Image;
            Sprite sprite = image.sprite;
            Color tint = image.color;

            if (part.IsTarget)
            {
                if (button.transition == Selectable.Transition.SpriteSwap)
                {
                    Sprite swapped = SwapFor(button.spriteState, state);
                    if (swapped != null)
                    {
                        sprite = swapped;
                    }
                }
                else if (button.transition == Selectable.Transition.ColorTint)
                {
                    Color c = ColorFor(button.colors, state) * button.colors.colorMultiplier;
                    tint = new Color(
                        Mathf.Clamp01(tint.r * c.r), Mathf.Clamp01(tint.g * c.g),
                        Mathf.Clamp01(tint.b * c.b), Mathf.Clamp01(tint.a * c.a));
                }
            }

            RgbaImage pixels = Copy(sprite, copies);
            if (pixels == null)
            {
                return null;
            }

            float x = part.Local.x * scale;
            float y = part.Local.y * scale;
            float w = part.Local.width * scale;
            float h = part.Local.height * scale;
            if (image.preserveAspect && image.type == Image.Type.Simple)
            {
                IconComposer.Fit(x, y, w, h, pixels.Width, pixels.Height, out x, out y, out w, out h);
            }

            Vector4 border = sprite.border;
            bool sliced = image.type == Image.Type.Sliced && border.sqrMagnitude > 0f;

            // Поле спрайта в единицах интерфейса - пиксели, делённые на
            // pixelsPerUnit картинки с её множителем: так считает сам Unity
            // (Image.multipliedPixelsPerUnit). В пикселях сборки - ещё на масштаб.
            float perUnit = image.pixelsPerUnit * image.pixelsPerUnitMultiplier;
            float borderScale = perUnit > 0f ? scale / perUnit : scale;

            return new IconLayer
            {
                Image = pixels,
                X = x,
                Y = y,
                Width = w,
                Height = h,
                TintR = tint.r,
                TintG = tint.g,
                TintB = tint.b,
                TintA = tint.a,
                Sliced = sliced,
                BorderLeft = border.x,
                BorderBottom = border.y,
                BorderRight = border.z,
                BorderTop = border.w,
                BorderScale = borderScale,
            };
        }

        private static Sprite SwapFor(SpriteState swap, string state)
        {
            switch (state)
            {
                case "hover": return swap.highlightedSprite;
                case "pressed": return swap.pressedSprite;
                case "disabled": return swap.disabledSprite;
                default: return null;
            }
        }

        private static Color ColorFor(ColorBlock colors, string state)
        {
            switch (state)
            {
                case "hover": return colors.highlightedColor;
                case "pressed": return colors.pressedColor;
                case "disabled": return colors.disabledColor;
                default: return colors.normalColor;
            }
        }

        /// <summary>
        /// Сколько пикселей сборки на единицу интерфейса: родная плотность
        /// самого подробного спрайта, чтобы значок не размылся. Прижато к 1–4.
        /// </summary>
        private static float Density(List<Part> parts)
        {
            float best = 0f;
            foreach (Part part in parts)
            {
                Sprite sprite = part.Image.sprite;
                if (sprite == null || part.Local.width <= 0f || part.Local.height <= 0f
                    || part.Image.type == Image.Type.Sliced)
                {
                    continue;
                }
                best = Mathf.Max(best, Mathf.Max(sprite.rect.width / part.Local.width,
                    sprite.rect.height / part.Local.height));
            }
            return best > 0f ? Mathf.Clamp(best, 1f, 4f) : 2f;
        }

        /// <summary>Место картинки внутри кнопки: от её левого нижнего угла, ось Y вверх.</summary>
        private static Rect LocalRect(RectTransform root, RectTransform child)
        {
            var corners = new Vector3[4];
            child.GetWorldCorners(corners);
            Vector3 a = root.InverseTransformPoint(corners[0]);
            Vector3 c = root.InverseTransformPoint(corners[2]);
            Rect r = root.rect;
            return new Rect(
                Mathf.Min(a.x, c.x) - r.xMin, Mathf.Min(a.y, c.y) - r.yMin,
                Mathf.Abs(c.x - a.x), Mathf.Abs(c.y - a.y));
        }

        /// <summary>
        /// Копия спрайта с видеокарты. Атлас интерфейса обычно нечитаем с
        /// процессора, поэтому - через RenderTexture: Blit нужного участка и
        /// ReadPixels. Размер RenderTexture равен участку, и выборка попадает
        /// ровно в центры текселей - соседние спрайты атласа не подмешиваются.
        /// </summary>
        internal static RgbaImage Copy(Sprite sprite, Dictionary<Sprite, RgbaImage> copies)
        {
            if (sprite == null || sprite.texture == null)
            {
                return null;
            }

            RgbaImage cached;
            if (copies.TryGetValue(sprite, out cached))
            {
                return cached;
            }

            RgbaImage image = Copy(sprite.texture, SourceRect(sprite));
            copies[sprite] = image;
            return image;
        }

        /// <summary>Копия текстуры целиком с видеокарты, например фона кнопки скина. Нет текстуры - <c>null</c>.</summary>
        internal static RgbaImage Copy(Texture2D source)
        {
            return source != null ? Copy(source, new Rect(0f, 0f, source.width, source.height)) : null;
        }

        private static RgbaImage Copy(Texture2D source, Rect r)
        {
            int w = Mathf.Max(1, Mathf.RoundToInt(r.width));
            int h = Mathf.Max(1, Mathf.RoundToInt(r.height));

            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Default);
            RenderTexture previous = RenderTexture.active;
            var copy = new Texture2D(w, h, TextureFormat.ARGB32, false);
            try
            {
                Graphics.Blit(source, rt,
                    new Vector2(r.width / source.width, r.height / source.height),
                    new Vector2(r.x / source.width, r.y / source.height));
                RenderTexture.active = rt;
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                copy.Apply();
                return Pixels(copy);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(copy);
            }
        }

        /// <summary>Пиксели читаемой текстуры.</summary>
        internal static RgbaImage Pixels(Texture2D readable)
        {
            Color[] pixels = readable.GetPixels();
            var image = new RgbaImage(readable.width, readable.height);
            for (int i = 0; i < pixels.Length; i++)
            {
                image.Data[i * 4] = pixels[i].r;
                image.Data[i * 4 + 1] = pixels[i].g;
                image.Data[i * 4 + 2] = pixels[i].b;
                image.Data[i * 4 + 3] = pixels[i].a;
            }
            return image;
        }

        /// <summary>
        /// Участок спрайта в атласе. <c>textureRect</c> бросает исключение у
        /// плотно упакованных спрайтов (Tight) - тогда берётся охват их UV.
        /// </summary>
        private static Rect SourceRect(Sprite sprite)
        {
            try
            {
                return sprite.textureRect;
            }
            catch (Exception)
            {
                Vector2[] uv = sprite.uv;
                if (uv == null || uv.Length == 0)
                {
                    return sprite.rect;
                }

                float x0 = 1f, y0 = 1f, x1 = 0f, y1 = 0f;
                foreach (Vector2 p in uv)
                {
                    x0 = Mathf.Min(x0, p.x);
                    y0 = Mathf.Min(y0, p.y);
                    x1 = Mathf.Max(x1, p.x);
                    y1 = Mathf.Max(y1, p.y);
                }
                Texture2D t = sprite.texture;
                return new Rect(x0 * t.width, y0 * t.height, (x1 - x0) * t.width, (y1 - y0) * t.height);
            }
        }

        private static string Describe(Sprite sprite)
        {
            Rect r = SourceRect(sprite);
            Vector4 b = sprite.border;
            Texture2D t = sprite.texture;
            return "текстура " + (t != null ? t.name + " " + t.width.ToString(Inv) + "x" + t.height.ToString(Inv) : "нет")
                   + ", участок " + F(r.x) + "," + F(r.y) + " " + F(r.width) + "x" + F(r.height)
                   + ", поля " + F(b.x) + "," + F(b.y) + "," + F(b.z) + "," + F(b.w)
                   + ", упакован " + sprite.packed
                   + ", ppu " + F(sprite.pixelsPerUnit);
        }

        internal static bool HasInk(RgbaImage image)
        {
            for (int i = 3; i < image.Data.Length; i += 4)
            {
                if (image.Data[i] > 0.05f)
                {
                    return true;
                }
            }
            return false;
        }

        internal static void SavePng(string path, RgbaImage image)
        {
            var tex = new Texture2D(image.Width, image.Height, TextureFormat.ARGB32, false);
            try
            {
                var colors = new Color[image.Width * image.Height];
                for (int i = 0; i < colors.Length; i++)
                {
                    colors[i] = new Color(image.Data[i * 4], image.Data[i * 4 + 1],
                        image.Data[i * 4 + 2], image.Data[i * 4 + 3]);
                }
                tex.SetPixels(colors);
                tex.Apply();
                File.WriteAllBytes(path, ImageConversion.EncodeToPNG(tex));
            }
            finally
            {
                UnityEngine.Object.Destroy(tex);
            }
        }

        private static string PathOf(Transform t, Transform stop)
        {
            var names = new List<string>();
            for (Transform cur = t; cur != null && cur != stop; cur = cur.parent)
            {
                names.Insert(0, cur.name);
                if (stop == null && names.Count >= 6)
                {
                    break;
                }
            }
            return names.Count == 0 ? "." : string.Join("/", names.ToArray());
        }

        /// <summary>Имя файла из имени спрайта: без символов, которых не любит файловая система.</summary>
        private static string Safe(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "sprite";
            }
            var sb = new StringBuilder(name.Length);
            foreach (char ch in name)
            {
                sb.Append(char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' ? ch : '_');
            }
            return sb.ToString();
        }

        private static string N(Sprite sprite)
        {
            return sprite != null ? "«" + sprite.name + "»" : "нет";
        }

        private static string F(float value)
        {
            return value.ToString("0.##", Inv);
        }

        private static string C(Color c)
        {
            return "(" + F(c.r) + ", " + F(c.g) + ", " + F(c.b) + ", " + F(c.a) + ")";
        }
    }
}
