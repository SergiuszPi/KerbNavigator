using System.Collections.Generic;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Строки панели настроек под шестерёнкой (2026-10-30) - на десяти языках
    /// окна. Чего нет в таблице языка, берётся из английской. Имена тел
    /// подставляются в именительном падеже - как во всех вкладках, - поэтому
    /// строка целей построена списком через двоеточие.
    /// </summary>
    internal static class SettingsStrings
    {
        public static string T(string key)
        {
            Dictionary<string, string> table;
            string value;

            if (Table.TryGetValue(ModLanguage.Current, out table) && table.TryGetValue(key, out value))
            {
                return value;
            }
            if (Table[Lang.English].TryGetValue(key, out value))
            {
                return value;
            }
            return "?" + key;
        }

        private static readonly Dictionary<Lang, Dictionary<string, string>> Table =
            new Dictionary<Lang, Dictionary<string, string>>
        {
            { Lang.English, new Dictionary<string, string>
            {
                { "title", "Settings" },
                { "place", "Where windows appear" },
                { "placeHint", "Applies to both the main and the compact window. A window you drag stays there until you pick a place again or restart the game." },
                { "placeLeftTop", "Left, top" },
                { "placeRightTop", "Right, top" },
                { "placeLeftMiddle", "Left, middle" },
                { "placeRightMiddle", "Right, middle" },
                { "placeLeftBottom", "Left, bottom" },
                { "placeRightBottom", "Right, bottom" },
                { "back", "Back" },
                { "homeTours", "Tourists: nearby tours only" },
                { "homeToursTargets", "Targets: {0}; {1}: flyby and orbit, that is, leaving "
                                      + "the sphere of influence." },
                { "homeToursHint", "The game itself builds such tours at any prestige; far tours already "
                                   + "on offer are withdrawn at no cost. Accepted contracts are not touched." },
                { "homeToursNoHarmony", "Harmony not found: the game builds tours as before, and far ones "
                                        + "are only withdrawn from the offers, at no cost. "
                                        + "Accepted contracts are not touched." },
                { "homeToursCount", "Withdrawn since the game started: {0}" },
                { "homeToursUnavailable", "Available in career mode: at the Space Center, in flight "
                                          + "and in the Tracking Station." },
                { "debugWarnTitle", "Debugging is on" },
                { "debugWarnText", "Kerb Navigator debugging is enabled: autopilots write to the game log every second and a jitter measurement runs in flight. This slows the game down and makes KSP.log grow fast. Turn it off unless you are chasing a bug." },
                { "debugWarnOff", "Turn off" },
                { "debugWarnKeep", "Keep on" },
                { "newsTitle", "What's new in version {0}" },
                { "newsClose", "Close" },
                { "ratingTitle", "How do you like Kerb Navigator?" },
                { "ratingText", "Pick a star rating. A form opens in your browser with the rating filled in; a review is optional, and nothing is sent until you press Submit there." },
                { "ratingLater", "Not now" },
                { "ratingNever", "Don't ask again" },
                { "rateButton", "Rate the plugin" },
                { "news801", "- Airplane autopilot (jets): takeoff, altitude, heading and speed, a route of points, landing on a runway.\n- Helicopter autopilot (needs Breaking Ground): takeoff, hover, flight along points, landing.\n- Both are under \"Transport\" next to the rover; route points can be picked on the ground.\n- Window Finder: cheapest, nearest or least-braking window; departures from moons priced by the real plan.\n- Path Finder: aerobraking between moons; engine cost shown at high entry speed.\n- Fixed: spent solid boosters are dropped on ascent, moon departures no longer burn into the moon, tourist contract rewards, a stuck \"Recover Vessel\" button.\n- Airplane: the route and landing buttons span the window width." },
                { "debug", "Enable debugging" },
                { "igniAtmo", "Igni: atmosphere glow panel" },
                { "igniSurface", "Igni: surface colour panel" },
                { "igniVolcano", "Igni: effects and rocks panel" },
                { "igniCrystal", "Igni: sulfur crystal panel" },
                { "igniFountain", "Igni: lava fountain panel" },
                { "igniParts", "Igni: starship parts panel" },
                { "igniTeleport", "Igni: teleport to the starship" },
                { "debugHint", "Autopilots write to the game log once a second what they were told and what they got; in "
                               + "flight it also gets a measurement of camera and vessel jitter. The setting is shared by all saves and turns itself off when the game starts." },
                { "logsDownload", "Download logs" },
                { "logsWorking", "Collecting logs…" },
                { "logsSaved", "Saved: {0}" },
                { "logsFolder", "The archive is in the opened folder: {0}" },
                { "logsCancelled", "Cancelled." },
                { "logsFailed", "Could not collect logs: {0}" },
            } },
            { Lang.Russian, new Dictionary<string, string>
            {
                { "title", "Настройки" },
                { "place", "Где показывать окна" },
                { "placeHint", "Действует и на основное, и на компактное окно. Утащенное окно остаётся там, пока не выберете место снова или не перезапустите игру." },
                { "placeLeftTop", "Слева сверху" },
                { "placeRightTop", "Справа сверху" },
                { "placeLeftMiddle", "Слева по центру" },
                { "placeRightMiddle", "Справа по центру" },
                { "placeLeftBottom", "Слева снизу" },
                { "placeRightBottom", "Справа снизу" },
                { "back", "Назад" },
                { "homeTours", "Туристы: только ближние туры" },
                { "homeToursTargets", "Цели: {0}; {1} - пролёт и орбита, то есть выход "
                                      + "из сферы влияния." },
                { "homeToursHint", "Игра сама составляет такие туры любого престижа; уже предложенные "
                                   + "дальние снимаются без штрафа. Принятые контракты не трогаются." },
                { "homeToursNoHarmony", "Harmony не найден: игра составляет туры как прежде, а дальние "
                                        + "только снимаются с предложения, без штрафа. "
                                        + "Принятые контракты не трогаются." },
                { "homeToursCount", "Снято с запуска игры: {0}" },
                { "homeToursUnavailable", "Доступно в карьере: в космическом центре, в полёте "
                                          + "и в центре отслеживания." },
                { "debugWarnTitle", "Отладка включена" },
                { "debugWarnText", "В Kerb Navigator включена отладка: автопилоты каждую секунду пишут в журнал игры, а в полёте идёт замер дрожания картинки. Это замедляет игру и быстро раздувает KSP.log. Выключите её, если не ищете ошибку." },
                { "debugWarnOff", "Выключить" },
                { "debugWarnKeep", "Оставить" },
                { "newsTitle", "Что нового в версии {0}" },
                { "newsClose", "Закрыть" },
                { "ratingTitle", "Как вам Kerb Navigator?" },
                { "ratingText", "Выберите оценку. В браузере откроется форма с уже проставленной оценкой; отзыв писать необязательно, и пока вы не нажмёте там «Отправить», ничего не уходит." },
                { "ratingLater", "Не сейчас" },
                { "ratingNever", "Больше не спрашивать" },
                { "rateButton", "Оценить плагин" },
                { "news801", "- Автопилот самолёта (реактивные): взлёт, высота, курс и скорость, маршрут по точкам, посадка на полосу.\n- Автопилот вертолёта (нужен Breaking Ground): взлёт, висение, полёт по точкам, посадка.\n- Оба в разделе «Транспорт» рядом с ровером; точки маршрута можно ставить кликом по местности.\n- «Окна запуска»: самое дешёвое окно, ближайшее или с меньшим торможением; вылет от спутников считается по настоящему плану.\n- «Маршруты»: аэроторможение между спутниками; при большой скорости входа видна цена двигателем.\n- Исправлено: выгоревшие твердотопливные ускорители сбрасываются на взлёте, вылет от спутника не уходит в него, награда туристических контрактов, зависшая кнопка возврата аппарата.\n- Самолёт: кнопки точек и посадки растянуты на всю ширину окна." },
                { "debug", "Включить отладку" },
                { "igniAtmo", "Игни: панель свечения атмосферы" },
                { "igniSurface", "Игни: панель цвета поверхности" },
                { "igniVolcano", "Игни: панель эффектов и камней" },
                { "igniCrystal", "Игни: панель серных кристаллов" },
                { "igniFountain", "Игни: панель лавовых фонтанов" },
                { "igniParts", "Игни: панель деталей звездолёта" },
                { "igniTeleport", "Игни: телепортироваться к звездолёту" },
                { "debugHint", "Автопилоты раз в секунду пишут в журнал игры, что задано и что вышло; в полёте туда же идёт "
                               + "замер дрожания камеры и аппарата. Настройка общая для всех сохранений и сама выключается при запуске игры." },
                { "logsDownload", "Скачать логи" },
                { "logsWorking", "Собираю журналы…" },
                { "logsSaved", "Сохранено: {0}" },
                { "logsFolder", "Архив в открытой папке: {0}" },
                { "logsCancelled", "Отменено." },
                { "logsFailed", "Журналы собрать не вышло: {0}" },
            } },
            { Lang.Polish, new Dictionary<string, string>
            {
                { "title", "Ustawienia" },
                { "place", "Gdzie pokazywać okna" },
                { "placeHint", "Dotyczy okna głównego i małego. Przeciągnięte okno zostaje tam, dopóki nie wybierzesz miejsca ponownie lub nie uruchomisz gry od nowa." },
                { "placeLeftTop", "Z lewej u góry" },
                { "placeRightTop", "Z prawej u góry" },
                { "placeLeftMiddle", "Z lewej pośrodku" },
                { "placeRightMiddle", "Z prawej pośrodku" },
                { "placeLeftBottom", "Z lewej na dole" },
                { "placeRightBottom", "Z prawej na dole" },
                { "back", "Wstecz" },
                { "homeTours", "Turyści: tylko bliskie wycieczki" },
                { "homeToursTargets", "Cele: {0}; {1} - przelot i orbita, czyli wyjście "
                                      + "ze strefy wpływów." },
                { "homeToursHint", "Gra sama układa takie wycieczki dowolnego prestiżu; już oferowane "
                                   + "dalekie są wycofywane bez kary. Przyjętych kontraktów to nie dotyczy." },
                { "homeToursNoHarmony", "Nie znaleziono Harmony: gra układa wycieczki jak dawniej, a dalekie "
                                        + "są tylko wycofywane z ofert, bez kary. "
                                        + "Przyjętych kontraktów to nie dotyczy." },
                { "homeToursCount", "Wycofano od uruchomienia gry: {0}" },
                { "homeToursUnavailable", "Dostępne w karierze: w centrum kosmicznym, w locie "
                                          + "i w stacji śledzenia." },
                { "debugWarnTitle", "Debugowanie jest włączone" },
                { "debugWarnText", "W Kerb Navigator włączono debugowanie: autopiloty co sekundę zapisują dane w dzienniku gry, a w locie trwa pomiar drgań obrazu. To spowalnia grę i szybko powiększa KSP.log. Wyłącz je, jeśli nie szukasz błędu." },
                { "debugWarnOff", "Wyłącz" },
                { "debugWarnKeep", "Zostaw włączone" },
                { "newsTitle", "Co nowego w wersji {0}" },
                { "newsClose", "Zamknij" },
                { "ratingTitle", "Jak oceniasz Kerb Navigator?" },
                { "ratingText", "Wybierz ocenę. W przeglądarce otworzy się formularz z wpisaną oceną; opinia jest opcjonalna, a nic nie zostanie wysłane, dopóki nie klikniesz tam „Wyślij”." },
                { "ratingLater", "Nie teraz" },
                { "ratingNever", "Nie pytaj więcej" },
                { "rateButton", "Oceń wtyczkę" },
                { "news801", "- Autopilot samolotu (odrzutowego): start, wysokość, kurs i prędkość, trasa po punktach, lądowanie na pasie.\n- Autopilot śmigłowca (wymaga Breaking Ground): start, zawis, lot po punktach, lądowanie.\n- Oba są w zakładce „Transport” obok łazika; punkty trasy można wskazywać na terenie.\n- „Okna startowe”: najtańsze, najbliższe lub z najmniejszym hamowaniem okno; odloty z księżyców wyceniane według planu.\n- „Trasy”: hamowanie w atmosferze między księżycami; przy dużej prędkości wejścia widać koszt silnikiem.\n- Poprawione: wypalone silniki na paliwo stałe są odrzucane, odlot z księżyca nie wbija się w niego, nagrody kontraktów turystycznych, zablokowany przycisk odzyskania pojazdu.\n- Samolot: przyciski punktów i lądowania zajmują całą szerokość okna." },
                { "debug", "Włącz debugowanie" },
                { "igniAtmo", "Igni: panel poświaty atmosfery" },
                { "igniSurface", "Igni: panel koloru powierzchni" },
                { "igniVolcano", "Igni: panel efektów i kamieni" },
                { "igniCrystal", "Igni: panel kryształów siarki" },
                { "igniFountain", "Igni: panel fontann lawy" },
                { "igniParts", "Igni: panel części statku" },
                { "igniTeleport", "Igni: teleport do statku kosmicznego" },
                { "debugHint", "Autopiloty co sekundę zapisują w dzienniku gry, co zadano i co wyszło; w locie trafia tam też "
                               + "pomiar drgań kamery i statku. Ustawienie jest wspólne dla wszystkich zapisów i samo wyłącza się przy uruchomieniu gry." },
                { "logsDownload", "Pobierz logi" },
                { "logsWorking", "Zbieram logi…" },
                { "logsSaved", "Zapisano: {0}" },
                { "logsFolder", "Archiwum w otwartym folderze: {0}" },
                { "logsCancelled", "Anulowano." },
                { "logsFailed", "Nie udało się zebrać logów: {0}" },
            } },
            { Lang.German, new Dictionary<string, string>
            {
                { "title", "Einstellungen" },
                { "place", "Wo Fenster erscheinen" },
                { "placeHint", "Gilt für das Haupt- und das kleine Fenster. Ein verschobenes Fenster bleibt dort, bis du erneut einen Platz wählst oder das Spiel neu startest." },
                { "placeLeftTop", "Links oben" },
                { "placeRightTop", "Rechts oben" },
                { "placeLeftMiddle", "Links Mitte" },
                { "placeRightMiddle", "Rechts Mitte" },
                { "placeLeftBottom", "Links unten" },
                { "placeRightBottom", "Rechts unten" },
                { "back", "Zurück" },
                { "homeTours", "Touristen: nur nahe Reisen" },
                { "homeToursTargets", "Ziele: {0}; {1} – Vorbeiflug und Umlaufbahn, also das Verlassen "
                                      + "der Einflusssphäre." },
                { "homeToursHint", "Das Spiel stellt solche Reisen jeder Prestigestufe selbst zusammen; "
                                   + "bereits angebotene ferne Reisen werden ohne Strafe zurückgezogen. "
                                   + "Angenommene Verträge bleiben unberührt." },
                { "homeToursNoHarmony", "Harmony nicht gefunden: Das Spiel stellt Reisen wie bisher zusammen, "
                                        + "ferne werden nur ohne Strafe aus den Angeboten zurückgezogen. "
                                        + "Angenommene Verträge bleiben unberührt." },
                { "homeToursCount", "Seit Spielstart zurückgezogen: {0}" },
                { "homeToursUnavailable", "Im Karrieremodus verfügbar: im Raumfahrtzentrum, im Flug "
                                          + "und in der Verfolgungsstation." },
                { "debugWarnTitle", "Debugging ist aktiviert" },
                { "debugWarnText", "Das Debugging von Kerb Navigator ist aktiviert: Die Autopiloten schreiben jede Sekunde ins Spielprotokoll, und im Flug läuft eine Messung des Bildzitterns. Das bremst das Spiel und lässt KSP.log schnell wachsen. Schalten Sie es aus, wenn Sie keinen Fehler suchen." },
                { "debugWarnOff", "Ausschalten" },
                { "debugWarnKeep", "Eingeschaltet lassen" },
                { "newsTitle", "Neu in Version {0}" },
                { "newsClose", "Schließen" },
                { "ratingTitle", "Wie gefällt Ihnen Kerb Navigator?" },
                { "ratingText", "Wählen Sie eine Bewertung. Im Browser öffnet sich ein Formular mit eingetragener Bewertung; eine Rezension ist optional, und gesendet wird erst, wenn Sie dort auf „Senden“ klicken." },
                { "ratingLater", "Nicht jetzt" },
                { "ratingNever", "Nicht mehr fragen" },
                { "rateButton", "Plugin bewerten" },
                { "news801", "- Flugzeug-Autopilot (Jets): Start, Höhe, Kurs und Geschwindigkeit, Route über Punkte, Landung auf einer Piste.\n- Hubschrauber-Autopilot (braucht Breaking Ground): Start, Schweben, Flug über Punkte, Landung.\n- Beide unter „Transport“ neben dem Rover; Routenpunkte lassen sich im Gelände anklicken.\n- „Startfenster“: günstigstes, nächstes oder bremsärmstes Fenster; Abflüge von Monden nach dem echten Plan berechnet.\n- „Routen“: Aerobremsen zwischen Monden; bei hoher Eintrittsgeschwindigkeit stehen die Triebwerkskosten dabei.\n- Behoben: leere Feststoffbooster werden abgeworfen, Abflüge brennen nicht mehr in den Mond, Belohnung von Touristenaufträgen, hängende Bergungstaste.\n- Flugzeug: Die Tasten für Punkte und Landung füllen die Fensterbreite." },
                { "debug", "Debugging aktivieren" },
                { "igniAtmo", "Igni: Panel für Atmosphärenleuchten" },
                { "igniSurface", "Igni: Panel für Oberflächenfarbe" },
                { "igniVolcano", "Igni: Effekt- und Steinpanel" },
                { "igniCrystal", "Igni: Schwefelkristall-Panel" },
                { "igniFountain", "Igni: Lavafontänen-Panel" },
                { "igniParts", "Igni: Panel der Raumschiffteile" },
                { "igniTeleport", "Igni: zum Raumschiff teleportieren" },
                { "debugHint", "Die Autopiloten schreiben einmal pro Sekunde ins Spielprotokoll, was vorgegeben war und was "
                               + "herauskam; im Flug kommt eine Messung des Zitterns von Kamera und Schiff hinzu. Die Einstellung gilt für alle Spielstände und schaltet sich beim Spielstart von selbst aus." },
                { "logsDownload", "Logs herunterladen" },
                { "logsWorking", "Sammle Logs…" },
                { "logsSaved", "Gespeichert: {0}" },
                { "logsFolder", "Das Archiv liegt im geöffneten Ordner: {0}" },
                { "logsCancelled", "Abgebrochen." },
                { "logsFailed", "Logs konnten nicht gesammelt werden: {0}" },
            } },
            { Lang.French, new Dictionary<string, string>
            {
                { "title", "Réglages" },
                { "place", "Emplacement des fenêtres" },
                { "placeHint", "Vaut pour la fenêtre principale et la fenêtre réduite. Une fenêtre déplacée y reste jusqu'à un nouveau choix ou au redémarrage du jeu." },
                { "placeLeftTop", "En haut à gauche" },
                { "placeRightTop", "En haut à droite" },
                { "placeLeftMiddle", "Au milieu à gauche" },
                { "placeRightMiddle", "Au milieu à droite" },
                { "placeLeftBottom", "En bas à gauche" },
                { "placeRightBottom", "En bas à droite" },
                { "back", "Retour" },
                { "homeTours", "Touristes : voyages proches uniquement" },
                { "homeToursTargets", "Destinations : {0} ; {1} - survol et orbite, c'est-à-dire sortir "
                                      + "de la sphère d'influence." },
                { "homeToursHint", "Le jeu compose lui-même ces voyages, quel que soit le prestige ; "
                                   + "les voyages lointains déjà proposés sont retirés sans pénalité. "
                                   + "Les contrats acceptés ne sont pas touchés." },
                { "homeToursNoHarmony", "Harmony introuvable : le jeu compose les voyages comme avant, et les "
                                        + "lointains sont seulement retirés des offres, sans pénalité. "
                                        + "Les contrats acceptés ne sont pas touchés." },
                { "homeToursCount", "Retirés depuis le lancement du jeu : {0}" },
                { "homeToursUnavailable", "Disponible en mode carrière : au centre spatial, en vol "
                                          + "et à la station de pistage." },
                { "debugWarnTitle", "Le débogage est activé" },
                { "debugWarnText", "Le débogage de Kerb Navigator est activé : les pilotes automatiques écrivent chaque seconde dans le journal du jeu et une mesure du tremblement de l'image tourne en vol. Cela ralentit le jeu et fait grossir vite KSP.log. Désactivez-le si vous ne cherchez pas un bogue." },
                { "debugWarnOff", "Désactiver" },
                { "debugWarnKeep", "Laisser activé" },
                { "newsTitle", "Nouveautés de la version {0}" },
                { "newsClose", "Fermer" },
                { "ratingTitle", "Que pensez-vous de Kerb Navigator ?" },
                { "ratingText", "Choisissez une note. Un formulaire s'ouvre dans le navigateur avec la note déjà remplie ; l'avis est facultatif, et rien n'est envoyé tant que vous n'avez pas cliqué sur « Envoyer »." },
                { "ratingLater", "Pas maintenant" },
                { "ratingNever", "Ne plus demander" },
                { "rateButton", "Noter le plugin" },
                { "news801", "- Pilote automatique d'avion (à réaction) : décollage, altitude, cap et vitesse, route par points, atterrissage sur piste.\n- Pilote automatique d'hélicoptère (Breaking Ground requis) : décollage, stationnaire, vol par points, atterrissage.\n- Les deux sont sous « Transport », à côté du rover ; les points se choisissent aussi sur le terrain.\n- «Fenêtres de tir» : fenêtre la moins chère, la plus proche ou avec le moins de freinage ; départs des lunes chiffrés selon le vrai plan.\n- «Trajets» : aérofreinage entre lunes ; à grande vitesse d'entrée, le coût au moteur est indiqué.\n- Corrigé : les boosters à poudre vides sont largués, un départ ne pousse plus vers la lune, récompense des contrats touristiques, bouton de récupération bloqué.\n- Avion : les boutons des points et de l'atterrissage occupent toute la largeur de la fenêtre." },
                { "debug", "Activer le débogage" },
                { "igniAtmo", "Igni : panneau de lueur atmosphérique" },
                { "igniSurface", "Igni : panneau des couleurs de surface" },
                { "igniVolcano", "Igni : panneau des effets et des pierres" },
                { "igniCrystal", "Igni : panneau des cristaux de soufre" },
                { "igniFountain", "Igni : panneau des fontaines de lave" },
                { "igniParts", "Igni : panneau des pièces du vaisseau" },
                { "igniTeleport", "Igni : se téléporter au vaisseau" },
                { "debugHint", "Les pilotes automatiques écrivent chaque seconde dans le journal du jeu ce qui était demandé et "
                               + "ce qu'ils ont obtenu ; en vol s'y ajoute une mesure du tremblement de la caméra et du vaisseau. Le réglage vaut pour toutes les sauvegardes et se désactive tout seul au lancement du jeu." },
                { "logsDownload", "Télécharger les journaux" },
                { "logsWorking", "Collecte des journaux…" },
                { "logsSaved", "Enregistré : {0}" },
                { "logsFolder", "L'archive est dans le dossier ouvert : {0}" },
                { "logsCancelled", "Annulé." },
                { "logsFailed", "Impossible de collecter les journaux : {0}" },
            } },
            { Lang.Spanish, new Dictionary<string, string>
            {
                { "title", "Ajustes" },
                { "place", "Dónde mostrar las ventanas" },
                { "placeHint", "Vale para la ventana principal y la compacta. Una ventana arrastrada se queda allí hasta que elijas un sitio de nuevo o reinicies el juego." },
                { "placeLeftTop", "Arriba a la izquierda" },
                { "placeRightTop", "Arriba a la derecha" },
                { "placeLeftMiddle", "Centro izquierda" },
                { "placeRightMiddle", "Centro derecha" },
                { "placeLeftBottom", "Abajo a la izquierda" },
                { "placeRightBottom", "Abajo a la derecha" },
                { "back", "Atrás" },
                { "homeTours", "Turistas: solo viajes cercanos" },
                { "homeToursTargets", "Destinos: {0}; {1}: sobrevuelo y órbita, es decir, salir "
                                      + "de la esfera de influencia." },
                { "homeToursHint", "El propio juego compone esos viajes de cualquier prestigio; los lejanos "
                                   + "ya ofrecidos se retiran sin penalización. "
                                   + "Los contratos aceptados no se tocan." },
                { "homeToursNoHarmony", "No se encontró Harmony: el juego compone los viajes como antes, y los "
                                        + "lejanos solo se retiran de las ofertas, sin penalización. "
                                        + "Los contratos aceptados no se tocan." },
                { "homeToursCount", "Retirados desde que se inició el juego: {0}" },
                { "homeToursUnavailable", "Disponible en modo carrera: en el centro espacial, en vuelo "
                                          + "y en la estación de seguimiento." },
                { "debugWarnTitle", "La depuración está activada" },
                { "debugWarnText", "La depuración de Kerb Navigator está activada: los pilotos automáticos escriben cada segundo en el registro del juego y en vuelo se mide el temblor de la imagen. Esto ralentiza el juego y hace crecer rápido KSP.log. Desactívala si no estás buscando un error." },
                { "debugWarnOff", "Desactivar" },
                { "debugWarnKeep", "Dejar activada" },
                { "newsTitle", "Novedades de la versión {0}" },
                { "newsClose", "Cerrar" },
                { "ratingTitle", "¿Qué le parece Kerb Navigator?" },
                { "ratingText", "Elija una puntuación. Se abrirá en el navegador un formulario con la puntuación ya puesta; la reseña es opcional y no se envía nada hasta que pulse «Enviar» allí." },
                { "ratingLater", "Ahora no" },
                { "ratingNever", "No volver a preguntar" },
                { "rateButton", "Valorar el plugin" },
                { "news801", "- Piloto automático de avión (a reacción): despegue, altitud, rumbo y velocidad, ruta por puntos, aterrizaje en pista.\n- Piloto automático de helicóptero (requiere Breaking Ground): despegue, vuelo estacionario, ruta, aterrizaje.\n- Ambos están en «Transporte» junto al róver; los puntos se pueden marcar sobre el terreno.\n- «Ventanas»: ventana más barata, más cercana o con menos frenado; salidas desde lunas según el plan real.\n- «Rutas»: aerofrenado entre lunas; a gran velocidad de entrada se muestra el coste con motor.\n- Corregido: se sueltan los propulsores sólidos agotados, la salida ya no empuja contra la luna, recompensa de contratos turísticos, botón de recuperación bloqueado.\n- Avión: los botones de puntos y aterrizaje ocupan todo el ancho de la ventana." },
                { "debug", "Activar depuración" },
                { "igniAtmo", "Igni: panel de brillo atmosférico" },
                { "igniSurface", "Igni: panel de color de superficie" },
                { "igniVolcano", "Igni: panel de efectos y piedras" },
                { "igniCrystal", "Igni: panel de cristales de azufre" },
                { "igniFountain", "Igni: panel de fuentes de lava" },
                { "igniParts", "Igni: panel de piezas de la nave" },
                { "igniTeleport", "Igni: teletransportarse a la nave" },
                { "debugHint", "Los pilotos automáticos escriben cada segundo en el registro del juego lo pedido y lo obtenido; "
                               + "en vuelo se añade una medición de la vibración de la cámara y de la nave. El ajuste vale para todas las partidas y se desactiva solo al iniciar el juego." },
                { "logsDownload", "Descargar registros" },
                { "logsWorking", "Recopilando registros…" },
                { "logsSaved", "Guardado: {0}" },
                { "logsFolder", "El archivo está en la carpeta abierta: {0}" },
                { "logsCancelled", "Cancelado." },
                { "logsFailed", "No se pudieron recopilar los registros: {0}" },
            } },
            { Lang.Italian, new Dictionary<string, string>
            {
                { "title", "Impostazioni" },
                { "place", "Dove mostrare le finestre" },
                { "placeHint", "Vale per la finestra principale e per quella compatta. Una finestra trascinata resta lì finché non scegli di nuovo un posto o riavvii il gioco." },
                { "placeLeftTop", "In alto a sinistra" },
                { "placeRightTop", "In alto a destra" },
                { "placeLeftMiddle", "Al centro a sinistra" },
                { "placeRightMiddle", "Al centro a destra" },
                { "placeLeftBottom", "In basso a sinistra" },
                { "placeRightBottom", "In basso a destra" },
                { "back", "Indietro" },
                { "homeTours", "Turisti: solo viaggi vicini" },
                { "homeToursTargets", "Destinazioni: {0}; {1}: sorvolo e orbita, cioè uscire "
                                      + "dalla sfera d'influenza." },
                { "homeToursHint", "Il gioco compone da sé questi viaggi di qualsiasi prestigio; quelli "
                                   + "lontani già offerti vengono ritirati senza penalità. "
                                   + "I contratti accettati restano." },
                { "homeToursNoHarmony", "Harmony non trovato: il gioco compone i viaggi come prima, e quelli "
                                        + "lontani vengono solo ritirati dalle offerte, senza penalità. "
                                        + "I contratti accettati restano." },
                { "homeToursCount", "Ritirati dall'avvio del gioco: {0}" },
                { "homeToursUnavailable", "Disponibile in modalità carriera: al centro spaziale, in volo "
                                          + "e nella stazione di tracciamento." },
                { "debugWarnTitle", "Il debug è attivo" },
                { "debugWarnText", "Il debug di Kerb Navigator è attivo: i piloti automatici scrivono ogni secondo nel log del gioco e in volo viene misurato il tremolio dell'immagine. Questo rallenta il gioco e fa crescere in fretta KSP.log. Disattivalo se non stai cercando un errore." },
                { "debugWarnOff", "Disattiva" },
                { "debugWarnKeep", "Lascia attivo" },
                { "newsTitle", "Novità della versione {0}" },
                { "newsClose", "Chiudi" },
                { "ratingTitle", "Cosa ne pensi di Kerb Navigator?" },
                { "ratingText", "Scegli un voto. Nel browser si apre un modulo con il voto già inserito; la recensione è facoltativa e non viene inviato nulla finché non premi «Invia» lì." },
                { "ratingLater", "Non ora" },
                { "ratingNever", "Non chiedere più" },
                { "rateButton", "Valuta il plugin" },
                { "news801", "- Autopilota dell'aereo (a reazione): decollo, quota, rotta e velocità, percorso a punti, atterraggio in pista.\n- Autopilota dell'elicottero (richiede Breaking Ground): decollo, volo a punto fisso, percorso, atterraggio.\n- Entrambi sono in «Trasporto» accanto al rover; i punti si possono scegliere sul terreno.\n- «Finestre»: finestra più economica, più vicina o con meno frenata; partenze dalle lune calcolate sul piano vero.\n- «Percorsi»: aerofrenata tra lune; ad alta velocità d'ingresso si vede il costo col motore.\n- Corretto: i booster solidi esauriti vengono sganciati, la partenza non spinge più dentro la luna, ricompensa dei contratti turistici, pulsante di recupero bloccato.\n- Aereo: i pulsanti dei punti e dell'atterraggio occupano tutta la larghezza della finestra." },
                { "debug", "Attiva il debug" },
                { "igniAtmo", "Igni: pannello bagliore atmosferico" },
                { "igniSurface", "Igni: pannello colore superficie" },
                { "igniVolcano", "Igni: pannello effetti e pietre" },
                { "igniCrystal", "Igni: pannello cristalli di zolfo" },
                { "igniFountain", "Igni: pannello fontane di lava" },
                { "igniParts", "Igni: pannello parti dell'astronave" },
                { "igniTeleport", "Igni: teletrasporto all'astronave" },
                { "debugHint", "I piloti automatici scrivono ogni secondo nel log del gioco ciò che è stato chiesto e ciò che hanno "
                               + "ottenuto; in volo si aggiunge una misura del tremolio della telecamera e della nave. L'impostazione vale per tutti i salvataggi e si disattiva da sola all'avvio del gioco." },
                { "logsDownload", "Scarica i log" },
                { "logsWorking", "Raccolgo i log…" },
                { "logsSaved", "Salvato: {0}" },
                { "logsFolder", "L'archivio è nella cartella aperta: {0}" },
                { "logsCancelled", "Annullato." },
                { "logsFailed", "Impossibile raccogliere i log: {0}" },
            } },
            { Lang.Portuguese, new Dictionary<string, string>
            {
                { "title", "Configurações" },
                { "place", "Onde mostrar as janelas" },
                { "placeHint", "Vale para a janela principal e a compacta. Uma janela arrastada fica ali até você escolher um lugar de novo ou reiniciar o jogo." },
                { "placeLeftTop", "Em cima à esquerda" },
                { "placeRightTop", "Em cima à direita" },
                { "placeLeftMiddle", "No meio à esquerda" },
                { "placeRightMiddle", "No meio à direita" },
                { "placeLeftBottom", "Embaixo à esquerda" },
                { "placeRightBottom", "Embaixo à direita" },
                { "back", "Voltar" },
                { "homeTours", "Turistas: só viagens próximas" },
                { "homeToursTargets", "Destinos: {0}; {1}: sobrevoo e órbita, ou seja, sair "
                                      + "da esfera de influência." },
                { "homeToursHint", "O próprio jogo monta essas viagens de qualquer prestígio; as distantes "
                                   + "já oferecidas são retiradas sem penalidade. "
                                   + "Contratos aceitos não são afetados." },
                { "homeToursNoHarmony", "Harmony não encontrado: o jogo monta as viagens como antes, e as "
                                        + "distantes são apenas retiradas das ofertas, sem penalidade. "
                                        + "Contratos aceitos não são afetados." },
                { "homeToursCount", "Retirados desde o início do jogo: {0}" },
                { "homeToursUnavailable", "Disponível no modo carreira: no centro espacial, em voo "
                                          + "e na estação de rastreamento." },
                { "debugWarnTitle", "A depuração está ativada" },
                { "debugWarnText", "A depuração do Kerb Navigator está ativada: os pilotos automáticos escrevem a cada segundo no log do jogo e em voo é feita a medição da tremulação da imagem. Isso deixa o jogo mais lento e faz o KSP.log crescer rápido. Desative-a se não estiver procurando um erro." },
                { "debugWarnOff", "Desativar" },
                { "debugWarnKeep", "Manter ativada" },
                { "newsTitle", "Novidades da versão {0}" },
                { "newsClose", "Fechar" },
                { "ratingTitle", "O que acha do Kerb Navigator?" },
                { "ratingText", "Escolha uma nota. Um formulário abre no navegador com a nota já preenchida; a avaliação em texto é opcional e nada é enviado até você clicar em “Enviar” lá." },
                { "ratingLater", "Agora não" },
                { "ratingNever", "Não perguntar mais" },
                { "rateButton", "Avaliar o plugin" },
                { "news801", "- Piloto automático de avião (a jato): decolagem, altitude, rumo e velocidade, rota por pontos, pouso na pista.\n- Piloto automático de helicóptero (requer Breaking Ground): decolagem, pairado, rota, pouso.\n- Os dois ficam em «Transporte», ao lado do rover; os pontos podem ser marcados no terreno.\n- “Janelas”: janela mais barata, mais próxima ou com menos frenagem; saídas de luas calculadas pelo plano real.\n- “Rotas”: aerofrenagem entre luas; em alta velocidade de entrada aparece o custo com motor.\n- Corrigido: propulsores sólidos esgotados são soltos, a saída não empurra mais contra a lua, recompensa de contratos turísticos, botão de recuperação travado.\n- Avião: os botões de pontos e de pouso ocupam toda a largura da janela." },
                { "debug", "Ativar depuração" },
                { "igniAtmo", "Igni: painel de brilho atmosférico" },
                { "igniSurface", "Igni: painel de cor da superfície" },
                { "igniVolcano", "Igni: painel de efeitos e pedras" },
                { "igniCrystal", "Igni: painel de cristais de enxofre" },
                { "igniFountain", "Igni: painel de fontes de lava" },
                { "igniParts", "Igni: painel das peças da nave" },
                { "igniTeleport", "Igni: teletransportar para a nave" },
                { "debugHint", "Os pilotos automáticos escrevem a cada segundo no log do jogo o que foi pedido e o que obtiveram; "
                               + "em voo há também uma medição da vibração da câmera e da nave. A opção vale para todos os salvamentos e se desativa sozinha ao iniciar o jogo." },
                { "logsDownload", "Baixar logs" },
                { "logsWorking", "Reunindo logs…" },
                { "logsSaved", "Salvo: {0}" },
                { "logsFolder", "O arquivo está na pasta aberta: {0}" },
                { "logsCancelled", "Cancelado." },
                { "logsFailed", "Não foi possível reunir os logs: {0}" },
            } },
            { Lang.Japanese, new Dictionary<string, string>
            {
                { "title", "設定" },
                { "place", "ウィンドウの表示位置" },
                { "placeHint", "メインと小さいウィンドウの両方に適用されます。ドラッグしたウィンドウは、位置を選び直すかゲームを再起動するまでその場に残ります。" },
                { "placeLeftTop", "左上" },
                { "placeRightTop", "右上" },
                { "placeLeftMiddle", "左中央" },
                { "placeRightMiddle", "右中央" },
                { "placeLeftBottom", "左下" },
                { "placeRightBottom", "右下" },
                { "back", "戻る" },
                { "homeTours", "観光客：近場のツアーのみ" },
                { "homeToursTargets", "目的地：{0}。{1}はフライバイと周回のみ（影響圏を出るだけ）。" },
                { "homeToursHint", "どの難易度のツアーもゲームがこの範囲で組みます。"
                                   + "すでに提示中の遠いツアーはペナルティなしで取り下げます。"
                                   + "受諾済みの契約はそのままです。" },
                { "homeToursNoHarmony", "Harmony が見つかりません。ツアーは従来どおり組まれ、"
                                        + "遠いツアーは提示から取り下げるだけです（ペナルティなし）。"
                                        + "受諾済みの契約はそのままです。" },
                { "homeToursCount", "ゲーム起動後に取り下げた数：{0}" },
                { "homeToursUnavailable", "キャリアモードで、スペースセンター・飛行中・追跡ステーションにて設定できます。" },
                { "debugWarnTitle", "デバッグが有効です" },
                { "debugWarnText", "Kerb Navigator のデバッグが有効です。オートパイロットが毎秒ゲームのログに書き込み、飛行中は画面の振動も測定します。ゲームが重くなり、KSP.log が急速に大きくなります。不具合を調べていないときは無効にしてください。" },
                { "debugWarnOff", "無効にする" },
                { "debugWarnKeep", "有効のまま" },
                { "newsTitle", "バージョン {0} の更新内容" },
                { "newsClose", "閉じる" },
                { "ratingTitle", "Kerb Navigator はいかがですか？" },
                { "ratingText", "星の数を選んでください。ブラウザで評価入力済みのフォームが開きます。レビューは任意で、そこで「送信」を押すまで何も送られません。" },
                { "ratingLater", "あとで" },
                { "ratingNever", "今後は表示しない" },
                { "rateButton", "プラグインを評価" },
                { "news801", "- 飛行機のオートパイロット（ジェット機）: 離陸、高度・方位・速度の保持、ルート飛行、滑走路への着陸。\n- ヘリコプターのオートパイロット（Breaking Ground が必要）: 離陸、ホバリング、ルート飛行、着陸。\n- どちらも「乗り物」のローバーの隣にあります。ルートの地点は地面のクリックで指定できます。\n-「打ち上げ窓」: 最安、直近、減速が最小のウィンドウを選択。衛星からの出発は実際の計画で計算します。\n-「経路」: 衛星間の空力ブレーキ。突入速度が高いときはエンジンでのコストも表示。\n- 修正: 燃え尽きた固体ブースターを分離、衛星からの出発がその衛星へ向かわない、観光客の依頼の報酬、押せないままの回収ボタン。\n- 飛行機: 地点と着陸のボタンがウィンドウの幅いっぱいになりました。" },
                { "debug", "デバッグを有効にする" },
                { "igniAtmo", "Igni: 大気の輝きパネル" },
                { "igniSurface", "Igni: 地表の色パネル" },
                { "igniVolcano", "Igni: エフェクトと岩のパネル" },
                { "igniCrystal", "Igni: 硫黄結晶パネル" },
                { "igniFountain", "Igni: 溶岩噴水パネル" },
                { "igniParts", "Igni: 宇宙船パーツパネル" },
                { "igniTeleport", "Igni: 宇宙船へテレポート" },
                { "debugHint", "オートパイロットが指示と結果を毎秒ゲームのログに書き込みます。飛行中はカメラと機体の振動の測定も記録します。設定はすべてのセーブで共通です。ゲーム起動時に自動でオフになります。" },
                { "logsDownload", "ログをダウンロード" },
                { "logsWorking", "ログを収集中…" },
                { "logsSaved", "保存しました：{0}" },
                { "logsFolder", "アーカイブは開いたフォルダーにあります：{0}" },
                { "logsCancelled", "キャンセルしました。" },
                { "logsFailed", "ログを収集できませんでした：{0}" },
            } },
            { Lang.Chinese, new Dictionary<string, string>
            {
                { "title", "设置" },
                { "place", "窗口显示位置" },
                { "placeHint", "对主窗口和小窗口都有效。拖动过的窗口会留在原处，直到重新选择位置或重启游戏。" },
                { "placeLeftTop", "左上" },
                { "placeRightTop", "右上" },
                { "placeLeftMiddle", "左侧居中" },
                { "placeRightMiddle", "右侧居中" },
                { "placeLeftBottom", "左下" },
                { "placeRightBottom", "右下" },
                { "back", "返回" },
                { "homeTours", "游客：仅限近程旅游" },
                { "homeToursTargets", "目的地：{0}；{1}仅限飞掠和环绕，即离开引力范围。" },
                { "homeToursHint", "游戏会自行生成任意等级的此类旅游；已提供的远程旅游会被无惩罚撤下。"
                                   + "已接受的合同不受影响。" },
                { "homeToursNoHarmony", "未找到 Harmony：游戏照常生成旅游合同，远程旅游只会被撤下，没有惩罚。"
                                        + "已接受的合同不受影响。" },
                { "homeToursCount", "自游戏启动以来撤下：{0}" },
                { "homeToursUnavailable", "仅在生涯模式中可用：航天中心、飞行中和追踪站。" },
                { "debugWarnTitle", "调试已开启" },
                { "debugWarnText", "Kerb Navigator 的调试已开启：自动驾驶每秒写入游戏日志，飞行中还会测量画面抖动。这会拖慢游戏，并使 KSP.log 迅速变大。如果不是在排查问题，请将其关闭。" },
                { "debugWarnOff", "关闭" },
                { "debugWarnKeep", "保持开启" },
                { "newsTitle", "版本 {0} 更新内容" },
                { "newsClose", "关闭" },
                { "ratingTitle", "您觉得 Kerb Navigator 怎么样？" },
                { "ratingText", "请选择评分。浏览器会打开已填好评分的表单；评论可选，在表单中点击“提交”之前不会发送任何内容。" },
                { "ratingLater", "以后再说" },
                { "ratingNever", "不再询问" },
                { "rateButton", "评价插件" },
                { "news801", "- 飞机自动驾驶（喷气机）：起飞，保持高度、航向和速度，按航点飞行，在跑道着陆。\n- 直升机自动驾驶（需要 Breaking Ground）：起飞、悬停、按航点飞行、着陆。\n- 两者都在“载具”里，位于漫游车旁边；航点可以直接点击地面选取。\n-“发射窗口”：最省、最近或减速最少的窗口；从卫星出发按实际方案计价。\n-“路线”：卫星之间的大气制动；进入速度很高时显示发动机代价。\n- 修复：起飞时抛掉燃尽的固体助推器，从卫星出发不再朝它点火，观光合同的报酬，卡住的回收按钮。\n- 飞机：航点和着陆按钮占满窗口宽度。" },
                { "debug", "启用调试" },
                { "igniAtmo", "Igni：大气辉光面板" },
                { "igniSurface", "Igni：地表颜色面板" },
                { "igniVolcano", "Igni：特效与岩石面板" },
                { "igniCrystal", "Igni：硫磺晶体面板" },
                { "igniFountain", "Igni：熔岩喷泉面板" },
                { "igniParts", "Igni：飞船部件面板" },
                { "igniTeleport", "Igni：传送到星舰" },
                { "debugHint", "自动驾驶每秒把指令和结果写入游戏日志；飞行中还会记录相机和飞行器的抖动测量。此设置对所有存档通用，并会在游戏启动时自动关闭。" },
                { "logsDownload", "下载日志" },
                { "logsWorking", "正在收集日志…" },
                { "logsSaved", "已保存：{0}" },
                { "logsFolder", "压缩包在已打开的文件夹中：{0}" },
                { "logsCancelled", "已取消。" },
                { "logsFailed", "无法收集日志：{0}" },
            } },
        };
    }
}
