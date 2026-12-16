using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using CommNet;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Мост автопилота вертолёта (<see cref="HeliFlight"/>) к игре (2026-12-11): с лопастей - силы и обороты, на них -
    /// угол раскрытия; ось винтов держат гироскопы через <see cref="AttitudeHold"/>. Соосная схема и несущий с хвостовым (у того
    /// углом управляет <see cref="HeliTail"/>). Моторы роторов включает перед взлётом и выключает после посадки,
    /// тормоз - наоборот. Группу тормозов аппарата выключает, а когда после посадки винты встали - включает. С точкой перелёта (шаг 6) ещё меряет
    /// землю под собой и по пути (<see cref="HeliGround"/>).
    /// Всё ведётся из <c>Vessel.OnFlyByWire</c>.
    /// </summary>
    internal sealed class HeliPilot
    {
        private const string Tag = "[KerbNavigator] вертолёт";

        /// <summary>Предел оборотов меньше этого, об/мин, - поставить полный.</summary>
        private const double SpinFloor = 50.0;

        private readonly AttitudeHold _hold = new AttitudeHold();
        private readonly List<HeliRotor> _lifts = new List<HeliRotor>();

        /// <summary>Хвостовой винт; <c>null</c> у соосного.</summary>
        private HeliRotor _tail;

        /// <summary>Гироскопы, включённые на время полёта: у `Bell` кабина записана с выключенным.</summary>
        private readonly List<ModuleReactionWheel> _woken = new List<ModuleReactionWheel>();

        /// <summary>Несущие и хвостовой: их раскручивают, тормозят и возвращают, как были.</summary>
        private readonly List<HeliRotor> _all = new List<HeliRotor>();

        /// <summary>Горизонтальное направление курса взлёта в осях управляющей детали.</summary>
        private Vector3 _heading;
        private Vessel _vessel;
        private HeliFlight _flight;
        private HeliRotorState[] _states;

        // Всё направленное - в осях тела: за полёт тело повернётся.
        private Vector3 _nose, _belly, _x, _z, _up;

        /// <summary>
        /// На сколько градусов нос повёрнут от курса взлёта: в перелёте он смотрит на точку (замечание автора 2026-12-11:
        /// вертолёт летел боком и хвостом вперёд, а у соосного нет выраженного носа, но есть направление управляющей детали).
        /// </summary>
        private float _face;

        /// <summary>Одиночный несущий с моментом вращения (<see cref="ReadSteer"/>): наклон ведёт <see cref="Steer"/>.</summary>
        private bool _steer;
        private Vector3 _momentum, _steerTorque;
        private double _limit, _horizontal;

        /// <summary>Поворот носа не быстрее этого, °/с, и не ближе этого к точке, м: у самой точки нос стоит.</summary>
        private const float FaceRate = 20f, FaceDistance = 25f;
        private double _latitude, _longitude, _altitude;
        private bool _sas, _holding;
        private double _logAt;

        // Цепочка точек, к какой по счёту летим и скорость; без точек _cruise 0.
        private readonly List<RoverPoint> _route = new List<RoverPoint>();
        private int _index;
        private bool _arrived, _stopped;

        // Посадить, даже если негде; с какого времени нет связи и садились ли уже из-за этого.
        private bool _forced, _lostLanded;
        private double _lostAt;
        private HeliSurface _surface;
        private double _cruise, _rest;

        // Земля на старте над уровнем моря и последний замер пути.
        private double _startGround, _under, _scanAt;
        private double[] _ahead;

        public bool Running
        {
            get { return _flight != null; }
        }

        public HeliStage Stage { get; private set; }

        public double Height { get; private set; }

        public double TargetHeight { get; private set; }

        /// <summary>Тяга сейчас, в долях веса.</summary>
        public double Lift { get; private set; }

        /// <summary>Как далеко от места старта по горизонтали, м.</summary>
        public double Drift { get; private set; }

        /// <summary>Обороты самого медленного несущего винта и их предел, об/мин.</summary>
        public double Rpm { get; private set; }

        public double RpmLimit { get; private set; }

        /// <summary>Ключ строки о том, чем кончилось; <c>null</c> - нечего сказать.</summary>
        public string Outcome { get; private set; }

        /// <summary>Взлететь на <paramref name="height"/> м и висеть; ключ строки, почему нельзя, или <c>null</c>.</summary>
        public string Start(double height)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || !vessel.LandedOrSplashed)
            {
                return "heliNotLanded";
            }
            if (SignalLost(vessel))
            {
                return "heliNoSignal";
            }
            Vector3 up = Up(vessel);
            Vector3 x = Vector3.ProjectOnPlane(vessel.ReferenceTransform.right, up).normalized;
            Vector3 z = Vector3.Cross(x, up);
            List<HeliRotor> rotors = HeliRotor.Read(vessel, x, up, z);
            _lifts.Clear();
            _lifts.AddRange(rotors.FindAll(r => r.Role == RotorRole.Lift));
            if (_lifts.Count == 0)
            {
                return "heliProbeNoRotors";
            }
            HeliScheme scheme = HeliRotor.Scheme(rotors);
            List<HeliRotor> tails = rotors.FindAll(r => r.Role == RotorRole.Tail);
            if (scheme != HeliScheme.Coaxial && (scheme != HeliScheme.TailRotor || tails.Count != 1))
            {
                return "heliOnlyCoaxial";
            }
            _tail = scheme == HeliScheme.TailRotor ? tails[0] : null;
            FinishParking(true);
            _all.Clear();
            _all.AddRange(_lifts);
            if (_tail != null)
            {
                _all.Add(_tail);
            }
            if (!_all.TrueForAll(r => r.Module.servoIsMotorized))
            {
                return "heliNoMotor";
            }
            float torque = 0f;
            foreach (ModuleReactionWheel wheel in vessel.FindPartModulesImplementing<ModuleReactionWheel>())
            {
                if (wheel.wheelState != ModuleReactionWheel.WheelState.Broken)
                {
                    torque += wheel.PitchTorque;
                }
            }
            if (torque <= 0f)
            {
                return "heliNoWheels";
            }

            WakeWheels(vessel);
            // Лопасти хвостового с реакцией на управление отклонялись бы от команд гироскопам сверх угла автопилота.
            if (_tail != null)
            {
                _tail.IgnoreControls();
                _lifts.ForEach(r => r.IgnoreYaw());
            }
            Aim(vessel);
            _vessel = vessel;
            _cruise = _rest = 0.0;
            _index = 0;
            _arrived = _stopped = false;
            _forced = _lostLanded = false;
            _lostAt = -1.0;
            _surface = HeliSurface.Land;
            NoSignal = false;
            _route.Clear();
            _under = 0.0;
            _ahead = null;
            _scanAt = double.NegativeInfinity;
            Away = Speed = 0.0;
            _states = new HeliRotorState[_lifts.Count];
            _flight = new HeliFlight(_lifts.Count, height, _tail != null);
            TargetHeight = height;
            Stage = _flight.Stage;
            Height = Drift = Lift = Rpm = RpmLimit = 0.0;
            _sas = vessel.ActionGroups[KSPActionGroup.SAS];
            vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            ReleaseBrakes(vessel);
            _hold.Reset();
            _holding = false;
            _logAt = double.NegativeInfinity;
            Outcome = null;
            _watchRecovery = true;
            _face = 0f;
            vessel.OnFlyByWire += Drive;
            Log(string.Format(CultureInfo.InvariantCulture, "взлёт на {0:0} м, на {1}, винтов {2}, вес {3:0.00} кН",
                height, vessel.mainBody.bodyName, _lifts.Count, vessel.totalMass * vessel.graviticAcceleration.magnitude));
            foreach (HeliRotor rotor in _all)
            {
                Log(string.Format(CultureInfo.InvariantCulture, "лопастей {0}, до оси {1:0.00} м", rotor.Blades.Count,
                    rotor.Radius()));
            }
            return null;
        }

        /// <summary>Сменить высоту в полёте: ход, точки и скорость те же.</summary>
        public void SetHeight(double height)
        {
            if (!CanFly)
            {
                return;
            }
            _flight.SetHeight(height);
            TargetHeight = height;
            Log(string.Format(CultureInfo.InvariantCulture, "новая высота {0:0} м", height));
        }

        /// <summary>Лететь по цепочке точек: из висения, с полдороги или из посадки.</summary>
        public void FlyTo(List<RoverPoint> route, double speed)
        {
            if (!CanFly || route.Count == 0)
            {
                return;
            }
            _route.Clear();
            _route.AddRange(route);
            _index = 0;
            _arrived = _stopped = _forced = false;
            _cruise = speed;
            _scanAt = double.NegativeInfinity;
            _flight.Resume();
            _rest = HeliRoute.Rest(_route, 0, _vessel.mainBody.Radius);
            Away = Distance(_route[0]) + _rest;
            Log(string.Format(CultureInfo.InvariantCulture, "точек {0}, первая {1:0.0000}, {2:0.0000}: всего {3:0} м, скорость {4:0} м/с",
                _route.Count, _route[0].Latitude, _route[0].Longitude, Away, speed));
        }

        /// <summary>В воздухе под управлением: можно назначить точки.</summary>
        public bool CanFly
        {
            get { return _flight != null && (Stage == HeliStage.Fly || Stage == HeliStage.Land); }
        }

        /// <summary>Идём по точкам: «Лететь» уже нажата, и ещё не прилетели, не встали и не садимся.</summary>
        public bool Moving
        {
            get { return _flight != null && ToPoint && Stage == HeliStage.Fly && !_stopped && !_arrived; }
        }

        /// <summary>Нажали «Стоп»; <see cref="Standing"/> - ход уже погашен.</summary>
        public bool Stopped
        {
            get { return _flight != null && _stopped && Stage == HeliStage.Fly; }
        }

        public bool Standing
        {
            get { return _flight != null && _flight.Standing; }
        }

        /// <summary>«Стоп»: погасить ход и висеть; посадку тоже прерывает.</summary>
        public void Stop()
        {
            if (CanFly)
            {
                _flight.Stop();
                _stopped = true;
                _forced = false;
                Log("стоп");
            }
        }

        // Список точек в полёте - это маршрут: «Лететь» на это время бледная, поэтому правка действует сразу.

        public void Add(RoverPoint point)
        {
            if (Moving)
            {
                _route.Add(point);
                _scanAt = double.NegativeInfinity;
                Log(string.Format(CultureInfo.InvariantCulture, "точка добавлена в полёте, всего {0}", _route.Count));
            }
        }

        /// <summary>Убрали точку из списка: её не летим, а если лететь больше не к чему - встаём.</summary>
        public void Remove(RoverPoint point)
        {
            if (!Moving)
            {
                return;
            }
            for (int i = _index; i < _route.Count; i++)
            {
                if (_route[i].Latitude != point.Latitude || _route[i].Longitude != point.Longitude)
                {
                    continue;
                }
                if (_route.Count - _index == 1)
                {
                    // Цель оставляем на месте: от неё домен отсчитывает точку, где встал.
                    Stop();
                }
                else
                {
                    _route.RemoveAt(i);
                    _scanAt = double.NegativeInfinity;
                    Log(string.Format(CultureInfo.InvariantCulture, "точка убрана в полёте, осталось {0}", _route.Count - _index));
                }
                return;
            }
        }

        /// <summary>Летим по точкам: надписи и расстояния - от них, а не от старта.</summary>
        public bool ToPoint
        {
            get { return _cruise > 0.0; }
        }

        /// <summary>
        /// Сколько точек этого полёта уже пройдено и какая была под номером. Последняя пройдена, когда над ней повисли:
        /// как у ровера, на месте из списка уходят все.
        /// </summary>
        public int Passed
        {
            get { return _arrived ? _route.Count : _index; }
        }

        public RoverPoint Point(int index)
        {
            return _route[index];
        }

        /// <summary>До конца цепочки по ломаной, м, и скорость над землёй, м/с.</summary>
        public double Away { get; private set; }

        public double Speed { get; private set; }

        private double Distance(RoverPoint point)
        {
            return RoverMath.Distance(_vessel.latitude, _vessel.longitude, point.Latitude, point.Longitude,
                _vessel.mainBody.Radius);
        }

        /// <summary>
        /// Откуда взлетаем и как стоим: место, горизонтальные оси и положение, при котором тяга винтов вертикальна.
        /// Берётся при нажатии и ещё раз после раскрутки: пока винты разгоняются, аппарат на опорах может довернуться.
        /// </summary>
        private void Aim(Vessel vessel)
        {
            Vector3 up = Up(vessel);
            Vector3 x = Vector3.ProjectOnPlane(vessel.ReferenceTransform.right, up).normalized;
            // Ось винтов - то, что даёт тягу: её и держать вертикально, а нос и низ - такими, при каких она вертикальна.
            Quaternion level = Quaternion.FromToRotation(AxisOf(_lifts, up), up);
            Transform body = vessel.mainBody.bodyTransform;
            _nose = body.InverseTransformDirection(level * vessel.ReferenceTransform.up);
            _belly = body.InverseTransformDirection(level * vessel.ReferenceTransform.forward);
            _up = body.InverseTransformDirection(up);
            _heading = vessel.ReferenceTransform.InverseTransformDirection(x);
            _x = body.InverseTransformDirection(x);
            _z = body.InverseTransformDirection(Vector3.Cross(x, up));
            Vector3d com = vessel.CoMD;
            _latitude = vessel.mainBody.GetLatitude(com);
            _longitude = vessel.mainBody.GetLongitude(com);
            _altitude = vessel.altitude;
            _startGround = HeliGround.Altitude(vessel, _latitude, _longitude, vessel.altitude);
        }

        /// <summary>
        /// Земля под аппаратом и по пути к точке, относительно земли на старте. Раз в полсекунды: лучей на дальнем
        /// перелёте сотни.
        /// </summary>
        private void Scan()
        {
            double time = Planetarium.GetUniversalTime();
            if (time - _scanAt < 0.5)
            {
                return;
            }
            _scanAt = time;
            if (Stage == HeliStage.Land)
            {
                HeliSurface surface = HeliGround.Surface(_vessel);
                if (surface != _surface)
                {
                    Log("под нами: " + (surface == HeliSurface.Water ? "вода" : surface == HeliSurface.Slope ? "склон" : "ровно"));
                    Log("замеры под нами: " + HeliGround.Detail);
                }
                _surface = surface;
            }
            // Без точки - висение над стартом: земля нужна только посадке, чтобы заметить касание на склоне.
            _under = HeliGround.Altitude(_vessel, _vessel.latitude, _vessel.longitude, _vessel.altitude) - _startGround;
            _ahead = ToPoint
                ? HeliGround.Path(_vessel, _route, _index, _cruise, _startGround)
                : null;
        }

        /// <summary>
        /// «Сесть»: из воздуха - погасить ход и садиться там, где встал, с земли - остановить винты и закончить.
        /// </summary>
        public void Land()
        {
            if (_flight != null)
            {
                // «Сесть» второй раз, пока висим над водой или склоном: садиться всё равно.
                _forced = Refused;
                _flight.Land();
                Log(_forced ? "садимся всё равно" : "садимся");
            }
        }

        private const double LostDelay = 5.0, LowCharge = 0.15;

        /// <summary>Беспилотный аппарат без связи с центром управления: игрок им не правит.</summary>
        public bool NoSignal { get; private set; }

        /// <summary>Садимся, но под нами негде - висим; что именно под нами.</summary>
        public bool Refused
        {
            get { return _flight != null && _flight.Refused; }
        }

        public HeliSurface Surface
        {
            get { return _surface; }
        }

        /// <summary>Как у ровера: с экипажем и без CommNet в сохранении связь не считается.</summary>
        private static bool SignalLost(Vessel vessel)
        {
            if (!CommNetScenario.CommNetEnabled || vessel.GetCrewCount() > 0)
            {
                return false;
            }
            return vessel.Connection != null && !vessel.Connection.IsConnected;
        }

        /// <summary>
        /// Шаг 7 (2026-12-11): нет связи <see cref="LostDelay"/> с - садимся там, где есть. Один раз за пропажу; связь
        /// вернулась - посадка идёт, но «Стоп» и «Лететь» снова слушаются.
        /// </summary>
        private void WatchSignal()
        {
            NoSignal = SignalLost(_vessel);
            if (!NoSignal)
            {
                _lostAt = -1.0;
                _lostLanded = false;
                return;
            }
            double time = Planetarium.GetUniversalTime();
            if (_lostAt < 0.0)
            {
                _lostAt = time;
            }
            if (!_lostLanded && time - _lostAt >= LostDelay)
            {
                _lostLanded = true;
                _flight.Land();
                Log("нет связи: садимся на месте");
            }
            // Негде сесть, а заряд кончается: мягкая посадка в воду лучше падения.
            if (!_forced && Refused && Charge() < LowCharge)
            {
                _forced = true;
                Log("нет связи и мало заряда: садимся всё равно");
            }
        }

        private double Charge()
        {
            double amount, max;
            _vessel.GetConnectedResourceTotals(PartResourceLibrary.ElectricityHashcode, out amount, out max, true);
            return max > 0.0 ? amount / max : 1.0;
        }

        /// <summary>Каждый кадр: активным стал другой аппарат или этот пропал - бросить.</summary>
        public void Run()
        {
            if (_flight != null && (_vessel == null || _vessel != FlightGlobals.ActiveVessel))
            {
                Abandon();
            }
            FinishParking(false);
            WatchRecovery();
        }


        /// <summary>
        /// 2026-12-16, замечание автора: после полёта вертолётного автопилота кнопка «Вернуть аппарат» на земле
        /// недоступна, в том числе после следующего ручного полёта, и оживает только с загрузкой сохранения. Кнопку
        /// меняет только сама панель высотомера (<c>AltimeterSliderButtons.setUnlock</c> из двух её сопрограмм), по коду
        /// причину не видно. Поэтому пишем каждую перемену: кнопку, поля панели и условия игры, и при ручном полёте
        /// тоже, чтобы сравнить. Только с отладкой или после запуска вертолётного автопилота, не чаще раза в секунду.
        /// </summary>
        private void WatchRecovery()
        {
            if (!(_watchRecovery || DebugMode.On) || Time.realtimeSinceStartup < _recoveryAt)
            {
                return;
            }
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null)
            {
                return;
            }
            if (_buttons == null)
            {
                // Неактивную панель поиск не найдёт: тогда в строке «панели нет», и это тоже ответ.
                _recoveryAt = Time.realtimeSinceStartup + 1f;
                _buttons = UnityEngine.Object.FindObjectOfType<KSP.UI.Screens.AltimeterSliderButtons>();
            }
            var locks = new List<string>();
            foreach (KeyValuePair<string, ulong> entry in InputLockManager.lockStack)
            {
                locks.Add(entry.Key);
            }
            string panel = "панели нет";
            if (_buttons != null && _buttons.vesselRecoveryButton != null)
            {
                panel = string.Format(CultureInfo.InvariantCulture,
                    "{0}, панель {1}, state {2}, миссия разрешает {3}, recoverCoroutine {4}, returnToKSCCoroutine {5}",
                    _buttons.vesselRecoveryButton.interactable ? "открыта" : "закрыта",
                    _buttons.isActiveAndEnabled ? "включена" : "выключена",
                    PanelField("state"), PanelField("recoverButtonMissionAllowed"),
                    PanelField("recoverCoroutine") == null ? "нет" : "есть",
                    PanelField("returnToKSCCoroutine") == null ? "нет" : "есть");
            }
            string line = string.Format(CultureInfo.InvariantCulture,
                "кнопка «Вернуть»: {0}, на земле {1}, медленнее 0,3 м/с {2}, сохранение {3}, блокировки: {4}",
                panel, vessel.situation, vessel.horizontalSrfSpeed < 0.3, vessel.IsClearToSave(),
                locks.Count == 0 ? "нет" : string.Join(", ", locks.ToArray()));
            if (line != _recoveryLine)
            {
                _recoveryLine = line;
                _recoveryAt = Time.realtimeSinceStartup + 1f;
                Log(line);
            }
        }

        private object PanelField(string name)
        {
            FieldInfo field = typeof(KSP.UI.Screens.AltimeterSliderButtons)
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            return field == null ? "поля нет" : field.GetValue(_buttons);
        }

        private bool _watchRecovery;
        private float _recoveryAt;
        private string _recoveryLine;
        private KSP.UI.Screens.AltimeterSliderButtons _buttons;

        /// <summary>
        /// Тормоз ротора, который после посадки ещё крутился, отпускаем, когда он встал (2026-12-15: хвостовой не
        /// останавливался, а тормоз ему возвращали сразу). <paramref name="force"/> - новый взлёт: ждать некогда.
        /// </summary>
        private void FinishParking(bool force)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                if (!_all[i].Holding)
                {
                    continue;
                }
                bool forced;
                if (_all[i].Finish(force, out forced))
                {
                    Log((_all[i] == _tail ? "хвостовой" : "несущий " + (i + 1)) + ": тормоз отпущен, "
                        + (forced ? "по времени, не встал" : "встал"));
                }
            }
        }

        /// <summary>Выход из спуска оборотов: чем кончилось и что с каждым ротором.</summary>
        private void LogStopped()
        {
            Log("остановка винтов: " + (Stage == HeliStage.Failed ? "отказ" : _flight.StoppedQuietly ? "встали" : "таймаут, не встали"));
            for (int i = 0; i < _all.Count; i++)
            {
                Log((_all[i] == _tail ? "хвостовой" : "несущий " + (i + 1)) + ": " + _all[i].Describe());
            }
        }

        /// <summary>
        /// Бросить управление не по своей воле: смена аппарата или сцены. В воздухе лопасти остаются под углом
        /// висения, моторы крутят, SAS включается: вернуть сохранённое значило бы уронить.
        /// </summary>
        public void Abandon()
        {
            if (_flight == null)
            {
                return;
            }
            bool flying = _vessel != null && !_vessel.LandedOrSplashed;
            bool landed = Stage == HeliStage.Settle || Stage == HeliStage.SpinDown;
            Vessel vessel = _vessel;
            Detach(flying || _sas);
            if (!flying)
            {
                foreach (HeliRotor rotor in _all)
                {
                    rotor.Restore();
                    if (landed)
                    {
                        rotor.Park(rotor == _tail);
                    }
                    else
                    {
                        rotor.RestoreMotor();
                    }
                }
            }
            if (!flying && vessel != null)
            {
                SetBrakes(vessel);
            }
            Outcome = "heliAborted";
            Log("брошен" + (flying ? " в воздухе" : string.Empty));
        }

        private void WakeWheels(Vessel vessel)
        {
            _woken.Clear();
            foreach (ModuleReactionWheel wheel in vessel.FindPartModulesImplementing<ModuleReactionWheel>())
            {
                if (wheel.wheelState == ModuleReactionWheel.WheelState.Disabled)
                {
                    wheel.OnToggle();
                    _woken.Add(wheel);
                }
            }
            if (_woken.Count > 0)
            {
                Log("включены выключенные гироскопы: " + _woken.Count);
            }
        }

        /// <summary>Вернуть гироскопы, как были. В воздухе они остаются: SAS без них не удержит.</summary>
        private void RestWheels()
        {
            if (_vessel.LandedOrSplashed)
            {
                foreach (ModuleReactionWheel wheel in _woken)
                {
                    if (wheel != null && wheel.wheelState == ModuleReactionWheel.WheelState.Active)
                    {
                        wheel.OnToggle();
                    }
                }
            }
            _woken.Clear();
        }

        private void Detach(bool sas)
        {
            _flight = null;
            if (_vessel != null)
            {
                _vessel.OnFlyByWire -= Drive;
                RestWheels();
                _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, sas);
            }
            _vessel = null;
        }

        private void Drive(FlightCtrlState state)
        {
            if (_flight == null || _vessel.packed)
            {
                return;
            }
            CelestialBody body = _vessel.mainBody;
            Vector3 up = Up(_vessel);
            Vector3 x = Vector3.ProjectOnPlane(body.bodyTransform.TransformDirection(_x), up).normalized;
            Vector3 z = Vector3.ProjectOnPlane(body.bodyTransform.TransformDirection(_z), up).normalized;
            Vector3 away = (Vector3)(_vessel.CoMD - body.GetWorldSurfacePosition(_latitude, _longitude, _altitude));
            Vector3 velocity = _vessel.srf_velocity;
            double weight = _vessel.totalMass * _vessel.graviticAcceleration.magnitude;

            double force = 0.0;
            double slowest = double.MaxValue, limit = 0.0;
            for (int i = 0; i < _lifts.Count; i++)
            {
                HeliRotor rotor = _lifts[i];
                double lift = 0.0;
                foreach (HeliBlade blade in rotor.Blades)
                {
                    if (blade.Surface != null)
                    {
                        lift += Vector3.Dot(blade.Surface.liftForce + blade.Surface.dragForce, up);
                    }
                }
                force += lift;
                _states[i] = new HeliRotorState
                {
                    Lift = lift,
                    Rpm = Math.Abs(rotor.Spin()),
                    RpmLimit = rotor.FullLimit,
                    Torque = rotor.Torque,
                    Radius = rotor.Radius(),
                };
                slowest = Math.Min(slowest, _states[i].Rpm);
                limit = Math.Max(limit, _states[i].RpmLimit);
            }

            Rpm = slowest;
            RpmLimit = limit;
            Speed = Vector3.ProjectOnPlane(velocity, up).magnitude;
            Drift = Vector3.ProjectOnPlane(away, up).magnitude;
            Lift = weight > 0.0 ? force / weight : 0.0;
            Vector3 offset = away;
            double pass = 0.0;
            if (ToPoint)
            {
                if (Stage == HeliStage.Fly && !_stopped && _index < _route.Count - 1 && HeliRoute.Reached(Distance(_route[_index]), Speed))
                {
                    _index++;
                    _scanAt = double.NegativeInfinity;
                    Log(string.Format(CultureInfo.InvariantCulture, "точка {0} из {1} пройдена, скорость {2:0.0} м/с",
                        _index, _route.Count, Speed));
                }
                RoverPoint to = _route[_index];
                // Направление - по хорде, длина - по дуге: в десятке километров они уже расходятся.
                Vector3 chord = Vector3.ProjectOnPlane(
                    (Vector3)(body.GetWorldSurfacePosition(to.Latitude, to.Longitude, _vessel.altitude) - _vessel.CoMD), up);
                double leg = Distance(to);
                offset = -chord.normalized * (float)leg;
                if (Stage == HeliStage.Fly && !_stopped && leg > FaceDistance)
                {
                    Face(chord, up, body);
                }
                _rest = HeliRoute.Rest(_route, _index, body.Radius);
                Away = leg + _rest;
                if (Stage == HeliStage.Fly && !_stopped && _index == _route.Count - 1 && Away < 3.0 && Speed < 1.0)
                {
                    _arrived = true;
                }
                if (_index < _route.Count - 1)
                {
                    RoverPoint then = _route[_index + 1];
                    pass = HeliRoute.CornerSpeed(_cruise,
                        RoverMath.Bearing(to.Latitude, to.Longitude, then.Latitude, then.Longitude)
                        - RoverMath.Bearing(_vessel.latitude, _vessel.longitude, to.Latitude, to.Longitude));
                }
            }
            WatchSignal();
            Scan();
            double raised = _vessel.altitude - _altitude;
            // Высота в окне и журнале с точкой - над землёй, без точки - от места старта.
            Height = ToPoint ? raised - _under : raised;
            var now = new HeliState
            {
                Height = raised,
                Ground = _under,
                Ahead = _ahead,
                AheadStart = HeliGround.Behind,
                AheadStep = HeliGround.Step,
                Cruise = _cruise,
                // Над местом взлёта садимся, каким бы оно ни было: оттуда и взлетели.
                Unfit = !_forced && _surface != HeliSurface.Land && Drift > 3.0,
                Rest = _rest,
                Pass = pass,
                // Поток вдоль оси от горизонтального хода: наклонены по ходу - плюс, против (тормозим) - минус.
                Through = Vector3.Dot(Vector3.ProjectOnPlane(velocity, up), AxisOf(_lifts, up)),
                VerticalSpeed = _vessel.verticalSpeed,
                Weight = weight,
                TiltCos = Vector3.Dot(AxisOf(_lifts, up), up),
                Landed = _vessel.LandedOrSplashed,
                X = Vector3.Dot(offset, x),
                Z = Vector3.Dot(offset, z),
                VelocityX = Vector3.Dot(velocity, x),
                VelocityZ = Vector3.Dot(velocity, z),
            };
            if (_tail != null)
            {
                ReadTail(ref now, x, up, velocity);
                ReadSteer(ref now, up);
            }
            HeliOutput output = _flight.Step(TimeWarp.fixedDeltaTime, now, _states);

            bool changed = _flight.Stage != Stage;
            Stage = _flight.Stage;
            if (changed && Stage == HeliStage.CalibrateZero)
            {
                Aim(_vessel);
            }
            double time = Planetarium.GetUniversalTime();
            if (changed || time - _logAt >= (DebugMode.On ? 0.5 : 5.0))
            {
                _logAt = time;
                Report(now, output, x, z, up);
            }
            if (Stage == HeliStage.Done || Stage == HeliStage.Failed)
            {
                Outcome = Stage == HeliStage.Done
                    ? (_flight.Airborne ? "heliLanded" : "heliCancelled")
                    : (_flight.NoSpin ? "heliNoSpin" : _flight.Turned ? "heliTurning" : "heliNoResponse");
                Log("конец: " + Outcome);
                LogStopped();
                Vessel parked = _vessel;
                Detach(_sas);
                foreach (HeliRotor rotor in _all)
                {
                    rotor.Restore();
                    rotor.Park(rotor == _tail);
                }
                SetBrakes(parked);
                return;
            }

            if (Stage != HeliStage.SpinDown)
            {
                ReleaseBrakes(_vessel);
            }
            for (int i = 0; i < _all.Count; i++)
            {
                if (Stage == HeliStage.SpinUp)
                {
                    _all[i].Spool(output.Power, SpinFloor);
                }
                else if (Stage == HeliStage.SpinDown)
                {
                    if (_all[i] == _tail)
                    {
                        // 2026-12-15: в первый кадр SpinDown выход домена ещё пуст (доля 0), и хвостовой падал со 160 до 81 об/мин; берём замер.
                        _all[i].Drive(output.TailShare > 0.0 || RpmLimit <= 1.0 ? output.TailShare : Math.Min(1.0, Rpm / RpmLimit));
                    }
                    else
                    {
                        _all[i].StopTo(output.SpinTarget, output.SpinBrake);
                    }
                }
                else
                {
                    // Тормоз ротора бывает включён и без клавиши, из меню детали.
                    _all[i].SetBrake(false);
                }
                _all[i].Turn(i < _lifts.Count ? _flight.Angle(i) : _flight.TailAngle);
            }

            // На земле гироскопы не выравнивают: опоры держат сами, а выравнивание на склоне качало бы аппарат.
            // Курс хвостатого на земле держат гироскопы: стойки не держат, и привод несущего разворачивал аппарат.
            if (_vessel.LandedOrSplashed || (Stage != HeliStage.Fly && Stage != HeliStage.Land))
            {
                _holding = false;
                if (_tail != null)
                {
                    SetHeading(state, up, state.pitch, state.roll, state.yaw, output);
                }
                return;
            }
            if (!_holding)
            {
                _hold.Reset();
                _holding = true;
            }
            Vector3 wanted = (up + x * (float)output.TiltX + z * (float)output.TiltZ).normalized;
            // Нос и низ запомнены ровными над стартом, а за километры перелёта «вверх» поворачивается.
            Quaternion turn = Quaternion.AngleAxis(AimYaw(x, up), up);
            Quaternion lean = Quaternion.FromToRotation(up, wanted)
                * Quaternion.FromToRotation(body.bodyTransform.TransformDirection(_up), up);
            float pitch = state.pitch, roll = state.roll, yaw = state.yaw;
            if (_tail != null && _steer)
            {
                Steer(state, up, wanted);
            }
            else
            {
                _hold.Drive(_vessel, V(lean * turn * body.bodyTransform.TransformDirection(_nose)),
                    V(lean * turn * body.bodyTransform.TransformDirection(_belly)), state);
            }
            if (_tail != null)
            {
                SetHeading(state, up, pitch, roll, yaw, output);
            }
        }

        /// <summary>
        /// Канал управления, чья ось смотрит вверх: курс. На земле гироскопам идёт <paramref name="command"/>, после
        /// отрыва за несколько секунд она сменяется командой пилота - курс берёт хвостовой винт, иначе гироскопы забрали
        /// бы реактивный момент себе. Остальные каналы - как пришли.
        /// </summary>
        private void SetHeading(FlightCtrlState state, Vector3 up, float pitch, float roll, float yaw, HeliOutput output)
        {
            Transform reference = _vessel.ReferenceTransform;
            float right = Vector3.Dot(reference.right, up), along = Vector3.Dot(reference.up, up);
            float forward = Vector3.Dot(reference.forward, up);
            float command = (float)output.HeadingCommand, help = (float)output.HeadingHelp;
            // Ввод игры крутит против своей оси.
            if (Mathf.Abs(forward) >= Mathf.Abs(right) && Mathf.Abs(forward) >= Mathf.Abs(along))
            {
                state.yaw = Mathf.Lerp(yaw, -Mathf.Sign(forward) * command, help);
            }
            else if (Mathf.Abs(along) >= Mathf.Abs(right))
            {
                state.roll = Mathf.Lerp(roll, -Mathf.Sign(along) * command, help);
            }
            else
            {
                state.pitch = Mathf.Lerp(pitch, -Mathf.Sign(right) * command, help);
            }
        }

        /// <summary>
        /// Вести нос к направлению на точку: цель курса - не курс взлёта, а он, повёрнутый на <see cref="_face"/>.
        /// Нос берётся такой, какой был при взлёте, поэтому поворот отсчитывается от него.
        /// </summary>
        private void Face(Vector3 chord, Vector3 up, CelestialBody body)
        {
            Vector3 start = Vector3.ProjectOnPlane(body.bodyTransform.TransformDirection(_nose), up);
            if (start.magnitude < 0.3f || chord.sqrMagnitude < 1f)
            {
                return;
            }
            float goal = Vector3.SignedAngle(start, chord, up);
            float step = FaceRate * TimeWarp.fixedDeltaTime;
            _face += Mathf.Clamp(Mathf.DeltaAngle(_face, goal), -step, step);
        }

        /// <summary>
        /// Поворот цели наклона вокруг вертикали. Регулятор ориентации (`AttitudeRegulator`) пока нос отклонён от цели
        /// больше чем на 5° управляет только носом, а наклон вокруг него лишь гасит. Третий полёт хвостатого (2026-12-11):
        /// курс качался на ±12°, цель носа уходила на десятки градусов, и один из наклонов не управлялся - вертолёт
        /// раскачивало зигзагами, а при посадке он падал листом. Поэтому у хвостатого цель всегда следует за настоящим
        /// курсом (его ведёт один хвостовой винт), у соосного опережает не больше чем на 4°.
        /// </summary>
        private float AimYaw(Vector3 x, Vector3 up)
        {
            // Курс взлёта - горизонтальная ось, что у управляющей детали была "вправо": её нынешнее положение и есть курс.
            Vector3 right = Vector3.ProjectOnPlane(_vessel.ReferenceTransform.TransformDirection(_heading), up);
            if (right.sqrMagnitude < 0.01f)
            {
                return _face;
            }
            float now = Vector3.SignedAngle(x, right, up);
            return _tail != null ? now : now + Mathf.Clamp(Mathf.DeltaAngle(now, _face), -4f, 4f);
        }

        /// <summary>
        /// Наклон одиночного несущего (2026-12-11): момент вращения ротора больше момента гироскопов, и тот прецессирует
        /// аппарат вбок, а не туда, куда приложен (<see cref="RotorSteer"/>). Считает, есть ли такой ротор, и сообщает
        /// домену, как быстро наклон может идти.
        /// </summary>
        private void ReadSteer(ref HeliState now, Vector3 up)
        {
            Vector3 momentum = Vector3.zero;
            foreach (HeliRotor lift in _lifts)
            {
                momentum += lift.Momentum();
            }
            Vector3 wheels = WheelAxes();
            Transform reference = _vessel.ReferenceTransform;
            float right = Mathf.Abs(Vector3.Dot(reference.right, up)), along = Mathf.Abs(Vector3.Dot(reference.up, up));
            float forward = Mathf.Abs(Vector3.Dot(reference.forward, up));
            bool onYaw = forward >= right && forward >= along, onRoll = !onYaw && along >= right;
            // Наибольший момент по двум осям, что не смотрят вверх: по ним и наклоняем.
            double limit = onYaw ? Math.Min(wheels.x, wheels.y) : onRoll ? Math.Min(wheels.x, wheels.z) : Math.Min(wheels.y, wheels.z);
            Vector3 inertia = _vessel.MOI;
            _horizontal = 0.5 * (inertia.x + inertia.y + inertia.z - now.YawInertia);
            _momentum = momentum;
            _limit = limit;
            _steer = momentum.magnitude > 1f && limit > 0.0 && _horizontal > 0.0;
            if (_steer)
            {
                now.TiltRate = RotorSteer.TiltRate(momentum.magnitude, limit);
            }
        }

        /// <summary>Наклон оси винтов к <paramref name="wanted"/> гироскопами; ось, что смотрит вверх, - курс, её не трогаем.</summary>
        private void Steer(FlightCtrlState state, Vector3 up, Vector3 wanted)
        {
            Transform reference = _vessel.ReferenceTransform;
            Vector3 axis = AxisOf(_lifts, up).normalized;
            Vector3 error = Vector3.Cross(axis, wanted);
            Rigidbody rb = _lifts[0].Module.part.rb;
            Vector3 omega = rb != null ? rb.angularVelocity : reference.TransformDirection(_vessel.angularVelocity);
            Vec3 torque = RotorSteer.Torque(new Vec3(error.x, error.y, error.z), new Vec3(omega.x, omega.y, omega.z),
                new Vec3(_momentum.x, _momentum.y, _momentum.z), new Vec3(up.x, up.y, up.z), _horizontal, _limit);
            _steerTorque = new Vector3((float)torque.X, (float)torque.Y, (float)torque.Z);
            Vector3 wheels = WheelAxes();
            float right = Mathf.Abs(Vector3.Dot(reference.right, up)), along = Mathf.Abs(Vector3.Dot(reference.up, up));
            float forward = Mathf.Abs(Vector3.Dot(reference.forward, up));
            bool onYaw = forward >= right && forward >= along, onRoll = !onYaw && along >= right;
            // Ввод игры крутит против своей оси.
            if (!(!onYaw && !onRoll) && wheels.x > 0f)
            {
                state.pitch = -Mathf.Clamp(Vector3.Dot(_steerTorque, reference.right) / wheels.x, -1f, 1f);
            }
            if (!onRoll && wheels.y > 0f)
            {
                state.roll = -Mathf.Clamp(Vector3.Dot(_steerTorque, reference.up) / wheels.y, -1f, 1f);
            }
            if (!onYaw && wheels.z > 0f)
            {
                state.yaw = -Mathf.Clamp(Vector3.Dot(_steerTorque, reference.forward) / wheels.z, -1f, 1f);
            }
        }

        /// <summary>Паспортный момент гироскопов по осям управляющей детали: по x (тангаж), y (крен), z (рыскание), кН·м.</summary>
        private Vector3 WheelAxes()
        {
            Vector3 sum = Vector3.zero;
            foreach (ModuleReactionWheel wheel in _vessel.FindPartModulesImplementing<ModuleReactionWheel>())
            {
                if (wheel.wheelState == ModuleReactionWheel.WheelState.Active)
                {
                    sum += new Vector3(wheel.PitchTorque, wheel.RollTorque, wheel.YawTorque) * (wheel.authorityLimiter / 100f);
                }
            }
            return sum;
        }

        /// <summary>Паспортный момент гироскопов вокруг вертикали, кН·м.</summary>
        private double WheelTorque(Vector3 up)
        {
            Transform reference = _vessel.ReferenceTransform;
            float right = Mathf.Abs(Vector3.Dot(reference.right, up)), along = Mathf.Abs(Vector3.Dot(reference.up, up));
            float forward = Mathf.Abs(Vector3.Dot(reference.forward, up));
            double torque = 0.0;
            foreach (ModuleReactionWheel wheel in _vessel.FindPartModulesImplementing<ModuleReactionWheel>())
            {
                if (wheel.wheelState == ModuleReactionWheel.WheelState.Active)
                {
                    float axis = forward >= right && forward >= along ? wheel.YawTorque
                        : along >= right ? wheel.RollTorque : wheel.PitchTorque;
                    torque += axis * wheel.authorityLimiter / 100.0;
                }
            }
            return torque;
        }

        /// <summary>
        /// Выключить группу тормозов аппарата. Снять тормоз только на роторах мало: значок на высотомере горел бы, пока
        /// винты крутятся (замечание автора 2026-12-11), а клавиша тормозов в воздухе остановила бы их.
        /// </summary>
        private static void ReleaseBrakes(Vessel vessel)
        {
            if (vessel.ActionGroups[KSPActionGroup.Brakes])
            {
                vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, false);
            }
        }

        /// <summary>
        /// Включить тормоза аппарата на стоянке: до этого (2026-12-11, замечание автора) значок на высотомере так и
        /// оставался погашенным после посадки. Не «как было до взлёта»: после прежних полётов было выключено.
        /// </summary>
        private static void SetBrakes(Vessel vessel)
        {
            vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
        }

        /// <summary>
        /// Что нужно регулятору курса: момент сил лопастей хвостового вокруг вертикали, уход носа от курса взлёта,
        /// инерция вокруг вертикали и скорость вдоль его тяги.
        /// </summary>
        private void ReadTail(ref HeliState now, Vector3 x, Vector3 up, Vector3 velocity)
        {
            Vector3 com = _vessel.CurrentCoM;
            double moment = 0.0;
            foreach (HeliBlade blade in _tail.Blades)
            {
                if (blade.Surface != null && blade.Surface.part != null)
                {
                    moment += Vector3.Dot(Vector3.Cross(blade.Surface.part.transform.position - com,
                        blade.Surface.liftForce + blade.Surface.dragForce), up);
                }
            }
            now.Tail = new HeliRotorState
            {
                Lift = moment,
                Rpm = Math.Abs(_tail.Spin()),
                RpmLimit = _tail.FullLimit,
                Torque = _tail.Torque,
                Radius = _tail.Radius(),
            };
            Transform reference = _vessel.ReferenceTransform;
            Vector3 nose = Vector3.ProjectOnPlane(reference.TransformDirection(_heading), up);
            now.Heading = Vector3.SignedAngle(Quaternion.AngleAxis(_face, up) * x, nose, up) * Math.PI / 180.0;
            Vector3 inertia = _vessel.MOI;
            double right = Vector3.Dot(reference.right, up), forward = Vector3.Dot(reference.forward, up);
            double along = Vector3.Dot(reference.up, up);
            now.YawInertia = inertia.x * right * right + inertia.y * along * along + inertia.z * forward * forward;
            // Тяга хвостового с положительным моментом смотрит вдоль up × плечо.
            Vector3 push = Vector3.Cross(up, _tail.Module.part.transform.position - com).normalized;
            now.TailThrough = Vector3.Dot(velocity, push);
            now.WheelTorque = WheelTorque(up);
        }

        private void Report(HeliState now, HeliOutput output, Vector3 x, Vector3 z, Vector3 up)
        {
            string way = string.Empty;
            if (ToPoint)
            {
                double highest = _under;
                foreach (double ground in _ahead ?? new double[0])
                {
                    highest = Math.Max(highest, ground);
                }
                way = string.Format(CultureInfo.InvariantCulture,
                    "; точка {0} из {1}, до конца {2:0} м, скорость {3:0.0} из {4:0} м/с, земля под {5:0.0} м, выше всего впереди {6:0.0} м",
                    _index + 1, _route.Count, Away, Speed, _cruise, _under, highest);
            }
            string rotors = string.Empty;
            for (int i = 0; i < _lifts.Count; i++)
            {
                rotors += string.Format(CultureInfo.InvariantCulture,
                    " | {0}: {1:0} из {2:0} об/мин, момент {3:0}%, угол {4:0.00}, тяга {5:0.00} кН",
                    i + 1, _states[i].Rpm, _states[i].RpmLimit, 100.0 * _states[i].Torque, _flight.Angle(i), _states[i].Lift);
            }
            if (_tail != null)
            {
                rotors += string.Format(CultureInfo.InvariantCulture,
                    " | хвостовой: {0:0} из {1:0} об/мин, угол {2:0.00}, момент {3:0.00} кН·м, курс {4:0.0}°, инерция {5:0.0}, гироскоп {6:0.00} из {7:0} кН·м",
                    now.Tail.Rpm, now.Tail.RpmLimit, _flight.TailAngle, now.Tail.Lift, now.Heading * 180.0 / Math.PI,
                    now.YawInertia, output.HeadingCommand, now.WheelTorque);
            }
            // 2026-12-15: в остановке винтов хвостовой падал со 160 до 22 об/мин за секунды при 313 у несущего, а почему,
            // журнал не говорил: тут доля, которую просим, и что на деле у тормоза каждого винта.
            if (Stage == HeliStage.SpinDown)
            {
                rotors += string.Format(CultureInfo.InvariantCulture, " | остановка: доля хвостового {0:0.00}, цель несущего {2:0.00}, замедление {1:0.00}",
                    output.TailShare, output.SpinBrake, output.SpinTarget);
                for (int i = 0; i < _all.Count; i++)
                {
                    rotors += (_all[i] == _tail ? " | хвостовой: " : " | несущий " + (i + 1) + ": ") + _all[i].Describe();
                }
            }
            // Что видит регулятор ориентации: момент по осям управляющей детали x, y, z, наибольшее ускорение и команда.
            rotors += string.Format(CultureInfo.InvariantCulture,
                " | держание: момент {0:0.0} {1:0.0} {2:0.0} кН·м, ускорение {3:0.00} {4:0.00} {5:0.00} рад/с², команда {6:0.00} {7:0.00} {8:0.00}, угловая скорость {9:0.00} {10:0.00} {11:0.00} рад/с",
                _hold.Available.X, _hold.Available.Y, _hold.Available.Z, _hold.Accel.X, _hold.Accel.Y, _hold.Accel.Z,
                _hold.Demand.X, _hold.Demand.Y, _hold.Demand.Z,
                _vessel.angularVelocityD.x, _vessel.angularVelocityD.y, _vessel.angularVelocityD.z);
            if (_steer)
            {
                rotors += string.Format(CultureInfo.InvariantCulture,
                    " | наклон: момент вращения {0:0} кН·м·с, предел хода {1:0.0}°/с, гироскопы {2:0.0} кН·м, инерция {3:0.0}, момент {4:0.0} {5:0.0} {6:0.0} кН·м",
                    _momentum.magnitude, RotorSteer.TiltRate(_momentum.magnitude, _limit) * 180.0 / Math.PI, _limit, _horizontal,
                    _steerTorque.x, _steerTorque.y, _steerTorque.z);
            }
            Vector3 axis = AxisOf(_lifts, up);
            Log(string.Format(CultureInfo.InvariantCulture,
                "{0}: высота {1:0.00} м из {2:0}, скорость {3:0.00} → {4:0.00} м/с, тяга {5:0.00}, просим {6:0.00} веса; "
                + "снос {7:0.00} {8:0.00} м, {9:0.00} {10:0.00} м/с, ось {11:0.0} {12:0.0}°, просим {13:0.0} {14:0.0}°{15}{16}{17}",
                Stage, now.Height, TargetHeight, now.VerticalSpeed, output.WantedSpeed, Lift, output.WantedLift,
                now.X, now.Z, now.VelocityX, now.VelocityZ,
                Math.Asin(Mathf.Clamp(Vector3.Dot(axis, x), -1f, 1f)) * 180.0 / Math.PI,
                Math.Asin(Mathf.Clamp(Vector3.Dot(axis, z), -1f, 1f)) * 180.0 / Math.PI,
                Math.Atan(output.TiltX) * 180.0 / Math.PI, Math.Atan(output.TiltZ) * 180.0 / Math.PI,
                now.Landed ? ", на земле" : string.Empty, way, rotors));
        }

        /// <summary>Средняя ось несущих винтов, направленная вверх: у встречных оси могут смотреть в разные стороны.</summary>
        private static Vector3 AxisOf(List<HeliRotor> rotors, Vector3 up)
        {
            Vector3 sum = Vector3.zero;
            foreach (HeliRotor rotor in rotors)
            {
                if (rotor.Module != null)
                {
                    Vector3 axis = rotor.Axis();
                    sum += Vector3.Dot(axis, up) < 0f ? -axis : axis;
                }
            }
            return sum == Vector3.zero ? up : sum.normalized;
        }

        private static Vector3 Up(Vessel vessel)
        {
            return (Vector3)(vessel.CoMD - vessel.mainBody.position).normalized;
        }

        private static Vec3 V(Vector3 v)
        {
            return new Vec3(v.x, v.y, v.z);
        }

        private static void Log(string text)
        {
            Debug.Log(Tag + ": " + text);
        }
    }
}
