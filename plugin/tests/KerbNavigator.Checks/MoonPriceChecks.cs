using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Domain.PathFinder;
using Newtonsoft.Json.Linq;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Цена со спутника по плану отлёта (2026-12-16). Строка Kerb Window Finder считалась по карте Δv и
    /// расходилась с планом, по которому ставится узел: Гилли → Кербин 1 933 при плане 2 415 (топлива не
    /// хватит), Лейт → Кербин 4 396 при 3 322.
    /// </summary>
    internal static partial class ManeuverChecks
    {
        private static void CheckMoonPrice()
        {
            Console.WriteLine("Цена со спутника по плану:");
            CheckMoonPriceRows();
            CheckMoonPriceCache();
        }

        private static void CheckMoonPriceRows()
        {
            DirectoryInfo dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "shared", "vectors.json")))
            {
                dir = dir.Parent;
            }
            JObject vectors = JObject.Parse(File.ReadAllText(Path.Combine(dir.FullName, "shared", "vectors.json")));
            var bodies = new FixtureBodySet((JArray)vectors["bodies"]["stock"], "kerbin");
            Graph graph = GraphBuilder.Build(bodies, new FixtureDeltaVSource((JArray)vectors["graphs"]["stock"]["edges"]));
            Dictionary<string, LaunchBody> system = bodies.Bodies.ToDictionary(
                b => b.Id, b => new LaunchBody { Id = b.Id, ParentId = b.ParentId });

            int total = 0, same = 0;
            string bad = null;
            foreach (StockBody moon in Stock.Values.Where(b => b.Parent != null))
            {
                foreach (StockBody target in Stock.Values.Where(b => b.Parent == null && b != moon.Parent))
                {
                    MoonDeparturePlan plan = PlanFor(moon, target, MoonLegFor(moon, target, 0.0, 0.0));
                    LaunchWindow window = StockWindows[moon.Parent.Id + ">" + target.Id];
                    TransferRoute pair = TransferRoute.Resolve(system, moon.Id, target.Id);
                    Route map = TransferWindows.ByWindow(TransferWindows.ChainRoute(graph, moon.Id, target.Id), graph,
                        pair, window);
                    Route priced = MoonPrice.Apply(map, plan, window, pair.To.Id);
                    total++;
                    if (priced != null && Math.Abs(priced.TotalMin - plan.Total) < 0.5
                        && Math.Abs(priced.TotalMax - plan.Total) < 0.5)
                    {
                        same++;
                    }
                    else
                    {
                        bad = bad ?? moon.Id + " → " + target.Id;
                    }

                    if (priced != null && moon.Id == "gilly" && target.Id == "kerbin")
                    {
                        Near("Гилли → Кербин: по карте было", map.TotalMin, 1933.0, 5.0);
                        Near("  по плану", priced.TotalMin, 2415.0, 5.0);
                    }
                    if (priced != null && moon.Id == "laythe" && target.Id == "kerbin")
                    {
                        Near("Лейт → Кербин: по карте было", map.TotalMin, 4396.0, 5.0);
                        Near("  по плану", priced.TotalMin, 3322.0, 5.0);
                    }
                }
            }
            Near("Строк со спутников стока к планетам", total, 54.0, 0.5);
            Near("  цена строки равна плану" + (bad != null ? " (не так у " + bad + ")" : ""), same, total, 0.5);

            // Цель - спутник: отлёт и захват у планеты по плану, переход к спутнику и захват у него - по карте.
            MoonDeparturePlan toKerbin = PlanFor(Stock["ike"], Stock["kerbin"],
                MoonLegFor(Stock["ike"], Stock["kerbin"], 0.0, 0.0));
            LaunchWindow home = StockWindows["duna>kerbin"];
            TransferRoute toMun = TransferRoute.Resolve(system, "ike", "mun");
            Route chain = TransferWindows.ByWindow(TransferWindows.ChainRoute(graph, "ike", "mun"), graph, toMun, home);
            Route mun = MoonPrice.Apply(chain, toKerbin, home, toMun.To.Id);
            List<Step> after = chain.Steps.SkipWhile(s => s.Kind != ManeuverKind.TransferBurn).Skip(1).ToList();
            Near("Айк → Муна: разгоны плана, дальше - шаги карты", mun.TotalMin,
                toKerbin.Departure + after.Sum(s => s.Dv) + toKerbin.CaptureDv - home.ArrivalDv, 0.5);
            True("  разгон - первым шагом", mun.Steps[0].Kind == ManeuverKind.TransferBurn);
            True("Без плана и без маршрута - пусто", MoonPrice.Apply(chain, null, home, "kerbin") == null
                                                    && MoonPrice.Apply(null, toKerbin, home, "kerbin") == null);
            True("Захвата у планеты в маршруте нет - пусто", MoonPrice.Apply(chain, toKerbin, home, "eve") == null);
        }

        private static void CheckMoonPriceCache()
        {
            var cache = new MoonPriceCache();
            int made = 0;
            double burn = 1000.0;
            Func<MoonDeparturePlan> compute = () =>
            {
                made++;
                return new MoonDeparturePlan { BurnTime = burn };
            };
            MoonDeparturePlan plan;

            True("Первый запрос: ещё не посчитано", !cache.Find("a", "low", 0.0, 0.0, compute, out plan) && plan == null);
            cache.Find("b", "low", 0.0, 0.0, compute, out plan);
            cache.Find("a", "low", 0.0, 0.0, compute, out plan);
            cache.Pump(0.0, 0.0);
            Near("  за кадр - один план", made, 1.0, 0.1);
            cache.Pump(0.0, 0.0);
            cache.Pump(0.0, 0.0);
            Near("  в очереди без повторов", made, 2.0, 0.1);
            Near("  версия растёт с каждым", cache.Version, 2.0, 0.1);
            True("Посчитано - отдаётся", cache.Find("a", "low", 1.0, 1.0, compute, out plan) && plan != null);

            MoonDeparturePlan old = plan;
            True("Орбита сменилась: старый план на виду",
                cache.Find("a", "ship", 2.0, 2.0, compute, out plan) && plan == old);
            cache.Pump(2.0, 2.0);
            Near("  чаще раза в 5 с не считается", made, 2.0, 0.1);
            cache.Find("a", "ship", 6.0, 6.0, compute, out plan);
            cache.Pump(6.0, 6.0);
            Near("  через 5 с - новый", made, 3.0, 0.1);

            cache.Find("a", "ship", 990.0, 20.0, compute, out plan);
            cache.Pump(990.0, 20.0);
            Near("Момент узла прошёл - заново", made, 4.0, 0.1);
            cache.Find("a", "ship", 5.0, 40.0, compute, out plan);
            cache.Pump(5.0, 40.0);
            Near("Время назад (загрузка сохранения) - заново", made, 5.0, 0.1);

            var none = new MoonPriceCache();
            int tries = 0;
            Func<MoonDeparturePlan> fail = () =>
            {
                tries++;
                return null;
            };
            none.Find("a", "low", 0.0, 0.0, fail, out plan);
            none.Pump(0.0, 0.0);
            True("Плана нет: посчитано и пусто", none.Find("a", "low", 10.0, 10.0, fail, out plan) && plan == null);
            none.Pump(10.0, 10.0);
            Near("  повтор не раньше 30 с", tries, 1.0, 0.1);
            none.Find("a", "low", 31.0, 31.0, fail, out plan);
            none.Pump(31.0, 31.0);
            Near("  через 30 с - ещё попытка", tries, 2.0, 0.1);
        }
    }
}
