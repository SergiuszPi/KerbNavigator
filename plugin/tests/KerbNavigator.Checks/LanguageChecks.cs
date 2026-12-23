using System;
using System.Globalization;
using System.Threading;
using KerbNavigator.Domain;

namespace KerbNavigator.Checks
{
    /// <summary>Проверки языка игры и записанного выбора игрока: <see cref="LanguageCode"/>.</summary>
    internal static class LanguageChecks
    {
        private static int _passed;
        private static int _failed;

        public static int Run()
        {
            Console.WriteLine("Проверки KerbNavigator.Domain.LanguageCode");
            Console.WriteLine(new string('=', 70));

            // Девять языков игры: короткий код и код со страной дают одно и то же.
            string[] languages = { "en", "ru", "de", "fr", "es", "it", "pt", "ja", "zh" };
            string[] regions = { "us", "ru", "de", "fr", "es", "it", "br", "jp", "cn" };
            for (int i = 0; i < languages.Length; i++)
            {
                Same(languages[i], languages[i]);
                Same(languages[i] + "-" + regions[i], languages[i]);
            }

            Same("es-mx", "es");
            Same("de_DE", "de");
            Same(" fr-fr\r", "fr");
            Same("", "");
            Same(null, "");

            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
            Same("IT-IT", "it");
            Thread.CurrentThread.CurrentCulture = before;

            // Выбор игрока из settings.cfg: порядок кодов - как у списка языков окна.
            string[] window = { "EN", "RU", "PL", "DE", "FR", "ES", "IT", "PT", "JA", "ZH" };
            for (int i = 0; i < window.Length; i++)
            {
                Place(window[i].ToLowerInvariant(), window, i);
            }
            Place("de-DE", window, 3);
            Place(null, window, -1);
            Place("", window, -1);
            Place("polski", window, -1);
            Place("uk", window, -1);

            Console.WriteLine();
            Console.WriteLine("Зелёных: " + _passed + ", красных: " + _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void Place(string saved, string[] codes, int expected)
        {
            int got = LanguageCode.Find(saved, codes);
            bool ok = got == expected;
            if (ok) _passed++;
            else _failed++;
            string name = saved == null ? "записи нет" : "в файле «" + saved + "»";
            Console.WriteLine((ok ? "  ✓ " : "  ✗ ") + name + " - место " + expected + (ok ? "" : ", получено " + got));
        }

        private static void Same(string code, string expected)
        {
            string got = LanguageCode.Primary(code);
            bool ok = got == expected;
            if (ok) _passed++;
            else _failed++;
            string name = code == null ? "кода нет" : "«" + code.Trim() + "»";
            Console.WriteLine((ok ? "  ✓ " : "  ✗ ") + name + " - «" + expected + "»" + (ok ? "" : ", получено «" + got + "»"));
        }
    }
}
