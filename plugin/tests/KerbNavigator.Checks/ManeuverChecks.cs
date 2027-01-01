using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Проверки операций «Построить манёвр» вкладки Kerb Maneuvers: форма
    /// орбиты и сроки до апсид и узлов, импульсы на апоцентр, перицентр,
    /// круговую орбиту и наклонение, гомановский переход на высоту и к цели.
    /// Ожидаемые числа - по формулам Гомана и vis-viva для круговых орбит у
    /// Кербина, расписаны в комментариях. Оси - правые, север - Z: прямая
    /// экваториальная орбита - r по X, v по Y.
    /// </summary>
    internal static partial class ManeuverChecks
    {
        private const double KerbinMu = 3.5316e12;
        private const double KerbinRadius = 600000.0;
        private const double MunMu = 6.5138398e10;
        private const double MunSma = 12000000.0;
        private const double MunSphere = 2429559.1;
        private const double MunRadius = 200000.0;

        /// <summary>Низкая орбита у Муны для проверки: радиус 200 км и 20 км над ним.</summary>
        private const double MunLowOrbit = 220000.0;

        private static readonly Vec3 North = new Vec3(0.0, 0.0, 1.0);

        /// <summary>Ось тяги в проверках конца разгона: остаток по ней - «вдоль оси».</summary>
        private static readonly Vec3 Axis = new Vec3(1.0, 0.0, 0.0);

        private static int _passed;
        private static int _failed;

        public static int Run()
        {
            Console.WriteLine("Проверки KerbNavigator.Domain.Maneuvers");
            Console.WriteLine(new string('=', 70));

            CheckShape();
            CheckApsides();
            CheckHeightsFromApsides();
            CheckHeightsAtMoment();
            CheckHeightsNearApsis();
            CheckHeightsJustPassed();
            CheckCircularize();
            CheckInclination();
            CheckAltitude();
            CheckVesselTarget();
            CheckMoonTarget();
            CheckMoonPlane();
            CheckAscent();
            CheckAttitude();
            CheckLanding();
            CheckDeorbitEnd();
            CheckLandingLevel();
            CheckRendezvous();
            CheckDocking();
            CheckGrab();
            CheckLongBurn();
            CheckCapture();
            CheckPlaneBurn();
            CheckAscentNodes();
            CheckNodeRefused();
            CheckSurface();
            CheckBurnTail();
            CheckTransferLeftover();
            CheckWarpTurn();
            CheckBurnSides();
            CheckSwingMeter();
            CheckCalm();
            CheckJitter();
            CheckGroundWatch();
            CheckWarpOver();
            CheckCoastFirst();
            CheckLastWarp();
            CheckAlarmBreak();
            CheckWarpNeighbours();
            CheckSasModes();
            CheckLongVessel();
            CheckAoaGuard();
            CheckKicks();
            CheckKicksOpenWindow();
            CheckMoonReturn();
            CheckMoonReturnFlat();
            CheckMoonDeparture();
            CheckLongCorrection();
            CheckMoonForm();
            CheckMoonPrice();
            CheckPlanetReturn();
            CheckCompactWindow();
            CheckPilotButtons();
            CheckPauseReminder();
            CheckNodeNote();
            CheckResearch();

            Console.WriteLine(new string('=', 70));
            Console.WriteLine(string.Format("Зелёных: {0}, красных: {1}", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        /// <summary>Круговая скорость на радиусе r у Кербина.</summary>
        private static double Circular(double r)
        {
            return Math.Sqrt(KerbinMu / r);
        }

        /// <summary>Скорость в перицентре r₁ эллипса с апоцентром r₂ - vis-viva: √(2μ·r₂/(r₁·(r₁ + r₂))).</summary>
        private static double AtPeriapsis(double r1, double r2)
        {
            return Math.Sqrt(2.0 * KerbinMu * r2 / (r1 * (r1 + r2)));
        }

        private static OrbitShape Equatorial(double r, double speed)
        {
            return OrbitShape.Of(new Vec3(r, 0.0, 0.0), new Vec3(0.0, speed, 0.0), KerbinMu, 0.0);
        }

        private static void CheckShape()
        {
            Console.WriteLine("Форма орбиты и сроки:");

            // 80 км: r = 680 км, T = 2π√(r³/μ) = 2π·√(3,14432e17/3,5316e12) = 2π·298,386 = 1 874,8 с.
            OrbitShape low = Equatorial(680000.0, Circular(680000.0));
            Near("период круговой 80 км, с", low.Period, 1874.8, 0.5);
            Near("перицентр круговой, м", low.Periapsis, 680000.0, 0.01);
            Near("апоцентр круговой, м", low.Apoapsis, 680000.0, 0.01);

            // Эллипс 80 × 250 км из перицентра: a = 765 км, T = 2π√(a³/μ) = 2 237,1 с.
            OrbitShape ellipse = Equatorial(680000.0, AtPeriapsis(680000.0, 850000.0));
            Near("апоцентр эллипса 80 × 250 км, м", ellipse.Apoapsis, 850000.0, 0.01);
            Near("период эллипса, с", ellipse.Period, 2237.1, 0.5);
            Near("перицентр - сейчас, с", ellipse.NextPeriapsis(0.0), 0.0, 1e-6);
            Near("апоцентр - через полпериода, с", ellipse.NextApoapsis(0.0), 0.5 * ellipse.Period, 1e-6);
            Near("перицентр не раньше 10 с - через виток, с", ellipse.NextPeriapsis(10.0), ellipse.Period, 1e-6);

            Vec3 r, v;
            double quarter = ellipse.NextAnomaly(0.5 * Math.PI, 0.0);
            ellipse.StateAt(quarter, out r, out v);
            Near("через срок до ν = 90° аппарат на 90°, °", Math.Atan2(r.Y, r.X) * 180.0 / Math.PI, 90.0, 1e-6);

            // Гипербола: 1,2 второй космической в перицентре. Апоцентра нет,
            // точка за 90° достижима, пройденный перицентр - нет.
            OrbitShape hyper = Equatorial(680000.0, 1.2 * Math.Sqrt(2.0) * Circular(680000.0));
            True("у гиперболы апоцентра нет", double.IsNaN(hyper.NextApoapsis(0.0)) && !hyper.Closed);
            double out90 = hyper.NextAnomaly(0.5 * Math.PI, 0.0);
            hyper.StateAt(out90, out r, out v);
            Near("гипербола: через срок до ν = 90° аппарат на 90°, °", Math.Atan2(r.Y, r.X) * 180.0 / Math.PI, 90.0, 1e-6);
            True("гипербола: пройденный перицентр - нет срока", double.IsNaN(hyper.NextPeriapsis(1.0)));

            // Наклонённая на 10° из восходящего узла: узел - сейчас, нисходящий - через полвитка.
            OrbitShape tilted = Tilted(680000.0, 10.0);
            Near("наклонение 10°, °", tilted.Inclination(North), 10.0, 1e-9);
            Near("восходящий узел - сейчас, с", tilted.NextNode(North, true, 0.0), 0.0, 1e-6);
            Near("нисходящий узел - через полвитка, с", tilted.NextNode(North, false, 0.0), 0.5 * tilted.Period, 1e-6);
            True("у экваториальной узлов нет", double.IsNaN(low.NextNode(North, true, 0.0)));
        }

        /// <summary>Круговая орбита радиуса r с наклонением i°, сейчас - в восходящем узле на оси X.</summary>
        private static OrbitShape Tilted(double r, double inclination)
        {
            double a = inclination * Math.PI / 180.0;
            double s = Circular(r);
            return OrbitShape.Of(new Vec3(r, 0.0, 0.0), new Vec3(0.0, s * Math.Cos(a), s * Math.Sin(a)), KerbinMu, 0.0);
        }

        private static void CheckApsides()
        {
            Console.WriteLine("Апоцентр и перицентр:");
            const double r1 = 680000.0;
            const double r2 = 850000.0;

            // В перицентре круговой 80 км апоцентр на 250 км: 2 402,2 − 2 278,9 = 123,3 м/с.
            Vec3 dv;
            Vec3 r = new Vec3(r1, 0.0, 0.0);
            Vec3 v = new Vec3(0.0, Circular(r1), 0.0);
            Same("апоцентр 250 км: посчитан", OrbitBurn.ToApoapsis(r, v, KerbinMu, r2, out dv), PlanTrouble.None);
            Near("апоцентр 250 км: импульс, м/с", dv.Length, AtPeriapsis(r1, r2) - Circular(r1), 0.01);
            Near("апоцентр 250 км: импульс по ходу, м/с", dv.Y, 123.3, 0.1);
            Near("апоцентр после, м", OrbitShape.Of(r, v + dv, KerbinMu, 0.0).Apoapsis, r2, 0.5);

            // В апоцентре эллипса 80 × 250 км перицентр на 250 км - скругление:
            // vₐ = √(2μ·r₁/(r₂·(r₁ + r₂))) = 1 921,8, круговая 2 038,3 - 116,5 м/с.
            double atApo = Math.Sqrt(2.0 * KerbinMu * r1 / (r2 * (r1 + r2)));
            Vec3 ra = new Vec3(-r2, 0.0, 0.0);
            Vec3 va = new Vec3(0.0, -atApo, 0.0);
            Same("перицентр 250 км в апоцентре: посчитан", OrbitBurn.ToPeriapsis(ra, va, KerbinMu, r2, out dv), PlanTrouble.None);
            Near("перицентр 250 км: импульс, м/с", dv.Length, Circular(r2) - atApo, 0.01);
            Near("перицентр после, м", OrbitShape.Of(ra, va + dv, KerbinMu, 0.0).Periapsis, r2, 0.5);

            // Апоцентр, равный точке разгона: в перицентре эллипса - скругление на 80 км.
            Vec3 vp = new Vec3(0.0, AtPeriapsis(r1, r2), 0.0);
            OrbitBurn.ToApoapsis(r, vp, KerbinMu, r1, out dv);
            True("апоцентр на высоту перицентра - орбита круговая", OrbitShape.Of(r, vp + dv, KerbinMu, 0.0).Eccentricity < 1e-6);

            Same("апоцентр ниже точки разгона - нельзя", OrbitBurn.ToApoapsis(r, v, KerbinMu, r1 - 1000.0, out dv),
                PlanTrouble.BelowBurn);
            Same("перицентр выше точки разгона - нельзя", OrbitBurn.ToPeriapsis(r, v, KerbinMu, r1 + 1000.0, out dv),
                PlanTrouble.AboveBurn);

            // Вне апсиды, с радиальной скоростью: апсида всё равно та, что просили,
            // а радиальная скорость не меняется.
            OrbitShape ellipse = Equatorial(r1, AtPeriapsis(r1, r2));
            Vec3 rq, vq;
            ellipse.StateAt(ellipse.NextAnomaly(1.0, 0.0), out rq, out vq);
            OrbitBurn.ToApoapsis(rq, vq, KerbinMu, 1000000.0, out dv);
            Near("вне апсиды: апоцентр 400 км, м", OrbitShape.Of(rq, vq + dv, KerbinMu, 0.0).Apoapsis, 1000000.0, 1.0);
            Near("вне апсиды: радиальная скорость та же, м/с", Vec3.Dot(dv, rq) / rq.Length, 0.0, 1e-9);
            OrbitBurn.ToPeriapsis(rq, vq, KerbinMu, 650000.0, out dv);
            Near("вне апсиды: перицентр 50 км, м", OrbitShape.Of(rq, vq + dv, KerbinMu, 0.0).Periapsis, 650000.0, 1.0);

            // Отвесно вверх быстрее второй космической - апоцентра не сделать.
            Same("быстрее второй космической вверх - нельзя",
                OrbitBurn.ToApoapsis(r, new Vec3(2.0 * Circular(r1), 1.0, 0.0), KerbinMu, r2, out dv), PlanTrouble.Escape);
        }

        /// <summary>Скорость на орбите с такими апсидами от центра: v² = 2μ·(1/r − 1/(Ra + Rp)).</summary>
        private static double VisViva(double mu, double r, double ra, double rp)
        {
            return Math.Sqrt(2.0 * mu * (1.0 / r - 1.0 / (ra + rp)));
        }

        /// <summary>Орбита после узлов плана: один или два.</summary>
        private static OrbitShape AfterPlan(OrbitShape orbit, HeightsPlan plan)
        {
            if (plan.Both)
            {
                return Apply(orbit, plan.First, plan.Second);
            }
            Vec3 r, v;
            orbit.StateAt(plan.First.Time, out r, out v);
            return OrbitShape.Of(r, v + plan.First.DeltaV, orbit.Mu, plan.First.Time);
        }

        /// <summary>
        /// «Изменить высоту орбиты» из апсид (2026-11-03): что в полях, то и выйдет. Одна высота - один
        /// узел в противоположной апсиде, обе - два, из той апсиды, откуда дешевле. Ожидания - vis-viva:
        /// оба порядка посчитаны здесь же, по формуле, а не функцией, которую проверяем. Айк: μ
        /// 1,8568e10, радиус 130 км; орбита 100 × 30 км - полвитка 1 985,3 с.
        /// </summary>
        private static void CheckHeightsFromApsides()
        {
            Console.WriteLine("Высота орбиты, из апсид:");
            const double mu = 1.8568369e10;
            const double ground = 130000.0;
            const double rp = ground + 30000.0;
            const double ra = ground + 100000.0;
            OrbitShape oval = OrbitShape.Of(new Vec3(rp, 0.0, 0.0), new Vec3(0.0, VisViva(mu, rp, ra, rp), 0.0), mu, 0.0);
            double none = double.NaN;

            // Только апоцентр - узел в перицентре, перицентр на месте.
            double up = ground + 150000.0;
            HeightsPlan plan = OrbitBurn.Heights(oval, none, 0.0, up, none);
            Same("апоцентр 150 км: посчитан", plan.Trouble, PlanTrouble.None);
            Same("один узел в перицентре", plan.Way, HeightsWay.AtPeriapsis);
            True("один", !plan.Both);
            Near("узел - сейчас, в перицентре, с", plan.First.Time, 0.0, 1e-6);
            Near("по ходу, м/с", plan.First.NodeDeltaV.Z, VisViva(mu, rp, up, rp) - VisViva(mu, rp, ra, rp), 0.001);
            OrbitShape done = AfterPlan(oval, plan);
            Near("апоцентр 150 км, м", done.Apoapsis - ground, 150000.0, 0.01);
            Near("перицентр прежний, м", done.Periapsis - ground, 30000.0, 0.01);

            plan = OrbitBurn.Heights(oval, none, 100.0, up, none);
            Near("перицентр только что прошли: не ждать виток, с", plan.First.Time, 100.0, 1e-6);
            plan = OrbitBurn.Heights(oval, none, 0.45 * oval.Period, up, none);
            Near("у апоцентра сразу намного дороже - следующий перицентр, с", plan.First.Time, oval.Period, 1e-6);

            // Только перицентр - узел в апоцентре, апоцентр на месте.
            double high = ground + 60000.0;
            plan = OrbitBurn.Heights(oval, none, 0.0, none, high);
            Same("перицентр 60 км: один узел в апоцентре", plan.Way, HeightsWay.AtApoapsis);
            True("один", !plan.Both);
            Near("через полвитка, с", plan.First.Time, 1985.3, 0.5);
            Near("по ходу, м/с", plan.First.NodeDeltaV.Z, VisViva(mu, ra, ra, high) - VisViva(mu, ra, ra, rp), 0.001);
            done = AfterPlan(oval, plan);
            Near("перицентр 60 км, м", done.Periapsis - ground, 60000.0, 0.01);
            Near("апоцентр прежний, м", done.Apoapsis - ground, 100000.0, 0.01);

            // Перицентр под поверхностью: посадка, высота из поля как есть.
            double under = ground - 20000.0;
            plan = OrbitBurn.Heights(oval, none, 0.0, none, under);
            Same("перицентр под поверхность: посчитан", plan.Trouble, PlanTrouble.None);
            Near("в итоге он, м", AfterPlan(oval, plan).Periapsis, under, 0.01);

            // Обе: узлов два, порядок - где дешевле; разница меньше 1 % - что раньше, а раньше сейчас перицентр.
            // Из перицентра и из апоцентра, м/с: 150 × 60 км - 26,29 и 26,96; 80 × 20 - 12,11 и 11,99 (1 %);
            // 150 × 20 - 18,86 и 19,32; 80 × 60 - 20,31 и 19,72.
            HeightsWay[] ways =
                { HeightsWay.PeriapsisFirst, HeightsWay.PeriapsisFirst, HeightsWay.PeriapsisFirst, HeightsWay.ApoapsisFirst };
            double[,] goals =
            {
                { ground + 150000.0, ground + 60000.0 }, // обе выше
                { ground + 80000.0, ground + 20000.0 }, // обе ниже
                { ground + 150000.0, ground + 20000.0 }, // шире
                { ground + 80000.0, ground + 60000.0 }, // уже
            };
            for (int i = 0; i < goals.GetLength(0); i++)
            {
                double a = goals[i, 0];
                double p = goals[i, 1];
                string name = ((a - ground) / 1000.0).ToString("0") + " × " + ((p - ground) / 1000.0).ToString("0") + " км";
                double fromPe = Math.Abs(VisViva(mu, rp, a, rp) - VisViva(mu, rp, ra, rp))
                    + Math.Abs(VisViva(mu, a, a, p) - VisViva(mu, a, a, rp));
                double fromAp = Math.Abs(VisViva(mu, ra, ra, p) - VisViva(mu, ra, ra, rp))
                    + Math.Abs(VisViva(mu, p, a, p) - VisViva(mu, p, ra, p));
                plan = OrbitBurn.Heights(oval, none, 0.0, a, p);
                Same(name + ": посчитан", plan.Trouble, PlanTrouble.None);
                True(name + ": два узла", plan.Both);
                Same(name + ": откуда", plan.Way, ways[i]);
                Near(name + ": всего, м/с", plan.Cost, ways[i] == HeightsWay.PeriapsisFirst ? fromPe : fromAp, 0.01);
                done = AfterPlan(oval, plan);
                Near(name + ": апоцентр, м", done.Apoapsis, a, 0.1);
                Near(name + ": перицентр, м", done.Periapsis, p, 0.1);
                True(name + ": второй узел позже первого", plan.Second.Time > plan.First.Time);
            }

            // Вся новая орбита выше апоцентра - только из перицентра, ниже перицентра - только из апоцентра.
            plan = OrbitBurn.Heights(oval, none, 0.0, ground + 300000.0, ground + 200000.0);
            Same("300 × 200 км: из перицентра", plan.Way, HeightsWay.PeriapsisFirst);
            done = AfterPlan(oval, plan);
            Near("апоцентр 300 км, м", done.Apoapsis - ground, 300000.0, 0.1);
            Near("перицентр 200 км, м", done.Periapsis - ground, 200000.0, 0.1);
            plan = OrbitBurn.Heights(oval, none, 0.0, ground + 20000.0, ground + 10000.0);
            Same("20 × 10 км: из апоцентра", plan.Way, HeightsWay.ApoapsisFirst);
            done = AfterPlan(oval, plan);
            Near("апоцентр 20 км, м", done.Apoapsis - ground, 20000.0, 0.1);
            Near("перицентр 10 км, м", done.Periapsis - ground, 10000.0, 0.1);

            // Цены почти равны - ждать незачем: из той апсиды, что раньше.
            double a2 = ground + 100500.0;
            double p2 = ground + 29500.0;
            plan = OrbitBurn.Heights(oval, none, 0.0, a2, p2);
            Same("почти поровну, сейчас перицентр: из него", plan.Way, HeightsWay.PeriapsisFirst);
            plan = OrbitBurn.Heights(oval, none, 100.0, a2, p2);
            Same("почти поровну, перицентр прошли: из апоцентра", plan.Way, HeightsWay.ApoapsisFirst);

            // Заданы обе, перицентр выше апоцентра - не орбита.
            plan = OrbitBurn.Heights(oval, none, 0.0, ground + 50000.0, ground + 60000.0);
            Same("перицентр выше апоцентра: нельзя", plan.Trouble, PlanTrouble.Crossed);

            // Одна высота по ту сторону всей орбиты - круговая на ней (Айк 81 × 84, случай автора).
            double low = ground + 81100.0;
            double top = ground + 83700.0;
            OrbitShape ike = OrbitShape.Of(new Vec3(low, 0.0, 0.0), new Vec3(0.0, VisViva(mu, low, top, low), 0.0), mu, 0.0);
            double wanted = ground + 50000.0;
            plan = OrbitBurn.Heights(ike, none, 0.0, wanted, none);
            True("апоцентр 50 км: круговая", plan.Rounded);
            Same("из апоцентра", plan.Way, HeightsWay.ApoapsisFirst);
            Near("всего, м/с", plan.Cost, VisViva(mu, top, top, low) - VisViva(mu, top, top, wanted)
                + VisViva(mu, wanted, top, wanted) - VisViva(mu, wanted, wanted, wanted), 0.01);
            done = AfterPlan(ike, plan);
            Near("апоцентр 50 км, м", done.Apoapsis - ground, 50000.0, 0.1);
            Near("перицентр тоже, м", done.Periapsis - ground, 50000.0, 0.1);
            plan = OrbitBurn.Heights(ike, none, 0.0, none, ground + 120000.0);
            True("перицентр 120 км: круговая", plan.Rounded);
            Same("из перицентра", plan.Way, HeightsWay.PeriapsisFirst);
            done = AfterPlan(ike, plan);
            Near("перицентр 120 км, м", done.Periapsis - ground, 120000.0, 0.1);
            Near("апоцентр тоже, м", done.Apoapsis - ground, 120000.0, 0.1);
        }

        /// <summary>
        /// «Изменить высоту орбиты» через N секунд (2026-11-03). Точка между новыми высотами - один узел и
        /// ровно такая орбита, с радиальной составляющей: прежде импульс был горизонтальным, и вторая апсида
        /// сдвигалась сама. Точка вне их - как пилот (2026-11-01; прежде отказ «Апоцентр не может быть ниже
        /// точки разгона»). Случай автора - Айк 81,1 × 83,7 км, апоцентр 50 км через 60 с: в точке разгона
        /// (211,1 км от центра) 297,48 → 284,54 м/с, в новом перицентре 333,71 → круговая 321,18.
        /// </summary>
        private static void CheckHeightsAtMoment()
        {
            Console.WriteLine("Высота орбиты, через N секунд:");
            const double mu = 1.8568369e10;
            const double ground = 130000.0;
            const double low = ground + 81100.0;
            const double top = ground + 83700.0;
            const double rp = ground + 30000.0;
            const double ra = ground + 100000.0;
            OrbitShape ike = OrbitShape.Of(new Vec3(low, 0.0, 0.0), new Vec3(0.0, VisViva(mu, low, top, low), 0.0), mu, 0.0);
            OrbitShape fromPe = OrbitShape.Of(new Vec3(rp, 0.0, 0.0), new Vec3(0.0, VisViva(mu, rp, ra, rp), 0.0), mu, 0.0);
            OrbitShape fromAp = OrbitShape.Of(new Vec3(ra, 0.0, 0.0), new Vec3(0.0, VisViva(mu, ra, ra, rp), 0.0), mu, 0.0);
            double none = double.NaN;

            HeightsPlan plan = OrbitBurn.Heights(ike, 60.0, 0.0, ground + 50000.0, none);
            Same("Айк 81 × 84 км, апоцентр 50 км через 60 с: посчитан", plan.Trouble, PlanTrouble.None);
            Same("вся орбита выше - два узла", plan.Way, HeightsWay.Twice);
            True("и круговая", plan.Rounded);
            Near("первый - в выбранный момент, с", plan.First.Time, 60.0, 1e-9);
            Near("первый опускает перицентр - против хода, м/с", plan.First.NodeDeltaV.Z, -12.94, 0.05);
            Near("второй - против хода, м/с", plan.Second.NodeDeltaV.Z, -12.53, 0.05);
            // Полвитка переходного эллипса 211,1 × 180 км: a = 195,55 км, T/2 =
            // 1 993,7 с. И ещё 4,5 с: через 60 с после перицентра аппарат ещё
            // поднимается (0,15 м/с), и апоцентр переходной - чуть впереди:
            // sin Δν = vr·h/(μ·e) = 0,0061, Δν / (h/r²) = 0,0061 / 1,35e-3.
            Near("второй - через полвитка переходной и 4,5 с, с", plan.Second.Time - plan.First.Time, 1998.2, 0.5);
            OrbitShape done = AfterPlan(ike, plan);
            Near("после обоих - апоцентр 50 км, м", done.Apoapsis - ground, 50000.0, 1.0);
            Near("после обоих - перицентр тоже 50 км: круговая, м", done.Periapsis - ground, 50000.0, 1.0);
            Near("всего, м/с", plan.Cost, 25.47, 0.1);

            plan = OrbitBurn.Heights(ike, 60.0, 0.0, none, ground + 120000.0);
            Same("Айк 81 × 84 км, перицентр 120 км через 60 с: два узла", plan.Way, HeightsWay.Twice);
            done = AfterPlan(ike, plan);
            Near("после обоих - перицентр 120 км, м", done.Periapsis - ground, 120000.0, 1.0);
            Near("после обоих - апоцентр 120 км: круговая, м", done.Apoapsis - ground, 120000.0, 1.0);

            // Над новым апоцентром, перицентр и так нужный - узел незачем: переносится в него.
            // 100 × 30 км из апоцентра, апоцентр 50 км: 369,98 → 350,54 м/с.
            plan = OrbitBurn.Heights(fromAp, 0.0, 0.0, ground + 50000.0, none);
            Same("100 × 30 км, апоцентр 50 км из апоцентра: узел перенесён в перицентр", plan.Way, HeightsWay.AtPeriapsis);
            Near("через полвитка, с", plan.First.Time, 1985.3, 0.5);
            Near("против хода, м/с", plan.First.NodeDeltaV.Z, -19.44, 0.05);
            done = AfterPlan(fromAp, plan);
            Near("апоцентр 50 км, м", done.Apoapsis - ground, 50000.0, 1.0);
            Near("перицентр прежний, м", done.Periapsis - ground, 30000.0, 1.0);

            // Зеркально: 100 × 30 км из перицентра, перицентр 80 км: 257,38 → 277,60 м/с в апоцентре.
            plan = OrbitBurn.Heights(fromPe, 0.0, 0.0, none, ground + 80000.0);
            Same("100 × 30 км, перицентр 80 км из перицентра: узел перенесён в апоцентр", plan.Way, HeightsWay.AtApoapsis);
            Near("через полвитка, с", plan.First.Time, 1985.3, 0.5);
            Near("по ходу, м/с", plan.First.NodeDeltaV.Z, 20.23, 0.05);

            // Точка между новыми высотами - один узел, ровно такая орбита: на подъёме и на спуске.
            foreach (double t in new[] { 1000.0, 3000.0 })
            {
                string when = "через " + t.ToString("0") + " с: ";
                plan = OrbitBurn.Heights(fromPe, t, 0.0, ground + 150000.0, none);
                Same(when + "апоцентр 150 км - один узел", plan.Way, HeightsWay.Direct);
                Near(when + "в выбранный момент, с", plan.First.Time, t, 1e-9);
                done = AfterPlan(fromPe, plan);
                Near(when + "апоцентр 150 км, м", done.Apoapsis - ground, 150000.0, 0.01);
                Near(when + "перицентр прежний, м", done.Periapsis - ground, 30000.0, 0.01);
                Vec3 r, v;
                fromPe.StateAt(t, out r, out v);
                True(when + "в ту же сторону по высоте", Vec3.Dot(r, v) * Vec3.Dot(r, v + plan.First.DeltaV) > 0.0);

                plan = OrbitBurn.Heights(fromPe, t, 0.0, none, ground + 20000.0);
                Same(when + "перицентр 20 км - один узел", plan.Way, HeightsWay.Direct);
                done = AfterPlan(fromPe, plan);
                Near(when + "перицентр 20 км, м", done.Periapsis - ground, 20000.0, 0.01);
                Near(when + "апоцентр прежний, м", done.Apoapsis - ground, 100000.0, 0.01);

                plan = OrbitBurn.Heights(fromPe, t, 0.0, ground + 150000.0, ground + 20000.0);
                Same(when + "обе высоты - один узел", plan.Way, HeightsWay.Direct);
                done = AfterPlan(fromPe, plan);
                Near(when + "апоцентр 150 км, м", done.Apoapsis - ground, 150000.0, 0.01);
                Near(when + "перицентр 20 км, м", done.Periapsis - ground, 20000.0, 0.01);
            }

            // Обе новые, точка вне их - два узла, и всё равно ровно такая орбита.
            plan = OrbitBurn.Heights(fromPe, 1000.0, 0.0, ground + 20000.0, ground + 10000.0);
            Same("вся новая орбита ниже точки: два узла", plan.Way, HeightsWay.Twice);
            Near("первый - в выбранный момент, с", plan.First.Time, 1000.0, 1e-9);
            done = AfterPlan(fromPe, plan);
            Near("апоцентр 20 км, м", done.Apoapsis - ground, 20000.0, 0.1);
            Near("перицентр 10 км, м", done.Periapsis - ground, 10000.0, 0.1);
            plan = OrbitBurn.Heights(fromPe, 1000.0, 0.0, ground + 300000.0, ground + 200000.0);
            Same("вся новая орбита выше точки: два узла", plan.Way, HeightsWay.Twice);
            done = AfterPlan(fromPe, plan);
            Near("апоцентр 300 км, м", done.Apoapsis - ground, 300000.0, 0.1);
            Near("перицентр 200 км, м", done.Periapsis - ground, 200000.0, 0.1);

            // Незамкнутая: апоцентра нет. Из самой апсиды ставить нечего, через N с - перицентр как прежде.
            OrbitShape hyper = Equatorial(680000.0, 1.1 * Math.Sqrt(2.0) * Circular(680000.0));
            Same("с гиперболы перицентр выше точки - нельзя",
                OrbitBurn.Heights(hyper, 0.0, 0.0, none, 700000.0).Trouble, PlanTrouble.AboveBurn);
            plan = OrbitBurn.Heights(hyper, 0.0, 0.0, none, 650000.0);
            Same("перицентр ниже - горизонтальным импульсом", plan.Way, HeightsWay.Direct);
            Near("перицентр 650 км от центра, м", AfterPlan(hyper, plan).Periapsis, 650000.0, 0.01);
            Same("перицентр из апсид - нужен апоцентр",
                OrbitBurn.Heights(hyper, none, 0.0, none, 650000.0).Trouble, PlanTrouble.NeedClosed);
            plan = OrbitBurn.Heights(hyper, none, 0.0, 2000000.0, none);
            Same("апоцентр с гиперболы - один узел в перицентре", plan.Way, HeightsWay.AtPeriapsis);
            done = AfterPlan(hyper, plan);
            Near("апоцентр, м", done.Apoapsis, 2000000.0, 0.1);
            Near("перицентр прежний, м", done.Periapsis, 680000.0, 0.1);
            plan = OrbitBurn.Heights(hyper, none, 0.0, 2000000.0, 650000.0);
            Same("обе с гиперболы - из перицентра", plan.Way, HeightsWay.PeriapsisFirst);
            done = AfterPlan(hyper, plan);
            Near("апоцентр, м", done.Apoapsis, 2000000.0, 0.1);
            Near("перицентр, м", done.Periapsis, 650000.0, 0.1);
            plan = OrbitBurn.Heights(hyper, none, 0.0, 650000.0, none);
            True("апоцентр ниже перицентра гиперболы: круговая", plan.Rounded);
            done = AfterPlan(hyper, plan);
            Near("апоцентр, м", done.Apoapsis, 650000.0, 0.1);
            Near("перицентр, м", done.Periapsis, 650000.0, 0.1);
            Same("перицентр гиперболы пройден - некуда",
                OrbitBurn.Heights(hyper, none, 1000.0, 2000000.0, none).Trouble, PlanTrouble.NoPeriapsis);
            plan = OrbitBurn.Heights(hyper, 1000.0, 0.0, 4000000.0, none);
            Same("апоцентр с гиперболы через N с - один узел", plan.Way, HeightsWay.Direct);
            done = AfterPlan(hyper, plan);
            Near("апоцентр, м", done.Apoapsis, 4000000.0, 0.1);
            Near("перицентр прежний, м", done.Periapsis, 680000.0, 0.1);

            // Импульс на форму: падает отвесно или точка вне новых высот - нельзя.
            Vec3 dv;
            Same("падает отвесно: нельзя",
                OrbitBurn.ToShape(new Vec3(700000.0, 0.0, 0.0), new Vec3(-100.0, 0.0, 0.0), KerbinMu, 800000.0, 650000.0, out dv), PlanTrouble.Radial);
            Same("точка выше апоцентра: нельзя",
                OrbitBurn.ToShape(new Vec3(700000.0, 0.0, 0.0), new Vec3(0.0, 2000.0, 0.0), KerbinMu, 690000.0, 650000.0, out dv), PlanTrouble.BelowBurn);
            Same("точка ниже перицентра: нельзя",
                OrbitBurn.ToShape(new Vec3(700000.0, 0.0, 0.0), new Vec3(0.0, 2000.0, 0.0), KerbinMu, 800000.0, 710000.0, out dv), PlanTrouble.AboveBurn);
        }

        /// <summary>
        /// «Изменить высоту орбиты»: одна высота чуть за апсидой - та же высота (2026-11-04, снимок автора).
        /// Дюна: μ 3,0136321e11, радиус 320 км; 2 839,43 × 62,3972 км, период 7 ч 29 мин 33 с, перицентр через
        /// 34 мин 52 с. В поле «Апоцентр» 62 км, перицентр не трогали. Прежде - точно по полю, два узла: через
        /// 4 ч 20 мин на 0,07 м/с и через 8 ч 4 мин на 298,23. Теперь один, через 34 мин 52 с, на 298,01, и
        /// круговая на 62,4 км. Импульсы ожидаются по vis-viva, сроки - от перицентра и полупериода.
        /// </summary>
        private static void CheckHeightsJustPassed()
        {
            Console.WriteLine("Высота орбиты, лучшую апсиду только что прошли:");
            // Случай автора 2027-01-01: после возврата с Муны, 100 × 11 367,8 км у Кербина, перицентр на 38 км.
            const double mu = 3.5316e12;
            const double ground = 600000.0;
            const double rp = ground + 100000.0;
            const double ra = ground + 11367800.0;
            const double low = ground + 38000.0;
            const double air = ground + 70000.0;
            double none = double.NaN;
            // Время 0 - апоцентр.
            OrbitShape orbit = OrbitShape.Of(new Vec3(-ra, 0.0, 0.0), new Vec3(0.0, -VisViva(mu, ra, ra, rp), 0.0), mu, 0.0);
            Near("период из журнала: до апоцентра 52 986 с, прошло 311, с", orbit.Period, 53297.0, 2.0);

            HeightsPlan plan = OrbitBurn.Heights(orbit, none, 371.0, none, low, air);
            Same("прошли апоцентр: узел сразу", plan.Way, HeightsWay.Soon);
            True("один", plan.Trouble == PlanTrouble.None && !plan.Both);
            Near("через минуту, а не через виток, с", plan.First.Time, 371.0, 1e-9);
            Near("столько же, сколько в апоцентре, м/с", plan.Cost, 7.76, 0.02);
            OrbitShape done = AfterPlan(orbit, plan);
            Near("вышло: перицентр 38 км, м", done.Periapsis - ground, 38000.0, 0.5);
            Near("вышло: апоцентр прежний, м", done.Apoapsis - ground, 11367800.0, 5.0);

            // Семь часов после апоцентра: перицентр рядом, сразу - в шесть раз дороже.
            plan = OrbitBurn.Heights(orbit, none, 25200.0, none, low, air);
            Same("у перицентра: ждать апоцентр", plan.Way, HeightsWay.AtApoapsis);
            True("и предупредить: виток впереди", plan.NextOrbit);
            True("сразу - впятеро дороже", plan.NowCost > 5.0 * plan.Cost);
            Near("следующий апоцентр, с", plan.First.Time, orbit.Period, 1e-3);
            plan = OrbitBurn.Heights(orbit, none, orbit.Period - 900.0, none, low, air);
            Same("перед апоцентром: в нём", plan.Way, HeightsWay.AtApoapsis);
            True("ждать меньше полувитка: без предупреждения", !plan.NextOrbit);
            // Перед перицентром на 100 км поднимают его до 500 км: сразу нельзя, апоцентр - через полвитка с лишним.
            plan = OrbitBurn.Heights(orbit, none, 0.5 * orbit.Period - 60.0, none, ground + 500000.0, air);
            True("сразу нельзя: только предупреждение", plan.NextOrbit && double.IsNaN(plan.NowCost));

            // Где точку выбирают клик или Гоман: апоцентр только что прошли - он на следующем витке, перицентр - нет.
            NodePlan first, second;
            bool both;
            Hohmann.ToAltitude(orbit, low, 371.0, out first, out second, out both);
            True("гоман вниз после апоцентра: виток впереди", OrbitBurn.NextOrbit(orbit, first.Time, 371.0));
            True("скругление в апоцентре: виток впереди", OrbitBurn.NextOrbit(orbit, orbit.NextApoapsis(371.0), 371.0));
            True("в перицентре: раньше полувитка", !OrbitBurn.NextOrbit(orbit, orbit.NextPeriapsis(371.0), 371.0));

            // Зеркально: прошли перицентр и поднимают апоцентр.
            plan = OrbitBurn.Heights(orbit, none, 0.5 * orbit.Period + 60.0, ra + 100000.0, none, air);
            Same("прошли перицентр: узел сразу", plan.Way, HeightsWay.Soon);
            Near("вышло: апоцентр выше на 100 км, м", AfterPlan(orbit, plan).Apoapsis - ra, 100000.0, 5.0);
        }

        private static void CheckHeightsNearApsis()
        {
            Console.WriteLine("Высота орбиты, чуть за апсидой:");
            const double mu = 3.0136321e11;
            const double ground = 320000.0;
            const double rp = ground + 62397.2;
            const double ra = ground + 2839430.0;
            double none = double.NaN;
            OrbitShape duna = OrbitShape.Of(new Vec3(rp, 0.0, 0.0), new Vec3(0.0, VisViva(mu, rp, ra, rp), 0.0), mu, 2092.0);
            Near("орбита со снимка: период 7 ч 29 мин 33 с, с", duna.Period, 26973.0, 1.0);

            HeightsPlan plan = OrbitBurn.Heights(duna, none, 0.0, ground + 62000.0, none);
            Same("апоцентр 62 км: посчитан", plan.Trouble, PlanTrouble.None);
            Same("один узел в перицентре", plan.Way, HeightsWay.AtPeriapsis);
            True("один", !plan.Both);
            True("с пометкой для окна", plan.Kept);
            Near("через 34 мин 52 с, с", plan.First.Time, 2092.0, 1e-3);
            Near("против хода, до круговой, м/с", plan.First.NodeDeltaV.Z, VisViva(mu, rp, rp, rp) - VisViva(mu, rp, ra, rp), 0.001);
            Near("обещано окну: 62,4 км, а не 62, м", plan.Periapsis - ground, 62397.2, 1e-6);
            OrbitShape done = AfterPlan(duna, plan);
            Near("вышло: апоцентр, м", done.Apoapsis - ground, 62397.2, 0.1);
            Near("вышло: перицентр, м", done.Periapsis - ground, 62397.2, 0.1);
            plan = OrbitBurn.Heights(duna, none, 3000.0, ground + 62000.0, none);
            Same("перицентр уже прошли: всё равно в перицентре", plan.Way, HeightsWay.AtPeriapsis);
            Near("в следующем, через виток, с", plan.First.Time, 2092.0 + duna.Period, 1e-3);

            // Обе тронуты - что в полях, то и выйдет: так получают ровно 62 км.
            plan = OrbitBurn.Heights(duna, none, 0.0, ground + 62000.0, ground + 62000.0);
            Same("обе по 62 км: из апоцентра", plan.Way, HeightsWay.ApoapsisFirst);
            True("два узла, без пометки", plan.Both && !plan.Kept);
            Near("первый через 4 ч 20 мин, с", plan.First.Time, 2092.0 + 0.5 * duna.Period, 1e-3);
            done = AfterPlan(duna, plan);
            Near("вышло: апоцентр 62 км, м", done.Apoapsis - ground, 62000.0, 0.1);
            Near("вышло: перицентр 62 км, м", done.Periapsis - ground, 62000.0, 0.1);
            Same("обе, перицентр 62,3 км выше апоцентра 62 км: нельзя",
                OrbitBurn.Heights(duna, none, 0.0, ground + 62000.0, ground + 62300.0).Trouble, PlanTrouble.Crossed);

            // Чуть выше перицентра орбита не переворачивается: как обычно, точно по полю.
            plan = OrbitBurn.Heights(duna, none, 0.0, ground + 62400.0, none);
            Same("апоцентр 62,4 км, над перицентром: узел в перицентре", plan.Way, HeightsWay.AtPeriapsis);
            True("один, без пометки", !plan.Both && !plan.Kept && !plan.Rounded);
            Near("вышло: апоцентр 62,4 км, м", AfterPlan(duna, plan).Apoapsis - ground, 62400.0, 0.1);

            // Через N с - та же высота: узел переносится в апсиду, как при апоцентре ровно на перицентр.
            plan = OrbitBurn.Heights(duna, 60.0, 0.0, ground + 62000.0, none);
            Same("через 60 с: узел перенесён в перицентр", plan.Way, HeightsWay.AtPeriapsis);
            True("один и с пометкой", !plan.Both && plan.Kept);
            Near("через 34 мин 52 с, с", plan.First.Time, 2092.0, 1e-3);
            Near("вышло: апоцентр, м", AfterPlan(duna, plan).Apoapsis - ground, 62397.2, 0.1);

            // Зеркально: перицентр на 300 м выше апоцентра - узел в апоцентре, круговая на его высоте.
            const double low = ground + 30000.0;
            const double top = ground + 62400.0;
            OrbitShape oval = OrbitShape.Of(new Vec3(low, 0.0, 0.0), new Vec3(0.0, VisViva(mu, low, top, low), 0.0), mu, 300.0);
            plan = OrbitBurn.Heights(oval, none, 0.0, none, ground + 62700.0);
            Same("перицентр 62,7 км над апоцентром 62,4: узел в апоцентре", plan.Way, HeightsWay.AtApoapsis);
            True("один и с пометкой", !plan.Both && plan.Kept);
            Near("через полвитка, с", plan.First.Time, 300.0 + 0.5 * oval.Period, 1e-3);
            Near("по ходу, до круговой, м/с", plan.First.NodeDeltaV.Z, VisViva(mu, top, top, top) - VisViva(mu, top, top, low), 0.001);
            Near("обещано окну: 62,4 км, а не 62,7, м", plan.Periapsis - ground, 62400.0, 1e-6);
            done = AfterPlan(oval, plan);
            Near("вышло: апоцентр, м", done.Apoapsis - ground, 62400.0, 0.1);
            Near("вышло: перицентр, м", done.Periapsis - ground, 62400.0, 0.1);
            plan = OrbitBurn.Heights(oval, 60.0, 0.0, none, ground + 62700.0);
            Same("через 60 с: узел перенесён в апоцентр", plan.Way, HeightsWay.AtApoapsis);
            True("один и с пометкой", !plan.Both && plan.Kept);

            // Граница - километр: у тела с Муну и больше он меньше 0,5 % расстояния от центра.
            plan = OrbitBurn.Heights(duna, none, 0.0, rp - 999.0, none);
            True("на 999 м ниже перицентра: та же высота", plan.Kept && !plan.Both);
            plan = OrbitBurn.Heights(duna, none, 0.0, rp - 1001.0, none);
            True("на 1 001 м: другая, два узла", !plan.Kept && plan.Both);
            Near("вышло точно по полю, м", AfterPlan(duna, plan).Periapsis, rp - 1001.0, 0.1);

            // У маленьких тел - 0,5 %: Минмус, 10 км над поверхностью - 70 км от центра, граница 350 м.
            const double minmusMu = 1.7658e9;
            OrbitShape minmus = OrbitShape.Of(new Vec3(70000.0, 0.0, 0.0),
                new Vec3(0.0, VisViva(minmusMu, 70000.0, 160000.0, 70000.0), 0.0), minmusMu, 0.0);
            True("Минмус, на 349 м ниже перицентра: та же высота",
                OrbitBurn.Heights(minmus, none, 0.0, 70000.0 - 349.0, none).Kept);
            plan = OrbitBurn.Heights(minmus, none, 0.0, 70000.0 - 351.0, none);
            True("Минмус, на 351 м: другая, два узла", !plan.Kept && plan.Both);

            // Вторая апсида рядом - разница и есть вся работа, и один узел её не сделал бы: круговая 62,4 км
            // и апоцентр 62 - узел на ноль м/с. Граница: вторая апсида дальше двух таких разниц, иначе
            // поправка стоила бы больше самого узла. 400 м разницы - 800 м.
            const double round = ground + 62400.0;
            OrbitShape circle = OrbitShape.Of(new Vec3(round, 0.0, 0.0), new Vec3(0.0, VisViva(mu, round, round, round), 0.0), mu, 100.0);
            plan = OrbitBurn.Heights(circle, none, 0.0, round - 400.0, none);
            True("круговая 62,4 км, апоцентр 62: два узла, точно по полю", plan.Both && !plan.Kept);
            done = AfterPlan(circle, plan);
            Near("вышло: апоцентр 62 км, м", done.Apoapsis, round - 400.0, 0.1);
            Near("вышло: перицентр 62 км, м", done.Periapsis, round - 400.0, 0.1);
            foreach (double far in new[] { 790.0, 810.0 })
            {
                OrbitShape almost = OrbitShape.Of(new Vec3(round, 0.0, 0.0),
                    new Vec3(0.0, VisViva(mu, round, round + far, round), 0.0), mu, 100.0);
                True("апоцентр выше перицентра на " + far.ToString("0") + " м, разница 400 м: "
                    + (far < 800.0 ? "два узла" : "один"),
                    OrbitBurn.Heights(almost, none, 0.0, round - 400.0, none).Kept == far > 800.0);
            }

            // Верх атмосферы между ними - высоты разные, хоть разница и мала: из просьбы о перицентре 70,2 км над
            // Кербином орбита на 69,7 км стала бы снижаться.
            const double kerbinMu = 3.5316e12;
            const double air = 670000.0;
            OrbitShape climb = OrbitShape.Of(new Vec3(630000.0, 0.0, 0.0),
                new Vec3(0.0, VisViva(kerbinMu, 630000.0, 669700.0, 630000.0), 0.0), kerbinMu, 100.0);
            plan = OrbitBurn.Heights(climb, none, 0.0, none, 670200.0, air);
            True("Кербин, перицентр 70,2 над апоцентром 69,7 км: два узла, точно по полю", plan.Both && !plan.Kept);
            Near("вышло: перицентр 70,2 км, м", AfterPlan(climb, plan).Periapsis, 670200.0, 0.1);
            True("без атмосферы - та же высота", OrbitBurn.Heights(climb, none, 0.0, none, 670200.0).Kept);
            climb = OrbitShape.Of(new Vec3(630000.0, 0.0, 0.0),
                new Vec3(0.0, VisViva(kerbinMu, 630000.0, 670200.0, 630000.0), 0.0), kerbinMu, 100.0);
            True("Кербин, обе над атмосферой: та же высота", OrbitBurn.Heights(climb, none, 0.0, none, 670700.0, air).Kept);

            // Соседний случай на другом теле: вытянутая орбита Кербина, целое число под перицентром.
            OrbitShape kerbin = OrbitShape.Of(new Vec3(680900.0, 0.0, 0.0),
                new Vec3(0.0, VisViva(kerbinMu, 680900.0, 5600000.0, 680900.0), 0.0), kerbinMu, 100.0);
            plan = OrbitBurn.Heights(kerbin, none, 0.0, 680000.0, none, air);
            Same("Кербин 5 000 × 80,9 км, апоцентр 80: узел в перицентре", plan.Way, HeightsWay.AtPeriapsis);
            True("один и с пометкой", !plan.Both && plan.Kept);
            Near("против хода, до круговой, м/с", plan.First.NodeDeltaV.Z,
                VisViva(kerbinMu, 680900.0, 680900.0, 680900.0) - VisViva(kerbinMu, 680900.0, 5600000.0, 680900.0), 0.001);

            // Разница большая - как прежде. Айк 83,7 × 81,1 км, апоцентр 50 км, случай автора: круговая на 50 км.
            const double ikeMu = 1.8568369e10;
            OrbitShape ike = OrbitShape.Of(new Vec3(211100.0, 0.0, 0.0),
                new Vec3(0.0, VisViva(ikeMu, 211100.0, 213700.0, 211100.0), 0.0), ikeMu, 0.0);
            plan = OrbitBurn.Heights(ike, none, 0.0, 180000.0, none);
            True("Айк, апоцентр 50 км: круговая на 50 км, два узла, без пометки", plan.Rounded && plan.Both && !plan.Kept);
            Near("вышло: апоцентр 50 км, м", AfterPlan(ike, plan).Apoapsis, 180000.0, 0.1);
            plan = OrbitBurn.Heights(ike, 60.0, 0.0, 180000.0, none);
            Same("то же через 60 с: первый в выбранный момент", plan.Way, HeightsWay.Twice);
            True("без пометки", !plan.Kept);
            Near("в выбранный момент, с", plan.First.Time, 60.0, 1e-9);

            // Незамкнутая: узел один, сразу на круговую - это и есть захват. Большая разница - как прежде.
            OrbitShape hyper = Equatorial(680000.0, 1.1 * Math.Sqrt(2.0) * Circular(680000.0));
            plan = OrbitBurn.Heights(hyper, none, 0.0, 679600.0, none);
            Same("гипербола, апоцентр на 400 м ниже перицентра: узел в перицентре", plan.Way, HeightsWay.AtPeriapsis);
            True("один и с пометкой", !plan.Both && plan.Kept);
            done = AfterPlan(hyper, plan);
            Near("вышло: апоцентр, м", done.Apoapsis, 680000.0, 0.1);
            Near("вышло: перицентр, м", done.Periapsis, 680000.0, 0.1);
            plan = OrbitBurn.Heights(hyper, none, 0.0, 650000.0, none);
            True("гипербола, разница 30 км: два узла, без пометки", plan.Both && !plan.Kept);
            Same("перицентр гиперболы пройден: некуда",
                OrbitBurn.Heights(hyper, none, 1000.0, 679600.0, none).Trouble, PlanTrouble.NoPeriapsis);

            // Меньше метра - та же высота и у почти круговой. Прежде здесь было исключение: ни одна апсида
            // не годилась для начала.
            plan = OrbitBurn.Heights(circle, none, 0.0, round - 0.5, none);
            Same("круговая, апоцентр на 0,5 м ниже: посчитан", plan.Trouble, PlanTrouble.None);
            plan = OrbitBurn.Heights(duna, none, 0.0, rp - 0.5, none);
            True("вытянутая, апоцентр на 0,5 м ниже: один узел", !plan.Both && plan.Kept);
        }

        private static void AddNode(Dictionary<string, ResearchNode> tree, string id, int cost, bool researched,
            bool anyParent, params string[] parents)
        {
            tree[id] = new ResearchNode
            {
                Id = id,
                Title = id,
                Cost = cost,
                Researched = researched,
                AnyParent = anyParent,
                Parents = new List<string>(parents),
            };
        }

        private static string Ids(List<ResearchNode> path)
        {
            var ids = new List<string>();
            foreach (ResearchNode node in path)
            {
                ids.Add(node.Id);
            }
            return string.Join(" ", ids.ToArray());
        }

        /// <summary>
        /// Что открывается наукой (2026-11-03): таблица - как у других автопилотов; путь до узла - родители раньше
        /// детей, «хватает одного родителя» и «нужны все» - как в дереве игры (anyToUnlock).
        /// </summary>
        private static void CheckResearch()
        {
            Console.WriteLine("Что открывается наукой:");
            Same("манёвры - как планировщик другого мода", Research.TechOf(PluginFeature.Nodes), "advFlightControl");
            Same("взлёт", Research.TechOf(PluginFeature.Ascent), "unmannedTech");
            Same("посадка", Research.TechOf(PluginFeature.Landing), "unmannedTech");
            Same("сближение", Research.TechOf(PluginFeature.Rendezvous), "advUnmanned");
            Same("стыковка", Research.TechOf(PluginFeature.Docking), "advUnmanned");
            Same("ровер", Research.TechOf(PluginFeature.Rover), "fieldScience");

            var tree = new Dictionary<string, ResearchNode>();
            AddNode(tree, "start", 0, true, false);
            AddNode(tree, "a", 45, false, false, "start");
            AddNode(tree, "b", 90, false, false, "a");
            AddNode(tree, "goal", 300, false, false, "b");
            Same("цепочка - родители раньше", Ids(Research.Path(tree, "goal")), "a b goal");
            Same("цена цепочки", Research.Cost(Research.Path(tree, "goal")), 435);
            Same("уже изучен - изучать нечего", Research.Path(tree, "start").Count, 0);
            True("такого узла нет", Research.Path(tree, "none") == null);
            AddNode(tree, "next", 20, false, false, "start");
            Same("родитель изучен - один шаг", Ids(Research.Path(tree, "next")), "next");

            AddNode(tree, "cheap", 10, false, false, "start");
            AddNode(tree, "dear", 100, false, false, "start");
            AddNode(tree, "either", 50, false, true, "dear", "cheap");
            Same("хватает одного родителя - через того, что дешевле", Ids(Research.Path(tree, "either")), "cheap either");
            AddNode(tree, "done", 50, false, true, "dear", "start");
            Same("один из родителей уже изучен - сразу", Ids(Research.Path(tree, "done")), "done");
            AddNode(tree, "all", 50, false, false, "dear", "start");
            Same("нужны все - и тот, что не изучен", Ids(Research.Path(tree, "all")), "dear all");

            AddNode(tree, "common", 5, false, false, "start");
            AddNode(tree, "left", 6, false, false, "common");
            AddNode(tree, "right", 7, false, false, "common");
            AddNode(tree, "both", 8, false, false, "left", "right");
            Same("общий предок - один раз", Ids(Research.Path(tree, "both")), "common left right both");
            Same("и в цене один раз", Research.Cost(Research.Path(tree, "both")), 26);

            AddNode(tree, "orphan", 9, false, false, "missing");
            Same("родителя нет в дереве - не мешает", Ids(Research.Path(tree, "orphan")), "orphan");
            AddNode(tree, "orphan2", 9, false, true, "missing");
            Same("так же, когда хватает одного", Ids(Research.Path(tree, "orphan2")), "orphan2");

            AddNode(tree, "loop1", 1, false, false, "loop2");
            AddNode(tree, "loop2", 1, false, false, "loop1");
            True("цикл - не дойти, и не зависнуть", Research.Path(tree, "loop1") == null);
            AddNode(tree, "escape", 1, false, true, "loop1", "start");
            Same("цикл у одного из родителей - через другого", Ids(Research.Path(tree, "escape")), "escape");
        }

        private static void CheckCircularize()
        {
            Console.WriteLine("Скругление:");
            OrbitShape ellipse = Equatorial(680000.0, AtPeriapsis(680000.0, 850000.0));
            Vec3 r, v, dv;
            ellipse.StateAt(ellipse.NextAnomaly(2.0, 0.0), out r, out v);
            Same("вне апсиды: посчитано", OrbitBurn.Circularize(r, v, KerbinMu, out dv), PlanTrouble.None);
            OrbitShape after = OrbitShape.Of(r, v + dv, KerbinMu, 0.0);
            True("вне апсиды: орбита круговая", after.Eccentricity < 1e-9);
            Near("вне апсиды: на высоте точки, м", after.Periapsis, r.Length, 0.01);
        }

        private static void CheckInclination()
        {
            Console.WriteLine("Наклонение:");
            const double r1 = 680000.0;
            double speed = Circular(r1);
            Vec3 dv;

            // С экватора на 10°: поворот скорости на 10°, 2·v·sin 5° = 397,2 м/с.
            Vec3 r = new Vec3(r1, 0.0, 0.0);
            Vec3 v = new Vec3(0.0, speed, 0.0);
            Same("с экватора на 10°: посчитано", OrbitBurn.ToInclination(r, v, North, 10.0, out dv), PlanTrouble.None);
            Near("с экватора на 10°: импульс, м/с", dv.Length, 2.0 * speed * Math.Sin(5.0 * Math.PI / 180.0), 0.01);
            Near("с экватора на 10°: наклонение после, °", OrbitShape.Of(r, v + dv, KerbinMu, 0.0).Inclination(North), 10.0, 1e-9);
            Near("с экватора на 10°: скорость та же, м/с", (v + dv).Length, speed, 1e-6);

            // В нисходящем узле с 10° на 2°: 2·v·sin 4°.
            double a = 10.0 * Math.PI / 180.0;
            Vec3 rd = new Vec3(-r1, 0.0, 0.0);
            Vec3 vd = new Vec3(0.0, -speed * Math.Cos(a), -speed * Math.Sin(a));
            Near("нисходящий узел: до манёвра 10°, °", OrbitShape.Of(rd, vd, KerbinMu, 0.0).Inclination(North), 10.0, 1e-9);
            OrbitBurn.ToInclination(rd, vd, North, 2.0, out dv);
            Near("нисходящий узел, 10° → 2°: наклонение после, °", OrbitShape.Of(rd, vd + dv, KerbinMu, 0.0).Inclination(North), 2.0, 1e-9);
            Near("нисходящий узел, 10° → 2°: импульс, м/с", dv.Length, 2.0 * speed * Math.Sin(4.0 * Math.PI / 180.0), 0.01);

            // Обратная орбита в восходящем узле: 170° → 180°.
            OrbitShape retro = Tilted(r1, 170.0);
            OrbitBurn.ToInclination(retro.Position, retro.Velocity, North, 180.0, out dv);
            Near("обратная, 170° → 180°: наклонение после, °",
                OrbitShape.Of(retro.Position, retro.Velocity + dv, KerbinMu, 0.0).Inclination(North), 180.0, 1e-6);

            // В левых осях - та же геометрия с переставленными Y и Z: наклонение
            // меряется так же, и манёвр даёт то же число.
            Vec3 lr = new Vec3(r1, 0.0, 0.0);
            Vec3 lv = new Vec3(0.0, 0.0, speed);
            Vec3 lNorth = new Vec3(0.0, -1.0, 0.0);
            Near("переставленные оси: до манёвра 0°, °", OrbitShape.Of(lr, lv, KerbinMu, 0.0).Inclination(lNorth), 0.0, 1e-9);
            OrbitBurn.ToInclination(lr, lv, lNorth, 25.0, out dv);
            Near("переставленные оси: наклонение после, °", OrbitShape.Of(lr, lv + dv, KerbinMu, 0.0).Inclination(lNorth), 25.0, 1e-9);
        }

        private static void CheckAltitude()
        {
            Console.WriteLine("Гоман на высоту:");
            const double r1 = 680000.0;
            const double r2 = 850000.0;

            // 80 → 250 км: 123,3 в перицентре, затем 2 038,3 − 1 921,8 = 116,5 в апоцентре.
            OrbitShape low = Equatorial(r1, Circular(r1));
            NodePlan first, second;
            bool both;
            Same("80 → 250 км: посчитан", Hohmann.ToAltitude(low, r2, 0.0, out first, out second, out both), PlanTrouble.None);
            True("80 → 250 км: два узла", both);
            Near("80 → 250 км: первый, м/с", first.DeltaV.Length, 123.3, 0.1);
            Near("80 → 250 км: второй, м/с", second.DeltaV.Length, 116.5, 0.1);
            Near("80 → 250 км: второй через полпериода перехода, с", second.Time - first.Time, 0.5 * 2237.1, 0.5);
            Near("80 → 250 км: первый в осях узла - по ходу, м/с", first.NodeDeltaV.Z, 123.3, 0.1);
            Near("80 → 250 км: второй в осях узла - по ходу, м/с", second.NodeDeltaV.Z, 116.5, 0.1);
            OrbitShape done = Apply(low, first, second);
            Near("80 → 250 км: после обоих - перицентр, м", done.Periapsis, r2, 1.0);
            Near("80 → 250 км: после обоих - апоцентр, м", done.Apoapsis, r2, 1.0);

            // Вниз, 250 → 80 км: те же импульсы против хода.
            OrbitShape high = Equatorial(r2, Circular(r2));
            Same("250 → 80 км: посчитан", Hohmann.ToAltitude(high, r1, 0.0, out first, out second, out both), PlanTrouble.None);
            Near("250 → 80 км: первый, м/с", first.DeltaV.Length, 116.5, 0.1);
            Near("250 → 80 км: второй, м/с", second.DeltaV.Length, 123.3, 0.1);
            Near("250 → 80 км: первый - против хода, м/с", first.NodeDeltaV.Z, -116.5, 0.1);
            done = Apply(high, first, second);
            Near("250 → 80 км: после обоих - перицентр, м", done.Periapsis, r1, 1.0);

            // На высоту, где уже круговая, - второй узел не нужен.
            Hohmann.ToAltitude(low, r1, 0.0, out first, out second, out both);
            True("на свою же высоту - второго узла нет", !both && first.DeltaV.Length < 0.01);

            // С гиперболы - захват: первый узел в перицентре, апоцентр на 250 км.
            OrbitShape hyper = Equatorial(r1, 1.1 * Math.Sqrt(2.0) * Circular(r1));
            Same("с гиперболы на 250 км: посчитан", Hohmann.ToAltitude(hyper, r2, 0.0, out first, out second, out both),
                PlanTrouble.None);
            done = Apply(hyper, first, second);
            Near("с гиперболы: после - круговая 250 км, м", done.Apoapsis, r2, 1.0);
            Same("с гиперболы ниже перицентра - нужна замкнутая", Hohmann.ToAltitude(hyper, 650000.0, 0.0,
                out first, out second, out both), PlanTrouble.NeedClosed);
        }

        /// <summary>Орбита после двух узлов: импульсы прибавляются в их моменты.</summary>
        private static OrbitShape Apply(OrbitShape orbit, NodePlan first, NodePlan second)
        {
            Vec3 r, v;
            orbit.StateAt(first.Time, out r, out v);
            OrbitShape after = OrbitShape.Of(r, v + first.DeltaV, orbit.Mu, first.Time);
            after.StateAt(second.Time, out r, out v);
            return OrbitShape.Of(r, v + second.DeltaV, orbit.Mu, second.Time);
        }

        private static void CheckVesselTarget()
        {
            Console.WriteLine("Гоман к аппарату:");
            const double r1 = 680000.0;
            const double r2 = 800000.0;

            // 80 → 200 км, обе круговые в одной плоскости. Гоман:
            // Δv₁ = 2 278,9·(√(1 600/1 480) − 1) = 90,6; Δv₂ = 2 101,1·(1 − √(1 360/1 480)) = 87,0.
            OrbitShape parking = Equatorial(r1, Circular(r1));
            KeplerOrbit target = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = r2, MeanAnomalyAtEpoch = 2.0 };
            TargetTransfer transfer;
            Same("к аппарату: посчитан", Hohmann.ToTarget(parking, target.StateAt, 0.0, 0.0, 0.0, true, 60.0, out transfer),
                PlanTrouble.None);
            True("к аппарату: наведение сошлось", transfer.Aimed);
            True("к аппарату: разгон не раньше минуты", transfer.Departure.Time >= 60.0);
            Near("к аппарату: разгон, м/с", transfer.Departure.DeltaV.Length, 90.6, 1.0);
            Near("к аппарату: уравнивание, м/с", transfer.Arrival.DeltaV.Length, 87.0, 1.0);

            Vec3 r, v, at, atSpeed;
            parking.StateAt(transfer.Departure.Time, out r, out v);
            Conic.Propagate(r, v + transfer.Departure.DeltaV, KerbinMu, transfer.ArrivalTime - transfer.Departure.Time,
                out r, out v);
            target.StateAt(transfer.ArrivalTime, out at, out atSpeed);
            True("к аппарату: в момент прибытия ближе 1 км", (r - at).Length < 1000.0);
            Near("к аппарату: после уравнивания скорости равны, м/с", (v + transfer.Arrival.DeltaV - atSpeed).Length, 0.0, 1e-6);

            // На той же орбите фаза не меняется - встречи Гоманом нет.
            KeplerOrbit twin = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = r1, MeanAnomalyAtEpoch = 1.0 };
            Same("та же орбита - фаза не сойдётся", Hohmann.ToTarget(parking, twin.StateAt, 0.0, 0.0, 0.0, true, 0.0,
                out transfer), PlanTrouble.NoPhase);
            Same("с гиперболы - нужна замкнутая", Hohmann.ToTarget(Equatorial(r1, 2.0 * Circular(r1)), target.StateAt,
                0.0, 0.0, 0.0, true, 0.0, out transfer), PlanTrouble.NeedClosed);
        }

        private static void CheckMoonTarget()
        {
            Console.WriteLine("Гоман к Муне:");
            const double r1 = 680000.0;

            // Кербин 80 км → Муна на 12 000 км: vₚ = √(2μ·r₂/(r₁·(r₁ + r₂))) = 3 135,3,
            // разгон 3 135,3 − 2 278,9 = 856,4 м/с; прицел мимо центра почти не меняет цену.
            OrbitShape parking = Equatorial(r1, Circular(r1));
            KeplerOrbit mun = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = MunSma, MeanAnomalyAtEpoch = 1.7 };
            TargetTransfer transfer;
            Same("к Муне: посчитан", Hohmann.ToTarget(parking, mun.StateAt, MunMu, MunLowOrbit, MunSphere, false, 0.0, out transfer),
                PlanTrouble.None);
            True("к Муне: наведение сошлось", transfer.Aimed);
            Near("к Муне: разгон, м/с", transfer.Departure.DeltaV.Length, 856.4, 15.0);
            True("к Муне: второго узла нет", !transfer.Matches && transfer.Turn == null);

            Vec3 r0, v0, r, v, at, atSpeed;
            parking.StateAt(transfer.Departure.Time, out r0, out v0);
            v0 = v0 + transfer.Departure.DeltaV;
            double flight = transfer.ArrivalTime - transfer.Departure.Time;
            Conic.Propagate(r0, v0, KerbinMu, flight, out r, out v);
            mun.StateAt(transfer.ArrivalTime, out at, out atSpeed);
            double gap = (r - at).Length;
            True("к Муне: в момент прибытия - в сфере влияния, мимо центра", gap < MunSphere && gap > MunLowOrbit);

            // Перицентр у Муны - как его посчитает игра: от входа в её сферу
            // влияния по гиперболе вокруг неё. Вход - делением отрезка по
            // расстоянию до Муны на пути вокруг Кербина.
            double lo = 0.0;
            double hi = flight;
            for (int i = 0; i < 60; i++)
            {
                double mid = 0.5 * (lo + hi);
                Conic.Propagate(r0, v0, KerbinMu, mid, out r, out v);
                mun.StateAt(transfer.Departure.Time + mid, out at, out atSpeed);
                if ((r - at).Length > MunSphere)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }
            Conic.Propagate(r0, v0, KerbinMu, hi, out r, out v);
            mun.StateAt(transfer.Departure.Time + hi, out at, out atSpeed);
            double periapsis = Conic.Periapsis(r - at, v - atSpeed, MunMu);
            Near("к Муне: перицентр у неё от входа в сферу - на низкой орбите с точностью 1 %, км",
                periapsis / 1000.0, MunLowOrbit / 1000.0, 3.0);
            Near("к Муне: перицентр в плане тот же, км", transfer.Periapsis / 1000.0, periapsis / 1000.0, 0.01);
        }

        /// <summary>
        /// Цель-спутник вне плоскости орбиты (2026-11-02). Полёт из игры: стоянка
        /// 75 км с наклонением 0,36°, Минмус наклонён на 6°. Был один узел:
        /// гомановский, 924,9 м/с, наведение не сошлось, и аппарат прошёл на
        /// 4 231 км от Минмуса при сфере 2 247 км. Цена поворота на вытянутом
        /// пути: у конца малой оси √(μ/p)·√(1 − e²)·sin β, где p = r₁·(1 + e),
        /// β - широта цели над плоскостью орбиты. У Минмуса e = 0,971 и
        /// β ≈ 5,2° дают 1 629·0,238·0,09 ≈ 35 м/с, у Муны с наклонением 3°
        /// e = 0,893 и β ≈ 2,8° - 1 662·0,449·0,049 ≈ 37 м/с.
        /// </summary>
        private static void CheckMoonPlane()
        {
            Console.WriteLine("Гоман к спутнику вне плоскости:");
            const double minmusMu = 1.7658e9;
            const double minmusSphere = 2247428.4;
            const double minmusLow = 76000.0;
            const double earliest = 12647985.0;

            var minmus = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = 47000000.0, Inclination = 6.0, Lan = 78.0, ArgumentOfPeriapsis = 38.0,
                MeanAnomalyAtEpoch = 0.9,
            };
            var orbit = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = 674686.58, Eccentricity = 0.00055, Inclination = 0.3606, Lan = 340.49,
                ArgumentOfPeriapsis = 206.72, MeanAnomalyAtEpoch = 3.198, Epoch = 12647917.37,
            };
            OrbitShape parking = ShapeAt(orbit, earliest);

            TargetTransfer transfer;
            Same("к Минмусу: посчитан", Hohmann.ToTarget(parking, minmus.StateAt, minmusMu, minmusLow, minmusSphere, false,
                earliest, out transfer), PlanTrouble.None);
            True("к Минмусу: наведение сошлось", transfer.Aimed);
            True("к Минмусу: второй узел поворачивает плоскость", transfer.Turn != null);
            True("к Минмусу: с низкой орбиты это разгон, а не поправка", !transfer.Underway);
            Near("к Минмусу: разгон как у Гомана, м/с", transfer.Departure.DeltaV.Length, 925.0, 3.0);
            Near("к Минмусу: поворот плоскости, м/с", transfer.Turn.Node.DeltaV.Length, 35.0, 3.0);

            double departure = transfer.Departure.Time;
            double turnTime = transfer.Turn.Node.Time;
            Vec3 r1, v1, rt, vt;
            parking.StateAt(departure, out r1, out v1);
            Vec3 normal = Vec3.Cross(r1, v1);
            normal = normal / normal.Length;
            Near("к Минмусу: разгон в своей плоскости, м/с", Vec3.Dot(transfer.Departure.DeltaV, normal), 0.0, 0.05);

            Vec3 afterBurn = v1 + transfer.Departure.DeltaV;
            Conic.Propagate(r1, afterBurn, KerbinMu, turnTime - departure, out rt, out vt);
            Vec3 tilt = Vec3.Cross(rt, vt);
            Near("к Минмусу: поворот почти весь по нормали, доля",
                Math.Abs(Vec3.Dot(transfer.Turn.Node.DeltaV, tilt / tilt.Length)) / transfer.Turn.Node.DeltaV.Length, 1.0, 0.05);
            Near("к Минмусу: поворот у конца малой оси, ч", (turnTime - departure) / 3600.0, 10.0, 1.0);
            True("к Минмусу: поворот раньше прибытия", turnTime < transfer.ArrivalTime);

            True("к Минмусу: без поворота в сферу не войти", Closest(r1, afterBurn, departure,
                departure + 1.25 * (transfer.ArrivalTime - departure), minmus) > minmusSphere);
            double periapsis = Hohmann.EntryPeriapsis(rt, vt + transfer.Turn.Node.DeltaV, KerbinMu, turnTime,
                transfer.ArrivalTime, minmus.StateAt, minmusMu, minmusSphere);
            Near("к Минмусу: с поворотом перицентр на низкой орбите с точностью 1 %, км", periapsis / 1000.0,
                minmusLow / 1000.0, 0.76);
            Near("к Минмусу: перицентр в плане тот же, км", transfer.Periapsis / 1000.0, periapsis / 1000.0, 0.01);

            // После разгона узел строится заново: разгон вышел на 1 м/с сильнее
            // и на 5 с позже - апоцентр на 2 000 км выше и фаза не та.
            Vec3 rLate, vLate;
            parking.StateAt(departure + 5.0, out rLate, out vLate);
            OrbitShape actual = OrbitShape.Of(rLate, vLate + transfer.Departure.DeltaV * (1.0 + 1.0 / 925.0), KerbinMu,
                departure + 5.0);
            double now = departure + 300.0;
            PlaneTurn again = Hohmann.TurnPlane(actual, minmus.StateAt, minmusMu, minmusLow, minmusSphere, now,
                transfer.ArrivalTime);
            True("к Минмусу: по фактической орбите узел строится заново", again != null);
            Vec3 ra, va;
            actual.StateAt(again.Node.Time, out ra, out va);
            Near("к Минмусу: и приводит на низкую орбиту с точностью 1 %, км", Hohmann.EntryPeriapsis(ra, va + again.Node.DeltaV,
                KerbinMu, again.Node.Time, again.Arrival, minmus.StateAt, minmusMu, minmusSphere) / 1000.0, minmusLow / 1000.0, 0.76);
            True("к Минмусу: поправка не дороже 45 м/с", again.Node.DeltaV.Length < 45.0);

            // Минмус к прибытию на линии узлов: плоскость поворачивать незачем.
            const double onLine = earliest + 6.0 * 1077311.0 / 18.0;
            Same("Минмус на линии узлов: посчитан", Hohmann.ToTarget(ShapeAt(orbit, onLine), minmus.StateAt, minmusMu,
                minmusLow, minmusSphere, false, onLine, out transfer), PlanTrouble.None);
            True("Минмус на линии узлов: наведение сошлось", transfer.Aimed);
            True("Минмус на линии узлов: узел один", transfer.Turn == null);
            Near("Минмус на линии узлов: разгон, м/с", transfer.Departure.DeltaV.Length, 925.5, 3.0);

            // Муна с наклонной орбиты (5°, до 2027-01-01 было 3°): один узел с пролётом в плоскости Муны сходился за
            // счёт наклона - 1 080 м/с уже при 3°.
            var tilted = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = 675000.0, Eccentricity = 0.0005, Inclination = 5.0, Lan = 100.0,
                ArgumentOfPeriapsis = 30.0, MeanAnomalyAtEpoch = 1.0, Epoch = earliest,
            };
            var mun = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = MunSma, MeanAnomalyAtEpoch = 1.7 };
            // 2027-01-01, полёт автора: стоянка вышла с наклонением 1,056° вместо 0°, Муна к прибытию - в 220 км от
            // плоскости при сфере 2 430 км. Один узел целился только пролётом в плоскости Муны (850 м/с), и мод
            // ставил два: 805 + 13. Тот же разгон без второго узла прошёл с перицентром 20 км.
            var flownParking = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = 747200.0, Inclination = 1.055360525, Lan = 356.202234,
                ArgumentOfPeriapsis = 277.767312, Epoch = 30826366.0,
            };
            const double flownFrom = 30826366.0 - 400.0;
            Same("Муна в стороне от плоскости: посчитан", Hohmann.ToTarget(ShapeAt(flownParking, flownFrom), mun.StateAt,
                MunMu, MunLowOrbit, MunSphere, false, flownFrom, out transfer), PlanTrouble.None);
            True("Муна в стороне от плоскости: узел один", transfer.Turn == null && !transfer.Matches);
            True("Муна в стороне от плоскости: наведение сошлось", transfer.Aimed);
            Near("Муна в стороне от плоскости: разгон, м/с", transfer.Departure.DeltaV.Length, 805.5, 3.0);
            Near("Муна в стороне от плоскости: перицентр с точностью 1 %, км", transfer.Periapsis / 1000.0,
                MunLowOrbit / 1000.0, 2.2);

            True("Муна в стороне от плоскости: это пролёт вне плоскости", transfer.Leaning);
            Near("Муна в стороне от плоскости: наклон прибытия, °", OrbitShape.Angle(transfer.Flyby, North), 24.0, 4.0);

            // 3°: 12 000 км · sin 3° = 628 км, чуть больше прицельного расстояния - разгон чуть наклоняется, 880 м/с,
            // но это всё ещё дешевле двух узлов (857 + 37).
            flownParking = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = 675000.0, Eccentricity = 0.0005, Inclination = 3.0, Lan = 100.0,
                ArgumentOfPeriapsis = 30.0, MeanAnomalyAtEpoch = 1.0, Epoch = earliest,
            };
            Same("к Муне с 3°: посчитан", Hohmann.ToTarget(ShapeAt(flownParking, earliest), mun.StateAt, MunMu,
                MunLowOrbit, MunSphere, false, earliest, out transfer), PlanTrouble.None);
            True("к Муне с 3°: узел один, пролёт вне плоскости", transfer.Turn == null && transfer.Leaning);
            Near("к Муне с 3°: разгон, м/с", transfer.Departure.DeltaV.Length, 880.0, 3.0);

            // Взлёт на 0° (2027-01-01): над широтой 0,4° плоскости «0°» нет - берётся ближайшая, с наклонением 0,4°.
            double latitude = 0.4 * Math.PI / 180.0;
            var over = new Vec3(Math.Cos(latitude), 0.0, Math.Sin(latitude)) * 680000.0;
            var east = new Vec3(0.0, 2279.0, 20.0);
            Vec3 nearest;
            True("0° с широты 0,4°: ровно такой плоскости нет", !OrbitBurn.InclinedPlane(over, east, North, 0.0, out nearest));
            True("0° с широты 0,4°: ближайшая есть", OrbitBurn.NearestPlane(over, east, North, 0.0, out nearest));
            Near("0° с широты 0,4°: её наклонение, °", OrbitShape.Angle(nearest, North), 0.4, 1e-6);
            Near("0° с широты 0,4°: точка в ней", Vec3.Dot(nearest, over) / over.Length, 0.0, 1e-9);
            True("180° с широты 0,4°: ближайшая обратная", OrbitBurn.NearestPlane(over, east * -1.0, North, 180.0, out nearest));
            Near("180° с широты 0,4°: её наклонение, °", OrbitShape.Angle(nearest, North), 179.6, 1e-6);

            OrbitShape fromTilted = ShapeAt(tilted, earliest);
            Same("к Муне с наклонной: посчитан", Hohmann.ToTarget(fromTilted, mun.StateAt, MunMu, MunLowOrbit, MunSphere,
                false, earliest, out transfer), PlanTrouble.None);
            True("к Муне с наклонной: узла два", transfer.Turn != null);
            Near("к Муне с наклонной: разгон, м/с", transfer.Departure.DeltaV.Length, 857.0, 3.0);
            Near("к Муне с наклонной: поворот, м/с", transfer.Turn.Node.DeltaV.Length, 59.0, 3.0);
            Near("к Муне с наклонной: перицентр с точностью 1 %, км", transfer.Periapsis / 1000.0, MunLowOrbit / 1000.0, 2.2);

            // В осях с переставленными Y и Z (как у игры) - те же импульсы.
            double right = transfer.Departure.DeltaV.Length + transfer.Turn.Node.DeltaV.Length;
            Vec3 r0, v0;
            tilted.StateAt(earliest, out r0, out v0);
            OrbitState swapped = (double t, out Vec3 p, out Vec3 q) =>
            {
                Vec3 a, b;
                mun.StateAt(t, out a, out b);
                p = Swap(a);
                q = Swap(b);
            };
            Same("в левых осях: посчитан", Hohmann.ToTarget(OrbitShape.Of(Swap(r0), Swap(v0), KerbinMu, earliest), swapped,
                MunMu, MunLowOrbit, MunSphere, false, earliest, out transfer), PlanTrouble.None);
            Near("в левых осях: та же цена, м/с", transfer.Departure.DeltaV.Length + transfer.Turn.Node.DeltaV.Length, right, 0.1);

            CheckMoonCrossing(orbit, minmus, mun, minmusMu, minmusLow, minmusSphere);
            CheckMoonUnderway(minmus, minmusMu, minmusLow, minmusSphere);
        }

        /// <summary>
        /// Аппарат уже в пути (2026-11-02). Орбита автора после разгона к Минмусу: 75 ×
        /// 46 302 км, мимо него на 4 231 км. Новый разгон с неё - 228 м/с через 55 часов и
        /// встреча ещё через 127; поправка у конца малой оси - около 35 м/с:
        /// √(μ/p)·√(1 − e²)·sin β = 1 629·0,238·0,09.
        /// </summary>
        private static void CheckMoonUnderway(KeplerOrbit minmus, double minmusMu, double minmusLow, double minmusSphere)
        {
            Console.WriteLine("Гоман: аппарат уже в пути:");
            const double epoch = 12649633.98;
            var flown = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = 23788588.54, Eccentricity = 0.97162908, Inclination = 0.36311, Lan = 341.59619,
                ArgumentOfPeriapsis = 338.35469, MeanAnomalyAtEpoch = 0.001989, Epoch = epoch,
            };

            double earliest = epoch + 60.0;
            OrbitShape path = ShapeAt(flown, earliest);
            TargetTransfer transfer;
            Same("в пути: посчитан", Hohmann.ToTarget(path, minmus.StateAt, minmusMu, minmusLow, minmusSphere, false, earliest,
                out transfer), PlanTrouble.None);
            True("в пути: это поправка, а не разгон", transfer.Underway);
            True("в пути: наведение сошлось", transfer.Aimed);
            True("в пути: узел один", transfer.Turn == null && !transfer.Matches);
            Near("в пути: поправка, м/с", transfer.Departure.DeltaV.Length, 35.0, 2.0);
            Near("в пути: узел через, ч", (transfer.Departure.Time - earliest) / 3600.0, 10.0, 2.0);
            Near("в пути: встреча на этом витке через, ч", (transfer.ArrivalTime - earliest) / 3600.0, 54.6, 1.0);

            Vec3 r, v;
            path.StateAt(transfer.Departure.Time, out r, out v);
            Vec3 after = v + transfer.Departure.DeltaV;
            double periapsis = Hohmann.EntryPeriapsis(r, after, KerbinMu, transfer.Departure.Time, transfer.ArrivalTime,
                minmus.StateAt, minmusMu, minmusSphere);
            // Допуск наведения - 1 км (Aiming.Tolerance): у Минмуса это больше 1 % перицентра.
            Near("в пути: перицентр на низкой орбите с точностью до наведения, км", periapsis / 1000.0, minmusLow / 1000.0, 1.5);

            // После поправки курс верный: второй узел не нужен (вкладка его и не ставит).
            double next = transfer.Departure.Time + 60.0;
            TargetTransfer again;
            Hohmann.ToTarget(OrbitShape.Of(r, after, KerbinMu, transfer.Departure.Time), minmus.StateAt, minmusMu, minmusLow,
                minmusSphere, false, next, out again);
            True("в пути: после поправки ещё одна меньше 0,1 м/с", again.Underway && again.Departure.DeltaV.Length < 0.1);

            // Почти у апоцентра поправлять поздно: разгон на следующем витке дешевле.
            double late = epoch + 50.0 * 3600.0;
            Same("у апоцентра: посчитан", Hohmann.ToTarget(ShapeAt(flown, late), minmus.StateAt, minmusMu, minmusLow,
                minmusSphere, false, late, out transfer), PlanTrouble.None);
            True("у апоцентра: новый разгон дешевле поправки", !transfer.Underway && transfer.Aimed);
            Near("у апоцентра: разгон, м/с", transfer.Departure.DeltaV.Length, 228.0, 5.0);

            // Перицентр и так выше сферы цели - это не перелёт.
            var high = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = 46600000.0, MeanAnomalyAtEpoch = 1.0, Epoch = earliest };
            Same("почти на орбите цели: посчитан", Hohmann.ToTarget(ShapeAt(high, earliest), minmus.StateAt, minmusMu, minmusLow,
                minmusSphere, false, earliest, out transfer), PlanTrouble.None);
            True("почти на орбите цели: не поправка", !transfer.Underway);

            // Встреча на следующих витках (2026-12-24): апоцентр в полторы орбиты Минмуса, перицентр аргументами по кругу.
            int waits = 0;
            bool inside = true;
            for (int turn = 0; turn < 360; turn += 5)
            {
                var wide = new KeplerOrbit
                {
                    Mu = KerbinMu, SemiMajorAxis = 0.5 * (700000.0 + 1.5 * minmus.SemiMajorAxis),
                    Eccentricity = (1.5 * minmus.SemiMajorAxis - 700000.0) / (1.5 * minmus.SemiMajorAxis + 700000.0),
                    Inclination = minmus.Inclination, Lan = minmus.Lan, ArgumentOfPeriapsis = turn, Epoch = earliest,
                };
                OrbitShape shape = ShapeAt(wide, earliest);
                TargetTransfer found;
                if (Hohmann.ToTarget(shape, minmus.StateAt, minmusMu, minmusLow, minmusSphere, false, earliest, out found)
                        != PlanTrouble.None || double.IsNaN(found.WaitArrival))
                {
                    continue;
                }
                waits++;
                Vec3 at, atSpeed, ship, shipSpeed;
                minmus.StateAt(found.WaitArrival, out at, out atSpeed);
                shape.StateAt(found.WaitArrival, out ship, out shipSpeed);
                inside = inside && (ship - at).Length <= minmusSphere && found.WaitTurn >= 2
                         && found.WaitArrival - earliest > shape.Period;
            }
            True("дальние витки: встреча без топлива где-то находится", waits > 0);
            True("дальние витки: в названный момент аппарат в сфере, и это не первый виток", inside);
        }

        /// <summary>
        /// Другой спутник на пути (2026-11-02): около 7 % отлётов к Минмусу заходят
        /// в сферу Муны, и пролёт меняет курс. С орбиты полёта автора в момент
        /// <c>through</c> ближайший отлёт проходит в 331 км от Муны, а через 4
        /// витка - в 3 279 км, за запасом 1,25·2 430 = 3 037.
        /// </summary>
        private static void CheckMoonCrossing(KeplerOrbit orbit, KeplerOrbit minmus, KeplerOrbit mun, double minmusMu,
            double minmusLow, double minmusSphere)
        {
            Console.WriteLine("Гоман: другой спутник на пути:");
            var others = new[] { new Satellite { Id = "Mun", Orbit = mun.StateAt, Sphere = MunSphere } };

            const double through = 12801274.8;
            OrbitShape parking = ShapeAt(orbit, through);
            TargetTransfer straight, moved;
            Same("через Муну: без обхода посчитан", Hohmann.ToTarget(parking, minmus.StateAt, minmusMu, minmusLow,
                minmusSphere, false, through, out straight), PlanTrouble.None);
            Near("через Муну: без обхода путь у самой Муны, км", PlanGap(parking, straight, mun) / 1000.0, 331.0, 20.0);
            True("через Муну: без обхода пометок нет", straight.Avoided == null && straight.Crossed == null);

            Same("через Муну: с обходом посчитан", Hohmann.ToTarget(parking, minmus.StateAt, minmusMu, minmusLow,
                minmusSphere, false, through, out moved, others), PlanTrouble.None);
            Same("через Муну: узел перенесён из-за неё", moved.Avoided, "Mun");
            True("через Муну: чистый виток нашёлся", moved.Crossed == null);
            Near("через Муну: перенос на 4 витка, с", moved.Shift, 4.0 * parking.Period, 60.0);
            Near("через Муну: перенос - разница моментов, с", moved.Shift, moved.Departure.Time - straight.Departure.Time, 1e-6);
            True("через Муну: путь не заходит в 1,25 её сферы", PlanGap(parking, moved, mun) > 1.25 * MunSphere);
            True("через Муну: наведение сошлось", moved.Aimed);
            Near("через Муну: перицентр у Минмуса с точностью 1 %, км", moved.Periapsis / 1000.0, minmusLow / 1000.0, 0.76);

            // Путь и так чист - ничего не меняется.
            const double clean = 12647985.0;
            OrbitShape free = ShapeAt(orbit, clean);
            TargetTransfer alone, beside;
            Hohmann.ToTarget(free, minmus.StateAt, minmusMu, minmusLow, minmusSphere, false, clean, out alone);
            Same("чистый путь: посчитан", Hohmann.ToTarget(free, minmus.StateAt, minmusMu, minmusLow, minmusSphere, false,
                clean, out beside, others), PlanTrouble.None);
            True("чистый путь: не переносится", beside.Avoided == null && beside.Crossed == null && beside.Shift == 0.0);
            Near("чистый путь: тот же момент, с", beside.Departure.Time, alone.Departure.Time, 1e-6);

            // Чистого витка нет - узел ближайшего с пометкой. «Спутник» со сферой больше всего пути.
            var huge = new[] { new Satellite { Id = "Big", Orbit = mun.StateAt, Sphere = 1e9 } };
            Same("чистого витка нет: посчитан", Hohmann.ToTarget(free, minmus.StateAt, minmusMu, minmusLow, minmusSphere,
                false, clean, out beside, huge), PlanTrouble.None);
            Same("чистого витка нет: пометка", beside.Crossed, "Big");
            True("чистого витка нет: не перенесён", beside.Avoided == null);
            Near("чистого витка нет: ближайший виток, с", beside.Departure.Time, alone.Departure.Time, 1e-6);
        }

        /// <summary>Ближайшее сближение пути плана с телом: от разгона до прибытия, через поворот плоскости, м.</summary>
        private static double PlanGap(OrbitShape parking, TargetTransfer transfer, KeplerOrbit body)
        {
            double departure = transfer.Departure.Time;
            Vec3 r, v;
            parking.StateAt(departure, out r, out v);
            v = v + transfer.Departure.DeltaV;
            if (transfer.Turn == null)
            {
                return Closest(r, v, departure, transfer.ArrivalTime, body);
            }
            double turn = transfer.Turn.Node.Time;
            Vec3 rt, vt;
            Conic.Propagate(r, v, KerbinMu, turn - departure, out rt, out vt);
            return Math.Min(Closest(r, v, departure, turn, body),
                Closest(rt, vt + transfer.Turn.Node.DeltaV, turn, transfer.ArrivalTime, body));
        }

        /// <summary>Орбита в момент <paramref name="t"/> - форма для планировщика.</summary>
        private static OrbitShape ShapeAt(KeplerOrbit orbit, double t)
        {
            Vec3 r, v;
            orbit.StateAt(t, out r, out v);
            return OrbitShape.Of(r, v, orbit.Mu, t);
        }

        /// <summary>Те же векторы в левых осях.</summary>
        private static Vec3 Swap(Vec3 v)
        {
            return new Vec3(v.X, v.Z, v.Y);
        }

        /// <summary>Ближайшее сближение пути с телом от момента <paramref name="from"/> до <paramref name="until"/>, по 2 000 точкам, м.</summary>
        private static double Closest(Vec3 r, Vec3 v, double from, double until, KeplerOrbit body)
        {
            double best = double.MaxValue;
            for (int k = 0; k <= 2000; k++)
            {
                double dt = (until - from) * k / 2000.0;
                Vec3 p, q, at, atSpeed;
                Conic.Propagate(r, v, KerbinMu, dt, out p, out q);
                body.StateAt(from + dt, out at, out atSpeed);
                best = Math.Min(best, (p - at).Length);
            }
            return best;
        }

        private static void CheckAscent()
        {
            Console.WriteLine("Взлёт:");

            // Профиль: до начала - 90, после конца - 0; посередине 90·(1 − 0,5^0,508) = 26,71°.
            Near("тангаж до начала разворота, °", AscentProfile.Pitch(500.0, 1000.0, 60000.0, AscentProfile.Shape), 90.0, 1e-9);
            Near("тангаж после конца разворота, °", AscentProfile.Pitch(61000.0, 1000.0, 60000.0, AscentProfile.Shape), 0.0, 1e-9);
            Near("тангаж посередине, °", AscentProfile.Pitch(30500.0, 1000.0, 60000.0, AscentProfile.Shape), 26.71, 0.01);

            // Вертикально, пока ниже высоты начала разворота и медленнее его скорости: что раньше.
            True("ниже начала и медленнее - вертикально", AscentProfile.StillVertical(1000.0, 2000.0, 100.0, 130.0));
            True("при 130 м/с - разворот, хотя высота не взята", !AscentProfile.StillVertical(1100.0, 2000.0, 130.0, 130.0));
            True("высота взята, скорость мала - разворот", !AscentProfile.StillVertical(2000.0, 2000.0, 90.0, 130.0));
            True("скорость - из поля: 140 м/с при 150 ещё вертикально", AscentProfile.StillVertical(1100.0, 2000.0, 140.0, 150.0));
            True("без атмосферы 200 м приходят раньше скорости", !AscentProfile.StillVertical(200.0, 200.0, 40.0, 130.0));

            // Начало разворота по телу: v₀ = max(130·p^¾, 3 %·√(gR)), h₀ = max(200 м, 2 км·p²·9,81/g).
            Near("Кербин: скорость, м/с", AscentProfile.DefaultTurnSpeed(101.325, 9.81, 600000.0), 130.0, 1e-9);
            Near("Кербин: высота, м", AscentProfile.DefaultTurnStart(101.325, 9.81), 2000.0, 1e-9);
            Near("Ева: скорость 130·5^¾, м/с", AscentProfile.DefaultTurnSpeed(506.625, 16.677, 700000.0), 434.7, 0.1);
            Near("Ева: высота 2 км·25·9,81/16,677, км", AscentProfile.DefaultTurnStart(506.625, 16.677) / 1000.0, 29.41, 0.01);
            Near("Лейт: скорость 130·0,6^¾, м/с", AscentProfile.DefaultTurnSpeed(60.795, 7.848, 500000.0), 88.6, 0.1);
            Near("Лейт: высота 2 км·0,36·1,25, км", AscentProfile.DefaultTurnStart(60.795, 7.848) / 1000.0, 0.9, 0.001);
            Near("Текто: скорость 130·1,23^¾, м/с", AscentProfile.DefaultTurnSpeed(124.63, 2.455, 280000.0), 151.8, 0.1);
            Near("Текто: высота 2 км·1,513·3,996, км", AscentProfile.DefaultTurnStart(124.63, 2.455) / 1000.0, 12.09, 0.01);
            Near("Дюна: скорость - 3 % орбитальной, м/с", AscentProfile.DefaultTurnSpeed(6.755, 2.943, 320000.0), 29.1, 0.1);
            Near("Дюна: высота - от рельефа, м", AscentProfile.DefaultTurnStart(6.755, 2.943), 200.0, 1e-9);
            Near("Муна: скорость - 3 % орбитальной, м/с", AscentProfile.DefaultTurnSpeed(0.0, 1.628, 200000.0), 17.1, 0.1);
            Near("Муна: высота - от рельефа, м", AscentProfile.DefaultTurnStart(0.0, 1.628), 200.0, 1e-9);
            Near("Гилли: скорость - 3 % орбитальной, м/с", AscentProfile.DefaultTurnSpeed(0.0, 0.049, 13000.0), 0.76, 0.01);

            CheckTurnStartModel();

            // Курс с экватора Кербина на 80 км: круговая 2 279 м/с, вращение 174,5 м/с.
            // 0° - строго на восток; 90° - atan2(−174,5; 2 279) = −4,38°, то есть 355,62°;
            // 45° - atan2(2 279·0,7071 − 174,5; 2 279·0,7071) = 41,72°; 180° - на запад.
            Near("курс на 0°, °", AscentProfile.Heading(0.0, 0.0, 2279.0, 174.5), 90.0, 1e-9);
            Near("курс на полярную, °", AscentProfile.Heading(90.0, 0.0, 2279.0, 174.5), 355.62, 0.01);
            Near("курс на 45°, °", AscentProfile.Heading(45.0, 0.0, 2279.0, 174.5), 41.72, 0.01);
            Near("курс на обратную экваториальную, °", AscentProfile.Heading(180.0, 0.0, 2279.0, 174.5), 270.0, 1e-6);
            Near("наклонение меньше широты - на восток, °", AscentProfile.Heading(10.0, 30.0, 2279.0, 151.1), 90.0, 1e-6);

            // Тяга у апоцентра 80 км: окно - 3 %, 2,4 км.
            Near("тяга далеко от апоцентра", AscentProfile.ApoapsisThrottle(70000.0, 80000.0), 1.0, 1e-12);
            Near("тяга за 1 км до апоцентра", AscentProfile.ApoapsisThrottle(79000.0, 80000.0), 1.0 / 2.4, 1e-9);
            Near("тяга в 10 м от апоцентра - не меньше 5 %", AscentProfile.ApoapsisThrottle(79990.0, 80000.0), 0.05, 1e-12);
            Near("тяга на апоцентре - ноль", AscentProfile.ApoapsisThrottle(80000.0, 80000.0), 0.0, 1e-12);

            // Предел угла атаки: от 2,5 кПа - 5°, ниже - обратно напору, не больше 180°.
            Near("угол атаки без напора, °", AscentProfile.AngleOfAttackLimit(0.0), 180.0, 1e-9);
            Near("угол атаки при почти нулевом напоре, °", AscentProfile.AngleOfAttackLimit(0.01), 180.0, 1e-9);
            Near("угол атаки при напоре вдвое меньше порога - вдвое шире, °", AscentProfile.AngleOfAttackLimit(1.25), 10.0, 1e-9);
            Near("угол атаки при 1 кПа, °", AscentProfile.AngleOfAttackLimit(1.0), 12.5, 1e-9);
            Near("угол атаки на пороге, °", AscentProfile.AngleOfAttackLimit(2.5), 5.0, 1e-9);
            Near("угол атаки при напоре, °", AscentProfile.AngleOfAttackLimit(20.0), 5.0, 1e-9);

            // Ось в 30° от скорости при пределе 5° - в 5°, в той же плоскости.
            var velocity = new Vec3(0.0, 1.0, 0.0);
            var nose = new Vec3(Math.Sin(30.0 * Math.PI / 180.0), Math.Cos(30.0 * Math.PI / 180.0), 0.0);
            Vec3 limited = AscentProfile.LimitAngle(nose, velocity, 5.0);
            Near("ось отведена к скорости до 5°, °", OrbitShape.Angle(limited, velocity), 5.0, 1e-9);
            Near("ось осталась в плоскости «ось - скорость»", Vec3.Dot(limited, Vec3.Cross(nose, velocity)), 0.0, 1e-12);
            Near("в пределе ось не трогается, °", OrbitShape.Angle(AscentProfile.LimitAngle(nose, velocity, 45.0), nose), 0.0, 1e-9);

            // Ось и низ: вертикально - ось вверх, на горизонте с курсом 90° - на восток;
            // низ перпендикулярен оси, крен восстанавливается.
            var up = new Vec3(0.0, 0.0, 1.0);
            var north = new Vec3(0.0, 1.0, 0.0);
            var east = new Vec3(1.0, 0.0, 0.0);
            Vec3 n, b;
            AscentProfile.Attitude(up, north, east, 90.0, 90.0, 37.0, out n, out b);
            Near("вертикально - ось вверх, °", OrbitShape.Angle(n, up), 0.0, 1e-9);
            AscentProfile.Attitude(up, north, east, 0.0, 90.0, 37.0, out n, out b);
            Near("на горизонте курсом 90° - ось на восток, °", OrbitShape.Angle(n, east), 0.0, 1e-6);
            AscentProfile.Attitude(up, north, east, 35.0, 60.0, 37.0, out n, out b);
            Near("низ перпендикулярен оси", Vec3.Dot(n, b), 0.0, 1e-12);
            Near("крен по оси и низу - тот же, °", AscentProfile.Roll(up, north, east, 60.0, n, b), 37.0, 1e-9);

            CheckPlaneLaunch();
            CheckCircularizeInPlane();
        }

        /// <summary>
        /// Регулятор ориентации автопилота взлёта (2026-11-02). Знаки - на деле: разворот
        /// в трёх осях сходится к нужным носу и низу формулой поворота, как
        /// <c>Quaternion.AngleAxis</c>. Аппараты: «Mission-To-Urlum» автора (момент подвеса
        /// 9 000 кН·м, инерция 300 000 т·м² - 1,7°/с²), ступень среднего размера, лёгкий зонд
        /// и станция, где поворот ограничен полуоборотом за 120 с.
        /// </summary>
        private static void CheckAttitude()
        {
            Console.WriteLine("Регулятор ориентации:");
            const double deg = Math.PI / 180.0;

            // Поворот к цели в осях аппарата: x - вправо, y - нос, z - низ.
            var right = new Vec3(1.0, 0.0, 0.0);
            var up = new Vec3(0.0, 1.0, 0.0);
            var low = new Vec3(0.0, 0.0, 1.0);
            Vec3 error = AttitudeRegulator.Error(right, up, low, Turned(up, right, 30.0), Turned(low, right, 30.0));
            Near("поворот вокруг x на 30°: x, °", error.X / deg, 30.0, 1e-9);
            Near("поворот вокруг x на 30°: остальное, °", (Math.Abs(error.Y) + Math.Abs(error.Z)) / deg, 0.0, 1e-9);
            error = AttitudeRegulator.Error(right, up, low, Turned(up, low, -30.0), low);
            Near("поворот вокруг z на −30°: z, °", error.Z / deg, -30.0, 1e-9);
            error = AttitudeRegulator.Error(right, up, low, up, Turned(low, up, 30.0));
            Near("крен на +30° вокруг носа: y, °", error.Y / deg, 30.0, 1e-9);
            Near("цель на месте - ноль", AttitudeRegulator.Error(right, up, low, up, low).Length, 0.0, 1e-12);

            // Без момента - не командует и не делит на ноль.
            var regulator = new AttitudeRegulator();
            Near("без момента - ноль", regulator.Step(new Vec3(1.0, 1.0, 1.0), new Vec3(), new Vec3(), new Vec3(1.0, 1.0, 1.0), 0.02).Length, 0.0, 1e-12);
            regulator = new AttitudeRegulator();
            Near("без инерции - ноль", regulator.Step(new Vec3(1.0, 1.0, 1.0), new Vec3(), new Vec3(1.0, 1.0, 1.0), new Vec3(), 0.02).Length, 0.0, 1e-12);

            // Разворот с места: к цели, не перелетая и не быстрее, чем можно остановиться.
            AxisRun("ракета, 5°", 5.0, 0.0, 9000.0, 300000.0, 0.0, 60.0);
            AxisRun("ракета, 30°", 30.0, 0.0, 9000.0, 300000.0, 0.0, 90.0);
            AxisRun("ракета, 150°", 150.0, 0.0, 9000.0, 300000.0, 0.0, 120.0);
            AxisRun("ступень, 30°", 30.0, 0.0, 500.0, 1000.0, 0.0, 30.0);
            AxisRun("ступень, 150°", 150.0, 0.0, 500.0, 1000.0, 0.0, 30.0);
            AxisRun("зонд, 150°", 150.0, 0.0, 5.0, 1.0, 0.0, 30.0);
            AxisRun("станция, 30°", 30.0, 0.0, 200.0, 100000.0, 0.0, 300.0);

            // Вращение, с которым начали, гаснет; постоянный момент, даже почти равный
            // наибольшему, ось не отводит: интеграл добирает.
            AxisRun("ракета, вращение 20°/с", 0.0, 20.0, 9000.0, 300000.0, 0.0, 240.0);
            AxisRun("ракета, момент 50 %", 0.0, 0.0, 9000.0, 300000.0, 4500.0, 60.0);
            AxisRun("ракета, момент 90 %", 0.0, 0.0, 9000.0, 300000.0, 8100.0, 60.0);
            AxisRun("зонд, момент 90 %", 0.0, 0.0, 5.0, 1.0, 4.5, 60.0);

            // Три оси: разворот по диагонали и крен в придачу. Крен не трогается, пока нос
            // дальше 5°, - сначала нос, как у других автопилотов.
            AttitudeRun("ракета", 150.0, 40.0, 9000.0, 300000.0, 180.0);
            AttitudeRun("ракета, малый разворот", 20.0, -30.0, 9000.0, 300000.0, 120.0);
            AttitudeRun("зонд", 150.0, 40.0, 5.0, 1.0, 30.0);
            AttitudeRun("зонд, нос почти обратно", 179.0, 0.0, 5.0, 1.0, 30.0);

            CheckAscentModel();
        }

        /// <summary>
        /// Одна ось: твёрдое тело, момент <paramref name="push"/> со стороны. Сошлось к
        /// цели, перелёт меньше полуградуса или 2 % разворота (лёгкому зонду ПИ у цели даёт 2° на 150°), скорость - в пределах регулятора.
        /// </summary>
        private static void AxisRun(string title, double degrees, double spin, double torque, double inertia, double push, double time)
        {
            const double dt = 0.02;
            const double deg = Math.PI / 180.0;
            var regulator = new AttitudeRegulator();
            var torques = new Vec3(torque, torque, torque);
            var inertias = new Vec3(inertia, inertia, inertia);
            double error = degrees * deg, rate = spin * deg, fastest = 0.0, beyond = 0.0;
            for (double t = 0.0; t < time; t += dt)
            {
                Vec3 demand = regulator.Step(new Vec3(error, 0.0, 0.0), new Vec3(rate, 0.0, 0.0), torques, inertias, dt);
                rate += (demand.X * torque + push) / inertia * dt;
                error -= rate * dt;
                fastest = Math.Max(fastest, Math.Abs(rate));
                beyond = Math.Min(beyond, degrees > 0.0 ? error : 0.0);
            }
            True(string.Format("регулятор, {0}: от цели {1:0.000}°", title, error / deg), Math.Abs(error) / deg < 0.05);
            True(string.Format("регулятор, {0}: к концу вращение {1:0.000}°/с", title, rate / deg), Math.Abs(rate) / deg < 0.05);
            True(string.Format("регулятор, {0}: перелёт {1:0.00}°", title, -beyond / deg), -beyond / deg < Math.Max(0.5, 0.02 * degrees));
            if (push == 0.0 && spin == 0.0)
            {
                double limit = Math.Max(torque / inertia * AttitudeRegulator.StoppingTime, Math.PI / AttitudeRegulator.FlipTime);
                True(string.Format("регулятор, {0}: быстрее всего {1:0.00}°/с", title, fastest / deg), fastest <= limit * 1.02);
            }
        }

        /// <summary>Разворот носа на <paramref name="turn"/>° по диагонали и крен на <paramref name="roll"/>°: твёрдое тело в трёх осях.</summary>
        private static void AttitudeRun(string title, double turn, double roll, double torque, double inertia, double time)
        {
            const double dt = 0.02;
            const double deg = Math.PI / 180.0;
            var right = new Vec3(1.0, 0.0, 0.0);
            var up = new Vec3(0.0, 1.0, 0.0);
            var low = new Vec3(0.0, 0.0, 1.0);
            Vec3 axis = Turned(right, up, 35.0);
            Vec3 wantUp = Turned(up, axis, turn);
            Vec3 wantLow = Turned(Turned(low, axis, turn), wantUp, roll);
            var regulator = new AttitudeRegulator();
            var torques = new Vec3(torque, torque, torque);
            var inertias = new Vec3(inertia, inertia, inertia);
            var rate = new Vec3();
            double spinFar = 0.0;
            for (double t = 0.0; t < time; t += dt)
            {
                Vec3 error = AttitudeRegulator.Error(right, up, low, wantUp, wantLow);
                Vec3 demand = regulator.Step(error, rate, torques, inertias, dt);
                rate = rate + demand * (torque / inertia * dt);
                if (Math.Sqrt(error.X * error.X + error.Z * error.Z) > AttitudeRegulator.RollRange)
                {
                    spinFar = Math.Max(spinFar, Math.Abs(rate.Y));
                }
                Vec3 world = right * rate.X + up * rate.Y + low * rate.Z;
                double speed = world.Length;
                if (speed > 1e-12)
                {
                    double step = speed * dt / deg;
                    right = Turned(right, world / speed, step);
                    up = Turned(up, world / speed, step);
                    low = Turned(low, world / speed, step);
                }
            }
            True(string.Format("три оси, {0}: нос от цели {1:0.000}°", title, OrbitShape.Angle(up, wantUp)), OrbitShape.Angle(up, wantUp) < 0.05);
            True(string.Format("три оси, {0}: низ от цели {1:0.000}°", title, OrbitShape.Angle(low, wantLow)), OrbitShape.Angle(low, wantLow) < 0.05);
            True(string.Format("три оси, {0}: пока нос далеко, крен не вращается ({1:0.0000}°/с)", title, spinFar / deg), spinFar / deg < 0.01);
        }

        /// <summary>
        /// Взлёт «Mission-To-Urlum» автора целиком, плоская модель. Из сохранения и
        /// cfg: 3019,5 т, из них 1968 т твёрдого топлива, 16 Clydesdale - 3300 кН, Isp
        /// 235/210 с; подвес 1°, перья на плече 10–17 м. Подогнаны по полёту другого автопилота две
        /// величины: сопротивление CdA 190 м² и сила корпуса 38 кН на кПа при 5°, выше
        /// центра масс на 15 м: с ними на выгорании апоцентр 94 км (в полёте около 90).
        /// Ось всю дорогу у предела 5°; опрокидывание SAS при них уже не держит (закон
        /// <c>VesselSAS</c> - до 32 кН на кПа, регулятор - до 48), поэтому здесь и проверка.
        /// </summary>
        private static void CheckAscentModel()
        {
            double[,] isp = { { 0.0, 235.0 }, { 1.0, 210.0 }, { 7.0, 0.001 } };
            double[,] tip = { { 0.0, 1.0 }, { 0.85, 1.19 }, { 1.1, 2.83 }, { 5.0, 4.0 } };
            double[,] mult = { { 0.0, 0.5 }, { 0.85, 0.5 }, { 1.1, 1.3 }, { 2.0, 0.7 }, { 5.0, 0.6 }, { 10.0, 0.85 } };
            double[,] liftMach = { { 0.0, 1.0 }, { 0.3, 0.5 }, { 1.0, 0.125 }, { 5.0, 0.0625 }, { 25.0, 0.05 } };
            double[,] moi = { { 0.0, 142962.0 }, { 0.22, 193067.0 }, { 0.5, 238739.0 }, { 0.8, 278667.0 }, { 1.0, 302741.0 } };
            double[,] com = { { 0.0, -21.8 }, { 0.22, -24.7 }, { 0.5, -26.6 }, { 0.8, -27.7 }, { 1.0, -28.2 } };
            const double dt = 0.02, deg = Math.PI / 180.0, launch = 116.0, turnEnd = 59500.0, target = 80000.0;
            const double omega = 2.0 * Math.PI / 21549.425, fuelTotal = 1968.0, thrustVac = 16.0 * 3300.0, cdA = 190.0, body = 38.0;

            var regulator = new AttitudeRegulator();
            double flow = thrustVac / (235.0 * 9.80665);
            double r = KerbinRadius + launch, climb = 0.0, across = omega * r, mass = 3019.5, fuel = fuelTotal;
            double time = 0.0, nose = 90.0, rate = 0.0, turnFrom = double.NaN, turnSpeed = 0.0, worst = 0.0, maxQ = 0.0, apoapsis = 0.0;
            double at67Height = 0.0, at67Path = 0.0, height = 0.0, speed = 0.0, path = 90.0;
            bool coast = false;
            while (fuel > 0.0)
            {
                height = r - KerbinRadius;
                double level = across - omega * r;
                speed = Math.Sqrt(climb * climb + level * level);
                path = speed > 0.5 ? Math.Atan2(climb, level) / deg : 90.0;
                double pressure = Math.Exp(-height / 5800.0), temperature = height < 11000.0 ? 290.0 - 6.5e-3 * height : 218.5;
                double q = 0.5 * pressure * 101325.0 / (287.0 * temperature) * speed * speed / 1000.0;
                double machNumber = speed / Math.Sqrt(1.4 * 287.0 * temperature);
                double share = fuel / fuelTotal, thrust = thrustVac * Curve(isp, pressure) / 235.0;
                double inertia = Curve(moi, share), center = Curve(com, share), lift = Curve(liftMach, machNumber);

                double energy = 0.5 * (climb * climb + across * across) - KerbinMu / r, momentum = r * across;
                double sma = -KerbinMu / (2.0 * energy);
                apoapsis = sma * (1.0 + Math.Sqrt(Math.Max(0.0, 1.0 + 2.0 * energy * momentum * momentum / (KerbinMu * KerbinMu)))) - KerbinRadius;
                coast = coast || apoapsis >= target;

                if (double.IsNaN(turnFrom) && !AscentProfile.StillVertical(height - launch, AscentProfile.DefaultTurnStart(101.325, 9.81),
                    speed, AscentProfile.DefaultTurnSpeed(101.325, 9.81, KerbinRadius)))
                {
                    turnFrom = height;
                    turnSpeed = speed;
                }
                double want = coast ? path : double.IsNaN(turnFrom) ? 90.0 : AscentProfile.Pitch(height, turnFrom, turnEnd, AscentProfile.Shape);
                if (speed > 1.0)
                {
                    double limit = AscentProfile.AngleOfAttackLimit(q);
                    want = Math.Max(path - limit, Math.Min(path + limit, want));
                }

                double torque = thrust * Math.Sin(deg) * (center + 39.0) + 20.0 * 36.0 * 0.511 * q * 0.5 * lift * (center + 38.4);
                Vec3 demand = regulator.Step(new Vec3((want - nose) * deg, 0.0, 0.0), new Vec3(rate, 0.0, 0.0),
                    new Vec3(torque, torque, torque), new Vec3(inertia, inertia, inertia), dt);

                double alpha = nose - path, sine = Math.Sin(alpha * deg);
                double fins = 20.0 * 36.0 * 1.966 * sine * q * 0.5 * lift;
                double hull = q * body * sine / Math.Sin(5.0 * deg);
                rate += (demand.X * torque - fins * (center + 38.4) + hull * 15.0) / inertia * dt;
                nose += rate / deg * dt;

                double drag = q * cdA * Curve(tip, machNumber) * Curve(mult, machNumber) * 0.8, side = hull + fins;
                double noseAngle = nose * deg, pathAngle = path * deg;
                double forward = (thrust * Math.Cos(noseAngle) - drag * Math.Cos(pathAngle) - side * Math.Sin(pathAngle)) / mass;
                double upward = (thrust * Math.Sin(noseAngle) - drag * Math.Sin(pathAngle) + side * Math.Cos(pathAngle)) / mass;

                if (!double.IsNaN(turnFrom) && Math.Abs(alpha) > worst)
                {
                    worst = Math.Abs(alpha);
                }
                maxQ = Math.Max(maxQ, q);
                if (at67Height == 0.0 && time >= 67.0)
                {
                    at67Height = height;
                    at67Path = path;
                }

                climb += (across * across / r - KerbinMu / (r * r) + upward) * dt;
                across += (forward - across * climb / r) * dt;
                r += climb * dt;
                fuel -= flow * dt;
                mass -= flow * dt;
                time += dt;
            }

            True(string.Format("модель взлёта: разворот со {0:0} м/с, на {1:0} м - по скорости, а не на 2 км", turnSpeed, turnFrom),
                Math.Abs(turnSpeed - AscentProfile.KerbinTurnSpeed) < 2.0 && turnFrom > 1000.0 && turnFrom < 1600.0);
            True(string.Format("модель взлёта: ось от скорости не дальше {0:0.0}°", worst), worst < 6.0);
            True(string.Format("модель взлёта: на 67 с высота {0:0.0} км, не 11", at67Height / 1000.0), at67Height > 16000.0);
            True(string.Format("модель взлёта: на 67 с траектория {0:0}°, не 10", at67Path), at67Path > 40.0);
            Near("модель взлёта: ускорители выгорают за, с", time, fuelTotal / flow, 0.03);
            True(string.Format("модель взлёта: на выгорании апоцентр {0:0} км, высота {1:0} км, {2:0} м/с, {3:0}°", apoapsis / 1000.0,
                height / 1000.0, speed, path), apoapsis > 95000.0 && apoapsis < 115000.0 && height > 28000.0 && path > 30.0);
            True(string.Format("модель взлёта: наибольший напор {0:0} кПа", maxQ), maxQ < 35.0);
        }

        /// <summary>
        /// Формулы начала разворота (2026-11-02) против единых 130 м/с и 2/70 высоты
        /// атмосферы на модели <see cref="TurnStartCost"/>: на Еве единые числа кладут
        /// ракету в плотном воздухе, на Текто - самую слабую и широкую, на Дюне и Лейте
        /// стоят лишнего.
        /// </summary>
        private static void CheckTurnStartModel()
        {
            Func<double, double, double, double, double> eve = (twr, drag, speed, start) =>
                TurnStartCost(16.677, 700000.0, 90000.0, 506.625, 6.2, 7000.0, 312.0, 100000.0, twr, drag, speed, start);
            Func<double, double, double, double, double> tekto = (twr, drag, speed, start) =>
                TurnStartCost(2.455, 280000.0, 95000.0, 124.63, 4.6, 8300.0, 200.0, 105000.0, twr, drag, speed, start);
            Func<double, double, double, double, double> duna = (twr, drag, speed, start) =>
                TurnStartCost(2.943, 320000.0, 50000.0, 6.755, 0.146, 5000.0, 248.0, 60000.0, twr, drag, speed, start);
            Func<double, double, double, double, double> laythe = (twr, drag, speed, start) =>
                TurnStartCost(7.848, 500000.0, 50000.0, 60.795, 0.76, 4000.0, 337.0, 60000.0, twr, drag, speed, start);

            double eveSpeed = AscentProfile.DefaultTurnSpeed(506.625, 16.677, 700000.0);
            double eveStart = AscentProfile.DefaultTurnStart(506.625, 16.677);
            True("Ева: 130 м/с и 2,6 км - падает", double.IsInfinity(eve(1.8, 0.12, 130.0, 2571.0)));
            True("Ева: 300 м/с - ещё падает, звуковой барьер", double.IsInfinity(eve(1.8, 0.12, 300.0, 1e9)));
            True(string.Format("Ева: по формуле на орбите, {0:0} м/с", eve(1.8, 0.12, eveSpeed, eveStart)),
                eve(1.8, 0.12, eveSpeed, eveStart) < 9500.0);
            True("Ева: и узкая слабая ракета", eve(1.3, 0.08, eveSpeed, eveStart) < 9000.0);

            double tektoSpeed = AscentProfile.DefaultTurnSpeed(124.63, 2.455, 280000.0);
            double tektoStart = AscentProfile.DefaultTurnStart(124.63, 2.455);
            True("Текто: слабая и широкая ракета при 130 м/с и 2,7 км падает", double.IsInfinity(tekto(1.3, 0.2, 130.0, 2714.0)));
            True(string.Format("Текто: по формуле на орбите, {0:0} м/с", tekto(1.3, 0.2, tektoSpeed, tektoStart)),
                tekto(1.3, 0.2, tektoSpeed, tektoStart) < 2200.0);

            double dunaOld = duna(1.8, 0.12, 130.0, 1429.0);
            double dunaNew = duna(1.8, 0.12, AscentProfile.DefaultTurnSpeed(6.755, 2.943, 320000.0),
                AscentProfile.DefaultTurnStart(6.755, 2.943));
            True(string.Format("Дюна: по формуле дешевле, {0:0} м/с вместо {1:0}", dunaNew, dunaOld), dunaOld - dunaNew > 20.0);

            double laytheOld = laythe(1.8, 0.12, 130.0, 1429.0);
            double laytheNew = laythe(1.8, 0.12, AscentProfile.DefaultTurnSpeed(60.795, 7.848, 500000.0),
                AscentProfile.DefaultTurnStart(60.795, 7.848));
            True(string.Format("Лейт: по формуле дешевле, {0:0} м/с вместо {1:0}", laytheNew, laytheOld), laytheOld - laytheNew > 30.0);
        }

        /// <summary>
        /// Δv на орбиту по профилю: точка с осью по <see cref="AscentProfile.Pitch"/>, в
        /// пределе угла атаки, тяга растёт с импульсом в пустоте и ограничена тремя g тела
        /// (ступени), сопротивление по кривым игры, воздух - экспонента, скругление в
        /// апоцентре. Упала - бесконечность. Модель нужна, чтобы сравнить числа начала
        /// разворота между собой, а не предсказать цену.
        /// </summary>
        private static double TurnStartCost(double gravity, double radius, double depth, double pressure, double density,
            double scale, double sound, double target, double twr, double dragPerTon, double turnSpeed, double turnStart)
        {
            double[,] tip = { { 0.0, 1.0 }, { 0.85, 1.19 }, { 1.1, 2.83 }, { 5.0, 4.0 } };
            double[,] mult = { { 0.0, 0.5 }, { 0.85, 0.5 }, { 1.1, 1.3 }, { 2.0, 0.7 }, { 5.0, 0.6 }, { 10.0, 0.85 } };
            const double deg = Math.PI / 180.0, g0 = 9.80665, ispVac = 320.0, ispSea = 280.0, start = 100.0;
            double dt = Math.Min(0.05, 0.5 / Math.Max(1.0, twr * gravity));
            double mu = gravity * radius * radius, turnEnd = 0.85 * depth;
            double flow = twr * start * gravity / (Math.Max(150.0, ispVac + (ispSea - ispVac) * pressure / 101.325) * g0);
            double r = radius, climb = 0.0, across = 0.0, mass = start, time = 0.0, burned = 0.0, turnFrom = double.NaN;
            bool coast = false;
            while (time < 6000.0)
            {
                double height = r - radius, speed = Math.Sqrt(climb * climb + across * across);
                double path = speed > 0.5 ? Math.Atan2(climb, across) / deg : 90.0;
                double share = height < depth ? Math.Exp(-height / scale) : 0.0;
                double q = 0.5 * density * share * speed * speed / 1000.0, mach = speed / sound;
                double energy = 0.5 * (climb * climb + across * across) - mu / r, momentum = r * across;
                double apoapsis = energy < 0.0
                    ? -mu / (2.0 * energy) * (1.0 + Math.Sqrt(Math.Max(0.0, 1.0 + 2.0 * energy * momentum * momentum / (mu * mu)))) - radius
                    : double.MaxValue;
                if (double.IsNaN(turnFrom) && !AscentProfile.StillVertical(height, turnStart, speed, turnSpeed))
                {
                    turnFrom = height;
                }
                double throttle = coast ? (apoapsis < target && height < depth ? 0.1 : 0.0) : AscentProfile.ApoapsisThrottle(apoapsis, target);
                coast = coast || apoapsis >= target;
                double nose = coast ? path : double.IsNaN(turnFrom) ? 90.0 : AscentProfile.Pitch(height, turnFrom, turnEnd, AscentProfile.Shape);
                if (speed > 1.0)
                {
                    double limit = AscentProfile.AngleOfAttackLimit(q);
                    nose = Math.Max(path - limit, Math.Min(path + limit, nose));
                }

                double isp = Math.Max(150.0, ispVac + (ispSea - ispVac) * pressure * share / 101.325);
                double thrust = Math.Min(flow * isp * g0, 3.0 * gravity * mass) * throttle;
                double drag = q * dragPerTon * start * Curve(tip, mach) * Curve(mult, mach) * 0.8;
                double forward = (thrust * Math.Cos(nose * deg) - drag * Math.Cos(path * deg)) / mass;
                double upward = (thrust * Math.Sin(nose * deg) - drag * Math.Sin(path * deg)) / mass;
                burned += thrust / mass * dt;
                climb += (across * across / r - mu / (r * r) + upward) * dt;
                across += (forward - across * climb / r) * dt;
                r += climb * dt;
                mass = Math.Max(0.5, mass - thrust / (isp * g0) * dt);
                time += dt;
                if (r < radius && time > 2.0)
                {
                    return double.PositiveInfinity;
                }
                if (coast && climb <= 0.0 && height > depth)
                {
                    break;
                }
            }
            return burned + Math.Abs(Math.Sqrt(mu / r) - across);
        }

        /// <summary>Значение кусочно-линейной кривой - ключи как в cfg игры.</summary>
        private static double Curve(double[,] keys, double x)
        {
            int count = keys.GetLength(0);
            if (x <= keys[0, 0])
            {
                return keys[0, 1];
            }
            for (int i = 1; i < count; i++)
            {
                if (x <= keys[i, 0])
                {
                    return keys[i - 1, 1] + (keys[i, 1] - keys[i - 1, 1]) * (x - keys[i - 1, 0]) / (keys[i, 0] - keys[i - 1, 0]);
                }
            }
            return keys[count - 1, 1];
        }

        /// <summary>
        /// Скругление после взлёта в плоскость (2026-11-01): случай автора -
        /// рудовоз на Айке, широта старта 48,27°, цель «Дюнолет» с наклонением
        /// 109,82° и долготой узла 177,44°. Старт был вовремя, курс по
        /// плоскости 210,6°, но двигатели выключились на 6,9 км, и по инерции
        /// вышло 205,4°: к апоцентру 24 км горизонтальная скорость - 59,6 м/с.
        /// Скругление по ходу оставляло 5,2° к цели, в плоскость - ноль.
        /// </summary>
        private static void CheckCircularizeInPlane()
        {
            const double deg = Math.PI / 180.0;
            const double ikeMu = 1.8568369e10;
            const double radius = 154000.0;
            const double lat = 48.2678;
            const double inc = 109.8202;
            const double lan = 177.4375;

            Vec3 node = new Vec3(Math.Cos(lan * deg), Math.Sin(lan * deg), 0.0);
            Vec3 normal = new Vec3(Math.Sin(inc * deg) * Math.Sin(lan * deg), -Math.Sin(inc * deg) * Math.Cos(lan * deg),
                Math.Cos(inc * deg));
            Vec3 ahead = Vec3.Cross(normal, node);
            // Плоскость пересекает широту старта дважды; взлёт был курсом на юг -
            // в точке, где орбита идёт к экватору: аргумент широты за 90°.
            double u = Math.PI - Math.Asin(Math.Sin(lat * deg) / Math.Sin(inc * deg));
            Vec3 site = node * Math.Cos(u) + ahead * Math.Sin(u);
            Vec3 up, north, east;
            Site(lat, Math.Atan2(site.Y, site.X) / deg, out up, out north, out east);
            Near("точка старта в плоскости цели", Vec3.Dot(normal, up), 0.0, 1e-12);

            Vec3 along = Vec3.Cross(normal, up);
            double plane = Math.Atan2(Vec3.Dot(along, east), Vec3.Dot(along, north)) / deg + 360.0;
            Near("курс по плоскости над стартом - 210,6°, как в журнале плагина", plane, 210.6, 0.05);
            double flown = (plane - 5.2) * deg;
            Vec3 r = up * radius;
            Vec3 v = (north * Math.Cos(flown) + east * Math.Sin(flown)) * 59.6;

            Vec3 plain, turned;
            OrbitBurn.Circularize(r, v, ikeMu, out plain);
            Near("по ходу - к цели остаётся, °", OrbitShape.Angle(Vec3.Cross(r, v + plain), normal), 5.2, 0.01);
            True("в плоскость - построено",
                OrbitBurn.CircularizeInPlane(r, v, ikeMu, normal, out turned) == PlanTrouble.None);
            Vec3 after = v + turned;
            Near("в плоскость - к цели, °", OrbitShape.Angle(Vec3.Cross(r, after), normal), 0.0, 1e-6);
            Near("скорость круговая, м/с", after.Length, Math.Sqrt(ikeMu / radius), 1e-6);
            Near("и горизонтальная, м/с", Vec3.Dot(after, up), 0.0, 1e-9);
            True(string.Format("поворот почти даром: {0:0.00} м/с против {1:0.00} по ходу", turned.Length, plain.Length),
                turned.Length - plain.Length < 0.5);

            // Точка на 0,45° в стороне от плоскости - ближайшая плоскость через
            // неё: к цели те же 0,45°, меньше через эту точку не бывает.
            Vec3 aside = (up * Math.Cos(0.45 * deg) + normal * Math.Sin(0.45 * deg)) * radius;
            OrbitBurn.CircularizeInPlane(aside, v, ikeMu, normal, out turned);
            Near("точка в стороне - к цели, °", OrbitShape.Angle(Vec3.Cross(aside, v + turned), normal), 0.45, 1e-6);

            // Левые оси: нормаль - той же формулой r × v, скорость - зеркальная.
            Vec3 r0 = site * radius;
            Vec3 v0 = along * 300.0;
            Vec3 mirrored;
            OrbitBurn.CircularizeInPlane(Mirror(r), Mirror(v), ikeMu, Vec3.Cross(Mirror(r0), Mirror(v0)), out mirrored);
            OrbitBurn.CircularizeInPlane(r, v, ikeMu, Vec3.Cross(r0, v0), out turned);
            Near("в левых осях - та же скорость после, м/с", (Mirror(v + turned) - (Mirror(v) + mirrored)).Length, 0.0, 1e-9);

            // На заданное наклонение: через точку старта с наклонением цели и по
            // её ходу - это и есть плоскость цели; с 30° или 150° с широты 48°
            // плоскости нет.
            Vec3 pole = new Vec3(0.0, 0.0, 1.0);
            Vec3 inclined;
            True("наклонение 109,82° через старт - есть",
                OrbitBurn.InclinedPlane(r, v, pole, inc, out inclined));
            Near("и это плоскость цели, °", OrbitShape.Angle(inclined, normal), 0.0, 1e-6);
            Vec3 back = v * -1.0;
            OrbitBurn.InclinedPlane(r, back, pole, inc, out inclined);
            True(string.Format("ход в другую сторону - другая ветвь: {0:0.0}° от цели",
                OrbitShape.Angle(inclined, normal)), OrbitShape.Angle(inclined, normal) > 1.0);
            Near("у неё то же наклонение, °", OrbitShape.Angle(inclined, pole), inc, 1e-6);
            True("30° с широты 48° - нет", !OrbitBurn.InclinedPlane(r, v, pole, 30.0, out inclined));
            True("150° с широты 48° - нет", !OrbitBurn.InclinedPlane(r, v, pole, 150.0, out inclined));
        }

        /// <summary>
        /// Взлёт в плоскость цели (2026-10-31): случай из сохранения автора -
        /// посадочный модуль на Минмусе на широте 7,55°, станция на орбите с
        /// наклонением 20,9°, долгота узла 122,1°; сутки Минмуса - 40 400 с.
        /// Оси правые, полюс - Z, старт на долготе λ: вверх (cos φ cos λ,
        /// cos φ sin λ, sin φ), восток (−sin λ, cos λ, 0), север
        /// (−sin φ cos λ, −sin φ sin λ, cos φ); с вращением λ растёт.
        /// </summary>
        private static void CheckPlaneLaunch()
        {
            const double deg = Math.PI / 180.0;
            const double day = 40400.0;
            const double rate = 2.0 * Math.PI / day;
            const double lat = 7.5508;
            const double inc = 20.8968;
            const double lan = 122.1166;
            const double lon = 10.0;

            Vec3 node = new Vec3(Math.Cos(lan * deg), Math.Sin(lan * deg), 0.0);
            Vec3 normal = new Vec3(Math.Sin(inc * deg) * Math.Sin(lan * deg), -Math.Sin(inc * deg) * Math.Cos(lan * deg),
                Math.Cos(inc * deg));
            Vec3 ahead = Vec3.Cross(normal, node);
            // Нормаль - как у плагина: r × v точки орбиты цели.
            const double u0 = 0.7;
            Vec3 r0 = node * Math.Cos(u0) + ahead * Math.Sin(u0);
            Vec3 v0 = node * -Math.Sin(u0) + ahead * Math.Cos(u0);

            Vec3 up, north, east;
            Site(lat, lon, out up, out north, out east);
            PlaneWindow window = PlaneLaunch.Next(up, north, east, lat, Vec3.Cross(r0, v0), rate);
            True("широта 7,55° меньше наклонения 20,9° - плоскость проходит над стартом", window.Reachable);
            True(string.Format("ждать меньше суток Минмуса: {0:0} с", window.Wait), window.Wait > 0.0 && window.Wait < day);

            Vec3 then, thenNorth, thenEast;
            Site(lat, lon + window.Wait * rate / deg, out then, out thenNorth, out thenEast);
            Near("в момент взлёта старт в плоскости", Vec3.Dot(normal, then), 0.0, 1e-9);
            int crossings = 0;
            double previous = Vec3.Dot(normal, up);
            for (int i = 1; i < 1000; i++)
            {
                Vec3 p, pn, pe;
                Site(lat, lon + window.Wait * i / 1000.0 * rate / deg, out p, out pn, out pe);
                double side = Vec3.Dot(normal, p);
                if (side * previous < 0.0)
                {
                    crossings++;
                }
                previous = side;
            }
            Same("раньше старт через плоскость не проходил", crossings, 0);

            // Курс: sin A = cos i / cos φ - 70,45° к северу или 109,55° к югу;
            // и туда же, куда движется станция над этой точкой.
            double north45 = Math.Asin(Math.Cos(inc * deg) / Math.Cos(lat * deg)) / deg;
            double azimuth = window.Azimuth;
            True(string.Format("курс {0:0.00}° - на северо-восток 70,45° или юго-восток 109,55°", azimuth),
                Math.Abs(azimuth - north45) < 1e-6 || Math.Abs(azimuth - (180.0 - north45)) < 1e-6);
            double u = Math.Atan2(Vec3.Dot(then, ahead), Vec3.Dot(then, node));
            Vec3 motion = node * -Math.Sin(u) + ahead * Math.Cos(u);
            double moving = Math.Atan2(Vec3.Dot(motion, thenEast), Vec3.Dot(motion, thenNorth)) / deg;
            Near("курс - туда, куда над стартом движется станция, °", azimuth, moving < 0.0 ? moving + 360.0 : moving, 1e-6);

            // Левые оси, как у Unity: всё зеркально по Z, нормаль - той же формулой r × v.
            PlaneWindow mirrored = PlaneLaunch.Next(Mirror(up), Mirror(north), Mirror(east), lat,
                Vec3.Cross(Mirror(r0), Mirror(v0)), rate);
            Near("в левых осях - то же ожидание, с", mirrored.Wait, window.Wait, 1e-6);
            Near("и тот же курс, °", mirrored.Azimuth, window.Azimuth, 1e-6);

            // Аргумент перицентра выбирает одно из двух окон в сутки (2026-12-09): аргумент широты старта на
            // северном проходе asin(sin 7,55° / sin 20,9°) = 21,6°, на южном 158,4°.
            PlaneWindow byNorth = PlaneLaunch.Next(up, north, east, lat, normal, rate, 20.0, inc);
            PlaneWindow bySouth = PlaneLaunch.Next(up, north, east, lat, normal, rate, 160.0, inc);
            True(string.Format("аргумент 20° - северный проход, курс {0:0.0}°", byNorth.Azimuth),
                Math.Cos(byNorth.Azimuth * deg) > 0.0);
            True(string.Format("аргумент 160° - южный проход, курс {0:0.0}°", bySouth.Azimuth),
                Math.Cos(bySouth.Azimuth * deg) < 0.0);
            True("окна разные, оба в пределах суток",
                Math.Abs(byNorth.Wait - bySouth.Wait) > 1.0 && byNorth.Wait < day && bySouth.Wait < day);
            True("одно из них - ближайшее, без аргумента",
                Math.Abs(byNorth.Wait - window.Wait) < 1e-6 || Math.Abs(bySouth.Wait - window.Wait) < 1e-6);
            Near("аргумент широты на северном проходе, °", PlaneLaunch.ArgumentOfLatitude(lat, inc, 70.0), 21.6, 0.05);
            Near("на южном проходе, °", PlaneLaunch.ArgumentOfLatitude(lat, inc, 110.0), 158.4, 0.05);

            // Проход секунду назад - взлетать сразу; минуту назад - ждать следующего. Три секунды назад - тоже сразу
            // (с 2026-12-08): до плоскости 0,02°, меньше PlaneLaunch.Close.
            Site(lat, lon + (window.Wait + 1.0) * rate / deg, out up, out north, out east);
            Near("проход секунду назад - без ожидания, с",
                PlaneLaunch.Next(up, north, east, lat, normal, rate).Wait, 0.0, 1e-9);
            Site(lat, lon + (window.Wait + 3.0) * rate / deg, out up, out north, out east);
            PlaneWindow three = PlaneLaunch.Next(up, north, east, lat, normal, rate);
            True(string.Format("три секунды назад - до плоскости {0:0.000}°, взлёт сразу", three.Miss),
                three.Wait == 0.0 && three.Reachable && three.Miss < PlaneLaunch.Close);
            Site(lat, lon + (window.Wait + 60.0) * rate / deg, out up, out north, out east);
            PlaneWindow next = PlaneLaunch.Next(up, north, east, lat, normal, rate);
            True(string.Format("минуту назад - следующий проход через {0:0} с, другим курсом {1:0.00}°",
                next.Wait, next.Azimuth), next.Wait > 60.0 && Math.Abs(next.Azimuth - azimuth) > 30.0);

            // Широта 36,6° больше наклонения - ближе всего, когда над стартом
            // северная точка плоскости (долгота узла + 90°): курс на восток,
            // останется 36,6 − 20,9 = 15,7°.
            const double far = 36.6;
            Site(far, lon, out up, out north, out east);
            PlaneWindow miss = PlaneLaunch.Next(up, north, east, far, normal, rate);
            True("с 36,6° плоскость над стартом не проходит", !miss.Reachable);
            Near("останется до плоскости, °", miss.Miss, far - inc, 1e-6);
            Near("курс - строго на восток, °", miss.Azimuth, 90.0, 1e-6);
            double apex = (lon + miss.Wait * rate / deg - lan - 90.0) % 360.0;
            Near("взлёт, когда над стартом северная точка плоскости, °", Math.Min(Math.Abs(apex), 360.0 - Math.Abs(apex)),
                0.0, 1e-6);

            // Экватор Дюны (широта 0,026°) и Дюнолет с наклонением около 0° (2026-12-08): окно звало ждать 1 д 5 ч,
            // чтобы вместо 0,0° осталось 0,0°. Теперь ждать ради 0,1° и меньше незачем - взлёт сразу.
            const double dunaDay = 65517.86;
            const double dunaRate = 2.0 * Math.PI / dunaDay;
            foreach (double flat in new[] { 0.0, 0.01, 0.05 })
            {
                Vec3 eq = new Vec3(Math.Sin(flat * deg) * Math.Sin(50.0 * deg), -Math.Sin(flat * deg) * Math.Cos(50.0 * deg),
                    Math.Cos(flat * deg));
                Site(0.0264, -25.0, out up, out north, out east);
                PlaneWindow duna = PlaneLaunch.Next(up, north, east, 0.0264, eq, dunaRate);
                True(string.Format(CultureInfo.InvariantCulture,
                    "Дюна, широта 0.026°, плоскость {0}°: взлёт сразу, курс {1:0.0}°, останется {2:0.000}°", flat, duna.Azimuth,
                    duna.Miss), duna.Wait == 0.0 && duna.Reachable && duna.Miss < PlaneLaunch.Close
                    && Math.Abs(duna.Azimuth - 90.0) < 1.0);
            }

            // Широта 5°, над стартом северная точка плоскости (долгота узла + 90°): наклонение 4,95° - останется 0,05°,
            // это взлёт в плоскость, сразу. Наклонение 4,5° на 60° долготы раньше - ждать северной точки, останется 0,5°.
            Vec3 near = new Vec3(Math.Sin(4.95 * deg) * Math.Sin(lan * deg), -Math.Sin(4.95 * deg) * Math.Cos(lan * deg),
                Math.Cos(4.95 * deg));
            Site(5.0, lan + 90.0, out up, out north, out east);
            PlaneWindow almost = PlaneLaunch.Next(up, north, east, 5.0, near, rate);
            True(string.Format(CultureInfo.InvariantCulture, "широта 5°, наклонение 4.95°: взлёт сразу, останется {0:0.000}°",
                almost.Miss), almost.Wait == 0.0 && almost.Reachable && Math.Abs(almost.Miss - 0.05) < 1e-6);
            Vec3 lower = new Vec3(Math.Sin(4.5 * deg) * Math.Sin(lan * deg), -Math.Sin(4.5 * deg) * Math.Cos(lan * deg),
                Math.Cos(4.5 * deg));
            Site(5.0, lan + 30.0, out up, out north, out east);
            PlaneWindow wait = PlaneLaunch.Next(up, north, east, 5.0, lower, rate);
            Near("широта 5°, наклонение 4.5°: ждать северной точки 60° поворота, с", wait.Wait, day / 6.0, 1e-3);
            True(string.Format(CultureInfo.InvariantCulture, "и останется {0:0.00}° - не в плоскость", wait.Miss),
                !wait.Reachable && Math.Abs(wait.Miss - 0.5) < 1e-6);

            // Обратная орбита, 160°: курс на запад - к северу 288,55° или к югу 251,45°.
            Vec3 back = new Vec3(Math.Sin(160.0 * deg) * Math.Sin(40.0 * deg), -Math.Sin(160.0 * deg) * Math.Cos(40.0 * deg),
                Math.Cos(160.0 * deg));
            Site(lat, lon, out up, out north, out east);
            PlaneWindow retro = PlaneLaunch.Next(up, north, east, lat, back, rate);
            double west = 360.0 + Math.Asin(Math.Cos(160.0 * deg) / Math.Cos(lat * deg)) / deg;
            True(string.Format("обратная орбита - курс на запад: {0:0.00}°", retro.Azimuth),
                retro.Reachable && (Math.Abs(retro.Azimuth - west) < 1e-6 || Math.Abs(retro.Azimuth - (540.0 - west)) < 1e-6));

            // Поправка на вращение: к юго-востоку 109,55° при круговой 140 м/с и
            // вращении 9,2 м/с - atan2(131,92 − 9,2; −46,83) = 110,89°.
            Near("курс на юго-восток с поправкой на вращение, °",
                AscentProfile.HeadingFromAzimuth(180.0 - north45, 140.0, 9.2), 110.89, 0.01);
        }

        /// <summary>Оси старта на широте и долготе в правых осях с полюсом по Z.</summary>
        private static void Site(double latitude, double longitude, out Vec3 up, out Vec3 north, out Vec3 east)
        {
            const double deg = Math.PI / 180.0;
            double phi = latitude * deg;
            double lambda = longitude * deg;
            up = new Vec3(Math.Cos(phi) * Math.Cos(lambda), Math.Cos(phi) * Math.Sin(lambda), Math.Sin(phi));
            east = new Vec3(-Math.Sin(lambda), Math.Cos(lambda), 0.0);
            north = new Vec3(-Math.Sin(phi) * Math.Cos(lambda), -Math.Sin(phi) * Math.Sin(lambda), Math.Cos(phi));
        }

        private static Vec3 Mirror(Vec3 v)
        {
            return new Vec3(v.X, v.Y, -v.Z);
        }

        private static void CheckLanding()
        {
            Console.WriteLine("Посадка:");

            // Перицентр схода: Кербин - 40 % от 70 км, Муна - десятая радиуса под грунтом.
            Near("сход у Кербина - перицентр, м", Descent.DeorbitPeriapsis(true, 70000.0, KerbinRadius), 28000.0, 1e-9);
            Near("сход у Муны - перицентр, м", Descent.DeorbitPeriapsis(false, 0.0, MunRadius), -20000.0, 1e-9);

            // Отвесное падение у огромного тела - тяжесть постоянна, 1,62 м/с². Тяга
            // 10 м/с², в расчёте 90 % - 9; чистое торможение 7,38 м/с². С 300 м/с:
            // путь 300²/(2·7,38) = 6 097,56 м, время 300/7,38 = 40,65 с.
            const double huge = 1e9;
            double flatMu = 1.62 * huge * huge;
            Func<double, double> ground = x => 0.0;
            var steady = new Lander(10.0, 1.0, 0.0, 0.0);
            BrakeStop fall = Descent.Brake(10000.0, -300.0, 0.0, huge, flatMu, steady, null, ground);
            True("отвесно: остановится", fall.Stops);
            Near("отвесно: потеря высоты, м", fall.Drop, 6097.56, 1.0);
            Near("отвесно: время, с", fall.Time, 40.65, 0.05);
            Near("отвесно: запас над грунтом, м", fall.Clearance, 10000.0 - 6097.56, 1.0);

            // Топливо убывает - торможение к концу сильнее, путь короче.
            BrakeStop burning = Descent.Brake(10000.0, -300.0, 0.0, huge, flatMu,
                new Lander(10.0, 1.0, 300.0, 0.0), null, ground);
            True("с расходом топлива путь короче", burning.Stops && burning.Drop < fall.Drop - 100.0);

            // У Муны, с кривизной: 500 м/с вбок на 5 км. Тот же расчёт мелким шагом
            // в 1 мс - те же потеря высоты и путь.
            BrakeStop skim = Descent.Brake(5000.0, 0.0, 500.0, MunRadius, MunMu, steady, null, ground);
            double rz = 5000.0, rvz = 0.0, rvx = 500.0, rx = 0.0;
            const double fine = 0.001;
            while (rvx * rvx + rvz * rvz > 0.09)
            {
                double r = MunRadius + rz;
                double v = Math.Sqrt(rvx * rvx + rvz * rvz);
                double ax = -9.0 * rvx / v - rvx * rvz / r;
                double az = -9.0 * rvz / v - MunMu / (r * r) + rvx * rvx / r;
                rvx += ax * fine;
                rvz += az * fine;
                rx += rvx * fine * MunRadius / r;
                rz += rvz * fine;
            }
            True("у Муны: остановится", skim.Stops);
            Near("у Муны: потеря высоты - как шагом 1 мс, м", skim.Drop, 5000.0 - rz, 2.0);
            Near("у Муны: путь - как шагом 1 мс, м", skim.Distance, rx, 5.0);

            // Холм в 3 км высотой на 1–2 км пути: над ним запаса нет.
            Func<double, double> hill = x => x > 1000.0 && x < 2000.0 ? 3000.0 : 0.0;
            True("холм на пути - запас ниже нуля",
                Descent.Brake(2500.0, -10.0, 300.0, huge, flatMu, steady, null, hill).Clearance < 0.0);

            // Сопротивление помогает. Без тяги не остановиться: предельная скорость
            // √(g/(k·ρ)) = √(1,62/0,001) = 40 м/с, и аппарат врезается.
            Func<double, double> air = h => 1.0;
            BrakeStop dragged = Descent.Brake(10000.0, -300.0, 0.0, huge, flatMu,
                new Lander(10.0, 1.0, 0.0, 0.001), air, ground);
            True("с сопротивлением путь короче", dragged.Stops && dragged.Drop < fall.Drop - 500.0);
            BrakeStop chute = Descent.Brake(2000.0, -50.0, 0.0, huge, flatMu,
                new Lander(0.0, 1.0, 0.0, 0.001), air, ground);
            True("одно сопротивление - не остановится, врежется", !chute.Stops && chute.Clearance < 0.0);

            // Тяга торможения: полоса при 100 м/с вниз - 50 + 100·2 = 250 м сверх запаса 50 м.
            Near("торможение: далеко - тяги нет", Descent.BrakeThrottle(10000.0, -100.0), 0.0, 1e-12);
            Near("торможение: на запасе - полная", Descent.BrakeThrottle(50.0, -100.0), 1.0, 1e-12);
            Near("торможение: посередине полосы - половина", Descent.BrakeThrottle(175.0, -100.0), 0.5, 1e-12);

            // Скорость спуска, тяга 6 м/с², тяжесть 1,62: на 40 м - 1 + 10; у земли - 1;
            // на 400 м - по тяге 0,8·√(2·(0,9·6 − 1,62)·400) = 43,99, а не 100.
            Near("спуск на 40 м, м/с", Descent.DescentSpeed(40.0, 1.0, 6.0, 1.62), 11.0, 1e-9);
            Near("спуск у земли, м/с", Descent.DescentSpeed(0.0, 1.0, 6.0, 1.62), 1.0, 1e-9);
            Near("спуск на 400 м - по тяге, м/с", Descent.DescentSpeed(400.0, 1.0, 6.0, 1.62),
                1.0 + 0.8 * Math.Sqrt(2.0 * 3.78 * 400.0), 1e-9);

            // Плавный спуск с 60 м: 10 м/с вниз, 3 м/с вбок, тяга 6 м/с²; ось
            // поворачивается не быстрее 20°/с, тяга растёт за 2 с. Касание - около
            // заданного 1 м/с, вбок почти ноль, вверх не подбрасывает.
            var up = new Vec3(0.0, 0.0, 1.0);
            var position = new Vec3(0.0, 0.0, 60.0);
            var velocity = new Vec3(3.0, 0.0, -10.0);
            Vec3 nose = up;
            double throttle = 0.0;
            double climb = double.NegativeInfinity;
            double time = 0.0;
            const double dt = 0.02;
            while (position.Z > 0.0 && time < 120.0)
            {
                Vec3 direction;
                double want = Descent.Final(position.Z, velocity.Z, new Vec3(velocity.X, velocity.Y, 0.0), up, nose,
                    1.62, 0.0, 6.0, 1.0, position.Z, 1.0, throttle * 6.0, out direction);
                nose = Turn(nose, direction, 20.0 * dt);
                throttle = Burn.Rise(throttle, want, dt);
                velocity = velocity + (nose * (throttle * 6.0) + up * -1.62) * dt;
                position = position + velocity * dt;
                climb = Math.Max(climb, velocity.Z);
                time += dt;
            }
            Near("спуск: касание, м/с", -velocity.Z, 1.0, 0.5);
            Near("спуск: вбок при касании, м/с", new Vec3(velocity.X, velocity.Y, 0.0).Length, 0.0, 0.5);
            True("спуск: вверх не подбрасывает", climb < 0.5);
            True("спуск: быстрее минуты", time < 60.0);

            // Спуск по эллипсу 80 × 250 км у Кербина: 765 км - на пути вниз.
            OrbitShape ellipse = Equatorial(680000.0, AtPeriapsis(680000.0, 850000.0));
            double downAt = ellipse.NextDescent(765000.0, 0.0);
            Vec3 rd, vd;
            ellipse.StateAt(downAt, out rd, out vd);
            Near("спуск до 765 км - радиус, м", rd.Length, 765000.0, 1.0);
            True("спуск до 765 км - на пути вниз", Vec3.Dot(rd, vd) < 0.0);
            True("ниже перицентра - никогда", double.IsNaN(ellipse.NextDescent(670000.0, 0.0)));

            // Когда тормозить у Муны: из апоцентра 30 км по эллипсу с перицентром −20 км,
            // рельеф до 7 км, тяга 10 м/с². В найденный момент тяга ещё не нужна, через
            // полсекунды - уже нужна, и это раньше высшей точки рельефа.
            double ra = MunRadius + 30000.0;
            double rp = MunRadius - 20000.0;
            double va = Math.Sqrt(MunMu * 2.0 * rp / (ra * (ra + rp)));
            OrbitShape descent = OrbitShape.Of(new Vec3(ra, 0.0, 0.0), new Vec3(0.0, va, 0.0), MunMu, 0.0);
            var spin = new Vec3(0.0, 0.0, 2.0 * Math.PI / 138984.38);
            var lander = new Lander(20.0, 2.0, 0.0, 0.0);
            double until = descent.NextDescent(MunRadius + 7000.0, 0.0);
            double brake = Descent.BrakeTime(descent, spin, MunRadius, lander, 7000.0, 0.0, until);
            True("тормозить - раньше высшей точки рельефа", brake > 0.0 && brake < until);
            True("в найденный момент тяга ещё не нужна", !Due(descent, spin, lander, 7000.0, brake));
            True("через полсекунды - уже нужна", Due(descent, spin, lander, 7000.0, brake + 0.5));

            Land("посадка у Муны", descent, spin, until, lander, ground, 0.0);
            Land("слабая тяга, 3 м/с²", descent, spin, until, new Lander(6.0, 2.0, 0.0, 0.0), ground, 0.0);
            Func<double, double> plateau = x => x > 20000.0 ? 2000.0 : 0.0;
            Land("плато 2 км под концом пути", descent, spin, until, lander, plateau, 2000.0);

            CheckLandingSlope();
            CheckLandingTurn();
            CheckLandingWobble();
            CheckPointLanding();
            CheckPointBrake();
        }

        /// <summary>
        /// Раскачка на последних метрах (2027-01-01): посадка в точку 69-тонного рудовоза на Минмус. Начало - из
        /// журнала: плавный спуск с 265 м над рельефом, вниз 1,2 м/с, вбок 2,0, нос в 68° от вертикали, до точки 1 м;
        /// 8 LV-N по 60 кН без подвеса, поворачивают маховики 60,5 кН·м, инерция 664 т·м². Тогда снос не гасили, пока
        /// падали, аппарат проскочил точку на 50 м и в последних метрах лёг на 25° обратно к ней: в журнале касание
        /// через 36 с с креном 22°, прежней модели - 39 с и 25°, вбок 2 м/с.
        /// </summary>
        private static void CheckLandingWobble()
        {
            Console.WriteLine("Посадка: раскачка на последних метрах:");
            const double deg = 180.0 / Math.PI;
            const double accel = 60.5 / 664.0;
            double most = Descent.MaxTilt / deg;
            Near("наклон, когда времени много, - весь, °", Descent.TiltLimit(100.0, accel) * deg, Descent.MaxTilt, 1e-9);
            True("за 1 с до касания наклон меньше 2°", Descent.TiltLimit(1.0, accel) * deg < 2.0);
            double tilt = Descent.TiltLimit(4.0, accel);
            Near("из этого наклона успевает встать, с", Descent.TiltShare * AttitudeRegulator.TurnTime(tilt, accel), 4.0, 0.01);
            Near("крутить нечем - наклон как прежде", Descent.TiltLimit(0.0, 0.0), most, 1e-12);
            Near("у земли по закону спуска времени нет, с", Descent.TimeToGround(0.0, 1.0), 0.0, 1e-12);
            Near("с 40 м до касания, с", Descent.TimeToGround(40.0, 1.0), 4.0 * Math.Log(11.0), 1e-9);
            // Падаем с 265 м: через посчитанное время скорость и правда сходится с законом спуска.
            double wait = Descent.TimeToBrake(1.0 + 0.25 * 265.0 - 1.2, -1.2, 0.491);
            Near("к началу торможения скорость по закону", 1.2 + 0.491 * wait,
                1.0 + 0.25 * (265.0 - 1.2 * wait - 0.5 * 0.491 * wait * wait), 1e-9);

            // Нос наклонён против сноса и тяга идёт: при 0,1 м/с пора ставить нос обратно, а не держать.
            var up = new Vec3(0.0, 0.0, 1.0);
            var leaning = new Vec3(-Math.Sin(most), 0.0, Math.Cos(most));
            Vec3 direction;
            Descent.Final(20.0, -8.0, new Vec3(0.1, 0.0, 0.0), up, leaning, 0.491, 0.0, 6.96, 1.0, 20.0, accel, 3.0, out direction);
            True(string.Format("наклон гонит вбок - команда уже в обратную сторону ({0:0.000})", direction.X), direction.X > 0.0);
            // Падаем высоко, быстрее не надо: снос всё равно гасим, малой тягой.
            double early = Descent.Final(200.0, -10.0, new Vec3(2.0, 0.0, 0.0), up, up, 0.491, 0.0, 6.96, 1.0, 200.0, accel, 0.0,
                out direction);
            True(string.Format("в падении снос гасим: тяга {0:0.000}, наклон против сноса", early), early > 0.0 && direction.X < 0.0);
            Near("под парашютами в падении тяги нет", Descent.Final(200.0, -10.0, new Vec3(2.0, 0.0, 0.0), up, up, 0.491, 0.4,
                6.96, 1.0, 200.0, accel, 0.0, out direction), 0.0, 1e-12);

            Wobble("RCS выключен", 60.5, 1.0);
            Wobble("RCS включён", 115.0, 1.0);
            Wobble("точка позади", 60.5, -1.0);
        }

        /// <summary>Плавный спуск в точку по шагам в вертикальной плоскости, подход - как в <c>LandingPilot</c>.</summary>
        private static void Wobble(string title, double wheels, double target)
        {
            const double gravity = 0.491, thrust = 480.0, mass = 69.0, inertia = 664.0, dt = 0.02;
            var up = new Vec3(0.0, 0.0, 1.0);
            var regulator = new AttitudeRegulator();
            var torque = new Vec3(wheels, wheels, wheels);
            var moment = new Vec3(inertia, inertia, inertia);
            double turn = wheels / inertia, accel = thrust / mass;
            double z = 265.0, x = 0.0, vz = -1.2, vx = 2.0, throttle = 0.0, rate = 0.0, time = 0.0, held = 0.0;
            // Наклон носа от вертикали, по ходу - плюс: сначала против движения.
            double phi = -68.0 * Math.PI / 180.0;
            double low = 0.0;
            while (z > 0.0 && time < 200.0)
            {
                var offset = new Vec3(target - x, 0.0, 0.0);
                var drift = new Vec3(vx, 0.0, 0.0) - Descent.Approach(offset, z, turn);
                double height = z;
                if (offset.Length > Descent.ApproachDone && offset.Length <= Descent.ApproachRange
                    && z < 2.0 * Descent.HoldHeight && held < Descent.HoldTime)
                {
                    held += dt;
                    height = Math.Max(0.0, height - Descent.HoldHeight);
                }
                Vec3 direction;
                double want = Descent.Final(height, vz, drift, up, new Vec3(Math.Sin(phi), 0.0, Math.Cos(phi)), gravity, 0.0,
                    accel, 1.0, z, turn, throttle * accel, out direction);
                double wanted = Math.Atan2(direction.X, direction.Z);
                want *= Descent.NoseShare(Math.Abs(wanted - phi) * 180.0 / Math.PI, turn);
                rate += regulator.Step(new Vec3(wanted - phi, 0.0, 0.0), new Vec3(rate, 0.0, 0.0), torque, moment, dt).X * turn * dt;
                throttle = Burn.Rise(throttle, Math.Max(0.0, Math.Min(1.0, want)), dt);
                phi += rate * dt;
                vx += Math.Sin(phi) * throttle * accel * dt;
                vz += (Math.Cos(phi) * throttle * accel - gravity) * dt;
                x += vx * dt;
                z += vz * dt;
                time += dt;
                if (z < 5.0)
                {
                    low = Math.Max(low, Math.Abs(phi) * 180.0 / Math.PI);
                }
            }
            double lean = Math.Abs(phi) * 180.0 / Math.PI;
            True(string.Format("{0}: касание с креном {1:0.0}° - меньше 5", title, lean), lean < 5.0);
            True(string.Format("{0}: вбок при касании {1:0.00} м/с - меньше 1", title, Math.Abs(vx)), Math.Abs(vx) < 1.0);
            True(string.Format("{0}: вниз при касании {1:0.00} м/с - около 1", title, -vz), Math.Abs(-vz - 1.0) <= 0.6);
            True(string.Format("{0}: ниже 5 м нос не дальше {1:0}° от вертикали - меньше 12", title, low), low < 12.0);
            True(string.Format("{0}: до точки {1:0} м - меньше 20", title, Math.Abs(target - x)), Math.Abs(target - x) < 20.0);
        }

        /// <summary>
        /// Посадка с разворотом (2026-11-03): «Рудовоз» разбился на Айке в последние 62 м. Сперва -
        /// что модель повторяет журнал той посадки прежними правилами; потом - запас на разворот,
        /// правило конца торможения и тяга по углу носа: посадка целиком для разных аппаратов.
        /// </summary>
        private static void CheckLandingTurn()
        {
            Console.WriteLine("Посадка: разворот и запас:");
            const double deg = Math.PI / 180.0;
            const double IkeRadius = 130000.0;
            const double IkeMu = 1.8568e10;

            // Время разворота - против настоящего регулятора.
            foreach (double[] turn in new[]
            {
                new[] { 70.0, 0.075 }, new[] { 20.0, 0.075 }, new[] { 70.0, 0.5 }, new[] { 90.0, 0.03 }, new[] { 5.0, 0.3 },
            })
            {
                // Формула - до самой цели, регулятор здесь - до 2° от неё: хвост кривой не считаем.
                double curve = 2.0 * turn[1] * AttitudeRegulator.Soften * AttitudeRegulator.Soften;
                double formula = AttitudeRegulator.TurnTime(turn[0] * deg, turn[1]) - 2.0 * Math.Sqrt(2.0 * deg / curve);
                double steps = TurnBySteps(turn[0] * deg, turn[1]);
                True(string.Format("разворот на {0:0}° при {1:0.000} рад/с²: {2:0.0} с по формуле, {3:0.0} с регулятором",
                    turn[0], turn[1], formula, steps), Math.Abs(formula - steps) <= 0.25 * steps);
            }
            Near("разворот на ноль", AttitudeRegulator.TurnTime(0.0, 0.1), 0.0, 1e-12);
            True("без момента разворота нет", double.IsPositiveInfinity(AttitudeRegulator.TurnTime(1.0, 0.0)));

            // Запас: 50 м и пролёт за время разворота.
            Near("запас без момента - обычный, м", Descent.TurnReserve(1.2, 0.0, 1.1), Descent.Reserve, 1e-12);
            double tilt70 = Descent.TurnReserve(70.0 * deg, 0.075, 1.1);
            True(string.Format("запас «Рудовоза» {0:0} м - от 130 до 190", tilt70), tilt70 > 130.0 && tilt70 < 190.0);
            True("чем слабее маховики, тем больше запас", Descent.TurnReserve(70.0 * deg, 0.03, 1.1) > tilt70 + 50.0);
            True("чем сильнее тяжесть, тем больше запас", Descent.TurnReserve(70.0 * deg, 0.075, 5.0) > tilt70 + 100.0);
            Near("запас - не больше, м", Descent.TurnReserve(1.5, 0.001, 9.8), Descent.MaxReserve, 1e-12);

            // Торможение знает наклон к своему концу: «Рудовоз», тяга в 25–28 раз больше тяжести.
            Func<double, double> flatIke = x => 0.0;
            var ore = new Lander(2625.0, 94.55, 380.0, 0.0) { TurnAccel = 120.0 / 1600.0 };
            BrakeStop oreStop = Descent.Brake(847.0, -72.0, 361.2, IkeRadius, IkeMu, ore, null, flatIke);
            True(string.Format("нос «Рудовоза» к концу торможения в {0:0}° от вертикали - от 65 до 80", oreStop.Tilt / deg),
                oreStop.Tilt > 65.0 * deg && oreStop.Tilt < 80.0 * deg);
            True(string.Format("нужный запас «Рудовоза» {0:0} м - от 130 до 190", oreStop.Reserve),
                oreStop.Reserve > 130.0 && oreStop.Reserve < 190.0);
            BrakeStop plainStop = Descent.Brake(847.0, -72.0, 361.2, IkeRadius, IkeMu, new Lander(2625.0, 94.55, 380.0, 0.0), null,
                flatIke);
            Near("без момента в расчёте запас обычный, м", plainStop.Reserve, Descent.Reserve, 1e-12);
            Near("наклон от момента не зависит, рад", plainStop.Tilt, oreStop.Tilt, 1e-12);
            BrakeStop weakStop = Descent.Brake(40000.0, -60.0, 300.0, MunRadius, MunMu, new Lander(25.0, 10.0, 345.0, 0.0), null, flatIke);
            True(string.Format("при слабой тяге скорость поворачивает вниз: {0:0}° - ближе к вертикали", weakStop.Tilt / deg),
                weakStop.Tilt < oreStop.Tilt - 20.0 * deg);
            BrakeInAirTilt(oreStop.Tilt);

            // Торможение начинается раньше на столько, сколько нужно на разворот: и в расчёте ускорения времени, и в расчёте места.
            double ikeA = 180000.0;
            double ikeP = 117000.0;
            OrbitShape ikeFall = OrbitShape.Of(new Vec3(ikeA, 0.0, 0.0),
                new Vec3(0.0, Math.Sqrt(IkeMu * 2.0 * ikeP / (ikeA * (ikeA + ikeP))), 0.0), IkeMu, 0.0);
            double ikeUntil = ikeFall.NextDescent(IkeRadius, 0.0);
            double plainAt = Descent.BrakeTime(ikeFall, new Vec3(), IkeRadius, new Lander(2625.0, 94.55, 380.0, 0.0), 0.0, 0.0, ikeUntil);
            double turnAt = Descent.BrakeTime(ikeFall, new Vec3(), IkeRadius, ore, 0.0, 0.0, ikeUntil);
            True(string.Format("с разворотом тормозить на {0:0.0} с раньше - от 1 до 4", plainAt - turnAt),
                plainAt - turnAt > 1.0 && plainAt - turnAt < 4.0);

            // Тяга по нужному запасу: полоса при 100 м/с вниз - 250 м.
            Near("тяга: запас 155 м - на нём полная", Descent.BrakeThrottle(155.0, -100.0, 155.0), 1.0, 1e-12);
            Near("тяга: запас 155 м - посередине полосы половина", Descent.BrakeThrottle(280.0, -100.0, 155.0), 0.5, 1e-12);
            Near("тяга: запас 155 м - выше полосы ноль", Descent.BrakeThrottle(405.0, -100.0, 155.0), 0.0, 1e-12);
            Near("тяга в точку: на нужном запасе - расчётная", Descent.PointThrottle(155.0, -100.0, 155.0), Descent.Share, 1e-12);
            Near("тяга в точку: выше полосы ноль", Descent.PointThrottle(405.0, -100.0, 155.0), 0.0, 1e-12);

            // Конец торможения.
            True("конец: медленно и бока нет", Descent.BrakeOver(9.0, 1.0, 100.0, 155.0));
            True("не конец: бок ещё есть", !Descent.BrakeOver(9.0, 5.0, 100.0, 155.0));
            True("не конец: быстро", !Descent.BrakeOver(12.0, 1.0, 100.0, 155.0));
            True("конец: бок есть, но земля близко", Descent.BrakeOver(9.0, 5.0, 70.0, 155.0));
            True("не конец: быстро и земля близко", !Descent.BrakeOver(12.0, 5.0, 10.0, 155.0));

            // Хвост тяги: 30 м/с² - остаток за 0,5 с.
            Near("хвост: быстро - вся тяга", Descent.Tail(20.0, 30.0), 1.0, 1e-12);
            Near("хвост: 7,5 м/с - половина", Descent.Tail(7.5, 30.0), 0.5, 1e-12);
            Near("хвост: без тяги - не мешает", Descent.Tail(7.5, 0.0), 1.0, 1e-12);
            Near("тяга выше 10 м/с - по запасу", Descent.BrakeShare(0.3, 200.0, 30.0), 0.3, 1e-12);
            Near("тяга выше 10 м/с - и не больше хвоста", Descent.BrakeShare(0.9, 12.0, 30.0), 0.8, 1e-12);
            Near("тяга ниже 10 м/с - гасит бок и без запаса", Descent.BrakeShare(0.0, 7.5, 30.0), 0.5, 1e-12);

            // Тяга по углу носа.
            Near("нос близко - вся тяга", Descent.NoseShare(20.0, 0.075), 1.0, 1e-12);
            Near("нос в 45° - половина", Descent.NoseShare(45.0, 0.075), 0.5, 1e-12);
            Near("нос в 70° - ноль", Descent.NoseShare(70.0, 0.075), 0.0, 1e-12);
            Near("без момента поворачивает сама тяга - вся", Descent.NoseShare(70.0, 0.005), 1.0, 1e-12);

            // Опоздание тяги из-за носа.
            Near("нос лёг - опоздания нет, с", Descent.Late(0.1, 10.0 * deg, 0.075), 0.0, 1e-12);
            Near("нечем считать - опоздания нет, с", Descent.Late(1.2, 10.0 * deg, 0.0), 0.0, 1e-12);
            double late = Descent.Late(60.0 * deg, 10.0 * deg, 0.075);
            True(string.Format("нос в 60°: тяга опоздает на {0:0.0} с - от 4 до 12", late), late > 4.0 && late < 12.0);

            // Журнал 2026-11-03: начало на 847 м, 368,3 м/с, запас 251 м; конец через 15,8 с - 62 м,
            // 3,5 м/с вниз, 9,4 м/с вбок; касание через 8,35 с на 17 м/с. Рельеф на пути - 20 м/км:
            // такой даёт и те же 251 м запаса в начале. Разворот не быстрее 2 °/с - как у SAS.
            Func<double, double> slope = x => 0.02 * x;
            StandResult old = Stand(847.0, -72.0, 361.2, 2.0, IkeMu, IkeRadius, 2625.0, 380.0, 94.55, 1600.0, 120.0, 4.0, slope, false, 2.0);
            Near("журнал: конец торможения, с", old.EndTime, 15.8, 1.2);
            Near("журнал: высота в конце, м", old.EndHeight, 62.0, 4.0);
            Near("журнал: вниз в конце, м/с", old.EndDown, 3.5, 0.6);
            Near("журнал: вбок в конце, м/с", old.EndSide, 9.4, 0.6);
            Near("журнал: нос в конце от вертикали, °", Math.Abs(old.EndTilt), 72.0, 5.0);
            True(string.Format("прежние правила: аппарат наклонён на {0:0}° при касании, вбок {1:0.0} м/с", Math.Abs(old.Tilt), Math.Abs(old.Side)),
                Math.Abs(old.Tilt) > 30.0 && Math.Abs(old.Side) > 5.0);

            // Новые правила. Начало - за 30 с до торможения: по эллипсу, как после схода.
            LandTurn("«Рудовоз» на Айке", IkeMu, IkeRadius, 180000.0, 117000.0, 2625.0, 380.0, 94.55, 1600.0, 120.0, 4.0, slope, 500.0, 30.0, 0.0, 450.0);
            LandTurn("«Рудовоз», инерция 2400, маховики 80", IkeMu, IkeRadius, 180000.0, 117000.0, 2625.0, 380.0, 94.55, 2400.0, 80.0, 4.0, slope, 500.0, 30.0, 0.0, 480.0);
            LandTurn("«Рудовоз» из ручного ускорения: нос в 60°, 7 с до торможения", IkeMu, IkeRadius, 180000.0, 117000.0, 2625.0, 380.0, 94.55, 1600.0, 120.0, 4.0, slope, 500.0, 7.0, 60.0, 450.0);
            Func<double, double> flatMun = x => 0.0;
            double munA = MunRadius + 30000.0;
            double munP = MunRadius - 20000.0;
            LandTurn("лёгкий на Муне", MunMu, MunRadius, munA, munP, 60.0, 345.0, 10.0, 15.0, 10.0, 1.0, flatMun, 0.0, 30.0, 0.0, 800.0);
            LandTurn("слабая тяга на Муне, 2,5 м/с²", MunMu, MunRadius, munA, munP, 25.0, 345.0, 10.0, 15.0, 10.0, 1.0, flatMun, 0.0, 30.0, 0.0, 1100.0);
            LandTurn("тяжёлый на Тайло", 2.82528e12, 600000.0, 700000.0, 540000.0, 800.0, 345.0, 30.0, 200.0, 30.0, 2.0, flatMun, 0.0, 30.0, 0.0, 2700.0);
        }

        private static void BrakeInAirTilt(double vacuumTilt)
        {
            // С воздухом - те же наклон и запас, когда воздуха почти нет: «Рудовоз» как у Айка.
            const double deg = Math.PI / 180.0;
            var thin = new LandingAir
            {
                Depth = 1000.0,
                Density = h => 0.0,
                Sound = h => 300.0,
                DragK = (mach, flow) => 0.0,
            };
            var ore = new Lander(2625.0, 94.55, 380.0, 0.0) { TurnAccel = 120.0 / 1600.0 };
            Vec3 point;
            BrakeStop stop = Descent.BrakeInAir(new Vec3(130847.0, 0.0, 0.0), new Vec3(-72.0, 361.2, 0.0), new Vec3(), 130000.0, 1.8568e10,
                ore, thin, x => 0.0, out point);
            Near("наклон и в расчёте с воздухом, °", stop.Tilt / deg, vacuumTilt / deg, 2.0);
            True(string.Format("запас и в расчёте с воздухом {0:0} м - от 130 до 190", stop.Reserve), stop.Reserve > 130.0 && stop.Reserve < 190.0);
        }

        /// <summary>Сколько секунд настоящий регулятор поворачивает на угол с места, до 2° от цели.</summary>
        private static double TurnBySteps(double angle, double accel)
        {
            const double dt = 0.02;
            var regulator = new AttitudeRegulator();
            double left = angle;
            double rate = 0.0;
            double time = 0.0;
            var torque = new Vec3(accel, accel, accel);
            var inertia = new Vec3(1.0, 1.0, 1.0);
            while (time < 1000.0 && left > 2.0 * Math.PI / 180.0)
            {
                Vec3 demand = regulator.Step(new Vec3(left, 0.0, 0.0), new Vec3(rate, 0.0, 0.0), torque, inertia, dt);
                rate += demand.X * accel * dt;
                left -= rate * dt;
                time += dt;
            }
            return time;
        }

        private struct StandResult
        {
            /// <summary>Конец торможения: когда, высота над рельефом, вниз, вбок, наклон носа от вертикали, нужный запас.</summary>
            public double EndTime, EndHeight, EndDown, EndSide, EndTilt, Reserve;

            /// <summary>Касание: вниз, вбок, наклон носа, °; Δv, м/с; с начала торможения до касания, с.</summary>
            public double Down, Side, Tilt, DeltaV, Time;
        }

        /// <summary>
        /// Посадка в плоскости, как её ведёт автопилот, с поворотом твёрдого тела: инерция, момент
        /// маховиков и подвеса на 3° на плече <paramref name="arm"/>, тяга растёт за 2 с. Нос - от
        /// вертикали к направлению движения, настоящим регулятором; <paramref name="sasRate"/> больше
        /// нуля - как SAS в журнале, не быстрее стольких °/с. <paramref name="plan"/> - новые правила
        /// (запас на разворот, боковая скорость, хвост тяги, тяга по углу носа), иначе прежние.
        /// </summary>
        private static StandResult Stand(double z, double vz, double vx, double noseOff, double mu, double radius, double thrust, double isp,
            double mass, double inertia, double wheels, double arm, Func<double, double> ground, bool plan, double sasRate)
        {
            const double dt = 0.02;
            const double deg = Math.PI / 180.0;
            var up = new Vec3(0.0, 0.0, 1.0);
            var regulator = new AttitudeRegulator();
            var result = new StandResult { EndTime = double.NaN, Reserve = Descent.Reserve };
            double flow = thrust / (isp * Burn.G0);
            double quiet = plan ? wheels / inertia : 0.0;
            double phi = Math.Atan2(-vx, -vz) + noseOff * deg;
            double m = mass, x = 0.0, t = 0.0, w = 0.0, throttle = 0.0, brakeWant = 0.0, predicted = -1.0, used = 0.0;
            bool final = false;
            while (t < 1500.0 && z > ground(x))
            {
                double speed = Math.Sqrt(vx * vx + vz * vz);
                double height = z - ground(x);
                double r = radius + z;
                double gravity = mu / (r * r);
                double accel = thrust / m;
                if (!final && (plan ? Descent.BrakeOver(speed, Math.Abs(vx), height, result.Reserve) : speed < Descent.FinalSpeed))
                {
                    final = true;
                    result.EndTime = t;
                    result.EndHeight = height;
                    result.EndDown = -vz;
                    result.EndSide = vx;
                    result.EndTilt = phi / deg;
                }
                double want, wanted;
                if (final)
                {
                    Vec3 direction;
                    want = Descent.Final(height, vz, new Vec3(vx, 0.0, 0.0), up, new Vec3(Math.Sin(phi), 0.0, Math.Cos(phi)), gravity, 0.0, accel,
                        1.0, height, quiet, throttle * accel, out direction);
                    wanted = Math.Atan2(direction.X, direction.Z);
                    if (plan)
                    {
                        want *= Descent.NoseShare(Math.Abs(wanted - phi) / deg, quiet);
                    }
                }
                else
                {
                    wanted = Math.Atan2(-vx, -vz);
                    if (t - predicted >= 0.1 && vz < 0.0)
                    {
                        predicted = t;
                        double from = x;
                        BrakeStop stop = Descent.Brake(z, vz, vx, radius, mu, new Lander(thrust, m, isp, 0.0) { TurnAccel = quiet }, null,
                            d => ground(from + d));
                        result.Reserve = stop.Reserve;
                        double late = Descent.Late(Math.Abs(wanted - phi), 10.0 * deg, quiet);
                        brakeWant = Descent.BrakeThrottle(stop.Clearance - late * Math.Abs(vz), vz, stop.Reserve);
                    }
                    want = Burn.AngleShare(Math.Abs(wanted - phi) / deg, 10.0, 30.0)
                           * (plan ? (vz < 0.0 ? Descent.BrakeShare(brakeWant, speed, accel) : 0.0) : brakeWant);
                }
                throttle = Burn.Rise(throttle, Math.Max(0.0, Math.Min(1.0, want)), dt);

                double torque = wheels + thrust * throttle * Math.Sin(3.0 * deg) * arm;
                double epsilon = torque / inertia;
                double error = wanted - phi;
                if (sasRate > 0.0)
                {
                    double rate = Math.Sign(error) * Math.Min(sasRate * deg, Math.Sqrt(1.6 * epsilon * Math.Abs(error)));
                    w += Math.Max(-epsilon * dt, Math.Min(epsilon * dt, (final ? rate : Math.Sign(error) * Math.Sqrt(1.6 * epsilon * Math.Abs(error))) - w));
                }
                else
                {
                    Vec3 demand = regulator.Step(new Vec3(error, 0.0, 0.0), new Vec3(w, 0.0, 0.0), new Vec3(torque, torque, torque),
                        new Vec3(inertia, inertia, inertia), dt);
                    w += demand.X * epsilon * dt;
                }
                phi += w * dt;

                double push = accel * throttle;
                double ax = push * Math.Sin(phi) - vx * vz / r;
                double az = push * Math.Cos(phi) - gravity + vx * vx / r;
                x += vx * dt * radius / r;
                z += vz * dt;
                vx += ax * dt;
                vz += az * dt;
                m -= flow * throttle * dt;
                used += push * dt;
                t += dt;
            }
            result.Down = -vz;
            result.Side = vx;
            result.Tilt = phi / deg;
            result.DeltaV = used;
            result.Time = t;
            return result;
        }

        /// <summary>
        /// Посадка целиком по эллипсу <paramref name="apo"/> × <paramref name="peri"/> (радиусы, м): начало за
        /// <paramref name="lead"/> с до момента <see cref="Descent.BrakeTime"/> над рельефом <paramref name="highest"/>, нос в
        /// <paramref name="noseOff"/>° от нужного. Касание - мягкое, вертикально, без сноса, торможение кончилось выше земли.
        /// </summary>
        private static void LandTurn(string title, double mu, double radius, double apo, double peri, double thrust, double isp, double mass,
            double inertia, double wheels, double arm, Func<double, double> ground, double highest, double lead, double noseOff, double maxDeltaV)
        {
            double va = Math.Sqrt(mu * 2.0 * peri / (apo * (apo + peri)));
            OrbitShape descent = OrbitShape.Of(new Vec3(apo, 0.0, 0.0), new Vec3(0.0, va, 0.0), mu, 0.0);
            var lander = new Lander(thrust, mass, isp, 0.0) { TurnAccel = wheels / inertia };
            double until = descent.NextDescent(radius + highest, 0.0);
            double brake = Descent.BrakeTime(descent, new Vec3(), radius, lander, highest, 0.0, until);
            Vec3 r0, v0;
            descent.StateAt(brake - lead, out r0, out v0);
            Vec3 up0 = r0 / r0.Length;
            double vz0 = Vec3.Dot(v0, up0);
            double vx0 = (v0 - up0 * vz0).Length;
            StandResult result = Stand(r0.Length - radius, vz0, vx0, noseOff, mu, radius, thrust, isp, mass, inertia, wheels, arm, ground, true, 0.0);
            True(string.Format("{0}: торможение кончилось в {1:0} м над рельефом, вниз {2:0.0}, вбок {3:0.0}, запас {4:0}", title, result.EndHeight,
                result.EndDown, Math.Abs(result.EndSide), result.Reserve), result.EndHeight > 30.0);
            True(string.Format("{0}: касание вниз {1:0.00} м/с - около 1", title, result.Down), Math.Abs(result.Down - 1.0) <= 0.7);
            True(string.Format("{0}: вбок при касании {1:0.00} м/с - меньше 0,5", title, Math.Abs(result.Side)), Math.Abs(result.Side) < 0.5);
            True(string.Format("{0}: наклон при касании {1:0.0}° - меньше 10", title, Math.Abs(result.Tilt)), Math.Abs(result.Tilt) < 10.0);
            True(string.Format("{0}: Δv {1:0} м/с - меньше {2:0}", title, result.DeltaV, maxDeltaV), result.DeltaV < maxDeltaV);
        }

        /// <summary>
        /// Посадка в точку (2026-10-31) у Муны: круговая орбита 30 км под 10°,
        /// площадка на высоте 1 км, цель - широта 3°, долгота 60° в осях тела
        /// на момент 0; сутки Муны - 138 984 с. Точку остановки сверяет
        /// независимый расчёт торможения в трёх осях шагом 10 мс - в осях
        /// инерциальных, с тягой против скорости относительно вращающейся
        /// поверхности.
        /// </summary>
        private static void CheckPointLanding()
        {
            Console.WriteLine("Посадка в точку:");
            const double deg = Math.PI / 180.0;
            const double rate = 2.0 * Math.PI / 138984.38;
            const double ground = 1002.0;
            var axis = new Vec3(0.0, 0.0, 1.0);
            double low = MunRadius + 30000.0;
            double vc = Math.Sqrt(MunMu / low);
            OrbitShape orbit = OrbitShape.Of(new Vec3(low, 0.0, 0.0),
                new Vec3(0.0, vc * Math.Cos(10.0 * deg), vc * Math.Sin(10.0 * deg)), MunMu, 0.0);
            var lander = new Lander(20.0, 2.0, 0.0, 0.0);
            double periapsis = MunRadius + Descent.DeorbitPeriapsis(false, 0.0, MunRadius);
            Vec3 target = Surface(3.0, 60.0);

            // Точка остановки - как у независимого расчёта торможения.
            Vec3 dv;
            OrbitBurn.ToPeriapsis(orbit.Position, orbit.Velocity, MunMu, periapsis, out dv);
            OrbitShape down = OrbitShape.Of(orbit.Position, orbit.Velocity + dv, MunMu, 0.0);
            LandingSpot spot = PointLanding.Predict(down, 0.0, 0.0, axis, rate, MunRadius, lander, ground);
            True("после схода садится", spot.Lands && spot.StopAt > spot.BrakeAt);
            Vec3 stop;
            double stopAt;
            BrakeIn3D(down, spot.BrakeAt, rate, lander, out stop, out stopAt);
            double gap = MunRadius * Math.Acos(Math.Max(-1.0, Math.Min(1.0, Vec3.Dot(spot.Point, stop))));
            True(string.Format("точка остановки - как у расчёта в трёх осях: расходятся на {0:0} м", gap), gap < 100.0);
            Near("и момент остановки, с", spot.StopAt, stopAt, 1.0);

            // Сход в точку: импульс, после которого остановка - у цели.
            DeorbitPlan plan = PointLanding.Deorbit(orbit, 120.0, 0.0, axis, rate, MunRadius, lander, ground, target,
                periapsis);
            True(string.Format("сход найден: через {0:0} с, {1:0.0} м/с, бок {2:0.0} м/с, промах {3:0.0} м", plan.Time,
                plan.DeltaV.Length, plan.Normal, plan.Miss), plan.Found);
            True("сход - в пределах витка", plan.Time >= 120.0 && plan.Time <= 120.0 + orbit.Period);
            Vec3 rd, vd;
            orbit.StateAt(plan.Time, out rd, out vd);
            OrbitShape planned = OrbitShape.Of(rd, vd + plan.DeltaV, MunMu, plan.Time);
            BrakeIn3D(planned, PointLanding.Predict(planned, plan.Time, 0.0, axis, rate, MunRadius, lander, ground).BrakeAt,
                rate, lander, out stop, out stopAt);
            double miss = PointLanding.MissLength(stop, target, axis, MunRadius);
            True(string.Format("сход: по расчёту в трёх осях сядет в {0:0} м от цели - ближе 150", miss), miss < 150.0);

            // Цель в 8° от экватора - дальше от пути: нужен бок.
            Vec3 aside = Surface(8.0, 60.0);
            DeorbitPlan wide = PointLanding.Deorbit(orbit, 120.0, 0.0, axis, rate, MunRadius, lander, ground, aside,
                periapsis);
            True(string.Format("цель в стороне: бок {0:0.0} м/с, промах {1:0.0} м", wide.Normal, wide.Miss),
                wide.Found && Math.Abs(wide.Normal) > 1.0);

            // Слабая тяга, 3 м/с²: торможение дольше, сход другой, а цель та же.
            var weak = new Lander(6.0, 2.0, 0.0, 0.0);
            DeorbitPlan slow = PointLanding.Deorbit(orbit, 120.0, 0.0, axis, rate, MunRadius, weak, ground, target,
                periapsis);
            True(string.Format("слабая тяга: сход через {0:0} с, промах {1:0.0} м", slow.Time, slow.Miss), slow.Found);

            // Поправка: разгон исполнили с ошибкой +3 м/с по ходу - промах километры;
            // через минуту поправка его гасит.
            OrbitShape sloppy = OrbitShape.Of(rd, vd + plan.DeltaV + Vec3.Cross(planned.Normal / planned.Normal.Length,
                rd / rd.Length) * 3.0, MunMu, plan.Time);
            Vec3 rc, vc2;
            sloppy.StateAt(plan.Time + 60.0, out rc, out vc2);
            OrbitShape drift = OrbitShape.Of(rc, vc2, MunMu, plan.Time + 60.0);
            // Цель - в осях тела на момент поправки: тело повернулось за 60 с после 0.
            double fixAt = plan.Time + 60.0;
            Vec3 targetThen = PointLanding.Rotate(target, axis, rate * fixAt);
            double before, left;
            Vec3 fix = PointLanding.Correction(drift, axis, rate, MunRadius, lander, ground, targetThen, out before,
                out left);
            OrbitShape fixedOrbit = OrbitShape.Of(rc, vc2 + fix, MunMu, fixAt);
            LandingSpot fixedSpot = PointLanding.Predict(fixedOrbit, fixAt, 0.0, axis, rate, MunRadius, lander, ground);
            double after = PointLanding.MissLength(fixedSpot.Point, target, axis, MunRadius);
            True(string.Format("ошибка 3 м/с - промах {0:0} м", before), before > 1000.0);
            True(string.Format("поправка {0:0.00} м/с - промах {1:0.0} м (по её же расчёту {2:0.0})", fix.Length, after,
                left), after < 50.0 && fix.Length < 5.0);

            // Неточность узла в 0,09 м/с по ходу - сотни метров, и поправка на них слабее прежнего порога 0,1 м/с
            // (2027-01-01, Муна: промах 544 м остался как был).
            OrbitShape slight = OrbitShape.Of(rd, vd + plan.DeltaV + Vec3.Cross(planned.Normal / planned.Normal.Length,
                rd / rd.Length) * 0.09, MunMu, plan.Time);
            Vec3 rs, vs;
            slight.StateAt(fixAt, out rs, out vs);
            double off, rest;
            Vec3 small = PointLanding.Correction(OrbitShape.Of(rs, vs, MunMu, fixAt), axis, rate, MunRadius, lander, ground,
                targetThen, out off, out rest);
            True(string.Format("ошибка 0,09 м/с - промах {0:0} м", off), off > 200.0);
            True(string.Format("поправка {0:0.000} м/с - выше порога, после неё {1:0} м", small.Length, rest),
                small.Length >= PointLanding.LeastCorrection && small.Length < 0.1 && rest < 50.0);

            // В точку без атмосферы (2027-01-01): гасить скорость над точкой и спускаться отвесно.
            var gated = lander;
            gated.Gate = Descent.PointGate;
            BrakeStop high = Descent.Brake(10000.0, -20.0, 300.0, MunRadius, MunMu, gated, null, x => 0.0);
            True(string.Format("остановка не ниже {0:0} м", Descent.PointGate), high.Reserve >= Descent.PointGate);
            Near("боковое ускорение: 400 м за 40 с", Descent.SideAccel(400.0, 40.0, 8.0), 1.0, 1e-9);
            Near("наклон не больше 12°", Descent.SideAccel(-5000.0, 10.0, 8.0), -8.0 * Math.Tan(12.0 * Math.PI / 180.0), 1e-9);
            Near("под конец вбок не рулим", Descent.SideAccel(100.0, 3.0, 8.0), 0.0, 1e-9);
            Near("подход с 10 м - 3 м/с", Descent.Approach(new Vec3(10.0, 0.0, 0.0), 50.0, 0.0).Length, 3.0, 1e-9);
            Near("подход с 100 м - не быстрее 5 м/с", Descent.Approach(new Vec3(0.0, 100.0, 0.0), 50.0, 0.0).Length, 5.0, 1e-9);
            Near("дальше 150 м не летим", Descent.Approach(new Vec3(0.0, 0.0, 300.0), 50.0, 0.0).Length, 0.0, 1e-9);
            Near("у самой земли к точке не идём", Descent.Approach(new Vec3(10.0, 0.0, 0.0), 10.0, 0.0).Length, 0.0, 1e-9);

            // Гора перед площадкой (2027-01-01, Муна): уровень подхода - по ней, площадка за ней - ниже.
            Near("гора в 20 км перед точкой поднимает уровень", Descent.ApproachTop(1000.0, back => back > 18000.0 && back < 22000.0 ? 2800.0 : 900.0), 2800.0, 1e-9);
            Near("ровно или ниже - уровень площадки", Descent.ApproachTop(1000.0, back => 500.0), 1000.0, 1e-9);
            Near("дальше 40 км не смотрим", Descent.ApproachTop(1000.0, back => back > Descent.TopRange ? 5000.0 : 0.0), 1000.0, 1e-9);

            // Подлёт: остановились в 50 м над грунтом, в 300 м от цели, вбок 2 м/с от неё.
            CheckPointLandingAir();

            CheckLandingPlane();
            CheckLowThrustApoapsis();
        }

        /// <summary>
        /// Слабая тяга и низкая орбита (2026-12-08, случай автора): Мохо, «Moho-Lander-v1» - один LV-N, 60 кН, 17,8 т
        /// (Isp 800 с, тяга к весу 1,24), круговая орбита 29 км по сохранению, площадка на 2 194 м. «Рассчитать» отвечал
        /// «сход в точку не нашёлся». Путь и правда не садится: по черновой модели торможение на 90 % тяги сразу с 29 км
        /// бьёт о грунт на ~100 м/с. С апоцентра 157 км (тот же аппарат часом раньше) расчёт сходился - нужный апоцентр
        /// между ними. Поднятая до него орбита садится и в <see cref="LandingPlane.Choose"/>; с тягой 1 200 кН подъём не
        /// нужен, а тяге к весу 0,9 не поможет никакая высота.
        /// </summary>
        private static void CheckLowThrustApoapsis()
        {
            Console.WriteLine("Слабая тяга: с какого апоцентра хватит остановиться:");
            const double mohoMu = 1.6860938e11, mohoRadius = 250000.0, mohoRate = 2.0 * Math.PI / 1210000.0;
            const double ground = 2200.0;
            var axis = new Vec3(0.0, 0.0, 1.0);
            var lander = new Lander(60.0, 17.8, 800.0, 0.0);
            double periapsis = mohoRadius + Descent.DeorbitPeriapsis(false, 0.0, mohoRadius);
            double soi = 9646663.0 - mohoRadius;
            OrbitShape low = TiltedOrbit(mohoRadius + 29000.0, 0.0, mohoMu);
            Vec3 target = Surface(0.0, 86.0);

            PlaneChoice choice = LandingPlane.Choose(low, 90.0, PlaneLead, 0.0, axis, mohoRate, mohoRadius, lander, ground, target,
                periapsis, double.PositiveInfinity);
            True(string.Format("29 км, тяга к весу 1,24: путь не садится ({0}, {1})", choice.Way, choice.Why), !choice.PathLands);

            double need = LandingPlane.NeededApoapsis(low, 90.0, axis, mohoRate, mohoRadius, lander, ground, periapsis, soi);
            True(string.Format("нужный апоцентр {0:0} м - выше 29 км и не выше 157 км", need), need > 30000.0 && need <= 157000.0);

            // Подъём в перицентре до найденного - и сход из апоцентра: путь садится и в выборе плоскости.
            Vec3 r, v;
            low.StateAt(low.NextPeriapsis(90.0), out r, out v);
            double rp = r.Length, ra = mohoRadius + need;
            OrbitShape raised = OrbitShape.Of(r, v / v.Length * Math.Sqrt(mohoMu * (2.0 / rp - 2.0 / (rp + ra))), mohoMu,
                low.NextPeriapsis(90.0));
            double top = raised.NextApoapsis(raised.Time);
            PlaneChoice after = LandingPlane.Choose(raised, top, PlaneLead, 0.0, axis, mohoRate, mohoRadius, lander, ground, target,
                periapsis, double.PositiveInfinity);
            True(string.Format("с апоцентра {0:0} м путь садится: {1}, сход и торможение {2:0} м/с", need, after.Way, after.Landing),
                after.PathLands);
            double below = LandingPlane.NeededApoapsis(raised, top, axis, mohoRate, mohoRadius, lander, ground, periapsis, soi);
            True(string.Format("с поднятой орбиты выше подниматься не нужно: {0:0} м", below), below <= ra - mohoRadius + 1.0);

            var strong = new Lander(1200.0, 17.8, 800.0, 0.0);
            double strongNeed = LandingPlane.NeededApoapsis(low, 90.0, axis, mohoRate, mohoRadius, strong, ground, periapsis, soi);
            True(string.Format("1 200 кН - хватает и с 29 км: {0:0} м", strongNeed), strongNeed <= 29000.0 + 1.0);

            // Модель торможения «останавливает» такой аппарат на 70-90 км, где тяготение слабее, и путь «садится»; но
            // оттуда до грунта с тягой к весу ниже 1 не спуститься, поэтому поиск сразу отказывает.
            var weak = new Lander(43.0, 17.8, 800.0, 0.0);
            double weakNeed = LandingPlane.NeededApoapsis(low, 90.0, axis, mohoRate, mohoRadius, weak, ground, periapsis, soi);
            True(string.Format("тяга к весу 0,9 - ни с какой высоты: {0:0} м", weakNeed),
                double.IsNaN(weakNeed));
        }

        /// <summary>
        /// Плоскость перед посадкой в точку (2026-11-03): модель на вращающемся теле, как полетит
        /// пилот. Выбор, узел поворота исполнен, снова выбор - и сход; точку остановки сверяет расчёт
        /// торможения в трёх осях. Муна: круговая 30 км, сутки 138 984 с, площадка на 1 км.
        /// </summary>
        private static void CheckLandingPlane()
        {
            Console.WriteLine("Плоскость перед посадкой в точку:");
            const double deg = Math.PI / 180.0;
            const double munRate = 2.0 * Math.PI / 138984.38;
            const double ground = 1002.0;
            const double any = double.PositiveInfinity;
            var axis = new Vec3(0.0, 0.0, 1.0);
            var lander = new Lander(20.0, 2.0, 0.0, 0.0);
            double periapsis = MunRadius + Descent.DeorbitPeriapsis(false, 0.0, MunRadius);
            OrbitShape equator = TiltedOrbit(MunRadius + 30000.0, 0.0, MunMu);

            // Плоскость уже подходит и почти подходит - узла нет, как было.
            PlaneChoice fit = LandingPlane.Choose(equator, 120.0, PlaneLead, 0.0, axis, munRate, MunRadius, lander, ground,
                Surface(0.0, 60.0), periapsis, any);
            True(string.Format("точка в плоскости - узла нет: {0}, бок {1:0.0} м/с", fit.Way, fit.Deorbit.Normal),
                fit.Way == PlaneWay.Direct && fit.Deorbit.Found && Math.Abs(fit.Deorbit.Normal) < 1.0);
            PlaneChoice small = LandingPlane.Choose(equator, 120.0, PlaneLead, 0.0, axis, munRate, MunRadius, lander, ground,
                Surface(5.0, 60.0), periapsis, any);
            True(string.Format("малый угол, 5° - бок схода, узла нет: {0}, бок {1:0.0} м/с, промах {2:0.0} м", small.Way,
                small.Deorbit.Normal, small.Deorbit.Miss),
                small.Way == PlaneWay.Direct && small.Deorbit.Found && Math.Abs(small.Deorbit.Normal) > 10.0);
            True("порог бока - половина наибольшего", Math.Abs(LandingPlane.SideShare - 0.5 * PointLanding.MaxSide) < 1e-12);
            PlaneChoice edge = LandingPlane.Choose(equator, 120.0, PlaneLead, 0.0, axis, munRate, MunRadius, lander, ground,
                Surface(8.0, 60.0), periapsis, any);
            True(string.Format("8° - ещё бок: {0}, {1:0.000} скорости", edge.Way, edge.Deorbit.Normal / Math.Sqrt(MunMu / equator.Position.Length)),
                edge.Way == PlaneWay.Direct);

            // Средний и большой углы, долгота не важна: точка всегда в стороне на свою широту.
            TurnModel("средний угол, 12°", equator, Surface(12.0, 60.0), 12.0, 0.0, munRate, MunRadius, lander, ground, periapsis);
            TurnModel("большой угол, 34°", equator, Surface(34.0, 200.0), 34.0, 0.0, munRate, MunRadius, lander, ground, periapsis);
            TurnModel("большой угол на юг, 60°", equator, Surface(-60.0, 300.0), 60.0, 0.0, munRate, MunRadius, lander, ground, periapsis);
            OrbitShape ten = TiltedOrbit(MunRadius + 30000.0, 10.0, MunMu);
            TurnModel("наклонение 10°, широта 40°", ten, Surface(40.0, 130.0), 30.0, 0.0, munRate, MunRadius, lander, ground, periapsis);

            // Случай автора (2026-11-03, «Быстрое сохранение #56»): Минмус, «Return-staff-from-Min-0+1-v2»,
            // цель - «Летательный аппарат Боббальда», −34,3739°, 0,7448°. Сохранение даёт и долготу
            // аппарата: она связывает оси орбиты с осями тела. Минмус за виток уходит на 31°.
            const double minmusMu = 1.7658e9;
            const double minmusRadius = 60000.0;
            const double minmusRate = 2.0 * Math.PI / 40400.0;
            OrbitShape author = FromElements(82296.933966763012, 0.033814542888236127, 9.7410688607109126, 288.41626734711457,
                219.51058298959501, 3.3073492316066218, minmusMu);
            Near("элементы из сохранения: аппарат на высоте 25 044 м", author.Position.Length - minmusRadius, 25044.066, 0.1);
            Near("и на широте 8,647°", Math.Asin(author.Position.Z / author.Position.Length) / deg, 8.6472562717895709, 1e-3);
            double offset = Math.Atan2(author.Position.Y, author.Position.X) / deg + 100.9506905767491;
            Vec3 bobbald = Surface(-34.373914858752201, 0.74481457771356296 + offset);
            var ship = new Lander(90.0, 9.0, 0.0, 0.0);
            DeorbitPlan refused = PointLanding.Deorbit(author, 90.0, 0.0, axis, minmusRate, minmusRadius, ship, 2471.0, bobbald,
                minmusRadius * 0.9);
            True(string.Format("сход сразу не находится, как у автора: промах {0:0} м", refused.Miss), !refused.Found);
            TurnModel("Минмус, случай автора", author, bobbald, 34.3739 - 9.7411, 5.0, minmusRate, minmusRadius, ship, 2471.0,
                minmusRadius * 0.9);

            // Ждать: наклонение 45° и широта 34° - точка сама проходит плоскость дважды за оборот.
            OrbitShape tilted = TiltedOrbit(MunRadius + 30000.0, 45.0, MunMu);
            Vec3 passing = Surface(34.0, 330.0);
            PlaneChoice wait = LandingPlane.Choose(tilted, 120.0, PlaneLead, 0.0, axis, munRate, MunRadius, lander, ground, passing,
                periapsis, any);
            True(string.Format("Муна: подождать дешевле - {0}, сход через {1:0.0} ч, бок {2:0.0} м/с, поворот стоил бы {3:0} м/с",
                wait.Way, wait.Deorbit.Time / 3600.0, wait.Deorbit.Normal, wait.Saved),
                wait.Way == PlaneWay.Wait && wait.Deorbit.Found && wait.Saved > 100.0 && Math.Abs(wait.Deorbit.Normal) < 30.0);
            True(string.Format("и точка к сходу подходит сама: проход через {0:0.0} ч", wait.NextPass / 3600.0),
                wait.Deorbit.StopAt > wait.NextPass - tilted.Period && wait.Deorbit.StopAt < wait.NextPass + tilted.Period);
            True(string.Format("ждать не дольше суток: {0:0.0} ч", wait.Deorbit.Time / 3600.0), wait.Deorbit.Time <= LandingPlane.MaxWait);

            // Пол вращается 250 ч, и час экономит 3 м/с: там то же самое - сразу поворот.
            const double polMu = 7.2170208e8;
            const double polRadius = 44000.0;
            const double polRate = 2.0 * Math.PI / 901902.62;
            OrbitShape polOrbit = TiltedOrbit(polRadius + 10000.0, 45.0, polMu);
            var polLander = new Lander(10.0, 2.0, 0.0, 0.0);
            double polPeriapsis = 0.9 * polRadius;
            PlaneChoice slow = LandingPlane.Choose(polOrbit, 120.0, PlaneLead, 0.0, axis, polRate, polRadius, polLander, 502.0,
                Surface(34.0, 240.0), polPeriapsis, any);
            True(string.Format("Пол: ждать долго - {0}, {1:0.0} м/с за {2:0.0}°, проход только через {3:0} ч", slow.Way, slow.Cost,
                slow.Angle, slow.NextPass / 3600.0), slow.Way == PlaneWay.Turn && slow.NextPass > 24.0 * 3600.0);

            // Широта больше наклонения и нет средств - отказ с ценой.
            Vec3 far = Surface(34.0, 200.0);
            PlaneChoice broke = LandingPlane.Choose(equator, 120.0, PlaneLead, 0.0, axis, munRate, MunRadius, lander, ground, far,
                periapsis, 800.0);
            double formula = 2.0 * Math.Sqrt(MunMu / equator.Position.Length) * Math.Sin(17.0 * deg);
            True(string.Format("нет средств: {0}, поворот {1:0} м/с (меньше не бывает: {2:0}), посадка {3:0} м/с", broke.Way,
                broke.Cost, formula, broke.Landing),
                broke.Way == PlaneWay.TooDear && Math.Abs(broke.Cost - formula) < 0.03 * formula && broke.Landing > 600.0
                && broke.Landing < 800.0);
            True("и сама точка к плоскости не подойдёт", double.IsNaN(broke.NextPass));
            Near("широта точки, °", broke.Latitude, 34.0, 1e-6);
            Near("докуда доходит орбита, °", broke.Reach, 0.0, 1e-6);
            PlaneChoice rich = LandingPlane.Choose(equator, 120.0, PlaneLead, 0.0, axis, munRate, MunRadius, lander, ground, far,
                periapsis, broke.Landing + 1.1 * broke.Cost);
            True(string.Format("хватает - поворот: {0}, {1:0} м/с", rich.Way, rich.Cost), rich.Way == PlaneWay.Turn);

            // Поворот не по карману, а точка сама придёт: сразу не повернуть, но в пределах суток можно дождаться.
            PlaneChoice tight = LandingPlane.Choose(tilted, 120.0, PlaneLead, 0.0, axis, munRate, MunRadius, lander, ground,
                Surface(34.0, 240.0), periapsis, 800.0);
            True(string.Format("на поворот не хватает - ждём: {0}, сход через {1:0.0} ч", tight.Way, tight.Deorbit.Time / 3600.0),
                tight.Way == PlaneWay.Wait);
            PlaneChoice never = LandingPlane.Choose(polOrbit, 120.0, PlaneLead, 0.0, axis, polRate, polRadius, polLander, 502.0,
                Surface(34.0, 240.0), polPeriapsis, 1.0);
            True(string.Format("Пол: не дождаться за сутки и не повернуть - {0}, проход через {1:0} ч, поворот от {2:0} м/с", never.Way,
                never.NextPass / 3600.0, never.Cost),
                never.Way == PlaneWay.TooDear && !double.IsNaN(never.NextPass) && never.NextPass > LandingPlane.MaxWait);

            // Обратная орбита доходит только до 180° − наклонение.
            PlaneChoice back = LandingPlane.Choose(TiltedOrbit(MunRadius + 30000.0, 150.0, MunMu), 120.0, PlaneLead, 0.0, axis, munRate,
                MunRadius, lander, ground, Surface(34.0, 330.0), periapsis, any);
            Near("обратная орбита 150°: доходит до широты, °", back.Reach, 30.0, 1e-6);
            True("широта 34° ей недоступна", double.IsNaN(back.NextPass));
            True(string.Format("поворот или ожидание у обратной орбиты: {0}", back.Way), back.Way != PlaneWay.NoPlan);

            // Проход считается по формуле: в этот момент точка в плоскости, раньше - нет.
            double pass = LandingPlane.NextPass(tilted.Normal, axis, munRate, passing, 0.0, 0.0);
            Vec3 normal = tilted.Normal / tilted.Normal.Length;
            Near("в момент прохода точка в плоскости", Vec3.Dot(PointLanding.Rotate(passing, axis, munRate * pass), normal), 0.0, 1e-9);
            double before = Vec3.Dot(passing, normal);
            bool early = false;
            for (int i = 1; i < 200; i++)
            {
                early |= before * Vec3.Dot(PointLanding.Rotate(passing, axis, munRate * pass * i / 200.0), normal) < 0.0;
            }
            True(string.Format("раньше прохода, через {0:0.0} ч, ноля нет", pass / 3600.0), !early);
        }

        /// <summary>Узел исполнителю - не раньше этого, с: как у <c>LandingPilot.NodeLead</c>.</summary>
        private const double PlaneLead = 90.0;

        /// <summary>
        /// Точка в стороне, нужен поворот: как полетит пилот. Узел - цена по формуле из настоящего угла
        /// между плоскостями, форма орбиты та же, новая плоскость содержит точку к приходу, а не сейчас.
        /// Исполнен точно - выбор на настоящей орбите даёт сход без узла и почти без бока, и по
        /// расчёту в трёх осях аппарат садится у цели. <paramref name="moved"/> - сейчас точка от новой плоскости не ближе стольких °.
        /// </summary>
        private static void TurnModel(string title, OrbitShape orbit, Vec3 target, double least, double moved, double rate, double radius,
            Lander lander, double ground, double periapsis)
        {
            const double deg = Math.PI / 180.0;
            const double any = double.PositiveInfinity;
            var axis = new Vec3(0.0, 0.0, 1.0);
            PlaneChoice choice = LandingPlane.Choose(orbit, 120.0, PlaneLead, 0.0, axis, rate, radius, lander, ground, target, periapsis,
                any);
            if (choice.Way != PlaneWay.Turn)
            {
                True(string.Format("{0}: нужен узел поворота, а решено {1}", title, choice.Way), false);
                return;
            }

            Vec3 r, v;
            orbit.StateAt(choice.Time, out r, out v);
            Vec3 up = r / r.Length;
            double flat = (v - up * Vec3.Dot(v, up)).Length;
            OrbitShape turned = OrbitShape.Of(r, v + choice.DeltaV, orbit.Mu, choice.Time);
            double angle = OrbitShape.Angle(orbit.Normal, turned.Normal);
            Near(title + ": цена узла - 2·v·sin(Δ/2), м/с", choice.DeltaV.Length, 2.0 * flat * Math.Sin(0.5 * angle * deg), 0.01);
            True(string.Format("{0}: {1:0.0}° за {2:0.0} м/с через {3:0} с - угол не меньше нужного {4:0.0}° и не намного больше",
                title, angle, choice.Cost, choice.Time, least), angle > least - 0.5 && angle < 1.15 * least);
            Near(title + ": большая полуось та же, м", turned.SemiMajorAxis, orbit.SemiMajorAxis, 1.0);
            Near(title + ": эксцентриситет тот же", turned.Eccentricity, orbit.Eccentricity, 1e-6);

            // Плоскость - через точку к приходу. Сейчас точка от неё тем дальше, чем поперёк плоскости идёт: у верхушки витка почти вдоль.
            double arrival = choice.Deorbit.StopAt;
            Vec3 normal = turned.Normal / turned.Normal.Length;
            double then = Math.Asin(Vec3.Dot(PointLanding.Rotate(target, axis, rate * arrival), normal)) / deg;
            double now = Math.Asin(Vec3.Dot(target, normal)) / deg;
            True(string.Format("{0}: новая плоскость к приходу через {1:0} с мимо точки на {2:0.000}°, а сейчас на {3:0.00}°", title,
                arrival, Math.Abs(then), Math.Abs(now)), Math.Abs(then) < 0.05 && Math.Abs(now) >= moved);

            // Узел исполнен за время разгона: выбор уже по настоящей орбите, как после узла у пилота.
            double burned = choice.Time + 0.5 * choice.Cost / lander.Acceleration;
            True(string.Format("{0}: сход через {1:0} с после узла - исполнитель успевает", title, choice.Deorbit.Time - choice.Time),
                choice.Deorbit.Time >= burned + PlaneLead);
            Vec3 rb, vb;
            turned.StateAt(burned, out rb, out vb);
            OrbitShape real = OrbitShape.Of(rb, vb, orbit.Mu, burned);
            PlaneChoice next = LandingPlane.Choose(real, Math.Max(burned + PlaneLead, choice.From), PlaneLead, 0.0, axis, rate, radius,
                lander, ground, target, periapsis, any);
            True(string.Format("{0}: после узла сход без нового узла, {1}: промах {2:0.0} м, бок {3:0.00} м/с", title, next.Way,
                next.Deorbit.Miss, next.Deorbit.Normal),
                next.Way == PlaneWay.Direct && next.Deorbit.Found && next.Deorbit.Miss < PointLanding.Tolerance
                && Math.Abs(next.Deorbit.Normal) < 0.02 * flat);

            Vec3 rd, vd;
            real.StateAt(next.Deorbit.Time, out rd, out vd);
            OrbitShape down = OrbitShape.Of(rd, vd + next.Deorbit.DeltaV, orbit.Mu, next.Deorbit.Time);
            LandingSpot spot = PointLanding.Predict(down, next.Deorbit.Time, 0.0, axis, rate, radius, lander, ground);
            Vec3 stop;
            double stopAt;
            BrakeIn3D(down, spot.BrakeAt, rate, lander, out stop, out stopAt);
            double miss = PointLanding.MissLength(stop, target, axis, radius);
            True(string.Format("{0}: по расчёту в трёх осях сядет в {1:0} м от цели - ближе 150", title, miss), miss < 150.0);
        }

        /// <summary>Круговая орбита радиусом <paramref name="radius"/> под наклонением: сейчас в восходящем узле на оси X.</summary>
        private static OrbitShape TiltedOrbit(double radius, double inclination, double mu)
        {
            const double deg = Math.PI / 180.0;
            double speed = Math.Sqrt(mu / radius);
            return OrbitShape.Of(new Vec3(radius, 0.0, 0.0),
                new Vec3(0.0, speed * Math.Cos(inclination * deg), speed * Math.Sin(inclination * deg)), mu, 0.0);
        }

        /// <summary>Орбита по элементам из сохранения (полюс по Z): углы, °, средняя аномалия, рад; момент - 0.</summary>
        private static OrbitShape FromElements(double sma, double ecc, double inc, double lpe, double lan, double mna, double mu)
        {
            const double deg = Math.PI / 180.0;
            double anomaly = mna;
            for (int i = 0; i < 50; i++)
            {
                anomaly -= (anomaly - ecc * Math.Sin(anomaly) - mna) / (1.0 - ecc * Math.Cos(anomaly));
            }
            double nu = 2.0 * Math.Atan2(Math.Sqrt(1.0 + ecc) * Math.Sin(0.5 * anomaly), Math.Sqrt(1.0 - ecc) * Math.Cos(0.5 * anomaly));
            double p = sma * (1.0 - ecc * ecc);
            double length = p / (1.0 + ecc * Math.Cos(nu));
            double speed = Math.Sqrt(mu / p);
            double co = Math.Cos(lan * deg), so = Math.Sin(lan * deg);
            double ci = Math.Cos(inc * deg), si = Math.Sin(inc * deg);
            double cw = Math.Cos(lpe * deg), sw = Math.Sin(lpe * deg);
            var e = new Vec3(co * cw - so * sw * ci, so * cw + co * sw * ci, sw * si);
            var q = new Vec3(-co * sw - so * cw * ci, -so * sw + co * cw * ci, cw * si);
            return OrbitShape.Of(e * (length * Math.Cos(nu)) + q * (length * Math.Sin(nu)),
                e * (-speed * Math.Sin(nu)) + q * (speed * (ecc + Math.Cos(nu))), mu, 0.0);
        }

        /// <summary>Тело с воздухом для проверок посадки в точку: плотность - экспонента, числа - около игровых.</summary>
        private sealed class AirBody
        {
            public string Name;
            public double Gravity;
            public double Radius;
            public double Depth;
            public double Surface;
            public double Height;
            public double Day;
            public double Low;
            public double Thrust;

            public double Mu
            {
                get { return Gravity * Radius * Radius; }
            }

            public double Rate
            {
                get { return 2.0 * Math.PI / Day; }
            }

            public double Density(double altitude)
            {
                return altitude >= Depth ? 0.0 : Surface * Math.Exp(-Math.Max(0.0, altitude) / Height);
            }
        }

        private static readonly AirBody AirKerbin = new AirBody
        {
            Name = "Кербин", Gravity = 9.81, Radius = 600000.0, Depth = 70000.0, Surface = 1.225, Height = 5800.0,
            Day = 21549.4, Low = 90000.0, Thrust = 60.0,
        };

        private static readonly AirBody AirDuna = new AirBody
        {
            Name = "Дюна", Gravity = 2.943, Radius = 320000.0, Depth = 50000.0, Surface = 0.146, Height = 5000.0,
            Day = 65517.9, Low = 60000.0, Thrust = 30.0,
        };

        private static readonly AirBody AirLaythe = new AirBody
        {
            Name = "Лейт", Gravity = 7.848, Radius = 500000.0, Depth = 50000.0, Surface = 0.76, Height = 4000.0,
            Day = 52980.9, Low = 60000.0, Thrust = 60.0,
        };

        private static readonly AirBody AirEve = new AirBody
        {
            Name = "Ева", Gravity = 16.677, Radius = 700000.0, Depth = 90000.0, Surface = 6.2, Height = 7000.0,
            Day = 80500.0, Low = 100000.0, Thrust = 160.0,
        };

        private const double AirMass = 4.0;
        private const double AirIsp = 300.0;
        private const double AirSound = 300.0;
        private const double AirSite = 502.0;

        /// <summary>Сопротивление к дозвуковому по числу Маха: горб у звукового барьера.</summary>
        private static double AirMach(double mach)
        {
            return Piecewise(mach, new[] { 0.0, 0.8, 1.1, 2.0, 5.0, 25.0 }, new[] { 1.0, 1.0, 1.35, 1.2, 1.05, 1.0 });
        }

        /// <summary>Поправка на разрежённый воздух по ρ·v - как <c>DragCurvePseudoReynolds</c> игры.</summary>
        private static double AirRe(double flow)
        {
            return Piecewise(flow, new[] { 0.0, 0.0001, 0.01, 0.1, 1.0, 100.0, 200.0, 500.0, 1000.0, 10000.0 },
                new[] { 4.0, 3.0, 2.0, 1.2, 1.0, 1.0, 0.82, 0.86, 0.9, 0.95 });
        }

        private static double Piecewise(double x, double[] xs, double[] ys)
        {
            for (int i = 1; i < xs.Length; i++)
            {
                if (x < xs[i])
                {
                    return ys[i - 1] + (ys[i] - ys[i - 1]) * (x - xs[i - 1]) / (xs[i] - xs[i - 1]);
                }
            }
            return ys[ys.Length - 1];
        }

        private static LandingAir AirOf(AirBody body, double k)
        {
            return new LandingAir
            {
                Depth = body.Depth,
                Density = body.Density,
                Sound = height => AirSound,
                DragK = (mach, flow) => k * AirMach(mach) * AirRe(flow),
            };
        }

        /// <summary>Низкая круговая орбита тела под 10° к экватору.</summary>
        private static OrbitShape AirOrbit(AirBody body)
        {
            double low = body.Radius + body.Low;
            double vc = Math.Sqrt(body.Mu / low);
            double tilt = 10.0 * Math.PI / 180.0;
            return OrbitShape.Of(new Vec3(low, 0.0, 0.0), new Vec3(0.0, vc * Math.Cos(tilt), vc * Math.Sin(tilt)), body.Mu, 0.0);
        }

        /// <summary>
        /// Торможение в точку без атмосферы (2026-12-10): спасатель у Муны, состояние - из сохранения за минуту до
        /// торможения, площадка 2 715 м, цель - как в журнале. Тяга только по запасу улетала на 3,6 км на ровном (в игре
        /// вышло 4,7 км), хотя расчёт схода обещал 600 м. Полёт здесь - в осях орбиты, с поворотом тела.
        /// </summary>
        private static void CheckPointBrake()
        {
            Console.WriteLine("Торможение в точку без атмосферы:");
            const double deg = Math.PI / 180.0;
            double rate = 2.0 * Math.PI / 138984.38;
            double lat = 21.130826718, lon = -10.750967;
            double a = 205977.1934, e = 0.1257653, anomaly = 4.6867688;
            double eccentric = anomaly;
            for (int i = 0; i < 50; i++)
            {
                eccentric = anomaly + e * Math.Sin(eccentric);
            }
            double nu = 2.0 * Math.Atan2(Math.Sqrt(1.0 + e) * Math.Sin(eccentric / 2.0), Math.Sqrt(1.0 - e) * Math.Cos(eccentric / 2.0));
            double h = Math.Sqrt(MunMu / (a * (1.0 - e * e)));
            double azimuth = Math.Asin(Math.Cos(21.3816684 * deg) / Math.Cos(lat * deg));
            Vec3 up = Surface(lat, lon);
            var east = new Vec3(-Math.Sin(lon * deg), Math.Cos(lon * deg), 0.0);
            Vec3 north = Vec3.Cross(up, east);
            Vec3 r = up * (MunRadius + 9848.0);
            Vec3 v = up * (h * e * Math.Sin(nu))
                     + (east * Math.Sin(azimuth) + north * Math.Cos(azimuth)) * (h * (1.0 + e * Math.Cos(nu)));
            Vec3 target = Surface(21.3675, 0.8483);
            var lander = new Lander(60.0, 9.1, 345.0, 0.0) { TurnAccel = 33.07 * deg };
            const double ground = 2718.7;
            Func<double, double, double> flat = (x, range) => ground;

            double lowest, miss;
            miss = FlyToPoint(r, v, rate, lander, target, flat, false, out lowest);
            True(string.Format("по одному запасу - мимо на {0:0} м (в игре 4 741)", miss), miss > 3000.0 && miss < 5000.0);
            miss = FlyToPoint(r, v, rate, lander, target, flat, true, out lowest);
            True(string.Format("с прицелом по дальности - {0:0} м, ниже всего {1:0} м над рельефом", miss, lowest),
                miss < 100.0 && lowest > 0.0);

            // За целью рельеф уходит вниз: по запасу аппарат уезжал ещё дальше.
            Func<double, double, double> slope = (x, range) => ground - Math.Max(0.0, Math.Min(600.0, 0.2 * (x - range)));
            miss = FlyToPoint(r, v, rate, lander, target, slope, true, out lowest);
            True(string.Format("склон за целью - {0:0} м", miss), miss < 100.0 && lowest > 0.0);

            // Гора 400 м в 2-6 км перед целью: над ней - запас, цель не теряется.
            Func<double, double, double> hill = (x, range) => range - x > 2000.0 && range - x < 6000.0 ? ground + 400.0 : ground;
            miss = FlyToPoint(r, v, rate, lander, target, hill, true, out lowest);
            True(string.Format("гора перед целью - {0:0} м, над ней {1:0} м", miss, lowest), miss < 100.0 && lowest > 0.0);

            // Расчёт схода сел точно в цель, а дальше - полёт: цель там, куда он сажает этот самый аппарат. По одному
            // запасу уезжало и тогда. Дальше расчётной тяга слабее и ниже над рельефом - хватает на подлёт, не на всё.
            OrbitShape orbit = OrbitShape.Of(r, v, MunMu, 0.0);
            foreach (double thrust in new[] { 48.0, 60.0, 90.0 })
            {
                var other = new Lander(thrust, 9.1, 345.0, 0.0) { TurnAccel = 33.07 * deg };
                LandingSpot spot = PointLanding.Predict(orbit, 0.0, 0.0, new Vec3(0.0, 0.0, 1.0), rate, MunRadius, other, ground);
                double old = FlyToPoint(r, v, rate, other, spot.Point, flat, false, out lowest);
                True(string.Format("{0:0} кН, расчёт в цель: по одному запасу - мимо на {1:0} м", thrust, old), old > 1000.0);
                foreach (double offset in new[] { -1500.0, 0.0, 1500.0 })
                {
                    Vec3 aim = PointLanding.Ahead(spot.Point, spot.Heading, offset / MunRadius);
                    miss = FlyToPoint(r, v, rate, other, aim, flat, true, out lowest);
                    True(string.Format("{0:0} кН, цель от расчётной {1:+0;-0;0} м - мимо на {2:0} м, ниже всего {3:0} м", thrust,
                        offset, miss, lowest), miss < (offset > 0.0 ? 1000.0 : 100.0) && lowest > 0.0);
                }
            }

            BrakeStop stop;
            double want = Descent.PointBrake(30000.0, -70.0, 549.0, MunRadius, MunMu, lander, x => ground, 25000.0, 0.0, false,
                out stop);
            Near("высоко над рельефом по дальности тормозить рано", want, 0.0, 1e-12);
            want = Descent.PointBrake(9848.0, -70.0, 549.0, MunRadius, MunMu, lander, x => ground, -3000.0, 0.0,
                true, out stop);
            Near("цель позади - полная тяга", want, 1.0, 0.01);
        }

        /// <summary>
        /// Полёт торможения шагом 0,02 с, решение о тяге - раз в 0,1 с, как у автопилота. <paramref name="terrain"/> - рельеф
        /// по пути: от пройденного и расстояния до цели. Промах - вдоль хода, м; <paramref name="lowest"/> - наименьшая
        /// высота над рельефом под аппаратом.
        /// </summary>
        private static double FlyToPoint(Vec3 r, Vec3 v, double rate, Lander lander, Vec3 target,
            Func<double, double, double> terrain, bool aim, out double lowest)
        {
            var axis = new Vec3(0.0, 0.0, 1.0);
            double t = 0.0, next = 0.0, want = 0.0, mass = lander.Mass, reserve = Descent.Reserve, range = 0.0;
            bool braking = false;
            const double dt = 0.02;
            lowest = double.MaxValue;
            while (t < 600.0)
            {
                Vec3 up = r / r.Length;
                Vec3 surface = v - Vec3.Cross(axis * rate, r);
                double vertical = Vec3.Dot(surface, up);
                Vec3 flatVelocity = surface - up * vertical;
                double horizontal = flatVelocity.Length;
                double speed = surface.Length;
                Vec3 aimed = PointLanding.Rotate(target, axis, rate * t);
                Vec3 along = horizontal > 0.1 ? flatVelocity / horizontal : aimed - up * Vec3.Dot(aimed, up);
                range = MunRadius * Math.Atan2(Vec3.Dot(aimed, along / along.Length), Vec3.Dot(aimed, up));
                double here = r.Length - MunRadius - terrain(0.0, range);
                lowest = Math.Min(lowest, here);
                if (t >= next)
                {
                    next = t + 0.1;
                    Lander now = lander;
                    now.Mass = mass;
                    double distance = range;
                    Func<double, double> path = x => terrain(x, distance);
                    BrakeStop stop;
                    if (aim && horizontal > 0.1)
                    {
                        want = Descent.PointBrake(r.Length - MunRadius, vertical, horizontal, MunRadius, MunMu, now, path, range,
                            0.0, braking, out stop);
                    }
                    else
                    {
                        stop = Descent.Brake(r.Length - MunRadius, vertical, horizontal, MunRadius, MunMu, now, null, path);
                        want = Descent.BrakeThrottle(stop.Clearance, vertical, stop.Reserve);
                    }
                    want = vertical < 0.0 ? want : 0.0;
                    reserve = stop.Reserve;
                    braking = braking || want > 0.0;
                }
                if (braking && Descent.BrakeOver(speed, horizontal, here, reserve))
                {
                    break;
                }
                if (here <= 0.0)
                {
                    break;
                }
                double accel = lander.Thrust / mass;
                double throttle = braking ? Descent.BrakeShare(want, speed, accel) : 0.0;
                Vec3 gravity = r * (-MunMu / (r.Length * r.Length * r.Length));
                Vec3 push = speed > 1e-6 ? surface * (-throttle * accel / speed) : new Vec3();
                v = v + (gravity + push) * dt;
                r = r + v * dt;
                mass -= throttle * lander.Thrust / (lander.Isp * Burn.G0) * dt;
                t += dt;
            }
            return Math.Abs(range);
        }

        /// <summary>
        /// Посадка в точку с воздухом (2026-11-03): расчёты по отдельности - и полёт целиком на
        /// модели, где настоящее сопротивление не такое, как думает автопилот.
        /// </summary>
        private static void CheckPointLandingAir()
        {
            Console.WriteLine("Посадка в точку с воздухом:");

            // Тяга торможения: на кривой остановки - ровно столько, сколько в расчёте.
            Near("над полосой запаса тяги нет", Descent.PointThrottle(Descent.Reserve + 200.0, 75.0), 0.0, 1e-12);
            Near("середина верхней половины полосы - половина расчётной тяги",
                Descent.PointThrottle(Descent.Reserve + 150.0, 75.0), 0.5 * Descent.Share, 1e-12);
            Near("у самого запаса - расчётная", Descent.PointThrottle(Descent.Reserve + 10.0, 75.0), Descent.Share, 1e-12);
            Near("ниже запаса на 25 м - полная", Descent.PointThrottle(Descent.Reserve - 25.0, 75.0), 1.0, 1e-12);

            // Скорость прошла через ноль в первой половине шага: раньше она металась около нуля
            // до предела времени, и запас скакал на километры.
            bool always = true;
            var heavy = new Lander(60.0, 4.0, 300.0, 5e-5);
            Func<double, double> site = x => AirSite;
            for (double height = 30000.0; height <= 60000.0; height += 250.0)
            {
                BrakeStop run = Descent.Brake(height, -110.0, 2100.0, AirKerbin.Radius, AirKerbin.Mu, heavy, AirKerbin.Density, site);
                always = always && run.Stops && run.Time < 200.0;
            }
            True("долгое торможение всегда останавливается и не тянется до предела времени", always);

            // Без вращения и расхода расчёт в трёх осях - то же, что плоский.
            var plain = new Lander(60.0, 4.0, 0.0, 1e-4);
            LandingAir even = AirOf(AirKerbin, 1e-4);
            even.Sound = height => 1e9;
            even.DragK = (mach, flow) => 1e-4;
            double start = AirKerbin.Radius + 20000.0;
            Vec3 point;
            BrakeStop flat = Descent.Brake(20000.0, -150.0, 800.0, AirKerbin.Radius, AirKerbin.Mu, plain, AirKerbin.Density, site);
            BrakeStop solid = Descent.BrakeInAir(new Vec3(start, 0.0, 0.0), new Vec3(-150.0, 800.0, 0.0), new Vec3(),
                AirKerbin.Radius, AirKerbin.Mu, plain, even, site, out point);
            Near("в трёх осях - тот же путь, что на плоскости, м", solid.Distance, flat.Distance, 0.01 * flat.Distance);
            Near("и то же время, с", solid.Time, flat.Time, 0.01 * flat.Time);
            Near("и тот же запас, м", solid.Clearance, flat.Clearance, 30.0);
            Near("точка остановки - на этом пути, м", AirKerbin.Radius * Math.Atan2(point.Y, point.X), solid.Distance, 1.0);

            // Кориолис: на 2 км/с по вращению Кербина - 1 м/с² вверх; плоский расчёт его не знает.
            var spin = new Vec3(0.0, 0.0, AirKerbin.Rate);
            double high = AirKerbin.Radius + 25000.0;
            var east = new Vec3(0.0, 1.0, 0.0);
            Vec3 fast = new Vec3(-110.0, 0.0, 0.0) + east * 2000.0 + Vec3.Cross(spin, new Vec3(high, 0.0, 0.0));
            BrakeStop plainFast = Descent.Brake(25000.0, -110.0, 2000.0, AirKerbin.Radius, AirKerbin.Mu, plain, AirKerbin.Density, site);
            BrakeStop solidFast = Descent.BrakeInAir(new Vec3(high, 0.0, 0.0), fast, spin, AirKerbin.Radius, AirKerbin.Mu, plain,
                even, site, out point);
            True(string.Format("сила Кориолиса держит выше: запас {0:0} м против {1:0}", solidFast.Clearance, plainFast.Clearance),
                solidFast.Clearance > plainFast.Clearance + 200.0);

            // Расход: сопротивление на единицу массы растёт к концу торможения; с ним остановка ближе.
            var burning = new Lander(60.0, 4.0, 300.0, 0.0);
            BrakeStop lighter = Descent.BrakeInAir(new Vec3(start, 0.0, 0.0), new Vec3(-150.0, 800.0, 0.0), new Vec3(),
                AirKerbin.Radius, AirKerbin.Mu, burning, even, site, out point);
            True(string.Format("с расходом топлива торможение короче: {0:0.0} с против {1:0.0}", lighter.Time, solid.Time),
                lighter.Time < solid.Time);

            // Сход на четырёх телах, K по кубам ошибается, - прицел с запасом, бока нет.
            foreach (AirBody body in new[] { AirKerbin, AirDuna, AirLaythe, AirEve })
            {
                foreach (double k in new[] { 5e-5, 1.5e-4 })
                {
                    OrbitShape orbit = AirOrbit(body);
                    var lander = new Lander(body.Thrust, AirMass, AirIsp, 0.0);
                    double periapsis = body.Radius + Descent.DeorbitPeriapsis(true, body.Depth, body.Radius);
                    DeorbitPlan plan = PointLanding.Deorbit(orbit, 120.0, 0.0, new Vec3(0.0, 0.0, 1.0), body.Rate, body.Radius,
                        lander, AirSite, Surface(3.0, 120.0), periapsis, AirOf(body, k));
                    True(string.Format("{0}, K {1:0.0e0}: сход через {2:0} с, {3:0.0} м/с, прицел {4:0.0} км, в стороне {5:0.0} км, промах {6:0.0} м",
                            body.Name, k, plan.Time, plan.DeltaV.Length, plan.Ahead / 1000.0, plan.Across / 1000.0, plan.Miss),
                        plan.Found && plan.Time >= 120.0 && plan.Normal == 0.0 && plan.Ahead >= PointLanding.MinAhead
                        && plan.Ahead < 40000.0 && plan.Across < 10000.0);
                }
            }

            // Случай автора (2026-12-08): Дюна, «Дюна-down-up-module-v2» - LV-T91, 125 кН на ~20 т (тяга к весу 2,12),
            // круговая 61,8 км, цель на 105° впереди. «Рассчитать» отвечал «сход в точку не нашёлся»: расчёт брал таблицу
            // плотности, которую строил только запуск, а он был на Мохо, без атмосферы. С настоящим воздухом сход есть, с
            // нулевой плотностью - нет ни на какой долготе: так этот отказ и повторяется.
            {
                double low = AirDuna.Radius + 61800.0;
                double vc = Math.Sqrt(AirDuna.Mu / low);
                var dunaLow = OrbitShape.Of(new Vec3(low, 0.0, 0.0), new Vec3(0.0, vc, 0.0), AirDuna.Mu, 0.0);
                var cheetah = new Lander(125.0, 20.0, 340.0, 0.0);
                double periapsis = AirDuna.Radius + Descent.DeorbitPeriapsis(true, AirDuna.Depth, AirDuna.Radius);
                DeorbitPlan real = PointLanding.Deorbit(dunaLow, 90.0, 0.0, new Vec3(0.0, 0.0, 1.0), AirDuna.Rate, AirDuna.Radius,
                    cheetah, AirSite, Surface(0.0, 105.0), periapsis, AirOf(AirDuna, 1e-4));
                True(string.Format("Дюна, 125 кН на 20 т, воздух есть: сход {0:0.0} м/с, промах {1:0} м", real.DeltaV.Length, real.Miss),
                    real.Found);
                LandingAir empty = AirOf(AirDuna, 1e-4);
                empty.Density = height => 0.0;
                DeorbitPlan none = PointLanding.Deorbit(dunaLow, 90.0, 0.0, new Vec3(0.0, 0.0, 1.0), AirDuna.Rate, AirDuna.Radius,
                    cheetah, AirSite, Surface(0.0, 105.0), periapsis, empty);
                True("та же Дюна с нулевой плотностью - сход не находится (так ошибался расчёт)", !none.Found);
            }

            CheckAirPredict();
            CheckAirTrim();
            CheckAside();
            CheckThrustQuiet();
            CheckBrakeDirection();

            // Сильная тяга в густом воздухе: падение гаснет раньше, чем набралась доля расчёта. Раньше
            // такие пути считались несевшими, и поправка узлом не находилась.
            bool lands = true;
            var strong = new Lander(160.0, 3.91, 300.0, 0.0);
            OrbitShape eve = AirOrbit(AirEve);
            LandingAir eveAir = AirOf(AirEve, 1e-4);
            Vec3 eveBurn;
            OrbitBurn.ToPeriapsis(eve.Position, eve.Velocity, AirEve.Mu,
                AirEve.Radius + Descent.DeorbitPeriapsis(true, AirEve.Depth, AirEve.Radius), out eveBurn);
            for (int i = 0; i < 40; i++)
            {
                OrbitShape tried = OrbitShape.Of(eve.Position, eve.Velocity + eveBurn * (1.0 + 0.002 * i), AirEve.Mu, 0.0);
                lands = lands && PointLanding.Predict(tried, 0.0, 0.0, new Vec3(0.0, 0.0, 1.0), AirEve.Rate, AirEve.Radius, strong,
                    AirSite, eveAir).Lands;
            }
            True("Ева, сильная тяга: при любом сходе садится", lands);

            // Полёт целиком: ошибка по кубам и в обе стороны, у Лейта - с шумом замера.
            FlyAir(AirKerbin, 1.5e-4, 0.9, 0.0);
            FlyAir(AirKerbin, 5e-5, 1.2, 0.0);
            FlyAir(AirDuna, 1.5e-4, 1.1, 0.0);
            FlyAir(AirLaythe, 1e-4, 0.95, 0.02);
            FlyAir(AirEve, 1e-4, 1.05, 0.0);
        }

        /// <summary>
        /// Где сядет: сверяется с полётом без поправок и наклона, шагом 20 мс, с тем же регулятором
        /// тяги; вылет обратно из атмосферы - не садится.
        /// </summary>
        private static void CheckAirPredict()
        {
            var axis = new Vec3(0.0, 0.0, 1.0);
            AirBody body = AirKerbin;
            double k = 1.5e-4;
            LandingAir air = AirOf(body, k);
            OrbitShape orbit = AirOrbit(body);
            var lander = new Lander(body.Thrust, AirMass, 0.0, 0.0);
            Vec3 dv;
            OrbitBurn.ToPeriapsis(orbit.Position, orbit.Velocity, body.Mu,
                body.Radius + Descent.DeorbitPeriapsis(true, body.Depth, body.Radius), out dv);
            OrbitShape down = OrbitShape.Of(orbit.Position, orbit.Velocity + dv, body.Mu, 0.0);
            LandingSpot spot = PointLanding.Predict(down, 0.0, 0.0, axis, body.Rate, body.Radius, lander, AirSite, air);
            True(string.Format("после схода садится: вход через {0:0} с, торможение через {1:0} с", spot.EntryAt, spot.BrakeAt),
                spot.Lands && spot.EntryAt > 0.0 && spot.BrakeAt > spot.EntryAt && spot.StopAt > spot.BrakeAt);

            // Полёт от входа: сопротивление как в расчёте, тяга - как у автопилота, без наклона.
            Vec3 r, v;
            down.StateAt(spot.EntryAt, out r, out v);
            Vec3 spin = axis * body.Rate;
            double t = spot.EntryAt;
            double throttle = 0.0;
            double want = 0.0;
            double checkAt = t;
            const double dt = 0.02;
            Func<double, double> ground = x => AirSite;
            for (int i = 0; i < 200000; i++)
            {
                Vec3 surface = v - Vec3.Cross(spin, r);
                double speed = surface.Length;
                double height = r.Length - body.Radius;
                if (speed <= 1.0 || height <= AirSite)
                {
                    break;
                }
                Vec3 up = r / r.Length;
                if (t >= checkAt && Vec3.Dot(surface, up) < 0.0)
                {
                    checkAt = t + 0.1;
                    Vec3 stopPoint;
                    BrakeStop stop = Descent.BrakeInAir(r, v, spin, body.Radius, body.Mu, lander, air, ground, out stopPoint);
                    want = Descent.PointThrottle(stop.Clearance, Vec3.Dot(surface, up));
                }
                throttle = Burn.Rise(throttle, want, dt);
                double drag = air.K(height, speed) * body.Density(height) * speed;
                Vec3 a = r * (-body.Mu / Math.Pow(r.Length, 3.0)) - surface * (drag + throttle * lander.Acceleration / speed);
                v = v + a * dt;
                r = r + v * dt;
                t += dt;
            }
            Vec3 landed = PointLanding.Rotate(r / r.Length, axis, -body.Rate * t);
            double gap = PointLanding.MissLength(landed, spot.Point, axis, body.Radius);
            // Расчёт держит долю тяги до конца, а регулятор к концу её сбавляет, когда полоса сужается: это и
            // есть разница; в настоящем полёте её убирает наклон при торможении.
            True(string.Format("расчёт места сходится с полётом в 20 мс: расходятся на {0:0} м", gap), gap < 600.0);
            Near("и момент остановки, с", t, spot.StopAt, 8.0);

            // Сопротивление на 12 % больше - путь короче, это и есть прицел.
            double margin = PointLanding.Margin(down, 0.0, 0.0, axis, body.Rate, body.Radius, lander, AirSite, air);
            True(string.Format("прицел по сопротивлению на 12 % больше: {0:0.0} км", margin / 1000.0), margin > 5000.0 && margin < 40000.0);
            LandingSpot draggy = PointLanding.Predict(down, 0.0, 0.0, axis, body.Rate, body.Radius, lander, AirSite, air.Scaled(1.12));
            Near("он сдвигает точку на столько же, м", PointLanding.MissLength(draggy.Point, spot.Point, axis, body.Radius), margin, 0.02 * margin);
            Vec3 aimed = PointLanding.Ahead(spot.Point, spot.Heading, margin / body.Radius);
            Near("цель с прицелом - дальше вдоль пути, м", PointLanding.MissLength(aimed, spot.Point, axis, body.Radius), margin, 1.0);
            True("и именно вперёд", Vec3.Dot(aimed, spot.Heading) > Vec3.Dot(spot.Point, spot.Heading));

            // Перицентр у верхней кромки: воздух путь почти не тронул - вылетел обратно, не садится.
            double top = body.Radius + 0.97 * body.Depth;
            Vec3 past;
            OrbitBurn.ToPeriapsis(orbit.Position, orbit.Velocity, body.Mu, top, out past);
            OrbitShape skim = OrbitShape.Of(orbit.Position, orbit.Velocity + past, body.Mu, 0.0);
            True("задел атмосферу и вылетел обратно - не садится",
                !PointLanding.Predict(skim, 0.0, 0.0, axis, body.Rate, body.Radius, lander, AirSite, air).Lands);

            // Орбита выше атмосферы и не пересекает её - тоже.
            True("орбита не входит в атмосферу - не садится",
                !PointLanding.Predict(orbit, 0.0, 0.0, axis, body.Rate, body.Radius, lander, AirSite, air).Lands);
        }

        /// <summary>
        /// Замер сопротивления после поправки тягой (2026-12-08, Дюна, 20 т, 125 кН): сопротивление 0,2 м/с², тяга
        /// против потока 6,25 м/с², ручка в нуль, а двигатель гаснет за 0,3 с (предположение: журнал этого не пишет),
        /// и ускорение игры - среднее за 5 кадров по 0,02 с. Замер к расчёту сглаживается за 2 с, как в LandingPilot.
        /// По прежнему правилу (мерить, как только ручка в нуле) он уходил вверх на проценты - в игре 5-13 %.
        /// </summary>
        private static void CheckThrustQuiet()
        {
            Console.WriteLine("Замер сопротивления после тяги:");
            const double dt = 0.02, drag = 0.2, push = 6.25, fade = 0.3;
            for (int rule = 0; rule < 2; rule++)
            {
                var quiet = new ThrustQuiet();
                var frames = new Queue<double>();
                double scale = 1.0;
                bool disturbed = false;
                for (int i = 0; i < 400; i++)
                {
                    double t = i * dt;
                    double throttle = t < 2.0 ? 1.0 : 0.0;
                    double share = t < 2.0 ? 1.0 : Math.Max(0.0, 1.0 - (t - 2.0) / fade);
                    double thrust = push * share;
                    frames.Enqueue(drag + thrust);
                    if (frames.Count > 5)
                    {
                        frames.Dequeue();
                    }
                    double sum = 0.0;
                    foreach (double f in frames)
                    {
                        sum += f;
                    }
                    double along = sum / frames.Count;
                    bool measure = rule == 0 ? throttle <= 0.01 : quiet.Step(dt, throttle, thrust * 20.0);
                    if (rule == 1 && quiet.Disturbed && t > 2.0)
                    {
                        disturbed = true;
                    }
                    if (measure)
                    {
                        scale += (along / drag - scale) * Math.Min(1.0, dt / 2.0);
                    }
                }
                if (rule == 0)
                {
                    True(string.Format(CultureInfo.InvariantCulture, "прежнее правило: замер к расчёту ушёл на {0:0.0} % (в игре 5-13 %)",
                        (scale - 1.0) * 100.0), scale - 1.0 > 0.05);
                }
                else
                {
                    True(string.Format(CultureInfo.InvariantCulture, "секунда тишины после тяги: замер к расчёту {0:0.0000} - не тронут",
                        scale), Math.Abs(scale - 1.0) < 1e-9);
                    True("в тишине окно «устоялся» начинается заново", disturbed);
                }
            }
            var q = new ThrustQuiet();
            q.Step(0.02, 0.0, 125.0);
            True("ручка ноль, двигатель тянет 125 кН - не мерить", q.Disturbed);
            for (int i = 0; i < 49; i++)
            {
                q.Step(0.02, 0.0, 0.0);
            }
            True("0,98 с без тяги - ещё рано", q.Disturbed);
            True("1 с без тяги - мерить", q.Step(0.02, 0.0, 0.0));
            True("тяга 5 Н (остаток расчёта) - не тяга", q.Step(0.02, 0.0, 0.005));
        }

        /// <summary>
        /// Точка касания не на аппарате у цели (2026-12-08): автор просил хотя бы 20 м в стороне.
        /// Кербин, площадка на оси X, ход по оси Y; свой размах 2 м, у соседа 5 м - зазор 20 + 5 + 2 = 27 м.
        /// </summary>
        private static void CheckAside()
        {
            const double R = 600000.0;
            var site = new Vec3(R, 0.0, 0.0);
            var heading = new Vec3(0.0, 1.0, 0.0);
            double shift;

            Vec3 free = PointLanding.Aside(site, heading, new Vec3[0], new double[0], 2.0, out shift);
            True("у цели никого - точка та же, сдвиг 0", shift == 0.0 && (free - site).Length < 1e-6);

            Vec3 on = PointLanding.Aside(site, heading, new[] { site }, new[] { 5.0 }, 2.0, out shift);
            Near("сосед в самой точке - сдвиг 30 м (27 м шагом 5)", shift, 30.0, 1e-9);
            Near("от соседа по поверхности, м", (on - site).Length, 30.0, 0.01);
            True("сдвиг назад против хода: торможение кончается до соседа", Vec3.Dot(on - site, heading) < -29.9);
            Near("радиус прежний", on.Length, R, 1e-6);

            // Сосед на 20 м выше площадки (склон) - мерить по поверхности, не по прямой.
            Vec3 high = PointLanding.Aside(site, heading, new[] { site * ((R + 20.0) / R) }, new[] { 5.0 }, 2.0, out shift);
            Near("сосед на склоне над точкой - тот же сдвиг 30 м", shift, 30.0, 1e-9);

            double angle = 10.0 / R;
            var ahead = new Vec3(R * Math.Cos(angle), R * Math.Sin(angle), 0.0);
            PointLanding.Aside(site, heading, new[] { ahead }, new[] { 5.0 }, 2.0, out shift);
            Near("сосед в 10 м впереди - назад 20 м, до него 30", shift, 20.0, 1e-9);

            angle = 100.0 / R;
            var beside = new Vec3(R * Math.Cos(angle), 0.0, R * Math.Sin(angle));
            PointLanding.Aside(site, heading, new[] { beside }, new[] { 5.0 }, 2.0, out shift);
            True("сосед в 100 м вбок - точка та же", shift == 0.0);

            var crowd = new List<Vec3>();
            var reaches = new List<double>();
            for (double d = 0.0; d <= 1200.0; d += 10.0)
            {
                crowd.Add(new Vec3(R * Math.Cos(d / R), -R * Math.Sin(d / R), 0.0));
                reaches.Add(5.0);
            }
            Vec3 stuck = PointLanding.Aside(site, heading, crowd.ToArray(), reaches.ToArray(), 2.0, out shift);
            True("аппараты сплошь на 1,2 км назад - NaN и точка прежняя", double.IsNaN(shift) && (stuck - site).Length < 1e-6);
        }

        /// <summary>
        /// Поправка тягой в верхней атмосфере: аппарат на 50 км; цель сдвинута вдоль пути так, что
        /// перелёт или недолёт - заданной величины.
        /// </summary>
        private static void CheckAirTrim()
        {
            var axis = new Vec3(0.0, 0.0, 1.0);
            AirBody body = AirKerbin;
            LandingAir air = AirOf(body, 1.5e-4);
            OrbitShape orbit = AirOrbit(body);
            var lander = new Lander(body.Thrust, AirMass, AirIsp, 0.0);
            Vec3 dv;
            OrbitBurn.ToPeriapsis(orbit.Position, orbit.Velocity, body.Mu,
                body.Radius + Descent.DeorbitPeriapsis(true, body.Depth, body.Radius), out dv);
            OrbitShape down = OrbitShape.Of(orbit.Position, orbit.Velocity + dv, body.Mu, 0.0);
            double at = down.NextDescent(body.Radius + 50000.0, 0.0);
            Vec3 r, v;
            down.StateAt(at, out r, out v);
            OrbitShape now = OrbitShape.Of(r, v, body.Mu, at);
            Vec3 r0 = r, v0 = v;
            LandingSpot spot = PointLanding.Predict(now, at, at, axis, body.Rate, body.Radius, lander, AirSite, air);
            Vec3 flow = v - Vec3.Cross(axis * body.Rate, r);
            flow = flow / flow.Length;

            // Цель на 5 км ближе места: перелёт, гасить против потока.
            Vec3 shorter = PointLanding.Ahead(spot.Point, spot.Heading, -5000.0 / body.Radius);
            AirTrim trim = PointLanding.Trim(now, axis, body.Rate, body.Radius, lander, AirSite, shorter, air, false);
            Near("перелёт 5 км, м", trim.Long, 5000.0, 1.0);
            True(string.Format("перелёт - тяга нужна, {0:0.00} м/с", trim.DeltaV), trim.Due && trim.DeltaV > 0.1 && trim.DeltaV < 20.0);
            True("против потока", Vec3.Dot(trim.Direction, flow) < -0.95);
            OrbitShape slower = OrbitShape.Of(r, v + trim.Direction * trim.DeltaV, body.Mu, at);
            AirTrim after = PointLanding.Trim(slower, axis, body.Rate, body.Radius, lander, AirSite, shorter, air, false);
            True(string.Format("после неё перелёт {0:0} м - меньше десятой части", after.Long), Math.Abs(after.Long) < 500.0);

            // Цель на 5 км дальше: недолёт. Воздух разрежен - по потоку.
            Vec3 further = PointLanding.Ahead(spot.Point, spot.Heading, 5000.0 / body.Radius);
            AirTrim reach = PointLanding.Trim(now, axis, body.Rate, body.Radius, lander, AirSite, further, air, false);
            True(string.Format("недолёт {0:0} м, воздух разрежен - тяга по потоку", reach.Long),
                reach.Due && reach.Long < -4900.0 && Vec3.Dot(reach.Direction, flow) > 0.95);

            // Ниже, где сопротивление больше 1 м/с², развернуться не даст: недолёт остаётся.
            double lowAt = down.NextDescent(body.Radius + 30000.0, 0.0);
            down.StateAt(lowAt, out r, out v);
            OrbitShape low = OrbitShape.Of(r, v, body.Mu, lowAt);
            LandingSpot lowSpot = PointLanding.Predict(low, lowAt, lowAt, axis, body.Rate, body.Radius, lander, AirSite, air);
            AirTrim dense = PointLanding.Trim(low, axis, body.Rate, body.Radius, lander, AirSite,
                PointLanding.Ahead(lowSpot.Point, lowSpot.Heading, 2000.0 / body.Radius), air, false);
            True("в плотном воздухе недолёт тягой не вернуть", dense.Known && dense.Long < -1000.0 && !dense.Due);

            // Порог: начать от 400 м, кончить на 150 м - чтобы тяга не дёргалась.
            Vec3 near300 = PointLanding.Ahead(spot.Point, spot.Heading, -300.0 / body.Radius);
            True("перелёт 300 м - не начинать", !PointLanding.Trim(now, axis, body.Rate, body.Radius, lander, AirSite, near300, air, false).Due);
            True("перелёт 300 м, уже подрезаем - продолжать", PointLanding.Trim(now, axis, body.Rate, body.Radius, lander, AirSite, near300, air, true).Due);
            Vec3 near100 = PointLanding.Ahead(spot.Point, spot.Heading, -100.0 / body.Radius);
            True("перелёт 100 м - кончить", !PointLanding.Trim(now, axis, body.Rate, body.Radius, lander, AirSite, near100, air, true).Due);

            // Недолёт (2026-12-08, Дюна: пять поправок за полторы минуты, разворот по потоку и обратно на каждую): начать от
            // 1 км, а начали - до нуля, с прицелом на 100 м дальше цели. Прежде: от 400 м и до недолёта 150 м.
            Vec3 short600 = PointLanding.Ahead(spot.Point, spot.Heading, 600.0 / body.Radius);
            True("недолёт 600 м - не начинать: доберут торможение и подлёт",
                !PointLanding.Trim(now, axis, body.Rate, body.Radius, lander, AirSite, short600, air, false).Due);
            AirTrim short600Run = PointLanding.Trim(now, axis, body.Rate, body.Radius, lander, AirSite, short600, air, true);
            True("недолёт 600 м, уже добавляем - продолжать", short600Run.Due);
            Vec3 short1500 = PointLanding.Ahead(spot.Point, spot.Heading, 1500.0 / body.Radius);
            True("недолёт 1,5 км - начать, по потоку", PointLanding.Trim(now, axis, body.Rate, body.Radius, lander, AirSite, short1500,
                air, false).Due);
            Vec3 short100 = PointLanding.Ahead(spot.Point, spot.Heading, 100.0 / body.Radius);
            True("недолёт 100 м, уже добавляем - не бросать на полпути (прежде кончали на 150 м)",
                PointLanding.Trim(now, axis, body.Rate, body.Radius, lander, AirSite, short100, air, true).Due);
            Vec3 past50 = PointLanding.Ahead(spot.Point, spot.Heading, -50.0 / body.Radius);
            True("погасили недолёт, перелёт 50 м - кончить",
                !PointLanding.Trim(now, axis, body.Rate, body.Radius, lander, AirSite, past50, air, true).Due);
            // Импульс - с прицелом дальше цели: после него перелёт, а не снова недолёт.
            OrbitShape pushed = OrbitShape.Of(r0, v0 + short600Run.Direction * short600Run.DeltaV, body.Mu, at);
            AirTrim afterPush = PointLanding.Trim(pushed, axis, body.Rate, body.Radius, lander, AirSite, short600, air, false);
            True(string.Format("после добавки {0:0.00} м/с - перелёт {1:0} м, не больше 300", short600Run.DeltaV, afterPush.Long),
                afterPush.Long > 0.0 && afterPush.Long < 300.0);

            // Цель в стороне: часть тяги - вбок, но не больше 15°.
            Vec3 aside = PointLanding.Rotate(shorter, spot.Heading, 0.5 * Math.PI / 180.0);
            AirTrim tilted = PointLanding.Trim(now, axis, body.Rate, body.Radius, lander, AirSite, aside, air, false);
            double tilt = Math.Acos(Math.Max(-1.0, Math.Min(1.0, -Vec3.Dot(tilted.Direction, flow)))) * 180.0 / Math.PI;
            True(string.Format("цель в стороне: тяга отклонена на {0:0.0}°, не больше 15", tilt), tilted.Due && tilt > 1.0 && tilt <= PointLanding.TrimTilt + 1.0);
        }

        /// <summary>Наклон тяги при торможении: к цели, не больше 12°, под конец - прямо против потока.</summary>
        private static void CheckBrakeDirection()
        {
            var axis = new Vec3(0.0, 0.0, 1.0);
            const double radius = 600000.0;
            var surface = new Vec3(-100.0, 200.0, 0.0);
            Vec3 retro = surface * (-1.0 / surface.Length);
            var stop = new BrakeStop { Stops = true, Time = 20.0, Distance = 1000.0, Clearance = 60.0 };
            var point = new Vec3(1.0, 0.0, 0.0);

            // Цель на километр к северу от остановки.
            Vec3 north = PointLanding.Rotate(point, new Vec3(0.0, -1.0, 0.0), 1000.0 / radius);
            Vec3 direction = PointLanding.BrakeDirection(surface, stop, point, radius, north, axis, 0.0, 15.0);
            double angle = OrbitShape.Angle(direction, retro);
            True(string.Format("цель в 1 км вбок: тяга отклонена на {0:0.0}°", angle), angle > 1.0 && angle <= PointLanding.BrakeTilt + 1e-6);
            True("к цели", direction.Z > 0.0);

            Vec3 far = PointLanding.Rotate(point, new Vec3(0.0, -1.0, 0.0), 0.1);
            Near("цель далеко: наклон упёрся в предел, °", OrbitShape.Angle(
                PointLanding.BrakeDirection(surface, stop, point, radius, far, axis, 0.0, 15.0), retro), PointLanding.BrakeTilt, 1e-6);

            Near("цель уже под остановкой - прямо, °", OrbitShape.Angle(
                PointLanding.BrakeDirection(surface, stop, point, radius, point, axis, 0.0, 15.0), retro), 0.0, 1e-6);

            var ending = new BrakeStop { Stops = true, Time = 1.5, Distance = 10.0, Clearance = 60.0 };
            Near("под конец торможения - прямо, °", OrbitShape.Angle(
                PointLanding.BrakeDirection(surface, ending, point, radius, far, axis, 0.0, 15.0), retro), 0.0, 1e-6);
        }

        /// <summary>
        /// Посадка целиком, как её ведёт автопилот с воздухом: сход с ошибкой 0,5 %, поправка узлом
        /// за минуту до входа с ошибкой 1 %, замер сопротивления, поправка тягой, наклон при
        /// торможении, подлёт. Настоящее сопротивление - в <paramref name="truth"/> раз больше, чем
        /// по кубам; шум замера - <paramref name="noise"/>, м/с². Ось поворачивается не быстрее 10°/с
        /// (на спуске 20°/с), тяга растёт за 2 с. Шаг 20 мс - как физика игры, положение - с ½·a·dt².
        /// <para>
        /// До 2026-12-22 шаг был 50 мс, а положение - по уже новой скорости. На входе в 3 км/с эта ошибка
        /// самой модели копилась в сотни метров, и на Еве выходило «590 м мимо», которых автопилот не делал.
        /// </para>
        /// </summary>
        private static void FlyAir(AirBody body, double k, double truth, double noise)
        {
            string title = string.Format("{0}, K {1:0.0e0}, сопротивление ×{2:0.00}", body.Name, k, truth);
            var rnd = new Random(12345);
            var axis = new Vec3(0.0, 0.0, 1.0);
            double rate = body.Rate;
            Vec3 spin = axis * rate;
            Vec3 target = Surface(3.0, 120.0);
            OrbitShape orbit = AirOrbit(body);
            LandingAir air = AirOf(body, k);
            double periapsis = body.Radius + Descent.DeorbitPeriapsis(true, body.Depth, body.Radius);
            DeorbitPlan plan = PointLanding.Deorbit(orbit, 120.0, 0.0, axis, rate, body.Radius,
                new Lander(body.Thrust, AirMass, AirIsp, 0.0), AirSite, target, periapsis, air);
            if (!plan.Found)
            {
                True(title + ": сход нашёлся", false);
                return;
            }

            Vec3 r, v;
            orbit.StateAt(plan.Time, out r, out v);
            OrbitShape down = OrbitShape.Of(r, v + plan.DeltaV * 1.005, body.Mu, plan.Time);
            double mass = AirMass * Math.Exp(-plan.DeltaV.Length / (AirIsp * Burn.G0));

            double time = plan.Time + 90.0;
            down.StateAt(time, out r, out v);
            var here = new Lander(body.Thrust, mass, AirIsp, 0.0);
            LandingSpot coming = PointLanding.Predict(OrbitShape.Of(r, v, body.Mu, time), time, time, axis, rate, body.Radius, here,
                AirSite, air);
            if (coming.Lands && coming.EntryAt - 60.0 > time)
            {
                time = coming.EntryAt - 60.0;
            }
            down.StateAt(time, out r, out v);
            OrbitShape coast = OrbitShape.Of(r, v, body.Mu, time);
            LandingSpot before = PointLanding.Predict(coast, time, time, axis, rate, body.Radius, here, AirSite, air);
            Vec3 aim = PointLanding.Ahead(PointLanding.Rotate(target, axis, rate * time), before.Heading, plan.Ahead / body.Radius);
            double was, left;
            Vec3 fix = PointLanding.Correction(coast, axis, rate, body.Radius, here, AirSite, aim, out was, out left, air);
            v = v + fix * 1.01;
            mass *= Math.Exp(-fix.Length / (AirIsp * Burn.G0));

            OrbitShape after = OrbitShape.Of(r, v, body.Mu, time);
            double entry = after.NextDescent(body.Radius + body.Depth + 1000.0, time);
            if (!double.IsNaN(entry))
            {
                time = entry;
                after.StateAt(time, out r, out v);
            }

            Vec3 entrySurface = v - Vec3.Cross(spin, r);
            Vec3 nose = entrySurface * (-1.0 / entrySurface.Length);
            double throttle = 0.0;
            double scale = 1.0;
            bool scaled = false;
            double measured = 0.0;
            double trimAt = double.NegativeInfinity;
            double brakeAt = double.NegativeInfinity;
            double brakeWant = 0.0;
            var stop = new BrakeStop();
            var stopPoint = new Vec3();
            var trim = new AirTrim();
            int phase = 0;
            double endOfBrake = double.NaN;
            double trimUsed = 0.0;
            const double dt = 0.02;
            const double touchdown = 1.0;
            double end = time + 3000.0;
            Func<double, double> ground = x => AirSite;
            while (time < end)
            {
                double rn = r.Length;
                double altitude = rn - body.Radius;
                if (altitude <= AirSite)
                {
                    break;
                }
                Vec3 up = r / rn;
                Vec3 surface = v - Vec3.Cross(spin, r);
                double speed = surface.Length;
                double vz = Vec3.Dot(surface, up);
                Vec3 flat = surface - up * vz;
                double density = body.Density(altitude);
                double massNow = mass;
                double model = k * AirMach(speed / AirSound) * AirRe(density * speed) * AirMass / mass;
                double drag = truth * model * density * speed * speed;
                double accel = body.Thrust / mass;
                double gravity = body.Mu / (rn * rn);
                Vec3 targetNow = PointLanding.Rotate(target, axis, rate * time);

                double seen = drag + (noise > 0.0 ? noise * (2.0 * rnd.NextDouble() - 1.0) : 0.0);
                if (throttle < 0.01 && seen >= 0.05 && OrbitShape.Angle(nose, surface * -1.0) < 10.0)
                {
                    double measure = seen / (model * density * speed * speed);
                    scale = scaled ? scale + (measure - scale) * Math.Min(1.0, dt / 2.0) : measure;
                    scaled = true;
                    measured += dt;
                }
                double factor = scale * AirMass / massNow;
                var now = new LandingAir
                {
                    Depth = body.Depth,
                    Density = body.Density,
                    Sound = air.Sound,
                    DragK = (mach, flow) => factor * k * AirMach(mach) * AirRe(flow),
                };

                Vec3 desired = speed > 1.0 ? surface * (-1.0 / speed) : up;
                double want = 0.0;
                if (phase < 2 && time - trimAt >= 1.0)
                {
                    trimAt = time;
                    trim = PointLanding.Trim(OrbitShape.Of(r, v, body.Mu, time), axis, rate, body.Radius,
                        new Lander(body.Thrust, mass, AirIsp, 0.0), AirSite, targetNow, now, phase == 1);
                }
                bool due = trim.Due && measured >= 2.0 && drag >= 0.2;
                phase = phase == 0 && due ? 1 : (phase == 1 && !due ? 0 : phase);

                if (phase < 3 && time - brakeAt >= 0.2 && vz < 0.0 && (scaled || altitude < 0.25 * body.Depth))
                {
                    brakeAt = time;
                    stop = Descent.BrakeInAir(r, v, spin, body.Radius, body.Mu, new Lander(body.Thrust, mass, AirIsp, 0.0), now, ground,
                        out stopPoint);
                    brakeWant = Descent.PointThrottle(stop.Clearance, vz);
                }
                if (phase < 2 && brakeWant > 0.0)
                {
                    phase = 2;
                }

                if (phase == 1)
                {
                    desired = trim.Direction;
                    want = Math.Min(1.0, trim.DeltaV / (accel * 2.0)) * Burn.AngleShare(OrbitShape.Angle(nose, desired), 5.0, 10.0);
                    trimUsed += throttle * accel * dt;
                }
                else if (phase == 2 && Descent.BrakeOver(speed, flat.Length, altitude - AirSite, Descent.Reserve))
                {
                    phase = 3;
                    endOfBrake = body.Radius * Math.Acos(Math.Min(1.0, Vec3.Dot(up, targetNow)));
                }
                else if (phase == 2)
                {
                    if (stop.Clearance >= 0.0)
                    {
                        desired = PointLanding.BrakeDirection(surface, stop, stopPoint, body.Radius, targetNow, axis, rate, accel);
                    }
                    want = vz < 0.0 ? Burn.AngleShare(OrbitShape.Angle(nose, desired), 10.0, 30.0) * Descent.BrakeShare(brakeWant, speed, accel) : 0.0;
                }
                if (phase == 3)
                {
                    double dragUp = truth * model * density * speed * -vz;
                    Vec3 direction;
                    want = Descent.Final(altitude - AirSite, vz, flat, up, nose, gravity, dragUp, accel, touchdown,
                        altitude - AirSite, 1.0, throttle * accel, out direction);
                    desired = direction;
                }

                nose = Turn(nose, desired, (phase == 3 ? 20.0 : 10.0) * dt);
                throttle = Burn.Rise(throttle, Math.Max(0.0, Math.Min(1.0, want)), dt);
                Vec3 a = up * -gravity + nose * (throttle * accel) - (speed > 1e-6 ? surface * (drag / speed) : new Vec3());
                r = r + v * dt + a * (0.5 * dt * dt);
                v = v + a * dt;
                mass -= throttle * body.Thrust / (AirIsp * Burn.G0) * dt;
                time += dt;
            }

            Vec3 landedAt = PointLanding.Rotate(r / r.Length, axis, -rate * time);
            double miss = PointLanding.MissLength(landedAt, target, axis, body.Radius);
            Vec3 upEnd = r / r.Length;
            Vec3 surfaceEnd = v - Vec3.Cross(spin, r);
            double down2 = -Vec3.Dot(surfaceEnd, upEnd);
            double sideEnd = (surfaceEnd - upEnd * Vec3.Dot(surfaceEnd, upEnd)).Length;
            True(string.Format("{0}: касание {1:0.0} м/с, вбок {2:0.0}", title, down2, sideEnd), down2 < 2.0 && sideEnd < 1.0);
            True(string.Format("{0}: подрезание {1:0.0} м/с - меньше 50", title, trimUsed), trimUsed < 50.0);
            True(string.Format("{0}: к концу торможения {1:0} м от цели - ближе 200 м", title, endOfBrake), endOfBrake < 200.0);
            // 2026-12-22: после торможения вбок не летят - садятся, где остановились.
            True(string.Format("{0}: сел в {1:0} м от цели - там, где кончил торможение ({2:0} м)", title, miss, endOfBrake),
                Math.Abs(miss - endOfBrake) < 100.0);
        }

        /// <summary>Точка поверхности: широта и долгота в правых осях с полюсом по Z.</summary>
        private static Vec3 Surface(double latitude, double longitude)
        {
            const double deg = Math.PI / 180.0;
            return new Vec3(Math.Cos(latitude * deg) * Math.Cos(longitude * deg),
                Math.Cos(latitude * deg) * Math.Sin(longitude * deg), Math.Sin(latitude * deg));
        }

        /// <summary>
        /// Торможение в трёх осях, независимо от <see cref="Descent.Brake"/>: с
        /// <paramref name="from"/> по орбите - тяга 90 % против скорости
        /// относительно поверхности, вращающейся вокруг Z, и тяжесть, шагом 10
        /// мс, пока скорость относительно поверхности больше 0,3 м/с. Точка -
        /// в осях тела на момент 0.
        /// </summary>
        private static void BrakeIn3D(OrbitShape orbit, double from, double rate, Lander lander, out Vec3 point,
            out double time)
        {
            var spin = new Vec3(0.0, 0.0, rate);
            Vec3 r, v;
            orbit.StateAt(from, out r, out v);
            double brake = Descent.Share * lander.Thrust / lander.Mass;
            time = from;
            const double dt = 0.01;
            for (int i = 0; i < 200000; i++)
            {
                Vec3 surface = v - Vec3.Cross(spin, r);
                double speed = surface.Length;
                if (speed <= 0.3)
                {
                    break;
                }
                double rn = r.Length;
                Vec3 a = r * (-orbit.Mu / (rn * rn * rn)) - surface * (brake / speed);
                v = v + a * dt;
                r = r + v * dt;
                time += dt;
            }
            point = PointLanding.Rotate(r / r.Length, new Vec3(0.0, 0.0, 1.0), -rate * time);
        }

        /// <summary>
        /// Посадка целиком, как её ведёт автопилот: за 30 с до торможения по
        /// эллипсу у Муны. Торможение - по расчёту остановки раз в 0,1 с, нос
        /// против скорости, пока скорость выше 10 м/с и есть бок; дальше - плавный спуск. Ось поворачивается не
        /// быстрее 10°/с, тяга растёт за 2 с, ось дальше 10° от нужной - тяга
        /// убывает и к 30° ноль. Рельеф - по пройденному пути.
        /// </summary>
        private static void Land(string title, OrbitShape descent, Vec3 spin, double until, Lander lander,
            Func<double, double> ground, double highest)
        {
            double brake = Descent.BrakeTime(descent, spin, MunRadius, lander, highest, 0.0, until);
            Vec3 r0, v0;
            descent.StateAt(brake - 30.0, out r0, out v0);
            Vec3 up0 = r0 / r0.Length;
            Vec3 surface0 = v0 - Vec3.Cross(spin, r0);
            double z = r0.Length - MunRadius;
            double vz = Vec3.Dot(surface0, up0);
            double vx = (surface0 - up0 * vz).Length;
            double x = 0.0;

            double accel = lander.Acceleration;
            var up = new Vec3(0.0, 0.0, 1.0);
            var nose = new Vec3(-vx, 0.0, -vz);
            nose = nose / nose.Length;
            double throttle = 0.0;
            double target = 0.0;
            double sinceStop = double.PositiveInfinity;
            bool final = false;
            double lowest = double.PositiveInfinity;
            double used = 0.0;
            double time = 0.0;
            const double dt = 0.02;
            while (z > ground(x) && time < 900.0)
            {
                double speed = Math.Sqrt(vx * vx + vz * vz);
                double r = MunRadius + z;
                double gravity = MunMu / (r * r);
                Vec3 direction;
                double want;
                final = final || Descent.BrakeOver(speed, Math.Abs(vx), z - ground(x), Descent.Reserve);
                if (final)
                {
                    want = Descent.Final(z - ground(x), vz, new Vec3(vx, 0.0, 0.0), up, nose, gravity, 0.0, accel, 1.0,
                        z - ground(x), 1.0, throttle * accel, out direction);
                }
                else
                {
                    direction = new Vec3(-vx, 0.0, -vz) / speed;
                    sinceStop += dt;
                    if (sinceStop >= 0.1)
                    {
                        sinceStop = 0.0;
                        double from = x;
                        BrakeStop stop = Descent.Brake(z, vz, vx, MunRadius, MunMu, lander, null, d => ground(from + d));
                        target = Descent.BrakeThrottle(stop.Clearance, vz);
                    }
                    want = vz < 0.0 ? Burn.AngleShare(OrbitShape.Angle(nose, direction), 10.0, 30.0) * Descent.BrakeShare(target, speed, accel) : 0.0;
                    lowest = Math.Min(lowest, z - ground(x));
                }
                nose = Turn(nose, direction, 10.0 * dt);
                throttle = Burn.Rise(throttle, want, dt);

                double ax = nose.X * throttle * accel - vx * vz / r;
                double az = nose.Z * throttle * accel - gravity + vx * vx / r;
                vx += ax * dt;
                vz += az * dt;
                x += vx * dt * MunRadius / r;
                z += vz * dt;
                used += throttle * accel * dt;
                time += dt;
            }
            True(string.Format("{0}: касание {1:0.00} м/с - около 1", title, -vz), Math.Abs(-vz - 1.0) <= 0.6);
            True(string.Format("{0}: вбок при касании {1:0.00} м/с - меньше 0,5", title, Math.Abs(vx)), Math.Abs(vx) < 0.5);
            True(string.Format("{0}: торможение кончилось в {1:0} м над грунтом - выше 30", title, lowest), lowest > 30.0);
            True(string.Format("{0}: Δv {1:0} м/с - меньше 900", title, used), used < 900.0);
        }

        private static void CheckRendezvous()
        {
            Console.WriteLine("Сближение:");

            // Круговые у Кербина, 680 и 690 км, цель на 5° впереди: аппарат нагоняет на
            // ω₁ − ω₂ и поравняется через 5°/(ω₁ − ω₂) - в 10 км под целью.
            double w1 = Math.Sqrt(KerbinMu / Math.Pow(680000.0, 3));
            double w2 = Math.Sqrt(KerbinMu / Math.Pow(690000.0, 3));
            double ahead = 5.0 * Math.PI / 180.0;
            double distance;
            double meet = Rendezvous.ClosestApproach(Circle(680000.0, 0.0, 0.0), Circle(690000.0, ahead, 0.0),
                0.0, 1874.8, out distance);
            Near("наибольшее сближение - когда поравняются, с", meet, ahead / (w1 - w2), 0.5);
            Near("наибольшее сближение - 10 км, м", distance, 10000.0, 1.0);

            // Плоскость цели повёрнута на 10° вокруг оси X - линии узлов: импульс в узле -
            // 2·v·sin 5°, скорость ложится в плоскость цели, величина та же.
            double tilt = 10.0 * Math.PI / 180.0;
            var normal = new Vec3(0.0, -Math.Sin(tilt), Math.Cos(tilt));
            Near("угол между плоскостями, °", Rendezvous.RelativeInclination(North, normal), 10.0, 1e-9);
            double v = Circular(680000.0);
            Vec3 dv;
            Rendezvous.ToPlane(new Vec3(680000.0, 0.0, 0.0), new Vec3(0.0, v, 0.0), normal, out dv);
            Near("поворот плоскости - 2·v·sin 5°, м/с", dv.Length, 2.0 * v * Math.Sin(tilt / 2.0), 1e-6);
            Vec3 turned = new Vec3(0.0, v, 0.0) + dv;
            Near("скорость легла в плоскость цели", Vec3.Dot(turned, normal), 0.0, 1e-6);
            Near("скорость той же величины, м/с", turned.Length, v, 1e-6);

            // Узлы с плоскостью цели - на оси X: с 30° по круговой ближайший - на 180°.
            double a30 = Math.PI / 6.0;
            OrbitShape circle = OrbitShape.Of(new Vec3(680000.0 * Math.Cos(a30), 680000.0 * Math.Sin(a30), 0.0),
                new Vec3(-v * Math.Sin(a30), v * Math.Cos(a30), 0.0), KerbinMu, 0.0);
            Near("узел с плоскостью цели - через 150°, с", Rendezvous.NextRelativeNode(circle, normal, 0.0),
                150.0 / 360.0 * circle.Period, 0.5);
            // «Где дешевле» у эллипса - узел дальше от тела, ближайший - тот, что раньше (2026-12-10).
            OrbitShape long30 = OrbitShape.Of(new Vec3(680000.0 * Math.Cos(a30), 680000.0 * Math.Sin(a30), 0.0),
                new Vec3(-1.1 * v * Math.Sin(a30), 1.1 * v * Math.Cos(a30), 0.0), KerbinMu, 0.0);
            // Перицентр - на 30°: с апоцентра ближайший узел - у перицентра, дальний - следом.
            double cheap = Rendezvous.NextRelativeNode(long30, normal, long30.Period / 2.0);
            double soon = Rendezvous.NextRelativeNode(long30, normal, long30.Period / 2.0, false);
            True("ближайший узел раньше дешёвого", soon < cheap);
            Vec3 rs, vs, rc, vc;
            long30.StateAt(soon, out rs, out vs);
            long30.StateAt(cheap, out rc, out vc);
            True("дешёвый узел дальше от тела", rc.Length > rs.Length);

            // Над целью на поверхности (2026-12-10): Муна, орбита 32,5 км с наклонением 0,7°, кербонавт на 21,37°.
            const double MunMu = 6.5138398e10;
            double munRate = 2.0 * Math.PI / 138984.38;
            double ring = 232500.0, around = Math.Sqrt(MunMu / ring), lean = 0.7 * Math.PI / 180.0;
            OrbitShape low = OrbitShape.Of(new Vec3(ring, 0.0, 0.0),
                new Vec3(0.0, around * Math.Cos(lean), around * Math.Sin(lean)), MunMu, 0.0);
            double lat = 21.37 * Math.PI / 180.0;
            var spot = new Vec3(Math.Cos(lat) * Math.Cos(2.0), Math.Cos(lat) * Math.Sin(2.0), Math.Sin(lat)) * 200000.0;
            OverPoint over, first = new OverPoint();
            True("узел над целью найден", LandingPlane.TurnOver(low, 60.0, North, munRate, spot, 0.0, true, out over)
                && LandingPlane.TurnOver(low, 60.0, North, munRate, spot, 0.0, false, out first));
            Vec3 ro, vo;
            low.StateAt(over.Time, out ro, out vo);
            OrbitShape after = OrbitShape.Of(ro, vo + over.DeltaV, MunMu, over.Time);
            Vec3 then = PointLanding.Rotate(spot, North, munRate * over.Pass);
            Near("цель в новой плоскости при пролёте", Vec3.Dot(after.Normal, then) / after.Normal.Length / then.Length, 0.0, 1e-6);
            Vec3 rp, vp;
            after.StateAt(over.Pass, out rp, out vp);
            Near("и аппарат над ней, °", OrbitShape.Angle(rp, then), 0.0, 0.5);
            Near("скорость той же величины, м/с", (vo + over.DeltaV).Length, vo.Length, 1e-6);
            Near("цена - 2·v·sin(Δ/2), м/с", over.DeltaV.Length, 2.0 * vo.Length * Math.Sin(over.Angle * Math.PI / 360.0), 1e-3);
            True("поворот - около широты цели", over.Angle > 20.0 && over.Angle < 23.0);
            True("пролёт не раньше 0,6 витка после узла", over.Pass - over.Time >= 0.6 * low.Period - 1.0);
            True("ближайший не позже дешёвого и не намного дороже", first.Time <= over.Time + 1.0
                && first.DeltaV.Length <= 1.2 * over.DeltaV.Length + 1.0);
            OrbitShape flat = OrbitShape.Of(new Vec3(ring, 0.0, 0.0), new Vec3(0.0, around, 0.0), MunMu, 0.0);
            True("экватор над экватором - поворачивать нечего", LandingPlane.TurnOver(flat, 60.0, North, munRate,
                new Vec3(0.0, 200000.0, 0.0), 0.0, true, out over) && over.DeltaV.Length < 1.0);

            // Перехват по Ламберту: с 680 км в точку на 90° впереди на 700 км за 600 с.
            var r0 = new Vec3(680000.0, 0.0, 0.0);
            var v0 = new Vec3(0.0, v, 0.0);
            var aim = new Vec3(0.0, 700000.0, 0.0);
            Vec3 jump;
            True("перехват найден", Rendezvous.Intercept(r0, v0, aim, 600.0, KerbinMu, out jump));
            Vec3 arrived, arrivedSpeed;
            Conic.Propagate(r0, v0 + jump, KerbinMu, 600.0, out arrived, out arrivedSpeed);
            Near("перехват приходит в точку, м", (arrived - aim).Length, 0.0, 1.0);

            // Подход: с 5 км - 20 м/с, 250 с; с 600 м - 5 м/с, 120 с; с 60 м - 1 м/с, 60 с;
            // с 25 км у периода 1 874,8 с - не дольше 0,4 периода.
            Near("подход с 5 км, с", Rendezvous.ApproachFlight(5000.0, 1874.8), 250.0, 1e-9);
            Near("подход с 600 м, с", Rendezvous.ApproachFlight(600.0, 1874.8), 120.0, 1e-9);
            Near("подход с 60 м, с", Rendezvous.ApproachFlight(60.0, 1874.8), 60.0, 1e-9);
            Near("подход с 25 км - не дольше 0,4 периода, с", Rendezvous.ApproachFlight(25000.0, 1874.8),
                0.4 * 1874.8, 1e-9);

            Near("орбита ожидания - на 10 % ниже, м", Rendezvous.PhasingRadius(1000000.0, 680000.0), 900000.0, 1e-6);
            Near("ниже нельзя - на 10 % выше, м", Rendezvous.PhasingRadius(700000.0, 680000.0), 770000.0, 1e-6);

            // Сближение целиком, импульсами - шаг за шагом по Rendezvous.Next.
            Chase("с 680 км к 760 км под 2°", 680000.0, 760000.0, 2.0, 120.0, 400.0);
            Chase("на той же орбите, 40° впереди", 700000.0, 700000.0, 0.0, 40.0, 300.0);
            Chase("в 5 км впереди", 700000.0, 700000.0, 0.0, 5000.0 / 700000.0 * 180.0 / Math.PI, 50.0);

            CheckRendezvousSurface();
        }

        /// <summary>
        /// Авария автора у Минмуса (2026-11-03): аппарат на 20 км под 11° к цели на 6,6 км.
        /// Плоскости шли рядом, и первым этапом выходила поправка по Ламберту 164 м/с с
        /// перицентром на 51 км под поверхностью. Плоскость, переход и уравнивание: поворот
        /// 2·147·sin(11,35°/2) = 29 м/с и по 8 м/с на переход между 81 и 66,6 км.
        /// </summary>
        private static void CheckRendezvousSurface()
        {
            Console.WriteLine("Сближение: не под поверхность:");
            const double mu = 1.7658e9, radius = 60000.0, lowest = radius + 6000.0 + 5000.0;
            var target = new KeplerOrbit
            {
                Mu = mu, SemiMajorAxis = 66619.375, Eccentricity = 0.0016554347, Inclination = 0.00072, Lan = 1.00026,
                ArgumentOfPeriapsis = 0.99945, MeanAnomalyAtEpoch = 4.1303581182, Epoch = 1.0004959,
            };
            var vessel = new KeplerOrbit
            {
                Mu = mu, SemiMajorAxis = 81950.59, Eccentricity = 0.0164256434, Inclination = 11.35273387, Lan = 46.04183386,
                ArgumentOfPeriapsis = 350.48297355, MeanAnomalyAtEpoch = 6.1723748, Epoch = 12852819.44,
            };

            // Те самые два момента аварий и ещё три на том же витке: поправка там выходила
            // и 33 м/с с перицентром на 1,9 км, и 17 м/с с перицентром на 1 км.
            foreach (double start in new[] { 12852834.0, 12852952.0, 12853300.0, 12854000.0, 12855000.0 })
            {
                List<RendezvousPlan> stages = Rendezvous.Stages(vessel.StateAt, target.StateAt, mu, start, lowest,
                    Rendezvous.DefaultStandoff, 12);
                double lowestPath = double.MaxValue;
                double total = 0.0;
                OrbitState current = vessel.StateAt;
                foreach (RendezvousPlan stage in stages)
                {
                    if (stage.Step == RendezvousStep.Done || stage.Step == RendezvousStep.Failed)
                    {
                        break;
                    }
                    Vec3 r, v;
                    current(stage.Node.Time, out r, out v);
                    Vec3 after = v + stage.Node.DeltaV;
                    double epoch = stage.Node.Time;
                    lowestPath = Math.Min(lowestPath, OrbitShape.Of(r, after, mu, epoch).Periapsis);
                    total += stage.Node.DeltaV.Length;
                    current = (double t, out Vec3 p, out Vec3 q) => Conic.Propagate(r, after, mu, t - epoch, out p, out q);
                }
                string title = string.Format("старт через {0:0} с", start - 12852834.0);
                Same(title + ": первый этап - плоскость", stages[0].Step, RendezvousStep.Plane);
                Same(title + ": сближение кончается", stages[stages.Count - 1].Step, RendezvousStep.Done);
                True(string.Format("{0}: путь не ниже {1:0.0} км над поверхностью", title, (lowestPath - radius) / 1000.0),
                    lowestPath > radius + 6000.0);
                Near(title + ": всего, м/с", total, 45.0, 3.0);
            }

            // Своя орбита уходит под поверхность, цель далеко: ни поворота, ни перехода.
            var falling = new KeplerOrbit
            {
                Mu = mu, SemiMajorAxis = 70000.0, Eccentricity = 0.3, MeanAnomalyAtEpoch = 3.0, Epoch = 12852834.0,
            };
            RendezvousPlan plan = Rendezvous.Next(falling.StateAt, target.StateAt, mu, 12852834.0, lowest,
                Rendezvous.DefaultStandoff);
            Same("падаем: узла нет", plan.Step, RendezvousStep.Failed);
            Same("падаем: причина", plan.Trouble, PlanTrouble.BelowSurface);

            // Настоящий перехват поправка чинит, как раньше: переход у Кербина с разгоном на
            // 5 % сильнее промахивается на километры, а поправка дешёвая.
            OrbitState low = Circle(680000.0, 0.0, 0.0);
            OrbitState high = Circle(760000.0, 2.0, 0.0);
            RendezvousPlan transfer = Rendezvous.Next(low, high, KerbinMu, 0.0, 670000.0, Rendezvous.DefaultStandoff);
            Same("перехват: сначала переход", transfer.Step, RendezvousStep.Transfer);
            Vec3 r0, v0;
            low(transfer.Node.Time, out r0, out v0);
            Vec3 off = v0 + transfer.Node.DeltaV * 1.05;
            double burned = transfer.Node.Time;
            OrbitState missed = (double t, out Vec3 p, out Vec3 q) => Conic.Propagate(r0, off, KerbinMu, t - burned, out p, out q);
            RendezvousPlan fix = Rendezvous.Next(missed, high, KerbinMu, burned + 1.0, 670000.0, Rendezvous.DefaultStandoff);
            Same("перехват: разгон с ошибкой - поправка", fix.Step, RendezvousStep.Correct);
            True(string.Format("перехват: поправка дешёвая, {0:0.0} м/с", fix.Node.DeltaV.Length), fix.Node.DeltaV.Length < 10.0);

            CheckRendezvousLowOrbit();
            CheckRendezvousSizes();
            CheckRendezvousSooner();
        }

        /// <summary>
        /// Не ждать дни ради дешёвого окна (2026-12-09, Duna: сближение показывало четыре дня ради
        /// пары десятков м/с). Круговые орбиты 680 и 686,8 км в одной плоскости: окно по Гоману
        /// сходится через сутки с лишним. Быстрый план - орбита ожидания: встреча раньше не меньше чем
        /// на 6 часов и дороже не больше чем на 50 м/с.
        /// </summary>
        private static void CheckRendezvousSooner()
        {
            Console.WriteLine("Сближение: быстрее, чем ждать окно:");
            const double lowest = 670000.0;
            OrbitState own = Circle(680000.0, 0.0, 0.0);
            int waited = 0;
            foreach (double phase in new[] { 0.3, 1.0, 1.6, 2.0, 2.6, 3.2, 4.0, 4.8, 5.6 })
            {
                OrbitState other = Circle(686800.0, phase, 0.0);
                double slowCost = 0.0, slowMeet = 0.0, fastCost = 0.0, fastMeet = 0.0;
                List<RendezvousPlan> slow = Rendezvous.Stages(own, other, KerbinMu, 0.0, lowest,
                    Rendezvous.DefaultStandoff, 12, 0.0, double.NaN, false);
                List<RendezvousPlan> fast = Rendezvous.Stages(own, other, KerbinMu, 0.0, lowest,
                    Rendezvous.DefaultStandoff, 12);
                string title = string.Format("фаза цели {0:0.0} рад", phase);
                Same(title + ": обычный план кончается", slow[slow.Count - 1].Step, RendezvousStep.Done);
                Same(title + ": быстрый план кончается", fast[fast.Count - 1].Step, RendezvousStep.Done);
                for (int i = 0; i < slow.Count - 1; i++)
                {
                    slowCost += slow[i].Node.DeltaV.Length;
                    slowMeet = slow[i].Node.Time;
                }
                for (int i = 0; i < fast.Count - 1; i++)
                {
                    fastCost += fast[i].Node.DeltaV.Length;
                    fastMeet = fast[i].Node.Time;
                }
                Console.WriteLine(string.Format("  {0}: обычный {1:0.0} м/с, встреча через {2:0.0} ч; быстрый {3:0.0} м/с, через {4:0.0} ч",
                    title, slowCost, slowMeet / 3600.0, fastCost, fastMeet / 3600.0));
                True(title + ": быстрый не дороже обычного больше чем на 50 м/с", fastCost <= slowCost + Rendezvous.SoonerBudget + 0.5);
                True(title + ": быстрый не позже обычного", fastMeet <= slowMeet + 1.0);
                if (slowMeet - fastMeet >= Rendezvous.SoonerGain)
                {
                    waited++;
                    Same(title + ": начинается с орбиты ожидания", fast[0].Step, RendezvousStep.Phasing);
                }
                else
                {
                    Near(title + ": выигрыша нет - план тот же, м/с", fastCost, slowCost, 0.01);
                }
            }
            True("хотя бы одна фаза дала выигрыш", waited >= 1);
        }

        /// <summary>
        /// Авария автора у Минмуса (2026-11-15, сохранение 15:56): SH-Lander-Min к станции
        /// Space-Hotel-20. Подход с 9,6 км на 21 м/с с остатком исполнителя прошёл в 28 м от центра
        /// масс станции вместо 50; это не меньше половины подхода, и до 2026-11-15 следующим шагом
        /// было уравнивание 20,9 м/с в этой точке - удар. По сохранению самая далёкая деталь
        /// станции - в 43,0 м от её центра масс, у посадочного - в 12,2 м.
        /// </summary>
        private static void CheckRendezvousSizes()
        {
            Console.WriteLine("Сближение: размеры аппаратов:");
            const double mu = 1.7658e9, lowest = 60000.0 + 5725.0 + 5000.0, standoff = 50.0, start = 16454395.0;
            const double clearance = 43.0 + 12.2 + 2.0;
            var station = new KeplerOrbit
            {
                Mu = mu, SemiMajorAxis = 77009.858079237165, Eccentricity = 0.032196745875326012,
                Inclination = 12.269042144085644, Lan = 45.855992580748534, ArgumentOfPeriapsis = 65.425791589515626,
                MeanAnomalyAtEpoch = 2.8782769140151987, Epoch = 16437378.238633484,
            };
            var lander = new KeplerOrbit
            {
                Mu = mu, SemiMajorAxis = 75901.045705120763, Eccentricity = 0.0013046687379597466,
                Inclination = 19.143590548154048, Lan = 55.924841024798695, ArgumentOfPeriapsis = 107.83445837921691,
                MeanAnomalyAtEpoch = 3.2018292028579647, Epoch = 16454328.21891314,
            };

            // Начало - как в журнале: 46 785 м, поворот 19,6 м/с через 678 с.
            List<RendezvousPlan> stages = Rendezvous.Stages(lander.StateAt, station.StateAt, mu, start, lowest, standoff, 12,
                clearance);
            Same("план: первый этап - плоскость", stages[0].Step, RendezvousStep.Plane);
            Near("план: плоскость, м/с", stages[0].Node.DeltaV.Length, 19.6, 0.05);
            Near("план: плоскость через, с", stages[0].Node.Time - start, 678.0, 1.0);
            Same("план: второй - переход", stages[1].Step, RendezvousStep.Transfer);
            Same("план: кончается", stages[stages.Count - 1].Step, RendezvousStep.Done);
            RendezvousPlan match = stages[stages.Count - 2];
            Same("план: перед концом - уравнять", match.Step, RendezvousStep.Match);
            Near("план: уравнять в 57 + 50 м от центра масс, м", match.Miss, clearance + standoff, 1.0);

            // Путь из журнала: после перехода подход за 481 с к точке в 28 м от центра масс.
            OrbitState current = lander.StateAt;
            RendezvousPlan transfer = stages[1];
            foreach (RendezvousPlan stage in new[] { stages[0], stages[1] })
            {
                current = Burned(current, stage.Node.Time, stage.Node.DeltaV, mu);
            }
            double t0 = transfer.Node.Time + 34.0, flight = 481.0;
            Vec3 r, v, rt, vt, rt0, vt0;
            current(t0, out r, out v);
            station.StateAt(t0, out rt0, out vt0);
            Vec3 away = (r - rt0) / (r - rt0).Length;
            station.StateAt(t0 + flight, out rt, out vt);
            Vec3 offset = away * 28.0, v1 = new Vec3(), v2;
            for (int pass = 0; pass < 3; pass++)
            {
                Lambert.Solve(r, rt + offset, flight, mu, Vec3.Cross(r, v), out v1, out v2);
                Vec3 m = (v2 - vt) / (v2 - vt).Length;
                Vec3 across = away - m * Vec3.Dot(away, m);
                offset = across / across.Length * 28.0;
            }
            OrbitState fast = Burned(current, t0, v1 - v, mu);
            double miss;
            double meet = Rendezvous.ClosestApproach(fast, station.StateAt, t0, t0 + 2000.0, out miss);
            Near("журнал: сближение, м", miss, 28.0, 0.5);
            Near("журнал: через, с", meet - t0, 481.0, 2.0);

            RendezvousPlan fix = Rendezvous.Next(fast, station.StateAt, mu, t0 + 1.0, lowest, standoff, clearance);
            Same("28 м: не уравнивать, а поправить курс", fix.Step, RendezvousStep.Correct);
            Near("28 м: поправка за 2 минуты до встречи, с", meet - fix.Node.Time, Rendezvous.CorrectLead, 1.0);
            True(string.Format("28 м: поправка дешёвая, {0:0.00} м/с", fix.Node.DeltaV.Length), fix.Node.DeltaV.Length < 1.0);
            OrbitState fixedPath = Burned(fast, fix.Node.Time, fix.Node.DeltaV, mu);
            RendezvousPlan brake = Rendezvous.Next(fixedPath, station.StateAt, mu, fix.Node.Time + 1.0, lowest, standoff,
                clearance);
            Same("после поправки: уравнять", brake.Step, RendezvousStep.Match);
            Near("после поправки: в 107 м от центра масс, м", brake.Miss, clearance + standoff, 1.0);

            // Ошибка исполнителя 0,1 м/с у каждого узла в случайную сторону: 200 полётов от начала.
            var random = new Random(15);
            int closer = 0, ended = 0;
            double nearest = double.MaxValue, endLow = double.MaxValue, endHigh = 0.0;
            for (int run = 0; run < 200; run++)
            {
                OrbitState path = lander.StateAt;
                double at = start;
                for (int k = 0; k < 24; k++)
                {
                    RendezvousPlan plan = Rendezvous.Next(path, station.StateAt, mu, at, lowest, standoff, clearance);
                    if (plan.Step == RendezvousStep.Done)
                    {
                        double end = Separation(path, station.StateAt, at);
                        endLow = Math.Min(endLow, end);
                        endHigh = Math.Max(endHigh, end);
                        ended++;
                        break;
                    }
                    if (plan.Step == RendezvousStep.Failed)
                    {
                        break;
                    }
                    if (Separation(path, station.StateAt, at) < Rendezvous.CloseRange && plan.Node.Time > at)
                    {
                        double gone;
                        Rendezvous.ClosestApproach(path, station.StateAt, at, plan.Node.Time, out gone);
                        nearest = Math.Min(nearest, gone);
                        if (gone < clearance + Rendezvous.TooCloseShare * standoff)
                        {
                            closer++;
                        }
                    }
                    path = Burned(path, plan.Node.Time, plan.Node.DeltaV + RandomMiss(random, 0.1), mu);
                    at = plan.Node.Time + 1.0;
                }
            }
            Same("200 полётов с ошибкой: все кончились", ended, 200);
            Same(string.Format("200 полётов с ошибкой: ближе 82 м к центру масс - ни разу, ближе всех {0:0.0} м", nearest),
                closer, 0);
            True(string.Format("200 полётов с ошибкой: конец от {0:0.0} до {1:0.0} м, в 82–132 м", endLow, endHigh),
                endLow >= clearance + Rendezvous.TooCloseShare * standoff && endHigh <= clearance + Rendezvous.FinishShare * standoff);

            // Последний шаг: стоим в 107 м сбоку от станции, до ближайшей её детали 93 м.
            double parkedAt = 16469000.0;
            Vec3 rs, vs;
            station.StateAt(parkedAt, out rs, out vs);
            Vec3 side = Vec3.Cross(rs, vs);
            side = side / side.Length;
            Vec3 parked = rs + side * 107.0;
            OrbitState still = (double t, out Vec3 p, out Vec3 q) => Conic.Propagate(parked, vs, mu, t - parkedAt, out p, out q);
            const double shift = 107.0 - 93.0;
            RendezvousPlan final = Rendezvous.Next(still, station.StateAt, mu, parkedAt, lowest, standoff, clearance, 93.0);
            Same("зазор 93 м: последний шаг", final.Step, RendezvousStep.Final);
            Near("зазор 93 м: через 30 с, с", final.Node.Time - parkedAt, Rendezvous.CloseLead, 1e-6);
            Near("зазор 93 м: 43 м за минуту, м/с", final.Node.DeltaV.Length, 43.0 / 60.0, 0.05);
            OrbitState going = Burned(still, final.Node.Time, final.Node.DeltaV, mu);
            double after = final.Node.Time + 1.0;
            RendezvousPlan stop = Rendezvous.Next(going, station.StateAt, mu, after, lowest, standoff, clearance,
                Separation(going, station.StateAt, after) - shift);
            Same("идём к станции: уравнять", stop.Step, RendezvousStep.Match);
            Near("идём к станции: когда до центра 14 + 50 м, м", Separation(going, station.StateAt, stop.Node.Time), shift + standoff, 0.1);
            OrbitState stopped = Burned(going, stop.Node.Time, stop.Node.DeltaV, mu);
            double then = stop.Node.Time + 1.0;
            RendezvousPlan done = Rendezvous.Next(stopped, station.StateAt, mu, then, lowest, standoff, clearance,
                Separation(stopped, station.StateAt, then) - shift);
            Same("встали: конец", done.Step, RendezvousStep.Done);
            Near("встали: до ближайшей детали, м", Separation(stopped, station.StateAt, then) - shift, standoff, 1.0);

            // Тот же план наперёд: последний шаг, уравнять, конец - около 1,4 м/с.
            List<RendezvousPlan> ahead = Rendezvous.Stages(still, station.StateAt, mu, parkedAt, lowest, standoff, 6, clearance, 93.0);
            Same("план от 107 м: этапов", ahead.Count, 3);
            Same("план от 107 м: первый - последний шаг", ahead[0].Step, RendezvousStep.Final);
            Same("план от 107 м: второй - уравнять", ahead[1].Step, RendezvousStep.Match);
            Near("план от 107 м: всего, м/с", ahead[0].Node.DeltaV.Length + ahead[1].Node.DeltaV.Length, 1.4, 0.1);

            // С торца станции зазор уже 50 м - ближе не идём; без деталей в сцене - конец по шару.
            Same("зазор 50 м: конец", Rendezvous.Next(still, station.StateAt, mu, parkedAt, lowest, standoff, clearance, 50.0).Step,
                RendezvousStep.Done);
            Same("деталей не видно: конец", Rendezvous.Next(still, station.StateAt, mu, parkedAt, lowest, standoff, clearance).Step,
                RendezvousStep.Done);

            // Быстрее 2 м/с - сначала уравнять, а не последний шаг.
            Vec3 drift = vs + side * -3.0;
            OrbitState rushing = (double t, out Vec3 p, out Vec3 q) => Conic.Propagate(parked, drift, mu, t - parkedAt, out p, out q);
            Same("3 м/с в зазоре 93 м: уравнять", Rendezvous.Next(rushing, station.StateAt, mu, parkedAt, lowest, standoff, clearance,
                93.0).Step, RendezvousStep.Match);
        }

        /// <summary>Путь после импульса <paramref name="deltaV"/> в момент <paramref name="epoch"/>.</summary>
        private static OrbitState Burned(OrbitState path, double epoch, Vec3 deltaV, double mu)
        {
            Vec3 r, v;
            path(epoch, out r, out v);
            Vec3 after = v + deltaV;
            return (double t, out Vec3 p, out Vec3 q) => Conic.Propagate(r, after, mu, t - epoch, out p, out q);
        }

        private static double Separation(OrbitState a, OrbitState b, double time)
        {
            Vec3 ra, va, rb, vb;
            a(time, out ra, out va);
            b(time, out rb, out vb);
            return (ra - rb).Length;
        }

        /// <summary>Ошибка величиной <paramref name="size"/> в случайную сторону.</summary>
        private static Vec3 RandomMiss(Random random, double size)
        {
            while (true)
            {
                var d = new Vec3(random.NextDouble() * 2.0 - 1.0, random.NextDouble() * 2.0 - 1.0, random.NextDouble() * 2.0 - 1.0);
                double length = d.Length;
                if (length <= 1.0 && length > 1e-3)
                {
                    return d * (size / length);
                }
            }
        }

        /// <summary>
        /// Ложный отказ у автора (2026-11-03, сохранение 22:27): аппарат 80,8×106 км в 3,8–4,1 км от
        /// «Модуль W8E4D» на 78×82 км, относительная скорость 55 м/с. Обычный полёт подхода
        /// давал перицентр 70,6 км при границе 71,2 км, а пробовался только полёт короче, и он хуже.
        /// </summary>
        private static void CheckRendezvousLowOrbit()
        {
            Console.WriteLine("Сближение: подход у низкой орбиты:");
            const double radius = 600000.0, lowest = radius + 70000.0 + 5000.0, standoff = 20.0, shot = 13302371.825960421;
            var target = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = 680018.95045956993, Eccentricity = 0.0029396456233742093,
                Inclination = 0.011200655022842686, Lan = 312.2623717150766, ArgumentOfPeriapsis = 53.047330427819425,
                MeanAnomalyAtEpoch = 4.2268574144098343, Epoch = 13302300.145966042,
            };
            var vessel = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = 693431.90362070082, Eccentricity = 0.018183785866793915,
                Inclination = 1.3091779422234562, Lan = 65.56385970524309, ArgumentOfPeriapsis = 189.9557688725998,
                MeanAnomalyAtEpoch = 0.67850362235326644, Epoch = 13302551.625960421,
            };
            double floor = target.SemiMajorAxis * (1.0 - target.Eccentricity) * (1.0 - Rendezvous.FloorSlack);

            // Те самые нажатия из журнала: 3838, 3968 и 4028 м.
            foreach (double now in new[] { shot - 9.8, shot - 7.4, shot - 6.3 })
            {
                Vec3 rv, vv, rt, vt;
                vessel.StateAt(now, out rv, out vv);
                target.StateAt(now, out rt, out vt);
                double distance = (rt - rv).Length;
                string title = string.Format("{0:0} м", distance);
                double usual = Rendezvous.ApproachFlight(distance, vessel.Period);

                // Обычный полёт и правда уводит ниже границы, иначе проверка ни о чём.
                Vec3 start, speed, aim, ignored, dv;
                vessel.StateAt(now + Rendezvous.CloseLead, out start, out speed);
                target.StateAt(now + Rendezvous.CloseLead + usual, out aim, out ignored);
                True(title + ": есть обычный перехват", Rendezvous.Intercept(start, speed, aim, usual, KerbinMu, out dv));
                True(title + ": обычный полёт ниже границы",
                    OrbitShape.Of(start, speed + dv, KerbinMu, now).Periapsis < floor);

                RendezvousPlan plan = Rendezvous.Next(vessel.StateAt, target.StateAt, KerbinMu, now, lowest, standoff);
                Same(title + ": подход, а не отказ", plan.Step, RendezvousStep.Close);
                Near(title + ": полёт дольше обычного на четверть, с", plan.Meet - plan.Node.Time, usual * 1.25, 1e-6);

                List<RendezvousPlan> stages = Rendezvous.Stages(vessel.StateAt, target.StateAt, KerbinMu, now, lowest, standoff, 12);
                double lowestPath = double.MaxValue;
                double total = 0.0;
                OrbitState current = vessel.StateAt;
                foreach (RendezvousPlan stage in stages)
                {
                    if (stage.Step == RendezvousStep.Done || stage.Step == RendezvousStep.Failed)
                    {
                        break;
                    }
                    Vec3 r, v;
                    current(stage.Node.Time, out r, out v);
                    Vec3 after = v + stage.Node.DeltaV;
                    double epoch = stage.Node.Time;
                    lowestPath = Math.Min(lowestPath, OrbitShape.Of(r, after, KerbinMu, epoch).Periapsis);
                    total += stage.Node.DeltaV.Length;
                    current = (double t, out Vec3 p, out Vec3 q) => Conic.Propagate(r, after, KerbinMu, t - epoch, out p, out q);
                }
                Same(title + ": сближение кончается", stages[stages.Count - 1].Step, RendezvousStep.Done);
                True(string.Format("{0}: перицентр не ниже границы: {1:0.0} км", title, (lowestPath - radius) / 1000.0), lowestPath >= floor);
                Near(title + ": всего, м/с", total, 97.0, 2.0);
            }

            // Обычный полёт проходит - он и остаётся: те же 73,8 м/с на 511 м, что в журнале.
            RendezvousPlan near = Rendezvous.Next(vessel.StateAt, target.StateAt, KerbinMu, shot - 68.9, lowest, standoff);
            Same("511 м: подход", near.Step, RendezvousStep.Close);
            Near("511 м: полёт как обычно, с", near.Meet - near.Node.Time, Rendezvous.ApproachTime, 1e-6);
            Near("511 м: узел как в журнале, м/с", near.Node.DeltaV.Length, 73.8, 0.1);

            // Весь разлёт: прежде 62 отказа из 375.
            int refused = 0;
            for (double now = shot - 75.0; now < shot + 300.0; now += 1.0)
            {
                if (Rendezvous.Next(vessel.StateAt, target.StateAt, KerbinMu, now, lowest, standoff).Step == RendezvousStep.Failed)
                {
                    refused++;
                }
            }
            Same("разлёт 375 с: отказов нет", refused, 0);

            // Сам ниже границы: тут отказ настоящий, какой полёт ни возьми.
            RendezvousPlan below = Rendezvous.Next(Circle(669000.0, 0.0, 0.0), Circle(680000.0, 0.01, 0.0), KerbinMu, 0.0, lowest, standoff);
            Same("ниже границы рядом с целью: узла нет", below.Step, RendezvousStep.Failed);
            Same("ниже границы рядом с целью: причина", below.Trouble, PlanTrouble.BelowSurface);
        }

        private static void CheckDocking()
        {
            Console.WriteLine("Стыковка:");

            // Ось узла цели - +Z. Двигатели ориентации 1 м/с², торможение профиля 0,1 м/с² (2026-12-08): на оси в 20 м -
            // подход 1 м/с (предел), в 2 м - 0,56, в 1 м - 0,33, последние 0,5 м - 0,1; было 0,1 + 0,05 на метр - 0,2 и 0,15 м/с.
            var facing = new Vec3(0.0, 0.0, 1.0);
            DockingStage stage;
            double axial, lateral;
            Vec3 want = Docking.Desired(new Vec3(0.0, 0.0, 20.0), facing, 10.0, 6.0, 1.0, out stage, out axial, out lateral);
            Same("на оси в 20 м - подход", stage, DockingStage.Approach);
            Near("подход в 20 м - 1 м/с к узлу, м/с", want.Z, -1.0, 1e-9);
            want = Docking.Desired(new Vec3(0.0, 0.0, 1.0), facing, 10.0, 6.0, 1.0, out stage, out axial, out lateral);
            Near("подход в 1 м - 0,33 м/с (было 0,15), м/с", want.Z, -Math.Sqrt(0.11), 1e-9);
            Near("подход в 2 м - 0,56 м/с (было 0,2), м/с", Docking.ApproachSpeed(2.0, 1.0), Math.Sqrt(0.31), 1e-9);
            Near("подход в 0,3 м - скорость касания 0,1 м/с", Docking.ApproachSpeed(0.3, 1.0), 0.1, 1e-9);
            Near("подход в 6 м - уже 1 м/с (было 0,4), м/с", Docking.ApproachSpeed(6.0, 1.0), 1.0, 1e-9);
            Near("сильные 12 м/с²: торможение то же 0,1 - в 1 м до узла 0,33 м/с", Docking.ApproachSpeed(1.0, 12.0), Math.Sqrt(0.11), 1e-9);
            Near("слабые 0,05 м/с²: торможение 0,025 - в 10 м 0,70 м/с, почти как прежний профиль под них", Docking.ApproachSpeed(10.0, 0.05), Math.Sqrt(0.485), 1e-9);
            Near("у самой оси - 0,5 м/с на метр: в 0,1 м 0,05 м/с", Docking.Toward(0.1, 1.0, 1.0), 0.05, 1e-9);
            Near("в 1 м от оси - 0,45 м/с (было 0,2)", Docking.Toward(1.0, 1.0, 1.0), Math.Sqrt(0.2), 1e-9);

            // Перед узлом в 15 м и в 3 м сбоку - к оси (√(2·0,1·3) = 0,77) и к 10 м (√(2·0,1·5) = 1): вместе не быстрее 1 м/с.
            want = Docking.Desired(new Vec3(3.0, 0.0, 15.0), facing, 10.0, 6.0, 1.0, out stage, out axial, out lateral);
            Same("перед узлом сбоку - выход на ось", stage, DockingStage.Align);
            Near("выход на ось - к оси, м/с", want.X, -Math.Sqrt(0.6) / Math.Sqrt(1.6), 1e-9);
            Near("выход на ось - к 10 м, м/с", want.Z, -1.0 / Math.Sqrt(1.6), 1e-9);
            Near("выход на ось - вместе 1 м/с, м/с", want.Length, 1.0, 1e-9);
            want = Docking.Desired(new Vec3(10.0, 0.0, 30.0), facing, 10.0, 6.0, 1.0, out stage, out axial, out lateral);
            Near("далеко наискось - вместе 1 м/с, м/с", want.Length, 1.0, 1e-9);
            Near("далеко наискось - к оси и к узлу поровну, м/с", want.X, want.Z, 1e-9);

            // За плоскостью узла: ближе габарита - вбок, дальше - вперёд.
            want = Docking.Desired(new Vec3(2.0, 0.0, -5.0), facing, 10.0, 6.0, 1.0, out stage, out axial, out lateral);
            Same("за узлом у оси - отход вбок", stage, DockingStage.Back);
            Near("отход вбок - 1 м/с от оси, м/с", want.X, 1.0, 1e-9);
            want = Docking.Desired(new Vec3(7.0, 0.0, -5.0), facing, 10.0, 6.0, 1.0, out stage, out axial, out lateral);
            Same("за узлом за габаритом - обход вперёд", stage, DockingStage.Around);
            Near("обход - 1 м/с вперёд, м/с", want.Z, 1.0, 1e-9);

            // Назад без нужды не отходит: в 4 м перед узлом - только до 5 м (√(2·0,1·1) = 0,45),
            // в 7 м - выравнивается на месте; за габаритом в 3 м перед узлом - ещё обход
            // вперёд, поперёк оси идти вдоль самой цели нельзя.
            want = Docking.Desired(new Vec3(1.0, 0.0, 4.0), facing, 10.0, 6.0, 1.0, out stage, out axial, out lateral);
            Same("в 4 м перед узлом сбоку - выход на ось", stage, DockingStage.Align);
            Near("в 4 м - отход только до 5 м, м/с", want.Z, Math.Sqrt(0.2), 1e-9);
            want = Docking.Desired(new Vec3(2.0, 0.0, 7.0), facing, 10.0, 6.0, 1.0, out stage, out axial, out lateral);
            Near("в 7 м - на ось на месте, м/с", want.Z, 0.0, 1e-12);
            want = Docking.Desired(new Vec3(9.0, 0.0, 3.0), facing, 10.0, 6.0, 1.0, out stage, out axial, out lateral);
            Same("за габаритом в 3 м перед узлом - ещё обход", stage, DockingStage.Around);

            // Стыковка целиком: двигатели ориентации дают 0,2 м/с² по каждой оси.
            // Из-за узла (8 м позади, 3 м сбоку, габарит цели 6 м) - отход, обход, выход
            // на ось и подход; в габарит за узлом, выйдя, не возвращается. Из 50 м перед
            // узлом в 5 м сбоку - на ось по пути к узлу, ни разу не отходя от него.
            Dock("из-за узла", new Vec3(3.0, 0.0, -8.0), "Back Around Align Approach");
            Dock("из 50 м перед узлом", new Vec3(5.0, 0.0, 50.0), "Align Approach");
            // С 1 м/с тормозить дольше: у слабых двигателей (0,05 м/с², как подход на 1 м/с и рассчитан) тоже без удара.
            Dock("из-за узла, слабые двигатели", new Vec3(3.0, 0.0, -8.0), "Back Around Align Approach", 0.05);
            Dock("из 50 м перед узлом, слабые двигатели", new Vec3(5.0, 0.0, 50.0), "Align Approach", 0.05);

            // Ошибка крена (2026-11-02): вокруг носа - настоящая, со знаком поворота игры
            // (AngleAxis(+90°, up) ведёт forward к right, это формула Родрига без поправок).
            var nose = new Vec3(0.0, 1.0, 0.0);
            var back = new Vec3(0.0, 0.0, 1.0);
            Near("крен: тот же поворот - ноль, °", Docking.RollError(nose, back, nose, back), 0.0, 1e-9);
            Near("крен: довёрнут на +30°", Docking.RollError(nose, Turned(back, nose, 30.0), nose, back), 30.0, 1e-9);
            Near("крен: довёрнут на −30°", Docking.RollError(nose, Turned(back, nose, -30.0), nose, back), -30.0, 1e-9);
            // Разворот носа крена не даёт - ни по тангажу, ни по рысканию, ни между ними,
            // где эйлеров угол игры показывает 45° при 90° и 86° при 150°.
            foreach (double along in new[] { 0.0, 45.0, 20.0, 90.0 })
            {
                foreach (double angle in new[] { 30.0, 90.0, 150.0, 179.0 })
                {
                    Vec3 axis = Turned(new Vec3(1.0, 0.0, 0.0), nose, along);
                    Vec3 wantUp = Turned(nose, axis, angle);
                    Vec3 wantBack = Turned(back, axis, angle);
                    Near(string.Format("крен: разворот на {0:0}° вокруг оси в {1:0}° от тангажа - ноль", angle, along),
                        Docking.RollError(nose, back, wantUp, wantBack), 0.0, 1e-6);
                    Near(string.Format("крен: тот же разворот и −20° вокруг нужного носа - 20°, {0:0}° в {1:0}°", angle, along),
                        Docking.RollError(nose, back, wantUp, Turned(wantBack, wantUp, -20.0)), 20.0, 1e-6);
                }
            }
            Near("крен: нос строго обратно - ноль, не NaN",
                Docking.RollError(nose, back, new Vec3(0.0, -1.0, 0.0), back), 0.0, 1e-9);

            CheckDockingSpin();
            CheckDockingRcs();
        }

        /// <summary>
        /// Захват клешнёй (2027-01-01) - стыковка к «узлу» под поверхностью цели: откуда подходить и что на подходе
        /// игра захватит. Её условия (<c>ModuleGrappleNode</c>): поверхность ближе 0,1 м по оси клешни, нормаль не дальше
        /// 43° от оси (косинус 0,733), относительная скорость меньше 1 м/с.
        /// </summary>
        private static void CheckGrab()
        {
            Console.WriteLine("Захват объекта:");

            var back = new Vec3(0.0, 0.0, 1.0);
            var side = new Vec3(1.0, 0.0, 0.0);
            Near("поверхность прямо - подход по лучу к центру масс", (Grab.Facing(back, back) - back).Length, 0.0, 1e-9);
            Near("поверхность в 20° от луча - тоже по лучу", (Grab.Facing(back, Turned(back, side, 20.0)) - back).Length, 0.0, 1e-9);
            Vec3 slant = Turned(back, side, 45.0);
            Near("поверхность в 45° - по нормали: по лучу клешня не захватила бы", (Grab.Facing(back, slant) - slant).Length, 0.0, 1e-9);
            Vec3 along = Turned(back, side, 80.0);
            Near("бок бака, увиденный под 80° - по нормали", (Grab.Facing(back, along) - along).Length, 0.0, 1e-9);
            Near("нормаль смотрит от нас (пластина с изнанки) - по лучу",
                (Grab.Facing(back, Turned(back, side, 180.0)) - back).Length, 0.0, 1e-9);
            True("предел прицела с допуском оси 3° - внутри 43° игры",
                Math.Cos((Grab.AimLimit + 3.0) * Math.PI / 180.0) > 0.733);

            Near("до поверхности: «узел» лежит на 0,3 м под ней", Grab.ToSurface(5.3), 5.0, 1e-9);
            Near("до поверхности: у самой неё - ноль, не меньше", Grab.ToSurface(0.1), 0.0, 1e-9);
            // Игра захватывает, когда до поверхности 0,1 м, то есть «узел» ещё в 0,4 м: это уже участок касания.
            Near("скорость в миг захвата - скорость касания, м/с", Docking.ApproachSpeed(Grab.Depth + 0.1, 1.0), 0.1, 1e-9);
            Near("поверхность на 0,3 м дальше прицела - клешня всё ещё идёт вперёд, м/с",
                Docking.ApproachSpeed(0.0, 1.0), 0.1, 1e-9);
            DockingStage stage;
            double axial, lateral;
            Docking.Desired(new Vec3(0.1, 0.0, -0.2), back, 10.0, 20.0, 1.0, out stage, out axial, out lateral);
            Same("прошли «узел» на 0,2 м - всё ещё подход, а не отход", stage, DockingStage.Approach);

            // Астероид: габарит 20 м от оси, подход сбоку и издалека - на ось и по ней, в поверхность сбоку не идёт.
            Docking.Desired(new Vec3(8.0, 0.0, 60.0), back, 10.0, 20.0, 1.0, out stage, out axial, out lateral);
            Same("астероид: перед точкой в 60 м - выход на ось", stage, DockingStage.Align);
        }

        /// <summary>
        /// Разбор 2026-11-04, «Дюна-down-up-module-v2» у «Дюнолета». Журнал: «вращение вокруг носа до 328.0°/с», в конце 66,9 м
        /// поперёк оси и 0,86 м/с; автор: кончилось монотопливо, вращение остановил вручную. Прежний закон на настоящих
        /// формулах SAS (<see cref="SasModel"/>) это повторяет, регулятор домена на том же аппарате - нет. Модель 2026-11-02 в
        /// этих проверках показывала, что вращение гаснет: в ней не было сброса регулятора при вращении быстрее 0,1 рад/с.
        /// </summary>
        private static void CheckDockingSpin()
        {
            DockShip dune = DockShip.Dune();

            // Момент для SAS берёт игра, а она считает сопла всех вариантов блока (18 вместо 4): AttitudeHold это поправляет, SAS - нет.
            DockShip gameSees = DockShip.Dune(4.5);

            // Как было: разворот носа не кратчайшим путём (тангаж и рыскание SAS считает порознь) даёт настоящую ошибку
            // крена, а гасить вращение нечем. Вращение - как в журнале, монотопливо кончается меньше чем за минуту.
            foreach (double[] turn in new[]
                     {
                         new[] { 120.0, 0.0 }, new[] { 120.0, 30.0 }, new[] { 120.0, 90.0 },
                         new[] { 150.0, 0.0 }, new[] { 150.0, 30.0 }, new[] { 150.0, 90.0 },
                     })
            {
                DockTurnResult old = DockingModel.Turn(gameSees, true, turn[0], turn[1], 0.0, 0.0, 1.0 / 30.0, 232.0);
                True(string.Format("стыковка на SAS, как было, разворот {0:0}° в {1:0}° от тангажа: разнос до {2:0}°/с, в журнале 328",
                    turn[0], turn[1], old.PeakRoll), old.PeakRoll > 300.0 && old.PeakRoll < 450.0);
                True(string.Format("стыковка на SAS, как было, разворот {0:0}° в {1:0}°: монотопливо кончилось за {2:0} с",
                    turn[0], turn[1], old.FuelOutAt), old.FuelOutAt < 60.0);
            }
            // Порог зависит от кадров: RCS получает ввод раз в кадр. По сохранению на старте было около 60°.
            DockTurnResult slow = DockingModel.Turn(gameSees, true, 60.0, 15.0, 0.0, 0.0, 1.0 / 12.0, 120.0);
            True(string.Format("стыковка на SAS, как было, разворот 60° при 12 кадрах/с: разнос до {0:0}°/с", slow.PeakRoll),
                slow.PeakRoll > 150.0);

            // Теперь: тот же аппарат, те же развороты. Крен в пути только гасится, в конце на месте; топлива - единицы.
            foreach (double turn in new[] { 30.0, 60.0, 90.0, 120.0, 150.0, 175.0 })
            {
                foreach (double along in new[] { 0.0, 15.0, 30.0, 45.0, 90.0, 135.0 })
                {
                    DockAttitude(string.Format("«Дюна», разворот {0:0}° в {1:0}°", turn, along), dune, turn, along, 0.0, 0.0, 1.0 / 30.0, 60.0, 70.0, 15.0);
                }
            }
            DockAttitude("«Дюна», разворот 150° в 30°, 12 кадров/с", dune, 150.0, 30.0, 0.0, 0.0, 1.0 / 12.0, 60.0, 70.0, 15.0);
            DockAttitude("«Дюна», разворот 60° в 15°, 12 кадров/с", dune, 60.0, 15.0, 0.0, 0.0, 1.0 / 12.0, 60.0, 70.0, 15.0);
            DockAttitude("«Дюна», разворот 150° в 30°, 60 кадров/с", dune, 150.0, 30.0, 0.0, 0.0, 1.0 / 60.0, 60.0, 70.0, 15.0);

            // Вращение при старте, как осталось от прежней стыковки или от ступени: гаснет, и крен возвращается.
            DockAttitude("«Дюна», 328°/с при старте", dune, 0.0, 0.0, 328.0, 0.0, 1.0 / 30.0, 60.0, 328.0, 15.0);
            DockAttitude("«Дюна», 20°/с при старте и разворот 150° в 30°", dune, 150.0, 30.0, 20.0, 0.0, 1.0 / 30.0, 60.0, 70.0, 15.0);
            // Посторонний момент вокруг носа - интеграл его держит.
            DockAttitude("«Дюна», посторонний момент 0,05 рад/с²", dune, 0.0, 0.0, 0.0, 0.05, 1.0 / 30.0, 60.0, 5.0, 15.0);

            // Другие аппараты. Без маховиков - только RCS с порогом 5 %; момент завышен, как у блока с вариантами без
            // поправки AttitudeHold; очень лёгкий; большая станция (196 т, как «Дюнолет»), разворот идёт минуты.
            var noWheels = new DockShip { Wheel = new Vec3(), Rcs = dune.Rcs, Inertia = dune.Inertia, Burn = dune.Burn };
            DockAttitude("без маховиков, разворот 150° в 30°", noWheels, 150.0, 30.0, 0.0, 0.0, 1.0 / 30.0, 90.0, 60.0, 30.0);
            DockAttitude("без маховиков, разворот 90° в 45°", noWheels, 90.0, 45.0, 0.0, 0.0, 1.0 / 30.0, 90.0, 60.0, 30.0);
            var overstated = new DockShip { Wheel = dune.Wheel, Rcs = dune.Rcs, Inertia = dune.Inertia, Burn = dune.Burn, Overstate = 4.5 };
            DockAttitude("момент RCS завышен в 4,5 раза, разворот 150° в 30°", overstated, 150.0, 30.0, 0.0, 0.0, 1.0 / 30.0, 90.0, 60.0, 30.0);
            var tiny = new DockShip { Wheel = new Vec3(5.5, 5.5, 5.5), Rcs = new Vec3(3.0, 3.0, 3.0), Inertia = new Vec3(2.0, 0.5, 2.0), Burn = new Vec3(4.0, 4.0, 4.0) };
            DockAttitude("лёгкий, разворот 150° в 30°", tiny, 150.0, 30.0, 0.0, 0.0, 1.0 / 30.0, 30.0, 100.0, 5.0);
            var station = new DockShip { Wheel = new Vec3(30.0, 30.0, 30.0), Rcs = new Vec3(100.0, 100.0, 100.0), Inertia = new Vec3(20000.0, 3000.0, 20000.0), Burn = new Vec3(100.0, 100.0, 100.0) };
            DockAttitude("станция, разворот 150° в 30°", station, 150.0, 30.0, 0.0, 0.0, 1.0 / 30.0, 600.0, 5.0, 300.0);
        }

        /// <summary>Разворот регулятором: стоит, нос и крен на месте; вращение и монотопливо не больше данных.</summary>
        private static void DockAttitude(string title, DockShip ship, double turn, double along, double spin, double push,
            double frame, double seconds, double peak, double fuel)
        {
            DockTurnResult r = DockingModel.Turn(ship, false, turn, along, spin, push, frame, seconds);
            True(string.Format("стыковка, {0}: вращение вокруг носа до {1:0.0}°/с, в конце {2:0.00}", title, r.PeakRoll, r.EndRoll),
                r.PeakRoll <= peak + 1e-9 && r.EndRoll < 1.0);
            True(string.Format("стыковка, {0}: нос от нужного {1:0.00}°, с {2:0} с не дальше 3°", title, r.EndNose, r.Aligned),
                r.EndNose < 1.0 && r.Aligned < seconds * 0.75);
            True(string.Format("стыковка, {0}: крен от нужного {1:0.00}°", title, r.EndRollError), Math.Abs(r.EndRollError) < 2.0);
            True(string.Format("стыковка, {0}: монотопливо {1:0.0} единиц", title, r.FuelUsed), r.FuelUsed <= fuel);
        }

        /// <summary>
        /// Сдвиг с настоящими порогами RCS: ввод по оси меньше 0,05 - ноль, сопло с долей до 0,05 не работает. «Дюна»: 12 блоков
        /// RV-105 из ReStock, в модели блока 18 сопел, работают 4. Прежний расчёт считал все: в журнале «RCS 4.91 м/с²», на деле
        /// 1,09 вдоль оси и 0,55 поперёк. Команды выходили впятеро слабее и не доходили до порога: разницу до 0,17 м/с
        /// никто не гасил, у узла аппарат выпадал из конуса, и стадии гоняли его с одной стороны оси на другую.
        /// </summary>
        private static void CheckDockingRcs()
        {
            Near("тяга RCS: все 216 сопел на 11 т - как в журнале, м/с²", Docking.RcsAuthority(216.0, 11.0), 4.91, 0.01);
            Near("тяга RCS: работающие 48 сопел на 11 т, м/с²", Docking.RcsAuthority(48.0, 11.0), 1.09, 0.01);
            Near("тяга RCS: без массы - ноль", Docking.RcsAuthority(48.0, 0.0), 0.0, 1e-12);
            Near("команда RCS: меньше 2 см/с - ноль", Docking.RcsShare(0.019, 1.09), 0.0, 1e-12);
            Near("команда RCS: 0,5 м/с за 0,5 с при 1,09 м/с²", Docking.RcsShare(0.5, 1.09), 0.917, 0.001);
            Near("команда RCS: в другую сторону - со знаком", Docking.RcsShare(-0.5, 1.09), -0.917, 0.001);
            Near("команда RCS: больше предела - полная", Docking.RcsShare(5.0, 1.09), 1.0, 1e-12);
            Near("команда RCS: 3 см/с при 12 м/с² - выше порога игры", Docking.RcsShare(0.03, 12.0), 0.1, 1e-12);
            Near("команда RCS: двигателей нет - ноль", Docking.RcsShare(1.0, 0.0), 0.0, 1e-12);

            var journal = new Vec3(43.9, 0.0, -33.4);
            var front = new Vec3(5.0, 0.0, 50.0);

            // Как было: не стыкуется. Из журнала - ходит вокруг оси, тратя топливо; из 50 м - стоит в 5 м от узла.
            DockMoveResult old = DockingModel.Move(e => DockingModel.OldShare(e, 4.91), 4.91, 0.55, 1.09, journal, 11.6, 23.0, 11.0, 0.0, true);
            True(string.Format("стыковка, как было, из журнала: за 900 с {0}, ось перешёл {1} раз, Δv {2:0.0} м/с, топливо {3:0.0}",
                old.Docked ? "узел" : "нет узла", old.Crossings, old.DeltaV, old.Fuel), !old.Docked && old.Crossings >= 5 && old.DeltaV > 20.0);
            old = DockingModel.Move(e => DockingModel.OldShare(e, 4.91), 4.91, 0.55, 1.09, front, 11.6, 23.0, 11.0, 0.0, true);
            True(string.Format("стыковка, как было, из 50 м перед узлом: за 900 с {0}", old.Docked ? "узел" : "нет узла"), !old.Docked);
            old = DockingModel.Move(e => DockingModel.OldShare(e, 4.91), 4.91, 0.55, 1.09, journal, 11.6, 23.0, 11.0, 0.1, true);
            True(string.Format("стыковка, как было, узел качается на 0,1 м: за 900 с {0}, Δv {1:0.0} м/с", old.Docked ? "узел" : "нет узла", old.DeltaV),
                !old.Docked);

            // Теперь: стыкуется, ось не гуляет, топлива на порядок меньше, чем было в баках (117 единиц).
            DockMove("«Дюна» из журнала", 1.09, 0.55, 1.09, journal, 11.6, 23.0, 11.0, 0.0);
            DockMove("«Дюна» из журнала, узел качается на 0,1 м", 1.09, 0.55, 1.09, journal, 11.6, 23.0, 11.0, 0.1);
            DockMove("«Дюна» из 50 м перед узлом", 1.09, 0.55, 1.09, front, 11.6, 23.0, 11.0, 0.0);
            DockMove("«Дюна» из 50 м, узел качается на 0,1 м", 1.09, 0.55, 1.09, front, 11.6, 23.0, 11.0, 0.1);

            // Другие аппараты. У лёгких порог игры при прежней команде был ещё дальше: 0,025 м/с на каждый м/с².
            old = DockingModel.Move(e => DockingModel.OldShare(e, 6.0), 6.0, 3.0, 6.0, new Vec3(5.0, 0.0, 30.0), 10.0, 8.0, 2.0, 0.0, true);
            True(string.Format("стыковка, как было, лёгкий 2 т: за 900 с {0}", old.Docked ? "узел" : "нет узла"), !old.Docked);
            DockMove("лёгкий 2 т", 6.0, 3.0, 6.0, new Vec3(5.0, 0.0, 30.0), 10.0, 8.0, 2.0, 0.0);
            DockMove("лёгкий 2 т, узел качается на 0,1 м", 6.0, 3.0, 6.0, new Vec3(5.0, 0.0, 30.0), 10.0, 8.0, 2.0, 0.1);
            DockMove("лёгкий 1 т, 12 м/с², из-за узла", 12.0, 6.0, 12.0, new Vec3(3.0, 0.0, -8.0), 10.0, 6.0, 1.0, 0.0);
            DockMove("средний 20 т", 0.6, 0.3, 0.6, new Vec3(10.0, 0.0, 30.0), 15.0, 20.0, 20.0, 0.0);
            DockMove("тяжёлый 60 т", 0.2, 0.1, 0.2, new Vec3(5.0, 0.0, 50.0), 20.0, 25.0, 60.0, 0.0);
            DockMove("слабые двигатели, 0,05 м/с²", 0.05, 0.05, 0.05, new Vec3(5.0, 0.0, 50.0), 20.0, 25.0, 100.0, 0.0);
        }

        /// <summary>
        /// Сдвиг с новой командой: узел, мягко, ось не перешёл дальше конуса, стадии не мечутся, топливо по делу. Последние
        /// 3 м - быстрее 15 с: прежний профиль (до 2026-12-08) шёл их 16-17 с у всех аппаратов модели.
        /// </summary>
        private static void DockMove(string title, double authority, double side, double along, Vec3 start, double standoff,
            double clear, double mass, double wobble)
        {
            DockMoveResult r = DockingModel.Move(e => Docking.RcsShare(e, authority), authority, side, along, start, standoff, clear, mass, wobble);
            True(string.Format("стыковка, {0}: узел за {1:0} с, последние 3 м за {2:0} с", title, r.Time, r.Last),
                r.Docked && r.Time < 300.0 && r.Last < 15.0);
            True(string.Format("стыковка, {0}: касание {1:0.00} м/с", title, r.Touch), r.Touch > 0.0 && r.Touch <= 0.25);
            True(string.Format("стыковка, {0}: на другую сторону оси не дальше {1:0.00} м", title, r.OtherSide), r.OtherSide < 0.6);
            True(string.Format("стыковка, {0}: стадия менялась {1} раз", title, r.Flips), r.Flips <= 4);
            True(string.Format("стыковка, {0}: Δv {1:0.0} м/с", title, r.DeltaV), r.DeltaV < 12.0);
        }

        /// <summary>Вектор, повёрнутый на <paramref name="degrees"/> вокруг единичной оси, - как <c>Quaternion.AngleAxis</c>.</summary>
        private static Vec3 Turned(Vec3 v, Vec3 axis, double degrees)
        {
            double a = degrees * Math.PI / 180.0;
            return v * Math.Cos(a) + Vec3.Cross(axis, v) * Math.Sin(a) + axis * (Vec3.Dot(axis, v) * (1.0 - Math.Cos(a)));
        }

        private static void CheckLongBurn()
        {
            Console.WriteLine("Долгий разгон:");

            // Направление узла относительно орбиты: из осей узла и обратно - то же.
            var r = new Vec3(500000.0, 400000.0, 30000.0);
            var v = new Vec3(-1500.0, 1800.0, 200.0);
            var node = new Vec3(120.0, -340.0, 2500.0);
            Near("оси узла туда и обратно - тот же импульс, м/с",
                (Ejection.ToNode(r, v, Ejection.FromNode(r, v, node)) - node).Length, 0.0, 1e-9);
            True("половина разгона 640 с на круговой с витком 1 880 с - долгий",
                Burn.IsLong(640.0, 2.0 * Math.PI / 1880.0));
            True("половина 30 с - не долгий", !Burn.IsLong(30.0, 2.0 * Math.PI / 1880.0));
            // Вытянутая 680 × 9 000 км: в перицентре 0,26°/с против 0,01°/с в среднем.
            double fast = 3107.7 / 680000.0;
            True("половина 60 с в перицентре вытянутой орбиты (виток 10 ч) - долгий",
                Burn.IsLong(60.0, fast) && 60.0 < 10.0 / 360.0 * 35600.0);

            // Остаток посреди разгона подрос - это не «выполнен»; не уменьшается
            // 30 с работы - стоп. Как у станции 2026-10-30: 2 667 → 2 614 → рост.
            var watch = new BurnWatch(2667.0);
            BurnVerdict verdict = BurnVerdict.Burning;
            double time = 0.0;
            double remaining = 2667.0;
            bool doneEarly = false;
            while (verdict == BurnVerdict.Burning && time < 120.0)
            {
                remaining += time < 25.0 ? -2.1 * 0.02 : 0.05 * 0.02;
                verdict = watch.Step(new Vec3(remaining, 0.0, 0.0), Axis, 1.0, 0.02);
                doneEarly |= verdict == BurnVerdict.Done;
                time += 0.02;
            }
            True("рост остатка посреди разгона - не «выполнен»", !doneEarly);
            var small = new BurnWatch(0.3);
            small.Step(new Vec3(0.3, 0.0, 0.0), Axis, 0.05, 0.02);
            Same("маленький узел проскочили за шаг (0,3 → −0,15 м/с) - выполнен",
                small.Step(new Vec3(-0.15, 0.0, 0.0), Axis, 0.05, 0.02), BurnVerdict.Done);
            Same("остаток не уменьшается - стоп с узлом", verdict, BurnVerdict.Stalled);
            Near("стоп - через 30 с работы без продвижения, с", time, 25.0 + BurnWatch.StallTime, 0.5);

            // Разгон 1 000 м/с у Кербина с круговой 680 км при 1 м/с² - 1 000 с,
            // больше половины витка, середина - на узле. По направлению узла в
            // мировых осях и с поворотом этого направления по орбите.
            double plainLeft, plainUsed, plainExit, turnedLeft, turnedUsed, turnedExit;
            BurnVerdict plain = FlyLong(false, false, 1000.0, 1.0, out plainLeft, out plainUsed, out plainExit);
            BurnVerdict turned = FlyLong(true, false, 1000.0, 1.0, out turnedLeft, out turnedUsed, out turnedExit);
            True(string.Format("по направлению узла: {0}, остаток {1:0} м/с, потрачено {2:0}", plain, plainLeft, plainUsed),
                plain != BurnVerdict.Done || plainLeft > 100.0);
            True(string.Format("по орбите до энергии плана: {0}, потрачено {1:0} м/с, выход уклонился на {2:0.0}°",
                turned, turnedUsed, turnedExit), turned == BurnVerdict.Done && turnedUsed < 1250.0 && turnedExit < 15.0);

            // Начало по модели (LongBurn.Plan) - выход туда же, куда по плану.
            double plannedLeft, plannedUsed, plannedExit;
            BurnVerdict planned = FlyLong(true, true, 1000.0, 1.0, out plannedLeft, out plannedUsed, out plannedExit);
            True(string.Format("начало по модели: {0}, потрачено {1:0} м/с, выход уклонился на {2:0.00}°",
                planned, plannedUsed, plannedExit), planned == BurnVerdict.Done && plannedExit < 0.5);

            // Как у станции: 2 667 м/с за 1 234 с - две трети витка.
            double stationLeft, stationUsed, stationExit, fixedLeft, fixedUsed, fixedExit;
            BurnVerdict station = FlyLong(true, false, 2667.0, 2667.0 / 1234.0, out stationLeft, out stationUsed,
                out stationExit);
            BurnVerdict stationFixed = FlyLong(true, true, 2667.0, 2667.0 / 1234.0, out fixedLeft, out fixedUsed,
                out fixedExit);
            True(string.Format("станция, 2 667 м/с за 1 234 с, начало за половину: {0}, выход уклонился на {1:0}°",
                station, stationExit), station == BurnVerdict.Done && stationExit > 20.0);
            True(string.Format("станция, начало по модели: {0}, потрачено {1:0} м/с, выход уклонился на {2:0.00}°",
                stationFixed, fixedUsed, fixedExit), stationFixed == BurnVerdict.Done && fixedExit < 0.5);

            // Почти круговой план - «вдаль» не определено, начало не подбирается.
            double start, duration, spent;
            Vec3 low = new Vec3(680000.0, 0.0, 0.0);
            Vec3 lowSpeed = new Vec3(0.0, Circular(680000.0), 0.0);
            True("почти круговой план - начало по половине Δv",
                !LongBurn.Plan(OrbitShape.Of(low, lowSpeed, KerbinMu, 0.0), low, lowSpeed * 1.01,
                    new Vec3(0.0, 0.0, 22.0), new[] { Steady(1.0) }, 100.0, out start, out duration, out spent));
            // Причина отказа названа (2026-12-06): «потратит NaN» в журнале не говорил, какой из отказов сработал.
            string why;
            LongBurn.Plan(OrbitShape.Of(low, lowSpeed, KerbinMu, 0.0), low, lowSpeed * 1.01,
                new Vec3(0.0, 0.0, 22.0), new[] { Steady(1.0) }, 100.0, out start, out duration, out spent, out why);
            True("почти круговой план - причина названа: " + why, why != null && why.Contains("почти круговая"));
            LongBurn.Plan(OrbitShape.Of(low, lowSpeed, KerbinMu, 0.0), low, lowSpeed * 1.01,
                new Vec3(0.0, 0.0, 22.0), new BurnStage[0], 100.0, out start, out duration, out spent, out why);
            True("нет ступеней - причина названа: " + why, why != null && why.Contains("ступеней"));
        }

        /// <summary>
        /// Промах после перехода (2026-12-22, вопрос автора: «почему при сближении постоянно мелкие
        /// промахи»). У Igni-Harvester-v1 переход 6,97 м/с вышел на 406 м вместо сотни: исполнитель
        /// кончал узел с остатком 0,1 м/с, а за полчаса перелёта это сотни метров. Разгон здесь -
        /// настоящий <see cref="BurnWatch"/> с тягой <see cref="Burn.Throttle"/>, 4 м/с² полной
        /// тяги, как у того аппарата; остальное - конические сечения.
        /// </summary>
        private static void CheckTransferLeftover()
        {
            Console.WriteLine("Промах от остатка перехода:");
            foreach (double height in new[] { 700000.0, 720000.0, 760000.0 })
            {
                OrbitState low = Circle(680000.0, 0.0, 0.0);
                OrbitState high = Circle(height, 2.0 * (height > 710000.0 ? 1.0 : 0.3), 0.0);
                RendezvousPlan transfer = Rendezvous.Next(low, high, KerbinMu, 0.0, 670000.0,
                    Rendezvous.DefaultStandoff, 0.0, double.NaN, false);
                Same("к " + height / 1000.0 + " км: переход", transfer.Step, RendezvousStep.Transfer);

                Vec3 dv = transfer.Node.DeltaV;
                Vec3 axis = dv / dv.Length;
                Vec3 left = dv;
                var watch = new BurnWatch(dv.Length);
                double throttle = 0.0;
                for (int i = 0; i < 100000 && watch.Step(left, axis, throttle, 0.02) == BurnVerdict.Burning; i++)
                {
                    throttle = Burn.Throttle(Vec3.Dot(left, axis), 4.0);
                    left = left - axis * (4.0 * throttle * 0.02);
                }

                Vec3 r, v;
                low(transfer.Node.Time, out r, out v);
                double epoch = transfer.Node.Time;
                double exact, short_;
                Vec3 planned = v + dv;
                Vec3 flown = planned - left;
                Rendezvous.ClosestApproach((double t, out Vec3 p, out Vec3 q) =>
                    Conic.Propagate(r, planned, KerbinMu, t - epoch, out p, out q), high, epoch,
                    transfer.Meet + 120.0, out exact);
                Rendezvous.ClosestApproach((double t, out Vec3 p, out Vec3 q) =>
                    Conic.Propagate(r, flown, KerbinMu, t - epoch, out p, out q), high, epoch,
                    transfer.Meet + 120.0, out short_);
                True(string.Format("к {0} км, перелёт {1:0} с: остаток {2:0.000} м/с уводит сближение с {3:0} на {4:0} м",
                    height / 1000.0, transfer.Meet - epoch, left.Length, exact, short_), Math.Abs(short_ - exact) < 100.0);
            }
        }

        /// <summary>
        /// Хвост разгона (2026-10-30): станция встала в 0,2 м/с от конца с
        /// остатком почти поперёк оси - тяга по углу стояла на нуле, а стоп её
        /// не считал. В модели хвоста ось неподвижна - SAS не успевает, - а
        /// тяга, как у исполнителя в хвосте, - по доле остатка вдоль оси.
        /// </summary>
        private static void CheckBurnTail()
        {
            Console.WriteLine("Хвост разгона:");

            // Случай со скриншота: 0,2 м/с почти поперёк, вдоль оси - меньше порога.
            Same("0,2 м/с почти поперёк оси - выполнен, а не ждать разворота",
                new BurnWatch(1000.0).Step(new Vec3(0.01, 0.19, 0.0), Axis, 0.0, 0.02), BurnVerdict.Done);
            Same("в хвосте вдоль оси ещё 0,5 м/с - тянуть дальше",
                new BurnWatch(1000.0).Step(new Vec3(0.5, 0.1, 0.0), Axis, 0.05, 0.02), BurnVerdict.Burning);
            Same("3 м/с вбок - ещё не хвост: ждать, пока SAS развернёт",
                new BurnWatch(1000.0).Step(new Vec3(0.05, 3.0, 0.0), Axis, 0.0, 0.02), BurnVerdict.Burning);

            // Хвост 0,8 м/с, вбок 0,15 (10°), 2 м/с² полной тяги: вдоль оси
            // выбирается до 0,02 м/с, вбок остаётся.
            const double accel = 2.0;
            const double dt = 0.02;
            var tail = new BurnWatch(1000.0);
            Vec3 left = new Vec3(0.8, 0.15, 0.0);
            BurnVerdict verdict = BurnVerdict.Burning;
            double time = 0.0;
            double throttle = 0.0;
            while (verdict == BurnVerdict.Burning && time < 60.0)
            {
                verdict = tail.Step(left, Axis, throttle, dt);
                throttle = Burn.Throttle(Vec3.Dot(left, Axis), accel);
                left = left - Axis * (accel * throttle * dt);
                time += dt;
            }
            Same("хвост 0,8 м/с при 10° вбок - выполнен", verdict, BurnVerdict.Done);
            True(string.Format("хвост выбран за {0:0.0} с", time), time < 5.0);
            Near("остаток после хвоста - вбок 0,15 и вдоль до 0,02, м/с", left.Length, 0.151, 0.005);

            // Двигатель не слушается малой тяги - 10 с без продвижения, и конец.
            var stuck = new BurnWatch(1000.0);
            verdict = BurnVerdict.Burning;
            time = 0.0;
            while (verdict == BurnVerdict.Burning && time < 60.0)
            {
                verdict = stuck.Step(new Vec3(0.5, 0.0, 0.0), Axis, 0.05, dt);
                time += dt;
            }
            Same("хвост не уменьшается - выполнен, ближе не подойти", verdict, BurnVerdict.Done);
            Near("и это через 10 с, с", time, BurnWatch.FinalWait, 0.1);
        }

        /// <summary>
        /// Ускорение времени и разворот (2026-10-30): ниже 100 км над Кербином
        /// система отсчёта вращается с планетой, и за ускорение упакованный
        /// аппарат уходит с направления - большая станция за 30 с не
        /// доворачивала. И остаток долгого разгона для показа - в Δv узла.
        /// </summary>
        private static void CheckWarpTurn()
        {
            Console.WriteLine("Ускорение и разворот:");
            const double kerbinDay = 21549.425;

            // 360° · 2 000 / 21 549 = 33,4°.
            Near("уход за 2 000 с ускорения на 80 км у Кербина, °", Burn.FrameDrift(2000.0, kerbinDay), 33.41, 0.01);
            Same("выше 100 км - ухода нет", Burn.FrameDrift(0.0, kerbinDay), 0.0);
            Same("больше 180° не уйти", Burn.FrameDrift(20000.0, kerbinDay), 180.0);

            // Станция 0,5°/с: 5 + 30 + 1,5 · 33,4 / 0,5 = 135 с.
            Near("станция 0,5°/с - ускорение кончить за 135 с до разгона, с",
                Burn.WarpLead(Burn.FrameDrift(2000.0, kerbinDay), 0.5), 135.2, 0.1);
            Near("юркая ракета 10°/с - за 40 с, с", Burn.WarpLead(33.41, 10.0), 40.0, 0.1);
            Near("скорость не измерена - как у станции, с", Burn.WarpLead(33.41, double.NaN),
                Burn.WarpLead(33.41, Burn.DefaultTurnRate), 1e-9);
            Same("ухода нет - 5 с выдержки и 30 на доводку", Burn.WarpLead(0.0, 0.5), Burn.SettleTime + Burn.WarpMargin);

            // Отлёт станции: 1 720 м/с из перицентра 80 км орбиты 80 × 8 963 км,
            // скорость там 3 114 м/с, в начале разгона - 2 819.
            const double vp = 3114.0;
            const double dv = 1720.0;
            const double e0 = -1.0e6;
            double plan = e0 + vp * dv + 0.5 * dv * dv;
            var watch = new LongBurnWatch(e0, plan, dv, 2819.0, 3000.0);
            Near("остаток долгого разгона в начале - Δv узла, как на навболе, м/с", watch.Equivalent(e0, vp), dv, 1e-6);
            True(string.Format("а недостача на нынешние 2 819 м/с - {0:0} м/с, больше узла", watch.Remaining(e0, 2819.0)),
                watch.Remaining(e0, 2819.0) > 2300.0);
            Near("энергия плана - остаток ноль, м/с", watch.Equivalent(plan, vp), 0.0, 1e-9);
            double half = watch.Equivalent(e0 + 0.5 * (plan - e0), vp);
            True(string.Format("половина энергии - остаток {0:0} м/с, между нулём и узлом", half), half > 0.0 && half < dv);
        }

        /// <summary>
        /// Долгий ли разгон - по дольшей части от узла (2026-10-30): у станции
        /// сильная первая ступень и слабые следующие - 41 с до узла и 125 с
        /// после. И ожидание разворота при тяге на нуле не бесконечно.
        /// </summary>
        private static void CheckBurnSides()
        {
            Console.WriteLine("Части разгона и ожидание:");

            // Круговая 80 км у Кербина: 2 279 м/с на 680 км - 0,00335 рад/с.
            const double rate = 2279.0 / 680000.0;
            Same("до узла 41 с из 166 - дольшая часть 125 с", Burn.LongerSide(41.0, 166.0), 125.0);
            True("по части до узла - не долгий: 8° витка", !Burn.IsLong(41.0, rate));
            True("по дольшей части - долгий: 24° витка", Burn.IsLong(Burn.LongerSide(41.0, 166.0), rate));
            Same("длительность неизвестна - часть до узла", Burn.LongerSide(80.0, double.NaN), 80.0);

            // Как у станции: остаток ушёл от оси, тяга на нуле, остаток стоит.
            var watch = new BurnWatch(412.0);
            BurnVerdict verdict = BurnVerdict.Burning;
            double time = 0.0;
            while (verdict == BurnVerdict.Burning && time < 300.0)
            {
                verdict = watch.Step(new Vec3(3.0, 1.5, 0.0), Axis, 0.0, 0.02);
                time += 0.02;
            }
            Same("остаток 3 м/с, тяга на нуле - стоп с узлом, а не ждать без конца", verdict, BurnVerdict.Stalled);
            Near("стоп через 2 минуты, с", time, BurnWatch.IdleTime, 0.1);

            var energy = new LongBurnWatch(-1.0e6, 0.0, 400.0, 2300.0, 1000.0);
            verdict = BurnVerdict.Burning;
            time = 0.0;
            while (verdict == BurnVerdict.Burning && time < 300.0)
            {
                verdict = energy.Step(-0.9e6, 0.0, 0.02, 0.0);
                time += 0.02;
            }
            Same("долгий разгон без тяги - тоже стоп с узлом", verdict, BurnVerdict.Stalled);
            Near("и тоже через 2 минуты, с", time, BurnWatch.IdleTime, 0.1);
        }

        /// <summary>
        /// Покой перед ускорением (2026-10-30): станция развалилась сразу после
        /// ускорения времени - ускорять только успокоившийся аппарат. 0,5°/с -
        /// это 0,0087 рад/с, порог покоя - 0,005 рад/с. Плавный разворот
        /// тяжёлого аппарата (не быстрее 0,4°/с) снят 2026-11-01 - с ним и его
        /// проверки.
        /// </summary>
        /// <summary>
        /// «Рудовоз-v2-Дюна» на Айке, журнал 2026-11-04. Сначала модель повторяет журнал: упакован с флагом «не на земле», идёт
        /// по орбите с нулевой скоростью и падает, пока корень не окажется ниже рельефа. Корень на 15,05 м (<c>hgt</c> в сохранении),
        /// тяготение 1,099 м/с² (строка «начало разворота»), ×5: 1,05 с. В журнале 18:17:12,716 «Packing», 18:17:13,755
        /// «crashed through terrain», это 1,04 с. Потом - что решает <see cref="GroundWatch"/>: числа полёта 18:24, 344 м/с на
        /// 23,9 км, флаг стоит; скорости на земле 0,35–0,49 м/с из строк «Active Vessel is moving».
        /// </summary>
        private static void CheckGroundWatch()
        {
            Console.WriteLine("Флаг «на земле»:");
            const double dt = 0.02;
            const double rootHeight = 15.05;
            const double reach = 20.0;

            Near("падение на рельсах сквозь рельеф при ×5, с - как в журнале, 1,04", Math.Sqrt(2.0 * rootHeight / 1.099) / 5.0, 1.04, 0.02);

            var watch = new GroundWatch();
            for (int i = 0; i < 1500; i++)
            {
                watch.Step(true, dt);
            }
            True("стоит, флаг есть - трогать нечего", !watch.KeepOnGround(true, 0.45, rootHeight, reach));
            watch.Step(false, dt);
            True("стоит на корпусе, флаг на шаг снят, 0,45 м/с - упаковка оставляет на месте",
                watch.KeepOnGround(false, 0.45, rootHeight, reach));
            for (int i = 0; i < 60; i++)
            {
                watch.Step(false, dt);
            }
            True("подскок 1,2 с без флага при той же скорости - всё ещё на месте", watch.KeepOnGround(false, 0.45, rootHeight, reach));
            True("разгоняется - не держать, 40 м/с", !watch.KeepOnGround(false, 40.0, rootHeight, reach));
            True("выше двух размахов - не держать", !watch.KeepOnGround(false, 0.45, GroundWatch.Limit(reach) + 1.0, reach));
            for (int i = 0; i < 100; i++)
            {
                watch.Step(false, dt);
            }
            True("без флага дольше памяти - улетел, не держать", !watch.KeepOnGround(false, 0.45, rootHeight, reach));
            True("на земле его не видели - не держать", !new GroundWatch().KeepOnGround(false, 0.45, rootHeight, reach));
            watch.Step(true, dt);
            watch.Forget();
            True("другой аппарат - память не его", !watch.KeepOnGround(false, 0.45, rootHeight, reach));
            watch.Step(true, dt);
            watch.Step(false, dt);
            True("игра переносит аппарат читом - не держать, хотя только что стоял",
                !watch.KeepOnGround(false, 0.45, rootHeight, reach, true));
            True("после переноса прошлое забыто", !watch.KeepOnGround(false, 0.45, rootHeight, reach));

            Near("предел просвета: два размаха и запас", GroundWatch.Limit(reach), 50.0, 1e-9);
            Near("просвет лучом, если он нашёл землю: на крыше 15 м, хотя рельеф в 80 м", GroundWatch.Clearance(15.0, 5300.0, 5220.0), 15.0, 1e-9);
            Near("просвет по рельефу, если луч ничего не нашёл", GroundWatch.Clearance(-1.0, 23924.4, 5200.0), 18724.4, 1e-9);

            const double every = 0.5;
            watch = new GroundWatch();
            double high = GroundWatch.Clearance(-1.0, 23924.4, 5200.0);
            True("флаг на орбите 24 км - первые полсекунды ещё не залип", !watch.Stuck(true, 344.0, high, reach, every));
            True("секунду стоит - снимать контакт", watch.Stuck(true, 344.0, high, reach, every));
            True("снят - счёт сначала", !watch.Stuck(true, 344.0, high, reach, every));
            watch = new GroundWatch();
            bool stuckOnGround = false;
            for (int i = 0; i < 100; i++)
            {
                stuckOnGround |= watch.Stuck(true, 344.0, rootHeight, reach, every);
            }
            True("стоит на земле, 15 м до корня - не залип, сколько ни стой", !stuckOnGround);
            watch = new GroundWatch();
            True("без флага нечего снимать", !watch.Stuck(false, 344.0, high, reach, every) && !watch.Stuck(false, 344.0, high, reach, every));
            watch = new GroundWatch();
            watch.Stuck(true, 344.0, high, reach, every);
            watch.Stuck(true, 344.0, rootHeight, reach, every);
            True("опустился к земле - ждать секунду заново", !watch.Stuck(true, 344.0, high, reach, every));
            watch = new GroundWatch();
            True("высоко и не падает: стоит на чужом аппарате, флаг верен",
                !watch.Stuck(true, 0.5, high, reach, 2.0) && !watch.Stuck(true, 0.5, high, reach, 2.0));
            True("на пределе ещё может касаться",!watch.Stuck(true, 344.0, GroundWatch.Limit(reach), reach, 2.0));
            True("над пределом - снимать", watch.Stuck(true, 344.0, GroundWatch.Limit(reach) + 1.0, reach, 2.0));
        }

        /// <summary>
        /// Мера дрожания для замера картинки: ровное движение не дрожь, пила - её размах, кадр без шага физики при
        /// 60 кадрах и 50 шагах - то, что покажет строка журнала, если дрожит только то, что движется мимо камеры.
        /// Числа - из определения x[i] − (x[i−1] + x[i+1]) / 2, значит, половина разности соседних приращений.
        /// </summary>
        private static void CheckJitter()
        {
            Console.WriteLine("Мера дрожания:");

            var channel = new JitterChannel();
            for (int i = 0; i < 60; i++)
            {
                channel.AddStep(2.0);
            }
            Near("ровное движение - дрожи нет", channel.Rms, 0.0, 1e-12);
            Near("ровное движение - размаха нет", channel.Span, 0.0, 1e-9);
            Same("ровное движение - знак не меняется", channel.Flips, 0);

            channel = new JitterChannel();
            for (int i = 0; i < 60; i++)
            {
                channel.AddStep(i % 2 == 0 ? 0.5 : -0.5);
            }
            Near("пила 0,5 пк: уход от соседей 0,5", channel.Rms, 0.5, 1e-9);
            Near("пила 0,5 пк: наибольший 0,5", channel.Peak, 0.5, 1e-9);
            Near("пила 0,5 пк: размах 0,5", channel.Span, 0.5, 1e-9);
            Same("пила 0,5 пк: 59 смен знака за 60 кадров", channel.Flips, 59);

            // 60 кадров и 50 шагов физики: пять кадров по шагу, шестой пустой. Из шести разностей две ненулевые, по
            // половине шага: √(2·(d/2)²/6) = d/√12.
            channel = new JitterChannel();
            const double hop = 0.62;
            for (int i = 0; i < 600; i++)
            {
                channel.AddStep(i % 6 == 5 ? 0.0 : hop);
            }
            Near("кадр без шага: уход d/√12", channel.Rms, hop / Math.Sqrt(12.0), 0.001);
            Near("кадр без шага: наибольший - полшага", channel.Peak, hop / 2.0, 1e-9);
            Same("кадр без шага: назад картинка не идёт", channel.Flips, 0);

            // Синус с амплитудой 1 за 60 кадров: разность соседних приращений - (2 − 2cos φ)·sin, φ - шаг фазы. На 3 Гц
            // кадровая мера почти не видит движения, а размах видит: 2. На 10 Гц кадры ложатся через 60° и вершины не
            // задевают: размах 2·sin 60° = √3.
            foreach (double hertz in new[] { 3.0, 10.0 })
            {
                channel = new JitterChannel();
                double phase = 2.0 * Math.PI * hertz / 60.0;
                for (int i = 0; i < 60; i++)
                {
                    channel.AddStep(Math.Sin(phase * (i + 1)) - Math.Sin(phase * i));
                }
                Near(hertz + " Гц: уход от соседей (1 − cos φ)/√2", channel.Rms, (1.0 - Math.Cos(phase)) / Math.Sqrt(2.0), 0.005);
                Near(hertz + " Гц: размах", channel.Span, hertz == 3.0 ? 2.0 : Math.Sqrt(3.0), 0.01);
                Near(hertz + " Гц: смены знака - вдвое чаще частоты", channel.Flips, 2.0 * hertz, 1.0);
            }

            channel = new JitterChannel();
            channel.AddStep(1.0);
            channel.NextWindow();
            channel.AddStep(-1.0);
            Near("стык окон не выпадает", channel.Rms, 1.0, 1e-12);
            Same("стык окон: смена знака считается", channel.Flips, 1);

            channel = new JitterChannel();
            channel.AddStep(1.0);
            channel.Forget();
            channel.AddStep(-1.0);
            Near("после разрыва сравнивать не с чем", channel.Rms, 0.0, 1e-12);
            Same("после разрыва смены знака нет", channel.Flips, 0);

            channel = new JitterChannel();
            for (int i = 0; i < 60; i++)
            {
                channel.AddStep(i % 2 == 0 ? 1e-7 : -1e-7);
            }
            Same("шум округления направления не задаёт", channel.Flips, 0);

            Near("1080 строк, 60° по вертикали: 16,3 пк на градус", JitterChannel.PixelsPerDegree(1080.0, 60.0), 16.32, 0.01);
        }

        /// <summary>
        /// Размах (2026-11-04): угол между крайними положениями. Числа заданы: качание ±0,5° - это размах 1°, а не 0,5°.
        /// </summary>
        private static void CheckSwingMeter()
        {
            Console.WriteLine("Размах колебаний:");

            var meter = new SwingMeter();
            True("пусто - ноль", meter.Range == 0.0);
            meter.AddAxis(AxisAt(0.3));
            True("один отсчёт - ноль", meter.Axis == 0.0);
            for (double t = 0.0; t < 4.0; t += 0.02)
            {
                meter.AddAxis(AxisAt(Sway(1.0, 2.0, t)));
            }
            Near("±0,5° вокруг одной оси - размах 1°", meter.Axis, 1.0, 0.002);

            meter.Restart();
            True("сброс - снова ноль", meter.Range == 0.0);
            for (double t = 0.0; t < 2.0; t += 0.02)
            {
                meter.AddAxis(AxisOnCone(0.5, 2.0 * Math.PI * t / 2.0));
            }
            True("конус диаметром 1° - завышает, но не больше √2",
                meter.Axis >= 1.0 && meter.Axis <= Math.Sqrt(2.0) + 0.002);

            // Деталь на аппарате стоит под любым углом: размах от этого не зависит.
            foreach (double mount in new[] { 0.0, 90.0, 180.0, 270.0 })
            {
                meter.Restart();
                for (double t = 0.0; t < 2.0; t += 0.02)
                {
                    Quat pose = PartPose(mount, 0.0, Sway(1.0, 2.0, t));
                    meter.AddPart(0, pose.X, pose.Y, pose.Z, pose.W);
                }
                Near("деталь стоит под " + mount + "°, качается ±0,5°", meter.Bend, 1.0, 0.002);

                meter.Restart();
                for (double t = 0.0; t < 2.0; t += 0.02)
                {
                    // Вокруг той оси, вокруг которой повёрнута на креплении: при 180° вся разница - в w.
                    Quat pose = PartPose(mount, Sway(1.0, 2.0, t), 0.0);
                    meter.AddPart(0, pose.X, pose.Y, pose.Z, pose.W);
                }
                Near("она же, вокруг оси крепления", meter.Bend, 1.0, 0.002);

                meter.Restart();
                int frame = 0;
                for (double t = 0.0; t < 2.0; t += 0.02)
                {
                    Quat pose = PartPose(mount, 0.0, Sway(1.0, 2.0, t));
                    double sign = frame++ % 2 == 0 ? 1.0 : -1.0;
                    meter.AddPart(0, sign * pose.X, sign * pose.Y, sign * pose.Z, sign * pose.W);
                }
                Near("q и −q - один поворот, размах прежний", meter.Bend, 1.0, 0.002);
            }

            meter.Restart();
            for (double t = 0.0; t < 2.0; t += 0.02)
            {
                Quat small = PartPose(90.0, 0.0, Sway(0.2, 2.0, t));
                Quat large = PartPose(90.0, 0.0, Sway(0.7, 2.0, t));
                meter.AddPart(0, small.X, small.Y, small.Z, small.W);
                meter.AddPart(1000, large.X, large.Y, large.Z, large.W);
            }
            Near("изгиб - наибольший у деталей, °, номер детали любой", meter.Bend, 0.7, 0.002);
            meter.AddAxis(AxisAt(0.0));
            meter.AddAxis(AxisAt(0.5));
            Near("у оси свой размах", meter.Axis, 0.5, 0.002);
            meter.RestartAxis();
            True("сброс оси не трогает изгиб", meter.Axis == 0.0 && meter.Bend > 0.6);
            meter.AddAxis(AxisAt(0.0));
            meter.AddAxis(AxisAt(0.5));
            meter.RestartBend();
            True("сброс изгиба не трогает ось", meter.Bend == 0.0 && meter.Axis > 0.4);
        }

        /// <summary>
        /// Можно ли ускорять (2026-11-04, автор: «если колебания меньше 1 градуса - ускоряй»). Журнал 18:28:58: «аппарат не
        /// успокоился за 120 с (раскачка 0.25°/с)». Размаха и периода журнал не записал: период здесь предположение,
        /// поэтому случаи заданы для разных периодов. Числа - с настоящего <see cref="CalmWatch"/> на заданном качании.
        /// Прежнее правило (0,29°/с 5 с подряд) на тех же случаях: стоит - 5 с вместо 3, журнал и дрожь - 120 с вместо
        /// 3–5 (сверено прогоном старого кода, красные строки этого раздела).
        /// </summary>
        private static void CheckCalm()
        {
            Console.WriteLine("Покой перед ускорением:");

            var calm = new CalmWatch();
            Near("стоит - ускоряет через 3 с, с", CalmAt(calm, Still, Still), 3.0, 0.05);
            True("это покой, а не предел", calm.Calm && !calm.GaveUp);

            // Журнал: скорость то выше 0,29°/с, то ниже, поэтому 120 с. Размах 0,2° при 2 с - это пик 0,31°/с.
            calm = new CalmWatch();
            Near("ось: размах 0,2°, период 2 с, 0,31°/с - через 3 с, а не через 120, с",
                CalmAt(calm, t => Sway(0.2, 2.0, t), Still), 3.0, 0.05);
            True("без сдачи по пределу", calm.Calm && !calm.GaveUp && !calm.Flexed);
            calm = new CalmWatch();
            Near("связка: те же 0,2° у детали - через 3 с, с", CalmAt(calm, Still, t => Sway(0.2, 2.0, t)), 3.0, 0.05);
            calm = new CalmWatch();
            Near("дрожь: размах 0,2°, период 0,2 с, пик 3,1°/с - через 3 с, с", CalmAt(calm, Still, t => Sway(0.2, 0.2, t)), 3.0, 0.05);
            calm = new CalmWatch();
            Near("медленно ползёт к цели 0,2°/с - через 3 с, с", CalmAt(calm, t => 0.2 * t, Still), 3.0, 0.05);

            // Предел: те же периоды по разные стороны 1°. Ось смотрят 3 с, деталь, что шевелится заметно, - 5 с.
            foreach (double period in new[] { 0.5, 2.0, 4.0 })
            {
                calm = new CalmWatch();
                double left = period;
                Near("ось: размах 0,9°, период " + period + " с - через 3 с, с", CalmAt(calm, t => Sway(0.9, left, t), Still), 3.0, 0.05);
                calm = new CalmWatch();
                Near("деталь: то же - через 5 с, с", CalmAt(calm, Still, t => Sway(0.9, left, t)), 5.0, 0.05);
                True("деталь в пределах, сдачи нет", calm.Calm && !calm.GaveUp && !calm.Flexed);
            }
            foreach (double period in new[] { 0.5, 2.0, 3.0 })
            {
                calm = new CalmWatch();
                double left = period;
                double at = CalmAt(calm, t => Sway(1.2, left, t), Still);
                Near("ось: размах 1,2°, период " + period + " с - предел 2 минуты, с", at, 120.0, 0.05);
                True("сдался, а не успокоился", calm.GaveUp && !calm.Flexed);
                Near("показан настоящий размах, °", calm.Swing, 1.2, 0.01);
                calm = new CalmWatch();
                at = CalmAt(calm, Still, t => Sway(1.2, left, t));
                Near("деталь: то же, с", at, 120.0, 0.05);
                True("деталь: сдался, и запомнил, что гнётся", calm.GaveUp && calm.Flexed);
            }

            // Рамка решения сбрасывается у предела, а показать надо, сколько на самом деле.
            calm = new CalmWatch();
            Near("связка ходит на 5°, период 4 с - предел, с", CalmAt(calm, Still, t => Sway(5.0, 4.0, t)), 120.0, 0.05);
            Near("показано 5°", calm.Swing, 5.0, 0.01);
            True("рамка решения столько не видит", calm.QuietBend < 1.5);

            // Конец разворота: ось прошла 3° за 2 с и встала. Рамка сбрасывается раз в 0,68 с, последний раз на 1,36 с,
            // потом 0,96° - в пределах. Её шаг за предел ещё не качание, поэтому 3 с, а не 5.
            calm = new CalmWatch();
            Near("ось дошла и встала - 3 с от последнего выхода, с", CalmAt(calm, t => Math.Min(t, 2.0) * 1.5, Still), 4.4, 0.05);
            True("долгого окна не просит", !calm.Flexed);
            // Изгиб вышел за предел - аппарат гнётся. Прошёл 2° за 2 с: последний выход на 1,04 с, и ещё 5 с.
            calm = new CalmWatch();
            Near("деталь отошла на 2° за 2 с и встала - 5 с от последнего выхода, с", CalmAt(calm, Still, t => Math.Min(t, 2.0)), 6.06, 0.05);
            True("запомнил, что гнётся", calm.Flexed);
            // Шевельнулся, но не вышел за предел: 3 с могли быть куском медленного качания.
            calm = new CalmWatch();
            Near("деталь отошла на 0,5° и встала - 5 с, с", CalmAt(calm, Still, t => Math.Min(t * 0.5, 0.5)), 5.0, 0.05);
            True("в пределах", !calm.Flexed);
            calm = new CalmWatch();
            Near("деталь отошла на 0,2° и встала - 3 с, с", CalmAt(calm, Still, t => Math.Min(t * 0.5, 0.2)), 3.0, 0.05);

            // Край медленного качания: там почти стоит. Гнётся больше предела с периодом до 8 с - ни одна фаза начала
            // не даёт замёрзнуть: до края и от края рамка не живёт дольше окна.
            foreach (double period in new[] { 2.0, 4.0, 6.0, 8.0 })
            {
                foreach (double size in new[] { 1.5, 2.0, 3.0, 6.0 })
                {
                    int gaveUp = 0;
                    for (int i = 0; i < 24; i++)
                    {
                        calm = new CalmWatch();
                        double phase = 2.0 * Math.PI * i / 24.0;
                        double p = period;
                        double s = size;
                        CalmAt(calm, Still, t => 0.5 * s * Math.Sin(2.0 * Math.PI * t / p + phase));
                        gaveUp += calm.GaveUp ? 1 : 0;
                    }
                    Same("размах " + size + "°, период " + period + " с: все 24 фазы - предел", gaveUp, 24);
                }
            }

            // Окно длиннее самой долгой рамки: период 8 с, размах 1,8°: рамка живёт до 4,3 с - окно не меньше 6,4 с.
            calm = new CalmWatch();
            double swung = CalmAt(calm, Still, t => Sway(1.8, 8.0, Math.Min(t, 40.0)));
            True("качался - окно длиннее рамки", calm.BendHold > 6.0 && calm.BendHold < 7.0);
            Near("стих на 40 с; последний выход на 36 с и 6,4 с окна - ускоряет на 42,4 с, с", swung, 42.4, 0.1);

            // Качание стихает: чем дальше, тем ниже. Размах 6°, период 4 с, затухание 30 с: размах станет 1° на 53,8 с.
            calm = new CalmWatch();
            double bendAt = double.NaN;
            double stilled = CalmAt(calm, Still, t => bendAt = Sway(6.0, 4.0, t) * Math.Exp(-t / 30.0));
            True("стихает: ждёт, пока размах не меньше 1°", stilled > 53.8 && stilled < 62.0 && calm.Calm && !calm.GaveUp);
            True("и замирает изогнутым меньше чем на 0,5°", Math.Abs(bendAt) < 0.5);

            // Сравнение с прежним правилом (2026-11-04, черновой прогон): оно морозило связку самое большее на 0,32°,
            // новое - на 0,5°: половину предела, что и просил автор. Без окна длиннее рамки при 10 с было 1,29°.
            foreach (double period in new[] { 2.0, 4.0, 8.0, 10.0 })
            {
                foreach (double size in new[] { 2.0, 4.0, 6.0 })
                {
                    foreach (double decay in new[] { 30.0, 60.0 })
                    {
                        double worst = 0.0;
                        for (int i = 0; i < 24; i++)
                        {
                            calm = new CalmWatch();
                            double phase = 2.0 * Math.PI * i / 24.0;
                            double p = period;
                            double s = size;
                            double d = decay;
                            double bend = 0.0;
                            CalmAt(calm, Still, t => bend = 0.5 * s * Math.Exp(-t / d) * Math.Sin(2.0 * Math.PI * t / p + phase));
                            if (!calm.GaveUp)
                            {
                                worst = Math.Max(worst, Math.Abs(bend));
                            }
                        }
                        True("стих с " + size + "°, период " + period + " с, затухание " + decay + " с: изгиб при заморозке " +
                             worst.ToString("0.00") + "° меньше 0,5°", worst < 0.5);
                    }
                }
            }

            // Прежний покой (0,28°/с всё время) новое правило пропускает не позже. Кроме изгиба, что ходит на 3,6° с
            // периодом 40 с: за 5 с он выходит за предел. Тут новое позже, и это верно: 3,6° - настоящее качание.
            foreach (double period in new[] { 2.0, 8.0 })
            {
                calm = new CalmWatch();
                double size = 0.28 * period / Math.PI;
                double left = period;
                True("спокойный по старому правилу, период " + period + " с - не дольше 5 с",
                    CalmAt(calm, t => Sway(size, left, t), t => Sway(size, left, t)) <= 5.05);
            }
            calm = new CalmWatch();
            True("ось 0,28°/с, период 40 с, размах 3,6° - 3 с", CalmAt(calm, t => Sway(3.56, 40.0, t), Still) <= 3.05);

            var knocked = new CalmWatch();
            Watch(knocked, 0.01, 0.01, 2.5);
            knocked.Disturb();
            True("2,5 с, сбили с цели, ещё 2,5 с - рано: окно заново", !Watch(knocked, 0.01, 0.01, 2.5));
            True("ещё 0,5 с - 3 с подряд", Watch(knocked, 0.01, 0.01, 0.52) && knocked.Calm);
            Near("прожданное идёт в счёт, с", knocked.Waited, 5.52, 0.01);

            var restless = new CalmWatch();
            Watch(restless, 3.0, 0.0, 100.0);
            restless.Disturb();
            True("сбой не сбрасывает прожданное - сдаётся по общим 2 минутам",
                Watch(restless, 3.0, 0.0, 20.02) && restless.GaveUp);
            restless.Reset();
            True("заново - снова ждать", !restless.Calm && !restless.GaveUp && restless.Waited == 0.0 && restless.Swing == 0.0);

            var flexed = new CalmWatch();
            Watch(flexed, 0.0, 3.0, 10.0);
            True("гнулся - помнит", flexed.Flexed);
            flexed.Disturb();
            True("сбой с цели этого не стирает", flexed.Flexed && flexed.BendHold >= 5.0);
            flexed.Reset();
            True("новая цель - стирает", !flexed.Flexed && flexed.BendHold == 3.0);
        }

        private static double Still(double time)
        {
            return 0.0;
        }

        /// <summary>Качание размахом <paramref name="size"/>°, положение в момент <paramref name="time"/>, с: начало - на середине хода.</summary>
        private static double Sway(double size, double period, double time)
        {
            return 0.5 * size * Math.Sin(2.0 * Math.PI * time / period);
        }

        /// <summary>Единичный вектор оси, повёрнутой на <paramref name="degrees"/>° в одной плоскости.</summary>
        private static Vec3 AxisAt(double degrees)
        {
            double angle = degrees * Math.PI / 180.0;
            return new Vec3(Math.Sin(angle), Math.Cos(angle), 0.0);
        }

        /// <summary>Единичный вектор на конусе с половиной раствора <paramref name="half"/>°.</summary>
        private static Vec3 AxisOnCone(double half, double phase)
        {
            double angle = half * Math.PI / 180.0;
            return new Vec3(Math.Sin(angle) * Math.Cos(phase), Math.Cos(angle), Math.Sin(angle) * Math.Sin(phase));
        }

        private struct Quat
        {
            public double X;
            public double Y;
            public double Z;
            public double W;
        }

        /// <summary>
        /// Поворот детали относительно корневой: стоит на креплении под <paramref name="mount"/>° вокруг X, качается на
        /// <paramref name="aroundMount"/>° вокруг той же оси и на <paramref name="across"/>° вокруг Z.
        /// </summary>
        private static Quat PartPose(double mount, double aroundMount, double across)
        {
            double a = (mount + aroundMount) * Math.PI / 360.0;
            double b = across * Math.PI / 360.0;
            return new Quat
            {
                X = Math.Sin(a) * Math.Cos(b),
                Y = -Math.Sin(a) * Math.Sin(b),
                Z = Math.Cos(a) * Math.Sin(b),
                W = Math.Cos(a) * Math.Cos(b),
            };
        }

        /// <summary>Отсчёт кадра: ось отклонена на <paramref name="axis"/>°, деталь - на <paramref name="bend"/>°.</summary>
        private static void Feed(CalmWatch watch, double axis, double bend)
        {
            watch.AddAxis(AxisAt(axis));
            Quat pose = PartPose(90.0, 0.0, bend);
            watch.AddPart(0, pose.X, pose.Y, pose.Z, pose.W);
        }

        /// <summary>
        /// Кадры по 0,02 с; ось и деталь, °, - от времени: через сколько секунд можно ускорять. Считает настоящий
        /// <see cref="CalmWatch"/>.
        /// </summary>
        private static double CalmAt(CalmWatch watch, Func<double, double> axis, Func<double, double> bend)
        {
            double time = 0.0;
            while (time < 300.0)
            {
                Feed(watch, axis(time), bend(time));
                time += 0.02;
                if (watch.Step(0.02))
                {
                    return time;
                }
            }
            return double.NaN;
        }

        /// <summary>
        /// Конец ускорения времени (2026-11-03) - от него считается выдержка. В
        /// <c>KSP.log</c> 17:46:51,249 «Warping down» (индекс уже ноль), через секунду,
        /// в 17:46:52,250, «Unpacking».
        /// </summary>
        /// <summary>
        /// Разворот к манёвру - за час, не раньше (2026-11-11, просьба автора): дальше сперва ускорение времени с
        /// нынешней осью, до часа, потом разворот и прежний ход.
        /// </summary>
        private static void CheckCoastFirst()
        {
            Console.WriteLine("Ускорение до часа без разворота:");
            Near("разворот - за час до начала манёвра, с", Burn.TurnLead, 3600.0, 1e-9);
            True("переход через 6 д 1 ч (у автора) - сперва ускорение", Burn.CoastFirst(6.0 * 21600.0 + 3600.0));
            True("через 2 ч - сперва ускорение", Burn.CoastFirst(7200.0));
            True("через 1 ч 6 мин - ускорение на 6 мин, больше 5", Burn.CoastFirst(3960.0));
            True("через 1 ч 5 мин - ускорять 5 мин незачем, разворот сразу", !Burn.CoastFirst(3900.0));
            True("через 10 мин - разворот сразу, как прежде", !Burn.CoastFirst(600.0));
            True("срок неизвестен - разворот сразу", !Burn.CoastFirst(double.NaN));
        }

        private static void CheckWarpOver()
        {
            Console.WriteLine("Конец ускорения времени:");
            True("первую секунду ускорение набирается", !Burn.WarpOver(0.5, true, false, false));
            True("кратность не сброшена", !Burn.WarpOver(10.0, false, true, false));
            True("кратность гаснет: индекс ноль, аппарат упакован - ещё не конец", !Burn.WarpOver(10.0, true, true, false));
            True("распакован - конец", Burn.WarpOver(11.0, true, false, false));
            True("игра не стала ускорять - конец через секунду", Burn.WarpOver(1.1, true, false, false));
            True("не распаковался, а разгону пора - конец", Burn.WarpOver(11.0, true, true, true));
        }

        /// <summary>
        /// Предел угла атаки по запасу момента (2026-11-03): воздух уводит нос и забирает больше
        /// половины момента управления - предел сжимается, иначе растёт к 5°; при сбросе
        /// деталей - с нынешнего угла. Знаки - на сопротивлении детали выше и ниже центра масс.
        /// </summary>
        private static void CheckAoaGuard()
        {
            Console.WriteLine("Предел угла атаки по запасу момента:");
            const double deg = Math.PI / 180.0;
            const double dt = 0.02;
            var right = new Vec3(1.0, 0.0, 0.0);
            var nose = new Vec3(0.0, 1.0, 0.0);
            var forward = new Vec3(0.0, 0.0, 1.0);
            var torque = new Vec3(10.0, 99.0, 16.0);
            // Нос в 3° от скорости: скорость наклонена к +x, поворот вокруг velocity × nose = +z.
            var velocity = new Vec3(Math.Sin(3.0 * deg), Math.Cos(3.0 * deg), 0.0);

            var guard = new AoaGuard();
            Near("сначала предел 5°", guard.Allowed, 5.0, 1e-9);

            // Сопротивление 100 кН в 4 м выше центра масс уводит нос от скорости, ниже - возвращает.
            Vec3 drag = velocity * -100.0;
            Vec3 ahead = Vec3.Cross(new Vec3(0.0, 4.0, 0.0), drag);
            Vec3 behind = Vec3.Cross(new Vec3(0.0, -4.0, 0.0), drag);
            guard.Step(right, nose, forward, velocity, ahead, torque, dt);
            Near("деталь выше центра масс уводит нос, кН·м", guard.Away, 400.0 * Math.Sin(3.0 * deg), 1e-9);
            Near("управление вокруг оси z, кН·м", guard.Control, 16.0, 1e-9);
            guard.Reset();
            guard.Step(right, nose, forward, velocity, behind, torque, dt);
            Near("деталь ниже центра масс возвращает нос, кН·м", guard.Away, -400.0 * Math.Sin(3.0 * deg), 1e-9);
            True("устойчивой ракете предел не сжимается", !guard.Closing);
            Near("и остаётся 5°", guard.Allowed, 5.0, 1e-9);

            // Управление - вокруг той оси, что уводит нос.
            guard.Step(right, nose, forward, new Vec3(0.0, Math.Cos(3.0 * deg), Math.Sin(3.0 * deg)), new Vec3(), torque, dt);
            Near("скорость наклонена к z - управление вокруг x, кН·м", guard.Control, 10.0, 1e-9);
            guard.Step(right, nose, forward, new Vec3(0.1, 1.0, 0.1), new Vec3(), torque, dt);
            Near("наискось - сумма проекций, кН·м", guard.Control, (10.0 + 16.0) * Math.Sqrt(0.5), 1e-9);

            // Сжимается: от нынешнего угла, 2 °/с, не меньше нуля.
            guard.Reset();
            Vec3 strong = new Vec3(0.0, 0.0, 9.0);
            guard.Step(right, nose, forward, velocity, strong, torque, dt);
            True("9 кН·м из 16 - больше половины", guard.Closing);
            Near("предел - на 2 °/с ниже нынешнего угла, °", guard.Allowed, 3.0 - 2.0 * dt, 1e-9);
            guard.Step(right, nose, forward, velocity, strong, torque, dt);
            Near("дальше сжимается от предела, °", guard.Allowed, 3.0 - 4.0 * dt, 1e-9);
            for (int i = 0; i < 200; i++)
            {
                guard.Step(right, nose, forward, velocity, strong, torque, dt);
            }
            Near("не меньше нуля", guard.Allowed, 0.0, 1e-9);

            // Растёт: 1 °/с, не больше 5°. Ровно половина - ещё можно.
            guard.Step(right, nose, forward, velocity, new Vec3(0.0, 0.0, 8.0), torque, dt);
            True("ровно половина - не сжимается", !guard.Closing);
            Near("растёт на 1 °/с, °", guard.Allowed, 1.0 * dt, 1e-9);
            for (int i = 0; i < 1000; i++)
            {
                guard.Step(right, nose, forward, velocity, new Vec3(), torque, dt);
            }
            Near("не больше 5°", guard.Allowed, 5.0, 1e-9);

            // Сброс деталей.
            guard.Dropped(1.4);
            Near("сброс: предел - нынешний угол, °", guard.Allowed, 1.4, 1e-9);
            guard.Dropped(7.0);
            Near("угол больше предела - предел не растёт, °", guard.Allowed, 1.4, 1e-9);
            guard.Reset();
            guard.Dropped(7.0);
            Near("угол больше 5° - предел 5°", guard.Allowed, 5.0, 1e-9);

            // Нос точно по скорости - оси нет; момента управления нет - сжимается от любого момента.
            guard.Step(right, nose, forward, nose, strong, torque, dt);
            Near("нос по скорости: уводить некуда", guard.Away, 0.0, 1e-9);
            True("и не сжимается", !guard.Closing);
            guard.Step(right, nose, forward, velocity, strong, new Vec3(), dt);
            True("управлять нечем - сжимается", guard.Closing);
            guard.Reset();
            True("заново - не сжимается", !guard.Closing);
            Near("заново - 5°", guard.Allowed, 5.0, 1e-9);

            // Модель сброса: ступень без подвеса, маховики 16 кН·м.
            Near("без предела - кувырок, °", AoaDropTopple(false, 1.0), 90.0, 1e-9);
            True("вдвое меньше момент воздуха - держит и без предела", AoaDropTopple(false, 0.5) < 6.0);
            double held = AoaDropTopple(true, 1.0);
            True("с пределом - держит", held < 5.0);
            True("с пределом нос успевает отойти от скорости", held > 2.0);
            True("момент воздуха вдвое больше - держит", AoaDropTopple(true, 2.0) < 5.0);
            True("момент воздуха втрое больше - держит", AoaDropTopple(true, 3.0) < 5.0);
        }

        /// <summary>
        /// Сброс ускорителей у «Хватальщик-Керб-Орбита-v1», 2026-11-03: наибольший угол носа от
        /// скорости за 15 с, градусы; 90 - кувырок. Поворот в одной плоскости при постоянном
        /// напоре 20 кПа, регулятор настоящий, инерция 68 т·м², маховики 16 кН·м; профиль ниже
        /// пути, поэтому автопилот всё время просит предел. Момент воздуха на 1 кПа - из кубов
        /// сопротивления этой ступени при M 1,15; <paramref name="scale"/> - его запас.
        /// </summary>
        private static double AoaDropTopple(bool guarded, double scale)
        {
            const double deg = Math.PI / 180.0;
            const double dt = 0.02;
            const double q = 20.0;
            var regulator = new AttitudeRegulator();
            var guard = new AoaGuard();
            var torque = new Vec3(16.0, 16.0, 16.0);
            var inertia = new Vec3(68.0, 68.0, 68.0);
            var velocity = new Vec3(0.0, 1.0, 0.0);
            var forward = new Vec3(0.0, 0.0, 1.0);
            double angle = 1.4, rate = 0.0, worst = angle;
            guard.Dropped(angle);
            for (double t = 0.0; t < 15.0; t += dt)
            {
                double radians = angle * deg;
                var nose = new Vec3(Math.Sin(radians), Math.Cos(radians), 0.0);
                var right = new Vec3(Math.Cos(radians), -Math.Sin(radians), 0.0);
                double air = scale * q * AoaDropAir(angle);
                double limit = guarded
                    ? guard.Step(right, nose, forward, velocity, new Vec3(0.0, 0.0, -air), torque, dt)
                    : AscentProfile.MaxAngleOfAttack;
                Vec3 demand = regulator.Step(new Vec3((limit - angle) * deg, 0.0, 0.0), new Vec3(rate, 0.0, 0.0), torque, inertia, dt);
                rate += (demand.X * torque.X + air) / inertia.X * dt;
                angle += rate / deg * dt;
                worst = Math.Max(worst, Math.Abs(angle));
                if (worst >= 90.0)
                {
                    return 90.0;
                }
            }
            return worst;
        }

        /// <summary>Момент воздуха этой ступени на 1 кПа, кН·м, при угле <paramref name="angle"/>, градусы; плюс - уводит нос.</summary>
        private static double AoaDropAir(double angle)
        {
            double[] angles = { 0.0, 1.0, 2.0, 3.0, 5.0, 10.0, 20.0, 45.0, 90.0 };
            double[] moments = { 0.0, 0.09, 0.2, 0.36, 0.8, 2.5, 6.7, 15.0, 6.0 };
            double size = Math.Abs(angle);
            for (int i = 1; i < angles.Length; i++)
            {
                if (size <= angles[i])
                {
                    double share = (size - angles[i - 1]) / (angles[i] - angles[i - 1]);
                    return Math.Sign(angle) * (moments[i - 1] + (moments[i] - moments[i - 1]) * share);
                }
            }
            return Math.Sign(angle) * moments[moments.Length - 1];
        }

        /// <summary>
        /// Длинная связка после ускорения (2026-12-08): DSM-Dres-People развалилась через 12 с после распаковки, на
        /// доворот ~15° со скоростью SAS. Порог 40 м, доворот не быстрее 0,4°/с, покой до 30 с - в запасе перед разгоном.
        /// </summary>
        private static void CheckLongVessel()
        {
            Console.WriteLine("Длинная связка после ускорения:");
            var line = new List<Vec3> { new Vec3(0.0, 0.0, 0.0), new Vec3(0.0, 75.5, 0.0), new Vec3(3.0, 40.0, 0.0) };
            Near("длина - по самым дальним центрам деталей, м", LongVessel.Span(line), 75.5, 1e-9);
            Near("наискось - тоже, м", LongVessel.Span(new List<Vec3> { new Vec3(0.0, 0.0, 0.0), new Vec3(30.0, 40.0, 0.0) }), 50.0, 1e-9);
            Near("одна деталь - ноль", LongVessel.Span(new List<Vec3> { new Vec3(1.0, 2.0, 3.0) }), 0.0, 1e-12);
            True("DSM-Dres-People одна, 75,5 м - длинная", LongVessel.Applies(75.5));
            True("DSM-People-Sarnus, 43,7 м - длинная", LongVessel.Applies(43.7));
            True("лендер DSM, 38,8 м - нет", !LongVessel.Applies(38.8));
            True("рудовоз, 19,1 м - нет", !LongVessel.Applies(19.1));

            // В журнале 12:56:48: уход 15°, разворот 0,58°/с - ускорение кончилось за 73 с до разгона.
            Near("как было: запас 73 с (журнал 2026-12-08), с", Burn.WarpLead(15.0, 0.58), 5.0 + Burn.WarpMargin + 1.5 * 15.0 / 0.58, 1e-9);
            Near("длинная: доворот 0,4°/с и покой до 30 с, с", LongVessel.WarpLead(15.0, 0.58),
                Burn.WarpLead(15.0, 0.4) + LongVessel.HoldMax - Burn.SettleTime, 1e-9);
            True(string.Format("длинная: запас {0:0} с - на {1:0} с больше прежнего", LongVessel.WarpLead(15.0, 0.58),
                LongVessel.WarpLead(15.0, 0.58) - Burn.WarpLead(15.0, 0.58)), LongVessel.WarpLead(15.0, 0.58) > Burn.WarpLead(15.0, 0.58) + 40.0);
            Near("медленнее 0,4°/с аппарат не ускоряется: 0,2 - его", LongVessel.WarpLead(15.0, 0.2),
                Burn.WarpLead(15.0, 0.2) + LongVessel.HoldMax - Burn.SettleTime, 1e-9);
            Near("скорость не измерена - 0,4°/с", LongVessel.WarpLead(15.0, double.NaN), LongVessel.WarpLead(15.0, 0.4), 1e-9);
            Near("доворот 15° по 0,4°/с при 50 кадрах/с - за 37,5 с, кадров", 15.0 / LongVessel.Step(0.02), 1875.0, 1e-6);
        }

        /// <summary>
        /// Сосед при ускорении (2026-12-08): распакованная станция DSM-Dres-People, 1018 деталей, развалилась через
        /// 8 с после второго ускорения у сближения. Длинный распакованный сосед - ускорения нет, упакованный или короткий
        /// не мешает. С 2026-12-08 порог по длине (40 м), а не по деталям: отстыкованный ускоритель 120 деталей, 17.4 м,
        /// запрещал ускорение за 4 ч 44 мин до разгона.
        /// </summary>
        private static void CheckWarpNeighbours()
        {
            Console.WriteLine("Сосед при ускорении времени:");
            True("станция 67.8 м, распакована - не ускорять", WarpNeighbours.Blocks(67.8, false));
            True("она же упакована - ускорение её не трогает", !WarpNeighbours.Blocks(67.8, true));
            True("50 м, распакован - уже длинный (с 2026-12-08, прежде 40)", WarpNeighbours.Blocks(50.0, false));
            True("Дюнолет 51 м, распакован - не ускорять", WarpNeighbours.Blocks(51.0, false));
            True("DSM-People-Sarnus 43.7 м - ускорять можно (прежде мешал)", !WarpNeighbours.Blocks(43.7, false));
            True("Space-Hotel 49 м - ускорять можно", !WarpNeighbours.Blocks(49.0, false));
            True("ускоритель 120 деталей, 17.4 м - ускорять можно", !WarpNeighbours.Blocks(17.4, false));
            True("49.9 м - ещё короткий", !WarpNeighbours.Blocks(49.9, false));
            True("космонавт или флаг - одна деталь, длина 0", !WarpNeighbours.Blocks(0.0, false));
            True("длина не измерена - не мешает", !WarpNeighbours.Blocks(double.NaN, false));
            True("безопасный поворот, не выбирали: станция 67.8 м - включён", LongVessel.SafeTurn(null, 67.8));
            True("не выбирали: ускоритель 17.4 м - выключен", !LongVessel.SafeTurn(null, 17.4));
            True("не выбирали: 50 м - включён (порог поднят автором с 40 до 50 м)", LongVessel.SafeTurn(null, 50.0));
            True("не выбирали: DSM-People-Sarnus 43.7 м - выключен", !LongVessel.SafeTurn(null, 43.7));
            True("не выбирали: Space-Hotel 49.9 м - выключен", !LongVessel.SafeTurn(null, 49.9));
            True("автор выключил у станции 67.8 м - выключен", !LongVessel.SafeTurn(false, 67.8));
            True("автор включил у ускорителя 17.4 м - включён", LongVessel.SafeTurn(true, 17.4));

            // Переключатель виден с 40 м, а включённый автором - и короче (2026-12-10).
            True("переключатель: 14 м, не выбирали - скрыт", !LongVessel.ShowSafeTurn(null, 14.0));
            True("переключатель: 39.9 м, выключен автором - скрыт", !LongVessel.ShowSafeTurn(false, 39.9));
            True("переключатель: 40 м - виден", LongVessel.ShowSafeTurn(null, 40.0));
            True("переключатель: 17.4 м, включён автором - виден", LongVessel.ShowSafeTurn(true, 17.4));
        }

        /// <summary>
        /// Панель SAS игры (2026-12-08): Рудовоз-v4-к-Мохо с зондом RC-001S (полный SAS, все 10 режимов) остался с пустым
        /// списком режимов - панель пряталась и выключала SAS, исполнитель не мог повернуть к узлу. Разошёлся список с
        /// умениями аппарата - пересобрать.
        /// </summary>
        private static void CheckSasModes()
        {
            Console.WriteLine("Панель SAS:");
            True("пустой список при полном SAS - пересобрать", SasModes.Stale(0, 10));
            True("список полный - не трогать", !SasModes.Stale(10, 10));
            True("в списке только «держать», а зонд умеет все - пересобрать", SasModes.Stale(1, 10));
            True("пилот потерял уровень - тоже пересобрать", SasModes.Stale(10, 1));
        }

        /// <summary>
        /// Второе ускорение времени (2026-11-03): вышел из первого, смотрит на
        /// цель, размах меньше 1° 3 с - ускоряет, один раз. Прочее - ждёт начала разгона без него.
        /// </summary>
        private static void CheckLastWarp()
        {
            Console.WriteLine("Второе ускорение времени:");
            double usual = Burn.WarpLead(0.0, 0.5);
            Same("запас без ухода - 35 с", usual, 35.0);

            True("35 с до начала - годится", LastWarpWatch.Fits(35.0, usual));
            True("ожидание без первого ускорения, 40 с - годится", LastWarpWatch.Fits(40.0, usual));
            True("41 с - первое прервали", !LastWarpWatch.Fits(41.0, usual));
            True("станция с запасом 135 с довернула к 45 с - годится", LastWarpWatch.Fits(45.0, 135.0));
            True("20 с: отрезок 15 с - годится", LastWarpWatch.Fits(20.0, usual));
            True("19 с: отрезок 14 с - поздно", !LastWarpWatch.Fits(19.0, usual));

            // Ускоряют вручную, пока ждёт начала: до начала может быть сколько угодно,
            // и это не «первое прервали».
            var watch = new LastWarpWatch();
            double left = 535.5;
            True("пока идёт ускорение, рано не считается", !watch.Step(true, false, left, usual, true, 0.02) && !watch.Over);
            for (int i = 0; i < 500; i++)
            {
                watch.Step(true, false, 35.0, usual, true, 0.02);
            }
            True("упакованный не вращается, но покоем это не считается", !watch.Step(false, false, 35.0, usual, true, 0.02));
            left = 35.0;
            double at = LastWarpAt(watch, ref left, usual, 10.0, true, 0.01, 0.01);
            Near("вышел из ускорения, 3 с покоя - ускоряет за 32 с до начала, с", at, 32.0, 0.05);
            True("ускорение начато", watch.Over);
            True("третьего нет", double.IsNaN(LastWarpAt(watch, ref left, usual, 10.0, true, 0.01, 0.01)));

            // Качается больше 1°: первое ускорение тут сдавалось бы через 2 минуты, а второе не ускоряет.
            watch.Reset();
            left = 400.0;
            True("качается на 3° 7 минут - не ускоряет", double.IsNaN(LastWarpAt(watch, ref left, 400.0, 420.0, true, 3.0, 0.0)));
            True("время вышло - больше не пробует", watch.Over);
            watch.Reset();
            left = 35.0;
            True("гнётся на 3°, хотя в целом стоит, - не ускоряет", double.IsNaN(LastWarpAt(watch, ref left, usual, 15.0, true, 0.0, 3.0)));
            True("успокоился за 20 с до начала - поздно", double.IsNaN(LastWarpAt(watch, ref left, usual, 15.0, true, 0.0, 0.0)));

            // Станция ниже 100 км: первое кончилось за 135 с, доворачивает 90 с.
            watch.Reset();
            left = 135.0;
            True("пока доворачивает - не ускоряет", double.IsNaN(LastWarpAt(watch, ref left, 135.0, 90.0, false, 0.01, 0.0)));
            at = LastWarpAt(watch, ref left, 135.0, 10.0, true, 0.01, 0.0);
            Near("довернула, 3 с покоя - ускоряет за 42 с до начала, с", at, 42.0, 0.05);

            watch.Reset();
            left = 100.0;
            LastWarpAt(watch, ref left, 135.0, 2.0, true, 0.01, 0.0);
            LastWarpAt(watch, ref left, 135.0, 0.1, false, 0.01, 0.0);
            at = LastWarpAt(watch, ref left, 135.0, 10.0, true, 0.01, 0.0);
            Near("сбили с цели - покой заново, с", at, 100.0 - 2.1 - 3.0, 0.05);

            // Первое прервали: ждём без ускорения и тогда, когда до начала станет 30 с.
            watch.Reset();
            left = 1000.0;
            True("первое прервали за 1 000 с - не ускоряет",
                double.IsNaN(LastWarpAt(watch, ref left, usual, 0.1, true, 0.0, 0.0)) && watch.Over);
            left = 30.0;
            True("и за 30 с тоже", double.IsNaN(LastWarpAt(watch, ref left, usual, 10.0, true, 0.0, 0.0)));

            watch.Reset();
            True("в атмосфере - не ускоряет", !watch.Step(false, true, 35.0, usual, true, 0.02) && watch.Over);

            watch.Reset();
            left = 35.0;
            True("следующий узел - снова можно", !double.IsNaN(LastWarpAt(watch, ref left, usual, 10.0, true, 0.0, 0.0)));

            // 2026-11-04: то же правило, что у первого. Журнал 18:28: 56 с до начала без ускорения и второго
            // тоже не было, хотя раскачка 0,25°/с.
            watch.Reset();
            left = 35.0;
            at = LastWarpAt(watch, ref left, usual, 10.0, true, 0.2, 0.0);
            Near("качается на 0,2°, 0,31°/с - ускоряет за 32 с до начала, с", at, 32.0, 0.05);
            watch.Reset();
            left = 35.0;
            at = LastWarpAt(watch, ref left, usual, 10.0, true, 0.0, 0.9);
            Near("гнётся на 0,9° - 5 с окно, за 30 с, с", at, 30.0, 0.05);
            watch.Reset();
            left = 35.0;
            True("гнётся на 1,2° - без ускорения", double.IsNaN(LastWarpAt(watch, ref left, usual, 15.0, true, 0.0, 1.2)));
            // Прошлая сессия гнулась: окно стало 5 с, и настаивать на нём дальше не нужно.
            watch.Reset();
            left = 35.0;
            LastWarpAt(watch, ref left, usual, 2.0, true, 0.0, 3.0);
            at = LastWarpAt(watch, ref left, usual, 10.0, true, 0.0, 0.0);
            True("гнулся на 3° и стих - окно 5 с, через него ускоряет", !double.IsNaN(at) && at >= 27.5 && at <= 28.5);
        }

        /// <summary>
        /// Будильник посреди ускорения (2027-01-02). Числа - журнал 2027-01-01: станция у Евы, начало разгона
        /// UT 31 101 647, «Напомнить» на UT 31 101 348, ускорение встало за 3 с до паузы, и за оставшиеся 5 минут мод
        /// не ускорил ни разу.
        /// </summary>
        private static void CheckAlarmBreak()
        {
            Console.WriteLine("Будильник посреди ускорения:");
            const double alarm = 31101348.5;
            const double start = 31101647.4;
            const double lead = 35.0;
            double now = alarm - 3.0;

            True("второе ускорение тут не берётся - прежде ждал все 5 минут", !LastWarpWatch.Fits(start - now, lead));

            var brk = new AlarmBreak();
            brk.See(alarm);
            brk.See(double.NaN);
            True("будильник отзвонил и удалён - помнится", brk.Ended(now, start - now, lead) && brk.Pending);
            True("на паузе не ускоряет", !brk.Step(true, alarm, start - alarm, lead, 0.02));
            double at = BreakResumeAt(brk, ref now, start, lead, 10.0);
            Near("после будильника 3 с покоя - ускоряет снова, с после него", at - alarm, 3.0, 0.05);
            True("один раз на один будильник", !brk.Pending && double.IsNaN(BreakResumeAt(brk, ref now, start, lead, 10.0)));

            brk.Reset();
            brk.See(alarm);
            True("остановил игрок за полчаса до будильника - не повторяем",
                !brk.Ended(alarm - 1800.0, start - alarm + 1800.0, lead) && !brk.Pending);
            True("дошло до цели - повторять нечего", !brk.Ended(start - lead, lead, lead));
            brk.Reset();
            True("новое ускорение будильник прошлого не помнит", !brk.Ended(alarm, start - alarm, lead));
            brk.See(double.NaN);
            True("на пути нет будильника - не повторяем", !brk.Ended(alarm, start - alarm, lead));

            brk.See(alarm + 100.0);
            brk.See(alarm);
            True("из двух будильников первым прерывает ближний", brk.Ended(alarm - 3.0, start - alarm + 3.0, lead));
            True("паузу прокрутили вручную до начала - уже не ускоряет",
                !brk.Step(false, start - 30.0, 30.0, lead, 0.02) && !brk.Pending);
        }

        /// <summary>
        /// Кадры ожидания после будильника по 0,02 с: на каком UT пора ускорять снова; <c>NaN</c> - не пора. Аппарат стоит.
        /// </summary>
        private static double BreakResumeAt(AlarmBreak brk, ref double now, double start, double lead, double seconds)
        {
            int steps = (int)Math.Round(seconds / 0.02);
            for (int i = 0; i < steps; i++)
            {
                now += 0.02;
                Feed(brk.Calm, Sway(0.0, 2.0, now), Sway(0.0, 2.0, now));
                if (brk.Step(false, now, start - now, lead, 0.02))
                {
                    return now;
                }
            }
            return double.NaN;
        }

        /// <summary>
        /// Кадры ожидания по 0,02 с, <paramref name="seconds"/> с: сколько секунд до
        /// начала осталось, когда пора ускорять; <c>NaN</c> - не пора. Размах оси и детали, °, период 2 с.
        /// </summary>
        private static double LastWarpAt(LastWarpWatch watch, ref double left, double lead, double seconds, bool onTarget,
            double axis, double bend)
        {
            int steps = (int)Math.Round(seconds / 0.02);
            for (int i = 0; i < steps; i++)
            {
                left -= 0.02;
                Feed(watch.Calm, Sway(axis, 2.0, left), Sway(bend, 2.0, left));
                if (watch.Step(false, false, left, lead, onTarget, 0.02))
                {
                    return left;
                }
            }
            return double.NaN;
        }

        /// <summary>
        /// Возврат с луны (2026-11-01): перицентр у Кербина 35 км. Муна - на
        /// экваторе, Минмус - под 6°, долгота узла 78°. Аппарат на круговой
        /// 30 км у Муны (по экватору и под 40°) и у Минмуса (по экватору).
        /// </summary>
        private static void CheckMoonReturn()
        {
            Console.WriteLine("Возврат с луны:");
            const double minmusMu = 1.7658e9;
            const double minmusSphere = 2247428.4;
            double target = KerbinRadius + 35000.0;
            var mun = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = MunSma, MeanAnomalyAtEpoch = 1.7 };

            // С экваториальной орбиты у Муны: на границе её сферы нужно 543 − 172 =
            // 371 м/с относительно Муны; сфера конечна - настоящая v∞ =
            // √(371² − 2μ/r_сферы) = 290 м/с, разгон √(290² + 2μ/r) − v_круг =
            // 807 − 532 ≈ 275 м/с.
            ReturnLeg flat = Leg(MunMu, MunSphere, mun.StateAt, 230000.0, 0.0, target);
            ReturnPlan plain = MoonReturn.Plan(flat, 60.0, false);
            ReturnPlan level = MoonReturn.Plan(flat, 60.0, true);
            True("с Муны: обычный возврат найден", plain != null && plain.Converged);
            Near("с Муны: перицентр у Кербина, км", (plain.Periapsis - KerbinRadius) / 1000.0, 35.0, 0.1);
            True(string.Format("с Муны: {0:0.0} м/с - около 275", plain.DeltaV.Length),
                Math.Abs(plain.DeltaV.Length - 275.0) < 5.0);
            True(string.Format("с Муны: наклонение у Кербина {0:0.00}° - Муна на экваторе", plain.Inclination),
                plain.Inclination < 1.0);
            True(string.Format("с Муны, с наклонением 0: {0:0.00}°", level != null ? level.Inclination : double.NaN),
                level != null && level.Converged && level.Inclination < MoonReturn.Flat);
            Near("с Муны: с наклонением 0 - тот же Δv, м/с", level.DeltaV.Length, plain.DeltaV.Length, 2.0);

            // Орбита у Муны под 40°: обычный - в её плоскости, у Кербина около 40°.
            // С наклонением 0 - с поворотом плоскости в узле орбиты: гипербола из
            // точки вне экватора выходит из сферы над ним на прицельное расстояние.
            // В узле √(807² + 532² − 2·807·532·cos 40°) ≈ 526 м/с.
            ReturnLeg tilted = Leg(MunMu, MunSphere, mun.StateAt, 230000.0, 40.0, target);
            ReturnPlan cheap = MoonReturn.Plan(tilted, 60.0, false);
            ReturnPlan zero = MoonReturn.Plan(tilted, 60.0, true);
            True(string.Format("орбита под 40°: обычный {0:0.0} м/с, у Кербина {1:0.0}°",
                cheap != null ? cheap.DeltaV.Length : double.NaN, cheap != null ? cheap.Inclination : double.NaN),
                cheap != null && cheap.Converged);
            True(string.Format("орбита под 40°: с наклонением 0 - {0:0.0} м/с, {1:0.000}°, вылет через {2:0.0} ч: "
                               + "поворот в узле, около 526",
                zero != null ? zero.DeltaV.Length : double.NaN, zero != null ? zero.Inclination : double.NaN,
                zero != null ? (zero.BurnTime - 60.0) / 3600.0 : double.NaN),
                zero != null && zero.Converged && zero.Inclination < MoonReturn.Flat
                && zero.DeltaV.Length > cheap.DeltaV.Length + 100.0 && zero.DeltaV.Length < 560.0);

            // Минмус под 6°: обычный - сразу, у Кербина около 6°; с наклонением 0 -
            // выход из сферы на узле орбиты Минмуса: ждать, но почти без лишнего Δv.
            var minmus = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = 47000000.0, Inclination = 6.0, Lan = 78.0,
                ArgumentOfPeriapsis = 38.0, MeanAnomalyAtEpoch = 0.9,
            };
            ReturnLeg far = Leg(minmusMu, minmusSphere, minmus.StateAt, 90000.0, 0.0, target);
            ReturnPlan now = MoonReturn.Plan(far, 60.0, false);
            ReturnPlan node = MoonReturn.Plan(far, 60.0, true);
            True(string.Format("с Минмуса: обычный {0:0.0} м/с, у Кербина {1:0.0}°",
                now != null ? now.DeltaV.Length : double.NaN, now != null ? now.Inclination : double.NaN),
                now != null && now.Converged && now.Inclination > 2.0);
            True(string.Format("с Минмуса, с наклонением 0: {0:0.0} м/с, {1:0.000}°, вылет через {2:0.0} ч",
                node != null ? node.DeltaV.Length : double.NaN, node != null ? node.Inclination : double.NaN,
                node != null ? (node.BurnTime - 60.0) / 3600.0 : double.NaN),
                node != null && node.Converged && node.Inclination < MoonReturn.Flat);
            True("с Минмуса: ждать меньше полувитка Минмуса", node.BurnTime - 60.0 < 0.5 * minmus.Period);
            Near("с Минмуса: с наклонением 0 - почти тот же Δv, м/с", node.DeltaV.Length, now.DeltaV.Length, 10.0);
            Near("с Минмуса: перицентр у Кербина, км", (node.Periapsis - KerbinRadius) / 1000.0, 35.0, 0.1);

            CheckReturnCrossing(mun, minmus, minmusMu, minmusSphere, target);
        }

        /// <summary>
        /// Другой спутник на пути возврата (2026-11-03): возврат с Минмуса за 159,4 м/с
        /// прошёл через сферу Муны, и пролёт меняет курс. Орбиты - настоящие, сдвигается
        /// только момент: с круговой 90 км от центра Минмуса в момент <c>through</c>
        /// ближайший отлёт проходит в 416 км от центра Муны, а через 2 витка - в 3 335 км,
        /// за запасом 1,25·2 430 = 3 037. В сферу заходят около 6 % отлётов.
        /// </summary>
        private static void CheckReturnCrossing(KeplerOrbit mun, KeplerOrbit minmus, double minmusMu, double minmusSphere,
            double target)
        {
            Console.WriteLine("Возврат с луны: другой спутник на пути:");
            CheckStretchedPath();

            var others = new[] { new Satellite { Id = "Mun", Orbit = mun.StateAt, Sphere = MunSphere } };
            var huge = new[] { new Satellite { Id = "Big", Orbit = mun.StateAt, Sphere = 1e9 } };
            ReturnLeg bare = Leg(minmusMu, minmusSphere, minmus.StateAt, 90000.0, 0.0, target);
            ReturnLeg guarded = Leg(minmusMu, minmusSphere, minmus.StateAt, 90000.0, 0.0, target);
            guarded.Satellites = others;
            ReturnLeg hopeless = Leg(minmusMu, minmusSphere, minmus.StateAt, 90000.0, 0.0, target);
            hopeless.Satellites = huge;

            const double through = 138060.0;
            ReturnPlan straight = MoonReturn.Plan(bare, through, false);
            ReturnPlan moved = MoonReturn.Plan(guarded, through, false);
            Near("обычный: без обхода путь у самой Муны, км", ReturnGap(bare, straight, mun) / 1000.0, 416.0, 20.0);
            True("обычный: без обхода пометок нет", straight.Avoided == null && straight.Crossed == null);
            Same("обычный: узел перенесён из-за неё", moved.Avoided, "Mun");
            True("обычный: чистый виток нашёлся", moved.Crossed == null);
            Near("обычный: перенос на 2 витка, с", moved.Shift, 2.0 * guarded.ParkingPeriod, 60.0);
            Near("обычный: перенос - разница моментов, с", moved.Shift, moved.BurnTime - straight.BurnTime, 1e-6);
            True(string.Format("обычный: путь в {0:0} км от Муны - дальше 1,25 её сферы", ReturnGap(guarded, moved, mun) / 1000.0),
                ReturnGap(guarded, moved, mun) > 1.25 * MunSphere);
            True("обычный: сошлось", moved.Converged);
            Near("обычный: перицентр у Кербина, км", (moved.Periapsis - KerbinRadius) / 1000.0, 35.0, 0.1);
            Near("обычный: цена почти та же, м/с", moved.DeltaV.Length, straight.DeltaV.Length, 1.0);

            // Путь и так чист - ничего не меняется.
            const double clean = 60.0;
            ReturnPlan alone = MoonReturn.Plan(bare, clean, false);
            ReturnPlan beside = MoonReturn.Plan(guarded, clean, false);
            True(string.Format("чистый путь: в {0:0} км от Муны", ReturnGap(bare, alone, mun) / 1000.0),
                ReturnGap(bare, alone, mun) > 1.25 * MunSphere);
            True("чистый путь: не переносится", beside.Avoided == null && beside.Crossed == null && beside.Shift == 0.0);
            Near("чистый путь: тот же момент, с", beside.BurnTime, alone.BurnTime, 1e-6);
            Near("чистый путь: тот же импульс, м/с", (beside.DeltaV - alone.DeltaV).Length, 0.0, 1e-9);

            // Чистого витка нет - узел ближайшего с пометкой. «Спутник» со сферой больше всего пути.
            beside = MoonReturn.Plan(hopeless, clean, false);
            Same("чистого витка нет: пометка", beside.Crossed, "Big");
            True("чистого витка нет: не перенесён", beside.Avoided == null && beside.Shift == 0.0);
            Near("чистого витка нет: ближайший виток, с", beside.BurnTime, alone.BurnTime, 1e-6);

            // С наклонением 0 занят лучший вылет - следующий по цене. Обычно он рядом: поиск по
            // моменту импульса находит 0° на соседних моментах того же витка (2026-11-04,
            // раньше ждать приходилось следующего прохода экватора, 150 или 300 часов).
            // В момент 7 810 572 с лучший вылет идёт в 558 км от Муны, а через минуту - мимо.
            const double crossed = 7810572.0;
            ReturnPlan level = MoonReturn.Plan(bare, crossed, true);
            ReturnPlan waited = MoonReturn.Plan(guarded, crossed, true);
            Near("с наклонением 0: без обхода путь у самой Муны, км", ReturnGap(bare, level, mun) / 1000.0, 558.0, 20.0);
            Same("с наклонением 0: узел перенесён из-за неё", waited.Avoided, "Mun");
            True("с наклонением 0: чистый вылет нашёлся", waited.Crossed == null);
            True(string.Format("с наклонением 0: перенос на {0:0} с - тот же виток", waited.Shift), waited.Shift < guarded.ParkingPeriod);
            True(string.Format("с наклонением 0: путь в {0:0} км от Муны - дальше 1,25 её сферы", ReturnGap(guarded, waited, mun) / 1000.0),
                ReturnGap(guarded, waited, mun) > 1.25 * MunSphere);
            True(string.Format("с наклонением 0: {0:0.0} м/с, {1:0.000}° - сошлось", waited.DeltaV.Length, waited.Inclination),
                waited.Converged && waited.Inclination < MoonReturn.Flat);

            // Занято всё окно у узла: в момент 11 042 508 с лучшие в 129 км от Муны - следующий
            // оборот Минмуса, цена выше, но не больше полутора раз.
            const double blocked = 11042508.0;
            level = MoonReturn.Plan(bare, blocked, true);
            waited = MoonReturn.Plan(guarded, blocked, true);
            Near("занято всё окно: без обхода путь у самой Муны, км", ReturnGap(bare, level, mun) / 1000.0, 129.0, 20.0);
            Same("занято всё окно: узел перенесён", waited.Avoided, "Mun");
            Near("занято всё окно: перенос - оборот Минмуса, ч", waited.Shift / 3600.0, minmus.Period / 3600.0, 1.0);
            True(string.Format("занято всё окно: {0:0.0} м/с вместо {1:0.0}", waited.DeltaV.Length, level.DeltaV.Length),
                waited.Converged && waited.DeltaV.Length <= 1.5 * level.DeltaV.Length);
            True(string.Format("занято всё окно: путь в {0:0} км от Муны", ReturnGap(guarded, waited, mun) / 1000.0),
                ReturnGap(guarded, waited, mun) > 1.25 * MunSphere);

            level = MoonReturn.Plan(bare, clean, true);

            const double free = 400000.0;
            alone = MoonReturn.Plan(bare, free, true);
            beside = MoonReturn.Plan(guarded, free, true);
            True("с наклонением 0: чистый путь не переносится", beside.Avoided == null && beside.Crossed == null);
            Near("с наклонением 0: чистый путь - тот же момент, с", beside.BurnTime, alone.BurnTime, 1e-6);
            beside = MoonReturn.Plan(hopeless, clean, true);
            Same("с наклонением 0: чистого прохода нет - пометка", beside.Crossed, "Big");
            Near("с наклонением 0: чистого прохода нет - ближний проход, с", beside.BurnTime, level.BurnTime, 1e-6);

            CheckReturnFromEquator(mun, target);
            CheckReturnCost(minmus, minmusMu, minmusSphere, target, others, huge);
        }

        /// <summary>
        /// Путь сквозь сферу другого спутника считается <see cref="Conic.Propagate"/>, а на
        /// вытянутом эллипсе (путь с Минмуса, e = 0,974, старт до апоцентра) Ньютон улетал:
        /// до 17 точек из 4 000 оказывались за 10¹⁶ км (2026-11-03). Сверка - обратной задачей,
        /// без уравнения Кеплера: через сколько секунд орбита приходит в найденную точку.
        /// </summary>
        private static void CheckStretchedPath()
        {
            var ellipse = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = 24387000.0, Eccentricity = 0.97396, MeanAnomalyAtEpoch = 2.651,
            };
            OrbitShape shape = ShapeAt(ellipse, 0.0);
            double late = 0.0;
            double farthest = 0.0;
            for (int k = 1; k <= 4000; k++)
            {
                double dt = 232711.0 * k / 4000.0;
                Vec3 r, v;
                Conic.Propagate(shape.Position, shape.Velocity, KerbinMu, dt, out r, out v);
                late = Math.Max(late, Math.Abs(shape.NextAnomaly(shape.AnomalyOf(r), 0.0) - dt));
                farthest = Math.Max(farthest, r.Length);
            }
            Near("вытянутый эллипс: каждая точка пути - на своём времени, с", late, 0.0, 1.0);
            True("вытянутый эллипс: ни одна точка не дальше апоцентра", farthest <= shape.Apoapsis * (1.0 + 1e-6));
        }

        /// <summary>
        /// С наклонением 0 от луны на экваторе. У Кербина с Муны путь никого не встречает:
        /// спутник внутри орбиты Муны - придуманный, 6 000 км от центра, сфера 500 км.
        /// </summary>
        private static void CheckReturnFromEquator(KeplerOrbit mun, double target)
        {
            // По экватору: все вылеты в цену, занят ближайший - следующий виток.
            var inner = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = 6000000.0, MeanAnomalyAtEpoch = 0.3 };
            const double sphere = 500000.0;
            var blocking = new[] { new Satellite { Id = "Inner", Orbit = inner.StateAt, Sphere = sphere } };
            ReturnLeg bare = Leg(MunMu, MunSphere, mun.StateAt, 230000.0, 0.0, target);
            ReturnLeg guarded = Leg(MunMu, MunSphere, mun.StateAt, 230000.0, 0.0, target);
            guarded.Satellites = blocking;
            const double through = 55260.0;
            ReturnPlan straight = MoonReturn.Plan(bare, through, true);
            ReturnPlan moved = MoonReturn.Plan(guarded, through, true);
            Near("с Муны по экватору: без обхода путь у спутника, км", ReturnGap(bare, straight, inner) / 1000.0, 342.0, 20.0);
            Same("с Муны по экватору: узел перенесён из-за него", moved.Avoided, "Inner");
            True(string.Format("с Муны по экватору: путь в {0:0} км - дальше 1,25 его сферы", ReturnGap(guarded, moved, inner) / 1000.0),
                ReturnGap(guarded, moved, inner) > 1.25 * sphere);
            True("с Муны по экватору: сошлось, 0°", moved.Converged && moved.Inclination < MoonReturn.Flat);
            Near("с Муны по экватору: цена та же, м/с", moved.DeltaV.Length, straight.DeltaV.Length, 1.0);

            // С орбиты под 40° лучший вылет - из узла орбиты аппарата, в 14,3 ч: 517 м/с.
            // Спутник на его пути. Следующий по цене из посчитанных - 1 258 м/с, а тот же
            // узел на соседних витках - 518–540. Они раньше лучшего: узел не перенесён.
            inner = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = 6000000.0, MeanAnomalyAtEpoch = 1.6 };
            blocking = new[] { new Satellite { Id = "Inner", Orbit = inner.StateAt, Sphere = sphere } };
            bare = Leg(MunMu, MunSphere, mun.StateAt, 230000.0, 40.0, target);
            guarded = Leg(MunMu, MunSphere, mun.StateAt, 230000.0, 40.0, target);
            guarded.Satellites = blocking;
            straight = MoonReturn.Plan(bare, 60.0, true);
            moved = MoonReturn.Plan(guarded, 60.0, true);
            True(string.Format("под 40°: без обхода путь в {0:0} км от спутника", ReturnGap(bare, straight, inner) / 1000.0),
                ReturnGap(bare, straight, inner) < sphere);
            True(string.Format("под 40°: {0:0.0} м/с, вылет через {1:0.0} ч - соседний виток, а не другой узел",
                    moved.DeltaV.Length, (moved.BurnTime - 60.0) / 3600.0),
                moved.Converged && moved.Inclination < MoonReturn.Flat && moved.DeltaV.Length < 560.0);
            True(string.Format("под 40°: путь в {0:0} км - дальше 1,25 его сферы", ReturnGap(guarded, moved, inner) / 1000.0),
                ReturnGap(guarded, moved, inner) > 1.25 * sphere);
            True("под 40°: вылет раньше лучшего - это не перенос, пометок нет",
                moved.BurnTime < straight.BurnTime && moved.Avoided == null && moved.Shift == 0.0 && moved.Crossed == null);

            // Чисто только с четвёртого витка после лучшего, а там 1 314 м/с вместо 517: за
            // такую цену не обходят, и узел ждёт витка подешевле - через полувиток Муны.
            // «Спутник» закрывает собой всё, пока не выйдет время, а потом он далеко.
            double opens = straight.Exit + 3.5 * guarded.ParkingPeriod;
            OrbitState until = (double t, out Vec3 r, out Vec3 v) =>
            {
                r = t < opens ? new Vec3() : new Vec3(1e12, 0.0, 0.0);
                v = new Vec3();
            };
            guarded = Leg(MunMu, MunSphere, mun.StateAt, 230000.0, 40.0, target);
            guarded.Satellites = new[] { new Satellite { Id = "Late", Orbit = until, Sphere = 1e9 } };
            moved = MoonReturn.Plan(guarded, 60.0, true);
            Same("под 40°: дорогие витки пропущены - узел перенесён", moved.Avoided, "Late");
            True(string.Format("под 40°: дорогие витки пропущены - {0:0.0} м/с, на {1:0.0} витка позже",
                    moved.DeltaV.Length, moved.Shift / guarded.ParkingPeriod),
                moved.DeltaV.Length <= 1.5 * straight.DeltaV.Length && moved.Shift > 4.0 * guarded.ParkingPeriod);

            // Дешёвых витков нет до самого конца поиска - узел лучшего с пометкой.
            opens = straight.Exit + 45.0 * guarded.ParkingPeriod;
            moved = MoonReturn.Plan(guarded, 60.0, true);
            Same("под 40°: дешёвых чистых витков нет - пометка", moved.Crossed, "Late");
            Near("под 40°: дешёвых чистых витков нет - узел лучшего, с", moved.BurnTime, straight.BurnTime, 1e-6);
        }

        /// <summary>
        /// Обе цены считаются на странице раз в 2 с, поэтому цена расчёта под присмотром -
        /// в вызовах орбит, без часов: они одни и те же на любой машине, а в игре такой
        /// вызов дороже всего остального. Проверка чистого пути - 484 вызова на спутник.
        /// </summary>
        private static void CheckReturnCost(KeplerOrbit minmus, double minmusMu, double minmusSphere, double target,
            Satellite[] others, Satellite[] huge)
        {
            ReturnLeg bare = Counted(Leg(minmusMu, minmusSphere, minmus.StateAt, 90000.0, 0.0, target), null);
            ReturnLeg guarded = Counted(Leg(minmusMu, minmusSphere, minmus.StateAt, 90000.0, 0.0, target), others);
            ReturnLeg hopeless = Counted(Leg(minmusMu, minmusSphere, minmus.StateAt, 90000.0, 0.0, target), huge);

            int plain = OrbitCalls(bare, 60.0, false);
            int plainChecked = OrbitCalls(guarded, 60.0, false);
            True(string.Format("расчёт: обычный, чистый путь - {0} вызовов орбит, с проверкой {1}", plain, plainChecked),
                plainChecked - plain <= 500);
            int level = OrbitCalls(bare, 400000.0, true);
            int levelChecked = OrbitCalls(guarded, 400000.0, true);
            True(string.Format("расчёт: с наклонением 0, чистый путь - {0}, с проверкой {1}", level, levelChecked),
                levelChecked - level <= 500);
            int moved = OrbitCalls(guarded, 138060.0, false);
            True(string.Format("расчёт: обычный, перенос на 2 витка - {0}", moved), moved < 2 * plain + 2000);
            int waited = OrbitCalls(guarded, 60.0, true);
            True(string.Format("расчёт: с наклонением 0, следующий проход - {0}", waited), waited < 15000);

            var watch = System.Diagnostics.Stopwatch.StartNew();
            int worstPlain = OrbitCalls(hopeless, 60.0, false);
            watch.Stop();
            True(string.Format("расчёт: обычный, 40 витков без чистого - {0}, {1} мс", worstPlain, watch.ElapsedMilliseconds),
                worstPlain < 75000);
            watch.Restart();
            int worstLevel = OrbitCalls(hopeless, 60.0, true);
            watch.Stop();
            True(string.Format("расчёт: с наклонением 0, 7 проходов без чистого - {0}, {1} мс", worstLevel, watch.ElapsedMilliseconds),
                worstLevel < 75000);
        }

        private static int _orbitCalls;

        /// <summary>Сколько раз расчёт возврата спросил орбиты.</summary>
        private static int OrbitCalls(ReturnLeg leg, double earliest, bool flat)
        {
            _orbitCalls = 0;
            MoonReturn.Plan(leg, earliest, flat);
            return _orbitCalls;
        }

        /// <summary>Те же орбиты возврата со счётчиком вызовов и со спутниками <paramref name="satellites"/>.</summary>
        private static ReturnLeg Counted(ReturnLeg leg, Satellite[] satellites)
        {
            leg.Parking = Counted(leg.Parking);
            leg.Moon = Counted(leg.Moon);
            if (satellites != null)
            {
                leg.Satellites = new Satellite[satellites.Length];
                for (int i = 0; i < satellites.Length; i++)
                {
                    leg.Satellites[i] = new Satellite
                    {
                        Id = satellites[i].Id,
                        Orbit = Counted(satellites[i].Orbit),
                        Sphere = satellites[i].Sphere,
                    };
                }
            }
            return leg;
        }

        private static OrbitState Counted(OrbitState orbit)
        {
            return (double t, out Vec3 r, out Vec3 v) =>
            {
                _orbitCalls++;
                orbit(t, out r, out v);
            };
        }

        /// <summary>Ближайшее сближение пути с телом от выхода из сферы луны до перицентра у планеты, м.</summary>
        private static double ReturnGap(ReturnLeg leg, ReturnPlan plan, KeplerOrbit body)
        {
            Vec3 r, v, rx, vx, moon, moonSpeed;
            leg.Parking(plan.BurnTime, out r, out v);
            Conic.Propagate(r, v + plan.DeltaV, leg.MoonMu, plan.Exit - plan.BurnTime, out rx, out vx);
            leg.Moon(plan.Exit, out moon, out moonSpeed);
            return Closest(moon + rx, moonSpeed + vx, plan.Exit, plan.Arrival, body);
        }

        /// <summary>
        /// Возврат к планете (2026-11-01): станция автора после выхода из сферы
        /// Кербина и торможения, орбита вокруг Солнца из сохранения - большая
        /// полуось 12,80 млн км против 13,60 у Кербина, эксцентриситет 0,059,
        /// апоцентр у орбиты Кербина. Игра строила узел через 10 лет; автор
        /// нашёл встречу сам - около 300 м/с по ходу. Сутки Кербина - 6 ч.
        /// </summary>
        private static void CheckPlanetReturn()
        {
            Console.WriteLine("Возврат к планете:");
            const double sunMu = 1.1723328e18;
            const double kerbinSphere = 84159286.0;
            const double now = 11890590.871889368;
            const double day = 21600.0;
            var kerbin = new KeplerOrbit { Mu = sunMu, SemiMajorAxis = 13599840256.0, MeanAnomalyAtEpoch = 3.14 };
            var station = new KeplerOrbit
            {
                Mu = sunMu, SemiMajorAxis = 12796237295.821346, Eccentricity = 0.059316883489789578,
                Inclination = 0.075138527269099656, Lan = 264.49406958674416,
                ArgumentOfPeriapsis = 191.76601543786342, MeanAnomalyAtEpoch = 3.307925746702995, Epoch = now,
            };
            var leg = new HomeLeg
            {
                Vessel = station.StateAt,
                CenterMu = sunMu,
                Planet = kerbin.StateAt,
                PlanetPeriod = kerbin.Period,
                PlanetMu = KerbinMu,
                PlanetSphere = kerbinSphere,
                Periapsis = KerbinRadius + 35000.0,
            };

            // В сохранении станция ещё у самой границы сферы; узел - через 20
            // суток, когда она отошла: так и бывает, пока заметишь.
            Vec3 sr, sv, kr, kv;
            station.StateAt(now, out sr, out sv);
            kerbin.StateAt(now, out kr, out kv);
            double nearby = (sr - kr).Length;
            double earliest = now + 20.0 * day;
            station.StateAt(earliest, out sr, out sv);
            kerbin.StateAt(earliest, out kr, out kv);
            True(string.Format("в сохранении до Кербина {0:0} км при сфере {1:0}, через 20 суток - {2:0}",
                nearby / 1000.0, kerbinSphere / 1000.0, (sr - kr).Length / 1000.0),
                (sr - kr).Length > 2.0 * kerbinSphere);

            var watch = System.Diagnostics.Stopwatch.StartNew();
            List<HomeOption> options = PlanetReturn.Plan(leg, earliest);
            watch.Stop();
            True(string.Format("вариантов {0}, расчёт {1} мс", options.Count, watch.ElapsedMilliseconds),
                options.Count >= 2);
            CheckHomeRows(leg, station, earliest, options);
            HomeOption cheap = options[options.Count - 1];
            True(string.Format("самый дешёвый - {0:0} м/с, около 300, как нашёл автор", cheap.DeltaV.Length),
                cheap.Kind == HomeKind.Cheapest && cheap.DeltaV.Length > 200.0 && cheap.DeltaV.Length < 400.0);

            // Случай 2026-12-22: только что вышел из сферы, узел через полчаса.
            // Строками были сроки «53 суток», хотя вход - через часы, и быстрее
            // не предлагалось ничего.
            double soon = now + 1934.0;
            List<HomeOption> close = PlanetReturn.Plan(leg, soon);
            CheckHomeRows(leg, station, soon, close);
            True(string.Format("у границы сферы строк {0}, средняя входит через {1:0.0} ч после узла",
                    close.Count, (close[1].Entry - soon) / 3600.0),
                close.Count == 4 && close[1].Kind == HomeKind.Middle && PlanetReturn.Default(close) == 1
                && close[1].Entry - soon < 2.0 * 3600.0 && close[0].Entry - soon < 3600.0);

            // Центр - не обязательно Солнце: аппарат вокруг Кербина в 0,4 рад
            // впереди Муны, на орбите чуть выше её, - назад к Муне на 20 км.
            var mun = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = MunSma, MeanAnomalyAtEpoch = 1.7 };
            var drifter = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = MunSma * 1.05, Eccentricity = 0.02, MeanAnomalyAtEpoch = 2.1,
            };
            var back = new HomeLeg
            {
                Vessel = drifter.StateAt,
                CenterMu = KerbinMu,
                Planet = mun.StateAt,
                PlanetPeriod = mun.Period,
                PlanetMu = MunMu,
                PlanetSphere = MunSphere,
                Periapsis = MunRadius + 20000.0,
            };
            List<HomeOption> munOptions = PlanetReturn.Plan(back, 60.0);
            bool aimed = munOptions.Count > 0;
            string list = "";
            foreach (HomeOption option in munOptions)
            {
                aimed &= option.Aimed && Math.Abs(option.Periapsis - back.Periapsis) <= 1e-3 * back.Periapsis;
                list += string.Format(" {0:0.0} ч - {1:0.0} м/с;", (option.Entry - 60.0) / 3600.0, option.DeltaV.Length);
            }
            True("к Муне вокруг Кербина:" + list, aimed);
        }

        /// <summary>Возврат с круговой орбиты радиуса <paramref name="radius"/> под <paramref name="tilt"/>° к экватору луны.</summary>
        private static ReturnLeg Leg(double mu, double sphere, OrbitState moon, double radius, double tilt, double target)
        {
            double speed = Math.Sqrt(mu / radius);
            double t = tilt * Math.PI / 180.0;
            OrbitShape parking = OrbitShape.Of(new Vec3(radius, 0.0, 0.0),
                new Vec3(0.0, speed * Math.Cos(t), speed * Math.Sin(t)), mu, 0.0);
            return new ReturnLeg
            {
                Parking = parking.StateAt,
                ParkingPeriod = parking.Period,
                MoonMu = mu,
                MoonSphere = sphere,
                Moon = moon,
                PlanetMu = KerbinMu,
                Axis = new Vec3(0.0, 0.0, 1.0),
                Periapsis = target,
            };
        }

        /// <summary>Шаги по 0,02 с с тем же размахом оси и детали, °, период 2 с, - <paramref name="seconds"/> с; <c>true</c> - можно ускорять.</summary>
        private static bool Watch(CalmWatch watch, double axis, double bend, double seconds)
        {
            bool ready = false;
            int steps = (int)Math.Round(seconds / 0.02);
            for (int i = 0; i < steps; i++)
            {
                double time = i * 0.02;
                Feed(watch, Sway(axis, 2.0, time), Sway(bend, 2.0, time));
                ready = watch.Step(0.02);
            }
            return ready;
        }

        /// <summary>Строки возврата: каждая следующая позже и дешевле, в своём пределе цены, входит в сферу с заданным перицентром.</summary>
        private static void CheckHomeRows(HomeLeg leg, KeplerOrbit station, double earliest, List<HomeOption> options)
        {
            double cheapest = options[options.Count - 1].DeltaV.Length;
            HomeOption previous = null;
            foreach (HomeOption option in options)
            {
                Vec3 r, v;
                station.StateAt(option.BurnTime, out r, out v);
                double limit = option.Kind == HomeKind.Cheapest
                    ? cheapest
                    : cheapest * (1.0 + PlanetReturn.Overpay[(int)option.Kind]);
                True(string.Format("{0}: {1:0.0} м/с (+{2:0}), узел через {3:0.0} ч, вход через {4:0.0} ч, скорость там "
                                   + "{5:0} м/с, перицентр {6:0.00} км",
                        option.Kind, option.DeltaV.Length, option.Extra, (option.BurnTime - earliest) / 3600.0,
                        (option.Entry - earliest) / 3600.0, option.Speed, (option.Periapsis - KerbinRadius) / 1000.0),
                    option.Aimed && option.Entry > option.BurnTime && option.DeltaV.Length <= limit + 1e-9
                    && (previous == null || option.Entry > previous.Entry && option.DeltaV.Length < previous.DeltaV.Length));
                previous = option;
            }
        }

        /// <summary>
        /// Отлёт несколькими узлами: случай из сохранения - аппарат на 80 км у
        /// Кербина, окно к Плоцку, один узел ≈ 2 630 м/с, Муна и Минмус рядом
        /// (оснастка та же, что у проверок наведения узла). Станция: 100 т,
        /// 216 кН, Isp 800 с - 2,16 м/с², как у той, что разгонялась 20 минут.
        /// </summary>
        private static void CheckKicks()
        {
            Console.WriteLine("Отлёт несколькими узлами:");

            const double sunMu = 1.1723328e18;
            const double kerbinSphere = 84159286.0;
            const double minmusSphere = 2247428.4;
            const double plockMu = 51844895008.2;
            const double now = 11206874.156767886;
            var kerbin = new KeplerOrbit { Mu = sunMu, SemiMajorAxis = 13599840256.0, MeanAnomalyAtEpoch = 3.14 };
            var plock = new KeplerOrbit
            {
                Mu = sunMu, SemiMajorAxis = 535833706086.0, Eccentricity = 0.26, Inclination = 6.15,
                Lan = 260.0, ArgumentOfPeriapsis = 50.0, MeanAnomalyAtEpoch = 0.0, Epoch = 213.0,
            };
            var mun = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = MunSma, MeanAnomalyAtEpoch = 1.7 };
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
            var windowLeg = new TransferLeg
            {
                From = kerbin, To = plock, FromMu = KerbinMu, FromParkingRadius = 680000.0,
                ToMu = plockMu, ToParkingRadius = 203200.0,
            };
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
                FromMu = KerbinMu, FromSphere = kerbinSphere, From = kerbin.StateAt,
                To = plock.StateAt, ToMu = plockMu, ToPeriapsis = 203200.0, CenterMu = sunMu,
                Satellites = new[]
                {
                    new Satellite { Id = "Mun", Orbit = mun.StateAt, Sphere = MunSphere },
                    new Satellite { Id = "Minmus", Orbit = minmus.StateAt, Sphere = minmusSphere },
                },
            };
            // Предел апоцентра - ниже сферы Муны с запасом в четверть: 12 000 − 1,25 · 2 430 км.
            double limit = MunSma - 1.25 * MunSphere;
            var station = new[] { new BurnStage(6000.0, Burn.Duration(6000.0, 100.0, 216.0, 800.0), 100.0, 216.0, 800.0) };

            EjectionTrouble trouble;
            KickChain chain = Kicks.Plan(leg, departure, arrival, earliest, station, limit, out trouble);
            True("станция: цепочка построена", chain != null && chain.IsChain);
            if (chain == null || !chain.IsChain)
            {
                Console.WriteLine();
                return;
            }
            Console.WriteLine(string.Format(
                "    разгонов {0}, поворот плоскости {1}; всего {2:0} м/с (с потерями {3:0}), один узел {4:0} (с потерями {5:0}); апоцентр {6:0} км, отлёт через {7:0.0} ч",
                chain.Kicks, chain.Plane ? "есть" : "нет", chain.Total, chain.TotalLong, chain.Single, chain.SingleLong,
                chain.Apoapsis / 1000.0, (chain.Departure - now) / 3600.0));
            True("разгонов от 2 до 8", chain.Kicks >= 2 && chain.Kicks <= Kicks.MaxKicks);
            True("апоцентр ниже сферы Муны с запасом", chain.Apoapsis <= limit + 1000.0);
            True("с потерями цепочка дешевле одного узла", chain.TotalLong < chain.SingleLong);
            True("отлёт нацелен на Плоцк: промах меньше 1 км", chain.Ejection.Aimed && chain.Ejection.Miss < 1000.0);

            // По узлам по коническим сечениям: каждый разгон - в той же точке P,
            // перицентр остаётся 680 км, отлёт - снова в P.
            Vec3 r, v;
            ship.StateAt(chain.Nodes[0].Time, out r, out v);
            Vec3 p = r;
            double drift = 0.0;
            double time = chain.Nodes[0].Time;
            for (int i = 0; i < chain.Nodes.Count; i++)
            {
                Conic.Propagate(r, v, KerbinMu, chain.Nodes[i].Time - time, out r, out v);
                time = chain.Nodes[i].Time;
                if (i < chain.Kicks || i == chain.Nodes.Count - 1)
                {
                    drift = Math.Max(drift, (r - p).Length);
                }
                v = v + chain.Nodes[i].DeltaV;
                if (i == chain.Kicks - 1)
                {
                    Near("после разгонов перицентр - прежние 680 км, км", Conic.Periapsis(r, v, KerbinMu) / 1000.0,
                        p.Length / 1000.0, 1.0);
                }
            }
            Near("разгоны и отлёт - в одной точке P, км", drift / 1000.0, 0.0, 50.0);

            // Та же станция на орбите с наклонением 20°: плоскость поворачивается
            // в апоцентре, где скорость мала, - дешевле, чем вместе с отлётом.
            var tilted = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = 680000.0, Inclination = 20.0, Lan = 40.0,
                MeanAnomalyAtEpoch = 1.0, Epoch = now,
            };
            var tiltedLeg = new EjectionLeg
            {
                Parking = tilted.StateAt, ParkingPeriod = tilted.Period,
                FromMu = KerbinMu, FromSphere = kerbinSphere, From = kerbin.StateAt,
                To = plock.StateAt, ToMu = plockMu, ToPeriapsis = 203200.0, CenterMu = sunMu,
                Satellites = leg.Satellites,
            };
            KickChain turn = Kicks.Plan(tiltedLeg, departure, arrival, earliest, station, limit, out trouble);
            if (turn != null)
            {
                Console.WriteLine(string.Format(
                    "    наклонение 20°: разгонов {0}, поворот {1} м/с; всего {2:0} м/с (с потерями {3:0}), один узел {4:0} (с потерями {5:0})",
                    turn.Kicks, turn.Plane ? turn.Nodes[turn.Kicks].DeltaV.Length.ToString("0") : "-",
                    turn.Total, turn.TotalLong, turn.Single, turn.SingleLong));
            }
            True("наклонение 20°: цепочка с поворотом плоскости в апоцентре, нацелена",
                turn != null && turn.IsChain && turn.Plane && turn.Ejection.Aimed);

            // Мощный аппарат - разгон короткий, узел один.
            var strong = new[] { new BurnStage(6000.0, Burn.Duration(6000.0, 100.0, 5000.0, 350.0), 100.0, 5000.0, 350.0) };
            KickChain one = Kicks.Plan(leg, departure, arrival, earliest, strong, limit, out trouble);
            True("мощный аппарат (50 м/с²): один узел", one != null && !one.IsChain);
            Console.WriteLine();
        }

        /// <summary>
        /// Отлёт, когда лучший момент окна уже прошёл (2026-12-09, Люди-к-Мохо-Main): станция 338,8 т с шестнадцатью
        /// «Нервами» на 30 км у Мохо, окно к Кербину ещё открыто. Строился один узел: разгон 164° витка с 1 780 м/с по
        /// нормали увёл вылет на 28°, апоцентр вышел 10,3 Гм вместо 14 - до орбиты Евы. Цепочка рядом считалась, но была
        /// отброшена: она дороже по топливу на 200 м/с, а промах не считался. Орбита - из «Быстрого сохранения #53».
        /// </summary>
        private static void CheckKicksOpenWindow()
        {
            Console.WriteLine("Отлёт при открытом окне (Мохо - Кербин):");

            const double sunMu = 1.1723328e18;
            const double mohoMu = 1.6860938e11;
            const double now = 24968425.0;
            var moho = new KeplerOrbit
            {
                Mu = sunMu, SemiMajorAxis = 5263138304.0, Eccentricity = 0.2, Inclination = 7.0, Lan = 70.0,
                ArgumentOfPeriapsis = 15.0, MeanAnomalyAtEpoch = 3.14,
            };
            var kerbin = new KeplerOrbit { Mu = sunMu, SemiMajorAxis = 13599840256.0, MeanAnomalyAtEpoch = 3.14 };
            var ship = new KeplerOrbit
            {
                Mu = mohoMu, SemiMajorAxis = 279547.21853504051, Eccentricity = 0.0023625645743515595,
                Inclination = 0.0068561678242484384, Lan = 113.28688710510158, ArgumentOfPeriapsis = 158.37528631135686,
                MeanAnomalyAtEpoch = 2.4853682422487027, Epoch = 24668578.459801216,
            };
            var windowLeg = new TransferLeg
            {
                From = moho, To = kerbin, FromMu = mohoMu, FromParkingRadius = 280000.0,
                ToMu = KerbinMu, ToParkingRadius = 670000.0,
            };
            double earliest = now + 600.0;
            double departure = earliest;
            double arrival = departure + WindowFinder.FlightTimeAt(windowLeg, departure, WindowCost.Total);
            var leg = new EjectionLeg
            {
                Parking = ship.StateAt, ParkingPeriod = ship.Period, FromMu = mohoMu, FromSphere = 9646663.0,
                From = moho.StateAt, To = kerbin.StateAt, ToMu = KerbinMu, ToPeriapsis = 670000.0, CenterMu = sunMu,
                Satellites = new Satellite[0],
            };
            var station = new[] { new BurnStage(6000.0, Burn.Duration(6000.0, 338.8, 960.0, 800.0), 338.8, 960.0, 800.0) };

            EjectionTrouble trouble;
            KickChain chain = Kicks.Plan(leg, departure, arrival, earliest, station, 8682000.0, out trouble);
            True("цепочка, а не один узел: один уходит мимо цели", chain != null && chain.IsChain);
            if (chain == null)
            {
                Console.WriteLine();
                return;
            }
            Console.WriteLine(string.Format(
                "    узлов {0}, с потерями {1:0} м/с, один узел {2:0}; отлёт через {3:0.0} ч, прилёт через {4:0} д",
                chain.Nodes.Count, chain.TotalLong, chain.SingleLong, (chain.Departure - now) / 3600.0,
                (chain.Ejection.Arrival - now) / 21600.0));
            Near("расход одного узла - как в игре (3 603), м/с", chain.SingleLong, 3603.0, 10.0);
            Near("один узел увёл бы вылет от плана, °", chain.SingleOff, 28.0, 1.5);
            True("это заметный промах: больше 1 км/с", chain.SingleOffSpeed > 1000.0 && chain.SingleOffSpeed >= Kicks.NotableMiss);
            True("цепочка не уводит: меньше 1°", chain.Off < 1.0);

            // Прилёт под настоящий отлёт цепочки (через 41 ч, а не сейчас).
            KickChain fitted = Kicks.Plan(leg, departure, arrival, earliest, station, 8682000.0,
                leaves => leaves + WindowFinder.FlightTimeAt(windowLeg, leaves, WindowCost.Total), out trouble);
            True("с подбором прилёта - цепочка", fitted != null && fitted.IsChain);
            if (fitted != null)
            {
                Console.WriteLine(string.Format("    с подбором: с потерями {0:0} м/с, прилёт через {1:0} д, уход {2:0.0}°",
                    fitted.TotalLong, (fitted.Ejection.Arrival - now) / 21600.0, fitted.Off));
                True("прилёт позже, чем при отлёте сейчас, не меньше чем на 10 д",
                    fitted.Ejection.Arrival > arrival + 10.0 * 21600.0);
                True("топлива меньше, чем с прежним прилётом, на 500 м/с и больше",
                    fitted.TotalLong < chain.TotalLong - 500.0);
                True("и меньше, чем одним узлом", fitted.TotalLong < fitted.SingleLong);
                True("нацелена на Кербин", fitted.Ejection.Aimed && fitted.Off < 1.0);

                // После первого разгона плагин строит остальные заново с поднятой орбиты (Retarget): поворот и отлёт.
                NodePlan kick = fitted.Nodes[0];
                Vec3 at, speed;
                ship.StateAt(kick.Time, out at, out speed);
                OrbitShape raised = OrbitShape.Of(at, speed + kick.DeltaV, mohoMu, kick.Time);
                var rest = new EjectionLeg
                {
                    Parking = raised.StateAt, ParkingPeriod = raised.Period, FromMu = mohoMu, FromSphere = leg.FromSphere,
                    From = leg.From, To = leg.To, ToMu = leg.ToMu, ToPeriapsis = leg.ToPeriapsis, CenterMu = sunMu,
                    Satellites = leg.Satellites,
                };
                KickChain again = Kicks.Plan(rest, fitted.Departure, fitted.Ejection.Arrival, kick.Time + 600.0, station,
                    8682000.0, leaves => leaves + WindowFinder.FlightTimeAt(windowLeg, leaves, WindowCost.Total), out trouble);
                True("после разгона: поворот плоскости и отлёт, без увода",
                    again != null && again.Nodes.Count == 2 && again.Plane && again.Off < 1.0);
                if (again != null)
                {
                    Near("после разгона отлёт - тот же, ч", (again.Departure - fitted.Departure) / 3600.0, 0.0, 1.0);
                    Near("и прилёт прежний, д", (again.Ejection.Arrival - fitted.Ejection.Arrival) / 21600.0, 0.0, 0.1);
                }
            }
            Console.WriteLine();
        }

        /// <summary>Ступень с неизменным ускорением <paramref name="accel"/> м/с²: масса 1 т, расход - ничтожный.</summary>
        private static BurnStage Steady(double accel)
        {
            return new BurnStage(1e9, 1e9, 1.0, accel, 1e12);
        }

        /// <summary>
        /// Долгий разгон в модели: узел по ходу на круговой 680 км у Кербина,
        /// неизменное ускорение, начало - за половину разгона до узла или по
        /// модели (<see cref="LongBurn.Plan"/>). Без поворота - как у
        /// исполнителя прежде: остаток игры (скорость по плану в момент узла
        /// минус скорость нынешней орбиты в тот же момент), тяга - по нему,
        /// конец - по <see cref="BurnWatch"/>. С поворотом - направление узла
        /// относительно орбиты (здесь «по ходу»), конец - когда энергия орбиты
        /// дошла до плановой (<see cref="LongBurnWatch"/>).
        /// <paramref name="exit"/> - на сколько градусов направление выхода
        /// (асимптота) разошлось с планом.
        /// </summary>
        private static BurnVerdict FlyLong(bool turned, bool planned, double dvNode, double accel, out double left,
            out double used, out double exit)
        {
            const double r0 = 680000.0;
            const double node = 2000.0;
            const double dt = 0.5;
            double v0 = Circular(r0);
            double w = v0 / r0;
            Vec3 velocityAtNode = new Vec3(-Math.Sin(w * node), Math.Cos(w * node), 0.0) * v0;
            Vec3 nodePosition = new Vec3(Math.Cos(w * node), Math.Sin(w * node), 0.0) * r0;
            Vec3 plan = velocityAtNode + velocityAtNode / v0 * dvNode;
            double t = node - 0.5 * dvNode / accel;
            if (planned)
            {
                double duration, spent;
                var orbit = OrbitShape.Of(new Vec3(r0, 0.0, 0.0), new Vec3(0.0, v0, 0.0), KerbinMu, 0.0);
                if (!LongBurn.Plan(orbit, nodePosition, plan, new Vec3(0.0, 0.0, dvNode),
                    new[] { Steady(accel) }, t, out t, out duration, out spent))
                {
                    left = dvNode;
                    used = 0.0;
                    exit = 180.0;
                    return BurnVerdict.Stalled;
                }
            }
            Vec3 r = new Vec3(Math.Cos(w * t), Math.Sin(w * t), 0.0) * r0;
            Vec3 v = new Vec3(-Math.Sin(w * t), Math.Cos(w * t), 0.0) * v0;

            var watch = new BurnWatch(dvNode);
            var energyWatch = new LongBurnWatch(Burn.Energy(r, v, KerbinMu), Burn.Energy(nodePosition, plan, KerbinMu),
                dvNode, v0, LongBurn.MaxOverrun * dvNode);
            BurnVerdict verdict = BurnVerdict.Burning;
            used = 0.0;
            left = dvNode;
            while (t < node + 3.0 * dvNode / accel)
            {
                Vec3 dir;
                double throttle;
                if (turned)
                {
                    left = energyWatch.Remaining(Burn.Energy(r, v, KerbinMu), v.Length);
                    throttle = Burn.Throttle(left, accel);
                    verdict = energyWatch.Step(Burn.Energy(r, v, KerbinMu), accel * throttle * dt, dt, throttle);
                    dir = Ejection.FromNode(r, v, new Vec3(0.0, 0.0, 1.0));
                }
                else
                {
                    Vec3 rAt, vAt;
                    Conic.Propagate(r, v, KerbinMu, node - t, out rAt, out vAt);
                    Vec3 burn = plan - vAt;
                    left = burn.Length;
                    throttle = Burn.Throttle(left, accel);
                    verdict = watch.Step(burn, burn / left, throttle, dt);
                    dir = burn / left;
                }
                if (verdict != BurnVerdict.Burning)
                {
                    break;
                }
                Vec3 push = dir * (accel * throttle);
                Vec3 a1 = push - r * (KerbinMu / Math.Pow(r.Length, 3));
                Vec3 rMid = r + v * (0.5 * dt);
                Vec3 vMid = v + a1 * (0.5 * dt);
                Vec3 a2 = push - rMid * (KerbinMu / Math.Pow(rMid.Length, 3));
                r = r + vMid * dt;
                v = v + a2 * dt;
                used += accel * throttle * dt;
                t += dt;
            }

            // Направление выхода - скорость далеко от Кербина по той и другой орбите.
            Vec3 farPlan, farPlanSpeed, far, farSpeed;
            Conic.Propagate(nodePosition, plan, KerbinMu, 400000.0, out farPlan, out farPlanSpeed);
            Conic.Propagate(r, v, KerbinMu, 400000.0, out far, out farSpeed);
            exit = OrbitShape.Angle(farPlanSpeed, farSpeed);
            return verdict;
        }

        /// <summary>
        /// Стыковка точкой с ускорением <paramref name="accel"/> м/с² по оси: ось узла цели - +Z,
        /// ожидание 10 м, габарит цели 6 м. Стадии - по порядку, касание мягкое,
        /// в габарит за узлом не возвращается, от узла дальше начального не отходит.
        /// </summary>
        private static void Dock(string title, Vec3 start, string expected, double accel = 0.2)
        {
            var facing = new Vec3(0.0, 0.0, 1.0);
            Vec3 position = start;
            var velocity = new Vec3();
            var stages = new List<string>();
            bool left = false;
            bool returned = false;
            double farthest = start.Length;
            double time = 0.0;
            double axial = 0.0, lateral = 0.0;
            const double dt = 0.05;
            while (time < 600.0)
            {
                DockingStage stage;
                Vec3 want = Docking.Desired(position, facing, 10.0, 6.0, accel, out stage, out axial, out lateral);
                if (stages.Count == 0 || stages[stages.Count - 1] != stage.ToString())
                {
                    stages.Add(stage.ToString());
                }
                if (axial <= 0.05 && lateral <= Docking.Tolerance(axial))
                {
                    break;
                }
                left = left || lateral >= 6.0;
                returned = returned || (left && axial < 0.0 && lateral < 5.5);
                Vec3 push = (want - velocity) / 0.5;
                push = new Vec3(Math.Max(-accel, Math.Min(accel, push.X)), Math.Max(-accel, Math.Min(accel, push.Y)),
                    Math.Max(-accel, Math.Min(accel, push.Z)));
                velocity = velocity + push * dt;
                position = position + velocity * dt;
                farthest = Math.Max(farthest, position.Length);
                time += dt;
            }
            string path = string.Join(" ", stages.ToArray());
            True(string.Format("стыковка {0}: {1}", title, path.Replace(" ", " → ")), path == expected);
            True(string.Format("стыковка {0}: касание {1:0.00} м/с - не быстрее 0,2", title, -velocity.Z),
                axial <= 0.05 && -velocity.Z <= 0.2 && -velocity.Z > 0.0);
            True(string.Format("стыковка {0}: сбоку при касании {1:0.00} м", title, lateral),
                lateral <= Docking.Tolerance(0.0));
            True(string.Format("стыковка {0}: в габарит цели за узлом не возвращается", title), !returned);
            if (start.Z > 0.0)
            {
                True(string.Format("стыковка {0}: от узла не отходит - дальше всего {1:0.0} м", title, farthest),
                    farthest <= start.Length + 0.1);
            }
            True(string.Format("стыковка {0}: за {1:0} с - меньше 5 минут", title, time), time < 300.0);
        }

        /// <summary>
        /// Сближение импульсами: аппарат на круговой <paramref name="from"/>, цель - на
        /// круговой <paramref name="to"/> в плоскости под <paramref name="tilt"/>° и на
        /// <paramref name="ahead"/>° впереди. Каждый шаг - узел из <see cref="Rendezvous.Next"/>,
        /// исполненный мгновенно, подход - 50 м; конец - ближе 75 м со скоростями,
        /// уравненными до 0,5 м/с, но не ближе 25 м: в саму цель не целимся.
        /// </summary>
        private static void Chase(string title, double from, double to, double tilt, double ahead, double budget)
        {
            const double standoff = Rendezvous.DefaultStandoff;
            OrbitState target = Circle(to, ahead * Math.PI / 180.0, tilt * Math.PI / 180.0);
            var r = new Vec3(from, 0.0, 0.0);
            var v = new Vec3(0.0, Circular(from), 0.0);
            Vec3 r0 = r;
            Vec3 v0 = v;
            double epoch = 0.0;
            double now = 0.0;
            double used = 0.0;
            var steps = new List<string>();
            RendezvousPlan plan = null;
            for (int i = 0; i < 20; i++)
            {
                Vec3 rs = r;
                Vec3 vs = v;
                double ts = epoch;
                OrbitState vessel = (double t, out Vec3 p, out Vec3 q) => Conic.Propagate(rs, vs, KerbinMu, t - ts, out p, out q);
                plan = Rendezvous.Next(vessel, target, KerbinMu, now, 670000.0, standoff);
                if (plan.Step == RendezvousStep.Done || plan.Step == RendezvousStep.Failed)
                {
                    break;
                }
                steps.Add(double.IsNaN(plan.Miss) ? plan.Step.ToString() : string.Format("{0} ({1:0} м)", plan.Step, plan.Miss));
                Vec3 rb, vb;
                vessel(plan.Node.Time, out rb, out vb);
                r = rb;
                v = vb + plan.Node.DeltaV;
                epoch = plan.Node.Time;
                used += plan.Node.DeltaV.Length;
                now = plan.Node.Time + 1.0;
            }
            Vec3 rEnd, vEnd, rTarget, vTarget;
            Conic.Propagate(r, v, KerbinMu, now - epoch, out rEnd, out vEnd);
            target(now, out rTarget, out vTarget);
            double gap = (rTarget - rEnd).Length;
            string path = string.Join(" → ", steps.ToArray());
            True(string.Format("{0}: сошлись - {1}", title, path), plan != null && plan.Step == RendezvousStep.Done);
            True(string.Format("{0}: до цели {1:0} м - от 25 до 75", title, gap), gap >= 25.0 && gap <= 75.0);
            True(string.Format("{0}: Δv {1:0} м/с - меньше {2:0}", title, used, budget), used < budget);

            // Этапы наперёд для «Сблизиться» (2026-11-01) - та же цепочка: столько же
            // этапов с той же Δv, последний - «сошлись».
            OrbitState initial = (double t, out Vec3 p, out Vec3 q) => Conic.Propagate(r0, v0, KerbinMu, t, out p, out q);
            List<RendezvousPlan> stages = Rendezvous.Stages(initial, target, KerbinMu, 0.0, 670000.0, standoff, 20);
            double planned = 0.0;
            foreach (RendezvousPlan stage in stages)
            {
                planned += stage.Node.DeltaV.Length;
            }
            True(string.Format("{0}: этапы наперёд - {1} и «сошлись»", title, stages.Count - 1),
                stages.Count == steps.Count + 1 && stages[stages.Count - 1].Step == RendezvousStep.Done);
            Near(string.Format("{0}: этапы наперёд - та же Δv, м/с", title), planned, used, 1e-6);
        }

        /// <summary>Круговая у Кербина радиуса <paramref name="r"/>: с угла <paramref name="phase"/> в плоскости, повёрнутой вокруг X на <paramref name="tilt"/>.</summary>
        private static OrbitState Circle(double r, double phase, double tilt)
        {
            double w = Math.Sqrt(KerbinMu / (r * r * r));
            var p = new Vec3(1.0, 0.0, 0.0);
            var q = new Vec3(0.0, Math.Cos(tilt), Math.Sin(tilt));
            return delegate(double t, out Vec3 position, out Vec3 velocity)
            {
                double angle = phase + w * t;
                position = (p * Math.Cos(angle) + q * Math.Sin(angle)) * r;
                velocity = (p * -Math.Sin(angle) + q * Math.Cos(angle)) * (w * r);
            };
        }

        /// <summary>Нужна ли тяга торможения в момент <paramref name="time"/> у Муны - как в <see cref="Descent.BrakeTime"/>.</summary>
        private static bool Due(OrbitShape orbit, Vec3 spin, Lander lander, double terrain, double time)
        {
            Vec3 r, v;
            orbit.StateAt(time, out r, out v);
            Vec3 up = r / r.Length;
            Vec3 surface = v - Vec3.Cross(spin, r);
            double vz = Vec3.Dot(surface, up);
            double vh = (surface - up * vz).Length;
            BrakeStop stop = Descent.Brake(r.Length - MunRadius, vz, vh, MunRadius, MunMu, lander, null, x => terrain);
            return Descent.BrakeThrottle(stop.Clearance, vz) > 0.0;
        }

        /// <summary>Повернуть единичный <paramref name="from"/> к <paramref name="to"/> не больше чем на <paramref name="degrees"/>.</summary>
        private static Vec3 Turn(Vec3 from, Vec3 to, double degrees)
        {
            if (OrbitShape.Angle(from, to) <= degrees)
            {
                return to / to.Length;
            }
            Vec3 across = to - from * Vec3.Dot(to, from);
            across = across / across.Length;
            double step = degrees * Math.PI / 180.0;
            return from * Math.Cos(step) + across * Math.Sin(step);
        }

        /// <summary>Какое окно на экране, пока автопилот ведёт манёвр (2026-11-03).</summary>
        private static void CheckCompactWindow()
        {
            Console.WriteLine("Компактное окно:");
            var window = new CompactWindow();
            True("до манёвра - основное", !window.Shown);
            window.Update(false);
            True("автопилот отказал при старте - основное", !window.Shown);
            window.Collapse();
            True("«Свернуть» без манёвра - основное", !window.Shown);

            window.Update(true);
            True("манёвр начался - компактное", window.Shown);
            window.Update(true);
            True("манёвр идёт - компактное", window.Shown);
            window.Update(false);
            True("манёвр кончился - основное", !window.Shown);
            window.Update(true);
            True("этап за этапом: следующий - снова компактное", window.Shown);

            window.Expand();
            window.Update(true);
            True("«Развернуть» - основное, манёвр идёт", !window.Shown);
            window.Update(true);
            True("развёрнутое само не сворачивается", !window.Shown);
            window.Collapse();
            window.Update(true);
            True("«Свернуть» на ходу - компактное", window.Shown);
            window.Collapse();
            window.Update(false);
            True("«Свернуть» в кадр конца манёвра - основное", !window.Shown);

            window.Update(true);
            window.Expand();
            window.Update(false);
            window.Update(true);
            True("развернули и дождались конца: новый манёвр - компактное", window.Shown);

            // Взлёт: автопилот кончил, исполнитель скругляет орбиту - манёвр идёт.
            True("взлёт идёт: это ещё не скругление", !CompactWindow.Rounding(false, true, true, false, false));
            True("передал скругление - оно идёт", CompactWindow.Rounding(false, true, false, true, true));
            True("скругление продолжается", CompactWindow.Rounding(true, false, false, true, true));
            True("узел выполнен - конец", !CompactWindow.Rounding(true, false, false, true, false));
            True("узел кнопкой уже после взлёта - не скругление", !CompactWindow.Rounding(false, false, false, true, true));
            True("остановили взлёт, а узел выполняется - не скругление", !CompactWindow.Rounding(false, true, false, false, true));
            True("передал, но исполнитель не начал - конец", !CompactWindow.Rounding(false, true, false, true, false));
            True("новый взлёт после скругления - ещё не скругление", !CompactWindow.Rounding(true, false, true, false, true));

            CheckCompactExecutor();
        }

        /// <summary>
        /// «Выполнить манёвр» в компактном окне (2026-11-04, просьба автора): кадр за кадром, как в
        /// <c>ManeuversTab.Update</c>. Сначала исполнитель и следующий узел цепочки, потом выбор окна: между узлами
        /// кадра без манёвра нет, поэтому и смены окна нет. Смена окна - строка журнала, их и считаем.
        /// </summary>
        private static void CheckCompactExecutor()
        {
            Same("манёвра нет - окно ничьё", CompactWindow.Owner(false, false), CompactOwner.None);
            Same("узел кнопкой - окно исполнителя", CompactWindow.Owner(false, true), CompactOwner.Executor);
            Same("автопилот без исполнителя - окно автопилота", CompactWindow.Owner(true, false), CompactOwner.Pilot);
            Same("посадка или сближение исполняют узел - окно автопилота", CompactWindow.Owner(true, true), CompactOwner.Pilot);

            var window = new CompactWindow();
            int changes = 0;
            Action<bool, bool> frame = (pilot, running) =>
            {
                bool was = window.Shown;
                window.Update(CompactWindow.Owner(pilot, running) != CompactOwner.None);
                if (window.Shown != was)
                {
                    changes++;
                }
            };

            // Отказ при старте: исполнитель не начал, окно не менялось, причина в основном.
            frame(false, false);
            True("«Выполнить манёвр» отказал - основное", !window.Shown);
            Same("отказ - окно не менялось", changes, 0);

            frame(false, true);
            True("«Выполнить манёвр» начал - компактное", window.Shown);
            frame(false, true);
            True("узел идёт - компактное", window.Shown);
            frame(false, false);
            True("узел выполнен или остановлен - основное", !window.Shown);
            Same("один узел - две смены окна", changes, 2);

            // Подряд: следующий узел берётся в том же кадре, что кончился прежний.
            changes = 0;
            for (int node = 0; node < 3; node++)
            {
                frame(false, true);
                frame(false, true);
            }
            True("узлы подряд - всё время компактное", window.Shown);
            frame(false, false);
            True("узлы подряд кончились - основное", !window.Shown);
            Same("три узла подряд - те же две смены окна, без мигания", changes, 2);

            // Подряд дальше не пошли: основное с причиной, новый запуск - снова компактное.
            changes = 0;
            frame(false, true);
            frame(false, false);
            True("следующий узел отказал - основное", !window.Shown);
            Same("отказ следующего узла - две смены окна", changes, 2);

            // Развернули посреди цепочки: следующий узел обратно не сворачивает.
            changes = 0;
            frame(false, true);
            window.Expand();
            frame(false, true);
            True("«Развернуть» - основное, узел идёт", !window.Shown);
            frame(false, true);
            True("следующий узел развёрнутое не сворачивает", !window.Shown);
            window.Collapse();
            frame(false, true);
            True("«Свернуть» на ходу - компактное", window.Shown);
            frame(false, false);
            True("развернули и свернули, узлы кончились - основное", !window.Shown);

            // Взлёт: скругление - окно взлёта, а узел кнопкой уже после него - окно исполнителя.
            bool flying = true, wasFlying = false, handed = false, executing = false, rounding = false;
            Func<CompactOwner> owner = () =>
            {
                rounding = CompactWindow.Rounding(rounding, wasFlying, flying, handed, executing);
                wasFlying = flying;
                return CompactWindow.Owner(flying || rounding, executing);
            };
            Same("взлёт идёт - окно автопилота", owner(), CompactOwner.Pilot);
            flying = false;
            handed = true;
            executing = true;
            Same("скругление - окно взлёта", owner(), CompactOwner.Pilot);
            Same("скругление идёт - окно взлёта", owner(), CompactOwner.Pilot);
            executing = false;
            Same("скруглил - окна нет", owner(), CompactOwner.None);
            executing = true;
            Same("итог «передал» остался, а узел кнопкой - окно исполнителя", owner(), CompactOwner.Executor);
        }

        private static void CheckPilotButtons()
        {
            Console.WriteLine("Кнопки подвкладки автопилота:");
            var buttons = new PilotButtons();
            True("не нажимали - не останавливать", !buttons.TakeStop(true));
            True("не нажимали - не начинать", !buttons.TakeStart(false));

            buttons.PressStart();
            True("запуск - не остановка", !buttons.TakeStop(false));
            True("запуск нажат - начать", buttons.TakeStart(false));
            True("запуск срабатывает один раз", !buttons.TakeStart(false));

            buttons.PressStop();
            True("«Остановить» на ходу - остановить", buttons.TakeStop(true));
            True("«Остановить» срабатывает один раз", !buttons.TakeStop(true));

            // Манёвр сам кончился в кадр нажатия: прежняя кнопка-переключатель тут начинала новый.
            buttons.PressStop();
            True("манёвр сам кончился - останавливать некого", !buttons.TakeStop(false));
            True("манёвр сам кончился - новый не начинается", !buttons.TakeStart(false));
            True("опоздавшая «Остановить» забыта: следующий манёвр не остановит", !buttons.TakeStop(true));

            buttons.PressStart();
            True("запуск, когда манёвр уже идёт, - не начинать", !buttons.TakeStart(true));
            True("запуск не ждёт конца манёвра", !buttons.TakeStart(false));

            buttons.PressStart();
            buttons.PressStop();
            True("запуск и «Остановить» разом - остановить", buttons.TakeStop(true));
            True("запуск и «Остановить» разом - запуск отменён", !buttons.TakeStart(false));
            buttons.PressStart();
            buttons.PressStop();
            True("запуск и «Остановить», манёвра нет - останавливать некого", !buttons.TakeStop(false));
            True("запуск и «Остановить», манёвра нет - и новый не начинается", !buttons.TakeStart(false));

            buttons.PressStart();
            buttons.PressStop();
            buttons.Forget();
            True("смена сцены: «Остановить» забыта", !buttons.TakeStop(true));
            True("смена сцены: запуск забыт", !buttons.TakeStart(false));

            True("стоит, причин нет - запуск можно", PilotButtons.CanStart(false, null));
            True("стоит, есть причина - запуск бледный", !PilotButtons.CanStart(false, "причина"));
            True("идёт - запуск бледный", !PilotButtons.CanStart(true, null));
            True("идёт, есть причина - запуск бледный", !PilotButtons.CanStart(true, "причина"));

            Same("автопилот работает - останавливать его", PilotButtons.Target(true, false), StopTarget.Pilot);
            Same("передал исполнителю - останавливать исполнителя", PilotButtons.Target(false, true), StopTarget.Executor);
            Same("автопилот работает и исполнитель занят - автопилот главный", PilotButtons.Target(true, true), StopTarget.Pilot);
            Same("манёвра нет - некого", PilotButtons.Target(false, false), StopTarget.None);

            CheckStopWhileRounding();
        }

        /// <summary>
        /// Взлёт кадр за кадром - как на подвкладке: «Остановить» разбирается раньше автопилота, запуск - после, в
        /// Update вкладки. Кнопка видна, пока манёвр идёт, и пока скругляет исполнитель, - у этой подвкладки её там не было.
        /// </summary>
        private static void CheckStopWhileRounding()
        {
            var buttons = new PilotButtons();
            bool flying = false, wasFlying = false, handed = false, executing = false, rounding = false;
            Action frame = () =>
            {
                rounding = CompactWindow.Rounding(rounding, wasFlying, flying, handed, executing);
                wasFlying = flying;
            };
            Func<bool> underway = () => flying || rounding;
            Func<StopTarget> stopped = () =>
            {
                return buttons.TakeStop(underway()) ? PilotButtons.Target(flying, rounding && executing) : StopTarget.None;
            };

            True("взлёта нет - «Остановить» не видна", !underway());
            buttons.PressStart();
            Same("запуск не останавливает", stopped(), StopTarget.None);
            flying = buttons.TakeStart(underway());
            frame();
            True("взлёт идёт - «Остановить» видна", underway());
            True("взлёт идёт - запуск бледный", !PilotButtons.CanStart(underway(), null));

            buttons.PressStop();
            Same("«Остановить» на подъёме - автопилот", stopped(), StopTarget.Pilot);
            flying = false;
            frame();
            True("остановили - «Остановить» не видна", !underway());
            True("остановили - новый взлёт не начался", !buttons.TakeStart(underway()));
            True("остановили - запуск снова можно", PilotButtons.CanStart(underway(), null));

            // Новый взлёт дошёл до скругления: автопилот кончил, исполнитель работает.
            buttons.PressStart();
            flying = buttons.TakeStart(underway());
            frame();
            flying = false;
            handed = true;
            executing = true;
            frame();
            True("скругление - «Остановить» видна", underway());
            True("скругление - запуск бледный", !PilotButtons.CanStart(underway(), "исполнитель занят"));

            buttons.PressStop();
            Same("«Остановить» на скруглении - исполнитель", stopped(), StopTarget.Executor);
            executing = false;
            frame();
            True("скругление остановлено - «Остановить» не видна", !underway());
            True("скругление остановлено - новый взлёт не начался", !buttons.TakeStart(underway()));

            // Исполнитель кончил сам, а подвкладка ещё не узнала: итог «выполнен» не должен стать «остановлен».
            rounding = true;
            buttons.PressStop();
            Same("узел выполнен в кадр нажатия - останавливать некого", stopped(), StopTarget.None);
        }

        /// <summary>
        /// «Напомнить» (2026-11-10, просьба автора): пауза перед манёвром - только по кнопке, у любого узла, пока до манёвра
        /// больше 6 минут и снята галочка «все узлы» или «все этапы». С 2026-11-11 пауза за 5 минут, прежде за минуту, и
        /// название будильника - что делает манёвр.
        /// </summary>
        private static void CheckNodeRefused()
        {
            Console.WriteLine("SAS «на узел» при малом остатке:");
            // Сближение у Мохо 2026-12-09: узел 1,13 м/с (dV из сохранения: -0,29; 0,017; -1,095).
            True("узел 1,13 м/с, остаток 0,99 - игра снимет режим", SasModes.NodeRefused(1.13, 0.99));
            True("узел 1,13 м/с, остаток 1,05 - не снимет", !SasModes.NodeRefused(1.13, 1.05));
            True("узел 0,97 м/с (поправка того же сближения), остаток 0,5 - не снимет: узел до 1 м/с годится всегда",
                !SasModes.NodeRefused(0.97, 0.5));
            True("узел 17,8 м/с, хвост 0,4 - снимет: в разгоне так было и раньше", SasModes.NodeRefused(17.8, 0.4));
            True("ровно 1 м/с остатка - не снимет: у игры строго меньше", !SasModes.NodeRefused(1.13, 1.0));
        }

        private static void CheckNodeNote()
        {
            Console.WriteLine("Надпись о построенном узле:");
            var built = new[] { new NodeStamp(5000.0, 850.0), new NodeStamp(9000.0, 620.0) };
            var none = new NodeStamp[0];
            Same("оба узла на месте - надпись стоит", NodeNote.State(true, built, built), NoteState.Show);
            // 2026-12-25: прежде надпись держалась и после узла, снятого или выполненного руками.
            Same("узлы сняли на карте - забыть", NodeNote.State(true, built, none), NoteState.Drop);
            Same("первый выполнен, второй стоит - забыть: в надписи оба",
                NodeNote.State(true, built, new[] { built[1] }), NoteState.Drop);
            Same("узел поправлен руками на 3 м/с - уже другой",
                NodeNote.State(true, new[] { built[0] }, new[] { new NodeStamp(5000.0, 853.0) }), NoteState.Drop);
            Same("дрожь в долях секунды и м/с - тот же узел",
                NodeNote.State(true, new[] { built[0] }, new[] { new NodeStamp(5000.4, 850.2) }), NoteState.Show);
            Same("выбран соседний аппарат - спрятать, не забывать", NodeNote.State(false, built, none), NoteState.Hide);
            Same("узлы не запомнились - как прежде", NodeNote.State(true, none, none), NoteState.Show);
        }

        private static void CheckPauseReminder()
        {
            Console.WriteLine("«Напомнить»:");
            True("манёвр через 6 д - кнопка есть", PauseReminder.Offered(false, 6.0 * 21600.0));
            True("через 10 мин - есть: прежде кнопка была только дальше суток", PauseReminder.Offered(false, 600.0));
            True("через 361 с - есть", PauseReminder.Offered(false, 361.0));
            True("через 360 с - нет: пауза за 5 мин пришла бы меньше чем через минуту", !PauseReminder.Offered(false, 360.0));
            True("через 3 мин - нет: прежде, с паузой за минуту, было бы да", !PauseReminder.Offered(false, 180.0));
            True("начало прошло - нет", !PauseReminder.Offered(false, -5.0));
            True("начало не посчитано - нет", !PauseReminder.Offered(false, double.NaN));
            // 2026-12-09, автор: галочка «все узлы» или «все этапы» кнопку больше не гасит - параметра у Offered нет.
            True("манёвр уже идёт - нет", !PauseReminder.Offered(true, 600.0));

            // Почему бледна (2026-12-08, автор: кнопка с «Выполнять все узлы подряд» пропадала - теперь видна бледной с причиной).
            True("причина: манёвр идёт - remindBurning", PauseReminder.Refusal(true, 600.0) == "remindBurning");
            True("причина: 360 с - remindSoon", PauseReminder.Refusal(false, 360.0) == "remindSoon");
            True("причина: начало не посчитано - remindNoStart", PauseReminder.Refusal(false, double.NaN) == "remindNoStart");
            True("причины нет - кнопка активна", PauseReminder.Refusal(false, 361.0) == null);

            // Пауза за 5 мин (2026-11-11, просьба автора: станции успеть развернуться). Узел в UT 100 000, долгий манёвр
            // начинается за 300 с до него: пауза за 600 с до узла - за 5 мин до начала.
            Near("пауза - за 5 мин до начала, с", PauseReminder.Margin, 300.0, 1e-9);
            Near("сдвиг паузы долгого манёвра от узла, с", PauseReminder.Offset(100000.0, 99700.0), 600.0, 1e-9);
            Near("пауза на 5 мин раньше начала, UT", 100000.0 - PauseReminder.Offset(100000.0, 99700.0), 99400.0, 1e-9);
            // Короткий манёвр, 20 с, серединой на узле: начало за 10 с до узла - пауза за 310 с.
            Near("сдвиг паузы короткого манёвра, с", PauseReminder.Offset(100000.0, 99990.0), 310.0, 1e-9);

            // Что делает манёвр - для названия будильника (2026-11-11). Числа в м и °.
            Same("перелёт Дюна - Кербин: встреча с Кербином", PauseReminder.Effect(true, true, 62400.0, 62400.0, 2.4, 62400.0, -1.0, 2.4),
                ManeuverEffect.Encounter);
            Same("уходит из сферы и никого не встречает - отлёт", PauseReminder.Effect(false, true, 80000.0, 80000.0, 0.0, 80000.0, -1.0, 0.0),
                ManeuverEffect.Escape);
            Same("скругление в апоцентре: 80 × 2 863 км → 2 863 × 2 863 км - орбита",
                PauseReminder.Effect(false, false, 80000.0, 2863000.0, 0.0, 2862000.0, 2863000.0, 0.0), ManeuverEffect.Orbit);
            Same("поворот плоскости 6°, орбита та же - наклонение",
                PauseReminder.Effect(false, false, 100000.0, 100500.0, 6.0, 100300.0, 100400.0, 0.1), ManeuverEffect.Inclination);
            Same("поворот 0,3° с той же орбитой - всё-таки орбита: наклонение почти то же",
                PauseReminder.Effect(false, false, 100000.0, 100500.0, 6.0, 100000.0, 100500.0, 5.7), ManeuverEffect.Orbit);
            Same("перицентр под уровнем моря - сход", PauseReminder.Effect(false, false, 30000.0, 30000.0, 0.0, -20000.0, 30000.0, 0.0),
                ManeuverEffect.Deorbit);
            Same("наклонение и высота вместе - орбита", PauseReminder.Effect(false, false, 100000.0, 100000.0, 6.0, 250000.0, 250000.0, 0.0),
                ManeuverEffect.Orbit);

            // Между этапами сближения (2026-11-11): узла нет, начало - по плану. 10 т, 60 кН, Isp 345 с:
            // vₑ = 345·9,80665 = 3 383,29 м/с, m·vₑ/F = 563,882 с. Переход автора, Δv 1,6 м/с: половина -
            // 563,882·(1 − e^(−0,8/3 383,29)) = 0,13332 с, весь - 0,26661 с, отставание тяги - половина его, 0,13330 с.
            Near("этап 1,6 м/с: начало раньше узла на 0,2666 с, UT",
                PauseReminder.StageStart(100000.0, 1.6, 10.0, 60.0, 345.0), 100000.0 - 0.26662, 1e-4);
            // Δv 1 000 м/с: половина - 563,882·(1 − e^(−500/3 383,29)) = 563,882·0,137384 = 77,468 с, весь - 144,29 с,
            // отставание - половина роста тяги, 1 с.
            Near("этап 1 000 м/с: начало раньше узла на 78,47 с, UT",
                PauseReminder.StageStart(100000.0, 1000.0, 10.0, 60.0, 345.0), 100000.0 - 78.468, 0.01);
            Near("двигатели не включены - время узла", PauseReminder.StageStart(100000.0, 50.0, 10.0, 0.0, 0.0),
                100000.0, 1e-9);
            True("этап через 4 д 5 ч - кнопка есть",
                PauseReminder.Offered(false, PauseReminder.StageStart(4.0 * 21600.0 + 5.0 * 3600.0, 1.6, 10.0, 60.0,
                    345.0)));
        }

        /// <summary>
        /// Поворот плоскости долгим разгоном (2026-12-04, вылет «Рудовоза» у Мохо): 72,57° с круговой орбиты 18 км, радиус
        /// 250 км, g 2,698 м/с², узел 938,9 м/с, разгон 199 с при 4,72 м/с² (числа журнала 23:34 и 23:39). Прежнее
        /// направление «как узел относительно орбиты» (<see cref="Ejection.FromNode"/>) на модели уводит перицентр под
        /// поверхность; остаток до плоскости цели (<see cref="PlaneBurn.ToGo"/>), разгон кончается у линии узлов, - нет.
        /// Тяга постоянная, расход массы не считается: проверяется направление, а не ступени.
        /// </summary>
        private static void CheckPlaneBurn()
        {
            Console.WriteLine("Поворот плоскости долгим разгоном (2026-12-04):");
            double body = 250000.0;
            double mu = 2.698 * body * body;
            foreach (double accel in new[] { 4.72, 3.0 })
            {
                foreach (double angle in new[] { 72.57, 30.0 })
                {
                    double radius = body + 18000.0;
                    double speed = Math.Sqrt(mu / radius);
                    double turn = angle * Math.PI / 180.0;
                    Vec3 node = new Vec3(0.0, speed * Math.Sin(turn), speed * (Math.Cos(turn) - 1.0));
                    string name = string.Format("{0:0.##}° при {1:0.##} м/с²: ", angle, accel);

                    // Узел на линии узлов: положение (r, 0, 0), скорость по +Y, плоскость цели повёрнута вокруг X.
                    Vec3 rNode = new Vec3(radius, 0.0, 0.0);
                    Vec3 vNode = new Vec3(0.0, speed, 0.0);
                    Vec3 vAfter = new Vec3(0.0, speed * Math.Cos(turn), speed * Math.Sin(turn));
                    True(name + "узел распознан как поворот плоскости", PlaneBurn.IsTurn(rNode, vNode, vAfter));
                    True(name + "разгон по орбите - не поворот", !PlaneBurn.IsTurn(rNode, vNode, vNode * 1.2));
                    Vec3 normal = PlaneBurn.Normal(rNode, vAfter);

                    double duration = node.Length / accel;
                    // Старый путь: тяга с долями узла относительно орбиты, по пути.
                    Vec3 r, v;
                    double tiltOld, periapsisOld;
                    Fly(rNode, vNode, mu, node, normal, accel, duration, false, out r, out v, out tiltOld, out periapsisOld);
                    // Новый путь: остаток до плоскости цели; кончается у линии узлов.
                    double tiltNew, periapsisNew;
                    Fly(rNode, vNode, mu, node, normal, accel, duration, true, out r, out v, out tiltNew, out periapsisNew);
                    Console.WriteLine(string.Format("    по узлу: перицентр {0:0.0} км, плоскость {1:0.0}°; по остатку: перицентр {2:0.0} км, плоскость {3:0.0}°",
                        (periapsisOld - body) / 1000.0, tiltOld, (periapsisNew - body) / 1000.0, tiltNew));
                    if (angle > 70.0)
                    {
                        True(name + "по узлу относительно орбиты перицентр уходит под поверхность (старый путь)", periapsisOld < body);
                    }
                    True(name + "по остатку перицентр выше 1 км над поверхностью", periapsisNew > body + 1000.0);
                    Near(name + "по остатку плоскость цели достигнута, °", tiltNew, angle, 2.0);
                }
            }
        }

        /// <summary>
        /// Узел, после которого орбита уходит в поверхность, не исполняется (2026-12-05, просьба автора после вылета
        /// «Рудовоза»): Мох, радиус 250 км, g 2,698 м/с².
        /// </summary>
        private static void CheckSurface()
        {
            Console.WriteLine("Орбита после узла и поверхность (2026-12-05):");
            double body = 250000.0;
            double mu = 2.698 * body * body;
            double radius = body + 18000.0;
            double circular = Math.Sqrt(mu / radius);
            double peri;
            Vec3 r = new Vec3(radius, 0.0, 0.0);
            True("круговая орбита 18 км - не в поверхность",
                !SurfaceCheck.Hits(r, new Vec3(0.0, circular, 0.0), mu, body, out peri));
            True("скорость 320 м/с (вылет «Рудовоза») - в поверхность",
                SurfaceCheck.Hits(r, new Vec3(0.0, 320.0, 0.0), mu, body, out peri));
            Near("перицентр при 320 м/с, км над поверхностью", (peri - body) / 1000.0, -203.0, 40.0);
            True("гипербола вверх с низкой орбиты - не в поверхность",
                !SurfaceCheck.Hits(r, new Vec3(300.0, 1.5 * circular, 0.0), mu, body, out peri));
            True("падение по радиусу к поверхности - в поверхность",
                SurfaceCheck.Hits(r, new Vec3(-600.0, 100.0, 0.0), mu, body, out peri));
            True("разгон по орбите вверх - не в поверхность",
                !SurfaceCheck.Hits(r, new Vec3(0.0, 1.1 * circular, 0.0), mu, body, out peri));
        }

        /// <summary>
        /// Разгон на модели (<c>accel</c> - постоянное ускорение тяги, шаг 0,05 с). <c>toGo</c> - направление по остатку
        /// до плоскости цели, конец - остаток меньше 0,5 м/с; иначе - по долям узла относительно орбиты, конец -
        /// отдано Δv узла. Начало за половину длительности узла до него, как у исполнителя (перебор 2026-12-04: за 0,5
        /// длительности плоскость выходит на цель с точностью до градуса, за 0,8 - перелёт на 3-5°, за 0 - недолёт на 5°).
        /// <c>tilt</c> - угол между плоскостью до разгона и после.
        /// </summary>
        private static void Fly(Vec3 rNode, Vec3 vNode, double mu, Vec3 node, Vec3 normal, double accel, double duration,
            bool toGo, out Vec3 r, out Vec3 v, out double tilt, out double periapsis)
        {
            double omega = vNode.Length / rNode.Length;
            Vec3 vAfter = new Vec3(0.0, 0.0, 0.0);
            Vec3 hTarget = normal * Vec3.Cross(rNode, vNode).Length;
            vAfter = Vec3.Cross(hTarget, rNode) / (rNode.Length * rNode.Length);
            double energy = PlaneBurn.Energy(rNode, vAfter, mu);
            double momentum = PlaneBurn.Momentum(rNode, vAfter);
            double lead = 0.5 * duration;
            double a0 = -omega * lead;
            // Орбита до разгона - в плоскости XY, движение против часовой: положение (R cos a, R sin a, 0).
            double radius = rNode.Length;
            r = new Vec3(radius * Math.Cos(a0), radius * Math.Sin(a0), 0.0);
            v = new Vec3(-vNode.Length * Math.Sin(a0), vNode.Length * Math.Cos(a0), 0.0);
            Vec3 h0 = Vec3.Cross(r, v);
            double step = 0.05;
            double spent = 0.0;
            double limit = 3.0 * node.Length;
            while (spent < limit)
            {
                Vec3 push;
                if (toGo)
                {
                    Vec3 remaining;
                    if (!PlaneBurn.ToGo(r, v, normal, mu, energy, momentum, out remaining) || remaining.Length < 0.5)
                    {
                        break;
                    }
                    push = remaining * (accel / remaining.Length);
                }
                else
                {
                    if (spent >= node.Length)
                    {
                        break;
                    }
                    push = Ejection.FromNode(r, v, node);
                    push = push * (accel / push.Length);
                }
                Vec3 a1 = push - r * (mu / Math.Pow(r.Length, 3));
                Vec3 rMid = r + v * (0.5 * step);
                Vec3 vMid = v + a1 * (0.5 * step);
                Vec3 a2 = push - rMid * (mu / Math.Pow(rMid.Length, 3));
                r = r + vMid * step;
                v = v + a2 * step;
                spent += accel * step;
            }
            tilt = PlaneBurn.Degrees(h0, Vec3.Cross(r, v));
            periapsis = OrbitShape.Of(r, v, mu, 0.0).Periapsis;
        }

        /// <summary>Состояние в перицентре орбиты по элементам: ось на север - Z, отсчёт долготы узла - от X.</summary>
        private static OrbitShape Elements(double mu, double rp, double ra, double inc, double lan, double arg)
        {
            const double deg = Math.PI / 180.0;
            Vec3 n = new Vec3(Math.Sin(inc * deg) * Math.Sin(lan * deg), -Math.Sin(inc * deg) * Math.Cos(lan * deg),
                Math.Cos(inc * deg));
            Vec3 node = new Vec3(Math.Cos(lan * deg), Math.Sin(lan * deg), 0.0);
            Vec3 q = Vec3.Cross(n, node);
            Vec3 p = node * Math.Cos(arg * deg) + q * Math.Sin(arg * deg);
            Vec3 along = Vec3.Cross(n, p);
            double vp = Math.Sqrt(2.0 * mu * ra / (rp * (ra + rp)));
            return OrbitShape.Of(p * rp, along * vp, mu, 0.0);
        }

        /// <summary>Аргумент перицентра орбиты, °: от восходящего узла (Z × h) до перицентра по ходу.</summary>
        private static double ArgumentOf(OrbitShape shape)
        {
            Vec3 h = shape.Normal / shape.Normal.Length;
            Vec3 node = Vec3.Cross(new Vec3(0.0, 0.0, 1.0), h);
            node = node / node.Length;
            Vec3 r = shape.Position, v = shape.Velocity;
            Vec3 e = Vec3.Cross(v, shape.Normal) / shape.Mu - r / r.Length;
            double w = Math.Atan2(Vec3.Dot(e, Vec3.Cross(h, node)), Vec3.Dot(e, node)) * 180.0 / Math.PI;
            return w < 0.0 ? w + 360.0 : w;
        }

        /// <summary>Наклонение и долгота узла орбиты, °, в тех же осях.</summary>
        private static void PlaneOf(OrbitShape shape, out double inc, out double lan)
        {
            Vec3 h = shape.Normal / shape.Normal.Length;
            inc = Math.Acos(h.Z) * 180.0 / Math.PI;
            lan = Math.Atan2(h.X, -h.Y) * 180.0 / Math.PI;
            if (lan < 0.0)
            {
                lan += 360.0;
            }
        }

        /// <summary>
        /// Узлы взлёта после круговой орбиты (2026-12-09, <see cref="AscentNodes"/>): контракт «Тундра» у Кербина -
        /// 103,5 × 5623,168 км, наклонение 63,4°, Ω 96,6°, ω 270°. Ожидаемые числа - сами элементы контракта и vis-viva:
        /// с круговой 103,5 км до апоцентра 5623 км Δv = √(2μ·ra/(rp·(ra+rp))) − √(μ/rp) ≈ 763 м/с, как в журнале полёта.
        /// </summary>
        private static void CheckAscentNodes()
        {
            Console.WriteLine("Узлы взлёта: подъём апоцентра и поворот плоскости (2026-12-09):");
            const double mu = 3.5316e12;
            const double radius = 600000.0;
            double rp = radius + 103500.0;
            double ra = radius + 5623168.0;
            Vec3 north = new Vec3(0.0, 0.0, 1.0);

            // Подъём в точке ω = 270° с круговой орбиты в плоскости контракта.
            OrbitShape circle = Elements(mu, rp, rp, 63.4, 96.6, 0.0);
            double at;
            Vec3 r, v, dv;
            True("апоцентр выше орбиты - узел есть",
                AscentNodes.Raise(circle, 0.0, 270.0, north, ra, out at, out r, out v, out dv));
            OrbitShape raised = OrbitShape.Of(r, v + dv, mu, at);
            Near("Δv подъёма, м/с (vis-viva 763)", dv.Length,
                Math.Sqrt(2.0 * mu * ra / (rp * (ra + rp))) - Math.Sqrt(mu / rp), 1e-6);
            Near("перицентр после подъёма, км", raised.Periapsis / 1000.0, rp / 1000.0, 0.01);
            Near("апоцентр после подъёма, км", raised.Apoapsis / 1000.0, ra / 1000.0, 0.01);
            Near("аргумент перицентра, °", ArgumentOf(raised), 270.0, 0.01);
            double inc, lan;
            PlaneOf(raised, out inc, out lan);
            Near("наклонение не изменилось, °", inc, 63.4, 1e-6);
            Near("долгота узла не изменилась, °", lan, 96.6, 1e-6);
            True(string.Format("узел не раньше чем через {0:0} с: через {1:0} с", AscentNodes.Gap, at),
                at >= AscentNodes.Gap && at < AscentNodes.Gap + circle.Period);

            // Другие ω - перицентр там же, где прогрев.
            foreach (double arg in new[] { 0.0, 45.0, 180.0, 300.0 })
            {
                AscentNodes.Raise(circle, 0.0, arg, north, ra, out at, out r, out v, out dv);
                double got = ArgumentOf(OrbitShape.Of(r, v + dv, mu, at));
                double miss = Math.Abs(((got - arg) % 360.0 + 540.0) % 360.0 - 180.0);
                Near(string.Format("ω {0:0}°: аргумент перицентра {1:0.000}°, отличие по кругу, °", arg, got), miss, 0.0, 0.01);
            }
            AscentNodes.Raise(circle, 0.0, double.NaN, north, ra, out at, out r, out v, out dv);
            Near("ω не задан - через четверть периода, с", at, circle.Period * 0.25, 1e-6);
            True("апоцентр не выше орбиты - узла нет", !AscentNodes.Raise(circle, 0.0, 270.0, north, rp, out at, out r, out v, out dv));

            // Поворот плоскости: вышли на 62,4° и Ω 98,5° вместо 63,4° и 96,6°, как в полёте 2026-12-09.
            OrbitShape off = Elements(mu, rp, ra, 62.4, 98.5, 270.0);
            Vec3 target = Elements(mu, rp, rp, 63.4, 96.6, 0.0).Normal;
            double angle;
            True("угол 2° - узел поворота есть",
                AscentNodes.PlaneTurn(off, 0.0, target, 0.05, 30.0, 0.0, out at, out r, out v, out dv, out angle));
            Near("угол между плоскостями, ° (по нормалям ≈1,97)", angle, 1.97, 0.01);
            OrbitShape turned = OrbitShape.Of(r, v + dv, mu, at);
            Near("после поворота до плоскости, °", OrbitShape.Angle(turned.Normal, target), 0.0, 1e-6);
            PlaneOf(turned, out inc, out lan);
            Near("наклонение после поворота, °", inc, 63.4, 1e-6);
            Near("долгота узла после поворота, °", lan, 96.6, 1e-6);
            Near("перицентр не изменился, км", turned.Periapsis / 1000.0, rp / 1000.0, 0.001);
            Near("апоцентр не изменился, км", turned.Apoapsis / 1000.0, ra / 1000.0, 0.001);
            Vec3 rr, vv;
            off.StateAt(at, out rr, out vv);
            double speed = vv.Length;
            True(string.Format("выбрана дешёвая точка: Δv {0:0.0} м/с, скорость там {1:0} м/с (у перицентра {2:0})", dv.Length,
                speed, Math.Sqrt(2.0 * mu * ra / (rp * (ra + rp)))), dv.Length < 40.0 && speed < 1500.0);
            True("поворот дешевле порога по Δv - узла нет", !AscentNodes.PlaneTurn(off, 0.0, target, 0.05, 30.0, dv.Length + 1.0, out at, out r, out v, out dv, out angle));
            True("угол меньше 0,05° - узла нет",
                !AscentNodes.PlaneTurn(off, 0.0, off.Normal, 0.05, 30.0, 0.0, out at, out r, out v, out dv, out angle));
        }

        private static void Near(string title, double actual, double expected, double tolerance)
        {
            Report(title, Math.Abs(actual - expected) <= tolerance,
                string.Format("{0:G8}, ожидалось {1:G8} ± {2:G3}", actual, expected, tolerance));
        }

        private static void Same<T>(string title, T actual, T expected)
        {
            Report(title, EqualityComparer<T>.Default.Equals(actual, expected),
                string.Format("«{0}», ожидалось «{1}»", actual, expected));
        }

        private static void True(string title, bool condition)
        {
            Report(title, condition, "нет");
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
