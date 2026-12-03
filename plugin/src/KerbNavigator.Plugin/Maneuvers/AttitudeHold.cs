using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Мост регулятора ориентации (<see cref="AttitudeRegulator"/>) к игре: оси
    /// аппарата, скорость вращения, момент и инерция - ему, доли момента - в
    /// <c>FlightCtrlState</c>. Зовётся из <c>Vessel.OnFlyByWire</c>, как и у других автопилотов:
    /// это последний шаг цепочки ввода, SAS при этом выключен.
    /// </summary>
    internal sealed class AttitudeHold
    {
        /// <summary>Пилот отклонил ось дальше этого от триммера - ось его, как у других автопилотов.</summary>
        private const float ManualInput = 0.1f;

        private readonly AttitudeRegulator _regulator = new AttitudeRegulator();
        private readonly List<ITorqueProvider> _providers = new List<ITorqueProvider>();

        /// <summary>Доля настоящего момента у каждого из <see cref="_providers"/> (<see cref="ActiveShare"/>).</summary>
        private readonly List<double> _shares = new List<double>();

        private int _providersFor = -1;

        /// <summary>Наибольшее ускорение вращения по осям x, y, z, рад/с² - для журнала.</summary>
        public Vec3 Accel { get; private set; }

        /// <summary>Доли момента по осям x, y, z после регулятора - для журнала.</summary>
        public Vec3 Demand { get; private set; }

        /// <summary>Наибольший момент по осям x, y, z на прошлом шаге, кН·м: сколько управлению есть чем держать.</summary>
        public Vec3 Available { get; private set; }

        /// <summary>Забыть прошлый аппарат: новый взлёт или аппарат ещё на земле.</summary>
        public void Reset()
        {
            _regulator.Reset();
            _providersFor = -1;
            Demand = new Vec3();
        }

        /// <summary>Шаг физики: вести аппарат к носу <paramref name="nose"/> и низу <paramref name="belly"/>, мировые оси.</summary>
        public void Drive(Vessel vessel, Vec3 nose, Vec3 belly, FlightCtrlState state)
        {
            Transform reference = vessel.ReferenceTransform;
            Vec3 error = AttitudeRegulator.Error(V(reference.right), V(reference.up), V(reference.forward), nose, belly);
            Vec3 torque = Torque(vessel);
            Available = torque;
            Vec3 inertia = V(vessel.MOI);
            Vector3d rate = vessel.angularVelocityD;
            Demand = _regulator.Step(error, new Vec3(rate.x, rate.y, rate.z), torque, inertia, TimeWarp.fixedDeltaTime);
            Accel = new Vec3(Share(torque.X, inertia.X), Share(torque.Y, inertia.Y), Share(torque.Z, inertia.Z));

            if (Manual(state.pitch, state.pitchTrim) || Manual(state.yaw, state.yawTrim))
            {
                _regulator.ResetTilt();
            }
            else
            {
                state.pitch = (float)-Demand.X;
                state.yaw = (float)-Demand.Z;
            }
            if (Manual(state.roll, state.rollTrim))
            {
                _regulator.ResetRoll();
            }
            else
            {
                state.roll = (float)-Demand.Y;
            }
        }

        private static bool Manual(float input, float trim)
        {
            return Mathf.Abs(input - trim) >= ManualInput;
        }

        private static double Share(double torque, double inertia)
        {
            return inertia > 0.0 ? torque / inertia : 0.0;
        }

        /// <summary>
        /// Наибольший момент по осям, кН·м, - как <c>VesselSAS.GetTotalVesselTorque</c>:
        /// сумма по всем <c>ITorqueProvider</c>, большая из двух сторон. Но по модулям: у
        /// рулей знак зависит от места (<c>ModuleControlSurface.GetPotentialTorque</c>), а
        /// вклады складываются. RCS - только за работающие сопла (<see cref="ActiveShare"/>).
        /// Список - заново, когда изменилось число деталей.
        /// </summary>
        private Vec3 Torque(Vessel vessel)
        {
            return Sum(vessel, false);
        }

        /// <summary>
        /// Наибольшее ускорение вращения без тяги, рад/с² (2026-11-03, посадка): маховики и
        /// RCS, если он включён. Подвесу нужна тяга, рулям - воздух, а встаёт аппарат в
        /// конце торможения без того и другого. Поперёк носа, по более слабой из двух осей.
        /// Инерция ещё не посчитана, как сразу после загрузки, - <c>NaN</c>.
        /// </summary>
        public double QuietAccel(Vessel vessel)
        {
            Vector3 inertia = vessel.MOI;
            if (inertia.x <= 0f || inertia.z <= 0f)
            {
                return double.NaN;
            }
            Vec3 torque = Sum(vessel, true);
            return Math.Min(torque.X / inertia.x, torque.Z / inertia.z);
        }

        private Vec3 Sum(Vessel vessel, bool quiet)
        {
            if (_providersFor != vessel.parts.Count)
            {
                _providersFor = vessel.parts.Count;
                _providers.Clear();
                _providers.AddRange(vessel.FindPartModulesImplementing<ITorqueProvider>());
                _shares.Clear();
                foreach (ITorqueProvider provider in _providers)
                {
                    ModuleRCS rcs = provider as ModuleRCS;
                    _shares.Add(rcs != null ? ActiveShare(rcs) : 1.0);
                }
            }
            double px = 0.0, py = 0.0, pz = 0.0, nx = 0.0, ny = 0.0, nz = 0.0;
            for (int i = 0; i < _providers.Count; i++)
            {
                ITorqueProvider provider = _providers[i];
                if (quiet && !(provider is ModuleReactionWheel) && !(provider is ModuleRCS))
                {
                    continue;
                }
                Vector3 pos, neg;
                provider.GetPotentialTorque(out pos, out neg);
                double share = _shares[i];
                px += share * Math.Abs(pos.x);
                py += share * Math.Abs(pos.y);
                pz += share * Math.Abs(pos.z);
                nx += share * Math.Abs(neg.x);
                ny += share * Math.Abs(neg.y);
                nz += share * Math.Abs(neg.z);
            }
            return new Vec3(Math.Max(px, nx), Math.Max(py, ny), Math.Max(pz, nz));
        }

        /// <summary>
        /// Сколько сопел блока RCS работает (2026-11-04): у блока с вариантами в модели лежат сопла всех вариантов, у RV-105
        /// из ReStock их 18, а работают 4. <c>ModuleRCS.FixedUpdate</c> неактивные пропускает, а его же
        /// <c>GetPotentialTorque</c> считает все, поэтому момент оттуда завышен.
        /// </summary>
        public static int ActiveNozzles(ModuleRCS rcs)
        {
            int active = 0;
            if (rcs.thrusterTransforms != null)
            {
                foreach (Transform nozzle in rcs.thrusterTransforms)
                {
                    if (nozzle != null && nozzle.gameObject.activeInHierarchy)
                    {
                        active++;
                    }
                }
            }
            return active;
        }

        /// <summary>Какая доля момента из <c>GetPotentialTorque</c> настоящая: работающие сопла ко всем (<see cref="ActiveNozzles"/>).</summary>
        private static double ActiveShare(ModuleRCS rcs)
        {
            int all = rcs.thrusterTransforms != null ? rcs.thrusterTransforms.Count : 0;
            return all > 0 ? (double)ActiveNozzles(rcs) / all : 1.0;
        }

        private static Vec3 V(Vector3 v)
        {
            return new Vec3(v.x, v.y, v.z);
        }
    }
}
