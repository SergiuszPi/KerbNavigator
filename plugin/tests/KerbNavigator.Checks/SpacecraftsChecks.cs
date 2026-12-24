using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Spacecrafts;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Проверки доменного слоя. Ожидаемые числа Δv посчитаны руками и
    /// записаны в комментарии к каждому случаю.
    /// <para>
    /// Считать ожидание той же формулой, что и код, нельзя: проверка стала бы
    /// сравнением реализации с самой собой и не поймала бы ничего, кроме
    /// опечатки в копии.
    /// </para>
    /// </summary>
    internal static class SpacecraftsChecks
    {
        /// <summary>Как у игры: <c>PhysicsGlobals.GravitationalAcceleration</c>.</summary>
        private const double G0 = 9.81;

        // Плотности стоковых ресурсов, т на единицу.
        private const double LiquidFuel = 0.005;
        private const double Oxidizer = 0.005;
        private const double MonoPropellant = 0.004;
        private const double XenonGas = 0.0001;

        private static int _passed;
        private static int _failed;

        public static int Run()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("Проверки KerbNavigator.Domain.Spacecrafts");
            Console.WriteLine(new string('=', 70));

            CheckDeltaV();
            CheckBodyOrder();
            CheckGrouping();
            CheckBodyTargets();
            CheckBodyCards();
            CheckFavorites();
            CheckTipOrbit();
            CheckNameFit();
            CheckIcons();
            CheckFaceFit();
            CheckDebris();
            CheckSaves();
            CheckCrewNames();

            Console.WriteLine(new string('=', 70));
            Console.WriteLine(string.Format("Зелёных: {0}, красных: {1}", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        // -------------------------------------------------------------------
        // Δv
        // -------------------------------------------------------------------

        private static void CheckDeltaV()
        {
            Console.WriteLine("Δv:");

            // Бак 45 LF + 55 Ox, двигатель LF:Ox = 9:11, 300 с, сухая 1 т.
            // Смеси хватает на min(45/9, 55/11) = 5 единиц по 0.1 т = 0.5 т.
            // 300 · 9.81 · ln(1.5 / 1.0) = 2943 · 0.405465 = 1193.28 м/с.
            DeltaVEstimate balanced = DeltaV.Vacuum(1.0,
                Tank(45, 55), Engines(LfOx(100, 300)), G0);
            Near("бак без остатка, один двигатель", balanced.Dv, 1193.28);
            Same("  - помечена как наша оценка одним приёмом", balanced.Source, DeltaVSource.OneGroup);
            True("  - пишется со знаком ≈", balanced.Approximate);

            // Окислителя вдвое меньше: min(45/9, 27.5/11) = 2.5 единицы смеси,
            // сгорает 0.25 т, остаток горючего едет мёртвым грузом.
            // m0 = 1 + 0.225 + 0.1375 = 1.3625, m1 = 1.1125.
            // 2943 · ln(1.3625 / 1.1125) = 2943 · 0.202692 = 596.52 м/с.
            DeltaVEstimate oxLimited = DeltaV.Vacuum(1.0,
                Tank(45, 27.5), Engines(LfOx(100, 300)), G0);
            Near("не хватает окислителя - считается по нему", oxLimited.Dv, 596.52);

            // Монотопливо: 100 единиц по 0.004 = 0.4 т, сухая 0.5 т, 240 с.
            // 240 · 9.81 · ln(0.9 / 0.5) = 2354.4 · 0.587787 = 1383.88 м/с.
            var mono = new List<ResourceAmount>
            {
                new ResourceAmount { Name = "MonoPropellant", Units = 100, Density = MonoPropellant },
            };
            DeltaVEstimate monoDv = DeltaV.Vacuum(0.5, mono, Engines(Mono(20, 240)), G0);
            Near("монотопливный двигатель", monoDv.Dv, 1383.88);

            // Два одинаковых двигателя - тот же удельный импульс, та же Δv.
            DeltaVEstimate twin = DeltaV.Vacuum(1.0,
                Tank(45, 55), Engines(LfOx(100, 300), LfOx(100, 300)), G0);
            Near("два одинаковых двигателя - Δv та же", twin.Dv, 1193.28);
            Same("  - одна группа, а не две", twin.Source, DeltaVSource.OneGroup);

            // Разный импульс на одном топливе: средний по тяге,
            // (100 + 100) / (100/300 + 100/200) = 200 / 0.833333 = 240 с.
            // 240 · 9.81 · ln(1.5) = 2354.4 · 0.405465 = 954.63 м/с.
            DeltaVEstimate mixedIsp = DeltaV.Vacuum(1.0,
                Tank(45, 55), Engines(LfOx(100, 300), LfOx(100, 200)), G0);
            Near("разный импульс на одном топливе - средний по тяге", mixedIsp.Dv, 954.63);

            // Ракетный двигатель плюс монотопливный - две группы.
            var both = Tank(45, 55);
            both.Add(new ResourceAmount { Name = "MonoPropellant", Units = 100, Density = MonoPropellant });
            DeltaVEstimate several = DeltaV.Vacuum(1.0, both,
                Engines(LfOx(100, 300), Mono(20, 240)), G0);
            Same("два разных топлива - помечено как несколько групп",
                several.Source, DeltaVSource.SeveralGroups);
            True("  - больше, чем у одного ракетного", several.Dv > 1193.28);

            DeltaVEstimate none = DeltaV.Vacuum(1.0, Tank(45, 55), new List<EngineSpec>(), G0);
            Same("нет двигателей - нечего считать", none.Source, DeltaVSource.Nothing);
            Near("  - и число ноль", none.Dv, 0.0);

            DeltaVEstimate empty = DeltaV.Vacuum(1.0, new List<ResourceAmount>(),
                Engines(LfOx(100, 300)), G0);
            Same("сухие баки - нечего считать", empty.Source, DeltaVSource.Nothing);
            True("  - без знака ≈", !empty.Approximate);

            // Воздушно-реактивный: горючее есть, а в вакууме Δv нет.
            var jet = new EngineSpec
            {
                ThrustVac = 120,
                IspVac = 9000,
                Propellants = new List<PropellantSpec>
                {
                    new PropellantSpec { Name = "LiquidFuel", Ratio = 1, Density = LiquidFuel },
                    new PropellantSpec { Name = "IntakeAir", Ratio = 15, Density = 0.0, IgnoreForIsp = true },
                },
            };
            DeltaVEstimate jetDv = DeltaV.Vacuum(1.0, Tank(45, 0), Engines(jet), G0);
            Same("только воздушно-реактивный - своя пометка", jetDv.Source, DeltaVSource.JetOnly);
            Near("  - и Δv ноль, а не 9000 секунд импульса", jetDv.Dv, 0.0);

            // Ионный: ксенон 0.1 + электричество 1.8 на единицу смеси.
            // Ксенона 700 единиц по 0.0001 = 0.07 т, сухая 0.5 т, 4200 с.
            // Заряда всего 200 - посчитай его ограничителем, и сгорело бы
            // 11 единиц ксенона из 700. Безмассовый не ограничивает:
            // 4200 · 9.81 · ln(0.57 / 0.5) = 41202 · 0.131028 = 5398.63 м/с.
            var ion = new EngineSpec
            {
                ThrustVac = 2,
                IspVac = 4200,
                Propellants = new List<PropellantSpec>
                {
                    new PropellantSpec { Name = "XenonGas", Ratio = 0.1, Density = XenonGas },
                    new PropellantSpec { Name = "ElectricCharge", Ratio = 1.8, Density = 0.0 },
                },
            };
            var xenon = new List<ResourceAmount>
            {
                new ResourceAmount { Name = "XenonGas", Units = 700, Density = XenonGas },
                new ResourceAmount { Name = "ElectricCharge", Units = 200, Density = 0.0 },
            };
            Near("ионный - электричество смесь не ограничивает",
                DeltaV.Vacuum(0.5, xenon, Engines(ion), G0).Dv, 5398.63);

            // Окислителя на борту нет вовсе. Плотность его при этом известна
            // от двигателя, и «нет на борту» не путается с «ничего не весит».
            DeltaVEstimate noOx = DeltaV.Vacuum(1.0,
                new List<ResourceAmount> { new ResourceAmount { Name = "LiquidFuel", Units = 45, Density = LiquidFuel } },
                Engines(LfOx(100, 300)), G0);
            Same("нет окислителя на борту - Δv нет, горючее не горит само",
                noOx.Source, DeltaVSource.Nothing);

            Console.WriteLine();
        }

        private static List<ResourceAmount> Tank(double lf, double ox)
        {
            return new List<ResourceAmount>
            {
                new ResourceAmount { Name = "LiquidFuel", Units = lf, Density = LiquidFuel },
                new ResourceAmount { Name = "Oxidizer", Units = ox, Density = Oxidizer },
            };
        }

        private static EngineSpec LfOx(double thrust, double isp)
        {
            return new EngineSpec
            {
                ThrustVac = thrust,
                IspVac = isp,
                Propellants = new List<PropellantSpec>
                {
                    new PropellantSpec { Name = "LiquidFuel", Ratio = 9, Density = LiquidFuel },
                    new PropellantSpec { Name = "Oxidizer", Ratio = 11, Density = Oxidizer },
                },
            };
        }

        private static EngineSpec Mono(double thrust, double isp)
        {
            return new EngineSpec
            {
                ThrustVac = thrust,
                IspVac = isp,
                Propellants = new List<PropellantSpec>
                {
                    new PropellantSpec { Name = "MonoPropellant", Ratio = 1, Density = MonoPropellant },
                },
            };
        }

        private static List<EngineSpec> Engines(params EngineSpec[] engines)
        {
            return new List<EngineSpec>(engines);
        }

        // -------------------------------------------------------------------
        // Порядок вкладок
        // -------------------------------------------------------------------

        private static void CheckBodyOrder()
        {
            Console.WriteLine("Порядок тел:");

            var bodies = new List<BodyNode>
            {
                new BodyNode { Id = "Jool", ParentId = "Sun", SemiMajorAxis = 68773560320 },
                new BodyNode { Id = "Minmus", ParentId = "Kerbin", SemiMajorAxis = 47000000 },
                new BodyNode { Id = "Sun", ParentId = null, SemiMajorAxis = 0 },
                new BodyNode { Id = "Mun", ParentId = "Kerbin", SemiMajorAxis = 12000000 },
                new BodyNode { Id = "Kerbin", ParentId = "Sun", SemiMajorAxis = 13599840256 },
                new BodyNode { Id = "Moho", ParentId = "Sun", SemiMajorAxis = 5263138304 },
            };

            List<string> order = BodyOrder.Build(bodies);
            Same("светило, планеты по удалению, спутники за своей планетой",
                string.Join(" ", order.ToArray()), "Sun Moho Kerbin Mun Minmus Jool");

            // Тело, обращающееся само вокруг себя, - обход не зацикливается.
            var looped = new List<BodyNode>
            {
                new BodyNode { Id = "Sun", ParentId = null },
                new BodyNode { Id = "Odd", ParentId = "Odd", SemiMajorAxis = 1 },
            };
            List<string> safe = BodyOrder.Build(looped);
            Same("замкнутое само на себя тело не вешает обход",
                string.Join(" ", safe.ToArray()), "Sun");

            Dictionary<string, int> depth = BodyOrder.Depths(bodies);
            Same("глубина: светило 0", depth["Sun"], 0);
            Same("  - планета 1", depth["Kerbin"], 1);
            Same("  - спутник 2, под ним отступ в колонке", depth["Mun"], 2);
            Same("  - замкнутое на себя тело 0, без зацикливания", BodyOrder.Depths(looped)["Odd"], 0);

            Console.WriteLine();
        }

        // -------------------------------------------------------------------
        // Вкладки и фильтр
        // -------------------------------------------------------------------

        private static void CheckGrouping()
        {
            Console.WriteLine("Вкладки:");

            var vessels = new List<VesselRecord>
            {
                new VesselRecord { Id = "1", Name = "Zond 2", Kind = CraftKind.Probe, BodyId = "Mun" },
                new VesselRecord { Id = "2", Name = "Station Alpha", Kind = CraftKind.Station, BodyId = "Kerbin" },
                new VesselRecord { Id = "3", Name = "Debris", Kind = CraftKind.Other, BodyId = "Kerbin" },
                new VesselRecord { Id = "4", Name = "Jeb", Kind = CraftKind.Eva, BodyId = "Mun" },
                new VesselRecord { Id = "5", Name = "Alpha Probe", Kind = CraftKind.Probe, BodyId = "Mun" },
                new VesselRecord { Id = "6", Name = "Far Away", Kind = CraftKind.Probe, BodyId = "Unknown" },
            };
            var order = new List<string> { "Sun", "Kerbin", "Mun" };

            List<BodyGroup> groups = VesselGrouping.ByBody(vessels, order, new FilterOptions());
            Same("вкладки идут в порядке системы, неизвестное тело - в конце",
                Tabs(groups), "Kerbin Mun Unknown");
            Same("мусор в список не попадает", groups[0].Vessels.Count, 1);
            Same("внутри вкладки - по имени, кербал на EVA показан",
                Names(groups[1]), "Alpha Probe, Jeb, Zond 2");

            List<BodyRow> all = VesselGrouping.Column(order, groups);
            Same("колонка - все тела по порядку, неизвестное с аппаратами в конце",
                Rows(all), "Sun Kerbin Mun Unknown");
            True("  - у тела без аппаратов вкладки нет", all[0].Group == null);
            True("  - у тела с аппаратами - его вкладка", all[1].Group == groups[0]);

            List<BodyGroup> noEva = VesselGrouping.ByBody(vessels, order,
                new FilterOptions { Eva = false });
            Same("без галочки EVA кербал скрыт", Names(noEva[1]), "Alpha Probe, Zond 2");

            var onlyDebris = new List<VesselRecord>
            {
                new VesselRecord { Id = "7", Name = "Flag", Kind = CraftKind.Other, BodyId = "Duna" },
            };
            Same("тело, где только мусор и флаги, вкладки не получает",
                VesselGrouping.ByBody(onlyDebris, order, new FilterOptions()).Count, 0);

            var fav = new VesselMarks();
            fav.Load(new[] { "1", "2", "3", "gone" });
            List<VesselRecord> favorites = VesselGrouping.FavoritesOf(vessels, fav, new FilterOptions());
            Same("«Избранное» - со всех тел, по имени, без мусора и исчезнувших",
                NamesOf(favorites), "Station Alpha, Zond 2");

            // Скрытые: Zond 2 и Station Alpha - Кербин остаётся без аппаратов.
            var hidden = new VesselMarks();
            hidden.Load(new[] { "1", "2" });
            var hide = new FilterOptions { Hidden = hidden };
            List<BodyGroup> withHidden = VesselGrouping.ByBody(vessels, order, hide);
            Same("скрытые пропадают из вкладки тела", Names(withHidden.Find(g => g.BodyId == "Mun")),
                "Alpha Probe, Jeb");
            True("  - тело, где скрыто всё, вкладки не получает",
                withHidden.Find(g => g.BodyId == "Kerbin") == null);
            Same("  - и из «Избранного»", NamesOf(VesselGrouping.FavoritesOf(vessels, fav, hide)), "");
            var showHidden = new FilterOptions { Hidden = hidden, ShowHidden = true };
            Same("«Показать скрытые» возвращает их на место",
                Names(VesselGrouping.ByBody(vessels, order, showHidden).Find(g => g.BodyId == "Mun")),
                "Alpha Probe, Jeb, Zond 2");
            Same("  - и в «Избранное»", NamesOf(VesselGrouping.FavoritesOf(vessels, fav, showHidden)),
                "Station Alpha, Zond 2");
            True("без сохранения (скрытых нет) всё видно",
                CraftFilter.Shown(vessels[0], new FilterOptions { Hidden = null }));
            True("мусор не возвращается и с «Показать скрытые»",
                !CraftFilter.Shown(vessels[2], showHidden));

            var twins = new List<VesselRecord>
            {
                new VesselRecord { Id = "b", Name = "Probe", Kind = CraftKind.Probe, BodyId = "Mun" },
                new VesselRecord { Id = "a", Name = "Probe", Kind = CraftKind.Probe, BodyId = "Mun" },
            };
            List<BodyGroup> twinGroups = VesselGrouping.ByBody(twins, order, new FilterOptions());
            Same("одноимённые аппараты стоят в одном порядке при каждой пересборке",
                twinGroups[0].Vessels[0].Id + twinGroups[0].Vessels[1].Id, "ab");

            Console.WriteLine();
        }

        private static string Tabs(List<BodyGroup> groups)
        {
            var ids = new List<string>();
            foreach (BodyGroup g in groups) ids.Add(g.BodyId);
            return string.Join(" ", ids.ToArray());
        }

        private static string Rows(List<BodyRow> rows)
        {
            var ids = new List<string>();
            foreach (BodyRow r in rows) ids.Add(r.BodyId);
            return string.Join(" ", ids.ToArray());
        }

        private static string Names(BodyGroup group)
        {
            return NamesOf(group.Vessels);
        }

        private static string NamesOf(List<VesselRecord> vessels)
        {
            var names = new List<string>();
            foreach (VesselRecord v in vessels) names.Add(v.Name);
            return string.Join(", ", names.ToArray());
        }

        // -------------------------------------------------------------------
        // Цель - тело
        // -------------------------------------------------------------------

        private static void CheckBodyTargets()
        {
            Console.WriteLine("Цель - тело:");

            var bodies = new List<BodyNode>
            {
                new BodyNode { Id = "Sun", ParentId = null },
                new BodyNode { Id = "Kerbin", ParentId = "Sun", SemiMajorAxis = 13599840256 },
                new BodyNode { Id = "Mun", ParentId = "Kerbin", SemiMajorAxis = 12000000 },
                new BodyNode { Id = "Minmus", ParentId = "Kerbin", SemiMajorAxis = 47000000 },
                new BodyNode { Id = "Duna", ParentId = "Sun", SemiMajorAxis = 20726155264 },
                new BodyNode { Id = "Ike", ParentId = "Duna", SemiMajorAxis = 3200000 },
            };
            Dictionary<string, string> parents = BodyOrder.Parents(bodies);

            // Как у игры: тело аппарата и все тела выше него она целью не держит.
            True("у Кербина: Кербин нельзя", !BodyTargeting.Allowed(parents, "Kerbin", "Kerbin"));
            True("  - светило нельзя", !BodyTargeting.Allowed(parents, "Kerbin", "Sun"));
            True("  - свой спутник можно", BodyTargeting.Allowed(parents, "Kerbin", "Mun"));
            True("  - чужая планета и её спутник можно",
                BodyTargeting.Allowed(parents, "Kerbin", "Duna") && BodyTargeting.Allowed(parents, "Kerbin", "Ike"));
            True("у Муны: Муна, Кербин и светило нельзя - вся цепочка вверх",
                !BodyTargeting.Allowed(parents, "Mun", "Mun") && !BodyTargeting.Allowed(parents, "Mun", "Kerbin")
                && !BodyTargeting.Allowed(parents, "Mun", "Sun"));
            True("  - соседний спутник можно", BodyTargeting.Allowed(parents, "Mun", "Minmus"));
            True("на орбите светила: светило нельзя, Кербин можно",
                !BodyTargeting.Allowed(parents, "Sun", "Sun") && BodyTargeting.Allowed(parents, "Sun", "Kerbin"));
            True("тело аппарата неизвестно: светило всё равно нельзя, планету можно",
                !BodyTargeting.Allowed(parents, null, "Sun") && BodyTargeting.Allowed(parents, null, "Duna"));
            True("неизвестное тело нельзя", !BodyTargeting.Allowed(parents, "Kerbin", "Eeloo"));

            // Замкнутые родители бывают в конфигах Kopernicus - подъём не виснет.
            var looped = new Dictionary<string, string>
            {
                { "Sun", null }, { "A", "B" }, { "B", "A" }, { "C", "Sun" },
            };
            True("замкнутые родители не вешают подъём", BodyTargeting.Allowed(looped, "A", "C"));

            Console.WriteLine();
        }

        // -------------------------------------------------------------------
        // Справка о теле
        // -------------------------------------------------------------------

        private static void CheckBodyCards()
        {
            Console.WriteLine("Справка о теле:");

            BodyCard kerbin = BodyCards.Build(new BodyFacts
            {
                Id = "Kerbin", Radius = 600000, GravParameter = 3.5316e12, Atmosphere = true,
                AtmosphereDepth = 70000, SeaLevelPressure = 101.325, HighestTerrain = 8735, HasSurface = true,
            });
            Near("Кербин: низкая орбита - 10 км над атмосферой", kerbin.LowOrbitAltitude, 80000);
            True("  - взлёт 3400 по карте Δv", kerbin.AscentFromMap && kerbin.Ascent == 3400);
            True("  - садиться атмосферой", kerbin.LandsByAtmosphere);

            BodyCard mun = BodyCards.Build(new BodyFacts
            {
                Id = "Mun", Radius = 200000, GravParameter = 6.5138398e10, HighestTerrain = 8300, HasSurface = true,
            });
            Near("Муна: низкая орбита - 10 км над рельефом", mun.LowOrbitAltitude, 18300);
            True("  - взлёт 580 по карте, посадка не атмосферой",
                mun.AscentFromMap && mun.Ascent == 580 && !mun.LandsByAtmosphere);

            BodyCard near = BodyCards.Build(new BodyFacts
            {
                Id = "Kerbin", Radius = 603000, GravParameter = 3.5316e12, Atmosphere = true,
                AtmosphereDepth = 70000, SeaLevelPressure = 101.325, HasSurface = true,
            });
            True("радиус в пределах 1% - число карты остаётся", near.AscentFromMap && near.Ascent == 3400);

            // √(3.5316e12 / 660000) = 2313.20 м/с · 1.45 = 3354.1 → 3350.
            BodyCard bigger = BodyCards.Build(new BodyFacts
            {
                Id = "Kerbin", Radius = 660000, GravParameter = 3.5316e12, Atmosphere = true,
                AtmosphereDepth = 70000, SeaLevelPressure = 101.325, HasSurface = true,
            });
            True("Кербин больше на 10%: карта не годится, оценка 3350",
                !bigger.AscentFromMap && bigger.Ascent == 3350);

            // √(8.1717302e12 / 700000) = 3416.71 м/с; 4 атм → 1.45 + 0.25 · 2.5 = 2.075 → 7089.7 → 7090.
            True("оценка: 4 атм, множитель 2.075 - 7090",
                Ascent("Thick", 700000, 8.1717302e12, 405.3) == 7090);
            // √(3.0136321e11 / 320000) = 970.44 м/с; 0.02 атм → 1.06 + 8 · 0.02 = 1.22 → 1183.9 → 1180.
            True("оценка: 0.02 атм, множитель 1.22 - 1180",
                Ascent("Thin", 320000, 3.0136321e11, 2.0265) == 1180);
            // 3416.71 м/с; 10 атм → 2.04 → 6970.1 → 6970.
            True("оценка: 10 атм, множитель 2.04 - 6970",
                Ascent("Dense", 700000, 8.1717302e12, 1013.25) == 6970);
            // √(1e10 / 100000) = 316.23 м/с · 1.06 = 335.2 → 340.
            True("оценка без атмосферы, множитель 1.06 - 340",
                Ascent("Rock", 100000, 1e10, 0) == 340);

            BodyCard giant = BodyCards.Build(new BodyFacts
            {
                Id = "Jool", Radius = 6000000, GravParameter = 2.82528e14, Atmosphere = true,
                AtmosphereDepth = 200000, SeaLevelPressure = 1519.9, HasSurface = false,
            });
            True("газовый гигант: поверхности нет - и Δv нет", !giant.Ascent.HasValue);
            Near("  - низкая орбита всё равно есть, 210 км", giant.LowOrbitAltitude, 210000);

            // Тонкий воздух не тормозит (порог 1 кПа): у Игни 0,25 кПа, у Дюны 6,8 кПа.
            True("у тела с 0,25 кПа посадка не «атмосферой»", !BodyCards.Build(new BodyFacts
            {
                Id = "Thin", Radius = 200000, GravParameter = 1e11, Atmosphere = true,
                AtmosphereDepth = 20000, SeaLevelPressure = 0.25, HasSurface = true,
            }).LandsByAtmosphere);
            True("  - с 6,8 кПа - атмосферой", BodyCards.Build(new BodyFacts
            {
                Id = "Duna", Radius = 320000, GravParameter = 3.0136e11, Atmosphere = true,
                AtmosphereDepth = 50000, SeaLevelPressure = 6.755, HasSurface = true,
            }).LandsByAtmosphere);

            Console.WriteLine();
        }

        /// <summary>Оценка взлёта для тела, которого нет в карте Δv.</summary>
        private static double? Ascent(string id, double radius, double mu, double pressure)
        {
            return BodyCards.Build(new BodyFacts
            {
                Id = id, Radius = radius, GravParameter = mu, Atmosphere = pressure > 0,
                AtmosphereDepth = pressure > 0 ? 50000 : 0, SeaLevelPressure = pressure, HasSurface = true,
            }).Ascent;
        }

        // -------------------------------------------------------------------
        // Избранное
        // -------------------------------------------------------------------

        private static void CheckDebris()
        {
            Console.WriteLine("Уборка мусора:");

            var debris = new List<DebrisRecord>
            {
                new DebrisRecord { Id = "far1" },
                new DebrisRecord { Id = "far2" },
                new DebrisRecord { Id = "near", Loaded = true },
                new DebrisRecord { Id = "cabin", Crew = 2 },
                // Отсек с кербалами рядом: главная причина не трогать - экипаж.
                new DebrisRecord { Id = "cabinNear", Crew = 1, Loaded = true },
            };

            DebrisPlan flight = DebrisSweep.Plan(debris, true);
            Same("в полёте уничтожается только далёкий мусор без экипажа",
                string.Join(",", flight.Destroy.ToArray()), "far1,far2");
            Same("рядом с аппаратом остаётся один", flight.Nearby, 1);
            Same("с экипажем остаются два - и рядом, и далеко", flight.Crewed, 2);

            // Вне полёта загруженных судов нет; если флаг всё же пришёл, он не
            // должен спасать мусор от уборки.
            DebrisPlan center = DebrisSweep.Plan(debris, false);
            Same("в центре управления - и тот, что в полёте был бы рядом",
                string.Join(",", center.Destroy.ToArray()), "far1,far2,near");
            Same("вне полёта «рядом» не бывает", center.Nearby, 0);
            Same("экипаж бережётся в любой сцене", center.Crewed, 2);

            True("пустой список - пустой план", DebrisSweep.Plan(new List<DebrisRecord>(), true).Destroy.Count == 0);
            True("нет списка - пустой план, а не падение", DebrisSweep.Plan(null, true).Destroy.Count == 0);
            Console.WriteLine();
        }

        private static void CheckSaves()
        {
            Console.WriteLine("Очистка сохранений:");

            var t0 = new DateTime(2026, 10, 1, 12, 0, 0);
            var saves = new List<SaveRecord>
            {
                // Защищённые - самые старые, и всё равно остаются.
                new SaveRecord { Name = "persistent", Created = t0, Bytes = 100 },
                new SaveRecord { Name = "QuickSave", Created = t0, Bytes = 100 },
            };
            for (int i = 1; i <= 8; i++)
            {
                saves.Add(new SaveRecord { Name = "Быстрое сохранение #" + i, Created = t0.AddHours(i), Bytes = 10 });
            }

            SavePlan plan = SaveSweep.Plan(saves, SaveSweep.KeepLatest);
            Same("остаются пять самых новых - от новых к старым", Names(plan.Keep),
                "Быстрое сохранение #8,Быстрое сохранение #7,Быстрое сохранение #6,Быстрое сохранение #5,Быстрое сохранение #4");
            Same("удаляются остальные три", Names(plan.Delete),
                "Быстрое сохранение #3,Быстрое сохранение #2,Быстрое сохранение #1");
            Same("освободится 3 × 10 байт", plan.Bytes, 30L);
            True("persistent и quicksave не трогаются, в любом регистре",
                !plan.Delete.Exists(s => SaveSweep.IsProtected(s.Name)) && !plan.Keep.Exists(s => SaveSweep.IsProtected(s.Name)));

            // Порядок - по времени создания, а не по номеру в имени: «#10» новее «#9»,
            // хотя по алфавиту раньше. И не по времени записи: у старого сохранения,
            // перезаписанного вчера, время создания прежнее.
            var tricky = new List<SaveRecord>
            {
                new SaveRecord { Name = "#9", Created = t0.AddHours(1), Modified = t0.AddDays(5) },
                new SaveRecord { Name = "#10", Created = t0.AddHours(2), Modified = t0.AddHours(2) },
            };
            Same("решает время создания", Names(SaveSweep.Plan(tricky, 1).Delete), "#9");

            // Равное время создания - порядок всё равно один и тот же.
            var ties = new List<SaveRecord>
            {
                new SaveRecord { Name = "b", Created = t0, Modified = t0 },
                new SaveRecord { Name = "a", Created = t0, Modified = t0 },
                new SaveRecord { Name = "c", Created = t0, Modified = t0.AddMinutes(1) },
            };
            Same("при равном создании - по записи, затем по имени", Names(SaveSweep.Plan(ties, 1).Delete), "a,b");

            var few = new List<SaveRecord> { new SaveRecord { Name = "x", Created = t0 } };
            Same("пять и меньше - удалять нечего", SaveSweep.Plan(few, SaveSweep.KeepLatest).Delete.Count, 0);
            Same("нет списка - пустой план", SaveSweep.Plan(null, SaveSweep.KeepLatest).Delete.Count, 0);
            Console.WriteLine();
        }

        private static string Names(List<SaveRecord> saves)
        {
            return string.Join(",", saves.ConvertAll(s => s.Name).ToArray());
        }

        /// <summary>Новое имя кербонавта: имя - ключ состава и строка в файле сохранения.</summary>
        private static void CheckCrewNames()
        {
            Console.WriteLine("Имя кербонавта:");

            Func<string, bool> taken = n => n == "Bill Kerman";
            True("края и двойные пробелы убираются", CrewName.Clean("  Иван   Керман ") == "Иван Керман");
            True("обычное имя годится", CrewName.Check("Иван Керман", "Bob Kerman", taken) == CrewNameError.None);
            True("пустое - нет", CrewName.Check(CrewName.Clean("   "), "Bob Kerman", taken) == CrewNameError.Empty);
            True("то же самое - не переименование",
                CrewName.Check("Bob Kerman", "Bob Kerman", taken) == CrewNameError.Unchanged);
            True("занятое - нет", CrewName.Check("Bill Kerman", "Bob Kerman", taken) == CrewNameError.Taken);
            True("скобки разметки сохранения - нет", CrewName.Check("Bob {", "a", taken) == CrewNameError.BadSymbol);
            True("знак равенства - нет", CrewName.Check("a=b", "a", taken) == CrewNameError.BadSymbol);
            True("начало комментария - нет", CrewName.Check("Bob // x", "a", taken) == CrewNameError.BadSymbol);
            True("48 знаков - можно", CrewName.Check(new string('a', 48), "a", taken) == CrewNameError.None);
            True("49 - нельзя", CrewName.Check(new string('a', 49), "a", taken) == CrewNameError.TooLong);

            Console.WriteLine();
        }

        private static void CheckFavorites()
        {
            Console.WriteLine("Избранное:");

            var fav = new VesselMarks();
            True("звёздочка включается", fav.Toggle("a"));
            True("  - и аппарат в избранном", fav.Contains("a"));
            True("повторный клик выключает", !fav.Toggle("a"));
            True("  - и аппарата там больше нет", !fav.Contains("a"));

            fav.Load(new[] { "a", "b", "c", "" });
            Same("пустой идентификатор при загрузке пропускается", fav.Count, 3);

            int removed = fav.Prune(new[] { "a", "c", "z" });
            Same("исчезнувшие суда вычищаются", removed, 1);
            True("  - живые остаются", fav.Contains("a") && fav.Contains("c") && !fav.Contains("b"));

            Console.WriteLine();
        }

        /// <summary>
        /// Строка «Орбита» в подсказке (2026-11-11). Сфера Кербина у игры - 84 159 286 м от центра, радиус 600 000 м,
        /// значит край сферы на высоте 83 559 286 м.
        /// </summary>
        private static void CheckTipOrbit()
        {
            Console.WriteLine("Орбита в подсказке:");

            const double KerbinSphere = 83559286.0;
            Same("на поверхности строки нет", TipOrbit.Kind(true, 70000, 70000, 0.0, KerbinSphere),
                TipOrbitKind.None);
            Same("низкая орбита 80x120 км - замкнута", TipOrbit.Kind(false, 80000, 120000, 0.03, KerbinSphere),
                TipOrbitKind.Closed);
            Same("суборбитальная, перицентр под землёй - всё равно перицентр x апоцентр",
                TipOrbit.Kind(false, -450000, 70000, 0.5, KerbinSphere), TipOrbitKind.Closed);
            Same("гипербола: апоцентр у игры отрицательный - уход",
                TipOrbit.Kind(false, 100000, -2000000, 1.2, KerbinSphere), TipOrbitKind.Escape);
            Same("эллипс с апоцентром 90 000 км, за сферой Кербина - уход",
                TipOrbit.Kind(false, 100000, 90000000, 0.98, KerbinSphere), TipOrbitKind.Escape);
            Same("апоцентр у самого края сферы - ещё замкнута",
                TipOrbit.Kind(false, 100000, 83000000, 0.98, KerbinSphere), TipOrbitKind.Closed);
            Same("у Солнца сфера бесконечна: апоцентр 20 млн км - замкнута",
                TipOrbit.Kind(false, 13e9, 20e9, 0.2, double.PositiveInfinity), TipOrbitKind.Closed);
            Same("негодный перицентр - строки нет", TipOrbit.Kind(false, double.NaN, 120000, 0.03, KerbinSphere),
                TipOrbitKind.None);

            Console.WriteLine();
        }

        private static void CheckNameFit()
        {
            Console.WriteLine("Название по ширине строки:");

            // Каждый знак, и многоточие тоже, - 10 px.
            Func<string, float> measure = s => s.Length * 10f;
            Same("влезает - как есть", NameFit.Fit("Mun Lander", 100f, measure), "Mun Lander");
            Same("не влезает - самое длинное начало с многоточием",
                NameFit.Fit("Mun Lander", 99f, measure), "Mun Land…");
            Same("пробел перед многоточием срезается", NameFit.Fit("Mun Lander", 50f, measure), "Mun…");
            Same("не влезает ничего - одно многоточие", NameFit.Fit("Mun Lander", 5f, measure), "…");
            Same("суррогатная пара не рвётся", NameFit.Fit("ab😀cd", 40f, measure), "ab…");
            Same("пустое - пустое", NameFit.Fit(string.Empty, 10f, measure), string.Empty);

            Console.WriteLine();
        }

        // -------------------------------------------------------------------
        // Сборка значка
        // -------------------------------------------------------------------

        private static void CheckIcons()
        {
            Console.WriteLine("Сборка значка:");

            // 2×2: красный, зелёный снизу; синий, белый сверху (строки снизу вверх).
            var quad = new RgbaImage(2, 2);
            quad.Set(0, 0, 1, 0, 0, 1);
            quad.Set(1, 0, 0, 1, 0, 1);
            quad.Set(0, 1, 0, 0, 1, 1);
            quad.Set(1, 1, 1, 1, 1, 1);

            RgbaImage same = IconComposer.Compose(2, 2, Layers(new IconLayer { Image = quad, Width = 2, Height = 2 }));
            Pixel("тот же размер - пиксель в пиксель, низ слева красный", same, 0, 0, 1, 0, 0, 1);
            Pixel("  - верх справа белый: строки снизу вверх, без переворота", same, 1, 1, 1, 1, 1, 1);

            // Вдвое крупнее: пиксель 1 нижнего ряда - центр 1.5 → в исходнике 0.75,
            // выборка в 0.25 между красным и зелёным: 0.75·красный + 0.25·зелёный.
            RgbaImage up = IconComposer.Compose(4, 4, Layers(new IconLayer { Image = quad, Width = 4, Height = 4 }));
            Pixel("растяжка вдвое - билинейно между соседями", up, 1, 0, 0.75f, 0.25f, 0, 1);
            Pixel("  - угол прижат к краю, без чужого цвета", up, 0, 0, 1, 0, 0, 1);

            // Белый с прозрачностью 0.5 поверх непрозрачного красного:
            // a = 0.5 + 1·0.5 = 1; цвет = (белый·0.5 + красный·0.5) / 1.
            var red = Solid(1, 0, 0, 1);
            var white = Solid(1, 1, 1, 1);
            RgbaImage over = IconComposer.Compose(1, 1, Layers(
                new IconLayer { Image = red, Width = 1, Height = 1 },
                new IconLayer { Image = white, Width = 1, Height = 1, TintA = 0.5f }));
            Pixel("полупрозрачный слой поверх - смешение", over, 0, 0, 1, 0.5f, 0.5f, 1);

            RgbaImage alone = IconComposer.Compose(1, 1, Layers(
                new IconLayer { Image = white, Width = 1, Height = 1, TintA = 0.5f }));
            Pixel("полупрозрачный на пустом - цвет не темнеет, прозрачность сохраняется",
                alone, 0, 0, 1, 1, 1, 0.5f);

            RgbaImage tinted = IconComposer.Compose(1, 1, Layers(
                new IconLayer { Image = white, Width = 1, Height = 1, TintR = 0.5f }));
            Pixel("оттенок умножается на цвет", tinted, 0, 0, 0.5f, 1, 1, 1);

            var green = Solid(0, 1, 0, 1);
            RgbaImage placed = IconComposer.Compose(2, 1, Layers(
                new IconLayer { Image = green, X = 1, Width = 1, Height = 1 }));
            Pixel("слой со сдвигом - слева пусто", placed, 0, 0, 0, 0, 0, 0);
            Pixel("  - справа слой", placed, 1, 0, 0, 1, 0, 1);

            // Девять частей: исходник 6×6, поля по 2, середина 2×2 синяя, поля серые.
            // Результат 12×12: пиксель 6 - 2 + (6.5 − 2)/8·2 = 3.125, середина;
            // пиксель 11 - 6 − 0.5 = 5.5, поле; пиксель 0 - 0.5, поле.
            var frame = new RgbaImage(6, 6);
            for (int x = 0; x < 6; x++)
            {
                for (int y = 0; y < 6; y++)
                {
                    bool centre = x >= 2 && x <= 3 && y >= 2 && y <= 3;
                    frame.Set(x, y, centre ? 0f : 0.5f, centre ? 0f : 0.5f, centre ? 1f : 0.5f, 1f);
                }
            }
            var sliced = new IconLayer
            {
                Image = frame, Width = 12, Height = 12, Sliced = true,
                BorderLeft = 2, BorderBottom = 2, BorderRight = 2, BorderTop = 2,
            };
            RgbaImage nine = IconComposer.Compose(12, 12, Layers(sliced));
            Pixel("девять частей: угол остаётся полем", nine, 0, 0, 0.5f, 0.5f, 0.5f, 1);
            Pixel("  - середина растянута", nine, 6, 6, 0, 0, 1, 1);
            Pixel("  - край вдоль: поле, хотя по X середина", nine, 6, 0, 0.5f, 0.5f, 0.5f, 1);
            Pixel("  - противоположный угол - поле", nine, 11, 11, 0.5f, 0.5f, 0.5f, 1);

            float fx, fy, fw, fh;
            IconComposer.Fit(0, 0, 4, 4, 4, 2, out fx, out fy, out fw, out fh);
            Same("вписать 4×2 в квадрат 4×4 с сохранением пропорций - по центру",
                string.Format("{0} {1} {2} {3}", fx, fy, fw, fh), "0 1 4 2");

            // Спрайт карты - в значок. Поле 100×100 пустое, рисунок - красный
            // прямоугольник 40×20 не по центру. В значке 10×10 он во всю ширину,
            // а по высоте - 5 пикселей посередине, строки от 2,5 до 7,5.
            var sprite = new RgbaImage(100, 100);
            Block(sprite, 10, 30, 40, 20, 1, 0, 0, 1);
            RgbaImage shrunk = IconComposer.Shrink(sprite, 10);
            Pixel("значок из спрайта: пустое поле обрезано, рисунок от левого края", shrunk, 0, 5, 1, 0, 0, 1);
            Pixel("  - до правого", shrunk, 9, 5, 1, 0, 0, 1);
            Pixel("  - пропорции те же: над рисунком пусто", shrunk, 5, 8, 0, 0, 0, 0);
            Pixel("  - край на полпикселя: половина прозрачности, цвет без тёмной каймы", shrunk, 5, 2, 1, 0, 0, 0.5f);

            // Сжатие вчетверо, углы держат охват во весь спрайт. Линия в 4 пикселя -
            // один пиксель значка, целиком. Линия поперёк границы пикселей -
            // поровну на двух, а не пропала, как при выборке между соседями.
            var thin = new RgbaImage(96, 96);
            Block(thin, 0, 0, 1, 1, 1, 1, 1, 1);
            Block(thin, 95, 95, 1, 1, 1, 1, 1, 1);
            Block(thin, 48, 0, 4, 96, 1, 1, 1, 1);
            Block(thin, 18, 0, 4, 96, 1, 1, 1, 1);
            RgbaImage lines = IconComposer.Shrink(thin, 24);
            Pixel("тонкая линия при сжатии вчетверо - пиксель целиком", lines, 12, 10, 1, 1, 1, 1);
            Pixel("  - линия поперёк границы: половина на одном пикселе", lines, 4, 10, 1, 1, 1, 0.5f);
            Pixel("  - половина на другом", lines, 5, 10, 1, 1, 1, 0.5f);

            Pixel("пустой спрайт - пустой значок", IconComposer.Shrink(new RgbaImage(4, 4), 2), 1, 1, 0, 0, 0, 0);

            // Цвет состояния. Светлое в рисунке - серое 0,88, как в теме автора;
            // рядом вдвое темнее (стекло шлема) и пустой белый пиксель.
            var art = new RgbaImage(3, 1);
            art.Set(0, 0, 0.88f, 0.88f, 0.88f, 1);
            art.Set(1, 0, 0.44f, 0.44f, 0.44f, 1);
            art.Set(2, 0, 1, 1, 1, 0);
            RgbaImage marked = IconComposer.Tinted(art, 0.45f, 0.88f, 0.45f, 1);
            Pixel("цвет отметки: самый светлый пиксель - ровно он, белый пустой не в счёт", marked, 0, 0, 0.45f, 0.88f, 0.45f, 1);
            Pixel("  - тёмная деталь осталась вдвое темнее", marked, 1, 0, 0.225f, 0.44f, 0.225f, 1);
            Pixel("  - пустой остался пустым", marked, 2, 0, 0.45f, 0.88f, 0.45f, 0);
            Pixel("прозрачность состояния - на рисунок", IconComposer.Tinted(art, 0.6f, 0.6f, 0.6f, 0.5f), 0, 0, 0.6f, 0.6f, 0.6f, 0.5f);
            Pixel("тема не меняет цвет: белый рисунок - тот же зелёный",
                IconComposer.Tinted(Solid(1, 1, 1, 1), 0.45f, 0.88f, 0.45f, 1), 0, 0, 0.45f, 0.88f, 0.45f, 1);

            Console.WriteLine();
        }

        // -------------------------------------------------------------------
        // Значки подвала вровень с рамкой соседних
        // -------------------------------------------------------------------

        /// <summary>Место кнопки подвала, как <c>TrackingIcons.ButtonSize</c>.</summary>
        private const float ButtonPlace = 40f;

        /// <summary>Рамка метлы и дискеты на снимке автора 2026-11-05: x 374..410 на месте 372..411, y 31..67 на месте 29..68.</summary>
        private static readonly IconBox SkinFrameOnShot = new IconBox(2f, 2f, 37f, 37f);

        private static void CheckFaceFit()
        {
            Console.WriteLine("Значки подвала вровень с рамкой соседних:");

            // Числа файлов - замер настоящих fly.png и terminate.png (ZTheme, снято
            // 2026-11-03) вне игры: у трёх состояний сплошная часть x 16..111 и строки
            // сверху 0..110, у нажатой 0..114. В осях RgbaImage низ - 128 − 111 = 17 и 13.
            IconBox normal = FaceFit.Solid(FaceFile(111, ShadowBelow));
            Box("обычная, под курсором, погашенная: без полей и тени 96×111", normal, 16, 17, 96, 111);
            IconBox pressed = FaceFit.Solid(FaceFile(115, ShadowBelowPressed));
            Box("нажатая: спрайт короче, в файле растянут сильнее - 96×115", pressed, 16, 13, 96, 115);

            // Доли: 16/128 = 0,125; 17/128 = 0,1328; 96/128 = 0,75; 111/128 = 0,8672.
            Box("доли текстуры: ось Y вверх, строка 0 файла сверху попадает в верх участка",
                FaceFit.Coords(normal, 128, 128), 0.125f, 0.1328f, 0.75f, 0.8672f);

            // Фон кнопки скина - замер rect_round_color#64x64.png: x 2..62, y 2..62,
            // цвет середины 95,93,101 и скругление те же, что у рамки на снимке.
            RgbaImage background = SkinBackground();
            IconBox frame = FaceFit.Frame(background, ButtonPlace, ButtonPlace);
            Box("рамка скина на месте 40×40: как на снимке, 37×37 от (2, 2)", frame,
                SkinFrameOnShot.X, SkinFrameOnShot.Y, SkinFrameOnShot.Width, SkinFrameOnShot.Height);

            // Модель повторяет снимок: прежнее рисование, весь файл на всё место, даёт те
            // самые 30×35 от (5, 0). На снимке x 285..314 на месте 280..319, y 29..63 на
            // месте 29..68.
            Box("прежнее рисование в модели - как на снимке автора: 30×35, прижато к верху",
                VisibleOnPlace(FaceFile(111, ShadowBelow), new IconBox(0, 0, 1, 1), new IconBox(0, 0, 40, 40)),
                5, 0, 30, 35);

            // Сам случай с подвала: что видно на месте кнопки теперь.
            Box("обычная на подвале: видимый квадрат совпал с рамкой соседних",
                VisibleOnPlace(FaceFile(111, ShadowBelow), frame), 2, 2, 37, 37);
            Box("нажатая - так же, кнопка не прыгает",
                VisibleOnPlace(FaceFile(115, ShadowBelowPressed), frame), 2, 2, 37, 37);

            // Значок цел: метки в углах сплошной части, по 4×4 пикселя, остаются на экране.
            RgbaImage marked = FaceFile(111, ShadowBelow);
            Block(marked, 16, 17, 4, 4, 1, 0, 0, 1);
            Block(marked, 108, 17, 4, 4, 1, 0, 0, 1);
            Block(marked, 16, 124, 4, 4, 1, 0, 0, 1);
            Block(marked, 108, 124, 4, 4, 1, 0, 0, 1);
            Same("ничего не обрезано: на экране все четыре метки из углов",
                MarksOnPlace(marked, frame).ToString(), "1111");

            // Другая тема - другие поля, тем же расчётом.
            // Сначала игра без темы, замер текстур из sharedassets0.assets: фон кнопки скина
            // rect_round_color 64×64 с прозрачностью 248 из 255, x 1..63, y 1..63. Снятая кнопка:
            // сплошная часть 112×104 от (8, 20), снизу у неё скос.
            var stockBackground = new RgbaImage(64, 64);
            Block(stockBackground, 1, 0, 63, 63, 0.5f, 0.53f, 0.59f, 248 / 255f);
            IconBox stockFrame = FaceFit.Frame(stockBackground, ButtonPlace, ButtonPlace);
            Box("без темы: рамка скина 39×39 от (1, 1), а не 37×37", stockFrame, 1, 1, 39, 39);
            Box("  - кнопка без темы ложится на неё", FaceFit.Place(new IconBox(8, 20, 112, 104), stockFrame), 1, 1, 39, 39);

            var noMargins = new RgbaImage(128, 128);
            Block(noMargins, 0, 0, 128, 128, 0, 0.5f, 0, 1);
            Box("без полей и тени: файл целиком", FaceFit.Solid(noMargins), 0, 0, 128, 128);
            Box("  - тоже на всю рамку", FaceFit.Place(FaceFit.Solid(noMargins), frame), 2, 2, 37, 37);

            // Поля по 32, под кнопкой тень плотнее обычной, 0,6: в кнопку не входит.
            var wide = new RgbaImage(128, 128);
            Block(wide, 32, 20, 64, 12, 0, 0, 0, 0.6f);
            Block(wide, 32, 32, 64, 64, 0, 0.5f, 0, 1);
            Box("широкие поля и плотная тень: только сама кнопка", FaceFit.Solid(wide), 32, 32, 64, 64);

            // Кнопка темы полупрозрачна целиком, 0,5, тень 0,1: порог от самого плотного.
            var glass = new RgbaImage(128, 128);
            Block(glass, 8, 4, 112, 8, 0, 0, 0, 0.1f);
            Block(glass, 8, 12, 112, 112, 0, 0.5f, 0, 0.5f);
            Box("полупрозрачная кнопка темы: охват по ней, а не пустой", FaceFit.Solid(glass), 8, 12, 112, 112);

            // Граница «почти квадрат» - 1,3. Квадратный рисунок темы в нажатой кнопке: спрайт
            // 102,9 строки растянут на 128, 96 строк стали 119, это 1,24. А 96×130 - уже 1,354:
            // вписать, 130 → 37, ширина 96·37/130 = 27,323, отступ (37 − 27,323)/2 = 4,838.
            Box("вытянут как спрайт нажатой кнопки, 1,24: на всю рамку",
                FaceFit.Place(new IconBox(0, 0, 96, 119), frame), 2, 2, 37, 37);
            Box("вытянут сильнее, 1,354: пропорции свои, по центру рамки",
                FaceFit.Place(new IconBox(0, 0, 96, 130), frame), 6.838f, 2, 27.323f, 37);
            // 100 широкий на 40 высокий: 37 по ширине, высота 14,8, отступ 11,1.
            Box("значок без подложки лёжа: тоже не искажается",
                FaceFit.Place(new IconBox(0, 0, 100, 40), frame), 2, 13.1f, 37, 14.8f);

            Box("пустой файл - весь: рисовать нечего, но и делить не на ноль",
                FaceFit.Solid(new RgbaImage(8, 8)), 0, 0, 8, 8);

            // Рамка других фонов: rect_round#69x69 без полей; фона нет; поля больше места.
            var flat = new RgbaImage(69, 69);
            Block(flat, 0, 0, 69, 69, 0.3f, 0.3f, 0.3f, 1);
            Box("фон без полей: рамка на всё место", FaceFit.Frame(flat, ButtonPlace, ButtonPlace), 0, 0, 40, 40);
            Box("фона нет: всё место", FaceFit.Frame(null, ButtonPlace, ButtonPlace), 0, 0, 40, 40);
            var tiny = new RgbaImage(64, 64);
            Block(tiny, 30, 30, 4, 4, 0.3f, 0.3f, 0.3f, 1);
            Box("поля не оставляют места: всё место, а не рамка наизнанку",
                FaceFit.Frame(tiny, ButtonPlace, ButtonPlace), 0, 0, 40, 40);

            Console.WriteLine();
        }

        /// <summary>Тень под кнопкой в файле, сверху вниз, из 255 - замер fly.png, столбец 64.</summary>
        private static readonly int[] ShadowBelow = { 138, 82, 75, 72, 69, 62, 55, 49, 41, 33, 25, 19, 13, 8, 5, 3, 1 };

        /// <summary>То же у fly-pressed.png.</summary>
        private static readonly int[] ShadowBelowPressed = { 183, 88, 77, 74, 70, 66, 60, 53, 46, 38, 31, 24, 18 };

        /// <summary>Тень слева и справа от кнопки, от края файла к кнопке - замер fly.png, строка 64.</summary>
        private static readonly int[] ShadowLeft = { 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 3, 7, 12, 19, 27, 50 };
        private static readonly int[] ShadowRight = { 41, 27, 18, 12, 6, 4, 2, 1, 0, 0, 0, 0, 0, 0, 0, 0 };

        /// <summary>
        /// Снятый файл 128×128: кнопка x 16..111 от верхней строки вниз на
        /// <paramref name="rows"/> строк, вокруг тень из замера.
        /// </summary>
        private static RgbaImage FaceFile(int rows, int[] below)
        {
            var image = new RgbaImage(128, 128);
            for (int fromTop = 0; fromTop < rows; fromTop++)
            {
                int y = 127 - fromTop;
                for (int x = 0; x < 16; x++)
                {
                    image.Set(x, y, 0, 0, 0, ShadowLeft[x] / 255f);
                    image.Set(112 + x, y, 0, 0, 0, ShadowRight[x] / 255f);
                }
                Block(image, 16, y, 96, 1, 0, 0.5f, 0, 1);
            }
            for (int i = 0; i < below.Length; i++)
            {
                Block(image, 16, 127 - rows - i, 96, 1, 0, 0, 0, below[i] / 255f);
            }
            return image;
        }

        /// <summary>Фон кнопки скина 64×64: поля слева и сверху 2, справа и снизу 1, углы скруглены.</summary>
        private static RgbaImage SkinBackground()
        {
            var image = new RgbaImage(64, 64);
            Block(image, 2, 1, 61, 61, 0.37f, 0.36f, 0.4f, 1);
            // Верхний левый угол из файла: 0, 40, 176, 244 из 255 по первой строке рамки.
            image.Set(2, 62 - 1, 0.37f, 0.36f, 0.4f, 0f);
            image.Set(3, 62 - 1, 0.37f, 0.36f, 0.4f, 40 / 255f);
            image.Set(4, 62 - 1, 0.37f, 0.36f, 0.4f, 176 / 255f);
            image.Set(5, 62 - 1, 0.37f, 0.36f, 0.4f, 244 / 255f);
            return image;
        }

        /// <summary>То, что видно на месте кнопки при расчёте из домена.</summary>
        private static IconBox VisibleOnPlace(RgbaImage image, IconBox frame)
        {
            IconBox solid = FaceFit.Solid(image);
            return VisibleOnPlace(image, FaceFit.Coords(solid, image.Width, image.Height), FaceFit.Place(solid, frame));
        }

        /// <summary>
        /// То, что видно на месте кнопки, - как рисует <c>GUI.DrawTextureWithTexCoords</c>:
        /// центр пикселя экрана идёт в долю текстуры, экранная ось Y вниз, текстурная
        /// вверх. Для проверки хватает ближайшего текселя. Возвращает охват сплошных
        /// пикселей на месте.
        /// </summary>
        private static IconBox VisibleOnPlace(RgbaImage image, IconBox coords, IconBox place)
        {
            int x0 = 40, y0 = 40, x1 = 0, y1 = 0;
            for (int row = 0; row < 40; row++)
            {
                for (int column = 0; column < 40; column++)
                {
                    int tx, ty;
                    if (Texel(image, coords, place, column, row, out tx, out ty) && image.At(tx, ty, 3) >= 0.75f)
                    {
                        x0 = Math.Min(x0, column);
                        y0 = Math.Min(y0, row);
                        x1 = Math.Max(x1, column + 1);
                        y1 = Math.Max(y1, row + 1);
                    }
                }
            }
            return new IconBox(x0, y0, x1 - x0, y1 - y0);
        }

        /// <summary>
        /// Какие метки из углов файла видны на месте кнопки: по цифре на угол в порядке
        /// низ-лево, низ-право, верх-лево, верх-право, 1 - видна.
        /// </summary>
        private static int MarksOnPlace(RgbaImage image, IconBox frame)
        {
            IconBox solid = FaceFit.Solid(image);
            IconBox coords = FaceFit.Coords(solid, image.Width, image.Height);
            IconBox place = FaceFit.Place(solid, frame);

            var seen = new bool[4];
            for (int row = 0; row < 40; row++)
            {
                for (int column = 0; column < 40; column++)
                {
                    int tx, ty;
                    if (Texel(image, coords, place, column, row, out tx, out ty) && image.At(tx, ty, 0) > 0.5f)
                    {
                        seen[(tx > 64 ? 1 : 0) + (ty > 64 ? 2 : 0)] = true;
                    }
                }
            }
            return (seen[0] ? 1000 : 0) + (seen[1] ? 100 : 0) + (seen[2] ? 10 : 0) + (seen[3] ? 1 : 0);
        }

        private static bool Texel(RgbaImage image, IconBox coords, IconBox place, int column, int row,
            out int tx, out int ty)
        {
            tx = ty = 0;
            float x = column + 0.5f - place.X;
            float y = row + 0.5f - place.Y;
            if (x < 0f || y < 0f || x >= place.Width || y >= place.Height)
            {
                return false;
            }

            float u = coords.X + x / place.Width * coords.Width;
            float v = coords.Y + (1f - y / place.Height) * coords.Height;
            tx = Math.Min(image.Width - 1, (int)Math.Floor(u * image.Width));
            ty = Math.Min(image.Height - 1, (int)Math.Floor(v * image.Height));
            return true;
        }

        private static void Box(string title, IconBox box, float x, float y, float width, float height)
        {
            bool ok = Math.Abs(box.X - x) < 0.002f && Math.Abs(box.Y - y) < 0.002f
                      && Math.Abs(box.Width - width) < 0.002f && Math.Abs(box.Height - height) < 0.002f;
            Report(title, ok, string.Format("({0:F3}, {1:F3}) {2:F3}×{3:F3}, ожидалось ({4}, {5}) {6}×{7}",
                box.X, box.Y, box.Width, box.Height, x, y, width, height));
        }

        private static List<IconLayer> Layers(params IconLayer[] layers)
        {
            return new List<IconLayer>(layers);
        }

        private static void Block(RgbaImage image, int x, int y, int width, int height, float r, float g, float b,
            float a)
        {
            for (int row = y; row < y + height; row++)
            {
                for (int column = x; column < x + width; column++)
                {
                    image.Set(column, row, r, g, b, a);
                }
            }
        }

        private static RgbaImage Solid(float r, float g, float b, float a)
        {
            var image = new RgbaImage(1, 1);
            image.Set(0, 0, r, g, b, a);
            return image;
        }

        private static void Pixel(string title, RgbaImage image, int x, int y,
            float r, float g, float b, float a)
        {
            float[] got = { image.At(x, y, 0), image.At(x, y, 1), image.At(x, y, 2), image.At(x, y, 3) };
            float[] want = { r, g, b, a };
            bool ok = true;
            for (int i = 0; i < 4; i++)
            {
                if (Math.Abs(got[i] - want[i]) > 0.002f)
                {
                    ok = false;
                }
            }
            Report(title, ok, string.Format("({0:F3}, {1:F3}, {2:F3}, {3:F3}), ожидалось ({4}, {5}, {6}, {7})",
                got[0], got[1], got[2], got[3], r, g, b, a));
        }

        // -------------------------------------------------------------------

        private static void Near(string title, double actual, double expected)
        {
            // Полметра в секунду: ожидания округлены до сотых, а точнее
            // уравнение Циолковского и не нужно - игрок видит целые.
            Report(title, Math.Abs(actual - expected) < 0.5,
                string.Format("{0:F2}, ожидалось {1:F2}", actual, expected));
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
