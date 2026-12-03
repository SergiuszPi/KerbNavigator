using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using CameraFXModules;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Замер дрожания картинки (2026-11-04, автор: при взлёте и стыковке картинка «микро-подрагивает вверх-вниз»).
    /// Только при отладке (<see cref="DebugMode"/>), с автопилотом и без, чтобы было с чем сравнить. Плагин
    /// камеру не трогает, а строка автопилота раз в секунду такого не покажет, поэтому пишется то, из чего
    /// складывается положение картинки (разбор камеры - <c>KSP-PLUGIN-LESSONS.md</c>):
    /// <list type="bullet">
    /// <item><c>кам</c> - поворот камеры за кадр, так движется всё далёкое: звёзды, планета. Из него: <c>сист</c> -
    /// система отсчёта камеры; <c>ось</c> - добавка <c>FlightCamera</c> по вращению корневой детали, 0,1° на рад/с;
    /// <c>лок</c> - поворот камеры относительно точки, куда она смотрит: тряска от тяги и перегрузки здесь.</item>
    /// <item><c>своя</c>, <c>край</c> - где на экране опорная и самая дальняя от центра масс детали: дрожат они, а
    /// далёкое стоит, - гнётся аппарат; камера привязана к корневой детали, а не к центру масс.</item>
    /// <item><c>цель</c>, <c>земля</c> - выбранная цель и точка поверхности, куда смотрит камера. Дрожат только они, а
    /// <c>пустых</c> около 10 - это разница 60 кадров и 50 шагов физики: кадр без шага стоит на месте.</item>
    /// <item>Аппарат по шагам физики: вращение, команды, изгиб - дрожит ли сам.</item>
    /// </list>
    /// Значения - в пикселях при нынешнем экране и угле зрения. Раз в секунду две строки «дрожь:», раз в
    /// <see cref="BurstEvery"/> с и вскоре после смены пилота - <see cref="BurstLength"/> с по кадрам одним
    /// сообщением: <c>Debug.Log</c> на каждый кадр сам дёргал бы время кадра, поэтому числа копятся в массивах.
    /// Читается в конце кадра: <c>LateUpdate</c> камеры к этому времени прошёл, порядок среди чужих
    /// <c>LateUpdate</c> не гарантирован.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public sealed class JitterProbe : MonoBehaviour
    {
        private const string Tag = "[KerbNavigator] дрожь";

        /// <summary>Окно счёта, с реального времени.</summary>
        private const float WindowLength = 1f;

        /// <summary>Как часто писать по кадрам, с.</summary>
        private const float BurstEvery = 20f;

        /// <summary>Сколько секунд писать по кадрам: при 60 кадрах это 120 строк, цикл дрожи виден целиком.</summary>
        private const float BurstLength = 2f;

        /// <summary>Сменился пилот - запись по кадрам через столько секунд: старт уже прошёл, а смотреть на него и будут.</summary>
        private const float BurstAfterPilot = 3f;

        /// <summary>Цель дальше этого, м, - не видно, как она дрожит.</summary>
        private const float TargetRange = 5000f;

        private const int FrameValues = 19;
        private const int StepValues = 16;

        /// <summary>Кто рулит - имя типа подвкладки; <c>null</c> - никто. Ставит <see cref="ManeuversTab"/>.</summary>
        internal static string Pilot { get; set; }

        private readonly Pair _eye = new Pair("кам");
        private readonly Pair _system = new Pair("сист");
        private readonly Pair _wobble = new Pair("ось");
        private readonly Pair _local = new Pair("лок");
        private readonly Pair _self = new Pair("своя");
        private readonly Pair _far = new Pair("край");
        private readonly Pair _target = new Pair("цель");
        private readonly Pair _ground = new Pair("земля");

        private readonly JitterChannel[] _rate = { new JitterChannel(), new JitterChannel(), new JitterChannel() };
        private readonly JitterChannel[] _rootRate = { new JitterChannel(), new JitterChannel(), new JitterChannel() };
        private readonly JitterChannel[] _turnCommand = { new JitterChannel(), new JitterChannel(), new JitterChannel() };
        private readonly JitterChannel[] _shiftCommand = { new JitterChannel(), new JitterChannel(), new JitterChannel() };
        private readonly JitterChannel _throttle = new JitterChannel();
        private Pair[] _pairs;
        private JitterChannel[][] _triples;

        private readonly Sample _rateWas = new Sample(3);
        private readonly Sample _rootRateWas = new Sample(3);
        private readonly Sample _turnWas = new Sample(3);
        private readonly Sample _shiftWas = new Sample(3);
        private readonly Sample _throttleWas = new Sample(1);

        private readonly float[] _burstFrames = new float[FrameValues * 400];
        private readonly float[] _burstSteps = new float[StepValues * 200];
        private int _burstFrameCount;
        private int _burstStepCount;
        private float _burstFrom = -1f;
        private float _burstAt;
        private string _burstPilot;

        private readonly WaitForEndOfFrame _endOfFrame = new WaitForEndOfFrame();

        private bool _broken;
        private bool _hasWas;
        private Vessel _vessel;
        private Quaternion _eyeWas;
        private Quaternion _systemWas;
        private Quaternion _localWas;
        private Vector3 _wobbleWas;
        private Vector2 _selfWas;
        private Vector2 _farWas;
        private Vector2 _targetWas;
        private Vector2 _groundWas;
        private bool _hasTargetWas;
        private bool _hasGroundWas;

        private Transform _farPart;
        private bool _hasGround;
        private double _groundLat;
        private double _groundLon;
        private double _groundAlt;

        private float _windowEnd;
        private int _frames;
        private int _steps;
        private int _stepsInFrame;
        private int _idleFrames;
        private int _doubleFrames;
        private int _handledFrames;
        private float _longestFrame;
        private double _flexMost;
        private int _landedFlips;
        private bool _landedWas;
        private bool _hasLandedWas;
        private string _pilotWas;

        private void Start()
        {
            _pairs = new[] { _eye, _system, _wobble, _local, _self, _far, _target, _ground };
            _triples = new[] { _rate, _rootRate, _turnCommand, _shiftCommand };
            StartCoroutine(EveryFrame());
        }

        private IEnumerator EveryFrame()
        {
            while (true)
            {
                yield return _endOfFrame;
                if (!DebugMode.On || _broken)
                {
                    continue;
                }
                try
                {
                    Frame();
                }
                catch (Exception e)
                {
                    // Замер не должен мешать полёту: одна строка, и больше не считать.
                    _broken = true;
                    Debug.LogError(Tag + ": замер остановлен: " + e);
                }
            }
        }

        private void FixedUpdate()
        {
            if (!DebugMode.On || _broken)
            {
                return;
            }
            try
            {
                Step();
            }
            catch (Exception e)
            {
                _broken = true;
                Debug.LogError(Tag + ": замер остановлен: " + e);
            }
        }

        private static bool Ready(Vessel vessel, FlightCamera flight)
        {
            return vessel != null && flight != null && flight.mainCamera != null && !vessel.packed && !FlightDriver.Pause
                   && TimeWarp.CurrentRateIndex == 0 && !MapView.MapIsEnabled && CameraManager.Instance != null
                   && CameraManager.Instance.currentCameraMode == CameraManager.CameraMode.Flight;
        }

        // -------------------------------------------------------------------
        // Шаг физики: что делает аппарат
        // -------------------------------------------------------------------

        private void Step()
        {
            Vessel vessel = FlightGlobals.ready ? FlightGlobals.ActiveVessel : null;
            if (!Ready(vessel, FlightCamera.fetch) || vessel != _vessel)
            {
                return;
            }
            _steps++;
            _stepsInFrame++;

            const float deg = Mathf.Rad2Deg;
            Vector3d rate = vessel.angularVelocityD * deg;
            Part root = vessel.rootPart;
            Vector3 rootRate = root != null && root.rb != null
                ? Quaternion.Inverse(vessel.ReferenceTransform.rotation) * root.rb.angularVelocity * deg
                : Vector3.zero;
            FlightCtrlState state = vessel.ctrlState;
            _rateWas.Feed(_rate, (float)rate.x, (float)rate.y, (float)rate.z);
            _rootRateWas.Feed(_rootRate, rootRate.x, rootRate.y, rootRate.z);
            _turnWas.Feed(_turnCommand, state.pitch, state.roll, state.yaw);
            _shiftWas.Feed(_shiftCommand, state.X, state.Y, state.Z);
            _throttleWas.Feed(state.mainThrottle, _throttle);
            _flexMost = Math.Max(_flexMost, ManeuverExecutor.Flex(vessel) * deg);
            bool landed = vessel.LandedOrSplashed;
            if (_hasLandedWas && landed != _landedWas)
            {
                _landedFlips++;
            }
            _landedWas = landed;
            _hasLandedWas = true;

            if (_burstFrom >= 0f && _burstStepCount + StepValues <= _burstSteps.Length)
            {
                float[] v = _burstSteps;
                int i = _burstStepCount;
                v[i] = Time.fixedTime - _burstFrom;
                v[i + 1] = (float)rate.x;
                v[i + 2] = (float)rate.y;
                v[i + 3] = (float)rate.z;
                v[i + 4] = rootRate.x;
                v[i + 5] = rootRate.y;
                v[i + 6] = rootRate.z;
                v[i + 7] = state.pitch;
                v[i + 8] = state.roll;
                v[i + 9] = state.yaw;
                v[i + 10] = state.X;
                v[i + 11] = state.Y;
                v[i + 12] = state.Z;
                v[i + 13] = state.mainThrottle;
                v[i + 14] = (float)vessel.geeForce;
                v[i + 15] = landed ? 1f : 0f;
                _burstStepCount += StepValues;
            }
        }

        // -------------------------------------------------------------------
        // Кадр: что на экране
        // -------------------------------------------------------------------

        private void Frame()
        {
            Vessel vessel = FlightGlobals.ready ? FlightGlobals.ActiveVessel : null;
            FlightCamera flight = FlightCamera.fetch;
            if (!Ready(vessel, flight))
            {
                ForgetAll();
                return;
            }
            if (vessel != _vessel)
            {
                ForgetAll();
                _vessel = vessel;
                Describe();
                // Сразу после загрузки детали ещё улягутся: первая запись по кадрам - не про это.
                _burstAt = Time.unscaledTime + BurstEvery;
            }

            float now = Time.unscaledTime;
            string pilot = Pilot;
            if (pilot != _pilotWas)
            {
                _pilotWas = pilot;
                _burstAt = now + BurstAfterPilot;
            }

            Transform eye = flight.GetCameraTransform();
            Transform pivot = flight.GetPivot();
            float perDegree = (float)JitterChannel.PixelsPerDegree(Screen.height, flight.mainCamera.fieldOfView);

            Quaternion eyeNow = eye.rotation;
            Quaternion systemNow = flight.getReferenceFrame();
            Quaternion localNow = eye.localRotation;
            Vector3 wobbleNow = RateTilt(flight, pivot);
            Vector2 selfNow = Look(eye, vessel.ReferenceTransform.position);
            if (_farPart == null)
            {
                _farPart = FarPart(vessel);
            }
            Vector2 farNow = _farPart != null ? Look(eye, _farPart.position) : selfNow;
            Vector2 targetNow;
            bool hasTarget = TargetLook(eye, out targetNow);
            if (!_hasGround)
            {
                PickGround(vessel, eye);
            }
            Vector2 groundNow = Look(eye, vessel.mainBody.GetWorldSurfacePosition(_groundLat, _groundLon, _groundAlt));

            if (_hasWas)
            {
                Vector3 eyeTurn = Turn(_eyeWas, eyeNow, eyeNow) * perDegree;
                Vector3 systemTurn = Turn(_systemWas, systemNow, eyeNow) * perDegree;
                Vector3 localTurn = Turn(_localWas, localNow, localNow) * perDegree;
                Vector3 wobbleTurn = Quaternion.Inverse(localNow) * (wobbleNow - _wobbleWas) * perDegree;
                Vector2 selfMove = Move(_selfWas, selfNow) * perDegree;
                Vector2 farMove = Move(_farWas, farNow) * perDegree;
                Vector2 targetMove = hasTarget && _hasTargetWas ? Move(_targetWas, targetNow) * perDegree : Vector2.zero;
                Vector2 groundMove = _hasGroundWas ? Move(_groundWas, groundNow) * perDegree : Vector2.zero;

                // Поворот вокруг оси x камеры двигает картинку вверх-вниз, вокруг y - вбок.
                _eye.Add(eyeTurn.x, eyeTurn.y);
                _system.Add(systemTurn.x, systemTurn.y);
                _wobble.Add(wobbleTurn.x, wobbleTurn.y);
                _local.Add(localTurn.x, localTurn.y);
                _self.Add(selfMove.y, selfMove.x);
                _far.Add(farMove.y, farMove.x);
                if (hasTarget && _hasTargetWas)
                {
                    _target.Add(targetMove.y, targetMove.x);
                }
                if (_hasGroundWas)
                {
                    _ground.Add(groundMove.y, groundMove.x);
                }

                _frames++;
                float dt = Time.unscaledDeltaTime;
                _longestFrame = Mathf.Max(_longestFrame, dt);
                if (_stepsInFrame == 0)
                {
                    _idleFrames++;
                }
                else if (_stepsInFrame > 1)
                {
                    _doubleFrames++;
                }
                if (Input.GetMouseButton(1) || Input.GetMouseButton(2) || Input.mouseScrollDelta.y != 0f)
                {
                    _handledFrames++;
                }

                if (_burstFrom >= 0f && _burstFrameCount + FrameValues <= _burstFrames.Length)
                {
                    float[] v = _burstFrames;
                    int i = _burstFrameCount;
                    v[i] = Time.time - _burstFrom;
                    v[i + 1] = dt * 1000f;
                    v[i + 2] = _stepsInFrame;
                    v[i + 3] = eyeTurn.x;
                    v[i + 4] = eyeTurn.y;
                    v[i + 5] = systemTurn.x;
                    v[i + 6] = systemTurn.y;
                    v[i + 7] = wobbleTurn.x;
                    v[i + 8] = wobbleTurn.y;
                    v[i + 9] = localTurn.x;
                    v[i + 10] = localTurn.y;
                    v[i + 11] = selfMove.y;
                    v[i + 12] = selfMove.x;
                    v[i + 13] = farMove.y;
                    v[i + 14] = farMove.x;
                    v[i + 15] = targetMove.y;
                    v[i + 16] = targetMove.x;
                    v[i + 17] = groundMove.y;
                    v[i + 18] = groundMove.x;
                    _burstFrameCount += FrameValues;
                }
            }

            _eyeWas = eyeNow;
            _systemWas = systemNow;
            _localWas = localNow;
            _wobbleWas = wobbleNow;
            _selfWas = selfNow;
            _farWas = farNow;
            _targetWas = targetNow;
            _hasTargetWas = hasTarget;
            _groundWas = groundNow;
            _hasGroundWas = true;
            _hasWas = true;
            _stepsInFrame = 0;

            if (_burstFrom >= 0f)
            {
                if (Time.time - _burstFrom >= BurstLength)
                {
                    WriteBurst();
                }
            }
            else if (now >= _burstAt)
            {
                _burstAt = now + BurstEvery;
                _burstFrom = Time.time;
                _burstFrameCount = 0;
                _burstStepCount = 0;
                _burstPilot = pilot;
            }

            if (now >= _windowEnd)
            {
                _windowEnd = now + WindowLength;
                WriteWindow(vessel, flight, perDegree, pilot);
                NextWindow();
                // Точку поверхности - заново: за окно камера могла отвернуться, а аппарат улететь от неё.
                _hasGround = false;
                _hasGroundWas = false;
            }
        }

        /// <summary>
        /// Добавка камеры по вращению - та же формула, что у <c>FlightCamera.UpdateCameraTransform</c>, углы в
        /// осях <c>pivot</c>, °. Здесь <c>pivot</c> уже с добавкой, разница с формулой игры - доли от неё.
        /// </summary>
        private static Vector3 RateTilt(FlightCamera flight, Transform pivot)
        {
            Transform target = flight.Target;
            Rigidbody body = target != null ? target.GetComponent<Rigidbody>() : null;
            if (body == null || target == pivot)
            {
                return Vector3.zero;
            }
            Vector3 rate = body.angularVelocity;
            Vector3 way = Quaternion.Inverse(pivot.rotation) * rate;
            return Vector3.ProjectOnPlane(way.normalized, target.up) * rate.magnitude * flight.cameraWobbleSensitivity;
        }

        /// <summary>Поворот от одного положения к другому в осях <paramref name="axes"/>, °: x - тангаж, y - рыскание, z - крен.</summary>
        private static Vector3 Turn(Quaternion was, Quaternion now, Quaternion axes)
        {
            Quaternion turn = Quaternion.Inverse(axes) * now * Quaternion.Inverse(was) * axes;
            float sign = turn.w < 0f ? -2f : 2f;
            return new Vector3(turn.x, turn.y, turn.z) * sign * Mathf.Rad2Deg;
        }

        /// <summary>Направление на точку от камеры, °: x - вбок, y - вверх. Работает и для точки за спиной.</summary>
        private static Vector2 Look(Transform eye, Vector3d point)
        {
            Vector3 p = eye.InverseTransformPoint((Vector3)point);
            return new Vector2(Mathf.Atan2(p.x, p.z), Mathf.Atan2(p.y, Mathf.Sqrt(p.x * p.x + p.z * p.z))) * Mathf.Rad2Deg;
        }

        private static Vector2 Move(Vector2 was, Vector2 now)
        {
            return new Vector2(Mathf.DeltaAngle(was.x, now.x), now.y - was.y);
        }

        private static bool TargetLook(Transform eye, out Vector2 look)
        {
            look = Vector2.zero;
            ITargetable target = FlightGlobals.fetch != null ? FlightGlobals.fetch.VesselTarget : null;
            Transform place = target != null ? target.GetTransform() : null;
            if (place == null || (place.position - eye.position).sqrMagnitude > TargetRange * TargetRange)
            {
                return false;
            }
            look = Look(eye, place.position);
            return true;
        }

        private static Transform FarPart(Vessel vessel)
        {
            Transform far = null;
            float most = -1f;
            foreach (Part part in vessel.parts)
            {
                float distance = ((Vector3)vessel.CoMD - part.transform.position).sqrMagnitude;
                if (distance > most)
                {
                    most = distance;
                    far = part.transform;
                }
            }
            return far;
        }

        /// <summary>Точка поверхности, куда смотрит камера; мимо планеты - на горизонте в ту же сторону.</summary>
        private void PickGround(Vessel vessel, Transform eye)
        {
            CelestialBody body = vessel.mainBody;
            Vector3d center = body.position;
            Vector3d from = eye.position;
            Vector3d way = eye.forward;
            double radius = body.Radius + Math.Max(0.0, vessel.terrainAltitude);
            Vector3d relative = from - center;
            double b = Vector3d.Dot(relative, way);
            double c = relative.sqrMagnitude - radius * radius;
            double d = b * b - c;
            Vector3d point;
            if (c > 0.0 && b < 0.0 && d > 0.0)
            {
                point = from + way * (-b - Math.Sqrt(d));
            }
            else
            {
                Vector3d up = relative.normalized;
                Vector3d along = way - up * Vector3d.Dot(way, up);
                along = along.sqrMagnitude > 1e-6 ? along.normalized : (Vector3d)eye.up;
                double height = Math.Max(100.0, relative.magnitude - radius);
                point = center + up * radius + along * Math.Sqrt(2.0 * radius * height);
            }
            _groundLat = body.GetLatitude(point, false);
            _groundLon = body.GetLongitude(point, false);
            _groundAlt = body.GetAltitude(point);
            _hasGround = true;
        }

        // -------------------------------------------------------------------
        // Журнал
        // -------------------------------------------------------------------

        /// <summary>Один раз на аппарат: что вокруг замера, от чего он зависит и чего в строках секунды нет.</summary>
        private void Describe()
        {
            var cameras = new StringBuilder();
            foreach (Camera camera in Camera.allCameras)
            {
                // Scatterer (2026-11-04): смещает проекцию на доли пикселя каждый кадр. По положению камеры этого не
                // видно, а это тоже подрагивание.
                Behaviour aa = camera.GetComponent("TemporalAntiAliasing") as Behaviour;
                if (aa != null && aa.enabled)
                {
                    cameras.Append(cameras.Length > 0 ? ", " : string.Empty).Append(camera.name);
                }
            }
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "{0}: замер включён: экран {1}×{2}, синхронизация {3}, предел кадров {4}, шаг физики {5:0.000} с, "
                + "CAMERA_FX_EXTERNAL {6}, FLT_CAMERA_WOBBLE {7}, TAA {8}",
                Tag, Screen.width, Screen.height, QualitySettings.vSyncCount, Application.targetFrameRate,
                Time.fixedDeltaTime, GameSettings.CAMERA_FX_EXTERNAL, GameSettings.FLT_CAMERA_WOBBLE,
                cameras.Length > 0 ? cameras.ToString() : "нет"));
        }

        private void WriteWindow(Vessel vessel, FlightCamera flight, float perDegree, string pilot)
        {
            if (_frames == 0)
            {
                return;
            }
            var line = new StringBuilder(600);
            line.AppendFormat(CultureInfo.InvariantCulture,
                "{0}: пилот={1} камера={2}/{3} {4} d={5:0.0} 1°={6:0.0}пк кадров={7} шагов={8} пустых={9} двойных={10} "
                + "dt={11:0.0}мс мышь={12} ↕/↔:",
                Tag, pilot ?? "нет", flight.mode, flight.autoMode, flight.FoRMode, flight.Distance, perDegree, _frames, _steps,
                _idleFrames, _doubleFrames, _longestFrame * 1000f, _handledFrames);
            foreach (Pair pair in _pairs)
            {
                pair.Write(line);
            }
            Debug.Log(line.ToString());

            line.Length = 0;
            line.AppendFormat(CultureInfo.InvariantCulture,
                "{0}, аппарат: g={1:0.00} v={2:0.0} vмир={3:0.0} vгор={4:0.0} изгиб={5:0.00}°/с смен_флага={6} {7}", Tag, vessel.geeForce,
                vessel.obt_speed, vessel.rb_velocity.magnitude, vessel.horizontalSrfSpeed, _flexMost, _landedFlips, GroundGuard.State(vessel));
            WriteTriple(line, "ω", _rate);
            WriteTriple(line, "корень", _rootRate);
            WriteTriple(line, "доля", _turnCommand);
            WriteTriple(line, "сдвиг", _shiftCommand);
            line.AppendFormat(CultureInfo.InvariantCulture, " рычаг={0:0.000},р{1:0.000}", _throttle.Rms, _throttle.Span);
            WriteEffects(line);
            Debug.Log(line.ToString());
        }

        private static void WriteTriple(StringBuilder line, string name, JitterChannel[] channels)
        {
            line.AppendFormat(CultureInfo.InvariantCulture, " {0}={1:0.000}/{2:0.000}/{3:0.000},р{4:0.000}/{5:0.000}/{6:0.000}",
                name, channels[0].Rms, channels[1].Rms, channels[2].Rms, channels[0].Span, channels[1].Span, channels[2].Span);
        }

        /// <summary>Тряска камеры игры сейчас: <c>Wobble</c> с ненулевой силой - имя, сила, частота (<c>FlightCameraFX.LateUpdate</c>).</summary>
        private static void WriteEffects(StringBuilder line)
        {
            line.Append(" тряска:");
            if (CameraFX.Instance == null || CameraFX.Instance.FX == null)
            {
                return;
            }
            CameraFXCollection effects = CameraFX.Instance.FX;
            for (int i = 0; i < effects.Count; i++)
            {
                Wobble wobble = effects[i] as Wobble;
                if (wobble != null && wobble.amplitude != 0f)
                {
                    line.AppendFormat(CultureInfo.InvariantCulture, " {0}={1:0.000},{2:0.0}Гц", wobble.id, wobble.amplitude, wobble.frequency);
                }
            }
        }

        private void WriteBurst()
        {
            var text = new StringBuilder(_burstFrameCount * 8 + _burstStepCount * 8 + 400);
            text.AppendFormat(CultureInfo.InvariantCulture,
                "{0}, по кадрам: пилот={1}. к - кадр: t, dt мс, шагов физики, затем приращения за кадр в пикселях, вверх и вбок: "
                + "кам, сист, ось, лок, своя, край, цель, земля. ш - шаг: t, ω x y z °/с, корень x y z °/с, доля тангаж крен рыскание, "
                + "сдвиг X Y Z, рычаг, g, флаг на земле",
                Tag, _burstPilot ?? "нет");
            for (int i = 0; i < _burstFrameCount; i += FrameValues)
            {
                text.Append("\nк");
                for (int k = 0; k < FrameValues; k++)
                {
                    text.Append(' ').Append(_burstFrames[i + k].ToString(k == 0 ? "0.000" : k == 2 ? "0" : k == 1 ? "0.0" : "0.000",
                        CultureInfo.InvariantCulture));
                }
            }
            for (int i = 0; i < _burstStepCount; i += StepValues)
            {
                text.Append("\nш");
                for (int k = 0; k < StepValues; k++)
                {
                    text.Append(' ').Append(_burstSteps[i + k].ToString("0.000", CultureInfo.InvariantCulture));
                }
            }
            Debug.Log(text.ToString());
            _burstFrom = -1f;
        }

        // -------------------------------------------------------------------
        // Счёт
        // -------------------------------------------------------------------

        private void NextWindow()
        {
            foreach (Pair pair in _pairs)
            {
                pair.NextWindow();
            }
            foreach (JitterChannel[] channels in _triples)
            {
                foreach (JitterChannel channel in channels)
                {
                    channel.NextWindow();
                }
            }
            _throttle.NextWindow();
            _frames = 0;
            _steps = 0;
            _idleFrames = 0;
            _doubleFrames = 0;
            _handledFrames = 0;
            _longestFrame = 0f;
            _flexMost = 0.0;
            _landedFlips = 0;
        }

        /// <summary>Разрыв: карта, ускорение, другой аппарат. Сравнивать кадр после него с кадром до него нельзя.</summary>
        private void ForgetAll()
        {
            NextWindow();
            foreach (Pair pair in _pairs)
            {
                pair.Forget();
            }
            foreach (JitterChannel[] channels in _triples)
            {
                foreach (JitterChannel channel in channels)
                {
                    channel.Forget();
                }
            }
            _throttle.Forget();
            _rateWas.Forget();
            _rootRateWas.Forget();
            _turnWas.Forget();
            _shiftWas.Forget();
            _throttleWas.Forget();
            _hasLandedWas = false;
            _hasWas = false;
            _hasTargetWas = false;
            _hasGroundWas = false;
            _hasGround = false;
            _farPart = null;
            _stepsInFrame = 0;
            _burstFrom = -1f;
        }

        /// <summary>Два канала картинки: вверх-вниз и вбок, в пикселях.</summary>
        private sealed class Pair
        {
            private readonly string _name;
            private readonly JitterChannel _up = new JitterChannel();
            private readonly JitterChannel _side = new JitterChannel();

            public Pair(string name)
            {
                _name = name;
            }

            public void Add(float up, float side)
            {
                _up.AddStep(up);
                _side.AddStep(side);
            }

            public void NextWindow()
            {
                _up.NextWindow();
                _side.NextWindow();
            }

            public void Forget()
            {
                _up.Forget();
                _side.Forget();
            }

            /// <summary>Уход от соседей, размах за окно и смены знака: сначала вверх-вниз, затем вбок.</summary>
            public void Write(StringBuilder line)
            {
                line.AppendFormat(CultureInfo.InvariantCulture, " {0}={1:0.000}/{2:0.000},р{3:0.00}/{4:0.00},с{5}/{6}",
                    _name, _up.Rms, _side.Rms, _up.Span, _side.Span, _up.Flips, _side.Flips);
            }
        }

        /// <summary>Прошлые значения величин, которые приходят значениями, а не приращениями.</summary>
        private sealed class Sample
        {
            private readonly float[] _was;
            private bool _has;

            public Sample(int size)
            {
                _was = new float[size];
            }

            public void Feed(JitterChannel[] channels, float a, float b, float c)
            {
                Feed(0, a, channels[0]);
                Feed(1, b, channels[1]);
                Feed(2, c, channels[2]);
                _has = true;
            }

            public void Feed(float value, JitterChannel channel)
            {
                Feed(0, value, channel);
                _has = true;
            }

            private void Feed(int i, float value, JitterChannel channel)
            {
                if (_has)
                {
                    channel.AddStep(value - _was[i]);
                }
                _was[i] = value;
            }

            public void Forget()
            {
                _has = false;
            }
        }
    }
}
