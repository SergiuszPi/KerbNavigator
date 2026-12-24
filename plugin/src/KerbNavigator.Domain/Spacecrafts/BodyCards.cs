using System;
using System.Collections.Generic;
using KerbNavigator.Domain.PathFinder;

namespace KerbNavigator.Domain.Spacecrafts
{
    /// <summary>
    /// Тело, как его видит справка (DEVELOPMENT.md §17). Простые поля: мост
    /// заполняет их из <c>CelestialBody</c>, когда справку открывают.
    /// </summary>
    public sealed class BodyFacts
    {
        /// <summary>Внутреннее имя тела: Kerbin, Mun, Sun. По нему ищется карта Δv.</summary>
        public string Id;

        /// <summary>Экваториальный радиус, м. Его же показывает панель тела в игре.</summary>
        public double Radius;

        /// <summary>μ = G·M, м³/с². Игра хранит готовым.</summary>
        public double GravParameter;

        public bool Atmosphere;

        /// <summary>Граница атмосферы, м. Ноль - атмосферы нет.</summary>
        public double AtmosphereDepth;

        /// <summary>Давление у поверхности, кПа: одна атмосфера - 101,325.</summary>
        public double SeaLevelPressure;

        /// <summary>Высшая точка рельефа, м, - с запасом, по рельефу самой игры.</summary>
        public double HighestTerrain;

        /// <summary>Есть ли поверхность. У газовых гигантов и светила - нет.</summary>
        public bool HasSurface;
    }

    /// <summary>Справка о теле - то, что из <see cref="BodyFacts"/> считается.</summary>
    public sealed class BodyCard
    {
        /// <summary>Высота низкой орбиты, м.</summary>
        public double LowOrbitAltitude;

        /// <summary>Взлёт с поверхности на низкую орбиту, м/с. <c>null</c> - поверхности нет.</summary>
        public double? Ascent;

        /// <summary>Взлёт - число карты Δv сообщества, а не оценка: в окне без «~».</summary>
        public bool AscentFromMap;

        /// <summary>
        /// Садиться можно атмосферой и парашютами. Без атмосферы посадка с
        /// низкой орбиты стоит столько же, сколько взлёт на неё.
        /// </summary>
        public bool LandsByAtmosphere;
    }

    /// <summary>
    /// Справка о теле - так же, как в KerbPathFinder (выбрано 2026-10-25): его
    /// <c>KnownDeltaV</c>, <c>KspDeltaVSource.GroundToLow</c> и
    /// <c>BodyDataExtensions.LowOrbitAltitude</c>.
    /// <para>
    /// Взлёт игра не знает даже теоретически: он зависит от ракеты,
    /// тяговооружённости и профиля выведения. Поэтому иерархия та же, что в
    /// первом плагине: число карты Δv сообщества бьёт оценку, а оценка - для
    /// тел, которых в карте нет.
    /// </para>
    /// </summary>
    public static class BodyCards
    {
        /// <summary>Низкая орбита - столько над атмосферой либо над рельефом: правило карты Δv.</summary>
        private const double LowOrbitMargin = 10000.0;

        /// <summary>Допуск на радиус при сверке со стоковым телом: 1%.</summary>
        private const double RadiusTolerance = 0.01;

        /// <summary>Давление одной атмосферы, кПа.</summary>
        private const double KPaPerAtmosphere = 101.325;

        private sealed class MapEntry
        {
            public double Radius;
            public double Ascent;
        }

        /// <summary>
        /// Взлёт на низкую орбиту по общепринятой карте Δv - столбец
        /// GroundToLow из KnownDeltaV первого плагина. Числа из тысяч реальных
        /// полётов: формула под них же калибровалась, и приближать их ею
        /// заведомо хуже. Джула и Кербола нет: поверхности у них нет, и до
        /// таблицы дело не доходит.
        /// </summary>
        private static readonly Dictionary<string, MapEntry> Map = new Dictionary<string, MapEntry>
        {
            { "moho", new MapEntry { Radius = 250000, Ascent = 870 } },
            { "eve", new MapEntry { Radius = 700000, Ascent = 8000 } },
            { "gilly", new MapEntry { Radius = 13000, Ascent = 30 } },
            { "kerbin", new MapEntry { Radius = 600000, Ascent = 3400 } },
            { "mun", new MapEntry { Radius = 200000, Ascent = 580 } },
            { "minmus", new MapEntry { Radius = 60000, Ascent = 180 } },
            { "duna", new MapEntry { Radius = 320000, Ascent = 1450 } },
            { "ike", new MapEntry { Radius = 130000, Ascent = 390 } },
            { "dres", new MapEntry { Radius = 138000, Ascent = 430 } },
            { "laythe", new MapEntry { Radius = 500000, Ascent = 2900 } },
            { "vall", new MapEntry { Radius = 300000, Ascent = 860 } },
            { "tylo", new MapEntry { Radius = 600000, Ascent = 2270 } },
            { "bop", new MapEntry { Radius = 65000, Ascent = 230 } },
            { "pol", new MapEntry { Radius = 44000, Ascent = 130 } },
            { "eeloo", new MapEntry { Radius = 210000, Ascent = 620 } },
        };

        public static BodyCard Build(BodyFacts facts)
        {
            var card = new BodyCard
            {
                LowOrbitAltitude = (facts.Atmosphere ? facts.AtmosphereDepth : facts.HighestTerrain)
                                   + LowOrbitMargin,
            };

            if (!facts.HasSurface)
            {
                return card;
            }

            double fromMap;
            if (FromMap(facts, out fromMap))
            {
                card.Ascent = fromMap;
                card.AscentFromMap = true;
            }
            else
            {
                card.Ascent = Estimate(facts);
            }

            card.LandsByAtmosphere = BodyDataExtensions.Brakes(facts.Atmosphere, facts.SeaLevelPressure);
            return card;
        }

        /// <summary>
        /// Число карты - только для стокового тела: имя совпало, и радиус тот
        /// же в пределах 1%. Тело, переразмеренное модом, носит то же имя, а
        /// выверенные числа к нему уже не относятся.
        /// </summary>
        private static bool FromMap(BodyFacts facts, out double ascent)
        {
            ascent = 0.0;
            MapEntry entry;
            if (facts.Id == null || !Map.TryGetValue(facts.Id.ToLowerInvariant(), out entry))
            {
                return false;
            }

            if (Math.Abs(facts.Radius - entry.Radius) / entry.Radius > RadiusTolerance)
            {
                return false;
            }

            ascent = entry.Ascent;
            return true;
        }

        /// <summary>
        /// Оценка взлёта - <c>KspDeltaVSource.ComputedAscent</c> первого
        /// плагина: круговая скорость у поверхности на эмпирический множитель,
        /// откалиброванный по стоковой карте. Без атмосферы 1,06; атмосферные -
        /// кусочно по давлению: у тонких сказывается низкая тяговооружённость,
        /// у плотных - сопротивление. Точность около ±5%.
        /// </summary>
        private static double Estimate(BodyFacts facts)
        {
            double vSurface = Math.Sqrt(facts.GravParameter / facts.Radius);
            double atm = facts.Atmosphere ? facts.SeaLevelPressure / KPaPerAtmosphere : 0.0;

            double factor;
            if (atm < 0.05) factor = 1.06 + 8.0 * atm;
            else if (atm <= 1.5) factor = 1.45;
            else if (atm <= 5.0) factor = 1.45 + 0.25 * (atm - 1.5);
            else factor = 2.04;

            return Math.Round(vSurface * factor / 10.0) * 10.0;
        }
    }
}
