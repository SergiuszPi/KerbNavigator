using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Atlas;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>Где сейчас окно относительно «сейчас».</summary>
    public enum WindowPhase
    {
        /// <summary>Окно ещё не открылось.</summary>
        Waiting,

        /// <summary>Открыто, лучший момент впереди.</summary>
        Open,

        /// <summary>Лучший момент прошёл, окно ещё открыто.</summary>
        PastBest,

        /// <summary>Закрылось - пора искать следующее.</summary>
        Closed,
    }

    /// <summary>Дата по календарю игры: год и день с единицы, как их пишет сама игра.</summary>
    public struct GameDate
    {
        public long Year;
        public long Day;
        public int Hour;
        public int Minute;
    }

    /// <summary>
    /// Обратный отсчёт до окна и даты - по календарю игры. Сутки Кербина -
    /// шесть часов, поэтому «47 д 03:12:45» - это 47 кербинских суток и три
    /// часа с лишним, а часов в отсчёте не бывает больше пяти.
    /// </summary>
    public static class LaunchClock
    {
        public static WindowPhase Phase(LaunchWindow window, double now)
        {
            if (now > window.ClosesAt)
            {
                return WindowPhase.Closed;
            }
            if (now >= window.Departure)
            {
                return WindowPhase.PastBest;
            }
            return now >= window.OpensAt ? WindowPhase.Open : WindowPhase.Waiting;
        }

        /// <summary>
        /// Окно надо искать заново: оно закрылось, или время пошло назад -
        /// загрузка сохранения, откат полёта. Тогда между «сейчас» и прежним
        /// поиском могло оказаться более раннее окно.
        /// </summary>
        public static bool Stale(LaunchWindow window, double now)
        {
            return now > window.ClosesAt || now < window.ComputedAt;
        }

        /// <summary>
        /// Сколько ждать лучшего момента. Ноль - он уже наступил или прошёл, а
        /// окно открыто. Это отсчёт в заголовке окна; само окно для заголовка
        /// выбирает <see cref="HeaderFirst"/>.
        /// </summary>
        public static double Wait(LaunchWindow window, double now)
        {
            return Math.Max(0.0, window.Departure - now);
        }

        /// <summary>
        /// Какое окно - в заголовок. Сначала открытое (2026-11-04, автор: «в первую
        /// очередь об уже открытом ближайшем окне, а потом уже работал существующий
        /// порядок»): на его снимке заголовок говорил о Мохо через 40 суток, а Джул
        /// был открыт ещё 114 суток. Дальше и среди открытых, и среди неоткрытых -
        /// порядок 2026-11-01: то, чей лучший момент ближе к «сейчас», прошёл он или
        /// впереди, - с точностью до суток игры; в пределах одних суток - то, что
        /// закроется раньше.
        /// Прежде ключом был <see cref="Wait"/>: прошедший лучший момент
        /// считался нулём, и из открытых окон с прошедшим лучшим моментом
        /// побеждало верхнее в списке - у автора Сарнус, хотя окно Нейдона
        /// закрывалось раньше. <c>true</c> - <paramref name="a"/> идёт в
        /// заголовок раньше <paramref name="b"/>.
        /// </summary>
        public static bool HeaderFirst(LaunchWindow a, LaunchWindow b, double now, double dayLength)
        {
            bool openA = a.IsOpen(now);
            bool openB = b.IsOpen(now);
            if (openA != openB)
            {
                return openA;
            }

            long da = DaysFromBest(a, now, dayLength);
            long db = DaysFromBest(b, now, dayLength);
            return da != db ? da < db : a.ClosesAt < b.ClosesAt;
        }

        /// <summary>
        /// Строка списка, чьё окно идёт в заголовок (<see cref="HeaderFirst"/>). <c>null</c> в списке - окна у
        /// строки пока нет; <c>-1</c> - нет ни у одной. Из равных - верхняя. Проход переехал сюда из вкладки
        /// (2026-11-04): заголовок должен идти за переключателем «от Кербина» (<see cref="HomeWindows"/>), и
        /// проверки держали его копию.
        /// </summary>
        public static int HeaderRow(IList<LaunchWindow> windows, double now, double dayLength)
        {
            int best = -1;
            for (int i = 0; i < windows.Count; i++)
            {
                if (windows[i] != null && (best < 0 || HeaderFirst(windows[i], windows[best], now, dayLength)))
                {
                    best = i;
                }
            }
            return best;
        }

        /// <summary>Целых суток игры между «сейчас» и лучшим моментом - в любую сторону.</summary>
        private static long DaysFromBest(LaunchWindow window, double now, double dayLength)
        {
            return (long)Math.Floor(Math.Abs(window.Departure - now)) / WholeDay(dayLength);
        }

        /// <summary>
        /// «47 д 03:12:45»: сутки игры, затем часы, минуты, секунды. Меньше
        /// суток - только «03:12:45».
        /// </summary>
        /// <param name="dayUnit">Сокращение «дней» на языке окна.</param>
        /// <param name="gap">Между числом и единицей: пробел, у японского и китайского - ничего.</param>
        public static string Countdown(double seconds, double dayLength, string dayUnit, string gap)
        {
            return Countdown(seconds, dayLength, dayUnit, gap, true);
        }

        /// <summary>
        /// То же, но секунды - по <paramref name="withSeconds"/>: без них
        /// «47 д 03:12». Так отсчёт до лучшего момента открытого окна
        /// умещается в строку списка рядом с остатком окна (2026-10-27).
        /// </summary>
        public static string Countdown(double seconds, double dayLength, string dayUnit, string gap, bool withSeconds)
        {
            long whole = WholeDay(dayLength);
            var total = (long)Math.Floor(Math.Max(0.0, seconds));
            long days = total / whole;
            long rest = total % whole;
            string clock = (rest / 3600).ToString("00", CultureInfo.InvariantCulture) + ":"
                           + (rest % 3600 / 60).ToString("00", CultureInfo.InvariantCulture);
            if (withSeconds)
            {
                clock += ":" + (rest % 60).ToString("00", CultureInfo.InvariantCulture);
            }
            return days > 0
                ? days.ToString(CultureInfo.InvariantCulture) + gap + dayUnit + " " + clock
                : clock;
        }

        /// <summary>
        /// Срок в строке тарифа (2026-12-24): «48 д», ближе десяти суток - «3 д 04 ч», меньше суток - «04:18:55».
        /// Прежние «48 д 02:15:43» вместе со столбцом «В пути» в строку не входили, а секунды за месяцы до старта
        /// ничего не решают.
        /// </summary>
        public static string Short(double seconds, double dayLength, string dayUnit, string hourUnit, string gap)
        {
            long whole = WholeDay(dayLength);
            var total = (long)Math.Floor(Math.Max(0.0, seconds));
            long days = total / whole;
            if (days == 0)
            {
                return Countdown(seconds, dayLength, dayUnit, gap);
            }
            string text = days.ToString(CultureInfo.InvariantCulture) + gap + dayUnit;
            return days >= FullDays
                ? text
                : text + " " + (total % whole / 3600).ToString("00", CultureInfo.InvariantCulture) + gap + hourUnit;
        }

        /// <summary>С этого числа суток часы в коротком сроке не пишутся.</summary>
        private const long FullDays = 10;

        /// <summary>
        /// Сколько окну ещё быть открытым - целыми сутками, «289 д»; меньше
        /// суток - «05:12». Сутки - вниз: «ещё 3 д» не обещает лишнего.
        /// </summary>
        public static string Left(double seconds, double dayLength, string dayUnit, string gap)
        {
            long whole = WholeDay(dayLength);
            var total = (long)Math.Floor(Math.Max(0.0, seconds));
            return total >= whole
                ? (total / whole).ToString(CultureInfo.InvariantCulture) + gap + dayUnit
                : Countdown(seconds, dayLength, dayUnit, gap, false);
        }

        /// <summary>Сутки в целых секундах; неизвестные - кербинские.</summary>
        private static long WholeDay(double dayLength)
        {
            var whole = (long)Math.Round(dayLength > 0.0 ? dayLength : GameCalendar.Kerbin.Day);
            return whole > 0 ? whole : (long)GameCalendar.Kerbin.Day;
        }

        /// <summary>Момент игрового времени → год, день, часы, минуты. Первый день игры - год 1, день 1.</summary>
        public static GameDate Date(double ut, GameCalendar calendar)
        {
            double day = calendar.Day > 0.0 ? calendar.Day : GameCalendar.Kerbin.Day;
            double year = calendar.Year > 0.0 ? calendar.Year : GameCalendar.Kerbin.Year;
            double t = Math.Max(0.0, ut);

            var years = (long)Math.Floor(t / year);
            double inYear = t - years * year;
            var days = (long)Math.Floor(inYear / day);
            double inDay = inYear - days * day;
            var seconds = (long)Math.Floor(inDay);

            return new GameDate
            {
                Year = years + 1,
                Day = days + 1,
                Hour = (int)(seconds / 3600),
                Minute = (int)(seconds % 3600 / 60),
            };
        }
    }
}
