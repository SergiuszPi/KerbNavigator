using System.Collections.Generic;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Момент воздуха относительно центра масс - сумма сил, которые игра уже посчитала на этом
    /// шаге физики для каждой детали: сопротивление (<c>FlightIntegrator.ApplyAeroDrag</c>),
    /// подъёмная сила корпуса (<c>ApplyAeroLift</c>) и плавников
    /// (<c>ModuleLiftingSurface.FixedUpdate</c>). Нужен пределу угла атаки
    /// (<see cref="KerbNavigator.Domain.Maneuvers.AoaGuard"/>), 2026-11-03: своей модели воздуха
    /// в плагине нет, и центра давления игра не отдаёт.
    /// <para>
    /// Рулей здесь нет: их сила - уже отклонение, которое задал регулятор, и с ней воздух
    /// выглядел бы тем слабее, чем больше момента на него уходит. Они в моменте управления.
    /// Что рули заодно и стабилизируют, как плавники, так не учтено: предел здесь осторожнее.
    /// </para>
    /// </summary>
    internal sealed class AeroMoment
    {
        private readonly List<ModuleLiftingSurface> _wings = new List<ModuleLiftingSurface>();
        private int _wingsFor = -1;

        /// <summary>Забыть прошлый аппарат.</summary>
        public void Reset()
        {
            _wingsFor = -1;
        }

        /// <summary>Момент в мировых осях, кН·м. Список плавников - заново, когда изменилось число деталей.</summary>
        public Vector3 Of(Vessel vessel)
        {
            if (_wingsFor != vessel.parts.Count)
            {
                _wingsFor = vessel.parts.Count;
                _wings.Clear();
                foreach (ModuleLiftingSurface wing in vessel.FindPartModulesImplementing<ModuleLiftingSurface>())
                {
                    if (!(wing is ModuleControlSurface))
                    {
                        _wings.Add(wing);
                    }
                }
            }

            // От нынешнего положения аппарата, как и точки сил: на 350 м/с шаг физики - 7 м, и
            // устаревший центр масс дал бы плечо больше самой ракеты.
            Vector3 center = vessel.vesselTransform.TransformPoint(vessel.localCoM);
            Vector3 total = Vector3.zero;
            for (int i = 0; i < vessel.parts.Count; i++)
            {
                Part part = vessel.parts[i];
                if (part.ShieldedFromAirstream)
                {
                    continue;
                }
                total += Vector3.Cross(Point(part, part.CoPOffset) - center, -part.dragVectorDir * part.dragScalar);
                if (part.bodyLiftScalar > 0f)
                {
                    Vector3 lift = part.transform.rotation * (part.DragCubes.LiftForce * part.bodyLiftScalar);
                    lift = Vector3.ProjectOnPlane(lift, part.dragVectorDir);
                    total += Vector3.Cross(Point(part, part.CoLOffset) - center, lift);
                }
            }
            for (int i = 0; i < _wings.Count; i++)
            {
                ModuleLiftingSurface wing = _wings[i];
                Part part = wing.part;
                if (part.ShieldedFromAirstream)
                {
                    continue;
                }
                Transform transform = part.partTransform;
                total += Vector3.Cross(transform.TransformPoint(part.CoLOffset) - center, wing.liftForce);
                total += Vector3.Cross(transform.TransformPoint(part.CoPOffset) - center, wing.dragForce);
            }
            return total;
        }

        /// <summary>Куда приложена сила, как у игры: у детали без своей физики - в центр масс родителя.</summary>
        private static Vector3 Point(Part part, Vector3 offset)
        {
            if (part.rb == null && PhysicsGlobals.ApplyDragToNonPhysicsPartsAtParentCoM)
            {
                Rigidbody body = part.Rigidbody;
                if (body != null)
                {
                    return body.worldCenterOfMass;
                }
            }
            return part.partTransform.TransformPoint(offset);
        }
    }
}
