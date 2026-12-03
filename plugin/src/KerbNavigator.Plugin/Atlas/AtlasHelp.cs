using System.Collections.Generic;
using KerbNavigator.Ui;

namespace KerbNavigator.Atlas
{
    /// <summary>
    /// Справка вкладки Kerb Atlas - на десяти языках окна (добавлена
    /// 2026-10-26). Русская - исходная, остальные - переводы. Раздел о
    /// галочке «Посещено» - с 2026-10-30, про ангар в нём переписано
    /// 2026-11-01: галочка меняется и там. В тот же день галочку сменили три
    /// значка - космонавт, ровер, зонд, - и раздел переписан под них. О
    /// значках, неприменимых к телу, - с 2026-11-02; тогда же ушло про зелёные
    /// названия в Kerb Window Finder: их больше нет.
    /// </summary>
    internal static class AtlasHelp
    {
        public static readonly Dictionary<Lang, HelpSection[]> Texts = new Dictionary<Lang, HelpSection[]>
        {
            { Lang.Russian, new[] {
                new HelpSection("Что здесь",
                    "Справочник по телам системы. Слева - тела в порядке системы: светило, планеты по "
                    + "удалению, спутники с отступом под своей планетой. Справа - статья выбранного тела. При "
                    + "открытии окна выбрано тело, у которого вы сейчас."),
                new HelpSection("Посещено",
                    "Справа в строке тела - три значка: космонавт, ровер, зонд - чем тело посещено. Клик делает "
                    + "значок зелёным, повторный клик снимает отметку; тело при этом не выбирается. Отметки хранятся "
                    + "в сохранении, у каждой игры свои. Отметки прежней галочки стали значком космонавта. В ангаре значки "
                    + "ставятся так же; в файл сохранения игра запишет их, когда вы выйдете из ангара или "
                    + "запустите аппарат. "
                    + "Значков, неприменимых к телу, нет: ровера - у тел без твёрдой поверхности, газовых гигантов, "
                    + "у светила - и космонавта, остаётся только зонд."),
                new HelpSection("Основные параметры",
                    "Первым абзацем - таблица из самой игры: радиус, гравитация, вращение, стационарная орбита, "
                    + "атмосфера, орбита, спутники, низкая орбита, цена взлёта, биомы, наука. Поэтому числа "
                    + "верны и с планетным паком. Сроки - календарём игры: кербинские сутки по 6 часов или "
                    + "земные, как выбрано в её настройках."),
                new HelpSection("Статья",
                    "Дальше - рассказ о теле: чем оно трудно и чем интересно. Тексты написаны заново. "
                    + "Если планетный пак изменил тело, под "
                    + "статьёй пометка: параметры - из вашей игры, текст - о стоковом теле. У тела без статьи - "
                    + "описание из самой игры, на её языке."),
                new HelpSection("Языки",
                    "Статьи и подписи - на всех десяти языках окна. Названия тел и биомов берутся у игры, "
                    + "только если её язык совпадает с языком окна; иначе - латиницей, как их пишет сообщество."),
            } },
            { Lang.English, new[] {
                new HelpSection("What this tab does",
                    "A reference for the bodies of the system. On the left are the bodies in system order: the "
                    + "star, the planets by distance, the moons indented under their planet. On the right is the "
                    + "article of the selected body. When the window opens, the body you are at is selected."),
                new HelpSection("Visited",
                    "On the right of each body row are three icons - an astronaut, a rover and a probe: what has "
                    + "visited the body. A click turns an icon green, another click clears it; the click does not "
                    + "select the body. The marks are kept in the save, separately for each game. Marks of the former "
                    + "check mark became the astronaut icon. In the editor the icons work the same way; the game "
                    + "writes them to the save file when you leave the editor or launch a vessel. "
                    + "Icons that do not apply to a body are not shown: no rover for bodies without a solid surface, "
                    + "the gas giants, and the star has neither rover nor astronaut - only the probe."),
                new HelpSection("Key figures",
                    "The first paragraph is a table read from the game itself: radius, gravity, rotation, "
                    + "stationary orbit, atmosphere, orbit, moons, low orbit, ascent cost, biomes, science. So the "
                    + "figures are right with planet packs too. Durations use the game's calendar: 6-hour Kerbin "
                    + "days or Earth days, as set in the game settings."),
                new HelpSection("The article",
                    "Then comes the story of the body: what makes it hard and what makes it interesting. The "
                    + "texts are written afresh. "
                    + "If a planet pack has changed a body, a note says so: the figures are from your "
                    + "game, the text is about the stock body. A body without an article gets the game's own "
                    + "description, in the game's language."),
                new HelpSection("Languages",
                    "Articles and labels exist in all ten window languages. Body and biome names come from the "
                    + "game only when its language matches the window's; otherwise they are written in Latin "
                    + "letters, the way the community writes them."),
            } },
            { Lang.Polish, new[] {
                new HelpSection("Co robi ta karta",
                    "Informator o ciałach układu. Po lewej ciała w kolejności układu: gwiazda, planety według "
                    + "odległości, księżyce z wcięciem pod swoją planetą. Po prawej artykuł wybranego ciała. Po "
                    + "otwarciu okna wybrane jest ciało, przy którym jesteś."),
                new HelpSection("Odwiedzone",
                    "Po prawej w wierszu ciała są trzy ikony - astronauta, łazik i sonda: czym ciało odwiedzono. "
                    + "Kliknięcie zmienia ikonę na zieloną, a ponowne kliknięcie zdejmuje znacznik; ciało nie zostaje "
                    + "przy tym wybrane. Znaczniki są w zapisie gry, osobno dla każdej gry. Znaczniki "
                    + "dawnego ptaszka przeszły na ikonę astronauty. W hangarze ikony działają tak samo; gra zapisze "
                    + "je do pliku zapisu, gdy wyjdziesz z hangaru albo wystartujesz statkiem. "
                    + "Ikon, które do ciała nie pasują, nie ma: łazika - przy ciałach bez stałej powierzchni, gazowych "
                    + "olbrzymach, a gwiazda nie ma też astronauty - zostaje tylko sonda."),
                new HelpSection("Podstawowe dane",
                    "Pierwszy akapit to tabela odczytana z samej gry: promień, grawitacja, obrót, orbita "
                    + "stacjonarna, atmosfera, orbita, księżyce, niska orbita, koszt startu, biomy, nauka. Dlatego "
                    + "liczby są poprawne także z paczkami planet. Czasy są w kalendarzu gry: 6-godzinne doby "
                    + "Kerbinu albo ziemskie, zależnie od ustawień."),
                new HelpSection("Artykuł",
                    "Dalej opowieść o ciele: co w nim trudne i co ciekawe. Teksty napisano od nowa. "
                    + "Jeśli paczka planet "
                    + "zmieniła ciało, pod artykułem jest uwaga: liczby z twojej gry, tekst o ciele standardowym. "
                    + "Ciało bez artykułu dostaje opis z samej gry, w jej języku."),
                new HelpSection("Języki",
                    "Artykuły i podpisy są we wszystkich dziesięciu językach okna. Nazwy ciał i biomów pochodzą z "
                    + "gry tylko wtedy, gdy jej język zgadza się z językiem okna; inaczej są pisane łacinką, jak "
                    + "pisze je społeczność."),
            } },
            { Lang.German, new[] {
                new HelpSection("Was dieser Reiter tut",
                    "Ein Nachschlagewerk zu den Körpern des Systems. Links die Körper in Systemreihenfolge: der "
                    + "Stern, die Planeten nach Entfernung, die Monde eingerückt unter ihrem Planeten. Rechts der "
                    + "Artikel zum gewählten Körper. Beim Öffnen des Fensters ist der Körper gewählt, bei dem du "
                    + "gerade bist."),
                new HelpSection("Besucht",
                    "Rechts in jeder Zeile eines Körpers stehen drei Symbole - Astronaut, Rover und Sonde: womit "
                    + "der Körper besucht wurde. Ein Klick macht ein Symbol grün, ein weiterer Klick entfernt die "
                    + "Markierung; der Körper wird dabei nicht gewählt. Die Markierungen stehen im Spielstand, für "
                    + "jedes Spiel eigene. Die Häkchen von früher sind zum Astronauten-Symbol "
                    + "geworden. Im Editor funktionieren die Symbole genauso; in die Spielstanddatei schreibt das "
                    + "Spiel sie, wenn du den Editor verlässt oder ein Fahrzeug startest. "
                    + "Symbole, die zu einem Körper nicht passen, fehlen: kein Rover bei Körpern ohne feste "
                    + "Oberfläche, den Gasriesen, und der Stern hat auch keinen Astronauten - nur die Sonde."),
                new HelpSection("Eckdaten",
                    "Der erste Absatz ist eine Tabelle aus dem Spiel selbst: Radius, Schwerkraft, Rotation, "
                    + "stationärer Orbit, Atmosphäre, Umlaufbahn, Monde, niedriger Orbit, Aufstiegskosten, Biome, "
                    + "Wissenschaft. Darum stimmen die Zahlen auch mit Planetenpaketen. Zeiten folgen dem Kalender "
                    + "des Spiels: Kerbin-Tage zu 6 Stunden oder Erdtage, je nach Einstellung."),
                new HelpSection("Der Artikel",
                    "Danach folgt die Geschichte des Körpers: was ihn schwierig und was ihn spannend macht. Die "
                    + "Texte sind neu geschrieben. "
                    + "Hat ein Planetenpaket den Körper verändert, steht ein Hinweis darunter: Zahlen aus "
                    + "deinem Spiel, Text über den Originalkörper. Ein Körper ohne Artikel bekommt die "
                    + "Beschreibung des Spiels, in dessen Sprache."),
                new HelpSection("Sprachen",
                    "Artikel und Beschriftungen gibt es in allen zehn Fenstersprachen. Namen von Körpern und "
                    + "Biomen kommen nur dann aus dem Spiel, wenn seine Sprache der des Fensters entspricht; sonst "
                    + "stehen sie in lateinischer Schrift, wie die Community sie schreibt."),
            } },
            { Lang.French, new[] {
                new HelpSection("Ce que fait cet onglet",
                    "Un guide des corps du système. À gauche, les corps dans l'ordre du système : l'étoile, les "
                    + "planètes par distance, les lunes en retrait sous leur planète. À droite, l'article du corps "
                    + "choisi. À l'ouverture de la fenêtre, le corps où vous êtes est sélectionné."),
                new HelpSection("Visité",
                    "À droite de chaque ligne de corps se trouvent trois icônes - un astronaute, un rover et une "
                    + "sonde : ce qui a visité le corps. Un clic rend une icône verte, un autre clic l'enlève ; le "
                    + "clic ne sélectionne pas le corps. Les marques sont gardées dans la sauvegarde, propres à "
                    + "chaque partie. Les anciennes coches sont devenues l'icône de l'astronaute. Dans l'éditeur, "
                    + "les icônes fonctionnent de la même façon ; le jeu les écrit dans le fichier de sauvegarde "
                    + "quand vous quittez l'éditeur ou lancez un véhicule. "
                    + "Les icônes qui ne conviennent pas à un corps n'apparaissent pas : pas de rover pour les corps "
                    + "sans surface solide, les géantes gazeuses, et l'étoile n'a pas non plus d'astronaute - seulement la sonde."),
                new HelpSection("Chiffres clés",
                    "Le premier paragraphe est un tableau lu dans le jeu lui-même : rayon, gravité, rotation, "
                    + "orbite stationnaire, atmosphère, orbite, lunes, orbite basse, coût du décollage, biomes, "
                    + "science. Les chiffres restent donc justes avec les packs de planètes. Les durées suivent le "
                    + "calendrier du jeu : jours kerbiens de 6 heures ou jours terrestres, selon les réglages."),
                new HelpSection("L'article",
                    "Vient ensuite l'histoire du corps : ce qui le rend difficile et ce qui le rend intéressant. "
                    + "Les textes sont écrits à neuf. "
                    + "Si un pack de planètes a modifié le corps, une note le signale : chiffres "
                    + "de votre partie, texte sur le corps d'origine. Un corps sans article reçoit la description "
                    + "du jeu, dans la langue du jeu."),
                new HelpSection("Langues",
                    "Articles et libellés existent dans les dix langues de la fenêtre. Les noms des corps et des "
                    + "biomes viennent du jeu seulement si sa langue est celle de la fenêtre ; sinon ils "
                    + "s'écrivent en alphabet latin, comme les écrit la communauté."),
            } },
            { Lang.Spanish, new[] {
                new HelpSection("Qué hace esta pestaña",
                    "Una guía de los cuerpos del sistema. A la izquierda, los cuerpos en el orden del sistema: la "
                    + "estrella, los planetas por distancia, las lunas con sangría bajo su planeta. A la derecha, "
                    + "el artículo del cuerpo elegido. Al abrir la ventana se elige el cuerpo donde estás."),
                new HelpSection("Visitado",
                    "A la derecha de cada fila de cuerpo hay tres iconos -un astronauta, un rover y una sonda-: con "
                    + "qué se ha visitado el cuerpo. Un clic pone un icono en verde y otro clic lo quita; el clic no "
                    + "elige el cuerpo. Las marcas se guardan en la partida, cada partida con las suyas. Las "
                    + "marcas de la antigua casilla pasaron al icono del astronauta. En el editor los iconos "
                    + "funcionan igual; el juego los escribe en el archivo de guardado cuando sales del editor o "
                    + "lanzas una nave. "
                    + "Los iconos que no corresponden a un cuerpo no aparecen: no hay róver en cuerpos sin superficie "
                    + "sólida, los gigantes gaseosos, y la estrella tampoco tiene astronauta: solo la sonda."),
                new HelpSection("Cifras clave",
                    "El primer párrafo es una tabla leída del propio juego: radio, gravedad, rotación, órbita "
                    + "estacionaria, atmósfera, órbita, lunas, órbita baja, coste del ascenso, biomas, ciencia. Por "
                    + "eso las cifras son correctas también con paquetes de planetas. Los plazos siguen el "
                    + "calendario del juego: días de Kerbin de 6 horas o días terrestres, según los ajustes."),
                new HelpSection("El artículo",
                    "Después viene la historia del cuerpo: qué lo hace difícil y qué lo hace interesante. Los "
                    + "textos están escritos de nuevo. "
                    + "Si un paquete de planetas cambió el cuerpo, una nota lo dice: cifras de "
                    + "tu partida, texto sobre el cuerpo original. Un cuerpo sin artículo recibe la descripción "
                    + "del propio juego, en su idioma."),
                new HelpSection("Idiomas",
                    "Artículos y etiquetas están en los diez idiomas de la ventana. Los nombres de cuerpos y "
                    + "biomas vienen del juego solo si su idioma coincide con el de la ventana; si no, se escriben "
                    + "en alfabeto latino, como los escribe la comunidad."),
            } },
            { Lang.Italian, new[] {
                new HelpSection("Cosa fa questa scheda",
                    "Una guida ai corpi del sistema. A sinistra i corpi nell'ordine del sistema: la stella, i "
                    + "pianeti per distanza, le lune rientrate sotto il loro pianeta. A destra l'articolo del corpo "
                    + "scelto. All'apertura della finestra è scelto il corpo dove ti trovi."),
                new HelpSection("Visitato",
                    "A destra di ogni riga di corpo ci sono tre icone - un astronauta, un rover e una sonda: con "
                    + "che cosa il corpo è stato visitato. Un clic rende verde un'icona e un altro clic la toglie; il "
                    + "clic non sceglie il corpo. I segni restano nel salvataggio, distinti per ogni partita. Le vecchie "
                    + "spunte sono diventate l'icona dell'astronauta. Nell'editor le icone funzionano allo stesso "
                    + "modo; il gioco le scrive nel file di salvataggio quando esci dall'editor o lanci un veicolo. "
                    + "Le icone che non si addicono a un corpo non compaiono: niente rover sui corpi senza superficie "
                    + "solida, i giganti gassosi, e la stella non ha nemmeno l'astronauta - resta solo la sonda."),
                new HelpSection("Dati principali",
                    "Il primo paragrafo è una tabella letta dal gioco stesso: raggio, gravità, rotazione, orbita "
                    + "stazionaria, atmosfera, orbita, lune, orbita bassa, costo del decollo, biomi, scienza. Per "
                    + "questo i numeri sono giusti anche con i pacchetti di pianeti. Le durate seguono il "
                    + "calendario del gioco: giorni di Kerbin da 6 ore o giorni terrestri, secondo le impostazioni."),
                new HelpSection("L'articolo",
                    "Poi viene la storia del corpo: cosa lo rende difficile e cosa lo rende interessante. I testi "
                    + "sono scritti di nuovo. "
                    + "Se un pacchetto di pianeti ha cambiato il corpo, una nota lo dice: numeri dalla tua "
                    + "partita, testo sul corpo originale. Un corpo senza articolo riceve la descrizione del gioco, "
                    + "nella sua lingua."),
                new HelpSection("Lingue",
                    "Articoli ed etichette sono in tutte e dieci le lingue della finestra. I nomi di corpi e biomi "
                    + "vengono dal gioco solo se la sua lingua coincide con quella della finestra; altrimenti sono "
                    + "scritti in caratteri latini, come li scrive la comunità."),
            } },
            { Lang.Portuguese, new[] {
                new HelpSection("O que esta aba faz",
                    "Um guia dos corpos do sistema. À esquerda, os corpos na ordem do sistema: a estrela, os "
                    + "planetas por distância, as luas recuadas sob o seu planeta. À direita, o artigo do corpo "
                    + "escolhido. Ao abrir a janela, fica escolhido o corpo onde você está."),
                new HelpSection("Visitado",
                    "À direita de cada linha de corpo há três ícones - um astronauta, um rover e uma sonda: com o "
                    + "que o corpo foi visitado. Um clique deixa um ícone verde e outro clique o tira; o clique não "
                    + "escolhe o corpo. As marcas ficam no salvamento, separadas para cada jogo. As marcas antigas "
                    + "viraram o ícone do astronauta. No editor os ícones funcionam do mesmo jeito; o jogo as grava "
                    + "no arquivo de salvamento quando você sai do editor ou lança uma nave. "
                    + "Ícones que não se aplicam a um corpo não aparecem: sem rover nos corpos sem superfície sólida, "
                    + "os gigantes gasosos, e a estrela também não tem astronauta - fica só a sonda."),
                new HelpSection("Números principais",
                    "O primeiro parágrafo é uma tabela lida do próprio jogo: raio, gravidade, rotação, órbita "
                    + "estacionária, atmosfera, órbita, luas, órbita baixa, custo da subida, biomas, ciência. Por "
                    + "isso os números também estão certos com pacotes de planetas. Os prazos seguem o calendário "
                    + "do jogo: dias de Kerbin de 6 horas ou dias terrestres, conforme as configurações."),
                new HelpSection("O artigo",
                    "Depois vem a história do corpo: o que o torna difícil e o que o torna interessante. Os textos "
                    + "foram escritos de novo. "
                    + "Se um pacote de planetas mudou o corpo, uma nota avisa: números do seu jogo, texto "
                    + "sobre o corpo original. Um corpo sem artigo recebe a descrição do próprio jogo, no idioma "
                    + "dele."),
                new HelpSection("Idiomas",
                    "Artigos e rótulos estão nos dez idiomas da janela. Os nomes de corpos e biomas vêm do jogo só "
                    + "quando o idioma dele é o mesmo da janela; senão, são escritos em letras latinas, como a "
                    + "comunidade escreve."),
            } },
            { Lang.Japanese, new[] {
                new HelpSection("このタブでできること",
                    "システムの天体の事典です。左はシステム順の天体：恒星、距離順の惑星、その下に字下げした衛星。"
                    + "右は選んだ天体の記事です。ウィンドウを開くと、今いる天体が選ばれます。"),
                new HelpSection("訪問済み",
                    "天体の行の右には、宇宙飛行士・ローバー・探査機の3つのアイコンがあり、何がその天体を訪れたかを"
                    + "示します。クリックするとアイコンが緑になり、もう一度クリックすると外れます。クリックしても天体は"
                    + "選ばれません。マークはセーブに保存され、ゲームごとに別々です。以前のチェックマークは宇宙飛行士のアイコンに"
                    + "引き継がれました。エディターでも同じように使えます。マークは、エディターを出るか機体を打ち上げた"
                    + "ときにゲームがセーブファイルに書き込みます。"
                    + "天体に当てはまらないアイコンは表示されません。固い地表のない天体（ガス惑星）にはローバーがなく、"
                    + "恒星には宇宙飛行士もなく、探査機だけです。"),
                new HelpSection("基本データ",
                    "最初の段落はゲーム自体から読み取った表です：半径、重力、自転、静止軌道、大気、軌道、衛星、"
                    + "低軌道、離陸のコスト、バイオーム、サイエンス。そのため惑星パックでも数値は正確です。期間は"
                    + "ゲームの暦で表示します：設定に応じて6時間のKerbin日か地球の日です。"),
                new HelpSection("記事",
                    "続いて天体の解説：何が難しく、何が面白いか。本文は書き下ろしです。"
                    + "惑星パックが天体を変更している場合は注記が付きます："
                    + "数値はあなたのゲーム、本文は元の天体についてです。記事のない天体には、ゲーム自身の説明を"
                    + "ゲームの言語で表示します。"),
                new HelpSection("言語",
                    "記事と項目名はウィンドウの10言語すべてにあります。天体名とバイオーム名は、ゲームの言語が"
                    + "ウィンドウと同じときだけゲームから取ります。違うときはコミュニティと同じくラテン文字で"
                    + "表記します。"),
            } },
            { Lang.Chinese, new[] {
                new HelpSection("这个标签页做什么",
                    "星系天体的资料手册。左侧按星系顺序列出天体：恒星、按距离排列的行星、缩进在其行星下方的"
                    + "卫星。右侧是所选天体的文章。打开窗口时会选中你当前所在的天体。"),
                new HelpSection("已访问",
                    "每个天体行的右侧有三个图标-宇航员、漫游车和探测器，表示该天体被什么访问过。点击图标变为绿色，"
                    + "再次点击则取消标记；点击图标不会选中该天体。标记保存在存档中，每个游戏各自独立。以前的勾号已转为宇航员图标。在编辑器中"
                    + "图标同样可用；离开编辑器或发射载具时，游戏会将其写入存档文件。"
                    + "不适用于该天体的图标不会显示：没有固体表面的天体（气态巨行星）没有漫游车图标，恒星也没有宇航员图标，"
                    + "只剩探测器。"),
                new HelpSection("基本数据",
                    "第一段是直接从游戏读取的表格：半径、重力、自转、静止轨道、大气、轨道、卫星、低轨道、起飞"
                    + "代价、生物群系、科学。因此使用星球包时数字也是准确的。时间按游戏的历法显示：根据设置，"
                    + "为6小时的 Kerbin 日或地球日。"),
                new HelpSection("文章",
                    "接下来是天体的介绍：难在哪里，有趣在哪里。文字为原创撰写。"
                    + "如果星球包改动了天体，文章下方会有说明：数字来自你的游戏，文字讲的"
                    + "是原版天体。没有文章的天体会显示游戏自带的描述，使用游戏的语言。"),
                new HelpSection("语言",
                    "文章和标签有窗口的全部十种语言。只有当游戏语言与窗口语言相同时，天体和生物群系的名称才"
                    + "取自游戏；否则按社区的习惯用拉丁字母书写。"),
            } },
        };
    }
}
