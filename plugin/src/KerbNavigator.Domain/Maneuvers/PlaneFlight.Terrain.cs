using System;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Рельеф впереди (2026-12-16): раньше автопилот знал только высоту над землёй под собой и ниже
    /// <see cref="SafeHeight"/> набирал не круче 8°, так что склон круче этого он встречал носом. Теперь высоты берутся
    /// по носу и по курсу, на который самолёт поворачивает, на <see cref="LookTime"/> с полёта вперёд, и заданная высота
    /// на это время поднимается до рельефа с запасом. На глиссаде свой просмотр до торца полосы, с запасом,
    /// который сужается к ней (<c>LookDown</c>).
    /// </summary>
    public sealed partial class PlaneFlight
    {
        /// <summary>На столько секунд полёта смотрим вперёд.</summary>
        public const double LookTime = 60.0;

        private const double LookStep = 250.0;

        /// <summary>Как часто смотреть заново, с: высоты рельефа у игры не бесплатные.</summary>
        private const double LookEvery = 0.5;

        /// <summary>Столько секунд пути самолёт ещё не набирает, пока наклон растёт.</summary>
        private const double LookLag = 3.0;

        private double _lookIn, _floor, _need;

        /// <summary>Высота рельефа по широте и долготе, м над уровнем моря; без неё впереди не смотрим.</summary>
        public Func<double, double, double> Terrain { get; set; }

        /// <summary>Высота, до которой рельеф впереди поднял заданную, м; 0 - не поднял.</summary>
        public double TerrainFloor
        {
            get { return Stage == PlaneStage.Fly || Stage == PlaneStage.Land ? Raised : 0.0; }
        }

        /// <summary>Склон впереди круче того, что самолёт сейчас набирает: сам он над ним может не пройти.</summary>
        public bool TerrainSteep { get; private set; }

        private double Raised
        {
            get { return _floor > TargetAltitude ? _floor : 0.0; }
        }

        /// <summary>Посмотреть вперёд; <paramref name="reach"/> - дальше этого самолёт по своему курсу не пойдёт, м.</summary>
        private void Look(PlaneState s, double dt, double heading, double reach)
        {
            _lookIn -= dt;
            if (_lookIn > 0.0)
            {
                return;
            }
            _lookIn = LookEvery;
            _floor = 0.0;
            _need = 0.0;
            if (Terrain == null || s.BodyRadius <= 0.0)
            {
                return;
            }
            double speed = Math.Max(s.Speed, 30.0);
            double length = Math.Min(speed * LookTime, reach);
            Ray(s, s.Heading, length);
            if (Math.Abs(Turn(s.Heading, heading)) > 5.0)
            {
                Ray(s, heading, length);
            }
        }

        private void Ray(PlaneState s, double bearing, double length)
        {
            double lag = Math.Max(s.Speed, 30.0) * LookLag;
            int steps = (int)Math.Ceiling(length / LookStep);
            // С нуля: над плоской вершиной заданная высота не должна тянуть обратно вниз.
            for (int i = 0; i <= steps; i++)
            {
                double away = length * i / Math.Max(steps, 1);
                double latitude, longitude;
                RoverMath.Ahead(s.Latitude, s.Longitude, bearing, away, s.BodyRadius, out latitude, out longitude);
                double top = Terrain(latitude, longitude) + PlaneRoute.Clearance;
                _floor = Math.Max(_floor, top);
                _need = Math.Max(_need, Math.Atan2(top - s.Altitude, Math.Max(away - lag, LookStep)) / Deg);
            }
        }

        /// <summary>Шаг высот на глиссаде, м: насыпь у торца уже шага полёта по высоте.</summary>
        private const double GlideStep = 100.0;

        /// <summary>Круче этого к точке касания не снизиться: выше такой черты препятствие закрывает заход, °.</summary>
        private const double SteepestApproach = 7.0;

        /// <summary>
        /// За препятствием у полосы не успеть снизиться: с этой стороны не сесть. Самолёт уходит на второй круг, пока полосу
        /// не укажут с другого конца.
        /// </summary>
        public bool ApproachBlocked { get; private set; }

        /// <summary>
        /// Рельеф на глиссаде до самого торца (2026-12-16). Запас - половина высоты глиссады в этом месте, не больше
        /// <see cref="SafeHeight"/>: ровная земля у полосы не мешает, а всё, что торчит в глиссаду, видно. С постоянными 100 м
        /// ближе 1,5 км к препятствиям пришлось бы причислить саму полосу.
        /// </summary>
        private void LookDown(PlaneState s, double dt, double heading)
        {
            _lookIn -= dt;
            if (_lookIn > 0.0)
            {
                return;
            }
            _lookIn = LookEvery;
            _floor = 0.0;
            _need = 0.0;
            if (Terrain == null || s.BodyRadius <= 0.0)
            {
                return;
            }
            GlideRay(s, s.Heading);
            if (Math.Abs(Turn(s.Heading, heading)) > 5.0)
            {
                GlideRay(s, heading);
            }
        }

        private void GlideRay(PlaneState s, double bearing)
        {
            double speed = Math.Max(s.Speed, 30.0);
            double off = Turn(TargetHeading, bearing) * Deg;
            double field = s.Altitude - s.RunwayHeight;
            double length = Math.Min(speed * LookTime, -s.RunwayAlong / Math.Max(Math.Cos(off), 0.5));
            for (double away = 0.0; away <= length; away += GlideStep)
            {
                double along = s.RunwayAlong + away * Math.Cos(off);
                if (along > 0.0)
                {
                    return;
                }
                double latitude, longitude;
                RoverMath.Ahead(s.Latitude, s.Longitude, bearing, away, s.BodyRadius, out latitude, out longitude);
                double ground = Terrain(latitude, longitude);
                double glide = (AimPoint - along) * Math.Tan(GlideAngle * Deg);
                double top = ground + Math.Min(SafeHeight, glide * 0.5);
                if (top - field <= glide)
                {
                    continue;
                }
                _floor = Math.Max(_floor, top);
                _need = Math.Max(_need, Math.Atan2(top - s.Altitude, Math.Max(away - speed * LookLag, LookStep)) / Deg);
                // Закрыт заход только тем, что стоит на оси: гору сбоку, на которую нос смотрит при доворотах, обойдёт курс.
                if (Math.Abs(s.RunwayAcross + away * Math.Sin(off)) < 150.0
                    && top - field > (AimPoint - along) * Math.Tan(SteepestApproach * Deg))
                {
                    ApproachBlocked = true;
                }
            }
        }
    }
}
