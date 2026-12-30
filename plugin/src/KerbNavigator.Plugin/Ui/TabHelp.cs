using System;
using System.Collections.Generic;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>Раздел справки: заголовок и текст.</summary>
    internal struct HelpSection
    {
        public readonly string Title;
        public readonly string Body;

        public HelpSection(string title, string body)
        {
            Title = title;
            Body = body;
        }
    }

    /// <summary>
    /// Справка вкладки - вместо её содержимого, как у Kerb Path Finder:
    /// всплывающая панель закрыла бы то, о чём объясняет. Общая для Kerb
    /// Spacecrafts Finder, Kerb Atlas и Kerb Window Finder (добавлена
    /// 2026-10-26); у Kerb Path Finder справка своя, из прежнего плагина.
    /// <para>
    /// Кнопку «?» рисует хозяин окна и переключает справку прямо из
    /// отрисовки. Поэтому здесь это только намерение: показ меняется в
    /// <see cref="Update"/>, и проходы IMGUI одного кадра видят одно и то же.
    /// </para>
    /// </summary>
    internal sealed class TabHelp
    {
        private static readonly Dictionary<Lang, string> Back = new Dictionary<Lang, string>
        {
            { Lang.English, "Back" },
            { Lang.Russian, "Назад" },
            { Lang.Polish, "Wstecz" },
            { Lang.German, "Zurück" },
            { Lang.French, "Retour" },
            { Lang.Spanish, "Volver" },
            { Lang.Italian, "Indietro" },
            { Lang.Portuguese, "Voltar" },
            { Lang.Japanese, "戻る" },
            { Lang.Chinese, "返回" },
        };

        private readonly Dictionary<Lang, HelpSection[]> _texts;
        private readonly Func<int, bool> _shows;
        private bool _open;
        private bool? _pending;
        private Vector2 _scroll;

        /// <param name="texts">Разделы на каждом языке окна; чего нет - берётся английский.</param>
        /// <param name="shows">Показывать ли раздел с этим номером; без неё - все.</param>
        public TabHelp(Dictionary<Lang, HelpSection[]> texts, Func<int, bool> shows = null)
        {
            _texts = texts;
            _shows = shows;
        }

        public bool Open
        {
            get { return _open; }
        }

        /// <summary>«Назад» на языке окна - и у панелей, что открываются как справка.</summary>
        public static string BackText
        {
            get
            {
                string back;
                return Back.TryGetValue(ModLanguage.Current, out back) ? back : Back[Lang.English];
            }
        }

        /// <summary>Открыть или закрыть со следующего <see cref="Update"/>.</summary>
        public void Request(bool open)
        {
            _pending = open;
        }

        /// <summary>Применить намерение. <c>true</c> - справка только что открылась.</summary>
        public bool Update()
        {
            if (!_pending.HasValue)
            {
                return false;
            }

            bool opened = _pending.Value && !_open;
            _open = _pending.Value;
            _pending = null;
            if (opened)
            {
                _scroll = Vector2.zero;
            }
            return opened;
        }

        /// <summary>Справка во всё место вкладки, под ней - кнопка «Назад».</summary>
        public void Draw(WindowStyles styles, KerbNavigatorLauncher host)
        {
            // Ширина абзаца задана явно: текст с переносом без ширины IMGUI
            // раскладывает по самой длинной строке - как статья справочника.
            float width = host.WindowWidth - styles.Window.padding.left - styles.Window.padding.right
                          - host.ScrollbarWidth - 2f;

            _scroll = GUILayout.BeginScrollView(_scroll, false, false,
                GUIStyle.none, styles.VerticalScrollbar, GUILayout.ExpandHeight(true));
            HelpSection[] sections = Sections;
            for (int i = 0; i < sections.Length; i++)
            {
                if (_shows != null && !_shows(i))
                {
                    continue;
                }
                GUILayout.Label(sections[i].Title, styles.SectionHeader, GUILayout.Width(width));
                GUILayout.Label(sections[i].Body, styles.Paragraph, GUILayout.Width(width));
                GUILayout.Space(4f);
            }
            SupportLink.DrawInHelp(styles, width);
            GUILayout.EndScrollView();

            styles.DrawSeparator();
            if (GUILayout.Button(BackText, styles.Button))
            {
                Request(false);
            }
        }

        private HelpSection[] Sections
        {
            get
            {
                HelpSection[] found;
                return _texts.TryGetValue(ModLanguage.Current, out found) ? found : _texts[Lang.English];
            }
        }
    }
}
