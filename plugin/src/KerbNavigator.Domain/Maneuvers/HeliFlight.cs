using System;

namespace KerbNavigator.Domain.Maneuvers
{
    public enum HeliStage
    {
        /// <summary>Моторы раскручивают несущие винты, лопасти без угла.</summary>
        SpinUp,

        /// <summary>Угол ноль: тяга при нём - начало отсчёта.</summary>
        CalibrateZero,

        /// <summary>Малый угол: по приросту тяги виден знак и крутизна каждого винта.</summary>
        CalibrateStep,

        /// <summary>Набор высоты и висение.</summary>
        Fly,

        Land,

        /// <summary>Сел: тяга плавно в ноль.</summary>
        Settle,

        /// <summary>Моторы выключены, ждём, пока винты встанут.</summary>
        SpinDown,

        Done,

        /// <summary>Винты не раскрутились или на угол не отвечают.</summary>
        Failed,
    }

    /// <summary>Несущий винт, как он есть сейчас.</summary>
    public struct HeliRotorState
    {
        /// <summary>Сила лопастей вверх, кН.</summary>
        public double Lift;

        public double Rpm;

        /// <summary>Предел оборотов ротора, об/мин.</summary>
        public double RpmLimit;

        /// <summary>Предел момента мотора, доля; у выключенного мотора 0.</summary>
        public double Torque;

        /// <summary>
        /// Расстояние от оси до точки лопасти, по скорости которой игра считает подъёмную силу, м; 0 - не знаем.
        /// </summary>
        public double Radius;

        /// <summary>
        /// 2026-12-15: обороты не измерены (у лопастей нет жёстких тел), Rpm - ноль понарошку. Не считать это «встал»:
        /// хвостовой после посадки не останавливался, а окно решало, что он стоит.
        /// </summary>
        public bool Blind;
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

        /// <summary>
        /// Где аппарат от места, над которым висеть (место старта или точка перелёта), м, и его горизонтальная
        /// скорость, м/с.
        /// </summary>
        public double X, Z, VelocityX, VelocityZ;

        /// <summary>
        /// Поток вдоль оси винтов от горизонтального полёта с наклоном, м/с: плюс - наклонён по ходу и тяга падает,
        /// минус - против хода (торможение) и растёт.
        /// </summary>
        public double Through;

        /// <summary>С какой скоростью лететь к точке, м/с; 0 - точки нет, висеть над стартом.</summary>
        public double Cruise;

        /// <summary>
        /// Цепочка точек: сколько лететь после той, к которой летим, м, и с какой скоростью её проходить, м/с; у
        /// последней <c>Rest</c> 0.
        /// </summary>
        public double Rest, Pass;

        /// <summary>Под аппаратом вода или крутой склон: «Сесть» туда не садится, а висит.</summary>
        public bool Unfit;

        /// <summary>Земля или постройка под аппаратом, м относительно земли на старте.</summary>
        public double Ground;

        /// <summary>
        /// Земля и постройки по пути, м относительно земли на старте: первая в <see cref="AheadStart"/> м от аппарата
        /// (меньше нуля - позади), дальше через <see cref="AheadStep"/>. <c>null</c> - пути нет.
        /// </summary>
        /// <summary>
        /// Хвостовой винт: <see cref="HeliRotorState.Lift"/> у него - момент сил лопастей вокруг вертикали, кН·м.
        /// </summary>
        public HeliRotorState Tail;

        /// <summary>Уход носа от курса взлёта, рад, в сторону положительного момента.</summary>
        public double Heading;

        /// <summary>Инерция аппарата вокруг вертикали, т·м².</summary>
        public double YawInertia;

        /// <summary>Скорость вдоль тяги хвостового с положительным моментом, м/с.</summary>
        public double TailThrough;

        /// <summary>Момент гироскопов вокруг вертикали, кН·м.</summary>
        public double WheelTorque;

        /// <summary>Наибольшая скорость наклона оси винтов, рад/с; 0 - без предела (ход гироскопов у одиночного несущего).</summary>
        public double TiltRate;

        public double[] Ahead;

        public double AheadStart, AheadStep;
    }

    /// <summary>Что выставить.</summary>
    public struct HeliOutput
    {
        /// <summary>Куда отклонить ось винтов от вертикали: касательные углов по X и Z.</summary>
        public double TiltX, TiltZ;

        /// <summary>Какой вертикальной скорости добивается, м/с, и какую тягу просит, в долях веса.</summary>
        public double WantedSpeed, WantedLift;

        /// <summary>Пока винты раскручиваются: не ниже какой доли держать предел момента.</summary>
        public double Power;

        /// <summary>Доля помощи гироскопов по курсу: 1 на земле, после отрыва за несколько секунд до нуля.</summary>
        public double HeadingHelp;

        /// <summary>Команда гироскопам по курсу, доля их момента: плюс - в сторону роста <see cref="HeliState.Heading"/>.</summary>
        public double HeadingCommand;

        /// <summary>
        /// Только в <see cref="HeliStage.SpinDown"/> (2026-12-15): какую долю сохранённого тормоза давать несущим (0..1) и
        /// какую долю своих оборотов должен иметь хвостовой (обороты несущего к их пределу). 0 вне остановки.
        /// </summary>
        public double SpinBrake, TailShare, SpinTarget;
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
    ///
    /// Перелёт к точке (2026-12-11, шаг 6): тот же регулятор сноса, только нужная скорость - к точке, а не от неё
    /// пропорционально сносу, и наклон позволен больше. Высота в пути - над самой высокой землёй впереди, а чего ещё
    /// не набрали, перед тем тормозим.
    ///
    /// «Сесть» на ходу (2026-12-11, замечание автора: «продолжил полет плавно приземляясь») гасит скорость наклоном
    /// против движения и садится там, где встал: назад к месту нажатия не летит, небольшой проскок не в счёт. Поток сквозь наклонённый винт меняет тягу на
    /// веса, быстрее, чем это выберет накопитель скорости, поэтому на угол лопастей он добавляется заранее: в первом
    /// перелёте на 20 м/с висение держалось при 0,65°, а полёт - при 1,8°.
    ///
    /// Моторы автопилот включает и выключает сам (2026-12-11, по просьбе автора): у него винты раскручивал KAL,
    /// поднимая предел момента, и без этого «Взлететь» отвечала отказом, а после посадки винты крутились дальше.
    /// </summary>
    public sealed class HeliFlight
    {
        /// <summary>Винт медленнее этого, об/мин, - не крутится.</summary>
        private const double MinRpm = 50.0;

        /// <summary>За сколько предел момента поднимается до полного, с: рывком мотор крутит и сам аппарат.</summary>
        private const double RampTime = 5.0;

        /// <summary>
        /// Раскручены - обороты у этой доли предела. До неё не дошли, но перестали расти (прибавка меньше
        /// <c>StallGain</c> об/мин за <c>StallTime</c> с) или вышло время - взлетаем на том, что есть.
        /// </summary>
        private const double ReadyShare = 0.95;
        private const double StallTime = 3.0, StallGain = 3.0, SpinTimeout = 40.0;

        /// <summary>Встали - медленнее этого, об/мин; без тормоза винт крутится минутами, дольше не ждём.</summary>
        private const double StoppedRpm = 10.0, StopTimeout = 60.0;

        /// <summary>Сколько после этого ещё держать тормоз, с: отпущенный на 10 об/мин винт так и крутился бы.</summary>
        private const double HoldTime = 3.0;

        /// <summary>Встал ли винт: обороты измерены и ниже порога. Не измеренные за «встал» не считаются.</summary>
        public static bool IsStopped(double rpm, bool measured)
        {
            return measured && rpm < StoppedRpm;
        }

        /// <summary>Сколько после «Готово» ждать остановки винта с отпущенным позже тормозом, с.</summary>
        public const double ParkTimeout = 120.0;

        /// <summary>SpinDown кончился остановкой винтов (а не по времени).</summary>
        public bool StoppedQuietly { get; private set; }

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
        private const double FastTilt = 0.1;

        /// <summary>Наклон в перелёте: при висении хватает <c>MaxTilt</c>.</summary>
        private const double CruiseTilt = 12.0 * Math.PI / 180.0;

        /// <summary>
        /// 2026-12-15: предел скорости поднят с 30 до 50 м/с. Наклона 12° хватает до 30 м/с (в модели с сопротивлением
        /// 0,05 1/с он держит только 41,7 м/с), поэтому выше 30 м/с предел наклона растёт до 20° на 50 м/с, а до 30 м/с
        /// остаётся прежним.
        /// </summary>
        private const double FastCruise = 30.0, FastestCruise = 50.0, FastestTilt = 20.0 * Math.PI / 180.0, FastBand = 2.0;

        private static double Share(double cruise)
        {
            return Math.Max(0.0, Math.Min(1.0, (cruise - FastCruise) / (FastestCruise - FastCruise)));
        }

        private static double TiltLimit(double cruise)
        {
            return CruiseTilt + Share(cruise) * (FastestTilt - CruiseTilt);
        }

        /// <summary>С каким замедлением рассчитан подход к точке и к препятствию, м/с².</summary>
        private const double Braking = 0.7;

        /// <summary>Накопленная поправка скорости в пути: она выбирает сопротивление воздуха, которого мы не знаем.</summary>
        private const double CruiseIntegral = 0.15, CruiseLimit = 3.0, CruiseBand = 2.0;

        /// <summary>Ближе этого, м, снос накапливается по месту, а поправка скорости тает.</summary>
        private const double NearRadius = 15.0;

        /// <summary>Насколько выше земли быть, чтобы лететь над ней, м, и за сколько до препятствия встать.</summary>
        private const double Margin = 5.0, StopShort = 8.0;

        /// <summary>
        /// Торможение после «Сесть»: наклон против движения, ускорение на м/с скорости, и с какой скорости, м/с,
        /// считать, что встали.
        /// </summary>
        private const double BrakeTilt = 25.0 * Math.PI / 180.0, BrakeGain = 1.5, Halted = 1.0;

        private readonly HeliTail _tail;
        private double _dt;
        private readonly int _count;
        private readonly double[] _zeroLift, _stepLift, _slope, _angles;
        private readonly double[] _lowest, _highest;
        private int _samples;
        private double _time;
        private double _wanted;
        private double _integral, _integralX, _integralZ, _cruiseX, _cruiseZ;
        private bool _halted, _stopping, _keeping;
        private double _keepAt;
        private double _holdX, _holdZ;
        private double _grounded;
        private double _settleLift;
        private bool _airborne, _calibrated, _failed;
        private double _checkTime, _checkRpm, _still;

        public HeliFlight(int rotors, double targetHeight, bool tail = false)
        {
            _count = rotors;
            TargetHeight = targetHeight;
            _tail = tail ? new HeliTail() : null;
            _zeroLift = new double[rotors];
            _stepLift = new double[rotors];
            _slope = new double[rotors];
            _angles = new double[rotors];
            _lowest = new double[rotors];
            _highest = new double[rotors];
        }

        public double TargetHeight { get; private set; }

        /// <summary>
        /// Новая высота в полёте: на висении и в перелёте. «Стоп» на спуске держал ту высоту, где погасили спуск, - теперь
        /// держит новую.
        /// </summary>
        public void SetHeight(double height)
        {
            if (Stage == HeliStage.Fly || Stage == HeliStage.Land)
            {
                TargetHeight = height;
                _keeping = false;
            }
        }

        public HeliStage Stage { get; private set; }

        /// <summary>Отказ из-за того, что винты не раскрутились.</summary>
        public bool NoSpin { get; private set; }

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

        /// <summary>Замер хвостового не состоялся: аппарат вращался.</summary>
        public bool Turned
        {
            get { return _tail != null && _tail.Turned; }
        }

        /// <summary>Угол лопастей хвостового винта, градусы.</summary>
        public double TailAngle
        {
            get { return _tail != null ? _tail.Angle : 0.0; }
        }

        /// <summary>Садимся, но под нами негде: висим на заданной высоте (2026-12-11, шаг 7).</summary>
        public bool Refused { get; private set; }

        /// <summary>«Стоп»: после него ход уже погашен и аппарат висит на месте.</summary>
        public bool Standing
        {
            get { return _stopping && _halted; }
        }

        /// <summary>
        /// «Стоп» (2026-12-11, просьба автора): погасить ход и висеть там, где встал, на заданной высоте.
        /// Посадку тоже прерывает; если та уже снижалась на месте, висим на той высоте, где погасили спуск: до этого
        /// (2026-12-11, замечание автора) вертолёт сначала поднимался на заданную.
        /// </summary>
        public void Stop()
        {
            if (Stage == HeliStage.Fly || Stage == HeliStage.Land)
            {
                if (Stage == HeliStage.Land && _halted)
                {
                    // Место уже есть: ход заново не гасим, иначе в сносе пошли бы набирать высоту.
                    _keeping = _stopping = true;
                    _keepAt = double.NaN;
                    Enter(HeliStage.Fly);
                    return;
                }
                if (_keeping && _stopping)
                {
                    return;
                }
                _stopping = true;
                _halted = false;
                if (Stage == HeliStage.Land)
                {
                    Enter(HeliStage.Fly);
                }
            }
        }

        /// <summary>«Сесть»: в воздухе - снижаться, ещё на земле - остановить винты и закончить.</summary>
        public void Land()
        {
            if (Stage == HeliStage.Fly)
            {
                _halted = _stopping = _keeping = false;
                Enter(_airborne ? HeliStage.Land : HeliStage.Settle);
            }
            else if (Stage == HeliStage.SpinUp || Stage == HeliStage.CalibrateZero || Stage == HeliStage.CalibrateStep)
            {
                Enter(HeliStage.SpinDown);
            }
        }

        /// <summary>Назначили точки: из посадки и после «Стоп» - лететь дальше.</summary>
        public void Resume()
        {
            _stopping = _keeping = false;
            if (Stage == HeliStage.Land)
            {
                Enter(HeliStage.Fly);
            }
        }

        public HeliOutput Step(double dt, HeliState state, HeliRotorState[] rotors)
        {
            HeliOutput output = Advance(dt, state, rotors);
            output = Slew(dt, state, output);
            if (_tail != null)
            {
                _tail.Share(dt, state.Landed);
                output.HeadingCommand = _tail.Gyro(dt, state);
                output.HeadingHelp = _tail.Help;
                _gyroLoad = Math.Abs(output.HeadingCommand);
            }
            return output;
        }

        /// <summary>Нагрузка гироскопов по курсу на прошлом шаге: доля их момента.</summary>
        private double _gyroLoad;
        private double _spinBrake = 1.0, _ramp = -1.0;

        /// <summary>
        /// За сколько секунд несущий останавливается при свободных гироскопах (2026-12-15, замечание автора: 43 с долго).
        /// Цель оборотов падает по прямой за это время, а тормоз ротора ведёт обороты к ней сам, поэтому не зависит от
        /// того, сколько процентов тормоза в сохранении.
        /// </summary>
        public const double StopTime = 18.0;

        /// <summary>Тормоз несущего не слабее этой доли: иначе он не встанет за <c>StopTimeout</c>.</summary>
        public const double MinSpinBrake = 0.2;

        private const double BrakeHigh = 0.5, BrakeLow = 0.4, BrakeFall = 0.5, BrakeRise = 0.2;

        /// <summary>
        /// Остановка винтов по курсу (2026-12-15, журнал Bell): хвостовой тормозился со 160 об/мин до нуля за секунду, нос
        /// рывком ушёл на 32°, а потом тормоз несущего (его реакция около 15 кН·м, как весь момент гироскопов) за семь секунд
        /// увёл нос на 114°; когда винт встал, гироскопы вернули 54°. Теперь хвостовой сбавляет обороты вместе с несущим, а
        /// тормоз несущего слабеет, пока гироскопы нагружены больше <see cref="BrakeHigh"/>, и крепнет, когда они свободны:
        /// держим только то, что гироскопы удержат. У соосного (без хвостового) нагрузки нет, и тормоз полный.
        /// </summary>
        private HeliOutput Spinning(double dt, HeliRotorState[] rotors)
        {
            if (_gyroLoad > BrakeHigh)
            {
                _spinBrake = Math.Max(MinSpinBrake, _spinBrake - BrakeFall * dt);
            }
            else if (_gyroLoad < BrakeLow)
            {
                _spinBrake = Math.Min(1.0, _spinBrake + BrakeRise * dt);
            }
            double share = 0.0;
            foreach (HeliRotorState r in rotors)
            {
                if (r.RpmLimit > 0.0)
                {
                    share = Math.Max(share, r.Rpm / r.RpmLimit);
                }
            }
            _ramp = _ramp < 0.0 ? Math.Min(1.0, share) : _ramp;
            _ramp = Math.Min(Math.Max(0.0, _ramp - dt / StopTime * _spinBrake), share + 0.05);
            return new HeliOutput { SpinBrake = _spinBrake, TailShare = Math.Min(1.0, share), SpinTarget = _ramp };
        }

        private double _slewX, _slewZ;

        /// <summary>Цель наклона не уходит от настоящего наклона быстрее, чем тот может следовать: иначе накапливается рассогласование.</summary>
        private HeliOutput Slew(double dt, HeliState state, HeliOutput output)
        {
            if (state.TiltRate > 0.0)
            {
                double step = state.TiltRate * dt, dx = output.TiltX - _slewX, dz = output.TiltZ - _slewZ;
                double size = Math.Sqrt(dx * dx + dz * dz);
                if (size > step)
                {
                    output.TiltX = _slewX + dx / size * step;
                    output.TiltZ = _slewZ + dz / size * step;
                }
            }
            _slewX = output.TiltX;
            _slewZ = output.TiltZ;
            return output;
        }

        private HeliOutput Advance(double dt, HeliState state, HeliRotorState[] rotors)
        {
            _time += dt;
            _dt = dt;
            Refused = false;
            _airborne |= !state.Landed && state.Height - state.Ground > 0.3;
            switch (Stage)
            {
                case HeliStage.SpinUp:
                    Level(dt);
                    var spin = new HeliOutput { Power = Math.Min(1.0, _time / RampTime) };
                    Watch(rotors, state);
                    return spin;

                case HeliStage.CalibrateZero:
                    Calibrate(dt, rotors, _zeroLift, 0.0, ZeroTime);
                    _tail?.Calibrate(dt, state, false, _samples);
                    if (_time >= ZeroTime)
                    {
                        Enter(HeliStage.CalibrateStep);
                    }
                    return new HeliOutput();

                case HeliStage.CalibrateStep:
                    Calibrate(dt, rotors, _stepLift, StepAngle, StepTime);
                    _tail?.Calibrate(dt, state, true, _samples);
                    if (_time >= StepTime)
                    {
                        if (Slopes(state.Weight, rotors) && (_tail == null || _tail.Solve(state.Tail)))
                        {
                            Enter(HeliStage.Fly);
                        }
                        else
                        {
                            Fail();
                        }
                    }
                    return new HeliOutput();

                case HeliStage.Fly:
                    if (_stopping)
                    {
                        Halt(ref state);
                    }
                    return Drive(dt, state, rotors, _keeping ? Keep(state) : Climb(Floor(state) + TargetHeight - state.Height));

                case HeliStage.Land:
                    // Сначала погасить скорость: сесть на ходу - опрокинуться.
                    Halt(ref state);
                    double above = state.Height - state.Ground;
                    _grounded = state.Landed || (Math.Abs(above) < 0.15 && Math.Abs(state.VerticalSpeed) < 0.2)
                        ? _grounded + dt : 0.0;
                    if (_grounded >= 0.3)
                    {
                        _settleLift = Math.Min(1.0, Lift(state, rotors));
                        Enter(HeliStage.Settle);
                        return Settle(dt, state, rotors);
                    }
                    // У самой земли поздно передумывать: уход вверх с касания опаснее самой посадки.
                    if (_halted && state.Unfit && above > CommitHeight)
                    {
                        Refused = true;
                        return Drive(dt, state, rotors, Climb(state.Ground + TargetHeight - state.Height));
                    }
                    return Drive(dt, state, rotors, _halted
                        ? -Math.Max(TouchSpeed, Math.Min(DescentSpeed, 0.3 * above))
                        // Пока гасим скорость, не снижаемся, а перед горой впереди ещё и набираем.
                        : Math.Max(0.0, Climb(Floor(state) + TargetHeight - state.Height)));

                case HeliStage.Settle:
                    return Settle(dt, state, rotors);

                case HeliStage.SpinDown:
                    Level(dt);
                    _still = Array.TrueForAll(rotors, r => IsStopped(r.Rpm, !r.Blind)) && (_tail == null || IsStopped(state.Tail.Rpm, !state.Tail.Blind))
                        ? _still + dt : 0.0;
                    if (_time >= StopTimeout || _still >= HoldTime)
                    {
                        StoppedQuietly = _still >= HoldTime;
                        Enter(_failed ? HeliStage.Failed : HeliStage.Done);
                    }
                    return Spinning(dt, rotors);

                default:
                    return new HeliOutput();
            }
        }

        /// <summary>
        /// «Сесть» и «Стоп»: пока ход не погашен, ничего не меняет; встали - дальше это обычное висение над этим
        /// местом, и путь впереди больше не в счёт. Без точки висим над стартом.
        /// </summary>
        private void Halt(ref HeliState state)
        {
            if (!_halted && (state.Cruise <= 0.0 || Drift(state) < Halted))
            {
                _halted = true;
                _holdX = state.Cruise > 0.0 ? state.X : 0.0;
                _holdZ = state.Cruise > 0.0 ? state.Z : 0.0;
            }
            if (_halted)
            {
                state.X -= _holdX;
                state.Z -= _holdZ;
                state.Cruise = state.Rest = 0.0;
                state.Ahead = null;
            }
        }

        /// <summary>«Стоп» на спуске: сперва погасить его, потом держать высоту, на которой это вышло.</summary>
        private double Keep(HeliState state)
        {
            if (double.IsNaN(_keepAt))
            {
                if (state.VerticalSpeed < -0.15)
                {
                    return 0.0;
                }
                _keepAt = state.Height;
            }
            return Climb(_keepAt - state.Height);
        }

        private const double CommitHeight = 1.0;

        private void Enter(HeliStage stage)
        {
            Stage = stage;
            _ramp = -1.0;
            _spinBrake = 1.0;
            _time = 0.0;
            _samples = 0;
        }

        /// <summary>Раскрутились ли винты: дальше калибровка или отказ.</summary>
        private void Watch(HeliRotorState[] rotors, HeliState state)
        {
            bool ready = true;
            double slowest = double.MaxValue;
            for (int i = 0; i < _count; i++)
            {
                slowest = Math.Min(slowest, rotors[i].Rpm);
                ready &= rotors[i].Torque >= 0.99
                    && rotors[i].Rpm >= Math.Max(MinRpm, ReadyShare * rotors[i].RpmLimit);
            }
            if (_tail != null)
            {
                HeliRotorState tail = state.Tail;
                slowest = Math.Min(slowest, tail.Rpm);
                ready &= tail.Torque >= 0.99 && tail.Rpm >= Math.Max(MinRpm, ReadyShare * tail.RpmLimit);
                ready &= _tail.Quiet(_dt, state);
            }
            bool over = _time >= SpinTimeout;
            if (_time - _checkTime >= StallTime)
            {
                over |= _time > RampTime + StallTime && slowest - _checkRpm < StallGain;
                _checkTime = _time;
                _checkRpm = slowest;
            }
            if (ready || (over && slowest >= MinRpm))
            {
                Enter(HeliStage.CalibrateZero);
            }
            else if (over)
            {
                NoSpin = true;
                Fail();
            }
        }

        private void Fail()
        {
            _failed = true;
            Enter(HeliStage.SpinDown);
        }

        /// <summary>Лопасти без тяги: до калибровки это угол 0, после - тот, при котором винт не тянет.</summary>
        private void Level(double dt)
        {
            _tail?.Level(dt);
            for (int i = 0; i < _count; i++)
            {
                Turn(i, _calibrated ? _zeroLift[i] : 0.0, dt);
            }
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
            _calibrated = true;
            return total >= WeakSlope * weight;
        }

        private static double Climb(double error)
        {
            double away = Math.Abs(error);
            double speed = Math.Min(Math.Sqrt(2.0 * 0.6 * away), 0.35 * away);
            return error >= 0.0 ? Math.Min(ClimbSpeed, speed) : -Math.Min(DescentSpeed, speed);
        }

        private static double Away(HeliState state)
        {
            return Math.Sqrt(state.X * state.X + state.Z * state.Z);
        }

        private static double Drift(HeliState state)
        {
            return Math.Sqrt(state.VelocityX * state.VelocityX + state.VelocityZ * state.VelocityZ);
        }

        /// <summary>Над чем держать высоту: самая высокая земля под аппаратом и по пути не дальше точки, м.</summary>
        private static double Floor(HeliState state)
        {
            double floor = state.Ground;
            if (state.Ahead != null)
            {
                double away = Away(state) + state.Rest + StopShort;
                for (int i = 0; i < state.Ahead.Length && state.AheadStart + i * state.AheadStep <= away; i++)
                {
                    floor = Math.Max(floor, state.Ahead[i]);
                }
            }
            return floor;
        }

        /// <summary>Скорость к точке в <paramref name="away"/> м: вблизи - как при висении, дальше - по тормозному пути.</summary>
        private static double Approach(double away)
        {
            double near = Braking * VelocityGain / PositionGain;
            return Math.Sqrt(near * near + 2.0 * Braking * away) - near;
        }

        /// <summary>Сколько можно лететь, чтобы набрать высоту или встать перед тем, что выше нас.</summary>
        private double Clear(HeliState state)
        {
            double margin = Math.Min(Margin, 0.7 * TargetHeight);
            if (state.Ground + margin > state.Height)
            {
                return 0.0;
            }
            if (state.Ahead != null)
            {
                double away = Away(state) + state.Rest + StopShort;
                for (int i = 0; i < state.Ahead.Length; i++)
                {
                    double at = state.AheadStart + i * state.AheadStep;
                    if (at >= 0.0 && at <= away && state.Ahead[i] + margin > state.Height)
                    {
                        return Math.Sqrt(2.0 * Braking * Math.Max(0.0, at - StopShort));
                    }
                }
            }
            return double.MaxValue;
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
            _tail?.Hold(dt, state);

            if (state.Height - state.Ground > 1.0)
            {
                Lean(dt, state, ref output);
            }
            return output;
        }

        /// <summary>
        /// Наклон оси: держать место, а в перелёте - скорость к точке. Нужная скорость вблизи та же, что получается из
        /// старого закона сноса (проверенного в игре), поэтому прибытие переходит в висение без переключения.
        /// </summary>
        private void Lean(double dt, HeliState state, ref HeliOutput output)
        {
            double away = Away(state);
            // Наклон идёт медленнее 0,1 рад/с - усиление по скорости меньше, иначе внешний контур раскачивает (2026-12-11).
            double slow = state.TiltRate > 0.0 ? Math.Min(1.0, state.TiltRate / FastTilt) : 1.0;
            double velocityGain = VelocityGain * slow;
            if ((Stage == HeliStage.Land || _stopping) && !_halted)
            {
                // Гасим скорость: накопленное на разгоне и в пути тут только мешает.
                _integralX = _integralZ = _cruiseX = _cruiseZ = 0.0;
                Tilted(-BrakeGain * slow * state.VelocityX / Gravity, -BrakeGain * slow * state.VelocityZ / Gravity, BrakeTilt,
                    ref output);
                return;
            }
            bool near = state.Cruise <= 0.0 || away + state.Rest < NearRadius;
            if (near)
            {
                _integralX = Clamp(_integralX - DriftIntegral * state.X * dt, -DriftLimit, DriftLimit);
                _integralZ = Clamp(_integralZ - DriftIntegral * state.Z * dt, -DriftLimit, DriftLimit);
                _cruiseX -= _cruiseX * Math.Min(1.0, dt);
                _cruiseZ -= _cruiseZ * Math.Min(1.0, dt);
            }
            double x = -PositionGain * state.X;
            double z = -PositionGain * state.Z;
            if (state.Cruise > 0.0)
            {
                // Тормозим под остаток всей цепочки, а на повороте - ещё и до скорости угла.
                double speed = Math.Min(Math.Min(state.Cruise, Approach(away + state.Rest)), Clear(state));
                if (state.Rest > 0.0)
                {
                    speed = Math.Min(speed, Math.Sqrt(state.Pass * state.Pass + 2.0 * Braking * away));
                }
                double wantedX = away > 1e-6 ? -state.X / away * speed : 0.0;
                double wantedZ = away > 1e-6 ? -state.Z / away * speed : 0.0;
                double errorX = wantedX - state.VelocityX, errorZ = wantedZ - state.VelocityZ;
                // Копим только у нужной скорости: на разгоне накопилось бы на перелёт.
                if (!near && Math.Sqrt(errorX * errorX + errorZ * errorZ) < CruiseBand + Share(state.Cruise) * FastBand)
                {
                    _cruiseX = Clamp(_cruiseX + CruiseIntegral * errorX * dt, -CruiseLimit, CruiseLimit);
                    _cruiseZ = Clamp(_cruiseZ + CruiseIntegral * errorZ * dt, -CruiseLimit, CruiseLimit);
                }
                x = velocityGain * wantedX;
                z = velocityGain * wantedZ;
            }
            x = (x - velocityGain * state.VelocityX + _integralX + _cruiseX) / Gravity;
            z = (z - velocityGain * state.VelocityZ + _integralZ + _cruiseZ) / Gravity;
            Tilted(x, z, state.Cruise > 0.0 ? TiltLimit(state.Cruise) : MaxTilt, ref output);
        }

        /// <summary>Наклон по X и Z (касательные), не круче <paramref name="limit"/> радиан.</summary>
        private static void Tilted(double x, double z, double limit, ref HeliOutput output)
        {
            double tilt = Math.Sqrt(x * x + z * z);
            double most = Math.Tan(limit);
            double scale = tilt > most ? most / tilt : 1.0;
            output.TiltX = x * scale;
            output.TiltZ = z * scale;
        }

        private HeliOutput Settle(double dt, HeliState state, HeliRotorState[] rotors)
        {
            // Из полёта на посадку тяга в ноль за секунду; без отрыва - сразу.
            double lift = _settleLift * Math.Max(0.0, 1.0 - _time);
            Collective(dt, state, rotors, lift);
            _tail?.Level(dt);
            if (_time >= 1.5)
            {
                Enter(HeliStage.SpinDown);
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
                double flow = Math.Sign(slope) * Flow(state, rotors[i]);
                double angle = _zeroLift[i] + flow;
                if (Math.Abs(slope) > 1e-6)
                {
                    angle += lift * state.Weight / _count / slope;
                }
                // Пределы - вокруг угла без тяги, а он с потоком сдвинут.
                double allowed = Clamp(angle, _lowest[i] + flow, _highest[i] + flow);
                if (allowed != angle)
                {
                    pinned = Math.Sign((angle - allowed) * slope);
                }
                Turn(i, allowed, dt);
            }
            return pinned;
        }

        /// <summary>На сколько градусов повернуть лопасть, чтобы поток от горизонтального полёта не менял тягу.</summary>
        private static double Flow(HeliState state, HeliRotorState rotor)
        {
            double speed = rotor.Rpm * 2.0 * Math.PI / 60.0 * rotor.Radius;
            return speed > 1.0 ? Math.Atan(state.Through / speed) * 180.0 / Math.PI : 0.0;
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
