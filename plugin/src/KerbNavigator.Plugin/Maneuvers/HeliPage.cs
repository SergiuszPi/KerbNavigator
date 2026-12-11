using System;
using System.Globalization;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Вид «Вертолёт» подвкладки «Транспорт» (2026-12-11): высота, «Взлететь», на ходу «Сесть». Отрисовка ставит
    /// намерения, применяет их <see cref="Update"/>, как и вся вкладка. «Остановить» компактного окна - та же «Сесть»:
    /// выключить автопилот в воздухе - уронить.
    /// </summary>
    internal sealed class HeliPage : ICompactPage
    {
        private const double LowestHeight = 2.0;
        private const double HighestHeight = 500.0;

        private readonly HeliPilot _pilot = new HeliPilot();
        private readonly PilotButtons _buttons = new PilotButtons();
        private readonly Action _collapse;
        private string _height = "10";
        private string _seenHeight = "10";
        private string _message;
        private string _status;
        private string _settings;

        public HeliPage(Action collapse)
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

        public string CompactTitle
        {
            get { return T("pageHeli"); }
        }

        public string CompactSettings
        {
            get { return _settings; }
        }

        public string CompactStatus
        {
            get { return _status; }
        }

        public void StopUnderway()
        {
            _pilot.Land();
        }

        public void DrawCompactExtras(float width, WindowStyles styles)
        {
        }

        /// <summary>Автопилот и надписи - каждый кадр, при любом состоянии окна.</summary>
        public void Run()
        {
            if (_buttons.TakeStop(Underway))
            {
                StopUnderway();
            }
            _pilot.Run();
            _status = _pilot.Running ? Status() : null;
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
            if (_height != _seenHeight)
            {
                _seenHeight = _height;
                _message = null;
            }
            if (!_buttons.TakeStart(Underway))
            {
                return;
            }
            double height;
            string blocker = busy;
            if (blocker == null && (!ManeuversTab.Parse(_height, out height) || height < LowestHeight || height > HighestHeight))
            {
                blocker = "heliBadHeight";
            }
            if (blocker == null)
            {
                ManeuversTab.Parse(_height, out height);
                blocker = _pilot.Start(height);
                _settings = string.Format(CultureInfo.InvariantCulture, "{0}: {1:0}", T("heliHeight"), height);
            }
            _message = blocker;
        }

        public void Draw(float width, WindowStyles styles, KerbNavigatorLauncher host)
        {
            GUILayout.Label(T("heliNote"), styles.MutedLabel, GUILayout.Width(width));
            GUILayout.Space(4f);
            _height = ManeuversTab.DrawField(styles, "heliHeight", T("heliHeight"), _height, "", width);
            styles.DrawSeparator();

            bool was = GUI.enabled;
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUI.enabled = was && !Underway;
            if (GUILayout.Button(T("heliGo"), styles.Button))
            {
                _buttons.PressStart();
            }
            GUI.enabled = was;
            if (Underway)
            {
                if (GUILayout.Button(T("heliLand"), styles.Button))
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

            string line = _status;
            if (line == null)
            {
                string key = _message ?? _pilot.Outcome;
                line = key == null ? null : T(key);
            }
            if (line != null)
            {
                GUILayout.Label(line, styles.MutedLabel, GUILayout.Width(width));
            }
        }

        private string Status()
        {
            string key;
            switch (_pilot.Stage)
            {
                case HeliStage.SpinUp:
                    return string.Format(CultureInfo.InvariantCulture, T("heliSpinUp"), _pilot.Rpm, _pilot.RpmLimit);
                case HeliStage.SpinDown:
                    return string.Format(CultureInfo.InvariantCulture, T("heliSpinDown"), _pilot.Rpm);
                case HeliStage.CalibrateZero:
                case HeliStage.CalibrateStep:
                    return T("heliCalibrating");
                case HeliStage.Land:
                    key = "heliLanding";
                    break;
                case HeliStage.Settle:
                    return T("heliSettling");
                default:
                    key = Math.Abs(_pilot.TargetHeight - _pilot.Height) < 0.5 ? "heliHovering" : "heliClimbing";
                    break;
            }
            return string.Format(CultureInfo.InvariantCulture, T(key), _pilot.Height, _pilot.TargetHeight, _pilot.Drift);
        }

        private static string T(string key)
        {
            return ManeuverStrings.T(key);
        }
    }
}
