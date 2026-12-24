using System.Collections.Generic;
using KerbNavigator.Domain.PathFinder;
using KerbNavigator.Ui;

namespace KerbNavigator.Launch
{
    /// <summary>
    /// Два раздела справки, общие у «Окон запуска» и «Маршрутов» (2026-12-23): тарифы (с 2026-12-24 вместо переключателя «Лететь») и что входит в Δv
    /// на каждой вкладке. Написаны один раз, чтобы вкладки не спорили. Русский - исходный. {0}, {1}, {2} - доли запаса на ошибки: взлёт и посадка, между планетами, внутри системы. Было про коррекции из
    /// расчёта.
    /// </summary>
    internal static class TravelHelp
    {
        public static string ModesTitle(Lang lang)
        {
            return Text[lang][0];
        }

        public static string Modes(Lang lang)
        {
            return string.Format(Text[lang][1], DvMargin.SurfacePercent, DvMargin.PlanetsPercent, DvMargin.LocalPercent);
        }

        public static string IncludedTitle(Lang lang)
        {
            return Text[lang][2];
        }

        public static string Included(Lang lang)
        {
            return string.Format(Text[lang][3], DvMargin.SurfacePercent, DvMargin.PlanetsPercent, DvMargin.LocalPercent);
        }

        private static readonly Dictionary<Lang, string[]> Text = new Dictionary<Lang, string[]>
        {
            { Lang.Russian, new[] {
                "Тарифы: бомж-тур, эконом, премиум, на все 100",
                "Под каждой планетой - строки тарифов, от дешёвой к дорогой. «Эконом» - самый дешёвый перелёт ближайшего окна. «Бомж-тур» - другое окно в пределах года, дешевле хотя бы на 300 м/с: дольше ждать, меньше тратить. «Премиум» - быстрее эконома за деньги посередине между ним и всем остатком запаса, «На все 100!» - самый короткий за весь остаток. «На все 100!» без «Премиума» не бывает: если быстрый вариант один, он называется «Премиум». Щелчок по строке выбирает тариф: по нему идут подробности и «Построить манёвр».\n\nСначала из запаса вычитаются коррекция ошибок, взлёт (если корабль ещё на поверхности) и посадка на цель. То, что осталось, идёт на отлёт, перелёт и захват.\n\nНа «Маршрутах» те же строки стоят под разгоном, выбор один на весь маршрут; взлёты и посадки - включённые галочками. Без «Возврата» считается так же, а с ним «Премиум» отдаёт до половины остатка на дорогу туда и до половины обратно, а «На все 100!» возвращается самой дешёвой дорогой.\n\nСтроки быстрых тарифов нет, если быстрее не заметно (меньше чем на 10 %) или не хватает запаса; без корабля остаются «Эконом» и «Бомж-тур».\n\nБыстрый прилёт - это большая скорость у цели. Аэроторможение на ней может сжечь корабль: мод этого не проверяет. «Выполнить манёвр» сам подбирает начало и направление торможения, чтобы орбита вышла по узлу.\n\nКоррекция ошибок: {0} % на взлёт и посадку, {1} % на перелёт между планетами, {2} % на перелёт внутри системы (планета и спутники). На «Маршрутах» она стоит строкой перед «Итого» и входит в него.",
                "Что входит в Δv",
                "«Окна запуска»: отлёт с поворотом плоскости и захват на низкую орбиту цели. У спутника - ещё уход с него или переход к нему и захват там. "
                + "Не входят взлёт, посадка, коррекции и возврат. Но из запаса корабля у быстрых тарифов взлёт, посадка и коррекция ошибок вычтены.\n\n"
                + "«Маршруты»: то, что включено галочками, - взлёт, посадка, обратный путь; с аэроторможением торможение об атмосферу стоит ноль. "
                + "Коррекции не входят. Под «Итого» написано, что учтено сейчас.\n\n"
                + "Поэтому числа вкладок различаются: «Маршруты» по умолчанию считают взлёт, посадку, возврат и аэроторможение, а «Окна запуска» - нет.",
            } },
            { Lang.English, new[] {
                "Fares: hobo tour, economy, premium, all in",
                "Under each planet there are fare rows, from cheap to expensive. “Economy” is the cheapest transfer of the nearest window. “Hobo tour” is another window within a year, cheaper by at least 300 m/s: you wait longer and spend less. “Premium” is faster than economy for a price halfway between it and all that is left of the ship's stock, “All in!” is the shortest for all of it. There is never “All in!” without “Premium”: a single fast option is called “Premium”. Clicking a row picks the fare: the details and “Build maneuver” follow it.\n\nFirst, error correction, the ascent (if the ship is still on the ground) and the landing at the target are taken off the stock. What is left pays for departure, transfer and capture.\n\nIn Routes the same rows stand under the ejection burn, one choice for the whole route; ascents and landings are the ones switched on. Without “Return” it is the same; with it, “Premium” gives up to half to the way out and up to half to the way back, while “All in!” returns by the cheapest way.\n\nThere is no fast row if the gain is under 10 % or the stock is too small; without a ship only “Economy” and “Hobo tour” remain.\n\nA fast arrival means high speed at the target. Aerobraking at that speed may burn the ship up: the mod does not check it. “Execute maneuver” picks the start and direction of the braking burn itself, so that the orbit comes out as the node planned.\n\nError correction: {0} % on ascent and landing, {1} % on a transfer between planets, {2} % on a transfer within one system (a planet and its moons). In Routes it is a line above the total and is part of it.",
                "What Δv includes",
                "Launch Windows: departure with the plane change and capture into low orbit at the target. For a moon also leaving it, or the transfer to it and capture there. "
                + "Ascent, landing, corrections and return are not included. For the fast fares, though, the ascent, the landing and error correction are taken off the ship's stock.\n\n"
                + "Routes: whatever the options switch on - ascent, landing, the way back; with aerobraking, braking on air costs zero. "
                + "Corrections are not included. The line under “Total” says what is counted now.\n\n"
                + "That is why the tabs differ: by default Routes counts ascent, landing, return and aerobraking, and Launch Windows does not.",
            } },
            { Lang.Polish, new[] {
                "Taryfy: dziad-tour, ekonom, premium, na maksa",
                "Pod każdą planetą są wiersze taryf, od taniej do drogiej. „Ekonom” to najtańszy przelot najbliższego okna. „Dziad-tour” to inne okno w ciągu roku, tańsze o co najmniej 300 m/s: czekasz dłużej, wydajesz mniej. „Premium” jest szybsze od ekonomu za cenę w połowie między nim a całą resztą zapasu, „Na maksa!” to najkrótszy przelot za całość. „Na maksa!” nie występuje bez „Premium”: jedyny szybki wariant nazywa się „Premium”. Kliknięcie wiersza wybiera taryfę: idą za nią szczegóły i „Zbuduj manewr”.\n\nNajpierw od zapasu odejmuje się korektę błędów, start (jeśli statek stoi jeszcze na powierzchni) i lądowanie u celu. Reszta idzie na odlot, przelot i przechwycenie.\n\nNa „Trasach” te same wiersze stoją pod rozpędem, wybór jest jeden na całą trasę; starty i lądowania - te zaznaczone. Bez „Powrotu” liczy się tak samo, a z nim „Premium” daje do połowy na drogę tam i do połowy z powrotem, a „Na maksa!” wraca najtańszą drogą.\n\nNie ma szybkiego wiersza, gdy zysk jest mniejszy niż 10 % albo zapas za mały; bez statku zostają „Ekonom” i „Dziad-tour”.\n\nSzybki przylot to duża prędkość u celu. Hamowanie aerodynamiczne przy niej może spalić statek: mod tego nie sprawdza. „Wykonaj manewr” sam dobiera początek i kierunek hamowania, by orbita wyszła jak w węźle.\n\nKorekta błędów: {0} % na start i lądowanie, {1} % na przelot między planetami, {2} % na przelot wewnątrz układu (planeta i księżyce). Na „Trasach” stoi wierszem przed sumą i wchodzi w nią.",
                "Co obejmuje Δv",
                "Okna startowe: odlot ze zmianą płaszczyzny i przechwycenie na niską orbitę celu. Przy księżycu także odlot z niego albo przelot do niego i przechwycenie. "
                + "Bez startu, lądowania, korekt i powrotu. Przy szybkich taryfach start, lądowanie i korekta błędów są jednak odjęte od zapasu statku.\n\n"
                + "Trasy: to, co włączono opcjami - start, lądowanie, powrót; z hamowaniem aerodynamicznym hamowanie w atmosferze kosztuje zero. "
                + "Korekty nie są wliczone. Pod sumą napisano, co jest teraz wliczone.\n\n"
                + "Dlatego liczby na kartach się różnią: trasy domyślnie liczą start, lądowanie, powrót i hamowanie aerodynamiczne, a okna startowe nie.",
            } },
            { Lang.German, new[] {
                "Tarife: Pennertour, Economy, Premium, volle Pulle",
                "Unter jedem Planeten stehen Tarifzeilen, von billig nach teuer. „Economy“ ist der billigste Transfer des nächsten Fensters. „Pennertour“ ist ein anderes Fenster innerhalb eines Jahres, mindestens 300 m/s billiger: länger warten, weniger verbrauchen. „Premium“ ist schneller als Economy, für einen Preis in der Mitte zwischen ihm und dem ganzen restlichen Vorrat, „Volle Pulle!“ ist der kürzeste Transfer für den ganzen Rest. „Volle Pulle!“ gibt es nie ohne „Premium“: Eine einzige schnelle Variante heißt „Premium“. Ein Klick auf eine Zeile wählt den Tarif: Details und „Manöver bauen“ folgen ihm.\n\nZuerst werden vom Vorrat eine Fehlerkorrektur, der Aufstieg (falls das Schiff noch am Boden steht) und die Landung am Ziel abgezogen. Der Rest bezahlt Abflug, Transfer und Einfangen.\n\nAuf „Routen“ stehen dieselben Zeilen unter dem Fluchtmanöver, eine Wahl gilt für die ganze Route; Aufstiege und Landungen wie angehakt. Ohne „Rückflug“ gilt dasselbe, mit ihm gibt „Premium“ bis zur Hälfte für den Hinweg und bis zur Hälfte für den Rückweg, „Volle Pulle!“ fliegt den billigsten Weg zurück.\n\nKeine schnelle Zeile gibt es, wenn der Gewinn unter 10 % liegt oder der Vorrat nicht reicht; ohne Schiff bleiben „Economy“ und „Pennertour“.\n\nSchnelle Ankunft heißt hohe Geschwindigkeit am Ziel. Aerobraking dabei kann das Schiff verbrennen: Der Mod prüft das nicht. „Manöver ausführen“ wählt Beginn und Richtung der Bremsung selbst, damit die Umlaufbahn wie im Knoten wird.\n\nFehlerkorrektur: {0} % auf Aufstieg und Landung, {1} % auf einen Transfer zwischen Planeten, {2} % auf einen Transfer innerhalb eines Systems (Planet und Monde). Auf „Routen“ steht sie als Zeile vor der Summe und zählt dazu.",
                "Was Δv enthält",
                "Startfenster: Abflug samt Ebenenwechsel und Einfangen in den niedrigen Orbit am Ziel. Bei einem Mond auch das Verlassen des Mondes oder der Weg zu ihm und das Einfangen dort. "
                + "Aufstieg, Landung, Korrekturen und Rückkehr fehlen. Bei den schnellen Tarifen sind Aufstieg, Landung und eine Fehlerkorrektur aber vom Vorrat abgezogen.\n\n"
                + "Routen: was eingeschaltet ist - Aufstieg, Landung, Rückweg; mit Aerobremsung kostet das Bremsen in der Atmosphäre null. "
                + "Korrekturen fehlen. Unter der Summe steht, was gerade enthalten ist.\n\n"
                + "Deshalb unterscheiden sich die Zahlen: Routen rechnet standardmäßig Aufstieg, Landung, Rückkehr und Aerobremsung mit, Startfenster nicht.",
            } },
            { Lang.French, new[] {
                "Tarifs : plan clodo, éco, premium, à fond",
                "Sous chaque planète se trouvent des lignes de tarifs, du moins cher au plus cher. « Éco » est le transfert le moins cher de la prochaine fenêtre. « Plan clodo » est une autre fenêtre dans l'année, moins chère d'au moins 300 m/s : on attend plus, on dépense moins. « Premium » est plus rapide qu\'« Éco » pour un prix à mi-chemin entre celui-ci et tout ce qui reste de la réserve, « À fond ! » est le plus court pour tout le reste. Jamais de « À fond ! » sans « Premium » : une seule option rapide s\'appelle « Premium ». Un clic sur une ligne choisit le tarif : les détails et « Créer la manœuvre » le suivent.\n\nD'abord on retire de la réserve une correction d\'erreurs, l'ascension (si le vaisseau est encore au sol) et l'atterrissage à destination. Le reste paie le départ, le transfert et la capture.\n\nDans « Itinéraires » les mêmes lignes sont sous l'éjection, un seul choix pour tout l'itinéraire ; ascensions et atterrissages selon les cases cochées. Sans « Retour » c\'est pareil ; avec, « Premium » donne jusqu'à la moitié à l'aller et jusqu'à la moitié au retour, et « À fond ! » revient par le chemin le moins cher.\n\nPas de ligne rapide si le gain est inférieur à 10 % ou si la réserve ne suffit pas ; sans vaisseau restent « Éco » et « Plan clodo ».\n\nUne arrivée rapide, c'est une grande vitesse à destination. L'aérofreinage à cette vitesse peut brûler le vaisseau : le mod ne le vérifie pas. « Exécuter la manœuvre » choisit seul le début et la direction du freinage pour obtenir l'orbite du nœud.\n\nCorrection d\'erreurs : {0} % sur l\'ascension et l\'atterrissage, {1} % sur un transfert entre planètes, {2} % sur un transfert au sein d\'un système (une planète et ses lunes). Dans « Itinéraires », c\'est une ligne avant le total, comprise dedans.",
                "Ce que compte Δv",
                "Fenêtres de tir : le départ avec changement de plan et la capture en orbite basse de la cible. Pour une lune, aussi le départ de celle-ci, ou le transfert vers elle et la capture. "
                + "Ascension, atterrissage, corrections et retour ne sont pas comptés. Dans les tarifs rapides, l'ascension, l'atterrissage et une correction d\'erreurs sont pourtant retirés de la réserve.\n\n"
                + "Trajets : ce que les options activent - ascension, atterrissage, retour ; avec l'aérofreinage, freiner dans l'air coûte zéro. "
                + "Les corrections ne sont pas comptées. La ligne sous le total dit ce qui est compté.\n\n"
                + "D'où l'écart entre les onglets : par défaut les trajets comptent ascension, atterrissage, retour et aérofreinage, pas les fenêtres de tir.",
            } },
            { Lang.Spanish, new[] {
                "Tarifas: plan cutre, turista, premium, a tope",
                "Bajo cada planeta hay filas de tarifas, de barata a cara. «Turista» es el traslado más barato de la ventana más próxima. «Plan cutre» es otra ventana dentro de un año, al menos 300 m/s más barata: esperas más y gastas menos. «Premium» es más rápido que «Turista» por un precio a medio camino entre este y todo lo que queda de la reserva, «¡A tope!» es el más corto por todo lo que queda. Nunca hay «¡A tope!» sin «Premium»: una única opción rápida se llama «Premium». Un clic en una fila elige la tarifa: los detalles y «Crear maniobra» la siguen.\n\nPrimero se descuentan de la reserva la corrección de errores, el ascenso (si la nave sigue en el suelo) y el aterrizaje en el destino. Lo que queda paga la salida, el traslado y la captura.\n\nEn «Rutas» las mismas filas están bajo la eyección, una sola elección para toda la ruta; ascensos y aterrizajes según las casillas. Sin «Regreso» es igual; con él, «Premium» da hasta la mitad a la ida y hasta la mitad a la vuelta, y «¡A tope!» vuelve por el camino más barato.\n\nNo hay fila rápida si la ganancia es menor del 10 % o la reserva no alcanza; sin nave quedan «Turista» y «Plan cutre».\n\nLlegar rápido es llegar con mucha velocidad. El aerofrenado a esa velocidad puede quemar la nave: el mod no lo comprueba. «Ejecutar maniobra» elige solo el inicio y la dirección del frenado para que salga la órbita del nodo.\n\nCorrección de errores: {0} % en ascenso y aterrizaje, {1} % en un traslado entre planetas, {2} % en un traslado dentro de un sistema (un planeta y sus lunas). En «Rutas» es una línea antes del total e incluida en él.",
                "Qué incluye Δv",
                "Ventanas de lanzamiento: la salida con cambio de plano y la captura en órbita baja del destino. Con una luna, también salir de ella o el traslado a ella y la captura allí. "
                + "No incluye ascenso, aterrizaje, correcciones ni regreso. Aun así, en las tarifas rápidas el ascenso, el aterrizaje y la corrección de errores se descuentan de la reserva.\n\n"
                + "Rutas: lo que activan las opciones - ascenso, aterrizaje, regreso; con aerofrenado, frenar en el aire cuesta cero. "
                + "Las correcciones no se incluyen. Bajo el total se dice qué se cuenta ahora.\n\n"
                + "Por eso difieren las pestañas: las rutas cuentan por defecto ascenso, aterrizaje, regreso y aerofrenado; las ventanas, no.",
            } },
            { Lang.Italian, new[] {
                "Tariffe: da barbone, economy, premium, a tutta",
                "Sotto ogni pianeta ci sono righe di tariffe, dalla più economica alla più cara. «Economy» è il trasferimento più economico della prossima finestra. «Da barbone» è un'altra finestra entro un anno, più economica di almeno 300 m/s: aspetti di più, spendi di meno. «Premium» è più veloce di «Economy» a un prezzo a metà strada tra questo e tutto ciò che resta della riserva, «A tutta!» è il più breve con tutto il resto. Non c\'è «A tutta!» senza «Premium»: un\'unica opzione veloce si chiama «Premium». Un clic su una riga sceglie la tariffa: i dettagli e «Crea manovra» la seguono.\n\nPrima si tolgono dalla riserva la correzione degli errori, l'ascesa (se la nave è ancora a terra) e l'atterraggio sulla destinazione. Il resto paga partenza, trasferimento e cattura.\n\nIn «Rotte» le stesse righe stanno sotto l'eiezione, una sola scelta per tutta la rotta; ascese e atterraggi secondo le caselle. Senza «Ritorno» è lo stesso; con esso, «Premium» dà fino a metà all'andata e fino a metà al ritorno, mentre «A tutta!» torna per la via più economica.\n\nNon c'è riga veloce se il guadagno è sotto il 10 % o la riserva non basta; senza nave restano «Economy» e «Da barbone».\n\nArrivare in fretta significa grande velocità sulla destinazione. L'aerofrenata a quella velocità può bruciare la nave: la mod non lo controlla. «Esegui manovra» sceglie da sé inizio e direzione della frenata perché l'orbita risulti come nel nodo.\n\nCorrezione degli errori: {0} % su ascesa e atterraggio, {1} % su un trasferimento tra pianeti, {2} % su un trasferimento dentro un sistema (un pianeta e le sue lune). In «Rotte» è una riga prima del totale, compresa in esso.",
                "Che cosa comprende Δv",
                "Finestre di lancio: partenza con cambio di piano e cattura in orbita bassa della destinazione. Per una luna anche la partenza da essa, o il trasferimento verso di essa e la cattura. "
                + "Non comprende ascesa, atterraggio, correzioni e ritorno. Per le tariffe veloci però ascesa, atterraggio e la correzione degli errori sono tolti dalla riserva.\n\n"
                + "Percorsi: ciò che le opzioni attivano - ascesa, atterraggio, ritorno; con l'aerofrenata frenare nell'aria costa zero. "
                + "Le correzioni non sono comprese. Sotto il totale è scritto che cosa è contato ora.\n\n"
                + "Per questo le schede differiscono: i percorsi contano di norma ascesa, atterraggio, ritorno e aerofrenata, le finestre no.",
            } },
            { Lang.Portuguese, new[] {
                "Tarifas: mochileiro, econômica, premium, com tudo",
                "Sob cada planeta há linhas de tarifas, da mais barata à mais cara. «Econômica» é a transferência mais barata da próxima janela. «Mochileiro» é outra janela dentro de um ano, pelo menos 300 m/s mais barata: espera-se mais e gasta-se menos. «Premium» é mais rápida que a «Econômica» por um preço a meio caminho entre ela e tudo o que resta da reserva, «Com tudo!» é a mais curta com tudo o que resta. Não há «Com tudo!» sem «Premium»: uma única opção rápida chama-se «Premium». Um clique na linha escolhe a tarifa: os detalhes e «Criar manobra» a seguem.\n\nPrimeiro descontam-se da reserva a correção de erros, a subida (se a nave ainda está no chão) e o pouso no destino. O que sobra paga a partida, a transferência e a captura.\n\nEm «Rotas» as mesmas linhas ficam sob a ejeção, uma só escolha para a rota toda; subidas e pousos conforme as caixas marcadas. Sem «Retorno» é igual; com ele, «Premium» dá até metade para a ida e até metade para a volta, e «Com tudo!» volta pelo caminho mais barato.\n\nNão há linha rápida se o ganho for menor que 10 % ou a reserva não bastar; sem nave ficam «Econômica» e «Mochileiro».\n\nChegar rápido é chegar com muita velocidade. A aerofrenagem nessa velocidade pode queimar a nave: o mod não verifica isso. «Executar manobra» escolhe sozinho o início e a direção da frenagem para sair a órbita do nó.\n\nCorreção de erros: {0} % na subida e no pouso, {1} % numa transferência entre planetas, {2} % numa transferência dentro de um sistema (um planeta e suas luas). Em «Rotas» é uma linha antes do total, incluída nele.",
                "O que Δv inclui",
                "Janelas de lançamento: partida com mudança de plano e captura na órbita baixa do destino. Para uma lua, também a saída dela, ou a transferência até ela e a captura lá. "
                + "Não inclui subida, pouso, correções nem retorno. Nos modos rápidos, porém, a subida, o pouso e a correção de erros são descontados da reserva.\n\n"
                + "Rotas: o que as opções ligam - subida, pouso, retorno; com aerofrenagem, frear no ar custa zero. "
                + "Correções não entram. Abaixo do total está escrito o que é contado agora.\n\n"
                + "Por isso as abas diferem: as rotas contam por padrão subida, pouso, retorno e aerofrenagem, e as janelas não.",
            } },
            { Lang.Japanese, new[] {
                "料金プラン：貧乏旅行、エコノミー、プレミアム、全力",
                "各惑星の下には料金プランの行が、安い順に並びます。「エコノミー」は直近のウィンドウで最も安い遷移です。「貧乏旅行」は1年以内の別のウィンドウで、300 m/s以上安いものです。長く待つ代わりに消費が減ります。「プレミアム」はエコノミーと残り全部の中間の値段で、エコノミーより速く着きます。「全力！」は残り全部を使う最短の遷移です。「プレミアム」なしの「全力！」はありません。速い選択肢が一つだけなら、それは「プレミアム」と呼びます。行をクリックするとプランが選ばれ、詳細と「マヌーバを作成」がそれに従います。\n\nまず残量から誤差修正、上昇（機体がまだ地表にある場合）、目的地への着陸を差し引きます。残りが出発、遷移、捕獲に使われます。\n\n「ルート」では同じ行が離脱噴射の下に並び、選択はルート全体で一つです。上昇と着陸はチェックしたものです。「帰還」がなければ同じ計算です。ある場合、「プレミアム」は往路と復路にそれぞれ半分まで使い、「全力！」は最も安い経路で帰ります。\n\n短縮が10 %未満か残量が足りない場合、高速の行は出ません。機体がないときは「エコノミー」と「貧乏旅行」だけです。\n\n速い到着は目的地で高速になるということです。その速度でのエアロブレーキは機体を燃やすことがあります。modは確認しません。「マヌーバを実行」は減速の開始と向きを自分で選び、ノードどおりの軌道にします。\n\n誤差修正：上昇と着陸は{0} %、惑星間の遷移は{1} %、同じ系内（惑星と衛星）の遷移は{2} %です。「ルート」では合計の前の行に出て、合計に含まれます。",
                "Δvに含まれるもの",
                "打ち上げウィンドウ: 軌道面変更を含む出発と、目的地の低軌道への捕獲。衛星では、そこからの離脱、またはそこへの遷移と捕獲も含みます。"
                + "上昇、着陸、修正、帰還は含みません。ただし高速の各プランでは、上昇、着陸、誤差修正が残量から差し引かれています。\n\n"
                + "経路: オンにした項目、つまり上昇、着陸、帰還。大気ブレーキがオンなら、大気での減速は0です。"
                + "修正は含みません。合計の下に、いま数えているものが書かれています。\n\n"
                + "そのため数値はタブによって違います。経路は初期設定で上昇、着陸、帰還、大気ブレーキを数え、打ち上げウィンドウは数えません。",
            } },
            { Lang.Chinese, new[] {
                "票价：穷游、经济舱、豪华舱、梭哈",
                "每颗行星下面是各档票价，从便宜到贵排列。“经济舱”是最近窗口中最省的转移。“穷游”是一年内另一个至少省 300 m/s 的窗口：等得更久，花得更少。“豪华舱”比经济舱快，价格在经济舱和全部剩余余量的正中间；“梭哈！”用掉全部剩余，走最短的路。不会只有“梭哈！”而没有“豪华舱”：只有一个快速选项时，它叫“豪华舱”。点击某一行即选定该档：详情和“创建机动”随之而定。\n\n先从余量中扣除误差修正、上升（飞船仍在地面时）以及在目标处的着陆。剩下的用于出发、转移和捕获。\n\n在“路线”页中，同样的行位于逃逸点火下方，整条路线只选一次；上升和着陆以勾选为准。没有“返程”时算法相同；带“返程”时，“豪华舱”去程和返程各最多用一半，“梭哈！”走最省的路返回。\n\n如果缩短不到 10 % 或余量不足，就没有快速档；没有飞船时只剩“经济舱”和“穷游”。\n\n快速到达意味着在目标处速度很高。以这样的速度气动刹车可能烧毁飞船：本模组不做检查。“执行机动”会自行选择刹车的开始时刻和方向，使轨道与节点一致。\n\n误差修正：上升和着陆 {0} %，行星间转移 {1} %，同一系统内（行星与卫星）的转移 {2} %。在“路线”中它是合计前的一行，并计入合计。",
                "Δv 包括什么",
                "发射窗口: 含轨道面变更的出发和进入目标低轨道的捕获。对于卫星，还包括离开它，或转移到它并在那里捕获。"
                + "不包括上升、着陆、修正和返回。但在快速档中，上升、着陆和误差修正已从飞船余量中扣除。\n\n"
                + "路线: 选项所打开的内容，即上升、着陆、返回；打开大气制动时，靠大气减速为0。"
                + "不包括修正。合计下方写明当前计入了什么。\n\n"
                + "因此两页的数字不同: 路线默认计入上升、着陆、返回和大气制动，发射窗口则不计。",
            } },
        };
    }
}
