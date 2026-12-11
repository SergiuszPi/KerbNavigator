using System;
using System.Collections.Generic;
using Expansions.Serenity;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>Лопасть и то, что в ней было до нас.</summary>
    internal sealed class HeliBlade
    {
        public ModuleControlSurface Surface;
        public float Angle;
        public bool Deploy, IgnorePitch, IgnoreRoll, IgnoreYaw;
    }

    /// <summary>
    /// Винт вертолёта в игре (2026-12-11): ротор Breaking Ground и лопасти на нём. Общее для пробы
    /// (<see cref="HeliProbe"/>) и автопилота (<see cref="HeliPilot"/>).
    /// </summary>
    internal sealed class HeliRotor
    {
        public ModuleRoboticServoRotor Module { get; private set; }

        public RotorRole Role { get; private set; }

        public RotorGeometry Geometry { get; private set; }

        public List<HeliBlade> Blades { get; } = new List<HeliBlade>();

        /// <summary>Все роторы аппарата; оси - местные: <paramref name="x"/>, вверх <paramref name="up"/>, <paramref name="z"/>.</summary>
        public static List<HeliRotor> Read(Vessel vessel, Vector3 x, Vector3 up, Vector3 z)
        {
            var rotors = new List<HeliRotor>();
            foreach (ModuleRoboticServoRotor module in vessel.FindPartModulesImplementing<ModuleRoboticServoRotor>())
            {
                var rotor = new HeliRotor { Module = module };
                rotor.AddBlades(module.part);
                Vector3 axis = rotor.Axis();
                Vector3 offset = module.part.transform.position - (Vector3)vessel.CurrentCoM;
                rotor.Geometry = new RotorGeometry
                {
                    Axis = new Vec3(Vector3.Dot(axis, x), Vector3.Dot(axis, up), Vector3.Dot(axis, z)),
                    Offset = new Vec3(Vector3.Dot(offset, x), Vector3.Dot(offset, up), Vector3.Dot(offset, z)),
                    Blades = rotor.Blades.Count,
                };
                rotor.Role = HeliLayout.Role(rotor.Geometry);
                rotors.Add(rotor);
            }
            return rotors;
        }

        public static HeliScheme Scheme(List<HeliRotor> rotors)
        {
            var shapes = new List<RotorGeometry>();
            foreach (HeliRotor rotor in rotors)
            {
                shapes.Add(rotor.Geometry);
            }
            return HeliLayout.Scheme(shapes);
        }

        public Vector3 Axis()
        {
            Transform servo = Module.part.FindModelTransform(Module.servoTransformName) ?? Module.part.transform;
            return servo.TransformDirection(Module.GetMainAxis()).normalized;
        }

        /// <summary>
        /// Обороты винта, об/мин, по лопастям: угловая скорость первой относительно ротора, на его ось.
        /// Поле <c>currentRPM</c> брать нельзя: это надпись меню детали, его пишет только <c>UpdatePAWUI</c>, и у ротора с
        /// неоткрытым меню там ноль. 2026-12-11 из-за этого проба отвечала «Сначала раскрутите винты» соосному
        /// вертолёту, у которого оба крутились на 460.
        /// </summary>
        public double Spin()
        {
            foreach (HeliBlade blade in Blades)
            {
                if (blade.Surface == null || blade.Surface.part == null)
                {
                    continue;
                }
                Part part = blade.Surface.part;
                if (part.rb != null && Module.part.rb != null)
                {
                    return Vector3.Dot(part.rb.angularVelocity - Module.part.rb.angularVelocity, Axis()) * 60.0 / (2.0 * Math.PI);
                }
            }
            return 0.0;
        }

        /// <summary>Мотор включён, момент не нулевой и винт крутится: с выключенным винт ещё долго вращается по инерции.</summary>
        public bool Powered(double floor)
        {
            return Module.servoMotorIsEngaged && Module.servoMotorLimit > 0f && Math.Abs(Spin()) >= floor;
        }

        /// <summary>Раскрыть все лопасти винта на угол, в их пределах.</summary>
        public void Turn(double angle)
        {
            foreach (HeliBlade blade in Blades)
            {
                if (blade.Surface != null)
                {
                    Vector2 limits = blade.Surface.deployAngleLimits;
                    blade.Surface.deploy = true;
                    blade.Surface.deployAngle = Mathf.Clamp((float)angle, limits.x, limits.y);
                }
            }
        }

        /// <summary>Вернуть лопасти, как были.</summary>
        public void Restore()
        {
            foreach (HeliBlade blade in Blades)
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

        private void AddBlades(Part part)
        {
            foreach (Part child in part.children)
            {
                foreach (ModuleControlSurface surface in child.FindModulesImplementing<ModuleControlSurface>())
                {
                    Blades.Add(new HeliBlade
                    {
                        Surface = surface,
                        Angle = surface.deployAngle,
                        Deploy = surface.deploy,
                        IgnorePitch = surface.ignorePitch,
                        IgnoreRoll = surface.ignoreRoll,
                        IgnoreYaw = surface.ignoreYaw,
                    });
                }
                AddBlades(child);
            }
        }
    }
}
