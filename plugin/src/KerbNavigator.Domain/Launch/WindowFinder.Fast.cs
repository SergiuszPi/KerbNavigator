using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>
    /// Самый короткий перелёт при пределе цены (2026-12-23, просьба автора: у корабля запас 4-18 км/с, а вкладка
    /// предлагала только самый дешёвый перелёт).
    /// <para>
    /// Дешёвый поиск (<see cref="Next(TransferLeg, double)"/>) здесь не годится: сетка времени в пути у него начинается
    /// с половины Гомана, а быстрый перелёт к Дюне - 44 суток из 302. Здесь сетка своя, от нижней границы, быстрее
    /// которой не долететь с такой ценой, до 0,9 времени дешёвого: выигрыш меньше десятой доли не стоит топлива
    /// (<see cref="Gain"/>). Шаг - долями, а не секундами: у коротких перелётов цена меняется быстрее.
    /// </para>
    /// <para>
    /// При данном отлёте цена с сокращением пути растёт, поэтому кратчайший - первый снизу, что укладывается в
    /// предел. Самый короткий перелёт стоит ровно предел. Пределов несколько за один проход: сетка цен у них общая,
    /// а она и есть главный расход.
    /// </para>
    /// <para>
    /// Окно - по тому же правилу, что у дешёвого, но по времени в пути: открыто, пока путь не длиннее лучшего больше
    /// чем на <see cref="Band"/>; ближайшее - первое, чей путь не длиннее лучшего больше чем на ту же долю.
    /// </para>
    /// </summary>
    public static partial class WindowFinder
    {
        /// <summary>Быстрый перелёт показывается, только если он короче дешёвого хотя бы до этой доли.</summary>
        public const double Gain = 0.9;

        /// <summary>
        /// Дат отлёта вдвое больше, чем у дешёвого: при тесном пределе годных дат мало, и редкая сетка их перешагнёт.
        /// </summary>
        private const int FastDepartures = 96;

        /// <summary>Дополнительных дат у дешёвого окна в каждую сторону, через четверть шага: там предел тесен.</summary>
        private const int FastNear = 6;

        /// <summary>Во сколько раз соседнее время в пути длиннее.</summary>
        private const double FastRatio = 1.1;

        private const int FastEdgeSteps = 48;

        /// <summary>
        /// Ближайшие окна самого короткого перелёта, по одному на предел из <paramref name="limits"/> (м/с, разгон
        /// вместе с торможением). <c>null</c> на месте предела - быстрее дешёвого заметно не долететь.
        /// </summary>
        /// <param name="now">Когда считают: идёт в <see cref="LaunchWindow.ComputedAt"/>.</param>
        /// <param name="notBefore">Отлёт не раньше.</param>
        /// <param name="economy">Ближайшее дешёвое окно той же пары с того же момента.</param>
        /// <param name="by">Что меряется пределом: сумма или один разгон - торможение тогда на атмосфере.</param>
        public static LaunchWindow[] Fast(TransferLeg leg, double now, double notBefore, LaunchWindow economy,
            IList<double> limits, WindowCost by = WindowCost.Total)
        {
            var found = new LaunchWindow[limits.Count];
            double top = 0.0;
            foreach (double limit in limits)
            {
                top = Math.Max(top, limit);
            }
            if (economy == null || !(top > 0.0))
            {
                return found;
            }

            var search = new Search(leg, by);
            double period = economy.Departure > notBefore + 1.3 * search.Synodic
                ? Math.Max(search.Synodic, Math.Max(leg.From.Period, leg.To.Period))
                : search.Synodic;
            double[] times = FastTimes(notBefore, period, economy.Departure);
            double[] flights = FastFlights(leg, top, Gain * economy.FlightTime);

            var costs = new double[times.Length][];
            for (int i = 0; i < times.Length; i++)
            {
                costs[i] = new double[flights.Length];
                for (int k = 0; k < flights.Length; k++)
                {
                    costs[i][k] = search.Cost(times[i], flights[k]);
                }
            }

            for (int n = 0; n < limits.Count; n++)
            {
                found[n] = limits[n] > 0.0
                    ? FastNearest(search, times, flights, costs, limits[n], now, notBefore, period, by)
                    : null;
            }
            return found;
        }

        /// <summary>
        /// Время в пути при отлёте именно в <paramref name="departure"/>: самое короткое в пределах
        /// <paramref name="limit"/> м/с, а без предела (ноль) или когда в него не уложиться - самое дешёвое.
        /// </summary>
        public static double FlightTimeAt(TransferLeg leg, double departure, double limit, WindowCost by = WindowCost.Total)
        {
            var search = new Search(leg, by);
            double cheapest;
            new Search(leg, WindowCost.Total).Best(departure, out cheapest);
            if (!(limit > search.Cost(departure, cheapest)))
            {
                return cheapest;
            }

            double[] flights = FastFlights(leg, limit, cheapest);
            for (int k = 0; k < flights.Length; k++)
            {
                if (search.Cost(departure, flights[k]) <= limit)
                {
                    return k == 0 ? flights[0] : Shorten(search, departure, flights[k - 1], flights[k], limit);
                }
            }
            return cheapest;
        }

        private static double Shorten(Search search, double departure, double tooFast, double enough, double limit)
        {
            for (int i = 0; i < 20; i++)
            {
                double mid = 0.5 * (tooFast + enough);
                if (search.Cost(departure, mid) <= limit)
                {
                    enough = mid;
                }
                else
                {
                    tooFast = mid;
                }
            }
            return enough;
        }

        /// <summary>Даты отлёта: полтора периода, как у дешёвого поиска, и гуще у его окна.</summary>
        private static double[] FastTimes(double notBefore, double period, double economy)
        {
            var times = new List<double>();
            double start = notBefore - 0.3 * period;
            double step = 1.6 * period / (FastDepartures - 1);
            for (int i = 0; i < FastDepartures; i++)
            {
                times.Add(start + i * step);
            }
            for (int j = -FastNear; j <= FastNear; j++)
            {
                times.Add(economy + 0.25 * j * step);
            }
            times.Sort();
            return times.ToArray();
        }

        /// <summary>
        /// Времена в пути от нижней границы до <paramref name="longest"/>. Граница - зазор между орбитами на
        /// наибольшую скорость: весь предел отдан разгону, а к светилу корабль ещё и падает. Орбиты пересекаются -
        /// зазора нет, тогда сотая доля Гомана.
        /// </summary>
        private static double[] FastFlights(TransferLeg leg, double limit, double longest)
        {
            KeplerOrbit from = leg.From;
            KeplerOrbit to = leg.To;
            double nearFrom = from.SemiMajorAxis * (1.0 - from.Eccentricity);
            double farFrom = from.SemiMajorAxis * (1.0 + from.Eccentricity);
            double nearTo = to.SemiMajorAxis * (1.0 - to.Eccentricity);
            double farTo = to.SemiMajorAxis * (1.0 + to.Eccentricity);
            double gap = Math.Max(0.0, Math.Max(nearTo - farFrom, nearFrom - farTo));

            double burn = limit + Math.Sqrt(leg.FromMu / leg.FromParkingRadius);
            double vInf = Math.Sqrt(Math.Max(0.0, burn * burn - 2.0 * leg.FromMu / leg.FromParkingRadius));
            double mu = from.Mu;
            double own = Math.Sqrt(mu * (2.0 / nearFrom - 1.0 / from.SemiMajorAxis));
            double fall = 2.0 * mu * Math.Max(0.0, 1.0 / nearTo - 1.0 / farFrom);
            double fastest = Math.Sqrt((own + vInf) * (own + vInf) + fall);

            double a = 0.5 * (from.SemiMajorAxis + to.SemiMajorAxis);
            double shortest = Math.Max(gap / fastest, 0.01 * Math.PI * Math.Sqrt(a * a * a / mu));
            shortest = Math.Min(shortest, 0.5 * longest);

            int count = 1 + (int)Math.Ceiling(Math.Log(longest / shortest) / Math.Log(FastRatio));
            var flights = new double[count];
            for (int k = 0; k < count; k++)
            {
                flights[k] = shortest * Math.Pow(longest / shortest, k / (double)(count - 1));
            }
            return flights;
        }

        /// <summary>Провал времени в пути: лучшая дата, путь и до какого момента окно открыто.</summary>
        private struct FastDip
        {
            public double Time;
            public double FlightTime;
            public double ClosesAt;
        }

        private static LaunchWindow FastNearest(Search search, double[] times, double[] flights, double[][] costs,
            double limit, double now, double notBefore, double period, WindowCost by)
        {
            // Кратчайший годный путь каждой даты: первый снизу узел сетки, а между узлами - по прямой. Одни узлы
            // дают ступеньки, и из полки равных выбирался бы её край.
            var shortest = new double[times.Length];
            for (int i = 0; i < times.Length; i++)
            {
                shortest[i] = double.MaxValue;
                for (int k = 0; k < flights.Length; k++)
                {
                    if (costs[i][k] > limit)
                    {
                        continue;
                    }
                    double before = k > 0 ? costs[i][k - 1] : double.MaxValue;
                    double share = before < double.MaxValue ? (limit - costs[i][k]) / (before - costs[i][k]) : 0.0;
                    shortest[i] = k > 0 ? flights[k] - share * (flights[k] - flights[k - 1]) : flights[0];
                    break;
                }
            }

            var dips = new List<FastDip>();
            for (int i = 0; i < times.Length; i++)
            {
                if (shortest[i] == double.MaxValue
                    || i > 0 && shortest[i - 1] < shortest[i]
                    || i + 1 < times.Length && shortest[i + 1] < shortest[i])
                {
                    continue;
                }

                FastDip dip = Deepen(search, times[Math.Max(0, i - 1)], times[Math.Min(times.Length - 1, i + 1)],
                    times[i], shortest[i], limit);
                if (double.IsNaN(dip.FlightTime))
                {
                    continue;
                }
                dip.ClosesAt = FastEdge(search, dip.Time, dip.Time + 0.3 * period, Band * dip.FlightTime, limit);
                dips.Add(dip);
            }

            // Мелкий провал внутри окна более глубокого - хвост того же окна, как и у дешёвого поиска.
            List<FastDip> open = dips.FindAll(c => c.ClosesAt >= notBefore && !dips.Exists(d =>
                d.FlightTime < c.FlightTime && d.Time < c.Time && c.Time <= d.ClosesAt));
            if (open.Count == 0)
            {
                return null;
            }
            double best = double.MaxValue;
            foreach (FastDip dip in open)
            {
                best = Math.Min(best, dip.FlightTime);
            }
            open.Sort((a, b) => a.Time.CompareTo(b.Time));
            FastDip pick = open.Find(c => c.FlightTime <= best * Band);

            Burns burns = search.Evaluate(pick.Time, pick.FlightTime);
            return new LaunchWindow
            {
                Departure = pick.Time,
                FlightTime = pick.FlightTime,
                DepartureDv = burns.Departure,
                ArrivalDv = burns.Arrival,
                EjectionInclination = burns.Inclination,
                OpensAt = FastEdge(search, pick.Time, pick.Time - 0.3 * period, Band * pick.FlightTime, limit),
                ClosesAt = pick.ClosesAt,
                ComputedAt = now,
                Limit = limit,
                LimitBy = by,
            };
        }

        /// <summary>
        /// Кратчайший путь у провала сетки: делением пополам по времени в пути, а для каждого - золотым сечением
        /// самая дешёвая дата. Наоборот (для каждой даты кратчайший путь) вчетверо дороже.
        /// </summary>
        private static FastDip Deepen(Search search, double from, double to, double at, double flight, double limit)
        {
            var dip = new FastDip { Time = at, FlightTime = double.NaN };
            // Путь между узлами - прикидка: чуть длиннее, пока не уложится.
            double good = flight;
            for (int i = 0; i < 4 && double.IsNaN(dip.FlightTime); i++)
            {
                double date = Search.GoldenMin(from, to, 12, t => search.Cost(t, good));
                if (search.Cost(at, good) < search.Cost(date, good))
                {
                    date = at;
                }
                if (search.Cost(date, good) <= limit)
                {
                    dip.Time = date;
                    dip.FlightTime = good;
                }
                else
                {
                    good *= 1.03;
                }
            }
            if (double.IsNaN(dip.FlightTime))
            {
                return dip;
            }

            double bad = 0.8 * dip.FlightTime;
            for (int i = 0; i < 9; i++)
            {
                double mid = 0.5 * (bad + dip.FlightTime);
                double date = Search.GoldenMin(from, to, 12, t => search.Cost(t, mid));
                if (search.Cost(date, mid) <= limit)
                {
                    dip.Time = date;
                    dip.FlightTime = mid;
                }
                else
                {
                    bad = mid;
                }
            }
            return dip;
        }

        /// <summary>
        /// До какой даты от <paramref name="inside"/> к <paramref name="outside"/> можно долететь за
        /// <paramref name="flight"/> в пределах цены. Цена с удлинением пути падает, поэтому хватает одного этого пути.
        /// </summary>
        private static double FastEdge(Search search, double inside, double outside, double flight, double limit)
        {
            double step = (outside - inside) / FastEdgeSteps;
            int i = 0;
            while (i < FastEdgeSteps && search.Cost(inside + step, flight) <= limit)
            {
                inside += step;
                i++;
            }
            if (i == FastEdgeSteps)
            {
                return outside;
            }

            outside = inside + step;
            for (i = 0; i < 18; i++)
            {
                double mid = 0.5 * (inside + outside);
                if (search.Cost(mid, flight) <= limit)
                {
                    inside = mid;
                }
                else
                {
                    outside = mid;
                }
            }
            return 0.5 * (inside + outside);
        }
    }
}
