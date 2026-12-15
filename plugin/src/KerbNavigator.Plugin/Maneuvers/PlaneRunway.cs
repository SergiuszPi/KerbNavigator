using System;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Полоса для посадки самолёта (2026-12-15): два щелчка по земле, порог (куда садиться) и дальний конец. Положение
    /// самолёта относительно неё считается заново каждый кадр из широты и долготы, потому что тело вращается и оси
    /// мира уходят: вдоль полосы от порога, вправо от оси, высота над уровнем порога. Высота - разность радиусов, а не
    /// проекция на вертикаль порога: на десятках километров кривизна тела унесла бы её на сотни метров.
    /// </summary>
    internal sealed class PlaneRunway
    {
        /// <summary>Метки ближе этого друг к другу полосой не считаются, м.</summary>
        public const double LeastLength = 300.0;

        private readonly CelestialBody _body;
        private readonly double _lat1, _lon1, _alt1, _lat2, _lon2, _alt2;

        /// <summary>Курс задан, а не получен из второй метки (полоса «откуда взлетели»); иначе <c>NaN</c>.</summary>
        private readonly double _given = double.NaN;

        public PlaneRunway(CelestialBody body, SurfaceHit near, SurfaceHit far)
        {
            _body = body;
            _lat1 = near.Latitude;
            _lon1 = near.Longitude;
            _alt1 = near.Radius - body.Radius;
            _lat2 = far.Latitude;
            _lon2 = far.Longitude;
            _alt2 = far.Radius - body.Radius;
            Vector3d up, along;
            Axes(out up, out along);
            Vector3d north = Vector3d.Exclude(up, (Vector3d)_body.transform.up).normalized;
            Vector3d east = Vector3d.Cross(up, north);
            Heading = (Math.Atan2(Vector3d.Dot(along, east), Vector3d.Dot(along, north)) * 180.0 / Math.PI + 360.0) % 360.0;
            Length = Length2();
        }

        /// <summary>
        /// Полоса «откуда взлетели» (2026-12-15, замечание автора: два щелчка - сложно): порог там, где самолёт стоял перед
        /// разбегом, курс - куда смотрел его нос. Конца нет, длина условная.
        /// </summary>
        public PlaneRunway(CelestialBody body, double latitude, double longitude, double radius, double heading)
        {
            _body = body;
            _lat1 = _lat2 = latitude;
            _lon1 = _lon2 = longitude;
            _alt1 = _alt2 = radius - body.Radius;
            _given = heading;
            Heading = heading;
            Length = AssumedLength;
        }

        /// <summary>Длина полосы без второй метки, м: нужна только чтобы пройти проверку на минимальную.</summary>
        public const double AssumedLength = 2000.0;

        public CelestialBody Body
        {
            get { return _body; }
        }

        /// <summary>Курс полосы от порога к дальнему концу, ° (0 - север, 90 - восток).</summary>
        public double Heading { get; private set; }

        /// <summary>Расстояние между метками по прямой, м.</summary>
        public double Length { get; private set; }

        public double ThresholdLatitude
        {
            get { return _lat1; }
        }

        public double ThresholdLongitude
        {
            get { return _lon1; }
        }

        /// <summary>Где аппарат относительно полосы: вдоль, вправо, высота над порогом - все в метрах.</summary>
        public void Locate(Vessel vessel, out double along, out double across, out double height)
        {
            Vector3d up, axis;
            Vector3d threshold = Axes(out up, out axis);
            Vector3d right = Vector3d.Cross(up, axis);
            Vector3d position = vessel.CoMD - _body.position;
            Vector3d relative = position - threshold;
            along = Vector3d.Dot(relative, axis);
            across = Vector3d.Dot(relative, right);
            height = position.magnitude - threshold.magnitude;
        }

        /// <summary>Порог от центра тела, вертикаль в нём и ось полосы вдоль земли.</summary>
        private Vector3d Axes(out Vector3d up, out Vector3d axis)
        {
            Vector3d threshold = _body.GetWorldSurfacePosition(_lat1, _lon1, _alt1) - _body.position;
            Vector3d end = _body.GetWorldSurfacePosition(_lat2, _lon2, _alt2) - _body.position;
            up = threshold.normalized;
            if (!double.IsNaN(_given))
            {
                Vector3d north = Vector3d.Exclude(up, (Vector3d)_body.transform.up).normalized;
                Vector3d east = Vector3d.Cross(up, north);
                double angle = _given * Math.PI / 180.0;
                axis = north * Math.Cos(angle) + east * Math.Sin(angle);
                return threshold;
            }
            Vector3d line = end - threshold;
            axis = (line - up * Vector3d.Dot(line, up)).normalized;
            return threshold;
        }

        private double Length2()
        {
            Vector3d threshold = _body.GetWorldSurfacePosition(_lat1, _lon1, _alt1);
            Vector3d end = _body.GetWorldSurfacePosition(_lat2, _lon2, _alt2);
            return (end - threshold).magnitude;
        }
    }
}
