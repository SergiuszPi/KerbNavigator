using System.Text;

namespace KerbNavigator.Domain.Ai
{
    /// <summary>
    /// Что игрок ввёл для своего сервиса (2026-12-10). Свой формат «имя=значение», а не ConfigNode игры: тот считает
    /// «//» началом комментария и обрезал бы адрес «https://...». Ключ пишется в файл только с «запомнить».
    /// </summary>
    public sealed class AiSettings
    {
        public string Address = "";
        public string Model = "";
        public string Key = "";
        public bool Remember;
        /// <summary>Игрок прочитал предупреждение и согласен.</summary>
        public bool Agreed;

        public string ToText()
        {
            var text = new StringBuilder();
            Line(text, "address", Address);
            Line(text, "model", Model);
            Line(text, "agreed", Agreed ? "true" : "false");
            Line(text, "remember", Remember ? "true" : "false");
            if (Remember && !string.IsNullOrEmpty(Key))
            {
                Line(text, "key", Key);
            }
            return text.ToString();
        }

        public static AiSettings Parse(string text)
        {
            var settings = new AiSettings();
            foreach (string line in (text ?? "").Split('\n'))
            {
                int at = line.IndexOf('=');
                if (at <= 0)
                {
                    continue;
                }
                string value = line.Substring(at + 1).Trim();
                switch (line.Substring(0, at).Trim())
                {
                    case "address": settings.Address = value; break;
                    case "model": settings.Model = value; break;
                    case "key": settings.Key = value; break;
                    case "remember": settings.Remember = value == "true"; break;
                    case "agreed": settings.Agreed = value == "true"; break;
                }
            }
            if (!settings.Remember)
            {
                settings.Key = "";
            }
            return settings;
        }

        private static void Line(StringBuilder text, string name, string value)
        {
            text.Append(name).Append('=').Append((value ?? "").Replace("\r", "").Replace("\n", "").Trim()).Append('\n');
        }
    }
}
