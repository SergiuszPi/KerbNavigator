using System;
using System.Collections.Generic;
using KerbNavigator.Domain;
using KerbNavigator.Spacecrafts.Ui;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Окно «Оцените плагин» (2026-12-17, просьба автора): пять звёзд и две кнопки, «Не сейчас» и «Больше не
    /// спрашивать». Клик по звезде открывает в браузере форму с уже проставленной оценкой и версией; отзыв игрок
    /// пишет на странице формы, если хочет, и сам нажимает там «Отправить». Мод сам в сеть не ходит и ничего
    /// не отправляет, как и у <see cref="SupportLink"/>.
    /// <para>
    /// Когда спрашивать, решает <see cref="RatingPolicy"/>: с 10-го запуска, не больше трёх раз, между
    /// «Не сейчас» 20 запусков. Окно приходит в <c>OpenWindow</c> лаунчера после окна «Что нового», но не в
    /// один заход с ним: пока есть новости, оценку не просят. Кнопка «Оценить плагин» в настройках открывает ту же
    /// форму в любой момент и состояние не трогает.
    /// </para>
    /// <para>
    /// Пока в <see cref="Forms"/> нет английской формы, окна и кнопки нет вовсе: форму надо создать и вписать адрес и номера
    /// полей (в Google Форме - «Получить ссылку с заполненными ответами»).
    /// </para>
    /// </summary>
    internal static class RatingPrompt
    {
        /// <summary>
        /// Форма оценки одного языка: адрес <c>https://docs.google.com/forms/d/e/&lt;id&gt;/viewform</c> и номера полей
        /// «Оценка» и «Версия плагина» вида <c>entry.123456789</c>. У каждой копии формы номера свои (Google Формы не
        /// умеют версий по языкам, копия на язык делается вручную, 2026-12-17). Номера берутся из страницы формы:
        /// в <c>FB_PUBLIC_LOAD_DATA_</c> у вопроса идёт число, это и есть <c>entry.&lt;число&gt;</c>.
        /// </summary>
        private sealed class FormInfo
        {
            public FormInfo(string url, string scoreEntry, string versionEntry)
            {
                Url = url;
                ScoreEntry = scoreEntry;
                VersionEntry = versionEntry;
            }

            public readonly string Url;
            public readonly string ScoreEntry;
            public readonly string VersionEntry;
        }

        /// <summary>
        /// Формы по языкам окна. Языка нет в таблице - берётся английская, а язык интерфейса Google ставит параметр <c>hl</c>.
        /// Английская, польская, немецкая и русская (по данным посещений страницы плагина за месяц это основные языки;
        /// остальные 2026-12-17 не заводились). Пока таблица без английской формы, окна и кнопки нет.
        /// </summary>
        private static readonly Dictionary<Lang, FormInfo> Forms = new Dictionary<Lang, FormInfo>
        {
            { Lang.English, new FormInfo(
                "https://docs.google.com/forms/d/e/1FAIpQLScbTH28K-xppz8hTGwr_lORQWsJuAlu-rGewHIdu2r6JTYbMA/viewform",
                "entry.299999339", "entry.2090282527") },
            { Lang.Polish, new FormInfo(
                "https://docs.google.com/forms/d/e/1FAIpQLSczZB93BL6ELL_tLooTIHG3L9gC73SxAOoF-fOVQehtrc9XAQ/viewform",
                "entry.1482359252", "entry.1815963409") },
            { Lang.German, new FormInfo(
                "https://docs.google.com/forms/d/e/1FAIpQLSfvThmwCxJII9UTrpOplk-29MlEwfFEmYVBiV0DtmGw7yu7Gg/viewform",
                "entry.1812931305", "entry.225517812") },
            { Lang.Russian, new FormInfo(
                "https://docs.google.com/forms/d/e/1FAIpQLSeOn-ZgoNluMRt7ZVSLvB-kA8_d9wm7PZjiiYRv1MTrz8N5-w/viewform",
                "entry.1969089874", "entry.2048637069") },
        };

        private static FormInfo Form
        {
            get
            {
                FormInfo found;
                if (Forms.TryGetValue(ModLanguage.Current, out found) || Forms.TryGetValue(Lang.English, out found))
                {
                    return found;
                }
                return null;
            }
        }

        private const string StateKey = "ratingState";
        private const string AsksKey = "ratingAsks";
        private const string LastAskKey = "ratingAskLaunch";

        /// <summary>
        /// Кнопка звезды квадратная: спрайт растягивается на всю кнопку, и при 52 × 32 звезда выходила
        /// сплющенной (замечание автора 2026-12-22).
        /// </summary>
        private const float StarSize = 44f;

        private static Sprite _star;
        private static bool _rateRequested;

        public static bool Configured
        {
            get { return Form != null && !string.IsNullOrEmpty(Form.Url); }
        }

        /// <summary>Пора ли показать окно сейчас: форма задана, новостей нет, политика разрешает.</summary>
        public static bool Pending
        {
            get
            {
                return Configured && !StartNotices.Pending
                    && RatingPolicy.ShouldAsk(SupportLink.Launches, LocalSettings.GetInt(StateKey),
                        LocalSettings.GetInt(AsksKey), LocalSettings.GetInt(LastAskKey));
            }
        }

        /// <summary>Показать окно и вызвать <paramref name="done"/> после любой его кнопки.</summary>
        public static void Run(Action done)
        {
            // Отмечается при показе, а не при нажатии: как у окна новостей, «Не сейчас» считается и тогда, когда игру
            // закрыли, не дойдя до кнопок.
            LocalSettings.SetInt(AsksKey, LocalSettings.GetInt(AsksKey) + 1);
            LocalSettings.SetInt(LastAskKey, SupportLink.Launches);

            var stars = new List<DialogGUIBase>();
            for (int i = 1; i <= 5; i++)
            {
                int score = i;
                stars.Add(new DialogGUIButton(Star(), i.ToString(), delegate
                {
                    LocalSettings.SetInt(StateKey, RatingPolicy.Rated);
                    Open(score);
                    done();
                }, StarSize, StarSize, true));
            }

            var dialog = new MultiOptionDialog(
                "KerbNavigatorRating",
                SettingsStrings.T("ratingText"),
                SettingsStrings.T("ratingTitle"),
                UISkinManager.defaultSkin,
                new DialogGUIHorizontalLayout(TextAnchor.MiddleCenter, stars.ToArray()),
                new DialogGUIButton(SettingsStrings.T("ratingLater"), delegate { done(); }),
                new DialogGUIButton(SettingsStrings.T("ratingNever"), delegate
                {
                    LocalSettings.SetInt(StateKey, RatingPolicy.Declined);
                    done();
                }));

            PopupDialog.SpawnPopupDialog(
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                dialog, false, UISkinManager.defaultSkin, true, string.Empty);
        }

        /// <summary>Кнопка в настройках: открыть форму без оценки. Браузер открывает <see cref="Update"/> из кадра хозяина.</summary>
        public static void RequestRate()
        {
            _rateRequested = true;
        }

        /// <summary>Каждый кадр, из Update хозяина окна (IMGUI вызывает отрисовку по нескольку раз за кадр).</summary>
        public static void Update()
        {
            if (_rateRequested)
            {
                _rateRequested = false;
                Open(0);
            }
        }

        private static void Open(int stars)
        {
            FormInfo form = Form;
            string url = form == null ? "" : RatingForm.Url(form.Url, form.ScoreEntry, form.VersionEntry, stars, Version(), GoogleLanguage());
            if (url.Length == 0)
            {
                return;
            }
            try
            {
                Application.OpenURL(url);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[KerbNavigator] форма оценки не открыта: " + e.Message);
            }
        }

        /// <summary>Код языка интерфейса Google для <c>hl</c>: язык окна мода (2026-12-17, просьба автора).</summary>
        private static string GoogleLanguage()
        {
            switch (ModLanguage.Current)
            {
                case Lang.Russian: return "ru";
                case Lang.Polish: return "pl";
                case Lang.German: return "de";
                case Lang.French: return "fr";
                case Lang.Spanish: return "es";
                case Lang.Italian: return "it";
                case Lang.Portuguese: return "pt";
                case Lang.Japanese: return "ja";
                case Lang.Chinese: return "zh-CN";
                default: return "en";
            }
        }

        private static string Version()
        {
            int v = StartNotices.CurrentVersion;
            return (v / 10000) + "." + (v / 100 % 100) + "." + (v % 100);
        }

        /// <summary>
        /// Жёлтая звезда для кнопки. Рисуется кодом (<see cref="StarIcon"/>), а не символом ★: у шрифта скина игры
        /// этого глифа может не оказаться. Спрайт заводится один раз; если Unity уничтожил текстуру - пересоздаётся.
        /// </summary>
        private static Sprite Star()
        {
            if (_star == null)
            {
                Texture2D tex = StarIcon.BigFilled(88);
                _star = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
            return _star;
        }
    }
}
