using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Подвкладка «Сближение» вкладки Kerb Maneuvers (2026-10-30): цель и до
    /// неё, «Подойти на» - расстояние подхода, 50 м, - и что делает автопилот
    /// (<see cref="RendezvousPilot"/>). Цель - цель игры, на карте или прицелом
    /// в Kerb Spacecrafts Finder. Исполнитель узла общий с «Построить манёвр»:
    /// его ход дописывается к строке шага.
    /// <para>
    /// С 2026-11-01 (просьба автора) - по этапам: «Сблизиться» раскладывает
    /// сближение на этапы с ценой и сроком (<see cref="RendezvousPilot.Stages"/>),
    /// под ними - «Выполнить» и «Выполнить все этапы».
    /// «Выполнить» исполняет следующий этап; с галочкой - все подряд, как
    /// прежде «Сблизиться». Список пересчитывается от настоящего положения,
    /// когда автопилот берётся за этап и когда останавливается.
    /// </para>
    /// <para>
    /// «Остановить» и «Свернуть» (2026-11-03) - в ряду с «Сблизиться», над этапами, а не под ними:
    /// этапы на ходу пересчитываются и кнопка прыгала бы, а план, который перестал считаться
    /// (<see cref="RendezvousPilot.PlanBlocker"/>), прятал её вместе с собой, хотя автопилот работал.
    /// </para>
    /// <para>
    /// «Напомнить» (2026-11-10, просьба автора) - под рядом с «Сблизиться», если снята «Выполнить все этапы», а до манёвра
    /// следующего этапа больше двух минут: пауза игры за минуту до начала манёвра (<see cref="NodeReminder"/>). Пока этап
    /// ждёт разгона - к его узлу; с 2026-11-11 и между этапами (автор: «была во время первого этапа, а после нет»), к
    /// следующему этапу по плану (<see cref="NextStage"/>): его узла ещё нет. Кнопка общая с «Построить манёвр» и
    /// компактным окном (<see cref="RemindButton"/>).
    /// </para>
    /// </summary>
    internal sealed class RendezvousPage : ICompactPage
    {
        private readonly RendezvousPilot _pilot;

        /// <summary>«Свернуть»: снова компактное окно. Намерение, применяет вкладка.</summary>
        private readonly Action _collapse;

        /// <summary>«Напомнить» - общая с «Построить манёвр»: к узлу этапа, пока он ждёт разгона.</summary>
        private readonly RemindButton _remind;

        /// <summary>Поле «Подойти на», м - строка как набрана. Пишет отрисовка, читает Update.</summary>
        private string _standoff = "50";

        private bool _pendingPlan;
        private readonly PilotButtons _buttons = new PilotButtons();
        private bool? _pendingAll;
        private string _target;
        private string _hint;
        private string _planHint;
        private string _status;
        private string _message;
        private string _compactSettings;

        // --- Этапы: посчитаны «Сблизиться» для этого аппарата и этой цели.
        // Строки - заново в каждом Update: сроки идут.
        private List<RendezvousPlan> _stages;
        private Vessel _stagesVessel;
        private Vessel _stagesTarget;
        private double _stagesStandoff;
        private readonly List<string> _stageLines = new List<string>();
        private bool _wasRunning;
        private int _shownSteps;

        public RendezvousPage(ManeuverExecutor executor, Action collapse, RemindButton remind)
        {
            _pilot = new RendezvousPilot(executor);
            // «Выполнить все этапы» включена сразу (2026-11-03, просьба автора).
            _pilot.All = true;
            _collapse = collapse;
            _remind = remind;
        }

        public bool Running
        {
            get { return _pilot.Running; }
        }

        /// <summary>«Выполнить все этапы»: с ней «Напомнить» нет (2026-11-10, просьба автора).</summary>
        public bool All
        {
            get { return _pilot.All; }
        }

        /// <summary>
        /// Следующий этап, пока автопилот стоит между этапами, - к нему «Напомнить» по плану, без узла (2026-11-11).
        /// <c>null</c> - автопилот идёт, этапы не посчитаны или сближение не нужно и не сходится. Первым в списке -
        /// следующий: список пересчитывается от нынешнего положения, когда автопилот останавливается (<see cref="Follow"/>).
        /// </summary>
        public RendezvousPlan NextStage
        {
            get
            {
                if (_pilot.Running || _stages == null || _stages.Count == 0)
                {
                    return null;
                }
                RendezvousPlan first = _stages[0];
                return first.Step == RendezvousStep.Done || first.Step == RendezvousStep.Failed
                    ? null
                    : first;
            }
        }

        /// <summary>
        /// Что делает этап - для названия будильника «аппарат -> этап» (2026-11-11, просьба автора: коротко, чтобы строка
        /// читалась целиком): готовые названия этапов из списка, «Переход по Гоману».
        /// </summary>
        public static string StageText(RendezvousStep step)
        {
            return T(StageName(step));
        }

        /// <summary>Этап, узел которого сейчас исполняется.</summary>
        public RendezvousStep Step
        {
            get { return _pilot.Step; }
        }

        public bool Underway
        {
            get { return _pilot.Running; }
        }

        public string CompactTitle
        {
            get { return T("rdvTitle"); }
        }

        public string CompactSettings
        {
            get { return _compactSettings; }
        }

        public string CompactStatus
        {
            get { return _status; }
        }

        public void StopUnderway()
        {
            if (_pilot.Running)
            {
                _pilot.Stop();
                ManeuversTab.StopWarp("сближение");
            }
        }

        /// <summary>Единственная настройка сближения, которую автопилот читает на ходу.</summary>
        public void DrawCompactExtras(float width, WindowStyles styles)
        {
            bool all = styles.Check(_pilot.All, T("rdvAll"), width);
            if (all != _pilot.All)
            {
                _pendingAll = all;
            }
        }

        /// <summary>Автопилот - каждый кадр, при любом состоянии окна.</summary>
        public void Run()
        {
            try
            {
                if (_buttons.TakeStop(Underway))
                {
                    StopUnderway();
                }
                _pilot.Update();
            }
            catch (Exception e)
            {
                Debug.LogError("[KerbNavigator] сближение: " + e);
                _pilot.Stop();
            }
        }

        public void OnSceneChange()
        {
            _pilot.Abandon();
            _pendingPlan = false;
            _buttons.Forget();
            _pendingAll = null;
            _message = null;
            _stages = null;
        }

        /// <summary>
        /// Окно на экране: нажатия и надписи. <paramref name="busy"/> - ключ
        /// «сначала остановите» другого автопилота или исполнителя;
        /// <paramref name="execStatus"/> - ход исполнителя; <paramref name="duration"/> -
        /// срок по календарю игры.
        /// </summary>
        public void Update(string busy, string execStatus, Func<double, string> duration)
        {
            if (_pendingAll.HasValue)
            {
                _pilot.All = _pendingAll.Value;
                _pendingAll = null;
            }
            if (_pendingPlan)
            {
                _pendingPlan = false;
                Plan();
            }
            if (_buttons.TakeStart(Underway))
            {
                Execute(busy);
            }
            Follow();
            Refresh(busy, execStatus, duration);
        }

        /// <summary>Нажата «Сблизиться»: этапы наперёд - от нынешнего положения, без исполнения.</summary>
        private void Plan()
        {
            _message = null;
            double standoff;
            string error = Standoff(out standoff);
            if (error != null)
            {
                _message = error;
                return;
            }
            _pilot.ClearOutcome();
            Replan(standoff);
            if (_stages == null)
            {
                string blocker = RendezvousPilot.PlanBlocker();
                _message = blocker != null ? T(blocker) : null;
            }
        }

        private void Replan(double standoff)
        {
            _stages = RendezvousPilot.Stages(standoff);
            _stagesVessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            _stagesTarget = RendezvousPilot.TargetVessel();
            _stagesStandoff = standoff;
        }

        /// <summary>Нажата «Выполнить» - следующий этап.</summary>
        private void Execute(string busy)
        {
            _message = null;
            if (busy != null)
            {
                _message = T(busy);
                return;
            }
            double standoff;
            string error = Standoff(out standoff);
            if (error != null)
            {
                _message = error;
                return;
            }
            _pilot.ClearOutcome();
            string blocker = _pilot.Start(standoff);
            if (blocker != null)
            {
                _message = T(blocker);
                return;
            }
            _stagesStandoff = standoff;
        }

        /// <summary>
        /// Этапы - за положением: сменились аппарат или цель, а автопилот стоит -
        /// список забывается; автопилот взялся за этап или остановился - список
        /// заново от нынешнего положения: первым в нём - исполняемый этап.
        /// </summary>
        private void Follow()
        {
            bool running = _pilot.Running;
            bool changed = running != _wasRunning || _pilot.Steps != _shownSteps;
            _wasRunning = running;
            _shownSteps = _pilot.Steps;
            if (_stages == null)
            {
                return;
            }
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (!running && (vessel != _stagesVessel || RendezvousPilot.TargetVessel() != _stagesTarget))
            {
                _stages = null;
                return;
            }
            if (changed)
            {
                Replan(_stagesStandoff);
            }
        }

        /// <summary>Расстояние подхода из поля, м; <c>null</c> - разобрано, иначе надпись, что не так.</summary>
        private string Standoff(out double standoff)
        {
            if (!ManeuversTab.Parse(_standoff, out standoff) || standoff < Rendezvous.MinStandoff
                || standoff > Rendezvous.MaxStandoff)
            {
                return T("rdvBadStandoff");
            }
            return null;
        }

        private void Refresh(string busy, string execStatus, Func<double, string> duration)
        {
            _hint = null;
            _planHint = null;
            _target = null;
            if (!_pilot.Running)
            {
                double standoff;
                string field = Standoff(out standoff);
                _planHint = field ?? Key(RendezvousPilot.PlanBlocker());
                _hint = field ?? (busy != null ? T(busy) : Key(RendezvousPilot.Blocker()));
                Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
                Vessel target = RendezvousPilot.TargetVessel();
                if (vessel != null && target != null && target != vessel && target.orbit != null && vessel.orbit != null
                    && target.orbit.referenceBody == vessel.orbit.referenceBody)
                {
                    double distance, speed;
                    RendezvousPilot.Relative(vessel, target, out distance, out speed);
                    _target = string.Format(T("rdvInfo"), target.GetDisplayName(), Distance(distance), Speed(speed));
                }
            }
            StageLines(duration);

            // Почему кнопка бледна: до этапов - «Сблизиться», с ними - «Выполнить».
            string why = _stages != null ? _hint : _planHint;
            _status = Status(execStatus, duration);
            if (_status != null && why != null && why != _status)
            {
                _status += "\n" + why;
            }
            else if (_status == null && !_pilot.Running)
            {
                _status = why;
            }
            _compactSettings = _pilot.Running
                ? string.Format(T("rdvCompact"), _pilot.TargetName, Distance(_stagesStandoff))
                : null;
        }

        /// <summary>
        /// Строки этапов: номер, что, через сколько, Δv; под ними - всего. Цель
        /// уже рядом - одна строка; план дальше не сходится - почему; этапов
        /// больше, чем считается наперёд, - что дальше по месту.
        /// </summary>
        private void StageLines(Func<double, string> duration)
        {
            _stageLines.Clear();
            if (_stages == null || _stages.Count == 0)
            {
                return;
            }
            double now = Planetarium.GetUniversalTime();
            double total = 0.0;
            int number = 0;
            foreach (RendezvousPlan stage in _stages)
            {
                if (stage.Step == RendezvousStep.Done)
                {
                    break;
                }
                if (stage.Step == RendezvousStep.Failed)
                {
                    _stageLines.Add(T(stage.Trouble == PlanTrouble.NeedClosed ? "rdvNotOrbit"
                        : stage.Trouble == PlanTrouble.TargetOpen ? "rdvTargetOpen"
                        : stage.Trouble == PlanTrouble.BelowSurface ? "rdvBelowSurface" : "rdvStagesFailed"));
                    break;
                }
                number++;
                double dv = stage.Node.DeltaV.Length;
                total += dv;
                _stageLines.Add(string.Format(T("rdvStageLine"), number, T(StageName(stage.Step)),
                    duration(Math.Max(0.0, stage.Node.Time - now)), Speed(dv)));
            }
            if (number == 0)
            {
                if (_stageLines.Count == 0)
                {
                    _stageLines.Add(T("rdvStagesNone"));
                }
                return;
            }
            RendezvousStep last = _stages[_stages.Count - 1].Step;
            if (last != RendezvousStep.Done && last != RendezvousStep.Failed)
            {
                _stageLines.Add(T("rdvStagesMore"));
            }
            _stageLines.Add(string.Format(T("rdvStagesTotal"), Speed(total)));
        }

        private static string StageName(RendezvousStep step)
        {
            switch (step)
            {
                case RendezvousStep.Plane:
                    return "rdvNamePlane";
                case RendezvousStep.Phasing:
                    return "rdvNamePhasing";
                case RendezvousStep.Transfer:
                    return "rdvNameTransfer";
                case RendezvousStep.Correct:
                    return "rdvNameCorrect";
                case RendezvousStep.Match:
                    return "rdvNameMatch";
                case RendezvousStep.Final:
                    return "rdvNameFinal";
                default:
                    return "rdvNameClose";
            }
        }

        private static string Key(string key)
        {
            return key != null ? T(key) : null;
        }

        private string Status(string execStatus, Func<double, string> duration)
        {
            if (_pilot.Running)
            {
                string line;
                double now = Planetarium.GetUniversalTime();
                switch (_pilot.Step)
                {
                    case RendezvousStep.Plane:
                        line = string.Format(T("rdvPlane"), _pilot.Inclination.ToString("0.00", Numbers) + "°");
                        break;
                    case RendezvousStep.Phasing:
                        line = T("rdvPhasing");
                        break;
                    case RendezvousStep.Transfer:
                        line = string.Format(T("rdvTransfer"), duration(_pilot.Meet - now));
                        break;
                    case RendezvousStep.Correct:
                        line = string.Format(T("rdvCorrect"), Distance(_pilot.Miss));
                        break;
                    case RendezvousStep.Match:
                        line = T("rdvMatch");
                        break;
                    case RendezvousStep.Final:
                        line = string.Format(T("rdvFinal"), Distance(_pilot.Standoff));
                        break;
                    default:
                        line = T("rdvClose");
                        break;
                }
                line += " " + string.Format(T("rdvState"), _pilot.TargetName, Distance(_pilot.Distance),
                    Speed(_pilot.RelativeSpeed));
                return execStatus != null ? line + "\n" + execStatus : line;
            }

            switch (_pilot.Outcome)
            {
                case null:
                    return _message;
                case "rdvDone":
                case "rdvStage":
                    return string.Format(T(_pilot.Outcome), Distance(_pilot.Distance), Speed(_pilot.RelativeSpeed));
                case "rdvExec":
                    return string.Format(T("rdvExec"), _pilot.ExecError != null
                        ? string.Format(T(_pilot.ExecError), Speed(_pilot.ExecRemaining))
                        : string.Empty);
                default:
                    return T(_pilot.Outcome);
            }
        }

        /// <summary>Расстояние: до 10 км - в метрах, дальше - в километрах с десятыми.</summary>
        private static string Distance(double meters)
        {
            return Math.Abs(meters) < 10000.0
                ? string.Format(Numbers, T("meters"), meters)
                : ManeuversTab.Km(meters);
        }

        /// <summary>Встают ли в ряд все пять кнопок хода: «Сблизиться», «Напомнить», «Остановить», «Свернуть», «Закрыть».</summary>
        private static bool RowFits(WindowStyles styles, float width)
        {
            GUIStyle button = styles.Button;
            float sum = 0f;
            foreach (string key in new[] { "rdvGo", "remind", "stop", "collapse", "close" })
            {
                sum += button.CalcSize(new GUIContent(T(key))).x + button.margin.horizontal;
            }
            return sum <= width;
        }

        private static string Speed(double value)
        {
            return string.Format(Numbers, T("speed"), value);
        }

        private static NumberFormatInfo Numbers
        {
            get { return KerbNavigator.Domain.Atlas.AtlasText.Numbers(KerbNavigator.Atlas.AtlasTab.Language); }
        }

        public void Draw(float width, WindowStyles styles, KerbNavigatorLauncher host)
        {
            GUILayout.Label(T("rdvTitle"), styles.SectionHeader, GUILayout.Width(width));
            if (_target != null)
            {
                GUILayout.Label(_target, styles.Paragraph, GUILayout.Width(width));
            }

            bool was = GUI.enabled;
            GUI.enabled = was && !_pilot.Running;
            string unit = T("meters").Replace("{0:N0}", string.Empty).Trim();
            _standoff = ManeuversTab.DrawField(styles, "rdvStandoff", T("rdvStandoff"), _standoff, unit, width);
            GUI.enabled = was;

            GUILayout.Space(4f);
            GUILayout.Label(T("rdvNote"), styles.MutedLabel, GUILayout.Width(width));
            styles.DrawSeparator();

            // «Напомнить» - в одном ряду с остальными кнопками (2026-12-09, просьба автора; прежде - своим рядом
            // под ними). На ходу кнопок пять, по-русски около 580 точек при 560 у окна: тогда бледную на ходу
            // «Сблизиться» не рисуем, чтобы ряд не вылез за край. Есть ли «Напомнить», решает вкладка
            // (ManeuversTab.RemindTarget).
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            if (!(Underway && _remind.Visible && !RowFits(styles, width)))
            {
                GUI.enabled = was && !_pilot.Running && _planHint == null;
                if (GUILayout.Button(T("rdvGo"), styles.Button))
                {
                    _pendingPlan = true;
                }
                GUI.enabled = was;
            }
            _remind.DrawInline(styles);
            if (Underway)
            {
                if (ManeuversTab.DrawStop(styles, host))
                {
                    _buttons.PressStop();
                }
                if (GUILayout.Button(T("collapse"), styles.Button))
                {
                    _collapse();
                }
            }
            GUILayout.FlexibleSpace();
            ManeuversTab.DrawClose(styles, host);
            GUILayout.EndHorizontal();

            if (_stages != null)
            {
                GUILayout.Space(4f);
                foreach (string stage in _stageLines)
                {
                    GUILayout.Label(stage, styles.Paragraph, GUILayout.Width(width));
                }
                GUILayout.Space(4f);
                GUILayout.BeginHorizontal(GUILayout.Width(width));
                GUI.enabled = was && PilotButtons.CanStart(Underway, _hint);
                if (GUILayout.Button(T("rdvRun"), styles.Button))
                {
                    _buttons.PressStart();
                }
                GUI.enabled = was;
                GUILayout.Space(12f);
                bool all = styles.Check(_pilot.All, T("rdvAll"), width);
                if (all != _pilot.All)
                {
                    _pendingAll = all;
                }
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }

            if (_status != null)
            {
                GUILayout.Label(_status, styles.MutedLabel, GUILayout.Width(width));
            }
            _remind.DrawLine(styles, width);
        }

        private static string T(string key)
        {
            return ManeuverStrings.T(key);
        }
    }
}
