using System;
using System.Text;

namespace KerbNavigator.Domain
{
    /// <summary>
    /// Когда просить игрока об оценке (2026-12-17). Окно спрашивает не чаще нескольких раз за всё время и не
    /// навязывается: «Не сейчас» откладывает на десятки запусков, «Больше не спрашивать» и поставленная оценка
    /// гасят окно насовсем. Живёт в домене, чтобы проверяться без игры.
    /// </summary>
    public static class RatingPolicy
    {
        /// <summary>Состояние в <c>settings.cfg</c>: числа пишутся в файл, порядок не менять.</summary>
        public const int Open = 0;

        /// <summary>Оценка поставлена.</summary>
        public const int Rated = 1;

        /// <summary>«Больше не спрашивать».</summary>
        public const int Declined = 2;

        /// <summary>
        /// С какого запуска игры впервые спрашивать. Прежде с 10-го, чтобы не рядом с блоком «Поддержать автора»
        /// (с 5-го); 2026-12-22 автор перенёс на 5-й: блок лежит в справке и настройках и окну не мешает.
        /// </summary>
        public const int FirstAskLaunch = 5;

        /// <summary>Через сколько запусков после «Не сейчас» спросить снова.</summary>
        public const int RepeatAfterLaunches = 10;

        /// <summary>Сколько раз всего спросить: после третьего «Не сейчас» окно больше не приходит.</summary>
        public const int MaxAsks = 3;

        /// <param name="launches">Сколько раз игра запускалась с модом, включая нынешний.</param>
        /// <param name="state"><see cref="Open"/>, <see cref="Rated"/> или <see cref="Declined"/>.</param>
        /// <param name="asks">Сколько раз окно уже показывали.</param>
        /// <param name="lastAskLaunch">Номер запуска, на котором показывали в последний раз.</param>
        public static bool ShouldAsk(int launches, int state, int asks, int lastAskLaunch)
        {
            if (state != Open || asks >= MaxAsks || launches < FirstAskLaunch)
            {
                return false;
            }
            return asks == 0 || launches - lastAskLaunch >= RepeatAfterLaunches;
        }
    }

    /// <summary>
    /// Адрес формы с уже проставленной оценкой: поля заполняются параметрами адреса (в Google Форме это
    /// «Получить ссылку с заполненными ответами», <c>entry.&lt;число&gt;</c>). Мод сам ничего не отправляет:
    /// адрес только открывается в браузере, а отправляет игрок кнопкой на странице формы.
    /// </summary>
    public static class RatingForm
    {
        /// <summary>
        /// Адрес для открытия в браузере. Пустой, если форма не задана (<paramref name="form"/> пуст): тогда окно не
        /// показывается вовсе. <paramref name="stars"/> 0 - без оценки (кнопка «Оценить плагин» в настройках). <paramref name="language"/> - код
        /// интерфейса Google (<c>ru</c>, <c>zh-CN</c>), игрок приходит на форму на языке окна мода (2026-12-17); пусто - не добавлять.
        /// </summary>
        public static string Url(string form, string scoreEntry, string versionEntry, int stars, string version,
            string language = "")
        {
            if (string.IsNullOrEmpty(form))
            {
                return "";
            }

            var url = new StringBuilder(form);
            url.Append(form.IndexOf('?') >= 0 ? '&' : '?').Append("usp=pp_url");
            // hl меняет только язык интерфейса формы (кнопки, подписи), текст вопросов остаётся тот, что написан в ней.
            if (!string.IsNullOrEmpty(language) && form.IndexOf("hl=", StringComparison.Ordinal) < 0)
            {
                url.Append("&hl=").Append(Uri.EscapeDataString(language));
            }
            if (stars > 0 && !string.IsNullOrEmpty(scoreEntry))
            {
                url.Append('&').Append(scoreEntry).Append('=').Append(Math.Min(stars, 5));
            }
            if (!string.IsNullOrEmpty(version) && !string.IsNullOrEmpty(versionEntry))
            {
                url.Append('&').Append(versionEntry).Append('=').Append(Uri.EscapeDataString(version));
            }
            return url.ToString();
        }
    }
}
