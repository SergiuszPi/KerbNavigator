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

        /// <summary>Самый короткий за половину остатка (<see cref="TravelMode.Fast"/>).</summary>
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
    }

    public static class Tariffs
    {
        public static TravelMode Mode(Tariff tariff)
        {
            return tariff == Tariff.Premium ? TravelMode.Fast : tariff == Tariff.Full ? TravelMode.Full : TravelMode.Economy;
        }

        /// <summary>
        /// Какие строки показать и в каком порядке - от дешёвой к дорогой. Строка, что ничем не отличается, не нужна:
        /// «Премиум» - только заметно быстрее эконома, «На все 100!» - ещё и заметно быстрее «Премиума»
        /// (<see cref="TravelChoice.Faster"/>). <c>null</c> на месте окна - такого тарифа нет.
        /// </summary>
        public static List<TariffLine> Lines(TariffLine bum, TariffLine economy, TariffLine premium, TariffLine full)
        {
            var lines = new List<TariffLine>(4);
            Add(lines, Tariff.Bum, bum);
            Add(lines, Tariff.Economy, economy);
            LaunchWindow slower = economy.Window;
            if (TravelChoice.Faster(premium.Window, slower))
            {
                Add(lines, Tariff.Premium, premium);
                slower = premium.Window;
            }
            if (TravelChoice.Faster(full.Window, slower))
            {
                Add(lines, Tariff.Full, full);
            }
            return lines;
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
