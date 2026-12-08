using System;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Что решил выбор места касания на склоне (<see cref="LandingSlope.Choose"/>).</summary>
    public struct SlopeSite
    {
        /// <summary>Куда сел бы без сдвига, м пути по поверхности от нынешней точки.</summary>
        public double Natural;

        /// <summary>Уклон там, °.</summary>
        public double NaturalSlope;

        /// <summary>Там круче <see cref="LandingSlope.MaxSlope"/>: место ищется.</summary>
        public bool Steep;

        /// <summary>Ровное место найдено в пределах поиска.</summary>
        public bool Found;

        /// <summary>Куда сдвинуто, м пути от нынешней точки; не найдено - <see cref="Natural"/>.</summary>
        public double Distance;

        /// <summary>Уклон в новом месте, °.</summary>
        public double Slope;

        /// <summary>Сдвиг вдоль хода, м: минус - раньше, плюс - позже.</summary>
        public double Shift
        {
            get { return Distance - Natural; }
        }

        /// <summary>Позже: торможение сильнее обычного, доля <see cref="LandingSlope.LateShare"/>.</summary>
        public bool Later
        {
            get { return Found && Distance > Natural; }
        }
    }

    /// <summary>
    /// Посадка «где придётся» не на склон (2026-12-08, просьба автора): место касания сдвигается вдоль хода, раньше или
    /// позже, но не вбок - на другую широту автопилот не рулит. До этого посадка склон не знала: тормозила против скорости и
    /// садилась, где остановилась.
    /// <list type="bullet">
    /// <item>Уклон - по высотам рельефа на размере аппарата (<see cref="Slope"/>): впереди, сзади, слева и справа.</item>
    /// <item>Куда сядет без сдвига - <see cref="Touchdown"/>: полёт без тяги, пока регулятор торможения не велит тягу
    /// <see cref="Descent.Share"/>, и торможение оттуда (<see cref="Descent.Brake"/>).</item>
    /// <item>Там круче <see cref="MaxSlope"/> - ближайшее ровное место в пределах <see cref="Search"/> (<see cref="Choose"/>).
    /// Раньше - не раньше места, где аппарат остановится, начав тормозить сейчас. Позже - только в пределах запаса тяги
    /// торможения: расчёт с долей <see cref="LateShare"/> вместо 0,9, из 10 % запаса на ошибки оси берётся половина.</item>
    /// <item>Сдвиг делает регулятор торможения: в его рельеф за новым местом ставится стена (<see cref="Walled"/>),
    /// и он останавливает аппарат перед ней, как перед холмом. Позже - ещё и доля тяги в расчёте
    /// <see cref="LateShare"/>: торможение начнётся позже и будет сильнее.</item>
    /// </list>
    /// Высоты рельефа - поверхность тела (<c>CelestialBody.TerrainAltitude</c>): камней и построек она не знает.
    /// </summary>
    public static class LandingSlope
    {
        /// <summary>Круче этого, °, - склон: место ищется.</summary>
        public const double MaxSlope = 10.0;

        /// <summary>Искать ровное место не дальше, м пути вдоль хода в обе стороны.</summary>
        public const double Search = 2000.0;

        /// <summary>Шаг поиска, м.</summary>
        public const double Step = 20.0;

        /// <summary>Доля тяги в расчёте торможения, когда место позже: половина запаса <see cref="Descent.Share"/> до полной.</summary>
        public const double LateShare = 0.95;

        /// <summary>Стена за новым местом: метров высоты на метр пути.</summary>
        public const double WallRise = 20.0;

        /// <summary>Половина размера аппарата для уклона - не меньше и не больше, м.</summary>
        public const double MinHalf = 2.0;
        public const double MaxHalf = 25.0;

        /// <summary>
        /// Ровно должно быть и на столько метров пути в обе стороны от места: аппарат встаёт не точно в нём - перелёт за
        /// стену и снос на плавном спуске, в модели до 20 м.
        /// </summary>
        public const double Clear = 40.0;

        /// <summary>Новое место отличается от прежнего меньше - прежнее остаётся, м: без этого выбор дрожит между соседями.</summary>
        public const double Keep = 50.0;

        /// <summary>Полёт без тяги - шагом не больше, с.</summary>
        private const double CoastStep = 0.5;

        /// <summary>Искать момент торможения не дальше, с.</summary>
        private const double Horizon = 600.0;

        /// <summary>Шаг поиска момента растёт вдвое - до этого, с.</summary>
        private const double MaxProbe = 16.0;

        /// <summary>Момент торможения - с точностью, с.</summary>
        private const double Precision = 0.1;

        /// <summary>
        /// Половина размера аппарата поперёк вертикали, м: уклон меряется на ней. Размер - <c>Vessel.vesselSize</c>, ось Y у
        /// посадочного аппарата - вертикаль, поэтому берётся большее из X и Z.
        /// </summary>
        public static double Half(double width, double depth)
        {
            double half = 0.5 * Math.Max(width, depth);
            return double.IsNaN(half) ? MinHalf : Math.Max(MinHalf, Math.Min(MaxHalf, half));
        }

        /// <summary>
        /// Уклон, °: по высотам рельефа в <paramref name="half"/> м впереди, сзади, слева и справа от точки - наибольший
        /// подъём плоскости через них.
        /// </summary>
        public static double Slope(double ahead, double behind, double left, double right, double half)
        {
            if (half <= 0.0)
            {
                return 0.0;
            }
            double along = (ahead - behind) / (2.0 * half);
            double side = (right - left) / (2.0 * half);
            return Math.Atan(Math.Sqrt(along * along + side * side)) * 180.0 / Math.PI;
        }

        /// <summary>
        /// Рельеф для регулятора торможения со стеной за местом <paramref name="wall"/> м пути: каждый метр за ним - на
        /// <see cref="WallRise"/> м выше. Остановка за стеной теряет запас, и регулятор тормозит так, чтобы встать перед ней.
        /// </summary>
        public static Func<double, double> Walled(Func<double, double> terrain, double wall)
        {
            return x => terrain(x) + (x > wall ? WallRise * (x - wall) : 0.0);
        }

        /// <summary>Аппарат, у которого расчёт торможения (<see cref="Descent.Brake"/>, доля 0,9) даст долю <paramref name="share"/>.</summary>
        public static Lander Shared(Lander lander, double share)
        {
            var result = lander;
            result.Thrust = lander.Thrust * share / Descent.Share;
            return result;
        }

        /// <summary>
        /// Где сядет аппарат, если лететь без тяги, пока регулятор торможения (<see cref="Descent.BrakeThrottle"/>) не
        /// велит долю <paramref name="share"/> полной тяги, и тормозить оттуда с ней: там он и держит аппарат. Путь по
        /// поверхности от нынешней точки, м. Плоскость движения, тяжесть, кривизна и сопротивление - как у
        /// <see cref="Descent.Brake"/>. Не остановится или не дойдёт до торможения за 10 минут - <c>NaN</c>.
        /// </summary>
        /// <param name="altitude">Высота низа аппарата над уровнем моря, м.</param>
        /// <param name="vertical">Вертикальная скорость, м/с, вверх - плюс.</param>
        /// <param name="horizontal">Горизонтальная скорость относительно поверхности, м/с.</param>
        /// <param name="lander">Аппарат с полной тягой; доля - <paramref name="share"/>.</param>
        /// <param name="terrain">Высота рельефа над уровнем моря по пути, м: от пройденного по поверхности.</param>
        /// <param name="start">Через сколько секунд начнётся торможение.</param>
        public static double Touchdown(double altitude, double vertical, double horizontal, double radius, double mu,
            Lander lander, Func<double, double> density, Func<double, double> terrain, double share, out double start)
        {
            start = double.NaN;
            Lander braking = Shared(lander, share);
            var state = new Coasting { Z = altitude, Vz = vertical, Vx = Math.Max(0.0, horizontal) };
            double where;
            if (Due(state, radius, mu, braking, density, terrain, share, out where))
            {
                start = 0.0;
                return where;
            }

            double time = 0.0;
            double probe = 1.0;
            while (time < Horizon)
            {
                Coasting next = Coast(state, probe, radius, mu, lander.DragK, density);
                if (next.Z < terrain(next.X))
                {
                    return double.NaN;
                }
                if (Due(next, radius, mu, braking, density, terrain, share, out where))
                {
                    double lo = 0.0;
                    double hi = probe;
                    while (hi - lo > Precision)
                    {
                        double mid = 0.5 * (lo + hi);
                        double at;
                        if (Due(Coast(state, mid, radius, mu, lander.DragK, density), radius, mu, braking, density, terrain,
                                share, out at))
                        {
                            hi = mid;
                            where = at;
                        }
                        else
                        {
                            lo = mid;
                        }
                    }
                    start = time + hi;
                    return where;
                }
                state = next;
                time += probe;
                probe = Math.Min(MaxProbe, 2.0 * probe);
            }
            return double.NaN;
        }

        /// <summary>
        /// Место касания: без сдвига, если там не круче <see cref="MaxSlope"/>; иначе ближайшее, где ровно и на <see cref="Clear"/> м
        /// в обе стороны, в пределах
        /// <see cref="Search"/> - от <paramref name="earliest"/> до <paramref name="latest"/>. На равном расстоянии - раньше:
        /// ему не нужна лишняя тяга.
        /// </summary>
        /// <param name="natural">Куда сядет без сдвига, м пути (<see cref="Touchdown"/> с долей 0,9).</param>
        /// <param name="earliest">Раньше нельзя: здесь остановится, начав тормозить сейчас, м пути.</param>
        /// <param name="latest">Позже нельзя: <see cref="Touchdown"/> с долей <see cref="LateShare"/>, м пути; <c>NaN</c> - не позже.</param>
        /// <param name="slope">Уклон рельефа, °, в точке на этом пути.</param>
        public static SlopeSite Choose(double natural, double earliest, double latest, Func<double, double> slope)
        {
            var site = new SlopeSite { Natural = natural, Distance = natural };
            // Уклон по сетке шага поиска - каждый узел один раз: место проверяется с соседями на Clear в обе стороны.
            int steps = (int)Math.Round(Search / Step);
            int near = (int)Math.Round(Clear / Step);
            var known = new double[2 * (steps + near) + 1];
            for (int i = 0; i < known.Length; i++)
            {
                known[i] = double.NaN;
            }
            Func<int, double> at = k =>
            {
                int i = k + steps + near;
                if (double.IsNaN(known[i]))
                {
                    known[i] = slope(natural + k * Step);
                }
                return known[i];
            };
            Func<int, double> worst = k =>
            {
                double result = 0.0;
                for (int j = -near; j <= near; j++)
                {
                    double s = at(k + j);
                    result = double.IsNaN(s) ? double.PositiveInfinity : Math.Max(result, s);
                }
                return result;
            };
            Func<int, bool> clean = k => worst(k) <= MaxSlope;

            site.NaturalSlope = worst(0);
            site.Slope = site.NaturalSlope;
            site.Steep = site.NaturalSlope > MaxSlope;
            if (!site.Steep)
            {
                return site;
            }

            double low = Math.Max(natural - Search, double.IsNaN(earliest) ? natural : earliest);
            double high = Math.Min(natural + Search, double.IsNaN(latest) ? natural : latest);
            for (int k = 1; k <= steps; k++)
            {
                double back = natural - k * Step;
                if (back >= low && clean(-k))
                {
                    return Found(site, back, at(-k));
                }
                double ahead = natural + k * Step;
                if (ahead <= high && clean(k))
                {
                    return Found(site, ahead, at(k));
                }
                if (back < low && ahead > high)
                {
                    break;
                }
            }
            return site;
        }

        private static SlopeSite Found(SlopeSite site, double distance, double slope)
        {
            site.Found = true;
            site.Distance = distance;
            site.Slope = slope;
            return site;
        }

        /// <summary>Состояние в плоскости движения: высота, скорости, путь по поверхности.</summary>
        private struct Coasting
        {
            public double Z;
            public double Vz;
            public double Vx;
            public double X;
        }

        /// <summary>Полёт без тяги <paramref name="time"/> секунд: тяжесть, кривизна, сопротивление; средняя точка.</summary>
        private static Coasting Coast(Coasting s, double time, double radius, double mu, double dragK,
            Func<double, double> density)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(time / CoastStep));
            double dt = time / steps;
            for (int i = 0; i < steps; i++)
            {
                double ax1, az1, ax2, az2;
                Descent.Accel(s.Z, s.Vx, s.Vz, 1.0, 0.0, dragK, density, radius, mu, out ax1, out az1);
                double hz = s.Z + 0.5 * dt * s.Vz;
                double hvx = s.Vx + 0.5 * dt * ax1;
                double hvz = s.Vz + 0.5 * dt * az1;
                Descent.Accel(hz, hvx, hvz, 1.0, 0.0, dragK, density, radius, mu, out ax2, out az2);
                s.X += hvx * dt * radius / (radius + hz);
                s.Z += hvz * dt;
                s.Vx += dt * ax2;
                s.Vz += dt * az2;
            }
            return s;
        }

        /// <summary>Велит ли регулятор долю <paramref name="share"/> отсюда; <paramref name="where"/> - путь до остановки от начала.</summary>
        private static bool Due(Coasting s, double radius, double mu, Lander braking, Func<double, double> density,
            Func<double, double> terrain, double share, out double where)
        {
            double from = s.X;
            BrakeStop stop = Descent.Brake(s.Z, s.Vz, s.Vx, radius, mu, braking, density, x => terrain(from + x));
            where = stop.Stops ? from + stop.Distance : double.NaN;
            return Descent.BrakeThrottle(stop.Clearance, s.Vz, stop.Reserve) >= share;
        }
    }
}
