using System;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Что самолёт делает на посадке (<see cref="PlaneStage.Land"/>).</summary>
    public enum LandPhase
    {
        /// <summary>Выход на ось полосы: лететь к точке на её продолжении в <see cref="PlaneFlight.FinalDistance"/> до порога.</summary>
        Join,

        /// <summary>Глиссада: курс на ось, наклон траектории по глиссаде, у земли - выравнивание.</summary>
        Final,

        /// <summary>Уход на второй круг: набор вдоль полосы с убранными шасси, потом снова <see cref="Join"/>.</summary>
        GoAround,

        /// <summary>Колёса на полосе: газ в ноль, нос на землю, тормоза, ось полосы.</summary>
        Rollout,
    }

    /// <summary>
    /// Посадка самолёта (2026-12-15): заход по прямой на полосу, глиссада 4°, выравнивание у земли, пробег. Положение
    /// относительно полосы приходит из моста в <see cref="PlaneState.RunwayAlong"/>, <see cref="PlaneState.RunwayAcross"/>
    /// и <see cref="PlaneState.RunwayHeight"/>; курс полосы - <see cref="PlaneFlight.TargetHeading"/>, скорость захода -
    /// <see cref="PlaneFlight.TargetSpeed"/> на глиссаде. Рули и газ - тот же регулятор, что и в полёте по высоте.
    /// </summary>
    public sealed partial class PlaneFlight
    {
        /// <summary>
        /// На столько секунд вперёд берётся боковое положение на глиссаде, с (2026-12-16). Без этого курс на ось отставал
        /// на 4-9°, самолёт проскакивал её и касался в 28 м сбоку.
        /// </summary>
        private const double CrossLead = 2.0;

        /// <summary>Угол глиссады, °.</summary>
        public const double GlideAngle = 4.0;

        /// <summary>Точка выхода на ось: столько метров до порога, м.</summary>
        public const double FinalDistance = 8000.0;

        /// <summary>Выход на ось: летим к точке на её продолжении за столько метров до порога, м. Дальше точки выхода разворот
        /// на 180° (радиус около 2,3 км при 115 м/с) кончается уже на оси или рядом, и дальше ведёт глиссада.</summary>
        public const double JoinDistance = 13000.0;

        /// <summary>
        /// Глиссада начинается не дальше этого от порога, м (2026-12-16). Без предела «Сесть» в 82 км от полосы сразу
        /// включало глиссаду: самолёт летел ровно под ней над горами без проверки рельефа и врезался в холм.
        /// </summary>
        public const double FinalFrom = JoinDistance + 2000.0;

        /// <summary>Выравнивание - только не дальше этого от порога, м.</summary>
        private const double FlareFrom = 1000.0;

        /// <summary>Куда целимся сесть: столько метров за порогом, м.</summary>
        public const double AimPoint = 300.0;

        /// <summary>Ниже этой высоты центра масс над землёй начинается выравнивание, м.</summary>
        public const double FlareHeight = 36.0;

        /// <summary>Шасси выпускают, когда до порога меньше стольких метров, м.</summary>
        public const double GearDistance = 7000.0;

        private double _approach;
        private double _glideHeight;

        public LandPhase Phase { get; private set; }

        /// <summary>Высота глиссады над порогом в этом месте, м - для журнала.</summary>
        public double GlideHeight
        {
            get { return _glideHeight; }
        }

        /// <summary>
        /// Сесть на полосу с курсом <paramref name="runwayHeading"/>: начать в воздухе, откуда угодно; <paramref name="speed"/> -
        /// скорость захода, <paramref name="throttle"/> - газ сейчас.
        /// </summary>
        public static PlaneFlight Land(double runwayHeading, double speed, double throttle)
        {
            var flight = new PlaneFlight(PlaneStage.Land, 0.0, runwayHeading, speed, throttle);
            flight._approach = speed;
            flight.Phase = LandPhase.Join;
            return flight;
        }

        private PlaneCommand Approach(PlaneState s, double dt)
        {
            if (Phase == LandPhase.Rollout)
            {
                return Rollout(s, dt);
            }
            double x = s.RunwayAlong, y = s.RunwayAcross;
            double field = s.Altitude - s.RunwayHeight;
            double along = Turn(s.Heading, TargetHeading);
            double tan = Math.Tan(GlideAngle * Deg);
            _glideHeight = (AimPoint - x) * tan;

            if (Phase == LandPhase.GoAround)
            {
                TargetAltitude = field + 500.0;
                TargetSpeed = _approach + 30.0;
                if (x > 5000.0)
                {
                    Phase = LandPhase.Join;
                }
                else
                {
                    PlaneCommand climb = Fly(s, dt, TargetHeading);
                    climb.GearUp = s.Radar > GearHeight && s.Climb > 0.0;
                    return climb;
                }
            }

            if (Phase == LandPhase.Join)
            {
                // В конус вокруг оси, далеко от порога и носом вдоль полосы - на глиссаду; иначе к точке на оси.
                double cone = Math.Max(1000.0, -x * 0.5);
                // Слишком высоко для глиссады (больше 250 м над ней) - не пикировать, а уйти к точке выхода и зайти заново.
                if (x < -2500.0 && x > -FinalFrom && Math.Abs(y) < cone && Math.Abs(along) < 60.0 && s.RunwayHeight < _glideHeight + 250.0)
                {
                    Phase = LandPhase.Final;
                    _lookIn = 0.0;
                }
                else
                {
                    TargetAltitude = field + (FinalDistance + AimPoint) * tan;
                    TargetSpeed = _approach + 25.0;
                    double bearing = Math.Atan2(-y, -JoinDistance - x) / Deg;
                    // Дальше точки выхода самолёт развернётся: горы за ней ему не помеха (кроме радиуса самого разворота).
                    double toJoin = Math.Sqrt((JoinDistance + x) * (JoinDistance + x) + y * y);
                    return Fly(s, dt, TargetHeading + bearing, toJoin + TurnRadius(s.Speed, s.Gravity));
                }
            }

            // Глиссада.
            if (s.Landed)
            {
                Phase = LandPhase.Rollout;
                return Rollout(s, dt);
            }
            if (x > 900.0 && s.Radar > 25.0 || x > -400.0 && Math.Abs(y) > 120.0 && s.Radar > 20.0
                || x > -1500.0 && Math.Abs(along) > 60.0 && s.Radar > 20.0)
            {
                Phase = LandPhase.GoAround;
                return Approach(s, dt);
            }
            TargetSpeed = _approach;
            double cap = Clamp(-x / 1500.0 * 45.0, 10.0, 45.0);
            double lead = Math.Max(1200.0, Math.Max(s.Speed, 30.0) * 10.0);
            double ahead = y + s.Speed * Math.Sin(Turn(TargetHeading, s.Heading) * Deg) * CrossLead;
            double heading = TargetHeading + Clamp(Math.Atan2(-ahead, lead) / Deg, -cap, cap);
            double excess = s.RunwayHeight - _glideHeight;
            double path = -GlideAngle + Clamp(-excess * 0.03, -6.0, GlideAngle);
            // Рельеф до порога: глиссада не ниже него. Дальше - сама полоса, там запас над землёй и должен кончиться.
            TargetAltitude = field + _glideHeight;
            LookDown(s, dt, heading);
            if (ApproachBlocked && x < 0.0)
            {
                Phase = LandPhase.GoAround;
                _lookIn = 0.0;
                return Approach(s, dt);
            }
            if (_floor > 0.0)
            {
                path = Math.Max(path, Clamp((_floor - s.Altitude) * 0.1, -GlideAngle, 10.0));
            }
            if (_need > 0.0)
            {
                path = Math.Max(path, Math.Min(_need, MaxClimb));
            }
            TerrainSteep = _need > 5.0 && _need > path + 3.0;
            // Выравнивать только у полосы: над холмом вдали от неё это сброс газа и снижение в склон (2026-12-16).
            bool flare = s.Radar < FlareHeight && x > -FlareFrom && _floor <= 0.0;
            if (flare)
            {
                // 2026-12-15: был скачок со 6 м/с на 3 при 25 м, самолёт за ним не успел (в журнале касание на 3-4 м/с, разбит).
                // Теперь снижение плавно убывает с высотой: на 36 м оно равно глиссадному, у земли 0,8 м/с.
                double sink = Clamp(s.Radar * 0.18, 0.8, 6.5);
                path = -Math.Asin(Clamp(sink / Math.Max(s.Speed, 30.0), 0.0, 1.0)) / Deg;
            }
            PlaneCommand command = Control(s, dt, Slew(path, s, dt, 3.0), heading);
            if (s.Radar < 12.0)
            {
                command.Throttle = 0.0;
            }
            command.GearDown = x > -GearDistance;
            return command;
        }

        private PlaneCommand Rollout(PlaneState s, double dt)
        {
            if (!s.Landed && s.Radar > 4.0)
            {
                // Подскок: снова в воздухе - на глиссаду, где у самой земли пойдёт выравнивание.
                Phase = LandPhase.Final;
                return Approach(s, dt);
            }
            var command = new PlaneCommand { Throttle = 0.0, GearDown = true };
            // 2026-12-16: было 0,02°/м - с 28 м сбоку за весь пробег возвращался только на 9 м.
            double off = Turn(s.Heading, TargetHeading + Clamp(-s.RunwayAcross * 0.1, -4.0, 4.0));
            double wantPitch = Clamp(-s.Pitch * Deg * 0.6, -0.3, 0.3);
            command.Pitch = Axis(ref _pitchTrim, wantPitch, s.PitchRate, s.PitchAccel, dt);
            command.Roll = Axis(ref _rollTrim, Clamp(-s.Bank * Deg * BankGain, -0.3, 0.3), s.RollRate, s.RollAccel, dt);
            Steer(ref command, s, off, dt);
            // 2026-12-16: порог 75 м/с убран. Самолёт касался на 83 м/с, нос опускал за секунду-две, а потом 9 с и 650 м
            // катился без тормозов: пробег выходил 1,6 км.
            command.Brake = s.Pitch < 4.0;
            if (s.Speed < 1.5)
            {
                Stage = PlaneStage.Landed;
            }
            return command;
        }
    }
}
