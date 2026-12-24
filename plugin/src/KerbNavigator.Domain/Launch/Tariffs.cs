using System.Collections.Generic;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>
    /// Тарифы перелёта (2026-12-24): строки под планетой вместо переключателя «Лететь». Переключатель показывал один
    /// режим за раз, и сравнить цену со сроком можно было только щелчками.
    /// </summary>
    public enum Tariff
    {
        /// <summary>«Бомж-тур»: другое окно в пределах года, дешевле ближайшего.</summary>
        Bum,

        /// <summary>Самый дешёвый перелёт ближайшего окна.</summary>
        Economy,

        /// <summary>Самый короткий за середину между экономом и всем остатком (<see cref="TravelMode.Fast"/>).</summary>
        Premium,

        /// <summary>Самый короткий за весь остаток (<see cref="TravelMode.Full"/>).</summary>
        Full,
    }

    /// <summary>Строка тарифа: что это, чьё окно и во что обходится.</summary>
    public struct TariffLine
    {
        public Tariff Tariff;
        public LaunchWindow Window;
        public double Dv;

        /// <summary>
        /// Каким режимом получено окно. С названием строки расходится, когда на всё про всё один быстрый вариант: он
        /// называется «Премиум», а считан как «На все 100!».
        /// </summary>
        public TravelMode Mode;
    }

    public static class Tariffs
    {
        public static TravelMode Mode(Tariff tariff)
        {
            return tariff == Tariff.Premium ? TravelMode.Fast : tariff == Tariff.Full ? TravelMode.Full : TravelMode.Economy;
        }

        /// <summary>
        /// Какие строки показать и в каком порядке - от дешёвой к дорогой. Быстрые идут лесенкой: «На все 100!» без
        /// «Премиума» не бывает (решено автором 2026-12-24). Обе - когда «Премиум» быстрее эконома, а «На все 100!»
        /// заметно быстрее «Премиума» (<see cref="TravelChoice.Faster"/>); иначе одна, заметно быстрее эконома, и
        /// называется «Премиум». <c>null</c> на месте окна - такого тарифа нет.
        /// </summary>
        public static List<TariffLine> Lines(TariffLine bum, TariffLine economy, TariffLine premium, TariffLine full)
        {
            premium.Mode = TravelMode.Fast;
            full.Mode = TravelMode.Full;
            var lines = new List<TariffLine>(4);
            Add(lines, Tariff.Bum, bum);
            Add(lines, Tariff.Economy, economy);
            LaunchWindow slow = economy.Window;
            bool between = slow != null && premium.Window != null && premium.Window.FlightTime < slow.FlightTime;
            if (between && TravelChoice.Faster(full.Window, premium.Window))
            {
                Add(lines, Tariff.Premium, premium);
                Add(lines, Tariff.Full, full);
            }
            else if (TravelChoice.Faster(premium.Window, slow))
            {
                Add(lines, Tariff.Premium, premium);
            }
            else if (TravelChoice.Faster(full.Window, slow))
            {
                Add(lines, Tariff.Premium, full);
            }
            return lines;
        }

        /// <summary>
        /// Строка выбранного режима. «На все 100!» выбраны у другой планеты, а здесь быстрый вариант один - он и есть.
        /// <c>false</c> - такой строки нет.
        /// </summary>
        public static bool Find(List<TariffLine> lines, TravelMode mode, out TariffLine found)
        {
            Tariff wanted = mode == TravelMode.Full ? Tariff.Full : mode == TravelMode.Fast ? Tariff.Premium : Tariff.Economy;
            int at = lines.FindIndex(l => l.Tariff == wanted);
            if (at < 0 && wanted == Tariff.Full)
            {
                at = lines.FindIndex(l => l.Tariff == Tariff.Premium);
            }
            found = at < 0 ? new TariffLine() : lines[at];
            return at >= 0;
        }

        /// <summary>Вставка по цене; равные остаются в порядке тарифов.</summary>
        private static void Add(List<TariffLine> lines, Tariff tariff, TariffLine line)
        {
            if (line.Window == null)
            {
                return;
            }
            line.Tariff = tariff;
            int at = lines.Count;
            while (at > 0 && lines[at - 1].Dv > line.Dv)
            {
                at--;
            }
            lines.Insert(at, line);
        }
    }
}
