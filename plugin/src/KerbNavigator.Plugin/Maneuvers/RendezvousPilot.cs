using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Автопилот «Сближение» вкладки Kerb Maneuvers (2026-10-30): к цели
    /// игры - аппарату на орбите вокруг того же тела -
    /// до сотни метров с уравненными скоростями. Что делать, решает
    /// <see cref="Rendezvous.Next"/> по нынешнему положению - заново после
    /// каждого узла, так ошибки исполнения не копятся: совместить плоскости,
    /// перейти по Гоману (или сперва уйти на орбиту ожидания), поправить
    /// курс, уравнять скорости в момент наибольшего сближения, подойти по
    /// Ламберту. Каждый узел ставится на карту и исполняется
    /// «Выполнить манёвр» (<see cref="ManeuverExecutor"/>): разворот SAS «на
    /// узел», ускорение времени, манёвр с серединой на узле, автоступени.
    /// Узлы аппарата автопилот снимает - план его. Работает и при закрытом окне.
    /// <para>
    /// С 2026-11-01 (просьба автора) - по этапам: без <see cref="All"/> после
    /// каждого исполненного узла автопилот останавливается и ждёт «Выполнить»;
    /// этапы наперёд для страницы - <see cref="Stages"/>.
    /// </para>
    /// <para>
    /// С 2026-11-06 у узла каждого этапа исполнитель сам ставил будильник-паузу за минуту до
    /// начала разгона; с 2026-11-10 (просьба автора) - только кнопкой «Напомнить», и она есть
    /// без <see cref="All"/>: пока этап ждёт разгона, под «Остановить» и в компактном окне
    /// (<see cref="NodeReminder"/>, <c>ManeuversTab.RemindTarget</c>).
    /// </para>
    /// <para>
    /// С 2026-11-15 (авария автора у станции Space-Hotel-20) - с размерами: к каждому шагу
    /// автопилот мерит, как далеко детали обоих аппаратов торчат от их центров масс
    /// (<see cref="Reach"/>), и зазор до ближайшей детали цели, если она в сцене
    /// (<see cref="MeasureGap"/>). Орбиты игра ведёт от центра масс (<c>OrbitDriver.TrackRigidbody</c>
    /// читает <c>Vessel.CoMD</c>), а у станции он был в 41 м от корня и в 43 м от дальней детали.
    /// </para>
    /// </summary>
    internal sealed class RendezvousPilot
    {
        /// <summary>Узлов на одно сближение - не больше: дальше что-то не сходится.</summary>
        private const int MaxSteps = 24;

        /// <summary>Этапов наперёд - не больше: обычно их два-четыре.</summary>
        private const int MaxStages = 10;

        /// <summary>Орбиту ожидания не опускать ближе этого к атмосфере или рельефу, м.</summary>
        private const double PhasingMargin = 5000.0;

        /// <summary>Запас к размерам аппаратов, м, - как у стыковки.</summary>
        private const double Margin = 2.0;

        private readonly ManeuverExecutor _executor;
        private Vessel _vessel;
        private Vessel _target;
        private bool _executing;
        private int _steps;

        /// <summary>
        /// Орбита ожидания уже выбрана ради скорости (<see cref="Rendezvous.SoonerBudget"/>): новых
        /// быстрых вариантов не искать, иначе переплата растёт на каждом шаге (2026-12-09).
        /// </summary>
        private bool _phased;

        /// <summary>Расстояние подхода к цели, м: до него сближение, не до нуля.</summary>
        private double _standoff = Rendezvous.DefaultStandoff;

        public RendezvousPilot(ManeuverExecutor executor)
        {
            _executor = executor;
        }

        public bool Running
        {
            get { return _vessel != null; }
        }

        /// <summary>
        /// «Выполнить все этапы»: после узла - сразу следующий. Без неё
        /// автопилот исполняет один этап и останавливается (2026-11-01).
        /// Меняется и на ходу - читается на границе этапов.
        /// </summary>
        public bool All { get; set; }

        /// <summary>Сколько узлов поставлено с «Выполнить» - по нему страница видит, что начался следующий этап.</summary>
        public int Steps
        {
            get { return _steps; }
        }

        /// <summary>Шаг, узел которого исполняется сейчас.</summary>
        public RendezvousStep Step { get; private set; }

        /// <summary>Чем кончилось последнее сближение - ключ строки; <c>null</c> - не было.</summary>
        public string Outcome { get; private set; }

        /// <summary>Почему исполнитель не выполнил узел - ключ строки исполнителя.</summary>
        public string ExecError { get; private set; }

        /// <summary>Сколько Δv осталось у невыполненного узла, м/с, - для строк исполнителя с остатком.</summary>
        public double ExecRemaining { get; private set; }

        /// <summary>Расстояние до цели и относительная скорость - сейчас или на конец сближения.</summary>
        public double Distance { get; private set; }
        public double RelativeSpeed { get; private set; }

        /// <summary>Наибольшее сближение по последнему плану: когда и на сколько, м.</summary>
        public double Meet { get; private set; }
        public double Miss { get; private set; }

        /// <summary>Угол между плоскостями орбит, °.</summary>
        public double Inclination { get; private set; }

        /// <summary>Расстояние подхода, м, - с каким начали.</summary>
        public double Standoff
        {
            get { return _standoff; }
        }

        /// <summary>
        /// Граница по последнему решению, м: ближе неё между центрами масс аппараты могут
        /// задеть друг друга (<see cref="Rendezvous.Next"/>, 2026-11-15).
        /// </summary>
        public double Clearance { get; private set; }

        /// <summary>Зазор до ближайшей детали цели по последнему решению, м; <c>NaN</c> - цели нет в сцене.</summary>
        public double Gap { get; private set; }

        /// <summary>Аппарат, к которому сближаемся.</summary>
        public string TargetName
        {
            get { return _target != null ? _target.GetDisplayName() : null; }
        }

        /// <summary>
        /// Цель игры как аппарат: сам аппарат или аппарат выбранного
        /// стыковочного узла. Нет - <c>null</c>.
        /// </summary>
        public static Vessel TargetVessel()
        {
            ITargetable target = FlightGlobals.fetch != null ? FlightGlobals.fetch.VesselTarget : null;
            if (target == null)
            {
                return null;
            }
            var vessel = target as Vessel;
            return vessel ?? target.GetVessel();
        }

        /// <summary>
        /// Почему сближение сейчас не начать - ключ строки; <c>null</c> - можно:
        /// то, без чего нет и этапов (<see cref="PlanBlocker"/>), и ещё аппарат
        /// управляем, SAS держит направление на узел (его исполняет «Выполнить
        /// манёвр»), есть чем выполнять манёвр.
        /// </summary>
        public static string Blocker()
        {
            string blocker = PlanBlocker();
            if (blocker != null)
            {
                return blocker;
            }
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (!vessel.IsControllable)
            {
                return "execNoControl";
            }
            if (!ManeuverExecutor.HoldsNode(vessel))
            {
                return "execNoSas";
            }
            double thrust, isp;
            AutoStaging.Engines(vessel, null, out thrust, out isp);
            return thrust > 0.0 ? null : AutoStaging.IgniteBlocker(vessel);
        }

        /// <summary>
        /// Почему этапы сближения не посчитать - ключ строки; <c>null</c> - можно:
        /// в полёте, на орбите, узлы открыты, цель - аппарат на орбите вокруг
        /// того же тела. Управлять аппаратом для плана не нужно (2026-11-01):
        /// посмотреть, во что обойдётся сближение, можно и до того.
        /// </summary>
        public static string PlanBlocker()
        {
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (vessel == null)
            {
                return "apFlight";
            }
            if (!ManeuverBuilder.FlightPlanningUnlocked || vessel.patchedConicSolver == null)
            {
                return "buildLocked";
            }
            CelestialBody body = vessel.mainBody;
            if (vessel.LandedOrSplashed || vessel.situation == Vessel.Situations.PRELAUNCH
                || vessel.orbit.eccentricity >= 1.0 || vessel.orbit.PeA < (body.atmosphere ? body.atmosphereDepth : 0.0))
            {
                return "rdvNotOrbit";
            }
            Vessel target = TargetVessel();
            if (target == null || target == vessel)
            {
                return "rdvNoTarget";
            }
            if (target.LandedOrSplashed || target.orbit == null)
            {
                return "rdvTargetLanded";
            }
            if (target.orbit.referenceBody != vessel.orbit.referenceBody)
            {
                return "rdvOtherBody";
            }
            if (target.orbit.eccentricity >= 1.0)
            {
                return "rdvTargetOpen";
            }
            return null;
        }

        /// <summary>
        /// Этапы сближения наперёд (<see cref="Rendezvous.Stages"/>) - от нынешнего
        /// положения аппарата и цели, с теми же границами, что у шагов
        /// автопилота. <c>null</c> - не посчитать (<see cref="PlanBlocker"/>).
        /// </summary>
        /// <param name="standoff">Расстояние подхода к цели, м.</param>
        public static List<RendezvousPlan> Stages(double standoff)
        {
            if (PlanBlocker() != null)
            {
                return null;
            }
            Vessel vessel = FlightGlobals.ActiveVessel;
            Vessel target = TargetVessel();
            Orbit orbit = vessel.orbit;
            CelestialBody body = orbit.referenceBody;
            double own = Reach(vessel);
            return Rendezvous.Stages(NodePlanner.StateOf(orbit), NodePlanner.StateOf(target.orbit),
                body.gravParameter, Planetarium.GetUniversalTime(), body.Radius + Lowest(body, PhasingMargin), standoff,
                MaxStages, own + Reach(target) + Margin, MeasureGap(vessel, own, target));
        }

        /// <summary>Начать; <c>null</c> - начали, иначе ключ строки, почему нет.</summary>
        /// <param name="standoff">Расстояние подхода к цели, м.</param>
        public string Start(double standoff)
        {
            string blocker = Blocker();
            if (blocker != null)
            {
                return blocker;
            }
            _standoff = standoff;
            _vessel = FlightGlobals.ActiveVessel;
            _target = TargetVessel();
            _executing = false;
            _steps = 0;
            _phased = false;
            Outcome = null;
            ExecError = null;
            Meet = double.NaN;
            Miss = double.NaN;
            Measure();
            double own = Reach(_vessel);
            double target = Reach(_target);
            Clearance = own + target + Margin;
            Gap = MeasureGap(_vessel, own, _target);
            int removed = NodePlanner.RemoveAll(_vessel);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] сближение с «{0}»: до цели {1:0} м, относительная скорость {2:0.0} м/с, подход {3:0} м, "
                + "снято узлов: {4}; граница {5:0.0} м (цель {6:0.0} м {7}, свой {8:0.0} м), зазор {9:0.0} м",
                _target.GetDisplayName(), Distance, RelativeSpeed, _standoff, removed, Clearance, target,
                _target.loaded ? "по деталям" : "по записи", own, Gap));
            return null;
        }

        /// <summary>Остановить по кнопке: исполнитель останавливается, узлы сближения снимаются.</summary>
        public void Stop()
        {
            if (_executing && _executor.Running)
            {
                _executor.Stop();
            }
            if (_vessel != null && _vessel == FlightGlobals.ActiveVessel)
            {
                NodePlanner.RemoveAll(_vessel);
            }
            Finish("rdvStopped");
        }

        /// <summary>Смена сцены: аппарата больше нет - только забыть.</summary>
        public void Abandon()
        {
            _vessel = null;
            _target = null;
            _executing = false;
            Outcome = null;
        }

        /// <summary>Забыть итог прошлого сближения.</summary>
        public void ClearOutcome()
        {
            if (!Running)
            {
                Outcome = null;
                ExecError = null;
            }
        }

        /// <summary>
        /// Каждый кадр: пока исполнитель выполняет узел - ждать; выполнил -
        /// решить, что дальше, поставить узел и отдать исполнителю.
        /// </summary>
        public void Update()
        {
            if (!Running)
            {
                return;
            }
            if (!HighLogic.LoadedSceneIsFlight || FlightGlobals.ActiveVessel != _vessel || TargetVessel() != _target
                || _target.orbit == null || _target.orbit.referenceBody != _vessel.orbit.referenceBody)
            {
                if (_executing && _executor.Running)
                {
                    _executor.Stop();
                }
                Finish("rdvLost");
                return;
            }
            Measure();

            bool stageDone = false;
            if (_executing)
            {
                if (_executor.Running)
                {
                    return;
                }
                _executing = false;
                if (!_executor.Done)
                {
                    ExecError = _executor.Outcome;
                    ExecRemaining = _executor.Remaining;
                    Finish("rdvExec");
                    return;
                }
                stageDone = true;
            }
            if (_steps >= MaxSteps)
            {
                Finish("rdvGaveUp");
                return;
            }

            double now = Planetarium.GetUniversalTime();
            Orbit orbit = _vessel.orbit;
            // Размеры - заново к каждому шагу: после ступеней свой аппарат меньше, а цель,
            // подгруженная в сцену, мерится уже по деталям, а не по записи.
            double own = Reach(_vessel);
            Clearance = own + Reach(_target) + Margin;
            Gap = MeasureGap(_vessel, own, _target);
            RendezvousPlan plan = Rendezvous.Next(NodePlanner.StateOf(orbit), NodePlanner.StateOf(_target.orbit),
                orbit.referenceBody.gravParameter, now, orbit.referenceBody.Radius + Lowest(orbit.referenceBody, PhasingMargin),
                _standoff, Clearance, Gap, !_phased);
            Meet = plan.Meet;
            Miss = plan.Miss;
            Inclination = plan.Inclination;
            switch (plan.Step)
            {
                case RendezvousStep.Done:
                    Finish("rdvDone");
                    return;
                case RendezvousStep.Failed:
                    Finish(plan.Trouble == PlanTrouble.NeedClosed ? "rdvNotOrbit"
                        : plan.Trouble == PlanTrouble.TargetOpen ? "rdvTargetOpen"
                        : plan.Trouble == PlanTrouble.BelowSurface ? "rdvBelowSurface" : "rdvNoPlan");
                    return;
            }

            // Этап исполнен, а «Выполнить все этапы» нет - ждать «Выполнить»:
            // следующий этап решится заново, когда его попросят (2026-11-01).
            if (stageDone && !All)
            {
                Finish("rdvStage");
                return;
            }

            NodePlanner.RemoveAll(_vessel);
            NodePlanner.Place(_vessel, new List<NodePlan> { plan.Node });
            string error = _executor.Start();
            if (error != null)
            {
                ExecError = error;
                NodePlanner.RemoveAll(_vessel);
                Finish("rdvExec");
                return;
            }
            _executing = true;
            _steps++;
            Step = plan.Step;
            if (plan.Step == RendezvousStep.Phasing)
            {
                _phased = true;
            }
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] сближение: {0} через {1:0} с, Δv {2:0.00} м/с; до цели {3:0} м, сближение {4:0} м через {5:0} с, "
                + "плоскости {6:0.00}°, граница {7:0.0} м, зазор {8:0.0} м",
                plan.Step, plan.Node.Time - now, plan.Node.DeltaV.Length, Distance, plan.Miss, plan.Meet - now,
                plan.Inclination, Clearance, Gap));
        }

        /// <summary>
        /// Как далеко детали аппарата торчат от его центра масс, м (2026-11-15). В сцене - по
        /// коллайдерам деталей: дальний угол их рамки по осям мира, с запасом на поворот. Не в
        /// сцене - по записи аппарата: положение детали от корня и центр масс в тех же осях, плюс
        /// половина диагонали её модели (<c>partSize</c>; игра считает его по рамке модели при загрузке).
        /// </summary>
        internal static double Reach(Vessel vessel)
        {
            if (vessel.loaded && vessel.parts.Count > 0)
            {
                Vector3d center = vessel.CoMD;
                double reach = 0.0;
                foreach (Part part in vessel.parts)
                {
                    bool any = false;
                    foreach (Collider collider in Colliders(part))
                    {
                        Bounds bounds;
                        if (!Usable(collider, out bounds))
                        {
                            continue;
                        }
                        Vector3d d = (Vector3d)bounds.center - center;
                        Vector3 e = bounds.extents;
                        double x = Math.Abs(d.x) + e.x, y = Math.Abs(d.y) + e.y, z = Math.Abs(d.z) + e.z;
                        reach = Math.Max(reach, Math.Sqrt(x * x + y * y + z * z));
                        any = true;
                    }
                    if (!any)
                    {
                        reach = Math.Max(reach, ((Vector3d)part.transform.position - center).magnitude + HalfSize(part.partInfo));
                    }
                }
                return reach;
            }
            ProtoVessel proto = vessel.protoVessel;
            if (proto == null)
            {
                return 0.0;
            }
            Vector3d com = (Vector3d)proto.CoM;
            double far = 0.0;
            foreach (ProtoPartSnapshot snapshot in proto.protoPartSnapshots)
            {
                far = Math.Max(far, (snapshot.position - com).magnitude + HalfSize(snapshot.partInfo));
            }
            return far;
        }

        /// <summary>
        /// Зазор от шара своего аппарата (<paramref name="ownReach"/> от центра масс плюс запас) до
        /// ближайшей детали цели при нынешнем её повороте, м. Цели нет в сцене - <c>NaN</c>.
        /// </summary>
        private static double MeasureGap(Vessel vessel, double ownReach, Vessel target)
        {
            if (!target.loaded || target.parts.Count == 0)
            {
                return double.NaN;
            }
            Vector3d center = vessel.CoMD;
            double nearest = double.MaxValue;
            foreach (Part part in target.parts)
            {
                bool any = false;
                foreach (Collider collider in Colliders(part))
                {
                    Bounds bounds;
                    if (!Usable(collider, out bounds))
                    {
                        continue;
                    }
                    nearest = Math.Min(nearest, Math.Sqrt(bounds.SqrDistance((Vector3)center)));
                    any = true;
                }
                if (!any)
                {
                    nearest = Math.Min(nearest, ((Vector3d)part.transform.position - center).magnitude - HalfSize(part.partInfo));
                }
            }
            return nearest - ownReach - Margin;
        }

        private static readonly Collider[] NoColliders = new Collider[0];

        /// <summary>
        /// Коллайдеры детали - как у <c>Part.GetPartColliders</c>: всё под дочерним «model». Та ищет
        /// его без проверки и у детали без него упала бы - тогда здесь пусто, и деталь мерится по центру.
        /// </summary>
        private static Collider[] Colliders(Part part)
        {
            Transform model = part.partTransform != null ? part.partTransform.Find("model") : null;
            return model != null ? model.GetComponentsInChildren<Collider>() : NoColliders;
        }

        /// <summary>
        /// Коллайдер, по которому можно мерить: включён и не пуст. У выключенного рамка пустая и
        /// стоит в начале координат мира - а оно у своего аппарата, и зазор вышел бы нулевым.
        /// </summary>
        private static bool Usable(Collider collider, out Bounds bounds)
        {
            bounds = new Bounds();
            if (collider == null || !collider.enabled)
            {
                return false;
            }
            bounds = collider.bounds;
            return bounds.size.sqrMagnitude > 0f;
        }

        /// <summary>Половина диагонали модели детали, м; неизвестна - 1 м.</summary>
        private static double HalfSize(AvailablePart info)
        {
            return info != null ? 0.5 * info.partSize : 1.0;
        }

        /// <summary>Расстояние и относительная скорость - по орбитам, как у плана.</summary>
        private void Measure()
        {
            double distance, speed;
            Relative(_vessel, _target, out distance, out speed);
            Distance = distance;
            RelativeSpeed = speed;
        }

        /// <summary>
        /// Расстояние и относительная скорость по орбитам игры - так они верны и
        /// для далёкой цели «на рельсах», у которой центр масс и скорость в
        /// сцене не обновляются.
        /// </summary>
        public static void Relative(Vessel vessel, Vessel target, out double distance, out double speed)
        {
            double now = Planetarium.GetUniversalTime();
            distance = (target.orbit.getRelativePositionAtUT(now) - vessel.orbit.getRelativePositionAtUT(now)).magnitude;
            speed = (target.orbit.getOrbitalVelocityAtUT(now) - vessel.orbit.getOrbitalVelocityAtUT(now)).magnitude;
        }

        /// <summary>Нижняя граница орбиты над уровнем моря: атмосфера или высшая точка рельефа, плюс запас, м.</summary>
        private static double Lowest(CelestialBody body, double margin)
        {
            double top = body.atmosphere ? body.atmosphereDepth : 0.0;
            if (body.pqsController != null)
            {
                top = Math.Max(top, body.pqsController.radiusMax - body.Radius);
            }
            return top + margin;
        }

        private void Finish(string outcome)
        {
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] сближение: {0}{1}; до цели {2:0} м, относительная скорость {3:0.0} м/с, узлов {4}, "
                + "граница {5:0.0} м, зазор {6:0.0} м",
                outcome, ExecError != null ? " (" + ExecError + ")" : string.Empty, Distance, RelativeSpeed, _steps,
                Clearance, Gap));
            Outcome = outcome;
            _vessel = null;
            _target = null;
            _executing = false;
        }
    }
}
