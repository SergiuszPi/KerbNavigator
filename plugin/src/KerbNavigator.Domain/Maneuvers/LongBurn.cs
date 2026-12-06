using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Долгий разгон в модели (2026-10-30): когда его начать и сколько он
    /// потратит. Исполнитель ведёт долгий разгон направлением узла
    /// относительно нынешней орбиты (<see cref="Ejection.FromNode"/>) до
    /// энергии плана (<see cref="LongBurnWatch"/>) - модель ведёт так же, по
    /// ступеням подряд.
    /// <para>
    /// Начало «за половину Δv до узла», как у короткого, долгому не годится:
    /// энергию разгон набирает тем быстрее, чем выше скорость, то есть к
    /// концу, и орбита выходит повёрнутой вперёд. У станции - 2 667 м/с за
    /// 1 234 с с низкой орбиты Кербина - направление выхода ушло бы на 49°.
    /// Поэтому начало подбирается так, чтобы орбита после разгона смотрела
    /// «вдаль» (<see cref="OrbitShape.Far"/>) туда же, куда по плану: сдвиг
    /// начала на dt поворачивает её примерно на угол, пройденный за dt, и
    /// секущие сходятся за несколько шагов.
    /// </para>
    /// </summary>
    public static class LongBurn
    {
        /// <summary>Шаг модели, с.</summary>
        public const double Step = 0.5;

        /// <summary>У плана эксцентриситет меньше - «вдаль» не определено, начало не подобрать.</summary>
        public const double MinEccentricity = 0.05;

        /// <summary>Предел модели: отдано столько Δv узла, а энергия плана не набрана, - разгон не кончится.</summary>
        public const double MaxOverrun = 3.0;

        /// <summary>Сошлось: «вдаль» расходится с планом меньше чем на столько, радианы (0,05°).</summary>
        private const double Tolerance = 0.05 * Math.PI / 180.0;

        private const int Iterations = 12;

        /// <summary>
        /// Начало долгого разгона, при котором орбита после него смотрит
        /// «вдаль» туда же, куда план узла; его длительность и расход.
        /// <c>false</c> - не подобрать: у плана нет «вдаль» (почти круговой),
        /// нынешняя орбита незамкнута, ступеням не хватает Δv, поиск не сошёлся.
        /// </summary>
        /// <param name="orbit">Нынешняя орбита аппарата.</param>
        /// <param name="planPosition">Положение в момент узла - в тех же осях.</param>
        /// <param name="planVelocity">Скорость по плану сразу после узла.</param>
        /// <param name="node">Импульс узла в его осях: наружу, нормаль, по ходу (<c>ManeuverNode.DeltaV</c>).</param>
        /// <param name="stages">Ступени в порядке работы, текущая первой.</param>
        /// <param name="guess">Начало за половину Δv до узла - отсюда поиск, секунды игрового времени.</param>
        /// <param name="start">Начало, секунды игрового времени.</param>
        /// <param name="duration">Сколько секунд продлится разгон.</param>
        /// <param name="used">Сколько Δv он потратит, м/с.</param>
        public static bool Plan(OrbitShape orbit, Vec3 planPosition, Vec3 planVelocity, Vec3 node,
            IList<BurnStage> stages, double guess, out double start, out double duration, out double used)
        {
            string why;
            return Plan(orbit, planPosition, planVelocity, node, stages, guess, out start, out duration, out used, out why);
        }

        /// <summary>
        /// То же, но с причиной отказа (2026-12-06): «Heights» дал долгий разгон 917 м/с, в журнале «потратит NaN», и из пяти
        /// мест, где модель молча возвращала <c>false</c>, не было видно, какое сработало.
        /// </summary>
        public static bool Plan(OrbitShape orbit, Vec3 planPosition, Vec3 planVelocity, Vec3 node,
            IList<BurnStage> stages, double guess, out double start, out double duration, out double used, out string why)
        {
            why = null;
            start = guess;
            duration = double.NaN;
            used = double.NaN;
            if (!orbit.Closed)
            {
                why = "нынешняя орбита незамкнута";
                return false;
            }
            if (stages == null || stages.Count == 0)
            {
                why = "ступеней с Δv нет";
                return false;
            }
            if (node.Length <= 0.0)
            {
                why = "узел нулевой";
                return false;
            }
            OrbitShape plan = OrbitShape.Of(planPosition, planVelocity, orbit.Mu, orbit.Time);
            if (plan.Eccentricity < MinEccentricity)
            {
                why = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "орбита по плану почти круговая (эксцентриситет {0:0.000}), «вдаль» не определено", plan.Eccentricity);
                return false;
            }
            Vec3 far = plan.Far;
            Vec3 normal = plan.Normal / plan.Normal.Length;
            double energy = Burn.Energy(planPosition, planVelocity, orbit.Mu);
            // Угловая скорость у узла |h| / r²: у вытянутой орбиты в перицентре она
            // в десятки раз больше средней по витку.
            double rate = orbit.Normal.Length / Vec3.Dot(planPosition, planPosition);

            double t = guess;
            double miss, time, spent;
            if (!Miss(orbit, t, node, energy, stages, far, normal, out miss, out time, out spent))
            {
                why = "модель разгона не кончилась с предполагаемого начала: ступеням не хватило Δv или отдано больше "
                    + MaxOverrun.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " Δv узла";
                return false;
            }
            double slope = rate;
            for (int i = 0; i < Iterations && Math.Abs(miss) >= Tolerance; i++)
            {
                // Вперёд «вдаль» ушло - начать раньше; за шаг - не больше радиана у узла.
                double limit = 1.0 / rate;
                double shift = Math.Max(-limit, Math.Min(limit, -miss / slope));
                double next = t + shift;
                double nextMiss, nextTime, nextSpent;
                if (!Miss(orbit, next, node, energy, stages, far, normal, out nextMiss, out nextTime, out nextSpent))
                {
                    why = "модель разгона не кончилась при подборе начала (сдвиг " + shift.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " с)";
                    return false;
                }
                // Наклон - поворот «вдаль» на секунду сдвига; не того знака - по угловой скорости.
                double secant = (nextMiss - miss) / (next - t);
                slope = secant > 0.0 && !double.IsInfinity(secant) ? secant : rate;
                t = next;
                miss = nextMiss;
                time = nextTime;
                spent = nextSpent;
            }
            if (Math.Abs(miss) >= Tolerance)
            {
                why = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "подбор начала не сошёлся за {0} шагов: промах {1:0.00}°", Iterations, miss * 180.0 / Math.PI);
                return false;
            }
            start = t;
            duration = time;
            used = spent;
            return true;
        }

        /// <summary>
        /// Долгий разгон в модели от положения и скорости в его начале: тяга -
        /// по ступеням подряд, масса убывает по расходу (тяга / Isp·g₀);
        /// направление - узла относительно нынешней орбиты; под конец тяга
        /// убывает (<see cref="Burn.Throttle"/>); конец - по
        /// <see cref="LongBurnWatch"/>, как у исполнителя. <c>false</c> - не
        /// кончился: ступеням не хватило Δv или отдано больше
        /// <see cref="MaxOverrun"/> Δv узла.
        /// </summary>
        public static bool Fly(Vec3 position, Vec3 velocity, double mu, Vec3 node, double planEnergy,
            IList<BurnStage> stages, out Vec3 endPosition, out Vec3 endVelocity, out double duration, out double used)
        {
            Vec3 r = position;
            Vec3 v = velocity;
            double deltaV = node.Length;
            var watch = new LongBurnWatch(Burn.Energy(r, v, mu), planEnergy, deltaV, v.Length, MaxOverrun * deltaV);
            duration = 0.0;
            used = 0.0;
            int index = 0;
            var stage = new BurnStage();
            double mass = 0.0;
            double propellant = 0.0;
            bool done = false;
            while (true)
            {
                if (propellant <= 0.0)
                {
                    if (index >= stages.Count)
                    {
                        break;
                    }
                    stage = stages[index++];
                    mass = stage.StartMass;
                    propellant = stage.Thrust > 0.0 && stage.Isp > 0.0 && mass > 0.0
                        ? mass * (1.0 - Math.Exp(-stage.DeltaV / (stage.Isp * Burn.G0)))
                        : 0.0;
                    continue;
                }

                double full = stage.Thrust / mass;
                double energy = Burn.Energy(r, v, mu);
                double throttle = Burn.Throttle(watch.Remaining(energy, v.Length), full);
                BurnVerdict verdict = watch.Step(energy, full * throttle * Step, Step, throttle);
                if (verdict != BurnVerdict.Burning)
                {
                    done = verdict == BurnVerdict.Done;
                    break;
                }

                Vec3 push = Ejection.FromNode(r, v, node);
                push = push * (full * throttle / push.Length);
                // Средняя точка: ускорение в начале шага и в его середине.
                Vec3 a1 = push - r * (mu / Math.Pow(r.Length, 3));
                Vec3 rMid = r + v * (0.5 * Step);
                Vec3 vMid = v + a1 * (0.5 * Step);
                Vec3 a2 = push - rMid * (mu / Math.Pow(rMid.Length, 3));
                r = r + vMid * Step;
                v = v + a2 * Step;

                double burned = stage.Thrust * throttle / (stage.Isp * Burn.G0) * Step;
                mass -= burned;
                propellant -= burned;
                used += full * throttle * Step;
                duration += Step;
            }
            endPosition = r;
            endVelocity = v;
            return done;
        }

        /// <summary>
        /// Разгон с начала <paramref name="start"/>: на какой угол «вдаль» его
        /// орбиты ушло от плана вокруг нормали плана, радианы; больше нуля -
        /// вперёд по ходу. <c>false</c> - разгон не кончился.
        /// </summary>
        private static bool Miss(OrbitShape orbit, double start, Vec3 node, double energy, IList<BurnStage> stages,
            Vec3 far, Vec3 normal, out double miss, out double duration, out double used)
        {
            miss = double.NaN;
            Vec3 position, velocity, endPosition, endVelocity;
            orbit.StateAt(start, out position, out velocity);
            if (!Fly(position, velocity, orbit.Mu, node, energy, stages, out endPosition, out endVelocity,
                out duration, out used))
            {
                return false;
            }
            Vec3 got = OrbitShape.Of(endPosition, endVelocity, orbit.Mu, start + duration).Far;
            miss = Math.Atan2(Vec3.Dot(Vec3.Cross(far, got), normal), Vec3.Dot(far, got));
            return true;
        }
    }
}
