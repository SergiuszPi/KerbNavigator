using System.Collections.Generic;
using KerbNavigator.Ui;

namespace KerbNavigator.ContractList
{
    /// <summary>Справка вкладки Contracts - на десяти языках окна (2026-12-10). Русская - исходная.</summary>
    internal static class ContractsHelp
    {
        public static readonly Dictionary<Lang, HelpSection[]> Texts = new Dictionary<Lang, HelpSection[]>
        {
            { Lang.Russian, new[] {
                new HelpSection("Что здесь",
                    "Ваши принятые контракты одним списком: название и награда деньгами. Клик по строке "
                    + "разворачивает весь текст - заказчика, описание, задачи с отметками, награды и срок; повторный "
                    + "клик сворачивает. Вкладка только показывает: принять или отменить контракт можно, как и "
                    + "раньше, в Центре управления."
                    + " Если платят и за отдельные задачи, цена стоит у каждой, а внизу две суммы: за контракт и за все задачи."),
                new HelpSection("Поиск и архив",
                    "Поиск смотрит в названии, заказчике, описании и задачах. Если слов несколько, должны найтись "
                    + "все. «Показать архив» добавляет под активными выполненные, проваленные, отменённые и "
                    + "просроченные контракты, свежие первыми."),
                new HelpSection("Избранное и контракты планеты",
                    "Звёздочка в начале строки отмечает контракт: отмеченные стоят первыми. Отметка хранится в "
                    + "сохранении игры. Значок листа у планеты на вкладке «Окна запуска» открывает здесь только "
                    + "контракты этой планеты и её спутников; все остальные возвращает кнопка «Все контракты»."),
                new HelpSection("Язык и режим игры",
                    "Тексты контрактов пишет сама игра на своём языке: переключатель языка окна их не меняет. "
                    + "Контракты есть только в карьере."),
            } },
            { Lang.English, new[] {
                new HelpSection("What this tab does",
                    "Your accepted contracts in one list: the title and the funds reward. A click on a row unfolds "
                    + "the whole text - the client, the briefing, the objectives with their marks, the rewards and "
                    + "the deadline; another click folds it. The tab only shows contracts: accept or cancel them in "
                    + "Mission Control, as before."
                    + " If single objectives are paid too, each shows its price, and below are two sums: for the contract and for all objectives."),
                new HelpSection("Search and archive",
                    "The search looks into the title, the client, the text and the objectives. With several words, "
                    + "all of them must be found. \"Show archive\" adds completed, failed, cancelled and expired "
                    + "contracts below the active ones, newest first."),
                new HelpSection("Favorites and planet contracts",
                    "The star at the start of a row marks a contract: marked ones come first. The mark is kept in your "
                    + "save. The sheet icon next to a planet on the \"Window Finder\" tab shows only the contracts of that "
                    + "planet and its moons here; the \"All contracts\" button brings the rest back."),
                new HelpSection("Language and game mode",
                    "Contract texts are written by the game in its own language: the language switch of this window "
                    + "does not change them. Contracts exist only in career mode."),
            } },
            { Lang.Polish, new[] {
                new HelpSection("Co tu jest",
                    "Przyjęte kontrakty na jednej liście: nazwa i nagroda w funduszach. Kliknięcie wiersza rozwija "
                    + "cały tekst - zleceniodawcę, opis, zadania z oznaczeniami, nagrody i termin; kolejne kliknięcie "
                    + "zwija. Zakładka tylko pokazuje: kontrakt przyjmuje się i anuluje, jak dotąd, w Centrum "
                    + "kontroli."
                    + " Jeśli płacą też za poszczególne zadania, cena stoi przy każdym, a na dole są dwie sumy: za kontrakt i za wszystkie zadania."),
                new HelpSection("Szukanie i archiwum",
                    "Szukanie obejmuje nazwę, zleceniodawcę, opis i zadania. Przy kilku słowach muszą znaleźć się "
                    + "wszystkie. „Pokaż archiwum” dodaje pod aktywnymi kontrakty wykonane, nieudane, anulowane i "
                    + "przeterminowane, najnowsze najpierw."),
                new HelpSection("Ulubione i kontrakty planety",
                    "Gwiazdka na początku wiersza oznacza kontrakt: oznaczone stoją na górze. Oznaczenie zostaje w "
                    + "zapisie gry. Ikona kartki przy planecie na karcie „Okna startowe” pokazuje tu tylko kontrakty tej "
                    + "planety i jej księżyców; resztę przywraca przycisk „Wszystkie kontrakty”."),
                new HelpSection("Język i tryb gry",
                    "Teksty kontraktów pisze sama gra w swoim języku: przełącznik języka okna ich nie zmienia. "
                    + "Kontrakty są tylko w trybie kariery."),
            } },
            { Lang.German, new[] {
                new HelpSection("Was hier ist",
                    "Deine angenommenen Verträge in einer Liste: Titel und Geldprämie. Ein Klick auf eine Zeile "
                    + "klappt den ganzen Text auf - Auftraggeber, Beschreibung, Ziele mit Markierungen, Prämien und "
                    + "Frist; ein weiterer Klick klappt ihn zu. Der Reiter zeigt nur an: Annehmen und Abbrechen wie "
                    + "bisher in der Missionskontrolle."
                    + " Werden auch einzelne Ziele bezahlt, steht der Preis bei jedem, und unten stehen zwei Summen: für den Vertrag und für alle Ziele."),
                new HelpSection("Suche und Archiv",
                    "Die Suche prüft Titel, Auftraggeber, Text und Ziele. Bei mehreren Wörtern müssen alle "
                    + "vorkommen. \"Archiv zeigen\" fügt unter den aktiven die erfüllten, gescheiterten, "
                    + "abgebrochenen und abgelaufenen Verträge an, die neuesten zuerst."),
                new HelpSection("Favoriten und Verträge eines Planeten",
                    "Der Stern am Anfang einer Zeile markiert einen Vertrag: Markierte stehen oben. Die Markierung "
                    + "bleibt im Spielstand. Das Blattsymbol neben einem Planeten im Reiter \"Startfenster\" zeigt hier "
                    + "nur die Verträge dieses Planeten und seiner Monde; \"Alle Verträge\" holt die übrigen zurück."),
                new HelpSection("Sprache und Spielmodus",
                    "Die Vertragstexte schreibt das Spiel in seiner Sprache: die Sprachwahl dieses Fensters ändert "
                    + "sie nicht. Verträge gibt es nur im Karrieremodus."),
            } },
            { Lang.French, new[] {
                new HelpSection("Contenu",
                    "Vos contrats acceptés en une seule liste : le titre et la prime en fonds. Un clic sur une ligne "
                    + "déplie tout le texte - client, description, objectifs et leur état, primes et échéance ; un "
                    + "autre clic le replie. L'onglet ne fait qu'afficher : on accepte et on annule les contrats au "
                    + "centre de contrôle, comme avant."
                    + " Si des objectifs sont payés séparément, chacun affiche son prix, avec en bas deux sommes : pour le contrat et pour tous les objectifs."),
                new HelpSection("Recherche et archives",
                    "La recherche porte sur le titre, le client, le texte et les objectifs. Avec plusieurs mots, "
                    + "tous doivent être trouvés. « Afficher les archives » ajoute sous les contrats actifs ceux "
                    + "réussis, échoués, annulés et expirés, les plus récents d'abord."),
                new HelpSection("Favoris et contrats d'une planète",
                    "L'étoile en début de ligne marque un contrat : les contrats marqués passent en tête. La marque est "
                    + "gardée dans la sauvegarde. L'icône de feuille à côté d'une planète dans l'onglet « Fenêtres de tir » "
                    + "n'affiche ici que les contrats de cette planète et de ses lunes ; « Tous les contrats » rend les autres."),
                new HelpSection("Langue et mode de jeu",
                    "Le jeu écrit les textes des contrats dans sa propre langue : le choix de langue de cette "
                    + "fenêtre ne les change pas. Les contrats n'existent qu'en mode carrière."),
            } },
            { Lang.Spanish, new[] {
                new HelpSection("Qué hay aquí",
                    "Tus contratos aceptados en una sola lista: el título y la recompensa en fondos. Un clic en una "
                    + "fila despliega todo el texto: cliente, descripción, objetivos con su estado, recompensas y "
                    + "plazo; otro clic lo pliega. La pestaña solo muestra: los contratos se aceptan y cancelan en "
                    + "el Control de misión, como antes."
                    + " Si también se pagan objetivos sueltos, cada uno muestra su precio y abajo hay dos sumas: por el contrato y por todos los objetivos."),
                new HelpSection("Búsqueda y archivo",
                    "La búsqueda mira el título, el cliente, el texto y los objetivos. Con varias palabras deben "
                    + "aparecer todas. «Ver archivo» añade bajo los activos los contratos cumplidos, fallidos, "
                    + "cancelados y vencidos, los más recientes primero."),
                new HelpSection("Favoritos y contratos de un planeta",
                    "La estrella al inicio de una fila marca un contrato: los marcados van primero. La marca se guarda en "
                    + "la partida. El icono de hoja junto a un planeta en la pestaña «Ventanas» muestra aquí solo los "
                    + "contratos de ese planeta y sus lunas; el botón «Todos los contratos» devuelve los demás."),
                new HelpSection("Idioma y modo de juego",
                    "El juego escribe los textos de los contratos en su propio idioma: el selector de idioma de "
                    + "esta ventana no los cambia. Los contratos solo existen en el modo carrera."),
            } },
            { Lang.Italian, new[] {
                new HelpSection("Cosa c'è",
                    "I contratti accettati in un unico elenco: titolo e ricompensa in fondi. Un clic su una riga "
                    + "apre tutto il testo: committente, descrizione, obiettivi con il loro stato, ricompense e "
                    + "scadenza; un altro clic lo chiude. La scheda mostra soltanto: i contratti si accettano e si "
                    + "annullano al Controllo missione, come prima."
                    + " Se sono pagati anche i singoli obiettivi, ognuno mostra il suo prezzo e in basso ci sono due somme: per il contratto e per tutti gli obiettivi."),
                new HelpSection("Ricerca e archivio",
                    "La ricerca guarda titolo, committente, testo e obiettivi. Con più parole devono esserci tutte. "
                    + "\"Mostra archivio\" aggiunge sotto quelli attivi i contratti completati, falliti, annullati e "
                    + "scaduti, i più recenti per primi."),
                new HelpSection("Preferiti e contratti di un pianeta",
                    "La stella all'inizio di una riga segna un contratto: quelli segnati stanno in cima. Il segno resta "
                    + "nel salvataggio. L'icona del foglio accanto a un pianeta nella scheda «Finestre» mostra qui solo i "
                    + "contratti di quel pianeta e delle sue lune; il pulsante «Tutti i contratti» riporta gli altri."),
                new HelpSection("Lingua e modalità di gioco",
                    "I testi dei contratti li scrive il gioco nella sua lingua: la scelta della lingua di questa "
                    + "finestra non li cambia. I contratti esistono solo in modalità carriera."),
            } },
            { Lang.Portuguese, new[] {
                new HelpSection("O que há aqui",
                    "Os contratos aceitos em uma única lista: título e recompensa em fundos. Um clique na linha abre "
                    + "o texto inteiro: cliente, descrição, objetivos com o estado de cada um, recompensas e prazo; "
                    + "outro clique fecha. A aba apenas mostra: os contratos são aceitos e cancelados no Controle de "
                    + "Missão, como antes."
                    + " Se objetivos avulsos também são pagos, cada um mostra seu preço e embaixo há duas somas: pelo contrato e por todos os objetivos."),
                new HelpSection("Busca e arquivo",
                    "A busca olha o título, o cliente, o texto e os objetivos. Com várias palavras, todas precisam "
                    + "ser encontradas. \"Mostrar arquivo\" acrescenta abaixo dos ativos os contratos cumpridos, "
                    + "falhos, cancelados e expirados, os mais recentes primeiro."),
                new HelpSection("Favoritos e contratos de um planeta",
                    "A estrela no início da linha marca um contrato: os marcados vêm primeiro. A marca fica no jogo "
                    + "salvo. O ícone de folha ao lado de um planeta na aba \"Janelas\" mostra aqui só os contratos desse "
                    + "planeta e das luas dele; o botão \"Todos os contratos\" traz os outros de volta."),
                new HelpSection("Idioma e modo de jogo",
                    "Os textos dos contratos são escritos pelo jogo no idioma dele: a escolha de idioma desta janela "
                    + "não os altera. Contratos só existem no modo carreira."),
            } },
            { Lang.Japanese, new[] {
                new HelpSection("このタブについて",
                    "受注した契約を一覧にします。表示は名称と報酬の資金です。行をクリックすると、依頼主、説明、"
                    + "目標とその状態、報酬、期限まで全文が開き、もう一度クリックすると閉じます。このタブは表示だけで、"
                    + "契約の受注と取消はこれまで通りミッションコントロールで行います。"
                    + "目標ごとの報酬がある場合は各目標に金額が付き、下に契約分と目標分の二つの合計が出ます。"),
                new HelpSection("検索とアーカイブ",
                    "検索は名称、依頼主、本文、目標が対象です。複数の語を入れると、すべてを含む契約が残ります。"
                    + "「アーカイブも表示」を入れると、進行中の下に達成、失敗、取消、期限切れの契約が新しい順に出ます。"),
                new HelpSection("お気に入りと惑星の契約",
                    "行の先頭の星で契約に印を付けると、その契約は一覧の上に来ます。印はセーブデータに残ります。"
                    + "「打ち上げ窓」タブで惑星の横にある紙のアイコンを押すと、ここにはその惑星と衛星の契約だけが"
                    + "表示されます。「すべての契約」ボタンで元に戻ります。"),
                new HelpSection("言語とゲームモード",
                    "契約の文章はゲーム本体がゲームの言語で作ります。このウィンドウの言語切替では変わりません。"
                    + "契約があるのはキャリアモードだけです。"),
            } },
            { Lang.Chinese, new[] {
                new HelpSection("这里有什么",
                    "已接受的合同列表：名称和资金奖励。点击一行展开全文：委托方、说明、带状态的目标、奖励和期限；"
                    + "再次点击收起。此页只用于查看，接受和取消合同仍在任务控制中心进行。"
                    + "如果单个目标另有报酬，每个目标后会标出金额，下方分别列出合同和全部目标的两个合计。"),
                new HelpSection("搜索与存档合同",
                    "搜索范围是名称、委托方、正文和目标。输入多个词时，需全部匹配。勾选“显示存档合同”后，"
                    + "进行中的合同下方会列出已完成、已失败、已取消和已过期的合同，最新的在前。"),
                new HelpSection("收藏与行星合同",
                    "点击行首的星标即可收藏合同，收藏的合同排在最前。标记保存在游戏存档中。在“发射窗口”页点击行星旁的"
                    + "纸张图标，这里就只显示该行星及其卫星的合同；按“全部合同”按钮可恢复。"),
                new HelpSection("语言与游戏模式",
                    "合同文字由游戏按游戏语言生成，本窗口的语言切换不会改变它们。只有生涯模式才有合同。"),
            } },
        };
    }
}
