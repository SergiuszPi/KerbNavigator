using System.Collections.Generic;
using System.Globalization;

namespace KerbNavigator.Domain.Atlas
{
    /// <summary>
    /// Языки справочника - те же десять, что у окна, и в том же порядке:
    /// девять языков самой KSP и польский.
    /// </summary>
    public enum AtlasLang
    {
        English, Russian, Polish, German, French,
        Spanish, Italian, Portuguese, Japanese, Chinese,
    }

    /// <summary>
    /// Подписи справочника и форма чисел. В домене, а не в плагине: строки
    /// параметров собираются здесь (<see cref="FactSheet"/>) и проверяются
    /// консольным прогоном вместе с числами.
    /// <para>
    /// Чего нет в таблице языка, берётся из английской - так и задумано для
    /// единиц СИ: «km», «kg», «m/s» латиницей везде, кроме русского.
    /// </para>
    /// </summary>
    public static class AtlasText
    {
        public static string T(AtlasLang lang, string key)
        {
            Dictionary<string, string> table;
            string value;
            if (Table.TryGetValue(lang, out table) && table.TryGetValue(key, out value))
            {
                return value;
            }
            if (Table[AtlasLang.English].TryGetValue(key, out value))
            {
                return value;
            }
            return "?" + key;
        }

        /// <summary>
        /// Числа - формой языка, а не культурой машины: «84,159 km» по-английски,
        /// «84 159 км» по-русски, «84.159 km» по-немецки. Культура машины тут ни
        /// при чём: в игре она одна, у консольных проверок - другая, а строки
        /// должны совпадать.
        /// </summary>
        public static NumberFormatInfo Numbers(AtlasLang lang)
        {
            switch (lang)
            {
                case AtlasLang.Russian:
                case AtlasLang.Polish:
                case AtlasLang.French:
                    return SpaceComma;
                case AtlasLang.German:
                case AtlasLang.Spanish:
                case AtlasLang.Italian:
                case AtlasLang.Portuguese:
                    return DotComma;
                default:
                    return NumberFormatInfo.InvariantInfo;
            }
        }

        /// <summary>Разряды - неразрывным пробелом: «84 159» не рвётся переносом строки.</summary>
        private static readonly NumberFormatInfo SpaceComma = Create(" ", ",");
        private static readonly NumberFormatInfo DotComma = Create(".", ",");

        private static NumberFormatInfo Create(string group, string decimals)
        {
            var info = (NumberFormatInfo)NumberFormatInfo.InvariantInfo.Clone();
            info.NumberGroupSeparator = group;
            info.NumberDecimalSeparator = decimals;
            return info;
        }

        // Знаки - только те, что уже показывает шрифт игры в окнах Kerb Path
        // Finder: Latin-1 и его расширение, кириллица, тире, кавычки, Δ, японское
        // и китайское письмо. Степень - «10^22», а не надстрочными цифрами.
        //
        // «gap» - между числом и единицей и между частями срока: по-японски и
        // по-китайски «5時間59分», без пробелов. «list» - разделитель перечня.
        private static readonly Dictionary<AtlasLang, Dictionary<string, string>> Table =
            new Dictionary<AtlasLang, Dictionary<string, string>>
        {
            { AtlasLang.English, new Dictionary<string, string>
            {
                { "type", "Type" }, { "star", "star" }, { "planet", "planet" }, { "moon", "moon" },
                { "orbits", "Orbits" }, { "radius", "Radius" }, { "mass", "Mass" },
                { "gravity", "Surface gravity" }, { "escape", "Escape velocity" },
                { "rotation", "Rotation period" }, { "locked", "tidally locked" },
                { "stationary", "Stationary orbit" },
                { "stationaryNone", "impossible - beyond the sphere of influence" },
                { "soi", "Sphere of influence" }, { "atmosphere", "Atmosphere" }, { "atmosphereNone", "none" },
                { "atmosphereValue", "up to {0}, {1} atm at the surface" }, { "oxygen", ", with oxygen" },
                { "ocean", "Ocean" }, { "yes", "yes" },
                { "sma", "Orbit radius (semi-major axis)" }, { "eccentricity", "Eccentricity" },
                { "inclination", "Inclination" }, { "period", "Orbital period" },
                { "moons", "Moons" }, { "planets", "Planets" }, { "none", "none" },
                { "lowOrbit", "Low orbit" }, { "ascent", "Ascent to low orbit" },
                { "landing", "Landing from low orbit" }, { "aerobrake", "atmosphere and parachutes" },
                { "noSurface", "no solid surface" }, { "biomes", "Biomes" }, { "countList", "{0}: {1}" },
                { "science", "Science, landed" }, { "spaceHigh", "High space from" },
                { "flyingHigh", "High atmosphere from" },
                { "km", "km" }, { "kg", "kg" }, { "ms", "m/s" }, { "ms2", "m/s²" },
                { "y", "y" }, { "d", "d" }, { "h", "h" }, { "min", "min" }, { "s", "s" },
                { "gap", " " }, { "list", ", " },
                { "factsHeader", "Key facts" }, { "aboutHeader", "About" }, { "gameHeader", "In-game description" },
                { "noArticle", "There is no article about this body: it comes from a planet pack this reference does not know. The figures above are read from the game." },
                { "changed", "In this game the body differs from the one the article describes ({0}): the figures above are read from the game, the text is about the original." },
                { "changedRadius", "radius {0} instead of {1}" },
                { "changedParent", "it orbits {0}" },
                { "close", "Close" },
                { "visitedCrew", "Visited by crew" },
                { "visitedRover", "Visited by rover" },
                { "visitedProbe", "Visited by probe" },
            } },
            { AtlasLang.Russian, new Dictionary<string, string>
            {
                { "type", "Тип" }, { "star", "звезда" }, { "planet", "планета" }, { "moon", "спутник" },
                { "orbits", "Обращается вокруг" }, { "radius", "Радиус" }, { "mass", "Масса" },
                { "gravity", "Ускорение свободного падения" }, { "escape", "Вторая космическая" },
                { "rotation", "Период вращения" }, { "locked", "повёрнут одной стороной" },
                { "stationary", "Стационарная орбита" }, { "stationaryNone", "невозможна - за сферой влияния" },
                { "soi", "Сфера влияния" }, { "atmosphere", "Атмосфера" }, { "atmosphereNone", "нет" },
                { "atmosphereValue", "до {0}, у поверхности {1} атм" }, { "oxygen", ", с кислородом" },
                { "ocean", "Океан" }, { "yes", "есть" },
                { "sma", "Радиус орбиты (большая полуось)" }, { "eccentricity", "Эксцентриситет" },
                { "inclination", "Наклонение" }, { "period", "Период обращения" },
                { "moons", "Спутники" }, { "planets", "Планеты" }, { "none", "нет" },
                { "lowOrbit", "Низкая орбита" }, { "ascent", "Взлёт на низкую орбиту" },
                { "landing", "Посадка с низкой орбиты" }, { "aerobrake", "атмосферой и парашютами" },
                { "noSurface", "поверхности нет" }, { "biomes", "Биомы" },
                { "science", "Наука на поверхности" }, { "spaceHigh", "Высокий космос - от" },
                { "flyingHigh", "Верхняя атмосфера - от" },
                { "km", "км" }, { "kg", "кг" }, { "ms", "м/с" }, { "ms2", "м/с²" },
                { "y", "г" }, { "d", "д" }, { "h", "ч" }, { "min", "мин" }, { "s", "с" },
                { "factsHeader", "Основные параметры" }, { "aboutHeader", "О теле" }, { "gameHeader", "Описание из игры" },
                { "noArticle", "Статьи об этом теле нет: оно из планетного пака, которого справочник не знает. Параметры выше прочитаны из игры." },
                { "changed", "В этой игре тело не такое, как в статье ({0}): параметры выше прочитаны из игры, текст - об исходном." },
                { "changedRadius", "радиус {0} вместо {1}" },
                { "changedParent", "обращается вокруг: {0}" },
                { "close", "Закрыть" },
                { "visitedCrew", "Посещено экипажем" },
                { "visitedRover", "Посещено ровером" },
                { "visitedProbe", "Посещено зондом" },
            } },
            { AtlasLang.Polish, new Dictionary<string, string>
            {
                { "type", "Typ" }, { "star", "gwiazda" }, { "planet", "planeta" }, { "moon", "księżyc" },
                { "orbits", "Krąży wokół" }, { "radius", "Promień" }, { "mass", "Masa" },
                { "gravity", "Grawitacja na powierzchni" }, { "escape", "Prędkość ucieczki" },
                { "rotation", "Okres obrotu" }, { "locked", "obrót synchroniczny" },
                { "stationary", "Orbita stacjonarna" }, { "stationaryNone", "niemożliwa - poza strefą wpływu" },
                { "soi", "Strefa wpływu" }, { "atmosphere", "Atmosfera" }, { "atmosphereNone", "brak" },
                { "atmosphereValue", "do {0}, {1} atm przy powierzchni" }, { "oxygen", ", z tlenem" },
                { "ocean", "Ocean" }, { "yes", "tak" },
                { "sma", "Promień orbity (półoś wielka)" }, { "eccentricity", "Mimośród" },
                { "inclination", "Nachylenie" }, { "period", "Okres obiegu" },
                { "moons", "Księżyce" }, { "planets", "Planety" }, { "none", "brak" },
                { "lowOrbit", "Niska orbita" }, { "ascent", "Start na niską orbitę" },
                { "landing", "Lądowanie z niskiej orbity" }, { "aerobrake", "atmosferą i spadochronami" },
                { "noSurface", "brak stałej powierzchni" }, { "biomes", "Biomy" },
                { "science", "Nauka na powierzchni" }, { "spaceHigh", "Wysoki kosmos od" },
                { "flyingHigh", "Górna atmosfera od" },
                { "y", "l." }, { "d", "d." }, { "h", "godz." }, { "min", "min" }, { "s", "s" },
                { "factsHeader", "Podstawowe parametry" }, { "aboutHeader", "O ciele" }, { "gameHeader", "Opis z gry" },
                { "noArticle", "Brak artykułu o tym ciele: pochodzi z paczki planet, której ten przewodnik nie zna. Parametry powyżej odczytano z gry." },
                { "changed", "W tej grze ciało różni się od opisanego w artykule ({0}): parametry powyżej pochodzą z gry, tekst dotyczy oryginału." },
                { "changedRadius", "promień {0} zamiast {1}" },
                { "changedParent", "krąży wokół: {0}" },
                { "close", "Zamknij" },
                { "visitedCrew", "Odwiedzone przez załogę" },
                { "visitedRover", "Odwiedzone przez łazik" },
                { "visitedProbe", "Odwiedzone przez sondę" },
            } },
            { AtlasLang.German, new Dictionary<string, string>
            {
                { "type", "Typ" }, { "star", "Stern" }, { "planet", "Planet" }, { "moon", "Mond" },
                { "orbits", "Umkreist" }, { "radius", "Radius" }, { "mass", "Masse" },
                { "gravity", "Oberflächenschwerkraft" }, { "escape", "Fluchtgeschwindigkeit" },
                { "rotation", "Rotationsperiode" }, { "locked", "gebundene Rotation" },
                { "stationary", "Stationäre Umlaufbahn" },
                { "stationaryNone", "unmöglich - außerhalb der Einflusssphäre" },
                { "soi", "Einflusssphäre" }, { "atmosphere", "Atmosphäre" }, { "atmosphereNone", "keine" },
                { "atmosphereValue", "bis {0}, {1} atm am Boden" }, { "oxygen", ", mit Sauerstoff" },
                { "ocean", "Ozean" }, { "yes", "ja" },
                { "sma", "Bahnradius (große Halbachse)" }, { "eccentricity", "Exzentrizität" },
                { "inclination", "Inklination" }, { "period", "Umlaufzeit" },
                { "moons", "Monde" }, { "planets", "Planeten" }, { "none", "keine" },
                { "lowOrbit", "Niedriger Orbit" }, { "ascent", "Aufstieg in den niedrigen Orbit" },
                { "landing", "Landung aus dem niedrigen Orbit" }, { "aerobrake", "mit Atmosphäre und Fallschirmen" },
                { "noSurface", "keine feste Oberfläche" }, { "biomes", "Biome" },
                { "science", "Wissenschaft, gelandet" }, { "spaceHigh", "Hoher Weltraum ab" },
                { "flyingHigh", "Hohe Atmosphäre ab" },
                { "y", "J" }, { "d", "T" }, { "h", "h" }, { "min", "min" }, { "s", "s" },
                { "factsHeader", "Eckdaten" }, { "aboutHeader", "Über den Himmelskörper" },
                { "gameHeader", "Beschreibung im Spiel" },
                { "noArticle", "Zu diesem Himmelskörper gibt es keinen Artikel: Er stammt aus einem Planetenpaket, das dieses Nachschlagewerk nicht kennt. Die Werte oben stammen aus dem Spiel." },
                { "changed", "In diesem Spiel weicht der Himmelskörper vom beschriebenen ab ({0}): Die Werte oben stammen aus dem Spiel, der Text beschreibt das Original." },
                { "changedRadius", "Radius {0} statt {1}" },
                { "changedParent", "umkreist {0}" },
                { "close", "Schließen" },
                { "visitedCrew", "Von einer Besatzung besucht" },
                { "visitedRover", "Von einem Rover besucht" },
                { "visitedProbe", "Von einer Sonde besucht" },
            } },
            { AtlasLang.French, new Dictionary<string, string>
            {
                { "type", "Type" }, { "star", "étoile" }, { "planet", "planète" }, { "moon", "lune" },
                { "orbits", "Orbite autour de" }, { "radius", "Rayon" }, { "mass", "Masse" },
                { "gravity", "Gravité de surface" }, { "escape", "Vitesse de libération" },
                { "rotation", "Période de rotation" }, { "locked", "rotation synchrone" },
                { "stationary", "Orbite stationnaire" },
                { "stationaryNone", "impossible - hors de la sphère d'influence" },
                { "soi", "Sphère d'influence" }, { "atmosphere", "Atmosphère" }, { "atmosphereNone", "aucune" },
                { "atmosphereValue", "jusqu'à {0}, {1} atm au sol" }, { "oxygen", ", avec oxygène" },
                { "ocean", "Océan" }, { "yes", "oui" },
                { "sma", "Rayon de l'orbite (demi-grand axe)" }, { "eccentricity", "Excentricité" },
                { "inclination", "Inclinaison" }, { "period", "Période orbitale" },
                { "moons", "Lunes" }, { "planets", "Planètes" }, { "none", "aucune" },
                { "lowOrbit", "Orbite basse" }, { "ascent", "Montée en orbite basse" },
                { "landing", "Atterrissage depuis l'orbite basse" },
                { "aerobrake", "par l'atmosphère et les parachutes" },
                { "noSurface", "pas de surface solide" }, { "biomes", "Biomes" }, { "countList", "{0} : {1}" },
                { "science", "Science, au sol" }, { "spaceHigh", "Espace lointain dès" },
                { "flyingHigh", "Haute atmosphère dès" },
                { "y", "a" }, { "d", "j" }, { "h", "h" }, { "min", "min" }, { "s", "s" },
                { "factsHeader", "Caractéristiques" }, { "aboutHeader", "Présentation" },
                { "gameHeader", "Description du jeu" },
                { "noArticle", "Aucun article sur ce corps : il vient d'un pack de planètes que ce guide ne connaît pas. Les valeurs ci-dessus sont lues dans le jeu." },
                { "changed", "Dans cette partie, le corps diffère de celui de l'article ({0}) : les valeurs ci-dessus viennent du jeu, le texte décrit l'original." },
                { "changedRadius", "rayon de {0} au lieu de {1}" },
                { "changedParent", "il orbite autour de {0}" },
                { "close", "Fermer" },
                { "visitedCrew", "Visité par un équipage" },
                { "visitedRover", "Visité par un rover" },
                { "visitedProbe", "Visité par une sonde" },
            } },
            { AtlasLang.Spanish, new Dictionary<string, string>
            {
                { "type", "Tipo" }, { "star", "estrella" }, { "planet", "planeta" }, { "moon", "luna" },
                { "orbits", "Orbita alrededor de" }, { "radius", "Radio" }, { "mass", "Masa" },
                { "gravity", "Gravedad superficial" }, { "escape", "Velocidad de escape" },
                { "rotation", "Periodo de rotación" }, { "locked", "rotación sincrónica" },
                { "stationary", "Órbita estacionaria" },
                { "stationaryNone", "imposible: fuera de la esfera de influencia" },
                { "soi", "Esfera de influencia" }, { "atmosphere", "Atmósfera" }, { "atmosphereNone", "ninguna" },
                { "atmosphereValue", "hasta {0}, {1} atm en la superficie" }, { "oxygen", ", con oxígeno" },
                { "ocean", "Océano" }, { "yes", "sí" },
                { "sma", "Radio orbital (semieje mayor)" }, { "eccentricity", "Excentricidad" },
                { "inclination", "Inclinación" }, { "period", "Periodo orbital" },
                { "moons", "Lunas" }, { "planets", "Planetas" }, { "none", "ninguna" },
                { "lowOrbit", "Órbita baja" }, { "ascent", "Ascenso a órbita baja" },
                { "landing", "Aterrizaje desde órbita baja" }, { "aerobrake", "con la atmósfera y paracaídas" },
                { "noSurface", "sin superficie sólida" }, { "biomes", "Biomas" },
                { "science", "Ciencia en superficie" }, { "spaceHigh", "Espacio alto desde" },
                { "flyingHigh", "Atmósfera alta desde" },
                { "y", "a" }, { "d", "d" }, { "h", "h" }, { "min", "min" }, { "s", "s" },
                { "factsHeader", "Datos básicos" }, { "aboutHeader", "Descripción" },
                { "gameHeader", "Descripción del juego" },
                { "noArticle", "No hay artículo sobre este cuerpo: proviene de un paquete de planetas que esta guía no conoce. Los datos de arriba se leen del juego." },
                { "changed", "En esta partida el cuerpo difiere del descrito ({0}): los datos de arriba vienen del juego, el texto describe el original." },
                { "changedRadius", "radio de {0} en lugar de {1}" },
                { "changedParent", "orbita alrededor de {0}" },
                { "close", "Cerrar" },
                { "visitedCrew", "Visitado por una tripulación" },
                { "visitedRover", "Visitado por un rover" },
                { "visitedProbe", "Visitado por una sonda" },
            } },
            { AtlasLang.Italian, new Dictionary<string, string>
            {
                { "type", "Tipo" }, { "star", "stella" }, { "planet", "pianeta" }, { "moon", "luna" },
                { "orbits", "Orbita attorno a" }, { "radius", "Raggio" }, { "mass", "Massa" },
                { "gravity", "Gravità in superficie" }, { "escape", "Velocità di fuga" },
                { "rotation", "Periodo di rotazione" }, { "locked", "rotazione sincrona" },
                { "stationary", "Orbita stazionaria" },
                { "stationaryNone", "impossibile - oltre la sfera d'influenza" },
                { "soi", "Sfera d'influenza" }, { "atmosphere", "Atmosfera" }, { "atmosphereNone", "nessuna" },
                { "atmosphereValue", "fino a {0}, {1} atm in superficie" }, { "oxygen", ", con ossigeno" },
                { "ocean", "Oceano" }, { "yes", "sì" },
                { "sma", "Raggio dell'orbita (semiasse maggiore)" }, { "eccentricity", "Eccentricità" },
                { "inclination", "Inclinazione" }, { "period", "Periodo orbitale" },
                { "moons", "Lune" }, { "planets", "Pianeti" }, { "none", "nessuna" },
                { "lowOrbit", "Orbita bassa" }, { "ascent", "Salita in orbita bassa" },
                { "landing", "Atterraggio dall'orbita bassa" }, { "aerobrake", "con atmosfera e paracadute" },
                { "noSurface", "nessuna superficie solida" }, { "biomes", "Biomi" },
                { "science", "Scienza in superficie" }, { "spaceHigh", "Spazio alto da" },
                { "flyingHigh", "Alta atmosfera da" },
                { "y", "a" }, { "d", "g" }, { "h", "h" }, { "min", "min" }, { "s", "s" },
                { "factsHeader", "Dati principali" }, { "aboutHeader", "Descrizione" },
                { "gameHeader", "Descrizione del gioco" },
                { "noArticle", "Non c'è un articolo su questo corpo: proviene da un pacchetto di pianeti che questa guida non conosce. I dati sopra sono letti dal gioco." },
                { "changed", "In questa partita il corpo differisce da quello descritto ({0}): i dati sopra vengono dal gioco, il testo descrive l'originale." },
                { "changedRadius", "raggio di {0} invece di {1}" },
                { "changedParent", "orbita attorno a {0}" },
                { "close", "Chiudi" },
                { "visitedCrew", "Visitato da un equipaggio" },
                { "visitedRover", "Visitato da un rover" },
                { "visitedProbe", "Visitato da una sonda" },
            } },
            { AtlasLang.Portuguese, new Dictionary<string, string>
            {
                { "type", "Tipo" }, { "star", "estrela" }, { "planet", "planeta" }, { "moon", "lua" },
                { "orbits", "Orbita em torno de" }, { "radius", "Raio" }, { "mass", "Massa" },
                { "gravity", "Gravidade na superfície" }, { "escape", "Velocidade de escape" },
                { "rotation", "Período de rotação" }, { "locked", "rotação sincronizada" },
                { "stationary", "Órbita estacionária" },
                { "stationaryNone", "impossível - fora da esfera de influência" },
                { "soi", "Esfera de influência" }, { "atmosphere", "Atmosfera" }, { "atmosphereNone", "nenhuma" },
                { "atmosphereValue", "até {0}, {1} atm na superfície" }, { "oxygen", ", com oxigênio" },
                { "ocean", "Oceano" }, { "yes", "sim" },
                { "sma", "Raio da órbita (semieixo maior)" }, { "eccentricity", "Excentricidade" },
                { "inclination", "Inclinação" }, { "period", "Período orbital" },
                { "moons", "Luas" }, { "planets", "Planetas" }, { "none", "nenhuma" },
                { "lowOrbit", "Órbita baixa" }, { "ascent", "Subida à órbita baixa" },
                { "landing", "Pouso a partir da órbita baixa" }, { "aerobrake", "com a atmosfera e paraquedas" },
                { "noSurface", "sem superfície sólida" }, { "biomes", "Biomas" },
                { "science", "Ciência na superfície" }, { "spaceHigh", "Espaço alto a partir de" },
                { "flyingHigh", "Atmosfera alta a partir de" },
                { "y", "a" }, { "d", "d" }, { "h", "h" }, { "min", "min" }, { "s", "s" },
                { "factsHeader", "Dados principais" }, { "aboutHeader", "Sobre" },
                { "gameHeader", "Descrição do jogo" },
                { "noArticle", "Não há artigo sobre este corpo: ele vem de um pacote de planetas que este guia não conhece. Os dados acima são lidos do jogo." },
                { "changed", "Neste jogo o corpo difere do descrito ({0}): os dados acima vêm do jogo, o texto descreve o original." },
                { "changedRadius", "raio de {0} em vez de {1}" },
                { "changedParent", "orbita em torno de {0}" },
                { "close", "Fechar" },
                { "visitedCrew", "Visitado por uma tripulação" },
                { "visitedRover", "Visitado por um rover" },
                { "visitedProbe", "Visitado por uma sonda" },
            } },
            { AtlasLang.Japanese, new Dictionary<string, string>
            {
                { "type", "種類" }, { "star", "恒星" }, { "planet", "惑星" }, { "moon", "衛星" },
                { "orbits", "公転する天体" }, { "radius", "半径" }, { "mass", "質量" },
                { "gravity", "表面重力" }, { "escape", "脱出速度" },
                { "rotation", "自転周期" }, { "locked", "潮汐固定" },
                { "stationary", "静止軌道" }, { "stationaryNone", "不可能（影響圏の外）" },
                { "soi", "影響圏" }, { "atmosphere", "大気" }, { "atmosphereNone", "なし" },
                { "atmosphereValue", "高度{0}まで、地表{1} atm" }, { "oxygen", "、酸素あり" },
                { "ocean", "海洋" }, { "yes", "あり" },
                { "sma", "軌道半径（軌道長半径）" }, { "eccentricity", "離心率" },
                { "inclination", "軌道傾斜角" }, { "period", "公転周期" },
                { "moons", "衛星" }, { "planets", "惑星" }, { "none", "なし" },
                { "lowOrbit", "低軌道" }, { "ascent", "低軌道への打ち上げ" },
                { "landing", "低軌道からの着陸" }, { "aerobrake", "大気とパラシュートで" },
                { "noSurface", "固体の地表なし" }, { "biomes", "バイオーム" }, { "countList", "{0}：{1}" },
                { "science", "地表の科学係数" }, { "spaceHigh", "高宇宙の下限" },
                { "flyingHigh", "高層大気の下限" },
                { "y", "年" }, { "d", "日" }, { "h", "時間" }, { "min", "分" }, { "s", "秒" },
                { "gap", "" }, { "list", "、" },
                { "factsHeader", "基本データ" }, { "aboutHeader", "解説" }, { "gameHeader", "ゲーム内の説明" },
                { "noArticle", "この天体の記事はありません。このガイドが知らない惑星パックの天体です。上のデータはゲームから読み取っています。" },
                { "changed", "このゲームでは天体が記事の内容と異なります（{0}）。上のデータはゲームから、本文は元の天体についてです。" },
                { "changedRadius", "半径が{1}ではなく{0}" },
                { "changedParent", "{0}を公転" },
                { "close", "閉じる" },
                { "visitedCrew", "乗員が訪問済み" },
                { "visitedRover", "ローバーが訪問済み" },
                { "visitedProbe", "探査機が訪問済み" },
            } },
            { AtlasLang.Chinese, new Dictionary<string, string>
            {
                { "type", "类型" }, { "star", "恒星" }, { "planet", "行星" }, { "moon", "卫星" },
                { "orbits", "环绕天体" }, { "radius", "半径" }, { "mass", "质量" },
                { "gravity", "表面重力" }, { "escape", "逃逸速度" },
                { "rotation", "自转周期" }, { "locked", "潮汐锁定" },
                { "stationary", "静止轨道" }, { "stationaryNone", "不可能（超出引力范围）" },
                { "soi", "引力范围" }, { "atmosphere", "大气" }, { "atmosphereNone", "无" },
                { "atmosphereValue", "高至{0}，地表{1} atm" }, { "oxygen", "，含氧" },
                { "ocean", "海洋" }, { "yes", "有" },
                { "sma", "轨道半径（半长轴）" }, { "eccentricity", "偏心率" },
                { "inclination", "轨道倾角" }, { "period", "公转周期" },
                { "moons", "卫星" }, { "planets", "行星" }, { "none", "无" },
                { "lowOrbit", "低轨道" }, { "ascent", "升至低轨道" },
                { "landing", "从低轨道着陆" }, { "aerobrake", "利用大气和降落伞" },
                { "noSurface", "无固体表面" }, { "biomes", "生物群系" }, { "countList", "{0}：{1}" },
                { "science", "地表科学系数" }, { "spaceHigh", "高空间起始高度" },
                { "flyingHigh", "高层大气起始高度" },
                { "y", "年" }, { "d", "天" }, { "h", "小时" }, { "min", "分" }, { "s", "秒" },
                { "gap", "" }, { "list", "、" },
                { "factsHeader", "基本数据" }, { "aboutHeader", "介绍" }, { "gameHeader", "游戏内描述" },
                { "noArticle", "没有关于该天体的条目：它来自本指南不认识的星球包。上面的数据读取自游戏。" },
                { "changed", "在本游戏中该天体与条目所述不同（{0}）：上面的数据来自游戏，正文描述的是原版天体。" },
                { "changedRadius", "半径为{0}而非{1}" },
                { "changedParent", "环绕{0}" },
                { "close", "关闭" },
                { "visitedCrew", "乘员已访问" },
                { "visitedRover", "漫游车已访问" },
                { "visitedProbe", "探测器已访问" },
            } },
        };
    }
}
