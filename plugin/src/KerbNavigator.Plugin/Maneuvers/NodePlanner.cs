using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Мост операций «Построить манёвр» вкладки Kerb Maneuvers к игре
    /// (2026-10-29): на какую орбиту встанет узел и как его поставить. Счёт -
    /// в домене (<see cref="OrbitBurn"/>, <see cref="Hohmann"/>), здесь только
    /// орбиты игры и её узлы.
    /// <para>
    /// Новый узел строится после последнего: на участке
    /// траектории за ним (<c>ManeuverNode.nextPatch</c>) и не раньше него. Так
    /// гомановский переход и скругление можно сложить в план, а не стирать
    /// прежний узел.
    /// </para>
    /// <para>
    /// Векторы - в осях орбит игры (<c>Orbit.getRelativePositionAtUT</c>), как
    /// у <see cref="ManeuverBuilder"/>; импульс переводится в оси узла
    /// (<see cref="Ejection.ToNode"/>) - наружу, нормаль, по ходу.
    /// </para>
    /// </summary>
    internal static class NodePlanner
    {
        /// <summary>Узел - не раньше чем через минуту: развернуть аппарат и начать разгон до узла.</summary>
        public const double Lead = 60.0;

        /// <summary>
        /// Почему узел сейчас не поставить - ключ строки; <c>null</c> - можно:
        /// в полёте, узлы открыты, аппарат не на поверхности. На суборбитальной
        /// траектории узлы ставить можно - скруглить в апоцентре после взлёта.
        /// </summary>
        public static string Blocker()
        {
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (vessel == null)
            {
                return "buildFlight";
            }
            if (!ManeuverBuilder.FlightPlanningUnlocked || vessel.patchedConicSolver == null)
            {
                return "buildLocked";
            }
            if (vessel.situation == Vessel.Situations.LANDED || vessel.situation == Vessel.Situations.SPLASHED
                || vessel.situation == Vessel.Situations.PRELAUNCH)
            {
                return "onGround";
            }
            return vessel.orbit != null && vessel.orbit.referenceBody != null ? null : "buildFailed";
        }

        /// <summary>
        /// Орбита, на которую встанет новый узел: участок после последнего
        /// узла, а без узлов - нынешняя. <paramref name="earliest"/> - не
        /// раньше какого момента узел; <paramref name="nodes"/> - сколько их уже.
        /// </summary>
        public static Orbit Base(Vessel vessel, out double earliest, out double lastNode, out int nodes)
        {
            double now = Planetarium.GetUniversalTime();
            earliest = now + Lead;
            lastNode = double.NaN;
            ManeuverNode last = null;
            nodes = 0;

            PatchedConicSolver solver = vessel.patchedConicSolver;
            if (solver != null && solver.maneuverNodes != null)
            {
                foreach (ManeuverNode node in solver.maneuverNodes)
                {
                    if (node == null)
                    {
                        continue;
                    }
                    nodes++;
                    if (last == null || node.UT > last.UT)
                    {
                        last = node;
                    }
                }
            }
            if (last == null || last.nextPatch == null || last.nextPatch.referenceBody == null)
            {
                return vessel.orbit;
            }
            lastNode = last.UT;
            earliest = Math.Max(earliest, last.UT + 1.0);
            return last.nextPatch;
        }

        /// <summary>
        /// До какого момента участок вокруг своего тела: выход из сферы влияния,
        /// встреча с другим телом или узел. Конечный участок - без конца.
        /// </summary>
        public static double End(Orbit orbit)
        {
            switch (orbit.patchEndTransition)
            {
                case Orbit.PatchTransitionType.ESCAPE:
                case Orbit.PatchTransitionType.ENCOUNTER:
                case Orbit.PatchTransitionType.MANEUVER:
                    return orbit.EndUT;
                default:
                    return double.PositiveInfinity;
            }
        }

        /// <summary>Орбита в момент <paramref name="ut"/> для домена - положение и скорость в осях орбит игры.</summary>
        public static OrbitShape Shape(Orbit orbit, double ut)
        {
            Vec3 r, v;
            StateOf(orbit)(ut, out r, out v);
            return OrbitShape.Of(r, v, orbit.referenceBody.gravParameter, ut);
        }

        public static OrbitState StateOf(Orbit orbit)
        {
            return delegate(double ut, out Vec3 position, out Vec3 velocity)
            {
                Vector3d r = orbit.getRelativePositionAtUT(ut);
                Vector3d v = orbit.getOrbitalVelocityAtUT(ut);
                position = new Vec3(r.x, r.y, r.z);
                velocity = new Vec3(v.x, v.y, v.z);
            };
        }

        /// <summary>
        /// Ось вращения тела на север - в осях орбит игры. Наклонение игра
        /// меряет от оси Z своих внутренних осей (<c>Orbit.UpdateFromFixedVectors</c>:
        /// h = r × v, i = arccos(h_z/|h|)), восходящий узел - по линии Z × h
        /// (<c>Orbit.an</c>, сверено инспектором по IL). Оси орбит отличаются от
        /// внутренних поворотом, и ось восстанавливается из нормали и узла самой
        /// орбиты: N = cos i·ĥ + sin i·(ĥ × n̂), потому что n̂ = Z × ĥ / sin i и
        /// ĥ × n̂ = (Z − cos i·ĥ) / sin i. У экваториальной узла нет - ось
        /// вдоль нормали, у обратной - против.
        /// </summary>
        public static Vec3 North(Orbit orbit)
        {
            Vector3d h = orbit.GetOrbitNormal().normalized;
            double i = orbit.inclination * Math.PI / 180.0;
            Vector3d an = orbit.GetANVector();
            Vector3d north;
            if (an.sqrMagnitude < 1e-20 || Math.Abs(Math.Sin(i)) < 1e-9)
            {
                north = h * (Math.Cos(i) >= 0.0 ? 1.0 : -1.0);
            }
            else
            {
                north = h * Math.Cos(i) + Vector3d.Cross(h, an.normalized) * Math.Sin(i);
            }
            return new Vec3(north.x, north.y, north.z);
        }

        /// <summary>Поставить узлы, как инструмент манёвров игры: добавить, задать импульс, пересчитать путь.</summary>
        public static void Place(Vessel vessel, IList<NodePlan> plans)
        {
            PatchedConicSolver solver = vessel.patchedConicSolver;
            foreach (NodePlan plan in plans)
            {
                ManeuverNode node = solver.AddManeuverNode(plan.Time);
                node.DeltaV = new Vector3d(plan.NodeDeltaV.X, plan.NodeDeltaV.Y, plan.NodeDeltaV.Z);
                solver.UpdateFlightPlan();
            }
        }

        /// <summary>Снять все узлы аппарата; сколько было.</summary>
        public static int RemoveAll(Vessel vessel)
        {
            PatchedConicSolver solver = vessel != null ? vessel.patchedConicSolver : null;
            if (solver == null || solver.maneuverNodes == null)
            {
                return 0;
            }
            var nodes = new List<ManeuverNode>(solver.maneuverNodes);
            foreach (ManeuverNode node in nodes)
            {
                if (node != null)
                {
                    node.RemoveSelf();
                }
            }
            return nodes.Count;
        }

        /// <summary>Сколько узлов у аппарата.</summary>
        public static int Count(Vessel vessel)
        {
            PatchedConicSolver solver = vessel != null ? vessel.patchedConicSolver : null;
            return solver != null && solver.maneuverNodes != null ? solver.maneuverNodes.Count : 0;
        }

        /// <summary>Узлы аппарата: время и величина импульса.</summary>
        public static List<NodeStamp> Stamps(Vessel vessel)
        {
            var stamps = new List<NodeStamp>();
            PatchedConicSolver solver = vessel != null ? vessel.patchedConicSolver : null;
            if (solver != null && solver.maneuverNodes != null)
            {
                foreach (ManeuverNode node in solver.maneuverNodes)
                {
                    if (node != null)
                    {
                        stamps.Add(new NodeStamp(node.UT, node.DeltaV.magnitude));
                    }
                }
            }
            return stamps;
        }

        /// <summary>
        /// Стоит ли у аппарата именно этот узел (<see cref="NodeStamp.Same"/>). Поправленный руками - уже другой узел,
        /// и числа плана о нём неверны.
        /// </summary>
        public static bool HasNode(Vessel vessel, double time, double deltaV)
        {
            var wanted = new NodeStamp(time, deltaV);
            return Stamps(vessel).Exists(wanted.Same);
        }

        /// <summary>Стоит ли у аппарата узел на это время, с точностью до секунды.</summary>
        public static bool HasAt(Vessel vessel, double time)
        {
            PatchedConicSolver solver = vessel != null ? vessel.patchedConicSolver : null;
            if (solver == null || solver.maneuverNodes == null)
            {
                return false;
            }
            foreach (ManeuverNode node in solver.maneuverNodes)
            {
                if (node != null && Math.Abs(node.UT - time) <= 1.0)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
