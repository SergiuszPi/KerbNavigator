using System;

namespace KerbNavigator.Domain
{
    /// <summary>
    /// Где на экране появляются окна мода, основное и компактное (настройка 2026-12-10, просьба автора). Числа
    /// пишутся в файл настроек: порядок не менять. Ноль - правый верхний угол: там основное окно открывалось и
    /// до настройки, поэтому он и по умолчанию.
    /// </summary>
    public enum WindowPlace
    {
        RightTop = 0,
        RightMiddle = 1,
        RightBottom = 2,
        LeftTop = 3,
        LeftMiddle = 4,
        LeftBottom = 5,
    }

    /// <summary>Какой экран игры под окном: от него зависит, где стоят её кнопки.</summary>
    public enum GameScreen
    {
        /// <summary>Полёт, и карта тоже.</summary>
        Flight,

        /// <summary>Ангар и ВАБ.</summary>
        Editor,

        /// <summary>Центр слежения.</summary>
        Tracking,

        /// <summary>Центр управления.</summary>
        Other,
    }

    /// <summary>Отступы окна от краёв экрана, точки: слева и справа общие, сверху и снизу - свои у каждой стороны.</summary>
    public struct ScreenMargins
    {
        public double Left;
        public double Right;
        public double TopLeft;
        public double TopRight;
        public double BottomLeft;
        public double BottomRight;
    }

    /// <summary>Расчёт места окна по <see cref="WindowPlace"/>, в точках экрана с началом сверху слева.</summary>
    public static class WindowPlaces
    {
        /// <summary>Зазор от окна до кнопок игры и поле у свободного края.</summary>
        private const double Gap = 12.0;

        /// <summary>Колонка (или полоса) кнопок игры при масштабе 1, точки.</summary>
        private const double Toolbar = 42.0;

        /// <summary>
        /// Отступы, при которых окно не ложится на кнопки игры (2026-12-10). Игра их размеров не даёт, поэтому
        /// числа сняты со снимков всего экрана автора, 1920x1080 при масштабе интерфейса 1,2, и растут с ним. В
        /// полёте: слева ступени с полосками топлива (до 175 точек), часы сверху, под ними окно орбиты (с 895) и
        /// кнопки SAS у навбола (с 840), справа внизу портреты. В ангаре: слева список деталей (318), справа
        /// ступени, снизу панель кнопок. Прежнее поле 12 точек слева ложилось на ступени.
        /// </summary>
        /// <param name="toolbarVertical">
        /// Панель кнопок игры - колонкой справа (<c>ApplicationLauncher.IsPositionedAtTop</c>), иначе полосой снизу. Прежде
        /// это читалось наоборот, и в полёте окно справа залезало на колонку.
        /// </param>
        public static ScreenMargins Margins(GameScreen screen, bool toolbarVertical, double ui, double apps, double staging)
        {
            double column = Toolbar * ui * apps + Gap;
            var margins = new ScreenMargins
            {
                Left = Gap,
                Right = toolbarVertical ? column : Gap,
                TopLeft = Gap,
                TopRight = Gap,
                BottomLeft = toolbarVertical ? Gap : column,
                BottomRight = toolbarVertical ? Gap : column,
            };
            switch (screen)
            {
                case GameScreen.Flight:
                    margins.Left = 150.0 * ui * staging + 8.0;
                    margins.TopLeft = 90.0 * ui;
                    margins.TopRight = 40.0 * ui;
                    margins.BottomLeft = Math.Max(margins.BottomLeft, 210.0 * ui);
                    margins.BottomRight = Math.Max(margins.BottomRight, 160.0 * ui);
                    break;
                case GameScreen.Editor:
                    margins.Left = 270.0 * ui;
                    margins.Right = Math.Max(margins.Right, 50.0 * ui + 8.0);
                    margins.TopLeft = margins.TopRight = 36.0 * ui;
                    break;
                case GameScreen.Tracking:
                    // Список аппаратов слева - по оценке, снимка нет.
                    margins.Left = 270.0 * ui;
                    margins.TopLeft = margins.TopRight = 36.0 * ui;
                    break;
            }
            return margins;
        }

        /// <summary>Число из файла настроек; незнакомое - место по умолчанию.</summary>
        public static WindowPlace From(int stored)
        {
            return Enum.IsDefined(typeof(WindowPlace), stored) ? (WindowPlace)stored : WindowPlace.RightTop;
        }

        public static bool OnLeft(WindowPlace place)
        {
            return place >= WindowPlace.LeftTop;
        }

        public static bool AtBottom(WindowPlace place)
        {
            return place == WindowPlace.RightBottom || place == WindowPlace.LeftBottom;
        }

        /// <summary>
        /// Левый верхний угол окна внутри отступов. Не помещается между верхним и нижним - выше низа не поднимается,
        /// а за верх экрана не уезжает: заголовок остаётся под рукой.
        /// </summary>
        public static void Spot(WindowPlace place, double screenWidth, double screenHeight, double width, double height,
            ScreenMargins margins, out double x, out double y)
        {
            bool left = OnLeft(place);
            x = left ? margins.Left : screenWidth - width - margins.Right;
            double high = screenHeight - height - (left ? margins.BottomLeft : margins.BottomRight);
            double low = left ? margins.TopLeft : margins.TopRight;
            if (AtBottom(place))
            {
                y = high;
            }
            else if (place == WindowPlace.RightMiddle || place == WindowPlace.LeftMiddle)
            {
                y = Math.Max(low, Math.Min(high, (screenHeight - height) / 2.0));
            }
            else
            {
                y = low;
            }
            y = Math.Min(y, screenHeight - height);
            // Целые точки: на дробных текст окна расплывается.
            x = Math.Round(Math.Max(0.0, Math.Min(x, screenWidth - width)));
            y = Math.Round(Math.Max(0.0, y));
        }
    }
}
