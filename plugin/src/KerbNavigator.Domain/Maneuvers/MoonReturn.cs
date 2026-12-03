using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Всё, что нужно возврату с луны (<see cref="MoonReturn"/>). Оси - орбит игры, правые.</summary>
    public sealed class ReturnLeg
    {
        /// <summary>Аппарат вокруг луны и период его орбиты.</summary>
        public OrbitState Parking;
        public double ParkingPeriod;

        /// <summary>Луна: параметр, радиус сферы влияния, орбита вокруг планеты.</summary>
        public double MoonMu;
        public double MoonSphere;
        public OrbitState Moon;

        /// <summary>
        /// Ниже этого расстояния от центра луны путь не заходит, м: вершины или верх атмосферы с
        /// запасом (<see cref="MoonReturn.AboveSurface"/>). Ноль - поверхность неизвестна, не проверять.
        /// </summary>
        public double MoonSurface;

        /// <summary>Планета: параметр и ось вращения на север, единичная.</summary>
        public double PlanetMu;
        public Vec3 Axis;

        /// <summary>Перицентр у планеты, на который целимся, м от центра.</summary>
        public double Periapsis;

        /// <summary>Другие спутники планеты, сферы которых путь обходит; <c>null</c> - не обходить.</summary>
        public Satellite[] Satellites;
    }

    /// <summary>Возврат с луны - узел <see cref="MoonReturn.Plan"/>.</summary>
    public sealed class ReturnPlan
    {
        /// <summary>Когда импульс, секунды игрового времени.</summary>
        public double BurnTime;

        /// <summary>Импульс в осях орбит, м/с.</summary>
        public Vec3 DeltaV;

        /// <summary>Перицентр у планеты по коническим сечениям, м от центра.</summary>
        public double Periapsis;

        /// <summary>Наклонение орбиты у планеты, °.</summary>
        public double Inclination;

        /// <summary>Когда аппарат выйдет из сферы луны.</summary>
        public double Exit;

        /// <summary>Когда будет в перицентре у планеты.</summary>
        public double Arrival;

        /// <summary>Перицентр сошёлся с заданным, а с наклонением 0 - и оно.</summary>
        public bool Converged;

        /// <summary>Спутник, из-за которого узел перенесён на более поздний вылет; <c>null</c> - не переносили.</summary>
        public string Avoided;

        /// <summary>На сколько секунд узел позже вылета, что был бы без обхода; ноль - не переносили.</summary>
        public double Shift;

        /// <summary>Спутник, через сферу которого путь идёт и так: чистого вылета не нашлось. <c>null</c> - путь чист.</summary>
        public string Crossed;
    }

    /// <summary>
    /// Возврат с луны (2026-11-01, просьба автора: «опцию Возврат с луны… с
    /// галочкой, которая заодно исправляет наклонение орбиты до 0, и в расчёте
    /// - сколько Δv на обычный возврат и с наклонением 0»). Отлёт от луны к её
    /// планете - тот же отлёт, что к другой планете (<see cref="Ejection.Plan"/>):
    /// нужна скорость на бесконечности v∞ относительно луны. Её даёт скорость
    /// у планеты, при которой перицентр - заданный: в точке луны, поперёк
    /// радиуса, как из апоцентра, v = √(2μ·r_p / (r·(r + r_p))), минус
    /// скорость самой луны.
    /// <list type="bullet">
    /// <item>Обычный возврат - дешевле из двух: в плоскости орбиты луны
    /// (направление по её ходу) или в плоскости нынешней орбиты аппарата
    /// (v∞ - её проекция, величина - под тот же перицентр): поворачивать
    /// плоскость при отлёте дорого, а наклонение у планеты обычному возврату
    /// всё равно.</item>
    /// <item>С наклонением 0 скорость у планеты - по экватору (ось × r), и
    /// плоскость такой орбиты проходит через точку выхода из сферы луны:
    /// наклонение 0 - только если она на экваторе. У луны с наклонённой
    /// орбитой (Минмус, 6°) выход приходится на её проход через экватор -
    /// ближайший узел её орбиты: ждать, зато почти без лишнего Δv. У луны на
    /// экваторе (Муна) - сразу, но с поворотом плоскости при отлёте, если
    /// орбита аппарата наклонена.</item>
    /// </list>
    /// Прикидка уточняется по коническим сечениям, как их считает игра:
    /// гипербола до границы сферы луны, оттуда орбита вокруг планеты. Обычный
    /// - шагами Ньютона наименьшей длины по одному условию (перицентр), с
    /// наклонением 0 - по трём (перицентр и нормаль орбиты вдоль оси); шаг,
    /// после которого хуже, дробится пополам.
    /// <para>
    /// Путь от выхода из сферы луны до перицентра не должен заходить в сферы
    /// других спутников планеты с запасом в четверть радиуса (2026-11-03): возврат
    /// с Минмуса за 159,4 м/с прошёл через сферу Муны, и пролёт меняет курс.
    /// Заходит - узел на следующий виток, до 40 витков, как у отлёта к планете
    /// (<see cref="Ejection.Aim"/>). С наклонением 0 у наклонённой луны выход
    /// привязан к экватору, поэтому вместо витков - следующие его проходы. Чистого
    /// нет - узел без переноса с пометкой <see cref="ReturnPlan.Crossed"/>.
    /// </para>
    /// <para>
    /// Путь от импульса до выхода из сферы не идёт сквозь поверхность луны (2026-11-04,
    /// <see cref="AboveSurface"/>): такой узел не ставится ни с какой пометкой. У Айка старый выбор
    /// «самый плоский из несошедшихся» дал узел за 363,5 м/с с перицентром −5,5 км, импульс
    /// смотрел на Айк. У наклонённой луны поиск идёт ещё и по моменту импульса
    /// (<see cref="FlatSearch"/>): там 0° стоит 106 м/с. Если 0° не вышел нигде, самого плоского любой
    /// ценой больше нет: не дороже обычного возврата в <see cref="AvoidCost"/> раза, а иначе
    /// сам обычный, и <see cref="ReturnPlan.Converged"/> честно ложно (<see cref="Nearest"/>).
    /// </para>
    /// </summary>
    public static class MoonReturn
    {
        /// <summary>Перицентр точнее этой доли - сошлось: у Кербина 64 м.</summary>
        public const double Precision = 1e-4;

        /// <summary>С наклонением 0 у луны на экваторе: столько вылетов на полувиток луны - дешевле подождать, чем повернуть плоскость.</summary>
        private const int Departures = 16;

        /// <summary>Вылет с наклонением 0 позже, а дешевле не больше чем на столько м/с, - не ждать: берётся ранний.</summary>
        private const double WorthWaiting = 1.0;

        /// <summary>Наклонение меньше, °, - «ноль».</summary>
        public const double Flat = 0.05;

        /// <summary>Орбита луны наклонена меньше, °, - она и так на экваторе: узла не ждать.</summary>
        public const double EquatorialMoon = 0.3;

        /// <summary>
        /// Орбита луны наклонена меньше, ° - точно на экваторе, как Муна: высоты и вертикальной
        /// скорости у неё нет, и поиск по моменту импульса (<see cref="FlatSearch"/>) не нужен.
        /// </summary>
        private const double LevelMoon = 1e-3;

        /// <summary>Сколько планов из поиска по моменту считать сразу, чтобы выбрать: остальные - если не пройдёт этот.</summary>
        private const int Ready = 8;

        /// <summary>У наклонённой луны момент импульса ищется в стольких R/v от прохода экватора: дальше плоскость круче и цена выше.</summary>
        private const double NodeReach = 2.0;

        /// <summary>
        /// Сколько оборотов луны смотреть, если у ближних узлов 0° нет: окно у Гилли - доля витка
        /// аппарата, и аппарат бывает не там. Подождать лучше, чем 690 м/с и 12°.
        /// </summary>
        private const int NodeTurns = 4;

        /// <summary>
        /// Точек на витке у прикидки к узлу луны: она лишь начало для уточнения, а проходов
        /// около узла шесть на две стороны, и с обычными 180 точками это половина всего расчёта.
        /// </summary>
        private const int NodeSamples = 36;

        /// <summary>
        /// Аппарат уже ниже предела: путь не ниже его нынешней высоты с этим допуском, иначе
        /// касательный импульс с шумом в 10 м отвергался бы и с настоящей орбиты не было бы узла.
        /// </summary>
        private const double OwnHeight = 0.995;

        /// <summary>Пробный импульс для производных, м/с.</summary>
        private const double Probe = 0.05;

        /// <summary>Шагов Ньютона - не больше.</summary>
        private const int Steps = 12;

        /// <summary>Сколько следующих витков пробовать, чтобы обойти другие спутники, как у <see cref="Ejection"/>.</summary>
        private const int AvoidTurns = 40;

        /// <summary>
        /// С наклонением 0 у наклонённой луны: сколько проходов экватора пробовать -
        /// другой из двух ближайших и ещё три оборота луны. Проход дороже витка (до
        /// 8 400 вызовов орбит против 1 700) и ждать его дольше, а занятым подряд он
        /// бывает лишь в резонансе: у Минмуса с Муной за 60 оборотов хватало двух проходов.
        /// </summary>
        private const int AvoidCrossings = 7;

        /// <summary>
        /// Обходить спутник, платя больше чем во столько раз, незачем: пролёт с пометкой
        /// лучше. С орбиты у Муны под 40° узел через четыре витка - уже 1 314 м/с вместо 517.
        /// </summary>
        private const double AvoidCost = 1.5;

        /// <summary>
        /// Узел возврата не раньше <paramref name="earliest"/>: обычный или с
        /// наклонением 0 у планеты. <c>null</c> - с этой орбиты не уйти (не
        /// замкнута, гипербола не выходит из сферы, направление не набрать).
        /// </summary>
        public static ReturnPlan Plan(ReturnLeg leg, double earliest, bool equatorial)
        {
            return equatorial ? Equatorial(leg, earliest) : Plain(leg, earliest);
        }

        /// <summary>
        /// Обычный: дешевле из двух плоскостей на ближайшем витке. Следующие
        /// витки - только в той плоскости, что выбрана: цены двух меняются
        /// медленно, а считать обе на каждом витке вдвое дольше.
        /// </summary>
        private static ReturnPlan Plain(ReturnLeg leg, double earliest)
        {
            ReturnPlan along = Rough(leg, earliest, earliest, Direction.Moon, double.NaN);
            ReturnPlan inPlane = Rough(leg, earliest, earliest, Direction.Parking, double.NaN);
            if (along != null)
            {
                RefinePeriapsis(leg, along);
            }
            if (inPlane != null)
            {
                RefinePeriapsis(leg, inPlane);
            }
            if (along != null && inPlane != null && AboveSurface(leg, inPlane) != AboveSurface(leg, along))
            {
                if (AboveSurface(leg, inPlane))
                {
                    along = null;
                }
                else
                {
                    inPlane = null;
                }
            }
            ReturnPlan nearest = along;
            Direction direction = Direction.Moon;
            if (along == null || (inPlane != null && inPlane.Converged
                                  && (!along.Converged || inPlane.DeltaV.Length < along.DeltaV.Length)))
            {
                nearest = inPlane;
                direction = Direction.Parking;
            }
            return ClearOfOthers(leg, nearest, AvoidTurns, turn =>
            {
                ReturnPlan plan = Rough(leg, earliest, nearest.BurnTime + turn * leg.ParkingPeriod, direction, double.NaN);
                if (plan != null)
                {
                    RefinePeriapsis(leg, plan);
                }
                return plan;
            });
        }

        /// <summary>
        /// План <paramref name="straight"/>, а если его путь заходит в сферу другого
        /// спутника или в поверхность луны - первый годный из <paramref name="later"/>, не
        /// больше <paramref name="tries"/> попыток. Годного нет - <paramref name="straight"/>
        /// с пометкой, а сквозь поверхность не ставится вовсе: <c>null</c>. Путь чист -
        /// и всё это стоит одной проверки.
        /// </summary>
        private static ReturnPlan ClearOfOthers(ReturnLeg leg, ReturnPlan straight, int tries, Func<int, ReturnPlan> later)
        {
            if (straight == null)
            {
                return null;
            }
            bool above = AboveSurface(leg, straight);
            string blocker = Crossing(leg, straight);
            if (above && blocker == null)
            {
                return straight;
            }

            for (int turn = 1; turn <= tries; turn++)
            {
                ReturnPlan plan = later(turn);
                if (plan != null && Replaces(leg, straight, plan))
                {
                    // Вылет бывает и раньше выбранного, только дороже: тогда узел
                    // никуда не перенесён, и пометки нет.
                    if (plan.BurnTime > straight.BurnTime && blocker != null)
                    {
                        plan.Avoided = blocker;
                        plan.Shift = plan.BurnTime - straight.BurnTime;
                    }
                    return plan;
                }
            }
            if (!above)
            {
                return null;
            }
            straight.Crossed = blocker;
            return straight;
        }

        /// <summary>
        /// Вылет годится вместо <paramref name="straight"/>: это возврат (есть
        /// перицентр впереди: иначе наведение сходится и на уход от планеты), не
        /// хуже по точности, ненамного дороже (<see cref="AvoidCost"/>), и путь чист.
        /// </summary>
        private static bool Replaces(ReturnLeg leg, ReturnPlan straight, ReturnPlan plan)
        {
            return !double.IsNaN(plan.Arrival)
                   && (plan.Converged || !straight.Converged)
                   && plan.DeltaV.Length <= AvoidCost * straight.DeltaV.Length
                   && AboveSurface(leg, plan)
                   && Crossing(leg, plan) == null;
        }

        /// <summary>
        /// Путь от импульса до выхода из сферы не заходит ниже <see cref="ReturnLeg.MoonSurface"/>.
        /// Импульс наружу ниже точки импульса не опустит; внутрь - перицентр впереди по пути. Аппарат
        /// сам ниже предела (<see cref="OwnHeight"/>) - путь не ниже него.
        /// </summary>
        public static bool AboveSurface(ReturnLeg leg, ReturnPlan plan)
        {
            if (leg.MoonSurface <= 0.0)
            {
                return true;
            }
            Vec3 r, v;
            leg.Parking(plan.BurnTime, out r, out v);
            v = v + plan.DeltaV;
            if (Vec3.Dot(r, v) >= 0.0)
            {
                return true;
            }
            return Conic.Periapsis(r, v, leg.MoonMu) >= Math.Min(leg.MoonSurface, OwnHeight * r.Length);
        }

        /// <summary>
        /// Спутник, в сферу которого с запасом заходит путь плана от выхода из
        /// сферы луны до перицентра у планеты; <c>null</c> - чист.
        /// </summary>
        private static string Crossing(ReturnLeg leg, ReturnPlan plan)
        {
            if (leg.Satellites == null || leg.Satellites.Length == 0)
            {
                return null;
            }
            Vec3 position, velocity;
            double exit;
            if (double.IsNaN(plan.Arrival) || !Outcome(leg, plan.BurnTime, plan.DeltaV, out position, out velocity, out exit))
            {
                return null;
            }
            return Ejection.Crossing(leg.Satellites, position, velocity, leg.PlanetMu, exit, plan.Arrival - exit);
        }

        private enum Direction
        {
            /// <summary>По ходу луны, в плоскости её орбиты.</summary>
            Moon,

            /// <summary>В плоскости нынешней орбиты аппарата.</summary>
            Parking,

            /// <summary>По экватору планеты.</summary>
            Equator,
        }

        /// <summary>
        /// С наклонением 0, три случая. Луна точно на экваторе (Муна, Лайт, Валл): вылеты
        /// за полувиток и узлы орбиты аппарата. Луна чуть наклонена и всегда ближе к экватору, чем
        /// её сфера (Айк, Тило): поиск по моменту импульса за полувиток. Наклонена сильно (Минмус,
        /// Гилли, Боб, Пол): выход из сферы у ближайших узлов её орбиты и поиск по моменту около
        /// них; нет ни одного - со всеми углами и на следующих оборотах луны.
        /// </summary>
        private static ReturnPlan Equatorial(ReturnLeg leg, double earliest)
        {
            Vec3 rm, vm;
            leg.Moon(earliest, out rm, out vm);
            OrbitShape moonOrbit = OrbitShape.Of(rm, vm, leg.PlanetMu, earliest);
            var plans = new System.Collections.Generic.List<ReturnPlan>();
            double inclination = moonOrbit.Inclination(leg.Axis);
            double highest = moonOrbit.Closed ? moonOrbit.Apoapsis * Math.Sin(inclination * Math.PI / 180.0) : double.PositiveInfinity;
            if (inclination > LevelMoon && inclination < 90.0 && highest < leg.MoonSphere)
            {
                // Луна всегда выше экватора меньше, чем на свою сферу (Айк, Тило): выйти на
                // экватор можно в любой момент, но дёшево - только на своём месте витка.
                var search = new FlatSearch(leg);
                search.Scan(earliest, earliest + 0.5 * moonOrbit.Period);
                ReturnPlan found = BestOf(leg, search, plans);
                if (found == null)
                {
                    search.Widen();
                    search.Scan(earliest, earliest + 0.5 * moonOrbit.Period);
                    found = BestOf(leg, search, plans);
                }
                if (found != null)
                {
                    return ClearOfOthers(leg, found, plans.Count + 2 * AvoidTurns, Alternatives(search, plans));
                }
            }
            else if (inclination > EquatorialMoon)
            {
                // Выход - на узле орбиты луны: ближайший восходящий и нисходящий.
                // До выхода из сферы - по обычному возврату: столько же и тут.
                ReturnPlan first = Rough(leg, earliest, earliest, Direction.Moon, double.NaN);
                double after = earliest + (first != null ? first.Exit - first.BurnTime : 0.0);
                double rising = moonOrbit.NextNode(leg.Axis, true, after);
                double falling = moonOrbit.NextNode(leg.Axis, false, after);
                ReturnPlan up = double.IsNaN(rising) ? null : AtNode(leg, earliest, rising);
                ReturnPlan down = double.IsNaN(falling) ? null : AtNode(leg, earliest, falling);
                plans.Add(up);
                plans.Add(down);

                // Рядом с узлом - ещё и по моменту импульса: так дешевле на 10 м/с у Минмуса, и
                // только так 0° выходит у Гилли и Боба, где от узлов остаётся 0,05–0,5°. Сами
                // узлы остаются: у полярной орбиты у Минмуса они находят 163 м/с вместо 308.
                var search = new FlatSearch(leg);
                ScanNodes(leg, search, moonOrbit, earliest);
                ReturnPlan chosen = BestOf(leg, search, plans);
                for (int turn = 0; chosen == null && turn < NodeTurns; turn++)
                {
                    search.Widen();
                    ScanNodes(leg, search, moonOrbit, earliest + turn * moonOrbit.Period);
                    chosen = BestOf(leg, search, plans);
                }
                if (chosen == null)
                {
                    return Nearest(leg, earliest, plans);
                }

                // Выход привязан к экватору: на соседних витках аппарата 0° уже не
                // выходит (0,14–0,5° и дороже), поэтому «следующий виток» здесь - другой
                // из двух ближайших узлов, затем проходы экватора раз в полупериод луны.
                int known = plans.Count;
                Func<int, ReturnPlan> found = Alternatives(search, plans);
                return ClearOfOthers(leg, chosen, known + Ready + AvoidCrossings, turn =>
                {
                    if (turn <= known + Ready)
                    {
                        return found(turn);
                    }
                    int pass = turn - known - Ready + 1;
                    double node = (pass % 2 == 0 ? Math.Min(rising, falling) : Math.Max(rising, falling))
                                  + pass / 2 * moonOrbit.Period;
                    return double.IsNaN(node) ? null : AtNode(leg, earliest, node);
                });
            }

            // Луна на экваторе - выйти можно когда угодно, но направление
            // отлёта поворачивается с ней, и за полувиток луны оно хоть раз
            // ложится в плоскость орбиты аппарата: тогда поворот не нужен.
            plans.Clear();
            double span = moonOrbit.Closed ? 0.5 * moonOrbit.Period : leg.ParkingPeriod;
            for (int k = 0; k < Departures; k++)
            {
                ReturnPlan plan = Rough(leg, earliest, earliest + span * k / Departures, Direction.Equator, double.NaN);
                if (plan != null)
                {
                    RefineFlat(leg, plan);
                    plans.Add(plan);
                }
            }
            System.Collections.Generic.List<ReturnPlan> fromNodes = FromNodes(leg, earliest, span);
            plans.AddRange(fromNodes);
            ReturnPlan best = Best(leg, plans);
            if (best == null)
            {
                return Nearest(leg, earliest, plans);
            }

            // Соседние витки - так же, как лучший вылет: из посчитанных вылетов следующий
            // по цене с орбиты под 40° стоил 1 258 м/с вместо 517, а тот же узел через три
            // витка - 526. Лучший бывает и не ближайшим, поэтому и вперёд, и назад от него.
            bool atNode = fromNodes.Contains(best);
            return ClearOfOthers(leg, best, 2 * AvoidTurns, turn =>
            {
                double around = best.BurnTime + (turn % 2 == 1 ? (turn + 1) / 2 : -turn / 2) * leg.ParkingPeriod;
                if (around < earliest)
                {
                    return null;
                }
                ReturnPlan plan = atNode ? NodeBurn(leg, around) : Rough(leg, earliest, around, Direction.Equator, double.NaN);
                if (plan != null)
                {
                    RefineFlat(leg, plan);
                }
                return plan;
            });
        }

        /// <summary>
        /// Просмотреть моменты импульса около двух проходов луны через экватор. Узел - момент
        /// выхода из сферы, поэтому раньше на время полёта; а плоскость тем круче, чем дальше
        /// от узла, поэтому не шире <see cref="NodeReach"/>·R/v: цена там уже сотни м/с сверху.
        /// </summary>
        private static void ScanNodes(ReturnLeg leg, FlatSearch search, OrbitShape moon, double earliest)
        {
            Vec3 pr, pv;
            leg.Parking(earliest, out pr, out pv);
            foreach (bool rising in new[] { true, false })
            {
                double node = moon.NextNode(leg.Axis, rising, earliest);
                if (double.IsNaN(node))
                {
                    continue;
                }
                Vec3 r, v;
                leg.Moon(node, out r, out v);
                double home = Math.Sqrt(2.0 * leg.PlanetMu * leg.Periapsis / (r.Length * (r.Length + leg.Periapsis)));
                double edge = Math.Max(v.Length - home, 0.2 * v.Length);
                double speed = Math.Sqrt(edge * edge + 2.0 * leg.MoonMu * (1.0 / pr.Length - 1.0 / leg.MoonSphere));
                double flight = Conic.TimeToRadius(new Vec3(pr.Length, 0.0, 0.0), new Vec3(0.0, speed, 0.0), leg.MoonMu, leg.MoonSphere);
                if (double.IsNaN(flight))
                {
                    flight = leg.MoonSphere / edge;
                }
                double climb = Math.Abs(Vec3.Dot(v, leg.Axis));
                double half = NodeReach * leg.MoonSphere / edge;
                if (climb > 0.0)
                {
                    half = Math.Min(half, leg.MoonSphere / climb);
                }
                double center = node - flight;
                if (center + half < earliest)
                {
                    center += moon.Period;
                }
                search.Scan(Math.Max(earliest, center - half), center + half);
                if (center - moon.Period + half > earliest)
                {
                    search.Scan(earliest, center - moon.Period + half);
                }
            }
        }

        /// <summary>Посчитать лучшие планы поиска, добавить к <paramref name="plans"/> и выбрать; <c>null</c> - 0° нет ни у кого.</summary>
        private static ReturnPlan BestOf(ReturnLeg leg, FlatSearch search, System.Collections.Generic.List<ReturnPlan> plans)
        {
            for (int i = 0; i < Ready; i++)
            {
                ReturnPlan plan = search.Next();
                if (plan == null)
                {
                    break;
                }
                plans.Add(plan);
            }
            return Best(leg, plans);
        }

        /// <summary>Что брать вместо занятого: сначала посчитанные, по очереди, потом следующие из поиска.</summary>
        private static Func<int, ReturnPlan> Alternatives(FlatSearch search, System.Collections.Generic.List<ReturnPlan> plans)
        {
            return turn => turn <= plans.Count ? plans[turn - 1] : search.Next();
        }

        /// <summary>
        /// Луна на экваторе, а орбита аппарата наклонена: гипербола из точки
        /// вне экватора выходит из сферы над ним или под ним - на прицельное
        /// расстояние, у Муны до 640 км, то есть до 3° наклонения у Кербина, - и
        /// исправить это можно только поворотом плоскости. Дешевле всего - из
        /// узла орбиты аппарата с экватором: гипербола там целиком в экваторе.
        /// Из проходов узлов за <paramref name="span"/> берутся по
        /// <see cref="NodeTries"/> лучших - где угол между узлом и нужной v∞
        /// ближе к углу асимптоты, - и уточняются.
        /// </summary>
        private static System.Collections.Generic.List<ReturnPlan> FromNodes(ReturnLeg leg, double earliest, double span)
        {
            var result = new System.Collections.Generic.List<ReturnPlan>();
            Vec3 pr, pv;
            leg.Parking(earliest, out pr, out pv);
            OrbitShape park = OrbitShape.Of(pr, pv, leg.MoonMu, earliest);
            if (!park.Closed || Vec3.Cross(leg.Axis, park.Normal).Length < 1e-3 * park.Normal.Length)
            {
                // Орбита аппарата по экватору - узлов нет, и не нужны.
                return result;
            }
            for (int side = 0; side < 2; side++)
            {
                var tries = new System.Collections.Generic.List<KeyValuePair>();
                double t = park.NextNode(leg.Axis, side == 0, earliest);
                for (int pass = 0; !double.IsNaN(t) && t < earliest + span && pass < 400; pass++, t += leg.ParkingPeriod)
                {
                    tries.Add(new KeyValuePair(t, NodeFit(leg, t)));
                }
                tries.Sort((a, b) => a.Fit.CompareTo(b.Fit));
                for (int i = 0; i < Math.Min(NodeTries, tries.Count); i++)
                {
                    ReturnPlan plan = NodeBurn(leg, tries[i].Time);
                    if (plan != null)
                    {
                        RefineFlat(leg, plan);
                        result.Add(plan);
                    }
                }
            }
            return result;
        }

        /// <summary>Проходов узла на сторону, которые уточнять.</summary>
        private const int NodeTries = 3;

        private struct KeyValuePair
        {
            public readonly double Time;
            public readonly double Fit;

            public KeyValuePair(double time, double fit)
            {
                Time = time;
                Fit = fit;
            }
        }

        /// <summary>
        /// Насколько из узла в <paramref name="time"/> не попасть в нужную v∞
        /// гиперболой в экваторе, рад: угол между точкой и направлением v∞
        /// против угла асимптоты.
        /// </summary>
        private static double NodeFit(ReturnLeg leg, double time)
        {
            Vec3 r, v, vInf;
            leg.Parking(time, out r, out v);
            if (!Excess(leg, time, Direction.Equator, time, out vInf))
            {
                return double.MaxValue;
            }
            double speed = vInf.Length;
            double theta = Math.Acos(-1.0 / (1.0 + r.Length * speed * speed / leg.MoonMu));
            double angle = Math.Acos(Math.Max(-1.0, Math.Min(1.0, Vec3.Dot(r / r.Length, vInf / speed))));
            return Math.Abs(angle - theta);
        }

        /// <summary>
        /// Импульс из узла орбиты аппарата в <paramref name="time"/>: перицентр
        /// гиперболы - в самой точке, гипербола - в экваторе, ход - тот, при
        /// котором асимптота ближе к нужной v∞; дальше доводит <see cref="RefineFlat"/>.
        /// </summary>
        private static ReturnPlan NodeBurn(ReturnLeg leg, double time)
        {
            Vec3 r, v, vInf;
            leg.Parking(time, out r, out v);
            double exit = time;
            Vec3 best = new Vec3();
            for (int i = 0; i < 3; i++)
            {
                if (!Excess(leg, exit, Direction.Equator, time, out vInf))
                {
                    return null;
                }
                double speed = vInf.Length;
                double radius = r.Length;
                Vec3 up = r / radius;
                Vec3 across = Vec3.Cross(leg.Axis, up);
                if (across.Length < 1e-9)
                {
                    return null;
                }
                across = across / across.Length;
                double theta = Math.Acos(-1.0 / (1.0 + radius * speed * speed / leg.MoonMu));
                Vec3 dir = vInf / speed;
                double sign = Vec3.Dot(up * Math.Cos(theta) + across * Math.Sin(theta), dir)
                              >= Vec3.Dot(up * Math.Cos(theta) - across * Math.Sin(theta), dir) ? 1.0 : -1.0;
                best = across * (sign * Math.Sqrt(speed * speed + 2.0 * leg.MoonMu / radius)) - v;
                double delay = Conic.TimeToRadius(r, v + best, leg.MoonMu, leg.MoonSphere);
                if (double.IsNaN(delay))
                {
                    return null;
                }
                exit = time + delay;
            }
            var plan = new ReturnPlan { BurnTime = time, DeltaV = best };
            Measure(leg, plan);
            return plan;
        }

        /// <summary>
        /// С наклонением 0 с выходом из сферы на узле орбиты луны. Точка выхода -
        /// в стороне от луны вдоль асимптоты, а та наклонена к экватору на
        /// вертикальную скорость луны: у Минмуса - на сотни километров.
        /// Поэтому момент выхода подгоняется: точка выше экватора - выйти
        /// раньше на её высоту, делённую на вертикальную скорость луны.
        /// </summary>
        private static ReturnPlan AtNode(ReturnLeg leg, double earliest, double exitAt)
        {
            ReturnPlan plan = null;
            for (int pass = 0; pass < 6; pass++)
            {
                plan = Rough(leg, earliest, exitAt, Direction.Equator, exitAt);
                if (plan == null)
                {
                    return null;
                }
                RefineFlat(leg, plan);
                if (plan.Converged)
                {
                    break;
                }
                Vec3 position, velocity, rm, vm;
                double exit;
                if (!Outcome(leg, plan.BurnTime, plan.DeltaV, out position, out velocity, out exit))
                {
                    break;
                }
                leg.Moon(exit, out rm, out vm);
                double rise = Vec3.Dot(vm, leg.Axis);
                if (Math.Abs(rise) < 1e-6)
                {
                    break;
                }
                exitAt = exit - Vec3.Dot(position, leg.Axis) / rise;
            }
            return plan;
        }

        /// <summary>
        /// Лучший из вылетов: сошедшийся, выше поверхности и дешёвый, а из почти
        /// равных (<see cref="WorthWaiting"/>) - ранний. Не сошёлся ни один - <c>null</c>.
        /// </summary>
        private static ReturnPlan Best(ReturnLeg leg, System.Collections.Generic.List<ReturnPlan> plans)
        {
            ReturnPlan cheapest = null;
            foreach (ReturnPlan plan in plans)
            {
                if (plan != null && plan.Converged && AboveSurface(leg, plan)
                    && (cheapest == null || plan.DeltaV.Length < cheapest.DeltaV.Length))
                {
                    cheapest = plan;
                }
            }
            if (cheapest == null)
            {
                return null;
            }
            ReturnPlan early = cheapest;
            foreach (ReturnPlan plan in plans)
            {
                if (plan != null && plan.Converged && plan.BurnTime < early.BurnTime
                    && plan.DeltaV.Length <= cheapest.DeltaV.Length + WorthWaiting && AboveSurface(leg, plan))
                {
                    early = plan;
                }
            }
            return early;
        }

        /// <summary>
        /// 0° не вышел нигде. Раньше брался самый плоский любой ценой: у Айка это 363,5 м/с вместо
        /// 128 и сквозь поверхность ради 0,17° вместо 0,24° (2026-11-04). Теперь - обычный возврат,
        /// а вылет поплоше, только если он настоящий возврат выше поверхности и не дороже
        /// обычного в <see cref="AvoidCost"/> раза. <see cref="ReturnPlan.Converged"/> ложно: строка
        /// окна так и пишет, что точно 0° не выходит, и сколько вышло.
        /// </summary>
        private static ReturnPlan Nearest(ReturnLeg leg, double earliest, System.Collections.Generic.List<ReturnPlan> plans)
        {
            ReturnPlan flattest = Plain(leg, earliest);
            double dearest = flattest != null ? AvoidCost * flattest.DeltaV.Length : double.PositiveInfinity;
            foreach (ReturnPlan plan in plans)
            {
                if (plan != null && !double.IsNaN(plan.Arrival)
                    && Math.Abs(plan.Periapsis - leg.Periapsis) <= Precision * leg.Periapsis
                    && plan.DeltaV.Length <= dearest && AboveSurface(leg, plan)
                    && (flattest == null || plan.Inclination < flattest.Inclination)
                    && Crossing(leg, plan) == null)
                {
                    flattest = plan;
                }
            }
            if (flattest != null)
            {
                flattest.Converged = flattest.Converged && flattest.Inclination < Flat;
            }
            return flattest;
        }

        /// <summary>
        /// Посчитать план, как его считает игра: наклонение, перицентр и выход из сферы;
        /// <c>false</c> - из сферы не выходит или путь идёт сквозь поверхность.
        /// </summary>
        internal static bool Finish(ReturnLeg leg, ReturnPlan plan)
        {
            if (!Measure(leg, plan))
            {
                return false;
            }
            plan.Converged = Math.Abs(plan.Periapsis - leg.Periapsis) <= Precision * leg.Periapsis
                             && plan.Inclination < Flat;
            return AboveSurface(leg, plan);
        }

        /// <summary>
        /// Прикидка по v∞: трижды - момент выхода из сферы, скорость луны там,
        /// v∞ и импульс (<see cref="Ejection.Plan"/>). <paramref name="node"/> -
        /// не <c>NaN</c>: выход подгоняется к этому моменту.
        /// </summary>
        private static ReturnPlan Rough(ReturnLeg leg, double earliest, double around, Direction direction, double node)
        {
            double exit = double.IsNaN(node) ? around : node;
            double burnAround = around;
            EjectionPlan ejection = null;
            double delay = 0.0;
            for (int i = 0; i < 4; i++)
            {
                Vec3 vInf;
                if (!Excess(leg, exit, direction, earliest, out vInf))
                {
                    return null;
                }
                ejection = double.IsNaN(node)
                    ? Ejection.Plan(leg.Parking, leg.ParkingPeriod, leg.MoonMu, vInf, burnAround, earliest)
                    : Ejection.Plan(leg.Parking, leg.ParkingPeriod, leg.MoonMu, vInf, burnAround, earliest, NodeSamples);
                if (ejection == null)
                {
                    return null;
                }
                Vec3 r, v;
                leg.Parking(ejection.BurnTime, out r, out v);
                delay = Conic.TimeToRadius(r, v + ejection.DeltaV, leg.MoonMu, leg.MoonSphere);
                if (double.IsNaN(delay))
                {
                    return null;
                }
                if (double.IsNaN(node))
                {
                    exit = ejection.BurnTime + delay;
                    burnAround = ejection.BurnTime;
                }
                else
                {
                    exit = node;
                    burnAround = Math.Max(earliest, node - delay);
                }
            }

            var plan = new ReturnPlan { BurnTime = ejection.BurnTime, DeltaV = ejection.DeltaV };
            Measure(leg, plan);
            return plan;
        }

        /// <summary>
        /// Нужная v∞ относительно луны в момент <paramref name="exit"/>: скорость
        /// у планеты под заданный перицентр (поперёк радиуса, как из апоцентра)
        /// в нужном направлении минус скорость луны. В плоскости орбиты аппарата
        /// - проекция v∞ по ходу луны на неё, величина - под тот же перицентр;
        /// проекция меньше трети - так не вернуться.
        /// </summary>
        private static bool Excess(ReturnLeg leg, double exit, Direction direction, double earliest, out Vec3 vInf)
        {
            vInf = new Vec3();
            Vec3 rm, vm;
            leg.Moon(exit, out rm, out vm);
            double r = rm.Length;
            double speed = Math.Sqrt(2.0 * leg.PlanetMu * leg.Periapsis / (r * (r + leg.Periapsis)));

            Vec3 ahead;
            if (direction == Direction.Equator)
            {
                ahead = Vec3.Cross(leg.Axis, rm);
                if (ahead.Length < 1e-9)
                {
                    return false;
                }
                ahead = ahead / ahead.Length;
                if (Vec3.Dot(ahead, vm) < 0.0)
                {
                    // Луна обратная - по экватору в её сторону, так дешевле.
                    ahead = ahead * -1.0;
                }
            }
            else
            {
                Vec3 h = Vec3.Cross(rm, vm);
                ahead = Vec3.Cross(h, rm);
                ahead = ahead / ahead.Length;
            }
            vInf = ahead * speed - vm;
            if (direction != Direction.Parking)
            {
                return true;
            }

            Vec3 pr, pv;
            leg.Parking(earliest, out pr, out pv);
            Vec3 normal = Vec3.Cross(pr, pv);
            normal = normal / normal.Length;
            Vec3 projected = vInf - normal * Vec3.Dot(vInf, normal);
            if (projected.Length < vInf.Length / 3.0)
            {
                return false;
            }
            Vec3 unit = projected / projected.Length;

            // Величина вдоль проекции - под заданный перицентр. Перицентр по ней
            // сначала падает, а за полной остановкой снова растёт: первый
            // переход вниз - сканом, дальше делением.
            if (Conic.Periapsis(rm, vm, leg.PlanetMu) < leg.Periapsis)
            {
                return false;
            }
            double step = (vm.Length + speed) / 50.0;
            double lo = 0.0;
            double hi = double.NaN;
            for (int i = 1; i <= 100; i++)
            {
                if (Conic.Periapsis(rm, vm + unit * (i * step), leg.PlanetMu) <= leg.Periapsis)
                {
                    lo = (i - 1) * step;
                    hi = i * step;
                    break;
                }
            }
            if (double.IsNaN(hi))
            {
                return false;
            }
            for (int i = 0; i < 60; i++)
            {
                double mid = 0.5 * (lo + hi);
                if (Conic.Periapsis(rm, vm + unit * mid, leg.PlanetMu) > leg.Periapsis)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }
            vInf = unit * (0.5 * (lo + hi));
            return true;
        }

        /// <summary>Орбита у планеты после импульса: перицентр, наклонение, выход из сферы и перицентр по времени.</summary>
        private static bool Measure(ReturnLeg leg, ReturnPlan plan)
        {
            Vec3 position, velocity;
            double exit;
            if (!Outcome(leg, plan.BurnTime, plan.DeltaV, out position, out velocity, out exit))
            {
                return false;
            }
            OrbitShape shape = OrbitShape.Of(position, velocity, leg.PlanetMu, exit);
            plan.Periapsis = shape.Periapsis;
            plan.Inclination = shape.Inclination(leg.Axis);
            plan.Exit = exit;
            plan.Arrival = shape.NextPeriapsis(exit);
            return true;
        }

        /// <summary>Положение и скорость относительно планеты на границе сферы луны после импульса.</summary>
        private static bool Outcome(ReturnLeg leg, double time, Vec3 dv, out Vec3 position, out Vec3 velocity,
            out double exit)
        {
            Vec3 r, v;
            leg.Parking(time, out r, out v);
            v = v + dv;
            double delay = Conic.TimeToRadius(r, v, leg.MoonMu, leg.MoonSphere);
            position = new Vec3();
            velocity = new Vec3();
            exit = double.NaN;
            if (double.IsNaN(delay))
            {
                return false;
            }
            Vec3 re, ve, rm, vm;
            Conic.Propagate(r, v, leg.MoonMu, delay, out re, out ve);
            exit = time + delay;
            leg.Moon(exit, out rm, out vm);
            position = rm + re;
            velocity = vm + ve;
            return true;
        }

        /// <summary>Невязка перицентра, м; не уходит из сферы - <c>NaN</c>.</summary>
        private static double PeriapsisGap(ReturnLeg leg, double time, Vec3 dv)
        {
            Vec3 position, velocity;
            double exit;
            if (!Outcome(leg, time, dv, out position, out velocity, out exit))
            {
                return double.NaN;
            }
            return Conic.Periapsis(position, velocity, leg.PlanetMu) - leg.Periapsis;
        }

        /// <summary>Обычный: перицентр - шагами Ньютона наименьшей длины по трём составляющим импульса.</summary>
        private static void RefinePeriapsis(ReturnLeg leg, ReturnPlan plan)
        {
            Vec3 dv = plan.DeltaV;
            double gap = PeriapsisGap(leg, plan.BurnTime, dv);
            if (double.IsNaN(gap))
            {
                return;
            }
            var basis = new[] { new Vec3(1.0, 0.0, 0.0), new Vec3(0.0, 1.0, 0.0), new Vec3(0.0, 0.0, 1.0) };
            for (int step = 0; step < Steps && Math.Abs(gap) > Precision * leg.Periapsis; step++)
            {
                var grad = new Vec3();
                for (int k = 0; k < 3; k++)
                {
                    double moved = PeriapsisGap(leg, plan.BurnTime, dv + basis[k] * Probe);
                    if (double.IsNaN(moved))
                    {
                        return;
                    }
                    grad = grad + basis[k] * ((moved - gap) / Probe);
                }
                double norm = Vec3.Dot(grad, grad);
                if (norm < 1e-12)
                {
                    break;
                }
                Vec3 change = grad * (-gap / norm);
                bool better = false;
                for (int half = 0; half < 8; half++)
                {
                    double next = PeriapsisGap(leg, plan.BurnTime, dv + change);
                    if (!double.IsNaN(next) && Math.Abs(next) < Math.Abs(gap))
                    {
                        dv = dv + change;
                        gap = next;
                        better = true;
                        break;
                    }
                    change = change * 0.5;
                }
                if (!better)
                {
                    break;
                }
            }
            plan.DeltaV = dv;
            Measure(leg, plan);
            plan.Converged = Math.Abs(plan.Periapsis - leg.Periapsis) <= Precision * leg.Periapsis;
        }

        /// <summary>
        /// Невязки с наклонением 0 на границе сферы луны: перицентр, м; высота
        /// точки над экватором и вертикальная скорость - долями расстояния и
        /// скорости (синусы углов), умноженными на заданный перицентр: так
        /// градус наклонения весит, как 11 км перицентра у Кербина. Обе ноль -
        /// и орбита лежит в экваторе.
        /// </summary>
        private static bool FlatGaps(ReturnLeg leg, double time, Vec3 dv, out double[] gaps)
        {
            gaps = null;
            Vec3 position, velocity;
            double exit;
            if (!Outcome(leg, time, dv, out position, out velocity, out exit))
            {
                return false;
            }
            gaps = new[]
            {
                Conic.Periapsis(position, velocity, leg.PlanetMu) - leg.Periapsis,
                leg.Periapsis * Vec3.Dot(position, leg.Axis) / position.Length,
                leg.Periapsis * Vec3.Dot(velocity, leg.Axis) / velocity.Length,
            };
            return true;
        }

        /// <summary>
        /// С наклонением 0: шаги Левенберга - Марквардта по трём невязкам
        /// (<see cref="FlatGaps"/>). Точный шаг Ньютона здесь вырожден: в
        /// плоском случае обе вертикальные невязки зависят от одной
        /// составляющей импульса - у Муны он не находил ничего.
        /// </summary>
        private static void RefineFlat(ReturnLeg leg, ReturnPlan plan)
        {
            Vec3 dv = plan.DeltaV;
            double[] gaps;
            if (!FlatGaps(leg, plan.BurnTime, dv, out gaps))
            {
                return;
            }
            var basis = new[] { new Vec3(1.0, 0.0, 0.0), new Vec3(0.0, 1.0, 0.0), new Vec3(0.0, 0.0, 1.0) };
            for (int step = 0; step < Steps && !Done(leg, gaps); step++)
            {
                var jacobian = new double[3, 3];
                bool ok = true;
                for (int k = 0; k < 3 && ok; k++)
                {
                    double[] moved;
                    ok = FlatGaps(leg, plan.BurnTime, dv + basis[k] * Probe, out moved);
                    for (int row = 0; ok && row < 3; row++)
                    {
                        jacobian[row, k] = (moved[row] - gaps[row]) / Probe;
                    }
                }
                if (!ok)
                {
                    break;
                }

                // (JᵀJ + λ·I)·x = −Jᵀ·F, λ растёт, пока шаг не улучшит.
                var normal = new double[3, 3];
                var right = new double[3];
                for (int a = 0; a < 3; a++)
                {
                    for (int b = 0; b < 3; b++)
                    {
                        for (int row = 0; row < 3; row++)
                        {
                            normal[a, b] += jacobian[row, a] * jacobian[row, b];
                        }
                    }
                    for (int row = 0; row < 3; row++)
                    {
                        right[a] -= jacobian[row, a] * gaps[row];
                    }
                }
                double trace = (normal[0, 0] + normal[1, 1] + normal[2, 2]) / 3.0;
                bool better = false;
                for (double damping = 1e-9; damping <= 1e3 && !better; damping *= 30.0)
                {
                    var damped = (double[,])normal.Clone();
                    for (int a = 0; a < 3; a++)
                    {
                        damped[a, a] += damping * trace;
                    }
                    double[] x;
                    if (!Solve(damped, right, out x))
                    {
                        continue;
                    }
                    Vec3 change = new Vec3(x[0], x[1], x[2]);
                    double[] next;
                    if (FlatGaps(leg, plan.BurnTime, dv + change, out next) && Norm(next) < Norm(gaps))
                    {
                        dv = dv + change;
                        gaps = next;
                        better = true;
                    }
                }
                if (!better)
                {
                    break;
                }
            }
            plan.DeltaV = dv;
            Measure(leg, plan);
            plan.Converged = Math.Abs(plan.Periapsis - leg.Periapsis) <= Precision * leg.Periapsis
                             && plan.Inclination < Flat;
        }

        private static bool Done(ReturnLeg leg, double[] gaps)
        {
            double tilt = Math.Sqrt(gaps[1] * gaps[1] + gaps[2] * gaps[2]) / leg.Periapsis;
            return Math.Abs(gaps[0]) <= Precision * leg.Periapsis && tilt < Math.Sin(0.5 * Flat * Math.PI / 180.0);
        }

        private static double Norm(double[] gaps)
        {
            return Math.Sqrt(gaps[0] * gaps[0] + gaps[1] * gaps[1] + gaps[2] * gaps[2]);
        }

        /// <summary>A·x = b для 3×3 - Крамером; вырождена - <c>false</c>.</summary>
        private static bool Solve(double[,] j, double[] b, out double[] x)
        {
            x = null;
            double det = Det(j[0, 0], j[0, 1], j[0, 2], j[1, 0], j[1, 1], j[1, 2], j[2, 0], j[2, 1], j[2, 2]);
            double size = Math.Abs(j[0, 0]) + Math.Abs(j[1, 1]) + Math.Abs(j[2, 2]);
            if (Math.Abs(det) < 1e-18 * size * size * size || det == 0.0)
            {
                return false;
            }
            x = new[]
            {
                Det(b[0], j[0, 1], j[0, 2], b[1], j[1, 1], j[1, 2], b[2], j[2, 1], j[2, 2]) / det,
                Det(j[0, 0], b[0], j[0, 2], j[1, 0], b[1], j[1, 2], j[2, 0], b[2], j[2, 2]) / det,
                Det(j[0, 0], j[0, 1], b[0], j[1, 0], j[1, 1], b[1], j[2, 0], j[2, 1], b[2]) / det,
            };
            return true;
        }

        private static double Det(double a, double b, double c, double d, double e, double f, double g, double h, double i)
        {
            return a * (e * i - f * h) - b * (d * i - f * g) + c * (d * h - e * g);
        }
    }
}
