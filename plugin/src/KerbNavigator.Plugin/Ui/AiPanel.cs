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
        private bool _withShip = true;
        private bool _withRoute = true;
        private bool? _pendingShip;
        private bool? _pendingRoute;
        private readonly TabHelp _help = new TabHelp(AiHelp.Texts);
        private readonly AiAsk _ask = new AiAsk();

        /// <summary>Список тел раскрыт.</summary>
        private bool _listOpen;
        private bool _toggleList;
        private int? _pendingBody;

        /// <summary>Названия тел на языке окна, по имени тела в игре.</summary>
        private Dictionary<string, string> _names;
        private Lang _namesLang;
        private readonly List<string> _labels = new List<string>();
        private bool _copy;
        private bool _toggleText;

        /// <summary>Выбранное тело в списке <see cref="_bodies"/>; -1 - без тела.</summary>
        private int _body = -1;

        private List<BodyRow> _bodies = new List<BodyRow>();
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
        private GUIStyle _rowLabel;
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
            if (_open)
            {
                _open = false;
                Forget();
            }
        }

        /// <summary>
        /// Панель закрыта - вопрос, показанный текст и своё в буфере обмена стираются (2026-12-10, просьба автора).
        /// Выбор тела и переключатели остаются. Смена сцены и справка панель не закрывают.
        /// </summary>
        private void Forget()
        {
            _question = string.Empty;
            _preview = null;
            _copied = false;
            _edited = false;
            _typing = false;
            _listOpen = false;
            _toggleList = false;
            _pendingBody = null;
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
            _listOpen = false;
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
            _help.Update();
            if (_open)
            {
                _ask.Poll();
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
            if (_toggleList)
            {
                _toggleList = false;
                _listOpen = !_listOpen;
            }
            if (_pendingBody.HasValue)
            {
                _body = _pendingBody.Value;
                _pendingBody = null;
                _listOpen = false;
                changed = true;
            }
            if (_names == null || _namesLang != ModLanguage.Current)
            {
                Names();
                changed = true;
            }
            if (_pendingShip.HasValue)
            {
                _withShip = _pendingShip.Value;
                _pendingShip = null;
                changed = true;
            }
            if (_pendingRoute.HasValue)
            {
                _withRoute = _pendingRoute.Value;
                _pendingRoute = null;
                changed = true;
            }
            _hasShip = HasShip();
            _waiting = _withRoute && _body >= 0 && WantWindow() == false;

            _ask.Update(_question.Trim().Length > 0, _waiting, () => Build(true));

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

        private void Names()
        {
            _names = VesselScan.BodyNames();
            _namesLang = ModLanguage.Current;
            _labels.Clear();
            foreach (BodyRow row in _bodies)
            {
                _labels.Add(Name(RawName(row.Body)));
            }
        }

        private string Name(string raw)
        {
            string name;
            return _names != null && _names.TryGetValue(raw, out name) ? name : raw;
        }

        private void Opened()
        {
            _ask.Opened();
            _listOpen = false;
            _copied = false;
            _preview = null;
            _set = FlightGlobals.Bodies != null ? new KspBodySet() : null;
            _bodies = BodyTree.Build(_set);
            if (_body >= _bodies.Count)
            {
                _body = -1;
            }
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

                // Подпись «тело» - с отступами и высотой переключателей: обычная стояла выше их строки
                // (2026-12-10, снимок автора).
                _rowLabel = new GUIStyle(styles.Label);
                _rowLabel.alignment = TextAnchor.MiddleLeft;
                _rowLabel.padding = new RectOffset(2, 2, styles.Toggle.padding.top, styles.Toggle.padding.bottom);
                _rowLabel.margin = new RectOffset(0, 6, styles.Toggle.margin.top, styles.Toggle.margin.bottom);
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

            GUILayout.Label(AiStrings.T("attach"), styles.Label);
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

            styles.DrawSeparator();
            if (GUILayout.Button(AiStrings.T("back"), styles.Button))
            {
                Request(false);
            }
        }

        /// <summary>
        /// Корабль, тело и маршрут - в одну строку (2026-12-10, просьба автора). Тело - выпадающим списком под
        /// строкой: список поверх содержимого в IMGUI отдал бы клик тому, что под ним.
        /// </summary>
        private void DrawAttach(WindowStyles styles, float width)
        {
            bool was = GUI.enabled;
            GUILayout.BeginHorizontal(GUILayout.Width(width));

            // Корабля нет - переключатель бледный.
            GUI.enabled = was && _hasShip;
            bool ship = styles.Check(_withShip && _hasShip, AiStrings.T("ship"));
            if (_hasShip && ship != _withShip)
            {
                _pendingShip = ship;
            }
            GUI.enabled = was;

            GUILayout.Label(AiStrings.T("body"), _rowLabel, GUILayout.ExpandWidth(false));
            string current = _body >= 0 && _body < _labels.Count ? _labels[_body] : AiStrings.T("none");
            if (GUILayout.Button(current + "   ▾", styles.Button, GUILayout.Width(150f)))
            {
                _toggleList = true;
            }
            GUILayout.Space(12f);

            GUI.enabled = was && _body >= 0;
            bool route = styles.Check(_withRoute, AiStrings.T("route"));
            if (route != _withRoute)
            {
                _pendingRoute = route;
            }
            GUI.enabled = was;
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            if (!_listOpen)
            {
                return;
            }
            GUILayout.BeginVertical(styles.Panel, GUILayout.Width(width));
            for (int i = -1; i < _labels.Count; i++)
            {
                GUILayout.BeginHorizontal();
                if (i >= 0)
                {
                    GUILayout.Space(_bodies[i].Depth * 18f);
                }
                if (GUILayout.Button(i < 0 ? AiStrings.T("none") : _labels[i],
                        i == _body ? styles.BodyItemActive : styles.BodyItem, GUILayout.Width(220f)))
                {
                    _pendingBody = i;
                }
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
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
        /// Заказать окно запуска к выбранному телу - тем же фоновым поиском, что у Kerb Window Finder.
        /// <c>false</c> - ещё считается.
        /// </summary>
        private bool WantWindow()
        {
            string key;
            TransferRoute route = Transfer(out key);
            return route == null || WindowStore.Want(key, route, WindowCost.Total, LaunchScan.Now);
        }

        /// <summary><c>null</c> - окна нет: луна своей планеты, звезда или то же тело.</summary>
        private TransferRoute Transfer(out string key)
        {
            key = null;
            IBodyData from = Origin();
            Dictionary<string, LaunchBody> bodies = WindowStore.Bodies();
            if (_body < 0 || _body >= _bodies.Count || from == null || bodies == null)
            {
                return null;
            }

            string a = RawName(from), b = RawName(_bodies[_body].Body);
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
                if (_withShip && HasShip())
                {
                    context.Ship = Ship();
                }
                if (_body >= 0 && _body < _bodies.Count)
                {
                    AddBody(context, _bodies[_body].Body);
                    if (_withRoute)
                    {
                        context.Route = Route(_bodies[_body].Body);
                        context.Window = Window();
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
            context.BodyName = Name(RawName(body));
            foreach (Fact fact in FactSheet.Build(profile, AtlasTab.Language, AtlasScan.Calendar()))
            {
                context.BodyFacts.Add(fact.Label + ": " + fact.Value);
            }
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

        private AiWindow Window()
        {
            string key;
            TransferRoute route = Transfer(out key);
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
