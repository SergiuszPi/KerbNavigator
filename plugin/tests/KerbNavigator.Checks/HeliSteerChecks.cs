using System;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>Наклон одиночного несущего: твёрдое тело с ротором, момент вращения которого сносит гироскопы вбок.</summary>
    internal static class HeliChecksSteer
    {
        public static void Run(Action<string, bool> check)
        {
            Console.WriteLine("  Наклон одиночного несущего (прецессия)");
            Case(check, "по числам Bell: H 173, I 13, гироскопы 15", 173.0, 13.0, 15.0, 20.0, 0.0);
            Case(check, "ротор вдвое тяжелее", 346.0, 13.0, 15.0, 20.0, 0.0);
            Case(check, "ротор вдвое легче", 87.0, 13.0, 15.0, 20.0, 0.0);
            Case(check, "аппарат вдвое легче", 173.0, 6.5, 15.0, 20.0, 0.0);
            Case(check, "гироскопы вдвое слабее", 173.0, 13.0, 7.5, 20.0, 0.0);
            Case(check, "ротор вращается в другую сторону", -173.0, 13.0, 15.0, 20.0, 0.0);
            Case(check, "начальная скорость качания", 173.0, 13.0, 15.0, 10.0, 0.15);
        }

        private static void Case(Action<string, bool> check, string name, double h, double inertia, double limit,
            double startDegrees, double startRate)
        {
            const double dt = 0.02, sub = 10.0;
            Vec3 up = new Vec3(0, 1, 0);
            double angle = startDegrees * Math.PI / 180.0;
            // Ось винта a, момент вращения H = h·a.
            Vec3 a = new Vec3(Math.Sin(angle), Math.Cos(angle), 0.0);
            Vec3 omega = new Vec3(0, 0, startRate);
            double worst = 0.0, at5 = 0.0, last = 0.0;
            for (int step = 0; step < 4000; step++)
            {
                Vec3 error = Vec3.Cross(a, up);
                Vec3 momentum = a * h;
                Vec3 torque = RotorSteer.Torque(error, omega, momentum, up, inertia, limit);
                Vec3 spin = Vec3.Cross(omega, momentum);
                // I·ω' = τ - ω × H, поперёк оси.
                for (int k = 0; k < (int)sub; k++)
                {
                    spin = Vec3.Cross(omega, a * h);
                    omega = omega + (torque - spin) * (dt / sub / inertia);
                    a = Norm(a + Vec3.Cross(omega, a) * (dt / sub));
                }
                double tilt = Math.Acos(Math.Max(-1.0, Math.Min(1.0, Vec3.Dot(a, up)))) * 180.0 / Math.PI;
                if (step * dt > 10.0)
                {
                    worst = Math.Max(worst, tilt);
                }
                if (step == 499)
                {
                    at5 = tilt;
                }
                last = tilt;
            }
            Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "    {0}: через 10 с {1:0.0}°, потом не больше {2:0.0}°, через 80 с {3:0.00}°", name, at5, worst, last));
            check(name + ": наклон убран без перерегулирования", worst <= Math.Abs(startDegrees) + 0.5 && last < 0.5);
        }

        private static Vec3 Norm(Vec3 v)
        {
            return v / v.Length;
        }
    }
}
