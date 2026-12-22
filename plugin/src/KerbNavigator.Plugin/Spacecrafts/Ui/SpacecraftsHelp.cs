using System.Collections.Generic;
using KerbNavigator.Ui;

namespace KerbNavigator.Spacecrafts.Ui
{
    /// <summary>
    /// Справка вкладки Kerb Spacecrafts Finder - на десяти языках окна
    /// (добавлена 2026-10-26). Русская - исходная, остальные - переводы.
    /// </summary>
    internal static class SpacecraftsHelp
    {
        public static readonly Dictionary<Lang, HelpSection[]> Texts = new Dictionary<Lang, HelpSection[]>
        {
            { Lang.Russian, new[] {
                new HelpSection("Что здесь",
                    "Все аппараты сохранения - станции, корабли, зонды, базы, кербалы в открытом космосе - "
                    + "и переход к любому из них без захода в центр отслеживания. Слева - тела, у которых "
                    + "есть аппараты, в порядке системы, и «Избранное». Справа - аппараты выбранного тела. "
                    + "Мусора и флагов в списке нет."),
                new HelpSection("Строка аппарата",
                    "Звёздочка - в «Избранное» и обратно; отметка хранится в сохранении. Глаз - скрыть "
                    + "аппарат из списка: скрытые видны с переключателем «Показать скрытые аппараты» внизу, глаз у "
                    + "них перечёркнут, и клик по нему возвращает аппарат. Карандаш - "
                    + "переименовать. Прицел (в полёте) - сделать аппарат целью. Наведите курсор на строку - "
                    + "подсказка: полное название, масса, орбита (перицентр x апоцентр), Δv, экипаж, электричество, монотопливо, связь, время миссии. Δv с «~» - "
                    + "наша оценка; у текущего аппарата - число самой игры."),
                new HelpSection("Кнопки внизу",
                    "Ракета - перейти к выбранному аппарату. Корзина - уничтожить его: только далёкий, рядом "
                    + "в полёте нельзя. Метла - уничтожить весь мусор сохранения, кроме обломков с экипажем и "
                    + "тех, что рядом. Дискета с крестом - удалить старые сохранения этой игры: остаются "
                    + "автосохранение, быстрое по F5 и пять самых новых. Перед уничтожением и удалением - "
                    + "диалог с числом объектов; это необратимо."),
                new HelpSection("Справка о теле",
                    "«!» у тела в колонке - высота низкой орбиты, цена взлёта и как садиться. Те же числа - в "
                    + "вкладке «Атлас»."),
                new HelpSection("Экипаж",
                    "Значок кербонавта в строке (у аппаратов с экипажем) открывает список экипажа. Карандаш - переименовать: Enter или «OK» сохраняет, Escape или «Отмена» - нет. Того, кто записан в принятом контракте, переименовать нельзя. Назад - стрелкой в заголовке или кнопкой внизу. В цехе и ангаре переход, уничтожение, уборка мусора и переименование аппарата погашены."),
            } },
            { Lang.English, new[] {
                new HelpSection("What this tab does",
                    "Every vessel in the save - stations, ships, probes, bases, kerbals on EVA - and a jump to "
                    + "any of them without visiting the Tracking Station. On the left are the bodies that have "
                    + "vessels, in system order, plus Favorites. On the right are the vessels of the selected "
                    + "body. Debris and flags are not listed."),
                new HelpSection("A vessel row",
                    "The star adds the vessel to Favorites and back; the mark is kept in the save. The eye "
                    + "hides the vessel from the list: hidden vessels show up with “Show hidden vessels” at the "
                    + "bottom, with a crossed-out eye - click it to bring the vessel back. The pencil "
                    + "renames it. The crosshair (in flight) sets it as your target. Hover over a row for a tip: "
                    + "the full name, mass, orbit (periapsis x apoapsis), Δv, crew, electric charge, monopropellant, comms, mission time. Δv with “~” is our "
                    + "estimate; for the active vessel it is the game's own figure."),
                new HelpSection("Buttons at the bottom",
                    "Rocket: go to the selected vessel. Trash can: terminate it - only a distant one, not the "
                    + "vessels near you in flight. Broom: destroy all debris in the save, except pieces with crew "
                    + "aboard and those near you. Floppy disk with a cross: delete old saves of this game, keeping "
                    + "the autosave, the F5 quicksave and the five newest. Termination and deletion first show a "
                    + "dialog with the count; they cannot be undone."),
                new HelpSection("Body info",
                    "The “!” next to a body opens its card: low orbit altitude, ascent cost and how to land. "
                    + "The same figures are in Atlas."),
                new HelpSection("Crew",
                    "The kerbal icon in a row (vessels with crew) opens the crew list. The pencil renames: Enter or “OK” saves, Escape or “Cancel” does not. A kerbal named in an active contract can't be renamed. Go back with the arrow in the title bar or the button below. In the editor, going to a vessel, terminating, debris cleanup and renaming a vessel are unavailable."),
            } },
            { Lang.Polish, new[] {
                new HelpSection("Co robi ta karta",
                    "Wszystkie statki z zapisu - stacje, statki, sondy, bazy, kerbale na EVA - i przejście do "
                    + "dowolnego z nich bez wizyty w stacji śledzenia. Po lewej ciała, przy których są statki, "
                    + "w kolejności układu, oraz Ulubione. Po prawej statki wybranego ciała. Śmieci i flag na "
                    + "liście nie ma."),
                new HelpSection("Wiersz statku",
                    "Gwiazdka dodaje statek do Ulubionych i z powrotem; znacznik zostaje w zapisie gry. Oko "
                    + "ukrywa statek na liście: ukryte widać po włączeniu „Pokaż ukryte statki” na dole, z "
                    + "przekreślonym okiem - kliknięcie przywraca statek. Ołówek "
                    + "zmienia nazwę. Celownik (w locie) ustawia statek jako cel. Najedź kursorem na wiersz - "
                    + "podpowiedź: pełna nazwa, masa, orbita (perycentrum x apocentrum), Δv, załoga, energia, monopropelant, łączność, czas misji. Δv z „~” to nasza "
                    + "ocena; dla aktywnego statku - liczba samej gry."),
                new HelpSection("Przyciski na dole",
                    "Rakieta - przejdź do wybranego statku. Kosz - zniszcz go: tylko odległy, nie ten obok w "
                    + "locie. Miotła - zniszcz wszystkie śmieci w zapisie, poza szczątkami z załogą i tymi obok. "
                    + "Dyskietka z krzyżykiem - usuń stare zapisy tej gry; zostają autozapis, szybki zapis F5 i "
                    + "pięć najnowszych. Przed zniszczeniem i usunięciem pojawia się okno z liczbą obiektów; tego "
                    + "nie da się cofnąć."),
                new HelpSection("Informacje o ciele",
                    "„!” przy ciele otwiera kartę: wysokość niskiej orbity, koszt startu i sposób lądowania. Te "
                    + "same liczby są na karcie „Atlas”."),
                new HelpSection("Załoga",
                    "Ikona kerbala w wierszu (statki z załogą) otwiera listę załogi. Ołówek zmienia imię: Enter lub „OK” zapisuje, Escape lub „Anuluj” nie. Kerbala wpisanego w aktywny kontrakt nie można przemianować. Powrót: strzałka w nagłówku lub przycisk na dole. W hangarze nie można przejść do statku, zniszczyć go, usuwać śmieci ani zmieniać jego nazwy."),
            } },
            { Lang.German, new[] {
                new HelpSection("Was dieser Reiter tut",
                    "Alle Fahrzeuge des Spielstands - Stationen, Schiffe, Sonden, Basen, Kerbals im EVA - und "
                    + "der Sprung zu jedem davon, ohne Umweg über die Verfolgungsstation. Links die Körper mit "
                    + "Fahrzeugen in Systemreihenfolge und die Favoriten, rechts die Fahrzeuge des gewählten "
                    + "Körpers. Trümmer und Flaggen erscheinen nicht."),
                new HelpSection("Eine Fahrzeugzeile",
                    "Der Stern nimmt das Fahrzeug in die Favoriten auf und wieder heraus; die Markierung wird im "
                    + "Spielstand gespeichert. Das Auge blendet das Fahrzeug aus der Liste aus: ausgeblendete "
                    + "erscheinen mit „Ausgeblendete Fahrzeuge anzeigen“ unten, mit durchgestrichenem Auge - ein "
                    + "Klick holt das Fahrzeug zurück. Der Stift benennt es um. Das Fadenkreuz (im Flug) macht es zum "
                    + "Ziel. Über einer Zeile erscheint ein Hinweis: der volle Name, Masse, Orbit (Periapsis x Apoapsis), Δv, Besatzung, Strom, Monotreibstoff, "
                    + "Verbindung, Missionszeit. Δv mit „~“ ist unsere Schätzung; beim aktiven Fahrzeug ist es "
                    + "die Zahl des Spiels."),
                new HelpSection("Knöpfe unten",
                    "Rakete: zum gewählten Fahrzeug wechseln. Mülleimer: es zerstören - nur ein entferntes, "
                    + "nicht die Fahrzeuge in deiner Nähe im Flug. Besen: alle Trümmer des Spielstands zerstören, "
                    + "außer Teilen mit Besatzung und solchen in deiner Nähe. Diskette mit Kreuz: alte "
                    + "Spielstände dieses Spiels löschen; Autosave, F5-Schnellspeicherung und die fünf neuesten "
                    + "bleiben. Vor Zerstören und Löschen kommt ein Dialog mit der Anzahl; beides ist endgültig."),
                new HelpSection("Infos zum Körper",
                    "Das „!“ neben einem Körper öffnet seine Karte: Höhe des niedrigen Orbits, Kosten des "
                    + "Aufstiegs und wie man landet. Dieselben Zahlen stehen im Reiter „Atlas“."),
                new HelpSection("Besatzung",
                    "Das Kerbal-Symbol in der Zeile (Fahrzeuge mit Besatzung) öffnet die Besatzungsliste. Der Stift benennt um: Enter oder „OK“ speichert, Escape oder „Abbrechen“ nicht. Ein Kerbal aus einem aktiven Auftrag kann nicht umbenannt werden. Zurück mit dem Pfeil in der Titelleiste oder der Schaltfläche unten. Im Editor sind Wechseln, Zerstören, Trümmer entfernen und das Umbenennen von Fahrzeugen nicht möglich."),
            } },
            { Lang.French, new[] {
                new HelpSection("Ce que fait cet onglet",
                    "Tous les véhicules de la sauvegarde - stations, vaisseaux, sondes, bases, kerbals en EVA - "
                    + "et le passage à n'importe lequel sans passer par le centre de suivi. À gauche, les corps "
                    + "qui ont des véhicules, dans l'ordre du système, et les Favoris. À droite, les véhicules du "
                    + "corps choisi. Les débris et les drapeaux ne sont pas listés."),
                new HelpSection("Une ligne de véhicule",
                    "L'étoile ajoute le véhicule aux Favoris et l'en retire ; la marque est gardée dans la "
                    + "sauvegarde. L'œil masque le véhicule dans la liste : les véhicules masqués réapparaissent "
                    + "avec « Afficher les véhicules masqués » en bas, avec un œil barré - un clic le rend visible. "
                    + "Le crayon le renomme. Le viseur (en vol) en fait votre cible. Survolez une "
                    + "ligne pour une infobulle : le nom complet, masse, orbite (périapside x apoapside), Δv, équipage, électricité, monergol, communications, durée de "
                    + "mission. Un Δv avec « ~ » est notre estimation ; pour le véhicule actif, c'est le chiffre "
                    + "du jeu."),
                new HelpSection("Boutons du bas",
                    "Fusée : passer au véhicule choisi. Corbeille : le détruire - seulement un véhicule lointain, "
                    + "pas ceux près de vous en vol. Balai : détruire tous les débris de la sauvegarde, sauf ceux "
                    + "avec équipage et ceux près de vous. Disquette barrée : supprimer les anciennes sauvegardes "
                    + "de cette partie ; restent la sauvegarde auto, la sauvegarde rapide F5 et les cinq plus "
                    + "récentes. Avant de détruire ou de supprimer, une fenêtre donne le nombre ; c'est "
                    + "irréversible."),
                new HelpSection("Fiche d'un corps",
                    "Le « ! » à côté d'un corps ouvre sa fiche : altitude d'orbite basse, coût du décollage et "
                    + "façon d'atterrir. Les mêmes chiffres sont dans «Atlas»."),
                new HelpSection("Équipage",
                    "L'icône kerbal d'une ligne (véhicules avec équipage) ouvre la liste de l'équipage. Le crayon renomme : Entrée ou « OK » enregistre, Échap ou « Annuler » non. Un kerbal cité dans un contrat actif ne peut pas être renommé. Retour par la flèche du titre ou le bouton du bas. Dans l'éditeur, on ne peut ni rejoindre ni détruire un véhicule, ni nettoyer les débris, ni renommer un véhicule."),
            } },
            { Lang.Spanish, new[] {
                new HelpSection("Qué hace esta pestaña",
                    "Todas las naves de la partida - estaciones, naves, sondas, bases, kerbals en EVA - y el "
                    + "salto a cualquiera de ellas sin pasar por el centro de seguimiento. A la izquierda, los "
                    + "cuerpos que tienen naves, en el orden del sistema, y Favoritos. A la derecha, las naves del "
                    + "cuerpo elegido. Los restos y las banderas no aparecen."),
                new HelpSection("Una fila de nave",
                    "La estrella añade la nave a Favoritos y la quita; la marca se guarda en la partida. El ojo "
                    + "oculta la nave de la lista: las ocultas aparecen con «Mostrar naves ocultas» abajo, con el "
                    + "ojo tachado; un clic la devuelve. El lápiz "
                    + "la renombra. La mira (en vuelo) la fija como objetivo. Pasa el cursor sobre una fila para "
                    + "ver una ayuda: el nombre completo, masa, órbita (periapsis x apoapsis), Δv, tripulación, electricidad, monopropelente, comunicaciones, tiempo de "
                    + "misión. Un Δv con «~» es nuestra estimación; para la nave activa es la cifra del juego."),
                new HelpSection("Botones de abajo",
                    "Cohete: ir a la nave elegida. Papelera: destruirla - solo una lejana, no las que están cerca "
                    + "en vuelo. Escoba: destruir todos los restos de la partida, salvo los que llevan tripulación "
                    + "y los que están cerca. Disquete tachado: borrar las partidas guardadas antiguas de esta "
                    + "partida; quedan el guardado automático, el rápido de F5 y los cinco más nuevos. Antes de "
                    + "destruir o borrar aparece un diálogo con el número; no se puede deshacer."),
                new HelpSection("Ficha del cuerpo",
                    "El «!» junto a un cuerpo abre su ficha: altura de la órbita baja, coste del ascenso y cómo "
                    + "aterrizar. Las mismas cifras están en «Atlas»."),
                new HelpSection("Tripulación",
                    "El icono de kerbal de una fila (naves con tripulación) abre la lista de la tripulación. El lápiz cambia el nombre: Intro o «OK» guarda, Escape o «Cancelar» no. No se puede renombrar a un kerbal que figura en un contrato activo. Vuelve con la flecha del título o el botón de abajo. En el editor no se puede ir a una nave, destruirla, limpiar escombros ni renombrar una nave."),
            } },
            { Lang.Italian, new[] {
                new HelpSection("Cosa fa questa scheda",
                    "Tutti i veicoli del salvataggio - stazioni, navi, sonde, basi, kerbal in EVA - e il "
                    + "passaggio a uno qualsiasi senza andare al centro di tracciamento. A sinistra i corpi che "
                    + "hanno veicoli, nell'ordine del sistema, e i Preferiti. A destra i veicoli del corpo scelto. "
                    + "Detriti e bandiere non sono elencati."),
                new HelpSection("Una riga di veicolo",
                    "La stella aggiunge il veicolo ai Preferiti e lo toglie; il segno resta nel salvataggio. L'occhio "
                    + "nasconde il veicolo dall'elenco: quelli nascosti compaiono con «Mostra i veicoli nascosti» in "
                    + "basso, con l'occhio barrato; un clic lo riporta. La "
                    + "matita lo rinomina. Il mirino (in volo) lo imposta come bersaglio. Passa il cursore su una "
                    + "riga per un suggerimento: il nome completo, massa, orbita (periasse x apoasse), Δv, equipaggio, elettricità, monopropellente, comunicazioni, "
                    + "tempo di missione. Un Δv con «~» è la nostra stima; per il veicolo attivo è il valore del "
                    + "gioco."),
                new HelpSection("Pulsanti in basso",
                    "Razzo: passa al veicolo scelto. Cestino: distruggilo - solo uno lontano, non quelli vicini "
                    + "in volo. Scopa: distruggi tutti i detriti del salvataggio, tranne quelli con equipaggio e "
                    + "quelli vicini. Dischetto barrato: elimina i vecchi salvataggi di questa partita; restano il "
                    + "salvataggio automatico, quello rapido F5 e i cinque più recenti. Prima di distruggere o "
                    + "eliminare appare una finestra con il numero; non si può annullare."),
                new HelpSection("Scheda del corpo",
                    "Il «!» accanto a un corpo apre la sua scheda: quota dell'orbita bassa, costo del decollo e "
                    + "come atterrare. Gli stessi numeri sono in «Atlante»."),
                new HelpSection("Equipaggio",
                    "L'icona del kerbal in una riga (veicoli con equipaggio) apre l'elenco dell'equipaggio. La matita rinomina: Invio o «OK» salva, Esc o «Annulla» no. Un kerbal citato in un contratto attivo non si può rinominare. Si torna con la freccia nel titolo o col pulsante in basso. Nell'editor non si può raggiungere o distruggere un veicolo, pulire i detriti o rinominare un veicolo."),
            } },
            { Lang.Portuguese, new[] {
                new HelpSection("O que esta aba faz",
                    "Todas as naves do jogo salvo - estações, naves, sondas, bases, kerbals em EVA - e a ida a "
                    + "qualquer uma delas sem passar pelo centro de rastreamento. À esquerda, os corpos que têm "
                    + "naves, na ordem do sistema, e os Favoritos. À direita, as naves do corpo escolhido. "
                    + "Destroços e bandeiras não aparecem."),
                new HelpSection("Uma linha de nave",
                    "A estrela põe a nave nos Favoritos e tira; a marca fica no jogo salvo. O olho esconde a "
                    + "nave da lista: as ocultas aparecem com «Mostrar naves ocultas» embaixo, com o olho riscado - "
                    + "um clique traz a nave de volta. O lápis renomeia. A "
                    + "mira (em voo) define a nave como alvo. Passe o cursor sobre uma linha para ver uma dica: "
                    + "o nome completo, massa, órbita (periastro x apoastro), Δv, tripulação, eletricidade, monopropelente, comunicação, tempo de missão. Um Δv com «~» "
                    + "é a nossa estimativa; na nave ativa é o número do próprio jogo."),
                new HelpSection("Botões de baixo",
                    "Foguete: ir para a nave escolhida. Lixeira: destruí-la - só uma distante, não as que estão "
                    + "perto em voo. Vassoura: destruir todos os destroços do jogo salvo, menos os que têm "
                    + "tripulação e os que estão perto. Disquete riscado: apagar os jogos salvos antigos desta "
                    + "partida; ficam o salvamento automático, o rápido do F5 e os cinco mais novos. Antes de "
                    + "destruir ou apagar aparece uma janela com o número; não dá para desfazer."),
                new HelpSection("Ficha do corpo",
                    "O «!» ao lado de um corpo abre a sua ficha: altitude da órbita baixa, custo da subida e como "
                    + "pousar. Os mesmos números estão no “Atlas”."),
                new HelpSection("Tripulação",
                    "O ícone de kerbal numa linha (naves com tripulação) abre a lista da tripulação. O lápis muda o nome: Enter ou “OK” salva, Esc ou “Cancelar” não. Um kerbal citado num contrato ativo não pode ser renomeado. Volte pela seta do título ou pelo botão de baixo. No editor não é possível ir a uma nave, destruí-la, limpar detritos nem renomear uma nave."),
            } },
            { Lang.Japanese, new[] {
                new HelpSection("このタブでできること",
                    "セーブにあるステーション、宇宙船、探査機、基地、EVA中のカーバルなど、すべての機体を一覧し、"
                    + "追跡ステーションを経ずにどれへでも切り替えられます。左はシステム順に並んだ機体のある天体と"
                    + "「お気に入り」、右は選んだ天体の機体です。デブリと旗は表示しません。"),
                new HelpSection("機体の行",
                    "星で「お気に入り」に追加・解除します。印はセーブに保存されます。目のアイコンで"
                    + "機体を一覧から隠します。下の「非表示の機体を表示」をオンにすると、斜線の入った目とともに"
                    + "表示され、クリックで元に戻せます。鉛筆で名前を変更します。"
                    + "飛行中は照準でターゲットに設定できます。行にカーソルを合わせると、完全な名前、質量、軌道（近点 x 遠点）、Δv、乗員、電力、"
                    + "モノプロペラント、通信、ミッション時間が表示されます。「~」付きのΔvは推定値で、"
                    + "操作中の機体はゲーム自身の値です。"),
                new HelpSection("下のボタン",
                    "ロケット：選んだ機体に切り替えます。ごみ箱：機体を破壊します。飛行中に近くにある機体は"
                    + "破壊できません。ほうき：乗員のいるものと近くのものを除き、セーブ内のデブリをすべて破壊"
                    + "します。×印のフロッピー：このゲームの古いセーブを削除します。オートセーブ、F5の"
                    + "クイックセーブ、最新の5つは残ります。破壊と削除の前には件数を示すダイアログが出ます。"
                    + "元に戻せません。"),
                new HelpSection("天体情報",
                    "天体の横の「!」で、その天体のカードを開きます：低軌道の高度、離陸のコスト、着陸方法。"
                    + "同じ数値は「アトラス」にもあります。"),
                new HelpSection("乗員",
                    "行のカーバルのアイコン（乗員のいる機体）で乗員一覧を開きます。鉛筆で名前を変更します。Enterか「OK」で保存、Escapeか「キャンセル」で取り消します。受注中の契約に名前があるカーバルは変更できません。タイトルの矢印か下のボタンで戻ります。エディターでは機体への移動、破棄、デブリの片付け、機体の名前変更はできません。"),
            } },
            { Lang.Chinese, new[] {
                new HelpSection("这个标签页做什么",
                    "列出存档中的所有载具：空间站、飞船、探测器、基地、舱外活动中的坎巴拉人，并可直接切换到"
                    + "其中任何一个，无需进入追踪站。左侧按星系顺序列出有载具的天体和「收藏」，右侧是所选天体的"
                    + "载具。残骸和旗帜不会列出。"),
                new HelpSection("载具行",
                    "星标用于加入或移出「收藏」，标记保存在存档中。眼睛图标将载具从列表中隐藏；"
                    + "勾选底部的「显示隐藏的载具」后，隐藏的载具会带着划线的眼睛显示，点击即可恢复。铅笔用于改名。飞行中，准星可将其设为目标。"
                    + "把光标停在一行上会显示提示：完整名称、质量、轨道（近拱点 x 远拱点）、Δv、乘员、电力、单组元推进剂、通信、任务时间。带「~」的Δv"
                    + "是我们的估算；当前载具则是游戏自己的数值。"),
                new HelpSection("底部按钮",
                    "火箭：切换到所选载具。垃圾桶：摧毁它，只限远处的载具，飞行中附近的不行。扫帚：摧毁存档中"
                    + "的所有残骸，载有乘员的和附近的除外。带叉的软盘：删除本局的旧存档，保留自动存档、F5快速"
                    + "存档和最新的五个。摧毁和删除前会弹出显示数量的对话框，操作无法撤销。"),
                new HelpSection("天体信息",
                    "天体旁的「!」打开它的信息卡：低轨道高度、起飞代价和着陆方式。同样的数字也在“图集”"
                    + "中。"),
                new HelpSection("乘员",
                    "行中的坎巴拉人图标（有乘员的载具）打开乘员名单。铅笔用于改名：按回车或“OK”保存，按 Esc 或“取消”放弃。出现在进行中合同里的坎巴拉人不能改名。点标题栏的箭头或底部按钮返回。在编辑器中无法前往或摧毁载具、清理碎片，也不能给载具改名。"),
            } },
        };
    }
}
