namespace KerbNavigator.Domain
{
    /// <summary>
    /// Код языка игры без страны (2026-12-23): <c>de-de</c> и <c>de</c> - один и тот же немецкий. Раньше плагин сравнивал
    /// код целиком и знал только <c>de</c>, <c>fr</c> и <c>it</c>, а другие моды пишут для игры <c>de-de</c>, <c>fr-fr</c>
    /// и <c>it-it</c>: на таком коде окно открылось бы на английском. Живёт в домене, чтобы проверяться без игры.
    /// </summary>
    public static class LanguageCode
    {
        /// <summary>Часть кода до дефиса или подчёркивания, маленькими буквами; пустая строка, если кода нет.</summary>
        public static string Primary(string code)
        {
            if (code == null)
            {
                return "";
            }
            code = code.Trim();
            int end = code.IndexOfAny(new[] { '-', '_' });
            if (end >= 0)
            {
                code = code.Substring(0, end);
            }
            // Инвариантно: в турецкой локали «IT» маленькими буквами - не «it».
            return code.ToLowerInvariant();
        }

        /// <summary>
        /// Место языка <paramref name="code"/> в списке <paramref name="codes"/>; -1, если кода нет или он незнакомый. Так
        /// читается выбор игрока из <c>settings.cfg</c>: файл правят и руками, и опечатка не должна открыть чужой язык.
        /// </summary>
        public static int Find(string code, string[] codes)
        {
            string wanted = Primary(code);
            if (wanted.Length == 0)
            {
                return -1;
            }
            for (int i = 0; i < codes.Length; i++)
            {
                if (Primary(codes[i]) == wanted)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
