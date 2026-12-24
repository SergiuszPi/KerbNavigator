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
}
