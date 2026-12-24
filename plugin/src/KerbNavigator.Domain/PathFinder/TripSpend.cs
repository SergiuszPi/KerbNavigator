using System;
using System.Globalization;

namespace KerbNavigator.Domain.PathFinder
{
    /// <summary>
    /// Сколько Δv ушло на перелёт, выбранный в «Маршрутах»: «Откуда», «Остановка», «Куда».
    /// Галочки перелёт не меняют.
    /// <para>
    /// Раньше строка показывала расход за всю жизнь корабля: у станции после дозаправок - 18 922 м/с
    /// при запасе 2 387 (2026-12-24).
    /// </para>
    /// <para>
    /// Начало отсчёта переносит не выбор в окне, а первый прожиг после него: иначе взгляд на другой
    /// маршрут между прожигами стирал бы накопленное.
    /// </para>
    /// </summary>
    public sealed class TripSpend
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Перелёт, под которым был последний прожиг.</summary>
        private string _key = string.Empty;

        /// <summary>Расход корабля на начало этого перелёта, м/с.</summary>
        private double _start;

        public static string KeyOf(string from, string via, string to)
        {
            return from + ">" + via + ">" + to;
        }

        /// <summary>Идёт прожиг; <paramref name="spentBefore"/> - расход корабля до этого шага.</summary>
        public void Burn(string key, double spentBefore)
        {
            if (_key != key)
            {
                _key = key;
                _start = spentBefore;
            }
        }

        /// <summary>Расход на перелёт <paramref name="key"/>; пока на нём не жгли - ноль.</summary>
        public double Of(string key, double spent)
        {
            return _key == key ? Math.Max(0.0, spent - _start) : 0.0;
        }

        /// <summary>Одной строкой для сохранения.</summary>
        public string Encode()
        {
            return _start.ToString("R", Inv) + ";" + _key;
        }

        /// <summary>Пустой отсчёт, если строки нет или она не разбирается.</summary>
        public static TripSpend Decode(string value)
        {
            var trip = new TripSpend();
            int split = value != null ? value.IndexOf(';') : -1;
            double start;
            if (split > 0 && double.TryParse(value.Substring(0, split), NumberStyles.Float, Inv, out start))
            {
                trip._start = start;
                trip._key = value.Substring(split + 1);
            }
            return trip;
        }
    }
}
