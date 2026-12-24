using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>
    /// Узел коррекции в пути - кнопка «Исправить траекторию» (2026-10-27).
    /// Узел разгона - мгновенный импульс, а долгий разгон от него уходит: у
    /// автора разгон к Плоцку длился 18,5 минуты на витке в 31. После разгона -
    /// ещё в сфере тела отлёта или уже вокруг центра - встречи с целью может не
    /// быть, и её возвращает небольшой импульс.
    /// </summary>
    public static class Correction
    {
        /// <summary>Шагов золотого сечения по моменту прибытия.</summary>
        private const int ArrivalSteps = 24;

        /// <summary>Насколько можно сдвинуть прибытие - доля оставшегося пути в обе стороны.</summary>
        private const double ArrivalSpan = 0.15;

        /// <summary>Докуда идёт сетка прибытия - доля пути до сближения в обе стороны.</summary>
        private const double GridSpan = 0.3;

        /// <summary>Точек сетки в каждую сторону: от края к сближению шаг делится пополам.</summary>
        private const int ArrivalRungs = 13;

        /// <summary>Цена, с которой начинается не сошедшееся наведение: дороже любого сошедшегося.</summary>
        private const double NotAimed = 1e12;

        /// <summary>Проход по датам прибытия: начало и конец в перелётах Гомана, число шагов и впадин.</summary>
        private const double ScanFrom = 0.25;
        private const double ScanTo = 2.5;
        private const int ScanSteps = 600;
        private const int ScanDips = 4;

        /// <summary>
        /// Импульс в момент <paramref name="burnTime"/>, после которого аппарат
        /// приходит к цели с перицентром на её низкой орбите. Прибытие - у встречи
        /// нынешнего пути с целью, а если её нет, у того из сближений
        /// (<see cref="Aiming.Passes"/>), где импульс меньше, и сдвигается туда, где он
        /// ещё меньше: золотым сечением в пределах 15 % пути до самого близкого
        /// сближения и сеткой в пределах 30 % пути до каждого. В каждой точке -
        /// наведение <see cref="Aiming.Refine"/>.
        /// Сторона облёта - по r × v цели вокруг центра: орбита у цели прямая.
        /// <c>null</c> - путь из сферы тела отлёта не выходит.
        /// </summary>
        public static EjectionPlan Plan(EjectionLeg leg, double burnTime)
        {
            Vec3 r, v;
            leg.Parking(burnTime, out r, out v);

            List<ApproachPass> passes = Aiming.Passes(leg, burnTime, r, v);
            if (passes == null)
            {
                return null;
            }
            ApproachPass nearest = Aiming.Nearest(passes);

            Vec3 target, targetSpeed;
            leg.To(nearest.Time, out target, out targetSpeed);
            var search = new ArrivalSearch
            {
                Leg = leg, BurnTime = burnTime, Position = r, Velocity = v, North = Vec3.Cross(target, targetSpeed),
            };

            // Сначала - прибытие в момент самого близкого сближения: от нуля, путь и так рядом.
            Vec3 middle = new Vec3();
            search.Try(nearest.Time, ref middle);
            double span = ArrivalSpan * (nearest.Time - burnTime);
            search.Narrow(nearest.Time - span, nearest.Time + span, middle);

            // Цена от момента прибытия идёт зубцами: где перелёт близок к 180°, плоскость пути
            // переворачивается. Золотое сечение на всём размахе там теряется: на Джул → Мохо с
            // недобором 1 % оно нашло 1 735 м/с при 136 на 30 суток раньше сближения. А самое
            // близкое сближение не самое дешёвое: у Джула к Илу с промахом 1 % это 11 Гм через 61
            // сутки, 7 300 м/с, а не 31 Гм через 6 006 суток, 80 м/с (2026-11-04). Поэтому у каждого
            // сближения сетка: от края к нему шаг делится пополам, там долины бывают уже суток.
            search.GridAll(passes);

            // Ньютон от соседней точки у 180° срывается, а вокруг центра импульс сразу даёт задача
            // Ламберта: Кербин → Плоцк с недобором 1 % - 38 м/с вместо 1 996, на 21 % пути позже
            // сближения. Но она целит в центр цели, а точка прицеливания у 180° бывает по другую
            // сторону плоскости, поэтому это вторая сетка, а не замена: Нейдон → Мохо 3,8 м/с есть только в первой.
            if (leg.From == null)
            {
                search.Direct = true;
                search.GridAll(passes);
            }

            // Всё это смотрит только возле сближений, а при большом промахе дешёвая дата от них далеко:
            // Мохо → Плоцк с перебором 1 % - ближайшее сближение на четверть пути раньше плана, поправка 2 878 м/с,
            // хотя у плановой даты она 63. В сфере тела отлёта Ламберта не было вовсе, и Ньютон там срывался:
            // Кербин → Плоцк - 2 261 м/с при 37. Поэтому напоследок проход по датам прибытия (2026-12-16).
            search.Scan(target.Length);

            return new EjectionPlan
            {
                BurnTime = burnTime,
                DeltaV = search.Best,
                NodeDeltaV = Ejection.ToNode(r, v, search.Best),
                Aimed = Aiming.Converged(leg, search.BestMiss),
                Miss = double.IsNaN(search.BestMiss) ? double.MaxValue : search.BestMiss,
                Arrival = search.BestArrival,
                Closest = nearest.Distance,
            };
        }

        /// <summary>Торможение у цели после импульса <paramref name="plan"/>, м/с; <c>NaN</c> - путь не доходит.</summary>
        public static double Capture(EjectionLeg leg, EjectionPlan plan)
        {
            Vec3 r, v;
            leg.Parking(plan.BurnTime, out r, out v);
            return Capture(leg, plan.BurnTime, r, v, plan.DeltaV, plan.Arrival);
        }

        private static double Capture(EjectionLeg leg, double burnTime, Vec3 r, Vec3 v, Vec3 dv, double arrival)
        {
            Vec3 position, velocity;
            if (!Aiming.Arrive(leg, burnTime, r, v + dv, arrival, out position, out velocity))
            {
                return double.NaN;
            }
            Vec3 target, targetSpeed;
            leg.To(arrival, out target, out targetSpeed);
            return WindowFinder.LowOrbitBurn((velocity - targetSpeed).Length, leg.ToMu, leg.ToPeriapsis);
        }

        /// <summary>
        /// Самое раннее прибытие, при котором поправка вместе с торможением укладывается в <paramref name="limit"/>
        /// м/с (2026-12-24): тарифы «Премиум» и «На все 100!» у «Исправить траекторию». Прежде кнопка брала только
        /// самый дешёвый импульс и после быстрого перелёта могла отодвинуть прибытие на годы (Ева → Плоцк ×1,01 на
        /// половине пути - 347 м/с вместо 832, а лететь в 10 раз дольше). <c>null</c> - заметно раньше, чем по
        /// <paramref name="cheapest"/>, не прилететь.
        /// </summary>
        /// <param name="brakes">Торможение считается в пределе; у тела с атмосферой его гасит воздух.</param>
        public static EjectionPlan Earliest(EjectionLeg leg, EjectionPlan cheapest, double limit, bool brakes)
        {
            double burnTime = cheapest.BurnTime;
            Vec3 r, v;
            leg.Parking(burnTime, out r, out v);
            double start;
            Vec3 position, velocity, target, targetSpeed;
            if (!(limit > 0.0) || !Aiming.LeaveSphere(leg, burnTime, r, v, out start, out position, out velocity))
            {
                return null;
            }
            leg.To(start, out target, out targetSpeed);
            double semiMajor = 0.5 * (position.Length + target.Length);
            double hohmann = Math.PI * Math.Sqrt(semiMajor * semiMajor * semiMajor / leg.CenterMu);
            double first = start + ScanFrom * hohmann;
            double last = burnTime + WindowFinder.Gain * (cheapest.Arrival - burnTime);
            if (!(last > first))
            {
                return null;
            }

            double step = (last - first) / ScanSteps;
            Func<double, bool> fits = arrival =>
            {
                Vec3 dv;
                if (!Aiming.FromLambert(leg, burnTime, r, v, arrival, out dv))
                {
                    return false;
                }
                double braking = brakes ? Capture(leg, burnTime, r, v, dv, arrival) : 0.0;
                return dv.Length + braking <= limit;
            };
            for (int i = 0; i <= ScanSteps; i++)
            {
                double at = first + i * step;
                if (!fits(at))
                {
                    continue;
                }
                double low = i > 0 ? at - step : at, high = at;
                for (int n = 0; n < ArrivalSteps; n++)
                {
                    double mid = 0.5 * (low + high);
                    if (fits(mid))
                    {
                        high = mid;
                    }
                    else
                    {
                        low = mid;
                    }
                }

                // Ламберт целит в центр цели, наведение - в точку у неё: цена чуть сдвигается.
                Vec3 aimed;
                if (!Aiming.FromLambert(leg, burnTime, r, v, high, out aimed))
                {
                    continue;
                }
                Vec3 to, toSpeed;
                leg.To(high, out to, out toSpeed);
                double miss = Aiming.Refine(leg, burnTime, r, v, high, Vec3.Cross(to, toSpeed), ref aimed);
                double capture = Capture(leg, burnTime, r, v, aimed, high);
                if (!Aiming.Converged(leg, miss) || !(aimed.Length + (brakes ? capture : 0.0) <= limit * 1.02))
                {
                    continue;
                }
                return new EjectionPlan
                {
                    BurnTime = burnTime,
                    DeltaV = aimed,
                    NodeDeltaV = Ejection.ToNode(r, v, aimed),
                    Aimed = true,
                    Miss = miss,
                    Arrival = high,
                    Capture = capture,
                    Closest = cheapest.Closest,
                };
            }
            return null;
        }

        /// <summary>Поиск момента прибытия, где импульс меньше; помнит лучший.</summary>
        private sealed class ArrivalSearch
        {
            public EjectionLeg Leg;
            public double BurnTime;
            public Vec3 Position;
            public Vec3 Velocity;
            public Vec3 North;

            /// <summary>Наводить от решения задачи Ламберта, а не от данного импульса.</summary>
            public bool Direct;

            public Vec3 Best;
            public double BestMiss = double.NaN;
            public double BestArrival;
            private double _bestCost = double.MaxValue;

            private double _gridCost = double.MaxValue;
            private Vec3 _gridBest;
            private double _gridLo;
            private double _gridHi;

            /// <summary>Наведение на момент <paramref name="arrival"/> от импульса <paramref name="dv"/>; возвращает цену.</summary>
            public double Try(double arrival, ref Vec3 dv)
            {
                if (Direct)
                {
                    FromLambert(arrival, ref dv);
                }
                double miss = Aiming.Refine(Leg, BurnTime, Position, Velocity, arrival, North, ref dv);
                double cost = Aiming.Converged(Leg, miss) ? dv.Length : NotAimed + (double.IsNaN(miss) ? NotAimed : miss);
                if (cost < _bestCost)
                {
                    Best = dv;
                    BestMiss = miss;
                    BestArrival = arrival;
                    _bestCost = cost;
                }
                return cost;
            }

            /// <summary>Приближение на этот момент прибытия от задачи Ламберта (<see cref="Aiming.FromLambert"/>).</summary>
            private void FromLambert(double arrival, ref Vec3 dv)
            {
                Vec3 solved;
                if (Aiming.FromLambert(Leg, BurnTime, Position, Velocity, arrival, out solved))
                {
                    dv = solved;
                }
            }

            /// <summary>
            /// Проход по датам прибытия без оглядки на нынешний путь: от четверти до двух с половиной
            /// перелётов Гомана до орбиты цели радиусом <paramref name="goal"/>. В каждой точке - только
            /// задача Ламберта, это дёшево; наведение и золотое сечение - у самых дешёвых впадин.
            /// </summary>
            public void Scan(double goal)
            {
                double start;
                Vec3 position, velocity;
                if (!Aiming.LeaveSphere(Leg, BurnTime, Position, Velocity, out start, out position, out velocity))
                {
                    return;
                }
                double semiMajor = 0.5 * (position.Length + goal);
                double hohmann = Math.PI * Math.Sqrt(semiMajor * semiMajor * semiMajor / Leg.CenterMu);
                double first = start + ScanFrom * hohmann;
                double step = (ScanTo - ScanFrom) * hohmann / ScanSteps;

                var cost = new double[ScanSteps + 1];
                var seeds = new Vec3[ScanSteps + 1];
                for (int i = 0; i <= ScanSteps; i++)
                {
                    bool solved = Aiming.FromLambert(Leg, BurnTime, Position, Velocity, first + i * step, out seeds[i]);
                    cost[i] = solved ? seeds[i].Length : double.MaxValue;
                }

                Direct = true;
                var taken = new bool[ScanSteps + 1];
                for (int dip = 0; dip < ScanDips; dip++)
                {
                    int best = -1;
                    for (int i = 1; i < ScanSteps; i++)
                    {
                        if (!taken[i] && cost[i] < double.MaxValue && cost[i] <= cost[i - 1] && cost[i] <= cost[i + 1]
                            && (best < 0 || cost[i] < cost[best]))
                        {
                            best = i;
                        }
                    }
                    // Заметно дороже уже найденного - наведение такую впадину не спасёт.
                    if (best < 0 || cost[best] > 1.2 * _bestCost)
                    {
                        return;
                    }
                    taken[best] = true;
                    double at = first + best * step;
                    Narrow(at - step, at + step, seeds[best]);
                }
            }

            /// <summary>Сетка у каждого сближения и золотое сечение между соседями лучшей точки.</summary>
            public void GridAll(List<ApproachPass> passes)
            {
                _gridCost = double.MaxValue;
                foreach (ApproachPass pass in passes)
                {
                    Grid(pass.Time);
                }
                Narrow(_gridLo, _gridHi, _gridBest);
            }

            /// <summary>Сетка в обе стороны от сближения: каждая точка наводится от соседней, что ближе к нему.</summary>
            private void Grid(double pass)
            {
                double span = GridSpan * (pass - BurnTime);
                double finest = span * Math.Pow(0.5, ArrivalRungs - 1);
                Vec3 middle = new Vec3();
                Remember(Try(pass, ref middle), middle, pass - finest, pass + finest);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vec3 from = middle;
                    double inner = pass;
                    for (int rung = ArrivalRungs - 1; rung >= 0; rung--)
                    {
                        double t = pass + side * span * Math.Pow(0.5, rung);
                        double outer = rung > 0 ? pass + side * span * Math.Pow(0.5, rung - 1) : t;
                        Vec3 dv = from;
                        double cost = Try(t, ref dv);
                        Remember(cost, dv, Math.Min(inner, outer), Math.Max(inner, outer));
                        if (cost < NotAimed)
                        {
                            from = dv;
                        }
                        inner = t;
                    }
                }
            }

            private void Remember(double cost, Vec3 dv, double lo, double hi)
            {
                if (cost < _gridCost)
                {
                    _gridCost = cost;
                    _gridBest = dv;
                    _gridLo = lo;
                    _gridHi = hi;
                }
            }


            /// <summary>Золотое сечение между моментами; каждая точка наводится от лучшей из прошлой пары.</summary>
            public void Narrow(double lo, double hi, Vec3 warm)
            {
                for (int i = 0; i < ArrivalSteps; i++)
                {
                    double t1 = lo + 0.382 * (hi - lo);
                    double t2 = lo + 0.618 * (hi - lo);
                    Vec3 dv1 = warm;
                    Vec3 dv2 = warm;
                    double cost1 = Try(t1, ref dv1);
                    double cost2 = Try(t2, ref dv2);
                    if (cost1 < cost2)
                    {
                        hi = t2;
                        warm = dv1;
                    }
                    else
                    {
                        lo = t1;
                        warm = dv2;
                    }
                }
            }
        }
    }
}
