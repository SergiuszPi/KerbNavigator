using System;
using System.Collections.Generic;
using KerbNavigator.Domain.ContractList;

namespace KerbNavigator.Checks
{
    /// <summary>Проверки списка контрактов: что показывать, в каком порядке и как искать.</summary>
    internal static class ContractChecks
    {
        private static int _passed;
        private static int _failed;

        public static int Run()
        {
            Console.WriteLine("Проверки KerbNavigator.Domain.ContractList");
            Console.WriteLine(new string('=', 70));

            ContractCard mun = Card("Исследовать Муну", ContractStatus.Active, 0);
            mun.Description = "Учёные ждут данных с орбиты.";
            ContractCard rescue = Card("Rescue Valentina", ContractStatus.Active, 0);
            rescue.Agent = "Kerbin World-Firsts";
            rescue.Tasks.Add(new ContractTask { Title = "Recover from orbit of Kerbin", Depth = 0 });
            ContractCard old = Card("Test the Flea booster", ContractStatus.Completed, 100);
            ContractCard fresh = Card("Orbit Minmus", ContractStatus.Failed, 500);
            ContractCard sameTime = Card("Plant a flag", ContractStatus.Expired, 100);
            var all = new List<ContractCard> { old, mun, fresh, rescue, sameTime };

            Console.WriteLine("Отбор и порядок:");
            Same("без архива - только активные, в порядке игры", all, "", false, mun, rescue);
            Same("с архивом - активные, потом свежие, равные по времени как у игры", all, "", true,
                mun, rescue, fresh, old, sameTime);
            Same("пустой список", new List<ContractCard>(), "муна", true);

            Console.WriteLine("Цена в строке списка:");
            Price("платят и за контракт, и за задачи - только за контракт", 295775, 571000, 295775);
            Price("у туристов контракт пуст - сумма задач", 0, 48000, 48000);
            Price("платят только за контракт", 150000, 0, 150000);

            Console.WriteLine("Поиск:");
            Same("по названию, без учёта регистра", all, "МУНУ", false, mun);
            Same("по описанию, «е» находит «ё»", all, "ученые", false, mun);
            Same("по заказчику", all, "world-firsts", false, rescue);
            Same("по задаче", all, "recover", false, rescue);
            Same("несколько слов - нужны все, из разных текстов", all, "valentina orbit", false, rescue);
            Same("одного слова нет - не найден", all, "valentina муну", false);
            Same("пробелы вокруг не мешают", all, "  rescue  ", false, rescue);
            Same("на стыке двух текстов слово не находится", all, "valentinakerbin", false);
            Same("архив ищется только с переключателем", all, "flea", false);
            Same("с переключателем - находится", all, "flea", true, old);

            Console.WriteLine(new string('=', 70));
            Console.WriteLine(string.Format("Зелёных: {0}, красных: {1}", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        private static ContractCard Card(string title, ContractStatus status, double finished)
        {
            return new ContractCard { Id = Guid.NewGuid(), Title = title, Status = status, Finished = finished };
        }

        private static void Price(string name, double contract, double tasks, double expected)
        {
            var card = new ContractCard { Funds = contract, TaskFunds = tasks };
            bool ok = Math.Abs(card.ListFunds - expected) < 0.5;
            if (ok)
            {
                _passed++;
            }
            else
            {
                _failed++;
            }

            Console.WriteLine((ok ? "  ✓ " : "  ✗ ") + name);
        }

        private static void Same(string name, List<ContractCard> cards, string query, bool archive,
            params ContractCard[] expected)
        {
            List<ContractCard> got = ContractBook.Select(cards, query, archive);
            bool ok = got.Count == expected.Length;
            for (int i = 0; ok && i < expected.Length; i++)
            {
                ok = got[i] == expected[i];
            }

            if (ok)
            {
                _passed++;
                Console.WriteLine("  ✓ " + name);
                return;
            }

            _failed++;
            Console.WriteLine("  ✗ " + name + " - получено: "
                              + string.Join(" | ", got.ConvertAll(c => c.Title).ToArray()));
        }
    }
}
