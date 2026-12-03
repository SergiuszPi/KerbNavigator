using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Atlas
{
    /// <summary>
    /// Статья о теле: текст на языках окна и приметы тела, о котором он
    /// написан, - радиус и родитель. По приметам видно, то ли это тело в
    /// игре игрока: планетный пак может оставить имя, но сменить размер или
    /// орбиту, и тогда текст описывает уже не его.
    /// </summary>
    public sealed class BodyArticle
    {
        /// <summary>Внутреннее имя тела в нижнем регистре: kerbin, mun, sun.</summary>
        public string Id;

        /// <summary>Радиус описанного тела, м.</summary>
        public double Radius;

        /// <summary>
        /// Вокруг кого оно обращается - внутренние имена в нижнем регистре.
        /// Пусто - у светила. Несколько - когда статья написана про все
        /// известные справочнику положения тела, как у Илу: у стоковой игры он
        /// обращается вокруг звезды, с Outer Planets Mod - вокруг Сарнуса.
        /// </summary>
        public string[] Parents = new string[0];

        /// <summary>Текст по языкам; абзацы разделены пустой строкой.</summary>
        public readonly Dictionary<AtlasLang, string> Texts = new Dictionary<AtlasLang, string>();

        /// <summary>Текст на языке окна, а нет перевода - английский: понятный текст лучше пустого места.</summary>
        public string Text(AtlasLang lang)
        {
            string text;
            if (Texts.TryGetValue(lang, out text) && !string.IsNullOrEmpty(text))
            {
                return text;
            }
            return Texts.TryGetValue(AtlasLang.English, out text) ? text : string.Empty;
        }

        public static string[] Paragraphs(string text)
        {
            return string.IsNullOrEmpty(text)
                ? new string[0]
                : text.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
        }
    }

    /// <summary>
    /// Статьи справочника: тела стоковой игры и Outer Planets Mod - того
    /// пака, что стоит у автора. Тела других паков статьи не получают:
    /// справочник покажет их параметры из игры и описание самой игры.
    /// <para>
    /// Тексты написаны заново: пересказ, а не копия.
    /// Чисел в них мало намеренно: радиус, тяжесть, орбиту окно
    /// показывает первым абзацем прямо из игры, а в тексте остаются те,
    /// которых игра не знает, - высшая точка, цена перелёта.
    /// </para>
    /// <para>
    /// Приметы тел - здесь, тексты - по файлу на язык (<c>Articles/</c>):
    /// исходные английский и русский, остальные восемь - переводы с них.
    /// Названия тел в переводах латиницей, как их пишет сообщество на всех
    /// языках, кроме русского; в русском - как в русской игре.
    /// </para>
    /// </summary>
    public static partial class BodyArticles
    {
        /// <summary>Допуск на радиус при сверке с описанным телом: 1%, как у карты Δv в <c>BodyCards</c>.</summary>
        private const double RadiusTolerance = 0.01;

        private static Dictionary<string, BodyArticle> _byId;

        /// <summary>
        /// Приметы описанных тел. Радиусы стоковых - из игры без паков, тел
        /// Outer Planets Mod - из выгрузки тел самой игры с OPM 2.2
        /// (KerbPathFinder, bodies-truth.json), а не из чужих описаний: они
        /// местами расходятся с конфигами мода.
        /// </summary>
        private static IEnumerable<BodyArticle> Bodies()
        {
            yield return Meta("sun", 261600000, null);
            yield return Meta("moho", 250000, "sun");
            yield return Meta("eve", 700000, "sun");
            yield return Meta("gilly", 13000, "eve");
            yield return Meta("kerbin", 600000, "sun");
            yield return Meta("mun", 200000, "kerbin");
            yield return Meta("minmus", 60000, "kerbin");
            yield return Meta("duna", 320000, "sun");
            yield return Meta("ike", 130000, "duna");
            yield return Meta("dres", 138000, "sun");
            yield return Meta("jool", 6000000, "sun");
            yield return Meta("laythe", 500000, "jool");
            yield return Meta("vall", 300000, "jool");
            yield return Meta("tylo", 600000, "jool");
            yield return Meta("bop", 65000, "jool");
            yield return Meta("pol", 44000, "jool");
            yield return Meta("eeloo", 210000, "sun,sarnus");

            yield return Meta("sarnus", 5300000, "sun");
            yield return Meta("hale", 6000, "sarnus");
            yield return Meta("ovok", 26000, "sarnus");
            yield return Meta("slate", 540000, "sarnus");
            yield return Meta("tekto", 280000, "sarnus");
            yield return Meta("urlum", 2177000, "sun");
            yield return Meta("polta", 220000, "urlum");
            yield return Meta("priax", 74000, "urlum");
            yield return Meta("wal", 370000, "urlum");
            yield return Meta("tal", 22000, "wal");
            yield return Meta("neidon", 2145000, "sun");
            yield return Meta("thatmo", 286000, "neidon");
            yield return Meta("nissee", 30000, "neidon");
            yield return Meta("plock", 189000, "sun");
            yield return Meta("karen", 85050, "plock");
        }

        /// <summary>Тексты по языкам: внутреннее имя тела → статья.</summary>
        private static IEnumerable<KeyValuePair<AtlasLang, Dictionary<string, string>>> Translations()
        {
            yield return Language(AtlasLang.English, EnglishTexts());
            yield return Language(AtlasLang.Russian, RussianTexts());
            yield return Language(AtlasLang.Polish, PolishTexts());
            yield return Language(AtlasLang.German, GermanTexts());
            yield return Language(AtlasLang.French, FrenchTexts());
            yield return Language(AtlasLang.Spanish, SpanishTexts());
            yield return Language(AtlasLang.Italian, ItalianTexts());
            yield return Language(AtlasLang.Portuguese, PortugueseTexts());
            yield return Language(AtlasLang.Japanese, JapaneseTexts());
            yield return Language(AtlasLang.Chinese, ChineseTexts());
        }

        public static BodyArticle Find(string bodyId)
        {
            if (string.IsNullOrEmpty(bodyId))
            {
                return null;
            }

            BodyArticle found;
            return All.TryGetValue(bodyId.ToLowerInvariant(), out found) ? found : null;
        }

        /// <summary>Сколько статей знает справочник - для проверок.</summary>
        public static int Count
        {
            get { return All.Count; }
        }

        /// <summary>Все статьи - для проверок: у каждой ли тела есть каждый язык.</summary>
        public static IEnumerable<BodyArticle> Articles
        {
            get { return All.Values; }
        }

        /// <summary>
        /// Тексты, которым не нашлось тела, - опечатка в имени тела в файле
        /// перевода. Окно их не покажет; проверки требуют, чтобы их не было.
        /// </summary>
        public static List<string> Orphans
        {
            get
            {
                var result = new List<string>();
                foreach (KeyValuePair<AtlasLang, Dictionary<string, string>> language in Translations())
                {
                    foreach (string id in language.Value.Keys)
                    {
                        if (!All.ContainsKey(id))
                        {
                            result.Add(language.Key + ":" + id);
                        }
                    }
                }
                return result;
            }
        }

        private static Dictionary<string, BodyArticle> All
        {
            get
            {
                if (_byId == null)
                {
                    var all = new Dictionary<string, BodyArticle>();
                    foreach (BodyArticle article in Bodies())
                    {
                        all[article.Id] = article;
                    }

                    foreach (KeyValuePair<AtlasLang, Dictionary<string, string>> language in Translations())
                    {
                        foreach (KeyValuePair<string, string> text in language.Value)
                        {
                            BodyArticle article;
                            if (all.TryGetValue(text.Key, out article))
                            {
                                article.Texts[language.Key] = text.Value;
                            }
                        }
                    }
                    _byId = all;
                }
                return _byId;
            }
        }

        /// <summary>
        /// Чем тело в игре отличается от описанного: строка для пометки под
        /// статьёй или <c>null</c>, если это то же тело. Радиус - в пределах 1%,
        /// родитель - один из известных статье.
        /// </summary>
        public static string Difference(BodyArticle article, BodyProfile body, AtlasLang lang)
        {
            if (article == null || body == null)
            {
                return null;
            }

            var reasons = new List<string>();
            if (article.Radius > 0.0 && Math.Abs(body.Radius - article.Radius) / article.Radius > RadiusTolerance)
            {
                reasons.Add(string.Format(AtlasText.T(lang, "changedRadius"),
                    FactSheet.Km(lang, body.Radius), FactSheet.Km(lang, article.Radius)));
            }

            string parent = body.ParentId != null ? body.ParentId.ToLowerInvariant() : null;
            bool parentKnown = parent == null
                ? article.Parents.Length == 0
                : Array.IndexOf(article.Parents, parent) >= 0;
            if (!parentKnown)
            {
                reasons.Add(string.Format(AtlasText.T(lang, "changedParent"), body.ParentName ?? body.ParentId));
            }

            return reasons.Count == 0
                ? null
                : string.Format(AtlasText.T(lang, "changed"), string.Join("; ", reasons.ToArray()));
        }

        private static BodyArticle Meta(string id, double radius, string parents)
        {
            return new BodyArticle
            {
                Id = id,
                Radius = radius,
                Parents = parents == null ? new string[0] : parents.Split(','),
            };
        }

        private static KeyValuePair<AtlasLang, Dictionary<string, string>> Language(
            AtlasLang lang, Dictionary<string, string> texts)
        {
            return new KeyValuePair<AtlasLang, Dictionary<string, string>>(lang, texts);
        }
    }
}
