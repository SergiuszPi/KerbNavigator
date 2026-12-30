using System;

namespace KerbNavigator.Domain
{
    /// <summary>
    /// Праздничный колпак на углу окна (2026-12-30, просьба автора): по часам компьютера с 20 декабря по 10 января
    /// включительно, чтобы захватить и Новый год, и оба Рождества.
    /// </summary>
    public static class HolidayHat
    {
        public static bool Shows(DateTime today)
        {
            return today.Month == 12 ? today.Day >= 20 : today.Month == 1 && today.Day <= 10;
        }
    }
}
