using System;
using System.Globalization;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Подвкладка «Посадка» вкладки Kerb Maneuvers (2026-10-30): скорость
    /// касания, галочки автопилота посадки (<see cref="LandingPilot"/>),
    /// «Сесть», рядом на ходу - «Остановить», - и что автопилот делает. Как и вся
    /// вкладка: отрисовка ставит намерения, применяет их <see cref="Update"/>.
    /// </summary>
    internal sealed class LandingPage : ICompactPage
    {
        private readonly LandingPilot _pilot;

        /// <summary>«Свернуть»: снова компактное окно. Намерение, применяет вкладка.</summary>
        private readonly Action _collapse;

        // --- Поля - строки как набраны. Пишет их отрисовка, читает Update.
        private string _touchdown = "1";
        private string _latitude = string.Empty;
        private string _longitude = string.Empty;

        // --- Галочки и кнопки: намерения отрисовки.
        private bool _autoStage = true;
        private bool _gear = true;
        private bool _chutes = true;
        private bool _toPoint;
        private bool? _pendingAutoStage;
        private bool? _pendingGear;
        private bool? _pendingChutes;
        private bool? _pendingToPoint;
        private bool _pendingFromTarget;
        private bool _pendingPick;

        // --- Расчёт до запуска (2026-12-05): «Рассчитать» считает и показывает Δv, «Выполнить» запускает.
        private bool _pendingCalc;
        private LandingPreview _preview;
        private string _previewFor;
        private string _previewLine;

        /// <summary>Выбор точки щелчком по карте (2026-12-05).</summary>
        private readonly SurfacePicker _picker = new SurfacePicker("посадка");
        private bool _canPick;
        private readonly PilotButtons _buttons = new PilotButtons();

        /// <summary>Цель игры на поверхности этого тела - её координаты можно взять; <c>null</c> - нет такой.</summary>
        private string _targetName;
        private Vessel _target;
        private ITargetable _targetFor;

        /// <summary>Как показать срок - у вкладки: календарь игры.</summary>
        private Func<double, string> _duration;

        // --- Надписи - собирает Update.
        private string _hint;
        private string _status;
        private string _message;
        private string _compactSettings;

        public LandingPage(ManeuverExecutor executor, Action collapse)
        {
            _pilot = new LandingPilot(executor);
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
            get { return T("lndTitle"); }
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
                ManeuversTab.StopWarp("посадка");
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
                Debug.LogError("[KerbNavigator] посадка: " + e);
                _pilot.Stop();
            }
        }

        /// <summary>Смена сцены: аппарата больше нет - отцепиться.</summary>
        public void OnSceneChange()
        {
            _pilot.Abandon();
            _buttons.Forget();
            _message = null;
            _picker.Reset();
            _pendingPick = false;
        }

        /// <summary>
        /// Выбор точки на карте - каждый кадр, при любом состоянии окна. <paramref name="shown"/> - подвкладка
        /// на экране: ушла с него - выбор отменяется. Пока идёт посадка, выбирать нельзя.
        /// </summary>
        public void Pick(bool shown, bool overWindow)
        {
            _picker.Step(shown && !_pilot.Running && _toPoint, overWindow);
        }

        /// <summary>Подсказка у курсора на карте, пока выбирают точку.</summary>
        public void DrawOverlay(WindowStyles styles, float tipWidth)
        {
            _picker.DrawTip(styles, tipWidth);
        }

        /// <summary>
        /// Окно на экране: намерения и надписи. <paramref name="busy"/> - ключ
        /// «сначала остановите» другого автопилота или исполнителя; <c>null</c> -
        /// никто не занят. <paramref name="execStatus"/> - что делает исполнитель:
        /// в точку он исполняет поворот плоскости, сход и поправки;
        /// <paramref name="duration"/> - как показать срок.
        /// </summary>
        public void Update(string busy, string execStatus, Func<double, string> duration)
        {
            _duration = duration;
            // Аппарат сел - цель больше не перепроверяем (2026-12-10, решение автора): цель-цилиндр катилась и
            // подпрыгивала, подпись менялась с названия на «цели на поверхности нет», и ряд кнопок прыгал. Сменили
            // цель в игре - смотрим заново.
            Vessel active = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            ITargetable chosen = FlightGlobals.fetch != null ? FlightGlobals.fetch.VesselTarget : null;
            if (active == null || !active.LandedOrSplashed || _target == null || !ReferenceEquals(chosen, _targetFor))
            {
                _target = LandedTarget();
                _targetFor = chosen;
                _targetName = _target != null ? _target.GetDisplayName() : null;
            }
            Vessel target = _target;
            if (_pendingToPoint.HasValue)
            {
                _toPoint = _pendingToPoint.Value;
                _pendingToPoint = null;
                // Включили, а поля пусты - сразу координаты цели игры, если она на поверхности.
                if (_toPoint && target != null && string.IsNullOrEmpty(_latitude) && string.IsNullOrEmpty(_longitude))
                {
                    _pendingFromTarget = true;
                }
            }
            if (_pendingFromTarget)
            {
                _pendingFromTarget = false;
                if (target != null)
                {
                    _latitude = ManeuversTab.Number(target.latitude, "0.0000");
                    _longitude = ManeuversTab.Number(target.longitude, "0.0000");
                }
            }
            _canPick = SurfacePicker.CanPick;
            if (_pendingPick)
            {
                _pendingPick = false;
                if (!_pilot.Running)
                {
                    _picker.Toggle();
                }
            }
            // Щелчок по карте новее, чем цель игры, которую поля взяли бы сами.
            SurfaceHit? picked = _picker.Take();
            if (picked.HasValue)
            {
                _latitude = ManeuversTab.Number(picked.Value.Latitude, "0.0000");
                _longitude = ManeuversTab.Number(picked.Value.Longitude, "0.0000");
            }
            string pickMessage = _picker.TakeMessage();
            if (pickMessage != null)
            {
                _message = T(pickMessage);
            }
            if (_pendingAutoStage.HasValue)
            {
                _autoStage = _pendingAutoStage.Value;
                _pendingAutoStage = null;
            }
            if (_pendingGear.HasValue)
            {
                _gear = _pendingGear.Value;
                _pendingGear = null;
            }
            if (_pendingChutes.HasValue)
            {
                _chutes = _pendingChutes.Value;
                _pendingChutes = null;
            }
            if (_pendingCalc)
            {
                _pendingCalc = false;
                Calculate(busy);
            }
            // Поля менялись после расчёта - он больше не про них.
            if (_preview != null && (_previewFor != SettingsKey() || _pilot.Running))
            {
                _preview = null;
                _previewLine = null;
            }
            if (_buttons.TakeStart(Underway))
            {
                Begin(busy);
            }
            Refresh(busy, execStatus);
        }

        /// <summary>
        /// Цель игры - аппарат или флаг на поверхности того же тела, что и
        /// аппарат (у стыковочного узла - его аппарат); иначе <c>null</c>.
        /// </summary>
        internal static Vessel LandedTarget()
        {
            Vessel active = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            ITargetable target = FlightGlobals.fetch != null ? FlightGlobals.fetch.VesselTarget : null;
            if (active == null || target == null)
            {
                return null;
            }
            Vessel vessel = target as Vessel ?? target.GetVessel();
            return vessel != null && vessel != active && vessel.mainBody == active.mainBody
                   && (vessel.LandedOrSplashed || vessel.situation == Vessel.Situations.PRELAUNCH)
                ? vessel
                : null;
        }

        /// <summary>Поля и галочки одной строкой: расчёт годится, пока она та же.</summary>
        private string SettingsKey()
        {
            return string.Join("|", new[] { _touchdown, _toPoint.ToString(), _latitude, _longitude, _autoStage.ToString(),
                _gear.ToString(), _chutes.ToString() });
        }

        /// <summary>Нажата «Рассчитать»: сколько нужно Δv и хватит ли, ничего не запуская.</summary>
        private void Calculate(string busy)
        {
            _message = null;
            _preview = null;
            _previewLine = null;
            if (busy != null)
            {
                _message = T(busy);
                return;
            }
            LandingSettings settings;
            string error = Settings(out settings);
            if (error != null)
            {
                _message = error;
                return;
            }
            string trouble;
            LandingPreview preview;
            try
            {
                preview = _pilot.Preview(settings, out trouble);
            }
            catch (Exception e)
            {
                Debug.LogError("[KerbNavigator] посадка: расчёт: " + e);
                _message = T("lndPrevFail");
                return;
            }
            if (preview == null)
            {
                _message = Refusal(trouble);
                return;
            }
            _preview = preview;
            _previewFor = SettingsKey();
            _previewLine = PreviewLine(preview);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] посадка: расчёт: сход {0:0.0} м/с, поворот {1:0.0} м/с, торможение {2:0.0} м/с, всего {3:0.0} из {4:0.0} м/с, "
                + "промах {5:0} м, тяга {6:0} кН, двигателей в flameout {7}",
                preview.Deorbit, preview.Turn, preview.Brake, preview.Total, preview.Budget, preview.Miss, preview.Thrust, preview.Flameout));
        }

        /// <summary>Расчёт текстом: сход, торможение, всего из имеющегося, чего не хватает.</summary>
        private string PreviewLine(LandingPreview p)
        {
            if (p.Descending)
            {
                return T("lndPrevDescend");
            }
            string budget = double.IsInfinity(p.Budget) ? T("lndPrevUnknown") : Speed(p.Budget);
            string line = string.Format(T(p.Air ? "lndPrevAir" : "lndPrev"), Speed(p.Deorbit), Speed(p.Brake), Speed(p.Total), budget);
            if (p.Turn > 0.0)
            {
                line += " " + string.Format(T("lndPrevTurn"), Speed(p.Turn), ManeuversTab.Number(p.TurnAngle, "0.0"));
            }
            if (p.Waits)
            {
                line += " " + T("lndPrevWait");
            }
            if (!double.IsNaN(p.Miss))
            {
                line += " " + string.Format(T("lndPrevMiss"), Height(p.Miss));
            }
            if (!p.Enough)
            {
                line += " " + T("lndPrevShort");
            }
            if (p.Flameout > 0)
            {
                line += "\n" + string.Format(T("lndPrevFlame"), p.Flameout);
            }
            return line;
        }

        /// <summary>«Выполнить» годна: расчёт сделан для этих полей и Δv хватает.</summary>
        private bool CanRun
        {
            get { return _preview != null && _preview.Enough; }
        }

        /// <summary>Нажата «Выполнить»: начать.</summary>
        private void Begin(string busy)
        {
            _message = null;
            if (busy != null)
            {
                _message = T(busy);
                return;
            }
            LandingSettings settings;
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
                _message = Refusal(blocker);
            }
        }

        /// <summary>Настройки из поля и галочек; <c>null</c> - разобраны, иначе надпись, что не так.</summary>
        private string Settings(out LandingSettings settings)
        {
            settings = null;
            double touchdown;
            if (!ManeuversTab.Parse(_touchdown, out touchdown) || touchdown < 0.1 || touchdown > 20.0)
            {
                return T("lndBadTouchdown");
            }
            double latitude = 0.0, longitude = 0.0;
            if (_toPoint && (!ManeuversTab.Parse(_latitude, out latitude) || Math.Abs(latitude) > 90.0
                             || !ManeuversTab.Parse(_longitude, out longitude) || longitude < -180.0 || longitude > 360.0))
            {
                return T("lndBadPoint");
            }
            settings = new LandingSettings
            {
                Touchdown = touchdown,
                AutoStage = _autoStage,
                Gear = _gear,
                Chutes = _chutes,
                ToPoint = _toPoint,
                Latitude = latitude,
                Longitude = longitude,
            };
            return null;
        }

        /// <summary>Почему «Сесть» бледна и что делает автопилот или чем кончил.</summary>
        private void Refresh(string busy, string execStatus)
        {
            _hint = null;
            if (!_pilot.Running)
            {
                LandingSettings settings;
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
                    string blocker = LandingPilot.Blocker(settings);
                    _hint = blocker != null ? T(blocker) : null;
                }
            }
            _status = Status(execStatus);
            if (_status != null && _hint != null && _hint != _status)
            {
                _status += "\n" + _hint;
            }
            _compactSettings = _pilot.Running ? CompactLine() : null;
        }

        /// <summary>Настройки посадки строкой компактного окна: поля на ходу бледные и как набраны.</summary>
        private string CompactLine()
        {
            string touchdown = _touchdown + " " + T("speed").Replace("{0:N1}", string.Empty).Trim();
            return _toPoint
                ? string.Format(T("lndCompactPoint"), _latitude, _longitude, touchdown)
                : string.Format(T("lndCompact"), touchdown);
        }

        private string Status(string execStatus)
        {
            if (_pilot.Running)
            {
                string line;
                switch (_pilot.Current)
                {
                    case LandingPilot.Phase.Deorbit:
                        line = string.Format(T("lndDeorbit"), ManeuversTab.Km(_pilot.Periapsis),
                            ManeuversTab.Km(_pilot.DeorbitTarget));
                        break;
                    case LandingPilot.Phase.Node:
                        // Поворот, сход или поправку исполняет «Выполнить манёвр» - и его ход.
                        line = NodeLine();
                        if (execStatus != null)
                        {
                            line += " " + execStatus;
                        }
                        break;
                    case LandingPilot.Phase.Coast:
                        line = string.Format(T(_pilot.InAtmosphere ? "lndEntry" : "lndCoast"), Height(_pilot.Height),
                            Speed(_pilot.Speed));
                        if (_pilot.ToPoint && !double.IsNaN(_pilot.PointMiss))
                        {
                            line += " " + string.Format(T("lndPointMiss"), Height(_pilot.PointMiss));
                        }
                        break;
                    case LandingPilot.Phase.Trim:
                        line = string.Format(T("lndPointTrim"), Height(_pilot.PointMiss));
                        break;
                    case LandingPilot.Phase.Brake:
                        line = string.Format(T("lndBrake"), Height(_pilot.Height), Speed(_pilot.Speed));
                        break;
                    case LandingPilot.Phase.Level:
                        line = _pilot.Leveling
                            ? string.Format(T("lndLevel"), ManeuversTab.Number(_pilot.Lean, "0"))
                            : T("lndWatch");
                        break;
                    default:
                        line = string.Format(T("lndFinal"), Height(_pilot.Height), Speed(-_pilot.Vertical),
                            Speed(_pilot.Horizontal));
                        break;
                }
                if (_pilot.SlopeSeen && (_pilot.Current == LandingPilot.Phase.Coast || _pilot.Current == LandingPilot.Phase.Brake))
                {
                    line += " " + SlopeLine(_pilot.Site);
                }
                if (_pilot.Igniting)
                {
                    line += " " + T("ascWillIgnite");
                }
                if (_pilot.ChutesArmed)
                {
                    line += " " + T("lndChutesArmed");
                }
                if (_pilot.GearOut)
                {
                    line += " " + T("lndGearOut");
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
                case "lndDone":
                    return string.Format(T("lndDone"), Speed(_pilot.TouchdownSpeed));
                case "lndDonePoint":
                    return string.Format(T("lndDonePoint"), Speed(_pilot.TouchdownSpeed), Height(_pilot.PointDistance));
                case "lndPointExec":
                    return string.Format(T("lndPointExec"), string.Format(T(_pilot.ExecError ?? "execStopped"), Speed(_pilot.ExecRemaining)));
                case "lndPointDear":
                case "lndPointLowThrust":
                case "lndPointNoStop":
                    return Refusal(_pilot.Outcome);
                default:
                    return T(_pilot.Outcome);
            }
        }

        /// <summary>Какой узел исполняется и что он стоит.</summary>
        private string NodeLine()
        {
            if (_pilot.Turning)
            {
                return string.Format(T("lndPointTurn"), Speed(_pilot.Plane.Cost), ManeuversTab.Number(_pilot.Plane.Angle, "0.0"));
            }
            if (_pilot.Correcting)
            {
                return string.Format(T("lndPointFix"), Height(_pilot.PointMiss));
            }
            // Сход на витке позже, а поворот и так не нужен, - обычный сход: сберегать нечего.
            return _pilot.Waiting && _pilot.Plane.Saved >= 1.0
                ? string.Format(T("lndPointWait"), Speed(_pilot.Plane.Saved))
                : string.Format(T("lndPointDeorbit"), Height(_pilot.PointMiss));
        }

        /// <summary>Отказ: сколько стоит поворот и вся посадка, сколько есть и подойдёт ли точка сама.</summary>
        /// <summary>
        /// Отказ пилота текстом: поворот не по карману - с ценой, слабая тяга (2026-12-08) - с тягой к весу и апоцентром,
        /// с которого путь садится; остальное - строка как есть.
        /// </summary>
        private string Refusal(string key)
        {
            switch (key)
            {
                case "lndPointDear":
                    return TooDear();
                case "lndPointLowThrust":
                    return string.Format(T(key), ManeuversTab.Number(_pilot.ThrustWeight, "0.00"),
                        ManeuversTab.Km(Math.Ceiling(_pilot.NeedApoapsis / 5000.0) * 5000.0));
                case "lndPointNoStop":
                    return string.Format(T(key), ManeuversTab.Number(_pilot.ThrustWeight, "0.00"));
                default:
                    return T(key);
            }
        }

        private string TooDear()
        {
            PlaneChoice plane = _pilot.Plane;
            string line = string.Format(T("lndPointDear"), Speed(plane.Cost), Speed(plane.Landing), Speed(_pilot.Budget));
            if (plane.Landing >= _pilot.Budget)
            {
                // Не хватит и без поворота: ждать незачем.
                return line;
            }
            return line + " " + (double.IsNaN(plane.NextPass)
                ? string.Format(T("lndPointNever"), ManeuversTab.Number(plane.Latitude, "0.0"), ManeuversTab.Number(plane.Reach, "0.0"))
                : string.Format(T("lndPointLater"), _duration(plane.NextPass - Planetarium.GetUniversalTime())));
        }

        /// <summary>Склон там, где сядет «где придётся» (<see cref="LandingSlope"/>): куда сдвинуто место или что ровного нет.</summary>
        private static string SlopeLine(SlopeSite site)
        {
            string slope = ManeuversTab.Number(site.NaturalSlope, "0");
            if (!site.Found)
            {
                return string.Format(T("lndSlopeNone"), slope, Height(LandingSlope.Search));
            }
            return string.Format(T(site.Shift < 0.0 ? "lndSlopeEarlier" : "lndSlopeLater"), slope, Height(Math.Abs(site.Shift)),
                ManeuversTab.Number(site.Slope, "0"));
        }

        /// <summary>Высота: до 10 км - в метрах, выше - в километрах с десятыми.</summary>
        private static string Height(double meters)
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
        /// Поле, галочки, «Сесть» и «Закрыть», под ними - что делает автопилот,
        /// а если стоит - чем кончил и почему кнопка бледна. Пока идёт посадка,
        /// поле и галочки бледные: настройки взяты при нажатии, а рядом с «Сесть» -
        /// «Остановить» и «Свернуть».
        /// </summary>
        public void Draw(float width, WindowStyles styles, KerbNavigatorLauncher host)
        {
            GUILayout.Label(T("lndTitle"), styles.SectionHeader, GUILayout.Width(width));

            bool was = GUI.enabled;
            GUI.enabled = was && !_pilot.Running;
            string unit = T("speed").Replace("{0:N1}", string.Empty).Trim();
            _touchdown = ManeuversTab.DrawField(styles, "lndTouchdown", T("lndTouchdown"), _touchdown, unit, width);

            // В точку: широта и долгота - набрать или взять у цели игры на поверхности.
            bool toPoint = styles.Check(_toPoint, T("lndToPoint"), width);
            if (toPoint != _toPoint)
            {
                _pendingToPoint = toPoint;
            }
            if (_toPoint)
            {
                _latitude = ManeuversTab.DrawField(styles, "lndLatitude", T("lndLatitude"), _latitude, "°", width);
                _longitude = ManeuversTab.DrawField(styles, "lndLongitude", T("lndLongitude"), _longitude, "°", width);
                GUILayout.BeginHorizontal(GUILayout.Width(width));
                bool could = GUI.enabled;
                GUI.enabled = could && (_canPick || _picker.Active);
                if (GUILayout.Button(_picker.Active ? T("rvrPickCancel") : T("rvrFromMap"), styles.Button))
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
            }

            GUILayout.Space(4f);
            bool autoStage = styles.Check(_autoStage, T("ascAutoStage"), width);
            if (autoStage != _autoStage)
            {
                _pendingAutoStage = autoStage;
            }
            bool gear = styles.Check(_gear, T("lndGear"), width);
            if (gear != _gear)
            {
                _pendingGear = gear;
            }
            bool chutes = styles.Check(_chutes, T("lndChutes"), width);
            if (chutes != _chutes)
            {
                _pendingChutes = chutes;
            }
            GUI.enabled = was;

            GUILayout.Space(4f);
            GUILayout.Label(T("lndNote"), styles.MutedLabel, GUILayout.Width(width));

            string line = _status ?? (_pilot.Running ? null : _hint);
            if (!_pilot.Running && _previewLine != null)
            {
                line = line != null ? _previewLine + "\n" + line : _previewLine;
            }
            if (line != null)
            {
                GUILayout.Label(line, styles.MutedLabel, GUILayout.Width(width));
            }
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
            GUI.enabled = was && PilotButtons.CanStart(Underway, _hint) && CanRun;
            if (GUILayout.Button(T("lndRun"), styles.FooterButton))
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
