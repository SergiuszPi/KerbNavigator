using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Что лежит под маршрутом самолёта: гор впереди автопилот сам не видит.</summary>
    public static class PlaneRoute
    {
        /// <summary>Запас над рельефом, меньше которого предупреждаем, м.</summary>
        public const double Clearance = 200.0;

        private const double Step = 500.0;
        private const int MostSteps = 400;

        /// <summary>Самое высокое место под ломаной от самолёта через точки, м над уровнем моря.</summary>
        public static double Highest(double latitude, double longitude, IList<RoverPoint> route, double radius,
            Func<double, double, double> ground)
        {
            double highest = 0.0;
            foreach (RoverPoint to in route)
            {
                double leg = RoverMath.Distance(latitude, longitude, to.Latitude, to.Longitude, radius);
                double bearing = RoverMath.Bearing(latitude, longitude, to.Latitude, to.Longitude);
                int steps = Math.Max(1, Math.Min(MostSteps, (int)Math.Ceiling(leg / Step)));
                for (int i = 1; i <= steps; i++)
                {
                    double atLatitude, atLongitude;
                    RoverMath.Ahead(latitude, longitude, bearing, leg * i / steps, radius, out atLatitude, out atLongitude);
                    highest = Math.Max(highest, ground(atLatitude, atLongitude));
                }
                latitude = to.Latitude;
                longitude = to.Longitude;
            }
            return highest;
        }
    }
}
