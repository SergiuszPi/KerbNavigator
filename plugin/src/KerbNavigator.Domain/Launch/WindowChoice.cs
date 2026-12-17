using System.Collections.Generic;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>
    /// Есть ли в пределах года окно заметно дешевле ближайшего (2026-12-17). До этого был переключатель из трёх
    /// положений по пяти ближайшим окнам: «меньше торможения» почти всегда совпадало с «самое дешёвое», пять окон
    /// уходили на годы вперёд (Джул - 2 080 дней), а пока они искались, вкладка секундами писала «считаю...».
    /// Теперь строка всегда про ближайшее, а дешёвое - второй строчкой и только там, где оно есть.
    /// </summary>
    public static class WindowChoice
    {
        /// <summary>Выгода, ради которой стоит показывать второе окно, м/с (порог назвал автор).</summary>
        public const double Worth = 300.0;

        /// <summary>
        /// Предел длины ряда: у пар лун окна идут каждые несколько десятков суток, и за год их набирается десяток.
        /// </summary>
        public const int Limit = 12;

        /// <summary>
        /// Номер самого дешёвого окна в <paramref name="series"/> (окна по порядку, начиная с ближайшего), которое
        /// отлетает не позже года от <paramref name="now"/> и дешевле ближайшего хотя бы на <see cref="Worth"/>.
        /// Из равных - раннее. Такого нет - <c>-1</c>.
        /// </summary>
        public static int Cheaper(IList<LaunchWindow> series, double now, double year)
        {
            int best = -1;
            for (int i = 1; i < series.Count; i++)
            {
                if (series[i].Departure <= now + year && series[i].Cost <= series[0].Cost - Worth
                    && (best < 0 || series[i].Cost < series[best].Cost))
                {
                    best = i;
                }
            }
            return best;
        }
    }
}
