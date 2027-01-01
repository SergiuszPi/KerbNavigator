using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Подвкладка «Ровер» вкладки Kerb Maneuvers (2026-11-03): скорость, точка - широта и долгота, цель игры или
    /// щелчок по карте (2026-11-06), маршрут из нескольких точек, «Ехать», рядом на ходу - «Остановить», - и что автопилот делает.
    /// Как и вся вкладка: отрисовка ставит намерения, применяет их <see cref="Update"/>.
    /// </summary>
    internal sealed class RoverPage : ICompactPage
    {
        private readonly RoverPilot _pilot = new RoverPilot();

        /// <summary>«Свернуть»: снова компактное окно. Намерение, применяет вкладка.</summary>
        private readonly Action _collapse;

        private readonly List<RoverPoint> _route = new List<RoverPoint>();

        /// <summary>Маршруты других тел: точки и поля принадлежат телу, у которого аппарат (<see cref="RouteShelf"/>).</summary>
        private readonly RouteShelf _shelf = new RouteShelf();

        /// <summary>Сколько пройденных точек уже ушло из <see cref="_route"/> за эту поездку.</summary>
        private int _dropped;

        // --- Поля - строки как набраны. Пишет их отрисовка, читает Update.
        private string _speed = "15";
        private string _latitude = string.Empty;
        private string _longitude = string.Empty;

        // --- Поля, какими их застал прошлый Update: поправили - надпись прошлого нажатия снимается.
        private string _seenSpeed = "15";
        private string _seenLatitude = string.Empty;
        private string _seenLongitude = string.Empty;

        // --- Галочки и кнопки: намерения отрисовки.
        private bool _avoid = true;
        private bool? _pendingAvoid;
        private bool _pendingFromTarget;
        private bool _pendingAdd;
        private bool _pendingClear;
        private int _pendingRemove = -1;
        private readonly PilotButtons _buttons = new PilotButtons();

        /// <summary>С какой цели поля уже заполнялись сами: стёр поле - не лезть снова.</summary>
        private string _filledFrom;

        // --- Выбор точки на карте (2026-11-06, просьба автора). Кнопка - намерение, щелчок ловит Pick каждый
        // кадр, точку в поля переносит Update.
        private const string PickLockId = "KerbNavigatorRoverPick";
        private readonly MapPick _pick = new MapPick();
        private bool _pendingPick;
        private readonly GroundPicker _ground = new GroundPicker("ровер");
        private bool _pendingGround, _canGround;
        private bool _pickLocked;
        private CelestialBody _pickBody;
        private string _pickBodyName;
        private Func<double, double, double> _surfaceRadius;

        /// <summary>Что под курсором в этом кадре, пока ждём щелчка; <see cref="_hoverPoint"/> - та же точка в осях мира от центра тела.</summary>
        private SurfaceHit _hover;
        private Vector3d _hoverPoint;
        private bool _hoverShown;

        /// <summary>Щёлкнули - Update перенесёт в поля.</summary>
        private SurfaceHit? _picked;

        /// <summary>Метки точек маршрута и полей на карте - собирает Update, рисует <see cref="DrawOverlay"/>.</summary>
        private List<RoverMark> _marks = new List<RoverMark>();
        private List<RoverMark> _oldMarks = new List<RoverMark>();
        private bool _canPick;

        // --- Надписи - собирает Update.
        private string _targetName;
        private readonly List<string> _routeLines = new List<string>();
        private string _hint;
        private string _status;
        private string _message;
        private string _compactSettings;

        public RoverPage(Action collapse)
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
            // 2026-12-04, просьба автора: в окне поверх игры видно, чей это ровер. Дефис, не длинное тире.
            get
            {
                Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
                return vessel == null ? T("rvrTitle") : T("rvrTitle") + " - " + vessel.vesselName;
            }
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
                ManeuversTab.StopWarp("ровер");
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
                Debug.LogError("[KerbNavigator] ровер: " + e);
                _pilot.Stop();
            }
        }

        /// <summary>Смена сцены: аппарата больше нет - отцепиться.</summary>
        public void OnSceneChange()
        {
            _pilot.Abandon();
            _buttons.Forget();
            _message = null;
            _pick.Cancel();
            HoldPause(false);
            _pendingPick = false;
            _ground.Reset();
            _pendingGround = false;
            _picked = null;
            _pickBody = null;
            _hoverShown = false;
            _marks.Clear();
        }

        /// <summary>
        /// Выбор точки на карте - каждый кадр, при любом состоянии окна: ждёт щелчка, а после отмены отпускает замок
        /// паузы. <paramref name="shown"/> - подвкладка на экране: ушла с него - выбор отменяется, и щелчок по карте
        /// не заполнит невидимые поля. <paramref name="overWindow"/> - курсор над окном мода.
        /// </summary>
        public void Pick(bool shown, bool overWindow)
        {
            _ground.Step(shown && !_pilot.Running, overWindow);
            if (!_pick.Active && !_pickLocked)
            {
                return;
            }
            string gone = !_pick.Active ? null
                : !shown ? "подвкладку не видно"
                : _pilot.Running ? "ровер поехал"
                : PickBody() != _pickBody ? "сменился аппарат или тело"
                : null;
            if (gone != null)
            {
                _pick.Cancel();
                Debug.Log("[KerbNavigator] ровер: выбор точки на карте отменён - " + gone);
            }

            Vector3 mouse = Input.mousePosition;
            var frame = new MapPickFrame
            {
                MouseX = mouse.x,
                MouseY = mouse.y,
                LeftDown = Input.GetMouseButtonDown(0),
                LeftUp = Input.GetMouseButtonUp(0),
                RightDown = Input.GetMouseButtonDown(1),
                RightUp = Input.GetMouseButtonUp(1),
                // Свой замок паузы не должен глушить и нашу клавишу: без учёта замков.
                EscapeDown = GameSettings.PAUSE.GetKeyDown(true),
                EscapeHeld = GameSettings.PAUSE.GetKey(true),
                EscapeUp = GameSettings.PAUSE.GetKeyUp(true),
                MapOn = MapView.MapIsEnabled,
                Now = Time.realtimeSinceStartup,
            };
            // Интерфейс игры - как у её камеры карты (PlanetariumCamera.LateUpdate): EventSystem.IsPointerOverGameObject.
            frame.OverUi = overWindow || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());
            _hoverShown = _pick.Active && frame.MapOn && !frame.OverUi;
            _hover = _hoverShown ? Hover(mouse) : new SurfaceHit();
            frame.OnBody = _hover.Found;

            MapPickEnd end = _pick.Step(frame);
            if (end == MapPickEnd.Picked)
            {
                _picked = _hover;
                Vector3d world = _pickBody.position + _hoverPoint;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] ровер: точка с карты {0:0.0000}, {1:0.0000} на {2}, высота {3:0} м, запросов рельефа {4}, "
                    + "сошлось: {5}; по игре {6:0.0000}, {7:0.0000}",
                    _hover.Latitude, _hover.Longitude, _pickBody.bodyName, _hover.Radius - _pickBody.Radius, _hover.Steps,
                    _hover.Settled, _pickBody.GetLatitude(world, false), _pickBody.GetLongitude(world, false)));
            }
            else if (end != MapPickEnd.None)
            {
                if (end == MapPickEnd.MapRefused)
                {
                    _message = T("rvrPickNoMap");
                }
                Debug.Log("[KerbNavigator] ровер: выбор точки на карте отменён - " + end);
            }
            if (!_pick.Active)
            {
                _hoverShown = false;
            }
            HoldPause(_pick.HoldPause);
        }

        /// <summary>
        /// Что под курсором: луч камеры карты, как у других автопилотов, - из
        /// масштабного пространства в мировое, от центра тела, - в осях тела, где игра считает широту.
        /// </summary>
        private SurfaceHit Hover(Vector3 mouse)
        {
            Camera camera = PlanetariumCamera.Camera;
            CelestialBody body = _pickBody;
            if (camera == null || body == null)
            {
                return new SurfaceHit();
            }
            Ray ray = camera.ScreenPointToRay(mouse);
            Vector3d origin = ScaledSpace.ScaledToLocalSpace(ray.origin) - body.position;
            Vector3d direction = ray.direction;
            double max, min;
            Radii(body, out max, out min);
            SurfaceHit hit = SurfacePick.Pick(BodyAxes(body, origin), BodyAxes(body, direction), max, min, _surfaceRadius);
            _hoverPoint = origin + direction * hit.Along;
            return hit;
        }

        /// <summary>Вектор мира - в оси тела: так же, как <c>CelestialBody.GetLatitude</c> (сверено инспектором).</summary>
        private static Vec3 BodyAxes(CelestialBody body, Vector3d v)
        {
            Vector3d local = body.BodyFrame.WorldToLocal(v.xzy);
            return new Vec3(local.x, local.y, local.z);
        }

        /// <summary>
        /// Вершина и низ тела для поиска, м. У тела с океаном видимая поверхность не ниже моря: рельеф берётся
        /// без отрицательных высот, как в <see cref="LandingPilot"/>.
        /// </summary>
        private static void Radii(CelestialBody body, out double max, out double min)
        {
            PQS pqs = body.pqsController;
            max = pqs != null ? Math.Max(pqs.radiusMax, body.Radius) : body.Radius;
            min = pqs != null ? Math.Min(pqs.radiusMin, body.Radius) : body.Radius;
            if (body.ocean)
            {
                min = body.Radius;
            }
        }

        /// <summary>Тело, на поверхности которого можно выбрать точку: под активным аппаратом, с рельефом.</summary>
        private static CelestialBody PickBody()
        {
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            CelestialBody body = vessel != null ? vessel.mainBody : null;
            return body != null && body.pqsController != null ? body : null;
        }

        /// <summary>Нажата «На карте»: открыть вид карты и ждать щелчка.</summary>
        private void StartPick()
        {
            CelestialBody body = PickBody();
            if (body == null || _pilot.Running)
            {
                return;
            }
            _pickBody = body;
            _surfaceRadius = (latitude, longitude) => body.Radius + body.TerrainAltitude(latitude, longitude, !body.ocean);
            _pickBodyName = ModLanguage.GameNamesFit && !string.IsNullOrEmpty(body.displayName)
                ? GameText.Clean(body.displayName)
                : body.bodyName;
            _message = null;
            bool open = MapView.MapIsEnabled;
            if (!open)
            {
                MapView.EnterMapView();
            }
            _pick.Begin(Time.realtimeSinceStartup);
            HoldPause(true);
            Debug.Log("[KerbNavigator] ровер: выбор точки на карте, тело " + body.bodyName + (open ? ", карта уже открыта" : ""));
        }

        /// <summary>
        /// Замок паузы игры: пока ждём щелчка, Esc отменяет выбор, а не открывает меню паузы
        /// (<see cref="MapPick"/> - почему он держится и после отмены).
        /// </summary>
        private void HoldPause(bool hold)
        {
            if (hold == _pickLocked)
            {
                return;
            }
            if (hold)
            {
                InputLockManager.SetControlLock(ControlTypes.PAUSE, PickLockId);
            }
            else
            {
                InputLockManager.RemoveControlLock(PickLockId);
            }
            _pickLocked = hold;
        }

        /// <summary>
        /// Окно на экране: намерения и надписи. <paramref name="busy"/> - ключ «сначала остановите»
        /// другого автопилота или исполнителя; <c>null</c> - никто не занят.
        /// </summary>
        public void Update(string busy)
        {
            // Надпись прошлого нажатия живёт, пока поля те же (2026-11-06, просьба автора). «Добавить
            // точку» при пустых полях оставляла «Широта - от −90 до 90…», и строка висела, когда широту
            // и долготу уже набрали: казалось, что поля не принимают ввод, а кнопка не работает. Что не
            // так с полями сейчас, и без неё видно строкой под кнопками (_hint).
            if (_speed != _seenSpeed || _latitude != _seenLatitude || _longitude != _seenLongitude)
            {
                _message = null;
            }

            // Пройденные точки уходят из списка и с карты (2026-11-13, сообщение автора): прежде после «Остановить» на
            // пути ко второй точке «Ехать» везло обратно к первой. Пока ровер едет, список правкой не трогают - поля
            // бледные, поэтому его начало совпадает с началом маршрута водителя.
            // Список и поля принадлежат телу (2026-12-03, снимок автора): точка с Дюны после смены аппарата на корабль у
            // другого тела рисовалась крестиком «1» на его карте, а «Ехать» повёз бы к чужим координатам. Пока ровер
            // едет, аппарат не меняют: поездку стерёг бы тот же водитель.
            Vessel here = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (here != null && here.mainBody != null && !_pilot.Running
                && _shelf.Switch(here.mainBody.bodyName, _route, ref _latitude, ref _longitude))
            {
                _dropped = 0;
                _message = null;
                Debug.Log("[KerbNavigator] ровер: аппарат у тела " + here.mainBody.bodyName + ", маршрут и поля - этого тела (точек " + _route.Count + ")");
            }

            int removed = RoverRoute.DropPassed(_route, _pilot.Passed, ref _dropped);
            if (removed > 0)
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] ровер: пройдено точек {0}, из списка ушло {1}, в нём осталось {2}", _dropped, removed, _route.Count));
            }

            double targetLatitude, targetLongitude;
            bool hasTarget = FindTarget(out targetLatitude, out targetLongitude, out _targetName);
            if (hasTarget && _targetName != _filledFrom && string.IsNullOrEmpty(_latitude) && string.IsNullOrEmpty(_longitude)
                && _route.Count == 0 && !_pilot.Running)
            {
                _filledFrom = _targetName;
                _pendingFromTarget = true;
            }
            if (_pendingFromTarget)
            {
                _pendingFromTarget = false;
                if (hasTarget)
                {
                    _latitude = ManeuversTab.Number(targetLatitude, "0.0000");
                    _longitude = ManeuversTab.Number(targetLongitude, "0.0000");
                }
            }
            _canPick = PickBody() != null;
            _canGround = GroundPicker.CanPick;
            if (_pendingGround)
            {
                _pendingGround = false;
                _ground.Toggle();
            }
            List<SurfaceHit> clicked = _ground.Take();
            if (clicked != null)
            {
                // 2026-12-15: каждый щелчок по земле сразу точка маршрута, как «Добавить точку» с полей.
                foreach (SurfaceHit hit in clicked)
                {
                    _route.Add(new RoverPoint(hit.Latitude, hit.Longitude));
                }
                _message = null;
            }
            if (_pendingPick)
            {
                _pendingPick = false;
                if (_pick.Active)
                {
                    _pick.Cancel();
                    Debug.Log("[KerbNavigator] ровер: выбор точки на карте отменён кнопкой");
                }
                else
                {
                    StartPick();
                }
            }
            // После цели: щелчок по карте новее, чем цель, которую поля взяли бы сами.
            if (_picked.HasValue)
            {
                SurfaceHit picked = _picked.Value;
                _picked = null;
                _latitude = ManeuversTab.Number(picked.Latitude, "0.0000");
                _longitude = ManeuversTab.Number(picked.Longitude, "0.0000");
                _message = string.Format(T("rvrPicked"), Distance(LegTo(picked.Latitude, picked.Longitude)));
            }
            if (_pendingAvoid.HasValue)
            {
                _avoid = _pendingAvoid.Value;
                _pendingAvoid = null;
            }
            if (_pendingAdd)
            {
                _pendingAdd = false;
                RoverPoint point;
                if (ParsePoint(out point))
                {
                    _route.Add(point);
                    _latitude = string.Empty;
                    _longitude = string.Empty;
                    _message = null;
                }
                else
                {
                    _message = T("rvrBadPoint");
                }
            }
            if (_pendingRemove >= 0)
            {
                if (_pendingRemove < _route.Count)
                {
                    _route.RemoveAt(_pendingRemove);
                }
                _pendingRemove = -1;
            }
            if (_pendingClear)
            {
                _pendingClear = false;
                _route.Clear();
            }
            if (_buttons.TakeStart(Underway))
            {
                Begin(busy);
            }
            // После нажатий: поля, которые заполнил или очистил сам Update, правкой не считаются.
            _seenSpeed = _speed;
            _seenLatitude = _latitude;
            _seenLongitude = _longitude;
            Refresh(busy);
            Mark();
        }

        /// <summary>Сколько ехать до точки: от последней точки маршрута, а без маршрута - от ровера.</summary>
        private double LegTo(double latitude, double longitude)
        {
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (vessel == null)
            {
                return 0.0;
            }
            double fromLatitude = _route.Count > 0 ? _route[_route.Count - 1].Latitude : vessel.latitude;
            double fromLongitude = _route.Count > 0 ? _route[_route.Count - 1].Longitude : vessel.longitude;
            return RoverMath.Distance(fromLatitude, fromLongitude, latitude, longitude, vessel.mainBody.Radius);
        }

        /// <summary>
        /// Метки на карте: точки маршрута и точка полей - с номерами, в каком порядке ровер их проедет. Высота рельефа
        /// под меткой спрашивается, только когда точка новая: метки собираются каждый кадр, а запрос к рельефу не даром.
        /// </summary>
        private void Mark()
        {
            List<RoverMark> old = _oldMarks;
            _oldMarks = _marks;
            _marks = old;
            _marks.Clear();
            CelestialBody body = PickBody();
            if (body == null || !MapView.MapIsEnabled)
            {
                return;
            }
            for (int i = 0; i < _route.Count; i++)
            {
                AddMark(body, _route[i].Latitude, _route[i].Longitude, i + 1);
            }
            RoverPoint point;
            if ((!string.IsNullOrEmpty(_latitude) || !string.IsNullOrEmpty(_longitude)) && ParsePoint(out point))
            {
                AddMark(body, point.Latitude, point.Longitude, _route.Count + 1);
            }
        }

        private void AddMark(CelestialBody body, double latitude, double longitude, int number)
        {
            foreach (RoverMark seen in _oldMarks)
            {
                if (seen.Body == body && seen.Latitude == latitude && seen.Longitude == longitude)
                {
                    _marks.Add(new RoverMark(body, latitude, longitude, seen.Altitude, number));
                    return;
                }
            }
            _marks.Add(new RoverMark(body, latitude, longitude, body.TerrainAltitude(latitude, longitude, !body.ocean), number));
        }

        /// <summary>
        /// Куда можно поехать по цели: аппарат или флаг на поверхности этого тела (у стыковочного узла -
        /// его аппарат) или включённая точка навигации игры.
        /// </summary>
        internal static bool FindTarget(out double latitude, out double longitude, out string name)
        {
            latitude = 0.0;
            longitude = 0.0;
            name = null;
            Vessel active = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (active == null)
            {
                return false;
            }
            ITargetable target = FlightGlobals.fetch != null ? FlightGlobals.fetch.VesselTarget : null;
            if (target != null)
            {
                Vessel vessel = target as Vessel ?? target.GetVessel();
                if (vessel != null && vessel != active && vessel.mainBody == active.mainBody
                    && (vessel.LandedOrSplashed || vessel.situation == Vessel.Situations.PRELAUNCH))
                {
                    latitude = vessel.latitude;
                    longitude = vessel.longitude;
                    name = vessel.GetDisplayName();
                    return true;
                }
            }
            NavWaypoint waypoint = NavWaypoint.fetch;
            if (waypoint != null && waypoint.IsActive && waypoint.Body == active.mainBody)
            {
                latitude = waypoint.Latitude;
                longitude = waypoint.Longitude;
                name = T("rvrWaypoint");
                return true;
            }
            return false;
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

        /// <summary>Нажата «Ехать»: начать.</summary>
        private void Begin(string busy)
        {
            _message = null;
            if (busy != null)
            {
                _message = T(busy);
                return;
            }
            RoverSettings settings;
            string error = Settings(out settings);
            if (error != null)
            {
                _message = error;
                return;
            }
            _pilot.ClearOutcome();
            string blocker = _pilot.Start(settings);
            if (blocker != null)
            {
                _message = T(blocker);
            }
            else
            {
                _dropped = 0;
            }
        }

        /// <summary>Настройки из полей; <c>null</c> - разобраны, иначе надпись, что не так. Точка из полей - последней в маршруте.</summary>
        private string Settings(out RoverSettings settings)
        {
            settings = null;
            double speed;
            if (!ManeuversTab.Parse(_speed, out speed) || speed < 0.5 || speed > 100.0)
            {
                return T("rvrBadSpeed");
            }
            var route = new List<RoverPoint>(_route);
            if (!string.IsNullOrEmpty(_latitude) || !string.IsNullOrEmpty(_longitude))
            {
                RoverPoint point;
                if (!ParsePoint(out point))
                {
                    return T("rvrBadPoint");
                }
                route.Add(point);
            }
            if (route.Count == 0)
            {
                return T("rvrNoPoint");
            }
            settings = new RoverSettings { Speed = speed, Avoid = _avoid, Route = route };
            return null;
        }

        /// <summary>Почему «Ехать» бледна, что делает автопилот или чем кончил, строки маршрута.</summary>
        private void Refresh(string busy)
        {
            _hint = null;
            if (!_pilot.Running)
            {
                RoverSettings settings;
                string error = Settings(out settings);
                if (error != null)
                {
                    _hint = error;
                }
                else if (busy != null)
                {
                    _hint = T(busy);
                }
                else
                {
                    string blocker = RoverPilot.Blocker();
                    _hint = blocker != null ? T(blocker) : null;
                }
            }

            _routeLines.Clear();
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            double fromLatitude = vessel != null ? vessel.latitude : 0.0;
            double fromLongitude = vessel != null ? vessel.longitude : 0.0;
            double radius = vessel != null ? vessel.mainBody.Radius : 0.0;
            for (int i = 0; i < _route.Count; i++)
            {
                RoverPoint point = _route[i];
                double leg = RoverMath.Distance(fromLatitude, fromLongitude, point.Latitude, point.Longitude, radius);
                _routeLines.Add(string.Format(T("rvrRouteLine"), i + 1, ManeuversTab.Number(point.Latitude, "0.000"),
                    ManeuversTab.Number(point.Longitude, "0.000"), Distance(leg)));
                fromLatitude = point.Latitude;
                fromLongitude = point.Longitude;
            }

            _status = _pick.Active ? string.Format(T("rvrPicking"), _pickBodyName) : Status();
            if (_status != null && _hint != null && _hint != _status)
            {
                _status += "\n" + _hint;
            }
            _compactSettings = _pilot.Running
                ? string.Format(T("rvrCompact"), Speed(ParsedSpeed()), _pilot.Count - _dropped)
                : null;
        }

        private double ParsedSpeed()
        {
            double speed;
            return ManeuversTab.Parse(_speed, out speed) ? speed : 0.0;
        }

        private string Status()
        {
            if (_pilot.Running)
            {
                switch (_pilot.State)
                {
                    case RoverState.Airborne:
                        return T("rvrAirborne");
                    case RoverState.Backing:
                        return T("rvrBacking");
                    case RoverState.NoPower:
                        return T("rvrNoCharge");
                }
                // Номер - как в списке, из которого пройденные ушли (2026-11-13), а не с начала поездки.
                string line = string.Format(T("rvrDriving"), _pilot.Index - _dropped + 1, _pilot.Count - _dropped, Distance(_pilot.ToPoint), Distance(_pilot.ToEnd),
                    Speed(Math.Abs(_pilot.Speed)), Speed(_pilot.TargetSpeed), T("rvrLimit" + _pilot.Limit));
                if (_pilot.Offset != 0.0)
                {
                    line += " " + string.Format(T("rvrDetour"), ManeuversTab.Number(_pilot.Offset, "0"));
                }
                return line;
            }

            switch (_pilot.Outcome)
            {
                case null:
                    return _message;
                case "rvrArrived":
                    return string.Format(T("rvrArrived"), Distance(_pilot.LastMiss));
                default:
                    return T(_pilot.Outcome);
            }
        }

        /// <summary>Расстояние: до 10 км - в метрах, дальше - в километрах с десятыми.</summary>
        internal static string Distance(double meters)
        {
            return Math.Abs(meters) < 10000.0
                ? string.Format(Numbers, T("meters"), meters)
                : ManeuversTab.Km(meters);
        }

        private static string Speed(double value)
        {
            return string.Format(Numbers, T("speed"), value);
        }

        private static NumberFormatInfo Numbers
        {
            get { return KerbNavigator.Domain.Atlas.AtlasText.Numbers(KerbNavigator.Atlas.AtlasTab.Language); }
        }

        /// <summary>
        /// Поля, маршрут, галочка, «Ехать» и «Закрыть», под ними - что делает автопилот, а если стоит -
        /// чем кончил и почему кнопка бледна. Пока ровер едет, поля бледные: настройки взяты при нажатии,
        /// а рядом с «Ехать» - «Остановить» и «Свернуть».
        /// </summary>
        public void Draw(float width, WindowStyles styles, KerbNavigatorLauncher host)
        {
            GUILayout.Label(T("rvrTitle"), styles.SectionHeader, GUILayout.Width(width));

            bool was = GUI.enabled;
            GUI.enabled = was && !_pilot.Running;
            string unit = T("speed").Replace("{0:N1}", string.Empty).Trim();
            _speed = ManeuversTab.DrawField(styles, "rvrSpeed", T("rvrSpeed"), _speed, unit, width);
            _latitude = ManeuversTab.DrawField(styles, "rvrLatitude", T("lndLatitude"), _latitude, "°", width);
            _longitude = ManeuversTab.DrawField(styles, "rvrLongitude", T("lndLongitude"), _longitude, "°", width);

            GUILayout.BeginHorizontal(GUILayout.Width(width));
            bool could = GUI.enabled;
            GUI.enabled = could && (_canPick || _pick.Active);
            if (GUILayout.Button(_pick.Active ? T("rvrPickCancel") : T("rvrFromMap"), styles.Button))
            {
                _pendingPick = true;
            }
            GUI.enabled = could && _targetName != null;
            if (GUILayout.Button(T("lndFromTarget"), styles.Button))
            {
                _pendingFromTarget = true;
            }
            GUI.enabled = could;
            GUILayout.Label(_targetName ?? T("lndNoLandedTarget"), styles.MutedLabel);
            GUILayout.EndHorizontal();

            // 2026-12-15: точки щелчком по земле в виде полёта: отдалить вид, щёлкать, приблизить; каждый щелчок - точка.
            GUI.enabled = could && (_canGround || _ground.Active);
            if (GUILayout.Button(_ground.Active ? T("rvrGroundDone") : T("rvrFromGround"), styles.Button))
            {
                _pendingGround = true;
            }
            GUI.enabled = could;

            GUILayout.BeginHorizontal(GUILayout.Width(width));
            if (GUILayout.Button(T("rvrAddPoint"), styles.Button))
            {
                _pendingAdd = true;
            }
            if (_routeLines.Count > 0 && GUILayout.Button(T("rvrClear"), styles.Button))
            {
                _pendingClear = true;
            }
            GUILayout.EndHorizontal();

            if (_routeLines.Count > 0)
            {
                GUILayout.Space(4f);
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

            GUILayout.Space(4f);
            bool avoid = styles.Check(_avoid, T("rvrAvoid"), width);
            if (avoid != _avoid)
            {
                _pendingAvoid = avoid;
            }
            GUI.enabled = was;

            GUILayout.Space(4f);
            GUILayout.Label(T("rvrNote"), styles.MutedLabel, GUILayout.Width(width));

            string line = _status ?? (_pilot.Running ? null : _hint);
            if (line != null)
            {
                GUILayout.Label(line, styles.MutedLabel, GUILayout.Width(width));
            }
        }

        /// <summary>Цвет крестика метки: янтарный виден и на сером реголите, и на синем океане.</summary>
        private static readonly Color MarkColor = new Color(1f, 0.72f, 0.2f);

        /// <summary>
        /// Поверх игры, вне окна (2026-11-06): на карте - крестики с номерами у точек маршрута и полей, а пока ждём
        /// щелчка - у курсора широта и долгота под ним и как отменить. Только читает: точки собрал Update, курсор - Pick.
        /// Окно рисуется позже и ложится сверху.
        /// </summary>
        public void DrawOverlay(WindowStyles styles, float tipWidth)
        {
            _ground.DrawOverlay(styles, tipWidth, _route);
            if (Event.current.type != EventType.Repaint || !MapView.MapIsEnabled)
            {
                return;
            }
            Camera camera = PlanetariumCamera.Camera;
            if (camera == null)
            {
                return;
            }
            bool was = GUI.enabled;
            GUI.enabled = true;
            if (_marks.Count > 0)
            {
                CelestialBody body = _marks[0].Body;
                Vector3d eye = ScaledSpace.ScaledToLocalSpace(camera.transform.position) - body.position;
                foreach (RoverMark mark in _marks)
                {
                    Vector3d world = body.GetWorldSurfacePosition(mark.Latitude, mark.Longitude, mark.Altitude);
                    if (!SurfacePick.Visible(Plain(world - body.position), Plain(eye)))
                    {
                        continue;
                    }
                    Vector3 screen = camera.WorldToScreenPoint(ScaledSpace.LocalToScaledSpace(world));
                    if (screen.z > 0f)
                    {
                        DrawMark(new Vector2(screen.x, Screen.height - screen.y), mark.Number, styles);
                    }
                }
            }
            if (_hoverShown)
            {
                string text = string.Format(T("rvrPicking"), _pickBodyName);
                if (_hover.Found)
                {
                    text = ManeuversTab.Number(_hover.Latitude, "0.0000") + "°, " + ManeuversTab.Number(_hover.Longitude, "0.0000")
                        + "°\n" + text;
                }
                HoverTip.Draw(text, styles, new Rect(0f, 0f, Screen.width, Screen.height), tipWidth);
            }
            GUI.enabled = was;
        }

        private static Vec3 Plain(Vector3d v)
        {
            return new Vec3(v.x, v.y, v.z);
        }

        /// <summary>Крестик с чёрной обводкой и номер рядом, в рамке подсказки: читается на любом фоне.</summary>
        internal static void DrawMark(Vector2 at, int number, WindowStyles styles)
        {
            Texture2D white = Texture2D.whiteTexture;
            Color was = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(at.x - 7f, at.y - 2f, 15f, 5f), white);
            GUI.DrawTexture(new Rect(at.x - 2f, at.y - 7f, 5f, 15f), white);
            GUI.color = MarkColor;
            GUI.DrawTexture(new Rect(at.x - 6f, at.y - 1f, 13f, 3f), white);
            GUI.DrawTexture(new Rect(at.x - 1f, at.y - 6f, 3f, 13f), white);
            GUI.color = was;

            var content = new GUIContent(number.ToString(CultureInfo.InvariantCulture));
            Vector2 size = styles.TipParagraph.CalcSize(content);
            RectOffset pad = styles.TipBox.padding;
            var box = new Rect(at.x + 8f, at.y - size.y - pad.vertical - 2f, size.x + pad.horizontal, size.y + pad.vertical);
            GUI.Box(box, GUIContent.none, styles.TipBox);
            GUI.Label(new Rect(box.x + pad.left, box.y + pad.top, size.x, size.y), content, styles.TipParagraph);
        }

        private static string T(string key)
        {
            return ManeuverStrings.T(key);
        }

        /// <summary>Метка на карте: точка, высота рельефа под ней и номер в порядке езды.</summary>
        private struct RoverMark
        {
            public readonly CelestialBody Body;
            public readonly double Latitude;
            public readonly double Longitude;
            public readonly double Altitude;
            public readonly int Number;

            public RoverMark(CelestialBody body, double latitude, double longitude, double altitude, int number)
            {
                Body = body;
                Latitude = latitude;
                Longitude = longitude;
                Altitude = altitude;
                Number = number;
            }
        }

        /// <summary>Ряд кнопок внизу окна, под прокруткой, во всю ширину (2026-12-22, просьба автора): «Закрыть» - по правому краю ярлыков.</summary>
        public void DrawFooter(float width, WindowStyles styles, KerbNavigatorLauncher host)
        {
            bool was = GUI.enabled;
            styles.DrawSeparator();
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUI.enabled = was && PilotButtons.CanStart(Underway, _hint);
            if (GUILayout.Button(T("rvrDrive"), styles.FooterButton))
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
