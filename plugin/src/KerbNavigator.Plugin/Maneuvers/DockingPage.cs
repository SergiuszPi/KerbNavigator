using System;
using System.Globalization;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Подвкладка «Стыковка» вкладки Kerb Maneuvers (2026-10-30): узел цели
    /// и до него, «Стыковаться», рядом на ходу - «Остановить» и «Свернуть», - и что
    /// делает автопилот (<see cref="DockingPilot"/>). Полей нет: цель - узел,
    /// выбранный целью игры, свой узел - тот, откуда управляют.
    /// </summary>
    internal sealed class DockingPage : ICompactPage
    {
        private readonly DockingPilot _pilot = new DockingPilot();
        private readonly PilotButtons _buttons = new PilotButtons();

        /// <summary>«Свернуть»: снова компактное окно. Намерение, применяет вкладка.</summary>
        private readonly Action _collapse;

        private string _target;
        private string _hint;
        private string _status;
        private string _message;

        /// <summary>Управляют с клешни: вместо стыковки - захват (2027-01-01). Меняется только в <see cref="Update"/>.</summary>
        private bool _grab;

        public DockingPage(Action collapse)
        {
            _collapse = collapse;
        }

        public bool Running
        {
            get { return _pilot.Running; }
        }

        public bool Underway
        {
            get { return _pilot.Running; }
        }

        /// <summary>Подвкладка сейчас про захват: управляют с клешни, а на ходу - то, что начато.</summary>
        public bool Grabbing
        {
            get { return _pilot.Running ? _pilot.Grabbing : _grab; }
        }

        public string CompactTitle
        {
            get { return T(Grabbing ? "grbTitle" : "dckTitle"); }
        }

        /// <summary>Настроек нет: вместо них - чей узел, сколько до него и относительная скорость.</summary>
        public string CompactSettings
        {
            get { return _target; }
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
                ManeuversTab.StopWarp(_pilot.Grabbing ? "захват" : "стыковка");
            }
        }

        public void DrawCompactExtras(float width, WindowStyles styles)
        {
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
                Debug.LogError("[KerbNavigator] стыковка: " + e);
                _pilot.Stop();
            }
        }

        public void OnSceneChange()
        {
            _pilot.Abandon();
            _buttons.Forget();
            _message = null;
        }

        /// <summary>Окно на экране: нажатие и надписи; <paramref name="busy"/> - ключ «сначала остановите».</summary>
        public void Update(string busy)
        {
            if (_buttons.TakeStart(Underway))
            {
                Begin(busy);
            }
            Refresh(busy);
        }

        /// <summary>Нажата «Стыковаться» или «Захватить»: начать.</summary>
        private void Begin(string busy)
        {
            _message = null;
            if (busy != null)
            {
                _message = T(busy);
                return;
            }
            _pilot.ClearOutcome();
            string blocker = _pilot.Start();
            if (blocker != null)
            {
                _message = T(blocker);
            }
        }

        private void Refresh(string busy)
        {
            _hint = null;
            _target = null;
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            _grab = vessel != null && DockingPilot.OwnClaw(vessel) != null;
            if (Grabbing)
            {
                Vessel target = DockingPilot.TargetVessel();
                if (vessel != null && target != null && target != vessel)
                {
                    _target = string.Format(T("grbInfo"), target.GetDisplayName(),
                        Distance((target.CoMD - vessel.CoMD).magnitude),
                        Speed((target.obt_velocity - vessel.obt_velocity).magnitude));
                }
            }
            else
            {
                ModuleDockingNode port = DockingPilot.TargetPort();
                if (vessel != null && port != null && port.vessel != null && port.vessel != vessel && port.nodeTransform != null)
                {
                    _target = string.Format(T("dckInfo"), port.vessel.GetDisplayName(),
                        Distance((port.nodeTransform.position - vessel.CoMD).magnitude),
                        Speed((port.vessel.obt_velocity - vessel.obt_velocity).magnitude));
                }
            }
            if (!_pilot.Running)
            {
                string blocker = DockingPilot.Blocker();
                _hint = busy != null ? T(busy) : blocker != null ? T(blocker) : null;
            }
            _status = Status();
            // После захвата клешня занята, и «сначала отпустите» сразу под «Объект захвачен» сбивало бы с толку.
            if (_status != null && _hint != null && _hint != _status && _pilot.Outcome != "grbDone")
            {
                _status += "\n" + _hint;
            }
        }

        private string Status()
        {
            if (_pilot.Running)
            {
                bool grab = _pilot.Grabbing;
                // У захвата «узел» лежит под поверхностью - показываем расстояние до неё самой.
                double axial = grab ? Grab.ToSurface(_pilot.Axial) : _pilot.Axial;
                string line;
                switch (_pilot.Stage)
                {
                    case DockingStage.Back:
                        line = string.Format(T(grab ? "grbBack" : "dckBack"), Distance(_pilot.Lateral));
                        break;
                    case DockingStage.Around:
                        line = string.Format(T(grab ? "grbAround" : "dckAround"), Distance(-_pilot.Axial));
                        break;
                    case DockingStage.Align:
                        line = string.Format(T(grab ? "grbAlign" : "dckAlign"), Distance(_pilot.Lateral), Distance(axial));
                        break;
                    default:
                        line = string.Format(T(grab ? "grbApproach" : "dckApproach"), Distance(axial), Distance(_pilot.Lateral));
                        break;
                }
                line += " " + string.Format(T("dckSpeed"), Speed(_pilot.RelativeSpeed));
                if (_pilot.Angle > 3.0)
                {
                    line += " " + string.Format(T(grab ? "grbTurn" : "dckTurn"), _pilot.Angle.ToString("0.0", Numbers) + "°");
                }
                if (grab && _pilot.Arming)
                {
                    line += " " + T("grbArming");
                }
                return line;
            }
            return _pilot.Outcome != null ? T(_pilot.Outcome) : _message;
        }

        /// <summary>Расстояние: до 10 км - в метрах с десятыми, дальше - в километрах.</summary>
        private static string Distance(double meters)
        {
            return Math.Abs(meters) < 10000.0
                ? string.Format(Numbers, T("meters").Replace("{0:N0}", "{0:N1}"), meters)
                : ManeuversTab.Km(meters);
        }

        private static string Speed(double value)
        {
            return string.Format(Numbers, T("speed").Replace("{0:N1}", "{0:N2}"), value);
        }

        private static NumberFormatInfo Numbers
        {
            get { return KerbNavigator.Domain.Atlas.AtlasText.Numbers(KerbNavigator.Atlas.AtlasTab.Language); }
        }

        public void Draw(float width, WindowStyles styles, KerbNavigatorLauncher host)
        {
            bool grab = Grabbing;
            GUILayout.Label(T(grab ? "grbTitle" : "dckTitle"), styles.SectionHeader, GUILayout.Width(width));
            if (grab)
            {
                // Просьба автора (2027-01-01): окно само говорит, что режим сменился.
                GUILayout.Label(T("grbMode"), styles.Paragraph, GUILayout.Width(width));
            }
            if (_target != null)
            {
                GUILayout.Label(_target, styles.Paragraph, GUILayout.Width(width));
            }
            GUILayout.Space(4f);
            GUILayout.Label(T(grab ? "grbNote" : "dckNote"), styles.MutedLabel, GUILayout.Width(width));

            string line = _status ?? (_pilot.Running ? null : _hint);
            if (line != null)
            {
                GUILayout.Label(line, styles.MutedLabel, GUILayout.Width(width));
            }
        }

        private static string T(string key)
        {
            return ManeuverStrings.T(key);
        }

        /// <summary>Ряд кнопок внизу окна, под прокруткой, во всю ширину (2026-12-22, просьба автора): «Закрыть» - по правому краю ярлыков.</summary>
        public void DrawFooter(float width, WindowStyles styles, KerbNavigatorLauncher host)
        {
            bool was = GUI.enabled;
            styles.DrawSeparator();
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUI.enabled = was && PilotButtons.CanStart(Underway, _hint);
            if (GUILayout.Button(T(Grabbing ? "grbGo" : "dckGo"), styles.FooterButton))
            {
                _buttons.PressStart();
            }
            GUI.enabled = was;
            if (Underway)
            {
                if (ManeuversTab.DrawStop(styles, host))
                {
                    _buttons.PressStop();
                }
                if (GUILayout.Button(T("collapse"), styles.FooterButton))
                {
                    _collapse();
                }
            }
            GUILayout.FlexibleSpace();
            ManeuversTab.DrawClose(styles, host);
            GUILayout.EndHorizontal();
        }
    }
}
