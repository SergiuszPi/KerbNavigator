using System;
using System.Collections.Generic;
using System.Text;

namespace KerbNavigator.Domain.Ai
{
    /// <summary>Чем кончился запрос.</summary>
    public enum AiOutcome
    {
        Answer,
        /// <summary>Ограничение длины кончилось раньше, чем появился хоть какой-то ответ.</summary>
        TooLong,
        BadKey,
        Limit,
        NotFound,
        Rejected,
        Server,
        Redirect,
        Network,
        Timeout,
        Unreadable,
        Other,
    }

    public sealed class AiReply
    {
        public AiOutcome Outcome;
        public long Status;
        /// <summary>Сам ответ; только у <see cref="AiOutcome.Answer"/>.</summary>
        public string Text;
        /// <summary>Что сказал сервис или сеть об ошибке, своими словами.</summary>
        public string Detail;
        /// <summary>Ответ оборван ограничением длины.</summary>
        public bool Cut;
    }

    /// <summary>
    /// Запрос к сервису игрока и разбор ответа (2026-12-10) в виде OpenAI chat completions: его понимают почти все.
    /// Здесь только строки - сеть в плагине. Адреса и модели по умолчанию нет: сервис выбирает игрок.
    /// </summary>
    public static class AiService
    {
        /// <summary>Потолок длины ответа в токенах - чтобы один вопрос не стоил игроку неожиданно много.</summary>
        public const int MaxTokens = 4000;

        private const string Path = "/chat/completions";
        private const int DetailLimit = 300;

        /// <summary>
        /// Куда отправлять: игрок пишет адрес сервиса, с «/v1» или полный. <c>null</c> - не годится. Только https:
        /// по http ключ шёл бы открытым текстом. Имя и пароль в адресе не нужны и сбивают, куда он уйдёт.
        /// </summary>
        public static string Endpoint(string address)
        {
            Uri uri;
            if (!Uri.TryCreate((address ?? "").Trim(), UriKind.Absolute, out uri) || uri.Scheme != Uri.UriSchemeHttps
                || uri.Host.Length == 0 || uri.UserInfo.Length > 0)
            {
                return null;
            }

            string path = uri.AbsolutePath.TrimEnd('/');
            if (!path.EndsWith(Path, StringComparison.OrdinalIgnoreCase))
            {
                path += (path.Length == 0 ? "/v1" : "") + Path;
            }
            return uri.GetLeftPart(UriPartial.Authority) + path + uri.Query;
        }

        /// <param name="completionTokens">Новое имя потолка длины: см. <see cref="WantsCompletionTokens"/>.</param>
        public static string Body(string model, string prompt, bool completionTokens)
        {
            return "{\"model\":" + AiJson.Quote(model) + ",\"messages\":[{\"role\":\"user\",\"content\":"
                   + AiJson.Quote(prompt) + "}],\"" + (completionTokens ? "max_completion_tokens" : "max_tokens")
                   + "\":" + MaxTokens + "}";
        }

        /// <summary>Часть моделей не принимает «max_tokens» и называет в ошибке новое имя - тогда запрос повторяется с ним.</summary>
        public static bool WantsCompletionTokens(AiReply reply)
        {
            return reply.Status == 400 && reply.Detail != null && reply.Detail.Contains("max_completion_tokens");
        }

        /// <param name="status">Код HTTP; 0 - ответа не было.</param>
        /// <param name="networkError">Что сказала сеть, если ответа не было.</param>
        public static AiReply Read(long status, string body, string networkError)
        {
            var reply = new AiReply { Status = status };
            string error = (networkError ?? "").ToLowerInvariant();
            if ((status >= 300 && status < 400) || error.Contains("redirect"))
            {
                reply.Outcome = AiOutcome.Redirect;
                return reply;
            }
            if (status == 0)
            {
                reply.Outcome = error.Contains("timeout") || error.Contains("timed out")
                    ? AiOutcome.Timeout
                    : AiOutcome.Network;
                reply.Detail = Short(networkError);
                return reply;
            }

            object root;
            bool parsed = AiJson.TryParse(body, out root);
            if (status >= 200 && status < 300)
            {
                ReadAnswer(reply, parsed ? root : null);
                return reply;
            }

            reply.Outcome = status == 401 || status == 403 ? AiOutcome.BadKey
                : status == 402 || status == 429 ? AiOutcome.Limit
                : status == 404 ? AiOutcome.NotFound
                : status == 400 || status == 422 ? AiOutcome.Rejected
                : status >= 500 ? AiOutcome.Server
                : AiOutcome.Other;
            reply.Detail = Short(parsed ? ErrorText(root) : null);
            return reply;
        }

        private static void ReadAnswer(AiReply reply, object root)
        {
            var choices = AiJson.Get(root, "choices") as List<object>;
            object choice = choices != null && choices.Count > 0 ? choices[0] : null;
            object content = AiJson.Get(AiJson.Get(choice, "message"), "content");

            // Строка или список кусков с полем text - бывает и так.
            string text = content as string;
            var parts = content as List<object>;
            if (parts != null)
            {
                var joined = new StringBuilder();
                foreach (object part in parts)
                {
                    joined.Append(AiJson.Get(part, "text") as string);
                }
                text = joined.ToString();
            }

            reply.Cut = AiJson.Get(choice, "finish_reason") as string == "length";
            text = (text ?? "").Replace("\r", "").Trim();
            if (text.Length > 0)
            {
                reply.Outcome = AiOutcome.Answer;
                reply.Text = text;
                return;
            }
            reply.Outcome = reply.Cut ? AiOutcome.TooLong : AiOutcome.Unreadable;
        }

        private static string ErrorText(object root)
        {
            // Ошибка бывает объектом с message, строкой или полем message / detail на верху.
            object error = AiJson.Get(root, "error");
            return AiJson.Get(error, "message") as string ?? error as string
                   ?? AiJson.Get(root, "message") as string ?? AiJson.Get(root, "detail") as string;
        }

        private static string Short(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }
            text = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
            return text.Length <= DetailLimit ? text : text.Substring(0, DetailLimit) + "...";
        }

        /// <summary>Сервис может повторить ключ в тексте ошибки - на экран он не должен попасть.</summary>
        public static string Hide(string text, string key)
        {
            return string.IsNullOrEmpty(text) || string.IsNullOrEmpty(key) ? text : text.Replace(key, "***");
        }

        /// <summary>
        /// Ответ кусками: одна надпись IMGUI рисует не больше 16 тысяч знаков. Режется по строкам, длинная строка -
        /// по пробелам.
        /// </summary>
        public static List<string> Chunks(string text, int limit)
        {
            var chunks = new List<string>();
            int from = 0;
            while (text != null && from < text.Length)
            {
                if (text.Length - from <= limit)
                {
                    chunks.Add(text.Substring(from));
                    break;
                }
                int cut = text.LastIndexOf('\n', from + limit, limit);
                if (cut <= from)
                {
                    cut = text.LastIndexOf(' ', from + limit, limit);
                }
                bool atBreak = cut > from;
                if (!atBreak)
                {
                    cut = from + limit;
                }
                chunks.Add(text.Substring(from, cut - from));
                from = atBreak ? cut + 1 : cut;
            }
            return chunks;
        }
    }
}
