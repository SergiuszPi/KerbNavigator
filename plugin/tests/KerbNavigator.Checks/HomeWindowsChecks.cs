using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.PathFinder;

namespace KerbNavigator.Checks
{
    internal static partial class ManeuverChecks
    {
        /// <summary>Стоковые тела для поиска окон: таблица та же, что у отлёта со спутника.</summary>
        internal static Dictionary<string, LaunchBody> StockSystem()
        {
            var system = new Dictionary<string, LaunchBody> { { "sun", new LaunchBody { Id = "sun" } } };
            foreach (StockBody body in Stock.Values)
            {
                system[body.Id] = new LaunchBody
                {
                    Id = body.Id,
                    ParentId = body.Parent != null ? body.Parent.Id : "sun",
                    Mu = body.Mu,
                    LowOrbitRadius = body.Low,
                    Orbit = body.Orbit,
                };
            }
            return system;
        }
    }

    /// <summary>
    /// Переключатель «Показать окна от Кербина» (2026-11-04). Автор у Айка: «виден, когда мы не на
    /// кербине», «в тайтле плагина тоже должен меняться текст ближайшего окна в зависимости от состояния
    /// переключателя». Цены строк по карте Δv - в <see cref="PathFinderChecks"/>: граф есть только там.
    /// </summary>
    internal static partial class LaunchChecks
    {
        private const string HomeId = "kerbin";

        /// <summary>
        /// «Сейчас» на снимке автора о заголовке: с него 2026-11-04 закреплены окна спутника
        /// (DEVELOPMENT.md §5). Этот же расчёт повторил снимок: Мохо 40 д 05:40:59, на снимке 05:41:43.
        /// </summary>
        private const double SnapshotNow = 13600940.0;

        private static void CheckHomeWindows()
        {
            Console.WriteLine("Переключатель «Показать окна от Кербина»:");
            CheckHomeOffered();
            CheckHomeSelection();
            CheckHomeNext();

            Dictionary<string, LaunchBody> system = ManeuverChecks.StockSystem();
            CheckHomeList(system);
            CheckHomeHeader(system);
            CheckHeaderRow();
            Console.WriteLine();
        }

        /// <summary>
        /// Виден, если список не и так от родной планеты: «не на Кербине» - по «Откуда». Без аппарата
        /// «Откуда» - родная планета, поэтому переключателя нет, пока тело не выбрано руками.
        /// </summary>
        private static void CheckHomeOffered()
        {
            True("Айк: виден", HomeWindows.Offered("ike", HomeId));
            True("Муна: виден", HomeWindows.Offered("mun", HomeId));
            True("Минмус: виден", HomeWindows.Offered("minmus", HomeId));
            True("Дюна, выбрана руками с Кербина или без аппарата: виден", HomeWindows.Offered("duna", HomeId));
            True("Кербин, в том числе вне полёта: не виден", !HomeWindows.Offered(HomeId, HomeId));
            True("«Откуда» не выбрано: не виден", !HomeWindows.Offered(null, HomeId));
            True("родная планета неизвестна: не виден", !HomeWindows.Offered("ike", null));
        }

        /// <summary>
        /// Выбор игрока не трогается: выключенный считает от него. Снимок автора - «Откуда: Айк»,
        /// «Куда: Кербин»: при включённом вышло бы «одно и то же тело», поэтому цель пуста.
        /// </summary>
        private static void CheckHomeSelection()
        {
            Same("Откуда: Айк, выключен - Айк", HomeWindows.Origin("ike", HomeId, false), "ike");
            Same("Откуда: Айк, включён - Кербин", HomeWindows.Origin("ike", HomeId, true), HomeId);
            Same("Откуда: Муна, выключен - Муна", HomeWindows.Origin("mun", HomeId, false), "mun");
            Same("Откуда: Муна, включён - Кербин", HomeWindows.Origin("mun", HomeId, true), HomeId);
            Same("Откуда: Кербин, включён - Кербин", HomeWindows.Origin(HomeId, HomeId, true), HomeId);
            Same("родная планета неизвестна, включён - тело выбора", HomeWindows.Origin("ike", null, true), "ike");

            Same("Куда: Кербин, выключен - как выбрано", HomeWindows.Target(HomeId, "ike", HomeId, false), HomeId);
            Same("Куда: Кербин, включён - цели нет", HomeWindows.Target(HomeId, "ike", HomeId, true), null);
            Same("Куда: Мохо, включён - та же цель", HomeWindows.Target("moho", "ike", HomeId, true), "moho");
            Same("Куда: Айк, включён - можно: Кербин → Айк", HomeWindows.Target("ike", "ike", HomeId, true), "ike");
            Same("цели нет, включён - по-прежнему нет", HomeWindows.Target(null, "ike", HomeId, true), null);
            // Игрок сам выбрал Кербин → Кербин: переключатель скрыт и не действует, форма как раньше.
            Same("Откуда и куда: Кербин, включён - как выбрано", HomeWindows.Target(HomeId, HomeId, HomeId, true), HomeId);
        }

        private static void CheckHomeNext()
        {
            True("щелчка не было: выключен", !HomeWindows.Next(false, null, false));
            True("щелчка не было: включён", HomeWindows.Next(true, null, false));
            True("щелчок включает", HomeWindows.Next(false, true, false));
            True("щелчок выключает", !HomeWindows.Next(true, false, false));
            True("«Откуда» выбрано руками: выключен", !HomeWindows.Next(true, null, true));
            True("  - выключенный так и остаётся", !HomeWindows.Next(false, null, true));
            True("в одном кадре щелчок важнее выбора", HomeWindows.Next(true, true, true));
        }

        /// <summary>
        /// Настоящие строки стока. Кербин - как было при обоих положениях; с выключенным у Айка и Муны
        /// то же, что до переключателя. Порядок - по удалению от центра.
        /// </summary>
        private static void CheckHomeList(Dictionary<string, LaunchBody> system)
        {
            const string fromKerbin = "moho,eve,duna,dres,jool,eeloo";
            const string fromDuna = "moho,eve,kerbin,dres,jool,eeloo";

            Same("Кербин, выключен: прежний список", Rows(system, HomeId, false), fromKerbin);
            Same("Кербин, включён: тот же", Rows(system, HomeId, true), fromKerbin);
            Same("Айк, выключен: окна Дюны, как было", Rows(system, "ike", false), fromDuna);
            Same("Айк, включён: окна Кербина", Rows(system, "ike", true), fromKerbin);
            Same("Муна, выключен: Минмус и окна Кербина, как было", Rows(system, "mun", false), "minmus," + fromKerbin);
            Same("Муна, включён: без Минмуса", Rows(system, "mun", true), fromKerbin);
            Same("Минмус, выключен: Муна и окна Кербина, как было", Rows(system, "minmus", false), "mun," + fromKerbin);
            Same("Минмус, включён: без Муны", Rows(system, "minmus", true), fromKerbin);
            Same("Дюна руками, выключен: её соседи, как было", Rows(system, "duna", false), fromDuna);
            Same("Дюна руками, включён: окна Кербина", Rows(system, "duna", true), fromKerbin);

            // Строка старта и цена идут от пары. С Кербина окно своё: цена окна и прежняя строка старта.
            string home = HomeWindows.Origin("ike", HomeId, true);
            TransferRoute own = TransferRoute.Resolve(system, home, "moho");
            Same("Айк, включён: окно Кербин → Мохо", own.From.Id + ">" + own.To.Id, "kerbin>moho");
            True("  цена - самого окна, без маршрута карты", !TransferWindows.NeedsChain(own, home, "moho"));
            string moon = HomeWindows.Origin("ike", HomeId, false);
            TransferRoute viaDuna = TransferRoute.Resolve(system, moon, "moho");
            Same("Айк, выключен: окно Дюна → Мохо, как было", viaDuna.From.Id + ">" + viaDuna.To.Id, "duna>moho");
            True("  цена - маршрутом карты, как было", TransferWindows.NeedsChain(viaDuna, moon, "moho"));

            // С Кербина строка на Дюну есть, и подробности у неё тоже есть. С Айка та же строка дала бы «Окно
            // не нужно»: поэтому переключатель заменяет тело отлёта и форме, а не одному списку.
            Same("форма, включён: Кербин → Дюна - окно есть",
                TransferRoute.Resolve(system, HomeWindows.Origin("ike", HomeId, true), "duna").Kind, RouteKind.Transfer);
            Same("форма, если бы «Откуда» осталось Айк, - окна нет",
                TransferRoute.Resolve(system, "ike", "duna").Kind, RouteKind.Nested);
        }

        /// <summary>
        /// Заголовок окна на настоящих окнах стока, с прежним порядком. Цены от Кербина - те, что на снимке
        /// автора: 5 198, 2 605, 1 693, 3 042, 4 989 (этот расчёт дал 5 197, 2 605, 1 693, 3 041, 4 989;
        /// Илу на снимке не было: 3 527 - расчёт 2026-11-04).
        /// </summary>
        private static void CheckHomeHeader(Dictionary<string, LaunchBody> system)
        {
            var found = new Dictionary<string, LaunchWindow>();
            double now = SnapshotNow;

            Same("заголовок: Кербин, выключен - открытый Джул, как было", HeaderTarget(system, HomeId, false, now, found), "jool");
            Same("  Кербин, включён - то же", HeaderTarget(system, HomeId, true, now, found), "jool");
            Same("  Айк, выключен - открытое окно Дюны к Мохо, как было", HeaderTarget(system, "ike", false, now, found), "moho");
            Same("  Айк, включён - как на Кербине", HeaderTarget(system, "ike", true, now, found), "jool");

            string[] rows = { "moho", "eve", "duna", "dres", "jool", "eeloo" };
            double[] prices = { 5197.0, 2605.0, 1693.0, 3041.0, 4989.0, 3527.0 };
            for (int i = 0; i < rows.Length; i++)
            {
                LaunchWindow window = Found(system, HomeWindows.Origin("ike", HomeId, true), rows[i], now, found);
                Near("  Айк, включён: цена " + rows[i] + " как с Кербина", window != null ? window.Cost : -1.0, prices[i], 1.0);
            }

            // Муна: до окна к Минмусу 6 суток. За 10 минут до его лучшего момента оно открыто и ближе всех,
            // и заголовок говорит о нём. С Кербина строки Минмуса нет. За эти 6 суток открылось и окно Мохо,
            // а его лучший момент (34 д) ближе, чем у Джула (41 д), поэтому включённый говорит о Мохо.
            LaunchWindow minmus = Found(system, "mun", "minmus", now, found);
            double soon = minmus.Departure - 600.0;
            Same("  окно Минмуса к этому моменту открыто", LaunchClock.Phase(minmus, soon), WindowPhase.Open);
            Same("  окно Мохо с Кербина тоже", LaunchClock.Phase(Found(system, HomeId, "moho", now, found), soon), WindowPhase.Open);
            Same("  Муна, выключен - Минмус, как было", HeaderTarget(system, "mun", false, soon, found), "minmus");
            Same("  Муна, включён - Мохо, строки Минмуса в списке нет", HeaderTarget(system, "mun", true, soon, found), "moho");
            Same("  Кербин тогда же - Мохо: как у включённого", HeaderTarget(system, HomeId, false, soon, found), "moho");
        }

        /// <summary>Проход по строкам: пока окна нет или оно устарело, строка в заголовок не идёт.</summary>
        private static void CheckHeaderRow()
        {
            double day = GameCalendar.Kerbin.Day;
            double now = 1000.0 * day;
            var near = new LaunchWindow { OpensAt = now + 5.0 * day, Departure = now + 10.0 * day, ClosesAt = now + 20.0 * day };
            var open = new LaunchWindow { OpensAt = now - day, Departure = now + 50.0 * day, ClosesAt = now + 90.0 * day };

            Same("строки заголовка: пустой список", LaunchClock.HeaderRow(new LaunchWindow[0], now, day), -1);
            Same("  окон пока нет", LaunchClock.HeaderRow(new LaunchWindow[] { null, null }, now, day), -1);
            Same("  окно только у второй строки", LaunchClock.HeaderRow(new[] { null, near }, now, day), 1);
            Same("  открытое важнее ближнего", LaunchClock.HeaderRow(new[] { near, open }, now, day), 1);
            Same("  из одинаковых - верхнее", LaunchClock.HeaderRow(new[] { near, near }, now, day), 0);
        }

        private static string Rows(Dictionary<string, LaunchBody> system, string chosen, bool on)
        {
            return string.Join(",", TransferRoute.ListTargets(system, HomeWindows.Origin(chosen, HomeId, on)).ToArray());
        }

        private static string HeaderTarget(Dictionary<string, LaunchBody> system, string chosen, bool on, double now,
            Dictionary<string, LaunchWindow> found)
        {
            string origin = HomeWindows.Origin(chosen, HomeId, on);
            List<string> rows = TransferRoute.ListTargets(system, origin);
            var windows = new List<LaunchWindow>();
            foreach (string target in rows)
            {
                LaunchWindow window = Found(system, origin, target, now, found);
                windows.Add(window != null && !LaunchClock.Stale(window, now) ? window : null);
            }
            int first = LaunchClock.HeaderRow(windows, now, GameCalendar.Kerbin.Day);
            return first >= 0 ? rows[first] : null;
        }

        /// <summary>Окно пары: одно на ключ, как в хранилище окон у вкладки. Цена поиска - десятки миллисекунд.</summary>
        private static LaunchWindow Found(Dictionary<string, LaunchBody> system, string origin, string target, double now,
            Dictionary<string, LaunchWindow> found)
        {
            TransferRoute route = TransferRoute.Resolve(system, origin, target);
            if (route.Kind != RouteKind.Transfer)
            {
                return null;
            }

            string key = route.From.Id + ">" + route.To.Id;
            LaunchWindow window;
            if (!found.TryGetValue(key, out window))
            {
                window = WindowFinder.Next(new TransferLeg
                {
                    From = route.From.Orbit, To = route.To.Orbit,
                    FromMu = route.From.Mu, FromParkingRadius = route.From.LowOrbitRadius,
                    ToMu = route.To.Mu, ToParkingRadius = route.To.LowOrbitRadius,
                }, now);
                found[key] = window;
            }
            return window;
        }
    }
}
