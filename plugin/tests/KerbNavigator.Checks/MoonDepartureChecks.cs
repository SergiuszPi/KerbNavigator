using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Отлёт со спутника к другой планете (2026-11-04). Автор на орбите Айка нажал
    /// «Построить манёвр» к окну Дюна → Джул, а Kerb Maneuvers написал «Текущий аппарат
    /// должен быть на орбите тела Дюна», хотя цена строки уже считалась от орбиты Айка.
    /// <para>
    /// Орбиты - стоковые: планеты как в проверках окон, у спутников полуось, эксцентриситет и
    /// наклонение из <c>shared/vectors.json</c>; узел, аргумент перицентра и средняя
    /// аномалия - стоковые по памяти, в репозитории их нет: от них зависят даты, а цены
    /// почти нет. Стартовая орбита - круговая 0°, в 10 км над рельефом или атмосферой.
    /// «Сейчас» - со снимка автора, 13 600 940 с.
    /// </para>
    /// </summary>
    internal static partial class ManeuverChecks
    {
        private const double StockSunMu = 1.1723328e18;
        private const double StockNow = 13600940.0;

        private sealed class StockBody
        {
            public string Id;
            public double Mu;
            public double Sphere;
            public double Low;
            public KeplerOrbit Orbit;
            public StockBody Parent;
        }

        private static readonly Dictionary<string, double> MoonRadii = new Dictionary<string, double>
        {
            { "gilly", 13000 }, { "mun", 200000 }, { "minmus", 60000 }, { "ike", 130000 }, { "laythe", 500000 },
            { "vall", 300000 }, { "tylo", 600000 }, { "bop", 65000 }, { "pol", 44000 },
        };
        private static readonly Dictionary<string, StockBody> Stock = BuildStock();
        private static readonly Dictionary<string, LaunchWindow> StockWindows = new Dictionary<string, LaunchWindow>();

        private static Dictionary<string, StockBody> BuildStock()
        {
            var bodies = new Dictionary<string, StockBody>();
            Func<string, StockBody, double, double, double, double, double, double, double, double, double, StockBody> add =
                (id, parent, mu, sphere, low, sma, e, inc, lan, arg, m0) =>
                {
                    var body = new StockBody
                    {
                        Id = id, Mu = mu, Sphere = sphere, Low = low, Parent = parent,
                        Orbit = new KeplerOrbit
                        {
                            Mu = parent != null ? parent.Mu : StockSunMu, SemiMajorAxis = sma, Eccentricity = e,
                            Inclination = inc, Lan = lan, ArgumentOfPeriapsis = arg, MeanAnomalyAtEpoch = m0,
                        },
                    };
                    bodies[id] = body;
                    return body;
                };

            add("moho", null, 1.6860938e11, 9646663.0, 267000.0, 5263138304.0, 0.2, 7.0, 70.0, 15.0, 3.14);
            StockBody eve = add("eve", null, 8.1717302e12, 85109365.0, 800000.0, 9832684544.0, 0.01, 2.1, 15.0, 0.0, 3.14);
            StockBody kerbin = add("kerbin", null, 3.5316e12, 84159286.0, 680000.0, 13599840256.0, 0.0, 0.0, 0.0, 0.0, 3.14);
            StockBody duna = add("duna", null, 3.0136321e11, 47921949.0, 380000.0, 20726155264.0, 0.051, 0.06, 135.5, 0.0, 3.14);
            add("dres", null, 2.1484489e10, 32832840.0, 154000.0, 40839348203.0, 0.145, 5.0, 280.0, 90.0, 3.14);
            StockBody jool = add("jool", null, 2.82528e14, 2455985200.0, 6210000.0, 68773560320.0, 0.05, 1.304, 52.0, 0.0, 0.1);
            add("eeloo", null, 7.4410815e10, 119082940.0, 224000.0, 90118820000.0, 0.26, 6.15, 50.0, 260.0, 3.14);

            add("gilly", eve, 8289449.8, 126123.0, 29400.0, 31500000.0, 0.55, 12.0, 80.0, 10.0, 0.9);
            add("mun", kerbin, 6.5138398e10, 2429559.0, 217100.0, 12000000.0, 0.0, 0.0, 0.0, 0.0, 1.7);
            add("minmus", kerbin, 1.7658e9, 2247428.0, 75700.0, 47000000.0, 0.0, 6.0, 78.0, 38.0, 0.9);
            add("ike", duna, 1.8568369e10, 1049599.0, 154000.0, 3200000.0, 0.03, 0.2, 0.0, 0.0, 1.7);
            add("laythe", jool, 1.962e12, 3723646.0, 560000.0, 27184000.0, 0.0, 0.0, 0.0, 0.0, 3.14);
            add("vall", jool, 2.0748e11, 2406401.0, 318000.0, 43152000.0, 0.0, 0.0, 0.0, 0.0, 0.9);
            add("tylo", jool, 2.82528e12, 10856518.0, 621000.0, 68500000.0, 0.0, 0.025, 0.0, 0.0, 3.14);
            add("bop", jool, 2.4868349e9, 1221061.0, 97000.0, 128500000.0, 0.235, 15.0, 10.0, 25.0, 0.9);
            add("pol", jool, 7.2170208e8, 1042139.0, 59000.0, 179890000.0, 0.171, 4.25, 2.0, 15.0, 0.9);
            return bodies;
        }

        private static void CheckMoonDeparture()
        {
            Console.WriteLine("Отлёт со спутника:");
            CheckMoonApplies();
            CheckMoonTable();
            CheckMoonEverywhere();
            CheckMoonMoment();
            CheckMoonParking();
            CheckMoonOthers();
            CheckMoonCost();
            CheckMoonThroughPlanet();
            CheckMoonIntoSurface();
        }

        /// <summary>
        /// Импульс не уводит в сам спутник (2026-12-16). Муна → Дюна с обычной орбиты 217 км под наклоном 60-75°: один
        /// узел разгонялся вниз на сотни м/с, и путь уходил под поверхность, до 47 км. Прежняя запись «с настоящих орбит
        /// не идёт» держалась на касательном импульсе, а он бывает и не касательным.
        /// </summary>
        private static void CheckMoonIntoSurface()
        {
            const double munRadius = 200000.0;
            StockBody mun = Stock["mun"], duna = Stock["duna"];
            int total = 0, without = 0, hits = 0;
            double deepest = 0.0;
            for (int inclination = 40; inclination <= 80; inclination += 5)
            {
                for (int lan = 30; lan <= 90; lan += 5)
                {
                    MoonDepartureLeg leg = MoonLegFor(mun, duna, inclination, lan);
                    MoonDeparturePlan plan = PlanFor(mun, duna, leg);
                    total++;
                    if (plan == null)
                    {
                        without++;
                        continue;
                    }
                    Vec3 r, v;
                    leg.Parking(plan.BurnTime, out r, out v);
                    double periapsis;
                    if (SurfaceCheck.Hits(r, v + plan.DeltaV, mun.Mu, munRadius, out periapsis))
                    {
                        hits++;
                        deepest = Math.Max(deepest, munRadius - periapsis);
                    }
                }
            }
            True("Муна → Дюна под 40-80°: ни один узел не ведёт в Муну; ведут " + hits + " из " + total + ", глубже всего "
                + (deepest / 1000.0).ToString("F0") + " км", hits == 0);
            True("Муна → Дюна под 40-80°: план есть всегда, без плана " + without, without == 0);
        }

        /// <summary>
        /// Когда узел считается от спутника: тело аппарата - спутник той планеты, от
        /// которой идёт окно. У Муны с Минмусом окно своё, узел прежний. Спутник спутника
        /// (Tal вокруг Wal) к чужой планете - пока нет: уровней на один больше.
        /// </summary>
        private static void CheckMoonApplies()
        {
            var system = new Dictionary<string, LaunchBody>();
            Action<string, string> body = (id, parent) => system[id] = new LaunchBody { Id = id, ParentId = parent };
            body("sun", null);
            body("kerbin", "sun");
            body("mun", "kerbin");
            body("minmus", "kerbin");
            body("duna", "sun");
            body("ike", "duna");
            body("moho", "sun");
            body("urlum", "sun");
            body("wal", "urlum");
            body("tal", "wal");
            body("polta", "urlum");

            True("Айк → Мохо с орбиты Айка: от спутника",
                MoonDeparture.Applies(TransferRoute.Resolve(system, "ike", "moho"), "ike", "duna"));
            True("Айк → Муна: цель тоже спутник, окно Дюна → Кербин, от спутника",
                MoonDeparture.Applies(TransferRoute.Resolve(system, "ike", "mun"), "ike", "duna"));
            True("Дюна выбрана вручную, а аппарат на Айке: от спутника",
                MoonDeparture.Applies(TransferRoute.Resolve(system, "duna", "moho"), "ike", "duna"));
            True("Tal → Polta: окно Wal → Polta, Tal - спутник Wal, от спутника",
                MoonDeparture.Applies(TransferRoute.Resolve(system, "tal", "polta"), "tal", "wal"));
            True("Муна → Минмус: своё окно, обычный узел",
                !MoonDeparture.Applies(TransferRoute.Resolve(system, "mun", "minmus"), "mun", "kerbin"));
            True("Кербин → Мохо с орбиты Кербина: обычный узел",
                !MoonDeparture.Applies(TransferRoute.Resolve(system, "kerbin", "moho"), "kerbin", "sun"));
            True("Tal → Мохо: окно Урлума, а Tal - спутник спутника: нет",
                !MoonDeparture.Applies(TransferRoute.Resolve(system, "tal", "moho"), "tal", "wal"));
            True("Айк, а окно Кербин → Мохо: чужой спутник, нет",
                !MoonDeparture.Applies(TransferRoute.Resolve(system, "kerbin", "moho"), "ike", "duna"));
            True("Кербин → Муна: окна нет",
                !MoonDeparture.Applies(TransferRoute.Resolve(system, "kerbin", "mun"), "mun", "kerbin"));
            True("Маршрута нет", !MoonDeparture.Applies(null, "ike", "duna"));
        }

        /// <summary>
        /// Таблица предложения автору, числа - настоящий расчёт домена на этих орбитах. Сверено с
        /// черновым перебором всех витков аппарата тем же наведением: он находит дешевле не больше
        /// чем на 35 м/с (Лейт → Кербин), а чаще дороже: смотрит не все точки выхода.
        /// Первая версия перебора не проверяла перицентр и у Айка → Джула нашла 3 943 м/с: перицентр
        /// там был в 37 км от центра Дюны, под поверхностью (радиус 320 км). Настоящая цена - 4 079.
        /// Кто дешевле: у Лейта всегда один узел: он и так глубоко в поле Джула, спуск к перицентру
        /// дорог. У Гилли, кроме Кербина, два; у Муны и Айка при большой v∞ два, при малой один.
        /// Где разница меньше 10 м/с, вид не проверяется.
        /// </summary>
        private static void CheckMoonTable()
        {
            var rows = new[]
            {
                new { Moon = "ike", To = "moho", Two = (bool?)true, Cost = 5163.0 },
                new { Moon = "ike", To = "eve", Two = (bool?)true, Cost = 2875.0 },
                new { Moon = "ike", To = "kerbin", Two = (bool?)false, Cost = 1512.0 },
                new { Moon = "ike", To = "dres", Two = (bool?)null, Cost = 1528.0 },
                new { Moon = "ike", To = "jool", Two = (bool?)true, Cost = 4079.0 },
                new { Moon = "ike", To = "eeloo", Two = (bool?)true, Cost = 2572.0 },
                new { Moon = "gilly", To = "moho", Two = (bool?)true, Cost = 4007.0 },
                new { Moon = "gilly", To = "kerbin", Two = (bool?)false, Cost = 2415.0 },
                new { Moon = "gilly", To = "duna", Two = (bool?)true, Cost = 2564.0 },
                new { Moon = "gilly", To = "dres", Two = (bool?)true, Cost = 4013.0 },
                new { Moon = "gilly", To = "jool", Two = (bool?)true, Cost = 5011.0 },
                new { Moon = "gilly", To = "eeloo", Two = (bool?)true, Cost = 3685.0 },
                new { Moon = "mun", To = "moho", Two = (bool?)true, Cost = 4616.0 },
                new { Moon = "mun", To = "eve", Two = (bool?)false, Cost = 1925.0 },
                new { Moon = "mun", To = "duna", Two = (bool?)false, Cost = 1021.0 },
                new { Moon = "mun", To = "dres", Two = (bool?)true, Cost = 2455.0 },
                new { Moon = "mun", To = "jool", Two = (bool?)true, Cost = 4404.0 },
                new { Moon = "mun", To = "eeloo", Two = (bool?)true, Cost = 2956.0 },
                new { Moon = "laythe", To = "moho", Two = (bool?)false, Cost = 7584.0 },
                new { Moon = "laythe", To = "eve", Two = (bool?)false, Cost = 3617.0 },
                new { Moon = "laythe", To = "kerbin", Two = (bool?)false, Cost = 3322.0 },
                new { Moon = "laythe", To = "duna", Two = (bool?)false, Cost = 2635.0 },
                new { Moon = "laythe", To = "dres", Two = (bool?)false, Cost = 1729.0 },
                new { Moon = "laythe", To = "eeloo", Two = (bool?)false, Cost = 1208.0 },
            };

            foreach (var row in rows)
            {
                string name = row.Moon + " → " + row.To;
                StockBody moon = Stock[row.Moon];
                StockBody target = Stock[row.To];
                MoonDepartureLeg leg = MoonLegFor(moon, target, 0.0, 0.0);
                MoonDeparturePlan plan = PlanFor(moon, target, leg);
                if (plan == null)
                {
                    True(name + ": план есть", false);
                    continue;
                }
                Near(string.Format(CultureInfo.InvariantCulture, "{0}: {1} {2:0} + {3:0} м/с, торможение {4:0}, всего {5:0}",
                        name, plan.TwoNodes ? "два узла" : "один узел", plan.DeltaV.Length, plan.SecondDv, plan.CaptureDv, plan.Total),
                    plan.Total, row.Cost, 5.0);
                if (row.Two.HasValue)
                {
                    True("  " + (row.Two.Value ? "два узла дешевле" : "один узел дешевле"), plan.TwoNodes == row.Two.Value);
                }
                True("  наведён, путь попадает", plan.Aimed && Reached(moon, target, leg, plan));
                True("  узел не раньше срока, отлёт раньше прибытия",
                    plan.BurnTime >= StockNow + 600.0 - 1e-6 && plan.BurnTime < plan.Arrival);
            }
        }

        /// <summary>
        /// Остальные спутники стока ко всем шести планетам: план есть, наведён, путь попадает.
        /// Самые трудные - к Илу со спутников Джула: v∞ 627 м/с, из сферы Джула больше ста суток.
        /// </summary>
        private static void CheckMoonEverywhere()
        {
            int total = 0, reached = 0;
            string bad = null;
            foreach (StockBody moon in Stock.Values)
            {
                if (moon.Parent == null || moon.Id == "ike" || moon.Id == "gilly" || moon.Id == "mun" || moon.Id == "laythe")
                {
                    continue;
                }
                foreach (StockBody target in Stock.Values)
                {
                    if (target.Parent != null || target == moon.Parent)
                    {
                        continue;
                    }
                    total++;
                    MoonDepartureLeg leg = MoonLegFor(moon, target, 0.0, 0.0);
                    MoonDeparturePlan plan = PlanFor(moon, target, leg);
                    if (plan != null && plan.Aimed && Reached(moon, target, leg, plan))
                    {
                        reached++;
                    }
                    else
                    {
                        bad = bad ?? moon.Id + " → " + target.Id;
                    }
                }
            }
            Near("Минмус, Валл, Тило, Боп и Пол к 6 планетам: всего пар", total, 30.0, 0.5);
            Near("  у всех план наведён и попадает" + (bad != null ? " (не так у " + bad + ")" : ""), reached, total, 0.5);
        }

        /// <summary>
        /// Момент: нужное положение спутника - раз за его оборот. Вне момента цена выше, поэтому
        /// узел не ставится «сейчас»: у Муны → Дюны это 431 м/с против 980 на худшем месте
        /// оборота. Позже срока ничего не меняется, кроме даты: с «не раньше» на оборот позже
        /// узел на оборот позже, цена та же. «Не раньше» расчёт не нарушает.
        /// </summary>
        private static void CheckMoonMoment()
        {
            StockBody mun = Stock["mun"];
            StockBody duna = Stock["duna"];
            MoonDepartureLeg leg = MoonLegFor(mun, duna, 0.0, 0.0);
            double departure, arrival, closes;
            WindowOf(mun, duna, StockNow + 600.0, out departure, out arrival, out closes);
            EjectionTrouble trouble;
            MoonDeparturePlan plan = MoonDeparture.Plan(leg, departure, arrival, StockNow + 600.0, closes, out trouble);
            if (plan == null)
            {
                True("момент: план есть", false);
                return;
            }

            double period = mun.Orbit.Period;
            double later = plan.BurnTime + 0.25 * period;
            MoonDeparturePlan next = MoonDeparture.Plan(leg, departure, arrival, later, Math.Max(closes, later + 2.0 * period), out trouble);
            True("момент: узел не раньше срока", next != null && next.BurnTime >= later - 1e-6);
            True(string.Format(CultureInfo.InvariantCulture, "  тот же момент на следующем обороте: {0:0.0} ч после прежнего",
                    next != null ? (next.BurnTime - plan.BurnTime) / 3600.0 : double.NaN),
                next != null && Math.Abs(next.BurnTime - plan.BurnTime - period) < 0.15 * period);
            True("  и цена почти та же", next != null && Math.Abs(next.Departure - plan.Departure) < 60.0);

            // Окно закрывается раньше нужного места - один оборот всё равно есть: узел нужнее, чем край окна.
            double rushed = plan.BurnTime - 0.25 * period;
            MoonDeparturePlan early = MoonDeparture.Plan(leg, rushed, arrival, rushed, rushed + 0.1 * period, out trouble);
            True("  окно не закрывает нужное место на обороте",
                early != null && Math.Abs(early.BurnTime - plan.BurnTime) < 0.15 * period);
        }

        /// <summary>
        /// Плоскость: момент задан спутником, поэтому плоскость орбиты аппарата заодно не подобрать.
        /// Числа - по шести долготам узла: Муна → Дюна 431; 30° - до 651; 90° - до 911.
        /// Узел строится и попадает при любой из них.
        /// </summary>
        private static void CheckMoonParking()
        {
            StockBody mun = Stock["mun"];
            StockBody duna = Stock["duna"];
            double[] limits = { 440.0, 680.0, 950.0 };
            double[] inclinations = { 0.0, 30.0, 90.0 };
            for (int i = 0; i < inclinations.Length; i++)
            {
                double worst = 0.0;
                bool ok = true;
                for (int lan = 0; lan < 360; lan += 60)
                {
                    MoonDepartureLeg leg = MoonLegFor(mun, duna, inclinations[i], lan);
                    MoonDeparturePlan plan = PlanFor(mun, duna, leg);
                    if (plan == null || !plan.Aimed || !Reached(mun, duna, leg, plan))
                    {
                        ok = false;
                        continue;
                    }
                    worst = Math.Max(worst, plan.Departure);
                    if (inclinations[i] == 0.0)
                    {
                        break;
                    }
                }
                True(string.Format(CultureInfo.InvariantCulture, "Муна → Дюна с орбиты {0:0}°: узел попадает, разгоны до {1:0} м/с",
                    inclinations[i], worst), ok && worst <= limits[i]);
            }
        }

        /// <summary>
        /// Другие спутники планеты. У Лейта → Мохо самый дешёвый путь идёт через сферу Тило,
        /// на него расчёт не соглашается: берёт чистый и говорит, из-за кого. Своя проверка
        /// пути, мельче расчёта, подтверждает, что он чист. Чистого нет - план с пометкой,
        /// как у отлёта с планеты.
        /// </summary>
        private static void CheckMoonOthers()
        {
            StockBody laythe = Stock["laythe"];
            StockBody moho = Stock["moho"];
            MoonDepartureLeg leg = MoonLegFor(laythe, moho, 0.0, 0.0);
            MoonDeparturePlan plan = PlanFor(laythe, moho, leg);
            if (plan == null)
            {
                True("Лейт → Мохо: план есть", false);
                return;
            }
            True("Лейт → Мохо: путь чист, пометки нет", plan.Crossed == null);
            double gap = double.MaxValue;
            string closest = null;
            foreach (Satellite other in leg.Others)
            {
                double distance = PathGap(laythe, leg, plan, other) / other.Sphere;
                if (distance < gap)
                {
                    gap = distance;
                    closest = other.Id;
                }
            }
            True(string.Format(CultureInfo.InvariantCulture, "  своя проверка: {0} дальше всех сфер, ближе всего {1:0.00} сферы {2}",
                plan.TwoNodes ? "спуск" : "путь", gap, closest), gap >= 1.2);

            MoonDepartureLeg blocked = MoonLegFor(laythe, moho, 0.0, 0.0);
            blocked.Others = new[]
            {
                new Satellite { Id = "huge", Orbit = Stock["tylo"].Orbit.StateAt, Sphere = 3e9 },
            };
            MoonDeparturePlan marked = PlanFor(laythe, moho, blocked);
            True("чистого пути нет: план с пометкой спутника", marked != null && marked.Crossed == "huge");
        }

        /// <summary>
        /// План считается на странице: при смене орбиты и когда прошёл его момент. Вызовов игры
        /// в нём нет: вкладка берёт положение и скорость тел один раз, дальше - конические сечения.
        /// Поэтому под присмотром время, как у возврата к планете (37 мс), с запасом на другую машину.
        /// Самые долгие - Лейт и Тило: четыре других спутника и десятки оборотов до выхода из сферы Джула.
        /// </summary>
        private static void CheckMoonCost()
        {
            double worst = 0.0;
            string worstName = null;
            foreach (string pair in new[] { "ike moho", "gilly eeloo", "mun jool", "laythe eeloo", "tylo eeloo", "laythe kerbin" })
            {
                string[] names = pair.Split(' ');
                StockBody moon = Stock[names[0]];
                StockBody target = Stock[names[1]];
                MoonDepartureLeg leg = MoonLegFor(moon, target, 0.0, 0.0);
                double departure, arrival, closes;
                WindowOf(moon, target, StockNow + 600.0, out departure, out arrival, out closes);
                EjectionTrouble trouble;
                var watch = System.Diagnostics.Stopwatch.StartNew();
                MoonDeparture.Plan(leg, departure, arrival, StockNow + 600.0, closes, out trouble);
                watch.Stop();
                if (watch.Elapsed.TotalMilliseconds > worst)
                {
                    worst = watch.Elapsed.TotalMilliseconds;
                    worstName = pair;
                }
            }
            True(string.Format(CultureInfo.InvariantCulture, "расчёт: до {0:0} мс ({1})", worst, worstName), worst < 500.0);
        }

        /// <summary>
        /// Своё прослеживание пути, без домена: у спутника и у планеты - конические сечения до
        /// границ сфер, там прибавляются положение и скорость тела, дальше Солнце. В момент
        /// прибытия аппарат на прицельном расстоянии от центра цели: b = r_p·√(1 + 2μ/(r_p·v∞²)).
        /// Два узла - первый, затем то, что сделает второе нажатие кнопки: <see cref="Ejection.Aim"/>
        /// с вытянутой орбиты планеты, его импульс должен совпасть с обещанным.
        /// </summary>
        private static bool Reached(StockBody moon, StockBody target, MoonDepartureLeg leg, MoonDeparturePlan plan)
        {
            StockBody planet = moon.Parent;
            Vec3 r, v;
            leg.Parking(plan.BurnTime, out r, out v);
            v = v + plan.DeltaV;
            double out1 = Conic.TimeToRadius(r, v, moon.Mu, moon.Sphere);
            if (double.IsNaN(out1))
            {
                return false;
            }
            Vec3 rx, vx, mr, mv;
            Conic.Propagate(r, v, moon.Mu, out1, out rx, out vx);
            moon.Orbit.StateAt(plan.BurnTime + out1, out mr, out mv);
            Vec3 r2 = mr + rx, v2 = mv + vx;
            double t2 = plan.BurnTime + out1;

            if (plan.TwoNodes)
            {
                // Перицентр у планеты - на её низкой орбите, с запасом в 3 %.
                double periapsis = Conic.Periapsis(r2, v2, planet.Mu);
                if (Math.Abs(periapsis - planet.Low) > 0.03 * planet.Low)
                {
                    return false;
                }
                double alpha = 2.0 / r2.Length - Vec3.Dot(v2, v2) / planet.Mu;
                if (alpha <= 0.0)
                {
                    return false;
                }
                OrbitState fall = (double ut, out Vec3 p, out Vec3 q) => Conic.Propagate(r2, v2, planet.Mu, ut - t2, out p, out q);
                var second = new EjectionLeg
                {
                    Parking = fall,
                    ParkingPeriod = 2.0 * Math.PI / Math.Sqrt(planet.Mu * alpha * alpha * alpha),
                    FromMu = planet.Mu, FromSphere = planet.Sphere, From = planet.Orbit.StateAt,
                    To = target.Orbit.StateAt, ToMu = target.Mu, ToPeriapsis = target.Low, CenterMu = StockSunMu,
                };
                EjectionTrouble trouble;
                EjectionPlan aim = Ejection.Aim(second, plan.SecondAround, plan.Arrival, t2, out trouble);
                return aim != null && aim.Aimed && Math.Abs(aim.DeltaV.Length - plan.SecondDv) < 10.0
                       && Math.Abs(aim.BurnTime - plan.SecondTime) < 0.5 * second.ParkingPeriod;
            }

            double out2 = Conic.TimeToRadius(r2, v2, planet.Mu, planet.Sphere);
            if (double.IsNaN(out2) || t2 + out2 >= plan.Arrival)
            {
                return false;
            }
            Vec3 ry, vy, pr, pv, reach, speed, tp, tv;
            Conic.Propagate(r2, v2, planet.Mu, out2, out ry, out vy);
            planet.Orbit.StateAt(t2 + out2, out pr, out pv);
            Conic.Propagate(pr + ry, pv + vy, StockSunMu, plan.Arrival - t2 - out2, out reach, out speed);
            target.Orbit.StateAt(plan.Arrival, out tp, out tv);
            double rel = (speed - tv).Length;
            double b = target.Low * Math.Sqrt(1.0 + 2.0 * target.Mu / (target.Low * rel * rel));
            return Math.Abs((reach - tp).Length - b) <= Math.Max(1000.0, 0.05 * target.Low);
        }

        /// <summary>
        /// Путь одного узла не заходит ниже низкой орбиты планеты (2026-12-03). Обзор 2026-11-04 нашёл 4 плана из 378
        /// с Тайло: к Илу под 60°, 120°, 170° и к Мохо под 90° путь вокруг Джула шёл с перицентром 143-508 км при радиусе
        /// 6 000 км, то есть сквозь планету. `MoonDeparture` перицентр у планеты в одном узле не проверял.
        /// </summary>
        private static void CheckMoonThroughPlanet()
        {
            StockBody tylo = Stock["tylo"];
            var cases = new[]
            {
                new { To = "eeloo", Inclination = 60.0 }, new { To = "eeloo", Inclination = 120.0 },
                new { To = "eeloo", Inclination = 170.0 }, new { To = "moho", Inclination = 90.0 },
            };
            double lowest = double.MaxValue;
            string worst = null;
            foreach (var one in cases)
            {
                StockBody target = Stock[one.To];
                for (int lan = 0; lan < 360; lan += 30)
                {
                    MoonDepartureLeg leg = MoonLegFor(tylo, target, one.Inclination, lan);
                    MoonDeparturePlan plan = PlanFor(tylo, target, leg);
                    double periapsis = plan == null ? double.MaxValue : PlanetPeriapsis(tylo, leg, plan);
                    if (periapsis < lowest)
                    {
                        lowest = periapsis;
                        worst = "Тайло → " + one.To + " под " + one.Inclination + "°, узел " + lan + "°";
                    }
                }
            }
            True("Тайло к Илу и Мохо под 60-170°: путь одного узла не ниже низкой орбиты Джула; хуже всего "
                + worst + ", перицентр " + (lowest / 1000.0).ToString("F0") + " км",
                lowest >= Stock["jool"].Low);
        }

        /// <summary>Перицентр пути вокруг планеты после выхода из сферы спутника у одного узла, если путь к нему идёт; иначе бесконечность.</summary>
        private static double PlanetPeriapsis(StockBody moon, MoonDepartureLeg leg, MoonDeparturePlan plan)
        {
            if (plan.TwoNodes)
            {
                return double.MaxValue;
            }
            Vec3 r, v;
            leg.Parking(plan.BurnTime, out r, out v);
            v = v + plan.DeltaV;
            double out1 = Conic.TimeToRadius(r, v, moon.Mu, moon.Sphere);
            Vec3 rx, vx, mr, mv;
            Conic.Propagate(r, v, moon.Mu, out1, out rx, out vx);
            moon.Orbit.StateAt(plan.BurnTime + out1, out mr, out mv);
            Vec3 r2 = mr + rx, v2 = mv + vx;
            return Vec3.Dot(r2, v2) < 0.0 ? Conic.Periapsis(r2, v2, moon.Parent.Mu) : double.MaxValue;
        }

        /// <summary>Ближайшее расстояние пути после выхода из сферы спутника до <paramref name="other"/>: 4 000 точек до 250 млн км от планеты, м.</summary>
        private static double PathGap(StockBody moon, MoonDepartureLeg leg, MoonDeparturePlan plan, Satellite other)
        {
            Vec3 r, v;
            leg.Parking(plan.BurnTime, out r, out v);
            v = v + plan.DeltaV;
            double out1 = Conic.TimeToRadius(r, v, moon.Mu, moon.Sphere);
            Vec3 rx, vx, mr, mv;
            Conic.Propagate(r, v, moon.Mu, out1, out rx, out vx);
            moon.Orbit.StateAt(plan.BurnTime + out1, out mr, out mv);
            Vec3 r2 = mr + rx, v2 = mv + vx;
            double t2 = plan.BurnTime + out1;
            double length = plan.TwoNodes ? plan.SecondTime - t2 : Conic.TimeToRadius(r2, v2, moon.Parent.Mu, 2.5e8);
            double best = double.MaxValue;
            for (int k = 0; k <= 4000; k++)
            {
                double t = length * k / 4000.0;
                Vec3 p, q, s, w;
                Conic.Propagate(r2, v2, moon.Parent.Mu, t, out p, out q);
                other.Orbit(t2 + t, out s, out w);
                best = Math.Min(best, (p - s).Length);
            }
            return best;
        }

        private static MoonDepartureLeg MoonLegFor(StockBody moon, StockBody target, double inclination, double lan)
        {
            StockBody planet = moon.Parent;
            var parking = new KeplerOrbit { Mu = moon.Mu, SemiMajorAxis = moon.Low, Inclination = inclination, Lan = lan };
            var others = new List<Satellite>();
            foreach (StockBody other in Stock.Values)
            {
                if (other.Parent == planet && other != moon)
                {
                    others.Add(new Satellite { Id = other.Id, Orbit = other.Orbit.StateAt, Sphere = other.Sphere });
                }
            }
            return new MoonDepartureLeg
            {
                Parking = parking.StateAt, ParkingPeriod = parking.Period,
                MoonId = moon.Id, MoonMu = moon.Mu, MoonSphere = moon.Sphere, Moon = moon.Orbit.StateAt,
                MoonRadius = MoonRadii[moon.Id],
                PlanetMu = planet.Mu, PlanetSphere = planet.Sphere, PlanetLow = planet.Low, Planet = planet.Orbit.StateAt,
                To = target.Orbit.StateAt, ToMu = target.Mu, ToPeriapsis = target.Low, CenterMu = StockSunMu,
                Others = others.ToArray(),
            };
        }

        /// <summary>Окно планеты спутника и дата узла - как у <c>ManeuverBuilder.Build</c>: лучший момент, а прошёл - ближайший, прибытие по нему.</summary>
        private static void WindowOf(StockBody moon, StockBody target, double earliest, out double departure, out double arrival, out double closes)
        {
            StockBody planet = moon.Parent;
            var transfer = new TransferLeg
            {
                From = planet.Orbit, To = target.Orbit, FromMu = planet.Mu, FromParkingRadius = planet.Low,
                ToMu = target.Mu, ToParkingRadius = target.Low,
            };

            // Поиск окна - самое долгое в этих проверках, а у пары планет оно одно.
            LaunchWindow window;
            string key = planet.Id + ">" + target.Id;
            if (!StockWindows.TryGetValue(key, out window))
            {
                window = WindowFinder.Next(transfer, StockNow);
                StockWindows[key] = window;
            }
            departure = Math.Max(window.Departure, earliest);
            arrival = departure + (departure > window.Departure
                ? WindowFinder.FlightTimeAt(transfer, departure, WindowCost.Total)
                : window.FlightTime);
            closes = window.ClosesAt;
        }

        private static MoonDeparturePlan PlanFor(StockBody moon, StockBody target, MoonDepartureLeg leg)
        {
            double departure, arrival, closes;
            double earliest = StockNow + 600.0;
            WindowOf(moon, target, earliest, out departure, out arrival, out closes);
            EjectionTrouble trouble;
            return MoonDeparture.Plan(leg, departure, arrival, earliest, closes, out trouble);
        }
    }
}
