using System.Collections.Generic;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Названия вкладок на десяти языках окна: ярлык в полосе и слова, которыми на них ссылается справка.
    /// До 2026-12-17 названия были английскими на всех языках (решение 2026-10-25): русскому игроку
    /// в справке приходилось сопоставлять «Window Finder» с тем, что он видит. Теперь ярлык и справка
    /// говорят на языке окна. Английские названия остались как есть, без слова «Kerb» (с 2026-12-10).
    /// <para>
    /// Справочные тексты вкладок подставляют сюда те же слова готовыми строками: при смене названия
    /// менять и их (см. <c>DEVELOPMENT.md</c> §1). Длину ярлыков подгоняет <c>FitTabs</c> в лаунчере;
    /// он пересчитывается при смене языка.
    /// </para>
    /// </summary>
    internal static class TabNames
    {
        private const int Spacecrafts = 0;
        private const int Maneuvers = 1;
        private const int Windows = 2;
        private const int Paths = 3;
        private const int Contracts = 4;
        private const int Atlas = 5;
        private const int Flight = 6;
        private const int KerbMods = 7;

        private static readonly Dictionary<Lang, string[]> Table = new Dictionary<Lang, string[]>
        {
            { Lang.English, new[] { "Spacecrafts Finder", "Maneuvers", "Window Finder", "Path Finder", "Contracts", "Atlas", "Flights", "Kerb Mods" } },
            { Lang.Russian, new[] { "Поиск кораблей", "Манёвры", "Окна запуска", "Маршруты", "Контракты", "Атлас", "Перелёты", "Kerb Моды" } },
            { Lang.Polish, new[] { "Szukaj statków", "Manewry", "Okna startowe", "Trasy", "Kontrakty", "Atlas", "Przeloty", "Kerb Mody" } },
            { Lang.German, new[] { "Raumschiffe", "Manöver", "Startfenster", "Routen", "Verträge", "Atlas", "Flüge", "Kerb Mods" } },
            { Lang.French, new[] { "Vaisseaux", "Manœuvres", "Fenêtres de tir", "Trajets", "Contrats", "Atlas", "Vols", "Kerb Mods" } },
            { Lang.Spanish, new[] { "Naves", "Maniobras", "Ventanas", "Rutas", "Contratos", "Atlas", "Vuelos", "Kerb Mods" } },
            { Lang.Italian, new[] { "Veicoli", "Manovre", "Finestre", "Percorsi", "Contratti", "Atlante", "Voli", "Kerb Mods" } },
            { Lang.Portuguese, new[] { "Naves", "Manobras", "Janelas", "Rotas", "Contratos", "Atlas", "Voos", "Kerb Mods" } },
            { Lang.Japanese, new[] { "機体検索", "マニューバ", "打ち上げ窓", "経路", "契約", "アトラス", "飛行", "Kerb MOD" } },
            { Lang.Chinese, new[] { "载具查找", "机动", "发射窗口", "路线", "合同", "图集", "飞行", "Kerb 模组" } },
        };

        public static string SpacecraftsFinder { get { return Of(Spacecrafts); } }
        public static string ManeuversTab { get { return Of(Maneuvers); } }
        public static string WindowFinder { get { return Of(Windows); } }
        public static string PathFinder { get { return Of(Paths); } }
        public static string ContractsTab { get { return Of(Contracts); } }
        public static string AtlasTab { get { return Of(Atlas); } }
        public static string Flights { get { return Of(Flight); } }
        public static string Mods { get { return Of(KerbMods); } }

        private static string Of(int index)
        {
            string[] names;
            if (!Table.TryGetValue(ModLanguage.Current, out names))
            {
                names = Table[Lang.English];
            }
            return names[index];
        }
    }
}
