using System;
using KerbNavigator.Domain;

namespace KerbNavigator.Checks
{
    /// <summary>Проверки дней праздничного колпака (<see cref="HolidayHat"/>).</summary>
    internal static class HolidayChecks
    {
        private static int _passed;
        private static int _failed;

        public static int Run()
        {
            Console.WriteLine("Проверки KerbNavigator.Domain.HolidayHat");
            Console.WriteLine(new string('=', 70));

            Day("19 декабря: ещё нет", 2026, 12, 19, false);
            Day("20 декабря: первый день", 2026, 12, 20, true);
            Day("31 декабря, 23:59: есть", 2026, 12, 31, true);
            Day("1 января: есть", 2027, 1, 1, true);
            Day("10 января: последний день", 2027, 1, 10, true);
            Day("11 января: уже нет", 2027, 1, 11, false);
            Day("5 июля: нет", 2027, 7, 5, false);
            Day("25 ноября: нет", 2026, 11, 25, false);

            Console.WriteLine();
            Console.WriteLine("Зелёных: " + _passed + ", красных: " + _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void Day(string name, int year, int month, int day, bool expected)
        {
            bool ok = HolidayHat.Shows(new DateTime(year, month, day, 23, 59, 0)) == expected;
            if (ok)
            {
                _passed++;
            }
            else
            {
                _failed++;
            }
            Console.WriteLine((ok ? "  ✓ " : "  ✗ ") + name);
        }
    }
}
