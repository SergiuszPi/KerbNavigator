using System;
using KSP.Localization;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Центральное светило в окне - Кербол, а не Солнце: так звезду системы
    /// называют сообщество, карта Δv и разработчики. Сама игра пишет «Солнце»
    /// (Sun), и при русской игре оно так и стояло в колонках всех вкладок -
    /// решено 2026-10-25 переименовать.
    /// <para>
    /// Только стоковое светило. Планетный пак может назвать звезду по-своему
    /// (Kopernicus меняет ей название, не трогая внутреннее имя Sun), и тогда
    /// окно показывает его название. Стоковое узнаётся по названию от игры:
    /// оно совпадает с переводом ключа <c>#autoLOC_910053</c> - «Солнце^N» в
    /// русском словаре игры. Сам ключ в теле не сохраняется:
    /// <c>CelestialBody.Awake</c> заменяет <c>bodyDisplayName</c> переведённым
    /// текстом.
    /// </para>
    /// </summary>
    internal static class StarName
    {
        private const string StockTag = "#autoLOC_910053";

        private static string _stock;

        /// <summary>
        /// Название для окна: по-русски «Кербол», пока русские и остальные
        /// названия тел - от игры; иначе «Kerbol», латиницей, как и другие тела.
        /// </summary>
        public static string Name
        {
            get
            {
                return ModLanguage.Current == Lang.Russian && ModLanguage.GameNamesFit ? "Кербол" : "Kerbol";
            }
        }

        /// <summary>Это центральное светило с названием от игры - стоковое «Солнце».</summary>
        public static bool IsStockSun(CelestialBody body)
        {
            if (body == null)
            {
                return false;
            }

            // Только корень системы: звезда ссылается сама на себя.
            CelestialBody parent = body.referenceBody;
            if (parent != null && parent != body)
            {
                return false;
            }

            string shown = Strip(body.displayName);
            return shown == "Sun" || (Stock != null && shown == Stock);
        }

        /// <summary>Как игра на своём языке называет стоковое светило. <c>null</c> - узнать не удалось.</summary>
        private static string Stock
        {
            get
            {
                if (_stock == null)
                {
                    try
                    {
                        string text = Localizer.Format(StockTag);
                        _stock = string.IsNullOrEmpty(text) || text == StockTag ? string.Empty : Strip(text);
                    }
                    catch (Exception)
                    {
                        _stock = string.Empty;
                    }
                }
                return _stock.Length > 0 ? _stock : null;
            }
        }

        /// <summary>Игра добавляет к названию суффикс склонения вида «^N».</summary>
        private static string Strip(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return name;
            }
            int marker = name.IndexOf('^');
            return marker > 0 ? name.Substring(0, marker) : name;
        }
    }
}
