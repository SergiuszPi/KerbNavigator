using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.PathFinder;
using Newtonsoft.Json.Linq;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Быстрый перелёт (2026-12-23): поиск самого короткого пути при пределе цены, запас корабля и выбор между
    /// экономным и быстрым. Орбиты - стоковые, перебор для сверки - Ламбертом напрямую, без поиска окна.
    /// </summary>
    internal static partial class LaunchChecks
    {
        private static TransferLeg[] TravelLegs(out string[] names)
        {
            KeplerOrbit kerbin = Circular(KerbinSma);
            names = new[] { "Мохо", "Ева", "Дюна", "Дрес", "Джул", "Илу" };
            return new[]
            {
                FromKerbin(kerbin, Travel(5263138304.0, 0.2, 7.0, 70.0, 15.0, 3.14), 1.6860938e11, 267000.0),
                FromKerbin(kerbin, Travel(9832684544.0, 0.01, 2.1, 15.0, 0.0, 3.14), 8.1717302e12, 800000.0),
                FromKerbin(kerbin, Travel(20726155264.0, 0.051, 0.06, 135.5, 0.0, 3.14), DunaMu, 380000.0),
                FromKerbin(kerbin, Travel(40839348203.0, 0.145, 5.0, 280.0, 90.0, 3.14), 2.1484489e10, 154000.0),
                FromKerbin(kerbin, Travel(68773560320.0, 0.05, 1.304, 52.0, 0.0, 0.1), 2.82528e14, 6210000.0),
                FromKerbin(kerbin, Travel(90118820000.0, 0.26, 6.15, 50.0, 260.0, 3.14), 7.4410815e10, 224000.0),
            };
        }

        private static KeplerOrbit Travel(double a, double e, double i, double lan, double w, double m)
        {
            return new KeplerOrbit
            {
                Mu = SunMu, SemiMajorAxis = a, Eccentricity = e, Inclination = i, Lan = lan, ArgumentOfPeriapsis = w,
                MeanAnomalyAtEpoch = m,
            };
        }

        /// <summary>Цена перелёта Ламбертом напрямую - вторым путём, мимо поиска.</summary>
        private static double DirectCost(TransferLeg leg, double departure, double flight)
        {
            Vec3 r1, p1, r2, p2, v1, v2;
            leg.From.StateAt(departure, out r1, out p1);
            leg.To.StateAt(departure + flight, out r2, out p2);
            if (!Lambert.Solve(r1, r2, flight, leg.From.Mu, Vec3.Cross(r1, p1), out v1, out v2))
            {
                return double.MaxValue;
            }
            Vec3 away = v1 - p1;
            double inclination;
            return WindowFinder.EjectionBurn(away.Length, Math.Asin(away.Z / away.Length), leg.FromMu, leg.FromParkingRadius,
                       out inclination)
                   + WindowFinder.LowOrbitBurn((v2 - p2).Length, leg.ToMu, leg.ToParkingRadius);
        }

        private static void CheckTravel()
        {
            CheckFast();
            CheckBudget();
            CheckRoutes();
            CheckTariffs();
        }

        private static void CheckFast()
        {
            Console.WriteLine("Быстрый перелёт при пределе цены (от Кербина, 5, 10 и 20 км/с на перелёт):");
            string[] names;
            TransferLeg[] legs = TravelLegs(out names);
            var limits = new[] { 5000.0, 10000.0, 20000.0 };
            bool under = true, shorter = true, ordered = true, honest = true, inside = true, best = true, later = true;
            var watch = new System.Diagnostics.Stopwatch();
            for (int n = 0; n < legs.Length; n++)
            {
                for (int start = 0; start < 4; start++)
                {
                    double now = start * 300.0 * 21600.0;
                    LaunchWindow economy = WindowFinder.Next(legs[n], now);
                    watch.Restart();
                    LaunchWindow[] fast = WindowFinder.Fast(legs[n], now, now, economy, limits);
                    watch.Stop();
                    string line = string.Format("    {0,-5} день {1,4}: экономно {2,5:0} м/с {3,5:0} сут, отлёт {4,5:0}", names[n],
                        now / 21600.0, economy.Cost, economy.FlightTime / 21600.0, (economy.Departure - now) / 21600.0);
                    for (int k = 0; k < limits.Length; k++)
                    {
                        LaunchWindow w = fast[k];
                        if (w == null)
                        {
                            line += " | -";
                            continue;
                        }
                        line += string.Format(" | {0,5:0} м/с {1,4:0} сут, отлёт {2,4:0}, окно {3,3:0}", w.Cost,
                            w.FlightTime / 21600.0, (w.Departure - now) / 21600.0, (w.ClosesAt - w.OpensAt) / 21600.0);
                        under &= w.Cost <= limits[k] + 1e-6 && w.Limit == limits[k];
                        shorter &= TravelChoice.Faster(w, economy);
                        ordered &= k == 0 || fast[k - 1] == null || w.FlightTime < fast[k - 1].FlightTime * 1.1;
                        honest &= Math.Abs(DirectCost(legs[n], w.Departure, w.FlightTime) - w.Cost) < 1.0;
                        inside &= w.OpensAt < w.Departure && w.Departure < w.ClosesAt && w.ClosesAt >= now;
                        // Тот же отлёт заново - узел ставится по этому числу; у лучшей даты короче пути нет.
                        double again = WindowFinder.FlightTimeAt(legs[n], w.Departure, w.Limit);
                        best &= Math.Abs(again - w.FlightTime) < 0.01 * w.FlightTime;
                        // Опоздали к лучшей дате - путь дольше, но цена та же, а не экономная.
                        double late = w.Departure + 0.5 * (w.ClosesAt - w.Departure);
                        double flight = WindowFinder.FlightTimeAt(legs[n], late, w.Limit);
                        later &= flight <= 1.1 * w.FlightTime * 1.001 && DirectCost(legs[n], late, flight) <= limits[k] + 1e-6;
                    }
                    Console.WriteLine(line + "  " + watch.ElapsedMilliseconds + " мс");
                }
            }
            True("предел цены соблюдён", under);
            True("быстрый короче экономного хотя бы на десятую", shorter);
            True("чем больше предел, тем путь короче (до ширины окна)", ordered);
            True("цена та же, что у Ламберта напрямую", honest);
            True("лучшая дата внутри окна, окно не прошло", inside);
            True("отлёт в лучшую дату - то же время в пути", best);
            True("отлёт позже в том же окне - в пределах цены и не дольше десятой", later);

            // Перебор дат через сутки и времени в пути через сутки, Ламберт напрямую: Дюна, 5 000 м/с, отлёт от
            // «сейчас» до 1,3 синодического периода (1 183 сут). Поиск не может быть хуже перебора больше чем на ширину окна.
            double least = double.MaxValue;
            for (double day = 0.0; day < 1183.0; day += 2.0)
            {
                for (double flight = 40.0; flight < least; flight += 1.0)
                {
                    if (DirectCost(legs[2], day * 21600.0, flight * 21600.0) <= 5000.0)
                    {
                        least = flight;
                        break;
                    }
                }
            }
            LaunchWindow duna = WindowFinder.Fast(legs[2], 0.0, 0.0, WindowFinder.Next(legs[2], 0.0), new[] { 5000.0 })[0];
            Console.WriteLine(string.Format("    Дюна, 5 000 м/с: перебором {0:0} сут, поиском {1:0.0}", least,
                duna.FlightTime / 21600.0));
            True("Дюна: перебор не короче найденного больше чем на десятую",
                duna.FlightTime / 21600.0 <= 1.1 * least && duna.FlightTime / 21600.0 >= least - 2.0);

            LaunchWindow cheap = WindowFinder.Next(legs[2], 0.0);
            True("предел ниже экономного - быстрого нет",
                WindowFinder.Fast(legs[2], 0.0, 0.0, cheap, new[] { cheap.Cost - 50.0, 0.0 })[0] == null);
            True("предел чуть выше экономного - выигрыша в десятую нет",
                WindowFinder.Fast(legs[2], 0.0, 0.0, cheap, new[] { cheap.Cost + 5.0 })[0] == null);
            Near("без предела время в пути экономное", WindowFinder.FlightTimeAt(legs[2], cheap.Departure, 0.0),
                cheap.FlightTime, 0.01 * cheap.FlightTime);
            Near("предел не достать - тоже экономное", WindowFinder.FlightTimeAt(legs[2], cheap.Departure, 500.0),
                cheap.FlightTime, 0.01 * cheap.FlightTime);

            // Не раньше прилёта: обратный путь на «Маршрутах».
            double after = 900.0 * 21600.0;
            LaunchWindow back = WindowFinder.Later(legs[2], 0.0, after, WindowCost.Total);
            LaunchWindow quick = WindowFinder.Fast(legs[2], 0.0, after, back, new[] { 8000.0 })[0];
            True("«не раньше»: окно не закрылось к этому сроку, посчитано сейчас",
                quick != null && quick.ClosesAt >= after && quick.ComputedAt == 0.0);
            Console.WriteLine();
        }

        private static void CheckBudget()
        {
            Console.WriteLine("Запас корабля на перелёт:");
            var budget = new TravelBudget();
            True("корабля нет", !budget.Known);
            Near("доли запаса в справке - те же, что в расчёте",
                DvMargin.SurfacePercent + DvMargin.PlanetsPercent + DvMargin.LocalPercent,
                100.0 * (DvMargin.Surface + DvMargin.Planets + DvMargin.Local), 1e-9);

            // 10 000 м/с на орбите, посадка на Муну 580 с запасом 10 % - 638; (10 000 − 638) / 1,2 = 7 801,7.
            True("первый замер", budget.Observe("a", 10000.0, null, false, true));
            Near("остаток", budget.Rest(580.0), 9362.0 / 1.2, 1e-9);
            Near("премиум - середина между экономом 2 000 и остатком 7 802",
                TravelBudget.Limit(TravelMode.Fast, 2000.0, budget.Rest(580.0)), 2000.0 + 0.5 * (9362.0 / 1.2 - 2000.0), 1e-9);
            Near("на весь запас - всё", TravelBudget.Limit(TravelMode.Full, 2000.0, budget.Rest(580.0)), 9362.0 / 1.2, 1e-9);
            // На столе Кербина ещё и взлёт 3 400: (10 000 − 3 980 × 1,1) / 1,2.
            Near("взлёт и посадка", budget.Rest(3400.0 + 580.0), 4685.0, 1e-9);

            True("ушло 4 % - число прежнее", !budget.Observe("a", 9600.0, null, false, true));
            True("двигатель работает - число прежнее", !budget.Observe("a", 6000.0, null, true, true));
            True("в пути - число прежнее", !budget.Observe("a", 6000.0, null, false, false));
            True("игра ещё считает - число прежнее", !budget.Observe("a", double.NaN, null, false, true));
            Near("запас всё тот же", budget.Stock, 10000.0, 1e-9);
            True("долетел: запас другой", budget.Observe("a", 6000.0, null, false, true));
            Near("запас новый", budget.Stock, 6000.0, 1e-9);

            True("другой корабль - сразу, хоть двигатель и работает", budget.Observe("b", 3000.0, null, true, false));
            Near("запас другого", budget.Stock, 3000.0, 1e-9);
            True("третий ещё не посчитан - чужое не показывать", budget.Observe("c", double.NaN, null, false, true) && !budget.Known);

            budget.Observe("d", 7000.0, "Kerbin", false, true);
            True("взлетает - на поверхности, как и был", !budget.Observe("d", 5000.0, null, false, false) && budget.Ground == "Kerbin");
            True("на орбите - взлёт позади", budget.Observe("d", 3600.0, null, false, true) && budget.Ground == null);
            budget.Observe("e", 2000.0, "Kerbin", false, true);
            True("на взлёт не хватает - остаток меньше нуля, но корабль есть", budget.Known && budget.Rest(3400.0) < 0.0);
            budget.Observe("f", 0.0, null, false, true);
            True("запаса нет вовсе - как без корабля", !budget.Known);

            double shortage;
            True("хватает", TravelChoice.Check(1700.0, 4250.0, 8500.0, out shortage) == TravelVerdict.Chosen && shortage == 0.0);
            True("дороже половины - не хватит на обратный путь",
                TravelChoice.Check(5000.0, 4250.0, 8500.0, out shortage) == TravelVerdict.NoReturn && shortage == 0.0);
            True("дороже всего - сколько не хватает",
                TravelChoice.Check(9000.0, 4250.0, 8500.0, out shortage) == TravelVerdict.TooFar && shortage == 500.0);
            True("на весь запас обратного пути не ждут",
                TravelChoice.Check(5000.0, 8500.0, 8500.0, out shortage) == TravelVerdict.Chosen);
            var slow = new LaunchWindow { FlightTime = 100.0 };
            True("выигрыш 9 % - экономный", !TravelChoice.Faster(new LaunchWindow { FlightTime = 91.0 }, slow));
            True("выигрыш 10 % - быстрый", TravelChoice.Faster(new LaunchWindow { FlightTime = 90.0 }, slow));
            Console.WriteLine();
        }

        /// <summary>
        /// Маршруты с переключателем: все сочетания галочек. Правило считается здесь заново по строкам готового маршрута -
        /// взлёты и посадки отдельно, прочее отдельно, - а не берётся у <see cref="RouteTravel"/>.
        /// </summary>
        private static void CheckRoutes()
        {
            Console.WriteLine("«Лететь» на «Маршрутах»: галочки, возврат, запас 14 000 м/с:");
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "shared", "vectors.json")))
            {
                dir = dir.Parent;
            }
            JObject vectors = JObject.Parse(File.ReadAllText(Path.Combine(dir.FullName, "shared", "vectors.json")));
            var bodies = new FixtureBodySet((JArray)vectors["bodies"]["stock"], "kerbin");
            Graph graph = GraphBuilder.Build(bodies, new FixtureDeltaVSource((JArray)vectors["graphs"]["stock"]["edges"]));
            Dictionary<string, LaunchBody> system = ManeuverChecks.StockSystem();

            Near("взлёт с Кербина по карте", RouteTravel.Ascent(graph, "Kerbin"), 3400.0, 1e-9);
            Near("посадка на Муну", RouteTravel.Landing(graph, "Mun"), 580.0, 1e-9);
            Near("посадка на Дюну - об атмосферу", RouteTravel.Landing(graph, "Duna"), 0.0, 1e-9);
            Near("у Джула поверхности нет", RouteTravel.Landing(graph, "Jool"), 0.0, 1e-9);

            var cheap = new Dictionary<string, LaunchWindow>();
            var quick = new Dictionary<string, LaunchWindow>();
            Func<string, string, TransferLeg> legOf = (a, b) => new TransferLeg
            {
                From = system[a].Orbit, To = system[b].Orbit, FromMu = system[a].Mu, ToMu = system[b].Mu,
                FromParkingRadius = system[a].LowOrbitRadius, ToParkingRadius = system[b].LowOrbitRadius,
            };
            WindowLookup economy = (string a, string b, double from, out LaunchWindow w) =>
            {
                string key = a + b + from;
                if (!cheap.TryGetValue(key, out w))
                {
                    cheap[key] = w = WindowFinder.Later(legOf(a, b), 0.0, from, WindowCost.Total);
                }
                return true;
            };
            FastLookup fast = (string a, string b, double from, LaunchWindow e, double limit, WindowCost by, out LaunchWindow w) =>
            {
                string key = a + b + from + "|" + limit + by;
                if (!quick.TryGetValue(key, out w))
                {
                    quick[key] = w = WindowFinder.Fast(legOf(a, b), 0.0, from, e, new[] { limit }, by)[0];
                }
                return true;
            };

            bool inside = true, half = true, shorter = true, some = true, order = true, airOnly = true;
            string bad = null;
            foreach (string target in new[] { "duna", "dres", "ike", "jool", "moho" })
            {
                for (int bits = 0; bits < 16; bits++)
                {
                    bool up = (bits & 1) != 0, down = (bits & 2) != 0, air = (bits & 4) != 0, home = (bits & 8) != 0;
                    if (down && target == "jool")
                    {
                        continue;
                    }
                    Route map = RouteFinder.Find(graph, new NodeId("kerbin", up ? NodeKind.Surface : NodeKind.Low),
                        new NodeId(target, down ? NodeKind.Surface : NodeKind.Low),
                        new RouteOptions { Aerobraking = air, ReturnTrip = home });
                    var budget = new TravelBudget();
                    budget.Observe("s", 14000.0, up ? "Kerbin" : null, false, true);
                    double before = double.NaN, cheapThere = double.NaN;
                    foreach (TravelMode mode in new[] { TravelMode.Economy, TravelMode.Fast, TravelMode.Full })
                    {
                        RouteTravel travel = RouteTravel.Apply(map, graph, 0.0, economy, fast, budget, mode, 0);
                        double surface = 0.0, there = 0.0, back = 0.0, flight = 0.0, homeFlight = 0.0;
                        foreach (Step s in travel.Route.Steps)
                        {
                            if (s.Kind == ManeuverKind.Ascent || s.Kind == ManeuverKind.Descent) surface += s.DvMax;
                            else if (s.IsReturn) back += s.DvMax;
                            else there += s.DvMax;
                        }
                        foreach (WindowLeg l in travel.Legs)
                        {
                            if (l.IsReturn) homeFlight += l.Window.FlightTime;
                            else flight += l.Window.FlightTime;
                        }
                        double rest = 0.9 * 14000.0 - surface;
                        Console.WriteLine(string.Format("    {0,-5}{1}{2}{3}{4} {5,-8} {6,-8} остаток {7,6:0}: туда {8,5:0} м/с {9,4:0} сут, назад {10,5:0} м/с {11,4:0} сут",
                            target, up ? " взл" : "    ", down ? " пос" : "    ", air ? " аэро" : "     ", home ? " возв" : "     ",
                            mode, travel.Verdict, rest, there, flight / 21600.0, back, homeFlight / 21600.0));
                        if (mode == TravelMode.Economy)
                        {
                            before = flight;
                            cheapThere = there;
                            continue;
                        }
                        bool ok = there + back <= rest + 1.0 || travel.Verdict == TravelVerdict.TooFar;
                        if (!ok && bad == null)
                        {
                            bad = target + " " + bits + " " + mode;
                        }
                        inside &= ok;
                        shorter &= flight <= before * 1.0001;
                        if (mode == TravelMode.Fast && travel.Verdict == TravelVerdict.Chosen)
                        {
                            half &= there <= (home ? 0.5 * rest : cheapThere + 0.5 * (rest - cheapThere)) + 1.0;
                        }
                        // Без возврата в 12 600 м/с к Дюне быстрее выходит всегда.
                        some &= target != "duna" || home || travel.Verdict == TravelVerdict.Chosen && flight < 0.9 * before;
                        if (mode == TravelMode.Full && home && travel.Verdict == TravelVerdict.Chosen)
                        {
                            foreach (WindowLeg l in travel.Legs)
                            {
                                order &= !l.IsReturn || l.Window.Limit == 0.0;
                            }
                        }
                        foreach (WindowLeg l in travel.Legs)
                        {
                            airOnly &= l.Window.Limit == 0.0
                                || l.Window.LimitBy == (air && (l.IsReturn || target == "duna" || target == "ike" || target == "jool")
                                    ? WindowCost.Ejection : WindowCost.Total);
                        }
                    }
                }
            }
            True("дорога укладывается в остаток" + (bad != null ? " (не так: " + bad + ")" : ""), inside);
            True("«Премиум»: с возвратом туда не дороже половины, без него - середины", half);
            True("не дольше экономного", shorter);
            True("Дюна без возврата - быстрее при любых галочках", some);
            True("«На весь запас» с возвратом: обратно - дешёвым окном", order);
            True("аэроторможение у цели: предел меряет один разгон", airOnly);

            var poor = new TravelBudget();
            poor.Observe("p", 3000.0, "Kerbin", false, true);
            Route far = RouteFinder.Find(graph, new NodeId("kerbin", NodeKind.Surface), new NodeId("moho", NodeKind.Surface),
                new RouteOptions { Aerobraking = true });
            RouteTravel no = RouteTravel.Apply(far, graph, 0.0, economy, fast, poor, TravelMode.Fast, 0);
            double[] rates = DvMargin.Rates(no.Route, graph.Bodies);
            double needed = no.Route.Steps.Select((s, i) => s.DvMax * (1.0 + rates[i])).Sum();
            Near("не хватает: недостача = дорога с запасом на ошибки − запас", no.Shortage, needed - 3000.0, 0.5);

            Route moho = RouteFinder.Find(graph, new NodeId("kerbin", NodeKind.Surface), new NodeId("ike", NodeKind.Surface),
                new RouteOptions { Aerobraking = false });
            double[] ike = DvMargin.Rates(moho, graph.Bodies);
            var kinds = new System.Collections.Generic.List<string>();
            for (int i = 0; i < ike.Length; i++)
            {
                kinds.Add(moho.Steps[i].Kind + ":" + moho.Steps[i].BodyId + "=" + Math.Round(100.0 * ike[i]));
            }
            Console.WriteLine("    " + string.Join(" ", kinds.ToArray()));
            True("Кербин → Айк: взлёт и посадка 10 %, разгон от Кербина и захват у Дюны 20 %, к Айку 5 %",
                ike[0] == DvMargin.Surface && ike[ike.Length - 1] == DvMargin.Surface && ike.Contains(DvMargin.Planets)
                && ike.Contains(DvMargin.Local));
            Route mun = RouteFinder.Find(graph, new NodeId("kerbin", NodeKind.Low), new NodeId("mun", NodeKind.Low));
            True("Кербин → Муна: всё внутри системы, 5 %",
                DvMargin.Rates(mun, graph.Bodies).All(r => r == DvMargin.Local));
            True("  и маршрут экономный", no.Verdict == TravelVerdict.TooFar && no.Legs[0].Window.Limit == 0.0);

            FastLookup busy = (string a, string b, double from, LaunchWindow e, double limit, WindowCost by, out LaunchWindow w) =>
            {
                w = null;
                return false;
            };
            var rich = new TravelBudget();
            rich.Observe("r", 14000.0, "Kerbin", false, true);
            RouteTravel wait = RouteTravel.Apply(far, graph, 0.0, economy, busy, rich, TravelMode.Full, 0);
            True("быстрое окно ещё ищется - пока экономный маршрут", wait.Pending && wait.Legs[0].Window.Limit == 0.0);
            Console.WriteLine();
        }
    }
}
