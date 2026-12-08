using System;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>Аппарат для разворота на стыковке: момент, кН·м, и инерция, т·м², по осям x, y (нос), z.</summary>
    internal sealed class DockShip
    {
        /// <summary>Момент маховиков.</summary>
        public Vec3 Wheel;

        /// <summary>Настоящий момент двигателей ориентации.</summary>
        public Vec3 Rcs;

        public Vec3 Inertia;

        /// <summary>Во сколько раз игра завышает момент двигателей ориентации (сопла всех вариантов блока).</summary>
        public double Overstate = 1.0;

        /// <summary>Монотопливо, единиц.</summary>
        public double Fuel = 1e9;

        /// <summary>Тяга всех сопел при полной команде по оси, кН: по ней расход, Isp 240 с, 0,004 т на единицу.</summary>
        public Vec3 Burn;

        /// <summary>
        /// «Дюна-down-up-module-v2» из сохранения 2026-11-04, 17:47 (ступень у Айка, 11 т с деталями без физики).
        /// Маховики - конфиги деталей: 15 + 5 + 0,5 кН·м. RCS - 12 блоков RV-105 по 4 работающих сопла (вариант Angled) по 1 кН:
        /// по крену два сопла блока долей 0,71 и каждое вокруг оси ещё 0,71 на плече 1,23 м - 14,8 кН·м; по тангажу и
        /// рысканию - оценка 14. Инерция - оценка по массам и местам деталей: 8,2 вокруг носа и 34 поперёк, точнее не считалось
        /// (игра этого в журнал не писала). Монотопливо - 117,3 единицы: восемь баков по 14,66.
        /// </summary>
        public static DockShip Dune(double overstate = 1.0)
        {
            return new DockShip
            {
                Wheel = new Vec3(20.5, 20.5, 20.5),
                Rcs = new Vec3(14.0, 14.8, 14.0),
                Inertia = new Vec3(34.0, 8.2, 34.0),
                Fuel = 117.3,
                Burn = new Vec3(14.0, 17.0, 14.0),
                Overstate = overstate,
            };
        }
    }

    /// <summary>Чем кончился разворот (<see cref="DockingModel.Turn"/>).</summary>
    internal sealed class DockTurnResult
    {
        /// <summary>Наибольшее вращение вокруг носа и оно же в конце, °/с.</summary>
        public double PeakRoll;
        public double EndRoll;

        /// <summary>Нос от нужного в конце, °.</summary>
        public double EndNose;

        /// <summary>Крен от нужного в конце и наибольший по модулю, °.</summary>
        public double EndRollError;
        public double MaxRollError;

        /// <summary>С какой секунды нос не дальше 3° от нужного.</summary>
        public double Aligned;

        /// <summary>Ушло монотоплива, единиц, и на какой секунде оно кончилось (<c>NaN</c> - не кончилось).</summary>
        public double FuelUsed;
        public double FuelOutAt = double.NaN;
    }

    /// <summary>Чем кончился сдвиг к узлу (<see cref="DockingModel.Move"/>).</summary>
    internal sealed class DockMoveResult
    {
        public bool Docked;

        /// <summary>Сколько шло, с; потрачено Δv, м/с, и монотоплива, единиц.</summary>
        public double Time;
        public double DeltaV;
        public double Fuel;

        /// <summary>Сколько раз перешёл ось и как далеко ушёл на другую сторону от начальной, м.</summary>
        public int Crossings;
        public double OtherSide;

        /// <summary>Сколько раз менялась стадия.</summary>
        public int Flips;

        /// <summary>Скорость к узлу при касании, м/с.</summary>
        public double Touch;

        /// <summary>
        /// Сколько секунд шли последние 3 м до узла (2026-12-08): жалоба автора «часто ведёт со скоростью ~0,2 м/с». По
        /// прежнему профилю (0,1 + 0,05 м/с на метр) эти 3 м шли не меньше 18 с.
        /// </summary>
        public double Last;
    }

    /// <summary>
    /// Каналы SAS игры на стыковке - по IL <c>VesselAutopilot.VesselSAS</c> (<c>ControlUpdate</c>, <c>PitchYawAngle</c>,
    /// <c>CheckCoasting</c>, <c>StabilityDecay</c>, <c>AutoTuneScalar</c>, <c>CheckDamping</c>) и <c>PIDclamp.Update</c>, при подмене
    /// <c>lockedRotation</c> на каждом шаге, как делал <c>DockingPilot</c> с 2026-11-02 до 2026-11-04. Главное здесь: при
    /// вращении быстрее 0,1 рад/с <c>CheckDamping</c> обнуляет <c>errorLast</c>. У самой игры это и есть гашение: он же запирает
    /// поворот позапрошлого шага, ошибка получается ω·2dt, производная по ней - скорость. После подмены ошибка настоящая,
    /// и производная превращается в ошибку на dt: 19,5 на радиан вместо демпфера.
    /// </summary>
    internal sealed class SasModel
    {
        private const double Radian = 0.0174532924;

        private double _lastPitch, _lastRoll, _lastYaw;
        private int _cooldown = 20;
        private double _decayX = 1.0, _decayY = 1.0, _decayZ = 1.0;
        private Vec3 _response;
        private bool _decayLocked;

        /// <summary>На этом шаге SAS обнулил вращение всех деталей (<c>StabilityDecay</c>).</summary>
        public bool Killed { get; private set; }

        /// <summary>
        /// Шаг: команды pitch, roll, yaw, −1…1. <paramref name="roll"/> - ошибка крена, °; <paramref name="target"/> - нужный
        /// нос в осях аппарата; <paramref name="rate"/> - вращение, рад/с; <paramref name="accel"/> - наибольшее ускорение вращения
        /// по мнению игры, рад/с².
        /// </summary>
        public Vec3 Step(double roll, Vec3 target, Vec3 rate, Vec3 accel, double dt)
        {
            double pitch = 90.0 - Math.Atan2(target.Y, target.Z) * 57.29578;
            if (pitch > 180.0)
            {
                pitch -= 360.0;
            }
            double yaw = Math.Atan2(target.X, target.Y) * 57.29578;
            double dx = -pitch;
            double dz = yaw;
            Coast(ref dx, rate.X, accel.X, dt, ref _lastPitch);
            Coast(ref dz, rate.Z, accel.Z, dt, ref _lastYaw);
            double ex = dx * Radian;
            double ey = roll * Radian;
            double ez = dz * Radian;

            _decayX = Decay(_decayX, _response.X, ex);
            _decayY = Decay(_decayY, _response.Y, ey);
            _decayZ = Decay(_decayZ, _response.Z, ez);
            Killed = false;
            if (_decayX <= 0.1 && _decayY <= 0.1 && _decayZ <= 0.1)
            {
                if (!_decayLocked)
                {
                    _decayLocked = true;
                    Killed = true;
                    _lastPitch = _lastRoll = _lastYaw = 0.0;
                }
            }
            else
            {
                _decayLocked = false;
            }

            double x = Pid(15000.0, 2000.0, 1500.0, Scalar(accel.X), ex, dt, ref _lastPitch);
            double y = Pid(9000.0, 600.0, 2000.0, Scalar(accel.Y), ey, dt, ref _lastRoll);
            double z = Pid(15000.0, 2000.0, 1500.0, Scalar(accel.Z), ez, dt, ref _lastYaw);

            // CheckDamping без рук пилота. Его LockRotation подмена на следующем шаге перебивает, сброс - нет.
            _cooldown = Math.Max(0, _cooldown - 1);
            if (Math.Abs(rate.Y) > 0.1)
            {
                _lastRoll = 0.0;
                if (_cooldown <= 0)
                {
                    _lastPitch = _lastYaw = 0.0;
                }
            }
            _response = new Vec3(Clamp(x), Clamp(y), Clamp(z));
            return _response;
        }

        private static double Pid(double kp, double kd, double clamp, double scalar, double error, double dt, ref double last)
        {
            double derivative = (error - last) / dt;
            last = error;
            return (kp * scalar * error + kd * scalar * derivative) / clamp;
        }

        private static double Clamp(double value)
        {
            return Math.Max(-1.0, Math.Min(1.0, value));
        }

        private static double Decay(double decay, double response, double error)
        {
            return Math.Abs(response) < 0.02 && error < 0.1 ? Math.Max(decay - 0.005, 0.1) : Math.Min(decay + 0.1, 1.0);
        }

        /// <summary><c>EvaluateScalar</c>: усиление по наибольшему ускорению.</summary>
        private static double Scalar(double ratio)
        {
            return ratio <= 0.0 ? 10.0
                : ratio <= 0.1 ? -90.0 * ratio + 10.0
                : ratio <= 10.0 ? 1.0
                : ratio <= 50.0 ? -0.0167 * ratio + 1.1667
                : 0.5;
        }

        /// <summary><c>CheckCoasting</c>: только нос; успеть затормозить - ошибка меняет знак, идти по инерции - ноль.</summary>
        private static void Coast(ref double delta, double rate, double accel, double dt, ref double last)
        {
            if (accel <= 0.0)
            {
                return;
            }
            double stop = Math.Abs(dt + rate / accel);
            double reach = Math.Abs(delta * 0.017453292 / rate);
            if (stop > reach)
            {
                if (Math.Sign(delta) != Math.Sign(rate))
                {
                    last = 0.0;
                    delta = -delta;
                }
            }
            else if (stop * 2.0 > reach && Math.Sign(delta) != Math.Sign(rate))
            {
                last = 0.0;
                delta = 0.0;
            }
        }
    }

    /// <summary>
    /// Стыковка на модели с настоящими порогами игры: разворот твёрдого тела (уравнения Эйлера) и сдвиг точкой. Ввод
    /// RCS обновляется раз в кадр (<c>ModuleRCS.Update</c>), ввод меньше 0,05 - ноль, сопло с долей до 0,05 не работает
    /// (<c>CalculateThrust</c>); маховики догоняют команду как <c>Vector3.Lerp</c> с 30·dt (<c>ModuleReactionWheel</c>).
    /// </summary>
    internal static class DockingModel
    {
        private const double Dt = 0.02;
        private const double Deg = 180.0 / Math.PI;

        /// <summary>Доля сопла при вводе по оси: «косые» сопла варианта Angled стоят под 45°.</summary>
        private const double NozzleShare = 0.7071;

        /// <summary>Единиц монотоплива в секунду на 1 кН тяги: Isp 240 с, 0,004 т на единицу.</summary>
        private const double FuelPerThrust = 1.0 / (240.0 * 9.80665) / 0.004;

        private static Vec3 Turned(Vec3 v, Vec3 axis, double degrees)
        {
            double a = degrees / Deg;
            return v * Math.Cos(a) + Vec3.Cross(axis, v) * Math.Sin(a) + axis * (Vec3.Dot(axis, v) * (1.0 - Math.Cos(a)));
        }

        private static double Fired(double input)
        {
            return Math.Abs(input) >= 0.05 && Math.Abs(input) * NozzleShare > 0.05 ? input : 0.0;
        }

        /// <summary>
        /// Разворот носа кратчайшим путём на <paramref name="turn"/>° вокруг оси в <paramref name="along"/>° от тангажа, крен
        /// запомнен при старте. <paramref name="sas"/> - как до 2026-11-04 (<see cref="SasModel"/>), иначе - регулятор домена
        /// (<see cref="AttitudeRegulator"/>), как у <c>AttitudeHold</c>. <paramref name="spin"/> - вращение вокруг носа при старте, °/с;
        /// <paramref name="push"/> - посторонний момент вокруг носа, рад/с²; <paramref name="frame"/> - длина кадра, с.
        /// </summary>
        public static DockTurnResult Turn(DockShip ship, bool sas, double turn, double along, double spin, double push,
            double frame, double seconds)
        {
            var right = new Vec3(1.0, 0.0, 0.0);
            var up = new Vec3(0.0, 1.0, 0.0);
            var back = new Vec3(0.0, 0.0, 1.0);
            Vec3 axis = Turned(right, up, along);
            Vec3 wantUp = Turned(up, axis, turn);
            Vec3 wantBack = Turned(back, axis, turn);
            var rate = new Vec3(0.0, spin / Deg, 0.0);
            var channels = new SasModel();
            var regulator = new AttitudeRegulator();
            Vec3 inertia = ship.Inertia;
            Vec3 wheelInput = new Vec3();
            Vec3 rcsInput = new Vec3();
            double frameLeft = 0.0;
            double fuel = ship.Fuel;
            var result = new DockTurnResult();
            for (double time = 0.0; time < seconds; time += Dt)
            {
                double roll = Docking.RollError(up, back, wantUp, wantBack);
                result.MaxRollError = Math.Max(result.MaxRollError, Math.Abs(roll));
                bool hasFuel = fuel > 0.0;
                Vec3 torque = hasFuel
                    ? new Vec3(ship.Wheel.X + ship.Overstate * ship.Rcs.X, ship.Wheel.Y + ship.Overstate * ship.Rcs.Y,
                        ship.Wheel.Z + ship.Overstate * ship.Rcs.Z)
                    : ship.Wheel;

                Vec3 command;
                if (sas)
                {
                    Vec3 local = new Vec3(Vec3.Dot(wantUp, right), Vec3.Dot(wantUp, up), Vec3.Dot(wantUp, back));
                    Vec3 accel = new Vec3(torque.X / inertia.X, torque.Y / inertia.Y, torque.Z / inertia.Z);
                    command = channels.Step(roll, local, rate, accel, Dt);
                    if (channels.Killed)
                    {
                        rate = new Vec3();
                    }
                }
                else
                {
                    Vec3 share = regulator.Step(AttitudeRegulator.Error(right, up, back, wantUp, wantBack), rate, torque, inertia, Dt);
                    command = new Vec3(-share.X, -share.Y, -share.Z);
                }

                wheelInput = wheelInput + (command - wheelInput) * Math.Min(1.0, 30.0 * Dt);
                frameLeft -= Dt;
                if (frameLeft <= 0.0)
                {
                    frameLeft += frame;
                    rcsInput = command;
                }
                Vec3 fired = hasFuel ? new Vec3(Fired(rcsInput.X), Fired(rcsInput.Y), Fired(rcsInput.Z)) : new Vec3();
                if (!hasFuel && double.IsNaN(result.FuelOutAt))
                {
                    result.FuelOutAt = time;
                }
                fuel -= (ship.Burn.X * Math.Abs(fired.X) + ship.Burn.Y * Math.Abs(fired.Y) + ship.Burn.Z * Math.Abs(fired.Z))
                        * FuelPerThrust * Dt;

                double tx = -(ship.Wheel.X * wheelInput.X + ship.Rcs.X * fired.X);
                double ty = -(ship.Wheel.Y * wheelInput.Y + ship.Rcs.Y * fired.Y) + push * inertia.Y;
                double tz = -(ship.Wheel.Z * wheelInput.Z + ship.Rcs.Z * fired.Z);
                rate = rate + new Vec3(
                    (tx - (inertia.Z - inertia.Y) * rate.Y * rate.Z) / inertia.X,
                    (ty - (inertia.X - inertia.Z) * rate.Z * rate.X) / inertia.Y,
                    (tz - (inertia.Y - inertia.X) * rate.X * rate.Y) / inertia.Z) * Dt;

                Vec3 world = right * rate.X + up * rate.Y + back * rate.Z;
                double speed = world.Length;
                if (speed > 1e-12)
                {
                    Vec3 direction = world / speed;
                    double step = speed * Dt * Deg;
                    up = Turned(up, direction, step);
                    back = Turned(back, direction, step);
                    up = up / up.Length;
                    back = back - up * Vec3.Dot(back, up);
                    back = back / back.Length;
                    right = Vec3.Cross(up, back);
                }

                result.PeakRoll = Math.Max(result.PeakRoll, Math.Abs(rate.Y) * Deg);
                if (Math.Atan2(Vec3.Cross(up, wantUp).Length, Vec3.Dot(up, wantUp)) * Deg > 3.0)
                {
                    result.Aligned = time;
                }
            }
            result.EndRoll = Math.Abs(rate.Y) * Deg;
            result.EndNose = Math.Atan2(Vec3.Cross(up, wantUp).Length, Vec3.Dot(up, wantUp)) * Deg;
            result.EndRollError = Docking.RollError(up, back, wantUp, wantBack);
            result.FuelUsed = ship.Fuel - Math.Max(0.0, fuel);
            return result;
        }

        /// <summary>
        /// Профиль скорости стыковки до 2026-12-08 - для проверок «как было» 2026-11-04: подход 0,1 + 0,05 м/с на метр, к
        /// оси и к расстоянию ожидания 0,2 м/с на метр. С новым профилем команды крупнее, и прежняя команда без границы
        /// снизу тоже доходит до узла - а тогда не доходила именно вместе с этим профилем.
        /// </summary>
        public static Vec3 OldDesired(Vec3 offset, Vec3 facing, double standoff, double clear, out DockingStage stage,
            out double axial, out double lateral)
        {
            const double gain = 0.2;
            Vec3 f = facing / facing.Length;
            axial = Vec3.Dot(offset, f);
            Vec3 side = offset - f * axial;
            lateral = side.Length;
            if (axial > -0.5 && lateral <= Docking.Tolerance(axial))
            {
                stage = DockingStage.Approach;
                double speed = Math.Max(Docking.ContactSpeed, Math.Min(Docking.MaxSpeed, Docking.ContactSpeed + 0.05 * Math.Max(0.0, axial)));
                return f * -speed - side * gain;
            }
            bool inside = lateral < clear;
            if (axial > Docking.FrontMargin && (inside || axial >= Docking.AroundShare * standoff))
            {
                stage = DockingStage.Align;
                double along = axial > standoff ? (standoff - axial) * gain
                    : axial < Docking.AlignMin ? (Docking.AlignMin - axial) * gain : 0.0;
                return Most(Most(side * -gain, Docking.SideSpeed) + f * Math.Max(-Docking.SideSpeed, Math.Min(Docking.SideSpeed, along)),
                    Docking.SideSpeed);
            }
            if (inside)
            {
                stage = DockingStage.Back;
                return (lateral > 1e-3 ? side / lateral : new Vec3(1.0, 0.0, 0.0)) * Docking.SideSpeed;
            }
            stage = DockingStage.Around;
            return f * Docking.SideSpeed;
        }

        private static Vec3 Most(Vec3 v, double most)
        {
            double length = v.Length;
            return length > most ? v * (most / length) : v;
        }

        /// <summary>
        /// Сдвиг к узлу точкой, ось узла цели - +Z: <see cref="Docking.Desired"/> и настоящие пороги RCS.
        /// <paramref name="share"/> - команда по разнице скоростей. Настоящее ускорение поперёк и вдоль оси узла -
        /// <paramref name="side"/> и <paramref name="along"/>, м/с². Конец - узел в 0,5 м, как <c>acquireRange</c>, или 900 с.
        /// <paramref name="wobble"/> - как далеко качается сам узел, м: аппарат не стоит идеально.
        /// </summary>
        public static DockMoveResult Move(Func<double, double> share, double authority, double side, double along, Vec3 start, double standoff,
            double clear, double mass, double wobble = 0.0, bool oldProfile = false)
        {
            var facing = new Vec3(0.0, 0.0, 1.0);
            Vec3 position = start;
            var velocity = new Vec3();
            var result = new DockMoveResult();
            DockingStage? last = null;
            double x = start.X;
            double time = 0.0;
            while (time < 900.0)
            {
                Vec3 port = position + new Vec3(wobble * Math.Sin(time * 1.1), wobble * Math.Cos(time * 0.7), 0.0);
                DockingStage stage;
                double axial, lateral;
                Vec3 want = oldProfile ? OldDesired(port, facing, standoff, clear, out stage, out axial, out lateral)
                    : Docking.Desired(port, facing, standoff, clear, authority, out stage, out axial, out lateral);
                if (last != stage)
                {
                    result.Flips += last != null ? 1 : 0;
                    last = stage;
                }
                if (axial <= 0.05 && lateral <= 0.5)
                {
                    result.Docked = true;
                    result.Touch = -velocity.Z;
                    break;
                }
                Vec3 error = want - velocity;
                Vec3 push = new Vec3(Fired(share(error.X)) * side, Fired(share(error.Y)) * side, Fired(share(error.Z)) * along);
                velocity = velocity + push * Dt;
                position = position + velocity * Dt;
                result.DeltaV += (Math.Abs(push.X) + Math.Abs(push.Y) + Math.Abs(push.Z)) * Dt;
                if (port.Length < 3.0)
                {
                    result.Last += Dt;
                }
                if (position.X * x < 0.0)
                {
                    result.Crossings++;
                }
                x = position.X;
                if (position.X * start.X < 0.0)
                {
                    result.OtherSide = Math.Max(result.OtherSide, Math.Abs(position.X));
                }
                time += Dt;
            }
            result.Time = time;
            result.Fuel = mass * result.DeltaV / (240.0 * 9.80665) / 0.004;
            return result;
        }

        /// <summary>Команда RCS, как до 2026-11-04: без границы снизу, ввод меньше порога игры просто не исполнялся.</summary>
        public static double OldShare(double error, double authority)
        {
            return Math.Abs(error) < Docking.RcsDeadband ? 0.0 : Math.Max(-1.0, Math.Min(1.0, error / (authority * Docking.RcsTime)));
        }
    }
}
