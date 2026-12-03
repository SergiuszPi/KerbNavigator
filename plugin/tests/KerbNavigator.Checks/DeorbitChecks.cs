using System;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Конец схода с орбиты (2026-11-04). «Рудовоз-v2-Дюна» у Дюны: двигатель выключен, в окне «Сход с орбиты: перицентр
    /// 20,0 км, цель - 20,0 км», время не ускоряется, в <c>KSP.log</c> нет строки «сход окончен». Отладка была выключена,
    /// поэтому числа - из сохранения и снимка. Сход здесь летит шагами физики на настоящих <see cref="Descent.DeorbitLeft"/>,
    /// <see cref="Burn.Throttle"/> и <see cref="Burn.Rise"/>; рядом те же случаи прежними правилами
    /// (<see cref="FlyDeorbit"/>, <c>oldRule</c>), поэтому видно и «до», и «после».
    /// </summary>
    internal static partial class ManeuverChecks
    {
        private sealed class DeorbitBody
        {
            public string Name;
            public double Mu;
            public double Radius;
            public double Depth;
            public double Day;

            /// <summary>Высшая точка рельефа, м: по таблицам тел, из игры (<c>PQS.radiusMax</c>) здесь её не взять.</summary>
            public double Highest;

            /// <summary>Низкая орбита, м над уровнем моря.</summary>
            public double Low;

            /// <summary>Цель схода от центра тела, м.</summary>
            public double Target
            {
                get { return Radius + Descent.DeorbitPeriapsis(Depth > 0.0, Depth, Radius); }
            }

            public Vec3 Spin
            {
                get { return new Vec3(0.0, 0.0, 2.0 * Math.PI / Day); }
            }
        }

        private sealed class DeorbitCraft
        {
            public string Name;
            public double Thrust;
            public double Mass;
            public double Isp;

            public double Accel
            {
                get { return Thrust / Mass; }
            }
        }

        private struct DeorbitFlight
        {
            /// <summary>Фаза сменилась; иначе аппарат молчит или тянет дольше предела.</summary>
            public bool Over;

            public double Time;
            public double DeltaV;
            public double Mass;
            public double Periapsis;
            public Vec3 R;
            public Vec3 V;
        }

        private static readonly DeorbitBody DeorbitDuna = new DeorbitBody
        {
            Name = "Дюна", Mu = 3.0136321e11, Radius = 320000.0, Depth = 50000.0, Day = 65517.859, Highest = 8264.0, Low = 62537.0,
        };

        private static readonly DeorbitBody[] DeorbitBodies =
        {
            DeorbitDuna,
            new DeorbitBody { Name = "Кербин", Mu = 3.5316e12, Radius = 600000.0, Depth = 70000.0, Day = 21549.425, Highest = 6764.0, Low = 80000.0 },
            new DeorbitBody { Name = "Ева", Mu = 8.1717302e12, Radius = 700000.0, Depth = 90000.0, Day = 80500.0, Highest = 7526.0, Low = 100000.0 },
            new DeorbitBody { Name = "Муна", Mu = 6.5138398e10, Radius = 200000.0, Depth = 0.0, Day = 138984.38, Highest = 7061.0, Low = 20000.0 },
        };

        /// <summary>«Рудовоз» с этого полёта: по сохранению 72,4 т сухого, 77,68 т топлива, 7 RE-J10 по 375 кН.</summary>
        private static readonly DeorbitCraft DeorbitOreShip = new DeorbitCraft { Name = "«Рудовоз» 150 т", Thrust = 2625.0, Mass = 150.078, Isp = 380.0 };

        private static readonly DeorbitCraft[] DeorbitCrafts =
        {
            new DeorbitCraft { Name = "лёгкий 200 м/с²", Thrust = 1000.0, Mass = 5.0, Isp = 300.0 },
            new DeorbitCraft { Name = "«Рудовоз» 95 т, как на Айке", Thrust = 2625.0, Mass = 95.0, Isp = 380.0 },
            DeorbitOreShip,
            new DeorbitCraft { Name = "10 м/с²", Thrust = 100.0, Mass = 10.0, Isp = 320.0 },
            new DeorbitCraft { Name = "5 м/с²", Thrust = 60.0, Mass = 12.0, Isp = 345.0 },
            new DeorbitCraft { Name = "0,5 м/с²", Thrust = 60.0, Mass = 120.0, Isp = 800.0 },
        };

        private static void CheckDeorbitEnd()
        {
            Console.WriteLine("Конец схода с орбиты:");
            CheckDeorbitCase();
            CheckDeorbitLeft();
            CheckDeorbitSweep();
            CheckDeorbitWarp();
        }

        /// <summary>
        /// Случай автора. Элементы - <c>quicksave.sfs</c> 23:10:16, через 3 с после «Остановить». Снимок: апоцентр 62,5374 км,
        /// перицентр 20,0027 км, период 41 м 25 с, до апоцентра 39 м 52 с, 862,3 м/с, запас 2 604 м/с.
        /// </summary>
        private static void CheckDeorbitCase()
        {
            DeorbitBody duna = DeorbitDuna;
            var orbit = new KeplerOrbit
            {
                Mu = duna.Mu, SemiMajorAxis = 361270.03113989788, Eccentricity = 0.058868007689037861, Inclination = 0.036263190258553214,
                Lan = 197.39306470910734, ArgumentOfPeriapsis = 346.97569797610515, MeanAnomalyAtEpoch = 3.6706241799295865,
                Epoch = 14333222.124030851,
            };
            double target = duna.Target;
            Near("цель схода у Дюны, м от центра: 40 % от 50 км", target, 340000.0, 1e-9);
            Near("сохранение: период, с (на снимке 41 м 25 с)", orbit.Period, 2485.0, 1.0);
            Near("сохранение: апоцентр, м (на снимке 62,5374 км)", orbit.SemiMajorAxis * (1.0 + orbit.Eccentricity) - duna.Radius, 62537.4, 0.5);
            Near("сохранение: перицентр, м (на снимке 20,0027 км)", orbit.SemiMajorAxis * (1.0 - orbit.Eccentricity) - duna.Radius, 20002.7, 0.5);

            // Снимок: прошло P − 39 м 52 с от апоцентра, а M = π там на (π − M₀)/n от эпохи.
            double shot = orbit.Epoch + (Math.PI - orbit.MeanAnomalyAtEpoch) / orbit.MeanMotion + orbit.Period - (39.0 * 60.0 + 52.0);
            Vec3 r, v;
            orbit.StateAt(shot, out r, out v);
            Near("модель повторяет снимок: скорость, м/с", v.Length, 862.3, 0.1);

            Vec3 dv;
            Same("импульс считается", OrbitBurn.ToPeriapsis(r, v, duna.Mu, target, out dv), PlanTrouble.None);
            Near("импульса оставалось, м/с", dv.Length, 0.0019, 0.0001);
            True("прежде: тягу гасил порог 0,01 м/с", dv.Length < 0.01);
            True("прежде: а фазу менял перицентр не выше цели, он выше", OrbitShape.Of(r, v, duna.Mu, shot).Periapsis > target);

            Vec3 burn;
            Near("теперь сход кончен: остаток - ноль", Descent.DeorbitLeft(r, v, duna.Mu, target, out burn), 0.0, 0.0);
            Near("и импульса больше нет", burn.Length, 0.0, 0.0);

            DeorbitCraft ship = DeorbitOreShip;
            Near("аппарат: ускорение, м/с²", ship.Accel, 17.49, 0.01);
            double fuel = 77.678 - 2.09;
            Near("аппарат: запас по Циолковскому, м/с (на снимке 2 604, без 2,09 т монотоплива)",
                ship.Isp * Burn.G0 * Math.Log(ship.Mass / (ship.Mass - fuel)), 2604.0, 10.0);
            double step = Burn.MinThrottle * ship.Accel * 0.02;
            Near("при 5 % тяги шаг физики даёт, м/с", step, 0.0175, 0.0001);

            // Прежними правилами с той же орбиты 61,0 × 62,54 км: как ляжет последний шаг. Попал в 0,01 м/с над целью из его
            // 0,0175 - тяга ноль, а перицентр выше: доля 0,01 / 0,0175 = 57 %. Перепрыгнул - фаза сменилась.
            int stuck = 0, runs = 0;
            double low = double.PositiveInfinity, high = double.NegativeInfinity;
            bool allOver = true;
            for (int i = 0; i < 120; i++)
            {
                Vec3 r0, v0;
                DeorbitStart(duna, 61000.0, 62537.36, i / 120.0, out r0, out v0);
                DeorbitCraft varied = DeorbitVaried(ship, i);
                DeorbitFlight old = FlyDeorbit(r0, v0, duna.Mu, target, varied, true);
                runs++;
                if (!old.Over)
                {
                    stuck++;
                    low = Math.Min(low, old.Periapsis - duna.Radius);
                    high = Math.Max(high, old.Periapsis - duna.Radius);
                }
                DeorbitFlight now = FlyDeorbit(r0, v0, duna.Mu, target, varied, false);
                allOver = allOver && now.Over && Math.Abs(now.Periapsis - target) < 30.0;
            }
            Near(string.Format("прежними правилами застревает: {0} из {1}", stuck, runs), (double)stuck / runs, 0.57, 0.1);
            True(string.Format("прежде вставал в полосе 15 м над целью: {0:0.0}–{1:0.0} м, а на снимке 20 002,7", low, high),
                low > 20000.0 && high < 20015.0 && low < 20002.7 && high > 20002.7);
            True("теперь все эти сходы кончились, перицентр ближе 30 м к цели", allOver);

            // Слабее 10 м/с² шаг при 5 % тяги меньше 0,01 м/с: перепрыгнуть полосу нечем, застревал каждый.
            foreach (double accel in new[] { 9.9, 5.0, 0.5 })
            {
                var weak = new DeorbitCraft { Name = "слабый", Thrust = accel * 10.0, Mass = 10.0, Isp = 320.0 };
                int weakStuck = 0, weakOver = 0;
                for (int i = 0; i < 24; i++)
                {
                    Vec3 r0, v0;
                    DeorbitStart(duna, 61000.0, 62537.36, i / 24.0, out r0, out v0);
                    weakStuck += FlyDeorbit(r0, v0, duna.Mu, target, weak, true).Over ? 0 : 1;
                    weakOver += FlyDeorbit(r0, v0, duna.Mu, target, weak, false).Over ? 1 : 0;
                }
                True(string.Format("{0} м/с²: прежде застревали {1} из 24, теперь кончились {2} из 24", accel, weakStuck, weakOver),
                    weakStuck == 24 && weakOver == 24);
            }
        }

        /// <summary>Что значит остаток: импульс с формул vis-viva, полоса конца, случаи, когда гасить нечего.</summary>
        private static void CheckDeorbitLeft()
        {
            // Кербин, круговая 100 км, цель 28 км. Круговая √(μ/r) = 2 246,14 м/с; в апоцентре эллипса
            // 700 × 628 км √(2μ·rp/(ra·(ra + rp))) = 2 184,40; разница 61,74 м/с.
            const double ra = 700000.0, rp = 628000.0;
            double vc = Math.Sqrt(KerbinMu / ra);
            double va = Math.Sqrt(2.0 * KerbinMu * rp / (ra * (ra + rp)));
            var r = new Vec3(ra, 0.0, 0.0);
            Vec3 burn;
            double left = Descent.DeorbitLeft(r, new Vec3(0.0, vc, 0.0), KerbinMu, rp, out burn);
            Near("Кербин 100 км → 28 км: остаток, м/с", left, 61.74, 0.01);
            Near("он же по vis-viva, м/с", left, vc - va, 1e-6);
            Near("импульс против хода", burn.Y, -left, 1e-9);
            Near("импульс горизонтальный", burn.X, 0.0, 1e-12);

            // Полоса конца: орбита уже нужная, в апоцентре сверху добавлено δ м/с. Перицентр выше цели всю эту полосу.
            left = Descent.DeorbitLeft(r, new Vec3(0.0, va + 1.1 * Descent.DeorbitEnd, 0.0), KerbinMu, rp, out burn);
            Near("над порогом сход идёт: остаток, м/с", left, 1.1 * Descent.DeorbitEnd, 1e-6);
            left = Descent.DeorbitLeft(r, new Vec3(0.0, va + 0.9 * Descent.DeorbitEnd, 0.0), KerbinMu, rp, out burn);
            Near("под порогом сход кончен, хотя перицентр ещё выше цели", left, 0.0, 0.0);
            True("он и правда выше", OrbitShape.Of(r, new Vec3(0.0, va + 0.9 * Descent.DeorbitEnd, 0.0), KerbinMu, 0.0).Periapsis > rp);
            left = Descent.DeorbitLeft(r, new Vec3(0.0, va - 1.0, 0.0), KerbinMu, rp, out burn);
            Near("перицентр ниже цели: импульс вышел бы по ходу, сход кончен", left, 0.0, 0.0);
            True("без импульса", burn.Length == 0.0);
            left = Descent.DeorbitLeft(new Vec3(rp - 1000.0, 0.0, 0.0), new Vec3(0.0, 2000.0, 0.0), KerbinMu, rp, out burn);
            Near("аппарат ниже цели: сход кончен", left, 0.0, 0.0);
            left = Descent.DeorbitLeft(r, new Vec3(-50.0, 0.0, 0.0), KerbinMu, rp, out burn);
            Near("отвесно падает: гасить нечего, сход кончен", left, 0.0, 0.0);

            // Что 0,01 м/с значит в метрах перицентра: Δrp/Δv = va·(ra + rp)²/μ в апоцентре. Дюна: 861·(722 537)²/μ = 1 492 м на
            // м/с; Кербин 100 км: 2 184·(1 328 000)²/μ = 1 091; Кербин с орбиты Муны: 171·(12 628 000)²/μ = 7 725.
            Near("Дюна 62,5 км: порог - столько метров перицентра", DeorbitPeriapsisError(DeorbitDuna, 62537.0), 14.9, 0.1);
            Near("Кербин 100 км: столько же", DeorbitPeriapsisError(DeorbitBodies[1], 100000.0), 10.9, 0.1);
            Near("Кербин с орбиты Муны: столько же", DeorbitPeriapsisError(DeorbitBodies[1], 12000000.0 - 600000.0), 77.25, 0.1);
        }

        /// <summary>
        /// Тот же аппарат с массой чуть больше: на круговой орбите все места одинаковы, и без этого каждый сход повторял бы
        /// один и тот же последний шаг.
        /// </summary>
        private static DeorbitCraft DeorbitVaried(DeorbitCraft craft, int index)
        {
            return new DeorbitCraft { Name = craft.Name, Thrust = craft.Thrust, Mass = craft.Mass * (1.0 + 1e-3 * index), Isp = craft.Isp };
        }

        /// <summary>Сколько метров перицентра - порог <see cref="Descent.DeorbitEnd"/> в апоцентре, когда перицентр уже у цели.</summary>
        private static double DeorbitPeriapsisError(DeorbitBody body, double apoapsis)
        {
            double ra = body.Radius + apoapsis;
            double rp = body.Target;
            double va = Math.Sqrt(2.0 * body.Mu * rp / (ra * (ra + rp)));
            return DeorbitSensitivity(new Vec3(ra, 0.0, 0.0), new Vec3(0.0, va, 0.0), body.Mu) * Descent.DeorbitEnd;
        }

        /// <summary>
        /// Тела с атмосферой и без, массы и тяги, места на витке. Сход должен кончиться: не застрять и не кончиться раньше -
        /// перицентр выше цели меньше чем на 100 м (сколько это на каждой орбите, см. <see cref="CheckDeorbitLeft"/>), ниже - не
        /// больше последнего шага при 5 % тяги. Предел времени: дважды импульс на ускорение и минута.
        /// </summary>
        private static void CheckDeorbitSweep()
        {
            foreach (DeorbitBody body in DeorbitBodies)
            {
                double top = body.Low + 0.5 * body.Radius;
                double far = 10.0 * body.Radius;
                foreach (DeorbitCraft craft in DeorbitCrafts)
                {
                    DeorbitCase(body, craft, "низкая круговая", body.Low, body.Low, 0.0, 0.02);
                    DeorbitCase(body, craft, "эллипс", body.Low, top, 0.0, 0.02);
                    // С высокого эллипса импульс у самого перицентра огромный, а аппарат тут слабый: минуты шагов ради того же.
                    if (craft.Accel >= 5.0)
                    {
                        DeorbitCase(body, craft, "высокий эллипс", body.Low, far, 0.0, 0.02);
                    }
                }
                // Нос в воротах полной тяги, но не точно: 4,9° вверх. Физическое ускорение ×4: шаг 0,08 с.
                DeorbitCase(body, DeorbitOreShip, "эллипс, нос 4,9° от импульса", body.Low, top, 4.9, 0.02);
                DeorbitCase(body, DeorbitOreShip, "эллипс, шаг ×4", body.Low, top, 0.0, 0.08);
            }

            // Ионный, сход на четверть витка: импульс считается заново на каждом шаге, конец тот же.
            var ion = new DeorbitCraft { Name = "ионный 0,1 м/с²", Thrust = 2.0, Mass = 20.0, Isp = 4200.0 };
            DeorbitCase(DeorbitDuna, ion, "низкая круговая", DeorbitDuna.Low, DeorbitDuna.Low, 0.0, 0.02);
            DeorbitCase(DeorbitBodies[3], ion, "низкая круговая", DeorbitBodies[3].Low, DeorbitBodies[3].Low, 0.0, 0.02);
        }

        private static void DeorbitCase(DeorbitBody body, DeorbitCraft craft, string name, double periapsis, double apoapsis, double tilt, double dt)
        {
            const int Places = 8;
            double target = body.Target;
            bool ok = true;
            int oldStuck = 0;
            double lowest = double.PositiveInfinity, highest = double.NegativeInfinity, shortest = double.PositiveInfinity, longest = 0.0,
                least = double.PositiveInfinity, most = 0.0;
            for (int i = 0; i < Places; i++)
            {
                Vec3 r0, v0;
                DeorbitStart(body, periapsis, apoapsis, (i + 0.37) / Places, out r0, out v0);
                DeorbitCraft varied = DeorbitVaried(craft, i);
                DeorbitFlight flight = FlyDeorbit(r0, v0, body.Mu, target, varied, false, tilt, dt);
                double error = flight.Periapsis - target;
                double sensitivity = DeorbitSensitivity(flight.R, flight.V, body.Mu);
                double lastStep = (Burn.MinThrottle * craft.Thrust / flight.Mass * dt + Descent.DeorbitEnd) * sensitivity;
                ok = ok && flight.Over && error <= 100.0 && error >= -1.1 * lastStep;
                lowest = Math.Min(lowest, error);
                highest = Math.Max(highest, error);
                shortest = Math.Min(shortest, flight.Time);
                longest = Math.Max(longest, flight.Time);
                least = Math.Min(least, flight.DeltaV);
                most = Math.Max(most, flight.DeltaV);
                oldStuck += FlyDeorbit(r0, v0, body.Mu, target, varied, true, tilt, dt).Over ? 0 : 1;
            }
            True(string.Format("{0}, {1}, {2}: кончен за {3:0.0}–{4:0.0} с, {5:0.0}–{6:0.0} м/с, от цели {7:0}…{8:0} м; прежде застревало {9} из {10}",
                body.Name, name, craft.Name, shortest, longest, least, most, lowest, highest, oldStuck, Places), ok);
        }

        /// <summary>
        /// После схода - ускорение вне атмосферы: автопилот просит его, если до <see cref="Descent.WarpEnd"/> за вычетом запаса
        /// больше 30 с (<c>WarpRun</c>); запас - 30 с и разворот на 1 рад, не больше минуты (<c>WarpLeadTime</c>). То есть 120 с
        /// хватает при любом аппарате.
        /// </summary>
        private static void CheckDeorbitWarp()
        {
            // Вход по уравнению Кеплера от апоцентра нового эллипса, (π − M)/n. Дюна: M = 1,940, n = 2,5285e-3. Кербин 680 × 628 км:
            // M = 2,203, n = 3,5532e-3. Ева 800 × 736 км: M = 2,299, n = 4,2473e-3.
            DeorbitWarpCase(DeorbitDuna, DeorbitOreShip, 476.0);
            DeorbitWarpCase(DeorbitBodies[1], DeorbitOreShip, 264.0);
            DeorbitWarpCase(DeorbitBodies[2], DeorbitOreShip, 198.0);

            // Случай автора: снимок на 93 с за апоцентром, значит, с него до входа 476 − 93 с. Этого времени и не хватило.
            DeorbitBody duna = DeorbitDuna;
            var author = new KeplerOrbit
            {
                Mu = duna.Mu, SemiMajorAxis = 361270.03113989788, Eccentricity = 0.058868007689037861, MeanAnomalyAtEpoch = Math.PI + 93.0 * 2.5285e-3,
            };
            Vec3 r, v;
            author.StateAt(0.0, out r, out v);
            double end = Descent.WarpEnd(OrbitShape.Of(r, v, duna.Mu, 0.0), duna.Spin, duna.Radius, new Lander(2625.0, 150.0, 380.0, 0.0), duna.Highest, 5.8,
                duna.Depth, 0.0);
            Near("случай автора: со снимка до входа в атмосферу, с", end, 383.0, 3.0);
            True("у Дюны рельеф ниже цели схода: конец ускорения - только вход", duna.Highest < duna.Target - duna.Radius);

            // Без атмосферы конец ускорения - торможение над высшей точкой рельефа. Перицентр −20 км, эллипс 220 × 180 км:
            // 207 км от центра на пути вниз - через 458 с от апоцентра (M = 1,835, n = 2,8535e-3). Торможение чуть раньше.
            DeorbitBody mun = DeorbitBodies[3];
            DeorbitStart(mun, mun.Low, mun.Low, 0.0, out r, out v);
            DeorbitFlight flight = FlyDeorbit(r, v, mun.Mu, mun.Target, DeorbitOreShip, false);
            OrbitShape shape = OrbitShape.Of(flight.R, flight.V, mun.Mu, flight.Time);
            Near("Муна: высшая точка рельефа, с от апсиды", shape.NextDescent(mun.Radius + mun.Highest, flight.Time) - 0.5 * flight.Time, 458.0, 3.0);
            end = Descent.WarpEnd(shape, mun.Spin, mun.Radius, new Lander(DeorbitOreShip.Thrust, flight.Mass, DeorbitOreShip.Isp, 0.0), mun.Highest, 5.8, 0.0, flight.Time);
            True(string.Format("Муна, «Рудовоз» 150 т: тормозить за {0:0} с до рельефа, ускорять {1:0} с",
                    shape.NextDescent(mun.Radius + mun.Highest, flight.Time) - end, end - flight.Time - 90.0),
                end - flight.Time > 120.0 && end < shape.NextDescent(mun.Radius + mun.Highest, flight.Time));

            // Чем слабее тяга, тем раньше торможение. 5 м/с² - ещё есть что ускорять; при 2 м/с² от низкой орбиты тормозить
            // надо сразу: ускорять незачем, и это не ошибка.
            var middle = new DeorbitCraft { Name = "5 м/с²", Thrust = 5.0, Mass = 1.0, Isp = 320.0 };
            flight = FlyDeorbit(r, v, mun.Mu, mun.Target, middle, false);
            shape = OrbitShape.Of(flight.R, flight.V, mun.Mu, flight.Time);
            end = Descent.WarpEnd(shape, mun.Spin, mun.Radius, new Lander(middle.Thrust, flight.Mass, middle.Isp, 0.0), mun.Highest, 5.8, 0.0, flight.Time);
            True(string.Format("Муна, 5 м/с²: торможение раньше, ускорять ещё есть что, {0:0} с", end - flight.Time),
                end - flight.Time > 120.0 && end - flight.Time < 431.0);
            var weak = new DeorbitCraft { Name = "2 м/с²", Thrust = 2.0, Mass = 1.0, Isp = 320.0 };
            flight = FlyDeorbit(r, v, mun.Mu, mun.Target, weak, false);
            shape = OrbitShape.Of(flight.R, flight.V, mun.Mu, flight.Time);
            end = Descent.WarpEnd(shape, mun.Spin, mun.Radius, new Lander(weak.Thrust, flight.Mass, weak.Isp, 0.0), mun.Highest, 5.8, 0.0, flight.Time);
            Near("Муна, 2 м/с²: тормозить сразу, ускорять незачем, с", end - flight.Time, 0.0, 1.0);

            // Правило «размах меньше 1°» (e0e3d9d): конец тяги при 5 % - толчок мал, и через 3 с автопилот уже просит.
            Near("после схода качается на 0,5° - просит через 3 с, с", CalmAt(new CalmWatch(), t => Sway(0.5, 2.0, t), Still), 3.0, 0.05);
            Near("детали на 0,5° - через 5 с, с", CalmAt(new CalmWatch(), Still, t => Sway(0.5, 2.0, t)), 5.0, 0.05);
            Near("качается без конца - всё равно просит через 2 минуты, с", CalmAt(new CalmWatch(), t => Sway(5.0, 2.0, t), Still), CalmWatch.MaxWait, 0.05);

            // Нижний край: круговая прямо над атмосферой, вход почти сразу. При быстром развороте запас 37 с, и 45 с ускорить ещё
            // можно; при медленном запас 90 с, и автопилот не просит. Оба исхода верны: важно, что есть число, с которым сравнивать.
            DeorbitBody kerbin = DeorbitBodies[1];
            DeorbitStart(kerbin, 71000.0, 71000.0, 0.0, out r, out v);
            flight = FlyDeorbit(r, v, kerbin.Mu, kerbin.Target, DeorbitOreShip, false);
            shape = OrbitShape.Of(flight.R, flight.V, kerbin.Mu, flight.Time);
            end = Descent.WarpEnd(shape, kerbin.Spin, kerbin.Radius, new Lander(DeorbitOreShip.Thrust, flight.Mass, DeorbitOreShip.Isp, 0.0),
                kerbin.Highest, 5.8, kerbin.Depth, flight.Time);
            Near("Кербин 71 км: до входа, с", end - flight.Time, 82.0, 3.0);

            // Орбита выше и рельефа, и атмосферы: конца ускорения нет, просить его незачем.
            DeorbitStart(kerbin, 80000.0, 100000.0, 0.5, out r, out v);
            True("орбита над атмосферой: конца ускорения нет", double.IsNaN(Descent.WarpEnd(OrbitShape.Of(r, v, kerbin.Mu, 0.0), kerbin.Spin, kerbin.Radius,
                new Lander(100.0, 10.0, 300.0, 0.0), kerbin.Highest, 5.8, kerbin.Depth, 0.0)));
        }

        /// <summary>Сход с низкой круговой орбиты и сколько потом можно ускорять. <paramref name="expected"/> - с от апсиды до входа, по уравнению Кеплера.</summary>
        private static void DeorbitWarpCase(DeorbitBody body, DeorbitCraft craft, double expected)
        {
            Vec3 r, v;
            DeorbitStart(body, body.Low, body.Low, 0.0, out r, out v);
            DeorbitFlight flight = FlyDeorbit(r, v, body.Mu, body.Target, craft, false);
            OrbitShape shape = OrbitShape.Of(flight.R, flight.V, body.Mu, flight.Time);
            double end = Descent.WarpEnd(shape, body.Spin, body.Radius, new Lander(craft.Thrust, flight.Mass, craft.Isp, 0.0), body.Highest,
                5.8, body.Depth, flight.Time);
            True(string.Format("{0}: сход кончился, можно ускорять {1:0} с из {2:0}", body.Name, end - flight.Time - 90.0, end - flight.Time),
                flight.Over && end - flight.Time > 120.0);
            // Импульс длится секунды, и его середина - та самая апсида: расчёт от неё, а ускорение от конца импульса.
            Near(body.Name + ": конец ускорения, с от апсиды", end - flight.Time + 0.5 * flight.Time, expected, 3.0);
        }

        /// <summary>Положение и скорость на орбите с такими высотами, <paramref name="share"/> витка от перицентра.</summary>
        private static void DeorbitStart(DeorbitBody body, double periapsis, double apoapsis, double share, out Vec3 r, out Vec3 v)
        {
            double rp = body.Radius + periapsis;
            double ra = body.Radius + apoapsis;
            var orbit = new KeplerOrbit
            {
                Mu = body.Mu, SemiMajorAxis = 0.5 * (rp + ra), Eccentricity = (ra - rp) / (ra + rp), MeanAnomalyAtEpoch = 2.0 * Math.PI * share,
            };
            orbit.StateAt(0.0, out r, out v);
        }

        /// <summary>
        /// Сход шагами физики: как у автопилота, <c>Steer</c> считает тягу, <c>Drive</c> её ставит, шаг физики применяет.
        /// <paramref name="oldRule"/> - условия до 2026-11-04 дословно (<c>LandingPilot.DeorbitBurn</c> и <c>Update</c>): тяга
        /// ноль при импульсе меньше 0,01 м/с, фаза - перицентр не выше цели. 5 с без тяги при той же фазе - застрял.
        /// </summary>
        private static DeorbitFlight FlyDeorbit(Vec3 r, Vec3 v, double mu, double target, DeorbitCraft craft, bool oldRule, double tilt = 0.0, double dt = 0.02)
        {
            double mass = craft.Mass;
            double flow = craft.Isp > 0.0 ? craft.Thrust / (craft.Isp * Burn.G0) : 0.0;
            double throttle = 0.0, time = 0.0, delivered = 0.0, silent = 0.0;
            Vec3 burn;
            double limit = 2.0 * Descent.DeorbitLeft(r, v, mu, target, out burn) / craft.Accel + 60.0;
            bool over = false;
            while (time < limit)
            {
                double left = oldRule ? OldDeorbitLeft(r, v, mu, target, out burn) : Descent.DeorbitLeft(r, v, mu, target, out burn);
                if (!oldRule && left <= 0.0)
                {
                    over = true;
                    break;
                }
                throttle = Burn.Rise(throttle, left > 0.0 ? Burn.Throttle(left, craft.Thrust / mass) : 0.0, dt);
                if (throttle > 0.0 && left > 0.0)
                {
                    double angle = tilt * Math.PI / 180.0;
                    Vec3 axis = burn / left * Math.Cos(angle) + r / r.Length * Math.Sin(angle);
                    double accel = throttle * craft.Thrust / mass;
                    v = v + axis * (accel * dt);
                    delivered += accel * dt;
                    mass -= flow * throttle * dt;
                }
                Vec3 nextR, nextV;
                Conic.Propagate(r, v, mu, dt, out nextR, out nextV);
                r = nextR;
                v = nextV;
                time += dt;
                if (oldRule)
                {
                    if (OrbitShape.Of(r, v, mu, time).Periapsis <= target)
                    {
                        over = true;
                        break;
                    }
                    silent = throttle > 0.0 ? 0.0 : silent + dt;
                    if (silent > 5.0)
                    {
                        break;
                    }
                }
            }
            return new DeorbitFlight
            {
                Over = over, Time = time, DeltaV = delivered, Mass = mass, Periapsis = OrbitShape.Of(r, v, mu, time).Periapsis, R = r, V = v,
            };
        }

        /// <summary>Порог тяги до 2026-11-04: импульс меньше 0,01 м/с или по ходу - тяга ноль.</summary>
        private static double OldDeorbitLeft(Vec3 r, Vec3 v, double mu, double target, out Vec3 burn)
        {
            PlanTrouble trouble = OrbitBurn.ToPeriapsis(r, v, mu, target, out burn);
            if (trouble != PlanTrouble.None || burn.Length < 0.01 || Vec3.Dot(burn, v) > 0.0)
            {
                burn = new Vec3();
                return 0.0;
            }
            return burn.Length;
        }

        /// <summary>Метров перицентра на 1 м/с горизонтальной скорости - настоящей формулой.</summary>
        private static double DeorbitSensitivity(Vec3 r, Vec3 v, double mu)
        {
            double rn = r.Length;
            Vec3 up = r / rn;
            double vr = Vec3.Dot(v, up);
            double vt = (v - up * vr).Length;
            const double Probe = 0.001;
            return (OrbitBurn.PeriapsisAt(rn, vr, vt + Probe, mu) - OrbitBurn.PeriapsisAt(rn, vr, vt - Probe, mu)) / (2.0 * Probe);
        }
    }
}
