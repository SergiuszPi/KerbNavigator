using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Как быть с плоскостью орбиты перед сходом в точку - <see cref="LandingPlane.Choose"/>.</summary>
    public enum PlaneWay
    {
        /// <summary>Сход не нашёлся ни сразу, ни с поворотом: путь не доходит до площадки или тяги мало.</summary>
        NoPlan,

        /// <summary>Плоскость подходит: сход на ближайшем витке, бок доберёт сам.</summary>
        Direct,

        /// <summary>Точка сама подойдёт к плоскости: сход на витке позже, без узла поворота.</summary>
        Wait,

        /// <summary>Узел поворота плоскости, за ним - обычный сход.</summary>
        Turn,

        /// <summary>Поворот не по карману.</summary>
        TooDear,
    }

    /// <summary>Что решил <see cref="LandingPlane.Choose"/>.</summary>
    public struct PlaneChoice
    {
        public PlaneWay Way;

        /// <summary>Сход; у <see cref="PlaneWay.Turn"/> - прикидка на орбите после поворота: узел исполнят, и сход считается заново.</summary>
        public DeorbitPlan Deorbit;

        /// <summary>Узел поворота: когда, секунды игрового времени.</summary>
        public double Time;

        /// <summary>Импульс узла поворота в осях орбиты, м/с.</summary>
        public Vec3 DeltaV;

        /// <summary>На сколько поворачивается плоскость, °.</summary>
        public double Angle;

        /// <summary>Цена поворота, м/с; у <see cref="PlaneWay.TooDear"/> - самого дешёвого в пределах ожидания.</summary>
        public double Cost;

        /// <summary>Сход после поворота искать не раньше этого момента: так он придёт на тот виток, на который нацелена плоскость.</summary>
        public double From;

        /// <summary>Сколько сберегает ожидание: цена поворота на ближайшем витке, м/с.</summary>
        public double Saved;

        /// <summary>Сход и торможение с запасом, без поворота, м/с: считается, когда плоскость не подошла.</summary>
        public double Landing;

        /// <summary>Широта точки по модулю, °.</summary>
        public double Latitude;

        /// <summary>Наибольшая широта, до которой доходит орбита, °: наклонение, у обратной - 180° минус оно.</summary>
        public double Reach;

        /// <summary>Когда точка в следующий раз в плоскости орбиты; <c>NaN</c> - никогда: широта больше наклонения.</summary>
        public double NextPass;

        /// <summary>Почему плана нет, для журнала (2026-12-05: Мохо, 238 т, 24 двигателя - «сход не нашёлся и с поворотом», а журнал молчал о причине).</summary>
        public string Why;

        /// <summary>Сколько вариантов поворота и ожидания предложено, сколько проверено и сколько Δv остаётся на них после схода и торможения, м/с.</summary>
        public int Options;
        public int Tried;
        public double Spare;

        /// <summary>Путь после схода без поворота: садится ли, дуга до остановки, рад, Δv схода и торможения, м/с.</summary>
        public bool PathLands;
        public double PathArc;
        public double PathRetro;
        public double PathBrake;
    }

    /// <summary>Узел <see cref="LandingPlane.TurnOver"/>: поворот плоскости над точку.</summary>
    public struct OverPoint
    {
        public bool Found;

        /// <summary>Когда узел, секунды игрового времени.</summary>
        public double Time;

        /// <summary>Импульс в осях орбиты, м/с.</summary>
        public Vec3 DeltaV;

        /// <summary>На сколько поворачивается плоскость, °.</summary>
        public double Angle;

        /// <summary>Когда аппарат пройдёт над точкой.</summary>
        public double Pass;
    }

    /// <summary>
    /// Плоскость орбиты перед посадкой в точку (2026-11-03, автор: «автопилот посадки должен сам
    /// выровнять плоскость с целью»; Минмус, наклонение 9,7°, точка на широте −34,4° - сход не
    /// находился, и совет был подвернуть плоскость вручную). Сход поворачивает плоскость и сам,
    /// боковой частью импульса (<see cref="PointLanding.Deorbit"/>), но недалеко - дальше
    /// <see cref="Choose"/> выбирает между узлом поворота и ожиданием. Оси - как у
    /// <see cref="PointLanding"/>. Считает без воздуха: только для тел без атмосферы.
    /// <list type="number">
    /// <item>Порог (<see cref="SideShare"/>). Бок ничего не вычитает из скорости схода, а прибавляет
    /// к ней, и перицентр всплывает. Муна, 30 км: бок 0,134·v - перицентр −13 км вместо −20,
    /// промах 7 м; 0,178·v - −8 км, и секущие схода уже не сходятся, промах 388 м; 0,229·v - путь
    /// только касается поверхности. У Минмуса те же доли. Половина
    /// <see cref="PointLanding.MaxSide"/> - перицентр на полпути к поверхности, −0,058 R вместо −0,1 R, путь у неё под 5,1°
    /// вместо 6,9°, а точка в стороне примерно на 9°. До порога узел не нужен и не выгоден: импульсы
    /// складываются векторно - 87 м/с против 118 у поворота и схода по отдельности.</item>
    /// <item>Плоскость к приходу. Тело вращается: новая плоскость - через нынешний радиус и точку там,
    /// где она будет в момент остановки; приход зависит от плоскости, поэтому итерациями: у Минмуса
    /// точка уходит за виток на 30°. Поворот вокруг радиуса не меняет форму орбиты и стоит
    /// 2·v·sin(Δ/2), где v - горизонтальная скорость, tg Δ = tg β / sin φ, β - насколько точка в
    /// стороне к приходу, φ - сколько до неё лететь. Дешевле всего, Δ = β, при φ = 90° и 270°: за
    /// четверть витка до точки и за три четверти. За четверть обычно уже поздно: сход сам начинается
    /// примерно за 95°, и на него нужен следующий виток.</item>
    /// <item>Выбор. Перебираются моменты поворота в пределах ожидания и сходы на витках без поворота;
    /// побеждает наименьшая сумма «топливо + <see cref="HourPrice"/> за час до посадки». Предел -
    /// <see cref="MaxWait"/>. Таблица по телам - DEVELOPMENT.md, §6.</item>
    /// <item>Поворот не по карману - ищется другой вариант, нет его - <see cref="PlaneWay.TooDear"/>:
    /// отказ с ценой, а не сход, на котором кончится топливо.</item>
    /// </list>
    /// </summary>
    public static class LandingPlane
    {
        /// <summary>Сход без узла поворота: бок не больше этой доли скорости.</summary>
        public const double SideShare = 0.5 * PointLanding.MaxSide;

        /// <summary>Промах плана меньше - годится, м: его погасит поправка после схода, 500 м у Муны - сотые м/с.</summary>
        public const double LooseMiss = 500.0;

        /// <summary>
        /// Час ожидания стоит столько м/с. Точка идёт к плоскости не быстрее угловой скорости тела, и
        /// час экономит самое большее: Илу 661 м/с, Дрес 240, Тайло 226, Валл 172, Айк 121, Муна 87,
        /// Минмус 83, Гилли 15, Мохо 15, Боп 7, Пол 3. Так быстрые тела ждут, а Боп и Пол не ждут
        /// никогда: у них и поворот дешёв. Час игры при ускорении ×100 - 36 с у экрана.
        /// </summary>
        public const double HourPrice = 10.0;

        /// <summary>
        /// Ждать - не дольше, с. Сутки покрывают полоборота, от прохода до прохода, у всех, кому ждать
        /// выгодно: Муна 19 ч, Валл 15, Айк 9, Минмус 6, Дрес 5, Илу 3. Дальше - только Тайло, 29 ч,
        /// и медленные: Боп 76, Пол 125, Мохо 168. При ×100 сутки - 14 минут у экрана.
        /// </summary>
        public const double MaxWait = 24.0 * 3600.0;

        /// <summary>От конца узла поворота до схода - столько секунд сверх времени на разворот: опоздать дороже, чем подождать.</summary>
        private const double Margin = 60.0;

        /// <summary>Поворот дешевле - не поворот, м/с: это сход на витке позже, бок его доберёт.</summary>
        private const double MinTurn = 1.0;

        /// <summary>Точек на виток в поиске момента поворота.</summary>
        private const int PerOrbit = 36;

        /// <summary>Шагов уточнения прихода: за виток тело поворачивается мало, и каждый шаг сокращает ошибку в десятки раз.</summary>
        private const int Refine = 4;

        /// <summary>Сколько вариантов каждого рода проверять полным расчётом схода.</summary>
        private const int MaxTries = 4;

        /// <summary>Поиск момента схода - с этой доли витка до прикидки: так корень внутри витка, который он смотрит.</summary>
        private const double Ahead = 0.125;

        /// <summary>Запас торможения: рельеф и ошибки ориентации съедают своё.</summary>
        private const double BrakeSpare = 1.1;

        /// <summary>Плавный спуск с запаса над площадкой - столько секунд тяги против тяжести.</summary>
        private const double FinalTime = 30.0;

        private const double Hour = 3600.0;

        /// <summary>
        /// Что делать перед сходом в точку: орбита и цель - как у <see cref="PointLanding.Deorbit"/>,
        /// <paramref name="reference"/> - это и «сейчас», от него считается ожидание. Сначала сход на
        /// ближайшем витке: годится (<see cref="Fits"/>) - всё как раньше.
        /// </summary>
        /// <param name="earliest">Первый узел - не раньше этого момента.</param>
        /// <param name="lead">Сколько секунд исполнителю от конца одного узла до другого.</param>
        /// <param name="budget">Всего Δv у аппарата, м/с; не знаем - бесконечность.</param>
        public static PlaneChoice Choose(OrbitShape orbit, double earliest, double lead, double reference, Vec3 axis,
            double rate, double radius, Lander lander, double ground, Vec3 target, double periapsis, double budget)
        {
            Vec3 t = target / target.Length;
            var site = new Site
            {
                Reference = reference,
                Axis = axis,
                Rate = rate,
                Radius = radius,
                Lander = lander,
                Ground = ground,
                Target = t,
                Periapsis = periapsis,
                Lead = lead,
            };
            double inclination = orbit.Inclination(axis);
            var choice = new PlaneChoice
            {
                Way = PlaneWay.NoPlan,
                Why = "орбита не замкнута",
                Latitude = Math.Abs(Math.Asin(Math.Max(-1.0, Math.Min(1.0, Vec3.Dot(t, axis))))) * 180.0 / Math.PI,
                Reach = Math.Min(inclination, 180.0 - inclination),
                NextPass = NextPass(orbit.Normal, axis, rate, t, reference, earliest),
            };
            if (!orbit.Closed)
            {
                return choice;
            }

            DeorbitPlan direct = site.Deorbit(orbit, earliest);
            if (Fits(direct, orbit))
            {
                choice.Way = PlaneWay.Direct;
                choice.Deorbit = direct;
                // Цена торможения и посадки нужна окну до запуска (2026-12-05, «Рассчитать»): сход и всё после него.
                Path onward = Measure(orbit, earliest, site);
                if (onward.Lands)
                {
                    choice.Landing = onward.Retro + BrakeSpare * onward.Brake + FinalTime * orbit.Mu / (radius * radius);
                    choice.PathRetro = onward.Retro;
                    choice.PathBrake = onward.Brake;
                    choice.PathLands = true;
                }
                return choice;
            }

            // Орбита задевает площадку: витков впереди нет.
            if (orbit.Periapsis < radius + ground)
            {
                choice.Why = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "перицентр {0:0} м ниже площадки {1:0} м", orbit.Periapsis - radius, ground);
                return choice;
            }
            Path path = Measure(orbit, earliest, site);
            choice.PathLands = path.Lands;
            choice.PathArc = path.Arc;
            choice.PathRetro = path.Retro;
            choice.PathBrake = path.Brake;
            if (!path.Lands)
            {
                choice.Why = "путь после схода не садится (Measure)";
                return choice;
            }
            choice.Landing = path.Retro + BrakeSpare * path.Brake + FinalTime * orbit.Mu / (radius * radius);
            double spare = budget - choice.Landing;
            choice.Spare = spare;

            List<Option> options = Options(orbit, earliest, path, site);
            choice.Options = options.Count;
            choice.Why = options.Count == 0 ? "вариантов поворота и ожидания нет" : "ни один вариант не прошёл проверку";
            double cheapest = double.PositiveInfinity;
            double soon = double.PositiveInfinity;
            foreach (Option option in options)
            {
                cheapest = Math.Min(cheapest, option.Fuel);
                if (option.Turn && option.Time <= earliest + orbit.Period)
                {
                    soon = Math.Min(soon, option.Fuel);
                }
            }
            options.Sort((a, b) => a.Price.CompareTo(b.Price));

            int turns = 0;
            int waits = 0;
            bool affordable = false;
            PlaneChoice best = choice;
            double bestPrice = double.PositiveInfinity;
            foreach (Option option in options)
            {
                if (option.Fuel > spare)
                {
                    continue;
                }
                affordable = true;
                choice.Tried++;
                if (option.Price >= bestPrice)
                {
                    break;
                }
                // Поровну: прикидка бока у сходов позже бывает оптимистична, и они не должны съесть все попытки.
                if ((option.Turn ? turns++ : waits++) >= MaxTries)
                {
                    continue;
                }
                PlaneChoice result = choice;
                double fuel, arrive;
                if (!(option.Turn
                        ? VerifyTurn(orbit, option, path, site, ref result, out fuel, out arrive)
                        : VerifyWait(orbit, option, earliest, path, site, ref result, out fuel, out arrive))
                    || fuel > spare)
                {
                    continue;
                }
                double price = fuel + HourPrice * (arrive - reference) / Hour;
                if (price < bestPrice)
                {
                    bestPrice = price;
                    best = result;
                    best.Saved = result.Way == PlaneWay.Wait && !double.IsPositiveInfinity(soon) ? soon : 0.0;
                }
            }
            if (!double.IsPositiveInfinity(bestPrice))
            {
                return best;
            }
            if (!affordable && !double.IsPositiveInfinity(cheapest))
            {
                choice.Way = PlaneWay.TooDear;
                choice.Cost = cheapest;
                choice.Why = "поворот не по карману";
            }
            return choice;
        }

        /// <summary>Пролёт после узла - не раньше этой доли витка: успеть сбросить ступень и начать сход (он примерно за 95°).</summary>
        private const double OverLead = 0.6;

        /// <summary>Точек на виток в поиске узла «над целью».</summary>
        private const int OverSamples = 72;

        /// <summary>
        /// Поворот плоскости так, чтобы орбита прошла над точкой на поверхности, - без схода (2026-12-10, автор:
        /// «хочу изменить наклонение и сбросить ступень», садится потом посадочная). Тело вращается: плоскость -
        /// через точку там, где та будет при пролёте. <paramref name="cheapest"/> ложь - первый по времени из
        /// дешёвых моментов. Орбита не замкнута или точка всюду на радиусе - <c>false</c>. Орбита уже проходит над
        /// точкой - импульс меньше 1 м/с.
        /// </summary>
        /// <param name="target">Направление на точку в момент <paramref name="reference"/>, оси орбиты.</param>
        public static bool TurnOver(OrbitShape orbit, double earliest, Vec3 axis, double rate, Vec3 target,
            double reference, bool cheapest, out OverPoint plan)
        {
            plan = new OverPoint();
            if (!orbit.Closed)
            {
                return false;
            }
            double step = orbit.Period / OverSamples;
            var samples = new OverPoint[OverSamples * 3 / 2 + 1];
            double low = double.PositiveInfinity;
            int at = -1;
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = OverAt(orbit, earliest + i * step, axis, rate, target, reference);
                if (i <= OverSamples && samples[i].DeltaV.Length < low && samples[i].Found)
                {
                    low = samples[i].DeltaV.Length;
                    at = i;
                }
            }
            if (at < 0)
            {
                return false;
            }
            if (!cheapest)
            {
                for (int i = 1; i < samples.Length - 1; i++)
                {
                    double cost = samples[i].DeltaV.Length;
                    if (samples[i].Found && cost <= samples[i - 1].DeltaV.Length && cost <= samples[i + 1].DeltaV.Length
                        && cost <= 1.2 * low + MinTurn)
                    {
                        at = i;
                        break;
                    }
                }
            }
            plan = samples[at];
            for (int k = -9; k <= 9; k++)
            {
                double time = samples[at].Time + k * step / 10.0;
                OverPoint fine = OverAt(orbit, time, axis, rate, target, reference);
                if (time >= earliest && fine.Found && fine.DeltaV.Length < plan.DeltaV.Length)
                {
                    plan = fine;
                }
            }
            return true;
        }

        private static OverPoint OverAt(OrbitShape orbit, double time, Vec3 axis, double rate, Vec3 target, double reference)
        {
            var plan = new OverPoint { Time = time };
            Vec3 r, v;
            orbit.StateAt(time, out r, out v);
            double anomaly = orbit.AnomalyOf(r);
            double pass = time + orbit.Period;
            Vec3 dv;
            double angle, arc;
            for (int i = 0; i < Refine; i++)
            {
                if (!Turned(r, v, PointLanding.Rotate(target, axis, rate * (pass - reference)), out dv, out angle, out arc))
                {
                    return plan;
                }
                double next = orbit.NextAnomaly(anomaly + arc, time);
                pass = next - time < OverLead * orbit.Period ? next + orbit.Period : next;
            }
            if (Turned(r, v, PointLanding.Rotate(target, axis, rate * (pass - reference)), out dv, out angle, out arc))
            {
                plan.Found = true;
                plan.DeltaV = dv;
                plan.Angle = angle * 180.0 / Math.PI;
                plan.Pass = pass;
            }
            return plan;
        }

        /// <summary>
        /// План схода годится без отдельного узла: нашёлся, а бок не выводит путь из крутого
        /// (<see cref="SideShare"/>). Промах чуть больше допуска схода - не беда: у секущих бока на
        /// пологом пути не хватает трёх проходов, а поправка после схода его погасит (<see cref="LooseMiss"/>).
        /// </summary>
        public static bool Fits(DeorbitPlan plan, OrbitShape orbit)
        {
            if (plan.DeltaV.Length <= 0.0 || (!plan.Found && plan.Miss >= LooseMiss))
            {
                return false;
            }
            Vec3 r, v;
            orbit.StateAt(plan.Time, out r, out v);
            return Math.Abs(plan.Normal) <= SideShare * v.Length;
        }

        /// <summary>
        /// Когда точка в следующий раз в плоскости орбиты. Точка идёт по кругу широты: её
        /// произведение с нормалью A + B·cos x + C·sin x, x - угол поворота тела, и ноль есть,
        /// только если |A| ≤ √(B² + C²): иначе широта больше наклонения. <c>NaN</c> - не будет.
        /// </summary>
        public static double NextPass(Vec3 normal, Vec3 axis, double rate, Vec3 target, double reference, double after)
        {
            Vec3 n = normal / normal.Length;
            Vec3 t = target / target.Length;
            Vec3 along = axis * Vec3.Dot(t, axis);
            Vec3 across = t - along;
            double a = Vec3.Dot(along, n);
            double b = Vec3.Dot(across, n);
            double c = Vec3.Dot(Vec3.Cross(axis, across), n);
            double size = Math.Sqrt(b * b + c * c);
            if (rate == 0.0 || size <= 0.0 || Math.Abs(a) > size)
            {
                return double.NaN;
            }
            double period = 2.0 * Math.PI / Math.Abs(rate);
            double middle = Math.Atan2(c, b);
            double half = Math.Acos(-a / size);
            double first = reference + (middle + half) / rate;
            double second = reference + (middle - half) / rate;
            first += Math.Ceiling((after - first) / period) * period;
            second += Math.Ceiling((after - second) / period) * period;
            return Math.Min(first, second);
        }

        /// <summary>Все варианты в пределах ожидания: минимумы цены поворота по времени и сходы на витках без поворота.</summary>
        private static List<Option> Options(OrbitShape orbit, double earliest, Path path, Site site)
        {
            var options = new List<Option>();
            double step = orbit.Period / PerOrbit;
            double turnover = site.Rate != 0.0 ? 2.0 * Math.PI / Math.Abs(site.Rate) : double.PositiveInfinity;
            double horizon = Math.Max(2.0 * orbit.Period, Math.Min(MaxWait, turnover));
            int count = (int)Math.Ceiling(horizon / step);

            var samples = new Option[count + 1];
            for (int i = 0; i <= count; i++)
            {
                samples[i] = Estimate(orbit, earliest + i * step, earliest, path, site);
            }
            for (int i = 0; i <= count; i++)
            {
                if (double.IsPositiveInfinity(samples[i].Price)
                    || (i > 0 && samples[i].Price >= samples[i - 1].Price)
                    || (i < count && samples[i].Price > samples[i + 1].Price))
                {
                    continue;
                }
                // Тоньше шага: цена рвётся там, где сход уходит на следующий виток.
                Option best = samples[i];
                for (int k = -9; k <= 9; k++)
                {
                    Option fine = Estimate(orbit, samples[i].Time + k * step / 10.0, earliest, path, site);
                    if (fine.Price < best.Price)
                    {
                        best = fine;
                    }
                }
                options.Add(best);
            }

            double previous = double.NaN;
            for (int i = 0; i <= count; i++)
            {
                double time = earliest + i * step;
                double along = Along(orbit, time, path, site);
                if (previous > 0.0 && along <= 0.0 && previous < 0.5 * Math.PI && along > -0.5 * Math.PI)
                {
                    Option wait = Later(orbit, time - step, time, path, site);
                    if (!double.IsPositiveInfinity(wait.Price))
                    {
                        options.Add(wait);
                    }
                }
                previous = along;
            }
            return options;
        }

        /// <summary>
        /// Прикидка узла в момент <paramref name="time"/>: скорость поворачивается вокруг радиуса,
        /// новая плоскость - через точку там, где она будет к приходу аппарата. Приход зависит от
        /// плоскости, а плоскость от прихода - итерациями; сход - на первом витке, до которого
        /// аппарат успеет закончить узел и развернуться.
        /// </summary>
        private static Option Estimate(OrbitShape orbit, double time, double earliest, Path path, Site site)
        {
            var option = new Option { Time = time, Price = double.PositiveInfinity, Turn = true };
            Vec3 r, v;
            orbit.StateAt(time, out r, out v);
            double anomaly = orbit.AnomalyOf(r);
            double arrive = time + 0.5 * orbit.Period;
            double burn = 0.0;
            for (int i = 0; i < Refine; i++)
            {
                Vec3 dv;
                double angle, arc;
                if (!Turned(r, v, site.TargetAt(arrive), out dv, out angle, out arc))
                {
                    return option;
                }
                burn = BurnTime(dv.Length, site.Lander);
                // Форма орбиты после поворота та же: и время до той же аномалии то же.
                double deorbit = orbit.NextAnomaly(anomaly + arc - path.Arc, time);
                if (deorbit - time < site.Lead + 0.5 * burn + Margin)
                {
                    deorbit += orbit.Period;
                }
                arrive = deorbit + path.Time;
                option.Fuel = dv.Length;
            }
            option.Arrive = arrive;
            if (time - 0.5 * burn >= earliest && option.Fuel >= MinTurn)
            {
                option.Price = option.Fuel + HourPrice * (arrive - site.Reference) / Hour;
            }
            return option;
        }

        /// <summary>
        /// Импульс в точке (<paramref name="r"/>, <paramref name="v"/>), после которого плоскость
        /// проходит через направление <paramref name="aim"/>: горизонтальная скорость поворачивается
        /// вокруг радиуса - форма орбиты та же, цена 2·v·sin(Δ/2). Из двух направлений в новой
        /// плоскости - то, что ближе к нынешнему: Δ не больше 90°. <paramref name="arc"/> - сколько
        /// пройти в новой плоскости до точки, от 0 до 2π. Точка на самом радиусе - <c>false</c>.
        /// </summary>
        private static bool Turned(Vec3 r, Vec3 v, Vec3 aim, out Vec3 deltaV, out double angle, out double arc)
        {
            deltaV = new Vec3();
            angle = 0.0;
            arc = 0.0;
            Vec3 up = r / r.Length;
            Vec3 flat = v - up * Vec3.Dot(v, up);
            double speed = flat.Length;
            Vec3 across = aim - up * Vec3.Dot(aim, up);
            double size = across.Length;
            if (speed < 1e-6 || size < 1e-9)
            {
                return false;
            }
            Vec3 ahead = flat / speed;
            Vec3 turned = across * ((Vec3.Dot(across, ahead) >= 0.0 ? 1.0 : -1.0) / size);
            angle = Math.Atan2(Vec3.Cross(ahead, turned).Length, Vec3.Dot(ahead, turned));
            deltaV = (turned - ahead) * speed;
            arc = Math.Atan2(Vec3.Dot(aim, turned), Vec3.Dot(aim, up));
            if (arc < 0.0)
            {
                arc += 2.0 * Math.PI;
            }
            return true;
        }

        /// <summary>Угол вдоль пути от точки прихода до цели при сходе в <paramref name="time"/> без поворота, рад, от −π до π.</summary>
        private static double Along(OrbitShape orbit, double time, Path path, Site site)
        {
            Vec3 r, v;
            orbit.StateAt(time, out r, out v);
            Vec3 up = r / r.Length;
            Vec3 ahead = Vec3.Cross(orbit.Normal / orbit.Normal.Length, up);
            Vec3 aim = site.TargetAt(time + path.Time);
            return Math.IEEERemainder(Math.Atan2(Vec3.Dot(aim, ahead), Vec3.Dot(aim, up)) - path.Arc, 2.0 * Math.PI);
        }

        /// <summary>
        /// Сход без поворота на витке, где момент - между <paramref name="lo"/> и <paramref name="hi"/>:
        /// точка в стороне на β, плоскость надо довернуть боком на δ: sin β = sin δ·sin(дуга схода),
        /// бок - скорость после схода × tg δ. Больше <see cref="SideShare"/> - такого варианта нет.
        /// </summary>
        private static Option Later(OrbitShape orbit, double lo, double hi, Path path, Site site)
        {
            for (int i = 0; i < 20; i++)
            {
                double mid = 0.5 * (lo + hi);
                if (Along(orbit, mid, path, site) > 0.0)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }
            double time = 0.5 * (lo + hi);
            var option = new Option { Time = time, Arrive = time + path.Time, Price = double.PositiveInfinity };
            Vec3 r, v;
            orbit.StateAt(time, out r, out v);
            double sine = Vec3.Dot(site.TargetAt(option.Arrive), orbit.Normal / orbit.Normal.Length) / Math.Sin(path.Arc);
            if (Math.Abs(sine) >= 1.0)
            {
                return option;
            }
            Vec3 up = r / r.Length;
            double flat = (v - up * Vec3.Dot(v, up)).Length;
            double side = Math.Abs(Math.Tan(Math.Asin(sine))) * Math.Max(0.0, flat - path.Retro);
            if (side > SideShare * v.Length)
            {
                return option;
            }
            option.Fuel = Math.Sqrt(path.Retro * path.Retro + side * side) - path.Retro;
            option.Price = option.Fuel + HourPrice * (option.Arrive - site.Reference) / Hour;
            return option;
        }

        /// <summary>Проверить поворот полным расчётом схода: плоскость - через точку там, где она будет к настоящему приходу.</summary>
        private static bool VerifyTurn(OrbitShape orbit, Option option, Path path, Site site, ref PlaneChoice result,
            out double fuel, out double arrive)
        {
            fuel = double.PositiveInfinity;
            arrive = option.Arrive;
            Vec3 r, v;
            orbit.StateAt(option.Time, out r, out v);
            var plan = new DeorbitPlan();
            OrbitShape turned = null;
            var dv = new Vec3();
            double angle = 0.0;

            // Отметка одна на все шаги: иначе приход мог бы уползать на виток за виток.
            double from = Math.Max(option.Time + site.Lead + 0.5 * BurnTime(option.Fuel, site.Lander),
                option.Arrive - path.Time - Ahead * orbit.Period);
            for (int i = 0; i < Refine; i++)
            {
                double arc;
                if (!Turned(r, v, site.TargetAt(arrive), out dv, out angle, out arc))
                {
                    return false;
                }
                turned = OrbitShape.Of(r, v + dv, orbit.Mu, option.Time);
                plan = site.Deorbit(turned, from);
                if (plan.DeltaV.Length <= 0.0)
                {
                    return false;
                }
                double gap = Math.Abs(plan.StopAt - arrive);
                arrive = plan.StopAt;
                if (gap < 1.0)
                {
                    break;
                }
            }
            if (!Fits(plan, turned))
            {
                return false;
            }
            fuel = dv.Length;
            result.Way = PlaneWay.Turn;
            result.Time = option.Time;
            result.DeltaV = dv;
            result.Angle = angle * 180.0 / Math.PI;
            result.Cost = fuel;
            result.Deorbit = plan;
            result.From = from;
            return true;
        }

        /// <summary>Проверить сход на витке позже полным расчётом; лишнее топливо - на сколько он дороже схода без бока.</summary>
        private static bool VerifyWait(OrbitShape orbit, Option option, double earliest, Path path, Site site,
            ref PlaneChoice result, out double fuel, out double arrive)
        {
            DeorbitPlan plan = site.Deorbit(orbit, Math.Max(earliest, option.Time - Ahead * orbit.Period));
            fuel = Math.Max(0.0, plan.DeltaV.Length - path.Retro);
            arrive = plan.StopAt;
            if (!Fits(plan, orbit))
            {
                return false;
            }
            result.Way = PlaneWay.Wait;
            result.Deorbit = plan;
            return true;
        }

        /// <summary>
        /// С какого апоцентра путь после схода садится, м над уровнем моря (2026-12-08). Мохо, LV-N 60 кН на 17,8 т,
        /// тяга к весу 1,24, круговая орбита 29 км: торможение на <see cref="Descent.Share"/> тяги не успевало погасить
        /// скорость над грунтом, окно отвечало «сход не нашёлся», и было непонятно, что делать. Выход дешёвый: подъём
        /// апоцентра на перицентре (до 60 км - около 20 м/с), а сход из апоцентра оставляет высоту на торможение.
        /// Подъём считается в ближайшем перицентре, путь - тем же <see cref="Measure"/>, что у <see cref="Choose"/>, со
        /// схода в апоцентре. Поиск - удвоением высоты, потом половинным делением до <see cref="ApoapsisStep"/>.
        /// <c>NaN</c> - орбита не замкнута, задевает площадку или не садится и с <paramref name="ceiling"/>: тяги не хватит
        /// ни с какой высоты.
        /// </summary>
        /// <param name="ceiling">Выше не поднимать, м над уровнем моря: граница сферы влияния тела.</param>
        public static double NeededApoapsis(OrbitShape orbit, double earliest, Vec3 axis, double rate, double radius,
            Lander lander, double ground, double periapsis, double ceiling)
        {
            // Тяга торможения у площадки не держит вес - не поможет никакая высота. Проверка «садится» этого не видит:
            // на 43 кН и 17,8 т (тяга к весу 0,9) торможение «останавливало» аппарат на 70-90 км над Мохо, где
            // тяготение слабее, а оттуда до грунта не спуститься.
            double weight = orbit.Mu / ((radius + ground) * (radius + ground));
            if (!orbit.Closed || orbit.Periapsis < radius + ground || Descent.Share * lander.Acceleration <= weight)
            {
                return double.NaN;
            }
            var site = new Site { Reference = earliest, Axis = axis, Rate = rate, Radius = radius, Lander = lander, Ground = ground, Target = axis, Periapsis = periapsis };
            double at = orbit.NextPeriapsis(earliest);
            Vec3 r, v;
            orbit.StateAt(at, out r, out v);
            double rp = r.Length;
            Vec3 ahead = v / v.Length;
            Func<double, bool> lands = height =>
            {
                double ra = Math.Max(radius + height, rp);
                OrbitShape raised = OrbitShape.Of(r, ahead * Math.Sqrt(orbit.Mu * (2.0 / rp - 2.0 / (rp + ra))), orbit.Mu, at);
                return Measure(raised, raised.Closed && raised.Eccentricity > 1e-6 ? raised.NextApoapsis(at) : at, site).Lands;
            };

            double low = rp - radius;
            double high = Math.Max(low, orbit.Apoapsis - radius);
            if (lands(high))
            {
                return high;
            }
            do
            {
                low = high;
                high = Math.Max(2.0 * high, high + ApoapsisStep);
                if (high > ceiling)
                {
                    if (!lands(ceiling))
                    {
                        return double.NaN;
                    }
                    high = ceiling;
                    break;
                }
            }
            while (!lands(high));
            while (high - low > ApoapsisStep)
            {
                double mid = 0.5 * (low + high);
                if (lands(mid))
                {
                    high = mid;
                }
                else
                {
                    low = mid;
                }
            }
            return high;
        }

        /// <summary>Точность <see cref="NeededApoapsis"/>, м: окно показывает километры.</summary>
        public const double ApoapsisStep = 1000.0;

        /// <summary>Сход в момент <paramref name="time"/> без бока: его дуга, время и цена - одни на все витки, точно их считает проверка.</summary>
        private static Path Measure(OrbitShape orbit, double time, Site site)
        {
            var path = new Path();
            Vec3 r, v;
            var dv = new Vec3();
            orbit.StateAt(time, out r, out v);
            if (orbit.Periapsis > site.Periapsis
                && OrbitBurn.ToPeriapsis(r, v, orbit.Mu, site.Periapsis, out dv) != PlanTrouble.None)
            {
                return path;
            }
            LandingSpot spot = site.Predict(OrbitShape.Of(r, v + dv, orbit.Mu, time), time);
            if (!spot.Lands)
            {
                return path;
            }
            // Точка остановки - в осях тела на момент схода, а дуга нужна в неподвижных.
            Vec3 stop = PointLanding.Rotate(spot.Point, site.Axis, site.Rate * (spot.StopAt - time));
            Vec3 up = r / r.Length;
            Vec3 ahead = Vec3.Cross(orbit.Normal / orbit.Normal.Length, up);
            path.Lands = true;
            path.Arc = Math.Atan2(Vec3.Dot(stop, ahead), Vec3.Dot(stop, up));
            if (path.Arc < 0.0)
            {
                path.Arc += 2.0 * Math.PI;
            }
            path.Time = spot.StopAt - time;
            path.Retro = dv.Length;
            path.Brake = BrakeCost(site.Lander, spot.StopAt - spot.BrakeAt);
            return path;
        }

        /// <summary>Δv торможения за <paramref name="time"/> секунд на доле тяги <see cref="Descent.Share"/>.</summary>
        private static double BrakeCost(Lander lander, double time)
        {
            double force = Descent.Share * lander.Thrust;
            if (lander.Isp <= 0.0 || lander.Mass <= 0.0)
            {
                return lander.Mass > 0.0 ? force / lander.Mass * time : 0.0;
            }
            double exhaust = lander.Isp * Burn.G0;
            double left = Math.Max(0.2 * lander.Mass, lander.Mass - force / exhaust * time);
            return exhaust * Math.Log(lander.Mass / left);
        }

        /// <summary>Секунды полной тяги на Δv; без удельного импульса - без расхода.</summary>
        private static double BurnTime(double deltaV, Lander lander)
        {
            double time = Burn.Duration(deltaV, lander.Mass, lander.Thrust, lander.Isp);
            return double.IsNaN(time) ? deltaV / Math.Max(lander.Acceleration, 1e-3) : time;
        }

        /// <summary>Вариант поиска: поворот или сход на витке позже. Цена - топливо и время; бесконечность - варианта нет.</summary>
        private struct Option
        {
            public bool Turn;
            public double Time;
            public double Arrive;
            public double Fuel;
            public double Price;
        }

        /// <summary>Сход в нынешней плоскости: дуга до остановки, рад, время, с, импульс и торможение, м/с.</summary>
        private struct Path
        {
            public bool Lands;
            public double Arc;
            public double Time;
            public double Retro;
            public double Brake;
        }

        /// <summary>Что не меняется от варианта к варианту; все расчёты места идут через него.</summary>
        private sealed class Site
        {
            public double Reference;
            public Vec3 Axis;
            public double Rate;
            public double Radius;
            public Lander Lander;
            public double Ground;
            public Vec3 Target;
            public double Periapsis;
            public double Lead;

            /// <summary>Где точка в момент <paramref name="time"/> - в тех же осях, что и орбита.</summary>
            public Vec3 TargetAt(double time)
            {
                return PointLanding.Rotate(Target, Axis, Rate * (time - Reference));
            }

            public DeorbitPlan Deorbit(OrbitShape orbit, double earliest)
            {
                return PointLanding.Deorbit(orbit, earliest, Reference, Axis, Rate, Radius, Lander, Ground, Target, Periapsis);
            }

            public LandingSpot Predict(OrbitShape orbit, double time)
            {
                return PointLanding.Predict(orbit, time, time, Axis, Rate, Radius, Lander, Ground);
            }
        }
    }
}
