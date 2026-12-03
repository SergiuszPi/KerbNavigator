using System.IO;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Domain.Spacecrafts;
using KerbNavigator.Spacecrafts.Ui;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Значки «Посещено» в колонке тел Kerb Atlas - слева направо космонавт,
    /// ровер и зонд (2026-11-01, по просьбе автора: вместо одной галочки -
    /// чем тело посещено).
    /// <para>
    /// С 2026-11-02 это значки карты игры, 24 px: нарисованные кодом автору не
    /// понравились, и из вариантов он выбрал эти. В мод они не входят: снимает
    /// их из игры <see cref="Atlas.VisitIconCapture"/> в первой же сцене игры и
    /// кладёт копию в PluginData. Запасные, если снять не вышло, - нарисованные
    /// кодом (<see cref="Sdf"/>), 20 px. У текстуры ось Y смотрит вверх.
    /// </para>
    /// <para>
    /// Не отмечено - тусклый серый рисунок: столбики контуров шумели, а тусклые
    /// не мешают читать названия и оттеняют отмеченные. Отмечено - зелёный, тот
    /// же, что у открытого пускового окна (<see cref="WindowStyles.Lit"/>). Под
    /// курсором - светлее.
    /// </para>
    /// </summary>
    internal static class VisitIcons
    {
        /// <summary>Сторона снятого значка; нарисованный - меньше и стоит в той же ячейке по центру.</summary>
        public const int Size = 24;

        private const int DrawnSize = StarIcon.Size;

        private static readonly Color Gray = new Color(0.62f, 0.64f, 0.68f, 0.55f);
        private static readonly Color GrayHover = new Color(0.90f, 0.91f, 0.94f, 1f);
        private static readonly Color Green = WindowStyles.Lit;
        private static readonly Color GreenHover = new Color(0.68f, 0.95f, 0.68f, 1f);

        /// <summary>Полутолщина тонких частей нарисованных значков: штанги и перемычки зонда.</summary>
        private const float Thin = 0.7f;

        /// <summary>Значок на каждое сочетание: вид, отмечено, под курсором.</summary>
        private static readonly Texture2D[] Drawn = new Texture2D[VisitedBodies.Kinds.Length * 4];
        private static readonly Texture2D[] Taken = new Texture2D[VisitedBodies.Kinds.Length * 4];

        /// <summary>Снятые значки из файлов - все три или <c>null</c>: вперемешку с нарисованными они смотрелись бы чужими.</summary>
        private static RgbaImage[] _snapshots;
        private static bool _loaded;

        /// <summary>Значки сняты: в файлах все три и нужного размера.</summary>
        public static bool Captured
        {
            get
            {
                Load();
                return _snapshots != null;
            }
        }

        public static string FilePath(Visit kind)
        {
            return Path.Combine(TrackingIcons.Folder, "visit-" + kind.ToString().ToLowerInvariant() + ".png");
        }

        public static Texture2D Get(Visit kind, bool marked, bool hover)
        {
            Load();
            int index = (int)kind * 4 + (marked ? 2 : 0) + (hover ? 1 : 0);
            Color color = marked ? hover ? GreenHover : Green : hover ? GrayHover : Gray;
            if (_snapshots == null)
            {
                if (Drawn[index] == null)
                {
                    Drawn[index] = Sdf.Raster(DrawnSize, color, Shape(kind));
                }
                return Drawn[index];
            }

            if (Taken[index] == null)
            {
                Taken[index] = ToTexture(IconComposer.Tinted(_snapshots[(int)kind], color.r, color.g, color.b, color.a));
            }
            return Taken[index];
        }

        /// <summary>После захвата: прочитать файлы заново.</summary>
        public static void Reload()
        {
            for (int i = 0; i < Taken.Length; i++)
            {
                if (Taken[i] != null)
                {
                    Object.Destroy(Taken[i]);
                }
                Taken[i] = null;
            }
            _snapshots = null;
            _loaded = false;
        }

        private static void Load()
        {
            if (_loaded)
            {
                return;
            }

            _loaded = true;
            var snapshots = new RgbaImage[VisitedBodies.Kinds.Length];
            foreach (Visit kind in VisitedBodies.Kinds)
            {
                RgbaImage image = ReadPng(FilePath(kind));
                if (image == null || image.Width != Size || image.Height != Size)
                {
                    return;
                }
                snapshots[(int)kind] = image;
            }
            _snapshots = snapshots;
        }

        private static RgbaImage ReadPng(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            var tex = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            try
            {
                if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(path)))
                {
                    return null;
                }

                Color[] pixels = tex.GetPixels();
                var image = new RgbaImage(tex.width, tex.height);
                for (int i = 0; i < pixels.Length; i++)
                {
                    image.Data[i * 4] = pixels[i].r;
                    image.Data[i * 4 + 1] = pixels[i].g;
                    image.Data[i * 4 + 2] = pixels[i].b;
                    image.Data[i * 4 + 3] = pixels[i].a;
                }
                return image;
            }
            catch (IOException)
            {
                return null;
            }
            finally
            {
                Object.Destroy(tex);
            }
        }

        private static Texture2D ToTexture(RgbaImage image)
        {
            var tex = new Texture2D(image.Width, image.Height, TextureFormat.ARGB32, false);
            var pixels = new Color[image.Width * image.Height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color(image.Data[i * 4], image.Data[i * 4 + 1], image.Data[i * 4 + 2],
                    image.Data[i * 4 + 3]);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            // Без этого текстура умрёт при первой смене сцены, см. WindowStyles.Solid.
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }

        private static Sdf.Shape Shape(Visit kind)
        {
            switch (kind)
            {
                case Visit.Crew:
                    return Crew;
                case Visit.Rover:
                    return Rover;
                default:
                    return Probe;
            }
        }

        private static float Circle(Vector2 p, Vector2 centre, float radius)
        {
            return (p - centre).magnitude - radius;
        }

        private static float RoundBox(Vector2 p, Vector2 centre, Vector2 half, float radius)
        {
            return Sdf.Box(p, centre, half - new Vector2(radius, radius)) - radius;
        }

        // -------------------------------------------------------------------
        // Космонавт: шлем со стеклом на плечах скафандра.
        // -------------------------------------------------------------------

        private static readonly Vector2 HelmetCentre = new Vector2(10f, 12.3f);
        private const float HelmetRadius = 5.9f;

        /// <summary>Плечи - верх эллипса под шлемом, срезанный снизу; от шлема - зазор.</summary>
        private static float Shoulders(Vector2 p)
        {
            float body = Sdf.Ellipse(p - new Vector2(10f, 0.4f), new Vector2(7.6f, 5.2f));
            body = Mathf.Max(body, 1.2f - p.y);
            return Mathf.Max(body, -Circle(p, HelmetCentre, HelmetRadius + 1.3f));
        }

        private static float Helmet(Vector2 p)
        {
            return Circle(p, HelmetCentre, HelmetRadius);
        }

        /// <summary>Стекло - широкое и выше середины шлема: так шлем, а не мишень.</summary>
        private static float Visor(Vector2 p)
        {
            return RoundBox(p, new Vector2(10f, 13.1f), new Vector2(3.8f, 2.4f), 2.0f);
        }

        private static float Crew(Vector2 p)
        {
            float helmet = Mathf.Max(Helmet(p), -Visor(p));
            return Mathf.Min(helmet, Shoulders(p));
        }

        // -------------------------------------------------------------------
        // Ровер: кузов на трёх колёсах, мачта с камерой.
        // -------------------------------------------------------------------

        private static readonly Vector2[] Wheels =
        {
            new Vector2(4.4f, 4.0f), new Vector2(10f, 4.0f), new Vector2(15.6f, 4.0f),
        };

        private const float WheelRadius = 1.95f;

        private static float Hull(Vector2 p)
        {
            return RoundBox(p, new Vector2(10f, 9.4f), new Vector2(7.1f, 2.0f), 0.9f);
        }

        private static float WheelSet(Vector2 p)
        {
            float d = float.MaxValue;
            foreach (Vector2 wheel in Wheels)
            {
                d = Mathf.Min(d, Circle(p, wheel, WheelRadius));
            }
            return d;
        }

        /// <summary>Мачта - тонкая черта, камера на ней чуть крупнее своих размеров.</summary>
        private static float Mast(Vector2 p)
        {
            float pole = Sdf.Segment(p, new Vector2(13.6f, 11.8f), new Vector2(13.6f, 15.2f)) - 0.25f;
            float camera = RoundBox(p, new Vector2(13.1f, 16.4f), new Vector2(2.1f, 1.2f), 0.5f);
            return Mathf.Min(pole, camera);
        }

        private static float Rover(Vector2 p)
        {
            return Mathf.Min(Mathf.Min(Hull(p), WheelSet(p)), Mast(p) - 0.45f);
        }

        // -------------------------------------------------------------------
        // Зонд: спутник - корпус между двумя солнечными панелями, тарелка
        // антенны смотрит вправо. Фигура строится стоя (панели по оси X,
        // антенна вверх) и поворачивается на 90° по часовой: панели встают
        // столбиком (2026-11-01, автор: «поверни на 45 град вправо
        // (антенной)» - прежде, по диагонали, антенна смотрела вправо-вверх).
        // Значок уже по ширине, и середина сдвинута влево - чтобы вместе с
        // тарелкой он стоял посередине.
        // -------------------------------------------------------------------

        private static readonly Vector2 Centre = new Vector2(7.7f, 10f);

        /// <summary>Точка значка в координатах фигуры, построенной стоя: «верх» фигуры смотрит вправо.</summary>
        private static Vector2 Upright(Vector2 p)
        {
            Vector2 d = p - Centre;
            return new Vector2(-d.y, d.x);
        }

        private static float ProbeBody(Vector2 f)
        {
            return RoundBox(f, Vector2.zero, new Vector2(2.1f, 2.7f), 0.5f);
        }

        /// <summary>Панели уже корпуса и отстоят от него на 2 px - три части, а не столбик.</summary>
        private static float Panels(Vector2 f)
        {
            Vector2 mirrored = new Vector2(Mathf.Abs(f.x), f.y);
            return Sdf.Box(mirrored, new Vector2(6.65f, 0f), new Vector2(2.45f, 2.0f));
        }

        private static float Struts(Vector2 f)
        {
            return Sdf.Segment(f, new Vector2(-4.2f, 0f), new Vector2(4.2f, 0f)) - Thin;
        }

        private static float Pole(Vector2 f)
        {
            return Sdf.Segment(f, new Vector2(0f, 2.7f), new Vector2(0f, 5.6f)) - Thin;
        }

        /// <summary>Тарелка - низ круга над штангой: чаша, открытая от корпуса.</summary>
        private static float Dish(Vector2 f)
        {
            return Mathf.Max(Circle(f, new Vector2(0f, 8.6f), 3.0f), f.y - 7.4f);
        }

        private static float Probe(Vector2 p)
        {
            Vector2 f = Upright(p);
            float parts = Mathf.Min(ProbeBody(f), Panels(f));
            return Mathf.Min(Mathf.Min(parts, Struts(f)), Mathf.Min(Pole(f), Dish(f)));
        }
    }
}
