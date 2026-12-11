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
    /// Мост автопилота вертолёта (<see cref="HeliFlight"/>) к игре (2026-12-11): с лопастей - силы и обороты, на них -
    /// угол раскрытия; ось винтов держат гироскопы через <see cref="AttitudeHold"/>. Пока только соосная схема: у
    /// хвостового винта углом никто не управляет. Всё ведётся из <c>Vessel.OnFlyByWire</c>.
    /// </summary>
    internal sealed class HeliPilot
    {
        private const string Tag = "[KerbNavigator] вертолёт";

        /// <summary>Несущий винт медленнее этого, об/мин, - не раскручен.</summary>
        private const double SpinFloor = 50.0;

        private readonly AttitudeHold _hold = new AttitudeHold();
        private readonly List<HeliRotor> _lifts = new List<HeliRotor>();
        private Vessel _vessel;
        private HeliFlight _flight;
        private HeliRotorState[] _states;

        // Всё направленное - в осях тела: за полёт тело повернётся.
        private Vector3 _nose, _belly, _x, _z;
        private double _latitude, _longitude, _altitude;
        private bool _sas, _holding;
        private double _logAt;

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
            if (HeliRotor.Scheme(rotors) != HeliScheme.Coaxial)
            {
                return "heliOnlyCoaxial";
            }
            if (!_lifts.TrueForAll(r => r.Powered(SpinFloor)))
            {
                return "heliProbeNoSpin";
            }
            float torque = 0f;
            foreach (ModuleReactionWheel wheel in vessel.FindPartModulesImplementing<ModuleReactionWheel>())
            {
                torque += wheel.PitchTorque;
            }
            if (torque <= 0f)
            {
                return "heliNoWheels";
            }

            // Ось винтов - то, что даёт тягу: её и держать вертикально, а нос и низ - такими, при каких она вертикальна.
            Vector3 axis = AxisOf(_lifts, up);
            Quaternion level = Quaternion.FromToRotation(axis, up);
            Transform body = vessel.mainBody.bodyTransform;
            _nose = body.InverseTransformDirection(level * vessel.ReferenceTransform.up);
            _belly = body.InverseTransformDirection(level * vessel.ReferenceTransform.forward);
            _x = body.InverseTransformDirection(x);
            _z = body.InverseTransformDirection(z);
            Vector3d com = vessel.CoMD;
            _latitude = vessel.mainBody.GetLatitude(com);
            _longitude = vessel.mainBody.GetLongitude(com);
            _altitude = vessel.altitude;

            _vessel = vessel;
            _states = new HeliRotorState[_lifts.Count];
            _flight = new HeliFlight(_lifts.Count, height);
            TargetHeight = height;
            Stage = _flight.Stage;
            Height = Drift = Lift = 0.0;
            _sas = vessel.ActionGroups[KSPActionGroup.SAS];
            vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            _hold.Reset();
            _holding = false;
            _logAt = double.NegativeInfinity;
            Outcome = null;
            vessel.OnFlyByWire += Drive;
            Log(string.Format(CultureInfo.InvariantCulture, "взлёт на {0:0} м, на {1}, винтов {2}, вес {3:0.00} кН",
                height, vessel.mainBody.bodyName, _lifts.Count, vessel.totalMass * vessel.graviticAcceleration.magnitude));
            return null;
        }

        /// <summary>«Сесть»: из воздуха - снижаться на место старта, с земли - просто закончить.</summary>
        public void Land()
        {
            if (_flight != null)
            {
                _flight.Land();
                Log("садимся");
            }
        }

        /// <summary>Каждый кадр: активным стал другой аппарат или этот пропал - бросить.</summary>
        public void Run()
        {
            if (_flight != null && (_vessel == null || _vessel != FlightGlobals.ActiveVessel))
            {
                Abandon();
            }
        }

        /// <summary>
        /// Бросить управление не по своей воле: смена аппарата или сцены. В воздухе лопасти остаются под углом
        /// висения, а SAS включается: вернуть сохранённый угол значило бы уронить.
        /// </summary>
        public void Abandon()
        {
            if (_flight == null)
            {
                return;
            }
            bool flying = _vessel != null && !_vessel.LandedOrSplashed;
            Detach(!flying, flying || _sas);
            Outcome = "heliAborted";
            Log("брошен" + (flying ? " в воздухе" : string.Empty));
        }

        private void Detach(bool restore, bool sas)
        {
            _flight = null;
            if (_vessel != null)
            {
                _vessel.OnFlyByWire -= Drive;
                _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, sas);
            }
            if (restore)
            {
                foreach (HeliRotor rotor in _lifts)
                {
                    rotor.Restore();
                }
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
                _states[i] = new HeliRotorState { Lift = lift, Rpm = Math.Abs(rotor.Spin()) };
            }

            Height = _vessel.altitude - _altitude;
            Drift = Vector3.ProjectOnPlane(away, up).magnitude;
            Lift = weight > 0.0 ? force / weight : 0.0;
            var now = new HeliState
            {
                Height = Height,
                VerticalSpeed = _vessel.verticalSpeed,
                Weight = weight,
                TiltCos = Vector3.Dot(AxisOf(_lifts, up), up),
                Landed = _vessel.LandedOrSplashed,
                X = Vector3.Dot(away, x),
                Z = Vector3.Dot(away, z),
                VelocityX = Vector3.Dot(velocity, x),
                VelocityZ = Vector3.Dot(velocity, z),
            };
            HeliOutput output = _flight.Step(TimeWarp.fixedDeltaTime, now, _states);

            bool changed = _flight.Stage != Stage;
            Stage = _flight.Stage;
            double time = Planetarium.GetUniversalTime();
            if (changed || time - _logAt >= (DebugMode.On ? 0.5 : 5.0))
            {
                _logAt = time;
                Report(now, output, x, z, up);
            }
            if (Stage == HeliStage.Done || Stage == HeliStage.Failed)
            {
                Outcome = Stage == HeliStage.Done ? "heliLanded" : "heliNoResponse";
                Log("конец: " + Outcome);
                Detach(true, _sas);
                return;
            }

            for (int i = 0; i < _lifts.Count; i++)
            {
                _lifts[i].Turn(_flight.Angle(i));
            }

            // На земле гироскопы молчат: опоры держат сами, а выравнивание на склоне качало бы аппарат.
            if (_vessel.LandedOrSplashed || Stage == HeliStage.Settle)
            {
                _holding = false;
                return;
            }
            if (!_holding)
            {
                _hold.Reset();
                _holding = true;
            }
            Vector3 wanted = (up + x * (float)output.TiltX + z * (float)output.TiltZ).normalized;
            Quaternion lean = Quaternion.FromToRotation(up, wanted);
            _hold.Drive(_vessel, V(lean * body.bodyTransform.TransformDirection(_nose)),
                V(lean * body.bodyTransform.TransformDirection(_belly)), state);
        }

        private void Report(HeliState now, HeliOutput output, Vector3 x, Vector3 z, Vector3 up)
        {
            string rotors = string.Empty;
            for (int i = 0; i < _lifts.Count; i++)
            {
                rotors += string.Format(CultureInfo.InvariantCulture, " | {0}: {1:0} об/мин, угол {2:0.00}, тяга {3:0.00} кН",
                    i + 1, _states[i].Rpm, _flight.Angle(i), _states[i].Lift);
            }
            Vector3 axis = AxisOf(_lifts, up);
            Log(string.Format(CultureInfo.InvariantCulture,
                "{0}: высота {1:0.00} м из {2:0}, скорость {3:0.00} → {4:0.00} м/с, тяга {5:0.00}, просим {6:0.00} веса; "
                + "снос {7:0.00} {8:0.00} м, {9:0.00} {10:0.00} м/с, ось {11:0.0} {12:0.0}°, просим {13:0.0} {14:0.0}°{15}{16}",
                Stage, now.Height, TargetHeight, now.VerticalSpeed, output.WantedSpeed, Lift, output.WantedLift,
                now.X, now.Z, now.VelocityX, now.VelocityZ,
                Math.Asin(Mathf.Clamp(Vector3.Dot(axis, x), -1f, 1f)) * 180.0 / Math.PI,
                Math.Asin(Mathf.Clamp(Vector3.Dot(axis, z), -1f, 1f)) * 180.0 / Math.PI,
                Math.Atan(output.TiltX) * 180.0 / Math.PI, Math.Atan(output.TiltZ) * 180.0 / Math.PI,
                now.Landed ? ", на земле" : string.Empty, rotors));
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
