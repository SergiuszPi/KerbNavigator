using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Всё, что нужно отлёту со спутника к другой планете (<see cref="MoonDeparture"/>). Оси - орбит игры.</summary>
    public sealed class MoonDepartureLeg
    {
        /// <summary>Аппарат вокруг спутника и период его орбиты.</summary>
        public OrbitState Parking;
        public double ParkingPeriod;

        /// <summary>Спутник: имя, параметр, радиус сферы влияния, орбита вокруг планеты.</summary>
        public string MoonId;
        public double MoonMu;
        public double MoonSphere;
        public OrbitState Moon;

        /// <summary>Радиус самого спутника: импульс, путь после которого идёт в поверхность, не годится.</summary>
        public double MoonRadius;

        /// <summary>Планета спутника: параметр, радиус сферы влияния, низкая орбита (м от центра), орбита вокруг центра.</summary>
        public double PlanetMu;
        public double PlanetSphere;
        public double PlanetLow;
        public OrbitState Planet;

        /// <summary>Цель вокруг того же центра, её параметр и перицентр, на который целимся.</summary>
        public OrbitState To;
        public double ToMu;
        public double ToPeriapsis;

        /// <summary>Параметр центра - светила или планеты.</summary>
        public double CenterMu;

        /// <summary>Другие спутники планеты, сферы которых путь обходит; <c>null</c> - нет.</summary>
        public Satellite[] Others;
    }

    /// <summary>План отлёта со спутника - <see cref="MoonDeparture.Plan"/>.</summary>
    public sealed class MoonDeparturePlan
    {
        /// <summary>Два узла: спуск к перицентру у планеты и разгон в нём. Иначе один: сразу на путь к цели.</summary>
        public bool TwoNodes;

        /// <summary>Момент первого узла и его импульс в осях орбит и в осях узла игры.</summary>
        public double BurnTime;
        public Vec3 DeltaV;
        public Vec3 NodeDeltaV;

        /// <summary>Когда аппарат выйдет из сферы спутника.</summary>
        public double SphereExit;

        /// <summary>Второй узел - разгон в перицентре: когда и сколько. Ставит его обычный узел с орбиты планеты; у одного узла - <c>NaN</c>.</summary>
        public double SecondTime = double.NaN;
        public double SecondDv;

        /// <summary>
        /// От какого момента считать второй узел: половина витка после выхода из сферы, как считал план.
        /// Не <see cref="SecondTime"/>: у Пола → Дюны поиск от него импульса не находит.
        /// </summary>
        public double SecondAround = double.NaN;

        /// <summary>Торможение на низкую орбиту цели по настоящей скорости подлёта, м/с.</summary>
        public double CaptureDv;

        /// <summary>Момент прибытия к цели, на который нацелен план.</summary>
        public double Arrival;

        /// <summary>Промах у цели по коническим сечениям, м, и сошлось ли наведение.</summary>
        public double Miss;
        public bool Aimed;

        /// <summary>Спутник, из-за которого выбран другой, более поздний момент, и на сколько секунд; <c>null</c> - не переносили.</summary>
        public string Avoided;
        public double Shift;

        /// <summary>Спутник, через сферу которого путь идёт и так: чистого не нашлось. <c>null</c> - путь чист.</summary>
        public string Crossed;

        /// <summary>Цена «всего» у второго варианта, для журнала; <c>NaN</c> - его нет.</summary>
        public double OtherTotal = double.NaN;

        /// <summary>Сумма разгонов, м/с.</summary>
        public double Departure
        {
            get { return DeltaV.Length + SecondDv; }
        }

        /// <summary>Весь путь - разгоны и торможение у цели, м/с.</summary>
        public double Total
        {
            get { return Departure + CaptureDv; }
        }
    }

    /// <summary>
    /// Отлёт со спутника к другой планете (2026-11-04). Автор на орбите Айка:
    /// окно Дюна → Джул в списке есть, а «Построить манёвр» - «Текущий аппарат должен быть на
    /// орбите тела Дюна». Спутник летит вместе с планетой, поэтому окно задаёт она, но
    /// улететь в него можно и прямо со спутника. Автор выбрал: считать два плана и
    /// ставить тот, что дешевле.
    /// <list type="bullet">
    /// <item><b>Один узел.</b> С орбиты спутника сразу на путь к цели. Скорость на выходе из
    /// сферы спутника даёт гипербола у планеты с нужной асимптотой, минус скорость самого
    /// спутника - это v∞ для обычного узла разгона (<see cref="Ejection.Plan"/>) у
    /// спутника. Выгоден, когда v∞ мала или спутник уже глубоко в поле планеты: у Лейта всегда.</item>
    /// <item><b>Два узла.</b> Спуск к перицентру низкой орбиты планеты и разгон в нём:
    /// перицентр выбран так, чтобы гипербола из него уходила с нужной асимптотой.
    /// Выгоден при большой v∞, это и есть маршрут Kerb Path Finder. Второй узел - обычный,
    /// с орбиты планеты: его ставит второе нажатие кнопки, когда аппарат вышел из сферы
    /// спутника, - разгон первого не мгновенный, и считать надо от настоящей орбиты.</item>
    /// </list>
    /// <para>
    /// У обоих есть нужный момент: положение спутника должно лечь под направление
    /// отлёта, а это раз за его оборот. В другой момент узел дороже в 1,3–3,7 раза
    /// (Муна → Дюна 431 и до 980 м/с), поэтому узел ставится только в него. Ждать на
    /// вытянутой орбите заранее нельзя: через 2,4–22 суток она снова заходит в сферу спутника
    /// (кроме Гилли), поэтому и первый из двух - на обороте у самого окна.
    /// </para>
    /// <para>
    /// Как ищется: оценка закрытыми формулами по 48 положениям на оборот (вызовы орбит
    /// дороги, а оборотов у Лейта десятки: у него до границы сферы Джула до 138 суток),
    /// затем самые дешёвые положения считаются по-настоящему: импульс, наведение по
    /// коническим сечениям, проверка пути на другие спутники. Узлы мгновенные: цепочки
    /// разгонов (<see cref="Kicks"/>) у спутника нет.
    /// </para>
    /// </summary>
    public static class MoonDeparture
    {
        /// <summary>Положений спутника за оборот в оценке.</summary>
        private const int PhaseSamples = 48;

        /// <summary>Оборотов спутника в оценке - не больше, равномерно по сроку.</summary>
        private const int Turns = 8;

        /// <summary>Сколько лучших по оценке положений спутника разбирать по виткам: у Лейта их десятки почти равных, и у каждого свои чужие сферы.</summary>
        private const int MinimaOne = 4;

        /// <summary>У двух узлов разбирается весь оборот, поэтому положений меньше.</summary>
        private const int MinimaTwo = 2;

        /// <summary>Сколько самых дешёвых витков считать по-настоящему.</summary>
        private const int Finals = 4;

        /// <summary>Быстрая цена: проходов уточнения момента и точек на витке у поиска импульса.</summary>
        private const int QuickPasses = 2;
        private const int QuickSamples = 36;

        /// <summary>По-настоящему: как у отлёта с планеты.</summary>
        private const int FullPasses = 3;
        private const int FullSamples = 180;

        /// <summary>Сферу другого спутника путь обходит с запасом в четверть её радиуса, как у отлёта с планеты.</summary>
        private const double Clearance = 1.25;

        /// <summary>Наценка в сравнении: наведение не сошлось - хуже любого сошедшегося.</summary>
        private const double NotAimed = 1e7;

        /// <summary>Наценка в сравнении: путь через сферу спутника - хуже любого чистого.</summary>
        private const double Crossing = 1e6;

        /// <summary>
        /// Считать ли узел от спутника: тело аппарата - спутник той планеты, от которой идёт
        /// окно. Муна → Минмус - своё окно, обычный узел. Спутник спутника к чужой планете
        /// (Tal → Мохо) - уровней на один больше, не считаем.
        /// </summary>
        public static bool Applies(TransferRoute route, string bodyId, string parentId)
        {
            return route != null && route.Kind == RouteKind.Transfer && route.From != null
                   && bodyId != null && parentId != null && bodyId != route.From.Id && parentId == route.From.Id;
        }

        /// <summary>
        /// План к окну <paramref name="departure"/> с прибытием <paramref name="arrival"/>; узел
        /// не раньше <paramref name="earliest"/>. Положение спутника ищется от оборота до
        /// лучшего момента (у долгого выхода - ещё раньше на его срок) до трёх оборотов
        /// после, но не дальше закрытия окна <paramref name="closes"/>; один оборот есть
        /// всегда. <c>null</c> - плана нет, почему - в <paramref name="trouble"/>.
        /// </summary>
        public static MoonDeparturePlan Plan(MoonDepartureLeg leg, double departure, double arrival, double earliest,
            double closes, out EjectionTrouble trouble)
        {
            trouble = EjectionTrouble.None;
            Vec3 rm, vm;
            leg.Moon(departure, out rm, out vm);
            OrbitShape moon = OrbitShape.Of(rm, vm, leg.PlanetMu, departure);
            if (!moon.Closed || leg.ParkingPeriod <= 0.0 || arrival <= earliest)
            {
                return null;
            }

            var search = new Search(leg, moon.Period, departure, arrival, earliest, closes);
            MoonDeparturePlan one = search.Best(false);
            MoonDeparturePlan two = search.Best(true);
            if (one == null && two == null)
            {
                // 2026-12-16: у лучших по оценке положений спутника все узлы могут вести в него самого (IntoMoon):
                // с Муны к Дюне под 80° чистый нашёлся только оборотом позже. Перебор дороже и нужен только тогда.
                one = search.Best(false, true);
                two = search.Best(true, true);
            }
            MoonDeparturePlan best = one == null || (two != null && Rank(two) < Rank(one)) ? two : one;
            if (best == null)
            {
                trouble = search.Trouble;
                return null;
            }
            MoonDeparturePlan other = best == one ? two : one;
            if (other != null)
            {
                best.OtherTotal = other.Total;
            }
            return best;
        }

        private static double Rank(MoonDeparturePlan plan)
        {
            return plan.Total + (plan.Aimed ? 0.0 : NotAimed) + (plan.Crossed != null ? Crossing : 0.0);
        }

        private struct Candidate
        {
            /// <summary>Момент выхода из сферы спутника.</summary>
            public double Time;

            /// <summary>Оценка «всего», м/с.</summary>
            public double Cost;

            /// <summary>Скорость на выходе из сферы спутника относительно него, м/с.</summary>
            public double Relative;
        }

        /// <summary>План с тем, что нужно для проверки его пути: она дорога и делается, только если план лучше прежних.</summary>
        private sealed class Trial
        {
            public MoonDeparturePlan Plan;

            /// <summary>Путь вокруг планеты с выхода из сферы спутника: у двух узлов - до второго, у одного - до её сферы.</summary>
            public Vec3 Position;
            public Vec3 Velocity;
            public double End;

            /// <summary>Два узла: путь после второго, положение и скорость в его момент.</summary>
            public Vec3 OutPosition;
            public Vec3 OutVelocity;
        }

        private sealed class Search
        {
            private readonly MoonDepartureLeg _leg;
            private readonly double _period;
            private readonly double _departure;
            private readonly double _arrival;
            private readonly double _earliest;
            private readonly double _closes;
            private readonly EjectionLeg _aim;
            private readonly double _parkingRadius;
            private readonly Vec3 _parkingNormal;
            private readonly Vec3 _toPosition;
            private readonly Vec3 _toSpeed;
            private readonly Satellite[] _all;
            private readonly double _reach;

            public EjectionTrouble Trouble;

            public Search(MoonDepartureLeg leg, double period, double departure, double arrival, double earliest, double closes)
            {
                _leg = leg;
                _period = period;
                _departure = departure;
                _arrival = arrival;
                _earliest = earliest;
                _closes = closes;
                _aim = new EjectionLeg
                {
                    Parking = leg.Parking, ParkingPeriod = leg.ParkingPeriod,
                    FromMu = leg.PlanetMu, FromSphere = leg.PlanetSphere, From = leg.Planet,
                    To = leg.To, ToMu = leg.ToMu, ToPeriapsis = leg.ToPeriapsis, CenterMu = leg.CenterMu,
                    MoonMu = leg.MoonMu, MoonSphere = leg.MoonSphere, Moon = leg.Moon,
                };

                Vec3 r, v;
                leg.Parking(earliest, out r, out v);
                _parkingRadius = r.Length;
                Vec3 h = Vec3.Cross(r, v);
                _parkingNormal = h / h.Length;
                leg.To(arrival, out _toPosition, out _toSpeed);

                // Дальше самого дальнего из спутников путь никого не встретит. Без этого
                // предела 400 точек проверки у Лейта легли бы на 138 суток пути: шаг больше их сфер.
                var all = new List<Satellite>();
                if (leg.Others != null)
                {
                    all.AddRange(leg.Others);
                }
                all.Add(new Satellite { Id = leg.MoonId, Orbit = leg.Moon, Sphere = leg.MoonSphere });
                _reach = 0.0;
                foreach (Satellite satellite in all)
                {
                    Vec3 sr, sv;
                    satellite.Orbit(earliest, out sr, out sv);
                    OrbitShape shape = OrbitShape.Of(sr, sv, leg.PlanetMu, earliest);
                    double far = shape.Closed ? shape.Apoapsis : sr.Length;
                    _reach = Math.Max(_reach, far + Clearance * satellite.Sphere);
                }
                _all = all.ToArray();
            }

            /// <summary>
            /// Лучший из планов одного вида в три шага: положения спутника по оценке, витки
            /// аппарата около них по быстрой цене, самые дешёвые - по-настоящему.
            /// <para>
            /// Витки перебираются потому, что выход из сферы - не в стороне от спутника вдоль
            /// скорости: у малых v∞ гипербола сильно изогнута, и точка выхода зависит от витка.
            /// Первая версия брала виток по оценке и ходила от него к соседним: у Айка →
            /// Джула выходило 1 202 м/с, а перебор нашёл 1 068 в другом месте оборота: выход с
            /// дальней стороны сферы даёт орбиту выше, и разгон в перицентре меньше.
            /// </para>
            /// </summary>
            public MoonDeparturePlan Best(bool two, bool everywhere = false)
            {
                List<Candidate> minima = Scan(two);
                var quick = new List<Candidate>();
                var seen = new List<double>();
                double step = Math.Max(_leg.ParkingPeriod, _period / (2.0 * PhaseSamples));

                // Один узел: оценка точна, хватает окрестности минимума. Два: весь оборот.
                double half = two ? 0.5 * _period : _period / 16.0;
                int taken = 0;
                foreach (Candidate minimum in minima)
                {
                    if (taken++ >= (two ? MinimaTwo : MinimaOne) && !everywhere)
                    {
                        break;
                    }
                    double center = Math.Max(_earliest, minimum.Time - Delay(minimum.Relative));
                    for (double around = Math.Max(_earliest, center - half); around <= center + half; around += step)
                    {
                        AddQuick(two, around, 0.5 * step, quick, seen);
                    }
                }
                quick.Sort((a, b) => a.Cost.CompareTo(b.Cost));

                Trial best = null;
                Trial cheapest = null;
                int tried = 0;
                foreach (Candidate candidate in quick)
                {
                    // Наведение не сошлось или все пути - через чужие сферы (у Лейта, Валла и
                    // Тило резонанс 1:2:4, занятым бывает каждый четвёртый оборот): ещё несколько витков. Пока плана
                    // нет вовсе, перебор не обрывается (2026-12-16): все двенадцать могли вести в спутник (IntoMoon).
                    bool settled = best != null && best.Plan.Aimed && best.Plan.Crossed == null;
                    if (tried >= Finals && (settled || (best != null && tried >= 3 * Finals)))
                    {
                        break;
                    }
                    tried++;
                    Keep(two ? TryTwo(candidate.Time) : TryOne(candidate.Time), ref best, ref cheapest);
                }
                if (best == null)
                {
                    return null;
                }

                MoonDeparturePlan plan = best.Plan;
                if (cheapest != best && cheapest != null && cheapest.Plan.Crossed != null && plan.Crossed == null
                    && plan.BurnTime > cheapest.Plan.BurnTime)
                {
                    plan.Avoided = cheapest.Plan.Crossed;
                    plan.Shift = plan.BurnTime - cheapest.Plan.BurnTime;
                }
                return plan;
            }

            /// <summary>Быстрая цена витка у <paramref name="around"/>, если такой ещё не считали.</summary>
            private void AddQuick(bool two, double around, double near, List<Candidate> quick, List<double> seen)
            {
                if (around < _earliest)
                {
                    return;
                }
                foreach (double time in seen)
                {
                    if (Math.Abs(time - around) < near)
                    {
                        return;
                    }
                }
                seen.Add(around);
                double cost = two ? QuickTwo(around) : QuickOne(around);
                if (!double.IsInfinity(cost))
                {
                    quick.Add(new Candidate { Time = around, Cost = cost });
                }
            }

            /// <summary>Запомнить план, если он лучше; проверка пути - только у тех, что могут стать лучшими.</summary>
            private bool Keep(Trial trial, ref Trial best, ref Trial cheapest)
            {
                if (trial == null)
                {
                    return false;
                }
                MoonDeparturePlan plan = trial.Plan;
                double price = Rank(plan);
                if (best != null && price >= Rank(best.Plan))
                {
                    return false;
                }
                plan.Crossed = Crossed(trial);
                if (plan.Aimed && (cheapest == null || plan.Total < cheapest.Plan.Total))
                {
                    cheapest = trial;
                }
                if (best != null && Rank(plan) >= Rank(best.Plan))
                {
                    return false;
                }
                best = trial;
                return true;
            }

            private string Crossed(Trial trial)
            {
                MoonDeparturePlan plan = trial.Plan;
                string first = Path(_leg.Others, trial.Position, trial.Velocity, plan.SphereExit, trial.End);
                if (first != null || !plan.TwoNodes)
                {
                    return first;
                }
                double leave = Conic.TimeToRadius(trial.OutPosition, trial.OutVelocity, _leg.PlanetMu, _leg.PlanetSphere);
                return double.IsNaN(leave)
                    ? null
                    : Path(_all, trial.OutPosition, trial.OutVelocity, plan.SecondTime, plan.SecondTime + leave);
            }

            /// <summary>Спутник, в сферу которого заходит путь от <paramref name="start"/> до <paramref name="end"/>; <c>null</c> - путь чист.</summary>
            private string Path(Satellite[] satellites, Vec3 r, Vec3 v, double start, double end)
            {
                if (satellites == null || satellites.Length == 0)
                {
                    return null;
                }
                double length = end - start;
                double toReach = Conic.TimeToRadius(r, v, _leg.PlanetMu, _reach);
                if (!double.IsNaN(toReach))
                {
                    length = Math.Min(length, toReach);
                }
                return length > 0.0 ? Ejection.Crossing(satellites, r, v, _leg.PlanetMu, start, length) : null;
            }

            // ---------------------------------------------------------------
            // Оценка
            // ---------------------------------------------------------------

            /// <summary>Лучшие положения спутника по оценке: минимумы цены по моменту выхода из его сферы, дешёвые первыми.</summary>
            private List<Candidate> Scan(bool two)
            {
                var result = new List<Candidate>();
                Vec3 vInf;
                double capture;
                if (!Excess(_departure, out vInf, out capture))
                {
                    Trouble = EjectionTrouble.NoTransfer;
                    return result;
                }

                // Сколько от выхода из сферы спутника до даты Ламберта. Два узла: спуск,
                // разгон идёт из перицентра. Один: до границы сферы планеты, у Лейта это
                // недели, и окно начинается раньше на столько же.
                double lead = two ? FallTime(_departure) : Transit(_departure, vInf);
                double from = Math.Max(_earliest, _departure - (two ? 0.0 : lead) - _period);
                double to = Math.Max(from + _period, Math.Min(_departure + 3.0 * _period, _closes));

                // У Лейта к Илу оборотов в этом сроке почти шестьдесят, а цена от оборота
                // к обороту меняется плавно: хватает восьми, равномерно по сроку.
                int turns = (int)Math.Ceiling((to - from) / _period);
                int stride = Math.Max(1, turns / Turns);
                double step = _period / PhaseSamples;
                double lambertAt = double.NaN;
                bool known = false;
                var samples = new List<Candidate>();
                for (int turn = 0; turn < turns; turn += stride)
                {
                    if (stride > 1 && samples.Count > 0)
                    {
                        // Разрыв: соседние обороты не сравниваются.
                        samples.Add(new Candidate { Time = double.NaN, Cost = double.PositiveInfinity });
                    }
                    for (int k = 0; k < PhaseSamples; k++)
                    {
                        double t = from + turn * _period + k * step;
                        if (t > to)
                        {
                            break;
                        }

                        // Ламберт дороже всего остального, а v∞ меняется медленно.
                        if (!known || t - lambertAt > 0.25 * _period)
                        {
                            known = Excess(t + lead, out vInf, out capture);
                            lambertAt = t;
                            if (known && !two)
                            {
                                lead = Transit(t, vInf);
                            }
                        }
                        double relative = 0.0;
                        double cost = known ? Estimate(two, t, vInf, out relative) + capture : double.PositiveInfinity;
                        samples.Add(new Candidate { Time = t, Cost = cost, Relative = relative });
                    }
                }

                for (int i = 0; i < samples.Count; i++)
                {
                    double cost = samples[i].Cost;
                    if (!double.IsInfinity(cost)
                        && (i == 0 || cost <= samples[i - 1].Cost)
                        && (i == samples.Count - 1 || cost < samples[i + 1].Cost))
                    {
                        result.Add(samples[i]);
                    }
                }
                result.Sort((a, b) => a.Cost.CompareTo(b.Cost));
                return result;
            }

            /// <summary>Оценка разгонов при выходе из сферы спутника в момент <paramref name="t"/>; бесконечность - так не выйти.</summary>
            private double Estimate(bool two, double t, Vec3 vInf, out double relative)
            {
                relative = 0.0;
                Vec3 mr, mv, w, goal;
                _leg.Moon(t, out mr, out mv);
                double second = 0.0;
                bool ok = two
                    ? FallSpeed(mr, mv, vInf, out w, out goal, out second)
                    : DirectSpeed(mr, mv, vInf, out w);
                if (!ok)
                {
                    return double.PositiveInfinity;
                }
                Vec3 rel = w - mv;
                relative = rel.Length;
                return Burn(rel) + second;
            }

            /// <summary>Разгон с орбиты аппарата до скорости <paramref name="rel"/> на границе сферы спутника: по ходу и с поворотом плоскости.</summary>
            private double Burn(Vec3 rel)
            {
                double length = rel.Length;
                if (length <= 0.0)
                {
                    return 0.0;
                }
                double declination = Math.Asin(Math.Max(-1.0, Math.Min(1.0, Vec3.Dot(rel / length, _parkingNormal))));
                double inclination;
                return WindowFinder.EjectionBurn(MoonInfinity(length), declination, _leg.MoonMu, _parkingRadius, out inclination);
            }

            /// <summary>Сколько от импульса до границы сферы спутника: по ней момент выхода переводится в момент импульса.</summary>
            private double Delay(double relative)
            {
                double atInfinity = MoonInfinity(relative);
                double speed = Math.Sqrt(atInfinity * atInfinity + 2.0 * _leg.MoonMu / _parkingRadius);
                double delay = Conic.TimeToRadius(new Vec3(_parkingRadius, 0.0, 0.0), new Vec3(0.0, speed, 0.0),
                    _leg.MoonMu, _leg.MoonSphere);
                return double.IsNaN(delay) ? 0.0 : delay;
            }

            /// <summary>v∞ относительно спутника: на границе сферы притяжение выключается, и скорость там - ещё не v∞. Не меньше десятой доли: иначе прикидка без направления.</summary>
            private double MoonInfinity(double atEdge)
            {
                return Math.Max(AtInfinity(atEdge, _leg.MoonMu, _leg.MoonSphere), 0.1 * atEdge);
            }

            private static double AtInfinity(double atEdge, double mu, double sphere)
            {
                double squared = atEdge * atEdge - 2.0 * mu / sphere;
                return squared > 0.0 ? Math.Sqrt(squared) : 0.0;
            }

            /// <summary>Перелёт от планеты в момент <paramref name="t"/> к цели в момент прибытия: скорость на выходе из её сферы и торможение у цели.</summary>
            private bool Excess(double t, out Vec3 vInf, out double capture)
            {
                vInf = new Vec3();
                capture = 0.0;
                if (t >= _arrival)
                {
                    return false;
                }
                Vec3 r, p, v1, v2;
                _leg.Planet(t, out r, out p);
                if (!Lambert.Solve(r, _toPosition, _arrival - t, _leg.CenterMu, Vec3.Cross(r, p), out v1, out v2))
                {
                    return false;
                }
                vInf = v1 - p;
                capture = WindowFinder.LowOrbitBurn((v2 - _toSpeed).Length, _leg.ToMu, _leg.ToPeriapsis);
                return true;
            }

            /// <summary>Сколько от орбиты спутника до границы сферы планеты на одном узле.</summary>
            private double Transit(double t, Vec3 vInf)
            {
                Vec3 mr, mv, w;
                _leg.Moon(t, out mr, out mv);
                if (!DirectSpeed(mr, mv, vInf, out w))
                {
                    return 0.0;
                }
                double transit = Conic.TimeToRadius(mr, w, _leg.PlanetMu, _leg.PlanetSphere);
                return double.IsNaN(transit) ? 0.0 : transit;
            }

            /// <summary>Спуск с орбиты спутника к перицентру низкой орбиты планеты: половина периода.</summary>
            private double FallTime(double t)
            {
                Vec3 mr, mv;
                _leg.Moon(t, out mr, out mv);
                double a = 0.5 * (mr.Length + _leg.PlanetLow);
                return Math.PI * Math.Sqrt(a * a * a / _leg.PlanetMu);
            }

            /// <summary>
            /// Один узел: скорость у планеты на выходе из сферы спутника. Выход - не в центре
            /// спутника, а в стороне от него вдоль этой же скорости, у Айка на треть его
            /// орбиты; поэтому считается дважды, второй раз - от границы сферы.
            /// </summary>
            private bool DirectSpeed(Vec3 moon, Vec3 moonSpeed, Vec3 vInf, out Vec3 w)
            {
                double speed = AtInfinity(vInf.Length, _leg.PlanetMu, _leg.PlanetSphere);
                Vec3 s = vInf / vInf.Length;
                if (!Hyperbola(moon, s, speed, moonSpeed, out w))
                {
                    return false;
                }
                Vec3 rel = w - moonSpeed;
                return rel.Length <= 0.0 || Hyperbola(moon + rel / rel.Length * _leg.MoonSphere, s, speed, moonSpeed, out w);
            }

            /// <summary>
            /// Скорость в точке <paramref name="r"/> на гиперболе с асимптотой <paramref name="s"/> и
            /// скоростью на бесконечности <paramref name="speed"/>. Из выражения вектора
            /// Лапласа в точке и на бесконечности: v = v∞·s + (μ/h)·n × (r̂ − s), а h -
            /// корень h² − v∞·r·sin φ·h − μ·r·(1 − cos φ) = 0, φ - угол от r до s. Два
            /// корня - две ветви, в разные стороны; берётся та, что ближе к скорости спутника.
            /// </summary>
            private bool Hyperbola(Vec3 r, Vec3 s, double speed, Vec3 moonSpeed, out Vec3 w)
            {
                w = new Vec3();
                double radius = r.Length;
                Vec3 up = r / radius;
                Vec3 normal = Vec3.Cross(up, s);
                double sin = normal.Length;
                if (sin < 1e-9)
                {
                    return false;
                }
                normal = normal / sin;
                double cos = Vec3.Dot(up, s);
                double mu = _leg.PlanetMu;
                double root = Math.Sqrt(speed * speed * radius * radius * sin * sin + 4.0 * mu * radius * (1.0 - cos));
                double h1 = 0.5 * (speed * radius * sin + root);
                double h2 = 0.5 * (speed * radius * sin - root);
                Vec3 side = Vec3.Cross(normal, up - s);
                Vec3 w1 = s * speed + side * (mu / h1);
                if (Math.Abs(h2) < 1e-9)
                {
                    w = w1;
                    return true;
                }
                Vec3 w2 = s * speed + side * (mu / h2);
                w = (w1 - moonSpeed).Length <= (w2 - moonSpeed).Length ? w1 : w2;
                return true;
            }

            /// <summary>
            /// Два узла: скорость на выходе из сферы спутника, при которой путь приходит в
            /// перицентр <paramref name="goal"/>, и разгон в нём <paramref name="second"/>. Перицентр -
            /// на θ∞ раньше асимптоты по ходу, в плоскости через точку выхода и асимптоту, в ту же сторону,
            /// что спутник: так дешевле. Дальше, как у <see cref="DirectSpeed"/>, - от границы сферы.
            /// </summary>
            private bool FallSpeed(Vec3 moon, Vec3 moonSpeed, Vec3 vInf, out Vec3 w, out Vec3 goal, out double second)
            {
                double speed = AtInfinity(vInf.Length, _leg.PlanetMu, _leg.PlanetSphere);
                Vec3 s = vInf / vInf.Length;
                if (!Fall(moon, moon, moonSpeed, s, speed, out w, out goal, out second))
                {
                    return false;
                }
                Vec3 rel = w - moonSpeed;
                return rel.Length <= 0.0
                       || Fall(moon + rel / rel.Length * _leg.MoonSphere, moon, moonSpeed, s, speed, out w, out goal, out second);
            }

            private bool Fall(Vec3 point, Vec3 moon, Vec3 moonSpeed, Vec3 s, double speed, out Vec3 w, out Vec3 goal, out double second)
            {
                w = new Vec3();
                goal = new Vec3();
                second = 0.0;
                double mu = _leg.PlanetMu;
                double low = _leg.PlanetLow;
                Vec3 normal = Vec3.Cross(point, s);
                if (normal.Length < 1e-9 * point.Length)
                {
                    return false;
                }
                normal = normal / normal.Length;
                if (Vec3.Dot(normal, Vec3.Cross(moon, moonSpeed)) < 0.0)
                {
                    normal = normal * -1.0;
                }

                double theta = Math.Acos(-1.0 / (1.0 + low * speed * speed / mu));
                Vec3 periapsis = s * Math.Cos(theta) - Vec3.Cross(normal, s) * Math.Sin(theta);
                periapsis = periapsis / periapsis.Length;
                goal = periapsis * low;

                // Эллипс с этим перицентром через точку выхода: r·(1 + e·cos ν) = r_p·(1 + e).
                double radius = point.Length;
                Vec3 up = point / radius;
                double cosNu = Vec3.Dot(up, periapsis);
                double sinNu = Vec3.Dot(Vec3.Cross(periapsis, up), normal);
                double e = (radius - low) / (low - radius * cosNu);
                if (!(e > 0.0 && e < 0.999))
                {
                    return false;
                }
                double h = Math.Sqrt(mu * low * (1.0 + e));
                w = up * (mu / h * e * sinNu) + Vec3.Cross(normal, up) * (mu / h * (1.0 + e * cosNu));
                second = Math.Sqrt(speed * speed + 2.0 * mu / low) - h / low;
                return true;
            }

            // ---------------------------------------------------------------
            // Быстрая цена: без наведения у цели
            // ---------------------------------------------------------------

            /// <summary>Быстрая цена одного узла на витке у <paramref name="around"/>: импульс по v∞ и торможение.</summary>
            private double QuickOne(double around)
            {
                double capture;
                EjectionPlan rough = RoughOne(around, QuickPasses, QuickSamples, out capture);
                return rough != null ? rough.DeltaV.Length + capture : double.PositiveInfinity;
            }

            /// <summary>Быстрая цена двух узлов: импульс к перицентру, разгон в нём по формуле и торможение.</summary>
            private double QuickTwo(double around)
            {
                Vec3 goal, vInf;
                double capture;
                EjectionPlan rough = RoughTwo(around, QuickPasses, QuickSamples, out goal, out vInf, out capture);
                if (rough == null)
                {
                    return double.PositiveInfinity;
                }
                double burn = rough.BurnTime;
                Vec3 r, v, r2, v2;
                _leg.Parking(burn, out r, out v);
                Vec3 dv = rough.DeltaV;
                double leave;
                if (!AimFall(burn, r, v, goal, ref dv) || IntoMoon(r, v + dv) || !LeaveMoon(burn, r, v + dv, out leave, out r2, out v2))
                {
                    return double.PositiveInfinity;
                }
                double mu = _leg.PlanetMu;
                double periapsis = Conic.Periapsis(r2, v2, mu);
                double speed = AtInfinity(vInf.Length, mu, _leg.PlanetSphere);
                double second = Math.Sqrt(speed * speed + 2.0 * mu / periapsis) - Vec3.Cross(r2, v2).Length / periapsis;
                return dv.Length + Math.Max(0.0, second) + capture;
            }

            private EjectionPlan RoughOne(double around, int passes, int samples, out double capture)
            {
                double exit = around;
                double transit = 0.0;
                EjectionPlan rough = null;
                capture = 0.0;
                for (int i = 0; i < passes; i++)
                {
                    Vec3 vInf, mr, mv, w;
                    if (!Excess(exit + transit, out vInf, out capture))
                    {
                        Trouble = EjectionTrouble.NoTransfer;
                        return null;
                    }
                    _leg.Moon(exit, out mr, out mv);
                    if (!DirectSpeed(mr, mv, vInf, out w))
                    {
                        return null;
                    }
                    rough = Rough(w - mv, around, samples);
                    if (rough == null || !NextExit(rough, out exit))
                    {
                        return null;
                    }
                    double to = Conic.TimeToRadius(mr, w, _leg.PlanetMu, _leg.PlanetSphere);
                    transit = double.IsNaN(to) ? 0.0 : to;
                }
                return rough;
            }

            private EjectionPlan RoughTwo(double around, int passes, int samples, out Vec3 goal, out Vec3 vInf, out double capture)
            {
                double exit = around;
                double fall = FallTime(around);
                EjectionPlan rough = null;
                goal = new Vec3();
                vInf = new Vec3();
                capture = 0.0;
                for (int i = 0; i < passes; i++)
                {
                    Vec3 mr, mv, w;
                    double second;
                    if (!Excess(exit + fall, out vInf, out capture))
                    {
                        Trouble = EjectionTrouble.NoTransfer;
                        return null;
                    }
                    _leg.Moon(exit, out mr, out mv);
                    if (!FallSpeed(mr, mv, vInf, out w, out goal, out second))
                    {
                        return null;
                    }
                    rough = Rough(w - mv, around, samples);
                    if (rough == null || !NextExit(rough, out exit))
                    {
                        return null;
                    }
                }
                return rough;
            }

            // ---------------------------------------------------------------
            // По-настоящему
            // ---------------------------------------------------------------

            /// <summary>Один узел на витке у <paramref name="around"/>: импульс по v∞, наведение по коническим сечениям.</summary>
            private Trial TryOne(double around)
            {
                double ignored;
                EjectionPlan rough = RoughOne(around, FullPasses, FullSamples, out ignored);
                if (rough == null)
                {
                    return null;
                }

                double burn = rough.BurnTime;
                Vec3 r, v, pr, pv;
                _leg.Parking(burn, out r, out v);
                _leg.Planet(burn, out pr, out pv);
                Vec3 dv = rough.DeltaV;

                // Точка прицеливания зависит от скорости подлёта, а прикидка здесь дальше от
                // наведённого пути, чем с низкой орбиты планеты: двух проходов Refine бывает мало.
                // У Лейта → Евы после них промах был 0,2 км, а прицельное расстояние 1 118 км вместо
                // 1 300: перицентр ушёл бы в атмосферу. Пока не сойдётся - ещё.
                double miss = double.NaN;
                Vec3 reach = new Vec3(), speed = new Vec3();
                for (int pass = 0; pass < 3; pass++)
                {
                    miss = Aiming.Refine(_aim, burn, r, v, _arrival, Vec3.Cross(pr, pv), ref dv);
                    if (double.IsNaN(miss) || !Aiming.Arrive(_aim, burn, r, v + dv, _arrival, out reach, out speed))
                    {
                        return null;
                    }
                    double relative = (speed - _toSpeed).Length;
                    double b = _leg.ToPeriapsis * Math.Sqrt(1.0 + 2.0 * _leg.ToMu / (_leg.ToPeriapsis * relative * relative));
                    if (Math.Abs((reach - _toPosition).Length - b) <= Math.Max(Aiming.Tolerance, 0.05 * _leg.ToPeriapsis))
                    {
                        break;
                    }
                }

                double leave;
                Vec3 r2, v2;
                if (IntoMoon(r, v + dv) || !LeaveMoon(burn, r, v + dv, out leave, out r2, out v2))
                {
                    return null;
                }

                // 2026-12-03: путь одного узла не проверялся на саму планету. Тайло на наклонённой орбите
                // (к Илу под 60°, 120°, 170°, к Мохо под 90°) выходил с перицентром 143-508 км при радиусе
                // Джула 6 000 км: сквозь планету. Перицентр считается, только если аппарат к нему идёт:
                // после него путь уже ушёл от планеты. Такой план отбрасывается, остаётся вариант с двумя узлами.
                if (Vec3.Dot(r2, v2) < 0.0 && Conic.Periapsis(r2, v2, _leg.PlanetMu) < _leg.PlanetLow)
                {
                    return null;
                }
                double out2 = Conic.TimeToRadius(r2, v2, _leg.PlanetMu, _leg.PlanetSphere);
                var plan = new MoonDeparturePlan
                {
                    BurnTime = burn, DeltaV = dv, NodeDeltaV = Ejection.ToNode(r, v, dv), SphereExit = leave,
                    CaptureDv = WindowFinder.LowOrbitBurn((speed - _toSpeed).Length, _leg.ToMu, _leg.ToPeriapsis),
                    Arrival = _arrival, Miss = miss, Aimed = Aiming.Converged(_aim, miss),
                };
                return new Trial { Plan = plan, Position = r2, Velocity = v2, End = leave + (double.IsNaN(out2) ? 0.0 : out2) };
            }

            /// <summary>
            /// Путь после импульса идёт в сам спутник (2026-12-16). Проверки здесь не было: считалось, что импульс
            /// касательный. С орбиты Муны 217 км под 60-75° узел к Дюне разгонялся вниз на 965 м/с и уходил под
            /// поверхность на 30-47 км; «Выполнить манёвр» такой узел не исполнял (<see cref="SurfaceCheck"/>), а кнопка ставила.
            /// </summary>
            private bool IntoMoon(Vec3 r, Vec3 v)
            {
                double periapsis;
                return SurfaceCheck.Hits(r, v, _leg.MoonMu, _leg.MoonRadius, out periapsis);
            }

            /// <summary>Два узла на витке у <paramref name="around"/>: импульс к перицентру, разгон в нём - настоящим узлом с планеты.</summary>
            private Trial TryTwo(double around)
            {
                Vec3 goal, ignoredSpeed;
                double ignored;
                EjectionPlan rough = RoughTwo(around, FullPasses, FullSamples, out goal, out ignoredSpeed, out ignored);
                if (rough == null)
                {
                    return null;
                }

                double burn = rough.BurnTime;
                Vec3 r, v;
                _leg.Parking(burn, out r, out v);
                Vec3 dv = rough.DeltaV;
                if (!AimFall(burn, r, v, goal, ref dv))
                {
                    return null;
                }

                double leave;
                Vec3 r2, v2;
                if (IntoMoon(r, v + dv) || !LeaveMoon(burn, r, v + dv, out leave, out r2, out v2))
                {
                    return null;
                }
                double alpha = 2.0 / r2.Length - Vec3.Dot(v2, v2) / _leg.PlanetMu;
                if (alpha <= 0.0)
                {
                    return null;
                }
                double period = 2.0 * Math.PI / Math.Sqrt(_leg.PlanetMu * alpha * alpha * alpha);

                // Второй узел - тот же, что потом поставит кнопка: от вытянутой орбиты. Путь
                // проверяется здесь: узел переносить на другие витки нельзя, там снова спутник.
                double mu = _leg.PlanetMu;
                OrbitState ellipse = (double ut, out Vec3 p, out Vec3 q) => Conic.Propagate(r2, v2, mu, ut - leave, out p, out q);
                var legTwo = new EjectionLeg
                {
                    Parking = ellipse, ParkingPeriod = period,
                    FromMu = mu, FromSphere = _leg.PlanetSphere, From = _leg.Planet,
                    To = _leg.To, ToMu = _leg.ToMu, ToPeriapsis = _leg.ToPeriapsis, CenterMu = _leg.CenterMu,
                };
                EjectionTrouble trouble;
                EjectionPlan kick = Ejection.Aim(legTwo, leave + 0.5 * period, _arrival, leave, out trouble);
                if (kick == null)
                {
                    return null;
                }

                Vec3 rk, vk, reach, speed;
                ellipse(kick.BurnTime, out rk, out vk);
                if (!Aiming.Arrive(legTwo, kick.BurnTime, rk, vk + kick.DeltaV, _arrival, out reach, out speed))
                {
                    return null;
                }
                var plan = new MoonDeparturePlan
                {
                    TwoNodes = true,
                    BurnTime = burn, DeltaV = dv, NodeDeltaV = Ejection.ToNode(r, v, dv), SphereExit = leave,
                    SecondTime = kick.BurnTime, SecondDv = kick.DeltaV.Length, SecondAround = leave + 0.5 * period,
                    CaptureDv = WindowFinder.LowOrbitBurn((speed - _toSpeed).Length, _leg.ToMu, _leg.ToPeriapsis),
                    Arrival = _arrival, Miss = kick.Miss, Aimed = kick.Aimed,
                };
                return new Trial
                {
                    Plan = plan, Position = r2, Velocity = v2, End = kick.BurnTime,
                    OutPosition = rk, OutVelocity = vk + kick.DeltaV,
                };
            }

            /// <summary>Импульс с орбиты аппарата на витке у <paramref name="around"/> до скорости <paramref name="rel"/> на границе сферы спутника.</summary>
            private EjectionPlan Rough(Vec3 rel, double around, int samples)
            {
                double length = rel.Length;
                EjectionPlan plan = length > 0.0
                    ? Ejection.Plan(_leg.Parking, _leg.ParkingPeriod, _leg.MoonMu, rel / length * MoonInfinity(length), around, _earliest, samples, IntoMoon)
                    : null;
                if (plan == null)
                {
                    Trouble = EjectionTrouble.Plane;
                }
                return plan;
            }

            private bool NextExit(EjectionPlan plan, out double exit)
            {
                Vec3 r, v;
                _leg.Parking(plan.BurnTime, out r, out v);
                double delay = Conic.TimeToRadius(r, v + plan.DeltaV, _leg.MoonMu, _leg.MoonSphere);
                exit = plan.BurnTime + delay;
                return !double.IsNaN(delay);
            }

            /// <summary>Положение и скорость вокруг планеты на границе сферы спутника.</summary>
            private bool LeaveMoon(double burn, Vec3 r, Vec3 v, out double leave, out Vec3 position, out Vec3 velocity)
            {
                position = new Vec3();
                velocity = new Vec3();
                leave = double.NaN;
                double delay = Conic.TimeToRadius(r, v, _leg.MoonMu, _leg.MoonSphere);
                if (double.IsNaN(delay))
                {
                    return false;
                }
                Vec3 rx, vx, mr, mv;
                Conic.Propagate(r, v, _leg.MoonMu, delay, out rx, out vx);
                leave = burn + delay;
                _leg.Moon(leave, out mr, out mv);
                position = mr + rx;
                velocity = mv + vx;
                return true;
            }

            /// <summary>Перицентр точнее этой доли низкой орбиты: второй узел всё равно считается от настоящей орбиты.</summary>
            private const double FallPrecision = 0.01;

            /// <summary>Хуже этой доли - спуск не вышел.</summary>
            private const double FallLimit = 0.03;

            /// <summary>Импульс уточняется так, чтобы перицентр у планеты пришёлся в <paramref name="goal"/>: Ньютон по трём составляющим.</summary>
            private bool AimFall(double burn, Vec3 r, Vec3 v, Vec3 goal, ref Vec3 dv)
            {
                const double probe = 0.05;
                Vec3 miss;
                if (!FallGap(burn, r, v + dv, goal, out miss))
                {
                    return false;
                }
                double tolerance = FallPrecision * _leg.PlanetLow;
                for (int i = 0; i < 12 && miss.Length > tolerance; i++)
                {
                    Vec3 mx, my, mz, step;
                    if (!FallGap(burn, r, v + dv + new Vec3(probe, 0, 0), goal, out mx)
                        || !FallGap(burn, r, v + dv + new Vec3(0, probe, 0), goal, out my)
                        || !FallGap(burn, r, v + dv + new Vec3(0, 0, probe), goal, out mz)
                        || !Aiming.Solve((mx - miss) / probe, (my - miss) / probe, (mz - miss) / probe, miss * -1.0, out step))
                    {
                        break;
                    }
                    bool better = false;
                    for (int half = 0; half < 8 && !better; half++)
                    {
                        Vec3 trial;
                        if (FallGap(burn, r, v + dv + step, goal, out trial) && trial.Length < miss.Length)
                        {
                            dv = dv + step;
                            miss = trial;
                            better = true;
                        }
                        step = step * 0.5;
                    }
                    if (!better)
                    {
                        break;
                    }
                }
                return miss.Length <= FallLimit * _leg.PlanetLow;
            }

            /// <summary>Вектор перицентра после импульса минус нужный. Сторона по e-вектору: положение и величина вместе.</summary>
            private bool FallGap(double burn, Vec3 r, Vec3 v, Vec3 goal, out Vec3 gap)
            {
                gap = new Vec3();
                double leave;
                Vec3 position, velocity;
                if (!LeaveMoon(burn, r, v, out leave, out position, out velocity))
                {
                    return false;
                }
                double mu = _leg.PlanetMu;
                Vec3 h = Vec3.Cross(position, velocity);
                Vec3 ecc = Vec3.Cross(velocity, h) / mu - position / position.Length;
                double e = ecc.Length;
                if (e < 1e-9)
                {
                    return false;
                }
                gap = ecc / e * (Vec3.Dot(h, h) / mu / (1.0 + e)) - goal;
                return true;
            }
        }
    }
}
