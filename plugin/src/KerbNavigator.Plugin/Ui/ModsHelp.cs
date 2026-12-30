using System.Collections.Generic;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Справка «Kerb Моды» (2026-12-30, просьба автора). Разделы идут в одном порядке на всех языках: сама вкладка,
    /// Kerb.Igni, Kerb.Relic. Разделы мода показываются, только когда его окно есть на вкладке (<see cref="ModsTab"/>).
    /// </summary>
    internal static class ModsHelp
    {
        public const int Igni = 1;
        public const int Relic = 2;

        public static readonly Dictionary<Lang, HelpSection[]> Texts = new Dictionary<Lang, HelpSection[]>
        {
            { Lang.English, Of(
                "Kerb Mods", "The windows of the author's other mods whose toolbar buttons you have removed. To bring a button back: the gear in the header, “General”.",
                "The eruption forecast of the volcano on Igni and what else the mod reports about your flight. The planet's story and survival tips are in “Atlas”. The sliders for the planet's looks appear when debugging is on (the gear, “Debugging”).",
                "The whole Kerb.Relic window, as its own button would open it. It has its own “?” with help, problem reports and rating. What you discover also appears in “Atlas”.") },
            { Lang.Russian, Of(
                "Kerb Моды", "Окна других модов автора, чьи кнопки вы убрали с панели игры. Вернуть кнопку: шестерёнка в заголовке, «Общие».",
                "Прогноз извержений вулкана на Игни и другие сведения мода о вашем полёте. История планеты и советы по выживанию - в «Атласе». Ползунки вида планеты появляются при включённой отладке (шестерёнка, «Отладка»).",
                "Всё окно Kerb.Relic, как по его собственной кнопке. У него своя «?»: справка, сообщение о проблеме и оценка. То, что вы откроете, появляется и в «Атласе».") },
            { Lang.Polish, Of(
                "Kerb Mody", "Okna innych modów autora, których przyciski usunięto z paska gry. Aby przywrócić przycisk: koło zębate w nagłówku, „Ogólne”.",
                "Prognoza erupcji wulkanu na Igni i inne informacje moda o twoim locie. Historia planety i porady dotyczące przetrwania są w zakładce „Atlas”. Suwaki wyglądu planety pojawiają się przy włączonym debugowaniu (koło zębate, „Debugowanie”).",
                "Całe okno Kerb.Relic, takie jak z jego własnego przycisku. Ma własne „?”: pomoc, zgłaszanie problemów i ocenę. To, co odkryjesz, pojawia się też w zakładce „Atlas”.") },
            { Lang.German, Of(
                "Kerb Mods", "Die Fenster anderer Mods des Autors, deren Knöpfe du aus der Spielleiste entfernt hast. Einen Knopf zurückholen: Zahnrad in der Titelzeile, „Allgemein“.",
                "Die Ausbruchsvorhersage für den Vulkan auf Igni und was der Mod sonst über deinen Flug meldet. Die Geschichte des Planeten und Überlebenstipps stehen im „Atlas“. Die Regler für das Aussehen des Planeten erscheinen bei aktiviertem Debugging (Zahnrad, „Debugging“).",
                "Das ganze Fenster von Kerb.Relic, wie über seinen eigenen Knopf. Es hat ein eigenes „?“ mit Hilfe, Problemmeldung und Bewertung. Was du entdeckst, erscheint auch im „Atlas“.") },
            { Lang.French, Of(
                "Kerb Mods", "Les fenêtres des autres mods de l'auteur dont vous avez retiré le bouton de la barre du jeu. Pour rétablir un bouton : l'engrenage dans l'en-tête, « Général ».",
                "La prévision des éruptions du volcan d'Igni et les autres informations du mod sur votre vol. L'histoire de la planète et les conseils de survie sont dans « Atlas ». Les curseurs de l'apparence de la planète apparaissent quand le débogage est activé (engrenage, « Débogage »).",
                "La fenêtre complète de Kerb.Relic, comme avec son propre bouton. Elle a son propre « ? » : aide, signalement de problème et note. Ce que vous découvrez apparaît aussi dans « Atlas ».") },
            { Lang.Spanish, Of(
                "Kerb Mods", "Las ventanas de otros mods del autor cuyos botones has quitado de la barra del juego. Para recuperar un botón: el engranaje del encabezado, «General».",
                "El pronóstico de erupciones del volcán de Igni y lo demás que el mod cuenta sobre tu vuelo. La historia del planeta y los consejos de supervivencia están en «Atlas». Los controles del aspecto del planeta aparecen con la depuración activada (engranaje, «Depuración»).",
                "La ventana completa de Kerb.Relic, igual que con su propio botón. Tiene su propio «?»: ayuda, aviso de problemas y valoración. Lo que descubras aparece también en «Atlas».") },
            { Lang.Italian, Of(
                "Kerb Mods", "Le finestre di altri mod dell'autore di cui hai tolto il pulsante dalla barra del gioco. Per ripristinare un pulsante: l'ingranaggio nell'intestazione, «Generali».",
                "La previsione delle eruzioni del vulcano su Igni e le altre informazioni del mod sul tuo volo. La storia del pianeta e i consigli di sopravvivenza sono in «Atlante». I cursori dell'aspetto del pianeta compaiono con il debug attivo (ingranaggio, «Debug»).",
                "L'intera finestra di Kerb.Relic, come dal suo pulsante. Ha il suo «?»: guida, segnalazione di problemi e voto. Ciò che scopri compare anche in «Atlante».") },
            { Lang.Portuguese, Of(
                "Kerb Mods", "As janelas de outros mods do autor cujos botões você removeu da barra do jogo. Para trazer um botão de volta: a engrenagem no cabeçalho, “Geral”.",
                "A previsão de erupções do vulcão em Igni e o que mais o mod informa sobre o seu voo. A história do planeta e as dicas de sobrevivência estão em “Atlas”. Os controles da aparência do planeta aparecem com a depuração ativada (engrenagem, “Depuração”).",
                "A janela inteira do Kerb.Relic, como pelo próprio botão dele. Ela tem o seu próprio “?”: ajuda, relato de problemas e avaliação. O que você descobrir também aparece em “Atlas”.") },
            { Lang.Japanese, Of(
                "Kerb MOD", "ツールバーのボタンを外した、同じ作者のほかの MOD のウィンドウです。ボタンを戻すには、タイトル部分の歯車の「一般」を開きます。",
                "Igni の火山の噴火予報と、この飛行について MOD が伝えるその他の情報です。惑星の物語と生き延びるためのヒントは「アトラス」にあります。惑星の見た目のスライダーは、デバッグを有効にすると現れます（歯車の「デバッグ」）。",
                "Kerb.Relic のウィンドウ全体で、MOD 自身のボタンで開くものと同じです。中に独自の「?」があり、ヘルプ、不具合の報告、評価ができます。発見した内容は「アトラス」にも表示されます。") },
            { Lang.Chinese, Of(
                "Kerb 模组", "这里是作者其他模组的窗口，即您已从游戏工具栏移除按钮的那些模组。要恢复按钮：点标题栏的齿轮，打开“常规”。",
                "Igni 火山的喷发预报，以及模组提供的与本次飞行有关的其他信息。行星的故事和生存建议在“图集”中。开启调试后会出现调整行星外观的滑块（齿轮，“调试”）。",
                "完整的 Kerb.Relic 窗口，与用它自己的按钮打开时相同。窗口内有它自己的“?”：帮助、问题反馈和评分。您发现的内容也会出现在“图集”中。") },
        };

        private static HelpSection[] Of(string tab, string about, string igni, string relic)
        {
            return new[]
            {
                new HelpSection(tab, about),
                new HelpSection("Kerb.Igni", igni),
                new HelpSection("Kerb.Relic", relic),
            };
        }
    }
}
