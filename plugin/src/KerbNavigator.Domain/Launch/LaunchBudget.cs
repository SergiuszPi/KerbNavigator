using System;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>
    /// Сколько Δv нужно, чтобы с поверхности выйти на круговую орбиту (2026-12-05, просьба автора: перед «Взлёт»
    /// показать, сколько нужно Δv, как у манёвров). Это нижняя граница без потерь на тяжесть и сопротивление:
    /// импульс с поверхности на эллипс, у которого апоцентр на высоте орбиты, минус скорость вращения тела в
    /// сторону взлёта, и скругление в апоцентре. Настоящий взлёт стоит больше: у Кербина на 80 км вышло бы около
    /// 2400 против привычных 3400, у Муны на 14 км около 580 против 640. Поэтому «не хватает» говорится только
    /// когда не хватает и этой границы: хватает ли на потери, зависит от аппарата, и модель этого не знает.
    /// </summary>
    public static class LaunchBudget
    {
        /// <summary>
        /// <paramref name="mu"/> - параметр тела, <paramref name="radius"/> - радиус, <paramref name="altitude"/> - высота
        /// орбиты над уровнем моря, <paramref name="spin"/> - скорость поверхности в сторону взлёта, м/с (против вращения
        /// отрицательна).
        /// </summary>
        public static double Minimum(double mu, double radius, double altitude, double spin)
        {
            if (mu <= 0.0 || radius <= 0.0 || altitude <= 0.0)
            {
                return 0.0;
            }
            double start = radius;
            double finish = radius + altitude;
            double sum = start + finish;
            double lift = Math.Sqrt(mu * (2.0 / start - 2.0 / sum));
            double apoapsis = Math.Sqrt(mu * (2.0 / finish - 2.0 / sum));
            double circular = Math.Sqrt(mu / finish);
            return Math.Max(0.0, lift - spin) + Math.Max(0.0, circular - apoapsis);
        }

        /// <summary>
        /// Скорость поверхности в сторону взлёта на орбиту с наклонением <paramref name="inclination"/>, м/с, с широты
        /// <paramref name="latitude"/>: 2πR·cos(i)/T, пока наклонение не меньше широты (иначе взлёт на восток с широты).
        /// </summary>
        public static double Spin(double radius, double rotationPeriod, double latitude, double inclination)
        {
            if (rotationPeriod == 0.0 || radius <= 0.0)
            {
                return 0.0;
            }
            double equator = 2.0 * Math.PI * radius / Math.Abs(rotationPeriod);
            double cosLatitude = Math.Cos(latitude * Math.PI / 180.0);
            if (cosLatitude < 1e-9)
            {
                return 0.0;
            }
            double share = Math.Max(-1.0, Math.Min(1.0, Math.Cos(inclination * Math.PI / 180.0) / cosLatitude));
            return equator * cosLatitude * share * Math.Sign(rotationPeriod);
        }
    }
}
