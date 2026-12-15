using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Выбор точек щелчком по земле в обычном виде полёта (2026-12-15, просьба автора для ровера и вертолёта): отдалил
    /// вид, ткнул в точку, приблизил обратно, поехал. В отличие от <see cref="SurfacePicker"/> (карта, одна точка) режим
    /// не кончается щелчком: каждый щелчок по рельефу добавляет точку в маршрут, а кончают его кнопка, Esc, «Лететь»
    /// («Ехать») и смена аппарата. Колесо и правая кнопка камеры работают как всегда, поэтому вид можно двигать между
    /// щелчками. Щелчок - это нажатие и отпускание левой кнопки не дальше 5 пикселей друг от друга и не над окном.
    /// <para>
    /// Луч камеры полёта начинается у самой земли, то есть внутри сферы самой высокой вершины, а
    /// <see cref="SurfacePick.Pick"/> ищет вход в неё снаружи (у камеры карты так и есть). Поэтому начало луча отодвинуто
    /// назад на два радиуса тела: линия входит в сферу выше камеры, а точка засчитывается, только если лежит дальше
    /// камеры (<c>Along</c> больше отступа): рельеф позади камеры не в счёт.
    /// </para>
    /// </summary>
    internal sealed class GroundPicker
    {
        private const float ClickPixels = 5f;

        private readonly string _who;
        private readonly bool _solids;
        private readonly string _lockId;
        private readonly List<SurfaceHit> _picked = new List<SurfaceHit>();
        private bool _locked;
        private CelestialBody _body;
        private Func<double, double, double> _surfaceRadius;
        private SurfaceHit _hover;
        private bool _hoverShown;
        private Vector2 _down;
        private bool _downValid;

        /// <param name="solids">
        /// Щелчок по крыше или стене садится на неё, а не на рельеф за ней (2026-12-15, замечание автора про вертолёт:
        /// рельеф ищется по поверхности тела, а луч, пройдя сквозь здание, ложился на землю позади него, и вертолёт
        /// не останавливался над крышей). Нужно вертолёту; ровер на крышу не въедет.
        /// </param>
        public GroundPicker(string who, bool solids = false)
        {
            _who = who;
            _solids = solids;
            _lockId = "KerbNavigatorGround:" + who;
        }

        public bool Active { get; private set; }

        /// <summary>Вид полёта, камера и тело с рельефом есть; на карте выбор идёт кнопкой «С карты».</summary>
        public static bool CanPick
        {
            get { return !MapView.MapIsEnabled && FlightCam() != null && Body() != null; }
        }

        private static Camera FlightCam()
        {
            return HighLogic.LoadedSceneIsFlight && FlightCamera.fetch != null ? FlightCamera.fetch.mainCamera : null;
        }

        private static CelestialBody Body()
        {
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            CelestialBody body = vessel != null ? vessel.mainBody : null;
            return body != null && body.pqsController != null ? body : null;
        }

        /// <summary>Что щёлкнули с прошлого вызова, по порядку; один раз.</summary>
        public List<SurfaceHit> Take()
        {
            if (_picked.Count == 0)
            {
                return null;
            }
            var taken = new List<SurfaceHit>(_picked);
            _picked.Clear();
            return taken;
        }

        public void Toggle()
        {
            if (Active)
            {
                End("кнопкой");
                return;
            }
            CelestialBody body = Body();
            if (body == null || !CanPick)
            {
                return;
            }
            _body = body;
            _surfaceRadius = (latitude, longitude) => body.Radius + body.TerrainAltitude(latitude, longitude, !body.ocean);
            _picked.Clear();
            _downValid = false;
            Active = true;
            Debug.Log("[KerbNavigator] " + _who + ": выбор точек на местности, тело " + body.bodyName);
        }

        public void Reset()
        {
            Active = false;
            _picked.Clear();
            _body = null;
            _hoverShown = false;
            Hold(false);
        }

        private void End(string why)
        {
            Active = false;
            _hoverShown = false;
            _downValid = false;
            Debug.Log("[KerbNavigator] " + _who + ": выбор точек на местности закончен - " + why);
        }

        /// <summary>
        /// Каждый кадр, при любом состоянии окна. <paramref name="shown"/> - подвкладка на экране и автопилот не идёт.
        /// <paramref name="overWindow"/> - курсор над окном мода.
        /// </summary>
        public void Step(bool shown, bool overWindow)
        {
            if (!Active && !_locked)
            {
                return;
            }
            // Свой замок паузы: пока идёт выбор, Esc заканчивает его, а не открывает меню; замок держится, пока Esc нажат.
            bool escape = GameSettings.PAUSE.GetKey(true);
            if (Active)
            {
                string gone = !shown ? "подвкладку не видно или автопилот идёт"
                    : Body() != _body ? "сменился аппарат или тело"
                    : MapView.MapIsEnabled ? "открыта карта"
                    : GameSettings.PAUSE.GetKeyDown(true) ? "Esc"
                    : null;
                if (gone != null)
                {
                    End(gone);
                }
            }
            if (Active)
            {
                Vector3 mouse = Input.mousePosition;
                bool overUi = overWindow || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());
                _hoverShown = !overUi;
                _hover = _hoverShown ? Hover(mouse) : new SurfaceHit();
                if (Input.GetMouseButtonDown(0))
                {
                    _downValid = !overUi;
                    _down = mouse;
                }
                if (Input.GetMouseButtonUp(0))
                {
                    if (_downValid && !overUi && _hover.Found && ((Vector2)mouse - _down).sqrMagnitude <= ClickPixels * ClickPixels)
                    {
                        _picked.Add(_hover);
                        Debug.Log(string.Format(CultureInfo.InvariantCulture,
                            "[KerbNavigator] {0}: точка на местности {1:0.0000}, {2:0.0000} на {3}, высота {4:0} м, запросов рельефа {5}, сошлось: {6}",
                            _who, _hover.Latitude, _hover.Longitude, _body.bodyName, _hover.Radius - _body.Radius, _hover.Steps,
                            _hover.Settled));
                    }
                    _downValid = false;
                }
            }
            else
            {
                _hoverShown = false;
            }
            Hold(Active || escape);
        }

        private SurfaceHit Hover(Vector3 mouse)
        {
            Camera camera = FlightCam();
            CelestialBody body = _body;
            if (camera == null || body == null)
            {
                return new SurfaceHit();
            }
            Ray ray = camera.ScreenPointToRay(mouse);
            Vector3d direction = ray.direction;
            Vector3d origin = (Vector3d)ray.origin - body.position;
            double back = 2.0 * body.Radius;
            PQS pqs = body.pqsController;
            double max = pqs != null ? Math.Max(pqs.radiusMax, body.Radius) : body.Radius;
            double min = pqs != null ? Math.Min(pqs.radiusMin, body.Radius) : body.Radius;
            if (body.ocean)
            {
                min = body.Radius;
            }
            SurfaceHit hit = SurfacePick.Pick(SurfacePicker.Axes(body, origin - direction * back),
                SurfacePicker.Axes(body, direction), max, min, _surfaceRadius);
            if (hit.Found && hit.Along <= back)
            {
                hit = new SurfaceHit();
            }
            return _solids ? Solid(ray, body, hit, back) : hit;
        }

        /// <summary>
        /// Первое твёрдое на луче ближе рельефа: здание, камень, чужой аппарат. Коллайдеры есть только вблизи, дальше
        /// остаётся рельеф. Свой аппарат и кербонавты пропускаются, как в <see cref="HeliGround.Altitude"/>.
        /// </summary>
        private static SurfaceHit Solid(Ray ray, CelestialBody body, SurfaceHit terrain, double back)
        {
            float reach = terrain.Found ? (float)(terrain.Along - back) + 1f : 100000f;
            Vessel own = FlightGlobals.ActiveVessel;
            RaycastHit[] hits = Physics.RaycastAll(ray, reach, HeliGround.Layers, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit near in hits)
            {
                Part part = near.collider.GetComponentInParent<Part>();
                if (part != null && (part.vessel == own || part.vessel.isEVA))
                {
                    continue;
                }
                double latitude, longitude, altitude;
                body.GetLatLonAlt(near.point, out latitude, out longitude, out altitude);
                while (longitude > 180.0)
                {
                    longitude -= 360.0;
                }
                while (longitude < -180.0)
                {
                    longitude += 360.0;
                }
                return new SurfaceHit
                {
                    Found = true,
                    Latitude = latitude,
                    Longitude = longitude,
                    Along = back + near.distance,
                    Radius = body.Radius + altitude,
                    Steps = terrain.Steps
                };
            }
            return terrain;
        }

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

        /// <summary>
        /// Поверх вида полёта: пока идёт выбор, крестики с номерами у точек маршрута и подсказка у курсора. Только читает.
        /// </summary>
        public void DrawOverlay(WindowStyles styles, float tipWidth, IList<RoverPoint> route)
        {
            if (!Active || Event.current.type != EventType.Repaint || MapView.MapIsEnabled)
            {
                return;
            }
            Camera camera = FlightCam();
            CelestialBody body = _body;
            if (camera == null || body == null)
            {
                return;
            }
            bool was = GUI.enabled;
            GUI.enabled = true;
            Vector3d eye = (Vector3d)camera.transform.position - body.position;
            for (int i = 0; i < route.Count; i++)
            {
                Vector3d world = body.GetWorldSurfacePosition(route[i].Latitude, route[i].Longitude,
                    body.TerrainAltitude(route[i].Latitude, route[i].Longitude, !body.ocean));
                Vector3d at = world - body.position;
                Vector3 screen = camera.WorldToScreenPoint((Vector3)world);
                if (screen.z > 0f && SurfacePick.Visible(new Vec3(at.x, at.y, at.z), new Vec3(eye.x, eye.y, eye.z)))
                {
                    RoverPage.DrawMark(new Vector2(screen.x, Screen.height - screen.y), i + 1, styles);
                }
            }
            if (_hoverShown)
            {
                string text = ManeuverStrings.T("rvrGroundPicking");
                if (_hover.Found)
                {
                    text = ManeuversTab.Number(_hover.Latitude, "0.0000") + "°, " + ManeuversTab.Number(_hover.Longitude, "0.0000")
                        + "°\n" + text;
                }
                HoverTip.Draw(text, styles, new Rect(0f, 0f, Screen.width, Screen.height), tipWidth);
            }
            GUI.enabled = was;
        }
    }
}
