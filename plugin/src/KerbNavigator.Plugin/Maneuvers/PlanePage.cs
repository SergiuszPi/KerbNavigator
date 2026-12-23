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

        /// <summary>
        /// Как сменить скорость и высоту прямо сейчас (2026-12-16, замечание автора: справку никто не читает). Ключ строки
        /// под кнопками; считается в <see cref="Update"/>, чтобы разметка не менялась между проходами.
        /// </summary>
        private string _hint;

        // 2026-12-16: полёт по точкам, устроен как маршрут вертолёта: щелчки по земле, карта или координаты.
        private readonly GroundPicker _groundRoute = new GroundPicker("самолёт: точки", true);
        private readonly SurfacePicker _picker = new SurfacePicker("самолёт");
        private readonly List<RoverPoint> _route = new List<RoverPoint>();
        private readonly List<string> _routeLines = new List<string>();
        private readonly RouteShelf _shelf = new RouteShelf();
        private string _latitude = string.Empty;
        private string _longitude = string.Empty;
        private bool _pendingGround, _pendingMap, _pendingAdd, _pendingClear, _pendingFly, _canMap;

        // 2026-12-16 (замечание автора): «Лететь по точкам» неактивна, пока идёт выбор щелчками и пока самолёт уже летит по
        // этому списку с этими высотой и скоростью (правки списка уходят автопилоту сами).
        private string _flyKey;
        private int _pendingRemove = -1;
        private int _dropped;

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
                _status = _hint = null;
                return;
            }
            LandPhase? phase = _pilot.Phase;
            _hint = phase != null ? "planeHintLanding"
                : _pilot.Stage == PlaneStage.Roll ? null
                : _pilot.Routing ? "planeHintRoute"
                : _pilot.Climbing ? "planeHintClimb"
                : "planeHintHold";
            if (phase != null)
            {
                _settings = string.Format(CultureInfo.InvariantCulture, T("planeLandSettings"), _pilot.RunwayHeading, _pilot.ApproachSpeed);
                _status = string.Format(CultureInfo.InvariantCulture, T("planeLandStatus"), T("planePhase" + phase.Value),
                    -_pilot.Along, _pilot.Above, _pilot.Speed);
                AddTerrain();
                return;
            }
            _settings = string.Format(CultureInfo.InvariantCulture, T("planeSettings"), _pilot.TargetAltitude,
                _pilot.TargetHeading, _pilot.TargetSpeed);
            _status = _pilot.Stage == PlaneStage.Roll
                ? string.Format(CultureInfo.InvariantCulture, T("planeRolling"), _pilot.Speed)
                : string.Format(CultureInfo.InvariantCulture, T("planeStatus"), _pilot.Altitude, _pilot.Heading, _pilot.Speed);
            if (_pilot.Routing && _pilot.Stage != PlaneStage.Roll)
            {
                _status = _pilot.Circling
                    ? string.Format(CultureInfo.InvariantCulture, T("planeCircling"), _pilot.Altitude, _pilot.Speed)
                    : string.Format(CultureInfo.InvariantCulture, T("planeRouteStatus"), RoverPage.Distance(_pilot.PointAway),
                        _pilot.Altitude, _pilot.Speed);
            }
            AddTerrain();
        }

        /// <summary>Той же строкой, чтобы было видно и в компактном окне: почему самолёт ушёл с заданной высоты.</summary>
        private void AddTerrain()
        {
            if (_pilot.ApproachBlocked)
            {
                _status += "\n" + T("planeApproachClosed");
            }
            else if (_pilot.TerrainSteep)
            {
                _status += "\n" + T("planeTerrainSteep");
            }
            else if (_pilot.TerrainFloor > 0.0)
            {
                _status += "\n" + string.Format(CultureInfo.InvariantCulture, T("planeTerrain"), _pilot.TerrainFloor);
            }
        }

        public void OnSceneChange()
        {
            _pilot.Stop();
            _buttons.Forget();
            _pendingHold = _pendingPick = _pendingReset = _pendingLand = false;
            _holdKey = null;
            _message = null;
            _ground.Reset();
            _groundRoute.Reset();
            _picker.Reset();
            _pendingGround = _pendingMap = _pendingAdd = _pendingClear = _pendingFly = false;
            _pendingRemove = -1;
            _marks.Clear();
            _markPoints.Clear();
            _runway = null;
            _pilot.ForgetHome();
        }

        /// <summary>Выбор полосы щелчками по земле - каждый кадр, при любом состоянии окна.</summary>
        public void Pick(bool shown, bool overWindow)
        {
            _ground.Step(shown, overWindow);
            _groundRoute.Step(shown, overWindow);
            _picker.Step(shown, overWindow);
        }

        /// <summary>Поверх вида полёта: крестики у меток полосы и подсказка у курсора. Только читает.</summary>
        public void DrawOverlay(WindowStyles styles, float tipWidth)
        {
            _ground.DrawOverlay(styles, tipWidth, _markPoints);
            _groundRoute.DrawOverlay(styles, tipWidth, _route);
            _picker.DrawTip(styles, tipWidth);
            DrawMapMarks(styles);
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
            if (_ground.Active && _groundRoute.Active)
            {
                _groundRoute.Toggle();
            }
            TakeMarks();
            UpdateRoute(busy, here);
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

        /// <summary>Точки: пройденные, щелчки, поля и «Лететь по точкам».</summary>
        private void UpdateRoute(string busy, Vessel vessel)
        {
            if (vessel != null && vessel.mainBody != null && !_pilot.Running
                && _shelf.Switch(vessel.mainBody.bodyName, _route, ref _latitude, ref _longitude))
            {
                _message = null;
            }
            for (; _dropped < _pilot.Passed; _dropped++)
            {
                if (_route.Count > 0)
                {
                    _route.RemoveAt(0);
                }
            }
            _canMap = SurfacePicker.CanPick;
            if (_pendingGround)
            {
                _pendingGround = false;
                if (!_groundRoute.Active && _ground.Active)
                {
                    _pendingPick = true;
                }
                _groundRoute.Toggle();
            }
            if (_pendingMap)
            {
                _pendingMap = false;
                _picker.Toggle();
            }
            SurfaceHit? picked = _picker.Take();
            if (picked.HasValue)
            {
                _latitude = ManeuversTab.Number(picked.Value.Latitude, "0.0000");
                _longitude = ManeuversTab.Number(picked.Value.Longitude, "0.0000");
            }
            string pickMessage = _picker.TakeMessage();
            if (pickMessage != null)
            {
                _message = pickMessage;
            }

            List<SurfaceHit> clicked = _groundRoute.Take();
            if (clicked != null)
            {
                foreach (SurfaceHit hit in clicked)
                {
                    AddPoint(new RoverPoint(hit.Latitude, hit.Longitude));
                }
                _message = null;
            }
            if (_pendingAdd)
            {
                _pendingAdd = false;
                RoverPoint point;
                if (ParsePoint(out point))
                {
                    AddPoint(point);
                    _latitude = _longitude = string.Empty;
                    _message = null;
                }
                else
                {
                    _message = "rvrBadPoint";
                }
            }
            if (_pendingRemove >= 0)
            {
                if (_pendingRemove < _route.Count)
                {
                    _route.RemoveAt(_pendingRemove);
                    SendRoute();
                }
                _pendingRemove = -1;
            }
            if (_pendingClear)
            {
                _pendingClear = false;
                _route.Clear();
                SendRoute();
            }
            if (_pendingFly)
            {
                _pendingFly = false;
                FlyRoute(busy);
            }
            Lines(vessel);
        }

        private void AddPoint(RoverPoint point)
        {
            // Кружим над последней: она своё отслужила, лететь к новой, а не возвращаться к старой.
            if (_pilot.Circling && _route.Count == 1)
            {
                _route.Clear();
            }
            _route.Add(point);
            SendRoute();
        }

        private void SendRoute()
        {
            _pilot.SetRoute(_route);
            _dropped = 0;
        }

        private void FlyRoute(string busy)
        {
            double? altitude, speed;
            if (busy != null)
            {
                _message = busy;
                return;
            }
            var route = new List<RoverPoint>(_route);
            if (!string.IsNullOrEmpty(_latitude) || !string.IsNullOrEmpty(_longitude))
            {
                RoverPoint point;
                if (!ParsePoint(out point))
                {
                    _message = "rvrBadPoint";
                    return;
                }
                route.Add(point);
            }
            if (route.Count == 0)
            {
                _message = "rvrNoPoint";
            }
            else if (!Field(_altitude, LowestAltitude, HighestAltitude, out altitude)
                || !Field(_speed, LowestSpeed, HighestSpeed, out speed))
            {
                _message = "planeBadValue";
            }
            else
            {
                _message = _pilot.FlyRoute(altitude, speed, route);
                if (_message == null)
                {
                    _route.Clear();
                    _route.AddRange(route);
                    _latitude = _longitude = string.Empty;
                    _dropped = 0;
                    _holdKey = null;
                    _flyKey = _altitude + "|" + _speed;
                }
            }
        }

        private bool ParsePoint(out RoverPoint point)
        {
            point = new RoverPoint();
            double latitude, longitude;
            if (!ManeuversTab.Parse(_latitude, out latitude) || Math.Abs(latitude) > 90.0
                || !ManeuversTab.Parse(_longitude, out longitude) || longitude < -180.0 || longitude > 360.0)
            {
                return false;
            }
            point = new RoverPoint(latitude, longitude);
            return true;
        }

        /// <summary>Строки списка: номер, координаты и сколько до точки от предыдущей, первой - от самолёта.</summary>
        private void Lines(Vessel vessel)
        {
            _routeLines.Clear();
            if (vessel == null || vessel.mainBody == null)
            {
                return;
            }
            double latitude = vessel.latitude, longitude = vessel.longitude;
            for (int i = 0; i < _route.Count; i++)
            {
                RoverPoint point = _route[i];
                double leg = RoverMath.Distance(latitude, longitude, point.Latitude, point.Longitude, vessel.mainBody.Radius);
                _routeLines.Add(string.Format(T("rvrRouteLine"), i + 1, ManeuversTab.Number(point.Latitude, "0.000"),
                    ManeuversTab.Number(point.Longitude, "0.000"), RoverPage.Distance(leg)));
                latitude = point.Latitude;
                longitude = point.Longitude;
            }
        }

        private void DrawRoute(float width, WindowStyles styles)
        {
            styles.DrawSeparator();
            _latitude = ManeuversTab.DrawField(styles, "planeLatitude", T("lndLatitude"), _latitude, "°", width);
            _longitude = ManeuversTab.DrawField(styles, "planeLongitude", T("lndLongitude"), _longitude, "°", width);
            bool was = GUI.enabled;
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUI.enabled = was && (_canMap || _picker.Active);
            if (GUILayout.Button(_picker.Active ? T("rvrPickCancel") : T("rvrFromMap"), styles.RowButton))
            {
                _pendingMap = true;
            }
            GUI.enabled = was && (_canGround || _groundRoute.Active);
            if (GUILayout.Button(_groundRoute.Active ? T("rvrGroundDone") : T("rvrFromGround"), styles.RowButton))
            {
                _pendingGround = true;
            }
            GUI.enabled = was && (!string.IsNullOrEmpty(_latitude) || !string.IsNullOrEmpty(_longitude));
            if (GUILayout.Button(T("rvrAddPoint"), styles.RowButton))
            {
                _pendingAdd = true;
            }
            GUI.enabled = was && !_groundRoute.Active && (_routeLines.Count > 0 || !string.IsNullOrEmpty(_latitude))
                && !(_pilot.Routing && _flyKey == _altitude + "|" + _speed);
            if (GUILayout.Button(T("planeRouteFly"), styles.RowButton))
            {
                _pendingFly = true;
            }
            GUI.enabled = was;
            if (_routeLines.Count > 0 && GUILayout.Button(T("rvrClear"), styles.RowButton))
            {
                _pendingClear = true;
            }
            GUILayout.EndHorizontal();

            if (_routeLines.Count > 0)
            {
                GUILayout.Label(T("rvrRoute"), styles.MutedLabel, GUILayout.Width(width));
                for (int i = 0; i < _routeLines.Count; i++)
                {
                    GUILayout.BeginHorizontal(GUILayout.Width(width));
                    GUILayout.Label(_routeLines[i], styles.MutedLabel);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("×", styles.Button))
                    {
                        _pendingRemove = i;
                    }
                    GUILayout.EndHorizontal();
                }
            }
            if (_pilot.Routing && _pilot.HighGround != null)
            {
                GUILayout.Label(string.Format(CultureInfo.InvariantCulture, T("planeHighGround"), _pilot.HighGround.Value),
                    styles.MutedLabel, GUILayout.Width(width));
            }
        }

        /// <summary>Крестики с номерами у точек маршрута на карте.</summary>
        private void DrawMapMarks(WindowStyles styles)
        {
            if (Event.current.type != EventType.Repaint || !MapView.MapIsEnabled)
            {
                return;
            }
            Camera camera = PlanetariumCamera.Camera;
            CelestialBody body = FlightGlobals.ActiveVessel != null ? FlightGlobals.ActiveVessel.mainBody : null;
            if (camera == null || body == null)
            {
                return;
            }
            Vector3d eye = ScaledSpace.ScaledToLocalSpace(camera.transform.position) - body.position;
            for (int i = 0; i < _route.Count; i++)
            {
                HeliPage.Mark(styles, camera, body, eye, _route[i], i + 1);
            }
            // Точка из полей тоже с крестиком, как у вертолёта: щелчок по карте виден сразу, а не только в окне.
            RoverPoint point;
            if (ParsePoint(out point))
            {
                HeliPage.Mark(styles, camera, body, eye, point, _route.Count + 1);
            }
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
                if (_message == null)
                {
                    // 2026-12-16 (просьба автора): точки маршрута - не точки посадки, «Сесть» их убирает.
                    _groundRoute.Reset();
                    _route.Clear();
                    _latitude = _longitude = string.Empty;
                    _dropped = 0;
                    Lines(FlightGlobals.ActiveVessel);
                }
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

            bool was = GUI.enabled;
            if (_hint != null)
            {
                GUILayout.Label(T(_hint), styles.MutedLabel, GUILayout.Width(width));
            }

            DrawRoute(width, styles);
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
            if (GUILayout.Button(_ground.Active ? T("planeRunwayCancel") : T("planeRunwayPick"), styles.RowButton))
            {
                _pendingPick = true;
            }
            GUI.enabled = was && _marks.Count > 0;
            if (GUILayout.Button(T("planeRunwayReset"), styles.RowButton))
            {
                _pendingReset = true;
            }
            GUI.enabled = was;
            if (GUILayout.Button(T("planeLand"), styles.RowButton))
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

        /// <summary>Ряд кнопок внизу окна, под прокруткой, во всю ширину (2026-12-22, просьба автора): «Закрыть» - по правому краю ярлыков.</summary>
        public void DrawFooter(float width, WindowStyles styles, KerbNavigatorLauncher host)
        {
            bool was = GUI.enabled;
            styles.DrawSeparator();
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUI.enabled = was && !Underway && _onGround;
            if (GUILayout.Button(T("heliGo"), styles.FooterButton))
            {
                _buttons.PressStart();
            }
            // 2026-12-15 (замечание автора): во время посадки «Удерживать» неактивна, снова активна после «Остановить».
            GUI.enabled = was && _pilot.Phase == null && (_holdKey == null || _holdKey != FieldsKey());
            if (GUILayout.Button(T("planeHold"), styles.FooterButton))
            {
                _pendingHold = true;
            }
            GUI.enabled = was && Underway;
            if (GUILayout.Button(T("stop"), styles.FooterButton))
            {
                _buttons.PressStop();
            }
            GUI.enabled = was;
            if (Underway && GUILayout.Button(T("collapse"), styles.FooterButton))
            {
                _collapse();
            }
            GUILayout.FlexibleSpace();
            ManeuversTab.DrawClose(styles, host);
            GUILayout.EndHorizontal();
        }
    }
}
