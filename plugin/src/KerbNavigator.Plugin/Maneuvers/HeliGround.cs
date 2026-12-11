using System;
using KerbNavigator.Domain.Maneuvers;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>Куда лететь вертолёту и с какой скоростью, м/с.</summary>
    internal struct HeliGoal
    {
        public double Latitude, Longitude, Speed;
    }

    /// <summary>
    /// Что под вертолётом и впереди него (2026-12-11, перелёт к точке): рельеф тела и всё, во что можно врезаться.
    /// <c>CelestialBody.TerrainAltitude</c> не знает зданий и камней, а у них есть коллайдер, поэтому ещё луч сверху
    /// вниз, как у <see cref="RoverObstacles"/>. Коллайдеры есть только вблизи, дальше остаётся один рельеф. Детали
    /// своего аппарата и кербонавтов пропускаются: это не земля. Чужие аппараты - препятствие: сквозь ракету на пути
    /// не пролететь.
    /// </summary>
    internal static class HeliGround
    {
        /// <summary>Первый замер по пути, м (позади: хвост и опоры ещё над препятствием), и шаг.</summary>
        public const double Behind = -8.0, Step = 8.0;

        /// <summary>Лучи по бокам от пути, м: винты шире, чем середина.</summary>
        private const double Side = 4.0;

        /// <summary>Выше аппарата, откуда луч: здания космодрома выше сотни метров.</summary>
        private const double Over = 150.0;

        /// <summary>Не меньше этого пути вперёд, м, и секунд полёта на крейсерской скорости.</summary>
        private const double LeastAhead = 80.0, SecondsAhead = 20.0;

        /// <summary>
        /// Слои - те же, по которым игра сама ищет поверхность под аппаратом (<c>Vessel.GetHeightFromSurface</c>): детали,
        /// местность с постройками и 19-й. Луч по всем слоям задел бы и служебные коллайдеры.
        /// </summary>
        private static int Layers
        {
            get { return LayerUtil.DefaultEquivalent | (1 << 15) | (1 << 19); }
        }

        /// <summary>Высота земли или постройки в точке над уровнем моря, м; <paramref name="from"/> - высота аппарата.</summary>
        public static double Altitude(Vessel own, double latitude, double longitude, double from)
        {
            CelestialBody body = own.mainBody;
            double ground = body.TerrainAltitude(latitude, longitude, !body.ocean);
            Vector3d origin = body.GetWorldSurfacePosition(latitude, longitude, Math.Max(from, ground) + Over);
            Vector3d up = (origin - body.position).normalized;
            float length = (float)(Math.Max(from, ground) + Over - ground + 5.0);
            foreach (RaycastHit hit in Physics.RaycastAll((Vector3)origin, (Vector3)(-up), length, Layers,
                QueryTriggerInteraction.Ignore))
            {
                Part part = hit.collider.GetComponentInParent<Part>();
                if (part == null || (part.vessel != own && !part.vessel.isEVA))
                {
                    ground = Math.Max(ground, body.GetAltitude(hit.point));
                }
            }
            return ground;
        }

        /// <summary>
        /// Самое высокое поперёк пути к точке через каждые <see cref="Step"/> м, относительно
        /// <paramref name="zero"/>; дальше точки замеры повторяют её.
        /// </summary>
        public static double[] Path(Vessel vessel, double latitude, double longitude, double speed, double zero)
        {
            double radius = vessel.mainBody.Radius;
            double bearing = RoverMath.Bearing(vessel.latitude, vessel.longitude, latitude, longitude);
            double away = RoverMath.Distance(vessel.latitude, vessel.longitude, latitude, longitude, radius);
            var path = new double[(int)(Math.Max(LeastAhead, SecondsAhead * speed) / Step) + 2];
            for (int i = 0; i < path.Length; i++)
            {
                double along = Math.Min(away, Behind + i * Step);
                double middleLatitude, middleLongitude;
                RoverMath.Ahead(vessel.latitude, vessel.longitude, bearing, along, radius,
                    out middleLatitude, out middleLongitude);
                double highest = double.MinValue;
                for (int side = -1; side <= 1; side++)
                {
                    double atLatitude = middleLatitude, atLongitude = middleLongitude;
                    if (side != 0)
                    {
                        RoverMath.Ahead(middleLatitude, middleLongitude, bearing + 90.0 * side, Side, radius,
                            out atLatitude, out atLongitude);
                    }
                    highest = Math.Max(highest, Altitude(vessel, atLatitude, atLongitude, vessel.altitude));
                }
                path[i] = highest - zero;
            }
            return path;
        }
    }
}
