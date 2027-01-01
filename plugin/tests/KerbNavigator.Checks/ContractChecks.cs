using System;
using System.Collections.Generic;
using System.Linq;
using KerbNavigator.Domain.ContractList;
using KerbNavigator.Domain.Launch;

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

            Console.WriteLine("Избранные:");
            rescue.Favorite = true;
            fresh.Favorite = false;
            sameTime.Favorite = true;
            Same("звёздочка - первым среди активных", all, "", false, rescue, mun);
            Same("в архиве - первым в архиве, активных не обгоняет", all, "", true, rescue, mun, sameTime, fresh, old);
            mun.Favorite = true;
            Same("два избранных активных - между собой в порядке игры", all, "", false, mun, rescue);
            mun.Favorite = rescue.Favorite = sameTime.Favorite = false;

            Console.WriteLine("Отбор по телу:");
            mun.Bodies.Add("Mun");
            rescue.Bodies.Add("Kerbin");
            fresh.Bodies.Add("Minmus");
            old.Bodies.Add("Kerbin");
            List<string> kerbin = TransferRoute.Family(Bodies(), "Kerbin");
            Check("планета берёт свои спутники", Sorted(kerbin), "Kerbin,Minmus,Mun");
            Check("спутник - только себя", Sorted(TransferRoute.Family(Bodies(), "Mun")), "Mun");
            Check("тела нет в системе - пусто", Sorted(TransferRoute.Family(Bodies(), "Eve")), "");
            OnBodies("контракты планеты и её спутников, архив по переключателю", all, kerbin, false, mun, rescue);
            OnBodies("с архивом", all, kerbin, true, mun, rescue, fresh, old);
            OnBodies("чужая планета - ничего", all, new List<string> { "Duna" }, true);
            OnBodies("без отбора - все активные", all, null, false, mun, rescue);

            Console.WriteLine("Тела из полей контракта:");
            var holder = new Rescue();
            var found = new List<Place>();
            ReferencedValues<Place>.Collect(holder, found);
            Check("открытые и закрытые поля, предка и списки, без повторов и пустых",
                Sorted(found.ConvertAll(p => p.Name)), "Duna,Ike,Jool,Kerbin");
            ReferencedValues<Place>.Collect(holder, found);
            Check("второй обход ничего не добавляет", found.Count.ToString(), "4");
            ReferencedValues<Place>.Collect(null, found);
            ReferencedValues<Place>.Collect("строка без тел", found);
            Check("пустой объект и объект без тел", found.Count.ToString(), "4");

            Console.WriteLine(new string('=', 70));
            Console.WriteLine(string.Format("Зелёных: {0}, красных: {1}", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        /// <summary>Тело игры в проверках - любой класс: домен смотрит только на тип поля.</summary>
        private sealed class Place
        {
            public string Name;
        }

        private class Template
        {
            // Закрытое поле предка: сам потомок его не отдаёт.
            private Place targetBody = new Place { Name = "Duna" };

            public string Title = "Rescue";

            public Place Target
            {
                get { return targetBody; }
            }
        }

        private sealed class Rescue : Template
        {
            public Place Destination = new Place { Name = "Ike" };
            public Place Empty = null;
            public List<Place> targetBodies = new List<Place> { new Place { Name = "Jool" }, null };
            public Place[] stops = { new Place { Name = "Kerbin" } };
        }

        private static Dictionary<string, LaunchBody> Bodies()
        {
            var bodies = new Dictionary<string, LaunchBody>();
            foreach (var pair in new[]
            {
                new[] { "Sun", null }, new[] { "Kerbin", "Sun" }, new[] { "Mun", "Kerbin" },
                new[] { "Minmus", "Kerbin" }, new[] { "Duna", "Sun" },
            })
            {
                bodies[pair[0]] = new LaunchBody { Id = pair[0], ParentId = pair[1] };
            }
            return bodies;
        }

        private static string Sorted(List<string> names)
        {
            return string.Join(",", names.OrderBy(n => n, StringComparer.Ordinal).ToArray());
        }

        private static void Check(string name, string got, string expected)
        {
            if (got == expected)
            {
                _passed++;
                Console.WriteLine("  ✓ " + name);
                return;
            }

            _failed++;
            Console.WriteLine("  ✗ " + name + " - получено: " + got);
        }

        private static void OnBodies(string name, List<ContractCard> cards, List<string> bodies, bool archive,
            params ContractCard[] expected)
        {
            Check(name,
                string.Join(" | ", ContractBook.Select(cards, "", archive, bodies).ConvertAll(c => c.Title).ToArray()),
                string.Join(" | ", expected.Select(c => c.Title).ToArray()));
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
