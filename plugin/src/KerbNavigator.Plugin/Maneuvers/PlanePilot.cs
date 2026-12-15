using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Мост автопилота самолёта (<see cref="PlaneFlight"/>) к игре (2026-12-11): углы и скорости - из аппарата, чем рулить -
    /// из моментов рулей, маховиков и подвеса (<see cref="AttitudeHold.Torque"/>), назад - входы, газ, носовое колесо и
    /// шасси. Всё ведётся из <c>Vessel.OnFlyByWire</c>.
    /// </summary>
    internal sealed class PlanePilot
    {
        private const string Tag = "[KerbNavigator] самолёт";

        /// <summary>Пилот отклонил ось дальше этого от триммера - ось его, как у других автопилотов.</summary>
        private const float ManualInput = 0.1f;

        private readonly AttitudeHold _torque = new AttitudeHold();
        private PlaneFlight _flight;
        private Vessel _vessel;
        private bool _sas, _gearUp;
        private double _logAt, _engineAt;
        private float _throttle;

        public bool Running
        {
            get { return _flight != null; }
        }

        public PlaneStage Stage
        {
            get { return _flight != null ? _flight.Stage : PlaneStage.Fly; }
        }

        public double Altitude { get; private set; }

        public double Heading { get; private set; }

        public double Speed { get; private set; }

        public double TargetAltitude
        {
            get { return _flight != null ? _flight.TargetAltitude : 0.0; }
        }

        public double TargetHeading
        {
            get { return _flight != null ? _flight.TargetHeading : 0.0; }
        }

        public double TargetSpeed
        {
            get { return _flight != null ? _flight.TargetSpeed : 0.0; }
        }

        /// <summary>Ключ строки о том, чем кончилось; <c>null</c> - нечего сказать.</summary>
        public string Outcome { get; private set; }

        /// <summary>Взлёт с места; ключ строки, почему нельзя, или <c>null</c>.</summary>
        public string TakeOff(double altitude, double? heading, double speed)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || !vessel.Landed || vessel.srfSpeed > 5.0)
            {
                return "planeNotLanded";
            }
            List<ModuleEngines> jets = Jets(vessel);
            if (jets.Count == 0)
            {
                return "planeNoJets";
            }
            foreach (ModuleEngines engine in jets)
            {
                if (!engine.EngineIgnited)
                {
                    engine.Activate();
                }
            }
            // Курс до отрыва - полосы, его пилот берёт сам; заданный - после набора безопасной высоты.
            PlaneState state = Read(vessel);
            Begin(vessel, PlaneFlight.TakeOff(altitude, heading ?? state.Heading, speed));
            vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, false);
            Log(string.Format(CultureInfo.InvariantCulture,
                "взлёт: высота {0:0} м, курс {1:0}°, скорость {2:0} м/с; двигателей {3}, масса {4:0.00} т{5}",
                altitude, _flight.TargetHeading, speed, jets.Count, vessel.totalMass, Describe(jets)));
            return null;
        }

        /// <summary>Держать в воздухе или назначить новые цели на ходу; пустое - как сейчас.</summary>
        public string Hold(double? altitude, double? heading, double? speed)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || vessel.LandedOrSplashed)
            {
                return _flight != null ? "planeRollingBusy" : "planeNotFlying";
            }
            if (Jets(vessel).Count == 0)
            {
                return "planeNoJets";
            }
            PlaneState state = Read(vessel);
            double toAltitude = altitude ?? (_flight != null ? _flight.TargetAltitude : state.Altitude);
            double toHeading = heading ?? (_flight != null ? _flight.TargetHeading : state.Heading);
            double toSpeed = speed ?? (_flight != null ? _flight.TargetSpeed : state.Speed);
            if (_flight == null)
            {
                Begin(vessel, PlaneFlight.Hold(toAltitude, toHeading, toSpeed, vessel.ctrlState.mainThrottle));
            }
            else
            {
                _flight.Set(toAltitude, toHeading, toSpeed);
            }
            Log(string.Format(CultureInfo.InvariantCulture, "держать: высота {0:0} м, курс {1:0}°, скорость {2:0} м/с",
                toAltitude, _flight.TargetHeading, toSpeed));
            return null;
        }

        private void Begin(Vessel vessel, PlaneFlight flight)
        {
            _flight = flight;
            _vessel = vessel;
            _torque.Reset();
            _gearUp = false;
            _logAt = _engineAt = double.NegativeInfinity;
            _throttle = vessel.ctrlState.mainThrottle;
            _sas = vessel.ActionGroups[KSPActionGroup.SAS];
            vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            Outcome = null;
            vessel.OnFlyByWire += Drive;
        }

        /// <summary>«Остановить»: на разбеге - газ в ноль и тормоза, в воздухе - отдать управление с тем же газом и SAS.</summary>
        public void Stop()
        {
            Release("planeReleased", "отключён");
        }

        public void Run()
        {
            if (_flight != null && (_vessel == null || _vessel != FlightGlobals.ActiveVessel))
            {
                Release("planeReleased", "брошен");
            }
            else if (_flight != null && _flight.Stage == PlaneStage.Aborted)
            {
                Release("planeAborted", "разбег прекращён: увело с курса полосы");
            }
        }

        private void Release(string outcome, string log)
        {
            if (_flight == null)
            {
                return;
            }
            _flight = null;
            Vessel vessel = _vessel;
            _vessel = null;
            Outcome = outcome;
            Log(log);
            if (vessel == null)
            {
                return;
            }
            vessel.OnFlyByWire -= Drive;
            bool ground = vessel.LandedOrSplashed;
            vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, ground ? _sas : true);
            if (ground)
            {
                vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
            }
            // Без этого после отключения вернулся бы газ, стоявший у игрока до автопилота.
            float throttle = ground ? 0f : _throttle;
            vessel.ctrlState.mainThrottle = throttle;
            if (vessel == FlightGlobals.ActiveVessel)
            {
                FlightInputHandler.state.mainThrottle = throttle;
            }
        }

        private void Drive(FlightCtrlState state)
        {
            if (_flight == null || _vessel == null)
            {
                return;
            }
            PlaneState plane = Read(_vessel);
            bool roll = Manual(state.roll, state.rollTrim), pitch = Manual(state.pitch, state.pitchTrim),
                yaw = Manual(state.yaw, state.yawTrim);
            _flight.Forget(roll, pitch, yaw);
            if (_flight.Stage == PlaneStage.Roll)
            {
                Relight();
            }
            PlaneCommand command = _flight.Step(plane, TimeWarp.fixedDeltaTime);
            if (_flight.Stage == PlaneStage.Aborted)
            {
                state.mainThrottle = 0f;
                return;
            }
            if (!roll)
            {
                state.roll = (float)command.Roll;
            }
            if (!pitch)
            {
                state.pitch = (float)command.Pitch;
            }
            if (!yaw)
            {
                state.yaw = (float)command.Yaw;
            }
            _throttle = (float)command.Throttle;
            state.mainThrottle = _throttle;
            FlightInputHandler.state.mainThrottle = _throttle;
            if (_flight.Stage == PlaneStage.Roll && !Manual(state.wheelSteer, state.wheelSteerTrim))
            {
                // У игры «+» - влево (RoverPilot).
                state.wheelSteer = (float)-command.Steer - state.wheelSteerTrim;
            }
            if (command.GearUp && !_gearUp)
            {
                _gearUp = true;
                _vessel.ActionGroups.SetGroup(KSPActionGroup.Gear, false);
                Log("шасси убрано");
            }
            Write(plane, command);
        }

        /// <summary>
        /// На разбеге раз в секунду включает выключившийся двигатель (2026-12-15: у самолёта автора из двух двигателей горел
        /// один, второй зажёгся только на скорости, и нос уходил с полосы).
        /// </summary>
        private void Relight()
        {
            double time = Planetarium.GetUniversalTime();
            if (time < _engineAt)
            {
                return;
            }
            _engineAt = time + 1.0;
            foreach (ModuleEngines engine in Jets(_vessel))
            {
                if (!engine.EngineIgnited)
                {
                    engine.Activate();
                    Log("двигатель включён снова:" + Describe(new List<ModuleEngines> { engine }));
                }
            }
        }

        private static bool Manual(float input, float trim)
        {
            return Mathf.Abs(input - trim) >= ManualInput;
        }

        /// <summary>
        /// Реактивные двигатели в нынешнем режиме. 2026-12-15: у `turboJet` (Whiplash) два модуля `ModuleEnginesFX`, «Dry» и
        /// «Wet», под `MultiModeEngine`; на самолёте автора с двумя такими считалось «двигателей 4», и включались оба режима
        /// каждого сразу. Берём только тот, что выбран (`runningPrimary`).
        /// </summary>
        private static List<ModuleEngines> Jets(Vessel vessel)
        {
            List<ModuleEngines> engines = vessel.FindPartModulesImplementing<ModuleEngines>();
            engines.RemoveAll(e =>
            {
                if (e.engineType != EngineType.Turbine)
                {
                    return true;
                }
                MultiModeEngine mode = e.part.FindModuleImplementing<MultiModeEngine>();
                return mode != null && e != (mode.runningPrimary ? mode.PrimaryEngine : mode.SecondaryEngine);
            });
            return engines;
        }

        /// <summary>Строка журнала о двигателях: у каждого часть, режим, включён ли, горит ли, тяга и срыв.</summary>
        private static string Describe(List<ModuleEngines> jets)
        {
            var text = new System.Text.StringBuilder();
            foreach (ModuleEngines engine in jets)
            {
                text.Append(string.Format(CultureInfo.InvariantCulture, " [{0} {1}: {2}, тяга {3:0.0} из {4:0.0} кН{5}]",
                    engine.part.partInfo.name, engine.engineID, engine.EngineIgnited ? "включён" : "выключен",
                    engine.finalThrust, engine.maxThrust, engine.flameout ? ", срыв пламени" : string.Empty));
            }
            return text.ToString();
        }

        private PlaneState Read(Vessel vessel)
        {
            Transform reference = vessel.ReferenceTransform;
            Vector3 up = (vessel.CoMD - vessel.mainBody.position).normalized;
            Vector3 north = Vector3.ProjectOnPlane(vessel.mainBody.transform.up, up).normalized;
            Vector3 east = Vector3.Cross(up, north);
            Vector3 nose = reference.up, belly = reference.forward, right = reference.right;
            Vector3 velocity = vessel.srf_velocity;
            double speed = velocity.magnitude;
            Vec3 torque = _torque.Torque(vessel);
            Vector3 inertia = vessel.MOI;
            Vector3 rate = vessel.angularVelocity;
            var state = new PlaneState
            {
                Speed = speed,
                Altitude = vessel.altitude,
                Radar = vessel.radarAltitude,
                Heading = (Degrees(Math.Atan2(Vector3.Dot(nose, east), Vector3.Dot(nose, north))) + 360.0) % 360.0,
                Pitch = Degrees(Math.Asin(Mathf.Clamp(Vector3.Dot(nose, up), -1f, 1f))),
                Bank = Degrees(Math.Atan2(-Vector3.Dot(right, up), -Vector3.Dot(belly, up))),
                RollRate = -rate.y,
                PitchRate = -rate.x,
                YawRate = -rate.z,
                RollAccel = inertia.y > 0f ? torque.Y / inertia.y : 0.0,
                PitchAccel = inertia.x > 0f ? torque.X / inertia.x : 0.0,
                YawAccel = inertia.z > 0f ? torque.Z / inertia.z : 0.0,
                Landed = vessel.Landed,
                Gravity = vessel.graviticAcceleration.magnitude,
            };
            // Стоя на месте скорости нет, и углы от неё - шум.
            if (speed > 1.0)
            {
                state.Climb = Degrees(Math.Asin(Mathf.Clamp(Vector3.Dot(velocity, up) / (float)speed, -1f, 1f)));
                state.Attack = Degrees(Math.Atan2(Vector3.Dot(velocity, belly), Vector3.Dot(velocity, nose)));
                state.Slip = Degrees(Math.Atan2(Vector3.Dot(velocity, right), Vector3.Dot(velocity, nose)));
            }
            Altitude = state.Altitude;
            Heading = state.Heading;
            Speed = state.Speed;
            return state;
        }

        private static double Degrees(double radians)
        {
            return radians * 180.0 / Math.PI;
        }

        private void Write(PlaneState s, PlaneCommand c)
        {
            double time = Planetarium.GetUniversalTime();
            if (!DebugMode.On || time < _logAt)
            {
                return;
            }
            _logAt = time + 1.0;
            Log(string.Format(CultureInfo.InvariantCulture,
                "{0}: v {1:0.0} h {2:0} над землёй {3:0}, наклон {4:0.0} (нужен {5:0.0}), атака {6:0.0}, скольжение {7:0.0}, "
                + "тангаж {8:0.0}, крен {9:0.0} (нужен {10:0.0}), курс {11:0.0}; вращение {12:0.00} {13:0.00} {14:0.00}, "
                + "по силам {15:0.00} {16:0.00} {17:0.00}; рули {18:0.00} {19:0.00} {20:0.00}, газ {21:0.00}, колесо {22:0.00}; двигатели{23}",
                _flight.Stage, s.Speed, s.Altitude, s.Radar, s.Climb, _flight.WantClimb, s.Attack, s.Slip, s.Pitch, s.Bank,
                _flight.WantBank, s.Heading, s.RollRate, s.PitchRate, s.YawRate, s.RollAccel, s.PitchAccel, s.YawAccel,
                c.Roll, c.Pitch, c.Yaw, c.Throttle, c.Steer, Describe(Jets(_vessel))));
        }

        private static void Log(string message)
        {
            Debug.Log(Tag + ": " + message);
        }
    }
}
