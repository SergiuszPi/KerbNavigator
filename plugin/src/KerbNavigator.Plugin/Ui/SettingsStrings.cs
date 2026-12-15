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
                { "newsText", "- Path Finder, \"spent\" column: a stage is counted until the next one begins. A capture in several burns is one line, a landing counts on touchdown.\n- Ask AI: bodies are taken from your question (up to four), the ship is always attached, and a line under the question shows what will be sent.\n- Maneuvers: larger font on the sub-tabs, in two rows when they do not fit." },
                { "debug", "Enable debugging" },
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
                { "newsText", "- Path Finder, столбец «факт»: этап считается, пока не начался следующий. Захват в несколько прожигов - одна строка, посадка засчитывается по касанию.\n- Спросить ИИ: тела берутся из самого вопроса (до четырёх), корабль прикладывается всегда, а под вопросом видно, что уйдёт.\n- Maneuvers: крупнее шрифт подвкладок; если они не помещаются в строку, их две." },
                { "debug", "Включить отладку" },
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
                { "newsText", "- Path Finder, kolumna „faktycznie”: etap jest liczony do rozpoczęcia następnego. Przechwycenie w kilku odpaliach to jeden wiersz, lądowanie liczy się po dotknięciu gruntu.\n- Zapytaj AI: ciała są brane z samego pytania (do czterech), statek jest zawsze dołączany, a wiersz pod pytaniem pokazuje, co zostanie wysłane.\n- Maneuvers: większa czcionka podzakładek; jeśli nie mieszczą się w wierszu, zajmują dwa." },
                { "debug", "Włącz debugowanie" },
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
                { "newsText", "- Path Finder, Spalte „Ist“: Eine Etappe zählt, bis die nächste beginnt. Ein Einfang mit mehreren Zündungen ist eine Zeile, eine Landung gilt bei der Bodenberührung.\n- KI fragen: Die Himmelskörper werden aus der Frage übernommen (bis zu vier), das Schiff wird immer angehängt, und eine Zeile unter der Frage zeigt, was gesendet wird.\n- Maneuvers: größere Schrift bei den Unterreitern; passen sie nicht in eine Zeile, belegen sie zwei." },
                { "debug", "Debugging aktivieren" },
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
                { "newsText", "- Path Finder, colonne « réel » : une étape est comptée jusqu'au début de la suivante. Une capture en plusieurs poussées tient sur une ligne, un atterrissage compte au toucher du sol.\n- Demander à l'IA : les corps sont tirés de la question (jusqu'à quatre), le vaisseau est toujours joint, et une ligne sous la question montre ce qui sera envoyé.\n- Maneuvers : police plus grande pour les sous-onglets, sur deux lignes s'ils ne tiennent pas sur une." },
                { "debug", "Activer le débogage" },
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
                { "newsText", "- Path Finder, columna «real»: una etapa se cuenta hasta que empieza la siguiente. Una captura en varias quemas es una sola fila, el aterrizaje cuenta al tocar suelo.\n- Preguntar a la IA: los cuerpos se toman de la propia pregunta (hasta cuatro), la nave se adjunta siempre y una línea bajo la pregunta muestra qué se enviará.\n- Maneuvers: fuente más grande en las subpestañas, en dos filas si no caben en una." },
                { "debug", "Activar depuración" },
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
                { "newsText", "- Path Finder, colonna «effettivo»: una tappa viene contata finché non inizia la successiva. Una cattura in più accensioni è una sola riga, l'atterraggio conta al contatto col suolo.\n- Chiedi all'IA: i corpi sono presi dalla domanda stessa (fino a quattro), la nave è sempre allegata e una riga sotto la domanda mostra cosa verrà inviato.\n- Maneuvers: carattere più grande nelle sottoschede, su due righe se non stanno in una." },
                { "debug", "Attiva il debug" },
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
                { "newsText", "- Path Finder, coluna «real»: uma etapa é contada até a próxima começar. Uma captura em várias queimas é uma só linha, o pouso conta ao tocar o solo.\n- Perguntar à IA: os corpos são tirados da própria pergunta (até quatro), a nave é sempre anexada e uma linha abaixo da pergunta mostra o que será enviado.\n- Maneuvers: fonte maior nas subabas, em duas linhas se não couberem em uma." },
                { "debug", "Ativar depuração" },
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
                { "newsText", "- Path Finder の「実績」列: 次の区間が始まるまでその区間として数えます。複数回の燃焼による捕捉は 1 行にまとまり、着陸は接地したときに数えます。\n- AI に聞く: 天体は質問そのものから取られ（最大 4 つ）、機体は常に添付され、質問の下の行に送信内容が表示されます。\n- Maneuvers: サブタブの文字が大きくなり、1 行に収まらない場合は 2 行になります。" },
                { "debug", "デバッグを有効にする" },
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
                { "newsText", "- Path Finder 的“实际”列：一个阶段会一直计到下一个阶段开始。分多次点火的捕获合并为一行，着陆在触地时计入。\n- 询问 AI：天体取自问题本身（最多四个），飞行器始终附带，问题下方的一行会显示将要发送的内容。\n- Maneuvers：子标签的字体更大，一行放不下时分成两行。" },
                { "debug", "启用调试" },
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
