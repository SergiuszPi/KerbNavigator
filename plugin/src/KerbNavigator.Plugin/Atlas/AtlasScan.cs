using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Atlas
{
    /// <summary>
    /// Тело игры → <see cref="BodyProfile"/> справочника. Здесь и только здесь
    /// справочник встречается с типами KSP; всё ниже - в домене, под
    /// проверками.
    /// <para>
    /// Поверхность есть там, где есть PQS - система рельефа игры; у газовых
    /// гигантов и светила её нет. Высшая точка - <c>radiusMax</c> PQS за
    /// вычетом радиуса: верхняя граница с запасом, так же, как в справке о
    /// теле у Kerb Spacecrafts Finder.
    /// </para>
    /// </summary>
    internal static class AtlasScan
    {
        private const string Tag = "[KerbNavigator]";

        public static bool Ready
        {
            // Сначала экземпляр: FlightGlobals.Bodies без него - NullReferenceException.
            get { return FlightGlobals.fetch != null && FlightGlobals.Bodies != null && FlightGlobals.Bodies.Count > 0; }
        }

        /// <param name="names">Названия тел для окна - по внутреннему имени.</param>
        public static BodyProfile Profile(string bodyId, Dictionary<string, string> names)
        {
            CelestialBody body = Ready ? FlightGlobals.GetBodyByName(bodyId) : null;
            if (body == null)
            {
                return null;
            }

            CelestialBody parent = body.referenceBody;
            bool root = parent == null || parent == body;
            PQS pqs = body.pqsController;
            double peak = pqs != null ? pqs.radiusMax - body.Radius : 0.0;

            var profile = new BodyProfile
            {
                Id = body.bodyName,
                Name = Name(names, body.bodyName),
                Kind = Kind(body),
                ParentId = root ? null : parent.bodyName,
                ParentName = root ? null : Name(names, parent.bodyName),
                Radius = body.Radius,
                Mass = body.Mass,
                GravParameter = body.gravParameter,
                RotationPeriod = body.rotationPeriod,
                TidallyLocked = body.tidallyLocked,
                SphereOfInfluence = root ? double.PositiveInfinity : body.sphereOfInfluence,
                Atmosphere = body.atmosphere,
                AtmosphereDepth = body.atmosphere ? body.atmosphereDepth : 0.0,
                // В килопаскалях: панель тела в игре переводит его в атмосферы
                // через PhysicsGlobals.KpaToAtmospheres.
                SeaLevelPressure = body.atmosphere ? body.atmospherePressureSeaLevel : 0.0,
                Oxygen = body.atmosphere && body.atmosphereContainsOxygen,
                Ocean = body.ocean,
                HasSurface = pqs != null,
                HighestTerrain = peak > 0.0 ? peak : 0.0,
            };

            Orbit orbit = root ? null : body.orbit;
            if (orbit != null)
            {
                profile.SemiMajorAxis = orbit.semiMajorAxis;
                profile.Eccentricity = orbit.eccentricity;
                profile.Inclination = orbit.inclination;
                profile.OrbitalPeriod = orbit.period;
            }

            profile.Moons = Satellites(body, names);
            profile.Biomes = Biomes(body);

            CelestialBodyScienceParams science = body.scienceValues;
            if (science != null)
            {
                profile.LandedScience = science.LandedDataValue;
                profile.SpaceHighAltitude = science.spaceAltitudeThreshold;
                profile.FlyingHighAltitude = body.atmosphere ? science.flyingAltitudeThreshold : 0.0;
            }

            profile.GameDescription = Description(body);
            return profile;
        }

        /// <summary>
        /// Календарь, которым игра показывает сроки: кербинский (сутки 6 ч,
        /// год 426 суток) или земной - как выбрано в настройках игры.
        /// </summary>
        public static GameCalendar Calendar()
        {
            try
            {
                IDateTimeFormatter formatter = KSPUtil.dateTimeFormatter;
                if (formatter != null && formatter.Day > 0 && formatter.Year > 0)
                {
                    return new GameCalendar { Day = formatter.Day, Year = formatter.Year };
                }
            }
            catch (Exception)
            {
                // Календарь - подача, а не условие: без него - кербинский.
            }
            return GameCalendar.Kerbin;
        }

        /// <summary>
        /// Светило - тело без родителя; планета - то, что обращается вокруг
        /// него; всё остальное - спутники, в том числе спутник спутника (Тал у
        /// Вала в Outer Planets Mod).
        /// </summary>
        private static BodyKind Kind(CelestialBody body)
        {
            CelestialBody parent = body.referenceBody;
            if (body.isStar || parent == null || parent == body)
            {
                return BodyKind.Star;
            }

            CelestialBody grand = parent.referenceBody;
            return parent.isStar || grand == null || grand == parent ? BodyKind.Planet : BodyKind.Moon;
        }

        /// <summary>Спутники (у светила - планеты) по удалению: так же, как их порядок в колонке.</summary>
        private static List<string> Satellites(CelestialBody body, Dictionary<string, string> names)
        {
            var kids = new List<CelestialBody>();
            if (body.orbitingBodies != null)
            {
                foreach (CelestialBody kid in body.orbitingBodies)
                {
                    if (kid != null && kid != body)
                    {
                        kids.Add(kid);
                    }
                }
            }

            kids.Sort(delegate(CelestialBody a, CelestialBody b)
            {
                double sa = a.orbit != null ? a.orbit.semiMajorAxis : 0.0;
                double sb = b.orbit != null ? b.orbit.semiMajorAxis : 0.0;
                return sa.CompareTo(sb);
            });

            var result = new List<string>(kids.Count);
            foreach (CelestialBody kid in kids)
            {
                result.Add(Name(names, kid.bodyName));
            }
            return result;
        }

        /// <summary>
        /// Биомы без мини-биомов космического центра. Названия, переведённые
        /// игрой, - только пока язык окна совпадает с её языком, иначе
        /// внутренние: «Ice Caps», а не «IceCaps» - <c>GetBiomeTags</c> игры
        /// выбрасывает из них пробелы ради идентификаторов науки.
        /// </summary>
        private static List<string> Biomes(CelestialBody body)
        {
            var result = new List<string>();
            try
            {
                if (ModLanguage.GameNamesFit)
                {
                    // Переводы игры несут пометку рода и числа - «северный
                    // полюс^m»; эта функция её не срезает (см. GameText).
                    List<string> localized = ResearchAndDevelopment.GetBiomeTagsLocalized(body, false);
                    if (localized != null)
                    {
                        foreach (string tag in localized)
                        {
                            string name = GameText.Clean(tag);
                            if (!string.IsNullOrEmpty(name))
                            {
                                result.Add(name);
                            }
                        }
                    }
                    return result;
                }

                CBAttributeMapSO map = body.BiomeMap;
                if (map != null && map.Attributes != null)
                {
                    foreach (CBAttributeMapSO.MapAttribute attribute in map.Attributes)
                    {
                        if (attribute != null && !string.IsNullOrEmpty(attribute.name))
                        {
                            result.Add(attribute.name);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                // Биомы - одна строка справки: тело чужого пака без карты
                // биомов не должно ронять вкладку.
                Debug.LogWarning(Tag + " биомы тела «" + body.bodyName + "» не прочитались: " + e.Message);
                result.Clear();
            }
            return result;
        }

        /// <summary>Описание тела из самой игры - метка локализации, переведённая на язык игры.</summary>
        private static string Description(CelestialBody body)
        {
            string text = body.bodyDescription;
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            try
            {
                text = KSP.Localization.Localizer.Format(text);
            }
            catch (Exception)
            {
                // Не метка - так и показываем.
            }
            return string.IsNullOrEmpty(text) ? null : text.Trim();
        }

        private static string Name(Dictionary<string, string> names, string bodyId)
        {
            string name;
            return names != null && names.TryGetValue(bodyId, out name) ? name : bodyId;
        }
    }
}
