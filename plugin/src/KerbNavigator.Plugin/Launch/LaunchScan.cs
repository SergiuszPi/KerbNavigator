using System.Collections.Generic;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.PathFinder;
using KerbNavigator.Domain.Spacecrafts;
using KerbNavigator.Spacecrafts.Bridge;

namespace KerbNavigator.Launch
{
    /// <summary>
    /// Тела игры → тела поиска окон. Здесь и только здесь поиск окон встречается
    /// с типами KSP; дальше - домен, под проверками.
    /// <para>
    /// Орбиты - элементами самой игры (<c>Orbit</c>): большая полуось,
    /// эксцентриситет, наклонение, узел, перицентр в градусах, средняя аномалия
    /// на эпоху в радианах. Так окна верны с любым планетным паком.
    /// </para>
    /// <para>
    /// Низкая орбита - по тому же правилу, что в справке о теле и в
    /// справочнике (<see cref="BodyCards"/>): 10 км над атмосферой или над
    /// рельефом. У Кербина это ровно 80 км - стартовая орбита, которую задал
    /// автор.
    /// </para>
    /// </summary>
    internal static class LaunchScan
    {
        public static bool Ready
        {
            // Сначала экземпляр: FlightGlobals.Bodies без него - NullReferenceException.
            get { return VesselScan.Ready && FlightGlobals.Bodies != null && FlightGlobals.Bodies.Count > 0; }
        }

        public static Dictionary<string, LaunchBody> Bodies()
        {
            var result = new Dictionary<string, LaunchBody>();
            if (!Ready)
            {
                return result;
            }

            foreach (CelestialBody body in FlightGlobals.Bodies)
            {
                if (body == null)
                {
                    continue;
                }

                CelestialBody parent = body.referenceBody;
                bool root = parent == null || parent == body;

                BodyFacts facts = BodyScan.Facts(body.bodyName);
                double lowOrbit = facts != null ? BodyCards.Build(facts).LowOrbitAltitude : 0.0;

                Orbit orbit = root ? null : body.orbit;
                result[body.bodyName] = new LaunchBody
                {
                    Id = body.bodyName,
                    ParentId = root ? null : parent.bodyName,
                    Mu = body.gravParameter,
                    Radius = body.Radius,
                    LowOrbitRadius = body.Radius + lowOrbit,
                    CanAerobrake = BodyDataExtensions.Brakes(body.atmosphere, body.atmospherePressureSeaLevel),
                    Orbit = orbit == null ? null : new KeplerOrbit
                    {
                        Mu = parent.gravParameter,
                        SemiMajorAxis = orbit.semiMajorAxis,
                        Eccentricity = orbit.eccentricity,
                        Inclination = orbit.inclination,
                        Lan = orbit.LAN,
                        ArgumentOfPeriapsis = orbit.argumentOfPeriapsis,
                        MeanAnomalyAtEpoch = orbit.meanAnomalyAtEpoch,
                        Epoch = orbit.epoch,
                    },
                };
            }
            return result;
        }

        /// <summary>Перелёт для поиска окна: орбиты тел перелёта и их низкие орбиты.</summary>
        public static TransferLeg Leg(TransferRoute route)
        {
            if (route == null || route.Kind != RouteKind.Transfer
                || route.From.Orbit == null || route.To.Orbit == null)
            {
                return null;
            }

            return new TransferLeg
            {
                From = route.From.Orbit,
                To = route.To.Orbit,
                FromMu = route.From.Mu,
                FromParkingRadius = route.From.LowOrbitRadius,
                ToMu = route.To.Mu,
                ToParkingRadius = route.To.LowOrbitRadius,
            };
        }

        public static double Now
        {
            get { return Planetarium.GetUniversalTime(); }
        }
    }
}
