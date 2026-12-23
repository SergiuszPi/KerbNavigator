using System.Collections.Generic;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Ui;

namespace KerbNavigator.Launch
{
    /// <summary>
    /// Два раздела справки, общие у «Окон запуска» и «Маршрутов» (2026-12-23): переключатель «Лететь» и что входит в Δv
    /// на каждой вкладке. Написаны один раз, чтобы вкладки не спорили. Русский - исходный. {0} - доля на коррекции из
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
            return string.Format(Text[lang][1], TravelBudget.ReservePercent);
        }

        public static string IncludedTitle(Lang lang)
        {
            return Text[lang][2];
        }

        public static string Included(Lang lang)
        {
            return string.Format(Text[lang][3], TravelBudget.ReservePercent);
        }

        private static readonly Dictionary<Lang, string[]> Text = new Dictionary<Lang, string[]>
        {
            { Lang.Russian, new[] {
                "Лететь: экономно, быстро, на весь запас",
                "«Экономно» - самый дешёвый перелёт. «Быстро» и «На весь запас» ищут самый короткий, на который хватает запаса корабля. "
                + "Выбор общий у «Окон запуска» и «Маршрутов» и запоминается.\n\n"
                + "Сначала из запаса вычитаются {0} % на коррекции, взлёт (если корабль ещё на поверхности) и посадка на цель. То, что осталось, "
                + "идёт на отлёт, перелёт и захват: «Быстро» тратит до половины, «На весь запас» - всё.\n\n"
                + "На «Маршрутах» взлёты и посадки - те, что включены галочками: снятая не вычитается, посадка об атмосферу стоит ноль. "
                + "С «Возвратом» «Быстро» отдаёт до половины остатка на дорогу туда и до половины обратно, а «На весь запас» возвращается самой дешёвой дорогой "
                + "и всё прочее тратит на дорогу туда.\n\n"
                + "Быстрее меньше чем на 10 % или не хватает запаса - показан экономный перелёт, и рядом сказано почему. Пока работает двигатель, "
                + "предел не меняется; потом - если запас изменился больше чем на 5 %.\n\n"
                + "Быстрый прилёт - это большая скорость у цели. Аэроторможение на ней может сжечь корабль: мод этого не проверяет. "
                + "«Выполнить манёвр» сам подбирает начало и направление торможения, чтобы орбита вышла по узлу. Если оно длится дольше 10 минут, запаса на ошибку мало: берите перицентр подлёта не ниже 100 км и проверьте орбиту сразу после.",
                "Что входит в Δv",
                "«Окна запуска»: отлёт с поворотом плоскости и захват на низкую орбиту цели. У спутника - ещё уход с него или переход к нему и захват там. "
                + "Не входят взлёт, посадка, коррекции и возврат. Но из запаса корабля в быстрых режимах взлёт, посадка и {0} % на коррекции вычтены.\n\n"
                + "«Маршруты»: то, что включено галочками, - взлёт, посадка, обратный путь; с аэроторможением торможение об атмосферу стоит ноль. "
                + "Коррекции не входят. Под «Итого» написано, что учтено сейчас.\n\n"
                + "Поэтому числа вкладок различаются: «Маршруты» по умолчанию считают взлёт, посадку, возврат и аэроторможение, а «Окна запуска» - нет.",
            } },
            { Lang.English, new[] {
                "Fly: economy, fast, full stock",
                "“Economy” is the cheapest transfer. “Fast” and “Full stock” look for the shortest one the ship's Δv allows. "
                + "The choice is shared by Launch Windows and Routes and is remembered.\n\n"
                + "First, {0} % for corrections, the ascent (if the ship is still on the ground) and the landing at the target are taken off the stock. What is left "
                + "pays for departure, transfer and capture: “Fast” spends up to half of it, “Full stock” all of it.\n\n"
                + "In Routes the ascents and landings are the ones switched on: an option that is off is not taken off, and a landing on air costs zero. "
                + "With “Return”, “Fast” gives up to half to the way out and up to half to the way back, while “Full stock” returns by the cheapest way "
                + "and spends everything else on the way out.\n\n"
                + "If the gain is under 10 % or the stock is too small, the cheapest transfer is shown, with the reason. While the engine runs "
                + "the limit does not change; afterwards it does if the stock changed by more than 5 %.\n\n"
                + "A fast arrival means high speed at the target. Aerobraking at that speed may burn the ship up: the mod does not check it. "
                + "“Execute maneuver” picks the start and direction of the braking burn itself, so that the orbit comes out as the node planned. If the burn lasts over 10 minutes there is little room for error: keep the approach periapsis at 100 km or higher and check the orbit right after.",
                "What Δv includes",
                "Launch Windows: departure with the plane change and capture into low orbit at the target. For a moon also leaving it, or the transfer to it and capture there. "
                + "Ascent, landing, corrections and return are not included. In the fast modes, though, the ascent, the landing and {0} % for corrections are taken off the ship's stock.\n\n"
                + "Routes: whatever the options switch on - ascent, landing, the way back; with aerobraking, braking on air costs zero. "
                + "Corrections are not included. The line under “Total” says what is counted now.\n\n"
                + "That is why the tabs differ: by default Routes counts ascent, landing, return and aerobraking, and Launch Windows does not.",
            } },
            { Lang.Polish, new[] {
                "Lot: oszczędnie, szybko, cały zapas",
                "„Oszczędnie” to najtańszy przelot. „Szybko” i „Cały zapas” szukają najkrótszego, na jaki pozwala Δv statku. "
                + "Wybór jest wspólny dla okien startowych i tras i jest zapamiętywany.\n\n"
                + "Najpierw od zapasu odejmuje się {0} % na korekty, start (jeśli statek stoi jeszcze na powierzchni) i lądowanie u celu. Reszta "
                + "idzie na odlot, przelot i przechwycenie: „Szybko” wydaje do połowy, „Cały zapas” wszystko.\n\n"
                + "Na trasach starty i lądowania to te włączone opcjami: wyłączone nie jest odejmowane, a lądowanie z hamowaniem w atmosferze kosztuje zero. "
                + "Z „Powrotem” tryb „Szybko” daje do połowy na drogę tam i do połowy z powrotem, a „Cały zapas” wraca najtańszą drogą "
                + "i całą resztę wydaje na drogę tam.\n\n"
                + "Gdy zysk jest mniejszy niż 10 % albo zapas nie wystarcza, pokazany jest najtańszy przelot i powód. Gdy silnik pracuje, "
                + "limit się nie zmienia; potem zmienia się, jeśli zapas zmienił się o ponad 5 %.\n\n"
                + "Szybki przylot to duża prędkość u celu. Hamowanie aerodynamiczne może wtedy spalić statek: mod tego nie sprawdza. "
                + "„Wykonaj manewr” sam dobiera początek i kierunek hamowania, by orbita wyszła zgodnie z węzłem. Jeśli trwa ono ponad 10 minut, zapas na błąd jest mały: zostaw perycentrum podejścia na co najmniej 100 km i od razu potem sprawdź orbitę.",
                "Co obejmuje Δv",
                "Okna startowe: odlot ze zmianą płaszczyzny i przechwycenie na niską orbitę celu. Przy księżycu także odlot z niego albo przelot do niego i przechwycenie. "
                + "Bez startu, lądowania, korekt i powrotu. W szybkich trybach start, lądowanie i {0} % na korekty są jednak odjęte od zapasu statku.\n\n"
                + "Trasy: to, co włączono opcjami - start, lądowanie, powrót; z hamowaniem aerodynamicznym hamowanie w atmosferze kosztuje zero. "
                + "Korekty nie są wliczone. Pod sumą napisano, co jest teraz wliczone.\n\n"
                + "Dlatego liczby na kartach się różnią: trasy domyślnie liczą start, lądowanie, powrót i hamowanie aerodynamiczne, a okna startowe nie.",
            } },
            { Lang.German, new[] {
                "Flug: sparsam, schnell, ganzer Vorrat",
                "„Sparsam“ ist der günstigste Transfer. „Schnell“ und „Ganzer Vorrat“ suchen den kürzesten, den das Δv des Schiffs erlaubt. "
                + "Die Wahl gilt für Startfenster und Routen gemeinsam und wird gespeichert.\n\n"
                + "Zuerst werden {0} % für Korrekturen, der Aufstieg (wenn das Schiff noch am Boden steht) und die Landung am Ziel vom Vorrat abgezogen. Der Rest "
                + "bezahlt Abflug, Transfer und Einfangen: „Schnell“ nutzt bis zur Hälfte, „Ganzer Vorrat“ alles.\n\n"
                + "Bei den Routen zählen die eingeschalteten Aufstiege und Landungen: Abgeschaltetes wird nicht abgezogen, eine Landung mit der Atmosphäre kostet null. "
                + "Mit „Rückkehr“ gibt „Schnell“ bis zur Hälfte für den Hinweg und bis zur Hälfte für den Rückweg aus, „Ganzer Vorrat“ kehrt auf dem günstigsten Weg zurück "
                + "und steckt alles andere in den Hinweg.\n\n"
                + "Liegt der Gewinn unter 10 % oder reicht der Vorrat nicht, wird der günstigste Transfer mit dem Grund gezeigt. Während das Triebwerk läuft, "
                + "ändert sich die Grenze nicht; danach nur, wenn sich der Vorrat um mehr als 5 % geändert hat.\n\n"
                + "Schnelle Ankunft heißt hohe Geschwindigkeit am Ziel. Eine Aerobremsung kann das Schiff dann verglühen lassen: Die Mod prüft das nicht. "
                + "„Manöver ausführen“ wählt Beginn und Richtung der Bremsung selbst, damit der Orbit dem Knoten entspricht. Dauert sie über 10 Minuten, bleibt wenig Spielraum: Die Periapsis des Anflugs sollte mindestens 100 km hoch liegen; prüfe den Orbit gleich danach.",
                "Was Δv enthält",
                "Startfenster: Abflug samt Ebenenwechsel und Einfangen in den niedrigen Orbit am Ziel. Bei einem Mond auch das Verlassen des Mondes oder der Weg zu ihm und das Einfangen dort. "
                + "Aufstieg, Landung, Korrekturen und Rückkehr fehlen. In den schnellen Modi sind Aufstieg, Landung und {0} % für Korrekturen aber vom Vorrat abgezogen.\n\n"
                + "Routen: was eingeschaltet ist - Aufstieg, Landung, Rückweg; mit Aerobremsung kostet das Bremsen in der Atmosphäre null. "
                + "Korrekturen fehlen. Unter der Summe steht, was gerade enthalten ist.\n\n"
                + "Deshalb unterscheiden sich die Zahlen: Routen rechnet standardmäßig Aufstieg, Landung, Rückkehr und Aerobremsung mit, Startfenster nicht.",
            } },
            { Lang.French, new[] {
                "Vol : économique, rapide, toute la réserve",
                "«Économique» est le transfert le moins cher. «Rapide» et «Toute la réserve» cherchent le plus court que permet le Δv du vaisseau. "
                + "Le choix est commun aux fenêtres de tir et aux trajets, et il est mémorisé.\n\n"
                + "On retire d'abord de la réserve {0} % pour les corrections, l'ascension (si le vaisseau est encore au sol) et l'atterrissage sur la cible. Le reste "
                + "paie le départ, le transfert et la capture : «Rapide» en dépense jusqu'à la moitié, «Toute la réserve» la totalité.\n\n"
                + "Dans les trajets, seuls comptent les ascensions et atterrissages activés : une option désactivée n'est pas retirée, un atterrissage freiné par l'air coûte zéro. "
                + "Avec «Retour», «Rapide» donne jusqu'à la moitié à l'aller et jusqu'à la moitié au retour, «Toute la réserve» revient par le chemin le moins cher "
                + "et dépense tout le reste à l'aller.\n\n"
                + "Si le gain est inférieur à 10 % ou si la réserve ne suffit pas, le transfert le moins cher est affiché avec la raison. Tant que le moteur tourne, "
                + "la limite ne change pas ; ensuite, seulement si la réserve a varié de plus de 5 %.\n\n"
                + "Arriver vite, c'est arriver avec une grande vitesse. L'aérofreinage peut alors brûler le vaisseau : le mod ne le vérifie pas. "
                + "«Exécuter la manœuvre» choisit lui-même le début et la direction du freinage pour que l'orbite soit celle du nœud. S'il dure plus de 10 minutes, la marge d'erreur est faible : gardez le périapse d'approche à 100 km au moins et vérifiez l'orbite aussitôt après.",
                "Ce que compte Δv",
                "Fenêtres de tir : le départ avec changement de plan et la capture en orbite basse de la cible. Pour une lune, aussi le départ de celle-ci, ou le transfert vers elle et la capture. "
                + "Ascension, atterrissage, corrections et retour ne sont pas comptés. Dans les modes rapides, l'ascension, l'atterrissage et {0} % pour les corrections sont pourtant retirés de la réserve.\n\n"
                + "Trajets : ce que les options activent - ascension, atterrissage, retour ; avec l'aérofreinage, freiner dans l'air coûte zéro. "
                + "Les corrections ne sont pas comptées. La ligne sous le total dit ce qui est compté.\n\n"
                + "D'où l'écart entre les onglets : par défaut les trajets comptent ascension, atterrissage, retour et aérofreinage, pas les fenêtres de tir.",
            } },
            { Lang.Spanish, new[] {
                "Vuelo: económico, rápido, toda la reserva",
                "«Económico» es el traslado más barato. «Rápido» y «Toda la reserva» buscan el más corto que permite el Δv de la nave. "
                + "La elección es común a las ventanas de lanzamiento y las rutas, y se recuerda.\n\n"
                + "Primero se descuentan de la reserva el {0} % para correcciones, el ascenso (si la nave sigue en tierra) y el aterrizaje en el destino. Lo que queda "
                + "paga la salida, el traslado y la captura: «Rápido» gasta hasta la mitad, «Toda la reserva» todo.\n\n"
                + "En las rutas cuentan los ascensos y aterrizajes activados: lo desactivado no se descuenta y un aterrizaje frenado por el aire cuesta cero. "
                + "Con «Regreso», «Rápido» da hasta la mitad a la ida y hasta la mitad a la vuelta; «Toda la reserva» vuelve por el camino más barato "
                + "y gasta todo lo demás en la ida.\n\n"
                + "Si la ganancia es menor del 10 % o la reserva no alcanza, se muestra el traslado más barato y el motivo. Con el motor encendido "
                + "el límite no cambia; después, solo si la reserva cambió más del 5 %.\n\n"
                + "Llegar rápido es llegar con mucha velocidad. El aerofrenado puede quemar entonces la nave: el mod no lo comprueba. "
                + "«Ejecutar maniobra» elige el inicio y la dirección del frenado para que la órbita salga según el nodo. Si dura más de 10 minutos, el margen de error es pequeño: deja el periapsis de llegada a 100 km o más y revisa la órbita justo después.",
                "Qué incluye Δv",
                "Ventanas de lanzamiento: la salida con cambio de plano y la captura en órbita baja del destino. Con una luna, también salir de ella o el traslado a ella y la captura allí. "
                + "No incluye ascenso, aterrizaje, correcciones ni regreso. Aun así, en los modos rápidos el ascenso, el aterrizaje y el {0} % para correcciones se descuentan de la reserva.\n\n"
                + "Rutas: lo que activan las opciones - ascenso, aterrizaje, regreso; con aerofrenado, frenar en el aire cuesta cero. "
                + "Las correcciones no se incluyen. Bajo el total se dice qué se cuenta ahora.\n\n"
                + "Por eso difieren las pestañas: las rutas cuentan por defecto ascenso, aterrizaje, regreso y aerofrenado; las ventanas, no.",
            } },
            { Lang.Italian, new[] {
                "Volo: economico, veloce, tutta la riserva",
                "«Economico» è il trasferimento meno caro. «Veloce» e «Tutta la riserva» cercano il più breve permesso dal Δv della nave. "
                + "La scelta è comune a finestre di lancio e percorsi e viene ricordata.\n\n"
                + "Prima si tolgono dalla riserva il {0} % per le correzioni, l'ascesa (se la nave è ancora a terra) e l'atterraggio sulla destinazione. Il resto "
                + "paga partenza, trasferimento e cattura: «Veloce» ne spende fino a metà, «Tutta la riserva» tutto.\n\n"
                + "Nei percorsi contano le ascese e gli atterraggi attivati: ciò che è spento non viene tolto, un atterraggio frenato dall'aria costa zero. "
                + "Con «Ritorno», «Veloce» dà fino a metà all'andata e fino a metà al ritorno; «Tutta la riserva» torna per la via più economica "
                + "e spende tutto il resto all'andata.\n\n"
                + "Se il guadagno è sotto il 10 % o la riserva non basta, è mostrato il trasferimento più economico con il motivo. A motore acceso "
                + "il limite non cambia; dopo, solo se la riserva è cambiata di più del 5 %.\n\n"
                + "Arrivare in fretta vuol dire arrivare veloci. L'aerofrenata può allora bruciare la nave: la mod non lo controlla. "
                + "«Esegui manovra» sceglie da sé l'inizio e la direzione della frenata, così l'orbita viene come da nodo. Se dura più di 10 minuti il margine d'errore è piccolo: tieni il periapside di arrivo ad almeno 100 km e controlla subito dopo l'orbita.",
                "Che cosa comprende Δv",
                "Finestre di lancio: partenza con cambio di piano e cattura in orbita bassa della destinazione. Per una luna anche la partenza da essa, o il trasferimento verso di essa e la cattura. "
                + "Non comprende ascesa, atterraggio, correzioni e ritorno. Nelle modalità veloci però ascesa, atterraggio e {0} % per le correzioni sono tolti dalla riserva.\n\n"
                + "Percorsi: ciò che le opzioni attivano - ascesa, atterraggio, ritorno; con l'aerofrenata frenare nell'aria costa zero. "
                + "Le correzioni non sono comprese. Sotto il totale è scritto che cosa è contato ora.\n\n"
                + "Per questo le schede differiscono: i percorsi contano di norma ascesa, atterraggio, ritorno e aerofrenata, le finestre no.",
            } },
            { Lang.Portuguese, new[] {
                "Voo: econômico, rápido, toda a reserva",
                "“Econômico” é a transferência mais barata. “Rápido” e “Toda a reserva” procuram a mais curta que o Δv da nave permite. "
                + "A escolha vale para as janelas de lançamento e as rotas e fica guardada.\n\n"
                + "Primeiro saem da reserva {0} % para correções, a subida (se a nave ainda está no solo) e o pouso no destino. O que sobra "
                + "paga partida, transferência e captura: “Rápido” gasta até a metade, “Toda a reserva” gasta tudo.\n\n"
                + "Nas rotas contam as subidas e os pousos ligados: o que está desligado não é descontado, e um pouso freado pelo ar custa zero. "
                + "Com “Retorno”, “Rápido” dá até a metade à ida e até a metade à volta; “Toda a reserva” volta pelo caminho mais barato "
                + "e gasta todo o resto na ida.\n\n"
                + "Se o ganho for menor que 10 % ou a reserva não bastar, aparece a transferência mais barata e o motivo. Com o motor ligado "
                + "o limite não muda; depois, só se a reserva mudou mais de 5 %.\n\n"
                + "Chegar rápido é chegar com muita velocidade. A aerofrenagem pode então queimar a nave: o mod não verifica isso. "
                + "“Executar manobra” escolhe o início e a direção da frenagem para que a órbita saia conforme o nó. Se ela durar mais de 10 minutos, a margem de erro é pequena: deixe o periapse da chegada em 100 km ou mais e confira a órbita logo depois.",
                "O que Δv inclui",
                "Janelas de lançamento: partida com mudança de plano e captura na órbita baixa do destino. Para uma lua, também a saída dela, ou a transferência até ela e a captura lá. "
                + "Não inclui subida, pouso, correções nem retorno. Nos modos rápidos, porém, a subida, o pouso e {0} % para correções são descontados da reserva.\n\n"
                + "Rotas: o que as opções ligam - subida, pouso, retorno; com aerofrenagem, frear no ar custa zero. "
                + "Correções não entram. Abaixo do total está escrito o que é contado agora.\n\n"
                + "Por isso as abas diferem: as rotas contam por padrão subida, pouso, retorno e aerofrenagem, e as janelas não.",
            } },
            { Lang.Japanese, new[] {
                "飛行: 節約、高速、残量すべて",
                "「節約」は最も安い遷移です。「高速」と「残量すべて」は、機体のΔvで可能な最も短い遷移を探します。"
                + "選択は打ち上げウィンドウと経路で共通で、記憶されます。\n\n"
                + "まず残量から、修正用の{0} %、上昇 (機体がまだ地上にある場合)、目的地への着陸を差し引きます。残りを"
                + "出発、遷移、捕獲に使います。「高速」は半分まで、「残量すべて」は全部です。\n\n"
                + "経路では、オンにした上昇と着陸だけを数えます。オフのものは差し引かず、大気で減速する着陸は0です。"
                + "「帰還」がオンなら、「高速」は往路に半分まで、復路に半分まで使い、「残量すべて」は最も安い道で帰り、"
                + "残りをすべて往路に使います。\n\n"
                + "短縮が10 %未満か残量が足りないときは、最も安い遷移を理由とともに表示します。エンジンの作動中は"
                + "上限が変わらず、その後は残量が5 %を超えて変わったときだけ変わります。\n\n"
                + "速い到着とは、目的地での速度が大きいことです。その速度での大気ブレーキは機体を燃やすおそれがあり、MODは確認しません。"
                + "「マニューバーを実行」は、軌道がノードどおりになるよう減速の開始と向きを自動で選びます。減速が10分を超えると誤差の余裕が小さいので、接近の近点を100 km以上にし、直後に軌道を確認してください。",
                "Δvに含まれるもの",
                "打ち上げウィンドウ: 軌道面変更を含む出発と、目的地の低軌道への捕獲。衛星では、そこからの離脱、またはそこへの遷移と捕獲も含みます。"
                + "上昇、着陸、修正、帰還は含みません。ただし高速の各モードでは、上昇、着陸、修正用の{0} %が残量から差し引かれています。\n\n"
                + "経路: オンにした項目、つまり上昇、着陸、帰還。大気ブレーキがオンなら、大気での減速は0です。"
                + "修正は含みません。合計の下に、いま数えているものが書かれています。\n\n"
                + "そのため数値はタブによって違います。経路は初期設定で上昇、着陸、帰還、大気ブレーキを数え、打ち上げウィンドウは数えません。",
            } },
            { Lang.Chinese, new[] {
                "飞行: 省油、快速、用尽余量",
                "“省油”是最省的转移。“快速”和“用尽余量”寻找飞船 Δv 所允许的最短转移。"
                + "发射窗口和路线共用这一选择，并会记住它。\n\n"
                + "先从余量中扣除{0} %用于修正、上升 (飞船仍在地面时) 以及在目标着陆。剩下的"
                + "用于出发、转移和捕获: “快速”最多用一半，“用尽余量”全部用完。\n\n"
                + "在路线中，只计入已打开的上升和着陆: 关闭的不扣除，靠大气减速的着陆为0。"
                + "打开“返回”时，“快速”去程最多用一半、返程最多用一半；“用尽余量”以最省的方式返回，"
                + "其余全部用于去程。\n\n"
                + "若缩短不到10 %或余量不足，则显示最省的转移并说明原因。发动机工作时"
                + "上限不变；之后仅当余量变化超过5 %时才改变。\n\n"
                + "快速到达意味着在目标处速度很大。此时大气制动可能烧毁飞船，本模组不检查这一点。"
                + "“执行机动”会自行选择减速的开始时刻和方向，使轨道符合节点计划。若减速超过10分钟，误差余量很小: 请把接近的近拱点保持在100 km以上，并在之后立即检查轨道。",
                "Δv 包括什么",
                "发射窗口: 含轨道面变更的出发和进入目标低轨道的捕获。对于卫星，还包括离开它，或转移到它并在那里捕获。"
                + "不包括上升、着陆、修正和返回。但在快速模式中，上升、着陆和用于修正的{0} %已从飞船余量中扣除。\n\n"
                + "路线: 选项所打开的内容，即上升、着陆、返回；打开大气制动时，靠大气减速为0。"
                + "不包括修正。合计下方写明当前计入了什么。\n\n"
                + "因此两页的数字不同: 路线默认计入上升、着陆、返回和大气制动，发射窗口则不计。",
            } },
        };
    }
}
