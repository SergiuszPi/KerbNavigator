using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Launch;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Подвкладка «Взлёт» вкладки Kerb Maneuvers (2026-10-30): поля
    /// автопилота взлёта (<see cref="AscentPilot"/>), «Взлёт», рядом на ходу -
    /// «Остановить», - и что автопилот делает. Своё у подвкладки - поля и
    /// надписи; исполнитель узла общий с «Построить манёвр»: он скругляет
    /// орбиту после взлёта.
    /// <para>
    /// Как и вся вкладка: отрисовка ставит намерения, применяет их
    /// <see cref="Update"/>. Поля заполняются числами тела раз на тело - от
    /// них и правят: высота орбиты - низкая орбита, как у справочника и окон
    /// запуска; начало разворота - формулами по давлению, тяготению и радиусу тела
    /// (<see cref="AscentProfile.DefaultTurnSpeed"/>,
    /// <see cref="AscentProfile.DefaultTurnStart"/>), конец - по атмосфере
    /// (<see cref="AscentProfile.DefaultTurnEnd"/>).
    /// </para>
    /// </summary>
    internal sealed class AscentPage : ICompactPage
    {
        private readonly AscentPilot _pilot;
        private readonly ManeuverExecutor _executor;

        /// <summary>«Свернуть»: снова компактное окно. Намерение, применяет вкладка.</summary>
        private readonly Action _collapse;

        // --- Исполнитель скругляет орбиту после взлёта: для компактного окна манёвр идёт.
        private bool _wasFlying;
        private bool _rounding;

        // --- Поля - строки как набраны. Пишет их отрисовка, читает Update.
        private string _altitude = string.Empty;
        private string _inclination = "0";
        private string _turnSpeed = string.Empty;
        private string _turnStart = string.Empty;
        private string _turnEnd = string.Empty;
        private string _filledFor;

        // --- Галочки и кнопка: намерения отрисовки.
        private bool _autoStage = true;
        private bool _limitAoa = true;
        private bool _circularize = true;
        private bool _toPlane;
        private bool? _pendingAutoStage;
        private bool? _pendingLimitAoa;
        private bool? _pendingCircularize;
        private bool? _pendingToPlane;
        private readonly PilotButtons _buttons = new PilotButtons();

        /// <summary>
        /// «Напомнить» перед взлётом в плоскость цели (2026-12-04, просьба автора: плоскость пройдёт над стартом через
        /// 18 суток). Своя кнопка страницы, не вкладки: к узлам она отношения не имеет.
        /// </summary>
        private readonly RemindButton _remind = new RemindButton();

        /// <summary>Когда плоскость цели пройдёт над стартом, UT; не число - кнопки нет.</summary>
        private double _planeAt = double.NaN;

        private bool _remindFailed;

        // --- Надписи - собирает Update.
        private string _hint;
        private string _status;
        private string _message;

        /// <summary>Когда плоскость цели пройдёт над стартом - пока взлёт не начат; <c>null</c> - без плоскости.</summary>
        private string _preview;

        // --- Расчёт до запуска (2026-12-05): «Рассчитать» показывает Δv, «Выполнить» запускает.
        private bool _pendingCalc;
        private string _calcLine;
        private string _calcFor;
        private bool _calcEnough;

        /// <summary>Наклонение плоскости цели - его показывает бледное поле в плоскость цели; плоскости нет - прочерк.</summary>
        private string _planeInclination = "-";

        /// <summary>Настройки строкой компактного окна - и пока скругляет исполнитель.</summary>
        private string _compactSettings;

        public AscentPage(ManeuverExecutor executor, Action collapse)
        {
            _executor = executor;
            _pilot = new AscentPilot(executor);
            _collapse = collapse;
        }

        public bool Running
        {
            get { return _pilot.Running; }
        }

        public bool Underway
        {
            get { return _pilot.Running || _rounding; }
        }

        public string CompactTitle
        {
            get { return T("ascTitle"); }
        }

        public string CompactSettings
        {
            get { return _compactSettings; }
        }

        public string CompactStatus
        {
            get { return _status; }
        }

        /// <summary>Автопилот уже передал скругление - останавливается исполнитель, узел остаётся, SAS держит положение.</summary>
        public void StopUnderway()
        {
            switch (PilotButtons.Target(_pilot.Running, _rounding && _executor.Running))
            {
                case StopTarget.Pilot:
                    _pilot.Stop();
                    ManeuversTab.StopWarp("взлёт");
                    break;
                case StopTarget.Executor:
                    _executor.StopAndHold();
                    ManeuversTab.StopWarp("взлёт, скругление");
                    break;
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
                Debug.LogError("[KerbNavigator] взлёт: " + e);
                _pilot.Stop();
            }

            bool flying = _pilot.Running;
            _rounding = CompactWindow.Rounding(_rounding, _wasFlying, flying, _pilot.Outcome == "ascHanded",
                _executor.Running);
            _wasFlying = flying;
        }

        /// <summary>Смена сцены: аппарата больше нет - отцепиться; поля заполнятся заново.</summary>
        public void OnSceneChange()
        {
            _pilot.Abandon();
            _buttons.Forget();
            _remind.Forget();
            _planeAt = double.NaN;
            _remindFailed = false;
            _filledFor = null;
            _message = null;
            _wasFlying = false;
            _rounding = false;
        }

        /// <summary>
        /// Окно на экране: поля по телу, намерения, надписи.
        /// <paramref name="execStatus"/> - что делает исполнитель, по нему
        /// видно скругление после взлёта; <paramref name="busy"/> - ключ
        /// «сначала остановите» исполнителя или другого автопилота;
        /// <paramref name="duration"/> - срок по календарю игры.
        /// </summary>
        public void Update(Dictionary<string, LaunchBody> bodies, bool typing, string execStatus,
            Func<string, string> name, string busy, Func<double, string> duration)
        {
            Prefill(bodies, typing);

            if (_pendingToPlane.HasValue)
            {
                _toPlane = _pendingToPlane.Value;
                _pendingToPlane = null;
            }

            if (_pendingAutoStage.HasValue)
            {
                _autoStage = _pendingAutoStage.Value;
                _pendingAutoStage = null;
            }
            if (_pendingLimitAoa.HasValue)
            {
                _limitAoa = _pendingLimitAoa.Value;
                _pendingLimitAoa = null;
            }
            if (_pendingCircularize.HasValue)
            {
                _circularize = _pendingCircularize.Value;
                _pendingCircularize = null;
            }
            if (_remind.Take())
            {
                Remind();
            }
            if (_pendingCalc)
            {
                _pendingCalc = false;
                Calculate(busy);
            }
            // Поля менялись после расчёта - он больше не про них.
            if (_calcLine != null && (_calcFor != SettingsKey() || _pilot.Running))
            {
                _calcLine = null;
                _calcEnough = false;
            }
            if (_buttons.TakeStart(Underway))
            {
                Begin(name, busy);
            }

            Refresh(execStatus, name, busy, duration);
        }

        /// <summary>Поля и галочки одной строкой: расчёт годится, пока она та же.</summary>
        private string SettingsKey()
        {
            return string.Join("|", new[] { _altitude, _inclination, _toPlane.ToString(), _turnSpeed, _turnStart, _turnEnd,
                _autoStage.ToString(), _limitAoa.ToString(), _circularize.ToString() });
        }

        /// <summary>
        /// Нажата «Рассчитать» (2026-12-05, просьба автора: до взлёта показать, сколько нужно Δv, и только потом «Выполнить»).
        /// Нижняя граница без потерь на тяжесть и воздух (<see cref="LaunchBudget"/>): точнее модели взлёта нет,
        /// поэтому «Выполнить» закрыта, только когда не хватает и этого.
        /// </summary>
        private void Calculate(string busy)
        {
            _message = null;
            _calcLine = null;
            _calcEnough = false;
            if (busy != null)
            {
                _message = T(busy);
                return;
            }
            AscentSettings settings;
            string error = Settings(out settings);
            if (error != null)
            {
                _message = error;
                return;
            }
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (vessel == null)
            {
                return;
            }
            CelestialBody body = vessel.mainBody;
            double spin = LaunchBudget.Spin(body.Radius, body.rotates ? body.rotationPeriod : 0.0, vessel.latitude, settings.Inclination);
            double minimum = LaunchBudget.Minimum(body.gravParameter, body.Radius, settings.Altitude, spin);
            VesselDeltaV data = vessel.VesselDeltaV;
            double have = data != null && data.IsReady && data.TotalDeltaVActual > 0.0 ? data.TotalDeltaVActual : double.PositiveInfinity;
            _calcEnough = have >= minimum;
            string budget = double.IsInfinity(have) ? T("lndPrevUnknown") : Speed(have);
            _calcLine = string.Format(T(body.atmosphere ? "ascPrevAir" : "ascPrev"), Speed(minimum), ManeuversTab.Km(settings.Altitude), budget);
            if (!_calcEnough)
            {
                _calcLine += " " + T("ascPrevShort");
            }
            _calcFor = SettingsKey();
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] взлёт: расчёт: не меньше {0:0.0} м/с до {1:0.0} км над уровнем моря, вращение тела {2:0.0} м/с, у аппарата {3:0.0} м/с",
                minimum, settings.Altitude / 1000.0, spin, have));
        }

        private static string Speed(double value)
        {
            return string.Format(KerbNavigator.Domain.Atlas.AtlasText.Numbers(KerbNavigator.Atlas.AtlasTab.Language), T("speed"), value);
        }

        /// <summary>Нажата «Взлёт»: начать.</summary>
        private void Begin(Func<string, string> name, string busy)
        {
            _message = null;
            if (busy != null)
            {
                _message = T(busy);
                return;
            }

            AscentSettings settings;
            string error = Settings(out settings);
            if (error != null)
            {
                _message = error;
                return;
            }
            _pilot.ClearOutcome();
            _executor.ClearOutcome();
            string blocker = _pilot.Start(settings);
            if (blocker != null)
            {
                _message = BlockerText(blocker, name);
            }
        }

        /// <summary>
        /// Надпись запрета: у «орбита ниже атмосферы» - тело и высота его
        /// атмосферы, у «цель вокруг другого тела» - цель и тело старта.
        /// </summary>
        private static string BlockerText(string blocker, Func<string, string> name)
        {
            CelestialBody body = FlightGlobals.ActiveVessel.mainBody;
            switch (blocker)
            {
                case "ascLow":
                    return string.Format(T("ascLow"), name(body.bodyName), ManeuversTab.Km(body.atmosphereDepth));
                case "ascTargetOther":
                    return string.Format(T("ascTargetOther"), TargetName(Target(), name), name(body.bodyName));
                default:
                    return T(blocker);
            }
        }

        /// <summary>Цель игры; нет - <c>null</c>.</summary>
        private static ITargetable Target()
        {
            return FlightGlobals.fetch != null ? FlightGlobals.fetch.VesselTarget : null;
        }

        /// <summary>Имя цели: у тела - как в окне, у аппарата - как у игры.</summary>
        private static string TargetName(ITargetable target, Func<string, string> name)
        {
            var body = target as CelestialBody;
            return body != null ? name(body.bodyName) : target != null ? target.GetDisplayName() : string.Empty;
        }

        /// <summary>Настройки из полей; <c>null</c> - разобраны, иначе надпись, что не так.</summary>
        private string Settings(out AscentSettings settings)
        {
            settings = null;
            double altitude, inclination, speed, start, end;
            if (!ManeuversTab.Parse(_altitude, out altitude) || altitude <= 0.0)
            {
                return string.Format(T("badNumber"), T("ascAltitude"));
            }
            // В плоскость цели наклонение берётся у неё - поле не нужно.
            ITargetable target = _toPlane ? Target() : null;
            Orbit plane = target != null ? target.GetOrbit() : null;
            if (_toPlane)
            {
                inclination = plane != null ? plane.inclination : 0.0;
            }
            else if (!ManeuversTab.Parse(_inclination, out inclination) || inclination < 0.0 || inclination > 180.0)
            {
                return T("badInclination");
            }
            if (!ManeuversTab.Parse(_turnSpeed, out speed) || speed < 0.0
                || !ManeuversTab.Parse(_turnStart, out start) || start < 0.0)
            {
                return string.Format(T("badNumber"), T("ascTurnStart"));
            }
            if (!ManeuversTab.Parse(_turnEnd, out end) || end <= 0.0)
            {
                return string.Format(T("badNumber"), T("ascTurnEnd"));
            }
            settings = new AscentSettings
            {
                Altitude = altitude * 1000.0,
                Inclination = inclination,
                TurnStart = start * 1000.0,
                TurnSpeed = speed,
                TurnEnd = end * 1000.0,
                AutoStage = _autoStage,
                LimitAoa = _limitAoa,
                Circularize = _circularize,
                ToPlane = _toPlane,
                Plane = target,
            };
            return null;
        }

        /// <summary>
        /// Поля - числами тела, под которым аппарат, раз на тело: высота -
        /// низкая орбита (10 км над атмосферой или рельефом), разворот - по
        /// атмосфере тела. Пока в поле вводят или идёт взлёт, не трогаем.
        /// </summary>
        private void Prefill(Dictionary<string, LaunchBody> bodies, bool typing)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            CelestialBody body = vessel != null ? vessel.mainBody : null;
            if (body == null || typing || _pilot.Running || body.bodyName == _filledFor)
            {
                return;
            }
            _filledFor = body.bodyName;

            bool atmosphere = body.atmosphere && body.atmosphereDepth > 0.0;
            LaunchBody known;
            double low = bodies != null && bodies.TryGetValue(body.bodyName, out known) && known.LowOrbitRadius > body.Radius
                ? known.LowOrbitRadius - body.Radius
                : (atmosphere ? body.atmosphereDepth : 0.0) + 10000.0;
            double target = Math.Round(low / 1000.0) * 1000.0;
            _altitude = ManeuversTab.Number(target / 1000.0, "0");
            _inclination = "0";
            double pressure = atmosphere ? body.atmospherePressureSeaLevel : 0.0;
            double gravity = body.gravParameter / (body.Radius * body.Radius);
            double speed = AscentProfile.DefaultTurnSpeed(pressure, gravity, body.Radius);
            double start = AscentProfile.DefaultTurnStart(pressure, gravity);
            _turnSpeed = ManeuversTab.Number(speed, speed >= 10.0 ? "0" : "0.#");
            _turnStart = ManeuversTab.Number(start / 1000.0, "0.#");
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] взлёт: начало разворота у {0}: {1:0.0} м/с или {2:0.00} км (давление {3:0.###} кПа, тяготение {4:0.###} м/с², радиус {5:0} км)",
                body.bodyName, speed, start / 1000.0, pressure, gravity, body.Radius / 1000.0));
            _turnEnd = ManeuversTab.Number(
                Math.Round(AscentProfile.DefaultTurnEnd(atmosphere, body.atmosphereDepth, target) / 100.0) / 10.0, "0.#");
        }

        /// <summary>
        /// Почему «Взлёт» бледна и что делает автопилот или чем кончил; можно
        /// взлетать в плоскость цели - когда она пройдёт над стартом.
        /// </summary>
        private void Refresh(string execStatus, Func<string, string> name, string busy, Func<double, string> duration)
        {
            _hint = null;
            _preview = null;
            _planeAt = double.NaN;
            _remind.Visible = false;
            _planeInclination = PlaneInclination();
            if (!_pilot.Running)
            {
                AscentSettings settings;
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
                    string blocker = AscentPilot.Blocker(settings);
                    _hint = blocker != null ? BlockerText(blocker, name) : null;
                }
                if (_hint == null && settings != null && settings.ToPlane)
                {
                    _preview = Preview(settings, name, duration);
                    _remind.Visible = !double.IsNaN(_planeAt) && PauseReminder.Offered(false, false, _planeAt - Planetarium.GetUniversalTime());
                }
            }
            RefreshRemind(duration);
            _status = Status(execStatus, name, duration);

            // После итога - и почему кнопка бледна; пока скругляет исполнитель,
            // его ход уже в итоге, а «идёт выполнение манёвра» лишнее.
            bool rounding = _pilot.Outcome == "ascHanded" && _executor.Running;
            string after = _hint ?? _preview;
            if (_status != null && after != null && after != _status && !rounding)
            {
                _status += "\n" + after;
            }
            if (_pilot.Running && _pilot.Settings != null)
            {
                _compactSettings = CompactLine(_pilot.Settings, name);
            }
        }

        /// <summary>
        /// Нажата «Напомнить»: пауза игры за 5 минут до того, как плоскость цели пройдёт над стартом, в «Будильнике»
        /// (<see cref="NodeReminder.CreateAscent"/>). Время - с прошлого обновления надписей, не старше секунды.
        /// </summary>
        private void Remind()
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            ITargetable target = Target();
            if (vessel == null || target == null || double.IsNaN(_planeAt) || NodeReminder.MineAscent(vessel) != null)
            {
                return;
            }
            string title = vessel.GetDisplayName() + " -> " + string.Format(T("ascAlarm"), target.GetDisplayName());
            _remindFailed = NodeReminder.CreateAscent(vessel, _planeAt, title) == null;
        }

        /// <summary>
        /// Строка и бледность кнопки: свой будильник - когда сработает; не поставился - «см. KSP.log». Название цели в
        /// названии будильника - как у игры, не переведённое.
        /// </summary>
        private void RefreshRemind(Func<double, string> duration)
        {
            AlarmTypeBase own = NodeReminder.MineAscent(FlightGlobals.ActiveVessel);
            if (own != null && !_pilot.Running)
            {
                _remind.Visible = true;
                string line = string.Format(T("ascRemindSet"), duration(own.ut - Planetarium.GetUniversalTime()));
                _remind.Hint = line;
                _remind.Line = line;
            }
            else
            {
                _remind.Hint = null;
                _remind.Line = _remind.Visible && _remindFailed ? T("remindFailed") : null;
            }
        }

        /// <summary>Настройки взлёта строкой компактного окна.</summary>
        private static string CompactLine(AscentSettings settings, Func<string, string> name)
        {
            return settings.ToPlane
                ? string.Format(T("ascCompactPlane"), ManeuversTab.Km(settings.Altitude), TargetName(settings.Plane, name))
                : string.Format(T("ascCompact"), ManeuversTab.Km(settings.Altitude), Degrees(settings.Inclination));
        }

        /// <summary>
        /// Окно взлёта в плоскость цели, пока не нажали: когда она пройдёт над
        /// стартом и каким курсом, а не проходит - сколько останется.
        /// </summary>
        private string Preview(AscentSettings settings, Func<string, string> name, Func<double, string> duration)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            Orbit plane = settings.Plane.GetOrbit();
            PlaneWindow window = AscentPilot.PlaneWindowFor(vessel, plane);
            string target = TargetName(settings.Plane, name);
            if (window.Reachable)
            {
                _planeAt = Planetarium.GetUniversalTime() + window.Wait;
                return string.Format(T("ascPlaneNext"), target, duration(window.Wait), Degrees(window.Azimuth),
                    Degrees(plane.inclination));
            }
            return string.Format(T("ascPlaneMiss"), target, Degrees(Math.Abs(vessel.latitude)), Degrees(plane.inclination),
                duration(window.Wait), Degrees(window.Miss));
        }

        /// <summary>
        /// Что показать в бледном поле наклонения в плоскость цели (2026-11-02):
        /// под ним стоял ручной «0», а взлетали в 180° - путало. Показываем
        /// наклонение плоскости: во время взлёта - взятой при нажатии, иначе
        /// цели; цели нет или она у другого тела - прочерк, почему - в надписи.
        /// Ручное число не трогаем: снимут галочку - вернётся оно.
        /// </summary>
        private string PlaneInclination()
        {
            ITargetable target = _pilot.Running && _pilot.Settings != null && _pilot.Settings.ToPlane
                ? _pilot.Settings.Plane
                : Target();
            Orbit plane = target != null ? target.GetOrbit() : null;
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (plane == null || vessel == null || plane.referenceBody != vessel.mainBody)
            {
                return "-";
            }
            return ManeuversTab.Number(plane.inclination, "0.#");
        }

        private string Status(string execStatus, Func<string, string> name, Func<double, string> duration)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (_pilot.Running && vessel != null)
            {
                string line;
                switch (_pilot.Current)
                {
                    case AscentPilot.Phase.Wait:
                        string target = TargetName(_pilot.Settings.Plane, name);
                        line = _pilot.Window.Reachable
                            ? string.Format(T("ascPlaneWait"), target, duration(_pilot.LaunchIn), Degrees(_pilot.Window.Azimuth))
                            : string.Format(T("ascPlaneWaitMiss"), target, duration(_pilot.LaunchIn),
                                Degrees(_pilot.Window.Miss));
                        break;
                    case AscentPilot.Phase.Vertical:
                        line = string.Format(T("ascVertical"), ManeuversTab.Km(vessel.altitude),
                            ManeuversTab.Number(vessel.srfSpeed, "0"), ManeuversTab.Km(_pilot.TurnStartAltitude),
                            ManeuversTab.Number(_pilot.Settings.TurnSpeed, "0.#"));
                        break;
                    case AscentPilot.Phase.Turn:
                        line = string.Format(T("ascTurn"), Degrees(_pilot.Pitch), Degrees(_pilot.Heading),
                            ManeuversTab.Km(vessel.orbit.ApA), ManeuversTab.Km(_pilot.Settings.Altitude));
                        break;
                    default:
                        line = string.Format(T("ascCoast"), ManeuversTab.Km(vessel.orbit.ApA),
                            ManeuversTab.Km(vessel.mainBody.atmosphereDepth));
                        break;
                }
                if (_pilot.Igniting)
                {
                    line += " " + T("ascWillIgnite");
                }
                if (_pilot.Staging != null)
                {
                    line += " " + T(_pilot.Staging);
                }
                return line;
            }

            switch (_pilot.Outcome)
            {
                case null:
                    return _message;
                case "ascHanded":
                    string done = string.Format(T("ascHanded"), ManeuversTab.Km(_pilot.FinalApoapsis));
                    return execStatus != null ? done + " " + execStatus : done;
                case "ascNodeOnly":
                    return string.Format(T("ascNodeOnly"), ManeuversTab.Km(_pilot.FinalApoapsis),
                        T(_pilot.HandoverError));
                case "ascCoastDone":
                    return string.Format(T("ascCoastDone"), ManeuversTab.Km(_pilot.FinalApoapsis));
                default:
                    return T(_pilot.Outcome);
            }
        }

        private static string Degrees(double value)
        {
            return value.ToString("0.0", AtlasNumbers) + "°";
        }

        private static NumberFormatInfo AtlasNumbers
        {
            get { return KerbNavigator.Domain.Atlas.AtlasText.Numbers(KerbNavigator.Atlas.AtlasTab.Language); }
        }

        /// <summary>
        /// Поля, галочки, «Взлёт» и «Закрыть», под ними - что делает автопилот,
        /// а если стоит - почему кнопка бледна или чем кончил. Пока идёт взлёт,
        /// поля бледные: настройки взяты при нажатии; пока идёт взлёт или
        /// скругление - рядом с «Взлёт» «Остановить» и «Свернуть».
        /// </summary>
        public void Draw(float width, WindowStyles styles, KerbNavigatorLauncher host)
        {
            GUILayout.Label(T("ascTitle"), styles.SectionHeader, GUILayout.Width(width));

            string km = LaunchStrings.T("km").Replace("{0:N0}", "").Trim();
            bool was = GUI.enabled;
            GUI.enabled = was && !_pilot.Running;
            _altitude = ManeuversTab.DrawField(styles, "ascAltitude", T("ascAltitude"), _altitude, km, width);
            // В плоскость цели наклонение - у цели: поле бледное и показывает
            // его, ручное число ждёт, пока галочку не снимут.
            GUI.enabled = was && !_pilot.Running && !_toPlane;
            if (_toPlane)
            {
                ManeuversTab.DrawField(styles, "ascInclination", T("ascInclination"), _planeInclination, "°", width);
            }
            else
            {
                _inclination = ManeuversTab.DrawField(styles, "ascInclination", T("ascInclination"), _inclination, "°",
                    width);
            }
            GUI.enabled = was && !_pilot.Running;
            bool toPlane = GUILayout.Toggle(_toPlane, T("ascToPlane"), styles.Toggle);
            if (toPlane != _toPlane)
            {
                _pendingToPlane = toPlane;
            }
            string ms = LaunchStrings.T("dv").Replace("{0:N0}", "").Trim();
            ManeuversTab.DrawFieldPair(styles, T("ascTurnStart"), "ascTurnSpeed", ref _turnSpeed,
                ms + " " + T("ascOr"), "ascTurnStart", ref _turnStart, km, width);
            _turnEnd = ManeuversTab.DrawField(styles, "ascTurnEnd", T("ascTurnEnd"), _turnEnd, km, width);

            GUILayout.Space(4f);
            bool autoStage = GUILayout.Toggle(_autoStage, T("ascAutoStage"), styles.Toggle);
            if (autoStage != _autoStage)
            {
                _pendingAutoStage = autoStage;
            }
            bool limitAoa = GUILayout.Toggle(_limitAoa, T("ascLimitAoa"), styles.Toggle);
            if (limitAoa != _limitAoa)
            {
                _pendingLimitAoa = limitAoa;
            }
            bool circularize = GUILayout.Toggle(_circularize, T("ascCircularize"), styles.Toggle);
            if (circularize != _circularize)
            {
                _pendingCircularize = circularize;
            }
            GUI.enabled = was;

            GUILayout.Space(4f);
            GUILayout.Label(T("ascNote"), styles.MutedLabel, GUILayout.Width(width));
            styles.DrawSeparator();

            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUI.enabled = was && PilotButtons.CanStart(Underway, _hint);
            if (GUILayout.Button(T("lndCalc"), styles.Button))
            {
                _pendingCalc = true;
            }
            GUI.enabled = was && PilotButtons.CanStart(Underway, _hint) && _calcLine != null && _calcEnough;
            if (GUILayout.Button(T("lndRun"), styles.Button))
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
                if (GUILayout.Button(T("collapse"), styles.Button))
                {
                    _collapse();
                }
            }
            GUILayout.FlexibleSpace();
            ManeuversTab.DrawClose(styles, host);
            GUILayout.EndHorizontal();
            _remind.DrawRow(styles, width);

            string line = _status ?? (_pilot.Running ? null : _hint ?? _preview);
            if (!_pilot.Running && _calcLine != null)
            {
                line = line != null ? _calcLine + "\n" + line : _calcLine;
            }
            if (line != null)
            {
                GUILayout.Label(line, styles.MutedLabel, GUILayout.Width(width));
            }
            _remind.DrawLine(styles, width);
        }

        private static string T(string key)
        {
            return ManeuverStrings.T(key);
        }
    }
}
