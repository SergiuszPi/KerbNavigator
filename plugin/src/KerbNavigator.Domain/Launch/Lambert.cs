using System;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>
    /// Задача Ламберта: из точки r₁ попасть в точку r₂ за время t вокруг тела
    /// с параметром μ - какие нужны скорости в начале и в конце. Одно
    /// обращение, в сторону движения планет. Универсальные переменные с
    /// поиском делением отрезка (Curtis, «Orbital Mechanics for Engineering
    /// Students», алгоритм 5.2): медленнее итераций Ньютона, зато не
    /// разбегается ни на каком перелёте - а их перебираются тысячи.
    /// </summary>
    public static class Lambert
    {
        private const double TwoPiSq = 4.0 * Math.PI * Math.PI;

        /// <summary>
        /// Решение или <c>false</c>, если его нет: точки на одной прямой с
        /// центром (плоскость перелёта не определена) или время за пределами
        /// одного обращения.
        /// </summary>
        /// <param name="normal">
        /// Куда смотрит момент импульса планеты отлёта: перелёт идёт в ту же
        /// сторону. По нему, а не по оси Z, - так сторона движения не зависит ни
        /// от наклона системы, ни от того, правые оси или левые.
        /// </param>
        public static bool Solve(Vec3 r1, Vec3 r2, double tof, double mu, Vec3 normal,
            out Vec3 v1, out Vec3 v2)
        {
            v1 = new Vec3();
            v2 = new Vec3();

            double len1 = r1.Length;
            double len2 = r2.Length;
            if (tof <= 0.0 || len1 <= 0.0 || len2 <= 0.0)
            {
                return false;
            }

            double cos = Vec3.Dot(r1, r2) / (len1 * len2);
            cos = Math.Max(-1.0, Math.Min(1.0, cos));
            double angle = Math.Acos(cos);
            if (Vec3.Dot(Vec3.Cross(r1, r2), normal) < 0.0)
            {
                angle = 2.0 * Math.PI - angle;
            }

            // У прямой через центр - точно напротив или в одной точке -
            // плоскость не определена, и g ниже обратится в ноль.
            double sin = Math.Sin(angle);
            if (Math.Abs(sin) < 1e-5 || 1.0 - cos < 1e-12)
            {
                return false;
            }

            double a = sin * Math.Sqrt(len1 * len2 / (1.0 - cos));
            double rootMu = Math.Sqrt(mu);

            // Вилка корня - сеткой, а не концами отрезка. На физической ветви
            // время перелёта растёт с z, и корень - где F переходит из минуса в
            // плюс. Но на длинном пути (угол больше 180°, A < 0) у левого края F
            // снова положительна - гипербола такой путь не облетит, - и проверка
            // знаков на концах отказывала там, где решение есть: перелёт на 0,7
            // оборота не решался. Верхний край - чуть ниже 4π²: у самой границы
            // 1 − cos √z теряет точность, и C(z) обнуляется.
            const int grid = 32;
            double zMin = -TwoPiSq;
            double zMax = TwoPiSq * (1.0 - 1e-6);
            double low = double.NaN;
            double high = double.NaN;
            double prevZ = zMin;
            double prevF = F(zMin, len1, len2, a, tof, rootMu);
            for (int k = 1; k <= grid; k++)
            {
                double zk = zMin + (zMax - zMin) * k / grid;
                double fz = F(zk, len1, len2, a, tof, rootMu);
                if (prevF < 0.0 && fz >= 0.0)
                {
                    low = prevZ;
                    high = zk;
                    break;
                }
                prevZ = zk;
                prevF = fz;
            }
            if (double.IsNaN(low))
            {
                return false;
            }

            for (int i = 0; i < 52; i++)
            {
                double mid = 0.5 * (low + high);
                if (F(mid, len1, len2, a, tof, rootMu) < 0.0)
                {
                    low = mid;
                }
                else
                {
                    high = mid;
                }
            }

            double z = 0.5 * (low + high);
            double y = Y(z, len1, len2, a);
            if (y <= 0.0)
            {
                return false;
            }

            double f = 1.0 - y / len1;
            double g = a * Math.Sqrt(y / mu);
            double gDot = 1.0 - y / len2;
            if (Math.Abs(g) < 1e-12)
            {
                return false;
            }

            v1 = (r2 - r1 * f) / g;
            v2 = (r2 * gDot - r1) / g;
            return true;
        }

        private static double Y(double z, double r1, double r2, double a)
        {
            return r1 + r2 + a * (z * S(z) - 1.0) / Math.Sqrt(C(z));
        }

        private static double F(double z, double r1, double r2, double a, double tof, double rootMu)
        {
            double y = Y(z, r1, r2, a);
            if (y <= 0.0)
            {
                return double.NegativeInfinity;
            }
            double c = C(z);
            return Math.Pow(y / c, 1.5) * S(z) + a * Math.Sqrt(y) - rootMu * tof;
        }

        /// <summary>Функции Штумпфа; у нуля - рядами, чтобы не делить ноль на ноль.</summary>
        private static double C(double z)
        {
            if (z > 1e-6)
            {
                return (1.0 - Math.Cos(Math.Sqrt(z))) / z;
            }
            if (z < -1e-6)
            {
                return (Math.Cosh(Math.Sqrt(-z)) - 1.0) / -z;
            }
            return 0.5 - z / 24.0 + z * z / 720.0;
        }

        private static double S(double z)
        {
            if (z > 1e-6)
            {
                double s = Math.Sqrt(z);
                return (s - Math.Sin(s)) / (s * s * s);
            }
            if (z < -1e-6)
            {
                double s = Math.Sqrt(-z);
                return (Math.Sinh(s) - s) / (s * s * s);
            }
            return 1.0 / 6.0 - z / 120.0 + z * z / 5040.0;
        }
    }
}
