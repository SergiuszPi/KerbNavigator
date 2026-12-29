using System;
using System.Collections.Generic;
using KerbNavigator.Domain;
using KerbNavigator.Spacecrafts.Ui;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Окно «Оцените плагин» (2026-12-17, просьба автора): пять звёзд и две кнопки, «Не сейчас» и «Больше не
    /// спрашивать». Клик по звезде открывает страницу отзыва в окне мода (<see cref="FeedbackPage"/>); до 2026-12-24 он открывал
    /// форму в браузере, и игрок уходил из игры.
    /// <para>
    /// Когда спрашивать, решает <see cref="RatingPolicy"/>: с 5-го запуска, не больше трёх раз, между
    /// «Не сейчас» 10 запусков. Оценившим игрок считается только после отправки (2026-12-24, решение автора): звезда лишь
    /// открывает страницу, и передумавшего спросят ещё раз. Окно приходит в <c>OpenWindow</c> лаунчера после окна «Что нового», но не в
    /// один заход с ним: пока есть новости, оценку не просят. Кнопка «Оценить плагин» в настройках открывает ту же
    /// страницу в любой момент и состояние не трогает.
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
        /// «Оценка», «Отзыв» и «Версия плагина» вида <c>entry.123456789</c>. У каждой копии формы номера свои (Google Формы не
        /// умеют версий по языкам, копия на язык делается вручную, 2026-12-17). Номера берутся из страницы формы:
        /// в <c>FB_PUBLIC_LOAD_DATA_</c> у вопроса идёт число, это и есть <c>entry.&lt;число&gt;</c>.
        /// </summary>
        internal sealed class FormInfo
        {
            public FormInfo(string url, string scoreEntry, string reviewEntry, string versionEntry)
            {
                ReviewEntry = reviewEntry;
                Url = url;
                ScoreEntry = scoreEntry;
                VersionEntry = versionEntry;
            }

            public readonly string Url;
            public readonly string ScoreEntry;
            public readonly string ReviewEntry;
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
                "entry.299999339", "entry.232950488", "entry.2090282527") },
            { Lang.Polish, new FormInfo(
                "https://docs.google.com/forms/d/e/1FAIpQLSczZB93BL6ELL_tLooTIHG3L9gC73SxAOoF-fOVQehtrc9XAQ/viewform",
                "entry.1482359252", "entry.377546917", "entry.1815963409") },
            { Lang.German, new FormInfo(
                "https://docs.google.com/forms/d/e/1FAIpQLSfvThmwCxJII9UTrpOplk-29MlEwfFEmYVBiV0DtmGw7yu7Gg/viewform",
                "entry.1812931305", "entry.1782377521", "entry.225517812") },
            { Lang.Russian, new FormInfo(
                "https://docs.google.com/forms/d/e/1FAIpQLSeOn-ZgoNluMRt7ZVSLvB-kA8_d9wm7PZjiiYRv1MTrz8N5-w/viewform",
                "entry.1969089874", "entry.288741332", "entry.2048637069") },
        };

        internal static FormInfo Form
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

        internal const string StateKey = "ratingState";
        private const string AsksKey = "ratingAsks";
        private const string LastAskKey = "ratingAskLaunch";

        /// <summary>
        /// Кнопка звезды квадратная: спрайт растягивается на всю кнопку, и при 52 × 32 звезда выходила
        /// сплющенной (замечание автора 2026-12-22).
        /// </summary>
        private const float StarSize = 44f;

        private static Sprite _star;
        private static int? _requested;

        public static bool Configured
        {
            get { return Form != null && !string.IsNullOrEmpty(Form.Url); }
        }

        // Один вопрос за запуск игры на три мода (решено автором 2026-12-29). Метки в AppDomain живут до выхода из игры и не
        // требуют ссылок на соседние сборки. Имена общие с Kerb.Igni и Kerb.Relic: не переименовывать.
        private const string AskedMark = "KerbMods.RatingAsked", ReservedMark = "KerbMods.RatingReserved";

        private static bool Due
        {
            get
            {
                return Configured && RatingPolicy.ShouldAsk(SupportLink.Launches, LocalSettings.GetInt(StateKey),
                    LocalSettings.GetInt(AsksKey), LocalSettings.GetInt(LastAskKey));
            }
        }

        /// <summary>
        /// Один раз за запуск, после его счёта. Игни и Relic спрашивают при входе в Космический центр - раньше, чем игрок
        /// откроет наше окно; наш вопрос идёт первым, поэтому им этот запуск занят.
        /// </summary>
        public static void Reserve()
        {
            if (Due)
            {
                AppDomain.CurrentDomain.SetData(ReservedMark, true);
            }
        }

        /// <summary>Пора ли показать окно сейчас: политика разрешает, новостей нет, другой мод в этот запуск не спрашивал.</summary>
        public static bool Pending
        {
            get { return Due && !StartNotices.Pending && AppDomain.CurrentDomain.GetData(AskedMark) == null; }
        }

        /// <summary>Показать окно и вызвать <paramref name="done"/> после любой его кнопки.</summary>
        public static void Run(Action<int> done)
        {
            // Отмечается при показе, а не при нажатии: как у окна новостей, «Не сейчас» считается и тогда, когда игру
            // закрыли, не дойдя до кнопок.
            AppDomain.CurrentDomain.SetData(AskedMark, true);
            LocalSettings.SetInt(AsksKey, LocalSettings.GetInt(AsksKey) + 1);
            LocalSettings.SetInt(LastAskKey, SupportLink.Launches);

            var stars = new List<DialogGUIBase>();
            for (int i = 1; i <= 5; i++)
            {
                int score = i;
                stars.Add(new DialogGUIButton(Star(), i.ToString(), delegate
                {
                    done(score);
                }, StarSize, StarSize, true));
            }

            var dialog = new MultiOptionDialog(
                "KerbNavigatorRating",
                SettingsStrings.T("ratingText"),
                SettingsStrings.T("ratingTitle"),
                UISkinManager.defaultSkin,
                new DialogGUIHorizontalLayout(TextAnchor.MiddleCenter, stars.ToArray()),
                new DialogGUIButton(SettingsStrings.T("ratingLater"), delegate { done(0); }),
                new DialogGUIButton(SettingsStrings.T("ratingNever"), delegate
                {
                    LocalSettings.SetInt(StateKey, RatingPolicy.Declined);
                    done(0);
                }));

            PopupDialog.SpawnPopupDialog(
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                dialog, false, UISkinManager.defaultSkin, true, string.Empty);
        }

        /// <summary>Кнопка «Оценить плагин»: открыть страницу отзыва. Окно забирает просьбу из кадра (<see cref="TakeRequest"/>).</summary>
        public static void RequestRate()
        {
            _requested = 0;
        }

        /// <summary>Нажали «Оценить плагин»: оценка, с которой открыть страницу (0 - не выбрана).</summary>
        public static bool TakeRequest(out int score)
        {
            score = _requested ?? 0;
            bool asked = _requested.HasValue;
            _requested = null;
            return asked;
        }

        internal static string Version()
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
