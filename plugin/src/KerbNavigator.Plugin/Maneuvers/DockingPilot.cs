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
    /// Автопилот «Стыковка» вкладки Kerb Maneuvers (2026-10-30): свой
    /// стыковочный узел - к узлу, выбранному целью игры, ось к
    /// оси. Что делать, решает <see cref="Docking.Desired"/> по положению
    /// своего узла относительно узла цели: отойти вбок из-за цели, обойти её,
    /// встать на ось в 10 м перед узлом и подойти по оси, к касанию медленнее.
    /// <list type="bullet">
    /// <item>Ориентация (2026-11-04) - свой регулятор, как у взлёта и посадки (<see cref="AttitudeHold"/>), SAS выключен.
    /// Нужный поворот: ось своего узла против оси узла цели, крен - какой был при старте, в осях узла цели
    /// (<see cref="Attitude"/>), Q/E его меняют. С 2026-11-01 ось вёл SAS в режиме с направлением, а поворот ему подменялся
    /// на каждом шаге, и у него не стало гашения вращения: вращение быстрее 0,1 рад/с он гасит сам, запирая
    /// поворот прошлого шага и сбрасывая регулятор (<c>VesselSAS.CheckDamping</c>), а подмена запор перебивала. С настоящей
    /// ошибкой крена (2026-11-02) после сброса оставалась одна жёсткая пружина без трения. У «Дюна-down-up-module-v2»
    /// 2026-11-04 - 328°/с вокруг носа и всё монотопливо (<c>KSP-PLUGIN-LESSONS.md</c>).</item>
    /// <item>Сдвиг - двигатели ориентации (RCS): нужная скорость минус
    /// нынешняя (<see cref="Docking.RcsShare"/>) - в команды перемещения
    /// <c>FlightCtrlState.X/Y/Z</c>. По IL <c>ModuleRCS</c>: ввод (X, Z, Y)
    /// поворачивается опорной системой аппарата, а сопло толкает против него -
    /// поэтому знаки обратные. Считается только работающими соплами (<see cref="Authority"/>).</item>
    /// <item>Ось ушла от нужной дальше 3° - подход ждёт, сдвиг вбок идёт.</item>
    /// <item>Узлы сцепились - свой узел и узел цели в одном аппарате - конец.</item>
    /// <item>Конец и «Остановить» (2026-11-03) - рычаг игры в ноль, группа RCS как была до нажатия, SAS
    /// держит нынешнее положение. У двигателей ориентации кончилось топливо (2026-11-04) - тоже конец: дальше аппарат
    /// только летел бы, куда летел, а автопилот делал бы вид, что ведёт его.</item>
    /// </list>
    /// С отладкой (<see cref="DebugMode"/>) в журнал идёт строка раз в секунду игрового времени.
    /// Работает и при закрытом окне - вкладка зовёт его каждый кадр.
    /// </summary>
    internal sealed class DockingPilot
    {
        /// <summary>Узел цели дальше этого, м, - сначала сближение.</summary>
        private const double MaxDistance = 500.0;

        /// <summary>Относительная скорость больше этой, м/с, - сначала уравнять.</summary>
        private const double MaxSpeed = 5.0;

        /// <summary>Ось дальше этого от нужной, ° - подход по оси ждёт.</summary>
        private const double AlignAngle = 3.0;

        /// <summary>Запас к габаритам, м: части торчат дальше своих центров.</summary>
        private const double Margin = 2.0;

        /// <summary>Ось крена отклонена больше этого - пилот крутит сам; порог SAS игры (<c>controlDetectionThreshold</c>).</summary>
        private const float RollInput = 0.05f;

        /// <summary>Строка журнала с отладкой - раз в столько секунд игрового времени.</summary>
        private const double RecordStep = 1.0;

        /// <summary>Есть ли топливо у двигателей ориентации - смотреть раз в столько секунд.</summary>
        private const float FuelStep = 1f;

        /// <summary>Свой регулятор ориентации: SAS на стыковке выключен (<see cref="DockingPilot"/>, «Ориентация»).</summary>
        private readonly AttitudeHold _hold = new AttitudeHold();

        private Vessel _vessel;
        private Vessel _targetVessel;
        private ModuleDockingNode _own;
        private ModuleDockingNode _target;
        private double _standoff;
        private double _clear;
        private double _authority;
        private Vector3 _translate;

        /// <summary>Нужный поворот аппарата в осях узла цели (<see cref="Attitude"/>).</summary>
        private Quaternion _attitude;

        /// <summary>Опорная система, для которой запомнен <see cref="_attitude"/>; <c>null</c> - ещё не запомнен.</summary>
        private Transform _attitudeFor;

        /// <summary>Наибольшее вращение вокруг носа за стыковку, °/с - в журнал: по нему видно, держится ли крен.</summary>
        private double _rollRate;

        /// <summary>Группа RCS при нажатии: автопилот включает её сам и в конце возвращает какой была.</summary>
        private bool _rcsWas;

        /// <summary>Монотопливо при нажатии, единиц - в журнал: сколько ушло за стыковку.</summary>
        private double _fuelWas;

        private double _startedAt;
        private double _recordAt;
        private float _fuelAt;

        public bool Running
        {
            get { return _vessel != null; }
        }

        public DockingStage Stage { get; private set; }

        /// <summary>Чем кончилась последняя стыковка - ключ строки; <c>null</c> - не было.</summary>
        public string Outcome { get; private set; }

        /// <summary>Свой узел относительно узла цели: вдоль её оси и поперёк, м.</summary>
        public double Axial { get; private set; }
        public double Lateral { get; private set; }

        /// <summary>Относительная скорость, м/с.</summary>
        public double RelativeSpeed { get; private set; }

        /// <summary>Угол между осью своего узла и нужной, °.</summary>
        public double Angle { get; private set; }

        /// <summary>Узел, выбранный целью игры; не узел - <c>null</c>.</summary>
        public static ModuleDockingNode TargetPort()
        {
            return FlightGlobals.fetch != null ? FlightGlobals.fetch.VesselTarget as ModuleDockingNode : null;
        }

        /// <summary>
        /// Свой узел: тот, откуда управляют, а если управляют не с узла -
        /// единственный свободный. Иначе - <c>null</c>.
        /// </summary>
        public static ModuleDockingNode OwnPort(Vessel vessel)
        {
            Part reference = vessel.GetReferenceTransformPart();
            ModuleDockingNode own = reference != null ? reference.FindModuleImplementing<ModuleDockingNode>() : null;
            if (own != null)
            {
                return own;
            }
            ModuleDockingNode free = null;
            foreach (ModuleDockingNode node in vessel.FindPartModulesImplementing<ModuleDockingNode>())
            {
                if (node.state != null && node.state.StartsWith("Ready", StringComparison.Ordinal))
                {
                    if (free != null)
                    {
                        return null;
                    }
                    free = node;
                }
            }
            return free;
        }

        /// <summary>
        /// Почему стыковку сейчас не начать - ключ строки; <c>null</c> - можно:
        /// в полёте, аппарат управляем, есть двигатели ориентации, цель -
        /// узел другого аппарата не дальше 500 м, скорости почти уравнены, свой
        /// узел ясен.
        /// </summary>
        public static string Blocker()
        {
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (vessel == null)
            {
                return "apFlight";
            }
            if (!vessel.IsControllable)
            {
                return "execNoControl";
            }
            ModuleDockingNode target = TargetPort();
            if (target == null || target.vessel == null || target.vessel == vessel || target.nodeTransform == null)
            {
                return "dckNoTarget";
            }
            ModuleDockingNode own = OwnPort(vessel);
            if (own == null || own.nodeTransform == null)
            {
                return "dckNoPort";
            }
            if (Authority(vessel) <= 0.0)
            {
                return "dckNoRcs";
            }
            if ((target.nodeTransform.position - own.nodeTransform.position).magnitude > MaxDistance)
            {
                return "dckFar";
            }
            if ((target.vessel.obt_velocity - vessel.obt_velocity).magnitude > MaxSpeed)
            {
                return "dckFast";
            }
            return null;
        }

        /// <summary>Начать; <c>null</c> - начали, иначе ключ строки, почему нет.</summary>
        public string Start()
        {
            string blocker = Blocker();
            if (blocker != null)
            {
                return blocker;
            }
            _vessel = FlightGlobals.ActiveVessel;
            _target = TargetPort();
            _targetVessel = _target.vessel;
            _own = OwnPort(_vessel);
            _authority = Authority(_vessel);
            _standoff = 0.0;
            _clear = 0.0;
            Measure();
            _translate = Vector3.zero;
            _attitudeFor = null;
            _rollRate = 0.0;
            Outcome = null;
            _startedAt = Planetarium.GetUniversalTime();
            _recordAt = 0.0;
            _fuelAt = Time.realtimeSinceStartup;
            _fuelWas = Monopropellant();

            _rcsWas = _vessel.ActionGroups[KSPActionGroup.RCS];
            _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            _vessel.ActionGroups.SetGroup(KSPActionGroup.RCS, true);
            _hold.Reset();
            _vessel.OnFlyByWire += Drive;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] стыковка с «{0}»: до узла {1:0.0} м вдоль оси и {2:0.0} поперёк, ожидание {3:0.0} м, "
                + "габарит {4:0.0} м, RCS {5:0.00} м/с², ось {6:0.0}° от нужной, монотопливо {7:0.0}",
                _targetVessel.GetDisplayName(), Axial, Lateral, _standoff, _clear, _authority, Angle, _fuelWas));
            return null;
        }

        /// <summary>Остановить по кнопке: сдвига нет, рычаг в нуле, SAS держит нынешнее положение.</summary>
        public void Stop()
        {
            Finish("dckStopped");
        }

        /// <summary>Смена сцены: аппарата больше нет, только отцепиться.</summary>
        public void Abandon()
        {
            if (_vessel != null)
            {
                Detach();
            }
            _vessel = null;
            Outcome = null;
        }

        public void ClearOutcome()
        {
            if (!Running)
            {
                Outcome = null;
            }
        }

        /// <summary>Каждый кадр: сцепились ли узлы, цель на месте, SAS выключен, группа RCS включена, есть ли у неё топливо.</summary>
        public void Update()
        {
            // Не Running: аппарат, который станция поглотила при стыковке, уже
            // уничтожен (для Unity он null), а итог ещё не подведён (2026-11-02).
            if (ReferenceEquals(_vessel, null))
            {
                return;
            }
            if (_own != null && _target != null && _own.vessel != null && _own.vessel == _target.vessel)
            {
                Finish("dckDone");
                return;
            }
            if (!HighLogic.LoadedSceneIsFlight || FlightGlobals.ActiveVessel != _vessel || TargetPort() != _target
                || _own == null || _own.vessel != _vessel || _target.nodeTransform == null)
            {
                Finish("dckLost");
                return;
            }
            // SAS выключен, пока идёт стыковка: его могли включить, а ось ведёт регулятор.
            if (_vessel.ActionGroups[KSPActionGroup.SAS])
            {
                _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            }
            if (!_vessel.ActionGroups[KSPActionGroup.RCS])
            {
                _vessel.ActionGroups.SetGroup(KSPActionGroup.RCS, true);
            }

            // Рычаг игры - за тягой, как у остальных автопилотов (2026-11-03): Drive держит ноль только в
            // управлении аппарата, а FlightInputHandler каждый шаг заново копирует туда рычаг. Стоял он не в нуле -
            // с отцеплением Drive двигатели заработали бы сами, и у чужого стыковочного узла.
            FlightInputHandler.state.mainThrottle = 0f;

            if (Time.realtimeSinceStartup - _fuelAt > FuelStep)
            {
                _fuelAt = Time.realtimeSinceStartup;
                if (RcsEmpty(_vessel))
                {
                    Finish("dckNoFuel");
                }
            }
        }

        /// <summary>
        /// Поворот - ось своего узла против оси узла цели, крен - запомненный (<see cref="Attitude"/>), его ведёт
        /// регулятор. Сдвиг - по <see cref="Docking.Desired"/>, в команды RCS для <see cref="Drive"/>.
        /// </summary>
        private void Steer(FlightCtrlState state)
        {
            if (_own == null || _target == null || _own.nodeTransform == null
                || _target.nodeTransform == null || _vessel.ReferenceTransform == null)
            {
                return;
            }

            Transform reference = _vessel.ReferenceTransform;
            Vector3 facing = _target.nodeTransform.forward;
            Vector3 ownFacing = _own.nodeTransform.forward;
            Quaternion attitude = Attitude(reference, facing, ownFacing);
            Vec3 nose = V(attitude * Vector3.up);
            Vec3 belly = V(attitude * Vector3.forward);
            _hold.Drive(_vessel, nose, belly, state);
            _rollRate = Math.Max(_rollRate, Math.Abs(_vessel.angularVelocity.y) * 180.0 / Math.PI);

            Measure();
            DockingStage stage;
            double axial, lateral;
            Vector3d offset = _own.nodeTransform.position - _target.nodeTransform.position;
            Vec3 desired = Docking.Desired(V(offset), V(facing), _standoff, _clear, _authority, out stage, out axial, out lateral);
            Stage = stage;
            Vector3d want = new Vector3d(desired.X, desired.Y, desired.Z);
            if (stage == DockingStage.Approach && Angle > AlignAngle)
            {
                // Ось не легла - к узлу не подходить, только держаться на оси.
                Vector3d f = ((Vector3d)facing).normalized;
                want -= f * Vector3d.Dot(want, f);
            }
            Vector3d relative = _vessel.obt_velocity - _targetVessel.obt_velocity;
            Vector3 error = Quaternion.Inverse(reference.rotation) * (Vector3)(want - relative);
            _translate = new Vector3(Command(-error.x), Command(-error.z), Command(-error.y));
            Record(reference, nose, belly);
        }

        /// <summary>
        /// Нужный поворот аппарата: ось своего узла против оси узла цели, крен -
        /// запомненный в осях узла цели, чтобы к касанию узлы не вращались друг
        /// относительно друга. Запоминается кратчайший доворот нынешнего поворота:
        /// при старте, при смене опорной системы («Управлять отсюда») и пока пилот
        /// сам крутит крен - отпустил, держится новый. Ось своего узла берётся
        /// нынешняя: аппарат гнётся, и лечь на ось должен узел, а не опорная деталь.
        /// </summary>
        private Quaternion Attitude(Transform reference, Vector3 facing, Vector3 ownFacing)
        {
            Quaternion port = _target.nodeTransform.rotation;
            if (_attitudeFor != reference || Rolling())
            {
                _attitudeFor = reference;
                _attitude = Quaternion.Inverse(port) * (Quaternion.FromToRotation(ownFacing, -facing) * reference.rotation);
            }
            Quaternion held = port * _attitude;
            return Quaternion.FromToRotation(held * (Quaternion.Inverse(reference.rotation) * ownFacing), -facing) * held;
        }

        /// <summary>Пилот сам крутит крен: клавиши или ось, как считает SAS игры (<c>VesselSAS.CheckRollInput</c>).</summary>
        private static bool Rolling()
        {
            return GameSettings.ROLL_LEFT.GetKey(false) || GameSettings.ROLL_RIGHT.GetKey(false)
                   || Math.Abs(GameSettings.AXIS_ROLL.GetAxis()) > RollInput;
        }

        private float Command(float error)
        {
            return (float)Docking.RcsShare(error, _authority);
        }

        /// <summary>Шаг физики: ориентация, перемещение двигателями ориентации, главный рычаг - ноль.</summary>
        private void Drive(FlightCtrlState state)
        {
            if (!Running)
            {
                return;
            }
            Steer(state);
            state.X = _translate.x;
            state.Y = _translate.y;
            state.Z = _translate.z;
            state.mainThrottle = 0f;
        }

        /// <summary>
        /// С отладкой (<see cref="DebugMode"/>) - строка раз в секунду игрового времени: стадия; где узел, м; скорость, м/с;
        /// ось и крен от нужных, °; ускорение вращения по осям, °/с²; доля момента; вращение, °/с; команда RCS;
        /// монотопливо, единиц; масса, т.
        /// </summary>
        private void Record(Transform reference, Vec3 nose, Vec3 belly)
        {
            double now = Planetarium.GetUniversalTime();
            if (now < _recordAt || !DebugMode.On)
            {
                return;
            }
            _recordAt = now + RecordStep;

            const double deg = 180.0 / Math.PI;
            Vector3d rate = _vessel.angularVelocityD;
            var values = new object[]
            {
                now - _startedAt, Stage, Axial, Lateral, RelativeSpeed, Angle,
                Docking.RollError(V(reference.up), V(reference.forward), nose, belly),
                _hold.Accel.X * deg, _hold.Accel.Y * deg, _hold.Accel.Z * deg,
                _hold.Demand.X, _hold.Demand.Y, _hold.Demand.Z,
                rate.x * deg, rate.y * deg, rate.z * deg,
                _translate.x, _translate.y, _translate.z,
                Monopropellant(), _vessel.totalMass,
            };
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] стыковка: t={0:0.0} {1} вдоль={2:0.00} поперёк={3:0.00} скорость={4:0.00} ось={5:0.0} крен={6:0.0} "
                + "ε={7:0.00}/{8:0.00}/{9:0.00} доля={10:0.00}/{11:0.00}/{12:0.00} ω={13:0.00}/{14:0.00}/{15:0.00} "
                + "сдвиг={16:0.00}/{17:0.00}/{18:0.00} топливо={19:0.0} масса={20:0.00}", values));
        }

        /// <summary>Сколько монотоплива доступно аппарату, единиц - для журнала; аппарата или такого ресурса нет - <c>NaN</c>.</summary>
        private double Monopropellant()
        {
            PartResourceDefinition definition = PartResourceLibrary.Instance != null
                ? PartResourceLibrary.Instance.GetDefinition("MonoPropellant") : null;
            if (definition == null || _vessel == null)
            {
                return double.NaN;
            }
            double amount, capacity;
            _vessel.GetConnectedResourceTotals(definition.id, out amount, out capacity);
            return amount;
        }

        /// <summary>
        /// Топлива нет ни у одного включённого блока RCS: сопло отказало, когда просило и не получило
        /// (<c>ModuleRCS.flameout</c>). Смотрит не на монотопливо: блоки бывают и на другом топливе.
        /// </summary>
        private static bool RcsEmpty(Vessel vessel)
        {
            bool any = false;
            foreach (ModuleRCS rcs in vessel.FindPartModulesImplementing<ModuleRCS>())
            {
                if (rcs.isEnabled && rcs.rcsEnabled)
                {
                    if (!rcs.flameout)
                    {
                        return false;
                    }
                    any = true;
                }
            }
            return any;
        }

        /// <summary>Где свой узел относительно узла цели и как быстро сближаются.</summary>
        private void Measure()
        {
            Vector3d facing = ((Vector3d)_target.nodeTransform.forward).normalized;
            Vector3d offset = _own.nodeTransform.position - _target.nodeTransform.position;
            Axial = Vector3d.Dot(offset, facing);
            Lateral = (offset - facing * Axial).magnitude;
            RelativeSpeed = (_vessel.obt_velocity - _targetVessel.obt_velocity).magnitude;
            Angle = Vector3.Angle(_own.nodeTransform.forward, -_target.nodeTransform.forward);
            if (_standoff <= 0.0 || _clear <= 0.0)
            {
                Sizes(facing);
            }
        }

        /// <summary>
        /// Расстояние ожидания - радиус своего аппарата от узла плюс 5 м, не
        /// меньше 10; габарит цели - как далеко она торчит от оси своего узла,
        /// плюс радиус своего аппарата и запас.
        /// </summary>
        private void Sizes(Vector3d facing)
        {
            Vector3d port = _target.nodeTransform.position;
            double extent = 0.0;
            foreach (Part part in _targetVessel.parts)
            {
                Vector3d d = (Vector3d)part.transform.position - port;
                extent = Math.Max(extent, (d - facing * Vector3d.Dot(d, facing)).magnitude);
            }
            Vector3d own = _own.nodeTransform.position;
            double radius = 0.0;
            foreach (Part part in _vessel.parts)
            {
                radius = Math.Max(radius, ((Vector3d)part.transform.position - own).magnitude);
            }
            _standoff = Math.Max(Docking.MinStandoff, radius + 5.0);
            _clear = extent + radius + Margin;
        }

        /// <summary>Ускорение от двигателей ориентации по одной оси, м/с² (<see cref="Docking.RcsAuthority"/>): только работающие сопла, с ограничением тяги из меню блока.</summary>
        private static double Authority(Vessel vessel)
        {
            double thrust = 0.0;
            foreach (ModuleRCS rcs in vessel.FindPartModulesImplementing<ModuleRCS>())
            {
                if (rcs.isEnabled && rcs.rcsEnabled)
                {
                    thrust += rcs.thrusterPower * rcs.thrustPercentage * 0.01 * AttitudeHold.ActiveNozzles(rcs);
                }
            }
            return Docking.RcsAuthority(thrust, vessel.totalMass);
        }

        private void Finish(string outcome)
        {
            if (_vessel != null)
            {
                Detach();
                if (_vessel == FlightGlobals.ActiveVessel)
                {
                    // С последнего кадра игрок мог тронуть рычаг: Drive его уже не перебьёт.
                    FlightInputHandler.state.mainThrottle = 0f;
                    _vessel.ActionGroups.SetGroup(KSPActionGroup.RCS, _rcsWas);
                    // Регулятор отцеплен: держит SAS, если он есть, - где сейчас.
                    if (_vessel.Autopilot != null && _vessel.Autopilot.SAS != null && _vessel.ReferenceTransform != null
                        && _vessel.Autopilot.CanSetMode(VesselAutopilot.AutopilotMode.StabilityAssist))
                    {
                        _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, true);
                        _vessel.Autopilot.SetMode(VesselAutopilot.AutopilotMode.StabilityAssist);
                        _vessel.Autopilot.SAS.LockRotation(_vessel.ReferenceTransform.rotation);
                        _vessel.Autopilot.SAS.SetTargetOrientation(_vessel.ReferenceTransform.up, false);
                    }
                }
            }
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] стыковка: {0}; вдоль оси {1:0.00} м, поперёк {2:0.00} м, скорость {3:0.00} м/с, "
                + "вращение вокруг носа до {4:0.0}°/с, монотопливо {5:0.0} → {6:0.0}",
                outcome, Axial, Lateral, RelativeSpeed, _rollRate, _fuelWas, Monopropellant()));
            Outcome = outcome;
            _vessel = null;
            _translate = Vector3.zero;
        }

        private void Detach()
        {
            _vessel.OnFlyByWire -= Drive;
        }

        private static Vec3 V(Vector3d v)
        {
            return new Vec3(v.x, v.y, v.z);
        }
    }
}
