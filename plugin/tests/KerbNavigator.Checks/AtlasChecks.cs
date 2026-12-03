using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Atlas;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Проверки справочника Kerb Atlas: строки параметров, сроки, стационарная
    /// орбита, статьи. Ожидаемые числа посчитаны руками и сверены с вики KSP -
    /// записаны в комментариях к каждому случаю.
    /// </summary>
    internal static class AtlasChecks
    {
        // Кербин и Муна, стоковые значения игры.
        private const double KerbinMu = 3.5316e12;
        private const double KerbinRadius = 600000.0;
        private const double KerbinDay = 21549.425;
        private const double MunMu = 6.5138398e10;
        private const double MunRadius = 200000.0;
        private const double MunPeriod = 138984.38;

        private static int _passed;
        private static int _failed;

        public static int Run()
        {
            Console.WriteLine("Проверки KerbNavigator.Domain.Atlas");
            Console.WriteLine(new string('=', 70));

            CheckNumbers();
            CheckGameText();
            CheckDurations();
            CheckStationary();
            CheckSheet();
            CheckArticles();
            CheckVisited();

            Console.WriteLine(new string('=', 70));
            Console.WriteLine(string.Format("Зелёных: {0}, красных: {1}", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        private static void CheckNumbers()
        {
            Console.WriteLine("Числа:");
            Same("километры, английский: сфера влияния Кербина",
                FactSheet.Km(AtlasLang.English, 84159286.0), "84,159 km");
            Same("километры, русский: разряды неразрывным пробелом",
                FactSheet.Km(AtlasLang.Russian, 84159286.0), "84 159 км");
            Same("километры с десятыми ниже сотни: низкая орбита Муны",
                FactSheet.Km(AtlasLang.English, 18300.0), "18.3 km");
            Same("десятые по-русски - через запятую",
                FactSheet.Km(AtlasLang.Russian, 18300.0), "18,3 км");
            Same("по-немецки разряды точкой, десятые запятой",
                FactSheet.Km(AtlasLang.German, 84159286.0) + " / " + FactSheet.Km(AtlasLang.German, 18300.0),
                "84.159 km / 18,3 km");
            Same("по-французски разряды пробелом",
                FactSheet.Km(AtlasLang.French, 84159286.0), "84 159 km");
            Same("по-японски число и единица слитно",
                FactSheet.Km(AtlasLang.Japanese, 84159286.0), "84,159km");

            // 5.2915158e22 → мантисса 5.29, порядок 22.
            Same("масса Кербина", FactSheet.Scientific(5.2915158e22, AtlasText.Numbers(AtlasLang.English)),
                "5.29 × 10^22");
            // 9.9996e5 округляется до 10.00 - порядок должен подняться, а не дать «10.00 × 10^5».
            Same("мантисса на границе округления", FactSheet.Scientific(9.9996e5, AtlasText.Numbers(AtlasLang.English)),
                "1.00 × 10^6");
        }

        private static void CheckGameText()
        {
            Console.WriteLine("Тексты игры:");
            // Биомы Дюны из русской игры - как их отдаёт GetBiomeTagsLocalized.
            Same("пометка рода срезана", GameText.Clean("северный полюс^m"), "северный полюс");
            Same("пометка множественного числа", GameText.Clean("западные низины^pf"), "западные низины");
            Same("пометка среднего рода у светила", GameText.Clean("Солнце^N"), "Солнце");
            Same("без пометки - как есть", GameText.Clean("Highlands"), "Highlands");
            Same("«^» в начале - не пометка", GameText.Clean("^x"), "^x");
        }

        private static void CheckDurations()
        {
            Console.WriteLine("Сроки (кербинский календарь: сутки 21 600 с, год 9 201 600 с):");
            GameCalendar k = GameCalendar.Kerbin;

            // 21 549,425 с = 5 ч 59 мин 9,4 с - вики KSP, «Sidereal rotation period».
            Same("сутки Кербина", FactSheet.Duration(AtlasLang.English, KerbinDay, k), "5 h 59 min 9 s");
            // 138 984 с / 21 600 = 6 сут, остаток 9384 с = 2 ч 36 мин → «6 d 2 h».
            Same("оборот Муны", FactSheet.Duration(AtlasLang.English, MunPeriod, k), "6 d 2 h");
            // 9 203 545 с - меньше двух лет: 426 сут, остаток 1945 с → «426 d 0 h», а не «1 y 0 d».
            Same("год Кербина - в сутках", FactSheet.Duration(AtlasLang.English, 9203545.0, k), "426 d 0 h");
            // 104 661 432 с: 11 лет = 101 217 600 с, остаток 3 443 832 с = 159,4 сут.
            Same("оборот Джула - в годах", FactSheet.Duration(AtlasLang.English, 104661432.0, k), "11 y 159 d");
            Same("по-русски", FactSheet.Duration(AtlasLang.Russian, 104661432.0, k), "11 г 159 д");

            // Земной календарь: те же 138 984 с - 1 сутки 14 ч.
            var earth = new GameCalendar { Day = 86400.0, Year = 31536000.0 };
            Same("земной календарь", FactSheet.Duration(AtlasLang.English, MunPeriod, earth), "1 d 14 h");

            // По-японски и по-китайски число и единица слитно, части - тоже.
            Same("по-японски - слитно", FactSheet.Duration(AtlasLang.Japanese, KerbinDay, k), "5時間59分9秒");
            Same("по-китайски - свои единицы", FactSheet.Duration(AtlasLang.Chinese, 104661432.0, k), "11年159天");
            Same("по-немецки - сутки «T»", FactSheet.Duration(AtlasLang.German, 9203545.0, k), "426 T 0 h");

            // Двигатели не включены, ступени игра не досчитала: времени разгона нет.
            Same("срока нет - прочерк", FactSheet.Duration(AtlasLang.Russian, double.NaN, k), "-");
        }

        private static void CheckStationary()
        {
            Console.WriteLine("Стационарная орбита:");

            // a = ∛(μT²/4π²): 3.5316e12 · 21 549,425² / 39,4784 = 4,1541e19, ∛ = 3 463 330 м;
            // высота 2 863,33 км - ровно как в вики KSP («Synchronous orbit 2 863.33 km»).
            double? kerbin = FactSheet.StationaryAltitude(new BodyProfile
            {
                Kind = BodyKind.Planet, GravParameter = KerbinMu, Radius = KerbinRadius,
                RotationPeriod = KerbinDay, SphereOfInfluence = 84159286.0,
            });
            True("у Кербина есть", kerbin.HasValue);
            True("у Кербина на высоте 2863,3 км", kerbin.HasValue && Math.Abs(kerbin.Value - 2863330.0) < 100.0);

            // Муна повёрнута к Кербину: период вращения = периоду обращения.
            // a = ∛(6.5138e10 · 138 984² / 39,4784) = 3 170 580 м - дальше сферы
            // влияния в 2 429 559 м, такой орбиты нет.
            double? mun = FactSheet.StationaryAltitude(new BodyProfile
            {
                Kind = BodyKind.Moon, GravParameter = MunMu, Radius = MunRadius,
                RotationPeriod = MunPeriod, SphereOfInfluence = 2429559.0,
            });
            True("у Муны нет - за сферой влияния", !mun.HasValue);

            // У светила сфера бесконечна - орбита есть при любом периоде.
            double? sun = FactSheet.StationaryAltitude(new BodyProfile
            {
                Kind = BodyKind.Star, GravParameter = 1.1723328e18, Radius = 261600000.0,
                RotationPeriod = 432000.0, SphereOfInfluence = double.PositiveInfinity,
            });
            True("у светила есть всегда", sun.HasValue && sun.Value > 0.0);
        }

        private static void CheckSheet()
        {
            Console.WriteLine("Параметры Кербина:");
            var kerbin = new BodyProfile
            {
                Id = "Kerbin", Name = "Kerbin", Kind = BodyKind.Planet,
                ParentId = "Sun", ParentName = "Sun",
                Radius = KerbinRadius, Mass = 5.2915158e22, GravParameter = KerbinMu,
                RotationPeriod = KerbinDay, SphereOfInfluence = 84159286.0,
                Atmosphere = true, AtmosphereDepth = 70000.0, SeaLevelPressure = 101.325, Oxygen = true,
                Ocean = true, HasSurface = true, HighestTerrain = 8735.0,
                SemiMajorAxis = 13599840256.0, Eccentricity = 0.0, Inclination = 0.0, OrbitalPeriod = 9203545.0,
                Moons = new List<string> { "Mun", "Minmus" },
                Biomes = new List<string> { "Ice Caps", "Water" },
                LandedScience = 0.3, SpaceHighAltitude = 250000.0, FlyingHighAltitude = 18000.0,
            };

            List<Fact> facts = FactSheet.Build(kerbin, AtlasLang.English, GameCalendar.Kerbin);
            Dictionary<string, string> byLabel = new Dictionary<string, string>();
            foreach (Fact fact in facts)
            {
                byLabel[fact.Label] = fact.Value;
            }

            Same("тип", Value(byLabel, "Type"), "planet");
            Same("родитель", Value(byLabel, "Orbits"), "Sun");
            Same("радиус", Value(byLabel, "Radius"), "600 km");
            // 3.5316e12 / 600 000² = 9,81 м/с², 9,81 / 9,80665 = 1,0003 g.
            Same("тяжесть", Value(byLabel, "Surface gravity"), "9.81 m/s² (1.00 g)");
            // √(2 · 3.5316e12 / 600 000) = √11 772 000 = 3431,03 - вики KSP.
            Same("вторая космическая", Value(byLabel, "Escape velocity"), "3,431 m/s");
            Same("атмосфера", Value(byLabel, "Atmosphere"), "up to 70 km, 1.00 atm at the surface, with oxygen");
            Same("стационарная орбита", Value(byLabel, "Stationary orbit"), "2,863 km");
            Same("спутники по удалению", Value(byLabel, "Moons"), "Mun, Minmus");
            // Низкая орбита и взлёт - как в справке о теле у списка аппаратов:
            // 70 км атмосферы + 10 км, взлёт 3400 по карте Δv без «~».
            Same("низкая орбита", Value(byLabel, "Low orbit"), "80 km");
            Same("взлёт по карте Δv", Value(byLabel, "Ascent to low orbit"), "3,400 m/s");
            Same("посадка атмосферой", Value(byLabel, "Landing from low orbit"), "atmosphere and parachutes");
            Same("биомы - число и список", Value(byLabel, "Biomes"), "2: Ice Caps, Water");
            Same("наука", Value(byLabel, "Science, landed"), "×0.3");

            var jool = new BodyProfile
            {
                Id = "Jool", Name = "Jool", Kind = BodyKind.Planet, ParentId = "Sun", ParentName = "Sun",
                Radius = 6000000.0, GravParameter = 2.82528e14, Atmosphere = true, AtmosphereDepth = 200000.0,
                SeaLevelPressure = 5066.25, HasSurface = false,
            };
            List<Fact> joolFacts = FactSheet.Build(jool, AtlasLang.English, GameCalendar.Kerbin);
            bool noSurface = joolFacts.Exists(f => f.Label == "Ascent to low orbit" && f.Value == "no solid surface");
            True("у газового гиганта «поверхности нет»", noSurface);
            True("у газового гиганта нет строки посадки", !joolFacts.Exists(f => f.Label == "Landing from low orbit"));
        }

        private static void CheckArticles()
        {
            Console.WriteLine("Статьи:");
            // 17 стоковых тел и 15 тел Outer Planets Mod - все 32 из выгрузки игры автора.
            Same("статей", BodyArticles.Count, 32);

            string[] ids =
            {
                "sun", "moho", "eve", "gilly", "kerbin", "mun", "minmus", "duna", "ike", "dres",
                "jool", "laythe", "vall", "tylo", "bop", "pol", "eeloo",
                "sarnus", "hale", "ovok", "slate", "tekto", "urlum", "polta", "priax", "wal", "tal",
                "neidon", "thatmo", "nissee", "plock", "karen",
            };
            var missing = new List<string>();
            var thin = new List<string>();
            var untranslated = new List<string>();
            var reshaped = new List<string>();
            var glyphs = new List<string>();
            foreach (string id in ids)
            {
                BodyArticle article = BodyArticles.Find(id);
                if (article == null)
                {
                    missing.Add(id);
                    continue;
                }

                // Хотя бы два абзаца: что это за тело и чем оно важно для полёта.
                int paragraphs = BodyArticle.Paragraphs(article.Text(AtlasLang.English)).Length;
                if (paragraphs < 2)
                {
                    thin.Add(id);
                }

                foreach (AtlasLang lang in Enum.GetValues(typeof(AtlasLang)))
                {
                    string text;
                    if (!article.Texts.TryGetValue(lang, out text) || string.IsNullOrEmpty(text))
                    {
                        untranslated.Add(lang + ":" + id);
                        continue;
                    }

                    // Перевод - тот же текст: абзац в абзац. Склеенный или
                    // разорванный абзац - признак пропущенного или лишнего куска.
                    if (BodyArticle.Paragraphs(text).Length != paragraphs)
                    {
                        reshaped.Add(lang + ":" + id);
                    }

                    string bad = OddGlyph(text);
                    if (bad != null)
                    {
                        glyphs.Add(lang + ":" + id + " (" + bad + ")");
                    }
                }
            }
            Same("у каждого тела выгрузки есть статья", string.Join(", ", missing.ToArray()), string.Empty);
            Same("в каждой статье по два абзаца и больше", string.Join(", ", thin.ToArray()), string.Empty);
            Same("каждая статья есть на всех десяти языках", string.Join(", ", untranslated.ToArray()), string.Empty);
            Same("в переводах столько же абзацев, сколько в английском", string.Join(", ", reshaped.ToArray()),
                string.Empty);
            Same("у каждого текста перевода есть тело", string.Join(", ", BodyArticles.Orphans.ToArray()), string.Empty);
            Same("в статьях нет знаков, которых может не быть в шрифте игры",
                string.Join(", ", glyphs.ToArray()), string.Empty);

            True("поиск без учёта регистра: Sun", BodyArticles.Find("Sun") != null);
            True("тела чужого пака статьи нет", BodyArticles.Find("Gael") == null);

            BodyArticle kerbin = BodyArticles.Find("kerbin");
            Same("стоковый Кербин - без пометки",
                BodyArticles.Difference(kerbin, Body("Kerbin", 600000.0, "Sun"), AtlasLang.English), null);
            // Переразмеренный паком Кербин: радиус вне 1% - текст уже не о нём.
            True("Кербин в 2,5 раза больше - пометка",
                BodyArticles.Difference(kerbin, Body("Kerbin", 1500000.0, "Sun"), AtlasLang.English) != null);
            True("радиус в пределах 1% - без пометки",
                BodyArticles.Difference(kerbin, Body("Kerbin", 604000.0, "Sun"), AtlasLang.English) == null);

            BodyArticle eeloo = BodyArticles.Find("eeloo");
            Same("Илу у звезды - без пометки",
                BodyArticles.Difference(eeloo, Body("Eeloo", 210000.0, "Sun"), AtlasLang.English), null);
            Same("Илу у Сарнуса (OPM) - тоже без пометки: статья о нём",
                BodyArticles.Difference(eeloo, Body("Eeloo", 210000.0, "Sarnus"), AtlasLang.English), null);

            BodyArticle mun = BodyArticles.Find("mun");
            True("Муна у Дюны - пометка",
                BodyArticles.Difference(mun, Body("Mun", 200000.0, "Duna"), AtlasLang.English) != null);
        }

        private static void CheckVisited()
        {
            Console.WriteLine("Отметки «Посещено»:");

            // С 2026-11-01 отметок три - по значку: космонавт, ровер, зонд.
            var visited = new VisitedBodies();
            True("в новой игре не посещено ничего", visited.Count == 0 && !visited.Contains("Kerbin", Visit.Crew));
            Same("значки по порядку: космонавт, ровер, зонд",
                string.Join(",", Array.ConvertAll(VisitedBodies.Kinds, k => k.ToString())), "Crew,Rover,Probe");
            True("клик по значку ровера отмечает тело", visited.Toggle("Duna", Visit.Rover));
            True("  - тело посещено ровером", visited.Contains("Duna", Visit.Rover));
            True("  - но не экипажем и не зондом",
                !visited.Contains("Duna", Visit.Crew) && !visited.Contains("Duna", Visit.Probe));
            Same("  - посещённое тело одно", visited.Count, 1);
            True("зонд у того же тела - своя отметка", visited.Toggle("Duna", Visit.Probe));
            Same("  - тело по-прежнему одно", visited.Count, 1);
            True("повторный клик по значку ровера снимает только его", !visited.Toggle("Duna", Visit.Rover));
            True("  - зонд остался, и тело всё ещё посещено",
                visited.Contains("Duna", Visit.Probe) && !visited.Contains("Duna", Visit.Rover)
                && visited.Count == 1);
            True("сняли и зонд - тело больше не посещено",
                !visited.Toggle("Duna", Visit.Probe) && visited.Count == 0);
            True("тело без имени не отмечается",
                !visited.Toggle(null, Visit.Crew) && !visited.Toggle(string.Empty, Visit.Crew) && visited.Count == 0);
            // Внутренние имена игра сравнивает как есть: «mun» - не Муна.
            True("имя - с учётом регистра, как у игры",
                visited.Toggle("Mun", Visit.Crew) && !visited.Contains("mun", Visit.Crew));

            // Как в сохранении: visitedCrew = <имя тела>; одна строка поправлена
            // руками, одна повторена, Sarnus - из Outer Planets Mod. Ева
            // отмечена экипажем до загрузки, Дюна - ровером.
            visited.Toggle("Eve", Visit.Crew);
            visited.Toggle("Duna", Visit.Rover);
            visited.Load(Visit.Crew, new[] { "Mun", " Kerbin ", "", null, "Mun", "Sarnus" });
            Same("при загрузке пустые строки и повторы пропускаются", visited.Save(Visit.Crew).Count, 3);
            True("  - пробелы по краям срезаются", visited.Contains("Kerbin", Visit.Crew));
            True("  - загрузка заменяет прежние отметки своего вида", !visited.Contains("Eve", Visit.Crew));
            True("  - а других видов не трогает", visited.Contains("Duna", Visit.Rover));
            Same("сохраняются по алфавиту: файл не меняется без нужды",
                string.Join(",", visited.Save(Visit.Crew).ToArray()), "Kerbin,Mun,Sarnus");
            Same("посещённых тел - по всем видам", visited.Count, 4);

            // Пак сняли, и тела Sarnus в игре нет: отметка остаётся в
            // сохранении - вернётся пак, вернётся и она. Вычистки по живому
            // списку, как у аппаратов, у тел нет.
            var reloaded = new VisitedBodies();
            foreach (Visit kind in VisitedBodies.Kinds)
            {
                reloaded.Load(kind, visited.Save(kind));
            }
            True("сохранённое загружается как было - и тело пака тоже",
                reloaded.Count == 4 && reloaded.Contains("Sarnus", Visit.Crew) && reloaded.Contains("Duna", Visit.Rover)
                && !reloaded.Contains("Duna", Visit.Crew));

            foreach (Visit kind in VisitedBodies.Kinds)
            {
                reloaded.Load(kind, null);
            }
            Same("модуль без узла в сохранении - не посещено ничего", reloaded.Count, 0);

            // Значки, неприменимые к телу (2026-11-02): ровер - только где есть
            // твёрдая поверхность, экипаж - не к светилу, зонд - везде.
            True("у планеты с поверхностью - все три значка",
                VisitedBodies.Applies(Visit.Crew, false, true) && VisitedBodies.Applies(Visit.Rover, false, true)
                && VisitedBodies.Applies(Visit.Probe, false, true));
            True("у газового гиганта - без ровера",
                VisitedBodies.Applies(Visit.Crew, false, false) && !VisitedBodies.Applies(Visit.Rover, false, false)
                && VisitedBodies.Applies(Visit.Probe, false, false));
            True("у светила - только зонд",
                !VisitedBodies.Applies(Visit.Crew, true, false) && !VisitedBodies.Applies(Visit.Rover, true, false)
                && VisitedBodies.Applies(Visit.Probe, true, false));
        }

        private static BodyProfile Body(string id, double radius, string parent)
        {
            return new BodyProfile { Id = id, Name = id, Radius = radius, ParentId = parent, ParentName = parent };
        }

        /// <summary>
        /// Знак, которого может не оказаться в шрифте игры. Допустимы те, что
        /// уже показывают окна Kerb Path Finder на его десяти языках: Latin-1 и
        /// Latin Extended-A (польский), кириллица, тире, кавычки «» “” „, Δ,
        /// японская и китайская письменность с их знаками препинания и
        /// полноширинными скобками.
        /// </summary>
        private static string OddGlyph(string text)
        {
            foreach (char c in text)
            {
                bool latin = c < 0x180;
                bool cyrillic = c >= 0x400 && c <= 0x4FF;
                bool cjk = (c >= 0x3000 && c <= 0x30FF) || (c >= 0x4E00 && c <= 0x9FFF) || (c >= 0xFF00 && c <= 0xFFEF);
                if (!latin && !cyrillic && !cjk && "-–«»“”„Δ".IndexOf(c) < 0)
                {
                    return "U+" + ((int)c).ToString("X4");
                }
            }
            return null;
        }

        private static string Value(Dictionary<string, string> facts, string label)
        {
            string value;
            return facts.TryGetValue(label, out value) ? value : "(нет строки)";
        }

        private static void Same<T>(string title, T actual, T expected)
        {
            Report(title, EqualityComparer<T>.Default.Equals(actual, expected),
                string.Format("«{0}», ожидалось «{1}»", actual, expected));
        }

        private static void True(string title, bool condition)
        {
            Report(title, condition, "условие не выполнено");
        }

        private static void Report(string title, bool ok, string detail)
        {
            if (ok)
            {
                _passed++;
                Console.WriteLine("  ✓ " + title);
            }
            else
            {
                _failed++;
                Console.WriteLine("  ✗ " + title + ": " + detail);
            }
        }
    }
}
