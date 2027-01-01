using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Переход к цели вокруг того же центра: узел разгона и, к аппарату, узел уравнивания скоростей.</summary>
    public sealed class TargetTransfer
    {
        public NodePlan Departure;

        /// <summary>Второй узел есть: у цели - аппарата - скорости уравниваются.</summary>
        public bool Matches;

        /// <summary>Узел уравнивания скоростей в момент прибытия; смысл - только при <see cref="Matches"/>.</summary>
        public NodePlan Arrival;

        /// <summary>Момент прибытия, секунды игрового времени.</summary>
        public double ArrivalTime;

        /// <summary>Наведение сошлось: по коническим сечениям аппарат приходит в точку прицеливания.</summary>
        public bool Aimed;

        /// <summary>Промах мимо точки прицеливания, м.</summary>
        public double Miss;

        /// <summary>
        /// Перицентр у цели-тела от её центра, м, - как посчитает игра: от
        /// входа в сферу влияния по гиперболе вокруг цели. <c>NaN</c> - у
        /// аппарата-цели или если путь в сферу не входит.
        /// </summary>
        public double Periapsis = double.NaN;

        /// <summary>
        /// Цель-тело к прибытию вне плоскости орбиты: второй узел в пути
        /// поворачивает плоскость (<see cref="Hohmann.TurnPlane"/>). <c>null</c>
        /// - обошлось одним узлом.
        /// </summary>
        public PlaneTurn Turn;

        /// <summary>
        /// Цель-тело в стороне от плоскости орбиты, а узел всё равно один (2027-01-01):
        /// пролёт не в плоскости цели, а над или под ней, и орбита у цели будет наклонной.
        /// </summary>
        public bool Leaning;

        /// <summary>При <see cref="Leaning"/> - r × v относительно цели при входе в её сферу: по нему наклон прибытия.</summary>
        public Vec3 Flyby;

        /// <summary>Спутник, из-за которого узел перенесён на следующие витки; <c>null</c> - не переносили.</summary>
        public string Avoided;

        /// <summary>На сколько секунд узел позже ближайшего витка; ноль - не переносили.</summary>
        public double Shift;

        /// <summary>Спутник, через сферу которого путь идёт и так: чистого витка не нашлось. <c>null</c> - путь чист.</summary>
        public string Crossed;

        /// <summary>
        /// Аппарат уже летит на высоту цели-тела: <see cref="Departure"/> - не новый
        /// разгон, а поправка пути на этом витке (2026-11-02).
        /// </summary>
        public bool Underway;

        /// <summary>
        /// Нынешний путь сам войдёт в сферу цели на следующих витках: когда; <c>NaN</c> - нет или встреча уже на этом
        /// витке. Тогда можно не тратить топливо и подождать (2026-12-24).
        /// </summary>
        public double WaitArrival = double.NaN;

        /// <summary>На каком витке эта встреча, считая нынешний первым.</summary>
        public int WaitTurn;
    }

    /// <summary>Узел поворота плоскости на пути к цели-телу и куда он приводит (2026-11-02).</summary>
    public sealed class PlaneTurn
    {
        public NodePlan Node;

        /// <summary>Момент прибытия, секунды игрового времени.</summary>
        public double Arrival;

        /// <summary>Промах мимо точки прицеливания, м.</summary>
        public double Miss;

        /// <summary>Перицентр у цели от её центра, м, как посчитает игра; <c>NaN</c> - путь в сферу не входит.</summary>
        public double Periapsis = double.NaN;
    }

    /// <summary>
    /// Гомановский переход - операция «Построить манёвр» вкладки Kerb
    /// Maneuvers (2026-10-29). Два вида:
    /// <list type="bullet">
    /// <item>на высоту - два узла: в одной апсиде вторая сдвигается на
    /// нужную высоту, в ней орбита скругляется;</item>
    /// <item>к цели вокруг того же центра - спутнику или аппарату: узел
    /// разгона в момент, когда по переходному полуэллипсу цель окажется в
    /// точке прибытия. К спутнику узел нацелен на перицентр на его низкой
    /// орбите - тем же наведением по коническим сечениям, что и узел к
    /// планете (<see cref="Aiming"/>), а если он к прибытию вне плоскости
    /// орбиты - второй узел в пути поворачивает плоскость; к аппарату - на
    /// сам аппарат, и в момент прибытия второй узел уравнивает скорости.</item>
    /// </list>
    /// </summary>
    public static class Hohmann
    {
        /// <summary>Фаза ищется не дольше стольких витков аппарата: цель почти на той же орбите - встреча нескоро.</summary>
        public const int MaxTurns = 100;

        /// <summary>Точек на самый короткий из периодов: фаза меняется плавно, градуса на шаг хватает.</summary>
        private const int PhaseSamples = 180;

        /// <summary>Шагов золотого сечения по моменту прибытия.</summary>
        private const int ArrivalSteps = 24;

        /// <summary>Насколько можно сдвинуть прибытие от гомановского - доля времени перехода в обе стороны.</summary>
        private const double ArrivalSpan = 0.15;

        /// <summary>Второй узел меньше этого не ставится, м/с: орбита и так круговая.</summary>
        public const double NoSecond = 0.05;

        /// <summary>Перицентр у цели-тела довольно близок к заданному - доля от него.</summary>
        private const double PeriapsisTolerance = 0.01;

        /// <summary>Сколько раз поправлять прицел по перицентру от входа в сферу.</summary>
        private const int PeriapsisPasses = 6;

        /// <summary>Моментов на пути, из которых выбирается самый дешёвый для поворота плоскости: цена у минимума почти не меняется.</summary>
        private const int TurnSamples = 16;

        /// <summary>Один узел проще двух: два берутся, только если дешевле больше чем на столько, м/с.</summary>
        private const double OneNodeGain = 10.0;

        /// <summary>Цена от этой и выше - наведение не сошлось (<see cref="Evaluate"/>).</summary>
        private const double NotAimed = 1e12;

        /// <summary>Насколько перицентр пролёта вне плоскости может отличаться от нужного, долей.</summary>
        private const double LeanPeriapsisError = 0.1;

        /// <summary>Сколько следующих витков пробовать, чтобы обойти другие спутники, как у <see cref="Ejection"/>.</summary>
        private const int AvoidTurns = 40;

        /// <summary>
        /// Переход на круговую орбиту радиуса <paramref name="radius"/>. Выше
        /// перицентра - первый узел в перицентре поднимает (или опускает)
        /// апоцентр на эту высоту, второй в новом апоцентре скругляет. Ниже
        /// перицентра - наоборот, через апоцентр. Первый узел - не раньше
        /// <paramref name="earliest"/>. Второй не нужен - <paramref name="both"/>
        /// = <c>false</c>: первый уже дал круговую.
        /// </summary>
        public static PlanTrouble ToAltitude(OrbitShape orbit, double radius, double earliest,
            out NodePlan first, out NodePlan second, out bool both)
        {
            first = new NodePlan();
            second = new NodePlan();
            both = false;

            bool raise = radius >= orbit.Periapsis * (1.0 - 1e-9);
            double t1;
            if (raise)
            {
                t1 = orbit.NextPeriapsis(earliest);
                if (double.IsNaN(t1))
                {
                    return PlanTrouble.NoPeriapsis;
                }
            }
            else
            {
                if (!orbit.Closed)
                {
                    return PlanTrouble.NeedClosed;
                }
                t1 = orbit.NextApoapsis(earliest);
            }

            Vec3 r1, v1, dv1;
            orbit.StateAt(t1, out r1, out v1);
            PlanTrouble trouble = raise
                ? OrbitBurn.ToApoapsis(r1, v1, orbit.Mu, radius, out dv1)
                : OrbitBurn.ToPeriapsis(r1, v1, orbit.Mu, radius, out dv1);
            if (trouble != PlanTrouble.None)
            {
                return trouble;
            }
            first = new NodePlan(t1, r1, v1, dv1);

            OrbitShape after = OrbitShape.Of(r1, v1 + dv1, orbit.Mu, t1);
            double t2 = raise ? after.NextApoapsis(t1 + 1.0) : after.NextPeriapsis(t1 + 1.0);
            if (double.IsNaN(t2))
            {
                return PlanTrouble.None;
            }
            Vec3 r2, v2, dv2;
            after.StateAt(t2, out r2, out v2);
            OrbitBurn.Circularize(r2, v2, orbit.Mu, out dv2);
            second = new NodePlan(t2, r2, v2, dv2);
            both = dv2.Length >= NoSecond;
            return PlanTrouble.None;
        }

        /// <summary>
        /// Переход к цели вокруг того же центра. Момент разгона - первый, не
        /// раньше <paramref name="earliest"/>, когда по переходному полуэллипсу
        /// до высоты цели она окажется в точке прибытия, напротив точки разгона:
        /// фаза - угол от точки прибытия до цели в плоскости орбиты аппарата,
        /// её ноль ищется по витку аппарата и делением отрезка. Импульс -
        /// гомановский, горизонтальный, и уточняется наведением по коническим
        /// сечениям; прибытие сдвигается в пределах 15 % времени перехода туда,
        /// где разгон (с уравниванием скоростей - оба узла) дешевле.
        /// </summary>
        /// <para>
        /// К телу прицел - мимо центра на прицельное расстояние для перицентра
        /// на его низкой орбите (<see cref="Aiming"/>). Оно выведено для
        /// подлёта с бесконечности, а сфера влияния у спутника мала: у Муны
        /// перицентр выходил 173 км вместо 220. Поэтому перицентр считается
        /// ещё раз, как игра, - от входа в сферу по гиперболе вокруг цели, - и
        /// прицел поправляется в той же пропорции, пока не сойдётся до 1 %.
        /// </para>
        /// <para>
        /// Тело вне плоскости орбиты аппарата одним узлом обычно не достать
        /// (2026-11-02): переход на 180°, и плоскость полуэллипса ничем не
        /// сдвигает его конец. Минмус наклонён на 6°, наведение не сходилось,
        /// узел оставался гомановским, и аппарат прошёл на 4 231 км от Минмуса
        /// при сфере 2 247. Поэтому считается и другой план: разгон в своей
        /// плоскости и поворот плоскости в пути (<see cref="TurnPlane"/>) - к
        /// Минмусу 35–40 м/с, на стоянке те же 6° стоили бы 240. Один узел
        /// остаётся, если сошёлся и дороже двух не больше чем на 10 м/с; там,
        /// где он сходится ценой наклона, два выгоднее: к Муне с наклонной
        /// орбиты 1 080 м/с против 900.
        /// </para>
        /// <para>
        /// Путь не должен заходить в сферы других спутников с запасом в четверть
        /// радиуса (2026-11-02): около 7 % отлётов к Минмусу заходят в сферу Муны,
        /// и пролёт меняет курс. Заходит - узел на следующий виток, до 40 витков,
        /// как у отлёта к планете (<see cref="Ejection.Aim"/>); чистого витка нет -
        /// узел ближайшего с пометкой <see cref="TargetTransfer.Crossed"/>.
        /// </para>
        /// <para>
        /// Орбита с низким перицентром, чей апоцентр уже достаёт до сферы цели-тела, -
        /// это перелёт (2026-11-02). Новый разгон с неё дорог: у автора 228 м/с через 55
        /// часов и встреча ещё через 127, а поправка на том же витке - 35 м/с через 10
        /// часов и встреча через 55. Поэтому считается и она
        /// (<see cref="TargetTransfer.Underway"/>) и берётся, если дешевле: Минмус может
        /// оказаться далеко от апоцентра, и тогда новый разгон всё же выгоднее.
        /// </para>
        /// <param name="target">Цель вокруг того же центра, в тех же осях.</param>
        /// <param name="targetMu">μ цели-тела; у аппарата ноль.</param>
        /// <param name="targetPeriapsis">Перицентр у цели-тела, м от её центра; у аппарата ноль - целимся в него самого.</param>
        /// <param name="targetSphere">Радиус сферы влияния цели-тела, м; у аппарата ноль.</param>
        /// <param name="match">Второй узел: в момент прибытия уравнять скорость с целью.</param>
        /// <param name="others">Другие спутники центра, сферы которых путь обходит; <c>null</c> - не обходить.</param>
        public static PlanTrouble ToTarget(OrbitShape parking, OrbitState target, double targetMu,
            double targetPeriapsis, double targetSphere, bool match, double earliest, out TargetTransfer transfer,
            Satellite[] others = null)
        {
            PlanTrouble trouble = ClearOfOthers(parking, target, targetMu, targetPeriapsis, targetSphere, match, earliest,
                out transfer, others);
            TargetTransfer underway = OnTheWay(parking, target, targetMu, targetPeriapsis, targetSphere, earliest);
            if (underway != null
                && (trouble != PlanTrouble.None || !transfer.Aimed || Cost(underway) < Cost(transfer)))
            {
                if (others != null && others.Length > 0)
                {
                    underway.Crossed = Crossing(parking, underway, others);
                }
                transfer = underway;
                FindWait(parking, target, targetSphere, earliest, others, transfer);
                return PlanTrouble.None;
            }
            if (trouble == PlanTrouble.None)
            {
                FindWait(parking, target, targetSphere, earliest, others, transfer);
            }
            return trouble;
        }

        /// <summary>Сумма импульсов плана, м/с: разгон и поворот плоскости.</summary>
        private static double Cost(TargetTransfer transfer)
        {
            return transfer.Departure.DeltaV.Length + (transfer.Turn != null ? transfer.Turn.Node.DeltaV.Length : 0.0);
        }

        /// <summary>Сколько витков вперёд смотреть и отсчётов на виток.</summary>
        private const int WaitTurns = 5;
        private const int WaitSamples = 2000;

        /// <summary>
        /// Встреча на следующих витках нынешнего пути (2026-12-24). <see cref="OnTheWay"/> видит один виток, и к Муне с
        /// апоцентром в полторы её орбиты предлагала 416 м/с, хотя путь сам входит в сферу через 41 час при витке в
        /// 26,5. Отдельной пометкой, а не заменой плана: на карте игры такой встречи ещё нет, и «курс и так верный»
        /// выглядел бы поломкой. Путь через сферу другого спутника не предлагается.
        /// </summary>
        private static void FindWait(OrbitShape path, OrbitState target, double targetSphere, double earliest,
            Satellite[] others, TargetTransfer transfer)
        {
            if (!(targetSphere > 0.0) || !path.Closed)
            {
                return;
            }
            double period = path.Period;
            double step = period / WaitSamples;
            for (int i = 0; i <= WaitTurns * WaitSamples; i++)
            {
                double t = earliest + i * step;
                Vec3 r, v, at, atSpeed;
                path.StateAt(t, out r, out v);
                if (others != null)
                {
                    foreach (Satellite other in others)
                    {
                        other.Orbit(t, out at, out atSpeed);
                        // Запас в четверть радиуса, как у обхода спутников.
                        if ((r - at).Length < 1.25 * other.Sphere)
                        {
                            return;
                        }
                    }
                }
                target(t, out at, out atSpeed);
                if ((r - at).Length < targetSphere)
                {
                    if (i > WaitSamples)
                    {
                        transfer.WaitArrival = t;
                        transfer.WaitTurn = 1 + i / WaitSamples;
                    }
                    return;
                }
            }
        }

        /// <summary>
        /// Поправка, если аппарат уже летит на высоту цели-тела: орбита замкнута, перицентр
        /// ниже сферы цели, апоцентр до неё достаёт. Прибытие - у ближайшего сближения на
        /// витке. <c>null</c> - орбита не такая или наведение не сошлось.
        /// </summary>
        private static TargetTransfer OnTheWay(OrbitShape path, OrbitState target, double targetMu, double targetPeriapsis,
            double targetSphere, double earliest)
        {
            if (targetMu <= 0.0 || targetPeriapsis <= 0.0 || targetSphere <= 0.0 || !path.Closed)
            {
                return null;
            }
            Vec3 tr, tv;
            target(earliest, out tr, out tv);
            double lowest = OrbitShape.Of(tr, tv, path.Mu, earliest).Periapsis - targetSphere;
            if (path.Periapsis >= lowest || path.Apoapsis < lowest)
            {
                return null;
            }

            var leg = new EjectionLeg { To = target, ToMu = targetMu, ToPeriapsis = targetPeriapsis, CenterMu = path.Mu };
            Vec3 r, v;
            path.StateAt(earliest, out r, out v);
            double closest;
            double arrival = Aiming.Approach(leg, earliest, r, v, out closest);
            if (double.IsNaN(arrival))
            {
                return null;
            }
            PlaneTurn turn = TurnPlane(path, target, targetMu, targetPeriapsis, targetSphere, earliest, arrival);
            if (turn == null)
            {
                return null;
            }
            return new TargetTransfer
            {
                Departure = turn.Node,
                ArrivalTime = turn.Arrival,
                Aimed = true,
                Miss = turn.Miss,
                Periapsis = turn.Periapsis,
                Underway = true,
            };
        }

        /// <summary>
        /// План с первого момента фазы, а если путь заходит в сферу другого спутника - со
        /// следующих витков.
        /// </summary>
        private static PlanTrouble ClearOfOthers(OrbitShape parking, OrbitState target, double targetMu,
            double targetPeriapsis, double targetSphere, bool match, double earliest, out TargetTransfer transfer,
            Satellite[] others)
        {
            PlanTrouble trouble = AtFirstPhase(parking, target, targetMu, targetPeriapsis, targetSphere, match, earliest,
                out transfer);
            if (trouble != PlanTrouble.None || others == null || others.Length == 0)
            {
                return trouble;
            }
            string blocker = Crossing(parking, transfer, others);
            if (blocker == null)
            {
                return PlanTrouble.None;
            }

            TargetTransfer later = transfer;
            for (int turn = 1; turn <= AvoidTurns; turn++)
            {
                if (AtFirstPhase(parking, target, targetMu, targetPeriapsis, targetSphere, match,
                    later.Departure.Time + 1.0, out later) != PlanTrouble.None)
                {
                    break;
                }
                if (Crossing(parking, later, others) == null)
                {
                    later.Avoided = blocker;
                    later.Shift = later.Departure.Time - transfer.Departure.Time;
                    transfer = later;
                    return PlanTrouble.None;
                }
            }
            transfer.Crossed = blocker;
            return PlanTrouble.None;
        }

        /// <summary>
        /// Спутник, в сферу которого с запасом заходит путь плана: от разгона до
        /// прибытия, через поворот плоскости, если он есть. <c>null</c> - чист.
        /// </summary>
        private static string Crossing(OrbitShape parking, TargetTransfer transfer, Satellite[] others)
        {
            double departure = transfer.Departure.Time;
            double mu = parking.Mu;
            Vec3 r, v;
            parking.StateAt(departure, out r, out v);
            v = v + transfer.Departure.DeltaV;
            if (transfer.Turn == null)
            {
                return Ejection.Crossing(others, r, v, mu, departure, transfer.ArrivalTime - departure);
            }

            double turn = transfer.Turn.Node.Time;
            string blocker = Ejection.Crossing(others, r, v, mu, departure, turn - departure);
            if (blocker != null)
            {
                return blocker;
            }
            Vec3 rt, vt;
            Conic.Propagate(r, v, mu, turn - departure, out rt, out vt);
            return Ejection.Crossing(others, rt, vt + transfer.Turn.Node.DeltaV, mu, turn, transfer.ArrivalTime - turn);
        }

        /// <summary>План перехода с первого момента фазы, не раньше <paramref name="earliest"/>.</summary>
        private static PlanTrouble AtFirstPhase(OrbitShape parking, OrbitState target, double targetMu,
            double targetPeriapsis, double targetSphere, bool match, double earliest, out TargetTransfer transfer)
        {
            transfer = null;
            if (!parking.Closed)
            {
                return PlanTrouble.NeedClosed;
            }

            double mu = parking.Mu;
            Vec3 tr, tv;
            target(earliest, out tr, out tv);
            OrbitShape targetShape = OrbitShape.Of(tr, tv, mu, earliest);
            if (!targetShape.Closed)
            {
                return PlanTrouble.TargetOpen;
            }

            double p1 = parking.Period;
            double p2 = targetShape.Period;
            double rate = Math.Abs(1.0 / p1 - 1.0 / p2);
            double synodic = rate > 0.0 ? 1.0 / rate : double.PositiveInfinity;
            double horizon = Math.Min(synodic + p1, MaxTurns * p1);
            double step = Math.Min(p1, Math.Min(p2, synodic)) / PhaseSamples;

            double flight;
            double departure = FindPhase(parking, target, earliest, earliest + horizon, step, out flight);
            if (double.IsNaN(departure))
            {
                return PlanTrouble.NoPhase;
            }

            Vec3 r1, v1;
            parking.StateAt(departure, out r1, out v1);
            Vec3 aim, aimSpeed;
            target(departure + flight, out aim, out aimSpeed);
            double r1n = r1.Length;
            double r2n = aim.Length;
            Vec3 rHat = r1 / r1n;
            Vec3 horizontal = v1 - rHat * Vec3.Dot(v1, rHat);
            Vec3 guess = horizontal / horizontal.Length * Math.Sqrt(2.0 * mu * r2n / (r1n * (r1n + r2n))) - v1;

            var leg = new EjectionLeg
            {
                Parking = parking.StateAt,
                ParkingPeriod = p1,
                To = target,
                ToMu = targetMu,
                ToPeriapsis = targetPeriapsis,
                CenterMu = mu,
            };

            // Сначала - гомановское прибытие, затем золотое сечение вокруг него.
            Vec3 best = guess;
            double bestMiss, bestArrival;
            double bestCost = Search(leg, departure, r1, v1, departure + flight, match, ref best, out bestMiss,
                out bestArrival);

            double periapsis = double.NaN;
            if (targetMu > 0.0 && targetPeriapsis > 0.0 && targetSphere > 0.0)
            {
                TargetTransfer turned = WithTurn(parking, leg, departure, r1, v1, flight, guess, targetSphere);
                double two = turned != null ? Cost(turned) + OneNodeGain : double.PositiveInfinity;
                if (turned != null ? two < bestCost : !Aiming.Converged(leg, bestMiss))
                {
                    TargetTransfer leaning = Lean(parking, leg, departure, r1, v1, flight, guess, match, targetSphere);
                    if (leaning != null && Cost(leaning) <= two)
                    {
                        transfer = leaning;
                        return PlanTrouble.None;
                    }
                    if (turned != null)
                    {
                        transfer = turned;
                        return PlanTrouble.None;
                    }
                }
                periapsis = TunePeriapsis(leg, departure, r1, v1, bestArrival, match, targetSphere, ref best, ref bestMiss);
            }

            Vec3 ra, va, ta, taSpeed;
            Conic.Propagate(r1, v1 + best, mu, bestArrival - departure, out ra, out va);
            target(bestArrival, out ta, out taSpeed);
            transfer = new TargetTransfer
            {
                Departure = new NodePlan(departure, r1, v1, best),
                Matches = match,
                Arrival = new NodePlan(bestArrival, ra, va, taSpeed - va),
                ArrivalTime = bestArrival,
                Aimed = Aiming.Converged(leg, bestMiss),
                Miss = double.IsNaN(bestMiss) ? double.MaxValue : bestMiss,
                Periapsis = periapsis,
            };
            return PlanTrouble.None;
        }

        /// <summary>
        /// Узел поворота плоскости на пути <paramref name="path"/> к цели-телу:
        /// импульс, после которого аппарат приходит к ней с перицентром на
        /// её низкой орбите. Момент - самый дешёвый из 16 между
        /// <paramref name="from"/> и прибытием <paramref name="arrival"/>: рано
        /// скорость велика, поздно мал рычаг до цели. На вытянутом пути это
        /// около конца малой оси: к Минмусу через 10 часов из 54. Прибытие
        /// сдвигается в пределах 15 % оставшегося пути туда, где дешевле. Путь -
        /// до разгона из плана, после него фактический. <c>null</c> - наведение
        /// не сошлось.
        /// </summary>
        public static PlaneTurn TurnPlane(OrbitShape path, OrbitState target, double targetMu, double targetPeriapsis,
            double targetSphere, double from, double arrival)
        {
            var leg = new EjectionLeg
            {
                To = target,
                ToMu = targetMu,
                ToPeriapsis = targetPeriapsis,
                CenterMu = path.Mu,
            };

            double burn = double.NaN;
            double cheapest = NotAimed;
            for (int k = 1; k <= TurnSamples; k++)
            {
                double t = from + (arrival - from) * k / (TurnSamples + 1.0);
                Vec3 r, v;
                path.StateAt(t, out r, out v);
                Vec3 dv = new Vec3();
                double miss;
                double cost = Evaluate(leg, t, r, v, arrival, false, ref dv, out miss);
                if (cost < cheapest)
                {
                    cheapest = cost;
                    burn = t;
                }
            }
            if (double.IsNaN(burn))
            {
                return null;
            }

            Vec3 rb, vb;
            path.StateAt(burn, out rb, out vb);
            Vec3 best = new Vec3();
            double bestMiss, bestArrival;
            Search(leg, burn, rb, vb, arrival, false, ref best, out bestMiss, out bestArrival);
            if (!Aiming.Converged(leg, bestMiss))
            {
                return null;
            }
            double periapsis = TunePeriapsis(leg, burn, rb, vb, bestArrival, false, targetSphere, ref best, ref bestMiss);
            return new PlaneTurn
            {
                Node = new NodePlan(burn, rb, vb, best),
                Arrival = bestArrival,
                Miss = bestMiss,
                Periapsis = periapsis,
            };
        }

        /// <summary>
        /// План из двух узлов: разгон в своей плоскости - он наводится на цель,
        /// повёрнутую в эту плоскость, - и поворот плоскости в пути. <c>null</c>
        /// - один из узлов не сошёлся.
        /// </summary>
        private static TargetTransfer WithTurn(OrbitShape parking, EjectionLeg leg, double departure, Vec3 r1, Vec3 v1,
            double flight, Vec3 guess, double targetSphere)
        {
            var flat = new EjectionLeg
            {
                To = InPlane(leg.To, parking.Normal),
                ToMu = leg.ToMu,
                ToPeriapsis = leg.ToPeriapsis,
                CenterMu = leg.CenterMu,
            };
            Vec3 dv = guess;
            double miss, arrival;
            Search(flat, departure, r1, v1, departure + flight, false, ref dv, out miss, out arrival);
            if (!Aiming.Converged(flat, miss))
            {
                return null;
            }

            OrbitShape path = OrbitShape.Of(r1, v1 + dv, leg.CenterMu, departure);
            PlaneTurn turn = TurnPlane(path, leg.To, leg.ToMu, leg.ToPeriapsis, targetSphere, departure, arrival);
            if (turn == null)
            {
                return null;
            }
            return new TargetTransfer
            {
                Departure = new NodePlan(departure, r1, v1, dv),
                ArrivalTime = turn.Arrival,
                Aimed = true,
                Miss = turn.Miss,
                Periapsis = turn.Periapsis,
                Turn = turn,
            };
        }

        /// <summary>
        /// Цель, повёрнутая в плоскость с нормалью <paramref name="normal"/>: то
        /// же направление в этой плоскости и то же расстояние от центра.
        /// </summary>
        private static OrbitState InPlane(OrbitState target, Vec3 normal)
        {
            Vec3 n = normal / normal.Length;
            return (double t, out Vec3 position, out Vec3 velocity) =>
            {
                Vec3 p, q;
                target(t, out p, out q);
                Vec3 flat = p - n * Vec3.Dot(p, n);
                double length = flat.Length;
                position = length > 0.0 ? flat * (p.Length / length) : p;
                velocity = q - n * Vec3.Dot(q, n);
            };
        }

        /// <summary>
        /// Самое дешёвое прибытие: в момент <paramref name="arrival"/> и золотым
        /// сечением в пределах 15 % пути от импульса до него. Возвращает цену
        /// (<see cref="Evaluate"/>); <paramref name="best"/> - и начальное
        /// приближение импульса, и найденный импульс.
        /// </summary>
        private static double Search(EjectionLeg leg, double burn, Vec3 r, Vec3 v, double arrival, bool match,
            ref Vec3 best, out double bestMiss, out double bestArrival)
        {
            double flight = arrival - burn;
            double bestCost = Evaluate(leg, burn, r, v, arrival, match, ref best, out bestMiss);
            bestArrival = arrival;

            double lo = burn + (1.0 - ArrivalSpan) * flight;
            double hi = burn + (1.0 + ArrivalSpan) * flight;
            Vec3 warm = best;
            for (int i = 0; i < ArrivalSteps; i++)
            {
                double a1 = lo + 0.382 * (hi - lo);
                double a2 = lo + 0.618 * (hi - lo);
                Vec3 dv1 = warm;
                Vec3 dv2 = warm;
                double miss1, miss2;
                double cost1 = Evaluate(leg, burn, r, v, a1, match, ref dv1, out miss1);
                double cost2 = Evaluate(leg, burn, r, v, a2, match, ref dv2, out miss2);
                if (cost1 < bestCost)
                {
                    best = dv1;
                    bestMiss = miss1;
                    bestArrival = a1;
                    bestCost = cost1;
                }
                if (cost2 < bestCost)
                {
                    best = dv2;
                    bestMiss = miss2;
                    bestArrival = a2;
                    bestCost = cost2;
                }
                if (cost1 < cost2)
                {
                    hi = a2;
                    warm = dv1;
                }
                else
                {
                    lo = a1;
                    warm = dv2;
                }
            }
            return bestCost;
        }

        /// <summary>
        /// Прицел по перицентру, как его посчитает игра (<see cref="EntryPeriapsis"/>):
        /// поправляется в той же пропорции, пока не сойдётся до 1 %. Меняет
        /// <see cref="EjectionLeg.ToPeriapsis"/> у <paramref name="leg"/>.
        /// Возвращает перицентр у цели.
        /// </summary>
        private static double TunePeriapsis(EjectionLeg leg, double burn, Vec3 r, Vec3 v, double arrival, bool match,
            double sphere, ref Vec3 best, ref double bestMiss)
        {
            double wanted = leg.ToPeriapsis;
            for (int pass = 0; pass < PeriapsisPasses; pass++)
            {
                double periapsis = EntryPeriapsis(r, v + best, leg.CenterMu, burn, arrival, leg.To, leg.ToMu, sphere);
                if (double.IsNaN(periapsis) || periapsis <= 0.0
                    || Math.Abs(periapsis - wanted) <= PeriapsisTolerance * wanted)
                {
                    break;
                }
                leg.ToPeriapsis *= wanted / periapsis;
                Vec3 dv = best;
                double miss;
                Evaluate(leg, burn, r, v, arrival, match, ref dv, out miss);
                if (!Aiming.Converged(leg, miss))
                {
                    break;
                }
                best = dv;
                bestMiss = miss;
            }
            return EntryPeriapsis(r, v + best, leg.CenterMu, burn, arrival, leg.To, leg.ToMu, sphere);
        }

        /// <summary>
        /// Один узел с пролётом вне плоскости цели (2027-01-01, полёт автора). Обычное наведение кладёт точку
        /// прицела в плоскость орбиты цели, и когда та к прибытию в стороне от плоскости аппарата, разгон обязан
        /// наклонить переход: при 220 км до Муны - 850 м/с против 805, и мод ставил второй узел на 13 м/с. А мимо
        /// цели всё равно идти в 520 км от центра: сторону пролёта берём такую, чтобы точка легла в плоскость
        /// аппарата. <c>null</c> - не сошлось или перицентр не тот: у Минмуса (6°, тысячи километров) так не достать.
        /// </summary>
        private static TargetTransfer Lean(OrbitShape parking, EjectionLeg leg, double departure, Vec3 r1, Vec3 v1,
            double flight, Vec3 guess, bool match, double targetSphere)
        {
            var leaning = new EjectionLeg
            {
                Parking = leg.Parking,
                ParkingPeriod = leg.ParkingPeriod,
                To = leg.To,
                ToMu = leg.ToMu,
                ToPeriapsis = leg.ToPeriapsis,
                CenterMu = leg.CenterMu,
                Level = parking.Normal,
            };
            Vec3 dv = guess;
            double miss, arrival;
            Search(leaning, departure, r1, v1, departure + flight, match, ref dv, out miss, out arrival);
            if (!Aiming.Converged(leaning, miss))
            {
                return null;
            }
            double periapsis = TunePeriapsis(leaning, departure, r1, v1, arrival, match, targetSphere, ref dv, ref miss);
            if (!(Math.Abs(periapsis - leg.ToPeriapsis) <= LeanPeriapsisError * leg.ToPeriapsis))
            {
                return null;
            }

            Vec3 at, atSpeed, around, aroundSpeed, ra, va;
            Entry(r1, v1 + dv, leg.CenterMu, departure, arrival, leg.To, targetSphere, out around, out aroundSpeed);
            Conic.Propagate(r1, v1 + dv, leg.CenterMu, arrival - departure, out ra, out va);
            leg.To(arrival, out at, out atSpeed);
            return new TargetTransfer
            {
                Departure = new NodePlan(departure, r1, v1, dv),
                Matches = match,
                Arrival = new NodePlan(arrival, ra, va, atSpeed - va),
                ArrivalTime = arrival,
                Aimed = true,
                Miss = miss,
                Periapsis = periapsis,
                Leaning = true,
                Flyby = Vec3.Cross(around, aroundSpeed),
            };
        }

        /// <summary>
        /// Перицентр у цели, как его посчитает игра: момент входа в её сферу
        /// влияния - делением отрезка по расстоянию до неё на пути вокруг
        /// центра от импульса до прибытия, - и оттуда гипербола вокруг цели.
        /// В момент прибытия путь не в сфере - <c>NaN</c>.
        /// </summary>
        public static double EntryPeriapsis(Vec3 r0, Vec3 v0, double mu, double departure, double arrival,
            OrbitState target, double targetMu, double sphere)
        {
            Vec3 r, v;
            return Entry(r0, v0, mu, departure, arrival, target, sphere, out r, out v)
                ? Conic.Periapsis(r, v, targetMu)
                : double.NaN;
        }

        /// <summary>
        /// Вход в сферу цели: положение и скорость аппарата относительно неё. <c>false</c> - в момент прибытия путь
        /// не в сфере.
        /// </summary>
        private static bool Entry(Vec3 r0, Vec3 v0, double mu, double departure, double arrival, OrbitState target,
            double sphere, out Vec3 position, out Vec3 velocity)
        {
            position = new Vec3();
            velocity = new Vec3();
            Vec3 r, v, at, atSpeed;
            double flight = arrival - departure;
            Conic.Propagate(r0, v0, mu, flight, out r, out v);
            target(arrival, out at, out atSpeed);
            if ((r - at).Length > sphere)
            {
                return false;
            }

            double lo = 0.0;
            double hi = flight;
            for (int i = 0; i < 60; i++)
            {
                double mid = 0.5 * (lo + hi);
                Conic.Propagate(r0, v0, mu, mid, out r, out v);
                target(departure + mid, out at, out atSpeed);
                if ((r - at).Length > sphere)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }
            Conic.Propagate(r0, v0, mu, hi, out r, out v);
            target(departure + hi, out at, out atSpeed);
            position = r - at;
            velocity = v - atSpeed;
            return true;
        }

        /// <summary>
        /// Фаза в момент разгона <paramref name="t"/>: угол от точки прибытия -
        /// напротив аппарата - до цели в момент прибытия, в плоскости орбиты
        /// аппарата, по ходу движения положительный. Время перехода -
        /// полупериод эллипса от аппарата до высоты цели, уточнённой трижды:
        /// у вытянутой орбиты цели высота зависит от момента.
        /// </summary>
        public static double Phase(OrbitShape parking, OrbitState target, double t, out double flight)
        {
            Vec3 r1, v1, p, q;
            parking.StateAt(t, out r1, out v1);
            double r1n = r1.Length;
            target(t, out p, out q);
            double r2 = p.Length;
            flight = 0.0;
            for (int i = 0; i < 3; i++)
            {
                double a = 0.5 * (r1n + r2);
                flight = Math.PI * Math.Sqrt(a * a * a / parking.Mu);
                target(t + flight, out p, out q);
                r2 = p.Length;
            }
            Vec3 arrive = r1 * (-1.0 / r1n);
            Vec3 normal = parking.Normal;
            return Math.Atan2(Vec3.Dot(Vec3.Cross(arrive, p), normal) / normal.Length, Vec3.Dot(arrive, p));
        }

        /// <summary>
        /// Первый ноль фазы на отрезке: смена знака там, где фаза мала, -
        /// переход через ±180° не в счёт. <c>NaN</c> - не нашлось.
        /// </summary>
        private static double FindPhase(OrbitShape parking, OrbitState target, double from, double to, double step,
            out double flight)
        {
            double prevT = from;
            double prev = Phase(parking, target, from, out flight);
            for (double t = from + step; t <= to; t += step)
            {
                double phase = Phase(parking, target, t, out flight);
                if (Math.Sign(phase) != Math.Sign(prev) && Math.Abs(phase) < 0.5 * Math.PI
                    && Math.Abs(prev) < 0.5 * Math.PI)
                {
                    double lo = prevT;
                    double hi = t;
                    double low = prev;
                    for (int i = 0; i < 50; i++)
                    {
                        double mid = 0.5 * (lo + hi);
                        double value = Phase(parking, target, mid, out flight);
                        if (Math.Sign(value) == Math.Sign(low))
                        {
                            lo = mid;
                            low = value;
                        }
                        else
                        {
                            hi = mid;
                        }
                    }
                    double root = 0.5 * (lo + hi);
                    Phase(parking, target, root, out flight);
                    return root;
                }
                prevT = t;
                prev = phase;
            }
            flight = double.NaN;
            return double.NaN;
        }

        /// <summary>
        /// Цена прибытия в момент <paramref name="arrival"/>: наведение
        /// уточняет <paramref name="dv"/>, цена - разгон, а с уравниванием - и
        /// второй узел. Не сошедшееся дороже любого сошедшегося.
        /// </summary>
        private static double Evaluate(EjectionLeg leg, double departure, Vec3 r, Vec3 v, double arrival, bool match,
            ref Vec3 dv, out double miss)
        {
            Vec3 target, targetSpeed;
            leg.To(arrival, out target, out targetSpeed);
            miss = Aiming.Refine(leg, departure, r, v, arrival, Vec3.Cross(target, targetSpeed), ref dv);
            if (!Aiming.Converged(leg, miss))
            {
                return NotAimed + (double.IsNaN(miss) ? NotAimed : miss);
            }
            double cost = dv.Length;
            if (match)
            {
                Vec3 ra, va;
                Conic.Propagate(r, v + dv, leg.CenterMu, arrival - departure, out ra, out va);
                cost += (targetSpeed - va).Length;
            }
            return cost;
        }
    }
}
