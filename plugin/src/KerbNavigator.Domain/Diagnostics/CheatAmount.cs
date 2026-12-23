using System.Globalization;

namespace KerbNavigator.Domain.Diagnostics
{
    /// <summary>
    /// Число, набранное в поле науки или денег (настройки, отладка). Игрок с русской локалью пишет дробь
    /// запятой и делит тысячи пробелами, а разбор должен быть один на всех машинах.
    /// </summary>
    public static class CheatAmount
    {
        /// <summary>Больше не бывает и в самой долгой карьере, а лишний ноль ещё не ломает показ.</summary>
        public const double Max = 1e12;

        public static bool TryParse(string text, out double value)
        {
            value = 0.0;
            if (text == null)
            {
                return false;
            }

            // Пробел обычный и неразрывный.
            string clean = text.Replace(" ", string.Empty).Replace("\u00A0", string.Empty).Replace(',', '.');
            double parsed;
            if (!double.TryParse(clean, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out parsed)
                || parsed > Max)
            {
                return false;
            }
            value = parsed;
            return true;
        }

        public static string Format(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
