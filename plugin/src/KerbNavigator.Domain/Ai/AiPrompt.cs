using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using KerbNavigator.Domain.Atlas;

namespace KerbNavigator.Domain.Ai
{
    /// <summary>Где корабль.</summary>
    public enum AiSituation
    {
        Editor,
        Prelaunch,
        Landed,
        Splashed,
        Flying,
        Suborbital,
        Orbiting,
        Escaping,
        Other,
    }

    /// <summary>Ступень корабля, как её посчитала игра.</summary>
    public sealed class AiStage
    {
        public int Number;
        public double DvVacuum;
        public double DvSeaLevel;
        public double ThrustVacuum;
        public double ThrustSeaLevel;
        public double StartMass;
    }

    public sealed class AiShip
    {
        public AiSituation Situation;
        public string Body;
        /// <summary>Высоты орбиты в метрах; только у корабля в космосе.</summary>
        public double? Apoapsis;
        public double? Periapsis;
        public double Mass;
        public int Crew;
        /// <summary>Пусто - игра свой расчёт Δv ещё не закончила.</summary>
        public readonly List<AiStage> Stages = new List<AiStage>();
        public int Parachutes;
        public int LegsAndGear;
        public int SolarPanels;
        public int Antennas;
        public double ElectricCharge;
    }

    public sealed class AiStep
    {
        /// <summary>Название манёвра уже на языке окна.</summary>
        public string Maneuver;
        public string Body;
        public double Dv;
        public double DvMax;
    }

    public sealed class AiRoute
    {
        public string From;
        public string To;
        public bool FromSurface;
        public bool ToSurface;
        public readonly List<AiStep> Steps = new List<AiStep>();
        public double TotalMin;
        public double TotalMax;
        public double? ReturnTripMin;
        public double? ReturnTripMax;
        public bool Aerobraking;
    }

    public sealed class AiWindow
    {
        public string From;
        public string To;
        /// <summary>Готовые строки длительности по календарю игры.</summary>
        public string Wait;
        public string FlightTime;
        public double DepartureDv;
        public double ArrivalDv;
    }

    /// <summary>Тело, названное в вопросе.</summary>
    public sealed class AiBody
    {
        public string Name;
        /// <summary>Строки «название: значение» о теле, на языке окна.</summary>
        public readonly List<string> Facts = new List<string>();
    }

    public sealed class AiContext
    {
        public string Question;
        /// <summary>Язык окна: на нём весь текст, и ответ просят на нём же.</summary>
        public AtlasLang Language;
        /// <summary>Ответ покажет само окно: разметка в нём видна значками.</summary>
        public bool PlainAnswer;
        public AiShip Ship;
        public readonly List<AiBody> Bodies = new List<AiBody>();
        public readonly List<AiRoute> Routes = new List<AiRoute>();
        public readonly List<AiWindow> Windows = new List<AiWindow>();
    }

    /// <summary>
    /// Текст, который игрок вставляет в свой ИИ-чат (2026-12-10, просьба автора). Мод сам ни с каким ИИ не связывается:
    /// ни ключа, ни сервера, ни сети. Числа кладутся сюда, чтобы модель их не выдумывала. Весь текст - на языке окна:
    /// сначала подписи были английскими, но автор по «Показать текст» увидел чужой язык (2026-12-10).
    /// Имени корабля в тексте нет: для ответа оно не нужно, а игрок мог назвать корабль чем угодно.
    /// </summary>
    public static class AiPrompt
    {
        public static string Build(AiContext c)
        {
            var text = new StringBuilder();
            AtlasLang lang = c.Language;
            Line(text, T(lang, "game"));
            Line(text, T(lang, "answer"));
            Line(text, T(lang, "numbers"));
            if (c.PlainAnswer)
            {
                Line(text, T(lang, "plain"));
            }
            Line(text, "");
            string question = (c.Question ?? "").Trim();
            Line(text, T(lang, "question", question.Length > 0 ? question : T(lang, "noQuestion")));

            if (c.Ship != null)
            {
                Ship(text, lang, c.Ship);
            }
            foreach (AiBody body in c.Bodies)
            {
                if (body.Facts.Count == 0)
                {
                    continue;
                }
                Line(text, "");
                Line(text, T(lang, "body", body.Name));
                foreach (string fact in body.Facts)
                {
                    Line(text, "- " + fact);
                }
            }
            foreach (AiRoute route in c.Routes)
            {
                Route(text, lang, route);
            }
            foreach (AiWindow window in c.Windows)
            {
                Line(text, "");
                Line(text, T(lang, "window", window.From, window.To));
                Line(text, "- " + T(lang, "departs", window.Wait, window.FlightTime));
                Line(text, "- " + T(lang, "burns", Number(window.DepartureDv), Number(window.ArrivalDv)));
            }
            return text.ToString();
        }

        /// <summary>
        /// В буфере обмена всё ещё скопированный модом текст. Только тогда его стирают при закрытии панели
        /// (2026-12-10): то, что игрок скопировал после, чужое. Переводы строк система может вернуть свои.
        /// </summary>
        public static bool IsOwnCopy(string clipboard, string copied)
        {
            return !string.IsNullOrEmpty(copied) && clipboard != null
                   && clipboard.Replace("\r", "") == copied.Replace("\r", "");
        }

        private static void Ship(StringBuilder text, AtlasLang lang, AiShip ship)
        {
            Line(text, "");
            Line(text, T(lang, "ship"));
            string where = T(lang, ship.Situation.ToString());
            Line(text, "- " + where + (string.IsNullOrEmpty(ship.Body) ? "" : " (" + ship.Body + ")"));
            if (ship.Apoapsis.HasValue && ship.Periapsis.HasValue)
            {
                Line(text, "- " + T(lang, "orbit", Number(ship.Apoapsis.Value / 1000.0, "0.0"),
                    Number(ship.Periapsis.Value / 1000.0, "0.0")));
            }
            Line(text, "- " + T(lang, "mass", Number(ship.Mass, "0.00"), Number(ship.Crew)));
            if (ship.Stages.Count == 0)
            {
                Line(text, "- " + T(lang, "noDv"));
            }
            else
            {
                double total = 0.0;
                Line(text, "- " + T(lang, "stages"));
                foreach (AiStage stage in ship.Stages)
                {
                    total += stage.DvVacuum;
                    Line(text, "  - " + T(lang, "stage", Number(stage.Number), Number(stage.DvVacuum),
                        Number(stage.DvSeaLevel), Number(stage.ThrustVacuum), Number(stage.ThrustSeaLevel),
                        Number(stage.StartMass, "0.00")));
                }
                Line(text, "- " + T(lang, "totalDv", Number(total)));
            }
            Line(text, "- " + T(lang, "parts", Number(ship.Parachutes), Number(ship.LegsAndGear),
                Number(ship.SolarPanels), Number(ship.Antennas), Number(ship.ElectricCharge)));
        }

        private static void Route(StringBuilder text, AtlasLang lang, AiRoute route)
        {
            Line(text, "");
            Line(text, T(lang, "route", Place(lang, route.From, route.FromSurface),
                Place(lang, route.To, route.ToSurface), T(lang, route.Aerobraking ? "aero" : "noAero")));
            foreach (AiStep step in route.Steps)
            {
                Line(text, "- " + step.Maneuver + " (" + step.Body + "): " + Range(lang, step.Dv, step.DvMax));
            }
            Line(text, "- " + T(lang, "oneWay", Range(lang, route.TotalMin, route.TotalMax)));
            if (route.ReturnTripMin.HasValue && route.ReturnTripMax.HasValue)
            {
                Line(text, "- " + T(lang, "andBack", Range(lang, route.ReturnTripMin.Value, route.ReturnTripMax.Value)));
            }
        }

        /// <summary>Название тела не склоняется: «Муна (поверхность)».</summary>
        private static string Place(AtlasLang lang, string body, bool surface)
        {
            return body + " (" + T(lang, surface ? "surface" : "lowOrbit") + ")";
        }

        private static string Range(AtlasLang lang, double min, double max)
        {
            string low = Number(min);
            string high = Number(max);
            return T(lang, "ms", low == high ? low : low + " - " + high);
        }

        private static string Number(double value, string format = "0")
        {
            return value.ToString(format, CultureInfo.InvariantCulture);
        }

        private static void Line(StringBuilder text, string line)
        {
            text.Append(line).Append('\n');
        }

        /// <summary>Ключи текста - для проверки, что у каждого есть все десять языков с одними и теми же подстановками.</summary>
        public static IReadOnlyDictionary<string, string[]> Texts
        {
            get { return Table; }
        }

        private static string T(AtlasLang lang, string key, params object[] args)
        {
            string template = Table[key][(int)lang];
            return args.Length == 0 ? template : string.Format(CultureInfo.InvariantCulture, template, args);
        }

        // Порядок в ряду - как в AtlasLang: en, ru, pl, de, fr, es, it, pt, ja, zh.
        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            { "game", Row("Game: Kerbal Space Program 1.12.5.", "Игра: Kerbal Space Program 1.12.5.", "Gra: Kerbal Space Program 1.12.5.", "Spiel: Kerbal Space Program 1.12.5.", "Jeu : Kerbal Space Program 1.12.5.", "Juego: Kerbal Space Program 1.12.5.", "Gioco: Kerbal Space Program 1.12.5.", "Jogo: Kerbal Space Program 1.12.5.", "ゲーム: Kerbal Space Program 1.12.5", "游戏：Kerbal Space Program 1.12.5。") },
            { "answer", Row("Answer in English.", "Отвечай по-русски.", "Odpowiadaj po polsku.", "Antworte auf Deutsch.", "Réponds en français.", "Responde en español.", "Rispondi in italiano.", "Responda em português.", "日本語で答えてください。", "请用中文回答。") },
            { "numbers", Row(
                "Use the numbers below, they come from my game. If a number you need is missing, say so instead of guessing.",
                "Опирайся на числа ниже, они из моей игры. Если нужного числа нет, так и скажи, а не угадывай.",
                "Korzystaj z liczb poniżej, pochodzą z mojej gry. Jeśli brakuje potrzebnej liczby, powiedz to zamiast zgadywać.",
                "Nutze die Zahlen unten, sie stammen aus meinem Spiel. Fehlt eine benötigte Zahl, sag das, statt zu raten.",
                "Utilise les chiffres ci-dessous, ils viennent de ma partie. S'il en manque un, dis-le au lieu de deviner.",
                "Usa los números de abajo, son de mi partida. Si falta un número necesario, dilo en vez de adivinar.",
                "Usa i numeri qui sotto, vengono dalla mia partita. Se manca un numero necessario, dillo invece di tirare a indovinare.",
                "Use os números abaixo, são do meu jogo. Se faltar um número necessário, diga isso em vez de adivinhar.",
                "以下の数値は私のゲームのものです。必要な数値がない場合は、推測せずにそう言ってください。",
                "请使用下面来自我游戏的数值。如果缺少需要的数值，请直接说明，不要猜测。") },
            { "plain", Row("Answer briefly, in plain text without markdown.", "Отвечай коротко, простым текстом без разметки.", "Odpowiadaj krótko, zwykłym tekstem bez formatowania.", "Antworte kurz, als reinen Text ohne Formatierung.", "Réponds brièvement, en texte simple sans mise en forme.", "Responde brevemente, en texto plano sin formato.", "Rispondi in breve, in testo semplice senza formattazione.", "Responda brevemente, em texto simples sem formatação.", "装飾なしのプレーンテキストで簡潔に答えてください。", "请用不带格式的纯文本简短回答。") },
            { "question", Row("Question: {0}", "Вопрос: {0}", "Pytanie: {0}", "Frage: {0}", "Question : {0}", "Pregunta: {0}", "Domanda: {0}", "Pergunta: {0}", "質問: {0}", "问题：{0}") },
            { "noQuestion", Row("(write your question here)", "(напишите здесь свой вопрос)", "(wpisz tutaj pytanie)", "(hier deine Frage eingeben)", "(écrivez votre question ici)", "(escribe aquí tu pregunta)", "(scrivi qui la domanda)", "(escreva aqui sua pergunta)", "(ここに質問を書いてください)", "（在此写下问题）") },
            { "ship", Row("Ship:", "Корабль:", "Statek:", "Raumschiff:", "Vaisseau :", "Nave:", "Veicolo:", "Nave:", "機体:", "飞船：") },
            { "Editor", Row("being built in the editor, not launched", "строится в ангаре, не запущен", "budowany w hangarze, niewystrzelony", "im Editor, noch nicht gestartet", "en construction au hangar, pas lancé", "en construcción en el hangar, sin lanzar", "in costruzione nell'hangar, non lanciato", "em construção no hangar, não lançada", "組立中、未打ち上げ", "在车间组装中，尚未发射") },
            { "Prelaunch", Row("on the launch pad or runway", "на стартовом столе или полосе", "na stanowisku startowym lub pasie", "auf der Startrampe oder Startbahn", "sur le pas de tir ou la piste", "en la plataforma o la pista", "sulla rampa o sulla pista", "na plataforma ou na pista", "発射台または滑走路上", "在发射台或跑道上") },
            { "Landed", Row("landed", "на поверхности", "na powierzchni", "gelandet", "posé", "en la superficie", "atterrato", "pousada", "着陸中", "已着陆") },
            { "Splashed", Row("splashed down", "на воде", "na wodzie", "gewassert", "amerri", "amerizada", "ammarato", "na água", "着水中", "在水面上") },
            { "Flying", Row("flying in the atmosphere", "в полёте в атмосфере", "w locie w atmosferze", "im Flug in der Atmosphäre", "en vol dans l'atmosphère", "volando en la atmósfera", "in volo nell'atmosfera", "voando na atmosfera", "大気圏内を飛行中", "在大气层中飞行") },
            { "Suborbital", Row("on a suborbital trajectory", "на суборбитальной траектории", "na trajektorii suborbitalnej", "auf suborbitaler Bahn", "sur une trajectoire suborbitale", "en trayectoria suborbital", "su traiettoria suborbitale", "em trajetória suborbital", "弾道飛行中", "在亚轨道上") },
            { "Orbiting", Row("in orbit", "на орбите", "na orbicie", "im Orbit", "en orbite", "en órbita", "in orbita", "em órbita", "周回軌道上", "在轨道上") },
            { "Escaping", Row("leaving the sphere of influence", "уходит из сферы влияния", "opuszcza strefę wpływów", "verlässt die Einflusssphäre", "quitte la sphère d'influence", "saliendo de la esfera de influencia", "in uscita dalla sfera d'influenza", "saindo da esfera de influência", "影響圏を離脱中", "正在离开引力范围") },
            { "Other", Row("situation unknown", "положение неизвестно", "położenie nieznane", "Lage unbekannt", "situation inconnue", "situación desconocida", "situazione sconosciuta", "situação desconhecida", "状況不明", "状态未知") },
            { "orbit", Row("orbit: apoapsis {0} km, periapsis {1} km", "орбита: апоцентр {0} км, перицентр {1} км", "orbita: apocentrum {0} km, perycentrum {1} km", "Orbit: Apoapsis {0} km, Periapsis {1} km", "orbite : apoapse {0} km, périapse {1} km", "órbita: apoapsis {0} km, periapsis {1} km", "orbita: apoasse {0} km, periasse {1} km", "órbita: apoapse {0} km, periapse {1} km", "軌道: 遠点 {0} km、近点 {1} km", "轨道：远点 {0} km，近点 {1} km") },
            { "mass", Row("mass {0} t, crew {1}", "масса {0} т, экипаж {1}", "masa {0} t, załoga {1}", "Masse {0} t, Besatzung {1}", "masse {0} t, équipage {1}", "masa {0} t, tripulación {1}", "massa {0} t, equipaggio {1}", "massa {0} t, tripulação {1}", "質量 {0} t、乗員 {1}", "质量 {0} t，乘员 {1}") },
            { "noDv", Row("delta-v: not available", "Δv: игра не посчитала", "delta-v: brak danych", "Delta-v: nicht verfügbar", "delta-v : indisponible", "delta-v: no disponible", "delta-v: non disponibile", "delta-v: indisponível", "Δv: データなし", "Δv：无数据") },
            { "stages", Row("stages, in firing order:", "ступени в порядке работы:", "stopnie w kolejności odpalania:", "Stufen in Zündreihenfolge:", "étages, dans l'ordre d'allumage :", "etapas, en orden de encendido:", "stadi, in ordine di accensione:", "estágios, em ordem de ignição:", "ステージ (点火順):", "分级（按点火顺序）：") },
            { "stage", Row(
                "stage {0}: delta-v {1} m/s vacuum, {2} m/s sea level; thrust {3} / {4} kN; start mass {5} t",
                "ступень {0}: Δv {1} м/с в вакууме, {2} м/с на уровне моря; тяга {3} / {4} кН; стартовая масса {5} т",
                "stopień {0}: delta-v {1} m/s w próżni, {2} m/s na poziomie morza; ciąg {3} / {4} kN; masa startowa {5} t",
                "Stufe {0}: Delta-v {1} m/s im Vakuum, {2} m/s auf Meereshöhe; Schub {3} / {4} kN; Startmasse {5} t",
                "étage {0} : delta-v {1} m/s dans le vide, {2} m/s au niveau de la mer ; poussée {3} / {4} kN ; masse initiale {5} t",
                "etapa {0}: delta-v {1} m/s en vacío, {2} m/s al nivel del mar; empuje {3} / {4} kN; masa inicial {5} t",
                "stadio {0}: delta-v {1} m/s nel vuoto, {2} m/s al livello del mare; spinta {3} / {4} kN; massa iniziale {5} t",
                "estágio {0}: delta-v {1} m/s no vácuo, {2} m/s ao nível do mar; empuxo {3} / {4} kN; massa inicial {5} t",
                "ステージ {0}: Δv 真空 {1} m/s、海面 {2} m/s、推力 {3} / {4} kN、開始質量 {5} t",
                "第 {0} 级：Δv 真空 {1} m/s，海平面 {2} m/s；推力 {3} / {4} kN；起始质量 {5} t") },
            { "totalDv", Row("total delta-v {0} m/s vacuum", "всего Δv {0} м/с в вакууме", "łączne delta-v {0} m/s w próżni", "Delta-v gesamt {0} m/s im Vakuum", "delta-v total {0} m/s dans le vide", "delta-v total {0} m/s en vacío", "delta-v totale {0} m/s nel vuoto", "delta-v total {0} m/s no vácuo", "合計 Δv 真空 {0} m/s", "总 Δv 真空 {0} m/s") },
            { "parts", Row(
                "parachutes {0}, landing legs and gear {1}, solar panels {2}, antennas {3}, electric charge {4}",
                "парашюты {0}, посадочные опоры и шасси {1}, солнечные панели {2}, антенны {3}, электрозаряд {4}",
                "spadochrony {0}, nogi i podwozie {1}, panele słoneczne {2}, anteny {3}, ładunek elektryczny {4}",
                "Fallschirme {0}, Landebeine und Fahrwerk {1}, Solarpaneele {2}, Antennen {3}, elektrische Ladung {4}",
                "parachutes {0}, pieds et trains d'atterrissage {1}, panneaux solaires {2}, antennes {3}, charge électrique {4}",
                "paracaídas {0}, patas y tren de aterrizaje {1}, paneles solares {2}, antenas {3}, carga eléctrica {4}",
                "paracadute {0}, gambe e carrelli {1}, pannelli solari {2}, antenne {3}, carica elettrica {4}",
                "paraquedas {0}, pernas e trens de pouso {1}, painéis solares {2}, antenas {3}, carga elétrica {4}",
                "パラシュート {0}、着陸脚と車輪 {1}、ソーラーパネル {2}、アンテナ {3}、電力 {4}",
                "降落伞 {0}，着陆腿和起落架 {1}，太阳能板 {2}，天线 {3}，电量 {4}") },
            { "body", Row("Body: {0}", "Тело: {0}", "Ciało: {0}", "Körper: {0}", "Corps : {0}", "Cuerpo: {0}", "Corpo: {0}", "Corpo: {0}", "天体: {0}", "天体：{0}") },
            { "route", Row(
                "Route {0} -> {1} (the mod's delta-v map, {2}):",
                "Маршрут {0} -> {1} (карта Δv из мода, {2}):",
                "Trasa {0} -> {1} (mapa delta-v z modu, {2}):",
                "Route {0} -> {1} (Delta-v-Karte der Mod, {2}):",
                "Trajet {0} -> {1} (carte delta-v du mod, {2}) :",
                "Ruta {0} -> {1} (mapa de delta-v del mod, {2}):",
                "Rotta {0} -> {1} (mappa delta-v della mod, {2}):",
                "Rota {0} -> {1} (mapa de delta-v do mod, {2}):",
                "ルート {0} -> {1} (MOD の Δv マップ、{2}):",
                "航线 {0} -> {1}（模组的 Δv 图，{2}）：") },
            { "aero", Row("with aerobraking", "с аэроторможением", "z hamowaniem aerodynamicznym", "mit Aerobremsung", "avec aérofreinage", "con aerofrenado", "con aerofrenata", "com aerofrenagem", "エアロブレーキあり", "含气动刹车") },
            { "noAero", Row("without aerobraking", "без аэроторможения", "bez hamowania aerodynamicznego", "ohne Aerobremsung", "sans aérofreinage", "sin aerofrenado", "senza aerofrenata", "sem aerofrenagem", "エアロブレーキなし", "不含气动刹车") },
            { "surface", Row("surface", "поверхность", "powierzchnia", "Oberfläche", "surface", "superficie", "superficie", "superfície", "地表", "地表") },
            { "lowOrbit", Row("low orbit", "низкая орбита", "niska orbita", "niedriger Orbit", "orbite basse", "órbita baja", "orbita bassa", "órbita baixa", "低軌道", "低轨道") },
            { "ms", Row("{0} m/s", "{0} м/с", "{0} m/s", "{0} m/s", "{0} m/s", "{0} m/s", "{0} m/s", "{0} m/s", "{0} m/s", "{0} m/s") },
            { "oneWay", Row("total one way: {0}", "всего в одну сторону: {0}", "razem w jedną stronę: {0}", "Summe Hinflug: {0}", "total aller : {0}", "total de ida: {0}", "totale andata: {0}", "total de ida: {0}", "片道の合計: {0}", "单程合计：{0}") },
            { "andBack", Row("total there and back: {0}", "всего туда и обратно: {0}", "razem tam i z powrotem: {0}", "Summe hin und zurück: {0}", "total aller-retour : {0}", "total de ida y vuelta: {0}", "totale andata e ritorno: {0}", "total de ida e volta: {0}", "往復の合計: {0}", "往返合计：{0}") },
            { "window", Row("Next launch window {0} -> {1}:", "Ближайшее пусковое окно {0} -> {1}:", "Najbliższe okno startowe {0} -> {1}:", "Nächstes Startfenster {0} -> {1}:", "Prochaine fenêtre de lancement {0} -> {1} :", "Próxima ventana de lanzamiento {0} -> {1}:", "Prossima finestra di lancio {0} -> {1}:", "Próxima janela de lançamento {0} -> {1}:", "次の打ち上げウィンドウ {0} -> {1}:", "下一个发射窗口 {0} -> {1}：") },
            { "departs", Row("departs in {0}, flight time {1}", "отлёт через {0}, время в пути {1}", "odlot za {0}, czas lotu {1}", "Abflug in {0}, Flugzeit {1}", "départ dans {0}, durée du vol {1}", "salida en {0}, tiempo de vuelo {1}", "partenza tra {0}, durata del volo {1}", "partida em {0}, tempo de voo {1}", "出発まで {0}、飛行時間 {1}", "{0} 后出发，飞行时间 {1}") },
            { "burns", Row("departure burn {0} m/s, arrival burn {1} m/s", "разгон при отлёте {0} м/с, торможение у цели {1} м/с", "manewr odlotu {0} m/s, hamowanie u celu {1} m/s", "Abflugmanöver {0} m/s, Ankunftsmanöver {1} m/s", "manœuvre de départ {0} m/s, manœuvre d'arrivée {1} m/s", "maniobra de salida {0} m/s, de llegada {1} m/s", "manovra di partenza {0} m/s, di arrivo {1} m/s", "manobra de partida {0} m/s, de chegada {1} m/s", "出発噴射 {0} m/s、到着噴射 {1} m/s", "出发机动 {0} m/s，到达机动 {1} m/s") },
        };

        private static string[] Row(string en, string ru, string pl, string de, string fr, string es, string it,
            string pt, string ja, string zh)
        {
            return new[] { en, ru, pl, de, fr, es, it, pt, ja, zh };
        }
    }
}
