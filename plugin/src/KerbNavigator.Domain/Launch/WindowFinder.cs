using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>
    /// Перелёт, для которого ищется окно: две орбиты вокруг общего центра и
    /// стартовые и конечные условия корабля.
    /// <para>
    /// Старт - круговая экваториальная орбита (наклонение 0°) на высоте низкой
    /// орбиты тела отлёта: у Кербина ровно 80 км. Финиш - низкая круговая
    /// орбита цели, в любой плоскости: плоскость подлёта выбирается
    /// коррекцией в пути почти даром (решено 2026-10-25).
    /// </para>
    /// </summary>
    public sealed class TransferLeg
    {
        public KeplerOrbit From;
        public KeplerOrbit To;

        /// <summary>μ тела отлёта и радиус стартовой орбиты (радиус тела плюс высота), м.</summary>
        public double FromMu;
        public double FromParkingRadius;

        /// <summary>μ тела прибытия и радиус конечной низкой орбиты, м.</summary>
        public double ToMu;
        public double ToParkingRadius;
    }

    /// <summary>По какой цене выбирается окно.</summary>
    public enum WindowCost
    {
        /// <summary>Разгон вместе с торможением - основная цена вкладки (решено 2026-10-25).</summary>
        Total,

        /// <summary>
        /// Только разгон - так ищет окно игра. У вытянутых и
        /// наклонённых целей дата другая: у Мохо торможение меняется на
        /// 2,5 км/с в зависимости от точки прибытия, и дешёвый разгон
        /// оборачивается дорогим торможением (2026-10-26).
        /// </summary>
        Ejection,
    }

    /// <summary>Пусковое окно: когда лететь, сколько в пути и во что обойдётся.</summary>
    public sealed class LaunchWindow
    {
        /// <summary>Лучший момент отлёта, секунды игрового времени.</summary>
        public double Departure;

        /// <summary>Время в пути при отлёте в лучший момент, с.</summary>
        public double FlightTime;

        /// <summary>Разгон со стартовой орбиты вместе с поворотом плоскости, м/с.</summary>
        public double DepartureDv;

        /// <summary>Торможение на низкую орбиту цели, м/с.</summary>
        public double ArrivalDv;

        /// <summary>
        /// На сколько градусов наклонена гипербола отлёта к экватору: столько
        /// поворачивает разгон с орбиты 0°. Ноль - направление на цель лежит в
        /// плоскости экватора.
        /// </summary>
        public double EjectionInclination;

        /// <summary>
        /// Окно открыто, пока цена перелёта не дороже лучшей больше чем на
        /// <see cref="WindowFinder.Band"/>: с какого и до какого момента.
        /// </summary>
        public double OpensAt;
        public double ClosesAt;

        /// <summary>Когда посчитано - время могло пойти назад (откат полёта, загрузка).</summary>
        public double ComputedAt;

        /// <summary>
        /// Предел цены, под который искали самый короткий перелёт (<see cref="WindowFinder.Fast"/>), м/с. Ноль - окно
        /// обычное, самое дешёвое. Кто пересчитывает время в пути под другой отлёт, обязан помнить о пределе: иначе
        /// быстрый перелёт молча стал бы дешёвым (<see cref="WindowFinder.FlightTimeAt(TransferLeg, double, double)"/>).
        /// </summary>
        public double Limit;

        /// <summary>Что мерили пределом: у цели с атмосферой и аэроторможением - только разгон.</summary>
        public WindowCost LimitBy;

        public double Cost
        {
            get { return DepartureDv + ArrivalDv; }
        }

        public bool IsOpen(double now)
        {
            return now >= OpensAt && now <= ClosesAt;
        }
    }

    /// <summary>
    /// Поиск ближайшего пускового окна между двумя телами, обращающимися
    /// вокруг одного центра, - по настоящим орбитам, задачей Ламберта.
    /// <para>
    /// Окно - дата отлёта, при которой перелёт дешевле всего. Цена - разгон со
    /// стартовой орбиты 0° вместе с поворотом плоскости плюс торможение на
    /// низкую орбиту цели (решено 2026-10-25). Поворот плоскости в цене
    /// сдвигает окно у наклонённых целей туда, где направление на цель ближе к
    /// экватору. Фазовый угол Гомана годится только для круговых орбит в одной
    /// плоскости; у Мохо, Дреса, Илу, Плоцка орбиты наклонены и вытянуты, и
    /// угол ошибается и в дате, и в цене.
    /// </para>
    /// <para>
    /// Как ищется: даты отлёта перебираются на полтора синодических периода
    /// вокруг «сейчас» (нет там провала - на полтора периода дольшей из
    /// орбит); для каждой лучшее время в пути - сеткой от половины Гомана
    /// между ближними точками орбит до полного оборота переходной орбиты
    /// между дальними, куски сетки между перелётами ровно напротив
    /// уточняются золотым сечением. Найденные минимумы уточняются, у
    /// выбранного ищутся границы - где цена на 10% выше лучшей. Ближайшее
    /// окно - первый минимум, окно которого ещё не закрылось и цена которого
    /// не дальше 10% от лучшего из минимумов на 1,3 периода вперёд; минимум,
    /// который хуже следующего и по цене, и по времени прилёта, окном не
    /// считается. Цена - разгон с торможением или, по просьбе, только разгон
    /// (<see cref="WindowCost"/>).
    /// </para>
    /// <para>
    /// Тела в KSP не наклонены осью: экватор любого тела лежит в общей
    /// плоскости отсчёта орбит. Поэтому склонение направления отлёта - просто
    /// угол вектора скорости на бесконечности к этой плоскости.
    /// </para>
    /// </summary>
    public static partial class WindowFinder
    {
        /// <summary>Окно открыто, пока цена не выше лучшей больше чем в столько раз.</summary>
        public const double Band = 1.1;

        private const int DepartureSamples = 48;
        private const double Golden = 0.6180339887498949;

        /// <summary>
        /// Ближайшее окно с момента <paramref name="now"/>. <c>null</c> - окна не
        /// нашлось (такое бывает только у испорченных орбит).
        /// </summary>
        public static LaunchWindow Next(TransferLeg leg, double now)
        {
            return Next(leg, now, WindowCost.Total);
        }

        /// <summary>
        /// Ближайшее окно по цене <paramref name="cost"/>: границы окна и выбор
        /// провала - по ней же. Манёвры в окне - все, при любой цене.
        /// </summary>
        public static LaunchWindow Next(TransferLeg leg, double now, WindowCost cost)
        {
            var search = new Search(leg, cost);
            LaunchWindow window = Scan(search, now, search.Synodic);

            // Провала за синодический период может не быть: от медленного тела
            // к быстрому время в пути больше периода цели, и её положение
            // ловится любым отлётом. Тогда цена меняется только с положением
            // тела отлёта на его орбите - от Пола к Лайту окна идут с периодом
            // Пола, 42 суток, при синодическом в 2,6 (2026-10-26).
            double longest = Math.Max(leg.From.Period, leg.To.Period);
            if (window == null && longest > search.Synodic)
            {
                window = Scan(search, now, longest);
            }
            return window;
        }

        /// <summary>
        /// Окно с отлётом не раньше <paramref name="notBefore"/>, найденное в момент <paramref name="now"/>. Поиск
        /// пишет в <see cref="LaunchWindow.ComputedAt"/> свой момент начала, будущий, и такое окно выглядело бы
        /// устаревшим (<see cref="LaunchClock.Stale"/>: «время пошло назад»): переключатель не смог бы показать
        /// второе и дальше окна (2026-12-16).
        /// </summary>
        public static LaunchWindow Later(TransferLeg leg, double now, double notBefore, WindowCost cost)
        {
            LaunchWindow window = Next(leg, notBefore, cost);
            if (window != null)
            {
                window.ComputedAt = now;
            }
            return window;
        }

        /// <summary>
        /// С какого момента искать окно, следующее за <paramref name="window"/>:
        /// чуть позже его закрытия. Не ровно с закрытия - граница, найденная
        /// заново, ложится на секунды иначе, и ближайшим снова оказалось бы
        /// это же окно. Запас - двадцатая доля ширины окна, не меньше минуты.
        /// </summary>
        public static double After(LaunchWindow window)
        {
            return window.ClosesAt + Math.Max(60.0, 0.05 * (window.ClosesAt - window.OpensAt));
        }

        /// <summary>
        /// Ближайшее окно среди провалов цены на 1,3 периода <paramref name="period"/>
        /// вперёд от <paramref name="now"/>; <c>null</c> - провалов нет.
        /// </summary>
        private static LaunchWindow Scan(Search search, double now, double period)
        {
            double start = now - 0.3 * period;
            double step = 1.6 * period / (DepartureSamples - 1);

            var times = new double[DepartureSamples];
            var costs = new double[DepartureSamples];
            for (int i = 0; i < DepartureSamples; i++)
            {
                times[i] = start + i * step;
                double tof;
                costs[i] = search.Best(times[i], out tof);
            }

            // Локальные минимумы сетки - по времени, затем уточнение каждого.
            var minima = new List<double>();
            for (int i = 1; i < DepartureSamples - 1; i++)
            {
                if (costs[i] <= costs[i - 1] && costs[i] <= costs[i + 1] && costs[i] < double.MaxValue)
                {
                    minima.Add(search.Refine(times[i - 1], times[i + 1]));
                }
            }

            // Горбы цены между соседними провалами. Край окна ищется шагами,
            // и узкий горб между шагами не виден: у Илу окно дня 2 051
            // «открывалось» на день 1 963, хотя окно дня 1 988 закрывается на
            // 2 019, - горб выше порога на трое суток (2026-10-27). Поэтому
            // край ищется не дальше первого горба выше порога.
            var humps = new double[Math.Max(0, minima.Count - 1)];
            var humpCosts = new double[humps.Length];
            for (int i = 0; i < humps.Length; i++)
            {
                double tof;
                humps[i] = search.Peak(minima[i], minima[i + 1]);
                humpCosts[i] = search.Best(humps[i], out tof);
            }

            // Кандидаты - все минимумы перебора, чьё окно ещё не закрылось:
            // до 1,3 синодического периода вперёд. Не один период - у Мохо
            // самый дешёвый разгон через 156 суток, за периодом в 135, а
            // ближний провал дороже его на 40% (2026-10-26).
            var dips = new List<Candidate>();
            for (int i = 0; i < minima.Count; i++)
            {
                double t = minima[i];
                double tof;
                double price = search.Best(t, out tof);
                double threshold = price * Band;

                double closesBound = t + 0.3 * period;
                for (int j = i; j < humps.Length && humps[j] < closesBound; j++)
                {
                    if (humpCosts[j] > threshold)
                    {
                        closesBound = humps[j];
                        break;
                    }
                }
                double opensBound = t - 0.3 * period;
                for (int j = i - 1; j >= 0 && humps[j] > opensBound; j--)
                {
                    if (humpCosts[j] > threshold)
                    {
                        opensBound = humps[j];
                        break;
                    }
                }

                dips.Add(new Candidate
                {
                    Time = t, FlightTime = tof, Cost = price,
                    ClosesAt = search.Edge(t, closesBound, threshold),
                    OpensBound = opensBound,
                });
            }
            List<Candidate> candidates = dips.FindAll(c => c.Time >= now || c.ClosesAt >= now);
            if (candidates.Count == 0)
            {
                return null;
            }

            // Провал, после которого будет другой - и дешевле, и с прилётом
            // заметно раньше, на десятую долю пути, - не окно: выгоднее
            // подождать. Такие даёт долгий перелёт дальше полуоборота: к Илу на
            // день 1 741 - 5 195 м/с и девять лет в пути, а на день 1 990 -
            // 4 912 и три с половиной года (2026-10-26). «Заметно» - потому что
            // к Плоцку соседние окна прилетают в один день: отлёт годом позже
            // дешевле на 9 м/с, и без запаса ближнее окно пропадало бы.
            // Сравнение и с закрывшимися провалами: у Илу провалы дней 1 544 и
            // 1 581 стоят рядом, и когда окно второго закрывалось, первое ещё
            // сутки считалось открытым.
            //
            // И не окно - мелкий провал внутри окна более дешёвого провала
            // перед ним: это хвост того же окна. Порог у мелкого выше, и его
            // «окно» закрывалось чуть позже - от Муны к Минмусу через полсуток
            // после настоящего.
            List<Candidate> useful = candidates.FindAll(c => !dips.Exists(d =>
                d.Cost < c.Cost
                && (d.Time > c.Time && d.Time + d.FlightTime < c.Time + 0.9 * c.FlightTime
                    || d.Time < c.Time && c.Time <= d.ClosesAt)));
            if (useful.Count == 0)
            {
                useful = candidates;
            }

            // Ближайший провал, который не дороже лучшего из кандидатов больше
            // чем на ширину окна. У вытянутых и наклонённых орбит в цикле бывает
            // два провала: у Евы в первом году - день 421, дугой больше
            // полуоборота, и день 585, на 4% дешевле. Оба - окна. Но провал,
            // который дороже лучшего в полтора раза, окном не назовёшь, хоть он
            // и раньше.
            double cheapest = double.MaxValue;
            foreach (Candidate c in useful)
            {
                cheapest = Math.Min(cheapest, c.Cost);
            }
            Candidate pick = useful.Find(c => c.Cost <= cheapest * Band);

            Burns burns = search.Evaluate(pick.Time, pick.FlightTime);
            return new LaunchWindow
            {
                Departure = pick.Time,
                FlightTime = pick.FlightTime,
                DepartureDv = burns.Departure,
                ArrivalDv = burns.Arrival,
                EjectionInclination = burns.Inclination,
                OpensAt = search.Edge(pick.Time, pick.OpensBound, pick.Cost * Band),
                ClosesAt = pick.ClosesAt,
                ComputedAt = now,
            };
        }

        /// <summary>Провал цены на сетке дат - кандидат в ближайшее окно.</summary>
        private struct Candidate
        {
            public double Time;
            public double FlightTime;
            public double Cost;
            public double ClosesAt;

            /// <summary>Раньше этого окно не открывается: горб цены выше порога или край перебора.</summary>
            public double OpensBound;
        }

        /// <summary>
        /// Лучшее время в пути при отлёте именно в <paramref name="departure"/>
        /// - когда лучший момент окна уже прошёл, а лететь ещё можно: узел
        /// манёвра ставится на ближайший виток, и перелёт считается под него.
        /// </summary>
        public static double FlightTimeAt(TransferLeg leg, double departure, WindowCost cost)
        {
            double tof;
            new Search(leg, cost).Best(departure, out tof);
            return tof;
        }

        /// <summary>
        /// Торможение с гиперболы со скоростью на бесконечности
        /// <paramref name="vInf"/> на низкую круговую орбиту радиуса
        /// <paramref name="radius"/> - или разгон с неё в плоскости орбиты.
        /// Эффект Оберта: у планеты манёвр дешевле, чем разность скоростей вдали.
        /// </summary>
        public static double LowOrbitBurn(double vInf, double mu, double radius)
        {
            return Math.Sqrt(vInf * vInf + 2.0 * mu / radius) - Math.Sqrt(mu / radius);
        }

        /// <summary>
        /// Разгон с круговой экваториальной орбиты на гиперболу, уходящую со
        /// склонением <paramref name="declination"/> к экватору, одним импульсом:
        /// разгон и поворот плоскости вместе.
        /// <para>
        /// Импульс даётся в перицентре гиперболы, а он на стартовой орбите,
        /// значит - на экваторе, на линии узлов. Асимптота лежит в плоскости
        /// гиперболы на угол θ∞ = arccos(−1/e) от перицентра, поэтому её
        /// склонение δ и наклон гиперболы i связаны как sin δ = sin i · sin θ∞.
        /// Импульс поворачивает круговую скорость v_c в скорость перицентра v_p на
        /// угол i: Δv = √(v_c² + v_p² − 2·v_c·v_p·cos i). Так же считают
        /// планировщики окон для стартовой орбиты с заданным наклонением.
        /// </para>
        /// </summary>
        /// <param name="inclination">Наклон гиперболы к экватору, градусы.</param>
        public static double EjectionBurn(double vInf, double declination, double mu, double radius,
            out double inclination)
        {
            double vc = Math.Sqrt(mu / radius);
            double vp = Math.Sqrt(vInf * vInf + 2.0 * mu / radius);
            double e = 1.0 + radius * vInf * vInf / mu;
            double sinTheta = Math.Sqrt(Math.Max(0.0, 1.0 - 1.0 / (e * e)));

            // Склонение больше, чем достаёт гипербола с перицентром на экваторе,
            // - поворот на прямой угол, дороже не бывает.
            double sinI = sinTheta > 0.0 ? Math.Min(1.0, Math.Abs(Math.Sin(declination)) / sinTheta) : 1.0;
            double cosI = Math.Sqrt(1.0 - sinI * sinI);
            inclination = Math.Asin(sinI) * 180.0 / Math.PI;
            return Math.Sqrt(Math.Max(0.0, vc * vc + vp * vp - 2.0 * vc * vp * cosI));
        }

        /// <summary>Манёвры перелёта при данных датах.</summary>
        private struct Burns
        {
            public double Departure;
            public double Arrival;
            public double Inclination;

            public double Total
            {
                get { return Departure + Arrival; }
            }
        }

        /// <summary>Перебор одной пары орбит: цены, лучшие времена в пути, границы.</summary>
        private sealed class Search
        {
            private readonly TransferLeg _leg;
            private readonly double _hohmann;
            private readonly double _shortest;
            private readonly double _longest;
            private readonly int _samples;
            private readonly WindowCost _cost;

            public readonly double Synodic;

            public Search(TransferLeg leg, WindowCost cost)
            {
                _leg = leg;
                _cost = cost;

                KeplerOrbit from = leg.From;
                KeplerOrbit to = leg.To;
                double mu = from.Mu;
                _hohmann = HalfPeriod(0.5 * (from.SemiMajorAxis + to.SemiMajorAxis), mu);

                // Время в пути - от половины Гомана между ближними точками орбит
                // до полного оборота переходной орбиты между дальними. По полуосям
                // сетка кончалась на полутора Гоманах, а у вытянутых орбит лучший
                // перелёт бывает и длиннее: к Плоцку - 1,55 Гомана, отлёт до
                // узла его орбиты и встреча за апоцентром переходной; к Дресу -
                // до 1,9. Окно упиралось в край сетки и стоило на 30–200 м/с
                // дороже настоящего (2026-10-26). Шаг сетки - прежний, 0,1 Гомана.
                double nearest = 0.5 * (from.SemiMajorAxis * (1.0 - from.Eccentricity)
                    + to.SemiMajorAxis * (1.0 - to.Eccentricity));
                double farthest = 0.5 * (from.SemiMajorAxis * (1.0 + from.Eccentricity)
                    + to.SemiMajorAxis * (1.0 + to.Eccentricity));
                _shortest = 0.5 * HalfPeriod(nearest, mu);
                _longest = 2.0 * HalfPeriod(farthest, mu);
                _samples = 1 + (int)Math.Ceiling((_longest - _shortest) / (0.1 * _hohmann));

                // Почти равные периоды - синодический уходит в бесконечность;
                // дальше пятидесяти оборотов смотреть незачем.
                double t1 = leg.From.Period;
                double t2 = leg.To.Period;
                double rate = Math.Abs(1.0 / t1 - 1.0 / t2);
                double cap = 50.0 * Math.Max(t1, t2);
                Synodic = rate > 0.0 ? Math.Min(1.0 / rate, cap) : cap;
            }

            /// <summary>Цена при отлёте в <paramref name="t"/> и лучшее время в пути.</summary>
            public double Best(double t, out double tof)
            {
                // Сетка, а не сразу золотое сечение: у цены по времени в пути
                // бывает два провала по разные стороны от перелёта ровно
                // напротив, золотое сечение нашло бы только один.
                //
                // Перелёт ровно напротив - особая точка: плоскость перехода там
                // не определена, и цена взлетает узким пиком. А лучший перелёт
                // часто лежит вплотную к пику - у цели возле узла её орбиты это
                // почти Гоман. Шаг сетки такой провал перешагивал: у Илу на день
                // 698 сетка видела 4 151 вместо 3 640 и находила ложное окно
                // (2026-10-26). Поэтому сетка режется на куски там, где дуга
                // перелёта проходит полуоборот (или полный оборот), и минимум
                // каждого куска уточняется до самой особой точки.
                int samples = _samples;
                var costs = new double[samples];
                var shortArc = new bool[samples];

                Vec3 r1, p1;
                _leg.From.StateAt(t, out r1, out p1);
                Vec3 normal = Vec3.Cross(r1, p1);
                for (int k = 0; k < samples; k++)
                {
                    costs[k] = Price(Evaluate(t, Tof(k)));
                    shortArc[k] = ShortArc(r1, normal, t + Tof(k));
                }

                double bestCost = double.MaxValue;
                tof = _hohmann;
                Func<double, double> price = x => Price(Evaluate(t, x));
                for (int first = 0, last; first < samples; first = last + 1)
                {
                    last = first;
                    while (last + 1 < samples && shortArc[last + 1] == shortArc[first])
                    {
                        last++;
                    }

                    // Края куска - особые точки между сетками или концы сетки.
                    double lower = first == 0 ? Tof(0) : Turn(r1, normal, t, Tof(first - 1), Tof(first));
                    double upper = last == samples - 1 ? Tof(last) : Turn(r1, normal, t, Tof(last), Tof(last + 1));

                    int b = first;
                    for (int k = first + 1; k <= last; k++)
                    {
                        if (costs[k] < costs[b])
                        {
                            b = k;
                        }
                    }
                    Keep(ref bestCost, ref tof, costs[b], Tof(b));

                    double x = GoldenMin(b == first ? lower : Tof(b - 1), b == last ? upper : Tof(b + 1), 12, price);
                    Keep(ref bestCost, ref tof, price(x), x);

                    // Провал у самой особой точки уточняется, даже если лучший
                    // узел сетки в куске далеко от неё: узел у пика его не видит.
                    if (first > 0 && b > first)
                    {
                        x = GoldenMin(lower, Tof(first + 1), 12, price);
                        Keep(ref bestCost, ref tof, price(x), x);
                    }
                    if (last < samples - 1 && b < last)
                    {
                        x = GoldenMin(Tof(last - 1), upper, 12, price);
                        Keep(ref bestCost, ref tof, price(x), x);
                    }
                }
                return bestCost;
            }

            private static void Keep(ref double bestCost, ref double bestTof, double cost, double tof)
            {
                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestTof = tof;
                }
            }

            /// <summary>
            /// Дуга перелёта к моменту прибытия <paramref name="arrival"/> короче
            /// полуоборота - как её выбирает <see cref="Lambert.Solve"/> для
            /// прямого движения.
            /// </summary>
            private bool ShortArc(Vec3 r1, Vec3 normal, double arrival)
            {
                Vec3 r2, p2;
                _leg.To.StateAt(arrival, out r2, out p2);
                return Vec3.Dot(Vec3.Cross(r1, r2), normal) >= 0.0;
            }

            /// <summary>
            /// Время в пути между <paramref name="a"/> и <paramref name="b"/>, при
            /// котором дуга перелёта проходит полуоборот или полный оборот, -
            /// делением пополам, по одним положениям цели, без Ламберта.
            /// </summary>
            private double Turn(Vec3 r1, Vec3 normal, double t, double a, double b)
            {
                bool side = ShortArc(r1, normal, t + a);
                for (int i = 0; i < 40; i++)
                {
                    double mid = 0.5 * (a + b);
                    if (ShortArc(r1, normal, t + mid) == side)
                    {
                        a = mid;
                    }
                    else
                    {
                        b = mid;
                    }
                }
                return 0.5 * (a + b);
            }

            /// <summary>Уточнённый момент отлёта между двумя соседями минимума сетки.</summary>
            public double Refine(double lo, double hi)
            {
                return GoldenMin(lo, hi, 14, t =>
                {
                    double tof;
                    return Best(t, out tof);
                });
            }

            /// <summary>Вершина горба цены между двумя соседними провалами.</summary>
            public double Peak(double lo, double hi)
            {
                return GoldenMin(lo, hi, 14, t =>
                {
                    double tof;
                    return -Best(t, out tof);
                });
            }

            /// <summary>
            /// Где между <paramref name="inside"/> (цена ниже порога) и
            /// <paramref name="outside"/> цена перелёта впервые доходит до порога.
            /// Не дошла - граница на <paramref name="outside"/>. Точность -
            /// десятки секунд: при грубой граница, пересчитанная после закрытия
            /// окна, ложилась на минуты позже, и окно «открывалось» обратно.
            /// <para>
            /// Сначала шагами от минимума наружу, потом делением пополам. Сразу
            /// делить нельзя: за подъёмом цены бывает соседний провал, и
            /// деление принимало его за продолжение окна - у Илу окно дня 1 741
            /// «открывалось» на 140 суток раньше, в провале прошлого окна.
            /// </para>
            /// </summary>
            public double Edge(double inside, double outside, double threshold)
            {
                const int steps = 12;
                double step = (outside - inside) / steps;
                double tof;
                int i = 0;
                for (; i < steps; i++)
                {
                    if (Best(inside + step, out tof) > threshold)
                    {
                        break;
                    }
                    inside += step;
                }
                if (i == steps)
                {
                    return outside;
                }
                outside = inside + step;

                for (i = 0; i < 18; i++)
                {
                    double mid = 0.5 * (inside + outside);
                    if (Best(mid, out tof) <= threshold)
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

            /// <summary>Манёвры перелёта с отлётом в <paramref name="t"/> и временем в пути <paramref name="tof"/>.</summary>
            public Burns Evaluate(double t, double tof)
            {
                var burns = new Burns { Departure = double.MaxValue, Arrival = 0.0 };

                Vec3 r1, p1, r2, p2, v1, v2;
                _leg.From.StateAt(t, out r1, out p1);
                _leg.To.StateAt(t + tof, out r2, out p2);
                if (!Lambert.Solve(r1, r2, tof, _leg.From.Mu, Vec3.Cross(r1, p1), out v1, out v2))
                {
                    return burns;
                }

                Vec3 out1 = v1 - p1;
                double vInf = out1.Length;
                double declination = vInf > 0.0 ? Math.Asin(Math.Max(-1.0, Math.Min(1.0, out1.Z / vInf))) : 0.0;
                double inclination;
                burns.Departure = EjectionBurn(vInf, declination, _leg.FromMu, _leg.FromParkingRadius,
                    out inclination);
                burns.Inclination = inclination;
                burns.Arrival = LowOrbitBurn((v2 - p2).Length, _leg.ToMu, _leg.ToParkingRadius);
                return burns;
            }

            /// <summary>Цена перелёта с отлётом в <paramref name="t"/> и временем в пути <paramref name="tof"/>, м/с.</summary>
            public double Cost(double t, double tof)
            {
                return Price(Evaluate(t, tof));
            }

            /// <summary>Цена манёвров, по которой выбирается окно.</summary>
            private double Price(Burns burns)
            {
                return _cost == WindowCost.Ejection ? burns.Departure : burns.Total;
            }

            private double Tof(int k)
            {
                return _shortest + (_longest - _shortest) * k / (_samples - 1);
            }

            /// <summary>Половина периода орбиты с большой полуосью <paramref name="a"/> - время перелёта Гомана.</summary>
            private static double HalfPeriod(double a, double mu)
            {
                return Math.PI * Math.Sqrt(a * a * a / mu);
            }

            internal static double GoldenMin(double lo, double hi, int iterations, Func<double, double> f)
            {
                double x1 = hi - Golden * (hi - lo);
                double x2 = lo + Golden * (hi - lo);
                double f1 = f(x1);
                double f2 = f(x2);
                for (int i = 0; i < iterations; i++)
                {
                    if (f1 <= f2)
                    {
                        hi = x2;
                        x2 = x1;
                        f2 = f1;
                        x1 = hi - Golden * (hi - lo);
                        f1 = f(x1);
                    }
                    else
                    {
                        lo = x1;
                        x1 = x2;
                        f1 = f2;
                        x2 = lo + Golden * (hi - lo);
                        f2 = f(x2);
                    }
                }
                return f1 <= f2 ? x1 : x2;
            }
        }
    }
}
