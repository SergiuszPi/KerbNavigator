namespace KerbNavigator.Domain.Spacecrafts
{
    /// <summary>Что не так с новым именем кербонавта.</summary>
    public enum CrewNameError
    {
        None,
        Empty,
        Unchanged,
        BadSymbol,
        TooLong,
        Taken,
    }

    /// <summary>
    /// Проверка нового имени кербонавта (2026-12-22). Имя в игре - это ключ: по нему кербонавт лежит в составе, и им
    /// же записаны занятые места в аппаратах. Поэтому двух одинаковых быть не может, а знаки разметки сохранения
    /// (<c>{ } =</c>, перевод строки, <c>//</c> - начало комментария) испортили бы файл игрока.
    /// </summary>
    public static class CrewName
    {
        public const int MaxLength = 48;

        /// <summary>Пробелы по краям убраны, подряд идущие слиты в один.</summary>
        public static string Clean(string input)
        {
            if (input == null)
            {
                return string.Empty;
            }
            string s = input.Trim();
            while (s.Contains("  "))
            {
                s = s.Replace("  ", " ");
            }
            return s;
        }

        /// <param name="clean">Имя после <see cref="Clean"/>.</param>
        /// <param name="taken">Занято ли имя в составе.</param>
        public static CrewNameError Check(string clean, string current, System.Func<string, bool> taken)
        {
            if (string.IsNullOrEmpty(clean))
            {
                return CrewNameError.Empty;
            }
            if (clean == current)
            {
                return CrewNameError.Unchanged;
            }
            if (clean.IndexOfAny(new[] { '{', '}', '=', '\n', '\r', '\t' }) >= 0 || clean.Contains("//"))
            {
                return CrewNameError.BadSymbol;
            }
            if (clean.Length > MaxLength)
            {
                return CrewNameError.TooLong;
            }
            return taken(clean) ? CrewNameError.Taken : CrewNameError.None;
        }
    }
}
