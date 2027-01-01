using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Вид «Вертолёт» подвкладки «Транспорт» (2026-12-11): «Взлететь» только поднимает и вешает над местом взлёта,
    /// «Лететь» ведёт по точкам, «Стоп» тормозит и вешает на месте, «Сесть» садит. Кнопки видны всегда, активны те,
    /// что сейчас что-то сделают: на земле - только «Взлететь» (замечание автора). До этого «Взлететь» при заполненной
    /// точке сразу улетала, и это оказалось неожиданным (замечание автора в тот же день). Точки - как у ровера: поля и
    /// список, пройденные из списка уходят. «Лететь», «Стоп» и «Сесть» есть и в
    /// компактном окне (просьба автора). Отрисовка ставит намерения, применяет их <see cref="Update"/>, как и вся вкладка.
    /// </summary>
    internal sealed class HeliPage : ICompactPage
    {
        private const double LowestHeight = 2.0;
        private const double HighestHeight = 500.0;
        private const double LowestSpeed = 1.0;
        private const double HighestSpeed = 50.0;

        /// <summary>Сколько секунд высота в поле не меняется, прежде чем её применить в полёте: пока набирают «150», «1» не нужна.</summary>
        private const float HeightDelay = 1.0f;

        /// <summary>Не долетая до цели-аппарата, м: сесть на него - сломать обоих.</summary>
        private const double ShortOfTarget = 20.0;

        private readonly HeliPilot _pilot = new HeliPilot();
        private readonly PilotButtons _buttons = new PilotButtons();
        private readonly Action _collapse;
        private readonly SurfacePicker _picker = new SurfacePicker("вертолёт");
        private readonly GroundPicker _ground = new GroundPicker("вертолёт", true);
        private bool _pendingGround, _canGround;
        private readonly List<RoverPoint> _route = new List<RoverPoint>();
        private readonly List<string> _routeLines = new List<string>();

        /// <summary>Точки и поля принадлежат телу, как у ровера (<see cref="RouteShelf"/>).</summary>
        private readonly RouteShelf _shelf = new RouteShelf();

        /// <summary>Сколько пройденных точек этого полёта уже разобрано.</summary>
        private int _dropped;

        private const string DefaultSpeed = "30";
        private string _speed = DefaultSpeed;
        private string _latitude = string.Empty;
        private string _longitude = string.Empty;
        private string _targetName;
        private bool _canPick, _pendingPick, _pendingFromTarget, _pendingFly, _pendingStop, _pendingAdd, _pendingClear;
        private int _pendingRemove = -1;
        private string _height = "10";
        private string _seen = string.Empty;
        private string _message;
        private string _status;
        private string _settings;
        private string _heightSettings;
        private string _heightTyped;
        private float _heightAt;
        private bool _heightDone;

        public HeliPage(Action collapse)
        {
            _collapse = collapse;
        }

        /// <summary>Окно плагина открыли: в поле скорости снова 30, что бы там ни ввели.</summary>
        public void ResetSpeed()
        {
            _speed = DefaultSpeed;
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

        /// <summary>
        /// Своей «Остановить» компактное окно вертолёту не рисует: там есть «Стоп», и она повторяла бы её. Метод - от интерфейса.
        /// </summary>
        public void StopUnderway()
        {
            if (_pilot.CanFly && !_pilot.NoSignal)
            {
                _pilot.Stop();
            }
        }

        /// <summary>Кнопки полёта в ряду с «Развернуть» компактного окна.</summary>
        public void DrawCompactButtons(WindowStyles styles)
        {
            bool was = GUI.enabled;
            DrawFlightButtons(styles.Button, was);
            GUI.enabled = was;
        }

        public void DrawCompactExtras(float width, WindowStyles styles)
        {
            // «Взлететь» здесь нет: компактное окно открыто только в полёте, и она всегда была бы бледной (слово автора).
            if (_message != null)
            {
                GUILayout.Label(T(_message), styles.MutedLabel, GUILayout.Width(width));
            }
        }

        /// <summary>
        /// «Лететь», «Стоп», «Сесть» - в основном и компактном окне. Видны всегда, активны те, что сейчас что-то
        /// сделают.
        /// </summary>
        private void DrawFlightButtons(GUIStyle style, bool was)
        {
            GUI.enabled = was && _pilot.CanFly && !_pilot.Moving && !_pilot.NoSignal;
            if (GUILayout.Button(T("heliFlyTo"), style))
            {
                _pendingFly = true;
            }
            GUI.enabled = was && _pilot.CanFly && !_pilot.NoSignal && (_pilot.Moving || _pilot.Stage == HeliStage.Land);
            if (GUILayout.Button(T("heliStop"), style))
            {
                _pendingStop = true;
            }
            // «Сесть» активна и на раскрутке: ею отменяют взлёт. Над водой и склоном - тоже: второе нажатие сажает.
            GUI.enabled = was && Underway && (_pilot.Stage != HeliStage.Land || _pilot.Refused && !_pilot.NoSignal)
                && _pilot.Stage != HeliStage.Settle && _pilot.Stage != HeliStage.SpinDown;
            if (GUILayout.Button(T("heliLand"), style))
            {
                _buttons.PressStop();
            }
        }

        /// <summary>Автопилот и надписи - каждый кадр, при любом состоянии окна.</summary>
        public void Run()
        {
            if (_buttons.TakeStop(Underway))
            {
                _pilot.Land();
            }
            _pilot.Run();
            ApplyHeight();
            _status = _pilot.Running ? Status() : null;
        }

        /// <summary>Высота из поля - в полёте: применяется, когда её перестали набирать.</summary>
        private void ApplyHeight()
        {
            double height;
            if (!_pilot.CanFly || _pilot.NoSignal)
            {
                _heightTyped = null;
                return;
            }
            if (_height != _heightTyped)
            {
                _heightTyped = _height;
                _heightAt = Time.realtimeSinceStartup;
                _heightDone = false;
                return;
            }
            if (_heightDone || Time.realtimeSinceStartup - _heightAt < HeightDelay)
            {
                return;
            }
            _heightDone = true;
            if (!ManeuversTab.Parse(_height, out height) || height < LowestHeight || height > HighestHeight)
            {
                _message = "heliBadHeight";
                return;
            }
            if (Math.Abs(height - _pilot.TargetHeight) < 0.05)
            {
                return;
            }
            _pilot.SetHeight(height);
            _heightSettings = string.Format(CultureInfo.InvariantCulture, "{0}: {1:0}", T("heliHeight"), height);
            _settings = _heightSettings;
            _message = null;
        }

        public void OnSceneChange()
        {
            _pilot.Abandon();
            _buttons.Forget();
            _message = null;
            _picker.Reset();
            _ground.Reset();
            _pendingGround = false;
            _pendingPick = _pendingFromTarget = _pendingFly = _pendingStop = _pendingAdd = _pendingClear = false;
            _pendingRemove = -1;
        }

        /// <summary>Выбор точки на карте - каждый кадр; в полёте тоже можно: туда и полетит по «Лететь».</summary>
        public void Pick(bool shown, bool overWindow)
        {
            _picker.Step(shown, overWindow);
            _ground.Step(shown, overWindow);
        }

        /// <summary>
        /// На карте: крестики с номерами у точек списка и полей, а пока точку выбирают - подсказка у курсора. Только
        /// читает.
        /// </summary>
        public void DrawOverlay(WindowStyles styles, float tipWidth)
        {
            _picker.DrawTip(styles, tipWidth);
            _ground.DrawOverlay(styles, tipWidth, _route);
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
                Mark(styles, camera, body, eye, _route[i], i + 1);
            }
            RoverPoint point;
            if (ParsePoint(out point))
            {
                Mark(styles, camera, body, eye, point, _route.Count + 1);
            }
        }

        internal static void Mark(WindowStyles styles, Camera camera, CelestialBody body, Vector3d eye, RoverPoint point,
            int number)
        {
            Vector3d world = body.GetWorldSurfacePosition(point.Latitude, point.Longitude,
                body.TerrainAltitude(point.Latitude, point.Longitude, !body.ocean));
            Vector3d at = world - body.position;
            Vector3 screen = camera.WorldToScreenPoint(ScaledSpace.LocalToScaledSpace(world));
            if (screen.z > 0f && SurfacePick.Visible(new Vec3(at.x, at.y, at.z), new Vec3(eye.x, eye.y, eye.z)))
            {
                RoverPage.DrawMark(new Vector2(screen.x, Screen.height - screen.y), number, styles);
            }
        }

        /// <summary>Окно на экране: намерения и надписи; <paramref name="busy"/> - ключ «сначала остановите».</summary>
        public void Update(string busy)
        {
            Vessel active = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (active != null && active.mainBody != null && !_pilot.Running
                && _shelf.Switch(active.mainBody.bodyName, _route, ref _latitude, ref _longitude))
            {
                _message = null;
            }
            DropPassed();

            // Аппарат, флаг или включённая точка навигации - как у ровера и посадки.
            double targetLatitude, targetLongitude;
            bool hasTarget = RoverPage.FindTarget(out targetLatitude, out targetLongitude, out _targetName);
            _canPick = SurfacePicker.CanPick;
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
                    var point = new RoverPoint(hit.Latitude, hit.Longitude);
                    _route.Add(point);
                    _pilot.Add(point);
                }
                _message = null;
            }
            if (_pendingPick)
            {
                _pendingPick = false;
                _picker.Toggle();
            }
            if (_pendingFromTarget)
            {
                _pendingFromTarget = false;
                if (hasTarget)
                {
                    FromTarget(targetLatitude, targetLongitude);
                }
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
            EditRoute();

            if (_pendingFly)
            {
                _pendingFly = false;
                Fly();
            }
            if (_pendingStop)
            {
                _pendingStop = false;
                _pilot.Stop();
            }
            if (_buttons.TakeStart(Underway))
            {
                TakeOff(busy);
            }
            Lines(active);
        }

        /// <summary>Пройденные точки уходят из начала списка, если они там ещё есть: список в полёте правят.</summary>
        private void DropPassed()
        {
            for (; _dropped < _pilot.Passed; _dropped++)
            {
                RoverPoint passed = _pilot.Point(_dropped);
                if (_route.Count > 0 && _route[0].Latitude == passed.Latitude && _route[0].Longitude == passed.Longitude)
                {
                    _route.RemoveAt(0);
                }
            }
        }

        private void EditRoute()
        {
            if (_pendingAdd)
            {
                _pendingAdd = false;
                RoverPoint point;
                if (ParsePoint(out point))
                {
                    _route.Add(point);
                    _pilot.Add(point);
                    _latitude = string.Empty;
                    _longitude = string.Empty;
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
                    _pilot.Remove(_route[_pendingRemove]);
                    _route.RemoveAt(_pendingRemove);
                }
                _pendingRemove = -1;
            }
            if (_pendingClear)
            {
                _pendingClear = false;
                _route.Clear();
                if (_pilot.Moving)
                {
                    _pilot.Stop();
                }
            }
        }

        private void TakeOff(string busy)
        {
            double height = 0.0;
            string blocker = busy;
            if (blocker == null && (!ManeuversTab.Parse(_height, out height) || height < LowestHeight || height > HighestHeight))
            {
                blocker = "heliBadHeight";
            }
            if (blocker == null)
            {
                blocker = _pilot.Start(height);
                _heightSettings = string.Format(CultureInfo.InvariantCulture, "{0}: {1:0}", T("heliHeight"), height);
                _settings = _heightSettings;
                _dropped = 0;
            }
            _message = blocker;
        }

        /// <summary>«Лететь»: по точкам списка, а точка из полей - последней, как у ровера.</summary>
        private void Fly()
        {
            if (!_pilot.CanFly)
            {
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
            double speed;
            if (route.Count == 0)
            {
                _message = "rvrNoPoint";
                return;
            }
            if (!ManeuversTab.Parse(_speed, out speed) || speed < LowestSpeed || speed > HighestSpeed)
            {
                _message = "heliBadSpeed";
                return;
            }
            _message = null;
            _pilot.FlyTo(route, speed);
            _dropped = 0;
            RoverPoint last = route[route.Count - 1];
            _settings = string.Format(CultureInfo.InvariantCulture, "{0}; {1:0.0000}, {2:0.0000}", _heightSettings,
                last.Latitude, last.Longitude);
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

        /// <summary>Строки списка: номер, координаты и сколько до точки от предыдущей, первой - от аппарата.</summary>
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

        /// <summary>Координаты цели игры, не долетая до неё <see cref="ShortOfTarget"/> м со своей стороны.</summary>
        private void FromTarget(double targetLatitude, double targetLongitude)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null)
            {
                return;
            }
            double latitude, longitude;
            RoverMath.Ahead(targetLatitude, targetLongitude,
                RoverMath.Bearing(targetLatitude, targetLongitude, vessel.latitude, vessel.longitude), ShortOfTarget,
                vessel.mainBody.Radius, out latitude, out longitude);
            _latitude = ManeuversTab.Number(latitude, "0.0000");
            _longitude = ManeuversTab.Number(longitude, "0.0000");
        }

        private static bool? _dlc;

        /// <summary>
        /// Дополнение Breaking Ground стоит (внутреннее имя Serenity). 2026-12-15: роторы вертолёта - детали этого
        /// дополнения, а типы лежат в Assembly-CSharp и без него, поэтому плагин грузится и так, но вертолёту нечем
        /// лететь. Ровер и самолёт дополнения не требуют, поэтому вкладку «Транспорт» не прячем, а пишем это здесь.
        /// </summary>
        private static bool HasDlc()
        {
            if (_dlc == null)
            {
                _dlc = Expansions.ExpansionsLoader.IsExpansionInstalled("Serenity");
            }
            return _dlc.Value;
        }

        public void Draw(float width, WindowStyles styles, KerbNavigatorLauncher host)
        {
            if (!HasDlc())
            {
                GUILayout.Label(T("heliNeedDlc"), styles.MutedLabel, GUILayout.Width(width));
                return;
            }
            GUILayout.Label(T("heliNote"), styles.MutedLabel, GUILayout.Width(width));
            GUILayout.Space(4f);

            bool was = GUI.enabled;
            // В полёте высоту можно менять: применится, когда перестанут набирать (ApplyHeight).
            GUI.enabled = was && (!Underway || _pilot.CanFly && !_pilot.NoSignal);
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

            // 2026-12-15: точки щелчком по земле в виде полёта: отдалить вид, щёлкать, приблизить; каждый щелчок - точка.
            GUI.enabled = was && (_canGround || _ground.Active);
            if (GUILayout.Button(_ground.Active ? T("rvrGroundDone") : T("rvrFromGround"), styles.Button))
            {
                _pendingGround = true;
            }
            GUI.enabled = was;

            GUILayout.BeginHorizontal(GUILayout.Width(width));
            // Пустые поля - добавлять нечего (замечание автора, 2026-12-11); точка с карты их заполняет.
            GUI.enabled = was && (!string.IsNullOrEmpty(_latitude) || !string.IsNullOrEmpty(_longitude));
            if (GUILayout.Button(T("rvrAddPoint"), styles.Button))
            {
                _pendingAdd = true;
            }
            GUI.enabled = was;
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
            if (_pilot.Refused)
            {
                string water = _pilot.Surface == HeliSurface.Water ? "heliOverWater" : "heliOverSlope";
                return (_pilot.NoSignal ? T("heliSignalLost") + " " : string.Empty) + T(water);
            }
            if (_pilot.NoSignal && _pilot.CanFly)
            {
                return T("heliSignalLost");
            }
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
                    // Садимся там, где встали: сколько до точки в десятках километров, тут ни к чему.
                    if (_pilot.ToPoint && _pilot.Away > 20.0)
                    {
                        return string.Format(CultureInfo.InvariantCulture, T("heliLandingHere"), _pilot.Height);
                    }
                    key = _pilot.ToPoint ? "heliLandingPoint" : "heliLanding";
                    break;
                case HeliStage.Settle:
                    return T("heliSettling");
                default:
                    if (_pilot.Stopped)
                    {
                        return _pilot.Standing
                            ? string.Format(CultureInfo.InvariantCulture, T("heliStopped"), _pilot.Height)
                            : string.Format(CultureInfo.InvariantCulture, T("heliBraking"), _pilot.Speed, _pilot.Height);
                    }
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

        /// <summary>Ряд кнопок внизу окна, под прокруткой, во всю ширину (2026-12-22, просьба автора): «Закрыть» - по правому краю ярлыков.</summary>
        public void DrawFooter(float width, WindowStyles styles, KerbNavigatorLauncher host)
        {
            bool was = GUI.enabled;
            styles.DrawSeparator();
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUI.enabled = was && !Underway;
            if (GUILayout.Button(T("heliGo"), styles.FooterButton))
            {
                _buttons.PressStart();
            }
            DrawFlightButtons(styles.FooterButton, was);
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
