using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Вид «Самолёт» подвкладки «Транспорт» (2026-12-11): «Взлететь» с места на полосе, «Удерживать» - взять управление в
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
        private string _approach = "90";

        // 2026-12-15: полоса - два щелчка по земле в виде полёта (порог и дальний конец), как точки у ровера.
        private readonly GroundPicker _ground = new GroundPicker("самолёт");
        private readonly List<SurfaceHit> _marks = new List<SurfaceHit>();
        private readonly List<RoverPoint> _markPoints = new List<RoverPoint>();
        private PlaneRunway _runway;
        private bool _pendingPick, _pendingReset, _pendingLand, _canGround;

        /// <summary>
        /// 2026-12-15 (замечание автора): после «Удерживать» кнопка неактивна, пока значения те же и автопилот идёт; снова
        /// активна после правки полей или «Остановить». Взлёт возможен только с земли: после «Остановить» в воздухе
        /// «Взлететь» была активна.
        /// </summary>
        private string _holdKey;
        private bool _onGround;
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
            if (!Underway)
            {
                _holdKey = null;
            }
            if (!_pilot.Running)
            {
                _status = null;
                return;
            }
            LandPhase? phase = _pilot.Phase;
            if (phase != null)
            {
                _settings = string.Format(CultureInfo.InvariantCulture, T("planeLandSettings"), _pilot.RunwayHeading, _pilot.ApproachSpeed);
                _status = string.Format(CultureInfo.InvariantCulture, T("planeLandStatus"), T("planePhase" + phase.Value),
                    -_pilot.Along, _pilot.Above, _pilot.Speed);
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
            _pendingHold = _pendingPick = _pendingReset = _pendingLand = false;
            _holdKey = null;
            _message = null;
            _ground.Reset();
            _marks.Clear();
            _markPoints.Clear();
            _runway = null;
            _pilot.ForgetHome();
        }

        /// <summary>Выбор полосы щелчками по земле - каждый кадр, при любом состоянии окна.</summary>
        public void Pick(bool shown, bool overWindow)
        {
            _ground.Step(shown, overWindow);
        }

        /// <summary>Поверх вида полёта: крестики у меток полосы и подсказка у курсора. Только читает.</summary>
        public void DrawOverlay(WindowStyles styles, float tipWidth)
        {
            _ground.DrawOverlay(styles, tipWidth, _markPoints);
        }

        /// <summary>Что щёлкнули по земле: две метки - полоса; третий щелчок начинает полосу заново.</summary>
        private void TakeMarks()
        {
            List<SurfaceHit> clicked = _ground.Take();
            if (clicked == null)
            {
                return;
            }
            foreach (SurfaceHit hit in clicked)
            {
                if (_marks.Count >= 2)
                {
                    _marks.Clear();
                    _markPoints.Clear();
                }
                _marks.Add(hit);
                _markPoints.Add(new RoverPoint(hit.Latitude, hit.Longitude));
            }
            Vessel vessel = FlightGlobals.ActiveVessel;
            _runway = _marks.Count == 2 && vessel != null ? new PlaneRunway(vessel.mainBody, _marks[0], _marks[1]) : null;
            _message = null;
            if (_marks.Count == 2 && _ground.Active)
            {
                _ground.Toggle();
            }
        }

        /// <summary>Забыть метки полосы; режим выбора, если он был включён, остаётся.</summary>
        private void ClearMarks()
        {
            _marks.Clear();
            _markPoints.Clear();
            _runway = null;
        }

        /// <summary>Окно на экране: намерения; <paramref name="busy"/> - ключ «сначала остановите».</summary>
        public void Update(string busy)
        {
            _canGround = GroundPicker.CanPick;
            Vessel here = FlightGlobals.ActiveVessel;
            _onGround = here != null && here.LandedOrSplashed;
            if (_pendingReset)
            {
                _pendingReset = false;
                ClearMarks();
            }
            if (_pendingPick)
            {
                _pendingPick = false;
                if (_ground.Active && _marks.Count < 2)
                {
                    // 2026-12-15: отмена выбора бросает и одну поставленную метку, иначе полоса остаётся «наполовину».
                    ClearMarks();
                }
                _ground.Toggle();
            }
            TakeMarks();
            if (_pendingLand)
            {
                _pendingLand = false;
                ApplyLanding(busy);
            }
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

        /// <summary>Своя полоса (два щелчка), а если не задана - откуда взлетели в этом сеансе на этом теле.</summary>
        private PlaneRunway Runway()
        {
            if (_runway != null)
            {
                return _runway;
            }
            PlaneRunway home = _pilot.Home;
            Vessel vessel = FlightGlobals.ActiveVessel;
            return home != null && vessel != null && home.Body == vessel.mainBody ? home : null;
        }

        private void ApplyLanding(string busy)
        {
            double? speed;
            if (busy != null)
            {
                _message = busy;
            }
            else if (Runway() == null)
            {
                _message = "planeNoRunway";
            }
            else if (!Field(_approach, LowestSpeed, HighestSpeed, out speed) || speed == null)
            {
                _message = "planeBadValue";
            }
            else
            {
                _message = _pilot.Land(Runway(), speed.Value);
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
                _holdKey = _message == null ? FieldsKey() : null;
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

        private string FieldsKey()
        {
            return _altitude + "|" + _heading + "|" + _speed;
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
            GUI.enabled = was && !Underway && _onGround;
            if (GUILayout.Button(T("heliGo"), styles.Button))
            {
                _buttons.PressStart();
            }
            // 2026-12-15 (замечание автора): во время посадки «Удерживать» неактивна, снова активна после «Остановить».
            GUI.enabled = was && _pilot.Phase == null && (_holdKey == null || _holdKey != FieldsKey());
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

            DrawLanding(width, styles, unit);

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

        /// <summary>Посадка: полоса двумя щелчками по земле, скорость захода, «Сесть».</summary>
        private void DrawLanding(float width, WindowStyles styles, string unit)
        {
            styles.DrawSeparator();
            GUILayout.Label(T("planeLandNote"), styles.MutedLabel, GUILayout.Width(width));
            _approach = ManeuversTab.DrawField(styles, "planeApproach", T("planeApproach"), _approach, unit, width);
            bool was = GUI.enabled;
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            // 2026-12-15: «Указать полосу» только включала режим, и после двух щелчков кнопка выглядела так же, как
            // до них. Теперь: в режиме выбора кнопка «Отменить выбор» и подсказка, куда щёлкать; когда полоса задана,
            // кнопка выбора неактивна, а «Сбросить полосу» очищает метки.
            GUI.enabled = was && (_ground.Active || (_canGround && _marks.Count < 2));
            if (GUILayout.Button(_ground.Active ? T("planeRunwayCancel") : T("planeRunwayPick"), styles.Button))
            {
                _pendingPick = true;
            }
            GUI.enabled = was && _marks.Count > 0;
            if (GUILayout.Button(T("planeRunwayReset"), styles.Button))
            {
                _pendingReset = true;
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUI.enabled = was;
            if (GUILayout.Button(T("planeLand"), styles.Button))
            {
                _pendingLand = true;
            }
            GUILayout.EndHorizontal();
            PlaneRunway shown = Runway();
            string runway = _ground.Active
                ? T(_marks.Count == 1 ? "planeRunwayOne" : "planeRunwayClick1")
                : shown != null && _runway == null
                ? string.Format(CultureInfo.InvariantCulture, T("planeRunwayHome"), shown.Heading)
                : _runway != null
                ? string.Format(CultureInfo.InvariantCulture, T("planeRunwaySet"), _runway.Heading, _runway.Length)
                : T(_marks.Count == 1 ? "planeRunwayOne" : "planeRunwayNone");
            GUILayout.Label(runway, styles.MutedLabel, GUILayout.Width(width));
        }

        private static string T(string key)
        {
            return ManeuverStrings.T(key);
        }
    }
}
