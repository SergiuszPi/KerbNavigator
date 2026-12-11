using System;
using System.Globalization;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Вид «Самолёт» подвкладки «Транспорт» (2026-12-11): «Взлететь» с места на полосе, «Держать» - взять управление в
    /// воздухе или назначить новые высоту, курс и скорость. Пустое поле - «как сейчас». Отрисовка ставит намерения,
    /// применяет их <see cref="Update"/>, как и вся вкладка.
    /// </summary>
    internal sealed class PlanePage : ICompactPage
    {
        private const double LowestAltitude = 50.0;
        private const double HighestAltitude = 25000.0;
        private const double LowestSpeed = 60.0;
        private const double HighestSpeed = 1500.0;

        private readonly PlanePilot _pilot = new PlanePilot();
        private readonly PilotButtons _buttons = new PilotButtons();
        private readonly Action _collapse;
        private string _altitude = "1000";
        private string _heading = string.Empty;
        private string _speed = "150";
        private bool _pendingHold;
        private string _message;
        private string _status;
        private string _settings;

        public PlanePage(Action collapse)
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
            get { return T("pagePlane"); }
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
            _pilot.Stop();
        }

        public void DrawCompactExtras(float width, WindowStyles styles)
        {
            if (_message != null)
            {
                GUILayout.Label(T(_message), styles.MutedLabel, GUILayout.Width(width));
            }
        }

        /// <summary>Автопилот и надписи - каждый кадр, при любом состоянии окна.</summary>
        public void Run()
        {
            if (_buttons.TakeStop(Underway))
            {
                _pilot.Stop();
            }
            _pilot.Run();
            if (!_pilot.Running)
            {
                _status = null;
                return;
            }
            _settings = string.Format(CultureInfo.InvariantCulture, T("planeSettings"), _pilot.TargetAltitude,
                _pilot.TargetHeading, _pilot.TargetSpeed);
            _status = _pilot.Stage == PlaneStage.Roll
                ? string.Format(CultureInfo.InvariantCulture, T("planeRolling"), _pilot.Speed)
                : string.Format(CultureInfo.InvariantCulture, T("planeStatus"), _pilot.Altitude, _pilot.Heading, _pilot.Speed);
        }

        public void OnSceneChange()
        {
            _pilot.Stop();
            _buttons.Forget();
            _pendingHold = false;
            _message = null;
        }

        /// <summary>Окно на экране: намерения; <paramref name="busy"/> - ключ «сначала остановите».</summary>
        public void Update(string busy)
        {
            if (_pendingHold)
            {
                _pendingHold = false;
                Apply(busy, false);
            }
            if (_buttons.TakeStart(Underway))
            {
                Apply(busy, true);
            }
        }

        private void Apply(string busy, bool takeOff)
        {
            double? altitude, heading, speed;
            if (busy != null)
            {
                _message = busy;
            }
            else if (!Field(_altitude, LowestAltitude, HighestAltitude, out altitude)
                || !Field(_heading, 0.0, 360.0, out heading)
                || !Field(_speed, LowestSpeed, HighestSpeed, out speed))
            {
                _message = "planeBadValue";
            }
            else if (!takeOff)
            {
                _message = _pilot.Hold(altitude, heading, speed);
            }
            else if (altitude == null || speed == null)
            {
                _message = "planeBadValue";
            }
            else
            {
                _message = _pilot.TakeOff(altitude.Value, heading, speed.Value);
            }
        }

        private static bool Field(string text, double lowest, double highest, out double? value)
        {
            value = null;
            if (string.IsNullOrEmpty(text))
            {
                return true;
            }
            double number;
            if (!ManeuversTab.Parse(text, out number) || number < lowest || number > highest)
            {
                return false;
            }
            value = number;
            return true;
        }

        public void Draw(float width, WindowStyles styles, KerbNavigatorLauncher host)
        {
            GUILayout.Label(T("planeNote"), styles.MutedLabel, GUILayout.Width(width));
            GUILayout.Space(4f);

            string unit = T("speed").Replace("{0:N1}", string.Empty).Trim();
            _altitude = ManeuversTab.DrawField(styles, "planeAltitude", T("planeAltitude"), _altitude, "", width);
            _heading = ManeuversTab.DrawField(styles, "planeHeading", T("planeHeading"), _heading, "°", width);
            _speed = ManeuversTab.DrawField(styles, "planeSpeed", T("rvrSpeed"), _speed, unit, width);
            styles.DrawSeparator();

            bool was = GUI.enabled;
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUI.enabled = was && !Underway;
            if (GUILayout.Button(T("heliGo"), styles.Button))
            {
                _buttons.PressStart();
            }
            GUI.enabled = was;
            if (GUILayout.Button(T("planeHold"), styles.Button))
            {
                _pendingHold = true;
            }
            GUI.enabled = was && Underway;
            if (GUILayout.Button(T("stop"), styles.Button))
            {
                _buttons.PressStop();
            }
            GUI.enabled = was;
            if (Underway && GUILayout.Button(T("collapse"), styles.Button))
            {
                _collapse();
            }
            GUILayout.FlexibleSpace();
            ManeuversTab.DrawClose(styles, host);
            GUILayout.EndHorizontal();

            if (_message != null)
            {
                GUILayout.Label(T(_message), styles.MutedLabel, GUILayout.Width(width));
            }
            string line = _status ?? (_message != null || _pilot.Outcome == null ? null : T(_pilot.Outcome));
            if (line != null)
            {
                GUILayout.Label(line, styles.MutedLabel, GUILayout.Width(width));
            }
        }

        private static string T(string key)
        {
            return ManeuverStrings.T(key);
        }
    }
}
