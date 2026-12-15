using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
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
        private const double SpinFloor = 50.0;

        /// <summary>Поднялся выше или быстрее этого - прервать.</summary>
        /// <summary>2026-12-15: 0,5 м обрывало пробу, когда вертолёт на стойках наклонялся (середина поднималась на 0,3 м); взлёт - выше 0,8 м.</summary>
        private const double LiftOffHeight = 0.8;
        private const double LiftOffSpeed = 0.7, LiftOffRise = 0.1;

        /// <summary>Суммы сил и моментов винта за окно строки журнала.</summary>
        private sealed class Sums
        {
            public double Up, Side, MomentX, MomentY, MomentZ;
        }

        private List<HeliRotor> _rotors = new List<HeliRotor>();
        private readonly List<Sums> _sums = new List<Sums>();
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
            _rotors = HeliRotor.Read(vessel, _x, _up, _z);
            _sums.Clear();
            bool side = false, lift = false, powered = true;
            foreach (HeliRotor rotor in _rotors)
            {
                _sums.Add(new Sums());
                side |= rotor.Role == RotorRole.Tail || rotor.Role == RotorRole.Pusher;
                if (rotor.Role == RotorRole.Lift)
                {
                    lift = true;
                    powered &= rotor.Powered(SpinFloor);
                }
            }
            Log(string.Format(CultureInfo.InvariantCulture, "на {0}, схема {1}, масса {2:0.000} т, вес {3:0.00} кН, гироскопы {4}",
                vessel.mainBody.bodyName, HeliRotor.Scheme(_rotors), vessel.totalMass, Weight(vessel), Wheels(vessel)));
            foreach (HeliRotor rotor in _rotors)
            {
                Describe(rotor);
            }
            if (!lift)
            {
                Outcome = "heliProbeNoRotors";
                return;
            }
            if (!powered)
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
            if (_vessel != null)
            {
                _vessel.OnFlyByWire -= Drive;
                _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, _sas);
            }
            foreach (HeliRotor rotor in _rotors)
            {
                rotor.Restore();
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
            double rise = _vessel.altitude - _startHeight;
            // 2026-12-15: скорость одна, без высоты, обрывала пробу на первом шаге: на земле при высоте 0,03 м она показывала
            // 0,75-0,79 м/с и медленно спадала, то есть вертолёт не двигался. Взлёт - это высота; скорость считается с 0,1 м.
            if (rise > LiftOffHeight || (rise > LiftOffRise && _vessel.verticalSpeed > LiftOffSpeed))
            {
                // Числа - потому что без них 2026-12-11 обрывы пробы пришлось угадывать.
                Log(string.Format(CultureInfo.InvariantCulture, "оторвался: высота {0:0.00} м, скорость вверх {1:0.00} м/с",
                    _vessel.altitude - _startHeight, _vessel.verticalSpeed));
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
            foreach (HeliRotor rotor in _rotors)
            {
                rotor.Turn(rotor.Role == RotorRole.Lift ? _command.LiftAngle : _command.SideAngle);
                foreach (HeliBlade blade in rotor.Blades)
                {
                    if (blade.Surface != null)
                    {
                        blade.Surface.ignorePitch = !channels && blade.IgnorePitch;
                        blade.Surface.ignoreRoll = !channels && blade.IgnoreRoll;
                        blade.Surface.ignoreYaw = !channels && blade.IgnoreYaw;
                    }
                }
            }
        }

        /// <summary>Силы лопастей за шаг, кН и кН·м, в суммы винтов; возвращает вертикальную силу несущих.</summary>
        private double Measure()
        {
            Vector3 com = _vessel.CurrentCoM;
            double lift = 0.0;
            for (int i = 0; i < _rotors.Count; i++)
            {
                HeliRotor rotor = _rotors[i];
                if (rotor.Module == null)
                {
                    continue;
                }
                Sums sums = _sums[i];
                Vector3 axis = rotor.Axis();
                foreach (HeliBlade blade in rotor.Blades)
                {
                    if (blade.Surface == null || blade.Surface.part == null)
                    {
                        continue;
                    }
                    Vector3 force = blade.Surface.liftForce + blade.Surface.dragForce;
                    Vector3 moment = Vector3.Cross(blade.Surface.part.transform.position - com, force);
                    double up = Vector3.Dot(force, _up);
                    sums.Up += up;
                    sums.Side += Vector3.Dot(force, axis);
                    sums.MomentX += Vector3.Dot(moment, _x);
                    sums.MomentY += Vector3.Dot(moment, _up);
                    sums.MomentZ += Vector3.Dot(moment, _z);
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
            double total = 0.0;
            for (int i = 0; i < _rotors.Count; i++)
            {
                HeliRotor rotor = _rotors[i];
                Sums sums = _sums[i];
                double actual = 0.0;
                foreach (HeliBlade blade in rotor.Blades)
                {
                    if (blade.Surface != null)
                    {
                        actual = blade.Surface.currentDeployAngle;
                        break;
                    }
                }
                line.AppendFormat(CultureInfo.InvariantCulture,
                    " | {0} {1:0} об/мин, лопасть {2:0.0}: вверх {3:0.00}, по оси {4:0.00}, моменты {5:0.00} {6:0.00} {7:0.00}",
                    i + 1, rotor.Module == null ? 0.0 : rotor.Spin(), actual, sums.Up / _samples, sums.Side / _samples,
                    sums.MomentX / _samples, sums.MomentY / _samples, sums.MomentZ / _samples);
                if (rotor.Role == RotorRole.Lift)
                {
                    total += sums.Up / _samples;
                }
                sums.Up = sums.Side = sums.MomentX = sums.MomentY = sums.MomentZ = 0.0;
            }
            line.AppendFormat(CultureInfo.InvariantCulture, " | несущие {0:0.00} веса", total / Weight(_vessel));
            _samples = 0;
            Log(line.ToString());
        }

        private static void Describe(HeliRotor rotor)
        {
            string blades = "нет";
            if (rotor.Blades.Count > 0)
            {
                HeliBlade blade = rotor.Blades[0];
                blades = string.Format(CultureInfo.InvariantCulture,
                    "{0} × {1}, угол {2:0.0} (пределы {3:0}..{4:0}), раскрыты {5}, каналы т{6} к{7} р{8}",
                    rotor.Blades.Count, blade.Surface.part.partInfo.name, blade.Angle, blade.Surface.deployAngleLimits.x,
                    blade.Surface.deployAngleLimits.y, blade.Deploy, !blade.IgnorePitch, !blade.IgnoreRoll, !blade.IgnoreYaw);
            }
            Log(string.Format(CultureInfo.InvariantCulture,
                "ротор {0}: {1}, ось {2:0.00} {3:0.00} {4:0.00}, место {5:0.00} {6:0.00} {7:0.00} м, {8:0} об/мин (предел {9:0}), момент {10:0}%, лопасти {11}",
                rotor.Module.part.partInfo.name, rotor.Role, rotor.Geometry.Axis.X, rotor.Geometry.Axis.Y, rotor.Geometry.Axis.Z,
                rotor.Geometry.Offset.X, rotor.Geometry.Offset.Y, rotor.Geometry.Offset.Z,
                rotor.Spin(), rotor.Module.rpmLimit, rotor.Module.servoMotorLimit, blades));
        }

        private void Axes(Vessel vessel)
        {
            _up = ((Vector3)(vessel.CoMD - vessel.mainBody.position)).normalized;
            _x = Vector3.ProjectOnPlane(vessel.ReferenceTransform.right, _up).normalized;
            _z = Vector3.Cross(_x, _up);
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
