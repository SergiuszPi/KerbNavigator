using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Expansions.Serenity;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Проба вертолёта (2026-12-11), только при отладке: первый шаг к автопилоту. Стоя на земле меняет углы
    /// лопастей и даёт команды рулей, а в журнал пишет силы, которые игра сама посчитала на лопастях
    /// (<c>ModuleLiftingSurface.liftForce</c>, <c>dragForce</c>), и моменты вокруг центра масс. Нужно узнать, слушаются
    /// ли лопасти кода и с какой задержкой, какой знак угла поднимает, что делают лопасти вращающегося винта с
    /// командами рулей и что делает хвостовой. Всё изменённое на деталях возвращается.
    /// </summary>
    internal sealed class HeliProbe
    {
        private const string Tag = "[KerbNavigator] проба вертолёта";

        /// <summary>Как часто писать строку, с.</summary>
        private const double LogEvery = 0.25;

        /// <summary>Несущий винт медленнее этого, об/мин, - не раскручен.</summary>
        private const float SpinFloor = 50f;

        /// <summary>Поднялся выше или быстрее этого - прервать.</summary>
        private const double LiftOffHeight = 0.5;
        private const double LiftOffSpeed = 0.7;

        private sealed class Blade
        {
            public ModuleControlSurface Surface;
            public float Angle;
            public bool Deploy, IgnorePitch, IgnoreRoll, IgnoreYaw;
        }

        private sealed class Rotor
        {
            public ModuleRoboticServoRotor Module;
            public RotorRole Role;
            public RotorGeometry Geometry;
            public readonly List<Blade> Blades = new List<Blade>();

            // Суммы за окно строки журнала.
            public double Up, Side, MomentX, MomentY, MomentZ;
        }

        private readonly List<Rotor> _rotors = new List<Rotor>();
        private Vessel _vessel;
        private HeliProbeScript _script;
        private HeliProbeCommand _command;
        private Vector3 _up, _x, _z;
        private bool _sas;
        private double _startHeight;
        private double _from;
        private double _logAt;
        private int _samples;

        public bool Running
        {
            get { return _script != null; }
        }

        /// <summary>Ключ строки о том, чем кончилось, или почему не началось; <c>null</c> - нечего сказать.</summary>
        public string Outcome { get; private set; }

        public void Start()
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || !vessel.LandedOrSplashed)
            {
                Outcome = "heliProbeNotLanded";
                return;
            }
            Axes(vessel);
            _rotors.Clear();
            foreach (ModuleRoboticServoRotor module in vessel.FindPartModulesImplementing<ModuleRoboticServoRotor>())
            {
                _rotors.Add(Read(vessel, module));
            }
            var shapes = new List<RotorGeometry>();
            bool side = false, lift = false, spinning = true;
            foreach (Rotor rotor in _rotors)
            {
                shapes.Add(rotor.Geometry);
                side |= rotor.Role == RotorRole.Tail || rotor.Role == RotorRole.Pusher;
                if (rotor.Role == RotorRole.Lift)
                {
                    lift = true;
                    spinning &= Math.Abs(Spin(rotor)) >= SpinFloor;
                }
            }
            Log(string.Format(CultureInfo.InvariantCulture, "на {0}, схема {1}, масса {2:0.000} т, вес {3:0.00} кН, гироскопы {4}",
                vessel.mainBody.bodyName, HeliLayout.Scheme(shapes), vessel.totalMass, Weight(vessel), Wheels(vessel)));
            foreach (Rotor rotor in _rotors)
            {
                Describe(vessel, rotor);
            }
            if (!lift)
            {
                Outcome = "heliProbeNoRotors";
                return;
            }
            if (!spinning)
            {
                Outcome = "heliProbeNoSpin";
                return;
            }

            _vessel = vessel;
            _startHeight = vessel.altitude;
            _sas = vessel.ActionGroups[KSPActionGroup.SAS];
            vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            _script = new HeliProbeScript(side);
            _command = new HeliProbeCommand();
            _from = _logAt = Planetarium.GetUniversalTime();
            _samples = 0;
            vessel.OnFlyByWire += Drive;
            Outcome = null;
        }

        /// <summary>Остановить по кнопке, взлёту или смене аппарата.</summary>
        public void Stop(string outcome)
        {
            if (_script == null)
            {
                return;
            }
            _script = null;
            _vessel.OnFlyByWire -= Drive;
            _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, _sas);
            foreach (Rotor rotor in _rotors)
            {
                foreach (Blade blade in rotor.Blades)
                {
                    if (blade.Surface != null)
                    {
                        blade.Surface.deployAngle = blade.Angle;
                        blade.Surface.deploy = blade.Deploy;
                        blade.Surface.ignorePitch = blade.IgnorePitch;
                        blade.Surface.ignoreRoll = blade.IgnoreRoll;
                        blade.Surface.ignoreYaw = blade.IgnoreYaw;
                    }
                }
            }
            _vessel = null;
            Outcome = outcome;
            Log("конец: " + outcome);
        }

        /// <summary>Каждый кадр: активным стал другой аппарат или этот пропал - прервать.</summary>
        public void Run()
        {
            if (_script != null && (_vessel == null || _vessel != FlightGlobals.ActiveVessel || _vessel.packed))
            {
                Stop("heliProbeAborted");
            }
        }

        /// <summary>Шаг физики: сложить силы прошлого шага, выставить следующий.</summary>
        private void Drive(FlightCtrlState state)
        {
            if (_script == null)
            {
                return;
            }
            double now = Planetarium.GetUniversalTime();
            if (_vessel.altitude - _startHeight > LiftOffHeight || _vessel.verticalSpeed > LiftOffSpeed)
            {
                Stop("heliProbeAborted");
                return;
            }
            Axes(_vessel);
            double lift = Measure();

            HeliProbeStage stage = _command.Stage;
            _command = _script.Next(now - _from, lift / Weight(_vessel));
            if (now - _logAt >= LogEvery || _command.Stage != stage)
            {
                Report(now - _from, stage);
                _logAt = now;
            }
            if (_command.Stage == HeliProbeStage.Done)
            {
                Stop("heliProbeDone");
                return;
            }
            Apply();
            state.pitch = (float)_command.Pitch;
            state.roll = (float)_command.Roll;
            state.yaw = (float)_command.Yaw;
        }

        private void Apply()
        {
            bool channels = _command.Stage == HeliProbeStage.StickBlades;
            foreach (Rotor rotor in _rotors)
            {
                double angle = rotor.Role == RotorRole.Lift ? _command.LiftAngle : _command.SideAngle;
                foreach (Blade blade in rotor.Blades)
                {
                    if (blade.Surface == null)
                    {
                        continue;
                    }
                    Vector2 limits = blade.Surface.deployAngleLimits;
                    blade.Surface.deploy = true;
                    blade.Surface.deployAngle = Mathf.Clamp((float)angle, limits.x, limits.y);
                    blade.Surface.ignorePitch = !channels && blade.IgnorePitch;
                    blade.Surface.ignoreRoll = !channels && blade.IgnoreRoll;
                    blade.Surface.ignoreYaw = !channels && blade.IgnoreYaw;
                }
            }
        }

        /// <summary>Силы лопастей за шаг, кН и кН·м, в суммы винтов; возвращает вертикальную силу несущих.</summary>
        private double Measure()
        {
            Vector3 com = _vessel.CurrentCoM;
            double lift = 0.0;
            foreach (Rotor rotor in _rotors)
            {
                Vector3 axis = AxisOf(rotor.Module);
                foreach (Blade blade in rotor.Blades)
                {
                    if (blade.Surface == null || blade.Surface.part == null)
                    {
                        continue;
                    }
                    Vector3 force = blade.Surface.liftForce + blade.Surface.dragForce;
                    Vector3 moment = Vector3.Cross(blade.Surface.part.transform.position - com, force);
                    double up = Vector3.Dot(force, _up);
                    rotor.Up += up;
                    rotor.Side += Vector3.Dot(force, axis);
                    rotor.MomentX += Vector3.Dot(moment, _x);
                    rotor.MomentY += Vector3.Dot(moment, _up);
                    rotor.MomentZ += Vector3.Dot(moment, _z);
                    if (rotor.Role == RotorRole.Lift)
                    {
                        lift += up;
                    }
                }
            }
            _samples++;
            return lift;
        }

        private void Report(double time, HeliProbeStage stage)
        {
            if (_samples == 0)
            {
                return;
            }
            Vector3 omega = _vessel.angularVelocity;
            var line = new StringBuilder();
            line.AppendFormat(CultureInfo.InvariantCulture,
                "t={0:0.00} {1} угол несущих {2:0.0}, боковых {3:0.0}, рули т{4:0} к{5:0} р{6:0}; вращение {7:0.000} {8:0.000} {9:0.000}, высота {10:0.00}",
                time, stage, _command.LiftAngle, _command.SideAngle, _command.Pitch, _command.Roll, _command.Yaw,
                omega.x, omega.y, omega.z, _vessel.altitude - _startHeight);
            double weight = Weight(_vessel);
            double total = 0.0;
            for (int i = 0; i < _rotors.Count; i++)
            {
                Rotor rotor = _rotors[i];
                double actual = 0.0;
                foreach (Blade blade in rotor.Blades)
                {
                    if (blade.Surface != null)
                    {
                        actual = blade.Surface.currentDeployAngle;
                        break;
                    }
                }
                line.AppendFormat(CultureInfo.InvariantCulture,
                    " | {0} {1:0} об/мин, лопасть {2:0.0}: вверх {3:0.00}, по оси {4:0.00}, моменты {5:0.00} {6:0.00} {7:0.00}",
                    i + 1, Spin(rotor), actual, rotor.Up / _samples, rotor.Side / _samples,
                    rotor.MomentX / _samples, rotor.MomentY / _samples, rotor.MomentZ / _samples);
                if (rotor.Role == RotorRole.Lift)
                {
                    total += rotor.Up / _samples;
                }
                rotor.Up = rotor.Side = rotor.MomentX = rotor.MomentY = rotor.MomentZ = 0.0;
            }
            line.AppendFormat(CultureInfo.InvariantCulture, " | несущие {0:0.00} веса", total / weight);
            _samples = 0;
            Log(line.ToString());
        }

        private Rotor Read(Vessel vessel, ModuleRoboticServoRotor module)
        {
            var rotor = new Rotor { Module = module };
            AddBlades(rotor, module.part);
            Vector3 offset = module.part.transform.position - (Vector3)vessel.CurrentCoM;
            rotor.Geometry = new RotorGeometry
            {
                Axis = Level(AxisOf(module)),
                Offset = Level(offset),
                Blades = rotor.Blades.Count,
            };
            rotor.Role = HeliLayout.Role(rotor.Geometry);
            return rotor;
        }

        private static void AddBlades(Rotor rotor, Part part)
        {
            foreach (Part child in part.children)
            {
                foreach (ModuleControlSurface surface in child.FindModulesImplementing<ModuleControlSurface>())
                {
                    rotor.Blades.Add(new Blade
                    {
                        Surface = surface,
                        Angle = surface.deployAngle,
                        Deploy = surface.deploy,
                        IgnorePitch = surface.ignorePitch,
                        IgnoreRoll = surface.ignoreRoll,
                        IgnoreYaw = surface.ignoreYaw,
                    });
                }
                AddBlades(rotor, child);
            }
        }

        private static void Describe(Vessel vessel, Rotor rotor)
        {
            ModuleRoboticServoRotor module = rotor.Module;
            string blades = "нет";
            if (rotor.Blades.Count > 0)
            {
                Blade blade = rotor.Blades[0];
                Part part = blade.Surface.part;
                blades = string.Format(CultureInfo.InvariantCulture,
                    "{0} × {1}, угол {2:0.0} (пределы {3:0}..{4:0}), раскрыты {5}, каналы т{6} к{7} р{8}",
                    rotor.Blades.Count, part.partInfo.name, blade.Angle, blade.Surface.deployAngleLimits.x, blade.Surface.deployAngleLimits.y,
                    blade.Deploy, !blade.IgnorePitch, !blade.IgnoreRoll, !blade.IgnoreYaw);
            }
            Log(string.Format(CultureInfo.InvariantCulture,
                "ротор {0}: {1}, ось {2:0.00} {3:0.00} {4:0.00}, место {5:0.00} {6:0.00} {7:0.00} м, {8:0} об/мин (предел {9:0}), момент {10:0}%, лопасти {11}",
                module.part.partInfo.name, rotor.Role, rotor.Geometry.Axis.X, rotor.Geometry.Axis.Y, rotor.Geometry.Axis.Z,
                rotor.Geometry.Offset.X, rotor.Geometry.Offset.Y, rotor.Geometry.Offset.Z,
                Spin(rotor), module.rpmLimit, module.servoMotorLimit, blades));
        }

        /// <summary>
        /// Обороты винта, об/мин, по лопастям: угловая скорость первой относительно ротора, на его ось.
        /// Поле <c>currentRPM</c> брать нельзя: это надпись меню детали, его пишет только <c>UpdatePAWUI</c>, и у ротора с
        /// неоткрытым меню там ноль. 2026-12-11 из-за этого проба отвечала «Сначала раскрутите винты» соосному
        /// вертолёту, у которого оба крутились на 460.
        /// </summary>
        private static double Spin(Rotor rotor)
        {
            foreach (Blade blade in rotor.Blades)
            {
                if (blade.Surface == null || blade.Surface.part == null)
                {
                    continue;
                }
                Part part = blade.Surface.part;
                if (part.rb != null && rotor.Module.part.rb != null)
                {
                    return Vector3.Dot(part.rb.angularVelocity - rotor.Module.part.rb.angularVelocity, AxisOf(rotor.Module)) * 60.0 / (2.0 * Math.PI);
                }
            }
            return 0.0;
        }

        private static Vector3 AxisOf(ModuleRoboticServoRotor module)
        {
            Transform servo = module.part.FindModelTransform(module.servoTransformName) ?? module.part.transform;
            return servo.TransformDirection(module.GetMainAxis()).normalized;
        }

        private void Axes(Vessel vessel)
        {
            _up = ((Vector3)(vessel.CoMD - vessel.mainBody.position)).normalized;
            _x = Vector3.ProjectOnPlane(vessel.ReferenceTransform.right, _up).normalized;
            _z = Vector3.Cross(_x, _up);
        }

        private Vec3 Level(Vector3 v)
        {
            return new Vec3(Vector3.Dot(v, _x), Vector3.Dot(v, _up), Vector3.Dot(v, _z));
        }

        private static double Weight(Vessel vessel)
        {
            return vessel.totalMass * vessel.graviticAcceleration.magnitude;
        }

        private static string Wheels(Vessel vessel)
        {
            float pitch = 0f, roll = 0f, yaw = 0f;
            foreach (ModuleReactionWheel wheel in vessel.FindPartModulesImplementing<ModuleReactionWheel>())
            {
                pitch += wheel.PitchTorque;
                roll += wheel.RollTorque;
                yaw += wheel.YawTorque;
            }
            return string.Format(CultureInfo.InvariantCulture, "т{0:0.#} к{1:0.#} р{2:0.#} кН·м", pitch, roll, yaw);
        }

        private static void Log(string text)
        {
            Debug.Log(Tag + ": " + text);
        }
    }
}
