using System;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Модель соосного вертолёта для проверок (2026-12-11), по пробе автора: 1,393 т, два винта, тяга винта
    /// 5,3·10⁻⁵ кН на (об/мин)² и градус, лопасть на 2,2 м от оси. Угол атаки уменьшает набор высоты
    /// (atan(v / скорость лопасти)) сразу, а угол лопасти доходит до заданного не сразу: так в игре, силу она считает
    /// каждый шаг по тому, что есть. Наклон тоже запаздывает, земля держит снизу. В перелёте поток сквозь наклонённый
    /// винт отнимает тягу так же, как набор высоты, а воздух тормозит; сколько именно, в пробе не мерили, поэтому
    /// проверки берут разное сопротивление.
    /// </summary>
    internal sealed class HeliFlightModel
    {
        private const double Dt = 0.02;
        private const double Gravity = 9.81;

        public double Mass = 1.393;
        public double Rpm = 460.0;
        public double Slope = 5.3e-5;
        public double LiftLag = 0.25;
        public double TiltLag = 0.5;

        /// <summary>Наибольшая скорость наклона, рад/с (одиночный несущий: гироскопы прецессируют, 2026-12-11); 0 - без предела.</summary>
        public double TiltLimit;
        public double Radius = 2.2;

        /// <summary>Разгон мотором при полном моменте и торможение без мотора, об/мин в секунду.</summary>
        public double Accel = 100.0, Brake = 60.0, MotorDecel = 24.0, SpinDrag = 8.0;

        /// <summary>До какой доли предела оборотов дотягивает мотор.</summary>
        public double Reach = 1.0;

        /// <summary>Винты уже раскручены игроком.</summary>
        public bool Spinning;

        /// <summary>Во сколько раз набор высоты сказывается на тяге сильнее расчётного; 0 - никак.</summary>
        public double Inflow = 1.0;

        /// <summary>Знак тяги винтов: -1 - собраны наоборот.</summary>
        public double Sign = 1.0;

        /// <summary>Угол, при котором винт не тянет, градусы.</summary>
        public double Offset;

        /// <summary>Постоянный перекос тяги по X, касательная: гироскопы держат не ту ось.</summary>
        public double Bias;

        public double Height, Speed, X, VelocityX, TiltX, Z, VelocityZ, TiltZ;

        /// <summary>Точка перелёта и скорость; <c>Cruise</c> 0 - висеть над стартом.</summary>
        public double TargetX, TargetZ, Cruise;

        /// <summary>Рельеф по X, м относительно старта.</summary>
        public Func<double, double> Terrain;

        /// <summary>Сопротивление воздуха: ускорение на м/с и на (м/с)².</summary>
        public double Drag = 0.05, Drag2;

        /// <summary>Радиус лопасти, который знает автопилот, к настоящему <see cref="Radius"/>.</summary>
        public double Seen = 1.0;

        /// <summary>Точки цепочки после <c>TargetX</c>, <c>TargetZ</c>: пара X, Z.</summary>
        public System.Collections.Generic.List<double[]> Next = new System.Collections.Generic.List<double[]>();

        /// <summary>Наименьшая скорость в промежуточных точках и наибольший промах мимо них.</summary>
        public double SlowestPass = double.MaxValue, WidestPass;

        private double _closest = double.MaxValue;

        /// <summary>Рельеф по X и Z вместо <see cref="Terrain"/>.</summary>
        public Func<double, double, double> Ground2;

        /// <summary>Нажали «Стоп»: как пилот, к следующей точке не переходим.</summary>
        public bool Stopped;

        /// <summary>Под аппаратом негде сесть.</summary>
        public bool Unfit;

        /// <summary>Въехал в склон или стену.</summary>
        public bool Crashed;

        /// <summary>Наибольшая скорость, наименьший просвет в пути и самый дальний заход за точку по X.</summary>
        public double MaxSpeed, LowClearance = double.MaxValue, Overshoot;

        public double Away
        {
            get { return Math.Sqrt((X - TargetX) * (X - TargetX) + (Z - TargetZ) * (Z - TargetZ)); }
        }

        public double Ground
        {
            get { return Ground0(X, Z); }
        }

        private double Ground0(double x, double z)
        {
            return Ground2 != null ? Ground2(x, z) : Terrain == null ? 0.0 : Terrain(x);
        }

        /// <summary>Как пилот: прошли точку - следующая.</summary>
        private void Advance()
        {
            _closest = Math.Min(_closest, Away);
            double going = Math.Sqrt(VelocityX * VelocityX + VelocityZ * VelocityZ);
            if (Next.Count == 0 || !HeliRoute.Reached(Away, going))
            {
                return;
            }
            SlowestPass = Math.Min(SlowestPass, going);
            WidestPass = Math.Max(WidestPass, Away);
            TargetX = Next[0][0];
            TargetZ = Next[0][1];
            Next.RemoveAt(0);
            _closest = double.MaxValue;
        }

        private void Way(ref HeliState state)
        {
            double x = TargetX, z = TargetZ, rest = 0.0;
            foreach (double[] point in Next)
            {
                rest += Math.Sqrt((point[0] - x) * (point[0] - x) + (point[1] - z) * (point[1] - z));
                x = point[0];
                z = point[1];
            }
            state.Rest = rest;
            if (Next.Count > 0)
            {
                double now = Math.Atan2(TargetZ - Z, TargetX - X);
                double then = Math.Atan2(Next[0][1] - TargetZ, Next[0][0] - TargetX);
                state.Pass = HeliRoute.CornerSpeed(Cruise, (then - now) * 180.0 / Math.PI);
            }
            state.AheadStart = -8.0;
            state.AheadStep = 8.0;
            state.Ahead = new double[(int)(Math.Max(80.0, 20.0 * Cruise) / 8.0) + 2];
            for (int i = 0; i < state.Ahead.Length; i++)
            {
                double left = -8.0 + 8.0 * i, fromX = X, fromZ = Z, toX = TargetX, toZ = TargetZ;
                for (int k = 0; ; k++)
                {
                    double leg = Math.Sqrt((toX - fromX) * (toX - fromX) + (toZ - fromZ) * (toZ - fromZ));
                    if (left <= leg || k >= Next.Count)
                    {
                        double share = leg > 1e-6 ? Math.Min(left, leg) / leg : 0.0;
                        state.Ahead[i] = Ground0(fromX + (toX - fromX) * share, fromZ + (toZ - fromZ) * share);
                        break;
                    }
                    left -= leg;
                    fromX = toX;
                    fromZ = toZ;
                    toX = Next[k][0];
                    toZ = Next[k][1];
                }
            }
        }
        /// <summary>
        /// Хвостовой винт (2026-12-11): реактивный момент несущих тянет нос в минус пропорционально их тяге, хвостовой -
        /// куда повернёт угол; боковая сила от него сносит. На земле стойки держат момент до <see cref="Grip"/> - по
        /// первому полёту почти ничего, вертолёт крутится сам. Вращение гонит поток сквозь хвостовой и тормозит его. Числа -
        /// того полёта: 1 кН·м на градус, угол с обратным знаком, лопасть игра считает на 4,9 м от оси.
        /// </summary>
        public bool HasTail;
        public double TailSlope = 3.9e-5, TailSign = -1.0, TailOffset = 0.7, TailRadius = 4.9, TailRpm = 160.0;
        public double Torque = -0.13, Drag0 = -1.2, YawInertia = 9.2, Arm = 4.5, Grip = 0.2;
        public double Heading, MaxHeading, TailBlade;

        /// <summary>Куда вести нос от курса взлёта, рад: в полёте он движется к цели не быстрее 20°/с, как у автопилота.</summary>
        public double FaceGoal, Face;
        public double WheelTorque = 15.0;
        /// <summary>Пока винт разгоняется, привод разворачивает аппарат: по журналу 2026-12-11 около 13 кН·м.</summary>
        public double SpinDrive = 12.7;
        private double _command;

        public double YawRate;
        private double _help;

        private double TailSpeed
        {
            get { return TailOwn ? TailOwnRpm : TailRpm * RpmNow / Rpm; }
        }

        /// <summary>
        /// 2026-12-15: хвостовой крутится сам, у него свой тормоз (в сохранении 1 %), а обороты бывают не измерены.
        /// </summary>
        public bool TailOwn, TailBlind;
        public double TailBrakePercent = 1.0, TailOwnRpm, TailStopRate = 200.0;

        /// <summary>
        /// 2026-12-15, журнал Bell: полный тормоз гасит хвостовой со 160 об/мин за секунду (200 об/мин в секунду), нос при
        /// этом ушёл на 32°, что даёт момент инерции хвостового около 0,74 т·м²; несущий при 49 об/мин в секунду давал
        /// реакцию около 15 кН·м, то есть 2,5 т·м² (15,7 против 15 у гироскопов). Модель на прежнем тормозе уводит нос дальше журнала (сотни градусов против 114°): суть в том, что гироскопы не держат.
        /// </summary>
        public double RotorInertia = 2.5, TailInertia = 0.74;

        /// <summary>Остановка винтов как до 2026-12-15: полный тормоз несущему и хвостовому сразу.</summary>
        public bool Legacy;

        /// <summary>Наибольший уход носа за остановку винтов, рад.</summary>
        public double SpinHeading, SpinTime;
        private double _brakeMoment;
        private bool _inSpin;

        /// <summary>
        /// Что делает <c>HeliRotor.Park</c> после «Готово»: <paramref name="guarded"/> - держит тормоз, пока винт не встал или не
        /// прошло <c>ParkTimeout</c>; иначе (как было) отпускает сразу. Возвращает обороты хвостового через <paramref name="after"/> с.
        /// </summary>
        public double ParkTail(bool guarded, double after)
        {
            double time = 0.0;
            while (guarded && time < HeliFlight.ParkTimeout && !HeliFlight.IsStopped(TailBlind ? 0.0 : TailOwnRpm, !TailBlind))
            {
                TailOwnRpm = Math.Max(0.0, TailOwnRpm - TailStopRate * TailBrakePercent / 100.0 * Dt);
                time += Dt;
            }
            TailBrakePercent = 1.0;
            for (double t = 0.0; t < after; t += Dt)
            {
                TailOwnRpm = Math.Max(0.0, TailOwnRpm - TailStopRate * TailBrakePercent / 100.0 * Dt);
            }
            return TailOwnRpm;
        }

        private double TailThrough
        {
            get { return -VelocityX * Math.Sin(Heading) + VelocityZ * Math.Cos(Heading); }
        }

        private double TailMoment
        {
            get
            {
                double blade = TailSpeed * 2.0 * Math.PI / 60.0 * TailRadius;
                double inflow = blade > 1.0 ? Math.Atan((TailThrough + YawRate * Arm) / blade) * 180.0 / Math.PI : 0.0;
                return TailSlope * TailSpeed * TailSpeed * (TailSign * (TailBlade - TailOffset) - inflow);
            }
        }


        public double MaxHeight, MaxDrift, CalibrationHeight, TouchSpeed;
        public bool Failed;
        public double RpmNow;

        private double _torque;
        private bool _started, _landed;
        private HeliRotorState _state;

        private double _blade;

        public bool Landed
        {
            get { return Height <= Ground; }
        }

        public HeliStage Run(HeliFlight flight, double seconds, double landAt)
        {
            var rotors = new HeliRotorState[2];
            double time = 0.0;
            if (!_started)
            {
                _started = true;
                // Как у автора: сохранённые -2° прижимают к земле.
                _blade = -2.0 * Sign;
                if (Spinning)
                {
                    RpmNow = Rpm;
                    _torque = 1.0;
                }
            }
            _landed = false;
            while (time < seconds && flight.Stage != HeliStage.Done && flight.Stage != HeliStage.Failed)
            {
                if (time >= landAt && !_landed)
                {
                    _landed = true;
                    flight.Land();
                }
                for (int i = 0; i < 2; i++)
                {
                    rotors[i] = new HeliRotorState
                    {
                        Lift = Lift(_blade) / 2.0,
                        Rpm = RpmNow,
                        RpmLimit = Rpm,
                        Torque = _torque,
                        Radius = Radius * Seen,
                    };
                }
                if (HasTail)
                {
                    _state = new HeliRotorState
                    {
                        Lift = TailMoment,
                        Rpm = TailBlind && flight.Stage == HeliStage.SpinDown ? 0.0 : TailSpeed,
                        Blind = TailBlind && flight.Stage == HeliStage.SpinDown,
                        RpmLimit = TailRpm,
                        Torque = _torque,
                        Radius = TailRadius,
                    };
                }
                if (flight.Stage == HeliStage.Fly && Cruise > 0.0 && !Stopped)
                {
                    Advance();
                }
                var state = new HeliState
                {
                    Height = Math.Max(Ground, Height),
                    VerticalSpeed = Speed,
                    Weight = Mass * Gravity,
                    TiltRate = TiltLimit,
                    TiltCos = 1.0 / Math.Sqrt(1.0 + TiltX * TiltX + TiltZ * TiltZ),
                    Landed = Landed,
                    X = X - TargetX,
                    Z = Z - TargetZ,
                    VelocityX = VelocityX,
                    VelocityZ = VelocityZ,
                    Cruise = Cruise,
                    Ground = Ground,
                    Unfit = Unfit,
                    Through = (VelocityX * TiltX + VelocityZ * TiltZ) / Math.Sqrt(1.0 + TiltX * TiltX + TiltZ * TiltZ),
                    Tail = _state,
                    Heading = Heading - Face,
                    YawInertia = YawInertia,
                    WheelTorque = HasTail ? WheelTorque : 0.0,
                    TailThrough = TailThrough,
                };
                if (Cruise > 0.0 && Away > 1e-3)
                {
                    Way(ref state);
                }
                if (flight.Stage == HeliStage.Fly && FaceGoal != 0.0)
                {
                    Face += Math.Max(-0.35 * Dt, Math.Min(0.35 * Dt, FaceGoal - Face));
                }
                HeliOutput output = flight.Step(Dt, state, rotors);
                _help = output.HeadingHelp;
                _command = output.HeadingCommand;

                if (flight.Stage == HeliStage.SpinUp)
                {
                    _torque = Math.Max(_torque, output.Power);
                }
                else if (flight.Stage == HeliStage.SpinDown)
                {
                    _torque = 0.0;
                }
                // 2026-12-15: тормоз несущего даёт реакцию на корпус (Bell: около 15 кН·м, почти весь момент гироскопов),
                // а его доля приходит от автопилота; прежний автопилот давал полный.
                double share = 1.0;
                if (flight.Stage == HeliStage.SpinDown && !Legacy)
                {
                    // HeliRotor.StopTo (2026-12-15): мотор с пониженным пределом оборотов тянет обороты к цели моментом не больше
                    // MotorDecel (раскрутка, об/мин в секунду) × 0,5 × SpinBrake, плюс воздух SpinDrag; ниже 10 % предела - тормоз,
                    // по журналу около 9 об/мин в секунду при любом проценте.
                    double scale = Rpm / 360.0;
                    double err = RpmNow - output.SpinTarget * Rpm;
                    double cap = MotorDecel * scale * 0.5 * output.SpinBrake;
                    double push = Math.Max(-cap, Math.Min(cap, 3.0 * err));
                    double rate = RpmNow < 0.02 * Rpm ? 9.0 * scale : SpinDrag * scale + push;
                    share = Math.Max(0.0, rate) / Brake;
                }
                double spun = RpmNow;
                _inSpin = flight.Stage == HeliStage.SpinDown;
                RpmNow = _torque > 0.0
                    ? RpmNow + Math.Min(Rpm * Reach - RpmNow, Accel * _torque * Dt)
                    : Math.Max(0.0, RpmNow - Brake * share * Dt);
                _brakeMoment = TailOwn && _torque <= 0.0 && Dt > 0.0 ? -RotorInertia * (spun - RpmNow) / Dt * Math.PI / 30.0 : 0.0;

                if (TailOwn)
                {
                    if (_torque > 0.0)
                    {
                        TailOwnRpm = TailRpm * RpmNow / Rpm;
                    }
                    else
                    {
                        if (flight.Stage == HeliStage.SpinDown)
                        {
                            // Legacy - как было: Stop(hard), на посадке тормоз на полную силу. Иначе HeliRotor.Drive: мотор ведёт
                            // хвостовой по доле оборотов несущего (воздух и мотор не дают ему быть выше), ниже 3 % - тормоз.
                            double goal = output.TailShare < 0.03 ? 0.0 : output.TailShare * TailRpm;
                            TailBrakePercent = Legacy || goal <= 0.0 ? 100.0 : Math.Min(100.0, 100.0 * Math.Max(0.0, TailOwnRpm - goal) / (TailStopRate * Dt));
                        }
                        double slowed = TailStopRate * TailBrakePercent / 100.0 * Dt;
                        slowed = Math.Min(slowed, TailOwnRpm);
                        TailOwnRpm -= slowed;
                        _brakeMoment += Dt > 0.0 ? -TailInertia * slowed / Dt * Math.PI / 30.0 : 0.0;
                    }
                }

                double angle = (flight.Angle(0) + flight.Angle(1)) / 2.0;
                _blade += (angle - _blade) * Dt / LiftLag;
                double stepX = (output.TiltX - TiltX) * Dt / TiltLag, stepZ = (output.TiltZ - TiltZ) * Dt / TiltLag;
                if (TiltLimit > 0.0)
                {
                    double size = Math.Sqrt(stepX * stepX + stepZ * stepZ), cap = TiltLimit * Dt;
                    if (size > cap)
                    {
                        stepX *= cap / size;
                        stepZ *= cap / size;
                    }
                }
                TiltX += stepX;
                TiltZ += stepZ;

                if (HasTail)
                {
                    Turn(flight.TailAngle, thrust: Lift(_blade));
                }

                double thrust = Lift(_blade) / Mass / Math.Sqrt(1.0 + TiltX * TiltX + TiltZ * TiltZ);
                Speed += (thrust - Gravity) * Dt;
                Height += Speed * Dt;
                if (Height <= Ground)
                {
                    // Земля поднялась выше нас разом - это стена, а не посадка.
                    Crashed |= Ground - Height > 0.5;
                    if (Speed < 0.0)
                    {
                        TouchSpeed = flight.Airborne ? Math.Max(TouchSpeed, -Speed) : TouchSpeed;
                    }
                    Height = Ground;
                    Speed = Math.Max(0.0, Speed);
                    VelocityX = 0.0;
                    VelocityZ = 0.0;
                }
                else
                {
                    double going = Math.Sqrt(VelocityX * VelocityX + VelocityZ * VelocityZ);
                    double drag = Drag + Drag2 * going;
                    VelocityX += (thrust * (TiltX + Bias) - drag * VelocityX) * Dt;
                    VelocityZ += (thrust * TiltZ - drag * VelocityZ) * Dt;
                    X += VelocityX * Dt;
                    Z += VelocityZ * Dt;
                    MaxSpeed = Math.Max(MaxSpeed, going);
                    if (flight.Stage == HeliStage.Fly && Cruise > 0.0 && going > 3.0)
                    {
                        LowClearance = Math.Min(LowClearance, Height - Ground);
                    }
                    if (TargetX > 0.0)
                    {
                        Overshoot = Math.Max(Overshoot, X - TargetX);
                    }
                }
                MaxHeight = Math.Max(MaxHeight, Height);
                MaxDrift = Math.Max(MaxDrift, Math.Sqrt(X * X + Z * Z));
                if (flight.Stage <= HeliStage.CalibrateStep)
                {
                    CalibrationHeight = Math.Max(CalibrationHeight, Height);
                }
                time += Dt;
            }
            Failed = flight.Stage == HeliStage.Failed;
            return flight.Stage;
        }

        /// <summary>Шаг по курсу: лопасти хвостового доходят до угла не сразу, как у несущих.</summary>
        private void Turn(double wanted, double thrust)
        {
            TailBlade += (wanted - TailBlade) * Dt / LiftLag;
            double moment = TailMoment - Torque * Math.Abs(thrust) - Drag0 * Math.Pow(RpmNow / Rpm, 2.0);
            if (_torque > 0.0 && RpmNow < 0.98 * Rpm)
            {
                moment += SpinDrive;
            }
            if (Height <= Ground && YawRate == 0.0 && Math.Abs(moment) < Grip)
            {
                return;
            }
            moment += _brakeMoment;
            YawRate += (moment + _help * _command * WheelTorque) / YawInertia * Dt;
            Heading += YawRate * Dt;
            MaxHeading = Math.Max(MaxHeading, Math.Abs(Heading));
            if (_inSpin)
            {
                SpinHeading = Math.Max(SpinHeading, Math.Abs(Heading));
                SpinTime += Dt;
            }
            // Боковая сила хвостового.
            double side = TailMoment / Arm / Mass;
            if (Height > Ground)
            {
                VelocityX += -side * Math.Sin(Heading) * Dt;
                VelocityZ += side * Math.Cos(Heading) * Dt;
            }
        }

        private double Lift(double angle)
        {
            if (RpmNow < 1.0)
            {
                return 0.0;
            }
            // Поток вдоль оси винта: набор высоты и полёт вперёд с наклоном.
            double through = (Speed + VelocityX * TiltX + VelocityZ * TiltZ) / Math.Sqrt(1.0 + TiltX * TiltX + TiltZ * TiltZ);
            double inflow = Inflow * Math.Atan(through / (RpmNow * 2.0 * Math.PI / 60.0 * Radius)) * 180.0 / Math.PI;
            return 2.0 * Slope * RpmNow * RpmNow * (Sign * (angle - Offset) - inflow);
        }
    }
}
