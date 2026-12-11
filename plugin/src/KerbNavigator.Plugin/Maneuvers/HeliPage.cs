using System;
using System.Globalization;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Вид «Вертолёт» подвкладки «Транспорт» (2026-12-11): высота, «Взлететь», на ходу «Сесть», точка перелёта и
    /// «Лететь». Отрисовка ставит
    /// намерения, применяет их <see cref="Update"/>, как и вся вкладка. «Остановить» компактного окна - та же «Сесть»:
    /// выключить автопилот в воздухе - уронить.
    /// </summary>
    internal sealed class HeliPage : ICompactPage
    {
        private const double LowestHeight = 2.0;
        private const double HighestHeight = 500.0;
        private const double LowestSpeed = 1.0;
        private const double HighestSpeed = 30.0;

        /// <summary>Не долетая до цели-аппарата, м: сесть на него - сломать обоих.</summary>
        private const double ShortOfTarget = 20.0;

        private readonly HeliPilot _pilot = new HeliPilot();
        private readonly PilotButtons _buttons = new PilotButtons();
        private readonly Action _collapse;
        private readonly SurfacePicker _picker = new SurfacePicker("вертолёт");
        private string _speed = "10";
        private string _latitude = string.Empty;
        private string _longitude = string.Empty;
        private string _targetName;
        private bool _canPick, _pendingPick, _pendingFromTarget, _pendingFly;
        private string _height = "10";
        private string _seen = string.Empty;
        private string _message;
        private string _status;
        private string _settings;
        private string _heightSettings;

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
            _picker.Reset();
            _pendingPick = _pendingFromTarget = _pendingFly = false;
        }

        /// <summary>Выбор точки на карте - каждый кадр; в полёте тоже можно: туда и полетит по «Лететь».</summary>
        public void Pick(bool shown, bool overWindow)
        {
            _picker.Step(shown, overWindow);
        }

        /// <summary>На карте: метка точки перелёта, а пока её выбирают - подсказка у курсора. Только читает.</summary>
        public void DrawOverlay(WindowStyles styles, float tipWidth)
        {
            _picker.DrawTip(styles, tipWidth);
            if (Event.current.type != EventType.Repaint || !MapView.MapIsEnabled || !_pilot.Running || !_pilot.ToPoint)
            {
                return;
            }
            Camera camera = PlanetariumCamera.Camera;
            CelestialBody body = FlightGlobals.ActiveVessel != null ? FlightGlobals.ActiveVessel.mainBody : null;
            if (camera == null || body == null)
            {
                return;
            }
            HeliGoal goal = _pilot.Goal;
            Vector3d world = body.GetWorldSurfacePosition(goal.Latitude, goal.Longitude,
                body.TerrainAltitude(goal.Latitude, goal.Longitude, !body.ocean));
            Vector3d eye = ScaledSpace.ScaledToLocalSpace(camera.transform.position) - body.position;
            Vector3d at = world - body.position;
            Vector3 screen = camera.WorldToScreenPoint(ScaledSpace.LocalToScaledSpace(world));
            if (screen.z > 0f && SurfacePick.Visible(new Vec3(at.x, at.y, at.z), new Vec3(eye.x, eye.y, eye.z)))
            {
                RoverPage.DrawMark(new Vector2(screen.x, Screen.height - screen.y), 1, styles);
            }
        }

        /// <summary>Окно на экране: намерения и надписи; <paramref name="busy"/> - ключ «сначала остановите».</summary>
        public void Update(string busy)
        {
            Vessel target = LandingPage.LandedTarget();
            _targetName = target != null ? target.GetDisplayName() : null;
            _canPick = SurfacePicker.CanPick;
            if (_pendingPick)
            {
                _pendingPick = false;
                _picker.Toggle();
            }
            if (_pendingFromTarget)
            {
                _pendingFromTarget = false;
                FromTarget(target);
            }
            SurfaceHit? picked = _picker.Take();
            if (picked.HasValue)
            {
                _latitude = ManeuversTab.Number(picked.Value.Latitude, "0.0000");
                _longitude = ManeuversTab.Number(picked.Value.Longitude, "0.0000");
            }
            string entered = _height + "|" + _speed + "|" + _latitude + "|" + _longitude;
            if (entered != _seen)
            {
                _seen = entered;
                _message = null;
            }
            string pickMessage = _picker.TakeMessage();
            if (pickMessage != null)
            {
                _message = pickMessage;
            }

            if (_pendingFly)
            {
                _pendingFly = false;
                Fly();
            }
            if (!_buttons.TakeStart(Underway))
            {
                return;
            }
            double height = 0.0;
            HeliGoal? goal = null;
            string blocker = busy;
            if (blocker == null && (!ManeuversTab.Parse(_height, out height) || height < LowestHeight || height > HighestHeight))
            {
                blocker = "heliBadHeight";
            }
            if (blocker == null)
            {
                blocker = ReadGoal(out goal);
            }
            if (blocker == null)
            {
                blocker = _pilot.Start(height, goal);
                _heightSettings = string.Format(CultureInfo.InvariantCulture, "{0}: {1:0}", T("heliHeight"), height);
                Settings(goal);
            }
            _message = blocker;
        }

        /// <summary>«Лететь»: новая точка тому, кто уже в воздухе.</summary>
        private void Fly()
        {
            HeliGoal? goal;
            string blocker = ReadGoal(out goal);
            if (blocker == null && !goal.HasValue)
            {
                blocker = "heliBadPoint";
            }
            if (blocker == null)
            {
                _pilot.FlyTo(goal.Value);
                Settings(goal);
            }
            _message = blocker;
        }

        private void Settings(HeliGoal? goal)
        {
            _settings = goal.HasValue
                ? string.Format(CultureInfo.InvariantCulture, "{0}; {1:0.0000}, {2:0.0000}", _heightSettings,
                    goal.Value.Latitude, goal.Value.Longitude)
                : _heightSettings;
        }

        /// <summary>Точка из полей: обе координаты пусты - точки нет; иначе ключ строки, что не так, или <c>null</c>.</summary>
        private string ReadGoal(out HeliGoal? goal)
        {
            goal = null;
            if (string.IsNullOrEmpty(_latitude) && string.IsNullOrEmpty(_longitude))
            {
                return null;
            }
            double latitude, longitude, speed;
            if (!ManeuversTab.Parse(_latitude, out latitude) || Math.Abs(latitude) > 90.0
                || !ManeuversTab.Parse(_longitude, out longitude) || longitude < -180.0 || longitude > 360.0)
            {
                return "heliBadPoint";
            }
            if (!ManeuversTab.Parse(_speed, out speed) || speed < LowestSpeed || speed > HighestSpeed)
            {
                return "heliBadSpeed";
            }
            goal = new HeliGoal { Latitude = latitude, Longitude = longitude, Speed = speed };
            return null;
        }

        /// <summary>Координаты цели игры, не долетая до неё <see cref="ShortOfTarget"/> м со своей стороны.</summary>
        private void FromTarget(Vessel target)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (target == null || vessel == null)
            {
                return;
            }
            double latitude, longitude;
            RoverMath.Ahead(target.latitude, target.longitude,
                RoverMath.Bearing(target.latitude, target.longitude, vessel.latitude, vessel.longitude), ShortOfTarget,
                target.mainBody.Radius, out latitude, out longitude);
            _latitude = ManeuversTab.Number(latitude, "0.0000");
            _longitude = ManeuversTab.Number(longitude, "0.0000");
        }

        public void Draw(float width, WindowStyles styles, KerbNavigatorLauncher host)
        {
            GUILayout.Label(T("heliNote"), styles.MutedLabel, GUILayout.Width(width));
            GUILayout.Space(4f);

            bool was = GUI.enabled;
            GUI.enabled = was && !Underway;
            _height = ManeuversTab.DrawField(styles, "heliHeight", T("heliHeight"), _height, "", width);
            GUI.enabled = was;
            string unit = T("speed").Replace("{0:N1}", string.Empty).Trim();
            _speed = ManeuversTab.DrawField(styles, "heliSpeed", T("rvrSpeed"), _speed, unit, width);
            _latitude = ManeuversTab.DrawField(styles, "heliLatitude", T("lndLatitude"), _latitude, "°", width);
            _longitude = ManeuversTab.DrawField(styles, "heliLongitude", T("lndLongitude"), _longitude, "°", width);

            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUI.enabled = was && (_canPick || _picker.Active);
            if (GUILayout.Button(_picker.Active ? T("rvrPickCancel") : T("rvrFromMap"), styles.Button))
            {
                _pendingPick = true;
            }
            GUI.enabled = was && _targetName != null;
            if (GUILayout.Button(T("lndFromTarget"), styles.Button))
            {
                _pendingFromTarget = true;
            }
            GUI.enabled = was;
            GUILayout.Label(_targetName ?? T("lndNoLandedTarget"), styles.MutedLabel);
            GUILayout.EndHorizontal();
            styles.DrawSeparator();

            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUI.enabled = was && !Underway;
            if (GUILayout.Button(T("heliGo"), styles.Button))
            {
                _buttons.PressStart();
            }
            GUI.enabled = was;
            if (Underway)
            {
                if (GUILayout.Button(T("heliFlyTo"), styles.Button))
                {
                    _pendingFly = true;
                }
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

            // Что не так с нажатием, видно и в полёте, где строка состояния занята.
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
                    key = _pilot.ToPoint ? "heliLandingPoint" : "heliLanding";
                    break;
                case HeliStage.Settle:
                    return T("heliSettling");
                default:
                    if (_pilot.ToPoint)
                    {
                        return _pilot.Away > 5.0
                            ? string.Format(CultureInfo.InvariantCulture, T("heliCruising"), RoverPage.Distance(_pilot.Away),
                                _pilot.Speed, _pilot.Height)
                            : string.Format(CultureInfo.InvariantCulture, T("heliArrived"), _pilot.Height, _pilot.Away);
                    }
                    key = Math.Abs(_pilot.TargetHeight - _pilot.Height) < 0.5 ? "heliHovering" : "heliClimbing";
                    break;
            }
            return string.Format(CultureInfo.InvariantCulture, T(key), _pilot.Height, _pilot.TargetHeight,
                _pilot.ToPoint ? _pilot.Away : _pilot.Drift);
        }

        private static string T(string key)
        {
            return ManeuverStrings.T(key);
        }
    }
}
