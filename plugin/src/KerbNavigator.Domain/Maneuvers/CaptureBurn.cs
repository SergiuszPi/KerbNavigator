using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Долгое торможение с гиперболы (2026-12-23). После быстрого перелёта аппарат приходит к цели на нескольких км/с, и
    /// захват длится минуты. Прежде он начинался за половину Δv до узла и тянул по остатку узла в мировых осях: у Дреса
    /// с 6 км/с при 10 м/с² вместо 100 × 100 км выходило 48 × 209, у Мохо с 8 км/с при 3 м/с² перицентр уходил под
    /// поверхность. <see cref="LongBurn"/> здесь не годится: он подбирает одно начало по направлению «вдаль», а у круговой
    /// орбиты его нет.
    /// <para>
    /// Тяга идёт направлением узла относительно нынешней орбиты, довёрнутым в её плоскости на угол <c>pitch</c> (больше
    /// нуля - наружу). Конец разгона - по энергии плана, поэтому размер орбиты верен всегда, а два неизвестных подбираются
    /// так, чтобы совпал и вектор эксцентриситета, то есть форма и поворот. До разгона это начало и угол, в разгоне -
    /// доля тяги и угол: так выбираются и ошибка тяги, и позднее начало.
    /// </para>
    /// </summary>
    public static class CaptureBurn
    {
        /// <summary>Шаг модели, с.</summary>
        public const double Step = 0.5;

        /// <summary>Сошлось: эксцентриситет расходится с планом меньше чем на столько.</summary>
        public const double Tolerance = 5e-4;

        /// <summary>Доворот не больше, радианы: дальше тяга уже не тормозит, а поднимает.</summary>
        public const double MaxPitch = 60.0 * Math.PI / 180.0;

        /// <summary>За столько секунд до конца угол больше не пересчитывать: орбиту он уже не меняет, а решение скачет.</summary>
        public const double Freeze = 4.0;

        /// <summary>
        /// Доля тяги, с которой торможение задумано; остальное - резерв (2026-12-23). Опоздать или недотянуть с гиперболы
        /// нельзя: при 3 м/с², тяге −3 % и начале на 5 с позже аппарат с 6 км/с задевал поверхность Дреса. Полная тяга при
        /// раннем начале тоже спасала, но лишнее уходило вбок, до 387 м/с. Совет держать перицентр выше стоял в справке,
        /// автор: «справку никто не читает».
        /// </summary>
        public const double Margin = 0.95;

        /// <summary>Меньше этой доли тягу не сбавлять: аппарат так рано не начинает, это решение не то.</summary>
        public const double MinShare = 0.5;

        private const int Iterations = 25;

        // С чего начинать поиск, если с нуля он не сошёлся: сдвиг начала (в радианах у узла) и угол.
        private static readonly double[][] Starts =
        {
            new[] { 0.0, 0.0 }, new[] { 0.0, 0.05 }, new[] { 0.5, 0.0 }, new[] { -0.5, 0.05 }, new[] { 1.5, 0.0 },
            new[] { 0.0, 0.15 }, new[] { -1.0, 0.15 },
        };

        /// <summary>Торможение ли это с гиперболы на замкнутую орбиту.</summary>
        public static bool Applies(OrbitShape orbit, OrbitShape plan)
        {
            return !orbit.Closed && plan.Closed;
        }

        /// <summary>Угловая скорость у узла на орбите плана, рад/с.</summary>
        public static double Rate(OrbitShape plan)
        {
            return plan.Normal.Length / Vec3.Dot(plan.Position, plan.Position);
        }

        /// <summary>Направление тяги: узел относительно нынешней орбиты, довёрнутый наружу на <paramref name="pitch"/>.</summary>
        public static Vec3 Aim(Vec3 position, Vec3 velocity, Vec3 node, double pitch)
        {
            // В долях узла: X - наружу, Z - по ходу. Торможение - Z < 0, доворот наружу прибавляет X.
            double plane = Math.Sqrt(node.X * node.X + node.Z * node.Z);
            double angle = Math.Atan2(node.X, -node.Z) + Math.Max(-MaxPitch, Math.Min(MaxPitch, pitch));
            var turned = new Vec3(plane * Math.Sin(angle), node.Y, -plane * Math.Cos(angle));
            Vec3 aim = Ejection.FromNode(position, velocity, turned);
            return aim / aim.Length;
        }

        /// <summary>
        /// Начало и угол торможения до его начала. <c>false</c> - не подобрать, <paramref name="why"/> говорит почему.
        /// </summary>
        /// <param name="guess">Начало за половину Δv до узла, секунды игрового времени.</param>
        public static bool Plan(OrbitShape orbit, OrbitShape plan, Vec3 node, IList<BurnStage> stages, double guess,
            out double start, out double pitch, out End end, out string why)
        {
            end = new End();
            double[] x = { 0.0, 0.0 };
            why = null;
            // Секунды начала и радианы угла - одного порядка: угол, на который аппарат уходит у узла.
            double rate = Rate(plan);
            bool found = false;

            foreach (double[] from in Starts)
            {
                x[0] = from[0];
                x[1] = from[1];
                found = Solve(plan, x, (a, b) =>
                {
                    Vec3 r, v;
                    orbit.StateAt(guess + a / rate, out r, out v);
                    return Fly(r, v, plan, node, stages, Margin, b, 0.0);
                }, ref end, out why);
                if (found)
                {
                    break;
                }
            }
            start = guess + x[0] / rate;
            pitch = x[1];
            return found;
        }

        /// <summary>
        /// Доля тяги и угол из нынешнего положения - в разгоне. На входе прежние, с них поиск. Полной тяги мало - тяга
        /// полная, а подбираются угол и скорость его изменения. <c>false</c> - не подобрать, прежние остаются.
        /// <paramref name="left"/> - сколько ещё тормозить, с.
        /// </summary>
        public static bool Correct(Vec3 position, Vec3 velocity, OrbitShape plan, Vec3 node, IList<BurnStage> stages,
            ref double share, ref double pitch, ref double rate, out double left)
        {
            left = double.NaN;
            End now = Fly(position, velocity, plan, node, stages, share, pitch, rate);
            if (!now.Done)
            {
                return false;
            }
            left = now.Duration;
            if (left < Freeze)
            {
                return false;
            }
            double time = left;
            var end = new End();
            string why;
            double[] x = { share, pitch };
            if (Solve(plan, x, (a, b) => Fly(position, velocity, plan, node, stages, a, b, 0.0), ref end, out why)
                && x[0] <= 1.0 && x[0] >= MinShare)
            {
                share = x[0];
                pitch = x[1];
                rate = 0.0;
                left = end.Duration;
                return true;
            }

            x = new[] { pitch, rate * time };
            if (!Solve(plan, x, (a, b) => Fly(position, velocity, plan, node, stages, 1.0, a, b / time), ref end, out why))
            {
                return false;
            }
            share = 1.0;
            pitch = x[0];
            rate = x[1] / time;
            left = end.Duration;
            return true;
        }

        /// <summary>Чем кончилось торможение в модели.</summary>
        public struct End
        {
            public bool Done;
            public Vec3 Position;
            public Vec3 Velocity;
            public double Duration;
            public double Used;

            /// <summary>Угол, пройденный вокруг тела, радианы.</summary>
            public double Arc;

            /// <summary>Наименьшее расстояние от центра за торможение, м.</summary>
            public double Lowest;
        }

        /// <summary>
        /// Торможение в модели с долей тяги <paramref name="share"/> и углом pitch + rate·t: ступени подряд, конец по энергии
        /// плана.
        /// </summary>
        public static End Fly(Vec3 position, Vec3 velocity, OrbitShape plan, Vec3 node, IList<BurnStage> stages,
            double share, double pitch, double rate)
        {
            share = Math.Max(0.1, share);
            double mu = plan.Mu;
            double target = -mu / (2.0 * plan.SemiMajorAxis);
            double budget = LongBurn.MaxOverrun * node.Length;
            Vec3 r = position;
            Vec3 v = velocity;
            var end = new End { Lowest = r.Length };
            foreach (BurnStage stage in stages)
            {
                if (stage.Thrust <= 0.0 || stage.Isp <= 0.0 || stage.StartMass <= 0.0)
                {
                    continue;
                }
                double exhaust = stage.Isp * Burn.G0;
                double mass = stage.StartMass;
                double dry = mass * Math.Exp(-stage.DeltaV / exhaust);
                while (mass > dry)
                {
                    double gap = (Burn.Energy(r, v, mu) - target) / v.Length;
                    if (gap <= 0.02)
                    {
                        end.Done = true;
                        end.Position = r;
                        end.Velocity = v;
                        return end;
                    }
                    if (end.Used > budget)
                    {
                        return end;
                    }
                    double angle = pitch + rate * end.Duration;

                    double full = share * stage.Thrust / mass;
                    // Последний шаг - ровно до конца: иначе эксцентриситет дрожал бы от целого числа шагов.
                    double dt = Math.Min(Step, gap / (full * Math.Max(0.1, Math.Cos(angle))));
                    Vec3 a1 = Aim(r, v, node, angle) * full - r * (mu / Math.Pow(r.Length, 3));
                    Vec3 rMid = r + v * (0.5 * dt);
                    Vec3 vMid = v + a1 * (0.5 * dt);
                    Vec3 a2 = Aim(rMid, vMid, node, angle) * full - rMid * (mu / Math.Pow(rMid.Length, 3));
                    Vec3 before = r;
                    r = r + vMid * dt;
                    v = v + a2 * dt;
                    end.Arc += Math.Atan2(Vec3.Cross(before, r).Length, Vec3.Dot(before, r));
                    mass -= share * stage.Thrust / exhaust * dt;
                    end.Used += full * dt;
                    end.Duration += dt;
                    end.Lowest = Math.Min(end.Lowest, r.Length);
                }
            }
            return end;
        }

        private static Vec3 Eccentricity(Vec3 r, Vec3 v, double mu)
        {
            return (r * (Vec3.Dot(v, v) - mu / r.Length) - v * Vec3.Dot(r, v)) / mu;
        }

        /// <summary>Ньютон по двум неизвестным с делением шага: промах - вектор эксцентриситета в плоскости плана.</summary>
        private static bool Solve(OrbitShape plan, double[] x, Func<double, double, End> fly, ref End end, out string why)
        {
            why = null;
            Vec3 p = plan.Position / plan.Position.Length;
            Vec3 q = Vec3.Cross(plan.Normal, p);
            q = q / q.Length;
            Vec3 goal = Eccentricity(plan.Position, plan.Velocity, plan.Mu);
            const double Probe = 1e-4;

            double fx, fy;
            end = fly(x[0], x[1]);
            if (!end.Done)
            {
                why = "модель торможения не кончилась: ступеням не хватило Δv";
                return false;
            }
            Miss(end, plan.Mu, goal, p, q, out fx, out fy);
            double miss = Math.Sqrt(fx * fx + fy * fy);
            for (int i = 0; i < Iterations && miss >= Tolerance; i++)
            {
                double ax, ay, bx, by;
                End a = fly(x[0] + Probe, x[1]);
                End b = fly(x[0], x[1] + Probe);
                if (!a.Done || !b.Done)
                {
                    break;
                }
                Miss(a, plan.Mu, goal, p, q, out ax, out ay);
                Miss(b, plan.Mu, goal, p, q, out bx, out by);
                ax = (ax - fx) / Probe;
                ay = (ay - fy) / Probe;
                bx = (bx - fx) / Probe;
                by = (by - fy) / Probe;
                double det = ax * by - ay * bx;
                if (Math.Abs(det) < 1e-12)
                {
                    break;
                }
                double dx = (-fx * by + fy * bx) / det;
                double dy = (-ax * fy + ay * fx) / det;
                double share = Math.Min(1.0, 0.5 / Math.Max(Math.Abs(dx), Math.Abs(dy)));
                bool better = false;
                for (int k = 0; k < 8 && !better; k++, share *= 0.5)
                {
                    End next = fly(x[0] + share * dx, x[1] + share * dy);
                    if (!next.Done || Math.Abs(x[1] + share * dy) > 2.0 * MaxPitch)
                    {
                        continue;
                    }
                    double nx, ny;
                    Miss(next, plan.Mu, goal, p, q, out nx, out ny);
                    double length = Math.Sqrt(nx * nx + ny * ny);
                    if (length < miss)
                    {
                        x[0] += share * dx;
                        x[1] += share * dy;
                        fx = nx;
                        fy = ny;
                        miss = length;
                        end = next;
                        better = true;
                    }
                }
                if (!better)
                {
                    break;
                }
            }
            if (miss >= Tolerance)
            {
                why = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "подбор торможения не сошёлся: эксцентриситет мимо плана на {0:0.0000}", miss);
                return false;
            }
            return true;
        }

        private static void Miss(End end, double mu, Vec3 goal, Vec3 p, Vec3 q, out double x, out double y)
        {
            Vec3 d = Eccentricity(end.Position, end.Velocity, mu) - goal;
            x = Vec3.Dot(d, p);
            y = Vec3.Dot(d, q);
        }
    }
}
