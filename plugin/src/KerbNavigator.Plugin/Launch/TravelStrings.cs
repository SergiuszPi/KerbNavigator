using System.Collections.Generic;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Atlas;
using KerbNavigator.Ui;

namespace KerbNavigator.Launch
{
    /// <summary>
    /// Строки переключателя «Лететь» - одни на «Окна запуска» и «Маршруты» (2026-12-23), на десяти языках. Долю на
    /// коррекции текст берёт из расчёта (<see cref="TravelBudget.ReservePercent"/>): написанная цифрами, она разошлась
    /// бы с ним при первой же правке.
    /// </summary>
    internal static class TravelStrings
    {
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

        /// <summary>Число - с разрядами языка окна.</summary>
        public static string Format(string key, double value)
        {
            return string.Format(AtlasText.Numbers(AtlasTab.Language), T(key), value);
        }

        /// <summary>
        /// Недостача на «Маршрутах». Ниже там строка «Не хватает» без доли на коррекции, и число у неё другое, поэтому доля
        /// названа прямо.
        /// </summary>
        public static string ShortRoute(double shortage)
        {
            return string.Format(AtlasText.Numbers(AtlasTab.Language), T("shortRoute"), TravelBudget.ReservePercent,
                System.Math.Ceiling(shortage));
        }

        /// <summary>Правило режимов.</summary>
        public static string Rule()
        {
            return string.Format(T("rule"), TravelBudget.ReservePercent);
        }

        private static readonly Dictionary<Lang, Dictionary<string, string>> Table =
            new Dictionary<Lang, Dictionary<string, string>>
        {
            { Lang.English, new Dictionary<string, string>
            {
                { "fly", "Fly:" }, { "economy", "Economy" }, { "fast", "Fast" }, { "full", "Full stock" },
                { "stock", "Ship has {0:N0} m/s" },
                { "rule", "The mode changes only departure, transfer and capture. Ascent, landing and {0} % for corrections are already taken off the ship's stock." },
                { "noShip", "Needs a ship: fast modes are limited by its Δv. Open the tab in flight or in the editor." },
                { "colFlight", "Flight" },
                { "mode", "Mode" },
                { "short", "Short by {0:N0} m/s" },
                { "shortRoute", "With {0} % kept for corrections, short by {1:N0} m/s; the cheapest transfer is shown" },
                { "noReturn", "Not enough for the way back; the cheapest transfer is shown" },
                { "overHalf", "The way out costs more than half; the cheapest transfer is shown" },
                { "noFaster", "Noticeably faster is not possible; the cheapest transfer is shown" },
                { "searching", "Looking for a faster transfer..." },
                { "aeroFast", "Aerobraking: this arrival is faster than usual, the ship may burn up. The mod does not check that." },
                { "legFast", "{0}: fast transfer, {1} in flight" },
                { "included", "The total depends on the options above. Counted: {0}. Not counted: {1}." },
                { "transfer", "departure, transfer and capture" },
                { "corrections", "corrections ({0} % of the stock)" },
            } },
            { Lang.Russian, new Dictionary<string, string>
            {
                { "fly", "Лететь:" }, { "economy", "Экономно" }, { "fast", "Быстро" }, { "full", "На весь запас" },
                { "stock", "Запас {0:N0} м/с" },
                { "rule", "Режим меняет только отлёт, перелёт и захват. Взлёт, посадка и {0} % на коррекции уже вычтены из запаса." },
                { "noShip", "Нужен корабль: предел быстрых режимов - его запас Δv. Откройте вкладку в полёте или в ангаре." },
                { "colFlight", "В пути" },
                { "mode", "Режим" },
                { "short", "Не хватит {0:N0} м/с" },
                { "shortRoute", "С {0} % на коррекции не хватит {1:N0} м/с, показан экономный перелёт" },
                { "noReturn", "Не хватит на обратный путь, показан экономный перелёт" },
                { "overHalf", "Дорога туда дороже половины, показан экономный перелёт" },
                { "noFaster", "Заметно быстрее не долететь, показан экономный перелёт" },
                { "searching", "Ищу перелёт быстрее..." },
                { "aeroFast", "Аэроторможение: прилёт быстрее обычного, корабль может сгореть. Мод это не проверяет." },
                { "legFast", "{0}: быстрый перелёт, в пути {1}" },
                { "included", "Итог зависит от выбранных опций. Учтено: {0}. Не учтено: {1}." },
                { "transfer", "отлёт, перелёт и захват" },
                { "corrections", "коррекции ({0} % запаса)" },
            } },
            { Lang.Polish, new Dictionary<string, string>
            {
                { "fly", "Lot:" }, { "economy", "Oszczędnie" }, { "fast", "Szybko" }, { "full", "Cały zapas" },
                { "stock", "Zapas {0:N0} m/s" },
                { "rule", "Tryb zmienia tylko odlot, przelot i przechwycenie. Start, lądowanie i {0} % na korekty są już odjęte od zapasu." },
                { "noShip", "Potrzebny statek: szybkie tryby ogranicza jego zapas Δv. Otwórz kartę w locie lub w hangarze." },
                { "colFlight", "W drodze" },
                { "mode", "Tryb" },
                { "short", "Zabraknie {0:N0} m/s" },
                { "shortRoute", "Z {0} % na korekty zabraknie {1:N0} m/s, pokazano najtańszy przelot" },
                { "noReturn", "Nie wystarczy na powrót, pokazano najtańszy przelot" },
                { "overHalf", "Droga tam kosztuje ponad połowę, pokazano najtańszy przelot" },
                { "noFaster", "Wyraźnie szybciej się nie da, pokazano najtańszy przelot" },
                { "searching", "Szukam szybszego przelotu..." },
                { "aeroFast", "Hamowanie aerodynamiczne: przylot jest szybszy niż zwykle, statek może spłonąć. Mod tego nie sprawdza." },
                { "legFast", "{0}: szybki przelot, w drodze {1}" },
                { "included", "Suma zależy od wybranych opcji. Wliczono: {0}. Nie wliczono: {1}." },
                { "transfer", "odlot, przelot i przechwycenie" },
                { "corrections", "korekty ({0} % zapasu)" },
            } },
            { Lang.German, new Dictionary<string, string>
            {
                { "fly", "Flug:" }, { "economy", "Sparsam" }, { "fast", "Schnell" }, { "full", "Ganzer Vorrat" },
                { "stock", "Vorrat {0:N0} m/s" },
                { "rule", "Der Modus ändert nur Abflug, Transfer und Einfangen. Aufstieg, Landung und {0} % für Korrekturen sind vom Vorrat schon abgezogen." },
                { "noShip", "Dafür ist ein Schiff nötig: Sein Δv begrenzt die schnellen Modi. Öffne den Reiter im Flug oder im Editor." },
                { "colFlight", "Flugzeit" },
                { "mode", "Modus" },
                { "short", "Es fehlen {0:N0} m/s" },
                { "shortRoute", "Mit {0} % für Korrekturen fehlen {1:N0} m/s, gezeigt wird der günstigste Transfer" },
                { "noReturn", "Reicht nicht für den Rückweg, gezeigt wird der günstigste Transfer" },
                { "overHalf", "Der Hinweg kostet mehr als die Hälfte, gezeigt wird der günstigste Transfer" },
                { "noFaster", "Merklich schneller geht es nicht, gezeigt wird der günstigste Transfer" },
                { "searching", "Schnellerer Transfer wird gesucht..." },
                { "aeroFast", "Aerobremsung: Die Ankunft ist schneller als üblich, das Schiff kann verglühen. Die Mod prüft das nicht." },
                { "legFast", "{0}: schneller Transfer, Flugzeit {1}" },
                { "included", "Die Summe hängt von den gewählten Optionen ab. Enthalten: {0}. Nicht enthalten: {1}." },
                { "transfer", "Abflug, Transfer und Einfangen" },
                { "corrections", "Korrekturen ({0} % des Vorrats)" },
            } },
            { Lang.French, new Dictionary<string, string>
            {
                { "fly", "Vol :" }, { "economy", "Économique" }, { "fast", "Rapide" }, { "full", "Toute la réserve" },
                { "stock", "Réserve {0:N0} m/s" },
                { "rule", "Le mode ne change que le départ, le transfert et la capture. L'ascension, l'atterrissage et {0} % pour les corrections sont déjà déduits de la réserve." },
                { "noShip", "Il faut un vaisseau : son Δv limite les modes rapides. Ouvrez l'onglet en vol ou dans l'éditeur." },
                { "colFlight", "Vol" },
                { "mode", "Mode" },
                { "short", "Il manque {0:N0} m/s" },
                { "shortRoute", "Avec {0} % pour les corrections, il manque {1:N0} m/s, le transfert le moins cher est affiché" },
                { "noReturn", "Pas assez pour le retour, le transfert le moins cher est affiché" },
                { "overHalf", "L'aller coûte plus de la moitié, le transfert le moins cher est affiché" },
                { "noFaster", "Pas de transfert nettement plus rapide, le moins cher est affiché" },
                { "searching", "Recherche d'un transfert plus rapide..." },
                { "aeroFast", "Aérofreinage : l'arrivée est plus rapide que d'habitude, le vaisseau peut brûler. Le mod ne le vérifie pas." },
                { "legFast", "{0} : transfert rapide, {1} de vol" },
                { "included", "Le total dépend des options choisies. Compté : {0}. Non compté : {1}." },
                { "transfer", "départ, transfert et capture" },
                { "corrections", "corrections ({0} % de la réserve)" },
            } },
            { Lang.Spanish, new Dictionary<string, string>
            {
                { "fly", "Vuelo:" }, { "economy", "Económico" }, { "fast", "Rápido" }, { "full", "Toda la reserva" },
                { "stock", "Reserva {0:N0} m/s" },
                { "rule", "El modo solo cambia la salida, el traslado y la captura. El ascenso, el aterrizaje y el {0} % para correcciones ya están descontados de la reserva." },
                { "noShip", "Hace falta una nave: su Δv limita los modos rápidos. Abre la pestaña en vuelo o en el editor." },
                { "colFlight", "Vuelo" },
                { "mode", "Modo" },
                { "short", "Faltan {0:N0} m/s" },
                { "shortRoute", "Con el {0} % para correcciones faltan {1:N0} m/s, se muestra el traslado más barato" },
                { "noReturn", "No alcanza para volver, se muestra el traslado más barato" },
                { "overHalf", "La ida cuesta más de la mitad, se muestra el traslado más barato" },
                { "noFaster", "No hay nada claramente más rápido, se muestra el traslado más barato" },
                { "searching", "Buscando un traslado más rápido..." },
                { "aeroFast", "Aerofrenado: la llegada es más rápida de lo normal y la nave puede quemarse. El mod no lo comprueba." },
                { "legFast", "{0}: traslado rápido, {1} de vuelo" },
                { "included", "El total depende de las opciones elegidas. Incluido: {0}. No incluido: {1}." },
                { "transfer", "salida, traslado y captura" },
                { "corrections", "correcciones ({0} % de la reserva)" },
            } },
            { Lang.Italian, new Dictionary<string, string>
            {
                { "fly", "Volo:" }, { "economy", "Economico" }, { "fast", "Veloce" }, { "full", "Tutta la riserva" },
                { "stock", "Riserva {0:N0} m/s" },
                { "rule", "La modalità cambia solo partenza, trasferimento e cattura. Ascesa, atterraggio e {0} % per le correzioni sono già sottratti dalla riserva." },
                { "noShip", "Serve una nave: il suo Δv limita le modalità veloci. Apri la scheda in volo o nell'editor." },
                { "colFlight", "Volo" },
                { "mode", "Modalità" },
                { "short", "Mancano {0:N0} m/s" },
                { "shortRoute", "Con il {0} % per le correzioni mancano {1:N0} m/s, è mostrato il trasferimento più economico" },
                { "noReturn", "Non basta per il ritorno, è mostrato il trasferimento più economico" },
                { "overHalf", "L'andata costa più della metà, è mostrato il trasferimento più economico" },
                { "noFaster", "Non c'è nulla di nettamente più veloce, è mostrato il trasferimento più economico" },
                { "searching", "Cerco un trasferimento più veloce..." },
                { "aeroFast", "Aerofrenata: l'arrivo è più veloce del solito, la nave può bruciare. La mod non lo controlla." },
                { "legFast", "{0}: trasferimento veloce, {1} di volo" },
                { "included", "Il totale dipende dalle opzioni scelte. Incluso: {0}. Non incluso: {1}." },
                { "transfer", "partenza, trasferimento e cattura" },
                { "corrections", "correzioni ({0} % della riserva)" },
            } },
            { Lang.Portuguese, new Dictionary<string, string>
            {
                { "fly", "Voo:" }, { "economy", "Econômico" }, { "fast", "Rápido" }, { "full", "Toda a reserva" },
                { "stock", "Reserva {0:N0} m/s" },
                { "rule", "O modo muda só a partida, a transferência e a captura. Subida, pouso e {0} % para correções já foram descontados da reserva." },
                { "noShip", "É preciso uma nave: o Δv dela limita os modos rápidos. Abra a aba em voo ou no editor." },
                { "colFlight", "Voo" },
                { "mode", "Modo" },
                { "short", "Faltam {0:N0} m/s" },
                { "shortRoute", "Com {0} % para correções faltam {1:N0} m/s, é mostrada a transferência mais barata" },
                { "noReturn", "Não dá para voltar, é mostrada a transferência mais barata" },
                { "overHalf", "A ida custa mais da metade, é mostrada a transferência mais barata" },
                { "noFaster", "Nada claramente mais rápido, é mostrada a transferência mais barata" },
                { "searching", "Procurando uma transferência mais rápida..." },
                { "aeroFast", "Aerofrenagem: a chegada é mais rápida que o normal, a nave pode queimar. O mod não verifica isso." },
                { "legFast", "{0}: transferência rápida, {1} de voo" },
                { "included", "O total depende das opções escolhidas. Incluído: {0}. Não incluído: {1}." },
                { "transfer", "partida, transferência e captura" },
                { "corrections", "correções ({0} % da reserva)" },
            } },
            { Lang.Japanese, new Dictionary<string, string>
            {
                { "fly", "飛行:" }, { "economy", "節約" }, { "fast", "高速" }, { "full", "残量すべて" },
                { "stock", "残量 {0:N0} m/s" },
                { "rule", "モードで変わるのは出発、遷移、捕獲だけです。上昇、着陸、修正用の{0} %は残量から差し引き済みです。" },
                { "noShip", "機体が必要です。高速モードの上限は機体のΔvです。飛行中か組立棟でこのタブを開いてください。" },
                { "colFlight", "飛行時間" },
                { "mode", "モード" },
                { "short", "{0:N0} m/s 不足" },
                { "shortRoute", "修正用の{0} %を残すと{1:N0} m/s不足します。最も安い遷移を表示しています" },
                { "noReturn", "帰りの分が足りません。最も安い遷移を表示しています" },
                { "overHalf", "往路が半分を超えます。最も安い遷移を表示しています" },
                { "noFaster", "目立って速い遷移はありません。最も安い遷移を表示しています" },
                { "searching", "より速い遷移を探しています..." },
                { "aeroFast", "大気ブレーキ: 到着が通常より速く、機体が燃え尽きるおそれがあります。MODは確認しません。" },
                { "legFast", "{0}: 高速遷移、飛行時間 {1}" },
                { "included", "合計は選んだ項目で変わります。含む: {0}。含まない: {1}。" },
                { "transfer", "出発・遷移・捕獲" },
                { "corrections", "修正 (残量の{0} %)" },
            } },
            { Lang.Chinese, new Dictionary<string, string>
            {
                { "fly", "飞行:" }, { "economy", "省油" }, { "fast", "快速" }, { "full", "用尽余量" },
                { "stock", "余量 {0:N0} m/s" },
                { "rule", "模式只改变出发、转移和捕获。上升、着陆以及用于修正的{0} %已从余量中扣除。" },
                { "noShip", "需要飞船: 快速模式受其 Δv 限制。请在飞行中或装配厂里打开此页。" },
                { "colFlight", "飞行时间" },
                { "mode", "模式" },
                { "short", "还差 {0:N0} m/s" },
                { "shortRoute", "留出{0} %用于修正后还差 {1:N0} m/s，显示的是最省的转移" },
                { "noReturn", "不够返程，显示的是最省的转移" },
                { "overHalf", "去程超过一半，显示的是最省的转移" },
                { "noFaster", "没有明显更快的转移，显示的是最省的" },
                { "searching", "正在寻找更快的转移..." },
                { "aeroFast", "大气制动: 到达速度比平常快，飞船可能烧毁。本模组不检查这一点。" },
                { "legFast", "{0}: 快速转移，飞行 {1}" },
                { "included", "合计取决于所选选项。已计入: {0}。未计入: {1}。" },
                { "transfer", "出发、转移和捕获" },
                { "corrections", "修正 (余量的{0} %)" },
            } },
        };
    }
}
