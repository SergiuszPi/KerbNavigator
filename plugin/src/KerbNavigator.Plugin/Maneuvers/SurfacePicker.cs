using System;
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
    /// Выбор точки на поверхности щелчком по карте для подвкладок «Посадка» и «Вертолёт» (2026-12-05, просьба автора:
    /// посадка в точку, выбранную на карте). Та же механика, что у ровера (<see cref="RoverPage"/>): луч камеры
    /// карты, <see cref="SurfacePick"/> по рельефу, замок паузы, чтобы Esc отменял выбор, а не открывал меню.
    /// Код ровера не трогали: он проверен в игре, а каждая проверка стоит перезапуска; общее место для обоих
    /// можно сделать после того, как эта копия проверится. Кнопка - намерение отрисовки, щелчок ловит
    /// <see cref="Step"/> каждый кадр, точку в поля переносит вкладка через <see cref="Take"/>.
    /// </summary>
    internal sealed class SurfacePicker
    {
        private readonly MapPick _pick = new MapPick();
        private readonly string _who;
        private readonly string _lockId;
        private bool _locked;
        private CelestialBody _body;
        private string _bodyName;
        private Func<double, double, double> _surfaceRadius;
        private SurfaceHit _hover;
        private Vector3d _hoverPoint;
        private bool _hoverShown;
        private SurfaceHit? _picked;

        /// <summary>Сообщение для окна, когда выбор не начался или оборвался (ключ строки), иначе <c>null</c>.</summary>
        public string Message { get; private set; }

        /// <summary>Сообщение один раз: окно показывает его, пока поля те же.</summary>
        public string TakeMessage()
        {
            string message = Message;
            Message = null;
            return message;
        }

        public SurfacePicker(string who)
        {
            _who = who;
            // Свой замок у каждой подвкладки: общий сняла бы та, где выбор отменился.
            _lockId = "KerbNavigatorPick:" + who;
        }

        public bool Active
        {
            get { return _pick.Active; }
        }

        /// <summary>Есть тело, на котором можно выбрать: под активным аппаратом, с рельефом.</summary>
        public static bool CanPick
        {
            get { return Body() != null; }
        }

        private static CelestialBody Body()
        {
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            CelestialBody body = vessel != null ? vessel.mainBody : null;
            return body != null && body.pqsController != null ? body : null;
        }

        /// <summary>Что щёлкнули с прошлого вызова; один раз.</summary>
        public SurfaceHit? Take()
        {
            SurfaceHit? picked = _picked;
            _picked = null;
            return picked;
        }

        /// <summary>Кнопка: начать выбор, а если он идёт - отменить.</summary>
        public void Toggle()
        {
            if (_pick.Active)
            {
                _pick.Cancel();
                Debug.Log("[KerbNavigator] " + _who + ": выбор точки на карте отменён кнопкой");
                return;
            }
            CelestialBody body = Body();
            if (body == null)
            {
                return;
            }
            _body = body;
            _surfaceRadius = (latitude, longitude) => body.Radius + body.TerrainAltitude(latitude, longitude, !body.ocean);
            _bodyName = ModLanguage.GameNamesFit && !string.IsNullOrEmpty(body.displayName)
                ? GameText.Clean(body.displayName)
                : body.bodyName;
            Message = null;
            bool open = MapView.MapIsEnabled;
            if (!open)
            {
                MapView.EnterMapView();
            }
            _pick.Begin(Time.realtimeSinceStartup);
            Hold(true);
            Debug.Log("[KerbNavigator] " + _who + ": выбор точки на карте, тело " + body.bodyName + (open ? ", карта уже открыта" : ""));
        }

        /// <summary>Отмена снаружи: сцена сменилась.</summary>
        public void Reset()
        {
            _pick.Cancel();
            Hold(false);
            _picked = null;
            _body = null;
            _hoverShown = false;
        }

        /// <summary>
        /// Каждый кадр, при любом состоянии окна. <paramref name="shown"/> - подвкладка на экране и автопилот не
        /// идёт: иначе выбор отменяется, и щелчок по карте не заполнит невидимые поля.
        /// <paramref name="overWindow"/> - курсор над окном мода.
        /// </summary>
        public void Step(bool shown, bool overWindow)
        {
            if (!_pick.Active && !_locked)
            {
                return;
            }
            string gone = !_pick.Active ? null
                : !shown ? "подвкладку не видно или автопилот идёт"
                : Body() != _body ? "сменился аппарат или тело"
                : null;
            if (gone != null)
            {
                _pick.Cancel();
                Debug.Log("[KerbNavigator] " + _who + ": выбор точки на карте отменён - " + gone);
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
            frame.OverUi = overWindow || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());
            _hoverShown = _pick.Active && frame.MapOn && !frame.OverUi;
            _hover = _hoverShown ? Hover(mouse) : new SurfaceHit();
            frame.OnBody = _hover.Found;

            MapPickEnd end = _pick.Step(frame);
            if (end == MapPickEnd.Picked)
            {
                _picked = _hover;
                Message = null;
                Vector3d world = _body.position + _hoverPoint;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] {0}: точка с карты {1:0.0000}, {2:0.0000} на {3}, высота {4:0} м, запросов рельефа {5}, "
                    + "сошлось: {6}; по игре {7:0.0000}, {8:0.0000}",
                    _who, _hover.Latitude, _hover.Longitude, _body.bodyName, _hover.Radius - _body.Radius, _hover.Steps,
                    _hover.Settled, _body.GetLatitude(world, false), _body.GetLongitude(world, false)));
            }
            else if (end != MapPickEnd.None)
            {
                if (end == MapPickEnd.MapRefused)
                {
                    Message = "rvrPickNoMap";
                }
                Debug.Log("[KerbNavigator] " + _who + ": выбор точки на карте отменён - " + end);
            }
            if (!_pick.Active)
            {
                _hoverShown = false;
            }
            Hold(_pick.HoldPause);
        }

        /// <summary>Подсказка у курсора: широта и долгота под ним и как отменить. Только читает.</summary>
        public void DrawTip(WindowStyles styles, float tipWidth)
        {
            if (!_hoverShown || Event.current.type != EventType.Repaint || !MapView.MapIsEnabled)
            {
                return;
            }
            bool was = GUI.enabled;
            GUI.enabled = true;
            string text = string.Format(ManeuverStrings.T("rvrPicking"), _bodyName);
            if (_hover.Found)
            {
                text = ManeuversTab.Number(_hover.Latitude, "0.0000") + "°, " + ManeuversTab.Number(_hover.Longitude, "0.0000")
                    + "°\n" + text;
            }
            HoverTip.Draw(text, styles, new Rect(0f, 0f, Screen.width, Screen.height), tipWidth);
            GUI.enabled = was;
        }

        private SurfaceHit Hover(Vector3 mouse)
        {
            Camera camera = PlanetariumCamera.Camera;
            CelestialBody body = _body;
            if (camera == null || body == null)
            {
                return new SurfaceHit();
            }
            Ray ray = camera.ScreenPointToRay(mouse);
            Vector3d origin = ScaledSpace.ScaledToLocalSpace(ray.origin) - body.position;
            Vector3d direction = ray.direction;
            PQS pqs = body.pqsController;
            double max = pqs != null ? Math.Max(pqs.radiusMax, body.Radius) : body.Radius;
            double min = pqs != null ? Math.Min(pqs.radiusMin, body.Radius) : body.Radius;
            if (body.ocean)
            {
                min = body.Radius;
            }
            SurfaceHit hit = SurfacePick.Pick(Axes(body, origin), Axes(body, direction), max, min, _surfaceRadius);
            _hoverPoint = origin + direction * hit.Along;
            return hit;
        }

        /// <summary>Вектор мира - в оси тела: так же, как <c>CelestialBody.GetLatitude</c> (сверено инспектором).</summary>
        internal static Vec3 Axes(CelestialBody body, Vector3d v)
        {
            Vector3d local = body.BodyFrame.WorldToLocal(v.xzy);
            return new Vec3(local.x, local.y, local.z);
        }

        /// <summary>Замок паузы игры: пока ждём щелчка, Esc отменяет выбор (<see cref="MapPick"/> - почему он держится и после отмены).</summary>
        private void Hold(bool hold)
        {
            if (hold == _locked)
            {
                return;
            }
            if (hold)
            {
                InputLockManager.SetControlLock(ControlTypes.PAUSE, _lockId);
            }
            else
            {
                InputLockManager.RemoveControlLock(_lockId);
            }
            _locked = hold;
        }
    }
}
