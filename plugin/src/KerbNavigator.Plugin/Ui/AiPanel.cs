using System;
using System.Collections.Generic;
using KerbNavigator.Atlas;
using KerbNavigator.Domain.Ai;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.PathFinder;
using KerbNavigator.Launch;
using KerbNavigator.PathFinder.Game;
using KerbNavigator.PathFinder;
using KerbNavigator.Spacecrafts.Bridge;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// «Спросить ИИ» (2026-12-10, просьба автора): вопрос и числа из игры - в буфер обмена, чтобы вставить в свой чат.
    /// Копирование без сети и ключа; запрос по своему ключу - в <see cref="AiAsk"/>. Рисование только ставит
    /// намерения, всё меняет <see cref="Update"/>.
    /// </summary>
    internal sealed class AiPanel
    {
        public const float Height = 560f;

        private const string FieldName = "aiQuestion";

        private bool _open;
        private bool? _pendingOpen;
        private bool _typing;
        private bool _edited;

        private string _question = string.Empty;
        private readonly TabHelp _help = new TabHelp(AiHelp.Texts);
        private readonly AiAsk _ask = new AiAsk();

        /// <summary>Названия тел на языке окна, по имени тела в игре.</summary>
        private Dictionary<string, string> _names;
        private Lang _namesLang;
        private bool _copy;
        private bool _toggleText;

        private List<BodyRow> _bodies = new List<BodyRow>();
        private readonly List<BodyName> _bodyNames = new List<BodyName>();

        /// <summary>Тело из статьи Атласа, откуда открыли панель; держится, пока панель не закрыта.</summary>
        private string _chosen;
        private string _pendingChosen;

        /// <summary>
        /// Выбранное в Атласе и названные в вопросе; нет ни того, ни другого - то, у которого корабль.
        /// </summary>
        private readonly List<IBodyData> _targets = new List<IBodyData>();

        /// <summary>Вопрос, по которому собраны <see cref="_targets"/>; <c>null</c> - собрать заново.</summary>
        private string _targetsFor;
        private bool _named;

        /// <summary>Что уйдёт с вопросом - строкой под ним.</summary>
        private string _attached = string.Empty;
        private IBodySet _set;
        private bool _hasShip;
        private bool _copied;

        /// <summary>Что панель положила в буфер обмена - чтобы при закрытии стереть только своё.</summary>
        private string _clip;
        private bool _waiting;
        private string _preview;
        private float _previewAt;
        private Vector2 _scroll;
        private GUIStyle _area;
        private WindowStyles _areaOf;

        public bool Open
        {
            get { return _open; }
        }

        public bool Typing
        {
            get { return _open && _typing; }
        }

        public void Request(bool open)
        {
            _pendingOpen = open;
            _help.Request(false);
        }

        /// <summary>Открыть панель с этим телом во вложениях: кнопка в статье Атласа.</summary>
        public void Ask(string body)
        {
            _pendingChosen = body;
            Request(true);
        }

        /// <summary>Справка панели по «?».</summary>
        public bool HelpOpen
        {
            get { return _help.Open; }
            set { _help.Request(value); }
        }

        /// <summary>Окно мода закрыли вместе с панелью. Не из отрисовки: из <see cref="Update"/> и кнопки на панели игры.</summary>
        public void Close()
        {
            _pendingOpen = null;
            _pendingChosen = null;
            if (_open)
            {
                _open = false;
                Forget();
            }
        }

        /// <summary>
        /// Панель закрыта - вопрос, показанный текст и своё в буфере обмена стираются (2026-12-10, просьба автора).
        /// Смена сцены и справка панель не закрывают.
        /// </summary>
        private void Forget()
        {
            _question = string.Empty;
            _chosen = null;
            _preview = null;
            _copied = false;
            _edited = false;
            _typing = false;
            _copy = false;
            _toggleText = false;
            _scroll = Vector2.zero;
            _help.Request(false);
            _help.Update();
            _ask.Closed();
            if (AiPrompt.IsOwnCopy(GUIUtility.systemCopyBuffer, _clip))
            {
                GUIUtility.systemCopyBuffer = string.Empty;
            }
            _clip = null;
        }

        /// <summary>Смена сцены: тела и корабль могли стать другими, список соберётся заново.</summary>
        public void Reset()
        {
            _set = null;
            _names = null;
            _preview = null;
            _copied = false;
            _typing = false;
        }

        public void Update(bool windowOpen)
        {
            if (_pendingOpen.HasValue)
            {
                bool open = _pendingOpen.Value;
                _pendingOpen = null;
                if (open && !_open)
                {
                    Opened();
                }
                else if (!open && _open)
                {
                    Forget();
                }
                _open = open;
            }
            if (_pendingChosen != null)
            {
                _chosen = _pendingChosen;
                _pendingChosen = null;
                _targetsFor = null;
            }
            _help.Update();
            if (_open)
            {
                _ask.Poll();
                ClearAnswered();
            }
            if (!_open || !windowOpen || _help.Open)
            {
                _typing = false;
                return;
            }

            if (_set == null)
            {
                Opened();
            }
            // Правка вопроса снимает «Скопировано» здесь, а не в отрисовке: строка не должна пропасть между проходами OnGUI.
            bool changed = _edited;
            _edited = false;
            if (_names == null || _namesLang != ModLanguage.Current)
            {
                Names();
                changed = true;
            }
            _hasShip = HasShip();
            FindTargets();
            _waiting = !WantWindows();
            _attached = Attached();

            _ask.Update(_question, _waiting, () => Build(true));
            float y;
            if (_ask.TakeScroll(out y))
            {
                _scroll.y = y;
            }

            if (_copy)
            {
                _copy = false;
                _clip = Build(false);
                GUIUtility.systemCopyBuffer = _clip;
                _copied = true;
                changed = true;
            }
            else if (changed)
            {
                _copied = false;
            }
            if (_toggleText)
            {
                _toggleText = false;
                _preview = _preview == null ? Build(false) : null;
                _previewAt = Time.realtimeSinceStartup;
            }
            else if (_preview != null && (changed || Time.realtimeSinceStartup - _previewAt > 1f))
            {
                _preview = Build(false);
                _previewAt = Time.realtimeSinceStartup;
            }
        }

        /// <summary>
        /// Пришёл ответ - вопрос уходит из поля в блок ответа (2026-12-10, просьба автора). Набранное, пока ждали, -
        /// уже другой вопрос, и оно остаётся.
        /// </summary>
        private void ClearAnswered()
        {
            string answered = _ask.TakeAnswered();
            if (answered != null && _question.Trim() == answered)
            {
                _question = string.Empty;
                _edited = true;
            }
        }

        private void Names()
        {
            _names = VesselScan.BodyNames();
            _namesLang = ModLanguage.Current;
            _bodyNames.Clear();
            foreach (BodyRow row in _bodies)
            {
                var name = new BodyName { Id = RawName(row.Body) };
                name.Names.Add(Name(name.Id));
                _bodyNames.Add(name);
            }
            _targetsFor = null;
        }

        private string Name(string raw)
        {
            string name;
            return _names != null && _names.TryGetValue(raw, out name) ? name : raw;
        }

        private void Opened()
        {
            _ask.Opened();
            _copied = false;
            _preview = null;
            _set = FlightGlobals.Bodies != null ? new KspBodySet() : null;
            _bodies = BodyTree.Build(_set);
            _hasShip = HasShip();
            Names();
        }

        public void Draw(WindowStyles styles, KerbNavigatorLauncher host)
        {
            float width = host.WindowWidth - styles.Window.padding.left - styles.Window.padding.right
                          - host.ScrollbarWidth - 2f;
            if (_help.Open)
            {
                _help.Draw(styles, host);
                return;
            }
            if (_area == null || _areaOf != styles)
            {
                _area = new GUIStyle(styles.TextField);
                _area.alignment = TextAnchor.UpperLeft;
                _area.wordWrap = true;
                _areaOf = styles;
            }

            _scroll = GUILayout.BeginScrollView(_scroll, false, false,
                GUIStyle.none, styles.VerticalScrollbar, GUILayout.ExpandHeight(true));
            GUILayout.Label(AiStrings.T("title"), styles.SectionHeader, GUILayout.Width(width));
            GUILayout.Label(AiStrings.T("hint"), styles.Paragraph, GUILayout.Width(width));

            GUILayout.Label(AiStrings.T("question"), styles.Label);
            GUI.SetNextControlName(FieldName);
            string question = GUILayout.TextArea(_question, 600, _area, GUILayout.Width(width), GUILayout.MinHeight(70f));
            if (question != _question)
            {
                _question = question;
                _edited = true;
            }

            DrawAttach(styles, width);

            if (_waiting)
            {
                GUILayout.Label(AiStrings.T("wait"), styles.MutedLabel, GUILayout.Width(width));
            }

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            if (GUILayout.Button(AiStrings.T("copy"), styles.Button))
            {
                _copy = true;
            }
            _ask.DrawButton(styles);
            if (GUILayout.Button(AiStrings.T(_preview == null ? "show" : "hide"), styles.Button))
            {
                _toggleText = true;
            }
            GUILayout.EndHorizontal();

            if (_copied)
            {
                GUILayout.Label(AiStrings.T("copied"), styles.Paragraph, GUILayout.Width(width));
            }
            GUILayout.Label(AiStrings.T("warning"), styles.MutedLabel, GUILayout.Width(width));
            _ask.Draw(styles, width);
            _typing = GUI.GetNameOfFocusedControl() == FieldName || _ask.Typing;
            if (_preview != null)
            {
                styles.DrawSeparator();
                GUILayout.Label(_preview, styles.Paragraph, GUILayout.Width(width));
            }
            GUILayout.EndScrollView();
            _ask.MeasureView();

            styles.DrawSeparator();
            if (GUILayout.Button(AiStrings.T("back"), styles.Button))
            {
                Request(false);
            }
        }

        /// <summary>
        /// Что уйдёт с вопросом: корабль, когда он есть, и тела из самого вопроса (2026-12-10, просьба автора: тело из
        /// выпадающего списка забывали поменять, и ИИ отвечал без данных о Муне). Игрок видит это строкой, выбирать
        /// нечего: маршрут к названному телу прикладывается всегда.
        /// </summary>
        private void DrawAttach(WindowStyles styles, float width)
        {
            GUILayout.Label(_attached, styles.MutedLabel, GUILayout.Width(width));
        }

        /// <summary>Больше тел раздули бы запрос, а ключ платный.</summary>
        private const int MaxBodies = 4;

        private void FindTargets()
        {
            if (_targetsFor == _question || _set == null)
            {
                return;
            }
            _targetsFor = _question;
            _targets.Clear();
            foreach (string id in BodyMentions.WithChosen(_chosen, BodyMentions.Find(_question, _bodyNames)))
            {
                IBodyData body = _set.ById(id.ToLowerInvariant());
                if (body != null && _targets.Count < MaxBodies)
                {
                    _targets.Add(body);
                }
            }
            _named = _targets.Count > 0;
            IBodyData here = Origin();
            if (!_named && here != null)
            {
                _targets.Add(here);
            }
        }

        private string Attached()
        {
            var list = new List<string>();
            if (HasShip())
            {
                list.Add(AiStrings.T("ship"));
            }
            foreach (IBodyData body in _targets)
            {
                list.Add(Name(RawName(body)));
            }
            return AiStrings.T("attach") + " " + (list.Count > 0 ? string.Join(", ", list.ToArray()) : AiStrings.T("none"));
        }

        // -------------------------------------------------------------------
        // Сбор данных из игры
        // -------------------------------------------------------------------

        private static bool HasShip()
        {
            if (HighLogic.LoadedSceneIsFlight)
            {
                return FlightGlobals.ActiveVessel != null;
            }
            return HighLogic.LoadedSceneIsEditor && EditorLogic.fetch != null && EditorLogic.fetch.ship != null
                   && EditorLogic.fetch.ship.parts.Count > 0;
        }

        /// <summary>Тело, от которого летим: у аппарата в полёте - его, иначе родное.</summary>
        private IBodyData Origin()
        {
            if (_set == null)
            {
                return null;
            }
            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            return v != null && v.mainBody != null ? _set.ById(v.mainBody.bodyName.ToLowerInvariant()) : _set.Home;
        }

        private static string RawName(IBodyData body)
        {
            var ksp = body as KspBody;
            return ksp != null ? ksp.Raw.bodyName : body.Id;
        }

        /// <summary>
        /// Заказать окна запуска к названным телам - тем же фоновым поиском, что у Kerb Window Finder.
        /// <c>false</c> - ещё считаются.
        /// </summary>
        private bool WantWindows()
        {
            bool ready = true;
            if (_named)
            {
                foreach (IBodyData to in _targets)
                {
                    string key;
                    TransferRoute route = Transfer(to, out key);
                    ready &= route == null || WindowStore.Want(key, route, WindowCost.Total, LaunchScan.Now);
                }
            }
            return ready;
        }

        /// <summary><c>null</c> - окна нет: луна своей планеты, звезда или то же тело.</summary>
        private TransferRoute Transfer(IBodyData to, out string key)
        {
            key = null;
            IBodyData from = Origin();
            Dictionary<string, LaunchBody> bodies = WindowStore.Bodies();
            if (from == null || bodies == null)
            {
                return null;
            }

            string a = RawName(from), b = RawName(to);
            if (a == b || !bodies.ContainsKey(a) || !bodies.ContainsKey(b))
            {
                return null;
            }
            TransferRoute route = TransferRoute.Resolve(bodies, a, b);
            if (route.Kind != RouteKind.Transfer)
            {
                return null;
            }
            key = route.From.Id + ">" + route.To.Id;
            return route;
        }

        /// <param name="plain">Ответ покажет само окно - просить без разметки.</param>
        private string Build(bool plain)
        {
            var context = new AiContext { Question = _question, Language = AtlasTab.Language, PlainAnswer = plain };
            try
            {
                if (HasShip())
                {
                    context.Ship = Ship();
                }
                foreach (IBodyData body in _targets)
                {
                    AddBody(context, body);
                    if (!_named)
                    {
                        continue;
                    }
                    AiRoute route = Route(body);
                    if (route != null)
                    {
                        context.Routes.Add(route);
                    }
                    AiWindow window = Window(body);
                    if (window != null)
                    {
                        context.Windows.Add(window);
                    }
                }
            }
            catch (Exception e)
            {
                // Вопрос копируется и без части данных: пропавший раздел виден в тексте.
                Debug.LogError("[KerbNavigator] текст для ИИ: " + e);
            }
            return AiPrompt.Build(context);
        }

        private void AddBody(AiContext context, IBodyData body)
        {
            BodyProfile profile = AtlasScan.Profile(RawName(body), _names);
            if (profile == null)
            {
                return;
            }
            var facts = new AiBody { Name = Name(RawName(body)) };
            foreach (Fact fact in FactSheet.Build(profile, AtlasTab.Language, AtlasScan.Calendar()))
            {
                facts.Facts.Add(fact.Label + ": " + fact.Value);
            }
            context.Bodies.Add(facts);
        }

        private AiRoute Route(IBodyData to)
        {
            IBodyData from = Origin();
            Graph graph = PathGraph.Get();
            if (from == null || graph == null || from.Id == _set.Root.Id || to.Id == _set.Root.Id)
            {
                return null;
            }

            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            bool surface = from.CanLand && (v == null || v.LandedOrSplashed);
            var start = new NodeId(from.Id, surface ? NodeKind.Surface : NodeKind.Low);
            var end = new NodeId(to.Id, to.CanLand ? NodeKind.Surface : NodeKind.Low);
            if (from.Id == to.Id && surface == to.CanLand)
            {
                return null;
            }

            var options = new RouteOptions { ReturnTrip = false };
            Domain.PathFinder.Route there = RouteFinder.Find(graph, start, end, options);
            if (there == null)
            {
                return null;
            }
            Domain.PathFinder.Route back = RouteFinder.Find(graph, start, end,
                new RouteOptions { ReturnTrip = true, Aerobraking = options.Aerobraking });

            var route = new AiRoute
            {
                From = Name(RawName(from)), To = Name(RawName(to)), Aerobraking = options.Aerobraking,
                FromSurface = start.Kind == NodeKind.Surface, ToSurface = end.Kind == NodeKind.Surface,
                TotalMin = there.TotalMin, TotalMax = there.TotalMax,
            };
            if (back != null)
            {
                route.ReturnTripMin = back.TotalMin;
                route.ReturnTripMax = back.TotalMax;
            }
            foreach (Step step in there.Steps)
            {
                IBodyData at = _set.ById(step.BodyId);
                route.Steps.Add(new AiStep
                {
                    Maneuver = PathFinderTab.ManeuverLabel(step.Kind), Body = at != null ? Name(RawName(at)) : step.BodyId,
                    Dv = step.Dv, DvMax = step.DvMax,
                });
            }
            return route;
        }

        private AiWindow Window(IBodyData to)
        {
            string key;
            TransferRoute route = Transfer(to, out key);
            WindowStore.Entry entry = route != null ? WindowStore.Find(key) : null;
            if (entry == null || entry.Window == null)
            {
                return null;
            }
            LaunchWindow w = entry.Window;
            GameCalendar calendar = AtlasScan.Calendar();
            return new AiWindow
            {
                From = Name(route.From.Id), To = Name(route.To.Id),
                Wait = FactSheet.Duration(AtlasTab.Language, Math.Max(0.0, w.Departure - LaunchScan.Now), calendar),
                FlightTime = FactSheet.Duration(AtlasTab.Language, w.FlightTime, calendar),
                DepartureDv = w.DepartureDv, ArrivalDv = w.ArrivalDv,
            };
        }

        private AiShip Ship()
        {
            Vessel v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            var ship = new AiShip();
            List<Part> parts;
            if (v != null)
            {
                ship.Situation = Situation(v);
                ship.Body = v.mainBody != null ? Name(v.mainBody.bodyName) : null;
                if (!v.LandedOrSplashed && v.orbit != null)
                {
                    // У ухода из сферы влияния апоцентра нет - тогда орбиты в тексте нет вовсе.
                    if (v.orbit.eccentricity < 1.0)
                    {
                        ship.Apoapsis = v.orbit.ApA;
                        ship.Periapsis = v.orbit.PeA;
                    }
                }
                ship.Mass = v.totalMass;
                ship.Crew = v.GetCrewCount();
                parts = v.parts;
            }
            else
            {
                ship.Situation = AiSituation.Editor;
                parts = EditorLogic.fetch.ship.parts;
                ship.Mass = EditorLogic.fetch.ship.GetTotalMass();
            }

            foreach (Part part in parts)
            {
                if (part.FindModuleImplementing<ModuleParachute>() != null) ship.Parachutes++;
                if (part.FindModuleImplementing<ModuleWheels.ModuleWheelDeployment>() != null) ship.LegsAndGear++;
                if (part.FindModuleImplementing<ModuleDeployableSolarPanel>() != null) ship.SolarPanels++;
                ModuleDataTransmitter radio = part.FindModuleImplementing<ModuleDataTransmitter>();
                if (radio != null && radio.antennaType != AntennaType.INTERNAL) ship.Antennas++;
                foreach (PartResource resource in part.Resources)
                {
                    if (resource.resourceName == "ElectricCharge") ship.ElectricCharge += resource.amount;
                }
            }

            foreach (DeltaVStageInfo stage in VesselDv.Stages())
            {
                if (stage.deltaVinVac <= 0.0f) continue;
                ship.Stages.Add(new AiStage
                {
                    Number = stage.stage, DvVacuum = stage.deltaVinVac, DvSeaLevel = stage.deltaVatASL,
                    ThrustVacuum = stage.thrustVac, ThrustSeaLevel = stage.thrustASL, StartMass = stage.startMass,
                });
            }
            return ship;
        }

        private static AiSituation Situation(Vessel v)
        {
            switch (v.situation)
            {
                case Vessel.Situations.PRELAUNCH: return AiSituation.Prelaunch;
                case Vessel.Situations.LANDED: return AiSituation.Landed;
                case Vessel.Situations.SPLASHED: return AiSituation.Splashed;
                case Vessel.Situations.FLYING: return AiSituation.Flying;
                case Vessel.Situations.SUB_ORBITAL: return AiSituation.Suborbital;
                case Vessel.Situations.ORBITING: return AiSituation.Orbiting;
                case Vessel.Situations.ESCAPING: return AiSituation.Escaping;
                default: return AiSituation.Other;
            }
        }
    }
}
