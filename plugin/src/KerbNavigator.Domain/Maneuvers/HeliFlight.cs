using System;

namespace KerbNavigator.Domain.Maneuvers
{
    public enum HeliStage
    {
        /// <summary>Угол ноль: тяга при нём - начало отсчёта.</summary>
        CalibrateZero,

        /// <summary>Малый угол: по приросту тяги виден знак и крутизна каждого винта.</summary>
        CalibrateStep,

        /// <summary>Набор высоты и висение.</summary>
        Fly,

        Land,

        /// <summary>Сел: тяга плавно в ноль.</summary>
        Settle,

        Done,

        /// <summary>Винты на угол не отвечают.</summary>
        Failed,
    }

    /// <summary>Несущий винт, как он есть сейчас.</summary>
    public struct HeliRotorState
    {
        /// <summary>Сила лопастей вверх, кН.</summary>
        public double Lift;

        public double Rpm;
    }

    /// <summary>Аппарат на этом шаге. X и Z - любые взаимно перпендикулярные горизонтальные оси, одни и те же весь полёт.</summary>
    public struct HeliState
    {
        /// <summary>Высота над местом старта, м.</summary>
        public double Height;

        public double VerticalSpeed;

        /// <summary>Вес, кН.</summary>
        public double Weight;

        /// <summary>Косинус наклона оси винтов от вертикали.</summary>
        public double TiltCos;

        public bool Landed;

        /// <summary>Где аппарат от места старта, м, и его горизонтальная скорость, м/с.</summary>
        public double X, Z, VelocityX, VelocityZ;
    }

    /// <summary>Что выставить.</summary>
    public struct HeliOutput
    {
        /// <summary>Куда отклонить ось винтов от вертикали: касательные углов по X и Z.</summary>
        public double TiltX, TiltZ;

        /// <summary>Какой вертикальной скорости добивается, м/с, и какую тягу просит, в долях веса.</summary>
        public double WantedSpeed, WantedLift;
    }

    /// <summary>
    /// Взлёт, висение и посадка соосного вертолёта (2026-12-11), первый автопилот после пробы. Тяга по пробе:
    /// у винта растёт с квадратом оборотов и линейно по углу лопастей, около 1,1 веса на градус при 380 об/мин, и
    /// доходит до заданного примерно за полсекунды. Крутизна и знак каждого винта меряются перед взлётом (так видно,
    /// если винт собран наоборот) и пересчитываются по оборотам, по ним из нужной тяги считается угол. Набор высоты
    /// уменьшает угол атаки: по расчёту около 0,9 веса на метр в секунду, и это гасит скорость куда сильнее всего
    /// остального. Поэтому регулятор скорости быстрый, а его накопленная часть большая: она и выбирает эту потерю и
    /// всё прочее, чего мы не знаем про аэродинамику игры. Тягу по силе на лопастях в полёте подправлять нельзя:
    /// такой контур против этой потери медленный, и вместе с контуром высоты он раскачивается.
    /// </summary>
    public sealed class HeliFlight
    {
        /// <summary>Пробный угол калибровки, градусы: при нём тяга меньше веса и при полных оборотах.</summary>
        public const double StepAngle = 0.3;

        private const double ZeroTime = 1.5;
        private const double StepTime = 1.5;

        /// <summary>Последние секунды ступени калибровки, по которым берётся тяга.</summary>
        private const double Averaged = 0.4;

        private const double ClimbSpeed = 3.0;
        private const double DescentSpeed = 2.0;
        private const double TouchSpeed = 0.5;

        /// <summary>
        /// Регулятор вертикальной скорости: ускорение на ошибку, 1/с, и накопление, 1/с². Накопленного должно хватать
        /// на потерю тяги при наборе - 26 м/с² на 3 м/с, и с запасом.
        /// </summary>
        private const double SpeedGain = 7.0;
        private const double SpeedIntegral = 18.0;
        private const double IntegralLimit = 90.0;

        /// <summary>Как быстро меняется нужная скорость, м/с².</summary>
        private const double SpeedRate = 1.5;

        /// <summary>Отклонение угла от нулевого, градусы, и скорость его изменения, градусы в секунду.</summary>
        private const double AngleUp = 8.0, AngleDown = 4.0, AngleRate = 10.0;

        /// <summary>Крутизна меньше этой, веса на градус всех винтов, - винты не отвечают.</summary>
        private const double WeakSlope = 0.05;

        private const double PositionGain = 0.15, VelocityGain = 0.8, DriftIntegral = 0.03, DriftLimit = 0.5;
        private const double MaxTilt = 6.0 * Math.PI / 180.0;
        private const double Gravity = 9.81;

        private readonly int _count;
        private readonly double[] _zeroLift, _stepLift, _slope, _angles;
        private readonly double[] _lowest, _highest;
        private int _samples;
        private double _time;
        private double _wanted;
        private double _integral, _integralX, _integralZ;
        private double _grounded;
        private double _settleLift;
        private bool _airborne;

        public HeliFlight(int rotors, double targetHeight)
        {
            _count = rotors;
            TargetHeight = targetHeight;
            _zeroLift = new double[rotors];
            _stepLift = new double[rotors];
            _slope = new double[rotors];
            _angles = new double[rotors];
            _lowest = new double[rotors];
            _highest = new double[rotors];
        }

        public double TargetHeight { get; }

        public HeliStage Stage { get; private set; }

        /// <summary>Отрывался от земли.</summary>
        public bool Airborne
        {
            get { return _airborne; }
        }

        /// <summary>Угол лопастей винта, градусы.</summary>
        public double Angle(int rotor)
        {
            return _angles[rotor];
        }

        /// <summary>«Сесть»: в воздухе - снижаться, ещё на земле - просто закончить.</summary>
        public void Land()
        {
            if (Stage == HeliStage.Fly)
            {
                Enter(_airborne ? HeliStage.Land : HeliStage.Settle);
            }
            else if (Stage == HeliStage.CalibrateZero || Stage == HeliStage.CalibrateStep)
            {
                Enter(HeliStage.Done);
            }
        }

        public HeliOutput Step(double dt, HeliState state, HeliRotorState[] rotors)
        {
            _time += dt;
            _airborne |= !state.Landed && state.Height > 0.3;
            switch (Stage)
            {
                case HeliStage.CalibrateZero:
                    Calibrate(dt, rotors, _zeroLift, 0.0, ZeroTime);
                    if (_time >= ZeroTime)
                    {
                        Enter(HeliStage.CalibrateStep);
                    }
                    return new HeliOutput();

                case HeliStage.CalibrateStep:
                    Calibrate(dt, rotors, _stepLift, StepAngle, StepTime);
                    if (_time >= StepTime)
                    {
                        Enter(Slopes(state.Weight, rotors) ? HeliStage.Fly : HeliStage.Failed);
                    }
                    return new HeliOutput();

                case HeliStage.Fly:
                    return Drive(dt, state, rotors, Climb(TargetHeight - state.Height));

                case HeliStage.Land:
                    _grounded = state.Landed || (state.Height < 0.15 && Math.Abs(state.VerticalSpeed) < 0.2)
                        ? _grounded + dt : 0.0;
                    if (_grounded >= 0.3)
                    {
                        _settleLift = Math.Min(1.0, Lift(state, rotors));
                        Enter(HeliStage.Settle);
                        return Settle(dt, state, rotors);
                    }
                    return Drive(dt, state, rotors,
                        -Math.Max(TouchSpeed, Math.Min(DescentSpeed, 0.3 * state.Height)));

                case HeliStage.Settle:
                    return Settle(dt, state, rotors);

                default:
                    return new HeliOutput();
            }
        }

        private void Enter(HeliStage stage)
        {
            Stage = stage;
            _time = 0.0;
            _samples = 0;
        }

        private void Calibrate(double dt, HeliRotorState[] rotors, double[] lift, double angle, double length)
        {
            for (int i = 0; i < _count; i++)
            {
                Turn(i, angle, dt);
            }
            if (_time < length - Averaged)
            {
                return;
            }
            _samples++;
            for (int i = 0; i < _count; i++)
            {
                lift[i] += (rotors[i].Lift - lift[i]) / _samples;
            }
        }

        /// <summary>Крутизна каждого винта, кН на градус и на (об/мин)².</summary>
        private bool Slopes(double weight, HeliRotorState[] rotors)
        {
            double total = 0.0;
            for (int i = 0; i < _count; i++)
            {
                double square = rotors[i].Rpm * rotors[i].Rpm;
                _slope[i] = square > 0.0 ? (_stepLift[i] - _zeroLift[i]) / StepAngle / square : 0.0;
                total += Math.Abs(_slope[i]) * square;
                // Угол, при котором винт не тянет: лопасти могли быть приставлены с поворотом.
                double step = _stepLift[i] - _zeroLift[i];
                double zero = Math.Abs(step) > 1e-9 ? -_zeroLift[i] / step * StepAngle : 0.0;
                zero = Clamp(zero, -3.0, 3.0);
                double sign = Math.Sign(_slope[i]);
                _lowest[i] = zero - (sign < 0.0 ? AngleUp : AngleDown);
                _highest[i] = zero + (sign < 0.0 ? AngleDown : AngleUp);
                _zeroLift[i] = zero;
            }
            return total >= WeakSlope * weight;
        }

        private static double Climb(double error)
        {
            double away = Math.Abs(error);
            double speed = Math.Min(Math.Sqrt(2.0 * 0.6 * away), 0.35 * away);
            return error >= 0.0 ? Math.Min(ClimbSpeed, speed) : -Math.Min(DescentSpeed, speed);
        }

        private HeliOutput Drive(double dt, HeliState state, HeliRotorState[] rotors, double speed)
        {
            _wanted += Clamp(speed - _wanted, -SpeedRate * dt, SpeedRate * dt);
            double error = _wanted - state.VerticalSpeed;
            double accel = SpeedGain * error + _integral;
            double lift = (Gravity + accel) / Gravity / Math.Max(0.8, state.TiltCos);
            // Угол упёрся в предел - накопление в ту же сторону не растёт.
            if (Collective(dt, state, rotors, lift) * error <= 0.0)
            {
                _integral = Clamp(_integral + SpeedIntegral * error * dt, -IntegralLimit, IntegralLimit);
            }

            var output = new HeliOutput { WantedSpeed = _wanted, WantedLift = lift };
            // У самой земли ровно: наклон опрокинул бы на опорах.
            if (state.Height > 1.0)
            {
                _integralX = Clamp(_integralX - DriftIntegral * state.X * dt, -DriftLimit, DriftLimit);
                _integralZ = Clamp(_integralZ - DriftIntegral * state.Z * dt, -DriftLimit, DriftLimit);
                double x = (-PositionGain * state.X - VelocityGain * state.VelocityX + _integralX) / Gravity;
                double z = (-PositionGain * state.Z - VelocityGain * state.VelocityZ + _integralZ) / Gravity;
                double tilt = Math.Sqrt(x * x + z * z);
                double scale = tilt > Math.Tan(MaxTilt) ? Math.Tan(MaxTilt) / tilt : 1.0;
                output.TiltX = x * scale;
                output.TiltZ = z * scale;
            }
            return output;
        }

        private HeliOutput Settle(double dt, HeliState state, HeliRotorState[] rotors)
        {
            // Из полёта на посадку тяга в ноль за секунду; без отрыва - сразу.
            double lift = _settleLift * Math.Max(0.0, 1.0 - _time);
            Collective(dt, state, rotors, lift);
            if (_time >= 1.5)
            {
                Enter(HeliStage.Done);
            }
            return new HeliOutput { WantedLift = lift };
        }

        /// <summary>
        /// Углы под нужную тягу, поровну на винты. Возвращает 1, если на неё не хватило угла вверх, -1 - вниз, 0 -
        /// угол в пределах.
        /// </summary>
        private int Collective(double dt, HeliState state, HeliRotorState[] rotors, double lift)
        {
            int pinned = 0;
            for (int i = 0; i < _count; i++)
            {
                double slope = _slope[i] * rotors[i].Rpm * rotors[i].Rpm;
                double angle = _zeroLift[i];
                if (Math.Abs(slope) > 1e-6)
                {
                    angle += lift * state.Weight / _count / slope;
                }
                double allowed = Clamp(angle, _lowest[i], _highest[i]);
                if (allowed != angle)
                {
                    pinned = Math.Sign((angle - allowed) * slope);
                }
                Turn(i, allowed, dt);
            }
            return pinned;
        }

        private void Turn(int rotor, double angle, double dt)
        {
            _angles[rotor] += Clamp(angle - _angles[rotor], -AngleRate * dt, AngleRate * dt);
        }

        private double Lift(HeliState state, HeliRotorState[] rotors)
        {
            double lift = 0.0;
            for (int i = 0; i < _count; i++)
            {
                lift += rotors[i].Lift;
            }
            return state.Weight > 0.0 ? Math.Max(0.0, lift / state.Weight) : 0.0;
        }

        private static double Clamp(double value, double low, double high)
        {
            return value < low ? low : value > high ? high : value;
        }
    }
}
