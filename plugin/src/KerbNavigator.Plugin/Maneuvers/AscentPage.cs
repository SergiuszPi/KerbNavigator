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
        private string _periapsis = string.Empty;
        private string _inclination = "0";
        private string _lan = string.Empty;
        private string _argument = string.Empty;
        private bool _extraHelp;

        /// <summary>
        /// Ω и ω - разовые (2026-12-09, автор: после загрузки сохранения в полях оставались числа прошлого взлёта):
        /// чистятся при смене сцены, после взлёта и при смене аппарата. Эти два поля - у каждого корабля свои, а
        /// высота и наклонение остаются.
        /// </summary>
        private Guid _fieldsVessel = Guid.Empty;
        private bool _wasRunning;

        /// <summary>«Закрыть» после выполненного взлёта: поля к значениям по умолчанию в <see cref="Update"/>.</summary>
        private bool _pendingReset;

        /// <summary>Когда писать в журнал окно (отладка, раз в 5 с): видно, как оно меняется между кадрами.</summary>
        private float _previewLogAt;
        private bool _pendingExtraHelp;
        private string _turnSpeed = string.Empty;
        private string _turnStart = string.Empty;
        private string _turnEnd = string.Empty;
        private string _filledFor;

        // --- Галочки и кнопка: намерения отрисовки.
        private bool _autoStage = true;
        private bool _limitAoa = true;
        private bool _toPlane;
        private bool? _pendingAutoStage;
        private bool? _pendingLimitAoa;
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
            get { return _pilot.Running || _rounding || _chain; }
        }

        /// <summary>
        /// Первый узел выполнен, второй (апоцентр итоговой орбиты) ещё ждёт (2026-12-09, автор: после скругления окно
        /// «развернулось», хотя взлёт до заданных перицентра и апоцентра не кончен): взлёт для окна ещё идёт - компактный
        /// вид, «Свернуть» и «Остановить» на месте.
        /// </summary>
        private bool _chain;

        /// <summary>На какой узел цепочки (UT) исполнителя уже запускали - на каждый раз.</summary>
        private double _chainStartedFor = double.NaN;

        /// <summary>Из узлов цепочки ждёт ещё второй (подъём апоцентра), а не только поворот плоскости.</summary>
        private bool _secondWaiting;

        /// <summary>«Остановить» нажато на скруглении - второй узел сам не запускать.</summary>
        private bool _stoppedByUser;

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
                    _stoppedByUser = true;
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

            Vessel vessel = FlightGlobals.ActiveVessel;
            bool handed = !_pilot.Running && _pilot.Outcome == "ascHanded" && vessel != null;
            bool secondThere = handed && !double.IsNaN(_pilot.SecondAt) && NodePlanner.HasAt(vessel, _pilot.SecondAt);
            bool thirdThere = handed && !double.IsNaN(_pilot.ThirdAt) && NodePlanner.HasAt(vessel, _pilot.ThirdAt);
            int waiting = (secondThere ? 1 : 0) + (thirdThere ? 1 : 0);
            double next = secondThere ? _pilot.SecondAt : thirdThere ? _pilot.ThirdAt : double.NaN;
            if (_pilot.Running)
            {
                _chainStartedFor = double.NaN;
            }
            if (waiting > 0 && !_executor.Running && next != _chainStartedFor && !_stoppedByUser
                && NodePlanner.Count(vessel) == waiting)
            {
                // Предыдущий узел выполнен и снят - следом следующий узел взлёта, без нажатия.
                _chainStartedFor = next;
                string error = _executor.Start();
                if (error != null)
                {
                    Debug.LogWarning("[KerbNavigator] взлёт: следующий узел не запустился: " + error);
                }
            }
            _chain = waiting > 0 && !_stoppedByUser;
            _secondWaiting = _chain && secondThere;
            if (waiting == 0)
            {
                _stoppedByUser = false;
            }

            bool flying = _pilot.Running;
            _rounding = CompactWindow.Rounding(_rounding || _chain, _wasFlying, flying, _pilot.Outcome == "ascHanded",
                _executor.Running);
            _wasFlying = flying;
        }

        /// <summary>
        /// Поля к значениям по умолчанию (высоты по телу, наклонение 0, Ω и ω пустые): аппарат другой или нажата
        /// «Закрыть» после выполненного взлёта. 2026-12-09, автор: сразу по окончании взлёта не чистить - окно
        /// разворачивается, и пустые поля не говорят, на какую орбиту выходили. Загрузка сохранения - в
        /// <see cref="OnSceneChange"/>.
        /// </summary>
        private void ClearExtras()
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            Guid id = vessel != null ? vessel.id : Guid.Empty;
            bool other = id != _fieldsVessel;
            _wasRunning = _pilot.Running;
            _fieldsVessel = id;
            bool reset = _pendingReset;
            _pendingReset = false;
            if ((reset || other) && !_pilot.Running)
            {
                _lan = string.Empty;
                _argument = string.Empty;
                _filledFor = null;
            }
        }

        /// <summary>Смена сцены: аппарата больше нет - отцепиться; поля заполнятся заново.</summary>
        public void OnSceneChange()
        {
            _lan = string.Empty;
            _argument = string.Empty;
            _fieldsVessel = Guid.Empty;
            _wasRunning = false;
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
            ClearExtras();
            Prefill(bodies, typing);

            if (_pendingExtraHelp)
            {
                _extraHelp = !_extraHelp;
                _pendingExtraHelp = false;
            }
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
            return string.Join("|", new[] { _altitude, _periapsis, _inclination, _lan, _argument, _toPlane.ToString(), _turnSpeed, _turnStart, _turnEnd,
                _autoStage.ToString(), _limitAoa.ToString() });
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
            double minimum = LaunchBudget.Minimum(body.gravParameter, body.Radius,
                settings.Altitude, spin) + SecondBurn(body, settings);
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

        /// <summary>Δv второго узла: с круговой орбиты подъёма до апоцентра (2026-12-09); 0 - орбита круговая.</summary>
        private static double SecondBurn(CelestialBody body, AscentSettings settings)
        {
            double rp = body.Radius + settings.Altitude;
            double ra = body.Radius + settings.Apoapsis;
            if (ra <= rp)
            {
                return 0.0;
            }
            return Math.Sqrt(2.0 * body.gravParameter * ra / (rp * (ra + rp))) - Math.Sqrt(body.gravParameter / rp);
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
            // Строка «Высота орбиты» - два поля: перицентр и апоцентр (2026-12-09); поле апоцентра - прежнее
            // _altitude: к нему идёт разгон. Равные - круговая орбита.
            double periapsis;
            if (!ManeuversTab.Parse(_periapsis, out periapsis) || periapsis <= 0.0)
            {
                return string.Format(T("badNumber"), T("ascPeriapsis"));
            }
            if (!ManeuversTab.Parse(_altitude, out altitude) || altitude < periapsis)
            {
                return string.Format(T("badNumber"), T("ascApoapsis"));
            }
            // В плоскость цели наклонение берётся у неё - поле не нужно.
            ITargetable target = _toPlane ? Target() : null;
            double lan = double.NaN, argument = double.NaN;
            if (!string.IsNullOrWhiteSpace(_argument)
                && (!ManeuversTab.Parse(_argument, out argument) || argument < 0.0 || argument >= 360.0))
            {
                return string.Format(T("badNumber"), T("ascArgument"));
            }
            bool byLan = !_toPlane && !string.IsNullOrWhiteSpace(_lan);
            if (byLan && (!ManeuversTab.Parse(_lan, out lan) || lan < 0.0 || lan >= 360.0))
            {
                return string.Format(T("badNumber"), T("ascLan"));
            }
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
            Vessel vessel = FlightGlobals.ActiveVessel;
            Orbit lanOrbit = null;
            if (byLan && vessel != null && vessel.mainBody != null)
            {
                // Орбита нужна ради плоскости: размер любой, форма круглая (2026-12-09).
                lanOrbit = new Orbit(inclination, 0.0, vessel.mainBody.Radius * 2.0, lan, 0.0, 0.0, 0.0, vessel.mainBody);
            }
            settings = new AscentSettings
            {
                Lan = lan,
                Argument = argument,
                LanOrbit = lanOrbit,
                PlaneName = _toPlane ? (target != null ? target.GetDisplayName() : string.Empty)
                    : byLan ? "Ω " + Degrees(lan) : string.Empty,
                Altitude = periapsis * 1000.0,
                Periapsis = periapsis * 1000.0,
                Apoapsis = altitude * 1000.0,
                Inclination = inclination,
                TurnStart = start * 1000.0,
                TurnSpeed = speed,
                TurnEnd = end * 1000.0,
                AutoStage = _autoStage,
                LimitAoa = _limitAoa,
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
            _periapsis = _altitude;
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
                // Окно - только пока аппарат на земле или воде (2026-12-09): после взлёта на суборбите строка про окно через 7 мин
                // выглядела как ожидание, а ждать уже нечего.
                Vessel flying = FlightGlobals.ActiveVessel;
                bool grounded = flying != null && (flying.LandedOrSplashed || flying.situation == Vessel.Situations.PRELAUNCH);
                if (_hint == null && settings != null && settings.InPlane && grounded)
                {
                    _preview = Preview(settings, name, duration);
                    _remind.Visible = !double.IsNaN(_planeAt) && PauseReminder.Offered(false, _planeAt - Planetarium.GetUniversalTime());
                }
            }
            RefreshRemind(duration);
            _status = Status(execStatus, name, duration);

            // После итога - и почему кнопка бледна; пока скругляет исполнитель,
            // его ход уже в итоге, а «идёт выполнение манёвра» лишнее.
            bool rounding = _pilot.Outcome == "ascHanded" && _executor.Running;
            string after = _chain ? null : _hint ?? _preview;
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
            if (vessel == null || (_toPlane && target == null) || double.IsNaN(_planeAt)
                || NodeReminder.MineAscent(vessel) != null)
            {
                return;
            }
            string title = vessel.GetDisplayName() + " -> "
                + string.Format(T("ascAlarm"), _toPlane ? target.GetDisplayName() : "Ω " + _lan + "°");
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
                : settings.InPlane
                ? string.Format(T("ascCompactPlane"), ManeuversTab.Km(settings.Altitude), settings.PlaneName)
                : string.Format(T("ascCompact"), ManeuversTab.Km(settings.Altitude), Degrees(settings.Inclination));
        }

        /// <summary>
        /// Окно взлёта в плоскость цели, пока не нажали: когда она пройдёт над
        /// стартом и каким курсом, а не проходит - сколько останется.
        /// </summary>
        private string Preview(AscentSettings settings, Func<string, string> name, Func<double, string> duration)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            Orbit plane = settings.PlaneOrbit;
            PlaneWindow window = AscentPilot.PlaneWindowFor(vessel, plane, settings.Argument);
            string target = settings.ToPlane ? TargetName(settings.Plane, name) : settings.PlaneName;
            // Дальше десяти минут - с точностью до минуты (2026-12-09, автор: секунды в строке «дёргаются»): живой счёт
            // по секундам до окна в часах - шум, а не сведения.
            double shown = window.Wait > 600.0 ? Math.Round(window.Wait / 60.0) * 60.0 : window.Wait;
            if (DebugMode.On && Time.realtimeSinceStartup >= _previewLogAt)
            {
                _previewLogAt = Time.realtimeSinceStartup + 5f;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] взлёт: окно через {0:0.0} с, курс {1:0.0}°, UT {2:0.0}, широта {3:0.000}°",
                    window.Wait, window.Azimuth, Planetarium.GetUniversalTime(), vessel.latitude));
            }
            if (window.Reachable)
            {
                _planeAt = Planetarium.GetUniversalTime() + window.Wait;
                return string.Format(T("ascPlaneNext"), target, duration(shown), Degrees(window.Azimuth),
                    Degrees(plane.inclination));
            }
            return string.Format(T("ascPlaneMiss"), target, Degrees(Math.Abs(vessel.latitude)), Degrees(plane.inclination),
                duration(shown), Degrees(window.Miss));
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
                        string target = _pilot.Settings.ToPlane ? TargetName(_pilot.Settings.Plane, name) : _pilot.Settings.PlaneName;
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
                    // Второй узел ещё впереди - взлёт не кончен, и «закончен» было бы неправдой (2026-12-09).
                    string done = _secondWaiting
                        ? string.Format(T("ascSecond"), ManeuversTab.Km(_pilot.FinalApoapsis),
                            ManeuversTab.Km(_pilot.Settings.Apoapsis))
                        : _chain
                        ? string.Format(T("ascPlaneTurn"), ManeuversTab.Km(_pilot.FinalApoapsis))
                        : string.Format(T("ascHanded"), ManeuversTab.Km(_pilot.FinalApoapsis));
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
            ManeuversTab.DrawOrbitRow(styles, T("ascAltitude"), T("ascPeriapsis"), ref _periapsis, T("ascApoapsis"),
                ref _altitude, km, width);
            // В плоскость цели наклонение - у цели: поле бледное и показывает
            // его, ручное число ждёт, пока галочку не снимут.
            // Наклонение и «В плоскость цели» - одна строка; ниже узел и аргумент перицентра (2026-12-09): без цели
            // они задают плоскость и положение в ней, как в контрактах на орбиту.
            GUI.enabled = was && !_pilot.Running && !_toPlane;
            bool toPlane;
            if (_toPlane)
            {
                toPlane = ManeuversTab.DrawFieldToggle(styles, "ascInclination", T("ascInclination"), ref _planeInclination,
                    "°", T("ascToPlane"), _toPlane, width, was && !_pilot.Running);
            }
            else
            {
                toPlane = ManeuversTab.DrawFieldToggle(styles, "ascInclination", T("ascInclination"), ref _inclination,
                    "°", T("ascToPlane"), _toPlane, width, was && !_pilot.Running);
            }
            if (toPlane != _toPlane)
            {
                _pendingToPlane = toPlane;
            }
            GUI.enabled = was && !_pilot.Running;
            bool was2 = GUI.enabled;
            GUI.enabled = was;
            bool info = ManeuversTab.DrawExtraRow(styles, T("ascExtra"), ref _lan, !_toPlane && was2, ref _argument, was2,
                width);
            if (info)
            {
                _pendingExtraHelp = true;
            }
            GUI.enabled = was2;
            if (_extraHelp)
            {
                GUILayout.Label(T("ascExtraHelp"), styles.MutedLabel, GUILayout.Width(width));
            }
            string ms = LaunchStrings.T("dv").Replace("{0:N0}", "").Trim();
            ManeuversTab.DrawFieldPair(styles, T("ascTurnStart"), "ascTurnSpeed", ref _turnSpeed,
                ms + " " + T("ascOr"), "ascTurnStart", ref _turnStart, km, width);
            _turnEnd = ManeuversTab.DrawField(styles, "ascTurnEnd", T("ascTurnEnd"), _turnEnd, km, width);

            GUILayout.Space(4f);
            bool autoStage = styles.Check(_autoStage, T("ascAutoStage"), width);
            if (autoStage != _autoStage)
            {
                _pendingAutoStage = autoStage;
            }
            bool limitAoa = styles.Check(_limitAoa, T("ascLimitAoa"), width);
            if (limitAoa != _limitAoa)
            {
                _pendingLimitAoa = limitAoa;
            }
            GUI.enabled = was;

            GUILayout.Space(4f);
            GUILayout.Label(T("ascNote"), styles.MutedLabel, GUILayout.Width(width));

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

        /// <summary>Ряд кнопок внизу окна, под прокруткой, во всю ширину (2026-12-22, просьба автора): «Закрыть» - по правому краю ярлыков.</summary>
        public void DrawFooter(float width, WindowStyles styles, KerbNavigatorLauncher host)
        {
            bool was = GUI.enabled;
            styles.DrawSeparator();
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUI.enabled = was && PilotButtons.CanStart(Underway, _hint);
            if (GUILayout.Button(T("lndCalc"), styles.FooterButton))
            {
                _pendingCalc = true;
            }
            GUI.enabled = was && PilotButtons.CanStart(Underway, _hint) && _calcLine != null && _calcEnough;
            if (GUILayout.Button(T("lndRun"), styles.FooterButton))
            {
                _buttons.PressStart();
            }
            GUI.enabled = was;
            // «Напомнить» - в том же ряду, что остальные кнопки (2026-12-09, просьба автора).
            _remind.DrawInline(styles);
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
            if (ManeuversTab.DrawClose(styles, host) && !_pilot.Running && _pilot.Outcome == "ascHanded")
            {
                _pendingReset = true;
            }
            GUILayout.EndHorizontal();
        }
    }
}
