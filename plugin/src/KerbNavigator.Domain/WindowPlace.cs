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

    /// <summary>Расчёт места окна по <see cref="WindowPlace"/>, в точках экрана с началом сверху слева.</summary>
    public static class WindowPlaces
    {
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
        /// Левый верхний угол окна. Поля - отступы от краёв экрана: справа и сверху их задаёт панель кнопок игры.
        /// Окно выше экрана не уезжает за верхний край - заголовок остаётся под рукой.
        /// </summary>
        public static void Spot(WindowPlace place, double screenWidth, double screenHeight, double width, double height,
            double leftMargin, double rightMargin, double topMargin, double bottomMargin, out double x, out double y)
        {
            x = OnLeft(place) ? leftMargin : screenWidth - width - rightMargin;
            if (AtBottom(place))
            {
                y = screenHeight - height - bottomMargin;
            }
            else if (place == WindowPlace.RightMiddle || place == WindowPlace.LeftMiddle)
            {
                y = (screenHeight - height) / 2.0;
            }
            else
            {
                y = topMargin;
            }
            // Целые точки: на дробных текст окна расплывается.
            x = Math.Round(Math.Max(0.0, x));
            y = Math.Round(Math.Max(0.0, y));
        }
    }
}
