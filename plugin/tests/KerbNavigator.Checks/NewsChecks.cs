using System;
using System.Collections.Generic;
using KerbNavigator.Domain;

namespace KerbNavigator.Checks
{
    /// <summary>Проверки выбора версий для окна «Что нового»: <see cref="NewsPicker"/>.</summary>
    internal static class NewsChecks
    {
        private static int _passed;
        private static int _failed;

        private static readonly int[] Versions = { 801, 802, 900, 10001 };

        public static int Run()
        {
            Console.WriteLine("Проверки KerbNavigator.Domain.NewsPicker");
            Console.WriteLine(new string('=', 70));

            Same("уже видел текущую: ничего", NewsPicker.Pending(Versions, 802, 802), new int[0]);
            Same("видел 801, стоит 802: только 802", NewsPicker.Pending(Versions, 801, 802), new[] { 802 });
            Same("видел 801, обновился на 900: 900 и 802, новейшая первой", NewsPicker.Pending(Versions, 801, 900), new[] { 900, 802 });
            Same("видел 801, обновился на 10001: все три пропущенные", NewsPicker.Pending(Versions, 801, 10001), new[] { 10001, 900, 802 });
            Same("версия без новостей между (801, стоит 850): ничего нового нет", NewsPicker.Pending(Versions, 802, 850), new int[0]);
            Same("записи нет, стоит 900: только новейшая, не вся история", NewsPicker.Pending(Versions, 0, 900), new[] { 900 });
            Same("записи нет, стоит 700, новостей до неё нет: ничего", NewsPicker.Pending(Versions, 0, 700), new int[0]);
            Same("запись новее сборки (откат): ничего", NewsPicker.Pending(Versions, 900, 802), new int[0]);
            Same("новости будущих версий не показываются", NewsPicker.Pending(Versions, 801, 801), new int[0]);

            Console.WriteLine();
            Console.WriteLine("Зелёных: " + _passed + ", красных: " + _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void Same(string name, List<int> got, int[] expected)
        {
            bool ok = got.Count == expected.Length;
            for (int i = 0; ok && i < expected.Length; i++)
            {
                ok = got[i] == expected[i];
            }
            if (ok)
            {
                _passed++;
                Console.WriteLine("  ✓ " + name);
            }
            else
            {
                _failed++;
                Console.WriteLine("  ✗ " + name + ": получено [" + string.Join(", ", got) + "]");
            }
        }
    }
}
