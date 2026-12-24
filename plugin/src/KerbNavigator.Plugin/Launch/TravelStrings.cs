using System.Collections.Generic;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Atlas;
using KerbNavigator.Ui;

namespace KerbNavigator.Launch
{
    /// <summary>
    /// Строки переключателя «Лететь» - одни на «Окна запуска» и «Маршруты» (2026-12-23), на десяти языках. Долю на
    /// запас на ошибки берётся из расчёта (<see cref="DvMargin"/>): написанная цифрами, она разошлась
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

        public static string Format(string key, double first, double second)
        {
            return string.Format(AtlasText.Numbers(AtlasTab.Language), T(key), first, second);
        }

        /// <summary>
        /// Недостача на «Маршрутах». Ниже там строка «Не хватает» без доли на коррекции, и число у неё другое, поэтому доля
        /// названа прямо.
        /// </summary>
        public static string ShortRoute(double shortage)
        {
            return string.Format(AtlasText.Numbers(AtlasTab.Language), T("shortRoute"), null,
                System.Math.Ceiling(shortage));
        }

        /// <summary>Правило режимов.</summary>
        public static string Rule()
        {
            return T("rule");
        }

        private static readonly Dictionary<Lang, Dictionary<string, string>> Table =
            new Dictionary<Lang, Dictionary<string, string>>
        {
            { Lang.English, new Dictionary<string, string>
            {
                { "bum", "Hobo tour" }, { "economy", "Economy" }, { "fast", "Premium" }, { "full", "All in!" },
                { "stock", "Ship has {0:N0} m/s" },
                { "stockWord", "Vessel has" },
                { "shortTotal", "Needs {0:N0} in all, short by {1:N0} m/s" },
                { "rule", "Fares differ only in departure, transfer and capture. Ascent, landing and error correction are already taken off the ship's stock." },
                { "noShip", "Premium and All in! are limited by the ship's Δv: open the tab in flight or in the editor." },
                { "colFlight", "Flight" },
                { "mode", "Fare" },
                { "short", "Short by {0:N0} m/s" },
                { "shortRoute", "With error correction, short by {1:N0} m/s; the cheapest transfer is shown" },
                { "noReturn", "not enough for the way back" },
                { "overHalf", "The way out costs more than half; the cheapest transfer is shown" },
                { "noFaster", "Noticeably faster is not possible; the cheapest transfer is shown" },
                { "searching", "Looking for a faster transfer..." },
                { "aeroFast", "Aerobraking: this arrival is faster than usual, the ship may burn up. The mod does not check that." },
                { "legFast", "{0}: fast transfer, {1} in flight" },
                { "included", "The total depends on the options above. Counted: {0}. Not counted: {1}." },
                { "transfer", "departure, transfer and capture" },
                { "reserve", "Error correction" },
            } },
            { Lang.Russian, new Dictionary<string, string>
            {
                { "bum", "Бомж-тур" }, { "economy", "Эконом" }, { "fast", "Премиум" }, { "full", "На все 100!" },
                { "stock", "Запас {0:N0} м/с" },
                { "stockWord", "У ракеты" },
                { "shortTotal", "Всего нужно {0:N0}, не хватит {1:N0} м/с" },
                { "rule", "Тарифы отличаются только отлётом, перелётом и захватом. Взлёт, посадка и коррекция ошибок уже вычтены из запаса корабля." },
                { "noShip", "Премиум и «На все 100!» считаются по запасу Δv корабля: откройте вкладку в полёте или в ангаре." },
                { "colFlight", "В пути" },
                { "mode", "Тариф" },
                { "short", "Не хватит {0:N0} м/с" },
                { "shortRoute", "С коррекцией ошибок не хватит {1:N0} м/с, показан экономный перелёт" },
                { "noReturn", "на обратный путь не хватит" },
                { "overHalf", "Дорога туда дороже половины, показан экономный перелёт" },
                { "noFaster", "Заметно быстрее не долететь, показан экономный перелёт" },
                { "searching", "Ищу перелёт быстрее..." },
                { "aeroFast", "Аэроторможение: прилёт быстрее обычного, корабль может сгореть. Мод это не проверяет." },
                { "legFast", "{0}: быстрый перелёт, в пути {1}" },
                { "included", "Итог зависит от выбранных опций. Учтено: {0}. Не учтено: {1}." },
                { "transfer", "отлёт, перелёт и захват" },
                { "reserve", "Коррекция ошибок" },
            } },
            { Lang.Polish, new Dictionary<string, string>
            {
                { "bum", "Dziad-tour" }, { "economy", "Ekonom" }, { "fast", "Premium" }, { "full", "Na maksa!" },
                { "stock", "Zapas {0:N0} m/s" },
                { "stockWord", "Rakieta ma" },
                { "shortTotal", "Potrzeba {0:N0}, zabraknie {1:N0} m/s" },
                { "rule", "Taryfy różnią się tylko odlotem, przelotem i przechwyceniem. Start, lądowanie i korekta błędów są już odjęte od zapasu statku." },
                { "noShip", "Premium i „Na maksa!” zależą od zapasu Δv statku: otwórz kartę w locie lub w hangarze." },
                { "colFlight", "W drodze" },
                { "mode", "Taryfa" },
                { "short", "Zabraknie {0:N0} m/s" },
                { "shortRoute", "Z korektą błędów brakuje {1:N0} m/s; pokazany najtańszy przelot" },
                { "noReturn", "nie wystarczy na powrót" },
                { "overHalf", "Droga tam kosztuje ponad połowę, pokazano najtańszy przelot" },
                { "noFaster", "Wyraźnie szybciej się nie da, pokazano najtańszy przelot" },
                { "searching", "Szukam szybszego przelotu..." },
                { "aeroFast", "Hamowanie aerodynamiczne: przylot jest szybszy niż zwykle, statek może spłonąć. Mod tego nie sprawdza." },
                { "legFast", "{0}: szybki przelot, w drodze {1}" },
                { "included", "Suma zależy od wybranych opcji. Wliczono: {0}. Nie wliczono: {1}." },
                { "transfer", "odlot, przelot i przechwycenie" },
                { "reserve", "Korekta błędów" },
            } },
            { Lang.German, new Dictionary<string, string>
            {
                { "bum", "Pennertour" }, { "economy", "Economy" }, { "fast", "Premium" }, { "full", "Volle Pulle!" },
                { "stock", "Vorrat {0:N0} m/s" },
                { "stockWord", "Rakete hat" },
                { "shortTotal", "Nötig {0:N0}, es fehlen {1:N0} m/s" },
                { "rule", "Die Tarife unterscheiden sich nur bei Abflug, Transfer und Einfangen. Aufstieg, Landung und eine Fehlerkorrektur sind vom Vorrat schon abgezogen." },
                { "noShip", "Premium und „Volle Pulle!“ hängen vom Δv des Schiffs ab: Öffne den Reiter im Flug oder im Editor." },
                { "colFlight", "Flugzeit" },
                { "mode", "Tarif" },
                { "short", "Es fehlen {0:N0} m/s" },
                { "shortRoute", "Mit Fehlerkorrektur fehlen {1:N0} m/s; gezeigt ist der billigste Transfer" },
                { "noReturn", "reicht nicht für den Rückweg" },
                { "overHalf", "Der Hinweg kostet mehr als die Hälfte, gezeigt wird der günstigste Transfer" },
                { "noFaster", "Merklich schneller geht es nicht, gezeigt wird der günstigste Transfer" },
                { "searching", "Schnellerer Transfer wird gesucht..." },
                { "aeroFast", "Aerobremsung: Die Ankunft ist schneller als üblich, das Schiff kann verglühen. Die Mod prüft das nicht." },
                { "legFast", "{0}: schneller Transfer, Flugzeit {1}" },
                { "included", "Die Summe hängt von den gewählten Optionen ab. Enthalten: {0}. Nicht enthalten: {1}." },
                { "transfer", "Abflug, Transfer und Einfangen" },
                { "reserve", "Fehlerkorrektur" },
            } },
            { Lang.French, new Dictionary<string, string>
            {
                { "bum", "Plan clodo" }, { "economy", "Éco" }, { "fast", "Premium" }, { "full", "À fond !" },
                { "stock", "Réserve {0:N0} m/s" },
                { "stockWord", "La fusée a" },
                { "shortTotal", "Il faut {0:N0}, il manque {1:N0} m/s" },
                { "rule", "Les tarifs ne diffèrent que par le départ, le transfert et la capture. L'ascension, l'atterrissage et une correction d'erreurs sont déjà déduits de la réserve." },
                { "noShip", "Premium et « À fond ! » dépendent du Δv du vaisseau : ouvrez l'onglet en vol ou dans l'éditeur." },
                { "colFlight", "Vol" },
                { "mode", "Tarif" },
                { "short", "Il manque {0:N0} m/s" },
                { "shortRoute", "Avec la correction d'erreurs, il manque {1:N0} m/s ; le transfert le moins cher est affiché" },
                { "noReturn", "pas assez pour le retour" },
                { "overHalf", "L'aller coûte plus de la moitié, le transfert le moins cher est affiché" },
                { "noFaster", "Pas de transfert nettement plus rapide, le moins cher est affiché" },
                { "searching", "Recherche d'un transfert plus rapide..." },
                { "aeroFast", "Aérofreinage : l'arrivée est plus rapide que d'habitude, le vaisseau peut brûler. Le mod ne le vérifie pas." },
                { "legFast", "{0} : transfert rapide, {1} de vol" },
                { "included", "Le total dépend des options choisies. Compté : {0}. Non compté : {1}." },
                { "transfer", "départ, transfert et capture" },
                { "reserve", "Correction d'erreurs" },
            } },
            { Lang.Spanish, new Dictionary<string, string>
            {
                { "bum", "Plan cutre" }, { "economy", "Turista" }, { "fast", "Premium" }, { "full", "¡A tope!" },
                { "stock", "Reserva {0:N0} m/s" },
                { "stockWord", "El cohete tiene" },
                { "shortTotal", "Hacen falta {0:N0}, faltan {1:N0} m/s" },
                { "rule", "Las tarifas solo difieren en la salida, el traslado y la captura. El ascenso, el aterrizaje y la corrección de errores ya están descontados de la reserva." },
                { "noShip", "Premium y «¡A tope!» dependen del Δv de la nave: abre la pestaña en vuelo o en el editor." },
                { "colFlight", "Vuelo" },
                { "mode", "Tarifa" },
                { "short", "Faltan {0:N0} m/s" },
                { "shortRoute", "Con la corrección de errores faltan {1:N0} m/s; se muestra el traslado más barato" },
                { "noReturn", "no alcanza para volver" },
                { "overHalf", "La ida cuesta más de la mitad, se muestra el traslado más barato" },
                { "noFaster", "No hay nada claramente más rápido, se muestra el traslado más barato" },
                { "searching", "Buscando un traslado más rápido..." },
                { "aeroFast", "Aerofrenado: la llegada es más rápida de lo normal y la nave puede quemarse. El mod no lo comprueba." },
                { "legFast", "{0}: traslado rápido, {1} de vuelo" },
                { "included", "El total depende de las opciones elegidas. Incluido: {0}. No incluido: {1}." },
                { "transfer", "salida, traslado y captura" },
                { "reserve", "Corrección de errores" },
            } },
            { Lang.Italian, new Dictionary<string, string>
            {
                { "bum", "Da barbone" }, { "economy", "Economy" }, { "fast", "Premium" }, { "full", "A tutta!" },
                { "stock", "Riserva {0:N0} m/s" },
                { "stockWord", "Il razzo ha" },
                { "shortTotal", "Servono {0:N0}, mancano {1:N0} m/s" },
                { "rule", "Le tariffe differiscono solo per partenza, trasferimento e cattura. Ascesa, atterraggio e la correzione degli errori sono già sottratti dalla riserva." },
                { "noShip", "Premium e «A tutta!» dipendono dal Δv della nave: apri la scheda in volo o nell'editor." },
                { "colFlight", "Volo" },
                { "mode", "Tariffa" },
                { "short", "Mancano {0:N0} m/s" },
                { "shortRoute", "Con la correzione degli errori mancano {1:N0} m/s; è mostrato il trasferimento più economico" },
                { "noReturn", "non basta per il ritorno" },
                { "overHalf", "L'andata costa più della metà, è mostrato il trasferimento più economico" },
                { "noFaster", "Non c'è nulla di nettamente più veloce, è mostrato il trasferimento più economico" },
                { "searching", "Cerco un trasferimento più veloce..." },
                { "aeroFast", "Aerofrenata: l'arrivo è più veloce del solito, la nave può bruciare. La mod non lo controlla." },
                { "legFast", "{0}: trasferimento veloce, {1} di volo" },
                { "included", "Il totale dipende dalle opzioni scelte. Incluso: {0}. Non incluso: {1}." },
                { "transfer", "partenza, trasferimento e cattura" },
                { "reserve", "Correzione degli errori" },
            } },
            { Lang.Portuguese, new Dictionary<string, string>
            {
                { "bum", "Mochileiro" }, { "economy", "Econômica" }, { "fast", "Premium" }, { "full", "Com tudo!" },
                { "stock", "Reserva {0:N0} m/s" },
                { "stockWord", "O foguete tem" },
                { "shortTotal", "São precisos {0:N0}, faltam {1:N0} m/s" },
                { "rule", "As tarifas mudam só a partida, a transferência e a captura. Subida, pouso e a correção de erros já foram descontados da reserva." },
                { "noShip", "Premium e «Com tudo!» dependem do Δv da nave: abra a aba em voo ou no editor." },
                { "colFlight", "Voo" },
                { "mode", "Tarifa" },
                { "short", "Faltam {0:N0} m/s" },
                { "shortRoute", "Com a correção de erros faltam {1:N0} m/s; mostrada a transferência mais barata" },
                { "noReturn", "não dá para voltar" },
                { "overHalf", "A ida custa mais da metade, é mostrada a transferência mais barata" },
                { "noFaster", "Nada claramente mais rápido, é mostrada a transferência mais barata" },
                { "searching", "Procurando uma transferência mais rápida..." },
                { "aeroFast", "Aerofrenagem: a chegada é mais rápida que o normal, a nave pode queimar. O mod não verifica isso." },
                { "legFast", "{0}: transferência rápida, {1} de voo" },
                { "included", "O total depende das opções escolhidas. Incluído: {0}. Não incluído: {1}." },
                { "transfer", "partida, transferência e captura" },
                { "reserve", "Correção de erros" },
            } },
            { Lang.Japanese, new Dictionary<string, string>
            {
                { "bum", "貧乏旅行" }, { "economy", "エコノミー" }, { "fast", "プレミアム" }, { "full", "全力！" },
                { "stock", "残量 {0:N0} m/s" },
                { "stockWord", "機体の Δv" },
                { "shortTotal", "必要 {0:N0}、不足 {1:N0} m/s" },
                { "rule", "料金プランで変わるのは出発、遷移、捕獲だけです。上昇、着陸、誤差修正は残量から差し引き済みです。" },
                { "noShip", "プレミアムと「全力！」は機体のΔvで決まります。飛行中か組立棟でこのタブを開いてください。" },
                { "colFlight", "飛行時間" },
                { "mode", "プラン" },
                { "short", "{0:N0} m/s 不足" },
                { "shortRoute", "誤差修正を含めると{1:N0} m/s不足です。最も安い遷移を表示しています" },
                { "noReturn", "帰りの分が足りません" },
                { "overHalf", "往路が半分を超えます。最も安い遷移を表示しています" },
                { "noFaster", "目立って速い遷移はありません。最も安い遷移を表示しています" },
                { "searching", "より速い遷移を探しています..." },
                { "aeroFast", "大気ブレーキ: 到着が通常より速く、機体が燃え尽きるおそれがあります。MODは確認しません。" },
                { "legFast", "{0}: 高速遷移、飛行時間 {1}" },
                { "included", "合計は選んだ項目で変わります。含む: {0}。含まない: {1}。" },
                { "transfer", "出発・遷移・捕獲" },
                { "reserve", "誤差修正" },
            } },
            { Lang.Chinese, new Dictionary<string, string>
            {
                { "bum", "穷游" }, { "economy", "经济舱" }, { "fast", "豪华舱" }, { "full", "梭哈！" },
                { "stock", "余量 {0:N0} m/s" },
                { "stockWord", "火箭可用" },
                { "shortTotal", "共需 {0:N0}，还差 {1:N0} m/s" },
                { "rule", "各档只在出发、转移和捕获上不同。上升、着陆和误差修正已从飞船余量中扣除。" },
                { "noShip", "豪华舱和「梭哈！」取决于飞船的 Δv。请在飞行中或装配厂里打开此页。" },
                { "colFlight", "飞行时间" },
                { "mode", "票价" },
                { "short", "还差 {0:N0} m/s" },
                { "shortRoute", "计入误差修正后还差 {1:N0} m/s；显示最省的转移" },
                { "noReturn", "不够返程" },
                { "overHalf", "去程超过一半，显示的是最省的转移" },
                { "noFaster", "没有明显更快的转移，显示的是最省的" },
                { "searching", "正在寻找更快的转移..." },
                { "aeroFast", "大气制动: 到达速度比平常快，飞船可能烧毁。本模组不检查这一点。" },
                { "legFast", "{0}: 快速转移，飞行 {1}" },
                { "included", "合计取决于所选选项。已计入: {0}。未计入: {1}。" },
                { "transfer", "出发、转移和捕获" },
                { "reserve", "误差修正" },
            } },
        };
    }
}
