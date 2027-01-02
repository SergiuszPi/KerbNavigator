using System.Collections.Generic;
using KerbNavigator.Ui;

namespace KerbNavigator.Launch
{
    /// <summary>
    /// Справка вкладки Kerb Window Finder - на десяти языках окна (добавлена
    /// 2026-10-26). Русская - исходная, остальные - переводы. Раздел о том,
    /// почему игра называет другую дату, - после вопроса автора о
    /// Мохо. Разделы о построении узла, коррекции и исполнении переехали в
    /// справку Kerb Maneuvers (2026-10-29); здесь вместо них - куда ведёт
    /// «Построить манёвр». Об «Откуда» по телу аппарата и о том, какое окно в
    /// заголовке, - с 2026-11-01. О зелёных названиях посещённых тел было с
    /// 2026-10-30 по 2026-11-02: названия больше не зелёные. Об окнах планеты в
    /// списке спутника, об открытом окне первым в заголовке и об окнах от Кербина
    /// - с 2026-11-04.
    /// </summary>
    internal static class LaunchHelp
    {
        public static readonly Dictionary<Lang, HelpSection[]> Texts = new Dictionary<Lang, HelpSection[]>
        {
            { Lang.Russian, new[] {
                new HelpSection("Что такое пусковое окно",
                    "Время, когда перелёт к планете дешевле всего: планеты встали удачно. Вкладка находит "
                    + "ближайшее окно к каждому соседу тела отлёта по настоящим орбитам из игры. «Окно через» - "
                    + "отсчёт до лучшего момента отлёта. Окно открыто, пока цена не дороже лучшей больше чем на "
                    + "10%; тогда отсчёт зелёный. "
                    + "Строка с названием планеты говорит то, что общее у всех её тарифов: сколько ещё открыто окно, через сколько будет самый низкий Δv и чего не хватает. "
                    + "В заголовке окна, при любой вкладке, - сначала открытое окно списка; из открытых, а если "
                    + "открытых нет, то из всех - то, чей лучший момент ближе всего к "
                    + "«сейчас», прошёл он или впереди; в пределах суток - то, что закроется раньше. В подробностях - и когда откроется следующее окно, и во что оно обойдётся."),
                new HelpSection(TravelHelp.ModesTitle(Lang.Russian), TravelHelp.Modes(Lang.Russian)),
                new HelpSection(TravelHelp.IncludedTitle(Lang.Russian), TravelHelp.Included(Lang.Russian)),
                new HelpSection("Бомж-тур",
                    "Если в пределах года есть окно дешевле ближайшего хотя бы на 300 м/с (разгон вместе с торможением), под планетой есть строка «Бомж-тур»: когда отлёт, сколько в пути и сколько стоит. Щелчок по ней показывает это окно в «Откуда - куда», и «Построить манёвр» ставит узел на него; щелчок по строке планеты возвращает ближайшее. Чаще всего такая строка бывает у Мохо. Дешёвые окна досчитываются после ближайших, поэтому появляются чуть позже."),
                new HelpSection("Контракты у планеты",
                    "Значок листа с числом рядом с названием - принятые контракты, связанные с этой планетой или с её "
                    + "спутниками. Щелчок по нему открывает вкладку «Контракты» только с ними. Значка нет - таких "
                    + "контрактов нет; есть они только в карьере."
                    + " Если контракты есть у планеты из строки в заголовке окна, тот же значок стоит и там; щёлкать - по значку в списке."),
                new HelpSection("Как считается",
                    "Старт - круговая орбита с наклонением 0° на высоте низкой орбиты тела отлёта: у Кербина "
                    + "80 км. Цена - разгон вместе с поворотом плоскости к направлению на цель и торможение на "
                    + "низкую орбиту цели. Δv в списке - сумма обоих. У цели с атмосферой большую часть "
                    + "торможения может взять аэроторможение."),
                new HelpSection("Откуда - куда",
                    "По умолчанию «Откуда» - тело, у которого сейчас аппарат, вне полёта - родная планета: перешёл "
                    + "аппарат к другому телу - «Откуда» за ним, а выбранное вручную держится, пока тело то же. На "
                    + "орбите вокруг солнца «Откуда» не меняется; долетел аппарат до «Куда» - оно пустеет. "
                    + "Кнопки формы выбирают любые два тела, клик по строке списка - цель. «Откуда» задаёт и список: с "
                    + "Кербина в нём остальные планеты, с Муны - Минмус и за ним окна Кербина к планетам, с Айка, у "
                    + "которого соседей нет, - окна Дюны. Спутник летит вместе с планетой, поэтому окно к другой планете "
                    + "задаёт она, а цена в такой строке - весь путь с орбиты старта, как «Всего» в подробностях. "
                    + "Если «откуда» или «куда» - спутник, окно задают их планеты: с Муны на Айк - "
                    + "Кербин и Дюна. Цена тогда считается как на вкладке «Маршруты» - тем же маршрутом по карте Δv, а "
                    + "перелёт между планетами - по этому окну, - и строки совпадают до м/с. Если карта Δv ведёт к "
                    + "спутнику с вытянутой орбиты планеты - перицентр на низкой высоте, апоцентр у края сферы "
                    + "влияния, - захват у планеты на неё, а не на низкую. С Кербина на Лейт строки - «Захват: Джул», "
                    + "«Переход: Джул → Лейт», «Захват: Лейт»; тормозить на низкую орбиту Джула незачем - это лишние "
                    + "сотни м/с. Коррекция наклонения сворачивается в захват у того же тела, и цена тогда - "
                    + "диапазоном. Между планетой и её спутником окна нет: лететь можно с любого витка."),
                new HelpSection("Окна от Кербина",
                    "Рядом с заголовком «Окна запуска» - переключатель «Показать окна от Кербина». Он виден, пока "
                    + "«Откуда» - не Кербин, и по умолчанию выключен. Включённый считает всю вкладку так, будто «Откуда» "
                    + "- Кербин: строки списка, цены, подробности и отсчёт в заголовке окна. Если в «Куда» был Кербин, "
                    + "на это время оно пустеет. Выключенный возвращает прежние «Откуда» и «Куда». Выбор другого "
                    + "«Откуда» в форме его выключает."),
                new HelpSection("Построить манёвр",
                    "Кнопка под подробностями открывает вкладку «Манёвры» - «Построить манёвр», «Переход к другой "
                    + "планете» - с той же парой тел и сразу ставит там узел разгона в это окно, если аппарат в полёте на "
                    + "орбите тела отлёта. Там же - «Исправить траекторию» после разгона и «Выполнить манёвр». Вне полёта "
                    + "кнопка бледная: узлы есть только у летящего аппарата. "
                    + "С орбиты спутника кнопка ставит один узел или два, что дешевле. Цена в списке и подробностях - "
                    + "по этому же плану. Нет аппарата на орбите спутника - план от низкой круговой орбиты 0°. Пока план "
                    + "считается или не получился, у цены звёздочка: это оценка по карте Δv. Вкладка «Маршруты» считает "
                    + "так же."),
                new HelpSection("Почему игра называет другую дату",
                    "Игра ищет самый дешёвый разгон, а вкладка - самую дешёвую сумму разгона и торможения. Для "
                    + "большинства планет это одна дата, но у вытянутых и наклонённых орбит, как у Мохо, дешёвый "
                    + "разгон часто оборачивается дорогим торможением. Поэтому в подробностях оба окна: по сумме и "
                    + "только по разгону, как у игры."),
                new HelpSection("Чего вкладка не считает",
                    "Гравитационные манёвры и отдельный поворот плоскости посреди перелёта: у наклонённых "
                    + "орбит, как у Мохо, он бывает дешевле поворота при разгоне. И длительность разгона: узел, "
                    + "как и в самой игре, - мгновенный импульс."),
            } },
            { Lang.English, new[] {
                new HelpSection("What a launch window is",
                    "The time when a transfer to a planet is cheapest because the planets are well placed. The "
                    + "tab finds the nearest window to each neighbour of the departure body, using the real orbits "
                    + "from your game. “Window in” counts down to the best departure moment. A window is open while "
                    + "the cost is within 10% of the best; the countdown is then green. "
                    + "The line with the planet's name says what all its fares share: how long the window stays open, when the lowest Δv comes and what you are short of. "
                    + "The window title, on every tab, shows an open window of the list first; among the open ones, "
                    + "or among all if none is open, the one whose best moment is closest to now, "
                    + "past or ahead; within a day of each other, the one that closes first. The details also show "
                    + "when the next "
                    + "window opens and what it costs."),
                new HelpSection(TravelHelp.ModesTitle(Lang.English), TravelHelp.Modes(Lang.English)),
                new HelpSection(TravelHelp.IncludedTitle(Lang.English), TravelHelp.Included(Lang.English)),
                new HelpSection("Hobo tour",
                    "If within a year there is a window cheaper than the nearest by at least 300 m/s (ejection together with braking), a “Hobo tour” row appears under the planet: when to leave, the flight time and the cost. Clicking it shows that window under “From - to”, and “Build maneuver” places the node for it; clicking the planet line brings the nearest one back. Moho is where this row shows up most. Cheaper windows are searched after the nearest ones, so they appear a little later."),
                new HelpSection("Contracts at a planet",
                    "The sheet icon with a number next to a name means accepted contracts tied to that planet or to its "
                    + "moons. Click it to open the \"Contracts\" tab with just those. No icon means there are none; "
                    + "contracts exist only in career mode."
                    + " When the planet in the window title line has contracts, the same icon is shown there; click the one in the list."),
                new HelpSection("How it is counted",
                    "The start is a circular orbit inclined 0° at the low orbit altitude of the departure body: "
                    + "80 km for Kerbin. The cost is the ejection burn together with the plane change toward the "
                    + "target, plus braking into low orbit at the target. Δv in the list is the sum of both. At a "
                    + "target with an atmosphere, aerobraking can take most of the braking."),
                new HelpSection("From - to",
                    "By default “From” is the body the vessel is at now, or the home planet outside flight: when "
                    + "the vessel moves on to another body, “From” follows it, and a body picked by hand stays while "
                    + "the body is the same. In orbit around the sun “From” does not change; once the vessel reaches "
                    + "“To”, that field clears. "
                    + "The form buttons pick any two bodies; clicking a list row picks the target. “From” also sets "
                    + "the list: from Kerbin it shows the other planets, from the Mun Minmus and then Kerbin's windows "
                    + "to the planets, from Ike, which has no neighbours, Duna's windows. A moon travels with its "
                    + "planet, so the planet sets the window to another planet, and the cost in such a row is the "
                    + "whole way from the start orbit, the same as “Total” in the details. "
                    + "If “from” or “to” is a moon, the window is set by their "
                    + "planets: from the Mun to Ike, by Kerbin and Duna. The cost is then counted as in "
                    + "Path Finder - along the same route on the Δv map, with the transfer between the planets by this "
                    + "window - and the rows match it to the m/s. Where the Δv map reaches a moon from a stretched "
                    + "orbit of its planet - periapsis at low altitude, apoapsis at the edge of the sphere of "
                    + "influence - the capture at the planet is into that orbit, not a low one. From Kerbin to Laythe "
                    + "the rows are “Capture: Jool”, “Transfer: Jool → Laythe”, “Capture: Laythe”; braking into low "
                    + "Jool orbit would cost hundreds of m/s for nothing. A plane change goes into the capture at the "
                    + "same body, and the cost is then a range. Between a planet and its moon there is no window: any "
                    + "orbit will do."),
                new HelpSection("Windows from Kerbin",
                    "Next to the “Launch windows” heading there is the “Show windows from Kerbin” switch. It is visible "
                    + "while “From” is not Kerbin and is off by default. When on, the whole tab counts as if “From” were "
                    + "Kerbin: the list rows, the costs, the details and the countdown in the window title. If “To” was "
                    + "Kerbin, it stays empty for that time. Turning the switch off brings back the previous “From” and "
                    + "“To”. Picking another “From” in the form turns it off."),
                new HelpSection("Build maneuver",
                    "The button under the details opens the Maneuvers tab - “Build maneuver”, “Transfer to another "
                    + "planet” - with the same pair of bodies and at once puts the ejection node for this window there, if "
                    + "the vessel is in flight in orbit around the departure body. “Fix trajectory” after the burn and "
                    + "“Execute maneuver” are there too. Outside flight the button is pale: only a flying vessel has nodes. "
                    + "From a moon's orbit the button sets one node or two, whichever is cheaper. The price in the list and "
                    + "the details follows that same plan. Without a vessel orbiting that moon, the plan starts from a low "
                    + "circular orbit, inclination 0°. While it is being computed, or if none comes out, the price has an "
                    + "asterisk: an estimate from the Δv map. Path Finder costs it the same way."),
                new HelpSection("Why the game gives another date",
                    "The game looks for the cheapest ejection, the tab for the cheapest sum of ejection and braking. "
                    + "For most planets it is the same date, but with stretched and inclined orbits like Moho's, a "
                    + "cheap ejection often leads to expensive braking. That is why the details show both windows: "
                    + "by the sum, and by the ejection only, as the game does."),
                new HelpSection("What the tab does not count",
                    "Gravity assists and a separate plane change midway through the transfer: with inclined "
                    + "orbits like Moho's it can be cheaper than turning the plane during the ejection. Nor the "
                    + "burn duration: the node, as in the game itself, is an instant impulse."),
            } },
            { Lang.Polish, new[] {
                new HelpSection("Czym jest okno startowe",
                    "To czas, gdy przelot do planety jest najtańszy, bo planety dobrze się ustawiły. Karta "
                    + "znajduje najbliższe okno do każdego sąsiada ciała startowego, licząc na prawdziwych "
                    + "orbitach z gry. „Okno za” odlicza czas do najlepszego momentu startu. Okno jest otwarte, "
                    + "dopóki koszt nie przekracza najlepszego o więcej niż 10%; odliczanie jest wtedy zielone. "
                    + "Wiersz z nazwą planety mówi to, co wspólne dla jej taryf: jak długo okno jeszcze potrwa, za ile będzie najniższe Δv i czego brakuje. "
                    + "W tytule okna, na każdej karcie, widać najpierw otwarte okno z listy; spośród otwartych, a gdy "
                    + "żadne nie jest otwarte, spośród wszystkich - to, którego najlepszy moment jest "
                    + "najbliżej „teraz” - minął czy jest przed nami; przy różnicy poniżej doby - to, które "
                    + "zamknie się pierwsze. Szczegóły pokazują "
                    + "też, kiedy otworzy się następne okno i ile będzie kosztować."),
                new HelpSection(TravelHelp.ModesTitle(Lang.Polish), TravelHelp.Modes(Lang.Polish)),
                new HelpSection(TravelHelp.IncludedTitle(Lang.Polish), TravelHelp.Included(Lang.Polish)),
                new HelpSection("Dziad-tour",
                    "Jeśli w ciągu roku jest okno tańsze od najbliższego o co najmniej 300 m/s (rozpęd razem z hamowaniem), pod planetą pojawia się wiersz „Dziad-tour”: kiedy odlot, ile trwa przelot i ile kosztuje. Kliknięcie pokazuje to okno w „Skąd - dokąd”, a „Zbuduj manewr” stawia na nie węzeł; kliknięcie wiersza planety przywraca najbliższe. Najczęściej zdarza się to przy Moho. Tańsze okna liczone są po najbliższych, więc pojawiają się trochę później."),
                new HelpSection("Kontrakty przy planecie",
                    "Ikona kartki z liczbą obok nazwy to przyjęte kontrakty związane z tą planetą lub z jej księżycami. "
                    + "Kliknięcie otwiera kartę „Kontrakty” tylko z nimi. Brak ikony - nie ma takich kontraktów; "
                    + "kontrakty są tylko w trybie kariery."
                    + " Jeśli planeta z wiersza w tytule okna ma kontrakty, ta sama ikona jest i tam; klika się tę na liście."),
                new HelpSection("Jak to liczymy",
                    "Start z orbity kołowej o nachyleniu 0° na wysokości niskiej orbity ciała startowego: dla "
                    + "Kerbinu 80 km. Koszt to ucieczka razem ze zmianą płaszczyzny w stronę celu plus hamowanie "
                    + "na niską orbitę celu. Δv na liście to suma obu. Przy celu z atmosferą hamowanie "
                    + "aerodynamiczne może przejąć większość hamowania."),
                new HelpSection("Skąd - dokąd",
                    "Domyślnie „Skąd” to ciało, przy którym jest teraz statek, a poza lotem - planeta macierzysta: "
                    + "gdy statek przejdzie do innego ciała, „Skąd” idzie za nim, a ciało wybrane ręcznie zostaje, "
                    + "dopóki ciało jest to samo. Na orbicie wokół słońca „Skąd” się nie zmienia; gdy statek doleci "
                    + "do „Dokąd”, to pole się czyści. "
                    + "Przyciski formularza wybierają dowolne dwa ciała, kliknięcie wiersza listy wybiera cel. „Skąd” "
                    + "ustala też listę: z Kerbinu są na niej pozostałe planety, z Muna Minmus, a za nim okna Kerbinu "
                    + "do planet, z Ike, który nie ma sąsiadów, okna Duny. Księżyc leci razem z planetą, więc okno do "
                    + "innej planety wyznacza ona, a koszt w takim wierszu to cała droga z orbity startowej, tak samo "
                    + "jak „Razem” w szczegółach. "
                    + "Jeśli „skąd” albo „dokąd” to księżyc, okno "
                    + "wyznaczają ich planety: z Muna na Ike - Kerbin i Duna. Koszt liczony jest wtedy jak na karcie "
                    + "„Trasy” - tą samą trasą po mapie Δv, a przelot między planetami według tego okna - i wiersze "
                    + "zgadzają się co do m/s. Jeśli mapa Δv prowadzi do księżyca z wydłużonej orbity planety - "
                    + "perycentrum na niskiej wysokości, apocentrum przy granicy strefy wpływu - przechwycenie przy "
                    + "planecie jest na tę orbitę, a nie na niską. Z Kerbinu na Laythe wiersze to „Przechwycenie: "
                    + "Jool”, „Przelot: Jool → Laythe”, „Przechwycenie: Laythe”; hamowanie na niską orbitę Joola "
                    + "kosztowałoby setki m/s na darmo. Zmiana płaszczyzny wchodzi do przechwycenia przy tym samym "
                    + "ciele, i koszt jest wtedy zakresem. Między planetą a jej księżycem okna nie ma: można lecieć z "
                    + "każdej orbity."),
                new HelpSection("Okna z Kerbinu",
                    "Obok nagłówka „Okna startowe” jest przełącznik „Pokaż okna z Kerbinu”. Widać go, dopóki „Skąd” to "
                    + "nie Kerbin; domyślnie jest wyłączony. Włączony liczy całą kartę tak, jakby „Skąd” było Kerbinem: "
                    + "wiersze listy, koszty, szczegóły i odliczanie w tytule okna. Jeśli w „Dokąd” był Kerbin, na ten "
                    + "czas pole jest puste. Wyłączenie przywraca poprzednie „Skąd” i „Dokąd”. Wybranie innego „Skąd” "
                    + "w formularzu wyłącza przełącznik."),
                new HelpSection("Zbuduj manewr",
                    "Przycisk pod szczegółami otwiera kartę „Manewry” - „Zbuduj manewr”, „Przelot na inną planetę” - z "
                    + "tą samą parą ciał i od razu stawia tam węzeł ucieczki dla tego okna, jeśli statek jest w locie na "
                    + "orbicie ciała startowego. Tam też są „Popraw trajektorię” po impulsie i „Wykonaj manewr”. Poza lotem "
                    + "przycisk jest blady: węzły ma tylko lecący statek. "
                    + "Z orbity księżyca przycisk ustawia jeden węzeł lub dwa, co taniej. Cena na liście i w szczegółach "
                    + "pochodzi z tego samego planu. Bez statku na orbicie księżyca plan startuje z niskiej orbity kołowej "
                    + "0°. Gdy plan jest liczony albo nie wyszedł, przy cenie jest gwiazdka: to oszacowanie z mapy Δv. "
                    + "Karta „Trasy” liczy tak samo."),
                new HelpSection("Dlaczego gra podaje inną datę",
                    "Gra szuka najtańszej ucieczki, a karta najtańszej sumy ucieczki i hamowania. Dla większości "
                    + "planet to ta sama data, ale przy wydłużonych i nachylonych orbitach, jak u Moho, tania "
                    + "ucieczka często oznacza drogie hamowanie. Dlatego szczegóły pokazują oba okna: według sumy "
                    + "i według samej ucieczki, jak w grze."),
                new HelpSection("Czego karta nie liczy",
                    "Asysty grawitacyjnej i osobnej zmiany płaszczyzny w trakcie przelotu: przy nachylonych "
                    + "orbitach, jak u Moho, bywa ona tańsza niż zmiana płaszczyzny przy ucieczce. Ani czasu "
                    + "trwania odpalenia: węzeł, jak w samej grze, to impuls natychmiastowy."),
            } },
            { Lang.German, new[] {
                new HelpSection("Was ein Startfenster ist",
                    "Die Zeit, in der ein Transfer zu einem Planeten am billigsten ist, weil die Planeten günstig "
                    + "stehen. Der Reiter findet das nächste Fenster zu jedem Nachbarn des Startkörpers, mit den "
                    + "echten Umlaufbahnen aus deinem Spiel. „Fenster in“ zählt bis zum besten Startmoment "
                    + "herunter. Ein Fenster ist offen, solange die Kosten höchstens 10% über den besten liegen; "
                    + "der Countdown ist dann grün. "
                    + "Die Zeile mit dem Planetennamen nennt, was für alle Tarife gilt: wie lange das Fenster noch offen ist, wann das niedrigste Δv kommt und was fehlt. "
                    + "Im Fenstertitel steht auf jedem Reiter zuerst ein offenes Fenster der Liste; unter den offenen, "
                    + "oder unter allen, wenn keines offen ist, das, dessen bester Moment am "
                    + "nächsten an „jetzt“ liegt, vorbei oder voraus; liegen sie weniger als einen Tag "
                    + "auseinander, das, das zuerst schließt. Die Details zeigen auch, wann das nächste Fenster öffnet und was es kostet."),
                new HelpSection(TravelHelp.ModesTitle(Lang.German), TravelHelp.Modes(Lang.German)),
                new HelpSection(TravelHelp.IncludedTitle(Lang.German), TravelHelp.Included(Lang.German)),
                new HelpSection("Pennertour",
                    "Gibt es innerhalb eines Jahres ein Fenster, das mindestens 300 m/s billiger ist als das nächste (Fluchtmanöver samt Bremsen), steht unter dem Planeten die Zeile „Pennertour“: Abflug, Flugzeit und Kosten. Ein Klick zeigt dieses Fenster unter „Von - nach“, und „Manöver bauen“ setzt den Knoten dafür; ein Klick auf die Planetenzeile holt das nächste zurück. Am häufigsten ist das bei Moho. Billigere Fenster werden nach den nächsten gesucht und erscheinen etwas später."),
                new HelpSection("Verträge am Planeten",
                    "Das Blattsymbol mit Zahl neben einem Namen steht für angenommene Verträge zu diesem Planeten oder "
                    + "seinen Monden. Ein Klick öffnet den Reiter \"Verträge\" nur mit diesen. Kein Symbol - es gibt "
                    + "keine; Verträge gibt es nur im Karrieremodus."
                    + " Hat der Planet in der Titelzeile des Fensters Verträge, steht dasselbe Symbol auch dort; geklickt wird das in der Liste."),
                new HelpSection("Wie gerechnet wird",
                    "Start aus einer Kreisbahn mit 0° Inklination in der Höhe des niedrigen Orbits des "
                    + "Startkörpers: 80 km bei Kerbin. Die Kosten sind das Fluchtmanöver samt Ebenenwechsel in "
                    + "Richtung Ziel plus das Bremsen in einen niedrigen Orbit am Ziel. Δv in der Liste ist die "
                    + "Summe von beidem. Hat das Ziel eine Atmosphäre, kann Aerobremsen den Großteil des Bremsens "
                    + "übernehmen."),
                new HelpSection("Von - nach",
                    "Standardmäßig ist „Von“ der Körper, bei dem das Fahrzeug gerade ist, außerhalb des Flugs der "
                    + "Heimatplanet: wechselt das Fahrzeug zu einem anderen Körper, folgt „Von“ ihm, und ein von Hand "
                    + "gewählter Körper bleibt, solange es derselbe Körper ist. Im Orbit um die Sonne ändert sich "
                    + "„Von“ nicht; erreicht das Fahrzeug „Nach“, wird dieses Feld leer. "
                    + "Die Knöpfe des Formulars wählen zwei beliebige Körper, ein Klick auf eine Listenzeile wählt das "
                    + "Ziel. „Von“ bestimmt auch die Liste: von Kerbin aus stehen die übrigen Planeten darin, vom Mun "
                    + "aus Minmus und danach Kerbins Fenster zu den Planeten, von Ike aus, das keine Nachbarn hat, "
                    + "Dunas Fenster. Ein Mond fliegt mit seinem Planeten, darum bestimmt dieser das Fenster zu einem "
                    + "anderen Planeten, und die Kosten in einer solchen Zeile sind der ganze Weg von der Startbahn, "
                    + "wie „Gesamt“ in den Details. Ist „von“ oder „nach“ ein "
                    + "Mond, bestimmen ihre Planeten das Fenster: vom Mun nach Ike Kerbin und Duna. Die Kosten werden "
                    + "dann wie im Reiter „Routen“ gerechnet - auf derselben Route der Δv-Karte, der Transfer "
                    + "zwischen den Planeten nach diesem Fenster -, und die Zeilen stimmen bis auf den m/s überein. "
                    + "Führt die Δv-Karte von einem gestreckten Orbit des Planeten zum Mond - Periapsis in niedriger "
                    + "Höhe, Apoapsis am Rand der Einflusssphäre -, erfolgt der Einfang am Planeten in diesen Orbit, "
                    + "nicht in einen niedrigen. Von Kerbin nach Laythe lauten die Zeilen „Einfang: Jool“, „Übergang: "
                    + "Jool → Laythe“, „Einfang: Laythe“; Bremsen in einen niedrigen Jool-Orbit kostete Hunderte m/s "
                    + "umsonst. Ein Ebenenwechsel geht in den Einfang beim selben Körper ein, und die Kosten sind dann "
                    + "eine Spanne. Zwischen einem Planeten und seinem Mond gibt es kein Fenster: jeder Umlauf passt."),
                new HelpSection("Fenster von Kerbin",
                    "Neben der Überschrift „Startfenster“ steht der Schalter „Fenster von Kerbin zeigen“. Er ist "
                    + "sichtbar, solange „Von“ nicht Kerbin ist, und standardmäßig aus. Eingeschaltet rechnet der ganze "
                    + "Reiter so, als wäre „Von“ Kerbin: Zeilen der Liste, Kosten, Details und der Countdown im "
                    + "Fenstertitel. Stand bei „Nach“ Kerbin, bleibt das Feld so lange leer. Ausschalten stellt das "
                    + "vorherige „Von“ und „Nach“ wieder her. Wird im Formular ein anderes „Von“ gewählt, schaltet er "
                    + "sich aus."),
                new HelpSection("Manöver erstellen",
                    "Der Knopf unter den Details öffnet den Reiter „Manöver“ - „Manöver erstellen“, „Transfer zu einem "
                    + "anderen Planeten“ - mit demselben Körperpaar und setzt dort sofort den Fluchtknoten für dieses Fenster, "
                    + "wenn das Fahrzeug im Flug im Orbit um den Startkörper ist. Dort sind auch „Flugbahn korrigieren“ nach "
                    + "dem Manöver und „Manöver ausführen“. Außerhalb des Flugs ist der Knopf blass: nur ein fliegendes "
                    + "Fahrzeug hat Knoten. "
                    + "Aus einem Mondorbit setzt der Knopf einen oder zwei Knoten, je nachdem, was günstiger ist. Der Preis "
                    + "in Liste und Details stammt aus demselben Plan. Ohne Fahrzeug im Mondorbit beginnt der Plan in "
                    + "einer niedrigen Kreisbahn mit 0° Neigung. Solange er berechnet wird oder keiner gelingt, steht ein "
                    + "Stern am Preis: eine Schätzung nach der Δv-Karte. Der Reiter „Routen“ rechnet genauso."),
                new HelpSection("Warum das Spiel ein anderes Datum nennt",
                    "Das Spiel sucht das billigste Fluchtmanöver, der Reiter die billigste Summe aus Fluchtmanöver und "
                    + "Bremsen. Bei den meisten Planeten ist das dasselbe Datum, aber bei gestreckten und geneigten "
                    + "Bahnen wie der von Moho führt ein billiges Fluchtmanöver oft zu teurem Bremsen. Darum zeigen "
                    + "die Details beide Fenster: nach der Summe und nur nach dem Fluchtmanöver, wie im Spiel."),
                new HelpSection("Was der Reiter nicht rechnet",
                    "Swing-by-Manöver und einen eigenen Ebenenwechsel mitten im Transfer: bei geneigten Bahnen "
                    + "wie der von Moho kann er billiger sein als der Ebenenwechsel beim Fluchtmanöver. Auch nicht "
                    + "die Brenndauer: der Knoten ist wie im Spiel selbst ein sofortiger Impuls."),
            } },
            { Lang.French, new[] {
                new HelpSection("Qu'est-ce qu'une fenêtre de tir",
                    "Le moment où un transfert vers une planète coûte le moins, parce que les planètes sont bien "
                    + "placées. L'onglet trouve la prochaine fenêtre vers chaque voisin du corps de départ, d'après "
                    + "les vraies orbites de votre partie. « Fenêtre dans » compte jusqu'au meilleur moment de "
                    + "départ. Une fenêtre est ouverte tant que le coût ne dépasse pas le meilleur de plus de "
                    + "10 % ; le compte à rebours est alors vert. "
                    + "La ligne du nom de la planète dit ce qui vaut pour tous ses tarifs : combien de temps la fenêtre reste ouverte, quand vient le Δv le plus bas et ce qui manque. "
                    + "Le titre de la fenêtre, sur chaque onglet, montre d'abord une fenêtre ouverte de la liste ; "
                    + "parmi les ouvertes, ou parmi toutes si aucune ne l'est, celle dont le meilleur "
                    + "moment est le plus proche de « maintenant », passé ou à venir ; à moins d'un jour d'écart, "
                    + "celle qui se ferme la première. Les détails indiquent aussi quand s'ouvre la "
                    + "fenêtre suivante et ce qu'elle coûte."),
                new HelpSection(TravelHelp.ModesTitle(Lang.French), TravelHelp.Modes(Lang.French)),
                new HelpSection(TravelHelp.IncludedTitle(Lang.French), TravelHelp.Included(Lang.French)),
                new HelpSection("Plan clodo",
                    "S'il existe dans l'année une fenêtre moins chère que la prochaine d'au moins 300 m/s (éjection et freinage), une ligne « Plan clodo » apparaît sous la planète : départ, durée du vol et coût. Un clic montre cette fenêtre dans « De - vers » et « Créer la manœuvre » pose le nœud pour elle ; un clic sur la ligne de la planète ramène la prochaine. C'est surtout le cas pour Moho. Les fenêtres moins chères sont cherchées après les prochaines et apparaissent un peu plus tard."),
                new HelpSection("Contrats d'une planète",
                    "L'icône de feuille avec un nombre à côté d'un nom signale les contrats acceptés liés à cette planète "
                    + "ou à ses lunes. Un clic ouvre l'onglet « Contrats » avec ceux-là seulement. Pas d'icône : il n'y "
                    + "en a pas ; les contrats n'existent qu'en mode carrière."
                    + " Si la planète de la ligne dans le titre de la fenêtre a des contrats, la même icône y figure aussi ; on clique sur celle de la liste."),
                new HelpSection("Comment c'est calculé",
                    "Le départ se fait d'une orbite circulaire inclinée de 0° à l'altitude d'orbite basse du corps "
                    + "de départ : 80 km pour Kerbin. Le coût est l'éjection avec le changement de plan vers la "
                    + "cible, plus le freinage en orbite basse autour de la cible. Le Δv de la liste est la somme "
                    + "des deux. Autour d'une cible avec atmosphère, l'aérofreinage peut assurer l'essentiel du "
                    + "freinage."),
                new HelpSection("Départ - arrivée",
                    "Par défaut, « Départ » est le corps auprès duquel se trouve le véhicule, hors vol la planète "
                    + "d'origine : quand le véhicule passe à un autre corps, « Départ » le suit, et un corps choisi à "
                    + "la main reste tant que le corps ne change pas. En orbite autour du soleil, « Départ » ne change "
                    + "pas ; quand le véhicule atteint « Arrivée », ce champ se vide. "
                    + "Les boutons du formulaire choisissent deux corps quelconques ; un clic sur une ligne de la "
                    + "liste choisit la cible. « Départ » définit aussi la liste : depuis Kerbin, elle contient les "
                    + "autres planètes ; depuis Mun, Minmus puis les fenêtres de Kerbin vers les planètes ; depuis Ike, "
                    + "qui n'a pas de voisin, les fenêtres de Duna. Une lune voyage avec sa planète : c'est donc la "
                    + "planète qui fixe la fenêtre vers une autre planète, et le coût d'une telle ligne est tout le "
                    + "trajet depuis l'orbite de départ, comme « Total » dans les détails. "
                    + "Si le départ ou l'arrivée est une lune, la fenêtre est fixée par leurs planètes : de Mun vers "
                    + "Ike, par Kerbin et Duna. Le coût est alors compté comme dans «Trajets» - sur le même "
                    + "trajet de la carte Δv, le transfert entre planètes selon cette fenêtre - et les lignes "
                    + "concordent au m/s près. Si la carte Δv rejoint la lune depuis une orbite allongée de sa planète "
                    + "- périapside à basse altitude, apoapside au bord de la sphère d'influence -, la capture à la "
                    + "planète se fait sur cette orbite, et non en orbite basse. De Kerbin vers Laythe, les lignes "
                    + "sont « Capture : Jool », « Transfert : Jool → Laythe », « Capture : Laythe » ; freiner en "
                    + "orbite basse de Jool coûterait des centaines de m/s pour rien. Un changement de plan entre dans "
                    + "la capture au même corps, et le coût est alors une fourchette. Entre une planète et sa lune, il "
                    + "n'y a pas de fenêtre : toute orbite convient."),
                new HelpSection("Fenêtres depuis Kerbin",
                    "À côté du titre « Fenêtres de lancement » se trouve l'interrupteur « Afficher les fenêtres depuis "
                    + "Kerbin ». Il est visible tant que « Départ » n'est pas Kerbin et désactivé par défaut. Activé, "
                    + "tout l'onglet calcule comme si « Départ » était Kerbin : lignes de la liste, coûts, détails et "
                    + "compte à rebours dans le titre de la fenêtre. Si « Arrivée » était Kerbin, le champ reste vide "
                    + "pendant ce temps. Le désactiver rétablit les « Départ » et « Arrivée » précédents. Choisir un "
                    + "autre « Départ » dans le formulaire le désactive."),
                new HelpSection("Créer la manœuvre",
                    "Le bouton sous les détails ouvre l'onglet «Manœuvres» - « Créer une manœuvre », « Transfert vers une "
                    + "autre planète » - avec la même paire de corps et y place aussitôt le nœud d'éjection pour cette "
                    + "fenêtre, si le véhicule est en vol en orbite autour du corps de départ. « Corriger la trajectoire » "
                    + "après la poussée et « Exécuter la manœuvre » s'y trouvent aussi. Hors vol, le bouton est grisé : seul "
                    + "un véhicule en vol a des nœuds. "
                    + "Depuis l'orbite d'une lune, le bouton pose un ou deux nœuds, selon ce qui coûte le moins. Le prix "
                    + "dans la liste et les détails vient de ce même plan. Sans vaisseau autour de cette lune, le plan part "
                    + "d'une orbite circulaire basse, inclinaison 0°. Pendant le calcul, ou faute de plan, le prix porte "
                    + "un astérisque : estimation d'après la carte Δv. L'onglet «Trajets» calcule de la même façon."),
                new HelpSection("Pourquoi le jeu donne une autre date",
                    "Le jeu cherche l'éjection la moins chère, l'onglet la somme la moins chère de l'éjection et "
                    + "du freinage. Pour la plupart des planètes c'est la même date, mais avec des orbites "
                    + "allongées et inclinées comme celle de Moho, une éjection bon marché mène souvent à un "
                    + "freinage coûteux. C'est pourquoi les détails montrent les deux fenêtres : selon la somme, "
                    + "et selon l'éjection seule, comme le jeu."),
                new HelpSection("Ce que l'onglet ne calcule pas",
                    "Les assistances gravitationnelles et un changement de plan séparé en cours de transfert : "
                    + "avec des orbites inclinées comme celle de Moho, il peut coûter moins cher que le changement "
                    + "de plan à l'éjection. Ni la durée de la poussée : le nœud, comme dans le jeu, est une "
                    + "impulsion instantanée."),
            } },
            { Lang.Spanish, new[] {
                new HelpSection("Qué es una ventana de lanzamiento",
                    "El momento en que el viaje a un planeta sale más barato porque los planetas están bien "
                    + "situados. La pestaña busca la ventana más próxima a cada vecino del cuerpo de salida con las "
                    + "órbitas reales de tu partida. «Ventana en» cuenta hasta el mejor momento de salida. Una "
                    + "ventana está abierta mientras el coste no supere el mejor en más de un 10%; entonces la "
                    + "cuenta atrás se ve en verde. "
                    + "La fila con el nombre del planeta dice lo común a todas sus tarifas: cuánto seguirá abierta la ventana, cuándo llega el Δv más bajo y qué falta. "
                    + "El título de la ventana, en cualquier pestaña, muestra primero una ventana abierta de la lista; "
                    + "entre las abiertas, o entre todas si no hay ninguna abierta, aquella cuyo mejor "
                    + "momento está más cerca de «ahora», pasado o por venir; a menos de un día de diferencia, la "
                    + "que cierra antes. Los detalles muestran también cuándo abre la "
                    + "siguiente ventana y cuánto cuesta."),
                new HelpSection(TravelHelp.ModesTitle(Lang.Spanish), TravelHelp.Modes(Lang.Spanish)),
                new HelpSection(TravelHelp.IncludedTitle(Lang.Spanish), TravelHelp.Included(Lang.Spanish)),
                new HelpSection("Plan cutre",
                    "Si dentro de un año hay una ventana al menos 300 m/s más barata que la más próxima (eyección más frenado), bajo el planeta aparece la fila «Plan cutre»: salida, tiempo de vuelo y coste. Un clic muestra esa ventana en «De - a» y «Crear maniobra» coloca el nodo para ella; un clic en la fila del planeta devuelve la más próxima. Ocurre sobre todo con Moho. Las ventanas baratas se buscan después de las próximas y aparecen algo más tarde."),
                new HelpSection("Contratos del planeta",
                    "El icono de hoja con un número junto a un nombre indica contratos aceptados relacionados con ese "
                    + "planeta o con sus lunas. Un clic abre la pestaña «Contratos» solo con ellos. Si no hay icono, no "
                    + "hay ninguno; los contratos solo existen en el modo carrera."
                    + " Si el planeta de la línea en el título de la ventana tiene contratos, el mismo icono aparece también allí; se pulsa el de la lista."),
                new HelpSection("Cómo se calcula",
                    "La salida es desde una órbita circular con inclinación 0° a la altura de la órbita baja del "
                    + "cuerpo de salida: 80 km en Kerbin. El coste es la eyección junto con el cambio de plano "
                    + "hacia el destino, más el frenado a órbita baja del destino. El Δv de la lista es la suma de "
                    + "ambos. En un destino con atmósfera, el aerofrenado puede cubrir casi todo el frenado."),
                new HelpSection("Desde - hasta",
                    "Por defecto, «Desde» es el cuerpo junto al que está ahora la nave, y fuera de vuelo el planeta "
                    + "natal: cuando la nave pasa a otro cuerpo, «Desde» la sigue, y un cuerpo elegido a mano se "
                    + "mantiene mientras el cuerpo sea el mismo. En órbita alrededor del sol «Desde» no cambia; "
                    + "cuando la nave llega a «Hasta», ese campo se vacía. "
                    + "Los botones del formulario eligen dos cuerpos cualesquiera; un clic en una fila de la lista "
                    + "elige el destino. «Desde» también define la lista: desde Kerbin aparecen los demás planetas; "
                    + "desde Mun, Minmus y después las ventanas de Kerbin hacia los planetas; desde Ike, que no tiene "
                    + "vecinos, las ventanas de Duna. Una luna viaja con su planeta, así que la ventana hacia otro "
                    + "planeta la marca él, y el coste en esa fila es todo el camino desde la órbita de salida, igual "
                    + "que «Total» en los detalles. Si el origen o el "
                    + "destino es una luna, la ventana la marcan sus planetas: de Mun a Ike, Kerbin y Duna. El coste "
                    + "se cuenta entonces como en «Rutas» -por la misma ruta del mapa de Δv, con la "
                    + "transferencia entre planetas según esta ventana- y las filas coinciden al m/s. Si el mapa de Δv "
                    + "llega a la luna desde una órbita alargada de su planeta -periapsis a baja altura, apoapsis en "
                    + "el borde de la esfera de influencia-, la captura en el planeta es a esa órbita, no a una baja. "
                    + "De Kerbin a Laythe las filas son «Captura: Jool», «Transferencia: Jool → Laythe», «Captura: "
                    + "Laythe»; frenar a órbita baja de Jool costaría cientos de m/s para nada. Un cambio de plano "
                    + "entra en la captura en el mismo cuerpo, y el coste es entonces un rango. Entre un planeta y su "
                    + "luna no hay ventana: sirve cualquier órbita."),
                new HelpSection("Ventanas desde Kerbin",
                    "Junto al título «Ventanas de lanzamiento» está el interruptor «Mostrar ventanas desde Kerbin». Se "
                    + "ve mientras «Desde» no sea Kerbin y por defecto está apagado. Encendido, toda la pestaña calcula "
                    + "como si «Desde» fuera Kerbin: las filas de la lista, los costes, los detalles y la cuenta atrás "
                    + "del título de la ventana. Si «Hasta» era Kerbin, queda vacío mientras tanto. Al apagarlo vuelven "
                    + "los «Desde» y «Hasta» anteriores. Elegir otro «Desde» en el formulario lo apaga."),
                new HelpSection("Crear maniobra",
                    "El botón bajo los detalles abre la pestaña «Maniobras» -«Crear maniobra», «Transferencia a otro "
                    + "planeta»- con el mismo par de cuerpos y pone allí enseguida el nodo de eyección para esta ventana, si "
                    + "la nave está en vuelo en órbita del cuerpo de salida. Allí están también «Corregir trayectoria» tras el "
                    + "impulso y «Ejecutar maniobra». Fuera de vuelo el botón está atenuado: solo una nave en vuelo tiene nodos. "
                    + "Desde la órbita de una luna el botón pone uno o dos nodos, lo que sea más barato. El precio de la "
                    + "lista y de los detalles sale de ese mismo plan. Sin una nave en órbita de esa luna, el plan parte "
                    + "de una órbita circular baja, inclinación 0°. Mientras se calcula, o si no sale, el precio lleva un "
                    + "asterisco: estimación del mapa Δv. La pestaña «Rutas» lo calcula igual."),
                new HelpSection("Por qué el juego da otra fecha",
                    "El juego busca la eyección más barata; la pestaña, la suma más barata de eyección y frenado. Para la "
                    + "mayoría de los planetas es la misma fecha, pero con órbitas alargadas e inclinadas como la "
                    + "de Moho, una eyección barata suele llevar a un frenado caro. Por eso los detalles muestran "
                    + "las dos ventanas: por la suma y solo por la eyección, como el juego."),
                new HelpSection("Qué no calcula la pestaña",
                    "Asistencias gravitatorias y un cambio de plano aparte a mitad del viaje: con órbitas "
                    + "inclinadas como la de Moho puede salir más barato que cambiar el plano en la eyección. "
                    + "Tampoco la duración del encendido: el nodo, como en el propio juego, es un impulso "
                    + "instantáneo."),
            } },
            { Lang.Italian, new[] {
                new HelpSection("Cos'è una finestra di lancio",
                    "Il momento in cui il trasferimento verso un pianeta costa meno, perché i pianeti sono ben "
                    + "disposti. La scheda trova la finestra più vicina verso ogni vicino del corpo di partenza, "
                    + "con le orbite reali della tua partita. «Finestra tra» conta fino al momento migliore di "
                    + "partenza. Una finestra è aperta finché il costo non supera il migliore di oltre il 10%; il "
                    + "conto alla rovescia è allora verde. "
                    + "La riga col nome del pianeta dice ciò che vale per tutte le tariffe: quanto resta aperta la finestra, quando arriva il Δv più basso e cosa manca. "
                    + "Il titolo della finestra, in ogni scheda, mostra prima una finestra aperta dell'elenco; tra "
                    + "quelle aperte, o tra tutte se nessuna è aperta, quella il cui momento "
                    + "migliore è più vicino ad «adesso», passato o futuro; a meno di un giorno di distanza, quella "
                    + "che chiude prima. I dettagli mostrano anche quando apre la finestra "
                    + "successiva e quanto costa."),
                new HelpSection(TravelHelp.ModesTitle(Lang.Italian), TravelHelp.Modes(Lang.Italian)),
                new HelpSection(TravelHelp.IncludedTitle(Lang.Italian), TravelHelp.Included(Lang.Italian)),
                new HelpSection("Da barbone",
                    "Se entro un anno c'è una finestra più economica della prossima di almeno 300 m/s (eiezione più frenata), sotto il pianeta compare la riga «Da barbone»: partenza, durata del volo e costo. Un clic mostra quella finestra in «Da - a» e «Crea manovra» mette il nodo per essa; un clic sulla riga del pianeta riporta la prossima. Succede soprattutto con Moho. Le finestre economiche si cercano dopo quelle prossime e compaiono un po' più tardi."),
                new HelpSection("Contratti del pianeta",
                    "L'icona del foglio con un numero accanto a un nome indica i contratti accettati legati a quel "
                    + "pianeta o alle sue lune. Un clic apre la scheda «Contratti» solo con quelli. Nessuna icona: non "
                    + "ce ne sono; i contratti esistono solo in modalità carriera."
                    + " Se il pianeta della riga nel titolo della finestra ha contratti, la stessa icona compare anche lì; si clicca quella nell'elenco."),
                new HelpSection("Come si calcola",
                    "La partenza è da un'orbita circolare con inclinazione 0° alla quota dell'orbita bassa del "
                    + "corpo di partenza: 80 km per Kerbin. Il costo è l'eiezione insieme al cambio di piano verso "
                    + "la destinazione, più la frenata in orbita bassa attorno alla destinazione. Il Δv "
                    + "dell'elenco è la somma dei due. Con una destinazione dotata di atmosfera, l'aerofrenata può "
                    + "coprire gran parte della frenata."),
                new HelpSection("Da - a",
                    "Per impostazione predefinita «Da» è il corpo presso cui si trova ora il veicolo, fuori dal volo "
                    + "il pianeta natale: quando il veicolo passa a un altro corpo, «Da» lo segue, e un corpo scelto "
                    + "a mano resta finché il corpo è lo stesso. In orbita attorno al sole «Da» non cambia; quando il "
                    + "veicolo raggiunge «A», quel campo si svuota. "
                    + "I pulsanti del modulo scelgono due corpi qualsiasi; un clic su una riga dell'elenco sceglie la "
                    + "destinazione. «Da» definisce anche l'elenco: da Kerbin contiene gli altri pianeti; dal Mun "
                    + "Minmus e poi le finestre di Kerbin verso i pianeti; da Ike, che non ha vicini, le finestre di "
                    + "Duna. Una luna viaggia con il suo pianeta, quindi la finestra verso un altro pianeta la fissa il "
                    + "pianeta, e il costo di una riga così è tutto il percorso dall'orbita di partenza, come «Totale» "
                    + "nei dettagli. Se la partenza o la "
                    + "destinazione è una luna, la finestra la fissano i loro pianeti: dal Mun a Ike, Kerbin e Duna. "
                    + "Il costo è allora calcolato come in «Percorsi» - sullo stesso percorso della mappa Δv, "
                    + "con il trasferimento tra i pianeti secondo questa finestra - e le righe coincidono al m/s. Se "
                    + "la mappa Δv raggiunge la luna da un'orbita allungata del suo pianeta - periasse a bassa quota, "
                    + "apoasse al bordo della sfera d'influenza - la cattura al pianeta avviene su quell'orbita, non "
                    + "su una bassa. Da Kerbin a Laythe le righe sono «Cattura: Jool», «Trasferimento: Jool → Laythe», "
                    + "«Cattura: Laythe»; frenare in orbita bassa di Jool costerebbe centinaia di m/s per niente. Un "
                    + "cambio di piano entra nella cattura allo stesso corpo, e il costo è allora un intervallo. Tra "
                    + "un pianeta e la sua luna non c'è finestra: va bene qualsiasi orbita."),
                new HelpSection("Finestre da Kerbin",
                    "Accanto al titolo «Finestre di lancio» c'è l'interruttore «Mostra le finestre da Kerbin». È "
                    + "visibile finché «Da» non è Kerbin ed è spento per impostazione predefinita. Acceso, tutta la "
                    + "scheda calcola come se «Da» fosse Kerbin: righe della lista, costi, dettagli e conto alla "
                    + "rovescia nel titolo della finestra. Se «A» era Kerbin, resta vuoto nel frattempo. Spegnendolo "
                    + "tornano i «Da» e «A» precedenti. Scegliere un altro «Da» nel modulo lo spegne."),
                new HelpSection("Crea manovra",
                    "Il pulsante sotto i dettagli apre la scheda «Manovre» - «Crea manovra», «Trasferimento verso un "
                    + "altro pianeta» - con la stessa coppia di corpi e vi mette subito il nodo di eiezione per questa "
                    + "finestra, se il veicolo è in volo in orbita attorno al corpo di partenza. Lì ci sono anche «Correggi "
                    + "traiettoria» dopo l'accensione ed «Esegui manovra». Fuori dal volo il pulsante è spento: solo un "
                    + "veicolo in volo ha nodi. "
                    + "Dall'orbita di una luna il pulsante mette uno o due nodi, ciò che costa meno. Il prezzo in elenco e "
                    + "nei dettagli viene da questo stesso piano. Senza un veicolo in orbita attorno a quella luna, il "
                    + "piano parte da un'orbita circolare bassa, inclinazione 0°. Mentre è in calcolo, o se non riesce, il "
                    + "prezzo ha un asterisco: stima dalla mappa Δv. La scheda «Percorsi» calcola allo stesso modo."),
                new HelpSection("Perché il gioco dà un'altra data",
                    "Il gioco cerca l'eiezione più economica, la scheda la somma più economica di eiezione e frenata. Per "
                    + "la maggior parte dei pianeti è la stessa data, ma con orbite allungate e inclinate come "
                    + "quella di Moho un'eiezione economica porta spesso a una frenata costosa. Per questo i "
                    + "dettagli mostrano entrambe le finestre: per la somma e per la sola eiezione, come il gioco."),
                new HelpSection("Cosa la scheda non calcola",
                    "Fionde gravitazionali e un cambio di piano separato durante il trasferimento: con orbite "
                    + "inclinate come quella di Moho può costare meno del cambio di piano nell'eiezione. Né la "
                    + "durata dell'accensione: il nodo, come nel gioco stesso, è un impulso istantaneo."),
            } },
            { Lang.Portuguese, new[] {
                new HelpSection("O que é uma janela de lançamento",
                    "O momento em que a viagem a um planeta fica mais barata porque os planetas estão bem "
                    + "posicionados. A aba encontra a janela mais próxima para cada vizinho do corpo de partida, "
                    + "com as órbitas reais do seu jogo. «Janela em» conta até o melhor momento de partida. Uma "
                    + "janela fica aberta enquanto o custo não passa do melhor em mais de 10%; a contagem fica "
                    + "então verde. "
                    + "A linha com o nome do planeta diz o que vale para todas as tarifas: quanto tempo a janela ainda fica aberta, quando vem o menor Δv e o que falta. "
                    + "O título da janela, em qualquer aba, mostra primeiro uma janela aberta da lista; entre as "
                    + "abertas, ou entre todas se nenhuma estiver aberta, aquela cujo melhor momento está mais "
                    + "perto de «agora», passado ou futuro; a menos de um dia de diferença, a que fecha primeiro. "
                    + "Os detalhes mostram também quando abre a próxima janela e quanto custa."),
                new HelpSection(TravelHelp.ModesTitle(Lang.Portuguese), TravelHelp.Modes(Lang.Portuguese)),
                new HelpSection(TravelHelp.IncludedTitle(Lang.Portuguese), TravelHelp.Included(Lang.Portuguese)),
                new HelpSection("Mochileiro",
                    "Se dentro de um ano houver uma janela pelo menos 300 m/s mais barata que a próxima (ejeção mais frenagem), sob o planeta aparece a linha «Mochileiro»: partida, tempo de voo e custo. Um clique mostra essa janela em «De - para» e «Criar manobra» coloca o nó para ela; um clique na linha do planeta traz de volta a próxima. Acontece sobretudo com Moho. As janelas baratas são procuradas depois das próximas e aparecem um pouco depois."),
                new HelpSection("Contratos do planeta",
                    "O ícone de folha com um número ao lado de um nome indica contratos aceitos ligados a esse planeta ou "
                    + "às luas dele. Um clique abre a aba \"Contratos\" só com eles. Sem ícone, não há nenhum; "
                    + "contratos só existem no modo carreira."
                    + " Se o planeta da linha no título da janela tiver contratos, o mesmo ícone aparece lá também; clica-se no da lista."),
                new HelpSection("Como é calculado",
                    "A partida é de uma órbita circular com inclinação 0° na altitude da órbita baixa do corpo de "
                    + "partida: 80 km em Kerbin. O custo é a ejeção junto com a mudança de plano rumo ao destino, "
                    + "mais a frenagem para a órbita baixa do destino. O Δv da lista é a soma dos dois. Num "
                    + "destino com atmosfera, a aerofrenagem pode cobrir quase toda a frenagem."),
                new HelpSection("De - para",
                    "Por padrão, «De» é o corpo junto ao qual a nave está agora, e fora do voo o planeta natal: "
                    + "quando a nave passa para outro corpo, «De» a acompanha, e um corpo escolhido à mão fica "
                    + "enquanto o corpo for o mesmo. Em órbita ao redor do sol «De» não muda; quando a nave chega a "
                    + "«Para», esse campo fica vazio. "
                    + "Os botões do formulário escolhem dois corpos quaisquer; um clique numa linha da lista escolhe o "
                    + "destino. «De» também define a lista: a partir de Kerbin aparecem os outros planetas; a partir de "
                    + "Mun, Minmus e depois as janelas de Kerbin para os planetas; a partir de Ike, que não tem "
                    + "vizinhos, as janelas de Duna. Uma lua viaja com o seu planeta, então a janela para outro planeta "
                    + "é definida por ele, e o custo numa linha assim é todo o caminho desde a órbita de partida, igual "
                    + "a «Total» nos detalhes. Se a origem ou o destino "
                    + "for uma lua, a janela é definida pelos planetas delas: de Mun para Ike, por Kerbin e Duna. O "
                    + "custo é então contado como no “Rotas” - pela mesma rota do mapa de Δv, com a "
                    + "transferência entre os planetas por esta janela - e as linhas coincidem até o m/s. Se o mapa de "
                    + "Δv chega à lua a partir de uma órbita alongada do seu planeta - periastro em baixa altitude, "
                    + "apoastro na borda da esfera de influência -, a captura no planeta é para essa órbita, não para "
                    + "uma baixa. De Kerbin para Laythe as linhas são «Captura: Jool», «Transferência: Jool → Laythe», "
                    + "«Captura: Laythe»; frear para a órbita baixa de Jool custaria centenas de m/s à toa. Uma "
                    + "mudança de plano entra na captura no mesmo corpo, e o custo é então um intervalo. Entre um "
                    + "planeta e a sua lua não há janela: qualquer órbita serve."),
                new HelpSection("Janelas a partir de Kerbin",
                    "Ao lado do título «Janelas de lançamento» fica o interruptor «Mostrar janelas a partir de Kerbin». "
                    + "Ele aparece enquanto «De» não for Kerbin e vem desligado. Ligado, toda a aba calcula como se «De» "
                    + "fosse Kerbin: linhas da lista, custos, detalhes e a contagem regressiva no título da janela. Se "
                    + "«Para» era Kerbin, fica vazio nesse período. Desligá-lo traz de volta os «De» e «Para» anteriores. "
                    + "Escolher outro «De» no formulário o desliga."),
                new HelpSection("Criar manobra",
                    "O botão abaixo dos detalhes abre a aba “Manobras” - “Criar manobra”, “Transferência para outro "
                    + "planeta” - com o mesmo par de corpos e põe lá na hora o nó de ejeção para esta janela, se a nave "
                    + "estiver em voo na órbita do corpo de partida. Lá também ficam “Corrigir trajetória” depois do impulso "
                    + "e “Executar manobra”. Fora do voo o botão fica apagado: só uma nave em voo tem nós. "
                    + "Da órbita de uma lua o botão coloca um ou dois nós, o que for mais barato. O preço na lista e nos "
                    + "detalhes vem desse mesmo plano. Sem uma nave em órbita dessa lua, o plano parte de uma órbita "
                    + "circular baixa, inclinação 0°. Enquanto é calculado, ou se não sair, o preço tem um asterisco: "
                    + "estimativa pelo mapa de Δv. O “Rotas” calcula do mesmo modo."),
                new HelpSection("Por que o jogo dá outra data",
                    "O jogo procura a ejeção mais barata; a aba, a soma mais barata de ejeção e frenagem. Para a "
                    + "maioria dos planetas é a mesma data, mas com órbitas alongadas e inclinadas como a de Moho, "
                    + "uma ejeção barata costuma levar a uma frenagem cara. Por isso os detalhes mostram as duas "
                    + "janelas: pela soma e só pela ejeção, como o jogo."),
                new HelpSection("O que a aba não calcula",
                    "Assistências gravitacionais e uma mudança de plano à parte no meio da viagem: com órbitas "
                    + "inclinadas como a de Moho, ela pode sair mais barata que mudar o plano na ejeção. Nem a "
                    + "duração da queima: o nó, como no próprio jogo, é um impulso instantâneo."),
            } },
            { Lang.Japanese, new[] {
                new HelpSection("打ち上げウィンドウとは",
                    "惑星の配置がよく、遷移が最も安くなる時期です。このタブはゲームの実際の軌道を使い、出発天体の"
                    + "隣の天体それぞれについて最も近いウィンドウを探します。「ウィンドウまで」は最適な出発時刻"
                    + "までのカウントダウンです。コストが最良値の10%以内のあいだウィンドウは開いており、"
                    + "カウントダウンが緑になります。"
                    + "惑星名の行には、すべてのプランに共通することが出ます。ウィンドウがあとどれだけ開いているか、Δvが最小になるのはいつか、何が足りないかです。"
                    + "ウィンドウのタイトルには、どのタブでも、まず開いているリストのウィンドウが表示されます。開いている"
                    + "ものの中で、どれも開いていなければ全体の中で、最適な瞬間が「いま」に最も近い（過ぎていても先でも）"
                    + "ものです。差が1日未満なら、先に閉じるほうです。詳細には、次のウィンドウがいつ開き、コストがいくらかも表示されます。"),
                new HelpSection(TravelHelp.ModesTitle(Lang.Japanese), TravelHelp.Modes(Lang.Japanese)),
                new HelpSection(TravelHelp.IncludedTitle(Lang.Japanese), TravelHelp.Included(Lang.Japanese)),
                new HelpSection("貧乏旅行",
                    "1年以内に直近より300 m/s以上安いウィンドウ（離脱と減速の合計）があると、惑星の下に「貧乏旅行」の行が出ます。出発時刻、飛行時間、コストを示します。クリックするとそのウィンドウが「出発 - 到着」に表示され、「マヌーバを作成」はそれに合わせてノードを置きます。惑星の行をクリックすると直近に戻ります。Mohoでよく現れます。安いウィンドウは直近の後で計算されるため、少し遅れて表示されます。"),
                new HelpSection("惑星の契約",
                    "名前の横にある紙のアイコンと数字は、その惑星や衛星に関係する受注済みの契約です。クリックすると、"
                    + "その契約だけを「契約」タブに表示します。アイコンがなければ該当する契約はありません。"
                    + "契約があるのはキャリアモードだけです。"
                    + "ウィンドウのタイトル行にある惑星に契約がある場合、同じアイコンがそこにも表示されます。クリックするのは一覧のアイコンです。"),
                new HelpSection("計算の条件",
                    "出発は、出発天体の低軌道の高度にある傾斜角0°の円軌道からです：Kerbinなら80 km。コストは"
                    + "目的地方向への軌道面変更を含む離脱噴射と、目的地の低軌道への減速です。リストのΔvはその"
                    + "合計です。大気のある目的地では、エアロブレーキで減速の大半をまかなえます。"),
                new HelpSection("出発 - 到着",
                    "既定では「出発」は機体がいま周回している天体で、飛行中でなければ母星です。機体が別の天体へ移ると"
                    + "「出発」もそれに従い、手で選んだ天体は天体が同じあいだ保たれます。太陽を回る軌道では「出発」"
                    + "は変わりません。機体が「到着」の天体に着くと、その欄は空になります。"
                    + "フォームのボタンで任意の2天体を選べます。リストの行をクリックすると目的地になります。「出発」はリス"
                    + "トも決めます：Kerbinからならほかの惑星、MunからならMinmusと、そのあとにKerbinから各惑星へのウィンド"
                    + "ウ、隣の天体がないIkeからならDunaのウィンドウです。衛星は惑星と一緒に動くので、別の惑星へのウィンド"
                    + "ウは惑星が決めます。そのような行のコストは、詳細の「合計」と同じく出発軌道からの全行程です。"
                    + "出発地か目的地が衛星なら、ウィンドウはその惑星どうしで"
                    + "決まります：MunからIkeへはKerbinとDunaです。このときコストは "
                    + "「経路」と同じく Δv マップ上の同じ経路で計算し、惑星間の遷移だけをこのウィンドウで計算する"
                    + "ので、各行は m/s 単位まで一致します。Δv マップが惑星の細長い軌道（近点は低い高度、遠点は影響"
                    + "圏の端）から衛星へ向かう場合、惑星での捕獲は低軌道ではなくその軌道への捕獲です。Kerbinから"
                    + "Laytheへは「捕獲：Jool」「遷移：Jool → Laythe」「捕獲：Laythe」となりま"
                    + "す。Joolの低軌道まで減速すると数百 m/s が無駄になります。軌道面変更は同じ天体での捕獲に含め"
                    + "、そのときコストは範囲で表示します。惑星とその衛星のあいだにはウィンドウはありません：どの周回からで"
                    + "も行けます。"),
                new HelpSection("Kerbin からのウィンドウ",
                    "「打ち上げウィンドウ」の見出しの横に「Kerbinからのウィンドウを表示」のスイッチがあります。「出発」が "
                    + "Kerbin 以外のときに表示され、既定ではオフです。オンにするとタブ全体が「出発」を Kerbin として計算します："
                    + "リストの行、コスト、詳細、ウィンドウのタイトルのカウントダウン。「到着」が Kerbin だった場合、その間は空"
                    + "になります。オフにすると元の「出発」と「到着」に戻ります。フォームで別の「出発」を選ぶとオフになります。"),
                new HelpSection("マニューバーを作成",
                    "詳細の下のボタンは、同じ天体の組で「マニューバ」タブの「マニューバーを作成」→「別の惑星への遷移」を開き、"
                    + "機体が出発天体の周回軌道を飛行中なら、このウィンドウの離脱噴射ノードをすぐそこに置きます。噴射後の「軌道を"
                    + "修正」と「マニューバーを実行」もそこにあります。飛行中でなければボタンは淡色です：ノードは飛行中の機体に"
                    + "しかありません。 "
                    + "衛星の軌道からは、ボタンはノードを1つか2つ、安いほうで置きます。一覧と詳細の値は同じプランによるものです。"
                    + "その衛星の軌道に機体がない場合は、傾斜角0°の低い円軌道から計算します。計算中、またはプランが作れない場合は"
                    + "値に * が付き、Δv マップによる目安になります。「経路」も同じ方法で計算します。"),
                new HelpSection("ゲームが別の日付を出す理由",
                    "ゲームは最も安い離脱噴射を探し、このタブは離脱噴射と減速の合計が最も安い日を"
                    + "探します。多くの惑星では同じ日になりますが、Mohoのように細長く傾いた軌道では、安い"
                    + "離脱噴射が高い減速につながることがよくあります。そのため詳細には、合計によるウィンドウと、"
                    + "ゲームと同じく離脱噴射だけによるウィンドウの両方を表示します。"),
                new HelpSection("このタブが計算しないもの",
                    "スイングバイと、遷移の途中で別に行う軌道面変更。Mohoのように傾いた軌道では、離脱噴射で"
                    + "面を変えるより安いことがあります。噴射の長さも計算しません：ノードはゲームと同じく瞬間的な"
                    + "噴射です。"),
            } },
            { Lang.Chinese, new[] {
                new HelpSection("什么是发射窗口",
                    "行星位置合适、前往某颗行星最省的时期。本标签页使用你游戏中的真实轨道，为出发天体的每个"
                    + "邻居找出最近的窗口。「距窗口」是到最佳出发时刻的倒计时。只要代价不超过最佳值的10%，窗口"
                    + "就是开启的，此时倒计时显示为绿色。"
                    + "行星名称那一行写的是各档共有的内容：窗口还开启多久、多久后 Δv 最低、还缺什么。"
                    + "窗口标题中（任何标签页都能看到）优先显示列表里已开启的窗口；在已开启的窗口中，没有开启的窗口时"
                    + "在全部窗口中，显示最佳时刻离「现在」最近的那个，无论已过还是未到；"
                    + "相差不到一天时，显示先关闭的那个。详情中还会显示下一个窗口何时开启、代价多少。"),
                new HelpSection(TravelHelp.ModesTitle(Lang.Chinese), TravelHelp.Modes(Lang.Chinese)),
                new HelpSection(TravelHelp.IncludedTitle(Lang.Chinese), TravelHelp.Included(Lang.Chinese)),
                new HelpSection("穷游",
                    "如果一年内有比最近窗口至少省 300 m/s 的窗口（逃逸与减速合计），行星下方会出现“穷游”一行：何时出发、飞行时间和花费。点击它，“出发 - 到达”中显示该窗口，“创建机动”按它放置节点；点击行星行则回到最近的窗口。这一行多见于 Moho。更省的窗口在最近的窗口之后计算，所以出现得稍晚。"),
                new HelpSection("行星的合同",
                    "名称旁带数字的纸张图标，表示与该行星或其卫星有关的已接受合同。点击它会打开“合同”页，只显示这些"
                    + "合同。没有图标就是没有这类合同；只有生涯模式才有合同。"
                    + "如果窗口标题行中的行星有合同，那里也会显示同样的图标；要点击请点列表中的图标。"),
                new HelpSection("计算条件",
                    "出发轨道为出发天体低轨道高度上倾角0°的圆轨道：Kerbin 为80 km。代价是包含转向目标的轨道面"
                    + "变更的逃逸点火，加上进入目标低轨道的减速。列表中的Δv是两者之和。目标有大气时，气动减速"
                    + "可以承担大部分减速。"),
                new HelpSection("出发 - 到达",
                    "默认情况下，「出发」是载具当前所在的天体，不在飞行中时是母星：载具转到另一个天体时，「出发」"
                    + "随之改变；手动选择的天体在所在天体不变时保持不变。绕太阳的轨道上「出发」不变；载具到达「到达」"
                    + "的天体后，该栏清空。"
                    + "表单按钮可选择任意两个天体；点击列表中的一行即设为目的地。「出发」也决定列表：从 Kerbin 出发时"
                    + "是其他行星；从 Mun 出发时是 Minmus，之后是 Kerbin 到各行星的窗口；从没有邻居的 Ike 出发时是 "
                    + "Duna 的窗口。卫星随行星一起运动，所以到另一颗行星的窗口由行星决定，这样一行的代价是从出发轨道"
                    + "开始的全程，与详情中的「合计」相同。"
                    + "出发地或目的地是卫星时，窗口由它们的行星决定：从 Mun 到 Ike 由 "
                    + "Kerbin 和 Duna 决定。这时代价与“路线”的算法相同-沿 "
                    + "Δv 图上的同一路线计算，行星之间的转移按此窗口-各行精确到 m/s 都一致。如果 Δv 图是从行"
                    + "星的大椭圆轨道（近拱点在低高度，远拱点在影响球边缘）前往卫星，在行星的捕获就是进入这条轨道，而不是低"
                    + "轨道。从 Kerbin 到 Laythe 的各行是「捕获：Jool」「转移：Jool → "
                    + "Laythe」「捕获：Laythe」；减速到 Jool 低轨道会白白多花几百 m/s。轨道面变更并入"
                    + "同一天体的捕获，这时代价以范围显示。行星与其卫星之间没有窗口：任何一圈都可以出发。"),
                new HelpSection("从 Kerbin 出发的窗口",
                    "「发射窗口」标题旁有开关「显示从Kerbin出发的窗口」。只要「出发」不是 Kerbin 就会显示，默认关闭。打开后，"
                    + "整个标签页都按「出发」为 Kerbin 计算：列表各行、代价、详情以及窗口标题中的倒计时。如果「到达」原来是 "
                    + "Kerbin，这期间该栏为空。关闭后恢复原来的「出发」和「到达」。在表单中选择其他「出发」也会关闭它。"),
                new HelpSection("创建机动",
                    "详情下方的按钮会用同一对天体打开“机动”标签页的“创建机动”→“前往其他行星”；如果载具正在出发天体的"
                    + "轨道上飞行，会立即在那里放置此窗口的逃逸点火节点。点火后的“修正轨道”和“执行机动”也在那里。不在飞行中时"
                    + "按钮为灰色：只有飞行中的载具才有节点。 "
                    + "从卫星轨道出发时，按钮放置一个或两个节点，取较便宜者。列表和详情中的消耗来自同一方案。该卫星轨道上没有"
                    + "飞行器时，方案从倾角0°的低圆轨道出发。正在计算或无法得出方案时，消耗带 * 号：这是按 Δv 地图的估算。"
                    + "“路线”的算法相同。"),
                new HelpSection("为什么游戏给出不同的日期",
                    "游戏寻找最省的逃逸点火，本标签页寻找逃逸点火加减速之和最省的日期。对大多数行星来说日期"
                    + "相同，但像 Moho 这样又扁又斜的轨道，省的逃逸点火往往换来昂贵的减速。所以详情中同时显示"
                    + "两个窗口：按总和的，以及像游戏一样只按逃逸点火的。"),
                new HelpSection("本标签页不计算的内容",
                    "引力弹弓，以及在转移途中单独进行的轨道面变更：对于像 Moho 这样倾斜的轨道，它可能比在逃逸"
                    + "点火中变更轨道面更省。也不计算点火时长：节点和游戏中一样是瞬时冲量。"),
            } },
        };
    }
}
