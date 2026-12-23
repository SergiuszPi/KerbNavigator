using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    internal static partial class ManeuverChecks
    {
        /// <summary>
        /// Торможение с гиперболы у цели после быстрого перелёта (2026-12-23, <see cref="CaptureBurn"/>). Полёт здесь -
        /// отдельная модель с шагом 0,1 с: прежним способом (остаток узла в мировых осях, начало за половину Δv) и новым,
        /// с пересчётом угла раз в 5 с, как у исполнителя, и с ошибкой тяги. Гравитация и радиусы - стоковые, расход 7 км/с.
        /// </summary>
        private static void CheckCapture()
        {
            Console.WriteLine("Торможение с гиперболы:");

            const double Dres = 2.1484e10, DresRadius = 138000.0;
            const double Moho = 1.6861e11, MohoRadius = 250000.0;
            const double Duna = 3.0136e11, DunaRadius = 320000.0;

            // Прежде: ради этого и правка.
            double pe, ap, low, used;
            FlyCapture(false, Dres, DresRadius, 100e3, 100e3, 6000.0, 10.0, 1.0, out pe, out ap, out low, out used);
            True(string.Format("прежде у Дреса с 6 км/с при 10 м/с²: {0:0} × {1:0} км вместо 100 × 100", pe, ap),
                pe < 60.0 && ap > 180.0);
            FlyCapture(false, Moho, MohoRadius, 100e3, 100e3, 8000.0, 3.0, 1.0, out pe, out ap, out low, out used);
            True(string.Format("прежде у Мохо с 8 км/с при 3 м/с²: перицентр {0:0} км", pe), pe < 0.0);

            Capture("Дрес, 6 км/с, 10 м/с²", Dres, DresRadius, 100e3, 100e3, 6000.0, 10.0, 1.0);
            Capture("Мохо, 8 км/с, 3 м/с²", Moho, MohoRadius, 100e3, 100e3, 8000.0, 3.0, 1.0);
            Capture("Дрес, низкая 16 км, 6 км/с, 3 м/с²", Dres, DresRadius, 16e3, 16e3, 6000.0, 3.0, 1.0);
            Capture("Дюна, 3 км/с, 3 м/с²", Duna, DunaRadius, 100e3, 100e3, 3000.0, 3.0, 1.0);
            // План не обязан быть круговым.
            Capture("Дюна, на вытянутую 100 × 2 000 км, 5 км/с, 5 м/с²", Duna, DunaRadius, 100e3, 2000e3, 5000.0, 5.0, 1.0);
            // Тяга не та, что по расчёту: в разгоне выбирает угол.
            Capture("Дрес, тяга слабее на 1 %", Dres, DresRadius, 100e3, 100e3, 6000.0, 10.0, 0.99);
            Capture("Мохо, тяга сильнее на 1 %", Moho, MohoRadius, 100e3, 100e3, 8000.0, 3.0, 1.01);

            // Опоздал на 5 с, и тяга слабее на 3 %: без запаса начала (CaptureBurn.Margin) у Дреса - поверхность.
            Capture("Дрес, 16 км, 3 м/с², поздно и слабо", Dres, DresRadius, 16e3, 16e3, 6000.0, 3.0, 0.97, 5.0);
            Capture("Мохо, 8 км/с, 3 м/с², поздно и слабо", Moho, MohoRadius, 100e3, 100e3, 8000.0, 3.0, 0.97, 5.0);
            Capture("Дрес, 16 км, 8 км/с, 3 м/с²", Dres, DresRadius, 16e3, 16e3, 8000.0, 3.0, 1.0);

            // Отказы: замкнутая орбита, план-гипербола, ступеням не хватает Δv.
            OrbitShape hyperbola = OrbitShape.Of(new Vec3(238e3, 0, 0), new Vec3(0, 6000, 0), Dres, 0.0);
            OrbitShape circle = OrbitShape.Of(new Vec3(238e3, 0, 0), new Vec3(0, Math.Sqrt(Dres / 238e3), 0), Dres, 0.0);
            True("гипербола на круговую - торможение", CaptureBurn.Applies(hyperbola, circle));
            True("с замкнутой орбиты - нет", !CaptureBurn.Applies(circle, circle));
            True("на гиперболу - нет", !CaptureBurn.Applies(hyperbola, hyperbola));
            double start, pitch;
            CaptureBurn.End end;
            string why;
            bool found = CaptureBurn.Plan(hyperbola, circle, new Vec3(0, 0, circle.Velocity.Y - 6000.0),
                new[] { new BurnStage(3000.0, 0.0, 10.0, 100.0, 700.0) }, -200.0, out start, out pitch, out end, out why);
            True("Δv не хватает - не подобрать, причина: " + why, !found && why != null && why.Contains("не хватило"));
        }

        private static void Capture(string title, double mu, double radius, double periapsis, double apoapsis, double excess,
            double accel, double thrust, double late = 0.0)
        {
            double pe, ap, low, used;
            FlyCapture(true, mu, radius, periapsis, apoapsis, excess, accel, thrust, out pe, out ap, out low, out used, late);
            Near(title + ": перицентр, км", pe, periapsis / 1000.0, 5.0);
            Near(title + ": апоцентр, км", ap, apoapsis / 1000.0, 5.0 + 0.01 * apoapsis / 1000.0);
            True(string.Format("{0}: за торможение не ниже {1:0} км", title, low), low > 0.75 * periapsis / 1000.0);
        }

        private static void FlyCapture(bool model, double mu, double radius, double periapsis, double apoapsis, double excess,
            double accel, double thrust, out double pe, out double ap, out double low, out double used, double late = 0.0)
        {
            const double Exhaust = 7000.0, Mass = 10.0, Reserve = 15000.0, h = 0.1;
            double rp = radius + periapsis;
            double ra = radius + apoapsis;
            double before = Math.Sqrt(excess * excess + 2.0 * mu / rp);
            double after = Math.Sqrt(2.0 * mu / rp - 2.0 * mu / (rp + ra));
            var node = new Vec3(0.0, 0.0, after - before);
            OrbitShape orbit = OrbitShape.Of(new Vec3(rp, 0.0, 0.0), new Vec3(0.0, before, 0.0), mu, 0.0);
            OrbitShape plan = OrbitShape.Of(new Vec3(rp, 0.0, 0.0), new Vec3(0.0, after, 0.0), mu, 0.0);
            double isp = Exhaust / Burn.G0;
            var stages = new List<BurnStage> { new BurnStage(Reserve, 0.0, Mass, Mass * accel, isp) };
            double t = -Burn.Duration(0.5 * node.Length, Mass, Mass * accel, isp);
            double pitch = 0.0, rate = 0.0, share = CaptureBurn.Margin, correct = double.NegativeInfinity;
            if (model)
            {
                CaptureBurn.End end;
                string why;
                True("  начало и угол найдены", CaptureBurn.Plan(orbit, plan, node, stages, t, out t, out pitch, out end, out why));
            }

            t += late;
            Vec3 r, v;
            orbit.StateAt(t, out r, out v);
            double mass = Mass, target = -mu / (rp + ra), last = double.MaxValue;
            used = 0.0;
            low = r.Length;
            for (int i = 0; i < 60000; i++)
            {
                double full = thrust * Mass * accel / mass;
                Vec3 aim;
                double left;
                if (model)
                {
                    left = (Burn.Energy(r, v, mu) - target) / v.Length;
                    if (left <= 0.02)
                    {
                        break;
                    }
                    if (t >= correct)
                    {
                        correct = t + 5.0;
                        double rest;
                        CaptureBurn.Correct(r, v, plan, node, Burn.After(stages, used), ref share, ref pitch, ref rate, out rest);
                    }
                    full *= share;
                    aim = CaptureBurn.Aim(r, v, node, pitch);
                    pitch += rate * h;
                }
                else
                {
                    Vec3 rAt, vAt;
                    Conic.Propagate(r, v, mu, -t, out rAt, out vAt);
                    Vec3 rest = plan.Velocity - vAt;
                    left = rest.Length;
                    if (left < 0.5 || left < 30.0 && left > last + 0.01)
                    {
                        break;
                    }
                    last = left;
                    aim = rest / left;
                }
                double a = Math.Min(full, left / h);
                Vec3 a1 = aim * a - r * (mu / Math.Pow(r.Length, 3));
                Vec3 rMid = r + v * (0.5 * h);
                Vec3 vMid = v + a1 * (0.5 * h);
                Vec3 a2 = aim * a - rMid * (mu / Math.Pow(rMid.Length, 3));
                r = r + vMid * h;
                v = v + a2 * h;
                mass -= mass * a / Exhaust * h;
                used += a * h;
                t += h;
                low = Math.Min(low, r.Length);
            }
            OrbitShape got = OrbitShape.Of(r, v, mu, t);
            pe = (got.Periapsis - radius) / 1000.0;
            ap = (got.Apoapsis - radius) / 1000.0;
            low = (low - radius) / 1000.0;
        }
    }
}
