using System;
using System.Collections.Generic;
using System.Globalization;
using CommNet;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using ModuleWheels;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>Настройки ровера - из полей подвкладки «Ровер».</summary>
    internal sealed class RoverSettings
    {
        /// <summary>Заданная скорость, м/с.</summary>
        public double Speed;

        /// <summary>Объезжать крутые склоны.</summary>
        public bool Avoid;

        /// <summary>Точки по порядку.</summary>
        public List<RoverPoint> Route;
    }

    /// <summary>
    /// Автопилот «Ровер» вкладки Kerb Maneuvers (2026-11-03): мост между игрой и
    /// <see cref="RoverDriver"/>. На каждом шаге физики - что видит ровер, что велит домен: руль и
    /// тяга идут в <c>FlightCtrlState</c> (<c>OnFlyByWire</c>), тормоза - группой действий «Тормоза».
    /// Рельеф - <c>CelestialBody.TerrainAltitude</c>, реже шага физики.
    /// <para>
    /// Оси: вперёд - <c>ReferenceTransform.up</c>, как у моторов и руля игры
    /// (<c>ModuleWheelMotor.GetMotorOrientationSign</c>, <c>ModuleWheelSteering.updateCoordFrame</c>);
    /// вверх - <c>-ReferenceTransform.forward</c>. Поэтому нос должен смотреть по ходу («Управление
    /// отсюда»), иначе - запрет с причиной. Руль: плюс - влево, у игры так (сверено по IL
    /// <c>FlightInputHandler.FixedUpdate</c>: правая клавиша даёт −1); сама игра прибавляет к нему
    /// подстройку <c>wheelSteerTrim</c>, поэтому она вычитается.
    /// </para>
    /// <para>
    /// SAS на земле выключен: он спорит с рулём. Включается, только когда домен просит выровняться:
    /// в прыжке и на опасном крене, - как у посадки, поворот и направление задаются перед его расчётом.
    /// Игрок нажал руль или тягу - на этот шаг они его, как у других автопилотов.
    /// </para>
    /// </summary>
    internal sealed class RoverPilot
    {
        /// <summary>Смотреть на рельеф - раз в столько секунд игрового времени.</summary>
        private const double ScanEvery = 0.5;

        /// <summary>Скорость поворота сглаживается за столько секунд: разность курсов на шаге шумит.</summary>
        private const double YawFilter = 0.15;

        /// <summary>Нос дальше стольких градусов от горизонта - не «по ходу».</summary>
        private const double NoseLimit = 45.0;

        /// <summary>«Верх» аппарата дальше от вертикали - стоит не на колёсах: косинус не меньше.</summary>
        private const double UprightLimit = 0.5;

        /// <summary>Столько секунд не на земле - это уже не ровер.</summary>
        private const double FlownTime = 60.0;

        /// <summary>Строка в журнал - раз в столько секунд, с отладкой - раз в секунду.</summary>
        private const double LogEvery = 10.0;

        /// <summary>
        /// Объекты поверхности (камни, кратеры) искать раз в столько секунд игры (2026-11-11): поиск - по физике игры
        /// в радиусе 200 м, а новый обмеряется лучами, дороже высот рельефа.
        /// </summary>
        private const double RocksEvery = 2.0;

        private readonly List<ModuleWheelBase> _wheels = new List<ModuleWheelBase>();
        private readonly RoverObstacles _rocks = new RoverObstacles();
        private readonly List<RoverObstacle> _rockList = new List<RoverObstacle>();
        private double _rocksAt;

        private RoverDriver _driver;
        private Vessel _vessel;
        private CelestialBody _body;
        private RoverSensors _sensors;
        private bool _sensed;
        private RoverCommand _command;
        private double _lastHeading;
        private double _yaw;
        private bool _headingKnown;
        private double _power = 1.0;
        private double _scanAt;
        private double _logAt;
        private float _partsAt;
        private bool _brakeOn;
        private bool _levelOn;
        private bool _canLevel;
        private bool _sasWas;
        private double _flownFor;
        private RoverState _lastState;
        private int _lastFlips;
        private int _passed;

        public bool Running
        {
            get { return _driver != null; }
        }

        /// <summary>Чем кончилась последняя поездка - ключ строки; <c>null</c> - не было.</summary>
        public string Outcome { get; private set; }

        /// <summary>Сколько осталось до последней точки, когда поездка кончилась, м.</summary>
        public double LastMiss { get; private set; }

        public RoverState State
        {
            get { return _driver != null ? _driver.State : RoverState.Driving; }
        }

        public RoverLimit Limit
        {
            get { return _driver != null ? _driver.Limit : RoverLimit.Setting; }
        }

        public int Index
        {
            get { return _driver != null ? _driver.Index : 0; }
        }

        /// <summary>
        /// Сколько точек поездки пройдено - и после её конца (2026-11-13): страница убирает их из списка, а конец поездки
        /// забывает водителя раньше, чем страница успевает увидеть последнюю пройденную точку.
        /// </summary>
        public int Passed
        {
            get { return _driver != null ? _driver.Index : _passed; }
        }

        public int Count
        {
            get { return _driver != null ? _driver.Count : 0; }
        }

        public double ToPoint
        {
            get { return _driver != null ? _driver.ToPoint : 0.0; }
        }

        public double ToEnd
        {
            get { return _driver != null ? _driver.ToEnd : 0.0; }
        }

        public double TargetSpeed
        {
            get { return _driver != null ? _driver.TargetSpeed : 0.0; }
        }

        public double Offset
        {
            get { return _driver != null ? _driver.Offset : 0.0; }
        }

        /// <summary>Скорость вдоль носа, м/с.</summary>
        public double Speed
        {
            get { return _sensors.Speed; }
        }

        /// <summary>Почему не поехать - ключ строки; <c>null</c> - можно.</summary>
        public static string Blocker()
        {
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (vessel == null)
            {
                return "apFlight";
            }
            if (!vessel.IsControllable)
            {
                return "execNoControl";
            }
            if (!vessel.Landed && vessel.situation != Vessel.Situations.PRELAUNCH)
            {
                return "rvrNotLanded";
            }
            if (vessel.FindPartModulesImplementing<ModuleWheelBase>().Count == 0)
            {
                return "rvrNoWheels";
            }
            bool motor = false;
            foreach (ModuleWheelMotor wheel in vessel.FindPartModulesImplementing<ModuleWheelMotor>())
            {
                motor = motor || wheel.motorEnabled;
            }
            if (!motor)
            {
                return "rvrNoMotors";
            }
            bool steering = false;
            foreach (ModuleWheelSteering wheel in vessel.FindPartModulesImplementing<ModuleWheelSteering>())
            {
                steering = steering || wheel.steeringEnabled;
            }
            if (!steering)
            {
                return "rvrNoSteering";
            }
            Vector3d up = (vessel.CoMD - vessel.mainBody.position).normalized;
            Transform axes = vessel.ReferenceTransform;
            if (axes == null || Math.Abs(Vector3d.Dot(axes.up, up)) > Math.Sin(NoseLimit * Math.PI / 180.0)
                || Vector3d.Dot(-(Vector3d)axes.forward, up) < UprightLimit)
            {
                return "rvrBadAxis";
            }
            double amount, max;
            vessel.GetConnectedResourceTotals(PartResourceLibrary.ElectricityHashcode, out amount, out max, true);
            return max > 0.0 ? null : "rvrNoPower";
        }

        /// <summary>Поехать; <c>null</c> - поехал, иначе ключ строки, почему нет.</summary>
        public string Start(RoverSettings settings)
        {
            string blocker = Blocker();
            if (blocker != null)
            {
                return blocker;
            }
            if (settings.Route == null || settings.Route.Count == 0)
            {
                return "rvrNoPoint";
            }

            _vessel = FlightGlobals.ActiveVessel;
            _body = _vessel.mainBody;
            _wheels.Clear();
            _wheels.AddRange(_vessel.FindPartModulesImplementing<ModuleWheelBase>());
            RoverShape shape = Shape(_vessel);
            _driver = new RoverDriver(settings.Route, settings.Speed, shape, settings.Avoid);
            _passed = 0;

            _sasWas = _vessel.ActionGroups[KSPActionGroup.SAS];
            _canLevel = _vessel.Autopilot != null && _vessel.Autopilot.CanSetMode(VesselAutopilot.AutopilotMode.StabilityAssist);
            _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            _vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, false);
            if (_vessel.FindPartModulesImplementing<ModuleWheelDeployment>().Count > 0)
            {
                _vessel.ActionGroups.SetGroup(KSPActionGroup.Gear, true);
            }
            _vessel.OnFlyByWire += Drive;
            _vessel.OnPreAutopilotUpdate += Steer;

            _sensed = false;
            _headingKnown = false;
            _yaw = 0.0;
            _power = 1.0;
            _scanAt = double.NegativeInfinity;
            _rocks.Reset();
            _rockList.Clear();
            _rocksAt = double.NegativeInfinity;
            _logAt = double.NegativeInfinity;
            _partsAt = -100f;
            _brakeOn = false;
            _levelOn = false;
            _flownFor = 0.0;
            _lastState = RoverState.Driving;
            _lastFlips = 0;
            _command = new RoverCommand();
            Outcome = null;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] ровер на {0}: {1} точек, скорость {2:0.0} м/с, обход {3}; колея {4:0.00} м, центр масс {5:0.00} м, "
                + "база {6:0.00} м, устойчивость {7:0.00}, колёса до {8:0.0} м/с, можно выравниваться: {9}; колесо {10:0.00} м, переедет {11:0.00} м",
                _body.bodyName, settings.Route.Count, settings.Speed, settings.Avoid, 2.0 * shape.HalfTrack, shape.ComHeight,
                shape.WheelBase, shape.Stability, shape.TopSpeed, _canLevel, shape.WheelRadius, _driver.Clearance));
            return null;
        }

        /// <summary>Остановить по кнопке: тормоза.</summary>
        public void Stop()
        {
            Finish("rvrStopped");
        }

        /// <summary>
        /// Смена сцены: аппарата больше нет - отцепиться и забыть итог, и у стоящего автопилота
        /// тоже (2026-11-03, как у <see cref="ManeuverExecutor.Abandon"/>).
        /// </summary>
        public void Abandon()
        {
            if (_driver != null)
            {
                Detach();
                _passed = _driver.Index;
                _driver = null;
                _vessel = null;
            }
            ClearOutcome();
        }

        /// <summary>Забыть итог прошлой поездки.</summary>
        public void ClearOutcome()
        {
            if (_driver == null)
            {
                Outcome = null;
            }
        }

        /// <summary>Каждый кадр: конец поездки, выравнивание, рельеф, журнал.</summary>
        public void Update()
        {
            if (_driver == null)
            {
                return;
            }
            if (!HighLogic.LoadedSceneIsFlight || _vessel == null || FlightGlobals.ActiveVessel != _vessel || _vessel.mainBody != _body)
            {
                Finish("rvrVesselLost");
                return;
            }
            if (_driver.Finished)
            {
                Finish(FinalKey(_driver.State));
                return;
            }
            if (SignalLost())
            {
                Finish("rvrNoSignal");
                return;
            }
            if (_vessel.packed || !_sensed)
            {
                return;
            }

            if (Time.realtimeSinceStartup - _partsAt > 1f)
            {
                _partsAt = Time.realtimeSinceStartup;
                _wheels.Clear();
                _wheels.AddRange(_vessel.FindPartModulesImplementing<ModuleWheelBase>());
                double amount, max;
                _vessel.GetConnectedResourceTotals(PartResourceLibrary.ElectricityHashcode, out amount, out max, true);
                _power = max > 0.0 ? amount / max : 0.0;
            }

            bool level = _command.Level && _canLevel;
            if (level != _levelOn)
            {
                _levelOn = level;
                _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, level);
                if (level)
                {
                    _vessel.Autopilot.SetMode(VesselAutopilot.AutopilotMode.StabilityAssist);
                }
            }

            double now = Planetarium.GetUniversalTime();
            if (now - _rocksAt >= RocksEvery)
            {
                _rocksAt = now;
                _rocks.Find(_vessel, _body, _driver.Clearance, _rockList);
                _driver.SetObstacles(_rockList);
            }
            if (now - _scanAt >= ScanEvery)
            {
                _scanAt = now;
                _driver.Scan(_sensors, Height);
            }

            _flownFor = _sensors.Grounded <= 0.0 ? _flownFor + TimeWarp.deltaTime : 0.0;
            if (_flownFor >= FlownTime)
            {
                Finish("rvrFlown");
                return;
            }

            if (_driver.State != _lastState || _driver.Flips != _lastFlips)
            {
                _lastState = _driver.State;
                _lastFlips = _driver.Flips;
                Log(now, "состояние");
            }
            else if (now - _logAt >= (DebugMode.On ? 1.0 : LogEvery))
            {
                Log(now, "едет");
            }
        }

        /// <summary>Шаг физики: что видит ровер и что ему делать.</summary>
        private void Drive(FlightCtrlState state)
        {
            if (_driver == null || _vessel == null || _vessel.packed || _vessel.ReferenceTransform == null)
            {
                return;
            }
            double dt = TimeWarp.fixedDeltaTime;
            _sensors = Sense(dt);
            _sensed = true;
            _command = _driver.Step(_sensors, dt);

            // Руками - на этот шаг руками. Подстройку игра прибавит сама.
            if (Math.Abs(state.wheelSteer) < 0.01f || Math.Abs(state.wheelSteer - state.wheelSteerTrim) < 0.01f)
            {
                state.wheelSteer = (float)_command.Steer - state.wheelSteerTrim;
            }
            if (Math.Abs(state.wheelThrottle) < 0.01f || Math.Abs(state.wheelThrottle - state.wheelThrottleTrim) < 0.01f)
            {
                state.wheelThrottle = (float)_command.Throttle - state.wheelThrottleTrim;
            }
            if (_command.Brake != _brakeOn)
            {
                _brakeOn = _command.Brake;
                _vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, _brakeOn);
            }
        }

        /// <summary>Шаг физики, до SAS: в прыжке или на крене - носом по горизонту, верхом вверх.</summary>
        private void Steer(FlightCtrlState state)
        {
            if (_driver == null || !_levelOn || _vessel == null || _vessel.ReferenceTransform == null)
            {
                return;
            }
            Vector3d up = (_vessel.CoMD - _body.position).normalized;
            Vector3d nose = _vessel.ReferenceTransform.up;
            Vector3d level = nose - up * Vector3d.Dot(nose, up);
            if (level.sqrMagnitude < 1e-6)
            {
                return;
            }
            level = level.normalized;
            Quaternion rotation = Quaternion.LookRotation(-up, level);
            VesselAutopilot.VesselSAS sas = _vessel.Autopilot.SAS;
            sas.LockRotation(rotation);
            sas.SetTargetOrientation(level, false);
        }

        private RoverSensors Sense(double dt)
        {
            Vector3d radial = _vessel.CoMD - _body.position;
            Vector3d up = radial.normalized;
            Transform axes = _vessel.ReferenceTransform;
            Vector3d nose = axes.up;
            Vector3d right = axes.right;
            Vector3d top = -(Vector3d)axes.forward;
            const double deg = 180.0 / Math.PI;

            double heading = Math.Atan2(Vector3d.Dot(nose, _vessel.east), Vector3d.Dot(nose, _vessel.north)) * deg;
            if (heading < 0.0)
            {
                heading += 360.0;
            }
            if (_headingKnown && dt > 0.0)
            {
                double raw = RoverMath.Wrap(heading - _lastHeading) / dt;
                _yaw += (raw - _yaw) * Math.Min(1.0, dt / YawFilter);
            }
            _lastHeading = heading;
            _headingKnown = true;

            int grounded = 0;
            int total = 0;
            foreach (ModuleWheelBase wheel in _wheels)
            {
                if (wheel != null)
                {
                    total++;
                    grounded += wheel.isGrounded ? 1 : 0;
                }
            }

            return new RoverSensors
            {
                Latitude = _vessel.latitude,
                Longitude = _vessel.longitude,
                Heading = heading,
                YawRate = _yaw,
                Speed = Vector3d.Dot(_vessel.srf_velocity, nose),
                Pitch = Math.Asin(Math.Max(-1.0, Math.Min(1.0, Vector3d.Dot(nose, up)))) * deg,
                Roll = Math.Asin(Math.Max(-1.0, Math.Min(1.0, Vector3d.Dot(right, up)))) * deg,
                Upright = Vector3d.Dot(top, up),
                Grounded = total > 0 ? (double)grounded / total : 0.0,
                Gravity = _body.gravParameter / radial.sqrMagnitude,
                Radius = _body.Radius,
                Power = _power,
            };
        }

        /// <summary>Высота рельефа; вода - <c>NaN</c>: туда ровер не едет.</summary>
        private double Height(double latitude, double longitude)
        {
            double height = _body.TerrainAltitude(latitude, longitude, true);
            return _body.ocean && height < 0.0 ? double.NaN : height;
        }

        /// <summary>Колея, база и высота центра масс - по колёсам, в осях аппарата.</summary>
        private static RoverShape Shape(Vessel vessel)
        {
            Vector3d com = vessel.CoMD;
            Transform axes = vessel.ReferenceTransform;
            Vector3d nose = axes.up;
            Vector3d right = axes.right;
            Vector3d top = -(Vector3d)axes.forward;
            double minRight = double.PositiveInfinity, maxRight = double.NegativeInfinity;
            double minAlong = double.PositiveInfinity, maxAlong = double.NegativeInfinity;
            double lowest = double.PositiveInfinity;
            double wheelRadius = double.PositiveInfinity;
            foreach (ModuleWheelBase wheel in vessel.FindPartModulesImplementing<ModuleWheelBase>())
            {
                Vector3d from = (Vector3d)wheel.part.transform.position - com;
                double r = Vector3d.Dot(from, right);
                double a = Vector3d.Dot(from, nose);
                minRight = Math.Min(minRight, r);
                maxRight = Math.Max(maxRight, r);
                minAlong = Math.Min(minAlong, a);
                maxAlong = Math.Max(maxAlong, a);
                lowest = Math.Min(lowest, Vector3d.Dot(from, top) - wheel.radius);
                wheelRadius = Math.Min(wheelRadius, wheel.radius);
            }
            double top0 = double.PositiveInfinity;
            foreach (ModuleWheelMotor wheel in vessel.FindPartModulesImplementing<ModuleWheelMotor>())
            {
                if (wheel.motorEnabled && wheel.GetMaxSpeed() > 0f)
                {
                    top0 = Math.Min(top0, wheel.GetMaxSpeed());
                }
            }
            return new RoverShape
            {
                HalfTrack = Math.Max(0.3, 0.5 * (maxRight - minRight)),
                WheelBase = Math.Max(0.5, maxAlong - minAlong),
                ComHeight = Math.Max(0.3, -lowest),
                TopSpeed = double.IsInfinity(top0) ? 0.0 : top0,
                WheelRadius = double.IsInfinity(wheelRadius) ? 0.0 : wheelRadius,
            };
        }

        private static string FinalKey(RoverState state)
        {
            switch (state)
            {
                case RoverState.Arrived:
                    return "rvrArrived";
                case RoverState.Stuck:
                    return "rvrStuck";
                case RoverState.Overturned:
                    return "rvrOverturned";
                case RoverState.Lost:
                    return "rvrLost";
                default:
                    return "rvrBlocked";
            }
        }

        private void Log(double now, string what)
        {
            _logAt = now;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] ровер, {0}: {1}, к точке {2} из {3}, {4:0} м, до конца {5:0} м; скорость {6:0.0} из {7:0.0} ({8}), курс {9:0}, "
                + "обход {10:0}, поворот {11:0.0}°/с; руль {12:0.00}, тяга {13:0.00}, тормоз {14}; тангаж {15:0}, крен {16:0}, на земле {17:0.00}, "
                + "заряд {18:0.00}, знак руля менялся {19}; препятствий рядом {20} из {21}",
                what, _driver.State, _driver.Index + 1, _driver.Count, _driver.ToPoint, _driver.ToEnd, _sensors.Speed, _driver.TargetSpeed,
                _driver.Limit, _sensors.Heading, _driver.Offset, _sensors.YawRate, _command.Steer, _command.Throttle, _command.Brake,
                _sensors.Pitch, _sensors.Roll, _sensors.Grounded, _sensors.Power, _driver.Flips, _driver.NearObstacles, _rocks.Found));
        }

        /// <summary>
        /// Беспилотный ровер потерял связь с центром управления (2026-12-04, просьба автора). С кербонавтом
        /// на борту автопилот едет дальше: ровером может править сам кербонавт. Без CommNet в сохранении связь
        /// не считается, как в <c>VesselTip.ReadComms</c>. <see cref="Finish"/> уже включает тормоза.
        /// </summary>
        private bool SignalLost()
        {
            if (!CommNetScenario.CommNetEnabled || _vessel.GetCrewCount() > 0)
            {
                return false;
            }
            CommNetVessel node = _vessel.Connection;
            return node != null && !node.IsConnected;
        }

        private void Finish(string outcome)
        {
            LastMiss = _driver != null ? _driver.ToPoint : 0.0;
            if (_vessel != null)
            {
                Detach();
                if (_vessel != FlightGlobals.ActiveVessel)
                {
                    // Сменили аппарат посреди поездки (2026-11-06, по вопросу автора). У загруженного
                    // неактивного аппарата игра каждый шаг обнуляет только тангаж, рыскание, крен и оси
                    // X, Y, Z (FlightInputHandler.FixedUpdate), а газ и руль колёс оставляет - моторы
                    // колёс читают их из ctrlState. Прежде тормоза ставились только активному, и ровер,
                    // брошенный рядом (кербонавт вышел на прогулку), по коду игры ехал бы дальше вслепую с
                    // последними газом и рулём, пока игра не уберёт его «на рельсы»; в игре не проверено.
                    _vessel.ctrlState.wheelThrottle = 0f;
                    _vessel.ctrlState.wheelSteer = 0f;
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "[KerbNavigator] ровер «{0}» уже не активный: газ и руль колёс в ноль, тормоза",
                        _vessel.GetDisplayName()));
                }
                ResetThrottleTrim();
                _vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
                _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, _sasWas);
            }
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "[KerbNavigator] ровер: {0}, до последней точки {1:0} м", outcome, LastMiss));
            Outcome = outcome;
            if (_driver != null)
            {
                _passed = _driver.Index;
            }
            _driver = null;
            _vessel = null;
            _levelOn = false;
            _sensed = false;
        }

        /// <summary>
        /// Подстройку газа колёс (Alt+W, Alt+S) - в ноль. 2026-12-10, вопрос автора: после поездки моторы
        /// стоящего на тормозе ровера брали ток при загрузке около 30 %. Пока рулит автопилот, подстройка
        /// незаметна (<see cref="Drive"/> вычитает её из команды), а после остановки игра прибавляет её к газу
        /// дважды: в <c>FlightInputHandler.FixedUpdate</c> и ещё раз в <c>ModuleWheelMotor.FixedUpdate</c>.
        /// Что у автора была именно подстройка, не доказано: она не сохраняется, а журнал уже перезаписан.
        /// </summary>
        private void ResetThrottleTrim()
        {
            bool active = _vessel == FlightGlobals.ActiveVessel;
            float trim = active ? FlightInputHandler.state.wheelThrottleTrim : _vessel.ctrlState.wheelThrottleTrim;
            if (trim == 0f)
            {
                return;
            }
            if (active)
            {
                FlightInputHandler.state.wheelThrottleTrim = 0f;
            }
            _vessel.ctrlState.wheelThrottleTrim = 0f;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] ровер: подстройка газа колёс {0:0.00} сброшена", trim));
        }

        private void Detach()
        {
            if (_vessel != null)
            {
                _vessel.OnFlyByWire -= Drive;
                _vessel.OnPreAutopilotUpdate -= Steer;
            }
        }
    }
}
