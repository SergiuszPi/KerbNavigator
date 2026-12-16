using System.Collections.Generic;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>Какое окно показывает вкладка Window Finder - переключатель над списком.</summary>
    public enum WindowPick
    {
        /// <summary>Ближайшее окно по сумме разгона и торможения - как было всегда, и по умолчанию.</summary>
        Nearest,

        /// <summary>Из <see cref="WindowChoice.Count"/> ближайших - с наименьшей суммой.</summary>
        Cheapest,

        /// <summary>Из них же - с наименьшим торможением у цели.</summary>
        LeastBraking,
    }

    /// <summary>
    /// Выбор окна по переключателю (2026-12-16, просьба автора: дешёвое, ближайшее, с наименьшим торможением).
    /// Окна повторяются, и без срока «самое дешёвое» не определено: автор выбрал пять ближайших. Окна - те же,
    /// что по сумме: дата только под торможение не подбирается, разгон при этом дорожал бы намного.
    /// <para>
    /// У пары со спутником маршрут карты Δv отличается от цены окна постоянными слагаемыми (что сэкономлено на
    /// вытянутой орбите), поэтому порядок окон по <see cref="LaunchWindow.Cost"/> и
    /// <see cref="LaunchWindow.ArrivalDv"/> - тот же, что по строкам подробностей.
    /// </para>
    /// </summary>
    public static class WindowChoice
    {
        /// <summary>Сколько ближайших окон сравнивается.</summary>
        public const int Count = 5;

        /// <summary>
        /// Номер выбранного окна в <paramref name="series"/> - окнах по порядку, начиная с ближайшего. Из равных -
        /// раннее. Список пуст - <c>-1</c>.
        /// </summary>
        public static int Index(WindowPick pick, IList<LaunchWindow> series)
        {
            if (series.Count == 0)
            {
                return -1;
            }

            int best = 0;
            if (pick == WindowPick.Nearest)
            {
                return best;
            }
            for (int i = 1; i < series.Count; i++)
            {
                if (Value(pick, series[i]) < Value(pick, series[best]))
                {
                    best = i;
                }
            }
            return best;
        }

        private static double Value(WindowPick pick, LaunchWindow window)
        {
            return pick == WindowPick.LeastBraking ? window.ArrivalDv : window.Cost;
        }
    }
}
