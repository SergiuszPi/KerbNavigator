using System;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Ось полосы KSC по координатам её концов (2026-12-16). Полоса космодрома не входит в список дополнительных
    /// космодромов, её ось не находилась, и «Взлететь» запоминал курс носа: 91,5° при оси 90,4°. Посадка держала эту
    /// черту точно, а к 1,7 км от порога она уходила вбок на 33 м, правое колесо сходило с полосы на траву.
    /// </summary>
    public static class KscRunway
    {
        private const double WestLatitude = -0.0485981, WestLongitude = -74.726413;
        private const double EastLatitude = -0.050185, EastLongitude = -74.490867;

        /// <summary>Только стоковый Кербин: на растянутой планете те же координаты - другое место, м.</summary>
        private const double StockRadius = 600000.0;

        /// <summary>Точка появления не дальше этого от конца полосы, м.</summary>
        private const double Near = 300.0;

        /// <summary>
        /// Курс от той точки появления вдоль полосы в сторону носа, °; <c>null</c> - это не полоса KSC или самолёт
        /// стоит поперёк неё (дальше 25°).
        /// </summary>
        public static double? Heading(double bodyRadius, double latitude, double longitude, double nose)
        {
            if (Math.Abs(bodyRadius - StockRadius) > 1.0
                || Math.Min(Distance(latitude, longitude, WestLatitude, WestLongitude),
                    Distance(latitude, longitude, EastLatitude, EastLongitude)) > Near)
            {
                return null;
            }
            // Полоса у самого экватора и короткая: плоской карты хватает.
            double east = Math.Atan2(EastLongitude - WestLongitude, EastLatitude - WestLatitude) * 180.0 / Math.PI;
            double course = Math.Abs(PlaneFlight.Turn(nose, east)) <= 90.0 ? east : east + 180.0;
            return Math.Abs(PlaneFlight.Turn(nose, course)) <= 25.0 ? course : (double?)null;
        }

        private static double Distance(double latitude, double longitude, double toLatitude, double toLongitude)
        {
            double north = latitude - toLatitude, east = longitude - toLongitude;
            return Math.Sqrt(north * north + east * east) * Math.PI / 180.0 * StockRadius;
        }
    }
}
