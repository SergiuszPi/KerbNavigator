using System;
using System.Globalization;
using System.IO;
using KerbNavigator.Domain.Spacecrafts;
using KerbNavigator.Spacecrafts.Bridge;
using UnityEngine;

namespace KerbNavigator.Spacecrafts.Ui
{
    /// <summary>
    /// Одно состояние снятой кнопки: что и куда рисовать. У каждого файла свои поля:
    /// у нажатой кнопки ZTheme сплошная часть на 4 строки длиннее, чем у остальных,
    /// и со своим участком кнопка лежит на рамке ровно во всех состояниях.
    /// </summary>
    internal sealed class FaceImage
    {
        public Texture2D Texture;

        /// <summary>Сплошная часть файла, без полей и тени: доли текстуры, ось Y вверх.</summary>
        public Rect Coords;

        /// <summary>Куда она ложится: от левого верхнего угла места кнопки, ось Y вниз.</summary>
        public Rect Place;

        /// <summary>Куда рисовать на этом месте кнопки.</summary>
        public Rect On(Rect button)
        {
            return new Rect(button.x + Place.x, button.y + Place.y, Place.width, Place.height);
        }
    }

    /// <summary>Кнопка целиком в четырёх состояниях - как её рисует центр отслеживания.</summary>
    internal sealed class ButtonFace
    {
        public FaceImage Normal;
        public FaceImage Hover;
        public FaceImage Pressed;

        /// <summary><c>null</c> - погашенную кнопку рисовать блёклой копией обычной.</summary>
        public FaceImage Disabled;
    }

    /// <summary>
    /// Значки центра отслеживания, снятые с его кнопок и сохранённые в
    /// PluginData. Снимает их <c>Bridge.TrackingIconCapture</c> при заходе в
    /// центр отслеживания; здесь - чтение файлов и замер их полей.
    /// <para>
    /// Нет файлов - <c>null</c>, и окно рисует значки кодом
    /// (<see cref="ActionIcons"/>). Значки старого формата не показываются
    /// вовсе: формат поднимают, когда прежняя сборка значка оказалась неверной,
    /// и показывать её незачем - до нового захода лучше нарисованные.
    /// </para>
    /// <para>
    /// Файлы - как снято, вместе с полями и тенью. Что из них показать и куда, решает
    /// <see cref="FaceFit"/> при чтении, поэтому значки снимать заново не нужно.
    /// </para>
    /// </summary>
    internal static class TrackingIcons
    {
        private const string Tag = "[KerbNavigator]";

        /// <summary>
        /// Версия сборки значка. Поднять, если поменялся способ сборки: при
        /// следующем заходе в центр отслеживания значки снимутся заново.
        /// </summary>
        public const int FormatVersion = 1;

        public const string FormatFile = "format.txt";

        /// <summary>Сторона места кнопки в подвале.</summary>
        public const float ButtonSize = 40f;

        private static bool _loaded;
        private static ButtonFace _fly;
        private static ButtonFace _terminate;

        /// <summary>
        /// PluginData - соглашение KSP для данных мода: игра не разбирает
        /// содержимое этой папки как конфигурацию. Значки здесь - копия из
        /// установки игрока, в сам мод они не входят.
        /// </summary>
        public static string Folder
        {
            get
            {
                return Path.Combine(Path.Combine(Path.Combine(KSPUtil.ApplicationRootPath, "GameData"),
                    Path.Combine("KerbNavigator", "PluginData")), "icons");
            }
        }

        public static ButtonFace Fly
        {
            get
            {
                Load();
                return _fly;
            }
        }

        public static ButtonFace Terminate
        {
            get
            {
                Load();
                return _terminate;
            }
        }

        /// <summary>Значки есть и сняты текущим способом.</summary>
        public static bool Current
        {
            get
            {
                try
                {
                    string path = Path.Combine(Folder, FormatFile);
                    int version;
                    return File.Exists(path)
                           && int.TryParse(File.ReadAllText(path).Trim(), NumberStyles.Integer,
                               CultureInfo.InvariantCulture, out version)
                           && version >= FormatVersion;
                }
                catch (IOException)
                {
                    return false;
                }
            }
        }

        /// <summary>После захвата: прочитать файлы заново.</summary>
        public static void Reload()
        {
            Release(_fly);
            Release(_terminate);
            _fly = null;
            _terminate = null;
            _loaded = false;
        }

        private static void Load()
        {
            // Текстуры живут через смену сцен (HideAndDontSave), но объект Unity
            // после уничтожения сравнивается с null - тогда читаем заново.
            if (_loaded && (_fly == null || _fly.Normal.Texture != null)
                && (_terminate == null || _terminate.Normal.Texture != null))
            {
                return;
            }

            _loaded = true;
            if (!Current)
            {
                _fly = null;
                _terminate = null;
                return;
            }

            IconBox frame = SkinFrame();
            _fly = Read("fly", frame);
            _terminate = Read("terminate", frame);
        }

        /// <summary>
        /// Рамка соседних кнопок на месте кнопки. Меряется по фону кнопки скина, а не
        /// задана числом: тема может заменить фон другим, с другими полями. Вызывается
        /// из Update, потому что копирует текстуру с видеокарты: фон скина с процессора
        /// нечитаем. Не вышло - кнопка ляжет на всё место: это оформление, и из-за него
        /// вкладка падать не должна.
        /// </summary>
        private static IconBox SkinFrame()
        {
            try
            {
                Texture2D background = HighLogic.Skin.button.normal.background;
                IconBox frame = FaceFit.Frame(TrackingIconCapture.Copy(background), ButtonSize, ButtonSize);
                Debug.Log(Tag + " значки подвала: рамка скина " + Describe(frame)
                          + (background != null
                              ? ", фон «" + background.name + "» " + F(background.width) + "x" + F(background.height)
                              : ", фона нет"));
                return frame;
            }
            catch (Exception e)
            {
                Debug.LogWarning(Tag + " значки подвала: рамку скина измерить не удалось: " + e.Message);
                return new IconBox(0f, 0f, ButtonSize, ButtonSize);
            }
        }

        private static ButtonFace Read(string name, IconBox frame)
        {
            FaceImage normal = Image(name + ".png", frame);
            if (normal == null)
            {
                return null;
            }

            FaceImage hover = Image(name + "-hover.png", frame);
            FaceImage pressed = Image(name + "-pressed.png", frame);
            return new ButtonFace
            {
                Normal = normal,
                Hover = hover ?? normal,
                Pressed = pressed ?? normal,
                Disabled = Image(name + "-disabled.png", frame),
            };
        }

        private static FaceImage Image(string file, IconBox frame)
        {
            Texture2D tex = Png(file);
            if (tex == null)
            {
                return null;
            }

            IconBox solid = FaceFit.Solid(TrackingIconCapture.Pixels(tex));
            IconBox place = FaceFit.Place(solid, frame);
            Debug.Log(Tag + " значки подвала: " + file + ", сплошная часть " + Describe(solid) + ", на месте " + Describe(place));
            return new FaceImage
            {
                Texture = tex,
                Coords = ToRect(FaceFit.Coords(solid, tex.width, tex.height)),
                Place = ToRect(place),
            };
        }

        private static Rect ToRect(IconBox box)
        {
            return new Rect(box.X, box.Y, box.Width, box.Height);
        }

        private static string Describe(IconBox box)
        {
            return F(box.Width) + "x" + F(box.Height) + " от (" + F(box.X) + ", " + F(box.Y) + ")";
        }

        private static string F(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static Texture2D Png(string file)
        {
            string path = Path.Combine(Folder, file);
            if (!File.Exists(path))
            {
                return null;
            }

            var tex = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(path)))
            {
                UnityEngine.Object.Destroy(tex);
                return null;
            }

            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            // Без этого текстура умрёт при первой смене сцены, см. WindowStyles.Solid.
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }

        private static void Release(ButtonFace face)
        {
            if (face == null)
            {
                return;
            }
            Destroy(face.Normal);
            if (face.Hover != face.Normal) Destroy(face.Hover);
            if (face.Pressed != face.Normal) Destroy(face.Pressed);
            Destroy(face.Disabled);
        }

        private static void Destroy(FaceImage image)
        {
            if (image != null && image.Texture != null)
            {
                UnityEngine.Object.Destroy(image.Texture);
            }
        }
    }
}
