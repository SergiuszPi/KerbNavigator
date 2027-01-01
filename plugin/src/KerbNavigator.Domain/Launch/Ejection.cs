using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>Положение и скорость на орбите в момент <paramref name="ut"/> - в одних осях для всех орбит.</summary>
    public delegate void OrbitState(double ut, out Vec3 position, out Vec3 velocity);

    /// <summary>Манёвр разгона: когда и какой импульс дать на орбите аппарата.</summary>
    public sealed class EjectionPlan
    {
        /// <summary>Момент импульса, секунды игрового времени.</summary>
        public double BurnTime;

        /// <summary>Импульс в осях орбиты, м/с.</summary>
        public Vec3 DeltaV;

        /// <summary>Тот же импульс в осях узла манёвра игры: наружу, нормаль, по ходу.</summary>
        public Vec3 NodeDeltaV;

        /// <summary>Наведение сошлось: по коническим сечениям аппарат приходит к цели.</summary>
        public bool Aimed;

        /// <summary>Промах мимо точки прицеливания по коническим сечениям, м.</summary>
        public double Miss;

        /// <summary>Насколько наведение изменило прикидку по v∞, м/с.</summary>
        public double Refinement;

        /// <summary>
        /// На сколько секунд узел позже ближайшего витка: путь с тех заходил в
        /// сферу влияния спутника <see cref="Avoided"/>. Ноль - не переносили.
        /// </summary>
        public double Shift;

        /// <summary>Спутник, из-за которого узел перенесён; <c>null</c> - не переносили.</summary>
        public string Avoided;

        /// <summary>
        /// Спутник, через сферу которого путь идёт и так: чистого витка не
        /// нашлось. <c>null</c> - путь чист.
        /// </summary>
        public string Crossed;

        /// <summary>Момент прибытия к цели, на который нацелен узел коррекции.</summary>
        public double Arrival;

        /// <summary>Ближайшее сближение с целью до коррекции, м.</summary>
        public double Closest;

        /// <summary>Торможение у цели на низкую орбиту, м/с - у вариантов «Исправить траекторию» (<see cref="Correction.Earliest"/>).</summary>
        public double Capture;
    }

    /// <summary>Спутник тела отлёта: путь до границы сферы влияния не должен заходить в его сферу.</summary>
    public sealed class Satellite
    {
        public string Id;

        /// <summary>Положение и скорость вокруг тела отлёта.</summary>
        public OrbitState Orbit;

        /// <summary>Радиус сферы влияния, м.</summary>
        public double Sphere;
    }

    /// <summary>Всё, что нужно узлу разгона, чтобы прицелиться по коническим сечениям.</summary>
    public sealed class EjectionLeg
    {
        /// <summary>
        /// Аппарат вокруг тела отлёта и период его орбиты. Для коррекции в пути
        /// (<see cref="Correction.Plan"/>) - его нынешняя траектория: вокруг тела
        /// отлёта, если он ещё в его сфере, иначе вокруг центра.
        /// </summary>
        public OrbitState Parking;
        public double ParkingPeriod;

        /// <summary>
        /// Тело отлёта: параметр, радиус сферы влияния, орбита вокруг центра.
        /// <see cref="From"/> - <c>null</c>: аппарат уже вокруг центра.
        /// </summary>
        public double FromMu;
        public double FromSphere;
        public OrbitState From;

        /// <summary>Цель вокруг того же центра, её параметр и перицентр, на который целимся.</summary>
        public OrbitState To;
        public double ToMu;
        public double ToPeriapsis;

        /// <summary>Параметр общего центра - светила или планеты.</summary>
        public double CenterMu;

        /// <summary>
        /// Нормаль плоскости, в которую класть точку прицела мимо цели (2027-01-01, <see cref="Maneuvers.Hohmann"/>):
        /// сторона пролёта выбирается под неё. Ноль - как прежде, в плоскости орбиты цели.
        /// </summary>
        public Vec3 Level;

        /// <summary>Спутники тела отлёта; <c>null</c> - нет.</summary>
        public Satellite[] Satellites;

        /// <summary>
        /// Аппарат вокруг спутника тела отлёта, а не вокруг него самого (2026-11-04,
        /// <see cref="Maneuvers.MoonDeparture"/>): параметр, радиус сферы и орбита спутника
        /// вокруг тела отлёта. Путь - на уровень длиннее. <see cref="Moon"/> - <c>null</c>: аппарат у тела отлёта.
        /// </summary>
        public double MoonMu;
        public double MoonSphere;
        public OrbitState Moon;
    }

    /// <summary>Почему узел не построился.</summary>
    public enum EjectionTrouble
    {
        None,

        /// <summary>Задача Ламберта не решилась: перелёта к этой дате нет.</summary>
        NoTransfer,

        /// <summary>С этой орбиты одним импульсом не выйти: направление далеко от её плоскости.</summary>
        Plane,
    }

    /// <summary>
    /// Разгон с настоящей орбиты аппарата в окно - для кнопки «Построить
    /// манёвр» (2026-10-26). Окно ищется по идеальной стартовой орбите 0°;
    /// узел же ставится на орбиту, где аппарат на самом деле.
    /// <para>
    /// Как у планировщиков окон: нужна скорость на бесконечности v∞ - её даёт
    /// задача Ламберта между планетами. Импульс даётся в перицентре
    /// гиперболы, и перицентр лежит на орбите аппарата. Асимптота гиперболы
    /// отстоит от перицентра на θ∞ = arccos(−1/e), e = 1 + r·v∞²/μ; поэтому
    /// точка импульса - та, где угол между направлением на аппарат и v∞ равен
    /// θ∞. Таких точек на витке две; берётся та, где импульс меньше, - она по
    /// ходу движения. Скорость в перицентре направлена поперёк радиуса к v∞,
    /// её величина √(v∞² + 2μ/r). При круговой орбите и направлении в её
    /// плоскости это тот же разгон, что <see cref="WindowFinder.LowOrbitBurn"/>,
    /// а вне плоскости - тот же, что <see cref="WindowFinder.EjectionBurn"/>.
    /// </para>
    /// <para>
    /// Это прикидка: сфера влияния в ней бесконечна. Узел кнопки строит
    /// <see cref="Aim"/> - уточняет её по коническим сечениям, как считает
    /// игра, и обходит спутники тела отлёта.
    /// </para>
    /// </summary>
    public static class Ejection
    {
        private const int Samples = 180;

        /// <summary>Сферу спутника путь обходит с запасом в четверть её радиуса.</summary>
        private const double Clearance = 1.25;

        /// <summary>Сколько витков пробовать, чтобы обойти спутники.</summary>
        private const int MaxTurns = 40;

        /// <summary>Точек на пути до границы сферы, по которым ищется сближение со спутником.</summary>
        private const int PathSamples = 400;

        /// <summary>
        /// Узел разгона, нацеленный по коническим сечениям (2026-10-27), - как
        /// его потом нарисует карта игры. Прикидка по v∞ (<see cref="Plan"/>)
        /// считает сферу влияния бесконечной; в игре же на её границе притяжение
        /// тела отлёта просто выключается, и аппарат уходит быстрее v∞ - у
        /// Кербина на 11 м/с при v∞ 3,7 км/с. За 70 лет пути к Плоцку это
        /// 84 млн км мимо при сфере Плоцка 0,6 млн. Поэтому прикидка
        /// уточняется Ньютоном по трём составляющим импульса: гипербола до
        /// границы сферы, оттуда перелёт вокруг центра до момента прибытия
        /// <paramref name="arrival"/>, промах - от точки прицеливания у цели.
        /// <para>
        /// Путь до границы сферы проверяется на спутники тела отлёта: заходит в
        /// сферу какого-то с запасом в четверть её радиуса - узел переносится на
        /// следующий виток, до 40 витков. С Кербина на Плоцк 27 октября путь
        /// проходил в 1 030 км над Муной, и пролёт менял скорость на 22 м/с.
        /// Чистого витка нет - узел ближайшего витка с пометкой
        /// <see cref="EjectionPlan.Crossed"/>.
        /// </para>
        /// <para>
        /// Прикидок две (2026-11-12, <see cref="Guess"/>): по v∞ и с границей сферы. С Муны к
        /// Минмусу Ньютон от первой не сходился - 510 м/с с промахом 26 тыс. км, а от второй
        /// сходится на 199.
        /// </para>
        /// </summary>
        public static EjectionPlan Aim(EjectionLeg leg, double departure, double arrival, double earliest,
            out EjectionTrouble trouble)
        {
            EjectionPlan first = Guess(leg, departure, arrival, earliest, out trouble);
            if (first == null)
            {
                return null;
            }
            string blocker = Crossing(leg, first);
            if (blocker == null)
            {
                return first;
            }

            for (int turn = 1; turn <= MaxTurns; turn++)
            {
                EjectionTrouble later;
                EjectionPlan plan = Guess(leg, first.BurnTime + turn * leg.ParkingPeriod, arrival, earliest, out later);
                if (plan == null)
                {
                    break;
                }
                if (Crossing(leg, plan) == null)
                {
                    plan.Shift = plan.BurnTime - first.BurnTime;
                    plan.Avoided = blocker;
                    return plan;
                }
            }
            first.Crossed = blocker;
            return first;
        }

        /// <summary>
        /// Скорость на бесконечности при отлёте: перелёт по Ламберту от тела
        /// отлёта в момент <paramref name="departure"/> к цели в момент
        /// <paramref name="arrival"/> вокруг центра с параметром <paramref name="mu"/>.
        /// </summary>
        public static bool ExcessVelocity(OrbitState from, OrbitState to, double mu,
            double departure, double arrival, out Vec3 vInf)
        {
            vInf = new Vec3();
            Vec3 r1, p1, r2, p2, v1, v2;
            from(departure, out r1, out p1);
            to(arrival, out r2, out p2);
            if (!Lambert.Solve(r1, r2, arrival - departure, mu, Vec3.Cross(r1, p1), out v1, out v2))
            {
                return false;
            }
            vInf = v1 - p1;
            return true;
        }

        /// <summary>
        /// Импульс с орбиты <paramref name="parking"/> (период
        /// <paramref name="period"/>, тело с параметром <paramref name="mu"/>)
        /// на гиперболу со скоростью на бесконечности <paramref name="vInf"/>.
        /// Виток - тот, что вокруг <paramref name="around"/>, но не раньше
        /// <paramref name="earliest"/>. <c>null</c> - с этой орбиты одним
        /// импульсом туда не выйти: направление слишком далеко от её плоскости.
        /// </summary>
        public static EjectionPlan Plan(OrbitState parking, double period, double mu, Vec3 vInf,
            double around, double earliest)
        {
            return Plan(parking, period, mu, vInf, around, earliest, Samples);
        }

        /// <summary>
        /// То же с <paramref name="samples"/> точками на витке: отлёт со спутника перебирает
        /// десятки витков (2026-11-04), и там хватает 36.
        /// </summary>
        public static EjectionPlan Plan(OrbitState parking, double period, double mu, Vec3 vInf,
            double around, double earliest, int samples)
        {
            return Plan(parking, period, mu, vInf, around, earliest, samples, double.PositiveInfinity, null);
        }

        /// <summary>
        /// То же, но импульс, после которого <paramref name="forbidden"/> (положение и новая скорость) говорит «нельзя»,
        /// не берётся (2026-12-16): из корней на витке выбирается самый дешёвый из оставшихся. Нужно отлёту со
        /// спутника: самый дешёвый корень бывает импульсом вниз, в сам спутник.
        /// </summary>
        public static EjectionPlan Plan(OrbitState parking, double period, double mu, Vec3 vInf,
            double around, double earliest, int samples, Func<Vec3, Vec3, bool> forbidden)
        {
            return Plan(parking, period, mu, vInf, around, earliest, samples, double.PositiveInfinity, forbidden);
        }

        /// <summary>
        /// То же, но <paramref name="vInf"/> - скорость не на бесконечности, а на границе сферы
        /// радиусом <paramref name="sphere"/> (2026-11-12, <see cref="Bounded"/>).
        /// Бесконечная сфера - прежний расчёт.
        /// </summary>
        private static EjectionPlan Plan(OrbitState parking, double period, double mu, Vec3 vInf,
            double around, double earliest, int samples, double sphere, Func<Vec3, Vec3, bool> forbidden)
        {
            double speed = vInf.Length;
            if (speed <= 0.0 || period <= 0.0 || mu <= 0.0)
            {
                return null;
            }
            Vec3 dir = vInf / speed;

            double start = Math.Max(earliest, around - 0.5 * period);
            double step = period / samples;

            EjectionPlan best = null;
            double bestCost = double.MaxValue;
            double prevT = start;
            double prevF = Mismatch(parking, mu, dir, speed, start, sphere);
            double closestT = start, closestF = Math.Abs(prevF);
            for (int k = 1; k <= samples; k++)
            {
                double t = start + k * step;
                double f = Mismatch(parking, mu, dir, speed, t, sphere);
                if (Math.Abs(f) < closestF)
                {
                    closestT = t;
                    closestF = Math.Abs(f);
                }
                if (Math.Sign(f) != Math.Sign(prevF))
                {
                    double root = Bisect(parking, mu, dir, speed, prevT, t, prevF, samples < Samples ? 24 : 50, sphere);
                    EjectionPlan plan = Burn(parking, mu, dir, speed, root, sphere);
                    double cost = plan.DeltaV.Length;
                    if (cost < bestCost && !Forbidden(parking, plan, forbidden))
                    {
                        bestCost = cost;
                        best = plan;
                    }
                }
                prevT = t;
                prevF = f;
            }
            // С границей сферы угол выхода бывает почти 180° (EdgeAngle), и направление чуть вне
            // плоскости орбиты его уже не достигает: с Муны к Минмусу нужно 172°. Это прикидка
            // для Ньютона, поэтому берётся точка, где расхождение меньше всего. С бесконечной
            // сферой - по-прежнему null: там это значит, что отлёт вне плоскости (EjectionTrouble.Plane).
            if (best == null && !double.IsInfinity(sphere))
            {
                double lo = closestT - step, hi = closestT + step;
                for (int i = 0; i < 40; i++)
                {
                    double a = lo + (hi - lo) / 3.0, b = hi - (hi - lo) / 3.0;
                    if (Math.Abs(Mismatch(parking, mu, dir, speed, a, sphere)) < Math.Abs(Mismatch(parking, mu, dir, speed, b, sphere)))
                    {
                        hi = b;
                    }
                    else
                    {
                        lo = a;
                    }
                }
                best = Burn(parking, mu, dir, speed, Math.Max(start, 0.5 * (lo + hi)), sphere);
            }
            return best;
        }

        private static bool Forbidden(OrbitState parking, EjectionPlan plan, Func<Vec3, Vec3, bool> forbidden)
        {
            if (forbidden == null)
            {
                return false;
            }
            Vec3 r, v;
            parking(plan.BurnTime, out r, out v);
            return forbidden(r, v + plan.DeltaV);
        }

        /// <summary>
        /// Импульс в осях узла манёвра игры. Так их строит сама игра
        /// (<c>PatchedConicSolver.CheckNextManeuver</c>): по ходу - вдоль
        /// скорости, нормаль - вдоль r × v, наружу -
        /// радиус без составляющей вдоль скорости. Проекции не зависят от того,
        /// правые оси или левые, если положение и скорость в одних осях.
        /// </summary>
        public static Vec3 ToNode(Vec3 position, Vec3 velocity, Vec3 deltaV)
        {
            Vec3 prograde = velocity / velocity.Length;
            Vec3 normal = Vec3.Cross(position, velocity);
            normal = normal / normal.Length;
            Vec3 radial = position - prograde * Vec3.Dot(position, prograde);
            radial = radial / radial.Length;
            return new Vec3(Vec3.Dot(deltaV, radial), Vec3.Dot(deltaV, normal), Vec3.Dot(deltaV, prograde));
        }

        /// <summary>
        /// Обратное к <see cref="ToNode"/>: импульс узла (наружу, нормаль, по ходу)
        /// - в осях положения и скорости. С положением и скоростью аппарата
        /// сейчас - направление узла относительно нынешней орбиты: им тянет
        /// долгий разгон (2026-10-30).
        /// </summary>
        public static Vec3 FromNode(Vec3 position, Vec3 velocity, Vec3 node)
        {
            Vec3 prograde = velocity / velocity.Length;
            Vec3 normal = Vec3.Cross(position, velocity);
            normal = normal / normal.Length;
            Vec3 radial = position - prograde * Vec3.Dot(position, prograde);
            radial = radial / radial.Length;
            return radial * node.X + normal * node.Y + prograde * node.Z;
        }

        /// <summary>
        /// Прикидка по v∞ на витке у <paramref name="around"/>: момент импульса
        /// трижды уточняется, потому что v∞ зависит от даты.
        /// </summary>
        private static EjectionPlan Rough(EjectionLeg leg, double around, double arrival, double earliest,
            out EjectionTrouble trouble)
        {
            trouble = EjectionTrouble.None;
            EjectionPlan plan = null;
            for (int i = 0; i < 3; i++)
            {
                Vec3 vInf;
                if (!ExcessVelocity(leg.From, leg.To, leg.CenterMu, around, arrival, out vInf))
                {
                    trouble = EjectionTrouble.NoTransfer;
                    return null;
                }
                plan = Plan(leg.Parking, leg.ParkingPeriod, leg.FromMu, vInf, around, earliest);
                if (plan == null)
                {
                    trouble = EjectionTrouble.Plane;
                    return null;
                }
                around = plan.BurnTime;
            }
            return plan;
        }

        /// <summary>
        /// Узел на витке у <paramref name="around"/>, уточнённый Ньютоном (<see cref="Refine"/>)
        /// от прикидки по v∞ (<see cref="Rough"/>), как прежде. Ньютон не сошёлся или ушёл от
        /// прикидки дальше 10 % - узел ищется ещё и перебором (<see cref="Search"/>), и берётся
        /// лучший (<see cref="Better"/>). <c>null</c> - нет даже прикидки по v∞, как прежде.
        /// </summary>
        private static EjectionPlan Guess(EjectionLeg leg, double around, double arrival, double earliest,
            out EjectionTrouble trouble)
        {
            EjectionPlan plan = Rough(leg, around, arrival, earliest, out trouble);
            if (plan == null)
            {
                return null;
            }
            double rough = plan.DeltaV.Length;
            Refine(leg, plan, arrival);
            if (plan.Aimed && plan.DeltaV.Length <= rough + Math.Max(20.0, 0.1 * rough))
            {
                return plan;
            }
            EjectionPlan found = Search(leg, around, arrival, earliest);
            return found != null ? Better(plan, found) : plan;
        }

        /// <summary>
        /// Перебор отлёта: столько витков в каждую сторону, но не дальше 30 % пути. До 2026-12-03 было 5 %: у Валла к Лейту
        /// путь 0,45 суток, виток 0,029, и 5 % давали ноль витков, а дешёвый путь лежал на 1-3 витка позже.
        /// </summary>
        private const int SearchTurns = 8;
        private const double SearchReach = 0.3;

        /// <summary>Перебор прибытия: ±30 % пути окна, 21 дата.</summary>
        private const double SearchSpan = 0.3;
        private const int SearchSteps = 10;

        /// <summary>Точек на витке у прикидок перебора: как у отлёта со спутника, там хватает 36.</summary>
        private const int SearchSamples = 36;

        /// <summary>
        /// Сколько самых дешёвых по прикидке пар уточнять Ньютоном; берётся самая дешёвая из сошедшихся. Раньше - три и первая
        /// сошедшаяся (2026-12-03): прикидка с границей сферы не знает настоящей цены, у Валла к Лейту первые три не сходились
        /// или давали 588 м/с, а восьмая - 280.
        /// </summary>
        private const int SearchRefined = 8;

        /// <summary>
        /// Перебор, когда Ньютон от прикидки по v∞ не справился (2026-11-12). С Муны к Минмусу
        /// узел выходил 510 м/с мимо на 26 тыс. км, с Джула к Илу - 8 394 м/с при окне 2 814
        /// (§9). Окно посчитано от центра тела отлёта, а у них выход из сферы долгий и далёкий:
        /// с Муны дешёвого пути на витке окна нет вовсе, он на пять витков раньше и прибывает
        /// позже. Поэтому перебираются витки отлёта и даты прибытия, у каждой пары - прикидка с
        /// границей сферы (<see cref="Bounded"/>, только Ламберт, без прослеживания пути: 357 пар
        /// у Муны - 0,3 с), и Ньютон уточняет восемь самых дешёвых, берётся самая дешёвая из сошедшихся. У Муны это
        /// 231 м/с через 21,8 ч, у Джула 2 802. <c>null</c> - не сошлась ни одна.
        /// </summary>
        private static EjectionPlan Search(EjectionLeg leg, double around, double arrival, double earliest)
        {
            if (leg.From == null || leg.Moon != null || !(leg.FromSphere > 0.0) || double.IsInfinity(leg.FromSphere)
                || !(leg.ParkingPeriod > 0.0))
            {
                return null;
            }
            double flight = arrival - around;
            if (flight <= 0.0)
            {
                return null;
            }

            int turns = (int)Math.Min(SearchTurns, Math.Floor(SearchReach * flight / leg.ParkingPeriod));
            var candidates = new List<KeyValuePair<double, EjectionPlan>>();
            for (int k = -turns; k <= turns; k++)
            {
                double departure = around + k * leg.ParkingPeriod;
                if (departure + 0.5 * leg.ParkingPeriod < earliest)
                {
                    continue;
                }
                for (int j = -SearchSteps; j <= SearchSteps; j++)
                {
                    double at = departure + flight * (1.0 + SearchSpan * j / SearchSteps);
                    EjectionPlan plan = Bounded(leg, departure, at, earliest, SearchSamples);
                    if (plan != null)
                    {
                        candidates.Add(new KeyValuePair<double, EjectionPlan>(at, plan));
                    }
                }
            }
            candidates.Sort((a, b) => a.Value.DeltaV.Length.CompareTo(b.Value.DeltaV.Length));
            EjectionPlan bestPlan = null;
            for (int i = 0; i < Math.Min(SearchRefined, candidates.Count); i++)
            {
                EjectionPlan plan = candidates[i].Value;
                // Ньютон не дошёл до границы сферы - промах неизвестен, и такой узел хуже любого.
                plan.Miss = double.MaxValue;
                Refine(leg, plan, candidates[i].Key);
                if (plan.Aimed && (bestPlan == null || plan.DeltaV.Length < bestPlan.DeltaV.Length))
                {
                    bestPlan = plan;
                }
            }
            return bestPlan;
        }

        /// <summary>
        /// Сошедшийся узел лучше несошедшегося. Из сошедшихся второй берётся, только если
        /// дешевле больше чем на 1 м/с: у планет обе прикидки сходятся к одному пути, и
        /// узлы, выверенные раньше, не должны меняться от погрешности Ньютона. Не сошёлся
        /// ни один - тот, что ближе.
        /// </summary>
        private static EjectionPlan Better(EjectionPlan plan, EjectionPlan other)
        {
            if (other.Aimed != plan.Aimed)
            {
                return other.Aimed ? other : plan;
            }
            if (plan.Aimed)
            {
                return other.DeltaV.Length < plan.DeltaV.Length - 1.0 ? other : plan;
            }
            return other.Miss < plan.Miss ? other : plan;
        }

        /// <summary>
        /// Прикидка с границей сферы тела отлёта (2026-11-12) для перебора <see cref="Search"/>.
        /// <see cref="Rough"/> берёт v∞ перелёта от центра тела и считает сферу бесконечной. У
        /// Кербина это 11 м/с при v∞ 3,7 км/с, а у Муны сфера - пятая часть её орбиты: к Минмусу
        /// нужна v∞ 142 м/с, с границы же аппарат уходит со скоростью √(142² + 2μ/R) = 272.
        /// Здесь перелёт по Ламберту считается от точки выхода из сферы в момент выхода, и
        /// скорость нужна именно там (<see cref="EdgeAngle"/>): к Минмусу это эллипс с апоцентром
        /// за границей, в лучшем случае 199 м/с. Точка и момент выхода уточняются по пути самого
        /// импульса, четыре прохода. Направление выхода тогда почти против перицентра, и выйти
        /// туда импульсом по ходу можно, только если оно не дальше 8° от плоскости орбиты: на
        /// датах окна это не так, и прикидка выходит 940 м/с по нормали - дешёвые даты ищет
        /// перебор. <c>null</c> - прикидки нет или сфера не задана.
        /// </summary>
        private static EjectionPlan Bounded(EjectionLeg leg, double around, double arrival, double earliest, int samples)
        {
            if (leg.From == null || leg.Moon != null || !(leg.FromSphere > 0.0) || double.IsInfinity(leg.FromSphere))
            {
                return null;
            }

            double exitTime = around;
            var offset = new Vec3();
            EjectionPlan plan = null;
            for (int i = 0; i < 4; i++)
            {
                if (exitTime >= arrival)
                {
                    return null;
                }
                Vec3 body, bodySpeed, target, targetSpeed, v1, v2;
                leg.From(exitTime, out body, out bodySpeed);
                leg.To(arrival, out target, out targetSpeed);
                if (!Lambert.Solve(body + offset, target, arrival - exitTime, leg.CenterMu,
                    Vec3.Cross(body, bodySpeed), out v1, out v2))
                {
                    return null;
                }
                plan = Plan(leg.Parking, leg.ParkingPeriod, leg.FromMu, v1 - bodySpeed, around, earliest,
                    samples, leg.FromSphere, null);
                if (plan == null)
                {
                    return null;
                }

                Vec3 r, v, rx, vx;
                leg.Parking(plan.BurnTime, out r, out v);
                double toEdge = Conic.TimeToRadius(r, v + plan.DeltaV, leg.FromMu, leg.FromSphere);
                if (double.IsNaN(toEdge))
                {
                    return null;
                }
                Conic.Propagate(r, v + plan.DeltaV, leg.FromMu, toEdge, out rx, out vx);
                offset = rx;
                exitTime = plan.BurnTime + toEdge;
                around = plan.BurnTime;
            }
            return plan;
        }

        /// <summary>
        /// Прикидка уточняется по коническим сечениям (<see cref="Aiming.Refine"/>);
        /// сторона облёта у цели - по r × v тела отлёта.
        /// </summary>
        private static void Refine(EjectionLeg leg, EjectionPlan plan, double arrival)
        {
            Vec3 r, v, from, fromSpeed;
            leg.Parking(plan.BurnTime, out r, out v);
            leg.From(plan.BurnTime, out from, out fromSpeed);

            plan.Arrival = arrival;
            Vec3 dv = plan.DeltaV;
            double miss = Aiming.Refine(leg, plan.BurnTime, r, v, arrival, Vec3.Cross(from, fromSpeed), ref dv);
            if (double.IsNaN(miss))
            {
                return;
            }
            plan.Refinement = (dv - plan.DeltaV).Length;
            plan.Miss = miss;
            plan.Aimed = Aiming.Converged(leg, miss);
            plan.DeltaV = dv;
            plan.NodeDeltaV = ToNode(r, v, dv);
        }

        /// <summary>
        /// Спутник, в сферу которого с запасом заходит путь от импульса до
        /// границы сферы тела отлёта; <c>null</c> - путь чист. Сближение ищется
        /// по 400 точкам пути и уточняется золотым сечением; притяжение самого
        /// спутника не учитывается - важно лишь, заходит ли путь в его сферу.
        /// </summary>
        private static string Crossing(EjectionLeg leg, EjectionPlan plan)
        {
            if (leg.Satellites == null || leg.Satellites.Length == 0)
            {
                return null;
            }
            Vec3 r, v;
            leg.Parking(plan.BurnTime, out r, out v);
            v = v + plan.DeltaV;
            double exit = Conic.TimeToRadius(r, v, leg.FromMu, leg.FromSphere);
            if (double.IsNaN(exit) || exit <= 0.0)
            {
                return null;
            }
            return Crossing(leg.Satellites, r, v, leg.FromMu, plan.BurnTime, exit);
        }

        /// <summary>
        /// Спутник, в сферу которого с запасом заходит путь <paramref name="length"/>
        /// секунд от момента <paramref name="start"/>; <c>null</c> - путь чист.
        /// Общее с гомановским переходом к цели и возвратом с луны.
        /// </summary>
        internal static string Crossing(Satellite[] satellites, Vec3 r, Vec3 v, double mu, double start, double length)
        {
            double step = length / PathSamples;
            foreach (Satellite satellite in satellites)
            {
                double best = double.MaxValue;
                double bestT = 0.0;
                for (int k = 0; k <= PathSamples; k++)
                {
                    double d = Distance(mu, r, v, start, k * step, satellite);
                    if (d < best)
                    {
                        best = d;
                        bestT = k * step;
                    }
                }
                double lo = Math.Max(0.0, bestT - step);
                double hi = Math.Min(length, bestT + step);
                for (int i = 0; i < 40; i++)
                {
                    double t1 = lo + 0.382 * (hi - lo);
                    double t2 = lo + 0.618 * (hi - lo);
                    if (Distance(mu, r, v, start, t1, satellite) < Distance(mu, r, v, start, t2, satellite))
                    {
                        hi = t2;
                    }
                    else
                    {
                        lo = t1;
                    }
                }
                best = Math.Min(best, Distance(mu, r, v, start, 0.5 * (lo + hi), satellite));
                if (best < Clearance * satellite.Sphere)
                {
                    return satellite.Id;
                }
            }
            return null;
        }

        private static double Distance(double mu, Vec3 r, Vec3 v, double start, double t, Satellite satellite)
        {
            Vec3 position, velocity, moon, moonSpeed;
            Conic.Propagate(r, v, mu, t, out position, out velocity);
            satellite.Orbit(start + t, out moon, out moonSpeed);
            return (position - moon).Length;
        }

        /// <summary>Насколько угол между аппаратом и v∞ расходится с θ∞: ноль - точка импульса.</summary>
        private static double Mismatch(OrbitState parking, double mu, Vec3 dir, double speed, double t, double sphere)
        {
            Vec3 r, v;
            parking(t, out r, out v);
            double radius = r.Length;
            double angle = Math.Acos(Clamp(Vec3.Dot(r / radius, dir)));
            // Угол между векторами не больше 180°, а угол выхода бывает больше (EdgeAngle):
            // ему соответствует 360° минус он, с другой стороны от перицентра.
            double edge = EdgeAngle(radius, speed, mu, sphere);
            return angle - (edge > Math.PI ? 2.0 * Math.PI - edge : edge);
        }

        private static double Bisect(OrbitState parking, double mu, Vec3 dir, double speed,
            double lo, double hi, double fLo, int steps, double sphere)
        {
            for (int i = 0; i < steps; i++)
            {
                double mid = 0.5 * (lo + hi);
                double fMid = Mismatch(parking, mu, dir, speed, mid, sphere);
                if (Math.Sign(fMid) == Math.Sign(fLo))
                {
                    lo = mid;
                    fLo = fMid;
                }
                else
                {
                    hi = mid;
                }
            }
            return 0.5 * (lo + hi);
        }

        private static EjectionPlan Burn(OrbitState parking, double mu, Vec3 dir, double speed, double t, double sphere)
        {
            Vec3 r, v;
            parking(t, out r, out v);
            double radius = r.Length;
            Vec3 up = r / radius;
            double theta = EdgeAngle(radius, speed, mu, sphere);

            // Асимптота - под θ∞ к перицентру в плоскости гиперболы:
            // dir = cos θ∞ · up + sin θ∞ · along, отсюда направление скорости.
            // Угол больше 180° - синус отрицательный, и along уходит на свою сторону сам.
            Vec3 along = (dir - up * Math.Cos(theta)) / Math.Sin(theta);
            along = along - up * Vec3.Dot(along, up);
            along = along / along.Length;

            Vec3 deltaV = along * PeriapsisSpeed(radius, speed, mu, sphere) - v;
            return new EjectionPlan { BurnTime = t, DeltaV = deltaV, NodeDeltaV = ToNode(r, v, deltaV) };
        }

        private static double AsymptoteAngle(double radius, double speed, double mu)
        {
            double e = 1.0 + radius * speed * speed / mu;
            return Math.Acos(-1.0 / e);
        }

        /// <summary>
        /// Угол от перицентра на радиусе <paramref name="radius"/> до направления скорости там,
        /// где путь пересекает границу сферы <paramref name="sphere"/> со скоростью
        /// <paramref name="speed"/>. Сфера бесконечна - угол асимптоты θ∞ = arccos(−1/e), как
        /// было до 2026-11-12. Иначе - истинная аномалия ν точки выхода плюс 90° минус угол
        /// траектории к горизонту там, tg γ = e·sin ν / (1 + e·cos ν). Угол бывает больше 180°:
        /// с Муны к Минмусу выход - эллипсом недалеко от апоцентра, ν = 159°, γ = 61°, угол 188°.
        /// </summary>
        private static double EdgeAngle(double radius, double speed, double mu, double sphere)
        {
            if (double.IsInfinity(sphere))
            {
                return AsymptoteAngle(radius, speed, mu);
            }
            double h = radius * PeriapsisSpeed(radius, speed, mu, sphere);
            double p = h * h / mu;
            double energy = 0.5 * speed * speed - mu / sphere;
            double e = Math.Sqrt(Math.Max(0.0, 1.0 + 2.0 * energy * h * h / (mu * mu)));
            if (e < 1e-9)
            {
                // Круговая орбита до границы не доходит; угол скорости к радиусу - прямой.
                return 0.5 * Math.PI;
            }
            double nu = Math.Acos(Clamp((p / sphere - 1.0) / e));
            double gamma = Math.Atan2(e * Math.Sin(nu), 1.0 + e * Math.Cos(nu));
            return nu + 0.5 * Math.PI - gamma;
        }

        /// <summary>Скорость в перицентре: на границе сферы она станет <paramref name="speed"/>; бесконечная сфера - v∞.</summary>
        private static double PeriapsisSpeed(double radius, double speed, double mu, double sphere)
        {
            double edge = double.IsInfinity(sphere) ? 0.0 : 2.0 * mu / sphere;
            return Math.Sqrt(Math.Max(0.0, speed * speed + 2.0 * mu / radius - edge));
        }

        private static double Clamp(double x)
        {
            return Math.Max(-1.0, Math.Min(1.0, x));
        }
    }
}
