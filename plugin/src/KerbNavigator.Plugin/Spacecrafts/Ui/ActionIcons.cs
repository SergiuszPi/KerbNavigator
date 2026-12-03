using UnityEngine;

namespace KerbNavigator.Spacecrafts.Ui
{
    /// <summary>
    /// Значки кнопок подвала: «перейти к аппарату» (ракета), «уничтожить» (корзина),
    /// «убрать мусор» (метла) и «удалить старые сохранения» (дискета с крестом).
    /// <para>
    /// Рисуются кодом и кладутся поверх штатной кнопки скина - у неё уже есть
    /// рамка и состояния «под курсором», «нажата», «погашена».
    /// </para>
    /// <para>
    /// Значки самого центра отслеживания лежат в ресурсах его сцены, а не
    /// отдельными файлами, и вне его сцены их в памяти нет. См. DEVELOPMENT.md §14.
    /// </para>
    /// </summary>
    internal static class ActionIcons
    {
        public const int Size = 24;

        private static readonly Color FlyColor = new Color(0.55f, 0.90f, 0.45f, 1f);
        private static readonly Color TerminateColor = new Color(1f, 0.45f, 0.40f, 1f);

        /// <summary>Янтарный: не красный, как корзина, - убирается мусор, а не аппарат.</summary>
        private static readonly Color DebrisColor = new Color(1f, 0.76f, 0.30f, 1f);

        /// <summary>Голубой: удаляются файлы на диске, а не то, что в игре.</summary>
        private static readonly Color SavesColor = new Color(0.59f, 0.71f, 1f, 1f);

        private static Texture2D _fly;
        private static Texture2D _terminate;
        private static Texture2D _debris;
        private static Texture2D _saves;

        /// <summary>
        /// Ракета носом вправо-вверх - символ запуска. Была стрелка «пуск», но
        /// она читалась как «воспроизвести», а не «лететь к аппарату».
        /// </summary>
        public static Texture2D Fly
        {
            get
            {
                if (_fly == null)
                {
                    _fly = Sdf.Raster(Size, FlyColor, RocketShape);
                }
                return _fly;
            }
        }

        /// <summary>Корзина - общепринятое «удалить».</summary>
        public static Texture2D Terminate
        {
            get
            {
                if (_terminate == null)
                {
                    _terminate = Sdf.Raster(Size, TerminateColor, TrashShape);
                }
                return _terminate;
            }
        }

        /// <summary>
        /// Метла, сметающая обломки, - «убрать мусор». Не вторая корзина: две
        /// корзины рядом читались бы как одно и то же действие, а уборка
        /// уничтожает весь мусор сохранения, а не выбранный аппарат.
        /// </summary>
        public static Texture2D Debris
        {
            get
            {
                if (_debris == null)
                {
                    _debris = Sdf.Raster(Size, DebrisColor, BroomShape);
                }
                return _debris;
            }
        }

        /// <summary>
        /// Дискета с крестом - «удалить сохранения»: дискета - общепринятое
        /// «сохранить», крест на её этикетке - «удалить».
        /// </summary>
        public static Texture2D Saves
        {
            get
            {
                if (_saves == null)
                {
                    _saves = Sdf.Raster(Size, SavesColor, FloppyShape);
                }
                return _saves;
            }
        }

        /// <summary>
        /// Ракета: корпус-капля с иллюминатором, два стабилизатора и язычок
        /// пламени отдельно от корпуса. Строится стоя и поворачивается носом
        /// вправо-вверх; на 15 % крупнее - без этого рядом с корзиной ракета
        /// казалась мелкой.
        /// </summary>
        private static float RocketShape(Vector2 p)
        {
            Vector2 q = Sdf.Diagonal(p, new Vector2(12f, 12f), 1.15f);

            float body = Sdf.Ellipse(q - new Vector2(0f, 2f), new Vector2(3.2f, 7f));
            float finLeft = Sdf.Polygon(q, new[] { new Vector2(-2.4f, -1.2f), new Vector2(-6.3f, -6.6f), new Vector2(-2.2f, -4.6f) });
            float finRight = Sdf.Polygon(q, new[] { new Vector2(2.4f, -1.2f), new Vector2(2.2f, -4.6f), new Vector2(6.3f, -6.6f) });
            float flame = Sdf.Polygon(q, new[] { new Vector2(-1.8f, -6.1f), new Vector2(1.8f, -6.1f), new Vector2(0f, -10f) });

            float shape = Mathf.Min(body, Mathf.Min(finLeft, Mathf.Min(finRight, flame)));
            float porthole = (q - new Vector2(0f, 3.4f)).magnitude - 1.5f;
            return Mathf.Max(shape, -porthole);
        }

        /// <summary>
        /// Метла: черенок вправо-вверх, обвязка и метёлка внизу слева, с двумя
        /// прорезями до самого края - бахромой; справа от неё - три обломка.
        /// Метла строится стоя и поворачивается, как ракета; обломки - уже в
        /// координатах значка, у его нижнего края. Пропорции подобраны по
        /// превью в натуральную величину: с узкой метёлкой и мелкими обломками
        /// значок рябил.
        /// </summary>
        private static float BroomShape(Vector2 p)
        {
            Vector2 q = Sdf.Diagonal(p, new Vector2(13.5f, 13.5f), 1f);

            float handle = Sdf.Box(q, new Vector2(0f, 3.4f), new Vector2(1.05f, 7.2f));
            float band = Sdf.Box(q, new Vector2(0f, -4.3f), new Vector2(2.7f, 1.1f));
            float bristles = Sdf.Polygon(q, new[]
            {
                new Vector2(-2.5f, -5.2f), new Vector2(2.5f, -5.2f),
                new Vector2(5f, -11.6f), new Vector2(-5f, -11.6f),
            });
            for (int i = -1; i <= 1; i += 2)
            {
                float slit = Sdf.Box(q, new Vector2(i * 1.75f, -9.8f), new Vector2(0.45f, 2.4f));
                bristles = Mathf.Max(bristles, -slit);
            }
            float broom = Mathf.Min(handle, Mathf.Min(band, bristles));

            float chip1 = Sdf.Polygon(p, new[] { new Vector2(11.6f, 1.2f), new Vector2(15.4f, 1.6f), new Vector2(13f, 4.6f) });
            float chip2 = Sdf.Box(p, new Vector2(18.4f, 4.4f), new Vector2(1.45f, 1.45f));
            float chip3 = Sdf.Polygon(p, new[] { new Vector2(20.4f, 0.8f), new Vector2(23.4f, 1.6f), new Vector2(21.2f, 3.8f) });
            float chips = Mathf.Min(chip1, Mathf.Min(chip2, chip3));

            return Mathf.Min(broom, chips);
        }

        /// <summary>
        /// Дискета: корпус со срезанным верхним правым углом, вверху вырез
        /// шторки с окошком, внизу вырез этикетки, на этикетке - крест. У
        /// текстуры ось Y смотрит вверх, поэтому шторка - по большим Y.
        /// </summary>
        private static float FloppyShape(Vector2 p)
        {
            float body = Sdf.Polygon(p, new[]
            {
                new Vector2(3.5f, 2.5f), new Vector2(20.5f, 2.5f), new Vector2(20.5f, 17.8f),
                new Vector2(17.2f, 21.5f), new Vector2(3.5f, 21.5f),
            });
            float shutter = Sdf.Box(p, new Vector2(11.2f, 17.7f), new Vector2(4.6f, 2.6f));
            float window = Sdf.Box(p, new Vector2(13.4f, 17.7f), new Vector2(1.2f, 1.7f));
            float label = Sdf.Box(p, new Vector2(12f, 8.4f), new Vector2(6f, 4.3f));
            float cross = Mathf.Min(
                Segment(p, new Vector2(9f, 5.6f), new Vector2(15f, 11.2f), 1.05f),
                Segment(p, new Vector2(9f, 11.2f), new Vector2(15f, 5.6f), 1.05f));

            float shape = Mathf.Max(body, -Mathf.Max(shutter, -window));
            shape = Mathf.Max(shape, -label);
            return Mathf.Min(shape, cross);
        }

        /// <summary>Отрезок толщиной 2r с круглыми концами.</summary>
        private static float Segment(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude - r;
        }

        /// <summary>
        /// Корзина: крышка с ручкой и корпус с тремя прорезями. У текстуры ось Y
        /// смотрит вверх, поэтому крышка - вверху по большим Y.
        /// </summary>
        private static float TrashShape(Vector2 p)
        {
            float lid = Sdf.Box(p, new Vector2(12f, 18f), new Vector2(7.5f, 1.2f));
            float handle = Sdf.Box(p, new Vector2(12f, 20f), new Vector2(2.6f, 1.4f));
            float body = Sdf.Box(p, new Vector2(12f, 9.8f), new Vector2(5.5f, 6.4f));

            float shape = Mathf.Min(lid, Mathf.Min(handle, body));

            // Прорези в корпусе - вычитаются из фигуры.
            for (int i = -1; i <= 1; i++)
            {
                float slit = Sdf.Box(p, new Vector2(12f + i * 2.8f, 9.8f), new Vector2(0.55f, 4.4f));
                shape = Mathf.Max(shape, -slit);
            }
            return shape;
        }
    }
}
