using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace KerbNavigator.Domain.Ai
{
    /// <summary>
    /// Разбор JSON ответа сервиса и строка для запроса (2026-12-10). Своего хватает: нужен один путь в ответе, а
    /// сторонних библиотек в игре нет. Объект - <see cref="Dictionary{TKey,TValue}"/>, массив -
    /// <see cref="List{T}"/>, число - <see cref="double"/>.
    /// </summary>
    internal static class AiJson
    {
        /// <summary>Глубже сервисы не отвечают, а без предела чужой ответ мог бы переполнить стек.</summary>
        private const int MaxDepth = 64;

        public static string Quote(string text)
        {
            var result = new StringBuilder("\"");
            foreach (char c in text ?? "")
            {
                switch (c)
                {
                    case '"': result.Append("\\\""); break;
                    case '\\': result.Append("\\\\"); break;
                    case '\n': result.Append("\\n"); break;
                    case '\r': result.Append("\\r"); break;
                    case '\t': result.Append("\\t"); break;
                    default:
                        if (c < ' ')
                        {
                            result.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            result.Append(c);
                        }
                        break;
                }
            }
            return result.Append('"').ToString();
        }

        /// <summary><c>false</c> - это не JSON: страница ошибки, обрыв на середине.</summary>
        public static bool TryParse(string text, out object value)
        {
            value = null;
            if (text == null)
            {
                return false;
            }
            int at = 0;
            if (!Value(text, ref at, 0, out value))
            {
                return false;
            }
            Space(text, ref at);
            return at == text.Length;
        }

        /// <summary>Поле объекта; <c>null</c> - не объект или поля нет.</summary>
        public static object Get(object node, string name)
        {
            var map = node as Dictionary<string, object>;
            object found;
            return map != null && map.TryGetValue(name, out found) ? found : null;
        }

        private static void Space(string s, ref int at)
        {
            while (at < s.Length && (char.IsWhiteSpace(s[at]) || s[at] == '\uFEFF'))
            {
                at++;
            }
        }

        private static bool Value(string s, ref int at, int depth, out object value)
        {
            value = null;
            Space(s, ref at);
            if (at >= s.Length || depth > MaxDepth)
            {
                return false;
            }

            char c = s[at];
            if (c == '"')
            {
                string text;
                if (!Text(s, ref at, out text))
                {
                    return false;
                }
                value = text;
                return true;
            }
            if (c == '{')
            {
                var map = new Dictionary<string, object>();
                value = map;
                at++;
                Space(s, ref at);
                if (at < s.Length && s[at] == '}')
                {
                    at++;
                    return true;
                }
                while (true)
                {
                    string name;
                    object item;
                    Space(s, ref at);
                    if (!Text(s, ref at, out name))
                    {
                        return false;
                    }
                    Space(s, ref at);
                    if (at >= s.Length || s[at++] != ':' || !Value(s, ref at, depth + 1, out item))
                    {
                        return false;
                    }
                    map[name] = item;
                    Space(s, ref at);
                    if (at >= s.Length)
                    {
                        return false;
                    }
                    char next = s[at++];
                    if (next == '}')
                    {
                        return true;
                    }
                    if (next != ',')
                    {
                        return false;
                    }
                }
            }
            if (c == '[')
            {
                var list = new List<object>();
                value = list;
                at++;
                Space(s, ref at);
                if (at < s.Length && s[at] == ']')
                {
                    at++;
                    return true;
                }
                while (true)
                {
                    object item;
                    if (!Value(s, ref at, depth + 1, out item))
                    {
                        return false;
                    }
                    list.Add(item);
                    Space(s, ref at);
                    if (at >= s.Length)
                    {
                        return false;
                    }
                    char next = s[at++];
                    if (next == ']')
                    {
                        return true;
                    }
                    if (next != ',')
                    {
                        return false;
                    }
                }
            }

            int start = at;
            while (at < s.Length && s[at] != ',' && s[at] != '}' && s[at] != ']' && !char.IsWhiteSpace(s[at]))
            {
                at++;
            }
            string word = s.Substring(start, at - start);
            if (word == "null")
            {
                return true;
            }
            if (word == "true" || word == "false")
            {
                value = word == "true";
                return true;
            }
            double number;
            if (!double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
            {
                return false;
            }
            value = number;
            return true;
        }

        private static bool Text(string s, ref int at, out string value)
        {
            value = null;
            if (at >= s.Length || s[at] != '"')
            {
                return false;
            }
            var result = new StringBuilder();
            for (at++; at < s.Length; at++)
            {
                char c = s[at];
                if (c == '"')
                {
                    at++;
                    value = result.ToString();
                    return true;
                }
                if (c != '\\')
                {
                    result.Append(c);
                    continue;
                }
                if (++at >= s.Length)
                {
                    return false;
                }
                switch (s[at])
                {
                    case 'n': result.Append('\n'); break;
                    case 'r': result.Append('\r'); break;
                    case 't': result.Append('\t'); break;
                    case 'b': result.Append('\b'); break;
                    case 'f': result.Append('\f'); break;
                    case 'u':
                        int code;
                        if (at + 4 >= s.Length || !int.TryParse(s.Substring(at + 1, 4), NumberStyles.HexNumber,
                                CultureInfo.InvariantCulture, out code))
                        {
                            return false;
                        }
                        result.Append((char)code);
                        at += 4;
                        break;
                    default: result.Append(s[at]); break;
                }
            }
            return false;
        }
    }
}
