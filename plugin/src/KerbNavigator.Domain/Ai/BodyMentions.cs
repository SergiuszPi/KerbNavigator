using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KerbNavigator.Domain.Ai
{
    /// <summary>Тело и названия, под которыми его могут назвать в вопросе.</summary>
    public sealed class BodyName
    {
        /// <summary>Внутреннее имя тела в игре: Mun, Kerbin.</summary>
        public string Id;
        public readonly List<string> Names = new List<string>();
    }

    /// <summary>
    /// Какие тела названы в вопросе к ИИ (2026-12-10, просьба автора вместо выпадающего списка: выбранное тело забывали
    /// поменять, и ИИ отвечал, что данных о Муне нет). Слово сравнивается с названием целиком плюс окончание: поиск
    /// подстрокой нашёл бы «Еву» в слове «евро».
    /// </summary>
    public static class BodyMentions
    {
        /// <summary>
        /// Обычные названия тел игры сверх внутреннего и переведённого игрой: по-русски и то, как говорят о нашей Луне
        /// и Солнце - игроки так называют Муну и Кербол.
        /// </summary>
        private static readonly Dictionary<string, string[]> Aliases = new Dictionary<string, string[]>
        {
            { "Sun", new[] { "Kerbol", "Кербол", "Солнце", "Sun", "太阳", "太陽" } },
            { "Moho", new[] { "Мохо" } },
            { "Eve", new[] { "Ева" } },
            { "Gilly", new[] { "Джилли", "Гилли" } },
            { "Kerbin", new[] { "Кербин" } },
            { "Mun", new[] { "Муна", "Луна", "Moon", "Mond", "Lune", "Luna", "Lua", "Księżyc", "月球" } },
            { "Minmus", new[] { "Минмус" } },
            { "Duna", new[] { "Дюна" } },
            { "Ike", new[] { "Айк" } },
            { "Dres", new[] { "Дрес" } },
            { "Jool", new[] { "Джул" } },
            { "Laythe", new[] { "Лейт" } },
            { "Vall", new[] { "Вол", "Валл" } },
            { "Tylo", new[] { "Тайло" } },
            { "Bop", new[] { "Боп" } },
            { "Pol", new[] { "Пол" } },
            { "Eeloo", new[] { "Иилу", "Элу" } },
        };

        /// <summary>
        /// Тело, выбранное кнопкой в статье Атласа, встаёт первым, за ним названные в вопросе (2026-12-22, просьба
        /// автора: спросил про топливо на перелёт, цель до ИИ не дошла). Без повторов.
        /// </summary>
        /// <param name="chosen"><c>null</c> - кнопкой ничего не выбрано.</param>
        public static List<string> WithChosen(string chosen, List<string> named)
        {
            if (string.IsNullOrEmpty(chosen))
            {
                return named;
            }
            var list = new List<string> { chosen };
            list.AddRange(named.Where(id => id != chosen));
            return list;
        }

        /// <returns>Id названных тел в порядке первого упоминания, без повторов.</returns>
        public static List<string> Find(string question, IEnumerable<BodyName> bodies)
        {
            string text = Normal(question ?? "");
            var words = new List<KeyValuePair<int, string>>();
            var word = new StringBuilder();
            for (int i = 0; i <= text.Length; i++)
            {
                if (i < text.Length && char.IsLetter(text[i]))
                {
                    word.Append(text[i]);
                }
                else if (word.Length > 0)
                {
                    words.Add(new KeyValuePair<int, string>(i - word.Length, word.ToString()));
                    word.Length = 0;
                }
            }

            var found = new List<KeyValuePair<int, string>>();
            foreach (BodyName body in bodies)
            {
                string[] aliases;
                if (!Aliases.TryGetValue(body.Id, out aliases))
                {
                    aliases = new string[0];
                }
                int first = int.MaxValue;
                foreach (string raw in body.Names.Concat(aliases).Concat(new[] { body.Id }))
                {
                    int at = Position(text, words, Normal(raw ?? ""));
                    if (at >= 0 && at < first)
                    {
                        first = at;
                    }
                }
                if (first < int.MaxValue)
                {
                    found.Add(new KeyValuePair<int, string>(first, body.Id));
                }
            }
            return found.OrderBy(f => f.Key).Select(f => f.Value).Distinct().ToList();
        }

        /// <summary>Где в вопросе это название; -1 - нет.</summary>
        private static int Position(string text, List<KeyValuePair<int, string>> words, string name)
        {
            if (name.Length < 2)
            {
                return -1;
            }
            // Иероглифы пишутся без пробелов, а названия из нескольких слов пословно не найти.
            if (name.Any(c => c >= 0x3000 || !char.IsLetter(c)))
            {
                return text.IndexOf(name, StringComparison.Ordinal);
            }
            foreach (KeyValuePair<int, string> word in words)
            {
                if (Matches(word.Value, name))
                {
                    return word.Key;
                }
            }
            return -1;
        }

        private static bool Matches(string word, string name)
        {
            if (word == name)
            {
                return true;
            }
            if (name[0] >= 'а' && name[0] <= 'я')
            {
                char last = name[name.Length - 1];
                if (last == 'а' || last == 'я')
                {
                    // «Дюну», «на Муне», «к Еве»; голая основа («ев») - не название.
                    return Ending(word, name.Substring(0, name.Length - 1), "а я ы и е у ю ой ей ою");
                }
                if (last == 'е')
                {
                    return Ending(word, name.Substring(0, name.Length - 1), "а у ем");
                }
                // «Мохо», «Тайло», «Иилу» не склоняются.
                return "оуи".IndexOf(last) < 0 && Ending(word, name, name.Length > 3 ? "а у ом е ы ов" : "а у ом");
            }

            // Латиница: английское и немецкое множественное и родительный, польские падежи.
            if (Ending(word, name, "s es a u em ie owi"))
            {
                return true;
            }
            return name.Length > 3 && name[name.Length - 1] == 'a'
                   && Ending(word, name.Substring(0, name.Length - 1), "y ie ę ą o i");
        }

        private static bool Ending(string word, string stem, string endings)
        {
            return word.Length > stem.Length && word.StartsWith(stem, StringComparison.Ordinal)
                   && Array.IndexOf(endings.Split(' '), word.Substring(stem.Length)) >= 0;
        }

        private static string Normal(string text)
        {
            return text.ToLowerInvariant().Replace('ё', 'е');
        }
    }
}
