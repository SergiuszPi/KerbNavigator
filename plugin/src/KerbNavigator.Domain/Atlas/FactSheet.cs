using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Spacecrafts;

namespace KerbNavigator.Domain.Atlas
{
    /// <summary>Строка параметров: название и значение.</summary>
    public sealed class Fact
    {
        public string Label;
        public string Value;

        public Fact(string label, string value)
        {
            Label = label;
            Value = value;
        }
    }

    /// <summary>
    /// Календарь игры: сколько секунд в сутках и в году. У стоковой игры
    /// кербинский - шестичасовые сутки и год в 426 суток; в настройках его
    /// можно сменить на земной, и сроки должны считаться так же, как их
    /// показывает сама игра.
    /// </summary>
    public struct GameCalendar
    {
        public double Day;
        public double Year;

        public static readonly GameCalendar Kerbin = new GameCalendar { Day = 21600.0, Year = 9201600.0 };
    }

    /// <summary>
    /// Основные параметры тела - первый абзац статьи справочника. Всё из
    /// игры (<see cref="BodyProfile"/>), поэтому сходится с тем, что в ней на
    /// самом деле, при любом планетном паке.
    /// <para>
    /// Низкая орбита, взлёт и посадка - по тем же правилам, что справка о
    /// теле у Kerb Spacecrafts Finder (<see cref="BodyCards"/>): одна цифра
    /// на всё окно, а не две разные.
    /// </para>
    /// </summary>
    public static class FactSheet
    {
        /// <summary>Как у игры: <c>PhysicsGlobals.GravitationalAcceleration</c> не нужен - «g» тут земная, 9,80665.</summary>
        private const double StandardGravity = 9.80665;

        private const double KPaPerAtmosphere = 101.325;

        public static List<Fact> Build(BodyProfile p, AtlasLang lang, GameCalendar calendar)
        {
            var facts = new List<Fact>();
            NumberFormatInfo nf = AtlasText.Numbers(lang);

            facts.Add(Line(lang, "type", T(lang, KindKey(p.Kind))));
            if (p.Kind != BodyKind.Star && !string.IsNullOrEmpty(p.ParentName))
            {
                facts.Add(Line(lang, "orbits", p.ParentName));
            }

            facts.Add(Line(lang, "radius", Km(lang, p.Radius)));
            if (p.Mass > 0.0)
            {
                facts.Add(Line(lang, "mass", Scientific(p.Mass, nf) + Gap(lang) + T(lang, "kg")));
            }

            if (p.Radius > 0.0 && p.GravParameter > 0.0)
            {
                double g = p.GravParameter / (p.Radius * p.Radius);
                facts.Add(Line(lang, "gravity", string.Format(nf, "{0}{3}{1} ({2} g)",
                    g.ToString(g < 1.0 ? "0.000" : "0.00", nf), T(lang, "ms2"),
                    (g / StandardGravity).ToString(g / StandardGravity < 0.1 ? "0.000" : "0.00", nf),
                    Gap(lang))));

                double escape = Math.Sqrt(2.0 * p.GravParameter / p.Radius);
                facts.Add(Line(lang, "escape",
                    escape.ToString(escape < 100.0 ? "#,0.0" : "#,0", nf) + Gap(lang) + T(lang, "ms")));
            }

            if (p.RotationPeriod > 0.0)
            {
                string rotation = Duration(lang, p.RotationPeriod, calendar);
                if (p.TidallyLocked)
                {
                    rotation += T(lang, "list") + T(lang, "locked");
                }
                facts.Add(Line(lang, "rotation", rotation));

                double? stationary = StationaryAltitude(p);
                facts.Add(Line(lang, "stationary",
                    stationary.HasValue ? Km(lang, stationary.Value) : T(lang, "stationaryNone")));
            }

            if (p.Kind != BodyKind.Star && p.SphereOfInfluence > 0.0 && !double.IsInfinity(p.SphereOfInfluence))
            {
                facts.Add(Line(lang, "soi", Km(lang, p.SphereOfInfluence)));
            }

            facts.Add(Line(lang, "atmosphere", Atmosphere(p, lang, nf)));
            if (p.Ocean)
            {
                facts.Add(Line(lang, "ocean", T(lang, "yes")));
            }

            if (p.Kind != BodyKind.Star && p.SemiMajorAxis > 0.0)
            {
                facts.Add(Line(lang, "sma", Km(lang, p.SemiMajorAxis)));
                facts.Add(Line(lang, "eccentricity", p.Eccentricity.ToString("0.###", nf)));
                facts.Add(Line(lang, "inclination", p.Inclination.ToString("0.##", nf) + "°"));
                if (p.OrbitalPeriod > 0.0)
                {
                    facts.Add(Line(lang, "period", Duration(lang, p.OrbitalPeriod, calendar)));
                }
            }

            facts.Add(Line(lang, p.Kind == BodyKind.Star ? "planets" : "moons",
                p.Moons.Count > 0 ? string.Join(T(lang, "list"), p.Moons.ToArray()) : T(lang, "none")));

            AddFlight(facts, p, lang);

            if (p.Biomes.Count > 0)
            {
                facts.Add(Line(lang, "biomes",
                    string.Format(T(lang, "countList"), p.Biomes.Count,
                        string.Join(T(lang, "list"), p.Biomes.ToArray()))));
            }

            if (p.LandedScience > 0.0 && p.HasSurface)
            {
                facts.Add(Line(lang, "science", "×" + p.LandedScience.ToString("0.##", nf)));
            }
            if (p.FlyingHighAltitude > 0.0 && p.Atmosphere)
            {
                facts.Add(Line(lang, "flyingHigh", Km(lang, p.FlyingHighAltitude)));
            }
            if (p.SpaceHighAltitude > 0.0)
            {
                facts.Add(Line(lang, "spaceHigh", Km(lang, p.SpaceHighAltitude)));
            }

            return facts;
        }

        /// <summary>
        /// Низкая орбита, взлёт и посадка - через <see cref="BodyCards"/>, как в
        /// справке о теле у списка аппаратов: число карты Δv сообщества у
        /// стокового тела, оценка с «~» у остальных.
        /// </summary>
        private static void AddFlight(List<Fact> facts, BodyProfile p, AtlasLang lang)
        {
            BodyCard card = BodyCards.Build(new BodyFacts
            {
                Id = p.Id,
                Radius = p.Radius,
                GravParameter = p.GravParameter,
                Atmosphere = p.Atmosphere,
                AtmosphereDepth = p.Atmosphere ? p.AtmosphereDepth : 0.0,
                SeaLevelPressure = p.Atmosphere ? p.SeaLevelPressure : 0.0,
                HighestTerrain = p.HighestTerrain,
                HasSurface = p.HasSurface,
            });

            facts.Add(Line(lang, "lowOrbit", Km(lang, card.LowOrbitAltitude)));
            if (!card.Ascent.HasValue)
            {
                facts.Add(Line(lang, "ascent", T(lang, "noSurface")));
                return;
            }

            NumberFormatInfo nf = AtlasText.Numbers(lang);
            string ascent = (card.AscentFromMap ? string.Empty : "~")
                            + card.Ascent.Value.ToString("#,0", nf) + Gap(lang) + T(lang, "ms");
            facts.Add(Line(lang, "ascent", ascent));
            facts.Add(Line(lang, "landing", card.LandsByAtmosphere ? T(lang, "aerobrake") : ascent));
        }

        /// <summary>
        /// Высота стационарной орбиты: период обращения равен периоду вращения,
        /// a = ∛(μT²/4π²). <c>null</c> - орбита за сферой влияния, такой у тела нет.
        /// У светила сфера бесконечна, и орбита есть всегда.
        /// </summary>
        public static double? StationaryAltitude(BodyProfile p)
        {
            if (p.RotationPeriod <= 0.0 || p.GravParameter <= 0.0)
            {
                return null;
            }

            double t = p.RotationPeriod;
            double a = Math.Pow(p.GravParameter * t * t / (4.0 * Math.PI * Math.PI), 1.0 / 3.0);
            bool boundless = p.Kind == BodyKind.Star || p.SphereOfInfluence <= 0.0
                             || double.IsInfinity(p.SphereOfInfluence);
            if (!boundless && a > p.SphereOfInfluence)
            {
                return null;
            }
            return a - p.Radius;
        }

        private static string Atmosphere(BodyProfile p, AtlasLang lang, NumberFormatInfo nf)
        {
            if (!p.Atmosphere)
            {
                return T(lang, "atmosphereNone");
            }

            double atm = p.SeaLevelPressure / KPaPerAtmosphere;
            string pressure = atm.ToString(atm < 0.01 ? "0.0000" : atm < 0.1 ? "0.000" : atm < 10.0 ? "0.00" : "0.0", nf);
            string value = string.Format(T(lang, "atmosphereValue"), Km(lang, p.AtmosphereDepth), pressure);
            return p.Oxygen ? value + T(lang, "oxygen") : value;
        }

        /// <summary>Километры: целые от сотни, с десятыми ниже - низкая орбита Муны 18,3 км, а не 18.</summary>
        public static string Km(AtlasLang lang, double meters)
        {
            double km = meters / 1000.0;
            return km.ToString(km < 100.0 ? "#,0.#" : "#,0", AtlasText.Numbers(lang)) + Gap(lang) + T(lang, "km");
        }

        /// <summary>«5.29 × 10^22» - три значащие цифры. Надстрочных цифр в шрифте игры может не быть.</summary>
        public static string Scientific(double value, NumberFormatInfo nf)
        {
            if (value <= 0.0)
            {
                return "0";
            }

            int exponent = (int)Math.Floor(Math.Log10(value));
            double mantissa = value / Math.Pow(10.0, exponent);
            if (mantissa >= 9.995)
            {
                mantissa /= 10.0;
                exponent++;
            }
            return mantissa.ToString("0.00", nf) + " × 10^" + exponent.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Срок по календарю игры: часы и минуты - меньше суток, сутки и часы -
        /// меньше двух лет, годы и сутки - дальше. Год Кербина в сутках -
        /// 426, а не 365: «426 д» читается лучше, чем «1 г 0 д».
        /// Срока нет, <c>NaN</c>, - прочерк (2026-11-04): у исполнителя так бывает, пока двигатели не
        /// включены, а ступени игра не досчитала, и строка выходила «-9223372036854775808 г».
        /// </summary>
        public static string Duration(AtlasLang lang, double seconds, GameCalendar calendar)
        {
            if (double.IsNaN(seconds))
            {
                return "-";
            }
            double day = calendar.Day > 0.0 ? calendar.Day : GameCalendar.Kerbin.Day;
            double year = calendar.Year > 0.0 ? calendar.Year : GameCalendar.Kerbin.Year;
            var total = (long)Math.Round(seconds);

            if (seconds < day)
            {
                long h = total / 3600;
                long m = total % 3600 / 60;
                long s = total % 60;
                return h > 0
                    ? Join(lang, Unit(lang, h.ToString(), "h"), Unit(lang, m.ToString(), "min"), Unit(lang, s.ToString(), "s"))
                    : Join(lang, Unit(lang, m.ToString(), "min"), Unit(lang, s.ToString(), "s"));
            }

            if (seconds < 2.0 * year)
            {
                var days = (long)Math.Floor(seconds / day);
                var hours = (long)Math.Floor((seconds - days * day) / 3600.0);
                return Join(lang, Unit(lang, days.ToString("#,0", AtlasText.Numbers(lang)), "d"),
                    Unit(lang, hours.ToString(), "h"));
            }

            var years = (long)Math.Floor(seconds / year);
            var rest = (long)Math.Floor((seconds - years * year) / day);
            return Join(lang, Unit(lang, years.ToString(), "y"), Unit(lang, rest.ToString(), "d"));
        }

        /// <summary>Число и единица: «5 h» - по-японски и по-китайски слитно, «5時間».</summary>
        private static string Unit(AtlasLang lang, string number, string unitKey)
        {
            return number + Gap(lang) + T(lang, unitKey);
        }

        private static string Join(AtlasLang lang, params string[] parts)
        {
            return string.Join(Gap(lang), parts);
        }

        private static string Gap(AtlasLang lang)
        {
            return T(lang, "gap");
        }

        private static string KindKey(BodyKind kind)
        {
            switch (kind)
            {
                case BodyKind.Star: return "star";
                case BodyKind.Moon: return "moon";
                default: return "planet";
            }
        }

        private static Fact Line(AtlasLang lang, string key, string value)
        {
            return new Fact(T(lang, key), value);
        }

        private static string T(AtlasLang lang, string key)
        {
            return AtlasText.T(lang, key);
        }
    }
}
