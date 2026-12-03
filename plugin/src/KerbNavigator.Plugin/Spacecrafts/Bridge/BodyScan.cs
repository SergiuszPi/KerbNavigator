using KerbNavigator.Domain.Spacecrafts;

namespace KerbNavigator.Spacecrafts.Bridge
{
    /// <summary>
    /// Тело игры → <see cref="BodyFacts"/> для справки (DEVELOPMENT.md §17).
    /// <para>
    /// Так же, как <c>KspBody</c> в KerbPathFinder: поверхность есть там, где
    /// есть PQS - система рельефа игры; у газовых гигантов и светила её нет.
    /// Высшая точка рельефа - <c>radiusMax</c> PQS за вычетом радиуса: верхняя
    /// граница с запасом, по выгрузке первого плагина у Кербина 8735 м при
    /// настоящих 6764.
    /// </para>
    /// </summary>
    internal static class BodyScan
    {
        public static BodyFacts Facts(string bodyId)
        {
            if (!VesselScan.Ready || bodyId == null)
            {
                return null;
            }

            CelestialBody body = FlightGlobals.GetBodyByName(bodyId);
            if (body == null)
            {
                return null;
            }

            PQS pqs = body.pqsController;
            double peak = pqs != null ? pqs.radiusMax - body.Radius : 0.0;
            return new BodyFacts
            {
                Id = body.bodyName,
                Radius = body.Radius,
                GravParameter = body.gravParameter,
                Atmosphere = body.atmosphere,
                AtmosphereDepth = body.atmosphere ? body.atmosphereDepth : 0.0,
                // В килопаскалях: панель тела в игре переводит его в атмосферы
                // через PhysicsGlobals.KpaToAtmospheres.
                SeaLevelPressure = body.atmosphere ? body.atmospherePressureSeaLevel : 0.0,
                HighestTerrain = peak > 0.0 ? peak : 0.0,
                HasSurface = pqs != null,
            };
        }
    }
}
