using System;
using System.Collections.Generic;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Ссылка «Поддержать автора» (2026-12-04, по просьбе автора): Buy Me a Coffee. Живёт в двух местах: в меню под
    /// шестерёнкой (<see cref="SettingsMenu"/>) и в конце справки каждой вкладки (<see cref="DrawInHelp"/>); на самих
    /// вкладках и в подвале окна её нет.
    /// <para>
    /// «Больше не показывать» убирает ссылку и оставляет «Спасибо, что пользуетесь Kerb Navigator!». Кнопка не
    /// называется «Уже угостил»: мод не может узнать, заплатил ли игрок (проверка потребовала бы ключ аккаунта в
    /// открытом коде и сеть при запуске), а благодарность за пользование верна для любого. Вернуть ссылку - строка
    /// <c>supportHidden = False</c> в <see cref="LocalSettings"/>.
    /// </para>
    /// <para>
    /// Клик по кнопке - намерение, браузер открывает и настройку меняет <see cref="Update"/> из кадра хозяина окна:
    /// IMGUI вызывает отрисовку по нескольку раз за кадр, и действие прямо в ней сработало бы дважды. Мод сам в сеть
    /// не ходит: <c>Application.OpenURL</c> только открывает страницу в браузере игрока.
    /// </para>
    /// </summary>
    internal static class SupportLink
    {
        public const string Url = "https://buymeacoffee.com/sergiuszpi";

        private const string Key = "supportHidden";

        private static bool _openRequested;
        private static bool _hideRequested;

        public static bool Hidden
        {
            get { return LocalSettings.Get(Key); }
        }

        public static void RequestOpen()
        {
            _openRequested = true;
        }

        public static void RequestHide()
        {
            _hideRequested = true;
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
            if (_hideRequested)
            {
                _hideRequested = false;
                LocalSettings.Set(Key, true);
            }
        }

        /// <summary>Блок в конце справки: заголовок, пояснение и кнопки; скрыто - только благодарность.</summary>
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
            GUILayoutOption wide = width > 0f ? GUILayout.Width(width) : GUILayout.ExpandWidth(true);
            GUILayout.Label(T("title"), header, wide);
            if (Hidden)
            {
                GUILayout.Label(T("thanks"), paragraph, wide);
                GUILayout.Space(4f);
                return;
            }

            GUILayout.Label(T("text"), paragraph, wide);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(T("button"), button, GUILayout.ExpandWidth(false)))
            {
                RequestOpen();
            }
            if (GUILayout.Button(T("hide"), button, GUILayout.ExpandWidth(false)))
            {
                RequestHide();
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

        // Название сервиса не переводится: так выглядит страница, на которую попадёт игрок.
        private static readonly Dictionary<Lang, Dictionary<string, string>> Table =
            new Dictionary<Lang, Dictionary<string, string>>
        {
            { Lang.English, new Dictionary<string, string>
            {
                { "title", "Support the author" },
                { "text", "Kerb Navigator is free. If it is useful to you, you can buy the author a coffee." },
                { "button", "Buy Me a Coffee" },
                { "hide", "Don't show again" },
                { "thanks", "Thank you for using Kerb Navigator!" },
            } },
            { Lang.Russian, new Dictionary<string, string>
            {
                { "title", "Поддержать автора" },
                { "text", "Kerb Navigator бесплатный. Если мод пригодился, автору можно сказать спасибо чашкой кофе." },
                { "button", "Buy Me a Coffee" },
                { "hide", "Больше не показывать" },
                { "thanks", "Спасибо, что пользуетесь Kerb Navigator!" },
            } },
            { Lang.Polish, new Dictionary<string, string>
            {
                { "title", "Wesprzyj autora" },
                { "text", "Kerb Navigator jest darmowy. Jeśli ci się przydał, możesz postawić autorowi kawę." },
                { "button", "Buy Me a Coffee" },
                { "hide", "Nie pokazuj więcej" },
                { "thanks", "Dziękujemy za korzystanie z Kerb Navigator!" },
            } },
            { Lang.German, new Dictionary<string, string>
            {
                { "title", "Autor unterstützen" },
                { "text", "Kerb Navigator ist kostenlos. Wenn es dir nützt, kannst du dem Autor einen Kaffee spendieren." },
                { "button", "Buy Me a Coffee" },
                { "hide", "Nicht mehr anzeigen" },
                { "thanks", "Danke, dass du Kerb Navigator nutzt!" },
            } },
            { Lang.French, new Dictionary<string, string>
            {
                { "title", "Soutenir l'auteur" },
                { "text", "Kerb Navigator est gratuit. S'il vous est utile, vous pouvez offrir un café à l'auteur." },
                { "button", "Buy Me a Coffee" },
                { "hide", "Ne plus afficher" },
                { "thanks", "Merci d'utiliser Kerb Navigator !" },
            } },
            { Lang.Spanish, new Dictionary<string, string>
            {
                { "title", "Apoyar al autor" },
                { "text", "Kerb Navigator es gratuito. Si te resulta útil, puedes invitar un café al autor." },
                { "button", "Buy Me a Coffee" },
                { "hide", "No volver a mostrar" },
                { "thanks", "¡Gracias por usar Kerb Navigator!" },
            } },
            { Lang.Italian, new Dictionary<string, string>
            {
                { "title", "Sostieni l'autore" },
                { "text", "Kerb Navigator è gratuito. Se ti è utile, puoi offrire un caffè all'autore." },
                { "button", "Buy Me a Coffee" },
                { "hide", "Non mostrare più" },
                { "thanks", "Grazie per usare Kerb Navigator!" },
            } },
            { Lang.Portuguese, new Dictionary<string, string>
            {
                { "title", "Apoiar o autor" },
                { "text", "O Kerb Navigator é gratuito. Se for útil para você, pode oferecer um café ao autor." },
                { "button", "Buy Me a Coffee" },
                { "hide", "Não mostrar mais" },
                { "thanks", "Obrigado por usar o Kerb Navigator!" },
            } },
            { Lang.Japanese, new Dictionary<string, string>
            {
                { "title", "作者を応援する" },
                { "text", "Kerb Navigator は無料です。役に立ったら、作者にコーヒーをごちそうしてもらえると嬉しいです。" },
                { "button", "Buy Me a Coffee" },
                { "hide", "今後表示しない" },
                { "thanks", "Kerb Navigator をご利用いただきありがとうございます！" },
            } },
            { Lang.Chinese, new Dictionary<string, string>
            {
                { "title", "支持作者" },
                { "text", "Kerb Navigator 是免费的。如果它对你有帮助，可以请作者喝杯咖啡。" },
                { "button", "Buy Me a Coffee" },
                { "hide", "不再显示" },
                { "thanks", "感谢使用 Kerb Navigator！" },
            } },
        };
    }
}
