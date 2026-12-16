using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Что самолёт делает сейчас.</summary>
    public enum PlaneStage
    {
        /// <summary>Разбег по полосе.</summary>
        Roll,

        /// <summary>В воздухе: держит высоту, курс и скорость.</summary>
        Fly,

        /// <summary>Разбег не вышел: автопилот прекращён.</summary>
        Aborted,

        /// <summary>Посадка (2026-12-15): заход на полосу, выравнивание и пробег, см. <see cref="PlaneFlight.Phase"/>.</summary>
        Land,

        /// <summary>Сел и остановился: автопилот своё сделал.</summary>
        Landed,
    }

    /// <summary>Что мост знает о самолёте на этом шаге. Углы - градусы, скорости вращения - рад/с.</summary>
    public struct PlaneState
    {
        /// <summary>Скорость относительно воздуха, м/с.</summary>
        public double Speed;

        /// <summary>Высота над уровнем моря и над землёй, м.</summary>
        public double Altitude, Radar;

        /// <summary>Курс носа (0 - север, 90 - восток), тангаж (нос вверх +), крен (вправо +).</summary>
        public double Heading, Pitch, Bank;

        /// <summary>Наклон скорости к горизонту, вверх +.</summary>
        public double Climb;

        /// <summary>Угол атаки (нос выше скорости +) и скольжение (скорость правее носа +).</summary>
        public double Attack, Slip;

        /// <summary>Скорости вращения: крен вправо, нос вверх, нос вправо - знаки как у входов игры.</summary>
        public double RollRate, PitchRate, YawRate;

        /// <summary>Наибольшее ускорение вращения от рулей, маховиков и подвеса, рад/с².</summary>
        public double RollAccel, PitchAccel, YawAccel;

        public bool Landed;

        /// <summary>Тяжесть здесь, м/с².</summary>
        public double Gravity;

        /// <summary>
        /// Место относительно полосы (только при посадке): вдоль неё от порога (до порога «-»), вправо от оси (вправо «+») и
        /// высота над уровнем порога, м.
        /// </summary>
        public double RunwayAlong, RunwayAcross, RunwayHeight;

        /// <summary>Где самолёт и радиус тела, м (для полёта по точкам).</summary>
        public double Latitude, Longitude, BodyRadius;
    }

    /// <summary>Что отдать игре: входы -1…1 («+» - крен вправо, нос вверх, нос вправо), газ 0…1.</summary>
    public struct PlaneCommand
    {
        public double Roll, Pitch, Yaw, Throttle;

        /// <summary>Поворот носового колеса на разбеге, «+» - вправо.</summary>
        public double Steer;

        /// <summary>Шасси пора убрать.</summary>
        public bool GearUp;

        /// <summary>Шасси пора выпустить (посадка).</summary>
        public bool GearDown;

        /// <summary>Тормоза колёс нужны (пробег).</summary>
        public bool Brake;
    }

    /// <summary>
    /// Автопилот реактивного самолёта (2026-12-11, первый этап): взлёт с полосы, затем высота над уровнем моря, курс и
    /// скорость. Высота и курс задают нужные наклон траектории и крен, из них - скорости вращения, а скорости ведёт
    /// регулятор по тому, чем рулить сейчас (<see cref="PlaneState.PitchAccel"/>): у рулей это зависит от напора, и
    /// постоянные усиления годились бы только для одного самолёта на одной скорости. Тяга - по скорости, с накоплением:
    /// сопротивление и тягу автопилот не знает.
    /// <para>
    /// Свой регулятор, а не <see cref="AttitudeRegulator"/>: тот ведёт нос к направлению, а самолёту нужен крен,
    /// поворот без скольжения и тангаж по перегрузке; воздух к тому же всё время возвращает нос к скорости.
    /// </para>
    /// </summary>
    public sealed partial class PlaneFlight
    {
        /// <summary>Нос поднимают с этой скорости, м/с.</summary>
        public const double RotateSpeed = 55.0;

        /// <summary>На столько градусов выше стояночного тангажа тянут на разбеге и с такой скоростью, °/с.</summary>
        public const double RotatePitch = 8.0;

        public const double RotateRate = 3.0;

        /// <summary>Разбег ушёл от курса полосы дальше этого, °, - прекратить: впереди трава и постройки.</summary>
        public const double RunwayDrift = 25.0;

        public const double MaxBank = 30.0;
        public const double MaxClimb = 20.0;
        public const double MaxDive = 12.0;

        /// <summary>Угол атаки дальше этого не растёт, °.</summary>
        public const double MaxAttack = 15.0;

        /// <summary>Ниже этой высоты над землёй не снижаемся и после взлёта сначала набираем, а не поворачиваем, м.</summary>
        public const double SafeHeight = 100.0;

        /// <summary>Шасси убирают выше этой высоты над землёй, м.</summary>
        public const double GearHeight = 20.0;

        private const double Deg = Math.PI / 180.0;
        private const double ClimbGain = 0.1;
        private const double PathGain = 0.8;
        private const double TurnGain = 0.2;
        private const double MaxTurnRate = 3.0;
        private const double BankGain = 1.5;
        private const double MaxRollRate = 0.6;
        private const double SlipGain = 1.5;

        /// <summary>Нужный наклон траектории меняется не быстрее этого, °/с, и не больше, чем позволяет запас скорости.</summary>
        private const double ClimbSlew = 4.0, SpeedForClimb = 0.2;

        /// <summary>Постоянная времени регулятора скоростей вращения и накопителя, с.</summary>
        private const double RateTime = 0.4;

        private const double TrimTime = 1.0;

        /// <summary>
        /// Меньше этого ускорения не считаем, рад/с²: на разбеге рули почти пустые. Выше <see cref="TrimAccel"/> накопитель
        /// не замедляется: у вертлявого самолёта балансировку всё равно надо набрать за секунды.
        /// </summary>
        private const double LeastAccel = 0.2;

        private const double TrimAccel = 2.0;

        /// <summary>Колесо на разбеге: доля хода на рад/с недостачи рыскания и накопление, 1/с на рад/с.</summary>
        private const double SteerGain = 6.0, SteerTrimGain = 4.0;

        private const double ThrottleGain = 0.08;
        private const double ThrottleTrim = 0.015;
        private const double ThrottleDamp = 0.08;

        private double _rollTrim, _pitchTrim, _yawTrim, _steerTrim;
        private double _throttle;
        private double _runway, _ground, _rotate, _field = double.NaN, _speedWas = double.NaN, _climbWas = double.NaN;
        private bool _airborne, _gearUp, _line;

        /// <summary>Взлёт с полосы: курс разбега и стояночный тангаж берутся из первого шага.</summary>
        public static PlaneFlight TakeOff(double altitude, double heading, double speed, double? runway = null)
        {
            var flight = new PlaneFlight(PlaneStage.Roll, altitude, heading, speed, 1.0);
            if (runway != null)
            {
                // 2026-12-15: ось полосы известна (мост нашёл её у космодрома): держим её, а не курс, с каким самолёт стоит.
                flight._runway = ((runway.Value % 360.0) + 360.0) % 360.0;
                flight._line = true;
            }
            return flight;
        }

        /// <summary>Взять управление в воздухе; <paramref name="throttle"/> - газ сейчас, с него и начнём.</summary>
        public static PlaneFlight Hold(double altitude, double heading, double speed, double throttle)
        {
            return new PlaneFlight(PlaneStage.Fly, altitude, heading, speed, throttle);
        }

        private PlaneFlight(PlaneStage stage, double altitude, double heading, double speed, double throttle)
        {
            Stage = stage;
            Set(altitude, heading, speed);
            _throttle = Clamp(throttle, 0.0, 1.0);
            _runway = double.NaN;
            _airborne = stage == PlaneStage.Fly;
        }

        public PlaneStage Stage { get; private set; }

        public double TargetAltitude { get; private set; }

        public double TargetHeading { get; private set; }

        public double TargetSpeed { get; private set; }

        /// <summary>Наклон траектории и крен, которых сейчас добиваемся, ° - для журнала и проверок.</summary>
        public double WantClimb { get; private set; }

        public double WantBank { get; private set; }

        /// <summary>Новые цели, можно на ходу; маршрут этим отменяется.</summary>
        public void Set(double altitude, double heading, double speed)
        {
            TargetAltitude = altitude;
            TargetHeading = ((heading % 360.0) + 360.0) % 360.0;
            TargetSpeed = speed;
            _route.Clear();
            Circling = false;
        }

        /// <summary>Осью правит пилот: накопленную балансировку по ней забыть.</summary>
        public void Forget(bool roll, bool pitch, bool yaw)
        {
            _rollTrim = roll ? 0.0 : _rollTrim;
            _pitchTrim = pitch ? 0.0 : _pitchTrim;
            _yawTrim = yaw ? 0.0 : _yawTrim;
        }

        public PlaneCommand Step(PlaneState s, double dt)
        {
            var command = new PlaneCommand();
            if (Stage == PlaneStage.Aborted || dt <= 0.0)
            {
                return command;
            }
            if (Stage == PlaneStage.Land)
            {
                return Approach(s, dt);
            }
            if (Stage == PlaneStage.Landed)
            {
                return new PlaneCommand { Brake = true };
            }
            return Stage == PlaneStage.Roll ? Roll(s, dt) : Fly(s, dt);
        }

        private PlaneCommand Roll(PlaneState s, double dt)
        {
            if (double.IsNaN(_field))
            {
                if (double.IsNaN(_runway))
                {
                    _runway = s.Heading;
                }
                _ground = s.Pitch;
                _rotate = s.Pitch;
                _field = s.Altitude;
            }
            // Знаем ось полосы - ещё и тянемся к её середине: 3° на каждые 100 м бокового сноса, но не больше 3°.
            double off = Turn(s.Heading, _runway + (_line ? Clamp(-s.RunwayAcross * 0.03, -3.0, 3.0) : 0.0));
            if (Math.Abs(off) > RunwayDrift)
            {
                Stage = PlaneStage.Aborted;
                return new PlaneCommand();
            }
            // Оторвался: колёса не на земле и уже поднялся - подскок на кочке этим не считается. По высоте над стартом,
            // а не над землёй: полоса космодрома стоит над рельефом.
            if (!s.Landed && s.Altitude - _field > 3.0 && s.Climb > 0.0)
            {
                Stage = PlaneStage.Fly;
                _airborne = true;
                return Fly(s, dt);
            }

            var command = new PlaneCommand { Throttle = 1.0 };
            double wantPitch = 0.0;
            if (s.Speed > RotateSpeed)
            {
                // Тяжёлому самолёту на этой скорости не взлететь: тяга полная, нос ждёт поднятым, но чуть выше с ростом
                // скорости.
                double limit = _ground + RotatePitch + Clamp((s.Speed - 90.0) * 0.1, 0.0, 4.0);
                _rotate = Math.Min(limit, _rotate + RotateRate * dt);
                wantPitch = Clamp((_rotate - s.Pitch) * Deg * 1.5, -0.3, 0.3);
            }
            command.Pitch = s.Speed > RotateSpeed ? Axis(ref _pitchTrim, wantPitch, s.PitchRate, s.PitchAccel, dt) : 0.0;
            command.Roll = Axis(ref _rollTrim, Clamp(-s.Bank * Deg * BankGain, -0.3, 0.3), s.RollRate, s.RollAccel, dt);
            // 2026-12-15: у самолёта автора тянул один двигатель из двух, нос уходил с курса полосы на градус в секунду, а
            // прежний закон (доля ошибки курса, на скорости ещё и поделённая) давал колесу 0,1: самолёт съехал с полосы.
            // Теперь нужная скорость рыскания по ошибке курса, а недостачу и постоянный увод копит накопитель колеса;
            // руль - тем же регулятором скоростей вращения, что в воздухе.
            Steer(ref command, s, off, dt);
            return command;
        }

        /// <summary>Курс на земле: колесо и руль направления держат нос на оси полосы (разбег и пробег).</summary>
        private void Steer(ref PlaneCommand command, PlaneState s, double off, double dt)
        {
            double wantYaw = Clamp(off * Deg * 0.4, -0.15, 0.15);
            double yawError = wantYaw - s.YawRate;
            _steerTrim = Clamp(_steerTrim + yawError * SteerTrimGain * dt, -1.0, 1.0);
            command.Steer = Clamp(yawError * SteerGain + _steerTrim, -1.0, 1.0);
            command.Yaw = Axis(ref _yawTrim, wantYaw, s.YawRate, s.YawAccel, dt);
        }

        private PlaneCommand Fly(PlaneState s, double dt, double? course = null, double reach = double.MaxValue)
        {
            double speed = Math.Max(s.Speed, 30.0);
            double g = s.Gravity > 0.0 ? s.Gravity : 9.81;

            if (course == null && Routing && s.Radar >= SafeHeight)
            {
                TargetHeading = (RouteCourse(s) + 720.0) % 360.0;
            }
            double heading = course ?? (s.Radar < SafeHeight && !double.IsNaN(_runway) ? _runway : TargetHeading);
            if (s.Radar >= SafeHeight)
            {
                _runway = double.NaN;
            }
            // Над последней точкой самолёт ходит по кругу и прямо дальше его радиуса не уйдёт.
            Look(s, dt, heading, Circling ? Math.Min(reach, CircleRadius * TurnRadius(s.Speed, g)) : reach);

            double up = Math.Min(60.0, 0.3 * speed), down = Math.Min(30.0, 0.15 * speed);
            double vertical = Clamp((Math.Max(TargetAltitude, _floor) - s.Altitude) * ClimbGain, -down, up);
            double climb = Clamp(Math.Asin(Clamp(vertical / speed, -1.0, 1.0)) / Deg, -MaxDive, MaxClimb);
            // Гора близко: наклон по ошибке высоты мал, а нужен тот, с которым над ней пройти.
            if (_need > 0.0)
            {
                climb = Math.Max(climb, Math.Min(_need, MaxClimb));
            }
            // На малой скорости набирать нечем: сначала разогнаться.
            climb = Math.Min(climb, Clamp((s.Speed - 50.0) * 0.5, 0.0, MaxClimb));
            if (s.Radar < SafeHeight)
            {
                climb = Math.Max(climb, Math.Min((SafeHeight - s.Radar) * 0.1, 8.0));
            }
            // 2026-12-15, журнал автора: после отрыва нужный наклон сразу прыгал от 0 до 17,5°, траектория перелетала до 23°,
            // тангаж доходил до 28°, а скорость при полном газе падала со 110 до 105 м/с. Теперь запас скорости над
            // целевой ограничивает набор (нехватка 45 м/с оставляет 11°), а сам наклон нарастает не быстрее 4°/с.
            if (climb > 0.0 && s.Speed < TargetSpeed)
            {
                climb = Math.Min(climb, Math.Max(3.0, MaxClimb - (TargetSpeed - s.Speed) * SpeedForClimb));
            }
            TerrainSteep = _need > 5.0 && _need > climb + 3.0;
            climb = Slew(climb, s, dt, ClimbSlew);

            PlaneCommand command = Control(s, dt, climb, heading);
            _gearUp = _gearUp || _airborne && s.Radar > GearHeight && s.Climb > 0.0;
            command.GearUp = _gearUp;
            return command;
        }

        /// <summary>Нужный наклон траектории меняется не быстрее <paramref name="rate"/> °/с.</summary>
        private double Slew(double climb, PlaneState s, double dt, double rate)
        {
            double was = double.IsNaN(_climbWas) ? s.Climb : _climbWas;
            _climbWas = Clamp(climb, was - rate * dt, was + rate * dt);
            return _climbWas;
        }

        /// <summary>
        /// Рули и газ по нужным наклону траектории и курсу: общее для набора высоты и захода на посадку. Газ - по
        /// <see cref="TargetSpeed"/>.
        /// </summary>
        private PlaneCommand Control(PlaneState s, double dt, double climb, double heading)
        {
            double speed = Math.Max(s.Speed, 30.0);
            double g = s.Gravity > 0.0 ? s.Gravity : 9.81;
            WantClimb = climb;
            double turn = Clamp(Turn(s.Heading, heading) * TurnGain, -MaxTurnRate, MaxTurnRate);
            double most = Clamp((s.Radar - 20.0) * 0.4, 5.0, MaxBank);
            WantBank = Clamp(Math.Atan(speed * turn * Deg / g) / Deg, -most, most);

            // Перегрузка, при которой траектория поворачивается к нужному наклону в этом крене; из неё - тангаж.
            double bank = Clamp(s.Bank, -60.0, 60.0) * Deg;
            double path = s.Climb * Deg;
            double load = (speed * PathGain * (climb - s.Climb) * Deg / g + Math.Cos(path)) / Math.Cos(bank);
            load = Clamp(load, 0.2, 3.0);
            double pitchRate = g / speed * (load - Math.Cos(path) * Math.Cos(bank));
            if (s.Attack > MaxAttack)
            {
                pitchRate = Math.Min(pitchRate, -(s.Attack - MaxAttack) * Deg);
            }
            double rollRate = Clamp((WantBank - s.Bank) * Deg * BankGain, -MaxRollRate, MaxRollRate);
            double yawRate = g / speed * Math.Sin(bank) * Math.Cos(s.Pitch * Deg) + s.Slip * Deg * SlipGain;

            var command = new PlaneCommand
            {
                Roll = Axis(ref _rollTrim, rollRate, s.RollRate, s.RollAccel, dt),
                Pitch = Axis(ref _pitchTrim, pitchRate, s.PitchRate, s.PitchAccel, dt),
                Yaw = Axis(ref _yawTrim, yawRate, s.YawRate, s.YawAccel, dt),
                Throttle = Throttle(s, dt),
            };
            return command;
        }

        private double Throttle(PlaneState s, double dt)
        {
            double gain = double.IsNaN(_speedWas) ? 0.0 : (s.Speed - _speedWas) / dt;
            _speedWas = s.Speed;
            double error = TargetSpeed - s.Speed;
            double value = _throttle + error * ThrottleGain - gain * ThrottleDamp;
            // Накапливаем, только пока газу есть куда идти: иначе после долгого разгона он держался бы на упоре.
            if (!(value > 1.0 && error > 0.0) && !(value < 0.0 && error < 0.0))
            {
                _throttle = Clamp(_throttle + error * ThrottleTrim * dt, 0.0, 1.0);
            }
            return Clamp(value, 0.0, 1.0);
        }

        /// <summary>Отклонение руля, чтобы вращаться со скоростью <paramref name="want"/> рад/с.</summary>
        private static double Axis(ref double trim, double want, double rate, double accel, double dt)
        {
            double error = want - rate;
            double effect = Math.Max(accel, LeastAccel);
            trim = Clamp(trim + error / (Math.Min(effect, TrimAccel) * RateTime * TrimTime) * dt, -1.0, 1.0);
            return Clamp(error / (effect * RateTime) + trim, -1.0, 1.0);
        }

        /// <summary>На сколько градусов повернуть от <paramref name="from"/> к <paramref name="to"/>, вправо +.</summary>
        public static double Turn(double from, double to)
        {
            double turn = (to - from) % 360.0;
            if (turn > 180.0)
            {
                turn -= 360.0;
            }
            return turn < -180.0 ? turn + 360.0 : turn;
        }

        private static double Clamp(double value, double low, double high)
        {
            return Math.Max(low, Math.Min(high, value));
        }
    }
}
