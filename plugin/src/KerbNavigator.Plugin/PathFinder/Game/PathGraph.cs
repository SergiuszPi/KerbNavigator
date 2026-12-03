using System;
using KerbNavigator.Domain.PathFinder;
using UnityEngine;

namespace KerbNavigator.PathFinder.Game
{
    /// <summary>
    /// Граф карты Δv для вкладок, кроме самого Kerb Path Finder (2026-10-30):
    /// Kerb Window Finder считает по нему цену пути к спутнику и от спутника
    /// так же, как планировщик, - до м/с. Строится лениво, один раз за сессию,
    /// теми же телами и той же картой, что у <c>PathFinderTab.EnsureBodies</c>.
    /// Построение упало - <c>null</c>, и через 30 секунд просьба пробует снова:
    /// чаще незачем, ошибка в журнале каждую секунду только мешала бы.
    /// </summary>
    internal static class PathGraph
    {
        private const float RetryAfter = 30f;

        private static Graph _graph;
        private static float _failedAt = float.NegativeInfinity;

        /// <summary>Граф или <c>null</c>: тела ещё не загружены или построение упало.</summary>
        public static Graph Get()
        {
            if (_graph != null || FlightGlobals.Bodies == null
                || Time.realtimeSinceStartup - _failedAt < RetryAfter)
            {
                return _graph;
            }

            try
            {
                var bodies = new KspBodySet();
                _graph = GraphBuilder.Build(bodies, new KspDeltaVSource(bodies));
            }
            catch (Exception e)
            {
                Debug.LogError("[KerbNavigator] граф карты Δv для Kerb Window Finder не построился: " + e);
                _graph = null;
                _failedAt = Time.realtimeSinceStartup;
            }
            return _graph;
        }
    }
}
