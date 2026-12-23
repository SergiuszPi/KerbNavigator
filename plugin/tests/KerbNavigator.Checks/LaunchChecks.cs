using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Проверки поиска пусковых окон: орбиты, задача Ламберта, окно, маршрут.
    /// Ожидаемые числа посчитаны руками и записаны в комментариях; для окна -
    /// классический перелёт Гомана Кербин → Дюна по круговым орбитам в одной
    /// плоскости, где ответ известен в замкнутом виде.
    /// </summary>
    internal static partial class LaunchChecks
    {
        /// <summary>μ звезды, стоковое значение игры.</summary>
        private const double SunMu = 1.1723328e18;
        private const double KerbinMu = 3.5316e12;
        private const double DunaMu = 3.0136321e11;
        private const double KerbinSma = 13599840256.0;
        private const double DunaSma = 20726155264.0;

        private static int _passed;
        private static int _failed;

        public static int Run()
        {
            Console.WriteLine("Проверки KerbNavigator.Domain.Launch");
            Console.WriteLine(new string('=', 70));

            CheckOrbit();
            CheckLambert();
            CheckWindow();
            CheckChoice();
            CheckRoute();
            CheckClock();
            CheckHomeWindows();
            CheckStock();
            CheckLongFlights();
            CheckFollowing();
            CheckEjection();
            CheckAim();
            CheckMoonToMoon();
            CheckLaunchBudget();
            CheckTravel();

            Console.WriteLine(new string('=', 70));
            Console.WriteLine(string.Format("Зелёных: {0}, красных: {1}", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        private static KeplerOrbit Circular(double sma)
        {
            // Средняя аномалия 3,14 на эпоху 0 - как у стоковых Кербина и Дюны.
            return new KeplerOrbit { Mu = SunMu, SemiMajorAxis = sma, MeanAnomalyAtEpoch = 3.14 };
        }

        private static void CheckOrbit()
        {
            Console.WriteLine("Орбита:");
            KeplerOrbit kerbin = Circular(KerbinSma);

            // T = 2π√(a³/μ): a³ = 2,51536736e30, /μ = 2,1456087e12, √ = 1,4647897e6,
            // ×2π = 9 203 545 с - вики KSP: «Sidereal orbital period 9 203 545 s».
            Near("период Кербина", kerbin.Period, 9203545.0, 5.0);

            Vec3 r, v;
            kerbin.StateAt(12345.0, out r, out v);
            // √(μ/a) = √8,6201954e7 = 9 284,50 м/с - вики: «Orbital velocity 9 285 m/s».
            Near("скорость на круговой орбите", v.Length, 9284.50, 0.05);
            Near("радиус круговой орбиты не меняется", r.Length, KerbinSma, 1.0);

            // Вытянутая орбита: в перицентре r = a(1 − e), скорость по vis-viva
            // √(μ(2/r − 1/a)). a = 1e10, e = 0,2: r = 8e9, v = √(1,1723328e18 ×
            // (2,5e-10 − 1e-10)) = √1,7584992e8 = 13 260,84 м/с.
            var ellipse = new KeplerOrbit { Mu = SunMu, SemiMajorAxis = 1e10, Eccentricity = 0.2 };
            ellipse.StateAt(0.0, out r, out v);
            Near("перицентр вытянутой орбиты", r.Length, 8e9, 1.0);
            Near("скорость в перицентре", v.Length, 13260.84, 0.05);
            Console.WriteLine();
        }

        private static void CheckLambert()
        {
            Console.WriteLine("Задача Ламберта:");

            // Две точки одной орбиты: решение обязано вернуть скорости самой
            // орбиты. Проверка без формул перелёта - только движение по Кеплеру.
            // Орбита наклонена и вытянута, как у Мохо.
            var orbit = new KeplerOrbit
            {
                Mu = SunMu, SemiMajorAxis = 5263138304.0, Eccentricity = 0.2,
                Inclination = 7.0, Lan = 70.0, ArgumentOfPeriapsis = 15.0, MeanAnomalyAtEpoch = 3.14,
            };
            foreach (double share in new[] { 0.15, 0.4, 0.7 })
            {
                double t1 = 1e6;
                double t2 = t1 + share * orbit.Period;
                Vec3 r1, p1, r2, p2, v1, v2;
                orbit.StateAt(t1, out r1, out p1);
                orbit.StateAt(t2, out r2, out p2);
                bool ok = Lambert.Solve(r1, r2, t2 - t1, SunMu, Vec3.Cross(r1, p1), out v1, out v2);
                True("решение есть, доля оборота " + share, ok);
                Near("скорость в начале совпадает с орбитой, доля " + share, (v1 - p1).Length, 0.0, 0.01);
                Near("скорость в конце совпадает с орбитой, доля " + share, (v2 - p2).Length, 0.0, 0.01);
            }

            Vec3 o1, o2;
            True("точно напротив - плоскость не определена, решения нет",
                !Lambert.Solve(new Vec3(1e10, 0, 0), new Vec3(-2e10, 0, 0), 1e7, SunMu, new Vec3(0, 0, 1),
                    out o1, out o2));
            Console.WriteLine();
        }

        /// <summary>Перелёт со стартовой орбиты 80 км вокруг Кербина на низкую орбиту Дюны (60 км).</summary>
        private static TransferLeg Leg(KeplerOrbit from, KeplerOrbit to)
        {
            return new TransferLeg
            {
                From = from, To = to,
                FromMu = KerbinMu, FromParkingRadius = 680000.0,
                ToMu = DunaMu, ToParkingRadius = 380000.0,
            };
        }

        /// <summary>Вторая строчка «дешевле»: есть ли в пределах года окно заметно дешевле ближайшего.</summary>
        private static void CheckChoice()
        {
            Console.WriteLine("Дешёвое окно в пределах года:");
            const double year = 9201600.0;

            // Придуманные окна: отлёт через 0,1, 0,4, 0,7 и 1,2 года; суммы - от ближайшего 2500.
            Func<double[], LaunchWindow[]> made = costs =>
            {
                var at = new[] { 0.1, 0.4, 0.7, 1.2 };
                var list = new LaunchWindow[costs.Length];
                for (int i = 0; i < costs.Length; i++)
                {
                    list[i] = new LaunchWindow { Departure = at[i] * year, DepartureDv = costs[i] };
                }
                return list;
            };
            Same("выгода 299 м/с - мало", WindowChoice.Cheaper(made(new[] { 2500.0, 2201.0 }), 0.0, year), -1);
            Same("выгода 300 м/с - показывать", WindowChoice.Cheaper(made(new[] { 2500.0, 2200.0 }), 0.0, year), 1);
            Same("из нескольких - самое дешёвое", WindowChoice.Cheaper(made(new[] { 2500.0, 2100.0, 1900.0 }), 0.0, year), 2);
            Same("из равных - раннее", WindowChoice.Cheaper(made(new[] { 2500.0, 2100.0, 2100.0 }), 0.0, year), 1);
            Same("дальше года не берётся",
                WindowChoice.Cheaper(made(new[] { 2500.0, 2450.0, 2400.0, 1000.0 }), 0.0, year), -1);
            Same("год считается от «сейчас»",
                WindowChoice.Cheaper(made(new[] { 2500.0, 2450.0, 2400.0, 1000.0 }), 0.3 * year, year), 3);
            Same("окон нет", WindowChoice.Cheaper(new LaunchWindow[0], 0.0, year), -1);
            var byAir = made(new[] { 2500.0, 2400.0 });
            byAir[0].ArrivalDv = 3000.0;
            Same("выгода только в торможении - считается", WindowChoice.Cheaper(byAir, 0.0, year), 1);
            Same("тормозит атмосфера - сравнивается разгон", WindowChoice.Cheaper(byAir, 0.0, year, true), -1);

            // Настоящие пять окон к наклонённой и вытянутой цели.
            var moho = new KeplerOrbit
            {
                Mu = SunMu, SemiMajorAxis = 5263138304.0, Eccentricity = 0.2,
                Inclination = 7.0, Lan = 70.0, ArgumentOfPeriapsis = 15.0, MeanAnomalyAtEpoch = 3.14,
            };
            TransferLeg leg = Leg(Circular(KerbinSma), moho);
            var series = new List<LaunchWindow>();
            double after = 0.0;
            for (int i = 0; i < 5; i++)
            {
                LaunchWindow next = WindowFinder.Later(leg, 0.0, after, WindowCost.Total);
                if (next == null)
                {
                    break;
                }
                series.Add(next);
                after = WindowFinder.After(next);
            }
            Same("к Мохо окон пять", series.Count, 5);
            bool ordered = true, fresh = true;
            for (int i = 0; i < series.Count; i++)
            {
                ordered &= i == 0 || series[i].Departure > series[i - 1].Departure;
                fresh &= !LaunchClock.Stale(series[i], 0.0);
            }
            True("идут по порядку", ordered);
            True("дальние не считаются устаревшими", fresh);
            Console.WriteLine();
        }

        private static void CheckWindow()
        {
            Console.WriteLine("Окно Кербин → Дюна (круговые орбиты в одной плоскости):");
            KeplerOrbit kerbin = Circular(KerbinSma);
            KeplerOrbit duna = Circular(DunaSma);

            // Руками, перелёт Гомана: aₜ = (13,600 + 20,726)/2 = 17,163 Гм;
            // Tₕ = π√(aₜ³/μ) = π × 2,0766545e6 = 6,5240e6 с. Период Дюны
            // 2π√(a³/μ) = 17,315503e6 с. Фазовый угол φ = 180° − 360°·Tₕ/T₂ =
            // 180 − 135,64 = 44,36°.
            LaunchWindow window = WindowFinder.Next(Leg(kerbin, duna), 0.0);
            True("окно найдено", window != null);
            if (window == null)
            {
                return;
            }

            Near("фазовый угол при отлёте, °", Phase(kerbin, duna, window.Departure), 44.36, 1.5);
            Near("время в пути, с", window.FlightTime, 6.5240e6, 0.03 * 6.5240e6);

            // v∞ отлёта: √(μ(2/r₁ − 1/aₜ)) − √(μ/r₁) = 10 202,83 − 9 284,50 = 918,33 м/с.
            // Разгон с 80 км (r = 680 км): √(918,33² + 2μ/r) − √(μ/r) =
            // √(843 330 + 10 387 059) − 2 278,93 = 3 351,18 − 2 278,93 = 1 072,25 м/с
            // (карта Δv сообщества: с низкой орбиты к Дюне - 1 080).
            Near("разгон с 80 км, м/с", window.DepartureDv, 1072.25, 0.015 * 1072.25);
            // v∞ прибытия: √(μ/r₂) − √(μ(2/r₂ − 1/aₜ)) = 7 520,83 − 6 694,75 = 826,08 м/с.
            // Торможение на 60 км над Дюной (r = 380 км, μ = 3,0136321e11):
            // √(682 408 + 1 586 122) − √793 061 = 1 506,16 − 890,54 = 615,62 м/с.
            Near("торможение у Дюны, м/с", window.ArrivalDv, 615.62, 0.015 * 615.62);
            Near("в одной плоскости поворачивать нечего, °", window.EjectionInclination, 0.0, 0.5);

            // В момент 0 обе на 3,14 рад - фаза ноль. Синодический период
            // 1/(1/9,2035452e6 − 1/17,3155027e6) = 1,96455e7 с; до фазы 44,36°
            // Кербину надо обогнать Дюну на 315,64°: 0,87678 × S = 1,7225e7 с.
            const double synodic = 1.96455e7;
            Near("дата ближайшего окна, с", window.Departure, 1.7225e7, 0.02 * synodic);
            True("окно открывается раньше лучшей даты и закрывается позже",
                window.OpensAt < window.Departure && window.Departure < window.ClosesAt);

            // Сразу после лучшей даты окно ещё открыто и то же самое.
            double after = window.Departure + 0.25 * (window.ClosesAt - window.Departure);
            LaunchWindow still = WindowFinder.Next(Leg(kerbin, duna), after);
            True("после лучшей даты окно ещё открыто", still != null && still.IsOpen(after));
            Near("и это то же окно, с", still != null ? still.Departure : 0.0, window.Departure, 0.01 * synodic);

            // Окно закрылось - следующее ровно через синодический период.
            double closed = window.ClosesAt + 0.001 * synodic;
            LaunchWindow next = WindowFinder.Next(Leg(kerbin, duna), closed);
            True("после закрытия - не открыто", next != null && !next.IsOpen(closed));
            Near("следующее - через синодический период, с",
                next != null ? next.Departure - window.Departure : 0.0, synodic, 0.02 * synodic);

            Console.WriteLine("Разгон со стартовой орбиты 0°:");
            double inclination;
            Near("направление в плоскости экватора - обычный разгон, м/с",
                WindowFinder.EjectionBurn(918.33, 0.0, KerbinMu, 680000.0, out inclination),
                WindowFinder.LowOrbitBurn(918.33, KerbinMu, 680000.0), 0.01);

            // v∞ = 1000, δ = 10°, r = 680 км: v_c = 2 278,93; v_p = √(1e6 + 10 387 059) =
            // 3 374,47; e = 1 + r·v∞²/μ = 1,192547; sin θ∞ = √(1 − 1/e²) = 0,544836;
            // sin i = sin 10° / 0,544836 = 0,318715, i = 18,585°;
            // Δv = √(v_c² + v_p² − 2·v_c·v_p·cos i) = √2 002 165 = 1 414,98 м/с -
            // против 1 095,54 в плоскости.
            Near("склонение 10° - поворот и разгон одним импульсом, м/с",
                WindowFinder.EjectionBurn(1000.0, 10.0 * Math.PI / 180.0, KerbinMu, 680000.0, out inclination),
                1414.98, 0.5);
            Near("наклон гиперболы, °", inclination, 18.585, 0.01);

            // Наклонённая и вытянутая цель - окно есть, и поворот плоскости в цене.
            var moho = new KeplerOrbit
            {
                Mu = SunMu, SemiMajorAxis = 5263138304.0, Eccentricity = 0.2,
                Inclination = 7.0, Lan = 70.0, ArgumentOfPeriapsis = 15.0, MeanAnomalyAtEpoch = 3.14,
            };
            LaunchWindow toMoho = WindowFinder.Next(Leg(kerbin, moho), 0.0);
            True("к Мохо окно найдено, цена конечна", toMoho != null && toMoho.Cost < 2e4);
            Console.WriteLine();
        }

        /// <summary>Угол цели относительно отправления в момент t, −180…180°, по ходу движения.</summary>
        private static double Phase(KeplerOrbit from, KeplerOrbit to, double t)
        {
            Vec3 r1, v1, r2, v2;
            from.StateAt(t, out r1, out v1);
            to.StateAt(t, out r2, out v2);
            double a = Math.Atan2(r2.Y, r2.X) - Math.Atan2(r1.Y, r1.X);
            a = Math.IEEERemainder(a, 2.0 * Math.PI);
            return a * 180.0 / Math.PI;
        }

        private static void CheckRoute()
        {
            Console.WriteLine("Маршрут окна:");
            var bodies = new Dictionary<string, LaunchBody>();
            foreach (var pair in new[]
            {
                new[] { "Sun", null }, new[] { "Kerbin", "Sun" }, new[] { "Mun", "Kerbin" },
                new[] { "Minmus", "Kerbin" }, new[] { "Duna", "Sun" }, new[] { "Ike", "Duna" },
            })
            {
                bodies[pair[0]] = new LaunchBody { Id = pair[0], ParentId = pair[1] };
            }

            Same("Кербин → Дюна", Describe(TransferRoute.Resolve(bodies, "Kerbin", "Duna")), "Transfer Kerbin→Duna @Sun");
            Same("Муна → Айк - окно Кербин → Дюна", Describe(TransferRoute.Resolve(bodies, "Mun", "Ike")),
                "Transfer Kerbin→Duna @Sun");
            Same("Муна → Минмус - вокруг Кербина", Describe(TransferRoute.Resolve(bodies, "Mun", "Minmus")),
                "Transfer Mun→Minmus @Kerbin");
            Same("Кербин → Муна - окно не нужно", TransferRoute.Resolve(bodies, "Kerbin", "Mun").Kind, RouteKind.Nested);
            Same("Айк → звезда - окно не нужно", TransferRoute.Resolve(bodies, "Ike", "Sun").Kind, RouteKind.Nested);
            Same("Кербин → Кербин", TransferRoute.Resolve(bodies, "Kerbin", "Kerbin").Kind, RouteKind.Same);
            Same("чужое тело", TransferRoute.Resolve(bodies, "Kerbin", "Gael").Kind, RouteKind.Unknown);

            // Соседи - по удалению от общего центра, без самого тела и без чужих спутников.
            var system = new Dictionary<string, LaunchBody>();
            foreach (var row in new[]
            {
                new object[] { "Sun", null, 0.0 }, new object[] { "Moho", "Sun", 5.26e9 },
                new object[] { "Duna", "Sun", 2.07e10 }, new object[] { "Kerbin", "Sun", 1.36e10 },
                new object[] { "Mun", "Kerbin", 1.2e7 }, new object[] { "Minmus", "Kerbin", 4.7e7 },
            })
            {
                var id = (string)row[0];
                var parent = (string)row[1];
                system[id] = new LaunchBody
                {
                    Id = id, ParentId = parent,
                    Orbit = parent == null ? null : new KeplerOrbit { Mu = SunMu, SemiMajorAxis = (double)row[2] },
                };
            }
            Same("соседи Кербина", string.Join(",", TransferRoute.Neighbours(system, "Kerbin").ToArray()), "Moho,Duna");
            Same("соседи Муны", string.Join(",", TransferRoute.Neighbours(system, "Mun").ToArray()), "Minmus");
            Same("у светила соседей нет", TransferRoute.Neighbours(system, "Sun").Count, 0);
            CheckListTargets(system);
            Console.WriteLine();
        }

        /// <summary>
        /// Строки списка вкладки (2026-11-04). Автор на Айке: «нету окон… наверное
        /// окна главного тела системы». Соседей у Айка и Гилли нет, и список был
        /// пуст. Спутник летит вместе с планетой, поэтому за своими соседями идут
        /// соседи планеты; окно каждой такой строки задаёт планета.
        /// </summary>
        private static void CheckListTargets(Dictionary<string, LaunchBody> system)
        {
            system["Ike"] = new LaunchBody
            {
                Id = "Ike", ParentId = "Duna", Orbit = new KeplerOrbit { Mu = DunaMu, SemiMajorAxis = 3.2e6 },
            };
            system["Moonlet"] = new LaunchBody
            {
                Id = "Moonlet", ParentId = "Mun", Orbit = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = 1e6 },
            };

            Same("список Айка: соседей нет - окна Дюны", Targets(system, "Ike"), "Moho,Kerbin");
            Same("  окно Айк → Мохо - как у Дюны", Describe(TransferRoute.Resolve(system, "Ike", "Moho")),
                "Transfer Duna→Moho @Sun");
            Same("  окно Айк → Кербин - как у Дюны", Describe(TransferRoute.Resolve(system, "Ike", "Kerbin")),
                "Transfer Duna→Kerbin @Sun");
            Same("список Муны: сосед остаётся первым, за ним окна Кербина", Targets(system, "Mun"), "Minmus,Moho,Duna");
            Same("  окно Муна → Минмус - своё", Describe(TransferRoute.Resolve(system, "Mun", "Minmus")),
                "Transfer Mun→Minmus @Kerbin");
            Same("список планеты - как прежде, только соседи", Targets(system, "Kerbin"), "Moho,Duna");
            Same("спутник спутника: соседи снизу вверх", Targets(system, "Moonlet"), "Minmus,Moho,Duna");
            Same("у светила строк нет", Targets(system, "Sun"), string.Empty);
            Same("чужое тело - строк нет", Targets(system, "Gael"), string.Empty);
            Same("тело не выбрано - строк нет", Targets(system, null), string.Empty);

            var lonely = new Dictionary<string, LaunchBody>
            {
                { "Sun", new LaunchBody { Id = "Sun" } },
                { "Home", new LaunchBody { Id = "Home", ParentId = "Sun", Orbit = new KeplerOrbit { Mu = SunMu, SemiMajorAxis = 1e10 } } },
                { "Moon", new LaunchBody { Id = "Moon", ParentId = "Home", Orbit = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = 1e7 } } },
            };
            Same("одна планета с одним спутником - строк нет, остаётся пометка", Targets(lonely, "Moon"), string.Empty);

            var looped = new Dictionary<string, LaunchBody>
            {
                { "A", new LaunchBody { Id = "A", ParentId = "B", Orbit = new KeplerOrbit { Mu = SunMu, SemiMajorAxis = 1e10 } } },
                { "B", new LaunchBody { Id = "B", ParentId = "A", Orbit = new KeplerOrbit { Mu = SunMu, SemiMajorAxis = 2e10 } } },
            };
            Same("замкнутый родитель: поиск кончается", Targets(looped, "A"), string.Empty);
        }

        private static string Targets(Dictionary<string, LaunchBody> system, string origin)
        {
            return string.Join(",", TransferRoute.ListTargets(system, origin).ToArray());
        }

        private static void CheckClock()
        {
            Console.WriteLine("Обратный отсчёт и даты (кербинский календарь: сутки 6 ч, год 426 суток):");
            const double day = 21600.0;

            // 47 суток × 21 600 + 3 ч 12 мин 45 с = 1 015 200 + 11 565 = 1 026 765 с.
            Same("сутки и часы", LaunchClock.Countdown(1026765.0, day, "d", " "), "47 d 03:12:45");
            Same("меньше суток - только часы", LaunchClock.Countdown(11565.4, day, "d", " "), "03:12:45");
            Same("по-японски - слитно", LaunchClock.Countdown(1026765.0, day, "日", ""), "47日 03:12:45");
            Same("прошедшее - ноль", LaunchClock.Countdown(-5.0, day, "d", " "), "00:00:00");
            // Земной календарь: сутки 24 ч, и часов в отсчёте бывает до 23.
            Same("земные сутки", LaunchClock.Countdown(86400.0 + 20.0 * 3600.0, 86400.0, "d", " "), "1 d 20:00:00");

            // Строка открытого окна в списке: до лучшего - без секунд, остаток -
            // целыми сутками вниз, меньше суток - часами и минутами.
            Same("без секунд", LaunchClock.Countdown(1026765.0, day, "d", " ", false), "47 d 03:12");
            Same("без секунд, меньше суток", LaunchClock.Countdown(11565.4, day, "d", " ", false), "03:12");
            Same("остаток - сутки вниз", LaunchClock.Left(289.0 * day + 21000.0, day, "д", " "), "289 д");
            Same("остаток слитно", LaunchClock.Left(3.0 * day, day, "日", ""), "3日");
            Same("остаток меньше суток", LaunchClock.Left(18720.0, day, "d", " "), "05:12");

            // 9 201 600 × 2 + 235 × 21 600 + 3 ч 7 мин = 18 403 200 + 5 076 000 + 11 220 =
            // 23 490 420 с - год 3, день 236, 03:07.
            GameDate date = LaunchClock.Date(23490420.0, new GameCalendar { Day = day, Year = 9201600.0 });
            Same("дата: год", date.Year, 3L);
            Same("дата: день", date.Day, 236L);
            Same("дата: время", date.Hour * 100 + date.Minute, 307);
            GameDate start = LaunchClock.Date(0.0, GameCalendar.Kerbin);
            Same("начало игры - год 1, день 1", start.Year * 1000 + start.Day, 1001L);

            var window = new LaunchWindow { OpensAt = 100.0, Departure = 200.0, ClosesAt = 300.0, ComputedAt = 50.0 };
            Same("до окна", LaunchClock.Phase(window, 99.0), WindowPhase.Waiting);
            Same("открыто, лучшее впереди", LaunchClock.Phase(window, 150.0), WindowPhase.Open);
            Same("лучшее прошло, ещё открыто", LaunchClock.Phase(window, 250.0), WindowPhase.PastBest);
            Same("закрылось", LaunchClock.Phase(window, 301.0), WindowPhase.Closed);
            True("закрытое - искать заново", LaunchClock.Stale(window, 301.0));
            True("время назад - искать заново", LaunchClock.Stale(window, 40.0));
            True("открытое - не трогать", !LaunchClock.Stale(window, 250.0));
            Near("ждать до лучшего момента", LaunchClock.Wait(window, 150.0), 50.0, 1e-9);
            Near("после лучшего - ждать нечего", LaunchClock.Wait(window, 250.0), 0.0, 1e-9);

            // Заголовок (2026-11-01): лучший момент ближе к «сейчас» в любую
            // сторону, с точностью до суток; в пределах суток - кто закроется
            // раньше. Как у автора: Ева - лучший момент через 29 суток, окно
            // открыто ещё 69; Сарнус - открыт ещё 57, лучший момент прошёл.
            double kerbinDay = GameCalendar.Kerbin.Day;
            double at = 1000.0 * kerbinDay;
            var eve = new LaunchWindow
            {
                OpensAt = at - 5.0 * kerbinDay, Departure = at + 29.1 * kerbinDay, ClosesAt = at + 69.0 * kerbinDay,
            };
            var sarnus = new LaunchWindow
            {
                OpensAt = at - 60.0 * kerbinDay, Departure = at - 40.0 * kerbinDay, ClosesAt = at + 57.0 * kerbinDay,
            };
            var neidon = new LaunchWindow
            {
                OpensAt = at - 50.0 * kerbinDay, Departure = at - 29.5 * kerbinDay, ClosesAt = at + 49.0 * kerbinDay,
            };
            var jool = new LaunchWindow
            {
                OpensAt = at + 100.0 * kerbinDay, Departure = at + 121.0 * kerbinDay, ClosesAt = at + 150.0 * kerbinDay,
            };
            var duna = new LaunchWindow
            {
                OpensAt = at + 2.0 * kerbinDay, Departure = at + 10.0 * kerbinDay, ClosesAt = at + 40.0 * kerbinDay,
            };
            True("заголовок: лучший момент через 29 суток - раньше прошедшего 40 суток назад",
                LaunchClock.HeaderFirst(eve, sarnus, at, kerbinDay) && !LaunchClock.HeaderFirst(sarnus, eve, at, kerbinDay));
            True("  - прошедший 40 суток назад - раньше того, что через 121",
                LaunchClock.HeaderFirst(sarnus, jool, at, kerbinDay));
            True("  - в пределах суток (29,5 назад и 29,1 вперёд) - кто закроется раньше",
                LaunchClock.HeaderFirst(neidon, eve, at, kerbinDay) && !LaunchClock.HeaderFirst(eve, neidon, at, kerbinDay));

            // Открытое - раньше любого неоткрытого (2026-11-04, автор: «в первую
            // очередь об уже открытом ближайшем окне, а потом уже работал существующий
            // порядок»). До этого здесь было наоборот: Дюна с лучшим моментом через 10
            // суток шла раньше Сарнуса, открытого прямо сейчас.
            True("  - открытое с лучшим моментом 40 суток назад - раньше неоткрытого, через 10",
                LaunchClock.HeaderFirst(sarnus, duna, at, kerbinDay) && !LaunchClock.HeaderFirst(duna, sarnus, at, kerbinDay));
            CheckHeaderSnapshot(at, kerbinDay);
            Console.WriteLine();
        }

        /// <summary>
        /// Снимок автора 2026-11-04, старт с Кербина. Заголовок был «Мохо через 40 д
        /// 05:41:43», а строка Джула - «лучш. окно 47 д 03:49 · открыто · ещё 114 д»:
        /// единственное открытое окно проигрывало по близости лучшего момента.
        /// Девять строк снимка, отсчёты - как на нём; когда окна открываются, снимок
        /// не показывает, поэтому у закрытых - половина срока до лучшего момента.
        /// </summary>
        private static void CheckHeaderSnapshot(double now, double day)
        {
            var moho = Waiting(now, day, 40, 5, 41, 43);
            var list = new[]
            {
                new KeyValuePair<string, LaunchWindow>("Мохо", moho),
                new KeyValuePair<string, LaunchWindow>("Ева", Waiting(now, day, 623, 3, 1, 29)),
                new KeyValuePair<string, LaunchWindow>("Дюна", Waiting(now, day, 532, 3, 21, 35)),
                new KeyValuePair<string, LaunchWindow>("Дрес", Waiting(now, day, 342, 0, 20, 33)),
                new KeyValuePair<string, LaunchWindow>("Джул", new LaunchWindow
                {
                    OpensAt = now - day, Departure = now + After(day, 47, 3, 49, 0), ClosesAt = now + 114.0 * day,
                }),
                new KeyValuePair<string, LaunchWindow>("Сарнус", Waiting(now, day, 392, 1, 53, 43)),
                new KeyValuePair<string, LaunchWindow>("Урлум", Waiting(now, day, 338, 3, 58, 33)),
                new KeyValuePair<string, LaunchWindow>("Нейдон", Waiting(now, day, 334, 3, 22, 21)),
                new KeyValuePair<string, LaunchWindow>("Плоцк", Waiting(now, day, 313, 2, 57, 38)),
            };
            Same("заголовок снимка: открытый Джул, а не Мохо", HeaderOf(list, now, day), "Джул");
            True("  - ближе Мохо, но неоткрытое, - позже",
                !LaunchClock.HeaderFirst(moho, list[4].Value, now, day));

            // Ни одного открытого - порядок прежний: лучший момент ближе к «сейчас»;
            // в пределах одних суток - кто закроется раньше.
            var closed = new List<KeyValuePair<string, LaunchWindow>>(list);
            closed.RemoveAt(4);
            Same("ни одного открытого - ближайший лучший момент", HeaderOf(closed.ToArray(), now, day), "Мохо");
            var soon = new LaunchWindow
            {
                OpensAt = now + 5.0 * day, Departure = now + 10.2 * day, ClosesAt = now + 60.0 * day,
            };
            var sooner = new LaunchWindow
            {
                OpensAt = now + 6.0 * day, Departure = now + 10.7 * day, ClosesAt = now + 20.0 * day,
            };
            Same("  - в пределах суток - кто закроется раньше", HeaderOf(new[]
            {
                new KeyValuePair<string, LaunchWindow>("Первое", soon),
                new KeyValuePair<string, LaunchWindow>("Второе", sooner),
            }, now, day), "Второе");

            // Два открытых - та же мера: лучший момент ближе к «сейчас», прошёл он
            // или впереди. Мера не «кто закроется раньше»: так автор не просил.
            var ahead = new LaunchWindow
            {
                OpensAt = now - day, Departure = now + 29.0 * day, ClosesAt = now + 100.0 * day,
            };
            var passed = new LaunchWindow
            {
                OpensAt = now - 60.0 * day, Departure = now - 40.0 * day, ClosesAt = now + 50.0 * day,
            };
            Same("два открытых - лучший момент ближе, хотя закроется позже", HeaderOf(new[]
            {
                new KeyValuePair<string, LaunchWindow>("Прошло", passed),
                new KeyValuePair<string, LaunchWindow>("Впереди", ahead),
            }, now, day), "Впереди");
            var pastNear = new LaunchWindow
            {
                OpensAt = now - 60.0 * day, Departure = now - 29.5 * day, ClosesAt = now + 40.0 * day,
            };
            Same("  - в пределах суток - кто закроется раньше", HeaderOf(new[]
            {
                new KeyValuePair<string, LaunchWindow>("Впереди", ahead),
                new KeyValuePair<string, LaunchWindow>("Прошло", pastNear),
            }, now, day), "Прошло");
            True("  - граница: открывается ровно сейчас - уже открытое",
                LaunchClock.HeaderFirst(new LaunchWindow { OpensAt = now, Departure = now + 90.0 * day, ClosesAt = now + 200.0 * day },
                    moho, now, day));
        }

        /// <summary>Заголовок среди строк: проход домена, тот же, что у вкладки.</summary>
        private static string HeaderOf(KeyValuePair<string, LaunchWindow>[] rows, double now, double day)
        {
            var windows = new List<LaunchWindow>();
            foreach (KeyValuePair<string, LaunchWindow> row in rows)
            {
                windows.Add(row.Value);
            }
            int first = LaunchClock.HeaderRow(windows, now, day);
            return first >= 0 ? rows[first].Key : null;
        }

        private static LaunchWindow Waiting(double now, double day, int days, int hours, int minutes, int seconds)
        {
            double wait = After(day, days, hours, minutes, seconds);
            return new LaunchWindow { OpensAt = now + wait / 2.0, Departure = now + wait, ClosesAt = now + 2.0 * wait };
        }

        private static double After(double day, int days, int hours, int minutes, int seconds)
        {
            return days * day + hours * 3600.0 + minutes * 60.0 + seconds;
        }

        /// <summary>
        /// Стоковая система - элементы орбит из вики KSP (большая полуось,
        /// эксцентриситет, наклонение, узел, перицентр, M₀ на эпоху 0). Цифры
        /// сверяются с известными: первое окно на Дюну - год 1, день ~236
        /// (руками: в момент 0 Дюна впереди на 135,5°, нужно 44,4°; Кербин
        /// нагоняет по 1,8325e-5 °/с - 91,1° за 4,97e6 с, день 231); разгон к Дюне -
        /// с картой Δv сообщества (1 080). Ева и Джул - ниже, со своими расчётами.
        /// </summary>
        private static void CheckStock()
        {
            Console.WriteLine("Стоковая система, окна с Кербина (80 км):");
            KeplerOrbit kerbin = Stock(13599840256.0, 0.0, 0.0, 0.0, 0.0, 3.14);
            var targets = new[]
            {
                new { Name = "Moho", Orbit = Stock(5263138304.0, 0.2, 7.0, 70.0, 15.0, 3.14), Mu = 1.6860938e11, R = 267000.0 },
                new { Name = "Eve", Orbit = Stock(9832684544.0, 0.01, 2.1, 15.0, 0.0, 3.14), Mu = 8.1717302e12, R = 800000.0 },
                new { Name = "Duna", Orbit = Stock(20726155264.0, 0.051, 0.06, 135.5, 0.0, 3.14), Mu = DunaMu, R = 380000.0 },
                new { Name = "Dres", Orbit = Stock(40839348203.0, 0.145, 5.0, 280.0, 90.0, 3.14), Mu = 2.1484489e10, R = 154000.0 },
                new { Name = "Jool", Orbit = Stock(68773560320.0, 0.05, 1.304, 52.0, 0.0, 0.1), Mu = 2.82528e14, R = 6210000.0 },
                new { Name = "Eeloo", Orbit = Stock(90118820000.0, 0.26, 6.15, 50.0, 260.0, 3.14), Mu = 7.4410815e10, R = 224000.0 },
            };

            var found = new Dictionary<string, LaunchWindow>();
            foreach (var t in targets)
            {
                var leg = new TransferLeg
                {
                    From = kerbin, To = t.Orbit,
                    FromMu = KerbinMu, FromParkingRadius = 680000.0,
                    ToMu = t.Mu, ToParkingRadius = t.R,
                };
                var watch = System.Diagnostics.Stopwatch.StartNew();
                LaunchWindow w = WindowFinder.Next(leg, 0.0);
                watch.Stop();
                found[t.Name] = w;
                if (w == null)
                {
                    Console.WriteLine("    " + t.Name + ": окна нет");
                    continue;
                }
                GameDate d = LaunchClock.Date(w.Departure, GameCalendar.Kerbin);
                Console.WriteLine(string.Format(
                    "    {0,-6} Г{1} Д{2,-4} в пути {3,6:0} сут  разгон {4,5:0}  поворот {5,4:0.0}°  торможение {6,5:0}  окно {7,4:0} сут  {8} мс",
                    t.Name, d.Year, d.Day, w.FlightTime / 21600.0, w.DepartureDv, w.EjectionInclination,
                    w.ArrivalDv, (w.ClosesAt - w.OpensAt) / 21600.0, watch.ElapsedMilliseconds));
            }

            LaunchWindow duna = found["Duna"];
            True("все шесть окон найдены", !found.ContainsValue(null));
            if (duna != null)
            {
                Near("Дюна: день первого окна", LaunchClock.Date(duna.Departure, GameCalendar.Kerbin).Day, 236.0, 10.0);
                Near("Дюна: разгон, м/с", duna.DepartureDv, 1080.0, 60.0);
            }
            LaunchWindow eve = found["Eve"];
            if (eve != null)
            {
                // Перебор цены по датам через 10 суток (Ламберт напрямую, без
                // поиска окна): в первом цикле два провала - день ~420, сумма
                // 2 897, и день ~585, сумма 2 788. Ближний дороже лучшего на 4%,
                // меньше ширины окна, - он и есть ближайшее окно.
                Near("Ева, первый цикл: ближний провал - окно, сутки от начала", eve.Departure / 21600.0, 421.0, 10.0);

                // Во втором цикле провал дня ~1 065 (3 008) дороже лучшего дня
                // ~1 250 (2 609) на 15% - это уже не окно, хоть он и раньше.
                var eveLeg = new TransferLeg
                {
                    From = kerbin, To = targets[1].Orbit,
                    FromMu = KerbinMu, FromParkingRadius = 680000.0,
                    ToMu = targets[1].Mu, ToParkingRadius = targets[1].R,
                };
                LaunchWindow second = WindowFinder.Next(eveLeg, 700.0 * 21600.0);
                Near("Ева, второй цикл: дорогой ранний провал пропущен, сутки от начала",
                    second != null ? second.Departure / 21600.0 : 0.0, 1250.0, 10.0);
            }

            // Мохо с даты игры автора, Г2 Д93 (518 суток от начала), - где игра
            // и вкладка разошлись (2026-10-26). Перебор по датам через 6
            // суток и временам в пути от 0,3 до 2,5 Гомана, Ламберт напрямую:
            // - сумма лучше всего у дня 512 (Г2 Д87): разгон 2 843 + торможение
            //   1 963 = 4 806; на день 518 - 4 831, окно ещё открыто;
            // - один разгон дешевле всего у дня 674 (Г2 Д249, через 156 суток):
            //   1 563, но торможение там 3 616. Игра ставит манёвр через 155
            //   суток на 1 550 м/с. Ближний провал разгона - день ~560, 2 182 -
            //   дороже на 40%, окном не считается.
            var mohoLeg = new TransferLeg
            {
                From = kerbin, To = targets[0].Orbit,
                FromMu = KerbinMu, FromParkingRadius = 680000.0,
                ToMu = targets[0].Mu, ToParkingRadius = targets[0].R,
            };
            const double mohoNow = 518.0 * 21600.0;
            LaunchWindow mohoTotal = WindowFinder.Next(mohoLeg, mohoNow);
            LaunchWindow mohoEject = WindowFinder.Next(mohoLeg, mohoNow, WindowCost.Ejection);
            Near("Мохо, сумма: лучший отлёт, сутки от начала", mohoTotal != null ? mohoTotal.Departure / 21600.0 : 0.0, 512.0, 5.0);
            True("Мохо, сумма: окно ещё открыто, лучший момент прошёл",
                mohoTotal != null && LaunchClock.Phase(mohoTotal, mohoNow) == WindowPhase.PastBest);
            Near("Мохо, сумма: разгон + торможение, м/с", mohoTotal != null ? mohoTotal.Cost : 0.0, 4806.0, 40.0);
            Near("Мохо, один разгон: лучший отлёт, сутки от начала", mohoEject != null ? mohoEject.Departure / 21600.0 : 0.0, 674.0, 8.0);
            Near("Мохо, один разгон: разгон, м/с", mohoEject != null ? mohoEject.DepartureDv : 0.0, 1563.0, 40.0);
            True("Мохо, один разгон: торможение при нём дороже, чем в окне по сумме",
                mohoEject != null && mohoTotal != null && mohoEject.ArrivalDv > mohoTotal.ArrivalDv + 1000.0);

            LaunchWindow jool = found["Jool"];
            if (jool != null)
            {
                // Гоман по круговым орбитам в одной плоскости, руками: aₜ = 41,19 Гм;
                // v∞ отлёта 11 997,4 − 9 284,5 = 2 712,9 → разгон с 80 км 1 933,8;
                // v∞ прибытия 4 128,7 − 2 372,9 = 1 755,8 → торможение на 210 км
                // над Джулом 9 699,2 − 6 745,0 = 2 954,2; всего 4 888. Наклон 1,3° и
                // эксцентриситет 0,05 делают настоящий перелёт немного дороже.
                True("Джул: сумма не дешевле Гомана и не дороже его на 10%",
                    jool.Cost >= 4888.0 * 0.98 && jool.Cost <= 4888.0 * 1.1);
            }
            Console.WriteLine();
        }

        /// <summary>
        /// Вытянутые орбиты: лучший перелёт длиннее полутора Гоманов, провал
        /// вплотную к перелёту ровно напротив, долгий перелёт, который хуже
        /// следующего окна, окна с периодом тела отлёта (2026-10-26).
        /// </summary>
        private static void CheckLongFlights()
        {
            Console.WriteLine("Долгие перелёты и вытянутые орбиты:");
            KeplerOrbit kerbin = Stock(13599840256.0, 0.0, 0.0, 0.0, 0.0, 3.14);

            // Ожидания - перебором без поиска окна: Ламберт напрямую, время в
            // пути от 0,1 до 4 Гоманов через 0,005, отлёт - 30 шагов по окну.
            // H - время Гомана по большим полуосям, как в сетке поиска.

            // Плоцк (Outer Planets Mod: a = 535,8 Гм, e = 0,26, i = 6,15°) с
            // даты игры автора, Г2 Д93. Перебор: лучшее в окне - день 518,
            // 1,55 H (69 лет), сумма 3 519. Прежняя сетка кончалась на 1,5 H и
            // давала 3 588 - день 508, ровно на краю.
            var plock = new KeplerOrbit
            {
                Mu = SunMu, SemiMajorAxis = 535833706086.0, Eccentricity = 0.26, Inclination = 6.15,
                Lan = 260.0, ArgumentOfPeriapsis = 50.0, MeanAnomalyAtEpoch = 0.0, Epoch = 213.0,
            };
            LaunchWindow toPlock = WindowFinder.Next(FromKerbin(kerbin, plock, 51844895008.2, 203200.0), 11204530.0);
            double plockHohmann = HohmannTime(kerbin, plock);
            Near("Плоцк: лучший отлёт, сутки от начала", toPlock != null ? toPlock.Departure / 21600.0 : 0.0, 517.0, 4.0);
            Near("Плоцк: разгон + торможение, м/с", toPlock != null ? toPlock.Cost : 0.0, 3519.0, 10.0);
            True("Плоцк: в пути дольше полутора Гоманов",
                toPlock != null && toPlock.FlightTime > 1.5 * plockHohmann);

            // Дрес с дня 1 100: перебор - день 1 543, 2,04 H, сумма 3 845. Прежняя
            // сетка - день 1 475 на краю 1,5 H, 4 041.
            KeplerOrbit dres = Stock(40839348203.0, 0.145, 5.0, 280.0, 90.0, 3.14);
            LaunchWindow toDres = WindowFinder.Next(FromKerbin(kerbin, dres, 2.1484489e10, 154000.0), 1100.0 * 21600.0);
            Near("Дрес: лучший отлёт, сутки от начала", toDres != null ? toDres.Departure / 21600.0 : 0.0, 1544.0, 5.0);
            Near("Дрес: разгон + торможение, м/с", toDres != null ? toDres.Cost : 0.0, 3845.0, 15.0);
            True("Дрес: в пути дольше 1,9 Гомана",
                toDres != null && toDres.FlightTime > 1.9 * HohmannTime(kerbin, dres));

            // Илу. Окно дня 683 закрывается на 710-м; у дня 698 провал вплотную к
            // перелёту напротив - 3 650 против 4 150 у соседнего узла сетки, - и
            // пропуск его давал ложное окно дня 699. Перебор: следующее -
            // день 1 120, 3 613.
            KeplerOrbit eeloo = Stock(90118820000.0, 0.26, 6.15, 50.0, 260.0, 3.14);
            TransferLeg toEeloo = FromKerbin(kerbin, eeloo, 7.4410815e10, 224000.0);
            LaunchWindow afterEeloo = WindowFinder.Next(toEeloo, 711.0 * 21600.0);
            Near("Илу после окна дня 683: следующее - день 1 120, без ложного провала",
                afterEeloo != null ? afterEeloo.Departure / 21600.0 : 0.0, 1120.0, 5.0);

            // С дня 1 620: перелёт дня 1 741 - 5 195 м/с и 2,13 H, прилёт на день
            // ~5 130; у дня 1 988 - 4 909 и 0,77 H, прилёт ~3 210. Первый хуже и по
            // цене, и по прилёту, - окно второе (перебор: день 1 987, 4 909).
            LaunchWindow laterEeloo = WindowFinder.Next(toEeloo, 1620.0 * 21600.0);
            Near("Илу с дня 1 620: долгий перелёт хуже следующего окна - пропущен, сутки",
                laterEeloo != null ? laterEeloo.Departure / 21600.0 : 0.0, 1988.0, 5.0);

            // От Пола к Лайту: время в пути больше периода Лайта (2,45 сут), и за
            // синодический период (2,6 сут) провала нет - цена меняется с
            // положением Пола на его орбите, 41,75 сут. Перебор с дня 3,4: окно
            // у дня 12,2, 1 413.
            const double JoolMu = 2.82528e14;
            var pol = new KeplerOrbit
            {
                Mu = JoolMu, SemiMajorAxis = 179890000.0, Eccentricity = 0.171, Inclination = 4.25,
                Lan = 2.0, ArgumentOfPeriapsis = 15.0, MeanAnomalyAtEpoch = 0.9,
            };
            var laythe = new KeplerOrbit { Mu = JoolMu, SemiMajorAxis = 27184000.0, MeanAnomalyAtEpoch = 3.14 };
            var polToLaythe = new TransferLeg
            {
                From = pol, To = laythe,
                FromMu = 7.2170208e8, FromParkingRadius = 54000.0,
                ToMu = 1.962e12, ToParkingRadius = 560000.0,
            };
            LaunchWindow toLaythe = WindowFinder.Next(polToLaythe, 3.4 * 21600.0);
            True("Пол → Лайт: окно найдено и за синодическим периодом", toLaythe != null);
            Near("Пол → Лайт: лучший отлёт, сутки от начала", toLaythe != null ? toLaythe.Departure / 21600.0 : 0.0, 12.3, 0.4);
            Near("Пол → Лайт: разгон + торможение, м/с", toLaythe != null ? toLaythe.Cost : 0.0, 1413.0, 10.0);
            Console.WriteLine();
        }

        /// <summary>
        /// Следующее окно - поиск с <see cref="WindowFinder.After"/>: окна идут
        /// друг за другом, не налезают и не повторяются (2026-10-27).
        /// </summary>
        private static void CheckFollowing()
        {
            Console.WriteLine("Следующее окно:");
            KeplerOrbit kerbin = Stock(13599840256.0, 0.0, 0.0, 0.0, 0.0, 3.14);
            var legs = new[]
            {
                new { Name = "Мохо", Leg = FromKerbin(kerbin, Stock(5263138304.0, 0.2, 7.0, 70.0, 15.0, 3.14), 1.6860938e11, 267000.0) },
                new { Name = "Ева", Leg = FromKerbin(kerbin, Stock(9832684544.0, 0.01, 2.1, 15.0, 0.0, 3.14), 8.1717302e12, 800000.0) },
                new { Name = "Дюна", Leg = FromKerbin(kerbin, Stock(20726155264.0, 0.051, 0.06, 135.5, 0.0, 3.14), DunaMu, 380000.0) },
                new { Name = "Дрес", Leg = FromKerbin(kerbin, Stock(40839348203.0, 0.145, 5.0, 280.0, 90.0, 3.14), 2.1484489e10, 154000.0) },
                new { Name = "Джул", Leg = FromKerbin(kerbin, Stock(68773560320.0, 0.05, 1.304, 52.0, 0.0, 0.1), 2.82528e14, 6210000.0) },
                new { Name = "Илу", Leg = FromKerbin(kerbin, Stock(90118820000.0, 0.26, 6.15, 50.0, 260.0, 3.14), 7.4410815e10, 224000.0) },
            };

            // По четыре окна подряд с начала игры: каждое следующее открывается
            // после закрытия прежнего.
            foreach (var l in legs)
            {
                LaunchWindow w = WindowFinder.Next(l.Leg, 0.0);
                bool ok = w != null;
                var days = new List<string>();
                for (int i = 0; i < 4 && ok; i++)
                {
                    days.Add((w.Departure / 21600.0).ToString("0"));
                    LaunchWindow next = WindowFinder.Next(l.Leg, WindowFinder.After(w));
                    ok = next != null && next.OpensAt > w.ClosesAt && next.Departure > w.ClosesAt;
                    w = next;
                }
                True(l.Name + ": четыре окна подряд, без наложений - дни " + string.Join(", ", days), ok);
            }

            // Дюна: следующее окно - через синодический период (909 суток) с
            // поправкой на вытянутость орбиты, день 1 162.
            LaunchWindow duna = WindowFinder.Next(legs[2].Leg, 0.0);
            LaunchWindow dunaNext = duna != null ? WindowFinder.Next(legs[2].Leg, WindowFinder.After(duna)) : null;
            Near("Дюна: следующее за окном дня 237, сутки от начала", dunaNext != null ? dunaNext.Departure / 21600.0 : 0.0, 1162.0, 5.0);

            // Илу: окна дней 1 988 и 2 051 разделяет горб цены выше порога -
            // 5 415 м/с у дня 2 021, трое суток выше 5 400. Второе окно
            // открывается после горба, у дня 2 023, а не на 1 963: шаг поиска
            // края, 11 суток, его перешагивал. Перебор цены через 2,5 суток:
            // 5 407 на день 2 022,5, 5 322 на 2 025.
            LaunchWindow eeloo = WindowFinder.Next(legs[5].Leg, 1900.0 * 21600.0);
            LaunchWindow eelooNext = eeloo != null ? WindowFinder.Next(legs[5].Leg, WindowFinder.After(eeloo)) : null;
            Near("Илу: окно дня 1 988 закрывается, сутки", eeloo != null ? eeloo.ClosesAt / 21600.0 : 0.0, 2019.0, 1.5);
            Near("Илу: следующее - день 2 051", eelooNext != null ? eelooNext.Departure / 21600.0 : 0.0, 2051.0, 3.0);
            Near("Илу: и открывается после горба, сутки", eelooNext != null ? eelooNext.OpensAt / 21600.0 : 0.0, 2023.0, 1.5);

            // Плоцк с даты игры автора: окно дня 517, следующее - через год
            // Кербина с небольшим (синодический период 428 суток), день 943.
            var plock = new KeplerOrbit
            {
                Mu = SunMu, SemiMajorAxis = 535833706086.0, Eccentricity = 0.26, Inclination = 6.15,
                Lan = 260.0, ArgumentOfPeriapsis = 50.0, MeanAnomalyAtEpoch = 0.0, Epoch = 213.0,
            };
            TransferLeg toPlock = FromKerbin(kerbin, plock, 51844895008.2, 203200.0);
            LaunchWindow plockNow = WindowFinder.Next(toPlock, 11204530.0);
            LaunchWindow plockNext = plockNow != null ? WindowFinder.Next(toPlock, WindowFinder.After(plockNow)) : null;
            Near("Плоцк: следующее за окном дня 517, сутки от начала", plockNext != null ? plockNext.Departure / 21600.0 : 0.0, 943.0, 4.0);
            Console.WriteLine();
        }

        private static TransferLeg FromKerbin(KeplerOrbit kerbin, KeplerOrbit target, double mu, double parkingRadius)
        {
            return new TransferLeg
            {
                From = kerbin, To = target,
                FromMu = KerbinMu, FromParkingRadius = 680000.0,
                ToMu = mu, ToParkingRadius = parkingRadius,
            };
        }

        /// <summary>Время перелёта Гомана по большим полуосям.</summary>
        private static double HohmannTime(KeplerOrbit from, KeplerOrbit to)
        {
            double a = 0.5 * (from.SemiMajorAxis + to.SemiMajorAxis);
            return Math.PI * Math.Sqrt(a * a * a / from.Mu);
        }

        private static KeplerOrbit Stock(double sma, double e, double inc, double lan, double argPe, double m0)
        {
            return new KeplerOrbit
            {
                Mu = SunMu, SemiMajorAxis = sma, Eccentricity = e, Inclination = inc,
                Lan = lan, ArgumentOfPeriapsis = argPe, MeanAnomalyAtEpoch = m0,
            };
        }

        private static void CheckEjection()
        {
            Console.WriteLine("Узел разгона с орбиты аппарата:");

            // Круговая орбита 80 км над Кербином в плоскости XY, движение против часовой.
            var parking = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = 680000.0 };
            OrbitState state = parking.StateAt;
            const double around = 50000.0;

            // v∞ = 918,33 м/с в плоскости орбиты (как к Дюне по Гоману). Разгон -
            // тот же, что с идеальной орбиты: 1 072,25 м/с, весь по ходу. Точка
            // импульса - под θ∞ к v∞: e = 1 + 680 000·918,33²/3,5316e12 = 1,162381,
            // θ∞ = arccos(−1/1,162381) = 149,35°.
            EjectionPlan flat = Ejection.Plan(state, parking.Period, KerbinMu, new Vec3(918.33, 0, 0), around, 0.0);
            True("в плоскости: точка импульса найдена", flat != null);
            if (flat != null)
            {
                Near("в плоскости: разгон, м/с", flat.DeltaV.Length, 1072.25, 0.5);
                Near("в плоскости: весь по ходу, м/с", flat.NodeDeltaV.Z, 1072.25, 0.5);
                Near("в плоскости: наружу - ноль", flat.NodeDeltaV.X, 0.0, 0.5);
                Near("в плоскости: по нормали - ноль", flat.NodeDeltaV.Y, 0.0, 0.5);
                Vec3 r, v;
                parking.StateAt(flat.BurnTime, out r, out v);
                Near("в плоскости: угол точки импульса к v∞, °",
                    Math.Acos(r.X / r.Length) * 180.0 / Math.PI, 149.35, 0.05);
                True("в плоскости: виток рядом с заданным моментом",
                    Math.Abs(flat.BurnTime - around) <= 0.5 * parking.Period + 1.0);
            }

            // v∞ = 1 000 м/с под 10° к плоскости орбиты: импульс с поворотом
            // плоскости - 1 414,98 м/с, как WindowFinder.EjectionBurn (там посчитано руками).
            double d = 10.0 * Math.PI / 180.0;
            EjectionPlan tilted = Ejection.Plan(state, parking.Period, KerbinMu,
                new Vec3(1000.0 * Math.Cos(d), 0, 1000.0 * Math.Sin(d)), around, 0.0);
            True("под 10°: точка импульса найдена", tilted != null);
            if (tilted != null)
            {
                Near("под 10°: разгон с поворотом плоскости, м/с", tilted.DeltaV.Length, 1414.98, 1.0);
                // Скорость перицентра v_p = 3 374,47 повёрнута на i = 18,585° к
                // нормали (+Z, к v∞): по ходу v_p·cos i − v_c = 3 198,50 − 2 278,93 =
                // 919,57; по нормали v_p·sin i = 1 075,50. Нормаль больше - поворот
                // плоскости на 18° дорог.
                Near("под 10°: по ходу, м/с", tilted.NodeDeltaV.Z, 919.57, 1.0);
                Near("под 10°: по нормали, к v∞, м/с", tilted.NodeDeltaV.Y, 1075.50, 1.0);
            }

            // Оси узла: по ходу - вдоль скорости, наружу - от центра, нормаль - вдоль r × v.
            var pos = new Vec3(680000.0, 0, 0);
            var vel = new Vec3(0, 2278.93, 0);
            Vec3 axes = Ejection.ToNode(pos, vel, new Vec3(5.0, 10.0, 3.0));
            Same("оси узла: наружу, нормаль, по ходу", string.Format("{0:0} {1:0} {2:0}", axes.X, axes.Y, axes.Z), "5 3 10");

            // Узел в окно Кербин → Дюна сходится с ценой окна: тот же разгон,
            // только посчитан от орбиты аппарата, а не формулой.
            KeplerOrbit kerbin = Circular(KerbinSma);
            KeplerOrbit duna = Circular(DunaSma);
            LaunchWindow window = WindowFinder.Next(Leg(kerbin, duna), 0.0);
            Vec3 vInf;
            bool ok = window != null && Ejection.ExcessVelocity(kerbin.StateAt, duna.StateAt, SunMu,
                window.Departure, window.Departure + window.FlightTime, out vInf);
            True("к Дюне: скорость на бесконечности есть", ok);
            if (ok)
            {
                Ejection.ExcessVelocity(kerbin.StateAt, duna.StateAt, SunMu,
                    window.Departure, window.Departure + window.FlightTime, out vInf);
                EjectionPlan toDuna = Ejection.Plan(state, parking.Period, KerbinMu, vInf, window.Departure, 0.0);
                Near("к Дюне: разгон узла совпадает с разгоном окна, м/с",
                    toDuna != null ? toDuna.DeltaV.Length : 0.0, window.DepartureDv, 2.0);
            }

            double flightAt = WindowFinder.FlightTimeAt(Leg(kerbin, duna), window != null ? window.Departure : 0.0, WindowCost.Total);
            Near("время в пути в лучший момент - как у окна, с", flightAt, window != null ? window.FlightTime : 0.0, 1000.0);
            Console.WriteLine();
        }

        private const double KerbinSphere = 84159286.0;
        private const double MunSphere = 2429559.1;
        private const double MinmusSphere = 2247428.4;
        private const double PlockMu = 51844895008.2;

        /// <summary>
        /// Нижняя граница Δv до орбиты (2026-12-05): числа посчитаны вручную по vis-viva. Кербин, 80 км, с экватора на восток:
        /// лифт 2500,7 - вращение 174,5 + скругление 72,6 = 2398,8; Муна, 14 км: 580,2 - 9,0 + 9,4 = 580,6.
        /// </summary>
        private static void CheckLaunchBudget()
        {
            Console.WriteLine("Δv до орбиты (нижняя граница)");
            double kerbinMu = 3.5316e12, kerbinR = 600000.0, kerbinT = 21549.425;
            double spin = Domain.Launch.LaunchBudget.Spin(kerbinR, kerbinT, 0.0, 0.0);
            Near("вращение Кербина на экваторе, м/с", spin, 174.9, 1.0);
            Near("Кербин, 80 км, на восток", Domain.Launch.LaunchBudget.Minimum(kerbinMu, kerbinR, 80000.0, spin), 2399.0, 5.0);
            double munMu = 6.5138398e10, munR = 200000.0, munT = 138984.38;
            double munSpin = Domain.Launch.LaunchBudget.Spin(munR, munT, 0.0, 0.0);
            Near("Муна, 14 км, на восток", Domain.Launch.LaunchBudget.Minimum(munMu, munR, 14000.0, munSpin), 580.6, 2.0);
            Near("без вращения дороже на его скорость", Domain.Launch.LaunchBudget.Minimum(kerbinMu, kerbinR, 80000.0, 0.0) - Domain.Launch.LaunchBudget.Minimum(kerbinMu, kerbinR, 80000.0, spin), spin, 0.5);
            Near("полярная орбита: вращение не помогает", Domain.Launch.LaunchBudget.Spin(kerbinR, kerbinT, 0.0, 90.0), 0.0, 0.5);
            True("против вращения (i = 180) вращение мешает", Domain.Launch.LaunchBudget.Spin(kerbinR, kerbinT, 0.0, 180.0) < -170.0);
            Near("высота ноль - ноль", Domain.Launch.LaunchBudget.Minimum(kerbinMu, kerbinR, 0.0, 0.0), 0.0, 0.001);
        }

        /// <summary>
        /// Узел с Муны к Минмусу (2026-11-12). Случай из игры автора: «Space-Hotel-20» на
        /// орбите 27 км над Муной, окно Kerb Window Finder - разгон 241 м/с, торможение 111.
        /// Узел кнопки выходил 510-514 м/с с пометкой «наведение не сошлось» и промахом
        /// 24-26 тыс. км, а при другом «сейчас» сходился на 384 м/с. Прикидка по v∞ считает
        /// сферу бесконечной; у Муны сфера - пятая часть её орбиты, и на границе аппарат
        /// идёт не 142 м/с от Муны, а √(142² + 2μ/R) = 272. Ньютон от такой прикидки не
        /// выбирался. Верный путь - эллипс, который доходит до границы сферы со 142 м/с:
        /// в перицентре √(142² + 2μ/r − 2μ/R) = 734 м/с при круговой 535, то есть 199.
        /// Нижняя граница - перебор черновой модели: импульс по ходу в точках витков вокруг
        /// окна, сближение в любой момент; край сферы Минмуса - от 195 м/с. Узел целится в
        /// перицентр 16 км, а не в край сферы, и перебор Ejection.Search даёт 221,3 м/с через
        /// 29,1 ч; это и ожидается, с запасом 3 м/с. Выше окна (241) быть не должен.
        /// </summary>
        private static void CheckMoonToMoon()
        {
            Console.WriteLine("Узел с Муны к Минмусу:");
            const double munMu = 65138397520.780693;
            const double minmusMu = 1765800026.3124719;
            var mun = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = 12000000.0, MeanAnomalyAtEpoch = 1.7 };
            var minmus = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = 47000000.0, Inclination = 6.0, Lan = 78.0,
                ArgumentOfPeriapsis = 38.0, MeanAnomalyAtEpoch = 0.9,
            };
            // Орбита и время - из persistent.sfs автора 2026-11-12 00:19.
            var ship = new KeplerOrbit
            {
                Mu = munMu, SemiMajorAxis = 227540.80029313368, Eccentricity = 0.015587175193010562,
                Inclination = 0.8353677691841791, Lan = 87.802290906517896,
                ArgumentOfPeriapsis = 105.25358780804892, MeanAnomalyAtEpoch = 0.50622986212042831,
                Epoch = 15873631.987355337,
            };
            const double save = 15873632.447355326;
            var windowLeg = new TransferLeg
            {
                From = mun, To = minmus, FromMu = munMu, FromParkingRadius = 218300.0,
                ToMu = minmusMu, ToParkingRadius = 76000.0,
            };
            var leg = new EjectionLeg
            {
                Parking = ship.StateAt, ParkingPeriod = ship.Period,
                FromMu = munMu, FromSphere = MunSphere, From = mun.StateAt,
                To = minmus.StateAt, ToMu = minmusMu, ToPeriapsis = 76000.0, CenterMu = KerbinMu,
            };

            LaunchWindow window = WindowFinder.Next(windowLeg, save);
            True("окно к Минмусу есть", window != null);
            if (window == null)
            {
                Console.WriteLine();
                return;
            }
            Near("окно: разгон - как во вкладке, м/с", window.DepartureDv, 241.2, 0.5);
            Near("окно: торможение - как во вкладке, м/с", window.ArrivalDv, 111.0, 0.5);

            // Двенадцать «сейчас» через полчаса: окно одно, узел должен выходить одинаковым.
            int aimed = 0;
            double cheapest = double.MaxValue, dearest = 0.0;
            for (int k = 0; k < 12; k++)
            {
                double now = save - k * 1800.0;
                LaunchWindow at = WindowFinder.Next(windowLeg, now);
                double earliest = now + 600.0;
                double departure = Math.Max(at.Departure, earliest);
                double arrival = departure + (departure > at.Departure
                    ? WindowFinder.FlightTimeAt(windowLeg, departure, WindowCost.Total)
                    : at.FlightTime);
                EjectionTrouble trouble;
                EjectionPlan plan = Ejection.Aim(leg, departure, arrival, earliest, out trouble);
                if (plan == null)
                {
                    continue;
                }
                if (plan.Aimed)
                {
                    aimed++;
                }
                cheapest = Math.Min(cheapest, plan.DeltaV.Length);
                dearest = Math.Max(dearest, plan.DeltaV.Length);
                if (k == 0)
                {
                    Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                        "    в момент сохранения: Δv {0:0.0} м/с, промах {1:0.0} км, поправка к прикидке {2:0.0} м/с",
                        plan.DeltaV.Length, plan.Miss / 1000.0, plan.Refinement));
                }
            }
            Same("наведение сошлось при всех 12 «сейчас»", aimed, 12);
            True(string.Format(CultureInfo.InvariantCulture,
                "узел 221,3 ± 3 м/с при всех «сейчас», вышло {0:0.0}-{1:0.0} (было 383,5-509,9)", cheapest, dearest),
                cheapest >= 218.3 && dearest <= 224.3);
            True("узел дешевле разгона окна", dearest < window.DepartureDv);
            Console.WriteLine();
            CheckLongExit();
        }

        /// <summary>
        /// Тот же перебор у других долгих выходов из сферы (2026-11-12). Узел с низкой орбиты в
        /// ближайшее окно на «сейчас» 13 600 940, как в CorrectionChecks. Было - Ньютон от
        /// прикидки по v∞, стало - числа черновой модели после правки; остальные 58 пар
        /// планет стока и спутников одной планеты не изменились. Джул → Илу стоял в §9 с
        /// 2026-11-04: до границы сферы около 120 суток, а прикидка считает выход мгновенным.
        /// </summary>
        private static void CheckLongExit()
        {
            Console.WriteLine("Долгий выход из сферы:");
            const double now = 13600940.0;
            const double joolMu = 2.82528e14;
            KeplerOrbit jool = Stock(68773560320.0, 0.05, 1.304, 52.0, 0.0, 0.1);
            KeplerOrbit eeloo = Stock(90118820000.0, 0.26, 6.15, 50.0, 260.0, 3.14);
            Func<double, double, KeplerOrbit> moon = (sma, m0) =>
                new KeplerOrbit { Mu = joolMu, SemiMajorAxis = sma, MeanAnomalyAtEpoch = m0 };
            KeplerOrbit laythe = moon(27184000.0, 3.14), vall = moon(43152000.0, 0.9);
            KeplerOrbit tylo = new KeplerOrbit { Mu = joolMu, SemiMajorAxis = 68500000.0, Inclination = 0.025, MeanAnomalyAtEpoch = 3.14 };

            // Имя, откуда (орбита, μ, сфера, низкая орбита), куда (орбита, μ, низкая орбита), центр, было, стало.
            var cases = new[]
            {
                new { Name = "Джул → Илу", From = jool, FromMu = joolMu, Sphere = 2455985200.0, Low = 6210000.0,
                    To = eeloo, ToMu = 7.4410815e10, ToLow = 224000.0, Center = SunMu, Was = 8393.6, Now = 2801.6 },
                new { Name = "Лейт → Валл", From = laythe, FromMu = 1.962e12, Sphere = 3723646.0, Low = 560000.0,
                    To = vall, ToMu = 2.0748e11, ToLow = 318000.0, Center = joolMu, Was = 1682.7, Now = 784.1 },
                new { Name = "Лейт → Тило", From = laythe, FromMu = 1.962e12, Sphere = 3723646.0, Low = 560000.0,
                    To = tylo, ToMu = 2.82528e12, ToLow = 621000.0, Center = joolMu, Was = 1316.2, Now = 627.2 },
                new { Name = "Валл → Лейт", From = vall, FromMu = 2.0748e11, Sphere = 2406401.0, Low = 318000.0,
                    To = laythe, ToMu = 1.962e12, ToLow = 560000.0, Center = joolMu, Was = 588.0, Now = 372.3 },
                new { Name = "Валл → Тило", From = vall, FromMu = 2.0748e11, Sphere = 2406401.0, Low = 318000.0,
                    To = tylo, ToMu = 2.82528e12, ToLow = 621000.0, Center = joolMu, Was = 719.1, Now = 333.9 },
                new { Name = "Тило → Валл", From = tylo, FromMu = 2.82528e12, Sphere = 10856518.0, Low = 621000.0,
                    To = vall, ToMu = 2.0748e11, ToLow = 318000.0, Center = joolMu, Was = 833.6, Now = 820.1 },
            };
            foreach (var c in cases)
            {
                var transfer = new TransferLeg
                {
                    From = c.From, To = c.To, FromMu = c.FromMu, FromParkingRadius = c.Low, ToMu = c.ToMu, ToParkingRadius = c.ToLow,
                };
                LaunchWindow window = WindowFinder.Next(transfer, now);
                if (window == null)
                {
                    True(c.Name + ": окно есть", false);
                    continue;
                }
                double earliest = now + 600.0;
                double departure = Math.Max(window.Departure, earliest);
                double arrival = departure + (departure > window.Departure
                    ? WindowFinder.FlightTimeAt(transfer, departure, WindowCost.Total)
                    : window.FlightTime);
                var parking = new KeplerOrbit { Mu = c.FromMu, SemiMajorAxis = c.Low };
                var leg = new EjectionLeg
                {
                    Parking = parking.StateAt, ParkingPeriod = parking.Period,
                    FromMu = c.FromMu, FromSphere = c.Sphere, From = c.From.StateAt,
                    To = c.To.StateAt, ToMu = c.ToMu, ToPeriapsis = c.ToLow, CenterMu = c.Center,
                };
                EjectionTrouble trouble;
                EjectionPlan plan = Ejection.Aim(leg, departure, arrival, earliest, out trouble);
                True(c.Name + ": наведение сошлось", plan != null && plan.Aimed);
                Near(string.Format(CultureInfo.InvariantCulture, "{0}: узел, м/с (было {1:0.0}, окно {2:0.0})",
                    c.Name, c.Was, window.DepartureDv), plan != null ? plan.DeltaV.Length : 0.0, c.Now, 3.0);
            }
            CheckVallToLaythe();
            Console.WriteLine();
        }

        /// <summary>
        /// Валл → Лейт на восьми «сейчас» через три недели (2026-12-03). Путь 0,45 суток, виток у Валла 0,029: перебор
        /// отлёта ограничивался 5 % пути, то есть нулём витков, и брал первую сошедшуюся из трёх самых дешёвых прикидок. Узел был
        /// 430-655 м/с при окне 376, а в 6 из 24 «сейчас» наведение не сходилось (промах до 3 341 км). Решётка из двадцати одного
        /// момента отлёта и девяти дат прибытия нашла 282 м/с через 1-2 часа после окна. Теперь узел не дороже окна и всегда наведён.
        /// </summary>
        private static void CheckVallToLaythe()
        {
            const double joolMu = 2.82528e14;
            Func<double, double, KeplerOrbit> moon = (sma, m0) =>
                new KeplerOrbit { Mu = joolMu, SemiMajorAxis = sma, MeanAnomalyAtEpoch = m0 };
            KeplerOrbit laythe = moon(27184000.0, 3.14), vall = moon(43152000.0, 0.9);
            var transfer = new TransferLeg
            {
                From = vall, To = laythe, FromMu = 2.0748e11, FromParkingRadius = 318000.0, ToMu = 1.962e12, ToParkingRadius = 560000.0,
            };
            int aimed = 0, cheap = 0;
            double dearest = 0.0;
            for (int k = 0; k < 8; k++)
            {
                double now = 13600940.0 + k * 21.0 * 86400.0;
                LaunchWindow window = WindowFinder.Next(transfer, now);
                double earliest = now + 600.0;
                double departure = Math.Max(window.Departure, earliest);
                double arrival = departure + (departure > window.Departure
                    ? WindowFinder.FlightTimeAt(transfer, departure, WindowCost.Total)
                    : window.FlightTime);
                var parking = new KeplerOrbit { Mu = 2.0748e11, SemiMajorAxis = 318000.0 };
                var leg = new EjectionLeg
                {
                    Parking = parking.StateAt, ParkingPeriod = parking.Period,
                    FromMu = 2.0748e11, FromSphere = 2406401.0, From = vall.StateAt,
                    To = laythe.StateAt, ToMu = 1.962e12, ToPeriapsis = 560000.0, CenterMu = joolMu,
                };
                EjectionTrouble trouble;
                EjectionPlan plan = Ejection.Aim(leg, departure, arrival, earliest, out trouble);
                if (plan != null && plan.Aimed)
                {
                    aimed++;
                    dearest = Math.Max(dearest, plan.DeltaV.Length);
                    if (plan.DeltaV.Length <= window.DepartureDv + 5.0)
                    {
                        cheap++;
                    }
                }
            }
            Same("Валл → Лейт: наведение сошлось на всех 8 «сейчас»", aimed, 8);
            True(string.Format(CultureInfo.InvariantCulture,
                "Валл → Лейт: узел не дороже окна (376 м/с) ни разу, самый дорогой {0:0}", dearest), cheap == 8);
        }

        /// <summary>
        /// Наведение узла по коническим сечениям и обход спутников (2026-10-27).
        /// Случай из игры автора: «Mission-To-Plotsk» на орбите 80 км над
        /// Кербином, Г2 Д93, узел кнопки в окно на Плоцк. По одной v∞ узел
        /// уходил мимо Плоцка на 84 млн км при сфере Плоцка 0,61 млн, а путь
        /// проходил в 1 030 км над Муной; игра показала пролёт Муны и никакой
        /// встречи. Числа сверены пробой, прослеживающей полёт так же, как игра.
        /// </summary>
        private static void CheckAim()
        {
            Console.WriteLine("Наведение узла по коническим сечениям:");

            // Эллипс Мохо через 3·10⁷ с - там же, где его ставит KeplerOrbit.
            KeplerOrbit moho = Stock(5263138304.0, 0.2, 7.0, 70.0, 15.0, 3.14);
            Vec3 r0, v0, r1, v1, r2, v2;
            moho.StateAt(1.0e6, out r0, out v0);
            moho.StateAt(1.0e6 + 3.0e7, out r1, out v1);
            Conic.Propagate(r0, v0, SunMu, 3.0e7, out r2, out v2);
            Near("эллипс Мохо через 3·10⁷ с - как у орбиты, м", (r2 - r1).Length, 0.0, 1.0);

            // Гипербола с низкой орбиты Кербина: 4 913 м/с по ходу и 50 вверх.
            var low = new Vec3(680000.0, 0, 0);
            var fast = new Vec3(0, 4913.0, 50.0);
            Conic.Propagate(low, fast, KerbinMu, 20000.0, out r1, out v1);
            Conic.Propagate(r1, v1, KerbinMu, -20000.0, out r2, out v2);
            Near("гипербола 20 000 с туда и обратно, м", (r2 - low).Length, 0.0, 1.0);

            // v∞ = √(4 913,25² − 2μ/680 км) = 3 708,5 м/с. На границе сферы
            // (84 159 км) игра выключает Кербин, и скорость там √(v∞² + 2μ/R) =
            // 3 719,8 - на 11,3 м/с больше v∞. Прикидка по v∞ этого не знает.
            double exit = Conic.TimeToRadius(low, fast, KerbinMu, KerbinSphere);
            Conic.Propagate(low, fast, KerbinMu, exit, out r1, out v1);
            Near("гипербола: через найденное время - на границе сферы, м", r1.Length, KerbinSphere, 1.0);
            Near("на границе сферы скорость больше v∞, м/с", v1.Length - 3708.5, 11.3, 0.1);
            True("круговая орбита до границы сферы не достаёт",
                double.IsNaN(Conic.TimeToRadius(low, new Vec3(0, 2278.93, 0), KerbinMu, KerbinSphere)));

            // Случай из игры: орбита аппарата и время - из сохранения.
            KeplerOrbit kerbin = Stock(13599840256.0, 0.0, 0.0, 0.0, 0.0, 3.14);
            var plock = new KeplerOrbit
            {
                Mu = SunMu, SemiMajorAxis = 535833706086.0, Eccentricity = 0.26, Inclination = 6.15,
                Lan = 260.0, ArgumentOfPeriapsis = 50.0, MeanAnomalyAtEpoch = 0.0, Epoch = 213.0,
            };
            var mun = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = 12000000.0, MeanAnomalyAtEpoch = 1.7 };
            var minmus = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = 47000000.0, Inclination = 6.0, Lan = 78.0,
                ArgumentOfPeriapsis = 38.0, MeanAnomalyAtEpoch = 0.9,
            };
            var ship = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = 679981.5039972699, Eccentricity = 0.0023938966744046796,
                Inclination = 0.094697440276445541, Lan = 133.9883827289591,
                ArgumentOfPeriapsis = 359.92340970295146, MeanAnomalyAtEpoch = 5.8926929693509971,
                Epoch = 11206874.156767886,
            };
            const double now = 11206874.156767886;
            TransferLeg windowLeg = FromKerbin(kerbin, plock, PlockMu, 203200.0);
            LaunchWindow window = WindowFinder.Next(windowLeg, now);
            True("Плоцк: окно есть", window != null);
            if (window == null)
            {
                Console.WriteLine();
                return;
            }
            double earliest = now + 600.0;
            double departure = Math.Max(window.Departure, earliest);
            double arrival = departure + (departure > window.Departure
                ? WindowFinder.FlightTimeAt(windowLeg, departure, WindowCost.Total)
                : window.FlightTime);

            var leg = new EjectionLeg
            {
                Parking = ship.StateAt, ParkingPeriod = ship.Period,
                FromMu = KerbinMu, FromSphere = KerbinSphere, From = kerbin.StateAt,
                To = plock.StateAt, ToMu = PlockMu, ToPeriapsis = 203200.0, CenterMu = SunMu,
                Satellites = new[]
                {
                    new Satellite { Id = "Mun", Orbit = mun.StateAt, Sphere = MunSphere },
                    new Satellite { Id = "Minmus", Orbit = minmus.StateAt, Sphere = MinmusSphere },
                },
            };
            var bare = new EjectionLeg
            {
                Parking = leg.Parking, ParkingPeriod = leg.ParkingPeriod,
                FromMu = KerbinMu, FromSphere = KerbinSphere, From = leg.From,
                To = leg.To, ToMu = PlockMu, ToPeriapsis = 203200.0, CenterMu = SunMu,
            };

            // Прежний узел - прикидка по v∞ на ближайшем витке: тот, что в сохранении.
            EjectionPlan rough = null;
            double around = departure;
            for (int i = 0; i < 3; i++)
            {
                Vec3 vInf;
                Ejection.ExcessVelocity(kerbin.StateAt, plock.StateAt, SunMu, around, arrival, out vInf);
                rough = Ejection.Plan(ship.StateAt, ship.Period, KerbinMu, vInf, around, earliest);
                around = rough.BurnTime;
            }
            Near("прикидка: импульс - как у узла в сохранении, UT", rough.BurnTime, 11207539.5, 1.0);
            Near("прикидка: по ходу - как в сохранении, м/с", rough.NodeDeltaV.Z, 2634.66, 0.1);
            Vec3 reach, reachSpeed, target, targetSpeed;
            Reach(leg, rough.BurnTime, rough.DeltaV, arrival, out reach, out reachSpeed);
            plock.StateAt(arrival, out target, out targetSpeed);
            True("прикидка: мимо Плоцка больше 50 млн км (сфера 0,61 млн)", (reach - target).Length > 5e10);

            // Наведение без спутников: тот же виток, промах - метры.
            EjectionTrouble trouble;
            EjectionPlan aimedHere = Ejection.Aim(bare, departure, arrival, earliest, out trouble);
            True("без спутников: узел есть", aimedHere != null);
            if (aimedHere != null)
            {
                Near("без спутников: тот же виток, что прикидка, с", aimedHere.BurnTime - rough.BurnTime, 0.0, 1.0);
                True("без спутников: наведение сошлось, промах меньше 1 км", aimedHere.Aimed && aimedHere.Miss < 1000.0);
                Near("без спутников: уточнение к прикидке, м/с", aimedHere.Refinement, 10.5, 0.2);
                Near("без спутников: путь проходит от центра Муны, км",
                    Closest(leg, aimedHere, mun.StateAt) / 1000.0, 1223.0, 5.0);
            }

            // С Муной и Минмусом: ближние четыре витка задевают сферу Муны
            // (1 223, 202, 829, 1 840 км от центра; 4-й - 2 832 км, меньше
            // 1,25 сферы), пятый проходит в 3 802 км.
            EjectionPlan aimed = Ejection.Aim(leg, departure, arrival, earliest, out trouble);
            True("с Муной: узел есть", aimed != null);
            if (aimed == null)
            {
                Console.WriteLine();
                return;
            }
            Same("с Муной: узел перенесён из-за неё", aimed.Avoided, "Mun");
            True("с Муной: путь чист", aimed.Crossed == null);
            Near("с Муной: перенос, витков", aimed.Shift / ship.Period, 5.0, 0.001);
            True("с Муной: наведение сошлось, промах меньше 1 км", aimed.Aimed && aimed.Miss < 1000.0);
            True("с Муной: путь дальше 1,25 сферы Муны",
                Closest(leg, aimed, mun.StateAt) > 1.25 * MunSphere);
            Near("с Муной: узел по ходу, м/с", aimed.NodeDeltaV.Z, 2626.64, 0.5);
            Near("с Муной: узел по нормали, м/с", aimed.NodeDeltaV.Y, 24.36, 0.5);
            Near("с Муной: узел наружу, м/с", aimed.NodeDeltaV.X, -6.36, 0.5);

            // У Плоцка - мимо центра на прицельное расстояние b = r_p·√(1 + 2μ/(r_p·v∞²))
            // = 203,2·√(1 + 2·5,1845e10/(203 200·1 195²)) = 236,7 км; перицентр
            // гиперболы от входа в сферу - на низкой орбите, 203,2 км от центра.
            Reach(leg, aimed.BurnTime, aimed.DeltaV, arrival, out reach, out reachSpeed);
            Near("у Плоцка: мимо центра на прицельное расстояние, км", (reach - target).Length / 1000.0, 236.7, 1.0);
            Vec3 entry, entrySpeed, at, atSpeed;
            double entryTime = SphereEntry(reach, reachSpeed, arrival, plock, out entry, out entrySpeed);
            plock.StateAt(entryTime, out at, out atSpeed);
            Near("у Плоцка: перицентр от входа в сферу, км",
                Conic.Periapsis(entry - at, entrySpeed - atSpeed, PlockMu) / 1000.0, 203.2, 2.0);
            Vec3 h = Vec3.Cross(entry - at, entrySpeed - atSpeed);
            True("у Плоцка: облёт прямой - в ту же сторону, что Кербин вокруг Кербола", h.Z > 0.0);

            CheckCorrection(leg, aimed, plock);

            // Кербин → Дюна по круговым орбитам с 80 км: тоже сходится.
            KeplerOrbit kerbinRound = Circular(KerbinSma);
            KeplerOrbit duna = Circular(DunaSma);
            LaunchWindow toDuna = WindowFinder.Next(Leg(kerbinRound, duna), 0.0);
            var parking = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = 680000.0 };
            var dunaLeg = new EjectionLeg
            {
                Parking = parking.StateAt, ParkingPeriod = parking.Period,
                FromMu = KerbinMu, FromSphere = KerbinSphere, From = kerbinRound.StateAt,
                To = duna.StateAt, ToMu = DunaMu, ToPeriapsis = 380000.0, CenterMu = SunMu,
                Satellites = leg.Satellites,
            };
            EjectionPlan dunaPlan = toDuna != null
                ? Ejection.Aim(dunaLeg, toDuna.Departure, toDuna.Departure + toDuna.FlightTime, 0.0, out trouble)
                : null;
            True("к Дюне: наведение сошлось, промах меньше 1 км", dunaPlan != null && dunaPlan.Aimed && dunaPlan.Miss < 1000.0);
            True("к Дюне: путь чист", dunaPlan != null && dunaPlan.Crossed == null);
            if (dunaPlan != null)
            {
                Console.WriteLine(string.Format("    к Дюне: уточнение {0:0.0} м/с, перенос {1:0} с, разгон {2:0.0} м/с",
                    dunaPlan.Refinement, dunaPlan.Shift, dunaPlan.DeltaV.Length));
            }
            Console.WriteLine();
        }

        /// <summary>
        /// Коррекция в пути (2026-10-27). Тот же узел к Плоцку, но разгон
        /// исполнен с недобором 0,1 % - 2,6 м/с: так долгий разгон уходит от
        /// узла. Встречи нет; коррекция возвращает её - ещё в сфере Кербина и
        /// уже вокруг Кербола, а на верном курсе почти ничего не делает.
        /// </summary>
        private static void CheckCorrection(EjectionLeg ejection, EjectionPlan aimed, KeplerOrbit plock)
        {
            double sphere = plock.SemiMajorAxis * Math.Pow(PlockMu / SunMu, 0.4);
            Vec3 r, v;
            ejection.Parking(aimed.BurnTime, out r, out v);
            double burn = aimed.BurnTime;

            // Траектория после разгона с недобором - вокруг Кербина.
            Vec3 shortV = v + aimed.DeltaV * 0.999;
            OrbitState afterBurn = delegate(double ut, out Vec3 p, out Vec3 q)
            {
                Conic.Propagate(r, shortV, KerbinMu, ut - burn, out p, out q);
            };
            var inside = new EjectionLeg
            {
                Parking = afterBurn, FromMu = KerbinMu, FromSphere = KerbinSphere, From = ejection.From,
                To = ejection.To, ToMu = PlockMu, ToPeriapsis = 203200.0, CenterMu = SunMu,
            };

            EjectionPlan early = Correction.Plan(inside, burn + 1800.0);
            True("коррекция в сфере Кербина: узел есть", early != null);
            if (early != null)
            {
                True("до коррекции: встречи нет - сближение дальше сферы Плоцка", early.Closest > sphere);
                True("в сфере Кербина: наведение сошлось, промах меньше 1 км", early.Aimed && early.Miss < 1000.0);
                Console.WriteLine(string.Format("    в сфере Кербина: коррекция {0:0.00} м/с, прибытие сдвинуто на {1:0.0} сут",
                    early.DeltaV.Length, (early.Arrival - aimed.Arrival) / 21600.0));
                True("в сфере Кербина: коррекция меньше 10 м/с", early.DeltaV.Length < 10.0);
                Near("в сфере Кербина: перицентр у Плоцка после коррекции, км",
                    PeriapsisAt(inside, early, plock) / 1000.0, 203.2, 3.0);
            }

            // Тот же путь вокруг Кербола - с выхода из сферы Кербина.
            double exit = Conic.TimeToRadius(r, shortV, KerbinMu, KerbinSphere);
            Vec3 rx, vx, body, bodySpeed;
            Conic.Propagate(r, shortV, KerbinMu, exit, out rx, out vx);
            ejection.From(burn + exit, out body, out bodySpeed);
            Vec3 sunR = body + rx;
            Vec3 sunV = bodySpeed + vx;
            double left = burn + exit;
            OrbitState aroundSun = delegate(double ut, out Vec3 p, out Vec3 q)
            {
                Conic.Propagate(sunR, sunV, SunMu, ut - left, out p, out q);
            };
            var outside = new EjectionLeg
            {
                Parking = aroundSun, To = ejection.To, ToMu = PlockMu, ToPeriapsis = 203200.0, CenterMu = SunMu,
            };
            EjectionPlan late = Correction.Plan(outside, left + 10.0 * 21600.0);
            True("коррекция вокруг Кербола: узел есть", late != null);
            if (late != null)
            {
                True("вокруг Кербола: наведение сошлось, промах меньше 1 км", late.Aimed && late.Miss < 1000.0);
                Console.WriteLine(string.Format("    вокруг Кербола через 10 сут: коррекция {0:0.00} м/с",
                    late.DeltaV.Length));
                True("вокруг Кербола: коррекция меньше 10 м/с", late.DeltaV.Length < 10.0);
                Near("вокруг Кербола: перицентр у Плоцка после коррекции, км",
                    PeriapsisAt(outside, late, plock) / 1000.0, 203.2, 3.0);
            }

            // Разгон исполнен точно: коррекция почти ноль.
            Vec3 exactV = v + aimed.DeltaV;
            exit = Conic.TimeToRadius(r, exactV, KerbinMu, KerbinSphere);
            Conic.Propagate(r, exactV, KerbinMu, exit, out rx, out vx);
            ejection.From(burn + exit, out body, out bodySpeed);
            Vec3 exactR = body + rx;
            Vec3 exactSpeed = bodySpeed + vx;
            double exactLeft = burn + exit;
            var onCourse = new EjectionLeg
            {
                Parking = delegate(double ut, out Vec3 p, out Vec3 q)
                {
                    Conic.Propagate(exactR, exactSpeed, SunMu, ut - exactLeft, out p, out q);
                },
                To = ejection.To, ToMu = PlockMu, ToPeriapsis = 203200.0, CenterMu = SunMu,
            };
            EjectionPlan none = Correction.Plan(onCourse, exactLeft + 10.0 * 21600.0);
            True("на верном курсе: коррекция меньше 0,1 м/с", none != null && none.DeltaV.Length < 0.1);

            // Длительность разгона: 10 т, 60 кН, 345 с, 1 000 м/с. vₑ = 345·9,80665 =
            // 3 383,29; m₀·vₑ/F = 563,88 с; 1 − e^(−1000/3383,29) = 0,255876 →
            // 144,28 с; половина Δv - 1 − e^(−0,147786) = 0,137383 → 77,47 с.
            Near("разгон 1 000 м/с: длительность, с", Burn.Duration(1000.0, 10.0, 60.0, 345.0), 144.28, 0.05);
            Near("разгон: половина Δv - раньше узла, с", Burn.Duration(500.0, 10.0, 60.0, 345.0), 77.47, 0.05);
            True("без тяги длительности нет", double.IsNaN(Burn.Duration(100.0, 10.0, 0.0, 345.0)));
            CheckStagedBurn();
            // Тяга: 6 м/с² полной - остаток 20 м/с ещё на полной, 6 - половина, 0,1 - минимум.
            Near("тяга при остатке 20 м/с", Burn.Throttle(20.0, 6.0), 1.0, 1e-9);
            Near("тяга при остатке 6 м/с", Burn.Throttle(6.0, 6.0), 0.5, 1e-9);
            Near("тяга при остатке 0,1 м/с - не меньше 5 %", Burn.Throttle(0.1, 6.0), 0.05, 1e-9);
            CheckSpool();
        }

        /// <summary>
        /// Плавная тяга (2026-10-29): связка в 1 300 т с восемью «Мамонтами»
        /// раскачивалась, когда 32 000 кН вставали за один шаг физики, а на 10°
        /// ухода оси тяга обрывалась и разом возвращалась.
        /// </summary>
        private static void CheckSpool()
        {
            // Шаг физики 0,02 с: от нуля до полной - 100 шагов, 2 с.
            double throttle = 0.0;
            int steps = 0;
            while (throttle < 1.0 && steps < 1000)
            {
                throttle = Burn.Rise(throttle, 1.0, 0.02);
                steps++;
            }
            Near("от нуля до полной - за 2 с", steps * 0.02, 2.0, 0.021);
            Near("первый шаг - 1 %, а не сразу полная", Burn.Rise(0.0, 1.0, 0.02), 0.01, 1e-12);
            Near("вверх не выше цели", Burn.Rise(0.3, 0.305, 0.02), 0.305, 1e-12);
            Near("вниз - сразу: под конец медлить нельзя", Burn.Rise(1.0, 0.2, 0.02), 0.2, 1e-12);
            Near("отрицательной тяги не бывает", Burn.Rise(0.5, -1.0, 0.02), 0.0, 1e-12);

            Near("ось в 3° - тяга полная", Burn.AngleShare(3.0, 5.0, 10.0), 1.0, 1e-12);
            Near("ось в 7,5° - половина", Burn.AngleShare(7.5, 5.0, 10.0), 0.5, 1e-12);
            Near("ось в 10° - ноль", Burn.AngleShare(10.0, 5.0, 10.0), 0.0, 1e-12);
            Near("ось в 40° - ноль", Burn.AngleShare(40.0, 5.0, 10.0), 0.0, 1e-12);
            True("с 5° до 10° тяга убывает без скачков",
                Math.Abs(Burn.AngleShare(9.99, 5.0, 10.0) - Burn.AngleShare(10.0, 5.0, 10.0)) < 0.01
                && Math.Abs(Burn.AngleShare(5.0, 5.0, 10.0) - Burn.AngleShare(5.01, 5.0, 10.0)) < 0.01);

            // Линейный рост за 2 с теряет секунду полной тяги - на неё разгон
            // раньше начинается и дольше длится. Короче 2 с - половина его самого.
            Near("отставание долгого разгона - 1 с", Burn.SpoolLag(218.0), 1.0, 1e-12);
            Near("отставание разгона в 1 с - 0,5 с", Burn.SpoolLag(1.0), 0.5, 1e-12);
            Near("нет длительности - нет отставания", Burn.SpoolLag(double.NaN), 0.0, 1e-12);
        }

        /// <summary>
        /// Длительность по ступеням - случай автора (2026-10-27): 688 т, пять
        /// «Носорогов» (10 000 кН, 340 с) с 367,75 т топлива, затем четыре ЯРД
        /// (240 кН, 800 с) на 224 т. «Носороги» дают 2 549,6 м/с за 122,6 с, на
        /// 2 625 м/с не хватает 75,4 м/с - их ЯРД доделывают за 70 с. Итого
        /// 192,6 с, у навбола игры было 3 мин 14 с; по одной текущей ступени
        /// выходило 125 с. Половина Δv - только «Носороги», 74,6 с: начало у
        /// навбола и у нас совпадало.
        /// </summary>
        private static void CheckStagedBurn()
        {
            double rhinoExhaust = 340.0 * Burn.G0;
            var rhino = new BurnStage(rhinoExhaust * Math.Log(688.0 / (688.0 - 367.75)),
                367.75 / (10000.0 / rhinoExhaust), 688.0, 10000.0, 340.0);
            double nervExhaust = 800.0 * Burn.G0;
            var nerv = new BurnStage(nervExhaust * Math.Log(224.0 / 164.0),
                60.0 / (240.0 / nervExhaust), 224.0, 240.0, 800.0);
            Near("«Носороги»: запас ступени, м/с", rhino.DeltaV, 2549.6, 0.1);
            Near("«Носороги»: работают до выгорания, с", rhino.BurnTime, 122.62, 0.01);

            bool enough;
            var single = new List<BurnStage> { rhino };
            Near("одна ступень с запасом - как по Циолковскому",
                Burn.StagedDuration(1000.0, single, out enough), Burn.Duration(1000.0, 688.0, 10000.0, 340.0), 1e-9);
            True("одной ступени на 1 000 м/с хватает", enough);

            var stages = new List<BurnStage> { rhino, nerv };
            double full = Burn.StagedDuration(2625.0, stages, out enough);
            Near("2 625 м/с по ступеням, с", full, 192.6, 0.1);
            True("двух ступеней хватает", enough);
            Near("по одной текущей ступени было бы, с", Burn.Duration(2625.0, 688.0, 10000.0, 340.0), 125.0, 0.1);
            Near("половина Δv - только «Носороги», с", Burn.StagedDuration(1312.5, stages, out enough), 74.65, 0.01);

            double all = Burn.StagedDuration(6000.0, stages, out enough);
            True("на 6 000 м/с ступеней не хватает", !enough);
            Near("не хватило - время всех ступеней", all, rhino.BurnTime + nerv.BurnTime, 1e-9);
            True("ступеней нет - длительности нет", double.IsNaN(Burn.StagedDuration(100.0, new List<BurnStage>(), out enough)));
        }

        /// <summary>Перицентр у Плоцка от входа в его сферу после узла коррекции, м.</summary>
        private static double PeriapsisAt(EjectionLeg leg, EjectionPlan plan, KeplerOrbit plock)
        {
            Vec3 reach, reachSpeed, entry, entrySpeed, at, atSpeed;
            Reach(leg, plan.BurnTime, plan.DeltaV, plan.Arrival, out reach, out reachSpeed);
            double entryTime = SphereEntry(reach, reachSpeed, plan.Arrival, plock, out entry, out entrySpeed);
            plock.StateAt(entryTime, out at, out atSpeed);
            return Conic.Periapsis(entry - at, entrySpeed - atSpeed, PlockMu);
        }

        /// <summary>Где аппарат в момент <paramref name="arrival"/> - как его ведёт игра; независимо от Ejection.</summary>
        private static void Reach(EjectionLeg leg, double burnTime, Vec3 dv, double arrival, out Vec3 position, out Vec3 velocity)
        {
            Vec3 r, v, rx, vx, body, bodySpeed;
            leg.Parking(burnTime, out r, out v);
            v = v + dv;
            if (leg.From == null)
            {
                Conic.Propagate(r, v, leg.CenterMu, arrival - burnTime, out position, out velocity);
                return;
            }
            double exit = Conic.TimeToRadius(r, v, leg.FromMu, leg.FromSphere);
            Conic.Propagate(r, v, leg.FromMu, exit, out rx, out vx);
            leg.From(burnTime + exit, out body, out bodySpeed);
            Conic.Propagate(body + rx, bodySpeed + vx, leg.CenterMu, arrival - burnTime - exit, out position, out velocity);
        }

        /// <summary>Ближе всего к спутнику на пути до границы сферы, по 2 000 точкам, м.</summary>
        private static double Closest(EjectionLeg leg, EjectionPlan plan, OrbitState satellite)
        {
            Vec3 r, v, p, q, m, n;
            leg.Parking(plan.BurnTime, out r, out v);
            v = v + plan.DeltaV;
            double exit = Conic.TimeToRadius(r, v, leg.FromMu, leg.FromSphere);
            double best = double.MaxValue;
            for (int k = 0; k <= 2000; k++)
            {
                double t = exit * k / 2000.0;
                Conic.Propagate(r, v, leg.FromMu, t, out p, out q);
                satellite(plan.BurnTime + t, out m, out n);
                best = Math.Min(best, (p - m).Length);
            }
            return best;
        }

        /// <summary>
        /// Момент входа в сферу Плоцка - делением пополам назад от прибытия;
        /// положение и скорость аппарата вокруг Кербола в этот момент.
        /// </summary>
        private static double SphereEntry(Vec3 reach, Vec3 reachSpeed, double arrival, KeplerOrbit plock,
            out Vec3 position, out Vec3 velocity)
        {
            double sphere = plock.SemiMajorAxis * Math.Pow(PlockMu / SunMu, 0.4);
            double lo = -3.0 * 426.0 * 21600.0;
            double hi = 0.0;
            Vec3 p, q, a, b;
            for (int i = 0; i < 100; i++)
            {
                double mid = 0.5 * (lo + hi);
                Conic.Propagate(reach, reachSpeed, SunMu, mid, out p, out q);
                plock.StateAt(arrival + mid, out a, out b);
                if ((p - a).Length > sphere)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }
            Conic.Propagate(reach, reachSpeed, SunMu, hi, out position, out velocity);
            return arrival + hi;
        }

        private static string Describe(TransferRoute route)
        {
            return route.Kind == RouteKind.Transfer
                ? "Transfer " + route.From.Id + "→" + route.To.Id + " @" + route.Center.Id
                : route.Kind.ToString();
        }

        private static void Near(string title, double actual, double expected, double tolerance)
        {
            Report(title, Math.Abs(actual - expected) <= tolerance,
                string.Format("{0:G6}, ожидалось {1:G6} ± {2:G3}", actual, expected, tolerance));
        }

        private static void Same<T>(string title, T actual, T expected)
        {
            Report(title, EqualityComparer<T>.Default.Equals(actual, expected),
                string.Format("«{0}», ожидалось «{1}»", actual, expected));
        }

        private static void True(string title, bool condition)
        {
            Report(title, condition, "условие не выполнено");
        }

        private static void Report(string title, bool ok, string detail)
        {
            if (ok)
            {
                _passed++;
                Console.WriteLine("  ✓ " + title);
            }
            else
            {
                _failed++;
                Console.WriteLine("  ✗ " + title + ": " + detail);
            }
        }
    }
}
