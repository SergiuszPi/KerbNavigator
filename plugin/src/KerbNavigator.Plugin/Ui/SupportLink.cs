using System;
using System.Collections.Generic;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Ссылка «Поддержать автора» (2026-12-04, по просьбе автора): Buy Me a Coffee. Живёт в двух местах: в меню под
    /// шестерёнкой (<see cref="SettingsMenu"/>, панель) и в конце справки каждой вкладки (<see cref="DrawInHelp"/>); на самих
    /// вкладках и в подвале окна её нет.
    /// <para>
    /// Блок везде один: заголовок, «Спасибо, что пользуетесь Kerb Navigator!» и под ним кнопка. Убрать его нельзя
    /// (2026-12-10, решение автора): до того с 10-го запуска была «Больше не показывать», она оставляла одну
    /// благодарность. Ключ <c>supportHidden</c>, оставшийся в настройках игрока, никто не читает.
    /// </para>
    /// <para>
    /// Клик по кнопке - намерение, браузер открывает <see cref="Update"/> из кадра хозяина окна:
    /// IMGUI вызывает отрисовку по нескольку раз за кадр, и действие прямо в ней сработало бы дважды. Мод сам в сеть
    /// не ходит: <c>Application.OpenURL</c> только открывает страницу в браузере игрока.
    /// </para>
    /// </summary>
    internal static class SupportLink
    {
        public const string Url = "https://buymeacoffee.com/sergiuszpi";

        private const string LaunchesKey = "launches";

        /// <summary>
        /// С какого запуска игры блок виден (2026-12-09, по просьбе автора): новичку просьба о кофе в первый же
        /// день выглядит навязчиво. До этого запуска блока нет ни в меню, ни в справке.
        /// </summary>
        public const int ShowFromLaunch = 5;

        private static bool _openRequested;

        /// <summary>Сколько раз игра запускалась с модом, включая нынешний (файл настроек общий для сохранений).</summary>
        public static int Launches
        {
            get { return LocalSettings.GetInt(LaunchesKey); }
        }

        /// <summary>Блок «Поддержать автора» вообще показывается: хватило запусков.</summary>
        public static bool Visible
        {
            get { return Launches >= ShowFromLaunch; }
        }

        /// <summary>
        /// Раз за запуск игры: аддон стартует в главном меню один раз (<c>KSPAddon(MainMenu, true)</c>), и повторный
        /// вызов из другого места считал бы сцены, а не запуски.
        /// </summary>
        public static void CountLaunch()
        {
            LocalSettings.SetInt(LaunchesKey, Launches + 1);
        }

        public static void RequestOpen()
        {
            _openRequested = true;
        }

        /// <summary>Каждый кадр, из Update хозяина окна.</summary>
        public static void Update()
        {
            if (_openRequested)
            {
                _openRequested = false;
                try
                {
                    Application.OpenURL(Url);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[KerbNavigator] ссылка не открыта: " + e.Message);
                }
            }
        }

        /// <summary>Блок в конце справки и меню: заголовок, благодарность и кнопка.</summary>
        public static void DrawInHelp(WindowStyles styles, float width)
        {
            DrawInHelp(styles.SectionHeader, styles.Paragraph, styles.Button, width);
        }

        /// <summary>
        /// То же со стилями по одному: у Kerb Path Finder свой класс <c>WindowStyles</c> (из прежнего плагина), а
        /// нужны трём стилям общие поля.
        /// </summary>
        public static void DrawInHelp(GUIStyle header, GUIStyle paragraph, GUIStyle button, float width = 0f)
        {
            // Ширина абзаца задана явно, как в разделах справки: текст с переносом без ширины IMGUI раскладывает
            // по самой длинной строке. Справка Kerb Path Finder ширины не знает, там - как в её разделах.
            if (!Visible)
            {
                return;
            }
            GUILayoutOption wide = width > 0f ? GUILayout.Width(width) : GUILayout.ExpandWidth(true);
            GUILayout.Label(T("title"), header, wide);
            GUILayout.Label(T("thanks"), paragraph, wide);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(T("button"), button, GUILayout.ExpandWidth(false)))
            {
                RequestOpen();
            }
            // 2026-12-17, просьба автора: рядом с кофе кнопка оценки. Блок виден с 5-го запуска, окно оценки - тоже с 5-го,
            // но форма открывается и раньше: кнопка только открывает страницу (RatingPrompt.RequestRate), как в настройках.
            if (RatingPrompt.Configured
                && GUILayout.Button(SettingsStrings.T("rateButton"), button, GUILayout.ExpandWidth(false)))
            {
                RatingPrompt.RequestRate();
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
        }

        public static string T(string key)
        {
            Dictionary<string, string> table;
            string value;
            if (Table.TryGetValue(ModLanguage.Current, out table) && table.TryGetValue(key, out value))
            {
                return value;
            }
            return Table[Lang.English].TryGetValue(key, out value) ? value : "?" + key;
        }

        // Кнопка говорит словами игрока (2026-12-10, просьба автора): раньше на всех языках стояло название
        // сервиса, и оно читалось как «купи мне кофе».
        private static readonly Dictionary<Lang, Dictionary<string, string>> Table =
            new Dictionary<Lang, Dictionary<string, string>>
        {
            { Lang.English, new Dictionary<string, string>
            {
                { "title", "Support the author" },
                { "button", "Buy the author a coffee" },
                { "thanks", "Thank you for using Kerb Navigator!" },
            } },
            { Lang.Russian, new Dictionary<string, string>
            {
                { "title", "Поддержать автора" },
                { "button", "Угостить автора кофе" },
                { "thanks", "Спасибо, что пользуетесь Kerb Navigator!" },
            } },
            { Lang.Polish, new Dictionary<string, string>
            {
                { "title", "Wesprzyj autora" },
                { "button", "Postaw autorowi kawę" },
                { "thanks", "Dziękujemy za korzystanie z Kerb Navigator!" },
            } },
            { Lang.German, new Dictionary<string, string>
            {
                { "title", "Autor unterstützen" },
                { "button", "Dem Autor einen Kaffee spendieren" },
                { "thanks", "Danke, dass du Kerb Navigator nutzt!" },
            } },
            { Lang.French, new Dictionary<string, string>
            {
                { "title", "Soutenir l'auteur" },
                { "button", "Offrir un café à l'auteur" },
                { "thanks", "Merci d'utiliser Kerb Navigator !" },
            } },
            { Lang.Spanish, new Dictionary<string, string>
            {
                { "title", "Apoyar al autor" },
                { "button", "Invitar al autor a un café" },
                { "thanks", "¡Gracias por usar Kerb Navigator!" },
            } },
            { Lang.Italian, new Dictionary<string, string>
            {
                { "title", "Sostieni l'autore" },
                { "button", "Offri un caffè all'autore" },
                { "thanks", "Grazie per usare Kerb Navigator!" },
            } },
            { Lang.Portuguese, new Dictionary<string, string>
            {
                { "title", "Apoiar o autor" },
                { "button", "Pagar um café ao autor" },
                { "thanks", "Obrigado por usar o Kerb Navigator!" },
            } },
            { Lang.Japanese, new Dictionary<string, string>
            {
                { "title", "作者を応援する" },
                { "button", "作者にコーヒーをおごる" },
                { "thanks", "Kerb Navigator をご利用いただきありがとうございます！" },
            } },
            { Lang.Chinese, new Dictionary<string, string>
            {
                { "title", "支持作者" },
                { "button", "请作者喝杯咖啡" },
                { "thanks", "感谢使用 Kerb Navigator！" },
            } },
        };
    }
}
