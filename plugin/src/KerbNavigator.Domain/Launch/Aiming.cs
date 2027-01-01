using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>Сближение пути с целью: момент и расстояние между центрами, м.</summary>
    internal struct ApproachPass
    {
        public double Time;
        public double Distance;
    }

    /// <summary>
    /// Наведение по коническим сечениям - общее у узла разгона
    /// (<see cref="Ejection.Aim"/>) и узла коррекции в пути
    /// (<see cref="Correction.Plan"/>, 2026-10-27). Путь после импульса считается
    /// так же, как его ведёт игра: внутри сферы тела отлёта - гипербола до
    /// границы, там к положению и скорости прибавляются положение и скорость
    /// тела, дальше - коническое сечение вокруг центра. Аппарат уже вокруг
    /// центра (<see cref="EjectionLeg.From"/> - <c>null</c>) - сразу оно.
    /// </summary>
    internal static class Aiming
    {
        /// <summary>Промах, при котором наведение останавливается, м.</summary>
        public const double Tolerance = 1000.0;

        /// <summary>Шаг разностей для якобиана наведения, м/с.</summary>
        private const double Probe = 0.01;

        /// <summary>Точек, по которым ищется сближение с целью.</summary>
        private const int ApproachSamples = 4000;

        /// <summary>Сколько раз Ламберт повторяется из новой точки выхода и докуда подбирается скорость на ней, м/с.</summary>
        private const int ExitRounds = 3;
        private const double ExitTolerance = 0.001;

        /// <summary>
        /// Импульс <paramref name="dv"/> уточняется так, чтобы в момент
        /// <paramref name="arrival"/> аппарат был в точке прицеливания у цели.
        /// Ньютон по трём составляющим импульса; якобиан - разностями, шаг,
        /// который не уменьшил промах, делится пополам. Точка прицеливания
        /// зависит от скорости подлёта, поэтому проходов два: второй - со
        /// скоростью уже уточнённого пути. Возвращает оставшийся промах, м;
        /// <c>NaN</c> - путь не выходит из сферы тела отлёта или выходит позже
        /// прибытия. Импульс меняется, даже если до допуска не дошли: промах
        /// только уменьшается.
        /// </summary>
        public static double Refine(EjectionLeg leg, double burnTime, Vec3 r, Vec3 v, double arrival, Vec3 north,
            ref Vec3 dv)
        {
            Vec3 target, targetSpeed;
            leg.To(arrival, out target, out targetSpeed);

            double missed = double.NaN;
            for (int pass = 0; pass < 2; pass++)
            {
                Vec3 reach, speed;
                if (!Arrive(leg, burnTime, r, v + dv, arrival, out reach, out speed))
                {
                    break;
                }
                Vec3 aim = target + Offset(leg, speed - targetSpeed, north, target);
                missed = Newton(leg, burnTime, r, v, arrival, aim, reach - aim, ref dv);
            }
            return missed;
        }

        /// <summary>Наведение сошлось: промах в пределах допуска или двадцатой доли перицентра у цели.</summary>
        public static bool Converged(EjectionLeg leg, double miss)
        {
            return !double.IsNaN(miss) && miss <= Math.Max(Tolerance, 0.05 * leg.ToPeriapsis);
        }

        /// <summary>
        /// Где аппарат в момент <paramref name="arrival"/>, если после импульса
        /// он летит, как его ведёт игра. <paramref name="r"/>, <paramref name="v"/>
        /// - относительно тела отлёта, а если его нет - относительно центра.
        /// </summary>
        public static bool Arrive(EjectionLeg leg, double burnTime, Vec3 r, Vec3 v, double arrival,
            out Vec3 position, out Vec3 velocity)
        {
            position = new Vec3();
            velocity = new Vec3();
            double start;
            Vec3 around, aroundSpeed;
            if (!LeaveSphere(leg, burnTime, r, v, out start, out around, out aroundSpeed) || start >= arrival)
            {
                return false;
            }
            Conic.Propagate(around, aroundSpeed, leg.CenterMu, arrival - start, out position, out velocity);
            return true;
        }

        /// <summary>
        /// Когда и где путь выходит к центру: граница сферы тела отлёта, а без
        /// него - сам момент импульса. Положение и скорость - вокруг центра.
        /// </summary>
        public static bool LeaveSphere(EjectionLeg leg, double burnTime, Vec3 r, Vec3 v,
            out double time, out Vec3 position, out Vec3 velocity)
        {
            if (leg.From == null)
            {
                time = burnTime;
                position = r;
                velocity = v;
                return true;
            }

            time = double.NaN;
            position = new Vec3();
            velocity = new Vec3();

            // Со спутника тела отлёта (2026-11-04): сначала граница его сферы - там к
            // положению и скорости прибавляются его, дальше путь такой же, как с тела отлёта.
            if (leg.Moon != null)
            {
                double fromMoon = Conic.TimeToRadius(r, v, leg.MoonMu, leg.MoonSphere);
                if (double.IsNaN(fromMoon))
                {
                    return false;
                }
                Vec3 rm, vm, moon, moonSpeed;
                Conic.Propagate(r, v, leg.MoonMu, fromMoon, out rm, out vm);
                burnTime += fromMoon;
                leg.Moon(burnTime, out moon, out moonSpeed);
                r = moon + rm;
                v = moonSpeed + vm;
            }

            double exit = Conic.TimeToRadius(r, v, leg.FromMu, leg.FromSphere);
            if (double.IsNaN(exit))
            {
                return false;
            }
            Vec3 rx, vx, body, bodySpeed;
            Conic.Propagate(r, v, leg.FromMu, exit, out rx, out vx);
            leg.From(burnTime + exit, out body, out bodySpeed);
            time = burnTime + exit;
            position = body + rx;
            velocity = bodySpeed + vx;
            return true;
        }

        /// <summary>
        /// Импульс, после которого аппарат в момент <paramref name="arrival"/> у центра цели, - по задаче
        /// Ламберта: начальное приближение для <see cref="Refine"/>, Ньютон от него не срывается.
        /// Вокруг центра это сразу ответ. В сфере тела отлёта (2026-12-16) Ламберт даёт скорость в
        /// точке выхода, и импульс подбирается под неё; точка выхода от импульса сдвигается, поэтому
        /// так несколько раз. <c>false</c> - решения нет.
        /// </summary>
        public static bool FromLambert(EjectionLeg leg, double burnTime, Vec3 r, Vec3 v, double arrival, out Vec3 dv)
        {
            dv = new Vec3();
            Vec3 target, targetSpeed;
            leg.To(arrival, out target, out targetSpeed);

            for (int round = 0; round < ExitRounds; round++)
            {
                double start;
                Vec3 position, velocity, v1, v2;
                if (!LeaveSphere(leg, burnTime, r, v + dv, out start, out position, out velocity) || start >= arrival
                    || !Lambert.Solve(position, target, arrival - start, leg.CenterMu, Vec3.Cross(position, velocity), out v1, out v2))
                {
                    return false;
                }
                if (leg.From == null)
                {
                    dv = v1 - v;
                    return true;
                }
                if (!ReachExit(leg, burnTime, r, v, v1, ref dv))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Ньютоном подбирает импульс, при котором на выходе к центру скорость равна <paramref name="wanted"/>.</summary>
        private static bool ReachExit(EjectionLeg leg, double burnTime, Vec3 r, Vec3 v, Vec3 wanted, ref Vec3 dv)
        {
            Vec3 miss;
            if (!ExitMiss(leg, burnTime, r, v + dv, wanted, out miss))
            {
                return false;
            }
            for (int i = 0; i < 20 && miss.Length > ExitTolerance; i++)
            {
                Vec3 mx, my, mz, step;
                if (!ExitMiss(leg, burnTime, r, v + dv + new Vec3(Probe, 0, 0), wanted, out mx)
                    || !ExitMiss(leg, burnTime, r, v + dv + new Vec3(0, Probe, 0), wanted, out my)
                    || !ExitMiss(leg, burnTime, r, v + dv + new Vec3(0, 0, Probe), wanted, out mz)
                    || !Solve((mx - miss) / Probe, (my - miss) / Probe, (mz - miss) / Probe, miss * -1.0, out step))
                {
                    break;
                }

                bool better = false;
                for (int half = 0; half < 12 && !better; half++)
                {
                    Vec3 trial;
                    if (ExitMiss(leg, burnTime, r, v + dv + step, wanted, out trial) && trial.Length < miss.Length)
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
            return true;
        }

        private static bool ExitMiss(EjectionLeg leg, double burnTime, Vec3 r, Vec3 v, Vec3 wanted, out Vec3 miss)
        {
            double start;
            Vec3 position, velocity;
            bool ok = LeaveSphere(leg, burnTime, r, v, out start, out position, out velocity);
            miss = velocity - wanted;
            return ok;
        }

        /// <summary>
        /// Сближения пути с целью после выхода к центру, по времени. Окно поиска - два оборота цели
        /// с того момента, как путь дошёл до пояса её орбиты (<see cref="Reach"/>), и не дальше
        /// витка пути, если он замкнут. В окне 4 000 точек, у каждого местного минимума расстояния
        /// - золотое сечение; приближение к концу окна тоже считается сближением. Первый вход в
        /// сферу цели и есть встреча: дальше путь ведёт уже она, поэтому список на нём кончается,
        /// а прошлые сближения из него убираются. <c>null</c> - путь к центру не выходит.
        /// <para>
        /// До 2026-11-04 окно шло от выхода к центру. С Лейта к Мохо оно кончалось на 205-х сутках
        /// при перелёте 701: сближением считалась точка в 52 Гм от цели, и узел на верном пути
        /// выходил 6 733 м/с. Теперь в окне не больше трёх оборотов цели, и на оборот не меньше
        /// 1 300 точек. Отсчёт в сферу может и не попасть: у Мохо между ними 12–28 Мм при сфере
        /// 9,6. Поэтому берётся не лучший отсчёт, а минимум у каждого прохода.
        /// </para>
        /// </summary>
        public static List<ApproachPass> Passes(EjectionLeg leg, double burnTime, Vec3 r, Vec3 v)
        {
            double start;
            Vec3 position, velocity;
            if (!LeaveSphere(leg, burnTime, r, v, out start, out position, out velocity))
            {
                return null;
            }

            Vec3 target, targetSpeed;
            leg.To(start, out target, out targetSpeed);
            OrbitShape path = OrbitShape.Of(position, velocity, leg.CenterMu, 0.0);
            OrbitShape goal = OrbitShape.Of(target, targetSpeed, leg.CenterMu, 0.0);
            if (double.IsNaN(goal.Period))
            {
                return null;
            }

            double reach = Reach(path, goal);
            double first = start + Math.Max(0.0, reach - goal.Period);
            double last = reach + 2.0 * goal.Period;
            if (path.Closed)
            {
                last = Math.Min(path.Period, last);
            }
            double step = (start + last - first) / ApproachSamples;
            double sphere = leg.ToMu > 0.0 ? goal.SemiMajorAxis * Math.Pow(leg.ToMu / leg.CenterMu, 0.4) : 0.0;

            var passes = new List<ApproachPass>();
            double nearest = double.MaxValue;
            double nearestAt = first + step;
            double before = Gap(leg, start, position, velocity, first);
            double now = Gap(leg, start, position, velocity, first + step);
            for (int k = 1; k <= ApproachSamples; k++)
            {
                double t = first + k * step;
                // За краем окна считать незачем: к Муне с апоцентром за её орбитой встреча на 18-м
                // часу при витке в 17, и без этого брался проход на 6-м часу, 10 500 км, с поправкой
                // 607 м/с вместо 15 (2026-11-04).
                double next = k < ApproachSamples ? Gap(leg, start, position, velocity, t + step) : double.MaxValue;
                if (now < nearest)
                {
                    nearest = now;
                    nearestAt = t;
                }
                if (now <= before && now < next)
                {
                    ApproachPass pass = Closest(leg, start, position, velocity, t, step);
                    if (pass.Distance <= sphere)
                    {
                        passes.Clear();
                        passes.Add(pass);
                        return passes;
                    }
                    passes.Add(pass);
                }
                before = now;
                now = next;
            }
            if (passes.Count == 0)
            {
                // Минимума нет: путь от цели только уходит.
                passes.Add(Closest(leg, start, position, velocity, nearestAt, step));
            }
            return passes;
        }

        /// <summary>
        /// Встреча или, если её нет, самое близкое сближение (<see cref="Passes"/>).
        /// Возвращает момент, <c>NaN</c> - путь к центру не выходит.
        /// </summary>
        public static double Approach(EjectionLeg leg, double burnTime, Vec3 r, Vec3 v, out double distance)
        {
            distance = double.NaN;
            List<ApproachPass> passes = Passes(leg, burnTime, r, v);
            if (passes == null)
            {
                return double.NaN;
            }
            ApproachPass nearest = Nearest(passes);
            distance = nearest.Distance;
            return nearest.Time;
        }

        /// <summary>Самое близкое из сближений.</summary>
        public static ApproachPass Nearest(List<ApproachPass> passes)
        {
            ApproachPass nearest = passes[0];
            foreach (ApproachPass pass in passes)
            {
                if (pass.Distance < nearest.Distance)
                {
                    nearest = pass;
                }
            }
            return nearest;
        }

        /// <summary>
        /// Через сколько секунд путь доходит до пояса орбиты цели, от её перицентра до апоцентра.
        /// Раньше встречи не бывает: у цели, которая быстрее пути, этого момента и надо ждать.
        /// Не доходит - до ближайшей к поясу точки пути. Уже в поясе или уходит от него насовсем - ноль.
        /// </summary>
        private static double Reach(OrbitShape path, OrbitShape goal)
        {
            double radius = path.Position.Length;
            double time = 0.0;
            if (radius > goal.Apoapsis)
            {
                time = path.Periapsis < goal.Apoapsis ? path.NextDescent(goal.Apoapsis, 0.0) : path.NextPeriapsis(0.0);
            }
            else if (radius < goal.Periapsis)
            {
                time = path.Apoapsis > goal.Periapsis
                    ? Conic.TimeToRadius(path.Position, path.Velocity, path.Mu, goal.Periapsis)
                    : path.NextApoapsis(0.0);
            }
            return double.IsNaN(time) ? 0.0 : time;
        }

        /// <summary>Золотое сечение в двух шагах вокруг отсчёта <paramref name="t"/>, не раньше выхода к центру.</summary>
        private static ApproachPass Closest(EjectionLeg leg, double start, Vec3 position, Vec3 velocity, double t, double step)
        {
            double lo = Math.Max(start, t - step);
            double hi = t + step;
            for (int i = 0; i < 60; i++)
            {
                double t1 = lo + 0.382 * (hi - lo);
                double t2 = lo + 0.618 * (hi - lo);
                if (Gap(leg, start, position, velocity, t1) < Gap(leg, start, position, velocity, t2))
                {
                    hi = t2;
                }
                else
                {
                    lo = t1;
                }
            }
            double when = 0.5 * (lo + hi);
            return new ApproachPass { Time = when, Distance = Gap(leg, start, position, velocity, when) };
        }

        /// <summary>Ньютон к точке <paramref name="aim"/>; возвращает оставшийся промах, м.</summary>
        private static double Newton(EjectionLeg leg, double burnTime, Vec3 r, Vec3 v, double arrival, Vec3 aim,
            Vec3 miss, ref Vec3 dv)
        {
            for (int i = 0; i < 12 && miss.Length > Tolerance; i++)
            {
                Vec3 mx, my, mz;
                if (!Miss(leg, burnTime, r, v, dv + new Vec3(Probe, 0, 0), arrival, aim, out mx)
                    || !Miss(leg, burnTime, r, v, dv + new Vec3(0, Probe, 0), arrival, aim, out my)
                    || !Miss(leg, burnTime, r, v, dv + new Vec3(0, 0, Probe), arrival, aim, out mz))
                {
                    break;
                }
                Vec3 step;
                if (!Solve((mx - miss) / Probe, (my - miss) / Probe, (mz - miss) / Probe, miss * -1.0, out step))
                {
                    break;
                }

                bool better = false;
                for (int half = 0; half < 8 && !better; half++)
                {
                    Vec3 trial;
                    if (Miss(leg, burnTime, r, v, dv + step, arrival, aim, out trial) && trial.Length < miss.Length)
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
            return miss.Length;
        }

        /// <summary>
        /// Точка прицеливания - не центр цели, а мимо него на прицельное
        /// расстояние b = r_p·√(1 + 2μ/(r_p·v∞²)): тогда перицентр у цели - на
        /// низкой орбите, а не под поверхностью. Сторона - та, с которой облёт
        /// идёт в ту же сторону, что <paramref name="north"/> (r × v тела отлёта
        /// или цели вокруг центра): орбита у цели получится прямой.
        /// </summary>
        private static Vec3 Offset(EjectionLeg leg, Vec3 relative, Vec3 north, Vec3 target)
        {
            double speed = relative.Length;
            if (leg.ToPeriapsis <= 0.0 || leg.ToMu <= 0.0 || speed <= 0.0)
            {
                return new Vec3();
            }
            double b = leg.ToPeriapsis * Math.Sqrt(1.0 + 2.0 * leg.ToMu / (leg.ToPeriapsis * speed * speed));
            Vec3 side = Vec3.Cross(relative, north);
            if (side.Length <= 1e-9 * speed * north.Length)
            {
                side = Vec3.Cross(relative, new Vec3(1.0, 0.0, 0.0));
                if (side.Length <= 1e-9 * speed)
                {
                    side = Vec3.Cross(relative, new Vec3(0.0, 1.0, 0.0));
                }
            }
            side = side / side.Length;
            if (leg.Level.Length > 0.0)
            {
                side = Levelled(side, Vec3.Cross(relative / speed, side), leg.Level / leg.Level.Length, target, b);
            }
            return side * b;
        }

        /// <summary>
        /// Сторона пролёта, при которой точка прицела ближе всего к плоскости с нормалью <paramref name="normal"/>,
        /// из двух таких - та, что ближе к прямому облёту <paramref name="prograde"/>. <paramref name="across"/> -
        /// второй орт картинной плоскости.
        /// </summary>
        private static Vec3 Levelled(Vec3 prograde, Vec3 across, Vec3 normal, Vec3 target, double b)
        {
            double c1 = Vec3.Dot(prograde, normal);
            double c2 = Vec3.Dot(across, normal);
            double reach = Math.Sqrt(c1 * c1 + c2 * c2);
            if (reach < 1e-9)
            {
                return prograde;
            }
            double wanted = Math.Max(-reach, Math.Min(reach, -Vec3.Dot(target, normal) / b));
            double middle = Math.Atan2(c2, c1);
            double half = Math.Acos(wanted / reach);
            double angle = Math.Cos(middle + half) >= Math.Cos(middle - half) ? middle + half : middle - half;
            return prograde * Math.Cos(angle) + across * Math.Sin(angle);
        }

        private static bool Miss(EjectionLeg leg, double burnTime, Vec3 r, Vec3 v, Vec3 dv, double arrival, Vec3 aim,
            out Vec3 miss)
        {
            Vec3 position, velocity;
            bool ok = Arrive(leg, burnTime, r, v + dv, arrival, out position, out velocity);
            miss = position - aim;
            return ok;
        }

        /// <summary>Система 3×3 по Крамеру: столбцы <paramref name="a"/>, <paramref name="b"/>, <paramref name="c"/>.</summary>
        public static bool Solve(Vec3 a, Vec3 b, Vec3 c, Vec3 rhs, out Vec3 x)
        {
            double det = Vec3.Dot(a, Vec3.Cross(b, c));
            if (Math.Abs(det) < 1e-300 || double.IsNaN(det))
            {
                x = new Vec3();
                return false;
            }
            x = new Vec3(
                Vec3.Dot(rhs, Vec3.Cross(b, c)) / det,
                Vec3.Dot(a, Vec3.Cross(rhs, c)) / det,
                Vec3.Dot(a, Vec3.Cross(b, rhs)) / det);
            return true;
        }

        /// <summary>Расстояние пути до цели в момент <paramref name="t"/>; путь задан у центра с момента <paramref name="start"/>.</summary>
        private static double Gap(EjectionLeg leg, double start, Vec3 position, Vec3 velocity, double t)
        {
            Vec3 p, q, target, targetSpeed;
            Conic.Propagate(position, velocity, leg.CenterMu, t - start, out p, out q);
            leg.To(t, out target, out targetSpeed);
            return (p - target).Length;
        }
    }
}
