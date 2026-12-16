using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Полёт по точкам (2026-12-16, просьба автора). Точки проходятся по очереди на заданных высоте и скорости: поворот на
    /// следующую начинается заранее, по радиусу разворота, чтобы не проскакивать; над последней самолёт кружит. Точка
    /// внутри круга разворота недостижима (самолёт ходил бы вокруг неё), поэтому от неё сначала отходят прямо.
    /// </summary>
    public sealed partial class PlaneFlight
    {
        /// <summary>Меньше этого радиус разворота не берём, м.</summary>
        private const double LeastTurnRadius = 500.0;

        /// <summary>Круг над последней точкой - во столько радиусов разворота.</summary>
        private const double CircleRadius = 1.3;

        private readonly List<RoverPoint> _route = new List<RoverPoint>();
        private bool _extend;

        /// <summary>Летим по точкам (или кружим над последней).</summary>
        public bool Routing
        {
            get { return _route.Count > 0; }
        }

        /// <summary>Последняя точка достигнута: кружим над ней.</summary>
        public bool Circling { get; private set; }

        /// <summary>Сколько точек уже пройдено: мост убирает их из начала списка.</summary>
        public int Passed { get; private set; }

        /// <summary>До ближайшей точки, м.</summary>
        public double PointAway { get; private set; }

        /// <summary>Новый маршрут, можно на ходу; пустой - дальше держать нынешний курс.</summary>
        public void Fly(IList<RoverPoint> route)
        {
            _route.Clear();
            _route.AddRange(route);
            _extend = false;
            Circling = false;
            Passed = 0;
        }

        /// <summary>Радиус разворота на этой скорости: по крену <see cref="MaxBank"/> и по наибольшей угловой скорости.</summary>
        public static double TurnRadius(double speed, double gravity)
        {
            double g = gravity > 0.0 ? gravity : 9.81;
            double byBank = speed * speed / (g * Math.Tan(MaxBank * Deg));
            return Math.Max(LeastTurnRadius, Math.Max(byBank, speed / (MaxTurnRate * Deg)));
        }

        /// <summary>Курс по маршруту; заодно отмечает пройденные точки.</summary>
        private double RouteCourse(PlaneState s)
        {
            double radius = TurnRadius(s.Speed, s.Gravity);
            for (;;)
            {
                RoverPoint to = _route[0];
                double away = RoverMath.Distance(s.Latitude, s.Longitude, to.Latitude, to.Longitude, s.BodyRadius);
                double bearing = RoverMath.Bearing(s.Latitude, s.Longitude, to.Latitude, to.Longitude);
                double error = Math.Abs(Turn(s.Heading, bearing));
                PointAway = away;
                if (_route.Count > 1)
                {
                    RoverPoint next = _route[1];
                    double turn = Math.Abs(Turn(bearing,
                        RoverMath.Bearing(to.Latitude, to.Longitude, next.Latitude, next.Longitude)));
                    double lead = radius * Math.Tan(Math.Min(turn, 120.0) * Deg / 2.0);
                    // Пройдена: пора поворачивать, или промахнулись рядом и она уже позади.
                    if (away < Math.Max(lead, 0.2 * radius) || error > 90.0 && away < radius)
                    {
                        _route.RemoveAt(0);
                        Passed++;
                        _extend = false;
                        continue;
                    }
                }
                else if (!Circling && away < CircleRadius * radius)
                {
                    Circling = true;
                }
                if (Circling && _route.Count == 1)
                {
                    // По часовой стрелке: центр справа, дальше круга - доворачиваем к нему.
                    double circle = CircleRadius * radius;
                    return bearing - 90.0 + Clamp((away - circle) / circle, -1.0, 1.0) * 90.0;
                }
                Circling = false;
                if (!_extend && error > 30.0 && away < 2.0 * radius * Math.Sin(error * Deg))
                {
                    _extend = true;
                }
                else if (_extend && away > 2.5 * radius)
                {
                    _extend = false;
                }
                return _extend ? s.Heading : bearing;
            }
        }
    }
}
