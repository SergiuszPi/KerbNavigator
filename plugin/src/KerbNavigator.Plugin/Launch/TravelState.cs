using System;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.PathFinder;
using KerbNavigator.PathFinder.Game;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Launch
{
    /// <summary>
    /// Переключатель «Лететь: Экономно / Быстро / На весь запас» и запас корабля - одни на «Окна запуска» и «Маршруты»
    /// (2026-12-23). Выбор хранится между запусками игры. Без корабля вкладки считают экономно, а выбор помнится: в
    /// центре управления корабля нет, и сбрасывать его там незачем.
    /// </summary>
    internal static class TravelState
    {
        private const string Tag = "[KerbNavigator]";
        private const string Setting = "travelMode";

        /// <summary>Замер раз в полсекунды: калькулятор игры всё равно считает реже.</summary>
        private const float Interval = 0.5f;

        private static TravelMode? _mode;
        private static TravelMode? _pending;
        private static float _measuredAt = -1f;

        public static readonly TravelBudget Budget = new TravelBudget();

        /// <summary>Растёт, когда сменились режим или запас: вкладкам пора пересчитать.</summary>
        public static int Version { get; private set; }

        /// <summary>Что выбрал игрок.</summary>
        public static TravelMode Chosen
        {
            get
            {
                if (_mode == null)
                {
                    int saved = LocalSettings.GetInt(Setting);
                    _mode = saved == 1 ? TravelMode.Fast : saved == 2 ? TravelMode.Full : TravelMode.Economy;
                }
                return _mode.Value;
            }
        }

        /// <summary>По какому режиму считать: без запаса корабля - экономно.</summary>
        public static TravelMode Mode
        {
            get { return Budget.Known ? Chosen : TravelMode.Economy; }
        }

        /// <summary>Щелчок: применит <see cref="Update"/>.</summary>
        public static void Pick(TravelMode mode)
        {
            _pending = mode;
        }

        /// <summary>Зовут обе вкладки из своего Update.</summary>
        public static void Update()
        {
            if (_pending.HasValue)
            {
                TravelMode mode = _pending.Value;
                _pending = null;
                if (mode != Chosen)
                {
                    _mode = mode;
                    LocalSettings.SetInt(Setting, (int)mode);
                    Version++;
                }
            }

            float at = Time.realtimeSinceStartup;
            if (_measuredAt >= 0f && at - _measuredAt < Interval)
            {
                return;
            }
            _measuredAt = at;
            if (Measure())
            {
                Version++;
                Debug.Log(Tag + " запас на перелёт: " + (Budget.Known
                    ? Math.Round(Budget.Stock) + " м/с" + (Budget.Ground != null ? ", на поверхности " + Budget.Ground : ", в космосе")
                    : "корабля нет"));
            }
        }

        private static bool Measure()
        {
            if (HighLogic.LoadedSceneIsEditor)
            {
                CelestialBody home = FlightGlobals.GetHomeBody();
                string ground = home != null ? home.bodyName : null;
                return Budget.Observe("editor", Stock(ground), ground, false, true);
            }

            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (vessel == null || vessel.mainBody == null)
            {
                bool known = Budget.Known;
                Budget.Clear();
                return known;
            }

            string on = vessel.LandedOrSplashed ? vessel.mainBody.bodyName : null;
            bool star = vessel.mainBody.referenceBody == null || vessel.mainBody.referenceBody == vessel.mainBody;
            bool settled = on != null || vessel.situation == Vessel.Situations.ORBITING && !star;
            bool burning = vessel.ctrlState != null && vessel.ctrlState.mainThrottle > 0f;
            return Budget.Observe(vessel.id.ToString(), Stock(on), on, burning, settled);
        }

        /// <summary>
        /// Запас: взлёт в воздухе - по стартовым ступеням у поверхности, остальное - по вакууму, как сравнение с ракетой
        /// на «Маршрутах».
        /// </summary>
        private static double Stock(string ground)
        {
            return VesselDv.IsReady() ? VesselDv.Mixed(AirAscent(ground)) : double.NaN;
        }

        private static double AirAscent(string ground)
        {
            if (ground == null)
            {
                return 0.0;
            }
            CelestialBody body = FlightGlobals.GetBodyByName(ground);
            return body != null && body.atmosphere ? RouteTravel.Ascent(PathGraph.Get(), ground) : 0.0;
        }

        /// <summary>
        /// Вычеты «Окон запуска», м/с: взлёт, если корабль ещё на поверхности, и посадка на цель - по карте Δv, как у
        /// «Маршрутов» с галочками по умолчанию.
        /// </summary>
        public static double Surface(string targetId)
        {
            Graph graph = PathGraph.Get();
            return RouteTravel.Ascent(graph, Budget.Ground) + RouteTravel.Landing(graph, targetId);
        }
    }
}
