using System;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>Вектор в трёхмерном пространстве - ровно то, что нужно орбитам и задаче Ламберта.</summary>
    public struct Vec3
    {
        public readonly double X;
        public readonly double Y;
        public readonly double Z;

        public Vec3(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public double Length
        {
            get { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        }

        public static Vec3 operator +(Vec3 a, Vec3 b) { return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static Vec3 operator -(Vec3 a, Vec3 b) { return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static Vec3 operator *(Vec3 a, double k) { return new Vec3(a.X * k, a.Y * k, a.Z * k); }
        public static Vec3 operator /(Vec3 a, double k) { return new Vec3(a.X / k, a.Y / k, a.Z / k); }

        public static double Dot(Vec3 a, Vec3 b)
        {
            return a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        }

        public static Vec3 Cross(Vec3 a, Vec3 b)
        {
            return new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        }
    }

    /// <summary>
    /// Эллиптическая орбита по элементам - тем же, что хранит <c>Orbit</c> игры,
    /// и в тех же единицах: углы в градусах, средняя аномалия на эпоху - в
    /// радианах. Положение - по Кеплеру, M = M₀ + n·(t − эпоха), как
    /// <c>Orbit.getObtAtUT</c> (сверено инспектором по <c>Orbit.Init</c>).
    /// <para>
    /// Своё движение по элементам, а не вызовы <c>Orbit</c> из домена: так
    /// расчёт окон проверяется без игры, а элементы от игры однозначны. Оси -
    /// обычные правые; у игры свои, но окну важна только взаимная геометрия
    /// орбит, а она от выбора осей не зависит.
    /// </para>
    /// </summary>
    public sealed class KeplerOrbit
    {
        /// <summary>μ центрального тела, м³/с².</summary>
        public double Mu;

        public double SemiMajorAxis;
        public double Eccentricity;

        /// <summary>Градусы.</summary>
        public double Inclination;

        /// <summary>Долгота восходящего узла, градусы.</summary>
        public double Lan;

        /// <summary>Аргумент перицентра, градусы.</summary>
        public double ArgumentOfPeriapsis;

        /// <summary>Радианы.</summary>
        public double MeanAnomalyAtEpoch;

        /// <summary>Секунды игрового времени.</summary>
        public double Epoch;

        public double MeanMotion
        {
            get { return Math.Sqrt(Mu / (SemiMajorAxis * SemiMajorAxis * SemiMajorAxis)); }
        }

        public double Period
        {
            get { return 2.0 * Math.PI / MeanMotion; }
        }

        /// <summary>Положение и скорость относительно центрального тела в момент <paramref name="ut"/>.</summary>
        public void StateAt(double ut, out Vec3 position, out Vec3 velocity)
        {
            double a = SemiMajorAxis;
            double e = Eccentricity;

            double m = MeanAnomalyAtEpoch + MeanMotion * (ut - Epoch);
            m = Math.IEEERemainder(m, 2.0 * Math.PI);

            // Уравнение Кеплера - Ньютоном; при большом эксцентриситете старт с π
            // сходится надёжнее.
            double ecc = e > 0.8 ? Math.PI : m;
            for (int i = 0; i < 50; i++)
            {
                double step = (ecc - e * Math.Sin(ecc) - m) / (1.0 - e * Math.Cos(ecc));
                ecc -= step;
                if (Math.Abs(step) < 1e-13)
                {
                    break;
                }
            }

            double cosE = Math.Cos(ecc);
            double sinE = Math.Sin(ecc);
            double root = Math.Sqrt(1.0 - e * e);
            double r = a * (1.0 - e * cosE);

            // В плоскости орбиты: ось X - на перицентр.
            double x = a * (cosE - e);
            double y = a * root * sinE;
            double k = Math.Sqrt(Mu * a) / r;
            double vx = -k * sinE;
            double vy = k * root * cosE;

            const double deg = Math.PI / 180.0;
            double co = Math.Cos(Lan * deg), so = Math.Sin(Lan * deg);
            double ci = Math.Cos(Inclination * deg), si = Math.Sin(Inclination * deg);
            double cw = Math.Cos(ArgumentOfPeriapsis * deg), sw = Math.Sin(ArgumentOfPeriapsis * deg);

            var p = new Vec3(co * cw - so * sw * ci, so * cw + co * sw * ci, sw * si);
            var q = new Vec3(-co * sw - so * cw * ci, -so * sw + co * cw * ci, cw * si);

            position = p * x + q * y;
            velocity = p * vx + q * vy;
        }
    }
}
