using System.Collections.Generic;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Строки меню настроек под шестерёнкой (2026-10-30) - на десяти языках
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
                { "debug", "Enable debugging" },
                { "debugHint", "Autopilots write to the game log once a second what they were told and what they got; in "
                               + "flight it also gets a measurement of camera and vessel jitter. The setting is shared by all saves." },
                { "logsDownload", "Download logs" },
                { "logsWorking", "Collecting logs…" },
                { "logsSaved", "Saved: {0}" },
                { "logsFolder", "The archive is in the opened folder: {0}" },
                { "logsCancelled", "Cancelled." },
                { "logsFailed", "Could not collect logs: {0}" },
            } },
            { Lang.Russian, new Dictionary<string, string>
            {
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
                { "debug", "Включить отладку" },
                { "debugHint", "Автопилоты раз в секунду пишут в журнал игры, что задано и что вышло; в полёте туда же идёт "
                               + "замер дрожания камеры и аппарата. Настройка общая для всех сохранений." },
                { "logsDownload", "Скачать логи" },
                { "logsWorking", "Собираю журналы…" },
                { "logsSaved", "Сохранено: {0}" },
                { "logsFolder", "Архив в открытой папке: {0}" },
                { "logsCancelled", "Отменено." },
                { "logsFailed", "Журналы собрать не вышло: {0}" },
            } },
            { Lang.Polish, new Dictionary<string, string>
            {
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
                { "debug", "Włącz debugowanie" },
                { "debugHint", "Autopiloty co sekundę zapisują w dzienniku gry, co zadano i co wyszło; w locie trafia tam też "
                               + "pomiar drgań kamery i statku. Ustawienie jest wspólne dla wszystkich zapisów." },
                { "logsDownload", "Pobierz logi" },
                { "logsWorking", "Zbieram logi…" },
                { "logsSaved", "Zapisano: {0}" },
                { "logsFolder", "Archiwum w otwartym folderze: {0}" },
                { "logsCancelled", "Anulowano." },
                { "logsFailed", "Nie udało się zebrać logów: {0}" },
            } },
            { Lang.German, new Dictionary<string, string>
            {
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
                { "debug", "Debugging aktivieren" },
                { "debugHint", "Die Autopiloten schreiben einmal pro Sekunde ins Spielprotokoll, was vorgegeben war und was "
                               + "herauskam; im Flug kommt eine Messung des Zitterns von Kamera und Schiff hinzu. Die Einstellung gilt für alle Spielstände." },
                { "logsDownload", "Logs herunterladen" },
                { "logsWorking", "Sammle Logs…" },
                { "logsSaved", "Gespeichert: {0}" },
                { "logsFolder", "Das Archiv liegt im geöffneten Ordner: {0}" },
                { "logsCancelled", "Abgebrochen." },
                { "logsFailed", "Logs konnten nicht gesammelt werden: {0}" },
            } },
            { Lang.French, new Dictionary<string, string>
            {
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
                { "debug", "Activer le débogage" },
                { "debugHint", "Les pilotes automatiques écrivent chaque seconde dans le journal du jeu ce qui était demandé et "
                               + "ce qu'ils ont obtenu ; en vol s'y ajoute une mesure du tremblement de la caméra et du vaisseau. Le réglage vaut pour toutes les sauvegardes." },
                { "logsDownload", "Télécharger les journaux" },
                { "logsWorking", "Collecte des journaux…" },
                { "logsSaved", "Enregistré : {0}" },
                { "logsFolder", "L'archive est dans le dossier ouvert : {0}" },
                { "logsCancelled", "Annulé." },
                { "logsFailed", "Impossible de collecter les journaux : {0}" },
            } },
            { Lang.Spanish, new Dictionary<string, string>
            {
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
                { "debug", "Activar depuración" },
                { "debugHint", "Los pilotos automáticos escriben cada segundo en el registro del juego lo pedido y lo obtenido; "
                               + "en vuelo se añade una medición de la vibración de la cámara y de la nave. El ajuste vale para todas las partidas." },
                { "logsDownload", "Descargar registros" },
                { "logsWorking", "Recopilando registros…" },
                { "logsSaved", "Guardado: {0}" },
                { "logsFolder", "El archivo está en la carpeta abierta: {0}" },
                { "logsCancelled", "Cancelado." },
                { "logsFailed", "No se pudieron recopilar los registros: {0}" },
            } },
            { Lang.Italian, new Dictionary<string, string>
            {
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
                { "debug", "Attiva il debug" },
                { "debugHint", "I piloti automatici scrivono ogni secondo nel log del gioco ciò che è stato chiesto e ciò che hanno "
                               + "ottenuto; in volo si aggiunge una misura del tremolio della telecamera e della nave. L'impostazione vale per tutti i salvataggi." },
                { "logsDownload", "Scarica i log" },
                { "logsWorking", "Raccolgo i log…" },
                { "logsSaved", "Salvato: {0}" },
                { "logsFolder", "L'archivio è nella cartella aperta: {0}" },
                { "logsCancelled", "Annullato." },
                { "logsFailed", "Impossibile raccogliere i log: {0}" },
            } },
            { Lang.Portuguese, new Dictionary<string, string>
            {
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
                { "debug", "Ativar depuração" },
                { "debugHint", "Os pilotos automáticos escrevem a cada segundo no log do jogo o que foi pedido e o que obtiveram; "
                               + "em voo há também uma medição da vibração da câmera e da nave. A opção vale para todos os salvamentos." },
                { "logsDownload", "Baixar logs" },
                { "logsWorking", "Reunindo logs…" },
                { "logsSaved", "Salvo: {0}" },
                { "logsFolder", "O arquivo está na pasta aberta: {0}" },
                { "logsCancelled", "Cancelado." },
                { "logsFailed", "Não foi possível reunir os logs: {0}" },
            } },
            { Lang.Japanese, new Dictionary<string, string>
            {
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
                { "debug", "デバッグを有効にする" },
                { "debugHint", "オートパイロットが指示と結果を毎秒ゲームのログに書き込みます。飛行中はカメラと機体の振動の測定も記録します。設定はすべてのセーブで共通です。" },
                { "logsDownload", "ログをダウンロード" },
                { "logsWorking", "ログを収集中…" },
                { "logsSaved", "保存しました：{0}" },
                { "logsFolder", "アーカイブは開いたフォルダーにあります：{0}" },
                { "logsCancelled", "キャンセルしました。" },
                { "logsFailed", "ログを収集できませんでした：{0}" },
            } },
            { Lang.Chinese, new Dictionary<string, string>
            {
                { "homeTours", "游客：仅限近程旅游" },
                { "homeToursTargets", "目的地：{0}；{1}仅限飞掠和环绕，即离开引力范围。" },
                { "homeToursHint", "游戏会自行生成任意等级的此类旅游；已提供的远程旅游会被无惩罚撤下。"
                                   + "已接受的合同不受影响。" },
                { "homeToursNoHarmony", "未找到 Harmony：游戏照常生成旅游合同，远程旅游只会被撤下，没有惩罚。"
                                        + "已接受的合同不受影响。" },
                { "homeToursCount", "自游戏启动以来撤下：{0}" },
                { "homeToursUnavailable", "仅在生涯模式中可用：航天中心、飞行中和追踪站。" },
                { "debug", "启用调试" },
                { "debugHint", "自动驾驶每秒把指令和结果写入游戏日志；飞行中还会记录相机和飞行器的抖动测量。此设置对所有存档通用。" },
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
