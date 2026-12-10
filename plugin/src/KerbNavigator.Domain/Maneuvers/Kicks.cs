using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Узлы отлёта к другой планете - что построил <see cref="Kicks.Plan"/>.</summary>
    public sealed class KickChain
    {
        /// <summary>Узлы по порядку: разгоны в перицентре, поворот плоскости, отлёт. Один узел - цепочка не нужна.</summary>
        public readonly List<NodePlan> Nodes = new List<NodePlan>();

        /// <summary>Сколько разгонов в перицентре.</summary>
        public int Kicks;

        /// <summary>Перед отлётом - узел поворота плоскости напротив точки отлёта.</summary>
        public bool Plane;

        /// <summary>Узел отлёта - последний; у одного узла - он и есть.</summary>
        public EjectionPlan Ejection;

        /// <summary>Сумма Δv узлов, м/с.</summary>
        public double Total;

        /// <summary>Δv одного узла отлёта с нынешней орбиты, м/с.</summary>
        public double Single;

        /// <summary>Сколько потратит цепочка с потерями долгого разгона на отлёте (<see cref="LongBurn"/>), м/с.</summary>
        public double TotalLong = double.NaN;

        /// <summary>Сколько потратил бы один узел с потерями долгого разгона, м/с; <c>NaN</c> - модели нет.</summary>
        public double SingleLong = double.NaN;

        /// <summary>Апоцентр орбиты перед отлётом, м от центра.</summary>
        public double Apoapsis = double.NaN;

        /// <summary>
        /// На сколько градусов долгий разгон последнего узла уведёт вылет от плана и на сколько это меняет скорость
        /// вылета, м/с (<see cref="Kicks.Predict"/>); <c>NaN</c> - модели нет.
        /// </summary>
        public double Off = double.NaN;
        public double OffSpeed = double.NaN;

        /// <summary>То же для одного узла с нынешней орбиты.</summary>
        public double SingleOff = double.NaN;
        public double SingleOffSpeed = double.NaN;

        /// <summary>
        /// Цепочка посчитана, но выбран один узел: топливо цепочки с потерями, м/с, - для журнала; <c>NaN</c> - не было.
        /// </summary>
        public double Rejected = double.NaN;

        /// <summary>Узлов больше одного.</summary>
        public bool IsChain
        {
            get { return Nodes.Count > 1; }
        }

        /// <summary>Момент отлёта - последнего узла.</summary>
        public double Departure
        {
            get { return Ejection.BurnTime; }
        }
    }

    /// <summary>
    /// Отлёт несколькими узлами (2026-10-30, просьба автора: «надо чтобы
    /// планировщик манёвров учитывал это и строил несколько узлов, а также мог
    /// их выполнять»). Станция с низкой орбиты Кербина разгонялась к Сарнусу
    /// 20 минут - две трети витка; долгий разгон тратит на сотни м/с больше
    /// узла (<see cref="LongBurn"/>). Как делают игроки с малой тягой:
    /// <list type="number">
    /// <item>разгоны «по ходу» в точке P, где один узел дал бы отлёт: каждый
    /// поднимает апоцентр, P остаётся перицентром; половина разгона -
    /// не больше 30° у P (<see cref="KickAngle"/>), сколько разгонов - столько
    /// и нужно, поровну; апоцентр - не выше предела (ниже спутников);</item>
    /// <item>поворот плоскости напротив P, в апоцентре: импульс поворачивает
    /// орбиту вокруг линии через P, и P остаётся на месте, а скорость там
    /// мала - поворот дешёвый; новая плоскость - плоскость гиперболы отлёта
    /// (P и v∞). Если поворот с отлётом вместе дешевле - узла нет;</item>
    /// <item>отлёт из P (<see cref="Launch.Ejection.Aim"/>) - уже с вытянутой
    /// орбиты, он короче и дешевле.</item>
    /// </list>
    /// Аппарат возвращается в P ровно через период, поэтому сроки узлов
    /// известны; первый разгон - на том проходе P, с которого отлёт ближе к
    /// сроку окна. Цепочка строится, только если с потерями долгого разгона
    /// она дешевле одного узла. Строится от любой орбиты - и после каждого
    /// разгона заново, по фактической орбите.
    /// <para>
    /// Дешевле - это топливо разгонов, торможение у цели и промах долгого разгона вместе (2026-12-09). Прежде
    /// сравнивалось одно топливо, и брался узел, чей долгий разгон уводил вылет на 28°: к Кербину не долетали.
    /// Прилёт цепочки, что улетает позже просимого (окно уже открыто, а на разгоны нужны витки), подбирается под
    /// её настоящий отлёт: с прежним прилётом перелёт укорачивался и дорожал.
    /// </para>
    /// </summary>
    public static class Kicks
    {
        /// <summary>Половина разгона в перицентре проходит у P не больше этого угла, радианы (30°).</summary>
        public const double KickAngle = 30.0 * Math.PI / 180.0;

        /// <summary>Больше разгонов не делать.</summary>
        public const int MaxKicks = 8;

        /// <summary>Предел апоцентра меньше стольких радиусов P - поднимать некуда, цепочка не нужна.</summary>
        public const double MinRaise = 1.5;

        /// <summary>Орбита уже поднята: апоцентр - не меньше этой доли предела; осталось повернуть и отлететь.</summary>
        public const double Raised = 0.95;

        /// <summary>
        /// Долгий разгон меняет скорость вылета на столько и больше, м/с, - это заметный промах: о нём говорит окно.
        /// </summary>
        public const double NotableMiss = 100.0;

        /// <summary>Поворот плоскости меньше - отдельным узлом не делать, радианы (0,5°).</summary>
        private const double MinPlane = 0.5 * Math.PI / 180.0;

        /// <summary>
        /// Узлы отлёта с орбиты <paramref name="leg"/>: один, если разгон
        /// короткий или цепочка не дешевле, иначе цепочка. <c>null</c> - отлёта
        /// нет совсем (<paramref name="trouble"/> - почему).
        /// </summary>
        /// <param name="departure">Срок окна - к нему цепочка подгоняет отлёт.</param>
        /// <param name="arrival">Прибытие к цели.</param>
        /// <param name="earliest">Первый узел - не раньше.</param>
        /// <param name="stages">Ступени аппарата в порядке работы; <c>null</c> - не знаем, один узел.</param>
        /// <param name="apoapsisLimit">Предел апоцентра, м от центра: ниже спутников и внутри сферы влияния.</param>
        public static KickChain Plan(EjectionLeg leg, double departure, double arrival, double earliest,
            IList<BurnStage> stages, double apoapsisLimit, out EjectionTrouble trouble)
        {
            return Plan(leg, departure, arrival, earliest, stages, apoapsisLimit, null, out trouble);
        }

        /// <summary>
        /// То же; <paramref name="arrivalAt"/> - лучший прилёт при отлёте в данный момент: для цепочки, что улетает
        /// позже <paramref name="departure"/> больше чем на виток. <c>null</c> - прилёт только <paramref name="arrival"/>.
        /// </summary>
        public static KickChain Plan(EjectionLeg leg, double departure, double arrival, double earliest,
            IList<BurnStage> stages, double apoapsisLimit, Func<double, double> arrivalAt, out EjectionTrouble trouble)
        {
            EjectionPlan single = Launch.Ejection.Aim(leg, departure, arrival, earliest, out trouble);
            if (single == null)
            {
                return null;
            }
            Vec3 r, v;
            leg.Parking(single.BurnTime, out r, out v);
            var one = new KickChain { Ejection = single, Single = single.DeltaV.Length, Total = single.DeltaV.Length };
            one.Nodes.Add(new NodePlan(single.BurnTime, r, v, single.DeltaV));
            if (stages == null || stages.Count == 0)
            {
                return one;
            }

            Vec3 nowPosition, nowVelocity;
            leg.Parking(earliest, out nowPosition, out nowVelocity);
            OrbitShape orbit = OrbitShape.Of(nowPosition, nowVelocity, leg.FromMu, earliest);
            one.SingleLong = Predict(orbit, single, stages, out one.SingleOff, out one.SingleOffSpeed);
            one.Off = one.SingleOff;
            one.OffSpeed = one.SingleOffSpeed;
            bool enough;
            double half = Burn.StagedDuration(0.5 * one.Single, stages, out enough);
            double full = Burn.StagedDuration(one.Single, stages, out enough);
            if (!orbit.Closed || !Burn.IsLong(Burn.LongerSide(half, full), Vec3.Cross(r, v).Length / Vec3.Dot(r, r)))
            {
                return one;
            }

            EjectionTrouble chainTrouble;
            double leaves;
            KickChain chain = Build(leg, orbit, single, arrival, earliest, stages, apoapsisLimit, out leaves,
                out chainTrouble);
            if (arrivalAt != null && leaves - single.BurnTime > orbit.Period)
            {
                double fitted = arrivalAt(leaves);
                double ignored;
                EjectionTrouble fittedTrouble;
                KickChain later = Build(leg, orbit, single, fitted, earliest, stages, apoapsisLimit, out ignored,
                    out fittedTrouble);
                if (later != null && (chain == null || Cost(leg, later) < Cost(leg, chain)))
                {
                    chain = later;
                }
            }
            if (chain == null)
            {
                return one;
            }
            chain.Single = one.Single;
            chain.SingleLong = one.SingleLong;
            chain.SingleOff = one.SingleOff;
            chain.SingleOffSpeed = one.SingleOffSpeed;
            if (Cost(leg, chain) < Cost(leg, one))
            {
                return chain;
            }
            one.Rejected = double.IsNaN(chain.TotalLong) ? chain.Total : chain.TotalLong;
            return one;
        }

        /// <summary>
        /// Во что встанет отлёт, м/с: топливо разгонов с потерями (без модели - по узлам), промах долгого разгона
        /// (его придётся исправлять) и торможение у цели - у разных прилётов оно разное.
        /// </summary>
        private static double Cost(EjectionLeg leg, KickChain chain)
        {
            double fuel = !chain.IsChain ? chain.SingleLong : chain.TotalLong;
            if (double.IsNaN(fuel))
            {
                fuel = chain.Total;
            }
            double miss = double.IsNaN(chain.OffSpeed) ? 0.0 : chain.OffSpeed;
            return fuel + miss + Capture(leg, chain.Departure, chain.Ejection.Arrival);
        }

        /// <summary>Торможение у цели на низкую орбиту при перелёте с такими сроками, м/с; 0 - не посчитать.</summary>
        private static double Capture(EjectionLeg leg, double departure, double arrival)
        {
            if (leg.ToMu <= 0.0 || leg.ToPeriapsis <= 0.0 || !(arrival > departure))
            {
                return 0.0;
            }
            Vec3 r1, p1, r2, p2, v1, v2;
            leg.From(departure, out r1, out p1);
            leg.To(arrival, out r2, out p2);
            return Lambert.Solve(r1, r2, arrival - departure, leg.CenterMu, Vec3.Cross(r1, p1), out v1, out v2)
                ? WindowFinder.LowOrbitBurn((v2 - p2).Length, leg.ToMu, leg.ToPeriapsis)
                : 0.0;
        }

        /// <summary>
        /// Цепочка от орбиты <paramref name="orbit"/>; <c>null</c> - не построить или не нужна.
        /// <paramref name="leaves"/> - когда она вернётся к точке отлёта после разгонов, <c>NaN</c> - до этого не дошло.
        /// </summary>
        private static KickChain Build(EjectionLeg leg, OrbitShape orbit, EjectionPlan single, double arrival,
            double earliest, IList<BurnStage> stages, double apoapsisLimit, out double leaves,
            out EjectionTrouble trouble)
        {
            trouble = EjectionTrouble.None;
            leaves = double.NaN;
            double mu = orbit.Mu;

            // P - точка, где отлетал бы один узел; первый её проход не раньше earliest.
            Vec3 burnPosition, burnVelocity;
            leg.Parking(single.BurnTime, out burnPosition, out burnVelocity);
            Vec3 up = burnPosition / burnPosition.Length;
            double first = orbit.NextAnomaly(orbit.AnomalyOf(up), earliest);
            Vec3 point, velocity;
            orbit.StateAt(first, out point, out velocity);
            double radius = point.Length;
            double speed = velocity.Length;
            Vec3 along = velocity / speed;

            // Сколько разгонов: поровну до скорости в перицентре орбиты с апоцентром на пределе.
            bool raised = orbit.Apoapsis >= Raised * apoapsisLimit;
            if (!raised && apoapsisLimit < MinRaise * radius)
            {
                return null;
            }
            double top = Math.Sqrt(2.0 * mu * apoapsisLimit / (radius * (radius + apoapsisLimit)));
            int count = 0;
            double each = 0.0;
            if (!raised && top > speed)
            {
                double total = top - speed;
                for (int k = 1; k <= MaxKicks && count == 0; k++)
                {
                    if (Fits(k, total / k, speed, radius, stages))
                    {
                        count = k;
                    }
                }
                count = count == 0 ? MaxKicks : count;
                each = total / count;
            }

            // Периоды после разгонов: аппарат возвращается в P ровно через период.
            var periods = new double[count];
            double sum = 0.0;
            for (int k = 0; k < count; k++)
            {
                double u = speed + (k + 1) * each;
                double a = 1.0 / (2.0 / radius - u * u / mu);
                periods[k] = 2.0 * Math.PI * Math.Sqrt(a * a * a / mu);
                sum += periods[k];
            }
            // Проход P для первого разгона - чтобы отлёт пришёлся ближе к сроку.
            int turns = Math.Max(0, (int)Math.Round((single.BurnTime - sum - first) / orbit.Period));
            double t = first + turns * orbit.Period;

            var chain = new KickChain { Kicks = count };
            double current = speed;
            double kicked = 0.0;
            double lastStart = earliest;
            for (int k = 0; k < count; k++)
            {
                chain.Nodes.Add(new NodePlan(t, point, along * current, along * each));
                current += each;
                kicked += each;
                lastStart = t;
                t += periods[k];
            }
            OrbitShape last = count > 0 ? OrbitShape.Of(point, along * current, mu, lastStart) : orbit;
            chain.Apoapsis = last.Apoapsis;
            leaves = t;

            // Поворот плоскости напротив P: к плоскости гиперболы (P, v∞).
            Vec3 vInf;
            if (!Launch.Ejection.ExcessVelocity(leg.From, leg.To, leg.CenterMu, t, arrival, out vInf))
            {
                trouble = EjectionTrouble.NoTransfer;
                return null;
            }
            EjectionTrouble combinedTrouble;
            EjectionPlan combined = Aim(leg, last, t, arrival, lastStart + 1.0, out combinedTrouble);
            EjectionPlan eject = combined;
            OrbitShape parking = last;
            NodePlan plane = new NodePlan();
            bool turned = false;

            Vec3 normal = last.Normal / last.Normal.Length;
            Vec3 target = Vec3.Cross(point, vInf);
            target = target / target.Length;
            double across = last.NextAnomaly(last.AnomalyOf(up * -1.0), lastStart + 1.0);
            if (Vec3.Dot(normal, target) > 0.0 && across < t)
            {
                Vec3 opposite, slow;
                last.StateAt(across, out opposite, out slow);
                Vec3 axis = opposite / opposite.Length;
                double angle = Math.Atan2(Vec3.Dot(Vec3.Cross(normal, target), axis), Vec3.Dot(normal, target));
                if (Math.Abs(angle) >= MinPlane)
                {
                    Vec3 rotated = Rotate(slow, axis, angle);
                    OrbitShape after = OrbitShape.Of(opposite, rotated, mu, across);
                    EjectionTrouble separateTrouble;
                    EjectionPlan separate = Aim(leg, after, t, arrival, across + 1.0, out separateTrouble);
                    double turnCost = (rotated - slow).Length;
                    if (separate != null && (combined == null
                        || turnCost + separate.DeltaV.Length < combined.DeltaV.Length))
                    {
                        plane = new NodePlan(across, opposite, slow, rotated - slow);
                        eject = separate;
                        parking = after;
                        turned = true;
                    }
                }
            }
            if (eject == null)
            {
                trouble = combinedTrouble;
                return null;
            }
            if (turned)
            {
                chain.Nodes.Add(plane);
                chain.Plane = true;
            }

            Vec3 ejectPosition, ejectVelocity;
            parking.StateAt(eject.BurnTime, out ejectPosition, out ejectVelocity);
            chain.Nodes.Add(new NodePlan(eject.BurnTime, ejectPosition, ejectVelocity, eject.DeltaV));
            chain.Ejection = eject;
            chain.Total = 0.0;
            foreach (NodePlan node in chain.Nodes)
            {
                chain.Total += node.DeltaV.Length;
            }

            double before = chain.Total - eject.DeltaV.Length;
            double ejectLong = Predict(parking, eject, Burn.After(stages, before), out chain.Off, out chain.OffSpeed);
            chain.TotalLong = double.IsNaN(ejectLong) ? double.NaN : before + ejectLong;
            return chain;
        }

        /// <summary>
        /// Поместится ли каждый из <paramref name="count"/> разгонов по
        /// <paramref name="each"/> м/с: дольшая его часть от узла - до половины
        /// Δv или после (<see cref="Burn.LongerSide"/>, 2026-10-30), - не больше
        /// <see cref="KickAngle"/> у P. Время - по ступеням с учётом отданного
        /// раньше, угловая скорость - в конце разгона, наибольшая.
        /// </summary>
        private static bool Fits(int count, double each, double speed, double radius, IList<BurnStage> stages)
        {
            for (int i = 0; i < count; i++)
            {
                bool enough;
                double spent = i * each;
                double start = Burn.StagedDuration(spent, stages, out enough);
                double side = Burn.LongerSide(Burn.StagedDuration(spent + 0.5 * each, stages, out enough) - start,
                    Burn.StagedDuration(spent + each, stages, out enough) - start);
                double rate = (speed + (i + 1) * each) / radius;
                if (double.IsNaN(side) || side * rate > KickAngle)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Сколько потратит узел <paramref name="plan"/> на орбите
        /// <paramref name="orbit"/> с потерями долгого разгона (<see cref="LongBurn.Plan"/>);
        /// <c>NaN</c> - модель не сошлась. <paramref name="off"/> и <paramref name="offSpeed"/> - куда этот разгон
        /// уведёт вылет от плана: градусы и разность скоростей вылета, м/с. Модель подбирает начало только по
        /// направлению в плоскости орбиты; большая нормальная часть узла на долгой дуге поворачивает плоскость
        /// не так, как импульс.
        /// </summary>
        private static double Predict(OrbitShape orbit, EjectionPlan plan, IList<BurnStage> stages, out double off,
            out double offSpeed)
        {
            off = double.NaN;
            offSpeed = double.NaN;
            if (stages == null || stages.Count == 0)
            {
                return double.NaN;
            }
            Vec3 position, velocity;
            orbit.StateAt(plan.BurnTime, out position, out velocity);
            Vec3 planned = velocity + plan.DeltaV;
            bool enough;
            double half = Burn.StagedDuration(0.5 * plan.DeltaV.Length, stages, out enough);
            double start, duration, used;
            if (!LongBurn.Plan(orbit, position, planned, plan.NodeDeltaV, stages, plan.BurnTime - half, out start,
                out duration, out used))
            {
                return double.NaN;
            }

            Vec3 from, speed, endPosition, endVelocity;
            orbit.StateAt(start, out from, out speed);
            double flown, spent;
            Vec3 want, got;
            if (LongBurn.Fly(from, speed, orbit.Mu, plan.NodeDeltaV, Burn.Energy(position, planned, orbit.Mu), stages,
                    out endPosition, out endVelocity, out flown, out spent)
                && Outbound(position, planned, orbit.Mu, out want)
                && Outbound(endPosition, endVelocity, orbit.Mu, out got))
            {
                off = OrbitShape.Angle(want, got);
                offSpeed = (got - want).Length;
            }
            return used;
        }

        /// <summary>Скорость на бесконечности уходящей орбиты; <c>false</c> - орбита замкнута.</summary>
        private static bool Outbound(Vec3 position, Vec3 velocity, double mu, out Vec3 vInf)
        {
            vInf = new Vec3();
            double square = Vec3.Dot(velocity, velocity) - 2.0 * mu / position.Length;
            if (!(square > 0.0))
            {
                return false;
            }
            vInf = OrbitShape.Of(position, velocity, mu, 0.0).Far * Math.Sqrt(square);
            return true;
        }

        /// <summary>Узел отлёта с орбиты <paramref name="parking"/> - тот же перелёт, что у <paramref name="leg"/>.</summary>
        private static EjectionPlan Aim(EjectionLeg leg, OrbitShape parking, double departure, double arrival,
            double earliest, out EjectionTrouble trouble)
        {
            var from = new EjectionLeg
            {
                Parking = parking.StateAt,
                ParkingPeriod = parking.Period,
                FromMu = leg.FromMu,
                FromSphere = leg.FromSphere,
                From = leg.From,
                To = leg.To,
                ToMu = leg.ToMu,
                ToPeriapsis = leg.ToPeriapsis,
                CenterMu = leg.CenterMu,
                Satellites = leg.Satellites,
            };
            return Launch.Ejection.Aim(from, departure, arrival, earliest, out trouble);
        }

        /// <summary>Поворот вектора вокруг единичной оси на угол, радианы (формула Родрига).</summary>
        private static Vec3 Rotate(Vec3 vector, Vec3 axis, double angle)
        {
            double cos = Math.Cos(angle);
            double sin = Math.Sin(angle);
            return vector * cos + Vec3.Cross(axis, vector) * sin + axis * (Vec3.Dot(axis, vector) * (1.0 - cos));
        }
    }
}
