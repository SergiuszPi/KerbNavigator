using System;
using System.Collections.Generic;
using System.Linq;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Checks
{
    /// <summary>Строки тарифов под планетой (2026-12-24): какие показаны, в каком порядке, и короткий срок.</summary>
    internal static partial class LaunchChecks
    {
        private static TariffLine Offer(double flight, double dv)
        {
            return new TariffLine { Window = new LaunchWindow { FlightTime = flight }, Dv = dv };
        }

        private static string Order(List<TariffLine> lines)
        {
            return string.Join(" ", lines.Select(l => l.Tariff.ToString()));
        }

        private static void CheckTariffs()
        {
            Console.WriteLine("Тарифы под планетой и короткий срок:");
            var none = new TariffLine();
            Same("все четыре - от дешёвого к дорогому",
                Order(Tariffs.Lines(Offer(100, 4194), Offer(90, 5436), Offer(60, 7900), Offer(40, 12100))),
                "Bum Economy Premium Full");
            Same("без корабля - бомж-тур и эконом",
                Order(Tariffs.Lines(Offer(100, 4194), Offer(90, 5436), none, none)), "Bum Economy");
            Same("премиум чуть быстрее эконома, на все 100 заметно быстрее - оба",
                Order(Tariffs.Lines(none, Offer(90, 5436), Offer(85, 6000), Offer(40, 12100))), "Economy Premium Full");
            List<TariffLine> alone = Tariffs.Lines(none, Offer(90, 5436), Offer(90, 5436), Offer(40, 12100));
            Same("быстрый вариант один - зовётся премиум", Order(alone), "Economy Premium");
            Same("а считан как на все 100", alone[1].Mode.ToString(), "Full");
            TariffLine found;
            True("выбраны «на все 100», строка одна - она", Tariffs.Find(alone, TravelMode.Full, out found)
                                                           && found.Tariff == Tariff.Premium);
            Same("на все 100 не заметно быстрее премиума - его нет",
                Order(Tariffs.Lines(none, Offer(90, 5436), Offer(60, 7900), Offer(58, 12100))), "Economy Premium");
            Same("порядок по цене, а не по названию тарифа",
                Order(Tariffs.Lines(Offer(100, 6000), Offer(90, 5436), none, none)), "Economy Bum");
            Same("тариф и режим", Tariffs.Mode(Tariff.Bum) + " " + Tariffs.Mode(Tariff.Premium), "Economy Fast");

            double day = 21600.0;
            Same("от десяти суток - только дни", LaunchClock.Short(48 * day + 8000, day, "д", "ч", " "), "48 д");
            Same("ближе - дни и часы", LaunchClock.Short(3 * day + 4 * 3600 + 59, day, "д", "ч", " "), "3 д 04 ч");
            Same("меньше суток - часы, минуты, секунды", LaunchClock.Short(4 * 3600 + 18 * 60 + 55, day, "д", "ч", " "),
                "04:18:55");
        }
    }
}
