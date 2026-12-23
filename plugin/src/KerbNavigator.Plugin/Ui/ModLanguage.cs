using KerbNavigator.Domain;

namespace KerbNavigator.Ui
{
    /// <summary>Языки окна: девять языков самой KSP плюс польский.</summary>
    public enum Lang
    {
        English, Russian, Polish, German, French,
        Spanish, Italian, Portuguese, Japanese, Chinese,
    }

    /// <summary>
    /// Язык окна - один на все вкладки. Переключатель в заголовке окна
    /// пришёл из KerbPathFinder; у KerbSpaceCraftsFinder своего не было, он
    /// брал язык игры. Теперь все пять вкладок слушаются одного выбора.
    /// <para>
    /// Таблицы строк у вкладок свои, в каждой все десять языков. Чего нет в
    /// таблице языка, вкладка берёт из английской: понятная строка на чужом
    /// языке лучше служебного ключа. Так и задумано для единиц СИ: «km», «m/s»
    /// латиницей везде, кроме русского.
    /// </para>
    /// <para>
    /// Язык определяется по игре, но переключается вручную - для тех, кто
    /// играет на английском, а читать хочет на своём.
    /// </para>
    /// <para>
    /// Выбор игрока пишется в <c>settings.cfg</c> (2026-12-23). Раньше он жил до выхода из игры, и поляк, чьего языка
    /// в самой игре нет, переключал окно при каждом запуске. Пока игрок не выбирал, окно идёт за языком игры.
    /// </para>
    /// </summary>
    public static class ModLanguage
    {
        public static readonly string[] Names =
        {
            "English", "Русский", "Polski", "Deutsch", "Français",
            "Español", "Italiano", "Português", "日本語", "中文",
        };

        public static readonly string[] Codes =
        {
            "EN", "RU", "PL", "DE", "FR", "ES", "IT", "PT", "JA", "ZH",
        };

        private const string Setting = "language";

        private static Lang _current = Lang.English;
        private static bool _detected;
        private static Lang _game = Lang.English;
        private static bool _gameDetected;
        private static string _gameCode = "?";

        public static Lang Current
        {
            get
            {
                if (!_detected)
                {
                    // Язык игры узнаётся и при своём выборе: заодно запоминается код для журнала.
                    Lang game = Game;
                    int saved = LanguageCode.Find(LocalSettings.GetText(Setting), Codes);
                    _current = saved >= 0 ? (Lang)saved : game;
                    _detected = true;
                    UnityEngine.Debug.Log("[KerbNavigator] язык игры: " + _gameCode + " (" + Codes[(int)game] + "), окно: "
                        + Codes[(int)_current] + (saved >= 0 ? ", выбран игроком" : ""));
                }
                return _current;
            }
            set
            {
                _current = value;
                _detected = true;
                LocalSettings.SetText(Setting, Codes[(int)value].ToLowerInvariant());
            }
        }

        /// <summary>
        /// Язык самой игры - отдельно от выбранного в окне. Нужен там, где
        /// строки приходят из игры, а не из наших таблиц: названия тел игра
        /// переводит на свой язык и переключателю окна не подчиняется.
        /// <para>
        /// Отдельным полем, а не тем же, что выбор игрока: урок первого
        /// плагина - если записать их в одно поле, первый же ручной выбор
        /// затрёт исходное значение, и сравнивать станет не с чем.
        /// </para>
        /// </summary>
        public static Lang Game
        {
            get
            {
                if (!_gameDetected) DetectGame();
                return _game;
            }
        }

        /// <summary>
        /// Названия, переведённые игрой, годятся, только пока язык окна
        /// совпадает с языком игры: иначе в английском окне при русской игре
        /// стоял бы «Кербин». Когда языки разошлись, берётся внутреннее имя -
        /// сообщество на всех языках пишет Mun и Minmus латиницей.
        /// </summary>
        public static bool GameNamesFit
        {
            get { return Current == Game; }
        }

        /// <summary>
        /// Подпись на кнопке языка в заголовке (2026-12-04): язык назван на себе, как в списке под ней, но коротко - кнопка
        /// 44 пикселя. Раньше там стояли латинские коды (<see cref="Codes"/>), и при китайском окне кнопка говорила «ZH»,
        /// а список под ней - «中文»: автор принял это за ошибку. Кириллица и иероглифы - на тех же шрифте и стиле, что и
        /// список, поэтому глифы есть.
        /// </summary>
        public static readonly string[] ShortNames =
        {
            "EN", "РУ", "PL", "DE", "FR", "ES", "IT", "PT", "日本", "中文",
        };

        /// <summary>Латинский код языка (<see cref="Codes"/>); на кнопке языка его заменила <see cref="ShortName"/>.</summary>
        public static string Code
        {
            get { return Codes[(int)Current]; }
        }

        public static string ShortName
        {
            get { return ShortNames[(int)Current]; }
        }

        /// <summary>Языков у KSP ровно девять, польского нет. Код сравнивается без страны, см. <see cref="LanguageCode"/>.</summary>
        private static void DetectGame()
        {
            _gameDetected = true;
            string game;
            try { game = KSP.Localization.Localizer.CurrentLanguage; }
            catch { _game = Lang.English; return; }

            _gameCode = game;
            switch (LanguageCode.Primary(game))
            {
                case "ru": _game = Lang.Russian; break;
                case "de": _game = Lang.German; break;
                case "fr": _game = Lang.French; break;
                case "es": _game = Lang.Spanish; break;
                case "it": _game = Lang.Italian; break;
                case "pt": _game = Lang.Portuguese; break;
                case "ja": _game = Lang.Japanese; break;
                case "zh": _game = Lang.Chinese; break;
                default: _game = Lang.English; break;
            }
        }
    }
}
