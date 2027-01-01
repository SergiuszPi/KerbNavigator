using System;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Посадка «где придётся» не на склон (2026-12-08, <see cref="LandingSlope"/>): уклон, выбор места и посадка целиком у
    /// Муны с выбором места, как его ведёт автопилот, - на рельефе со склоном там, где аппарат сел бы без сдвига.
    /// </summary>
    internal static partial class ManeuverChecks
    {
        private struct SlopeLanding
        {
            public double Touch;
            public double Speed;
            public double Side;
            public double Lowest;
            public double DeltaV;
            public SlopeSite Site;
            public double Reach;
        }

        private static void CheckLandingSlope()
        {
            Console.WriteLine("Посадка: не на склон:");

            // Уклон по четырём высотам: подъём 1 м на 10 м пути (по 5 м в стороны) - atan(0,1) = 5,71°; вбок столько же -
            // atan(0,1·√2) = 8,05°; ровно - ноль.
            Near("уклон: 1 м на 10 м вдоль хода, °", LandingSlope.Slope(1.0, 0.0, 0.0, 0.0, 5.0), 5.7106, 1e-3);
            Near("уклон: и вбок столько же, °", LandingSlope.Slope(1.0, 0.0, 0.0, 1.0, 5.0), 8.0495, 1e-3);
            Near("уклон: ровно, °", LandingSlope.Slope(3.0, 3.0, 3.0, 3.0, 5.0), 0.0, 1e-12);
            Near("размер: половина большего из X и Z, м", LandingSlope.Half(6.0, 9.0), 4.5, 1e-12);
            Near("размер: не меньше 2 м", LandingSlope.Half(1.0, 1.0), 2.0, 1e-12);
            Near("размер: не больше 25 м", LandingSlope.Half(80.0, 3.0), 25.0, 1e-12);

            // Стена: до места рельеф прежний, за ним - 20 м высоты на метр.
            Func<double, double> walled = LandingSlope.Walled(x => 100.0, 500.0);
            Near("стена: до места - рельеф", walled(400.0), 100.0, 1e-12);
            Near("стена: в 10 м за местом - на 200 м выше", walled(510.0), 300.0, 1e-12);

            // Выбор: склон 15° от 1 000 до 1 300 м, остальное ровно; ровно и на 40 м кругом - до 950 и от 1 340. С 1 050 ближе
            // назад (950) - на 100 м раньше; с 1 250
            // вперёд ближе (1 350) - на 100 м позже, если можно; нельзя позже - назад, на 300 м.
            Func<double, double> ramp = x => x >= 1000.0 && x < 1300.0 ? 15.0 : 2.0;
            SlopeSite back = LandingSlope.Choose(1050.0, 0.0, 3000.0, ramp);
            True("выбор: склон замечен", back.Steep && back.Found);
            Near("выбор: на 100 м раньше, м", back.Shift, -100.0, 1e-9);
            True("выбор: раньше - без лишней тяги", !back.Later);
            SlopeSite ahead = LandingSlope.Choose(1250.0, 0.0, 3000.0, ramp);
            Near("выбор: вперёд ближе - на 100 м позже, м", ahead.Shift, 100.0, 1e-9);
            True("выбор: позже - с долей 0,95", ahead.Later);
            SlopeSite noLater = LandingSlope.Choose(1250.0, 0.0, double.NaN, ramp);
            Near("выбор: позже нельзя - на 300 м раньше, м", noLater.Shift, -300.0, 1e-9);
            SlopeSite tooEarly = LandingSlope.Choose(1250.0, 1100.0, double.NaN, ramp);
            True("выбор: раньше остановки «тормозить сейчас» нельзя - не найдено", tooEarly.Steep && !tooEarly.Found);
            Near("выбор: не найдено - место прежнее, м", tooEarly.Distance, 1250.0, 1e-12);
            Func<double, double> wide = x => 15.0;
            True("выбор: склон на 2 км кругом - садиться как есть", !LandingSlope.Choose(5000.0, 0.0, 9000.0, wide).Found);
            True("выбор: ровно - без сдвига", !LandingSlope.Choose(500.0, 0.0, 3000.0, ramp).Steep);

            // Посадка целиком у Муны, тот же эллипс, что у «посадка у Муны»: сперва на ровном - где сядет без выбора.
            double ra = MunRadius + 30000.0;
            double rp = MunRadius - 20000.0;
            double va = Math.Sqrt(MunMu * 2.0 * rp / (ra * (ra + rp)));
            OrbitShape descent = OrbitShape.Of(new Vec3(ra, 0.0, 0.0), new Vec3(0.0, va, 0.0), MunMu, 0.0);
            var spin = new Vec3(0.0, 0.0, 2.0 * Math.PI / 138984.38);
            var lander = new Lander(20.0, 2.0, 0.0, 0.0);
            double until = descent.NextDescent(MunRadius + 7000.0, 0.0);
            Func<double, double> flat = x => 0.0;
            SlopeLanding plain = LandSlope(descent, spin, until, lander, flat, 0.0, false);
            SlopeLanding chosen = LandSlope(descent, spin, until, lander, flat, 0.0, true);
            Near("ровно: выбор места ничего не меняет, м", chosen.Touch, plain.Touch, 1.0);
            True("ровно: склона нет", !chosen.Site.Steep);

            // Предсказание: куда сядет без сдвига - по расчёту за 30 с до торможения, против посадки целиком.
            double n = plain.Touch;
            Console.WriteLine("  без выбора села в {0:0} м пути; предсказано {1:0} м", n, plain.Site.Natural);
            Near("предсказание места без сдвига, м", plain.Site.Natural, n, 150.0);

            // Гребёнка: зубья по 6 м на 24 м пути (14°, потом обрыв), в среднем 3 м - место остановки она почти не двигает.
            // От n − 300 до n + 700: ближе ровное место назад - сесть раньше неё, не ближе запаса от края.
            Func<double, double> hill = x => Rough(x, n - 300.0, n + 700.0);
            SlopeLanding earlier = LandSlope(descent, spin, until, lander, hill, 6.0, true);
            Report("гребёнка под местом - раньше", earlier, hill);
            True("раньше: сдвиг назад", earlier.Site.Found && earlier.Site.Shift < 0.0);
            True(string.Format("раньше: село в {0:0} м пути - до гребёнки (n − 300 = {1:0})", earlier.Touch, n - 300.0),
                earlier.Touch < n - 300.0 - 5.0 && earlier.Touch > n - 300.0 - LandingSlope.Search);
            SlopeLanding blind = LandSlope(descent, spin, until, lander, hill, 6.0, false);
            True(string.Format("без выбора - на гребёнке, {0:0} м пути", blind.Touch),
                blind.Touch > n - 300.0 && blind.Touch < n + 700.0);

            // Гребёнка назад на 1,5 км, вперёд на 100 м: позже, в пределах запаса тяги (у этого аппарата - на 700-750 м).
            Func<double, double> late = x => Rough(x, n - 1500.0, n + 100.0);
            SlopeLanding later = LandSlope(descent, spin, until, lander, late, 6.0, true);
            Report("гребёнка назад на 1,5 км, вперёд на 100 м - позже", later, late);
            True("позже: сдвиг вперёд", later.Site.Found && later.Site.Later);
            True(string.Format("позже: село в {0:0} м пути - за гребёнкой (n + 100 = {1:0})", later.Touch, n + 100.0),
                later.Touch > n + 100.0 + 5.0);
            True(string.Format("позже можно на {0:0} м - больше 100 и меньше 2 км", later.Reach), later.Reach > 100.0 && later.Reach < 2000.0);

            // Слабая тяга, 3 м/с²: торможение длиннее и положе, гребёнка там же относительно её места.
            var weak = new Lander(6.0, 2.0, 0.0, 0.0);
            double nw = LandSlope(descent, spin, until, weak, flat, 0.0, false).Touch;
            Func<double, double> weakHill = x => Rough(x, nw - 300.0, nw + 700.0);
            SlopeLanding weakEarlier = LandSlope(descent, spin, until, weak, weakHill, 6.0, true);
            Report("слабая тяга, гребёнка под местом", weakEarlier, weakHill);
            True(string.Format("слабая тяга: село в {0:0} м пути - не на гребёнке ({1:0}-{2:0})", weakEarlier.Touch, nw - 300.0,
                nw + 700.0), weakEarlier.Touch < nw - 300.0 - 5.0 || weakEarlier.Touch > nw + 700.0 + 5.0);

            // Гребёнка на 2 км в обе стороны - садиться как сейчас.
            Func<double, double> slope = x => Rough(x, n - 3000.0, n + 3000.0);
            SlopeLanding steep = LandSlope(descent, spin, until, lander, slope, 6.0, true);
            True("гребёнка кругом: ровного места нет", steep.Site.Steep && !steep.Site.Found);
            True(string.Format("гребёнка кругом: касание {0:0.00} м/с - около 1", steep.Speed), Math.Abs(steep.Speed - 1.0) <= 0.6);
        }

        /// <summary>Гребёнка от <paramref name="from"/> до <paramref name="to"/> м пути: зубья по 6 м на 24 м; вне её - ровно.</summary>
        private static double Rough(double x, double from, double to)
        {
            if (x < from || x >= to)
            {
                return 0.0;
            }
            double tooth = (x - from) / 24.0;
            return 6.0 * (tooth - Math.Floor(tooth));
        }

        private static void Report(string title, SlopeLanding landing, Func<double, double> ground)
        {
            double slope = Math.Atan(Math.Abs(ground(landing.Touch + 2.0) - ground(landing.Touch - 2.0)) / 4.0) * 180.0 / Math.PI;
            Console.WriteLine("  {0}: без сдвига {1:0} м пути, уклон {2:0.0}°; сдвиг {3:0} м, село в {4:0} м, уклон {5:0.0}°, Δv {6:0} м/с",
                title, landing.Site.Natural, landing.Site.NaturalSlope, landing.Site.Shift, landing.Touch, slope, landing.DeltaV);
            True(string.Format("{0}: касание {1:0.00} м/с - около 1", title, landing.Speed), Math.Abs(landing.Speed - 1.0) <= 0.6);
            True(string.Format("{0}: вбок {1:0.00} м/с - меньше 0,5", title, landing.Side), landing.Side < 0.5);
            True(string.Format("{0}: торможение кончилось в {1:0} м над грунтом - выше 30", title, landing.Lowest), landing.Lowest > 30.0);
            True(string.Format("{0}: уклон в месте касания {1:0.0}° - не круче 10", title, slope), slope <= LandingSlope.MaxSlope);
        }

        /// <summary>
        /// Посадка целиком, как <see cref="Land"/>, с выбором места, как в автопилоте: раз в 0,1 с до торможения - куда
        /// сядет (<see cref="LandingSlope.Touchdown"/>), уклон там по рельефу пути на 5 м в стороны, выбор
        /// (<see cref="LandingSlope.Choose"/>); начато торможение - место больше не меняется. Регулятор видит стену за
        /// местом (<see cref="LandingSlope.Walled"/>), позже - и долю <see cref="LandingSlope.LateShare"/>.
        /// </summary>
        private static SlopeLanding LandSlope(OrbitShape descent, Vec3 spin, double until, Lander lander,
            Func<double, double> ground, double highest, bool choose)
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
            const double half = 5.0;
            Func<double, double> slopeAt = p =>
                LandingSlope.Slope(ground(p + half), ground(p - half), ground(p), ground(p), half);

            var result = new SlopeLanding { Lowest = double.PositiveInfinity };
            bool planned = false;
            bool braking = false;
            double accel = lander.Acceleration;
            var up = new Vec3(0.0, 0.0, 1.0);
            var nose = new Vec3(-vx, 0.0, -vz);
            nose = nose / nose.Length;
            double throttle = 0.0;
            double target = 0.0;
            double sinceStop = double.PositiveInfinity;
            bool final = false;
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
                        Func<double, double> along = d => ground(from + d);
                        if (!braking && vz < 0.0)
                        {
                            double start;
                            double natural = LandingSlope.Touchdown(z, vz, vx, MunRadius, MunMu, lander, null, along,
                                Descent.Share, out start);
                            if (!double.IsNaN(natural))
                            {
                                double earliest = Descent.Brake(z, vz, vx, MunRadius, MunMu, lander, null, along).Distance;
                                Func<double, double> slopeHere = d => slopeAt(from + d);
                                SlopeSite site = LandingSlope.Choose(natural, earliest, double.NaN, slopeHere);
                                double lateStart;
                                if (site.Steep)
                                {
                                    double latest = LandingSlope.Touchdown(z, vz, vx, MunRadius, MunMu, lander, null, along,
                                        LandingSlope.LateShare, out lateStart);
                                    site = LandingSlope.Choose(natural, earliest, latest, slopeHere);
                                    result.Reach = latest - natural;
                                }
                                site.Natural += from;
                                site.Distance += from;
                                if (!planned || !choose || Math.Abs(site.Distance - result.Site.Distance) > LandingSlope.Keep
                                    || site.Found != result.Site.Found)
                                {
                                    result.Site = site;
                                }
                                else
                                {
                                    result.Site.Natural = site.Natural;
                                }
                                planned = true;
                                // Пора тормозить без сдвига: дальше «куда сядет» - это «тормозить сейчас», и выбор бы уехал за ним.
                                braking = braking || start <= 0.0;
                            }
                        }
                        Lander brakeWith = choose && result.Site.Later ? LandingSlope.Shared(lander, LandingSlope.LateShare) : lander;
                        Func<double, double> seen = choose && result.Site.Found
                            ? LandingSlope.Walled(along, result.Site.Distance - from)
                            : along;
                        BrakeStop stop = Descent.Brake(z, vz, vx, MunRadius, MunMu, brakeWith, null, seen);
                        target = Descent.BrakeThrottle(stop.Clearance, vz, stop.Reserve);
                        braking = braking || target > 0.0;
                    }
                    want = vz < 0.0 ? Burn.AngleShare(OrbitShape.Angle(nose, direction), 10.0, 30.0) * Descent.BrakeShare(target, speed, accel) : 0.0;
                    result.Lowest = Math.Min(result.Lowest, z - ground(x));
                }
                nose = Turn(nose, direction, 10.0 * dt);
                throttle = Burn.Rise(throttle, want, dt);

                double ax = nose.X * throttle * accel - vx * vz / r;
                double az = nose.Z * throttle * accel - gravity + vx * vx / r;
                vx += ax * dt;
                vz += az * dt;
                x += vx * dt * MunRadius / r;
                z += vz * dt;
                result.DeltaV += throttle * accel * dt;
                time += dt;
            }
            result.Touch = x;
            result.Speed = -vz;
            result.Side = Math.Abs(vx);
            return result;
        }
    }
}
