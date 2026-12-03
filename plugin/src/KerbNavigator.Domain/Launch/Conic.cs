using System;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>
    /// Движение по коническому сечению из положения и скорости - эллипс,
    /// парабола или гипербола одной формулой. Нужно наведению узла
    /// (<see cref="Ejection.Aim"/>, 2026-10-27): гипербола выхода из сферы
    /// влияния и перелёт после неё считаются так же, как их рисует карта игры.
    /// </summary>
    public static class Conic
    {
        /// <summary>
        /// Положение и скорость через <paramref name="dt"/> секунд. Универсальная
        /// переменная χ, уравнение Кеплера - Ньютоном (Curtis, алгоритм 3.4;
        /// начальное приближение - по Валладо).
        /// </summary>
        public static void Propagate(Vec3 r0, Vec3 v0, double mu, double dt, out Vec3 r, out Vec3 v)
        {
            double r0n = r0.Length;
            double rv = Vec3.Dot(r0, v0);
            double sm = Math.Sqrt(mu);
            double alpha = 2.0 / r0n - Vec3.Dot(v0, v0) / mu;

            // У эллипса целые витки ничего не меняют, а без них χ меньше и точнее.
            if (alpha > 0.0)
            {
                double period = 2.0 * Math.PI / Math.Sqrt(mu * alpha * alpha * alpha);
                dt = Math.IEEERemainder(dt, period);
            }

            double x;
            if (alpha > 1e-12)
            {
                x = sm * dt * alpha;
            }
            else if (alpha < -1e-12)
            {
                double a = 1.0 / alpha;
                double sign = dt >= 0.0 ? 1.0 : -1.0;
                double arg = -2.0 * mu * alpha * dt / (rv + sign * Math.Sqrt(-mu * a) * (1.0 - r0n * alpha));
                x = sign * Math.Sqrt(-a) * Math.Log(Math.Max(arg, 1.000001));
            }
            else
            {
                x = sm * dt / r0n;
            }

            // Скобка (2026-11-03): на вытянутом эллипсе у перицентра наклон мал, и
            // Ньютон улетал на много витков: с Минмуса (e = 0,97) до 17 точек из 4 000
            // на пути оказывались за 10¹⁶ км. Время по χ растёт монотонно (наклон - это
            // r > 0), за полный оборот χ меняется на 2π/√α, а dt уже не больше полупериода:
            // шаг за скобку заменяется её серединой. У гиперболы χ не ограничена.
            bool closed = alpha > 0.0;
            double lo = closed ? -2.0 * Math.PI / Math.Sqrt(alpha) : double.NegativeInfinity;
            double hi = closed ? 2.0 * Math.PI / Math.Sqrt(alpha) : double.PositiveInfinity;
            for (int i = 0; i < 100; i++)
            {
                double z = alpha * x * x;
                double c = StumpffC(z);
                double s = StumpffS(z);
                double f = rv / sm * x * x * c + (1.0 - alpha * r0n) * x * x * x * s + r0n * x - sm * dt;
                double slope = rv / sm * x * (1.0 - alpha * x * x * s) + (1.0 - alpha * r0n) * x * x * c + r0n;
                if (f > 0.0)
                {
                    hi = x;
                }
                else
                {
                    lo = x;
                }
                double step = f / slope;
                if (Math.Abs(step) <= 1e-12 * Math.Max(1.0, Math.Abs(x - step)))
                {
                    x -= step;
                    break;
                }
                double next = x - step;
                x = closed && !(next > lo && next < hi) ? 0.5 * (lo + hi) : next;
            }

            double zz = alpha * x * x;
            double cc = StumpffC(zz);
            double ss = StumpffS(zz);
            double lagF = 1.0 - x * x / r0n * cc;
            double lagG = dt - x * x * x * ss / sm;
            r = r0 * lagF + v0 * lagG;
            double rn = r.Length;
            double lagFDot = sm / (rn * r0n) * (alpha * x * x * x * ss - x);
            double lagGDot = 1.0 - x * x / rn * cc;
            v = r0 * lagFDot + v0 * lagGDot;
        }

        /// <summary>
        /// Через сколько секунд расстояние до центра дорастёт до
        /// <paramref name="radius"/> - граница сферы влияния. Уже за ней - ноль;
        /// замкнутая орбита, которая до неё не достаёт, - <c>NaN</c>.
        /// </summary>
        public static double TimeToRadius(Vec3 r, Vec3 v, double mu, double radius)
        {
            double rn = r.Length;
            if (rn >= radius)
            {
                return 0.0;
            }

            double energy = 0.5 * Vec3.Dot(v, v) - mu / rn;
            Vec3 h = Vec3.Cross(r, v);
            double e = Math.Sqrt(Math.Max(0.0, 1.0 + 2.0 * energy * Vec3.Dot(h, h) / (mu * mu)));
            bool outward = Vec3.Dot(r, v) >= 0.0;

            if (e > 1.0 + 1e-9 && energy > 0.0)
            {
                // Гипербола: r = |a|·(e·ch F − 1), M = e·sh F − F.
                double a = mu / (2.0 * energy);
                double now = Acosh((rn / a + 1.0) / e) * (outward ? 1.0 : -1.0);
                double then = Acosh((radius / a + 1.0) / e);
                double motion = Math.Sqrt(mu / (a * a * a));
                return ((e * Math.Sinh(then) - then) - (e * Math.Sinh(now) - now)) / motion;
            }
            if (e < 1.0 - 1e-9 && energy < 0.0)
            {
                // Эллипс: r = a·(1 − e·cos E), M = E − e·sin E.
                double a = -mu / (2.0 * energy);
                if (a * (1.0 + e) < radius)
                {
                    return double.NaN;
                }
                double now = Math.Acos(Clamp((1.0 - rn / a) / e)) * (outward ? 1.0 : -1.0);
                double then = Math.Acos(Clamp((1.0 - radius / a) / e));
                double motion = Math.Sqrt(mu / (a * a * a));
                return ((then - e * Math.Sin(then)) - (now - e * Math.Sin(now))) / motion;
            }

            // Почти парабола: делением пополам по времени.
            double hi = rn / Math.Max(1.0, v.Length);
            Vec3 rr, vv;
            for (int i = 0; i < 60; i++)
            {
                Propagate(r, v, mu, hi, out rr, out vv);
                if (rr.Length >= radius)
                {
                    break;
                }
                hi *= 2.0;
            }
            double lo = 0.0;
            for (int i = 0; i < 80; i++)
            {
                double mid = 0.5 * (lo + hi);
                Propagate(r, v, mu, mid, out rr, out vv);
                if (rr.Length >= radius)
                {
                    hi = mid;
                }
                else
                {
                    lo = mid;
                }
            }
            return hi;
        }

        /// <summary>Расстояние перицентра от центра, м.</summary>
        public static double Periapsis(Vec3 r, Vec3 v, double mu)
        {
            Vec3 h = Vec3.Cross(r, v);
            Vec3 e = Vec3.Cross(v, h) / mu - r / r.Length;
            return Vec3.Dot(h, h) / mu / (1.0 + e.Length);
        }

        private static double StumpffC(double z)
        {
            if (z > 1e-8)
            {
                return (1.0 - Math.Cos(Math.Sqrt(z))) / z;
            }
            if (z < -1e-8)
            {
                return (Math.Cosh(Math.Sqrt(-z)) - 1.0) / -z;
            }
            return 0.5 - z / 24.0;
        }

        private static double StumpffS(double z)
        {
            if (z > 1e-8)
            {
                double q = Math.Sqrt(z);
                return (q - Math.Sin(q)) / (z * q);
            }
            if (z < -1e-8)
            {
                double q = Math.Sqrt(-z);
                return (Math.Sinh(q) - q) / (-z * q);
            }
            return 1.0 / 6.0 - z / 120.0;
        }

        private static double Acosh(double x)
        {
            return Math.Log(x + Math.Sqrt(Math.Max(0.0, x * x - 1.0)));
        }

        private static double Clamp(double x)
        {
            return Math.Max(-1.0, Math.Min(1.0, x));
        }
    }
}
