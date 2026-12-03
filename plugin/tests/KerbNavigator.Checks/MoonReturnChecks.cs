using System;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Возврат с луны с наклонением 0 (2026-11-04). Станция автора «Дюнолет» на орбите Айка, 51 км:
    /// «Возврат с луны» с галочкой поставил узел за 363,5 м/с, импульсом на Айк, с перицентром −5,5 км
    /// и наклонением у Дюны 0,17°, а штатный возврат игры стоит 122 м/с. Орбита - из
    /// сохранения за 11 с до расчёта, Айк и Дюна - из <c>bodies-truth.json</c>.
    /// </summary>
    internal static partial class ManeuverChecks
    {
        private const double IkeMu = 18568368573.144009;
        private const double IkeSphere = 1049598.9393116189;
        private const double IkeRadius = 130000.0;
        private const double DunaMu = 301363211975.09772;
        private const double DunaRadius = 320000.0;

        /// <summary>Вершины Айка 13,7 км, запас 5 км: как считает <c>ManeuversTab.ReturnLegFor</c>.</summary>
        private const double IkeSurface = IkeRadius + 13700.0 + 5000.0;

        private static readonly KeplerOrbit AuthorIke = new KeplerOrbit
        {
            Mu = DunaMu, SemiMajorAxis = 3200000.0, Eccentricity = 0.0299999993294477, Inclination = 0.200000002980232,
            MeanAnomalyAtEpoch = 1.7,
        };

        private static readonly KeplerOrbit AuthorStation = new KeplerOrbit
        {
            Mu = IkeMu, SemiMajorAxis = 181091.46641381152, Eccentricity = 0.0011767874294477986,
            Inclination = 0.033089134905056446, ArgumentOfPeriapsis = 297.95793987853926, Lan = 109.45691717381777,
            MeanAnomalyAtEpoch = 5.8540789463613914, Epoch = 14309204.494315358,
        };

        /// <summary>Узел из сохранения «Быстрое сохранение #17» в 22:10: момент и импульс наружу, по нормали, по ходу.</summary>
        private const double SavedNodeTime = 14331827.41619822;
        private static readonly Vec3 SavedNode = new Vec3(-344.75279616863327, 9.3540137365090299, 114.92344468801677);

        /// <summary>Расчёт в журнале: 22:08:36, «первый через 22617 с»; узел - не раньше чем через минуту.</summary>
        private const double AuthorEarliest = SavedNodeTime - 22617.0 + 60.0;

        private static ReturnLeg AuthorLeg()
        {
            return new ReturnLeg
            {
                Parking = AuthorStation.StateAt,
                ParkingPeriod = AuthorStation.Period,
                MoonMu = IkeMu,
                MoonSphere = IkeSphere,
                MoonSurface = IkeSurface,
                Moon = AuthorIke.StateAt,
                PlanetMu = DunaMu,
                Axis = new Vec3(0.0, 0.0, 1.0),
                Periapsis = DunaRadius + 60000.0,
            };
        }

        private static void CheckMoonReturnFlat()
        {
            Console.WriteLine("Возврат с луны: 0° и поверхность:");
            CheckSavedNode();
            CheckAuthorReturn();
            CheckAboveSurface();
            CheckMoonsCompared();
            CheckNearestWithoutFlat();
            CheckFlatCost();
        }

        /// <summary>
        /// Модель повторяет сохранение: тем же узлом перицентр у Дюны 60 км и наклонение 0,17°, как в
        /// журнале («60.0 км, наклонение 0.2°»), а у Айка - окно автора: перицентр −5,5 км, 1,3°.
        /// Импульс идёт внутрь и перицентр впереди по пути. На 11 с раньше орбита та же: старый код на ней
        /// давал тот же момент (разница 0,003 с) и 363,97 м/с вместо 363,52.
        /// </summary>
        private static void CheckSavedNode()
        {
            ReturnLeg leg = AuthorLeg();
            Vec3 r, v;
            leg.Parking(SavedNodeTime, out r, out v);
            Vec3 dv = Ejection.FromNode(r, v, SavedNode);
            Near("узел из сохранения: импульс, м/с", dv.Length, 363.5, 0.05);

            OrbitShape atIke = OrbitShape.Of(r, v + dv, IkeMu, SavedNodeTime);
            Near("узел из сохранения: перицентр над Айком, км", (atIke.Periapsis - IkeRadius) / 1000.0, -5.5, 0.05);
            Near("узел из сохранения: наклонение у Айка, °", atIke.Inclination(leg.Axis), 1.25, 0.01);
            True("узел из сохранения: перицентр впереди, импульс внутрь", Vec3.Dot(r, v + dv) < 0.0);

            double delay = Conic.TimeToRadius(r, v + dv, IkeMu, IkeSphere);
            Vec3 re, ve, rm, vm;
            Conic.Propagate(r, v + dv, IkeMu, delay, out re, out ve);
            leg.Moon(SavedNodeTime + delay, out rm, out vm);
            OrbitShape atDuna = OrbitShape.Of(rm + re, vm + ve, DunaMu, SavedNodeTime + delay);
            Near("узел из сохранения: перицентр у Дюны, км", (atDuna.Periapsis - DunaRadius) / 1000.0, 60.0, 0.05);
            Near("узел из сохранения: наклонение у Дюны, °", atDuna.Inclination(leg.Axis), 0.17, 0.005);

            True("такой узел сквозь поверхность не годится",
                !MoonReturn.AboveSurface(leg, new ReturnPlan { BurnTime = SavedNodeTime, DeltaV = dv }));
        }

        /// <summary>
        /// Случай автора. Обычный возврат прежний: 128,4 м/с, наклонение 0,24° (журнал 22:14:21). С наклонением
        /// 0 был узел за 363,5 м/с сквозь Айк и 0,17°. Перебор по всем моментам с шагом 10 с находит 0° на
        /// каждом витке, 112–180 м/с в той постановке; сетка находит ещё дешевле: у границы, где
        /// орбита едва дотягивается до сферы, перебор углов с шагом 10° проскакивает.
        /// </summary>
        private static void CheckAuthorReturn()
        {
            ReturnLeg leg = AuthorLeg();
            ReturnPlan plain = MoonReturn.Plan(leg, AuthorEarliest, false);
            ReturnPlan level = MoonReturn.Plan(leg, AuthorEarliest, true);
            Near("Дюнолет: обычный, как в журнале, м/с", plain.DeltaV.Length, 128.4, 0.05);
            Near("Дюнолет: обычный, наклонение у Дюны, °", plain.Inclination, 0.24, 0.01);
            True("Дюнолет: обычный выше поверхности", MoonReturn.AboveSurface(leg, plain));

            True(string.Format("Дюнолет: с наклонением 0 - {0:0.000}°, сошлось", level.Inclination),
                level.Converged && level.Inclination < MoonReturn.Flat);
            Near("Дюнолет: с наклонением 0 - цена, м/с (было 363,5)", level.DeltaV.Length, 106.2, 1.0);
            Near("Дюнолет: перицентр у Дюны, км", (level.Periapsis - DunaRadius) / 1000.0, 60.0, 0.1);
            True("Дюнолет: выше поверхности", MoonReturn.AboveSurface(leg, level));
            Vec3 r, v;
            leg.Parking(level.BurnTime, out r, out v);
            OrbitShape after = OrbitShape.Of(r, v + level.DeltaV, IkeMu, level.BurnTime);
            True(string.Format("Дюнолет: перицентр у Айка {0:0.0} км", (after.Periapsis - IkeRadius) / 1000.0),
                after.Periapsis - IkeRadius > 40000.0);
            True(string.Format("Дюнолет: вылет через {0:0} с - на ближнем витке, не ждать часами",
                    level.BurnTime - AuthorEarliest),
                level.BurnTime - AuthorEarliest < 2.0 * leg.ParkingPeriod);
        }

        /// <summary>Что значит «сквозь поверхность»: перицентр ниже предела и впереди по пути.</summary>
        private static void CheckAboveSurface()
        {
            ReturnLeg leg = AuthorLeg();
            const double t = AuthorEarliest;
            Vec3 r, v;
            leg.Parking(t, out r, out v);
            Vec3 down = r / r.Length * -40.0;

            OrbitShape dipped = OrbitShape.Of(r, v + down, IkeMu, t);
            True(string.Format("импульс внутрь: перицентр {0:0} км, выше предела {1:0} - годится",
                    dipped.Periapsis / 1000.0, IkeSurface / 1000.0),
                dipped.Periapsis > IkeSurface && MoonReturn.AboveSurface(leg, new ReturnPlan { BurnTime = t, DeltaV = down }));
            leg.MoonSurface = dipped.Periapsis + 1000.0;
            True("тот же импульс, предел выше перицентра - нет",
                !MoonReturn.AboveSurface(leg, new ReturnPlan { BurnTime = t, DeltaV = down }));
            True("импульс наружу ниже себя не опустит - годится при любом пределе",
                MoonReturn.AboveSurface(leg, new ReturnPlan { BurnTime = t, DeltaV = down * -1.0 }));
            leg.MoonSurface = 0.0;
            True("поверхность неизвестна - не проверяем",
                MoonReturn.AboveSurface(leg, new ReturnPlan { BurnTime = t, DeltaV = down }));

            // Аппарат сам ниже предела: касательный импульс с малым шумом годится, а заметный спуск нет.
            leg.MoonSurface = 2.0 * r.Length;
            Vec3 ahead = v / v.Length;
            True("аппарат ниже предела: чуть внутрь - можно",
                MoonReturn.AboveSurface(leg, new ReturnPlan { BurnTime = t, DeltaV = ahead * 100.0 + down * 0.01 }));
            True("аппарат ниже предела: заметно внутрь - нет",
                !MoonReturn.AboveSurface(leg, new ReturnPlan { BurnTime = t, DeltaV = down }));
        }

        /// <summary>
        /// Сравнение до и после: круговая орбита 10 км над вершинами, экваториальная и под 40°, четыре даты. В скобках в
        /// строках - как было: сошлось из 16 проб и цена (в проверке 8 проб на обе стороны). Сквозь поверхность было: Айк с 24 км
        /// 8 из 16, Гилли с 32 км 9 из 16. Обычный не шёл сквозь неё ни разу.
        /// </summary>
        private static void CheckMoonsCompared()
        {
            CheckMoon("ike", 130000.0, DunaRadius + 60000.0, 0.0, 115.0, 125.0, "4 из 16, 136–208");
            CheckMoon("ike", 130000.0, DunaRadius + 60000.0, 40.0, 285.0, 305.0, "10 из 16, 296–798");
            CheckMoon("gilly", 13000.0, 745000.0, 0.0, 190.0, 720.0, "0 из 16");
            CheckMoon("gilly", 13000.0, 745000.0, 40.0, 190.0, 720.0, "0 из 16");
            CheckMoon("mun", 200000.0, 635000.0, 0.0, 275.0, 290.0, "16 из 16, 281");
            CheckMoon("mun", 200000.0, 635000.0, 40.0, 525.0, 540.0, "16 из 16, 531–533");
            CheckMoon("minmus", 60000.0, 635000.0, 0.0, 170.0, 180.0, "16 из 16, 185–187");
            CheckMoon("minmus", 60000.0, 635000.0, 40.0, 155.0, 210.0, "16 из 16, 160–205");
            CheckMoon("laythe", 550000.0, 6100000.0, 0.0, 870.0, 890.0, "16 из 16, 879");
            CheckMoon("laythe", 550000.0, 6100000.0, 40.0, 1730.0, 1765.0, "16 из 16, 1 735–1 761");
        }

        private static void CheckMoon(string id, double surface, double target, double tilt, double least, double most, string before)
        {
            StockBody moon = Stock[id];
            double[] moments = { 14309270.0, 14400000.0, 14650000.0, 15000000.0 };
            double[] faces = { 0.0, 77.0 };
            int level = 0;
            int above = 0;
            int plains = 0;
            double cheapest = double.MaxValue;
            double dearest = 0.0;
            foreach (double moment in moments)
            {
                foreach (double face in faces)
                {
                    ReturnLeg leg = StockLeg(moon, moon.Low, tilt, face, target);
                    leg.MoonSurface = moon.Low - 5000.0;
                    ReturnPlan flat = MoonReturn.Plan(leg, moment, true);
                    ReturnPlan plain = MoonReturn.Plan(leg, moment, false);
                    if (flat != null && flat.Converged && flat.Inclination < MoonReturn.Flat)
                    {
                        level++;
                        cheapest = Math.Min(cheapest, flat.DeltaV.Length);
                        dearest = Math.Max(dearest, flat.DeltaV.Length);
                    }
                    if (flat != null && Lowest(leg, flat) >= surface)
                    {
                        above++;
                    }
                    if (plain == null || Lowest(leg, plain) >= surface)
                    {
                        plains++;
                    }
                }
            }
            int tries = moments.Length * faces.Length;
            True(string.Format("{0} под {1:0}°: 0° у {2} из {3}, {4:0}–{5:0} м/с (было {6})",
                    id, tilt, level, tries, cheapest, dearest, before),
                level == tries && cheapest >= least && dearest <= most);
            True(string.Format("{0} под {1:0}°: с наклонением 0 выше поверхности", id, tilt), above == tries);
            True(string.Format("{0} под {1:0}°: обычный выше поверхности", id, tilt), plains == tries);
        }

        /// <summary>Ниже всего на пути от импульса до выхода из сферы, м от центра.</summary>
        private static double Lowest(ReturnLeg leg, ReturnPlan plan)
        {
            Vec3 r, v;
            leg.Parking(plan.BurnTime, out r, out v);
            v = v + plan.DeltaV;
            return Vec3.Dot(r, v) >= 0.0 ? r.Length : Conic.Periapsis(r, v, leg.MoonMu);
        }

        private static ReturnLeg StockLeg(StockBody moon, double radius, double tilt, double face, double target)
        {
            double speed = Math.Sqrt(moon.Mu / radius);
            double t = tilt * Math.PI / 180.0;
            double o = face * Math.PI / 180.0;
            OrbitShape parking = OrbitShape.Of(
                new Vec3(radius * Math.Cos(o), radius * Math.Sin(o), 0.0),
                new Vec3(-speed * Math.Sin(o) * Math.Cos(t), speed * Math.Cos(o) * Math.Cos(t), speed * Math.Sin(t)),
                moon.Mu, 0.0);
            return new ReturnLeg
            {
                Parking = parking.StateAt,
                ParkingPeriod = parking.Period,
                MoonMu = moon.Mu,
                MoonSphere = moon.Sphere,
                Moon = moon.Orbit.StateAt,
                PlanetMu = moon.Parent.Mu,
                Axis = new Vec3(0.0, 0.0, 1.0),
                Periapsis = target,
            };
        }

        /// <summary>
        /// 0° не вышел нигде: плоский и дорогой больше не берётся. У Боба с низкой орбиты в эту дату
        /// ближайший проход даёт 748 м/с и 0,15°, это в пределах полутора обычных: берётся он, и
        /// «сошлось» ложно. Дороже - остался бы сам обычный, с настоящим наклонением у планеты.
        /// </summary>
        private static void CheckNearestWithoutFlat()
        {
            StockBody bop = Stock["bop"];
            ReturnLeg leg = StockLeg(bop, 97000.0, 0.0, 77.0, 6100000.0);
            leg.MoonSurface = bop.Low - 5000.0;
            ReturnPlan flat = MoonReturn.Plan(leg, 14309270.0, true);
            ReturnPlan plain = MoonReturn.Plan(leg, 14309270.0, false);
            True(string.Format("Боб: 0° не вышел - {0:0} м/с, {1:0.00}°", flat.DeltaV.Length, flat.Inclination),
                !flat.Converged && flat.Inclination >= MoonReturn.Flat && flat.Inclination < 1.0);
            True(string.Format("Боб: не дороже полутора обычных ({0:0} м/с)", plain.DeltaV.Length),
                flat.DeltaV.Length <= 1.5 * plain.DeltaV.Length);
            True("Боб: выше поверхности", MoonReturn.AboveSurface(leg, flat));
            Near("Боб: перицентр у Джула - заданный, км", (flat.Periapsis - 6000000.0) / 1000.0, 100.0, 1.0);
        }

        /// <summary>
        /// Цена расчёта: на странице обе цены считаются сами. Было до 20 тыс. вызовов орбит у Айка, стало около 5 тыс.
        /// У полярной орбиты сетка идёт на обе стороны, и у Минмуса на неудачные даты бывает до 59 тыс.
        /// </summary>
        private static void CheckFlatCost()
        {
            ReturnLeg leg = Counted(AuthorLeg(), null);
            int calls = OrbitCalls(leg, AuthorEarliest, true);
            True(string.Format("расчёт у Айка: {0} вызовов орбит", calls), calls < 8000);

            StockBody minmus = Stock["minmus"];
            leg = Counted(StockLeg(minmus, minmus.Low, 90.0, 0.0, 635000.0), null);
            calls = OrbitCalls(leg, 14309270.0, true);
            True(string.Format("расчёт у Минмуса с полярной орбиты: {0} вызовов", calls), calls < 75000);
        }
    }
}
