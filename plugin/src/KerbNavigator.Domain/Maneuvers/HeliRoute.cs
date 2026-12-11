using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Цепочка точек вертолёта (2026-12-11, просьба автора: «как у ровера»). Промежуточные проходятся без остановки:
    /// <see cref="HeliFlight"/> тормозит под всю оставшуюся ломаную, а на повороте - до скорости угла.
    /// </summary>
    public static class HeliRoute
    {
        /// <summary>Медленнее этого поворот не проходим, м/с.</summary>
        private const double SlowestCorner = 3.0;

        /// <summary>Точка пройдена - ближе этого, м, или ближе, чем пролетаем за <see cref="PassTime"/> с.</summary>
        private const double PassRadius = 10.0, PassTime = 1.5;

        public static bool Reached(double away, double speed)
        {
            return away < Math.Max(PassRadius, PassTime * speed);
        }

        /// <summary>Скорость в точке, где курс меняется на <paramref name="turn"/> градусов.</summary>
        public static double CornerSpeed(double cruise, double turn)
        {
            double straight = 0.5 * (1.0 + Math.Cos(turn * Math.PI / 180.0));
            return Math.Min(cruise, Math.Max(SlowestCorner, cruise * straight));
        }

        /// <summary>
        /// Где будет аппарат, пролетев <paramref name="distance"/> м по ломаной от себя через точки начиная с
        /// <paramref name="from"/>; меньше нуля - позади, дальше последней точки - она сама.
        /// </summary>
        public static void At(double latitude, double longitude, IList<RoverPoint> route, int from, double distance,
            double radius, out double atLatitude, out double atLongitude, out double bearing)
        {
            double fromLatitude = latitude, fromLongitude = longitude;
            double left = distance;
            for (int i = from; ; i++)
            {
                RoverPoint to = route[i];
                double leg = RoverMath.Distance(fromLatitude, fromLongitude, to.Latitude, to.Longitude, radius);
                bearing = RoverMath.Bearing(fromLatitude, fromLongitude, to.Latitude, to.Longitude);
                if (left <= leg || i == route.Count - 1)
                {
                    RoverMath.Ahead(fromLatitude, fromLongitude, bearing, Math.Min(left, leg), radius,
                        out atLatitude, out atLongitude);
                    return;
                }
                left -= leg;
                fromLatitude = to.Latitude;
                fromLongitude = to.Longitude;
            }
        }

        /// <summary>Длина ломаной после точки <paramref name="from"/>, м.</summary>
        public static double Rest(IList<RoverPoint> route, int from, double radius)
        {
            double rest = 0.0;
            for (int i = from + 1; i < route.Count; i++)
            {
                rest += RoverMath.Distance(route[i - 1].Latitude, route[i - 1].Longitude, route[i].Latitude,
                    route[i].Longitude, radius);
            }
            return rest;
        }
    }
}
