using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Maneuvers;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    internal enum HeliSurface
    {
        Land,
        Water,
        Slope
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

        /// <summary>
        /// Не меньше этого пути вперёд, м, и секунд полёта на крейсерской скорости. 2026-12-15: было 20 с; на 50 м/с тормозной
        /// путь 1,8 км, а обзор кончался на 1 км, и гору замечали, когда уже не успеть сбросить ход.
        /// </summary>
        private const double LeastAhead = 80.0, SecondsAhead = 40.0;

        /// <summary>
        /// Слои - те же, по которым игра сама ищет поверхность под аппаратом (<c>Vessel.GetHeightFromSurface</c>): детали,
        /// местность с постройками и 19-й. Луч по всем слоям задел бы и служебные коллайдеры.
        /// </summary>
        internal static int Layers
        {
            get { return LayerUtil.DefaultEquivalent | (1 << 15) | (1 << 19); }
        }

        /// <summary>Высота земли или постройки в точке над уровнем моря, м; <paramref name="from"/> - высота аппарата.</summary>
        public static double Altitude(Vessel own, double latitude, double longitude, double from)
        {
            string what;
            return Altitude(own, latitude, longitude, from, out what);
        }

        /// <summary>То же, а <paramref name="what"/> - что подняло высоту над рельефом (имя и слой коллайдера) или «рельеф».</summary>
        public static double Altitude(Vessel own, double latitude, double longitude, double from, out string what)
        {
            CelestialBody body = own.mainBody;
            double ground = body.TerrainAltitude(latitude, longitude, !body.ocean);
            what = "рельеф";
            Vector3d origin = body.GetWorldSurfacePosition(latitude, longitude, Math.Max(from, ground) + Over);
            Vector3d up = (origin - body.position).normalized;
            float length = (float)(Math.Max(from, ground) + Over - ground + 5.0);
            foreach (RaycastHit hit in Physics.RaycastAll((Vector3)origin, (Vector3)(-up), length, Layers,
                QueryTriggerInteraction.Ignore))
            {
                Part part = hit.collider.GetComponentInParent<Part>();
                if (part == null || (part.vessel != own && !part.vessel.isEVA))
                {
                    double at = body.GetAltitude(hit.point);
                    if (at > ground)
                    {
                        what = hit.collider.name + " слой " + hit.collider.gameObject.layer;
                    }
                    ground = Math.Max(ground, at);
                }
            }
            return ground;
        }

        private const double Footprint = 3.0, SteepSlope = 12.0;

        /// <summary>Что намерил последний <see cref="Surface"/>: для журнала.</summary>
        public static string Detail = string.Empty;

        /// <summary>
        /// Можно ли сесть под аппаратом: вода без палубы под лучом - нельзя, как и склон круче
        /// <see cref="SteepSlope"/>° (по восьми замерам в <see cref="Footprint"/> м вокруг; край крыши тоже склон).
        /// </summary>
        public static HeliSurface Surface(Vessel vessel)
        {
            CelestialBody body = vessel.mainBody;
            double latitude = vessel.latitude, longitude = vessel.longitude;
            string middleWhat;
            double middle = Altitude(vessel, latitude, longitude, vessel.altitude, out middleWhat);
            if (body.ocean && body.TerrainAltitude(latitude, longitude, true) < 0.0 && middle < 0.5)
            {
                return HeliSurface.Water;
            }
            var heights = new double[8];
            var what = new string[8];
            for (int i = 0; i < 8; i++)
            {
                double atLatitude, atLongitude;
                RoverMath.Ahead(latitude, longitude, 45.0 * i, Footprint, body.Radius, out atLatitude, out atLongitude);
                heights[i] = Altitude(vessel, atLatitude, atLongitude, vessel.altitude, out what[i]);
            }
            double angle, range;
            bool steep = HeliSlope.Steep(heights, Footprint, out angle, out range);
            // Числа в журнал: без них 2026-12-15 «склон» на ровном берегу нечем было разбирать.
            var detail = new System.Text.StringBuilder();
            detail.AppendFormat(System.Globalization.CultureInfo.InvariantCulture, "середина {0:0.00} м ({1}), наклон {2:0.0}°, разброс {3:0.00} м;", middle, middleWhat, angle, range);
            for (int i = 0; i < 8; i++)
            {
                detail.AppendFormat(System.Globalization.CultureInfo.InvariantCulture, " {0}°: {1:+0.00;-0.00} ({2})", 45 * i, heights[i] - middle, what[i]);
            }
            Detail = detail.ToString();
            return steep ? HeliSurface.Slope : HeliSurface.Land;
        }

        /// <summary>
        /// Самое высокое поперёк пути по цепочке точек, начиная с <paramref name="from"/>, через каждые
        /// <see cref="Step"/> м, относительно <paramref name="zero"/>; дальше последней точки замеры повторяют её.
        /// </summary>
        public static double[] Path(Vessel vessel, IList<RoverPoint> route, int from, double speed, double zero)
        {
            double radius = vessel.mainBody.Radius;
            var path = new double[(int)(Math.Max(LeastAhead, SecondsAhead * speed) / Step) + 2];
            for (int i = 0; i < path.Length; i++)
            {
                double middleLatitude, middleLongitude, bearing;
                HeliRoute.At(vessel.latitude, vessel.longitude, route, from, Behind + i * Step, radius,
                    out middleLatitude, out middleLongitude, out bearing);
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
