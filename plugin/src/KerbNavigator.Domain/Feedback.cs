using System;
using System.Collections.Generic;
using System.Text;

namespace KerbNavigator.Domain
{
    /// <summary>
    /// Отправка в Google Форму прямо из игры (2026-12-24, просьба автора): отчёт о проблеме и отзыв с оценкой.
    /// Раньше мод только открывал форму в браузере, и игрок уходил из игры. Здесь - то, что проверяется без неё:
    /// адрес приёма, тело запроса и фрагмент журнала.
    /// </summary>
    public static class FeedbackPost
    {
        /// <summary><see cref="Uri.EscapeDataString(string)"/> бросает на строках длиннее 32 766 знаков: режем.</summary>
        private const int EscapeChunk = 16000;

        /// <summary>
        /// Куда слать ответ: у формы это <c>formResponse</c> на месте <c>viewform</c>. Пустая строка, если форма не
        /// задана или адрес не такой: тогда кнопки в окне нет.
        /// </summary>
        public static string Endpoint(string form)
        {
            const string view = "/viewform";
            if (string.IsNullOrEmpty(form))
            {
                return "";
            }
            int query = form.IndexOf('?');
            string path = query >= 0 ? form.Substring(0, query) : form;
            if (!path.StartsWith("https://docs.google.com/forms/", StringComparison.Ordinal)
                || !path.EndsWith(view, StringComparison.Ordinal))
            {
                return "";
            }
            return path.Substring(0, path.Length - view.Length) + "/formResponse";
        }

        /// <summary>Тело <c>application/x-www-form-urlencoded</c>. Поле без номера или без значения не шлётся.</summary>
        public static string Body(IEnumerable<KeyValuePair<string, string>> fields)
        {
            var body = new StringBuilder();
            foreach (KeyValuePair<string, string> field in fields)
            {
                if (string.IsNullOrEmpty(field.Key) || string.IsNullOrEmpty(field.Value))
                {
                    continue;
                }
                if (body.Length > 0)
                {
                    body.Append('&');
                }
                body.Append(field.Key).Append('=');
                Escape(body, field.Value);
            }
            return body.ToString();
        }

        private static void Escape(StringBuilder body, string value)
        {
            for (int from = 0; from < value.Length;)
            {
                int length = Math.Min(EscapeChunk, value.Length - from);
                // Суррогатную пару (эмодзи) разрезать нельзя: половина не кодируется.
                if (from + length < value.Length && char.IsHighSurrogate(value[from + length - 1]))
                {
                    length--;
                }
                body.Append(Uri.EscapeDataString(value.Substring(from, length)));
                from += length;
            }
        }
    }

    /// <summary>
    /// Что из <c>KSP.log</c> приложить к отчёту: строки мода и исключения со стеком. Весь журнал - десятки мегабайт,
    /// а в ячейку таблицы входит 50 000 знаков, поэтому берётся конец.
    /// </summary>
    public static class LogExcerpt
    {
        public const int MaxLength = 30000;

        private const string Tag = "[KerbNavigator]";

        /// <summary>Столько строк стека после своей строки: глубже начинается игра, а не причина.</summary>
        private const int StackLines = 15;

        private const string Hidden = "<user>";

        /// <param name="lines">Строки журнала по порядку.</param>
        /// <param name="userName">Имя пользователя Windows: в путях оно есть, в отчёте ему не место.</param>
        public static string Build(IEnumerable<string> lines, string userName, int maxLength = MaxLength)
        {
            var kept = new List<string>();
            int stack = 0;
            string last = null;
            int repeats = 0;
            foreach (string line in lines)
            {
                if (string.IsNullOrEmpty(line))
                {
                    stack = 0;
                    continue;
                }
                // Строка журнала начинается с «[», строки стека - нет.
                if (line[0] != '[' && stack > 0)
                {
                    stack--;
                    if (repeats == 0)
                    {
                        kept.Add(line);
                    }
                    continue;
                }
                if (line.IndexOf(Tag, StringComparison.Ordinal) < 0 && line.IndexOf("Exception", StringComparison.Ordinal) < 0)
                {
                    stack = 0;
                    continue;
                }

                stack = StackLines;
                string message = WithoutTime(line);
                if (message == last)
                {
                    repeats++;
                    continue;
                }
                Repeats(kept, repeats);
                repeats = 0;
                last = message;
                kept.Add(line);
            }
            Repeats(kept, repeats);

            string text = Anonymize(string.Join("\n", kept.ToArray()), userName);
            if (text.Length <= maxLength)
            {
                return text;
            }
            // Режем по началу строки: обрывок в середине только путает.
            int start = text.Length - maxLength;
            int next = text.IndexOf('\n', start);
            return text.Substring(next >= 0 && next + 1 < text.Length ? next + 1 : start);
        }

        private static void Repeats(List<string> kept, int repeats)
        {
            if (repeats > 0)
            {
                kept.Add("(повторов: " + repeats + ")");
            }
        }

        /// <summary><c>[LOG 12:00:01.123] текст</c> без времени: одна ошибка каждый кадр - одна строка отчёта.</summary>
        private static string WithoutTime(string line)
        {
            int end = line[0] == '[' ? line.IndexOf("] ", StringComparison.Ordinal) : -1;
            return end >= 0 ? line.Substring(end + 2) : line;
        }

        /// <summary>Имя из пути к профилю и само имя пользователя заменяются.</summary>
        public static string Anonymize(string text, string userName)
        {
            foreach (string marker in new[] { "\\Users\\", "/Users/", "/home/" })
            {
                int at = 0;
                while ((at = text.IndexOf(marker, at, StringComparison.OrdinalIgnoreCase)) >= 0)
                {
                    int from = at + marker.Length;
                    int to = from;
                    while (to < text.Length && "\\/\n\r\"".IndexOf(text[to]) < 0)
                    {
                        to++;
                    }
                    text = text.Substring(0, from) + Hidden + text.Substring(to);
                    at = from + Hidden.Length;
                }
            }
            // Короткое имя («pc», «me») вырезало бы куски слов.
            if (!string.IsNullOrEmpty(userName) && userName.Length >= 4)
            {
                int at = 0;
                while ((at = text.IndexOf(userName, at, StringComparison.OrdinalIgnoreCase)) >= 0)
                {
                    text = text.Substring(0, at) + Hidden + text.Substring(at + userName.Length);
                    at += Hidden.Length;
                }
            }
            return text;
        }
    }
}
