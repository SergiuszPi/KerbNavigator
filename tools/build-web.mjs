// Собирает страницы мода web/<язык>/index.html из таблицы строк ниже. Запуск из корня репозитория:
//   node tools/build-web.mjs
// Английская страница лежит в корне web/index.html, остальные в web/<код>/index.html. Зачем генератор
// (2026-12-04): страниц стало десять, по числу языков окна; руками они расходились бы. Снимки окна берутся из
// web/img/<код>/<файл>.png, а если такого файла нет - из web/img/en/ (английское окно). Результат кладётся в git,
// сборка GitHub Pages скрипт не запускает.
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..', 'web');

// Версия мода для вкладки сведений берётся из файла версии, чтобы не отставать от релизов.
const V = JSON.parse(readFileSync(join(root, '..', 'KerbNavigator.version'), 'utf8')).VERSION;
const VERSION = `${V.MAJOR}.${V.MINOR}.${V.PATCH}`;

const REPO = 'https://github.com/SergiuszPi/KerbNavigator';
const REL = REPO + '/releases/latest';
const ISSUES = REPO + '/issues';
const README = REPO + '#readme';
const LICENSE = REPO + '/blob/master/LICENSE';
const COFFEE = 'https://buymeacoffee.com/sergiuszpi';
// Формы оценки (2026-12-17): те же четыре, что в окне мода (Ui/RatingPrompt.cs, Forms); у остальных языков - английская,
// язык интерфейса Google ставит hl. Подписи кнопки - ключ rateButton из SettingsStrings.cs.
const FORMS = {
  en: 'https://docs.google.com/forms/d/e/1FAIpQLScbTH28K-xppz8hTGwr_lORQWsJuAlu-rGewHIdu2r6JTYbMA/viewform',
  pl: 'https://docs.google.com/forms/d/e/1FAIpQLSczZB93BL6ELL_tLooTIHG3L9gC73SxAOoF-fOVQehtrc9XAQ/viewform',
  de: 'https://docs.google.com/forms/d/e/1FAIpQLSfvThmwCxJII9UTrpOplk-29MlEwfFEmYVBiV0DtmGw7yu7Gg/viewform',
  ru: 'https://docs.google.com/forms/d/e/1FAIpQLSeOn-ZgoNluMRt7ZVSLvB-kA8_d9wm7PZjiiYRv1MTrz8N5-w/viewform',
};
const RATE_BTN = {
  en: 'Rate the plugin', ru: 'Оценить плагин', pl: 'Oceń wtyczkę', de: 'Plugin bewerten', fr: 'Noter le plugin',
  es: 'Valorar el plugin', it: 'Valuta il plugin', pt: 'Avaliar o plugin', ja: 'プラグインを評価', zh: '评价插件',
};
// Версия мода подставляется в поле формы, как в окне мода (RatingForm.Url): entry-номера те же, что в RatingPrompt.Forms.
const VERSION_ENTRY = { en: 'entry.2090282527', pl: 'entry.1815963409', de: 'entry.225517812', ru: 'entry.2048637069' };
const rateUrl = (code) => {
  const key = FORMS[code] ? code : 'en';
  return `${FORMS[key]}?usp=pp_url&${VERSION_ENTRY[key]}=${encodeURIComponent(VERSION)}&hl=${code === 'zh' ? 'zh-CN' : code}`;
};
const HARMONY = 'https://github.com/KSPModdingLibs/HarmonyKSP';
const CKAN = 'https://github.com/KSP-CKAN/CKAN';

// Порядок - как в меню языков окна. name - как язык называется на самом себе.
const LANGS = [
  ['en', 'English'], ['ru', 'Русский'], ['pl', 'Polski'], ['de', 'Deutsch'], ['fr', 'Français'],
  ['es', 'Español'], ['it', 'Italiano'], ['pt', 'Português'], ['ja', '日本語'], ['zh', '中文'],
];

const T = {
  en: {
    title: 'Kerb Navigator - a planning and autopilot window for KSP 1.12.5',
    desc: 'Kerb Navigator is a Kerbal Space Program 1.12.5 mod: spacecraft finder, delta-v route planner, launch windows, maneuver nodes with autopilots and a body atlas in one window.',
    navInstall: 'Install', navHelp: 'Help',
    download: 'Download',
    h2tabs: 'Six tabs, one window',
    tab1: 'A list of your vessels with search, a jump to the vessel, and cleanup of debris and old saves.',
    tab2: 'A delta-v planner: a route between bodies priced step by step, with launch windows taken into account. Works with the stock system and with planet packs - numbers for pack bodies are computed from your game.',
    tab3: 'Launch windows with a countdown, so you know when the next transfer opens and what it costs.',
    tab4: "Maneuver nodes and their execution, plus autopilots for ascent, landing, rover, helicopter, airplane, rendezvous and docking. Features unlock with the tech tree in career and science modes.",
    tab5: 'A reference for the bodies: parameters read from your game, a short story of each body, and a "Visited" mark.',
    tab6: 'Your accepted contracts in one list: the title and the funds reward, the whole text on click, search by words and an archive of finished ones.',
    alt: (n) => `${n} tab`,
    h2lang: 'In your language',
    l1h: 'Ten languages',
    l1p: 'Switch the language with the button in the window header: English, Russian, Polish, German, French, Spanish, Italian, Portuguese, Japanese and Chinese. The interface and the help of every tab change together.',
    l1alt: 'The language menu of Kerb Navigator',
    l2h: 'Help on every tab',
    l2p: 'The "?" button in the header opens an explanation of the current tab: what it shows, how to read the numbers and what each control does. The same help is in all ten languages.',
    l2alt: 'The built-in help',
    h2install: 'Install',
    byHand: 'By hand',
    s1: `Download <code>KerbNavigator-&lt;version&gt;.zip</code> from <a href="${REL}">Releases</a>.`,
    s2: 'Copy the <code>GameData/KerbNavigator</code> folder from the archive into the <code>GameData</code> folder of your game.',
    s3: `Required: install <a href="${HARMONY}">HarmonyKSP</a> (<code>GameData/000_Harmony</code>). Kerb Navigator needs it, so put it into <code>GameData</code> before the first start.`,
    s4: "Optional: the Breaking Ground expansion. Only the helicopter autopilot needs it (the rotors are its parts); the rover, plane and everything else work without it.",
    navNews: "What's new in version %V?", newsH: "What's new in version %V",
    news: [
      ["Airplane autopilot", "For jet aircraft: takeoff, holding altitude, heading and speed, flying a route of points and landing on a runway with a go-around if the approach is bad. It is under \"Transport\" → \"Airplane\"."],
      ["Helicopter autopilot", "For coaxial helicopters and for a main rotor with a tail rotor: spin-up, takeoff, hover, flight along points at up to 50 m/s and landing. It brakes and lands on signal loss and checks the slope and water below. Needs Breaking Ground."],
      ["Route points on the ground", "For the rover, helicopter and airplane: press \"On the ground\" and click the terrain, every click adds a point. The helicopter also takes roofs."],
      ["Window Finder", "Each row shows the nearest window; if one within a year is cheaper by 300 m/s or more, a second line appears under it. The next window line shows braking, and departures from moons are priced by the same plan that places the node."],
      ["Path Finder and ascent", "Aerobraking now counts on direct moon-to-moon transfers, and at high entry speed the engine cost is shown next to it. Ascent drops spent solid boosters and skips plane turns under 20 m/s. Thin atmospheres (below 1 kPa) no longer count as brakes, and under the route table a note appears when a window within a year is cheaper than the nearest one."],
      ["Rate the plugin", "A short window with five stars appears after a few launches of the game, and the same form opens from the settings (“Rate the plugin”). A review is optional: the form opens in your browser in your language, and nothing is sent until you press Submit there."],
      ["Fixes", "Departures from a moon no longer burn into it. Tourist contracts show their reward. A stuck \"Recover Vessel\" button is released. Debug mode is turned off at game start. The Path Finder tab no longer breaks the window when a launch window is already known."],
    ],
    ckanH: 'With CKAN',
    ckanP: 'Kerb Navigator is in CKAN: find it by name in the CKAN client, install it and get updates there.',
    aiH: 'Ask AI',
    aiP: 'The "Ask AI" button in the window header builds a question with numbers from your game: the vessel, the body, the route. "Copy for AI" only puts the text on the clipboard, so you can paste it into any AI chat. "Ask" answers inside the window with your own key for a service with an OpenAI-compatible API.',
    aiNet: 'This is the only network access of the mod. Nothing is sent until you enter the address, model and key of your service and accept the warning. Then each press of "Ask" sends over HTTPS, only to the address you gave: your question, the attached data (without the vessel name), the model name and your key. Nothing goes to the mod author. Other installed mods can read the key, so use a separate key with a spending limit.',
    note: '<strong>Early version.</strong> Save before complex maneuvers and keep an eye on your vessel.',
    h2help: 'Help and feedback',
    bugH: 'Found a bug or have an idea?',
    bugP: `Open an issue on <a href="${ISSUES}">GitHub</a>. For a bug report, attach the <code>[KerbNavigator]</code> lines from <code>KSP.log</code> in your game folder.`,
    buildH: 'Build from source',
    buildP: `You need the .NET SDK and an installed KSP 1.12.5. The build steps are in the <a href="${README}">README</a>.`,
    navSupport: 'Support', coffeeBtn: 'Buy me a coffee', supportH: 'Support the author',
    supportP: 'Kerb Navigator is free. If it is useful to you, you can buy the author a coffee.',
    license: `Kerb Navigator is licensed under the <a href="${LICENSE}">GNU GPL v3.0</a>.`,
    trademark: 'Kerbal Space Program is a trademark of its owner. Kerb Navigator is an unofficial fan mod and is not affiliated with Squad, Intercept Games or Take-Two.',
    info: 'Information',
    tag: 'Navigation mod',
    short: 'One window for planning flights and flying them: vessels, delta-v routes, launch windows, maneuvers with autopilots and a body atlas.',
    tiles: ['Find and clean up vessels', 'Nodes and autopilots', 'Launch window countdown', 'Delta-v, step by step', 'Accepted contracts at hand', 'Every body of your game'],
    details: 'Mod details',
    facts: ['License', 'Game version', 'Author', 'Mod version', 'Source code', 'Languages', 'Support this mod', 'Dependencies'],
    noDeps: "Required: HarmonyKSP<br>Optional: Breaking Ground", toTop: 'Back to top',
    privacy: 'Visits are counted anonymously with GoatCounter: no cookies, no personal data.',
  },
  ru: {
    title: 'Kerb Navigator - окно планирования и автопилотов для KSP 1.12.5',
    desc: 'Kerb Navigator - мод для Kerbal Space Program 1.12.5: поиск аппаратов, планировщик Δv, пусковые окна, узлы манёвров с автопилотами и справочник по телам в одном окне.',
    navInstall: 'Установка', navHelp: 'Помощь',
    download: 'Скачать',
    h2tabs: 'Шесть вкладок в одном окне',
    tab1: 'Список ваших аппаратов с поиском, переходом к аппарату и уборкой мусора и старых сохранений.',
    tab2: 'Планировщик Δv: маршрут между телами с ценой по шагам и учётом пусковых окон. Работает со стоковой системой и с планетными паками: числа для тел пака считаются по данным вашей игры.',
    tab3: 'Пусковые окна с обратным отсчётом: когда откроется следующий перелёт и сколько он стоит.',
    tab4: "Узлы манёвров и их исполнение, а также автопилоты взлёта, посадки, ровера, вертолёта, самолёта, сближения и стыковки. В карьере и научном режиме функции открываются вместе с узлами дерева технологий.",
    tab5: 'Справочник по телам: параметры из вашей игры, короткий рассказ о каждом теле и отметка «Посещено».',
    tab6: 'Принятые контракты одним списком: название и награда деньгами, весь текст по клику, поиск по словам и архив завершённых.',
    alt: (n) => `Вкладка ${n}`,
    h2lang: 'На вашем языке',
    l1h: 'Десять языков',
    l1p: 'Язык переключается кнопкой в шапке окна: английский, русский, польский, немецкий, французский, испанский, итальянский, португальский, японский и китайский. Вместе с интерфейсом меняется и справка каждой вкладки.',
    l1alt: 'Меню выбора языка Kerb Navigator',
    l2h: 'Справка на каждой вкладке',
    l2p: 'Кнопка «?» в шапке открывает объяснение текущей вкладки: что она показывает, как читать числа и что делает каждый элемент. Справка есть на всех десяти языках.',
    l2alt: 'Встроенная справка',
    h2install: 'Установка',
    byHand: 'Вручную',
    s1: `Скачайте <code>KerbNavigator-&lt;версия&gt;.zip</code> со страницы <a href="${REL}">Releases</a>.`,
    s2: 'Скопируйте папку <code>GameData/KerbNavigator</code> из архива в папку <code>GameData</code> вашей игры.',
    s3: `Обязательно: установите <a href="${HARMONY}">HarmonyKSP</a> (<code>GameData/000_Harmony</code>). Kerb Navigator без него не обойдётся, поэтому положите его в <code>GameData</code> до первого запуска.`,
    s4: "Необязательно: дополнение Breaking Ground. Оно нужно только автопилоту вертолёта (винты - его детали); ровер, самолёт и всё остальное работают без него.",
    navNews: "Что нового в версии %V?", newsH: "Что нового в версии %V",
    news: [
      ["Автопилот самолёта", "Для реактивных самолётов: взлёт, удержание высоты, курса и скорости, полёт по маршруту и посадка на полосу с уходом на второй круг, если заход не получился. «Транспорт» → «Самолёт»."],
      ["Автопилот вертолёта", "Для соосных вертолётов и для схемы с несущим и хвостовым винтом: раскрутка, взлёт, висение, полёт по точкам до 50 м/с и посадка. При потере связи тормозит и садится, перед посадкой проверяет уклон и воду. Нужен Breaking Ground."],
      ["Точки маршрута на местности", "Для ровера, вертолёта и самолёта: кнопка «На местности», и каждый клик по земле добавляет точку. Вертолёту можно ставить точку и на крышу."],
      ["Окна запуска", "В строке цели - ближайшее окно; если в пределах года есть окно дешевле на 300 м/с и больше, под ним появляется вторая строчка. В строке следующего окна видно торможение, а вылет от спутников считается по тому же плану, по которому ставится узел."],
      ["Маршруты и взлёт", "Аэроторможение теперь учитывается в прямых перелётах между спутниками, а при большой скорости входа рядом видна цена двигателем. Взлёт сбрасывает выгоревшие твердотопливные ускорители и не делает поворотов плоскости дешевле 20 м/с. Разреженная атмосфера (меньше 1 кПа) больше не считается тормозом, а под таблицей маршрута появляется подсказка, если в пределах года есть окно дешевле ближайшего."],
      ["Оценка плагина", "После нескольких запусков игры появляется окно с пятью звёздами, а эта же форма открывается из настроек («Оценить плагин»). Отзыв необязателен: форма открывается в браузере на вашем языке, и пока вы не нажмёте там «Отправить», ничего не уходит."],
      ["Исправления", "Вылет от спутника больше не уходит в сам спутник. У туристических контрактов видна награда. Зависшая кнопка возврата аппарата оживает. Отладка выключается при запуске игры. Вкладка маршрутов больше не ломает окно, когда окно запуска уже найдено."],
    ],
    ckanH: 'Через CKAN',
    ckanP: 'Kerb Navigator есть в CKAN: найдите его по названию в клиенте CKAN, там же приходят обновления.',
    aiH: 'Спросить ИИ',
    aiP: 'Кнопка ИИ в шапке окна собирает вопрос с числами из вашей игры: корабль, тело, маршрут. «Скопировать для ИИ» только кладёт текст в буфер обмена, его можно вставить в любой ИИ-чат. «Спросить» отвечает прямо в окне по вашему ключу от сервиса с OpenAI-совместимым API.',
    aiNet: 'Это единственный выход мода в сеть. Ничего не отправляется, пока вы не впишете адрес сервиса, модель и ключ и не примете предупреждение. Дальше каждое нажатие «Спросить» отправляет по HTTPS и только по указанному вами адресу: ваш вопрос, приложенные данные (без названия корабля), название модели и ваш ключ. Автору мода ничего не уходит. Другие установленные моды могут прочитать ключ, поэтому заведите отдельный ключ с лимитом расходов.',
    note: '<strong>Ранняя версия.</strong> Сохраняйтесь перед сложными манёврами и следите за аппаратом.',
    h2help: 'Помощь и обратная связь',
    bugH: 'Нашли ошибку или есть идея?',
    bugP: `Откройте обращение на <a href="${ISSUES}">GitHub</a>. К сообщению об ошибке приложите строки <code>[KerbNavigator]</code> из <code>KSP.log</code> в папке игры.`,
    buildH: 'Сборка из исходников',
    buildP: `Нужны .NET SDK и установленная KSP 1.12.5. Шаги сборки - в <a href="${README}">README</a>.`,
    navSupport: 'Поддержать', coffeeBtn: 'Угостить автора кофе', supportH: 'Поддержать автора',
    supportP: 'Kerb Navigator бесплатный. Если мод пригодился, автору можно сказать спасибо чашкой кофе.',
    license: `Kerb Navigator распространяется под лицензией <a href="${LICENSE}">GNU GPL v3.0</a>.`,
    trademark: 'Kerbal Space Program - товарный знак правообладателя. Kerb Navigator - неофициальный фанатский мод и не связан с Squad, Intercept Games и Take-Two.',
    info: 'Обзор',
    tag: 'Мод навигации',
    short: 'Одно окно, чтобы спланировать полёт и выполнить его: аппараты, маршруты в Δv, пусковые окна, манёвры с автопилотами и справочник по телам.',
    tiles: ['Поиск и уборка аппаратов', 'Узлы и автопилоты', 'Отсчёт до пусковых окон', 'Δv по шагам', 'Принятые контракты под рукой', 'Все тела вашей игры'],
    details: 'О моде',
    facts: ['Лицензия', 'Версия игры', 'Автор', 'Версия мода', 'Исходный код', 'Языков', 'Поддержать мод', 'Зависимости'],
    noDeps: "Обязательно: HarmonyKSP<br>По желанию: Breaking Ground", toTop: 'Наверх',
    privacy: 'Посещения считаются анонимно через GoatCounter: без cookie и личных данных.',
  },
  pl: {
    title: 'Kerb Navigator - okno planowania i autopilotów dla KSP 1.12.5',
    desc: 'Kerb Navigator to mod do Kerbal Space Program 1.12.5: wyszukiwarka statków, planer delta-v, okna startowe, węzły manewrów z autopilotami i atlas ciał niebieskich w jednym oknie.',
    navInstall: 'Instalacja', navHelp: 'Pomoc',
    download: 'Pobierz',
    h2tabs: 'Sześć zakładek w jednym oknie',
    tab1: 'Lista twoich statków z wyszukiwarką, przejściem do wybranego statku oraz sprzątaniem śmieci kosmicznych i starych zapisów.',
    tab2: 'Planer delta-v: trasa między ciałami wyceniona krok po kroku, z uwzględnieniem okien startowych. Działa ze standardowym układem i z paczkami planet: liczby dla ciał z paczki są liczone z danych twojej gry.',
    tab3: 'Okna startowe z odliczaniem: kiedy otworzy się następny transfer i ile będzie kosztować.',
    tab4: "Węzły manewrów i ich wykonanie oraz autopiloty startu, lądowania, łazika, śmigłowca, samolotu, spotkania i dokowania. W karierze i trybie naukowym funkcje odblokowują się wraz z drzewem technologii.",
    tab5: 'Atlas ciał niebieskich: parametry odczytane z twojej gry, krótka opowieść o każdym ciele i znacznik „Odwiedzone”.',
    tab6: 'Przyjęte kontrakty na jednej liście: nazwa i nagroda w funduszach, cały tekst po kliknięciu, szukanie słów i archiwum zakończonych.',
    alt: (n) => `Zakładka ${n}`,
    h2lang: 'W twoim języku',
    l1h: 'Dziesięć języków',
    l1p: 'Język przełączasz przyciskiem w nagłówku okna: angielski, rosyjski, polski, niemiecki, francuski, hiszpański, włoski, portugalski, japoński i chiński. Razem z interfejsem zmienia się pomoc każdej zakładki.',
    l1alt: 'Menu wyboru języka Kerb Navigator',
    l2h: 'Pomoc w każdej zakładce',
    l2p: 'Przycisk „?” w nagłówku otwiera objaśnienie bieżącej zakładki: co pokazuje, jak czytać liczby i do czego służy każdy element. Pomoc jest we wszystkich dziesięciu językach.',
    l2alt: 'Wbudowana pomoc',
    h2install: 'Instalacja',
    byHand: 'Ręcznie',
    s1: `Pobierz <code>KerbNavigator-&lt;wersja&gt;.zip</code> ze strony <a href="${REL}">Releases</a>.`,
    s2: 'Skopiuj folder <code>GameData/KerbNavigator</code> z archiwum do folderu <code>GameData</code> swojej gry.',
    s3: `Wymagane: zainstaluj <a href="${HARMONY}">HarmonyKSP</a> (<code>GameData/000_Harmony</code>). Kerb Navigator go potrzebuje, więc wgraj go do <code>GameData</code> przed pierwszym uruchomieniem.`,
    s4: "Opcjonalnie: dodatek Breaking Ground. Potrzebuje go tylko autopilot śmigłowca (wirniki to jego części); łazik, samolot i reszta działają bez niego.",
    navNews: "Co nowego w wersji %V?", newsH: "Co nowego w wersji %V",
    news: [
      ["Autopilot samolotu", "Dla samolotów odrzutowych: start, utrzymanie wysokości, kursu i prędkości, lot po trasie i lądowanie na pasie z odejściem na drugi krąg, gdy podejście się nie uda. „Transport” → „Samolot”."],
      ["Autopilot śmigłowca", "Dla śmigłowców z wirnikami współosiowymi oraz z wirnikiem głównym i ogonowym: rozpędzenie, start, zawis, lot po punktach do 50 m/s i lądowanie. Po utracie łączności hamuje i ląduje, sprawdza nachylenie i wodę. Wymaga Breaking Ground."],
      ["Punkty trasy na terenie", "Dla łazika, śmigłowca i samolotu: przycisk „Na terenie” i każde kliknięcie w grunt dodaje punkt. Śmigłowiec przyjmuje też dachy."],
      ["Okna startowe", "Wiersz celu pokazuje najbliższe okno; jeśli w ciągu roku jest okno tańsze o 300 m/s lub więcej, pod nim pojawia się drugi wiersz. W wierszu następnego okna widać hamowanie, a odlot z księżyców jest liczony według tego samego planu, który stawia węzeł."],
      ["Trasy i start", "Hamowanie w atmosferze liczy się też w bezpośrednich przelotach między księżycami, a przy dużej prędkości wejścia obok widać koszt silnikiem. Autopilot startu odrzuca wypalone silniki na paliwo stałe i pomija zmiany płaszczyzny poniżej 20 m/s. Rzadka atmosfera (poniżej 1 kPa) nie liczy się już jako hamulec, a pod tabelą trasy pojawia się podpowiedź, gdy w ciągu roku jest okno tańsze od najbliższego."],
      ["Ocena wtyczki", "Po kilku uruchomieniach gry pojawia się okno z pięcioma gwiazdkami, a ten sam formularz otwiera się z ustawień („Oceń wtyczkę”). Opinia jest opcjonalna: formularz otwiera się w przeglądarce w Twoim języku i nic nie jest wysyłane, dopóki nie klikniesz tam „Wyślij”."],
      ["Poprawki", "Odlot z księżyca nie wbija się już w niego. Kontrakty turystyczne pokazują nagrodę. Zablokowany przycisk odzyskania pojazdu znów działa. Tryb debugowania wyłącza się przy starcie gry. Zakładka tras nie psuje już okna, gdy okno startowe jest już znane."],
    ],
    ckanH: 'Przez CKAN',
    ckanP: 'Kerb Navigator jest w CKAN: znajdź go po nazwie w kliencie CKAN, tam też przychodzą aktualizacje.',
    aiH: 'Zapytaj AI',
    aiP: 'Przycisk AI w nagłówku okna układa pytanie z liczbami z twojej gry: statek, ciało, trasa. „Kopiuj dla AI” tylko wkłada tekst do schowka, można go wkleić do dowolnego czatu AI. „Zapytaj” odpowiada w oknie, z twoim kluczem do usługi z API zgodnym z OpenAI.',
    aiNet: 'To jedyne połączenie moda z siecią. Nic nie jest wysyłane, dopóki nie wpiszesz adresu usługi, modelu i klucza i nie zaakceptujesz ostrzeżenia. Potem każde „Zapytaj” wysyła przez HTTPS, tylko pod podany adres: twoje pytanie, dołączone dane (bez nazwy statku), nazwę modelu i klucz. Autor moda niczego nie dostaje. Inne zainstalowane mody mogą odczytać klucz, więc użyj osobnego klucza z limitem wydatków.',
    note: '<strong>Wczesna wersja.</strong> Zapisuj grę przed trudnymi manewrami i miej statek na oku.',
    h2help: 'Pomoc i kontakt',
    bugH: 'Znalazłeś błąd albo masz pomysł?',
    bugP: `Otwórz zgłoszenie na <a href="${ISSUES}">GitHubie</a>. Do zgłoszenia błędu dołącz wiersze <code>[KerbNavigator]</code> z pliku <code>KSP.log</code> w folderze gry.`,
    buildH: 'Budowanie ze źródeł',
    buildP: `Potrzebne są .NET SDK i zainstalowana KSP 1.12.5. Kroki budowania są w <a href="${README}">README</a>.`,
    navSupport: 'Wesprzyj', coffeeBtn: 'Postaw autorowi kawę', supportH: 'Wesprzyj autora',
    supportP: 'Kerb Navigator jest darmowy. Jeśli ci się przydał, możesz postawić autorowi kawę.',
    license: `Kerb Navigator jest udostępniany na licencji <a href="${LICENSE}">GNU GPL v3.0</a>.`,
    trademark: 'Kerbal Space Program jest znakiem towarowym właściciela praw. Kerb Navigator jest nieoficjalnym modem fanowskim i nie jest związany ze Squad, Intercept Games ani Take-Two.',
    info: 'Informacje',
    tag: 'Mod nawigacyjny',
    short: 'Jedno okno, w którym zaplanujesz lot i go wykonasz: statki, trasy w delta-v, okna startowe, manewry z autopilotami i atlas ciał.',
    tiles: ['Szukaj i sprzątaj statki', 'Węzły i autopiloty', 'Odliczanie do okien', 'Delta-v krok po kroku', 'Przyjęte kontrakty pod ręką', 'Wszystkie ciała z twojej gry'],
    details: 'O modzie',
    facts: ['Licencja', 'Wersja gry', 'Autor', 'Wersja moda', 'Kod źródłowy', 'Języki', 'Wesprzyj moda', 'Zależności'],
    noDeps: "Wymagane: HarmonyKSP<br>Opcjonalnie: Breaking Ground", toTop: 'Na górę',
    privacy: 'Odwiedziny są liczone anonimowo przez GoatCounter: bez plików cookie i danych osobowych.',
  },
  de: {
    title: 'Kerb Navigator - Planungs- und Autopilot-Fenster für KSP 1.12.5',
    desc: 'Kerb Navigator ist eine Mod für Kerbal Space Program 1.12.5: Raumschiff-Suche, Delta-v-Routenplaner, Startfenster, Manöverknoten mit Autopiloten und ein Himmelskörper-Atlas in einem Fenster.',
    navInstall: 'Installation', navHelp: 'Hilfe',
    download: 'Herunterladen',
    h2tabs: 'Sechs Reiter, ein Fenster',
    tab1: 'Eine Liste deiner Raumschiffe mit Suche, Sprung zum Schiff und Aufräumen von Trümmern und alten Spielständen.',
    tab2: 'Ein Delta-v-Planer: eine Route zwischen Himmelskörpern, Schritt für Schritt bewertet, unter Berücksichtigung der Startfenster. Funktioniert mit dem Standardsystem und mit Planetenpaketen - die Zahlen für Körper aus dem Paket werden aus deinem Spiel berechnet.',
    tab3: 'Startfenster mit Countdown: wann sich der nächste Transfer öffnet und was er kostet.',
    tab4: "Manöverknoten und ihre Ausführung sowie Autopiloten für Aufstieg, Landung, Rover, Hubschrauber, Flugzeug, Rendezvous und Andocken. In Karriere und Forschungsmodus werden die Funktionen mit dem Technologiebaum freigeschaltet.",
    tab5: 'Ein Nachschlagewerk zu den Himmelskörpern: Parameter aus deinem Spiel, eine kurze Geschichte zu jedem Körper und eine Markierung „Besucht“.',
    tab6: 'Deine angenommenen Verträge in einer Liste: Titel und Geldprämie, der ganze Text per Klick, Wortsuche und ein Archiv der abgeschlossenen.',
    alt: (n) => `Reiter ${n}`,
    h2lang: 'In deiner Sprache',
    l1h: 'Zehn Sprachen',
    l1p: 'Die Sprache wechselst du mit der Schaltfläche in der Fensterkopfzeile: Englisch, Russisch, Polnisch, Deutsch, Französisch, Spanisch, Italienisch, Portugiesisch, Japanisch und Chinesisch. Mit der Oberfläche ändert sich auch die Hilfe jedes Reiters.',
    l1alt: 'Das Sprachmenü von Kerb Navigator',
    l2h: 'Hilfe in jedem Reiter',
    l2p: 'Die Schaltfläche „?“ in der Kopfzeile öffnet eine Erklärung des aktuellen Reiters: was er zeigt, wie man die Zahlen liest und was jedes Element tut. Die Hilfe gibt es in allen zehn Sprachen.',
    l2alt: 'Die eingebaute Hilfe',
    h2install: 'Installation',
    byHand: 'Von Hand',
    s1: `Lade <code>KerbNavigator-&lt;Version&gt;.zip</code> von <a href="${REL}">Releases</a> herunter.`,
    s2: 'Kopiere den Ordner <code>GameData/KerbNavigator</code> aus dem Archiv in den Ordner <code>GameData</code> deines Spiels.',
    s3: `Erforderlich: Installiere <a href="${HARMONY}">HarmonyKSP</a> (<code>GameData/000_Harmony</code>). Kerb Navigator braucht es, lege es also vor dem ersten Start in <code>GameData</code>.`,
    s4: "Optional: die Erweiterung Breaking Ground. Nur der Hubschrauber-Autopilot braucht sie (die Rotoren sind ihre Bauteile); Rover, Flugzeug und alles andere funktionieren ohne.",
    navNews: "Was ist neu in Version %V?", newsH: "Neu in Version %V",
    news: [
      ["Flugzeug-Autopilot", "Für Düsenflugzeuge: Start, Halten von Höhe, Kurs und Geschwindigkeit, Flug über eine Route und Landung auf einer Piste mit Durchstarten, wenn der Anflug misslingt. „Transport“ → „Flugzeug“."],
      ["Hubschrauber-Autopilot", "Für koaxiale Hubschrauber und für Haupt- mit Heckrotor: Hochdrehen, Start, Schweben, Flug über Punkte mit bis zu 50 m/s und Landung. Bei Funkverlust bremst er und landet, Hang und Wasser werden geprüft. Braucht Breaking Ground."],
      ["Routenpunkte im Gelände", "Für Rover, Hubschrauber und Flugzeug: „Im Gelände“ drücken, jeder Klick auf den Boden setzt einen Punkt. Der Hubschrauber nimmt auch Dächer."],
      ["Startfenster", "Jede Zeile zeigt das nächste Fenster; ist eines binnen eines Jahres um 300 m/s oder mehr günstiger, erscheint darunter eine zweite Zeile. Die Zeile zum folgenden Fenster zeigt das Bremsen, und Abflüge von Monden werden nach demselben Plan berechnet, der den Knoten setzt."],
      ["Routen und Aufstieg", "Aerobremsen zählt nun auch bei direkten Flügen von Mond zu Mond, und bei hoher Eintrittsgeschwindigkeit stehen die Triebwerkskosten daneben. Der Aufstieg wirft leere Feststoffbooster ab und lässt Ebenendrehungen unter 20 m/s aus. Dünne Atmosphären (unter 1 kPa) zählen nicht mehr als Bremse, und unter der Routentabelle erscheint ein Hinweis, wenn ein Fenster innerhalb eines Jahres günstiger ist als das nächste."],
      ["Plugin bewerten", "Nach einigen Spielstarts erscheint ein Fenster mit fünf Sternen, und dasselbe Formular öffnet sich über die Einstellungen („Plugin bewerten“). Eine Rezension ist optional: Das Formular öffnet sich im Browser in Ihrer Sprache, und gesendet wird erst, wenn Sie dort auf „Senden“ klicken."],
      ["Fehlerbehebungen", "Abflüge von einem Mond brennen nicht mehr in ihn hinein. Touristenaufträge zeigen ihre Belohnung. Eine hängende Bergungstaste wird wieder frei. Der Debugmodus wird beim Spielstart abgeschaltet. Der Routen-Tab zerstört das Fenster nicht mehr, wenn das Startfenster schon bekannt ist."],
    ],
    ckanH: 'Mit CKAN',
    ckanP: 'Kerb Navigator ist in CKAN: im CKAN-Client nach dem Namen suchen, dort kommen auch die Updates.',
    aiH: 'KI fragen',
    aiP: 'Der KI-Knopf in der Fensterleiste stellt eine Frage mit Zahlen aus deinem Spiel zusammen: Schiff, Himmelskörper, Route. „Für KI kopieren“ legt den Text nur in die Zwischenablage, du fügst ihn in einen beliebigen KI-Chat ein. „Fragen“ antwortet im Fenster mit deinem eigenen Schlüssel für einen Dienst mit OpenAI-kompatibler API.',
    aiNet: 'Das ist der einzige Netzzugriff der Mod. Gesendet wird nichts, bis du Adresse, Modell und Schlüssel deines Dienstes eingibst und die Warnung bestätigst. Danach sendet jedes „Fragen“ per HTTPS nur an diese Adresse: deine Frage, die angehängten Daten (ohne Schiffsnamen), den Modellnamen und deinen Schlüssel. Der Autor der Mod bekommt nichts. Andere installierte Mods können den Schlüssel lesen, nimm daher einen eigenen Schlüssel mit Ausgabenlimit.',
    note: '<strong>Frühe Version.</strong> Speichere vor komplexen Manövern und behalte dein Schiff im Auge.',
    h2help: 'Hilfe und Feedback',
    bugH: 'Fehler gefunden oder eine Idee?',
    bugP: `Eröffne ein Issue auf <a href="${ISSUES}">GitHub</a>. Hänge bei einem Fehlerbericht die <code>[KerbNavigator]</code>-Zeilen aus <code>KSP.log</code> im Spielordner an.`,
    buildH: 'Aus dem Quellcode bauen',
    buildP: `Du brauchst das .NET SDK und ein installiertes KSP 1.12.5. Die Bauschritte stehen in der <a href="${README}">README</a>.`,
    navSupport: 'Unterstützen', coffeeBtn: 'Einen Kaffee spendieren', supportH: 'Autor unterstützen',
    supportP: 'Kerb Navigator ist kostenlos. Wenn es dir nützt, kannst du dem Autor einen Kaffee spendieren.',
    license: `Kerb Navigator steht unter der <a href="${LICENSE}">GNU GPL v3.0</a>.`,
    trademark: 'Kerbal Space Program ist eine Marke des Rechteinhabers. Kerb Navigator ist eine inoffizielle Fan-Mod und steht in keiner Verbindung zu Squad, Intercept Games oder Take-Two.',
    info: 'Übersicht',
    tag: 'Navigations-Mod',
    short: 'Ein Fenster, um Flüge zu planen und auszuführen: Raumschiffe, Delta-v-Routen, Startfenster, Manöver mit Autopiloten und ein Himmelskörper-Atlas.',
    tiles: ['Schiffe finden und aufräumen', 'Knoten und Autopiloten', 'Countdown zum Startfenster', 'Delta-v Schritt für Schritt', 'Angenommene Verträge zur Hand', 'Alle Körper deines Spiels'],
    details: 'Über die Mod',
    facts: ['Lizenz', 'Spielversion', 'Autor', 'Mod-Version', 'Quellcode', 'Sprachen', 'Mod unterstützen', 'Abhängigkeiten'],
    noDeps: "Erforderlich: HarmonyKSP<br>Optional: Breaking Ground", toTop: 'Nach oben',
    privacy: 'Besuche werden anonym mit GoatCounter gezählt: ohne Cookies und ohne personenbezogene Daten.',
  },
  fr: {
    title: 'Kerb Navigator - une fenêtre de planification et d\'autopilotes pour KSP 1.12.5',
    desc: 'Kerb Navigator est un mod pour Kerbal Space Program 1.12.5 : recherche de vaisseaux, planificateur de delta-v, fenêtres de lancement, nœuds de manœuvre avec autopilotes et atlas des corps célestes dans une seule fenêtre.',
    navInstall: 'Installation', navHelp: 'Aide',
    download: 'Télécharger',
    h2tabs: 'Six onglets, une seule fenêtre',
    tab1: 'La liste de vos vaisseaux avec recherche, saut vers le vaisseau et nettoyage des débris et des anciennes sauvegardes.',
    tab2: 'Un planificateur de delta-v : un trajet entre des corps chiffré étape par étape, en tenant compte des fenêtres de lancement. Fonctionne avec le système d\'origine et avec les packs de planètes - les valeurs des corps d\'un pack sont calculées à partir de votre jeu.',
    tab3: 'Les fenêtres de lancement avec compte à rebours : quand s\'ouvre le prochain transfert et combien il coûte.',
    tab4: "Nœuds de manœuvre et leur exécution, plus des pilotes automatiques pour le décollage, l'atterrissage, le rover, l'hélicoptère, l'avion, le rendez-vous et l'amarrage. En carrière et en mode science, les fonctions se débloquent avec l'arbre technologique.",
    tab5: 'Un répertoire des corps célestes : paramètres lus dans votre jeu, un court récit sur chaque corps et une marque « Visité ».',
    tab6: 'Vos contrats acceptés en une seule liste : le titre et la prime en fonds, tout le texte d\'un clic, une recherche par mots et les archives des contrats terminés.',
    alt: (n) => `Onglet ${n}`,
    h2lang: 'Dans votre langue',
    l1h: 'Dix langues',
    l1p: 'Vous changez de langue avec le bouton de l\'en-tête de la fenêtre : anglais, russe, polonais, allemand, français, espagnol, italien, portugais, japonais et chinois. L\'interface et l\'aide de chaque onglet changent ensemble.',
    l1alt: 'Le menu de langue de Kerb Navigator',
    l2h: 'Une aide dans chaque onglet',
    l2p: 'Le bouton « ? » de l\'en-tête ouvre une explication de l\'onglet courant : ce qu\'il affiche, comment lire les nombres et à quoi sert chaque élément. L\'aide existe dans les dix langues.',
    l2alt: 'L\'aide intégrée',
    h2install: 'Installation',
    byHand: 'À la main',
    s1: `Téléchargez <code>KerbNavigator-&lt;version&gt;.zip</code> depuis <a href="${REL}">Releases</a>.`,
    s2: 'Copiez le dossier <code>GameData/KerbNavigator</code> de l\'archive dans le dossier <code>GameData</code> de votre jeu.',
    s3: `Obligatoire : installez <a href="${HARMONY}">HarmonyKSP</a> (<code>GameData/000_Harmony</code>). Kerb Navigator en a besoin, placez-le donc dans <code>GameData</code> avant le premier lancement.`,
    s4: "Facultatif : l'extension Breaking Ground. Seul le pilote d'hélicoptère en a besoin (les rotors en sont des pièces) ; le rover, l'avion et le reste fonctionnent sans elle.",
    navNews: "Quoi de neuf dans la version %V ?", newsH: "Nouveautés de la version %V",
    news: [
      ["Pilote automatique d'avion", "Pour les avions à réaction : décollage, tenue d'altitude, de cap et de vitesse, vol sur une route et atterrissage sur piste avec remise des gaz si l'approche est mauvaise. « Transport » → « Avion »."],
      ["Pilote automatique d'hélicoptère", "Pour les hélicoptères coaxiaux et à rotor principal avec rotor de queue : mise en rotation, décollage, stationnaire, vol par points jusqu'à 50 m/s et atterrissage. En cas de perte de signal il freine et se pose ; il vérifie la pente et l'eau. Breaking Ground requis."],
      ["Points de route sur le terrain", "Pour le rover, l'hélicoptère et l'avion : « Sur le terrain », puis chaque clic au sol ajoute un point. L'hélicoptère accepte aussi les toits."],
      ["Fenêtres de tir", "Chaque ligne montre la fenêtre la plus proche ; si, dans l’année, une autre est moins chère d’au moins 300 m/s, une seconde ligne apparaît dessous. La ligne de la fenêtre suivante montre le freinage, et les départs depuis une lune sont chiffrés par le même plan qui place le nœud."],
      ["Trajets et décollage", "L'aérofreinage compte désormais sur les trajets directs de lune à lune, et à grande vitesse d'entrée le coût au moteur est affiché à côté. Le décollage largue les boosters à poudre vides et ignore les changements de plan de moins de 20 m/s. Une atmosphère trop fine (moins de 1 kPa) ne compte plus comme frein, et sous le tableau du trajet une note signale une fenêtre moins chère que la plus proche dans l'année."],
      ["Noter le plugin", "Après quelques lancements du jeu, une fenêtre avec cinq étoiles apparaît, et le même formulaire s'ouvre depuis les réglages (« Noter le plugin »). L'avis est facultatif : le formulaire s'ouvre dans le navigateur dans votre langue, et rien n'est envoyé tant que vous n'avez pas cliqué sur « Envoyer »."],
      ["Corrections", "Un départ d'une lune ne pousse plus vers elle. Les contrats touristiques affichent leur récompense. Un bouton de récupération bloqué est débloqué. Le mode débogage est coupé au lancement du jeu. L'onglet des trajets ne casse plus la fenêtre quand la fenêtre de tir est déjà connue."],
    ],
    ckanH: 'Avec CKAN',
    ckanP: 'Kerb Navigator est dans CKAN : cherchez-le par son nom dans le client CKAN, les mises à jour y arrivent aussi.',
    aiH: 'Demander à l\'IA',
    aiP: 'Le bouton IA en haut de la fenêtre compose une question avec les chiffres de votre partie : vaisseau, corps, trajet. « Copier pour l\'IA » met seulement le texte dans le presse-papiers, à coller dans n\'importe quel chat d\'IA. « Demander » répond dans la fenêtre avec votre propre clé d\'un service à API compatible OpenAI.',
    aiNet: 'C\'est le seul accès réseau du mod. Rien n\'est envoyé tant que vous n\'avez pas saisi l\'adresse du service, le modèle et la clé, et accepté l\'avertissement. Ensuite, chaque « Demander » envoie en HTTPS, uniquement à cette adresse : votre question, les données jointes (sans le nom du vaisseau), le nom du modèle et votre clé. L\'auteur du mod ne reçoit rien. D\'autres mods installés peuvent lire la clé : utilisez une clé séparée avec un plafond de dépenses.',
    note: '<strong>Version préliminaire.</strong> Sauvegardez avant les manœuvres complexes et gardez un œil sur votre vaisseau.',
    h2help: 'Aide et retours',
    bugH: 'Un bug ou une idée ?',
    bugP: `Ouvrez un ticket sur <a href="${ISSUES}">GitHub</a>. Pour un rapport de bug, joignez les lignes <code>[KerbNavigator]</code> de <code>KSP.log</code> dans le dossier du jeu.`,
    buildH: 'Compiler depuis les sources',
    buildP: `Il faut le SDK .NET et KSP 1.12.5 installé. Les étapes de compilation sont dans le <a href="${README}">README</a>.`,
    navSupport: 'Soutenir', coffeeBtn: 'Offrir un café', supportH: "Soutenir l'auteur",
    supportP: "Kerb Navigator est gratuit. S'il vous est utile, vous pouvez offrir un café à l'auteur.",
    license: `Kerb Navigator est distribué sous licence <a href="${LICENSE}">GNU GPL v3.0</a>.`,
    trademark: 'Kerbal Space Program est une marque de son détenteur. Kerb Navigator est un mod de fan non officiel, sans lien avec Squad, Intercept Games ou Take-Two.',
    info: 'Présentation',
    tag: 'Mod de navigation',
    short: 'Une seule fenêtre pour planifier les vols et les piloter : vaisseaux, trajets en delta-v, fenêtres de lancement, manœuvres avec autopilotes et atlas des corps célestes.',
    tiles: ['Trouver et nettoyer les vaisseaux', 'Nœuds et autopilotes', 'Compte à rebours des fenêtres', 'Delta-v étape par étape', 'Vos contrats sous la main', 'Tous les corps de votre jeu'],
    details: 'À propos',
    facts: ['Licence', 'Version du jeu', 'Auteur', 'Version du mod', 'Code source', 'Langues', 'Soutenir le mod', 'Dépendances'],
    noDeps: "Obligatoire : HarmonyKSP<br>Facultatif : Breaking Ground", toTop: 'Haut de page',
    privacy: 'Les visites sont comptées de façon anonyme avec GoatCounter : sans cookies ni données personnelles.',
  },
  es: {
    title: 'Kerb Navigator - una ventana de planificación y autopilotos para KSP 1.12.5',
    desc: 'Kerb Navigator es un mod para Kerbal Space Program 1.12.5: buscador de naves, planificador de delta-v, ventanas de lanzamiento, nodos de maniobra con autopilotos y un atlas de cuerpos celestes en una sola ventana.',
    navInstall: 'Instalación', navHelp: 'Ayuda',
    download: 'Descargar',
    h2tabs: 'Seis pestañas, una ventana',
    tab1: 'Una lista de tus naves con búsqueda, salto a la nave y limpieza de escombros y partidas guardadas antiguas.',
    tab2: 'Un planificador de delta-v: una ruta entre cuerpos con el coste paso a paso, teniendo en cuenta las ventanas de lanzamiento. Funciona con el sistema original y con paquetes de planetas: los números de los cuerpos del paquete se calculan a partir de tu juego.',
    tab3: 'Ventanas de lanzamiento con cuenta atrás: cuándo se abre la siguiente transferencia y cuánto cuesta.',
    tab4: "Nodos de maniobra y su ejecución, además de pilotos automáticos de ascenso, aterrizaje, róver, helicóptero, avión, encuentro y acoplamiento. En los modos carrera y ciencia las funciones se desbloquean con el árbol tecnológico.",
    tab5: 'Una referencia de los cuerpos celestes: parámetros leídos de tu juego, una breve historia de cada cuerpo y una marca «Visitado».',
    tab6: 'Tus contratos aceptados en una lista: título y recompensa en fondos, el texto completo con un clic, búsqueda por palabras y un archivo de los terminados.',
    alt: (n) => `Pestaña ${n}`,
    h2lang: 'En tu idioma',
    l1h: 'Diez idiomas',
    l1p: 'Cambias el idioma con el botón de la cabecera de la ventana: inglés, ruso, polaco, alemán, francés, español, italiano, portugués, japonés y chino. Con la interfaz cambia también la ayuda de cada pestaña.',
    l1alt: 'El menú de idioma de Kerb Navigator',
    l2h: 'Ayuda en cada pestaña',
    l2p: 'El botón «?» de la cabecera abre una explicación de la pestaña actual: qué muestra, cómo leer los números y qué hace cada elemento. La ayuda está en los diez idiomas.',
    l2alt: 'La ayuda integrada',
    h2install: 'Instalación',
    byHand: 'A mano',
    s1: `Descarga <code>KerbNavigator-&lt;versión&gt;.zip</code> desde <a href="${REL}">Releases</a>.`,
    s2: 'Copia la carpeta <code>GameData/KerbNavigator</code> del archivo en la carpeta <code>GameData</code> de tu juego.',
    s3: `Obligatorio: instala <a href="${HARMONY}">HarmonyKSP</a> (<code>GameData/000_Harmony</code>). Kerb Navigator lo necesita, así que ponlo en <code>GameData</code> antes del primer arranque.`,
    s4: "Opcional: la expansión Breaking Ground. Solo la necesita el piloto del helicóptero (los rotores son piezas suyas); el rover, el avión y lo demás funcionan sin ella.",
    navNews: "¿Qué hay de nuevo en la versión %V?", newsH: "Novedades de la versión %V",
    news: [
      ["Piloto automático de avión", "Para aviones a reacción: despegue, mantener altitud, rumbo y velocidad, volar una ruta y aterrizar en pista con motor y al aire si la aproximación sale mal. «Transporte» → «Avión»."],
      ["Piloto automático de helicóptero", "Para helicópteros coaxiales y de rotor principal con rotor de cola: arranque, despegue, estacionario, ruta hasta 50 m/s y aterrizaje. Si pierde la señal frena y aterriza; comprueba la pendiente y el agua. Requiere Breaking Ground."],
      ["Puntos de ruta en el terreno", "Para el róver, el helicóptero y el avión: pulsa «En el terreno» y cada clic en el suelo añade un punto. El helicóptero admite también tejados."],
      ["Ventanas", "Cada fila muestra la ventana más cercana; si dentro de un año hay otra al menos 300 m/s más barata, aparece debajo una segunda línea. La línea de la ventana siguiente muestra el frenado, y las salidas desde lunas se calculan con el mismo plan que coloca el nodo."],
      ["Rutas y ascenso", "El aerofrenado cuenta ahora en los viajes directos de luna a luna, y a gran velocidad de entrada se ve al lado el coste con motor. El ascenso suelta los propulsores sólidos agotados y omite giros de plano de menos de 20 m/s. Una atmósfera tenue (menos de 1 kPa) ya no cuenta como freno, y bajo la tabla de la ruta aparece un aviso si hay en un año una ventana más barata que la más próxima."],
      ["Valorar el plugin", "Tras unos cuantos inicios del juego aparece una ventana con cinco estrellas, y el mismo formulario se abre desde los ajustes («Valorar el plugin»). La reseña es opcional: el formulario se abre en el navegador en su idioma y no se envía nada hasta que pulse «Enviar» allí."],
      ["Correcciones", "La salida desde una luna ya no empuja contra ella. Los contratos turísticos muestran su recompensa. Un botón de recuperación bloqueado vuelve a funcionar. La depuración se apaga al iniciar el juego. La pestaña de rutas ya no rompe la ventana cuando la ventana de lanzamiento ya se conoce."],
    ],
    ckanH: 'Con CKAN',
    ckanP: 'Kerb Navigator está en CKAN: búscalo por su nombre en el cliente CKAN, allí llegan también las actualizaciones.',
    aiH: 'Preguntar a la IA',
    aiP: 'El botón IA de la cabecera arma una pregunta con cifras de tu partida: nave, cuerpo, ruta. «Copiar para la IA» solo pone el texto en el portapapeles, para pegarlo en cualquier chat de IA. «Preguntar» responde en la ventana con tu propia clave de un servicio con API compatible con OpenAI.',
    aiNet: 'Es el único acceso a la red del mod. No se envía nada hasta que escribas la dirección del servicio, el modelo y la clave y aceptes la advertencia. Después, cada «Preguntar» envía por HTTPS, solo a esa dirección: tu pregunta, los datos adjuntos (sin el nombre de la nave), el nombre del modelo y tu clave. El autor del mod no recibe nada. Otros mods instalados pueden leer la clave: usa una clave aparte con límite de gasto.',
    note: '<strong>Versión temprana.</strong> Guarda antes de las maniobras complejas y vigila tu nave.',
    h2help: 'Ayuda y comentarios',
    bugH: '¿Has encontrado un error o tienes una idea?',
    bugP: `Abre una incidencia en <a href="${ISSUES}">GitHub</a>. Para un informe de error, adjunta las líneas <code>[KerbNavigator]</code> de <code>KSP.log</code> en la carpeta del juego.`,
    buildH: 'Compilar desde el código fuente',
    buildP: `Necesitas el SDK de .NET y KSP 1.12.5 instalado. Los pasos de compilación están en el <a href="${README}">README</a>.`,
    navSupport: 'Apoyar', coffeeBtn: 'Invitar un café', supportH: 'Apoyar al autor',
    supportP: 'Kerb Navigator es gratuito. Si te resulta útil, puedes invitar un café al autor.',
    license: `Kerb Navigator se distribuye bajo la licencia <a href="${LICENSE}">GNU GPL v3.0</a>.`,
    trademark: 'Kerbal Space Program es una marca de su titular. Kerb Navigator es un mod no oficial de aficionados y no está vinculado con Squad, Intercept Games ni Take-Two.',
    info: 'Información',
    tag: 'Mod de navegación',
    short: 'Una sola ventana para planificar los vuelos y realizarlos: naves, rutas en delta-v, ventanas de lanzamiento, maniobras con autopilotos y un atlas de cuerpos celestes.',
    tiles: ['Buscar y limpiar naves', 'Nodos y autopilotos', 'Cuenta atrás de ventanas', 'Delta-v paso a paso', 'Contratos aceptados a mano', 'Todos los cuerpos de tu juego'],
    details: 'Sobre el mod',
    facts: ['Licencia', 'Versión del juego', 'Autor', 'Versión del mod', 'Código fuente', 'Idiomas', 'Apoyar el mod', 'Dependencias'],
    noDeps: "Obligatorio: HarmonyKSP<br>Opcional: Breaking Ground", toTop: 'Volver arriba',
    privacy: 'Las visitas se cuentan de forma anónima con GoatCounter: sin cookies ni datos personales.',
  },
  it: {
    title: 'Kerb Navigator - una finestra di pianificazione e autopiloti per KSP 1.12.5',
    desc: 'Kerb Navigator è una mod per Kerbal Space Program 1.12.5: ricerca dei veicoli, pianificatore di delta-v, finestre di lancio, nodi di manovra con autopiloti e un atlante dei corpi celesti in un\'unica finestra.',
    navInstall: 'Installazione', navHelp: 'Aiuto',
    download: 'Scarica',
    h2tabs: 'Sei schede, una finestra',
    tab1: 'Un elenco dei tuoi veicoli con ricerca, salto al veicolo e pulizia di detriti e vecchi salvataggi.',
    tab2: 'Un pianificatore di delta-v: una rotta tra i corpi con il costo passo per passo, tenendo conto delle finestre di lancio. Funziona con il sistema originale e con i pacchetti di pianeti: i numeri dei corpi di un pacchetto sono calcolati dal tuo gioco.',
    tab3: 'Finestre di lancio con conto alla rovescia: quando si apre il prossimo trasferimento e quanto costa.',
    tab4: "Nodi di manovra e la loro esecuzione, più autopiloti per ascesa, atterraggio, rover, elicottero, aereo, rendezvous e attracco. In carriera e in modalità scienza le funzioni si sbloccano con l'albero tecnologico.",
    tab5: 'Un riferimento sui corpi celesti: parametri letti dal tuo gioco, una breve storia di ogni corpo e un segno «Visitato».',
    tab6: 'I contratti accettati in un unico elenco: titolo e ricompensa in fondi, tutto il testo con un clic, ricerca per parole e un archivio di quelli conclusi.',
    alt: (n) => `Scheda ${n}`,
    h2lang: 'Nella tua lingua',
    l1h: 'Dieci lingue',
    l1p: 'Cambi la lingua con il pulsante nell\'intestazione della finestra: inglese, russo, polacco, tedesco, francese, spagnolo, italiano, portoghese, giapponese e cinese. Insieme all\'interfaccia cambia anche l\'aiuto di ogni scheda.',
    l1alt: 'Il menu della lingua di Kerb Navigator',
    l2h: 'Aiuto in ogni scheda',
    l2p: 'Il pulsante «?» nell\'intestazione apre una spiegazione della scheda corrente: cosa mostra, come leggere i numeri e a cosa serve ogni elemento. L\'aiuto c\'è in tutte e dieci le lingue.',
    l2alt: 'L\'aiuto integrato',
    h2install: 'Installazione',
    byHand: 'A mano',
    s1: `Scarica <code>KerbNavigator-&lt;versione&gt;.zip</code> da <a href="${REL}">Releases</a>.`,
    s2: 'Copia la cartella <code>GameData/KerbNavigator</code> dell\'archivio nella cartella <code>GameData</code> del tuo gioco.',
    s3: `Obbligatorio: installa <a href="${HARMONY}">HarmonyKSP</a> (<code>GameData/000_Harmony</code>). Kerb Navigator ne ha bisogno, quindi mettilo in <code>GameData</code> prima del primo avvio.`,
    s4: "Facoltativo: l'espansione Breaking Ground. Serve solo al pilota dell'elicottero (i rotori sono suoi componenti); rover, aereo e il resto funzionano senza.",
    navNews: "Cosa c'è di nuovo nella versione %V?", newsH: "Novità della versione %V",
    news: [
      ["Autopilota dell'aereo", "Per aerei a reazione: decollo, mantenimento di quota, rotta e velocità, volo su un percorso e atterraggio in pista con riattaccata se l'avvicinamento non riesce. «Trasporto» → «Aereo»."],
      ["Autopilota dell'elicottero", "Per elicotteri coassiali e con rotore principale e di coda: avvio dei rotori, decollo, punto fisso, percorso fino a 50 m/s e atterraggio. Se perde il segnale frena e atterra; controlla pendenza e acqua. Richiede Breaking Ground."],
      ["Punti del percorso sul terreno", "Per rover, elicottero e aereo: premi «Sul terreno» e ogni clic al suolo aggiunge un punto. L'elicottero accetta anche i tetti."],
      ["Finestre", "Ogni riga mostra la finestra più vicina; se entro un anno ce n’è una più economica di almeno 300 m/s, sotto compare una seconda riga. La riga della finestra successiva mostra la frenata, e le partenze dalle lune sono calcolate con lo stesso piano che mette il nodo."],
      ["Percorsi e ascesa", "L'aerofrenata conta ora nei trasferimenti diretti da luna a luna, e ad alta velocità d'ingresso si vede accanto il costo col motore. L'ascesa sgancia i booster solidi esauriti e salta le rotazioni di piano sotto i 20 m/s. Un'atmosfera rarefatta (sotto 1 kPa) non conta più come freno, e sotto la tabella del percorso compare un avviso se entro un anno c'è una finestra più economica della più vicina."],
      ["Valuta il plugin", "Dopo alcuni avvii del gioco compare una finestra con cinque stelle, e lo stesso modulo si apre dalle impostazioni («Valuta il plugin»). La recensione è facoltativa: il modulo si apre nel browser nella tua lingua e non viene inviato nulla finché non premi «Invia» lì."],
      ["Correzioni", "La partenza da una luna non spinge più dentro di essa. I contratti turistici mostrano la ricompensa. Un pulsante di recupero bloccato torna a funzionare. Il debug si spegne all'avvio del gioco. La scheda dei percorsi non rompe più la finestra quando la finestra di lancio è già nota."],
    ],
    ckanH: 'Con CKAN',
    ckanP: 'Kerb Navigator è in CKAN: cercalo per nome nel client CKAN, lì arrivano anche gli aggiornamenti.',
    aiH: 'Chiedi all\'IA',
    aiP: 'Il pulsante IA in cima alla finestra compone una domanda con i numeri della tua partita: veicolo, corpo, rotta. «Copia per l\'IA» mette solo il testo negli appunti, da incollare in qualsiasi chat IA. «Chiedi» risponde nella finestra con la tua chiave di un servizio con API compatibile con OpenAI.',
    aiNet: 'È l\'unico accesso alla rete della mod. Non viene inviato nulla finché non inserisci indirizzo del servizio, modello e chiave e accetti l\'avvertenza. Poi ogni «Chiedi» invia in HTTPS, solo a quell\'indirizzo: la tua domanda, i dati allegati (senza il nome del veicolo), il nome del modello e la tua chiave. All\'autore della mod non arriva nulla. Altre mod installate possono leggere la chiave: usa una chiave separata con un limite di spesa.',
    note: '<strong>Versione iniziale.</strong> Salva prima delle manovre complesse e tieni d\'occhio il tuo veicolo.',
    h2help: 'Aiuto e segnalazioni',
    bugH: 'Hai trovato un errore o hai un\'idea?',
    bugP: `Apri una segnalazione su <a href="${ISSUES}">GitHub</a>. Per la segnalazione di un errore, allega le righe <code>[KerbNavigator]</code> di <code>KSP.log</code> nella cartella del gioco.`,
    buildH: 'Compilare dai sorgenti',
    buildP: `Servono l'SDK .NET e KSP 1.12.5 installato. I passi di compilazione sono nel <a href="${README}">README</a>.`,
    navSupport: 'Sostieni', coffeeBtn: 'Offri un caffè', supportH: "Sostieni l'autore",
    supportP: "Kerb Navigator è gratuito. Se ti è utile, puoi offrire un caffè all'autore.",
    license: `Kerb Navigator è distribuito con licenza <a href="${LICENSE}">GNU GPL v3.0</a>.`,
    trademark: 'Kerbal Space Program è un marchio del suo titolare. Kerb Navigator è una mod amatoriale non ufficiale e non è affiliata a Squad, Intercept Games o Take-Two.',
    info: 'Panoramica',
    tag: 'Mod di navigazione',
    short: 'Un\'unica finestra per pianificare i voli ed eseguirli: veicoli, rotte in delta-v, finestre di lancio, manovre con autopiloti e un atlante dei corpi celesti.',
    tiles: ['Trova e ripulisci i veicoli', 'Nodi e autopiloti', 'Conto alla rovescia', 'Delta-v passo per passo', 'Contratti accettati a portata', 'Tutti i corpi del tuo gioco'],
    details: 'Info sulla mod',
    facts: ['Licenza', 'Versione del gioco', 'Autore', 'Versione della mod', 'Codice sorgente', 'Lingue', 'Sostieni la mod', 'Dipendenze'],
    noDeps: "Obbligatorio: HarmonyKSP<br>Facoltativo: Breaking Ground", toTop: 'Torna su',
    privacy: 'Le visite sono contate in forma anonima con GoatCounter: senza cookie e senza dati personali.',
  },
  pt: {
    title: 'Kerb Navigator - uma janela de planejamento e autopilotos para KSP 1.12.5',
    desc: 'Kerb Navigator é um mod para Kerbal Space Program 1.12.5: busca de naves, planejador de delta-v, janelas de lançamento, nós de manobra com autopilotos e um atlas dos corpos celestes em uma só janela.',
    navInstall: 'Instalação', navHelp: 'Ajuda',
    download: 'Baixar',
    h2tabs: 'Seis abas, uma janela',
    tab1: 'Uma lista das suas naves com busca, salto até a nave e limpeza de destroços e de jogos salvos antigos.',
    tab2: 'Um planejador de delta-v: uma rota entre corpos com o custo passo a passo, levando em conta as janelas de lançamento. Funciona com o sistema original e com pacotes de planetas: os números dos corpos de um pacote são calculados a partir do seu jogo.',
    tab3: 'Janelas de lançamento com contagem regressiva: quando abre a próxima transferência e quanto ela custa.',
    tab4: "Nós de manobra e sua execução, além de pilotos automáticos de subida, pouso, rover, helicóptero, avião, encontro e acoplagem. Nos modos carreira e ciência as funções são liberadas pela árvore tecnológica.",
    tab5: 'Uma referência dos corpos celestes: parâmetros lidos do seu jogo, uma breve história de cada corpo e uma marca «Visitado».',
    tab6: 'Os contratos aceitos em uma lista: título e recompensa em fundos, o texto inteiro com um clique, busca por palavras e um arquivo dos encerrados.',
    alt: (n) => `Aba ${n}`,
    h2lang: 'No seu idioma',
    l1h: 'Dez idiomas',
    l1p: 'Você troca o idioma com o botão no cabeçalho da janela: inglês, russo, polonês, alemão, francês, espanhol, italiano, português, japonês e chinês. Junto com a interface muda também a ajuda de cada aba.',
    l1alt: 'O menu de idioma do Kerb Navigator',
    l2h: 'Ajuda em cada aba',
    l2p: 'O botão «?» no cabeçalho abre uma explicação da aba atual: o que ela mostra, como ler os números e para que serve cada elemento. A ajuda existe nos dez idiomas.',
    l2alt: 'A ajuda integrada',
    h2install: 'Instalação',
    byHand: 'Manualmente',
    s1: `Baixe <code>KerbNavigator-&lt;versão&gt;.zip</code> em <a href="${REL}">Releases</a>.`,
    s2: 'Copie a pasta <code>GameData/KerbNavigator</code> do arquivo para a pasta <code>GameData</code> do seu jogo.',
    s3: `Obrigatório: instale o <a href="${HARMONY}">HarmonyKSP</a> (<code>GameData/000_Harmony</code>). O Kerb Navigator precisa dele, então coloque-o em <code>GameData</code> antes da primeira execução.`,
    s4: "Opcional: a expansão Breaking Ground. Só o piloto do helicóptero precisa dela (os rotores são peças dela); o rover, o avião e o resto funcionam sem ela.",
    navNews: "O que há de novo na versão %V?", newsH: "Novidades da versão %V",
    news: [
      ["Piloto automático de avião", "Para aviões a jato: decolagem, manutenção de altitude, rumo e velocidade, voo por uma rota e pouso na pista com arremetida se a aproximação falhar. «Transporte» → «Avião»."],
      ["Piloto automático de helicóptero", "Para helicópteros coaxiais e de rotor principal com rotor de cauda: giro dos rotores, decolagem, pairado, rota a até 50 m/s e pouso. Sem sinal, freia e pousa; confere a inclinação e a água. Requer Breaking Ground."],
      ["Pontos de rota no terreno", "Para rover, helicóptero e avião: aperte «No terreno» e cada clique no chão adiciona um ponto. O helicóptero aceita também telhados."],
      ["Janelas", "Cada linha mostra a janela mais próxima; se dentro de um ano houver outra pelo menos 300 m/s mais barata, aparece embaixo uma segunda linha. A linha da janela seguinte mostra a frenagem, e as partidas de luas são calculadas pelo mesmo plano que coloca o nó."],
      ["Rotas e subida", "A aerofrenagem agora conta em viagens diretas de lua a lua, e em alta velocidade de entrada aparece ao lado o custo com motor. A subida solta os propulsores sólidos esgotados e pula giros de plano abaixo de 20 m/s. Uma atmosfera rarefeita (abaixo de 1 kPa) não conta mais como freio, e abaixo da tabela da rota aparece um aviso quando há, dentro de um ano, uma janela mais barata que a próxima."],
      ["Avaliar o plugin", "Depois de algumas inicializações do jogo aparece uma janela com cinco estrelas, e o mesmo formulário abre pelas configurações (“Avaliar o plugin”). A avaliação em texto é opcional: o formulário abre no navegador no seu idioma e nada é enviado até você clicar em “Enviar” lá."],
      ["Correções", "A saída de uma lua não empurra mais contra ela. Contratos turísticos mostram a recompensa. Um botão de recuperação travado volta a funcionar. A depuração é desligada ao iniciar o jogo. A aba de rotas não quebra mais a janela quando a janela de lançamento já é conhecida."],
    ],
    ckanH: 'Com o CKAN',
    ckanP: 'O Kerb Navigator está no CKAN: procure pelo nome no cliente CKAN, as atualizações chegam por lá.',
    aiH: 'Perguntar à IA',
    aiP: 'O botão IA no topo da janela monta uma pergunta com números do seu jogo: nave, corpo, rota. "Copiar para a IA" só coloca o texto na área de transferência, para colar em qualquer chat de IA. "Perguntar" responde na janela com a sua própria chave de um serviço com API compatível com OpenAI.',
    aiNet: 'É o único acesso do mod à rede. Nada é enviado até você informar o endereço do serviço, o modelo e a chave e aceitar o aviso. Depois, cada "Perguntar" envia por HTTPS, só para esse endereço: a sua pergunta, os dados anexados (sem o nome da nave), o nome do modelo e a sua chave. O autor do mod não recebe nada. Outros mods instalados podem ler a chave: use uma chave separada com limite de gastos.',
    note: '<strong>Versão inicial.</strong> Salve antes de manobras complexas e fique de olho na sua nave.',
    h2help: 'Ajuda e contato',
    bugH: 'Encontrou um erro ou tem uma ideia?',
    bugP: `Abra uma issue no <a href="${ISSUES}">GitHub</a>. Para um relatório de erro, anexe as linhas <code>[KerbNavigator]</code> do <code>KSP.log</code> na pasta do jogo.`,
    buildH: 'Compilar a partir do código-fonte',
    buildP: `Você precisa do SDK do .NET e do KSP 1.12.5 instalado. Os passos de compilação estão no <a href="${README}">README</a>.`,
    navSupport: 'Apoiar', coffeeBtn: 'Oferecer um café', supportH: 'Apoiar o autor',
    supportP: 'O Kerb Navigator é gratuito. Se for útil para você, pode oferecer um café ao autor.',
    license: `O Kerb Navigator é distribuído sob a licença <a href="${LICENSE}">GNU GPL v3.0</a>.`,
    trademark: 'Kerbal Space Program é uma marca registrada de seu titular. O Kerb Navigator é um mod não oficial de fãs e não tem vínculo com a Squad, a Intercept Games ou a Take-Two.',
    info: 'Informações',
    tag: 'Mod de navegação',
    short: 'Uma só janela para planejar os voos e executá-los: naves, rotas em delta-v, janelas de lançamento, manobras com autopilotos e um atlas dos corpos celestes.',
    tiles: ['Buscar e limpar naves', 'Nós e autopilotos', 'Contagem das janelas', 'Delta-v passo a passo', 'Contratos aceitos à mão', 'Todos os corpos do seu jogo'],
    details: 'Sobre o mod',
    facts: ['Licença', 'Versão do jogo', 'Autor', 'Versão do mod', 'Código-fonte', 'Idiomas', 'Apoiar o mod', 'Dependências'],
    noDeps: "Obrigatório: HarmonyKSP<br>Opcional: Breaking Ground", toTop: 'Voltar ao topo',
    privacy: 'As visitas são contadas de forma anônima com o GoatCounter: sem cookies e sem dados pessoais.',
  },
  ja: {
    title: 'Kerb Navigator - KSP 1.12.5 向けの計画・オートパイロットウィンドウ',
    desc: 'Kerb Navigator は Kerbal Space Program 1.12.5 用の MOD です。機体検索、Δv ルートプランナー、打ち上げウィンドウ、オートパイロット付きのマニューバノード、天体アトラスをひとつのウィンドウにまとめました。',
    navInstall: 'インストール', navHelp: 'ヘルプ',
    download: 'ダウンロード',
    h2tabs: '6 つのタブ、ひとつのウィンドウ',
    tab1: '検索、機体へのジャンプ、デブリや古いセーブの整理ができる機体リスト。',
    tab2: 'Δv プランナー。天体間のルートを打ち上げウィンドウも考慮して段階ごとに見積もります。標準の太陽系にも惑星パックにも対応し、パックの天体の数値はお使いのゲームから計算されます。',
    tab3: 'カウントダウン付きの打ち上げウィンドウ。次の転移がいつ開き、いくらかかるかが分かります。',
    tab4: "マニューバノードとその実行、さらに上昇、着陸、ローバー、ヘリコプター、飛行機、ランデブー、ドッキングのオートパイロット。キャリアとサイエンスモードでは技術ツリーに合わせて機能が解放されます。",
    tab5: '天体のリファレンス。ゲームから読み取ったパラメータ、各天体の短い解説、「訪問済み」マークを表示します。',
    tab6: '受注した契約を一覧表示。名称と報酬の資金、クリックで全文、単語検索、終了した契約のアーカイブ。',
    alt: (n) => `${n} タブ`,
    h2lang: 'あなたの言語で',
    l1h: '10 言語',
    l1p: '言語はウィンドウ上部のボタンで切り替えます。英語、ロシア語、ポーランド語、ドイツ語、フランス語、スペイン語、イタリア語、ポルトガル語、日本語、中国語。画面と一緒に、各タブのヘルプも切り替わります。',
    l1alt: 'Kerb Navigator の言語メニュー',
    l2h: 'すべてのタブにヘルプ',
    l2p: '上部の「?」ボタンで、現在のタブの説明が開きます。何が表示されるか、数値の読み方、各操作の意味を確認できます。ヘルプは 10 言語すべてに対応しています。',
    l2alt: '内蔵ヘルプ',
    h2install: 'インストール',
    byHand: '手動で',
    s1: `<a href="${REL}">Releases</a> から <code>KerbNavigator-&lt;バージョン&gt;.zip</code> をダウンロードします。`,
    s2: 'アーカイブの <code>GameData/KerbNavigator</code> フォルダを、ゲームの <code>GameData</code> フォルダにコピーします。',
    s3: `必須: <a href="${HARMONY}">HarmonyKSP</a> (<code>GameData/000_Harmony</code>) を入れてください。Kerb Navigator はこれを必要とするので、初回起動の前に <code>GameData</code> に置いてください。`,
    s4: "任意: 拡張版 Breaking Ground。必要なのはヘリコプターのオートパイロットだけです（ローターはその部品）。ローバー、飛行機、その他は不要です。",
    navNews: "バージョン %V の新機能は？", newsH: "バージョン %V の更新内容",
    news: [
      ["飛行機のオートパイロット", "ジェット機用です。離陸、高度・方位・速度の保持、ルート飛行、滑走路への着陸ができ、進入がうまくいかなければ着陸をやり直します。「乗り物」→「飛行機」。"],
      ["ヘリコプターのオートパイロット", "同軸反転式と、主ローター＋テールローター式に対応します。ローターの始動、離陸、ホバリング、最大 50 m/s のルート飛行、着陸。通信が途切れると減速して着陸し、傾斜と水面も確認します。Breaking Ground が必要です。"],
      ["地面でルートを指定", "ローバー、ヘリコプター、飛行機で使えます。「地面で選択」を押すと、地面をクリックするたびに地点が追加されます。ヘリコプターは屋根も指定できます。"],
      ["打ち上げ窓", "各行には直近のウィンドウが表示され、1年以内に300 m/s以上安いウィンドウがあれば、その下に2行目が現れます。次のウィンドウの行には減速が表示され、衛星からの出発はノードを置くのと同じ計画で計算されます。"],
      ["経路と上昇", "衛星から衛星への直接移動でも空力ブレーキを考慮し、突入速度が高いときは横にエンジンでのコストを表示します。上昇では燃え尽きた固体ブースターを分離し、20 m/s 未満の面変更は行いません。薄い大気（1 kPa 未満）はブレーキとして扱わなくなりました。1 年以内に直近より安いウィンドウがあると、経路の表の下に案内が出ます。"],
      ["プラグインの評価", "ゲームを数回起動すると星5つの評価ウィンドウが表示され、同じフォームは設定（「プラグインを評価」）からも開けます。レビューは任意です。フォームはお使いの言語でブラウザに開き、そこで「送信」を押すまで何も送られません。"],
      ["不具合の修正", "衛星からの出発がその衛星に向かって噴射しなくなりました。観光客の依頼に報酬が表示されます。押せないままの回収ボタンが直ります。デバッグはゲーム起動時にオフになります。打ち上げ窓が計算済みのときに、経路タブでウィンドウの表示が崩れる不具合を直しました。"],
    ],
    ckanH: 'CKAN で',
    ckanP: 'Kerb Navigator は CKAN に登録されています。CKAN クライアントで名前を検索して導入でき、更新もそこで届きます。',
    aiH: 'AI に聞く',
    aiP: 'ウィンドウ上部の AI ボタンは、ゲーム内の数値 (機体、天体、ルート) を入れた質問文を作ります。「AI 用にコピー」はテキストをクリップボードに入れるだけで、好きな AI チャットに貼り付けられます。「質問する」は、OpenAI 互換 API を持つサービスの自分のキーを使い、ウィンドウ内に回答を表示します。',
    aiNet: 'MOD がネットワークを使うのはこれだけです。サービスのアドレス、モデル、キーを入力して注意書きに同意するまで何も送信しません。その後は「質問する」を押すたびに、指定したアドレスにだけ HTTPS で、質問、添付したデータ (機体名は含まない)、モデル名、キーを送ります。MOD 作者には何も届きません。他の MOD はキーを読めるため、利用上限を付けた専用のキーを使ってください。',
    note: '<strong>初期バージョンです。</strong>複雑なマニューバの前にはセーブし、機体から目を離さないでください。',
    h2help: 'ヘルプとフィードバック',
    bugH: '不具合やアイデアがありますか？',
    bugP: `<a href="${ISSUES}">GitHub</a> で issue を作成してください。不具合の報告には、ゲームフォルダの <code>KSP.log</code> にある <code>[KerbNavigator]</code> の行を添付してください。`,
    buildH: 'ソースからビルド',
    buildP: `.NET SDK とインストール済みの KSP 1.12.5 が必要です。ビルド手順は <a href="${README}">README</a> にあります。`,
    navSupport: '応援', coffeeBtn: 'コーヒーをごちそうする', supportH: '作者を応援する',
    supportP: 'Kerb Navigator は無料です。役に立ったら、作者にコーヒーをごちそうしてもらえると嬉しいです。',
    license: `Kerb Navigator は <a href="${LICENSE}">GNU GPL v3.0</a> のもとで配布されています。`,
    trademark: 'Kerbal Space Program は権利者の商標です。Kerb Navigator は非公式のファン MOD であり、Squad、Intercept Games、Take-Two とは関係ありません。',
    info: '概要',
    tag: 'ナビゲーション MOD',
    short: '飛行の計画から実行までをひとつのウィンドウで。機体、Δv ルート、打ち上げウィンドウ、オートパイロット付きマニューバ、天体アトラス。',
    tiles: ['機体の検索と整理', 'ノードと自動操縦', 'ウィンドウまでの時間', 'Δv を段階ごとに', '受注中の契約を一覧', 'ゲーム内の全天体'],
    details: 'MOD 情報',
    facts: ['ライセンス', 'ゲームのバージョン', '作者', 'MOD のバージョン', 'ソースコード', '対応言語数', 'MOD を応援', '依存関係'],
    noDeps: "必須: HarmonyKSP<br>任意: Breaking Ground", toTop: 'ページ上部へ',
    privacy: '訪問数は GoatCounter で匿名に集計しています。Cookie も個人情報も使いません。',
  },
  zh: {
    title: 'Kerb Navigator - 适用于 KSP 1.12.5 的规划与自动驾驶窗口',
    desc: 'Kerb Navigator 是 Kerbal Space Program 1.12.5 的模组：载具查找、Δv 航线规划、发射窗口、带自动驾驶的机动节点和天体图鉴，全部集中在一个窗口里。',
    navInstall: '安装', navHelp: '帮助',
    download: '下载',
    h2tabs: '六个标签页，一个窗口',
    tab1: '你的载具列表，支持搜索、跳转到载具，以及清理残骸和旧存档。',
    tab2: 'Δv 规划器：为天体之间的航线逐步估算成本，并考虑发射窗口。适用于原版星系和行星包：行星包中天体的数值根据你的游戏计算得出。',
    tab3: '带倒计时的发射窗口：下一次转移何时开启、需要多少代价。',
    tab4: "机动节点及其执行，以及起飞、着陆、漫游车、直升机、飞机、交会和对接的自动驾驶。在生涯和科学模式中，功能随科技树解锁。",
    tab5: '天体参考：从你的游戏中读取的参数、每个天体的简短介绍，以及“已访问”标记。',
    tab6: '已接受的合同列表：名称和资金奖励，点击查看全文，支持按词搜索和已结束合同的存档。',
    alt: (n) => `${n} 标签页`,
    h2lang: '使用你的语言',
    l1h: '十种语言',
    l1p: '用窗口标题栏中的按钮切换语言：英语、俄语、波兰语、德语、法语、西班牙语、意大利语、葡萄牙语、日语和中文。界面切换的同时，每个标签页的帮助也会一起切换。',
    l1alt: 'Kerb Navigator 的语言菜单',
    l2h: '每个标签页都有帮助',
    l2p: '标题栏中的“?”按钮会打开当前标签页的说明：它显示什么、如何读取数字，以及每个控件的作用。帮助提供全部十种语言。',
    l2alt: '内置帮助',
    h2install: '安装',
    byHand: '手动安装',
    s1: `从 <a href="${REL}">Releases</a> 下载 <code>KerbNavigator-&lt;版本&gt;.zip</code>。`,
    s2: '把压缩包中的 <code>GameData/KerbNavigator</code> 文件夹复制到游戏的 <code>GameData</code> 文件夹中。',
    s3: `必需：安装 <a href="${HARMONY}">HarmonyKSP</a> (<code>GameData/000_Harmony</code>)。Kerb Navigator 离不开它，请在首次启动前把它放进 <code>GameData</code>。`,
    s4: "可选：Breaking Ground 扩展包。只有直升机自动驾驶需要它（旋翼是其部件）；探测车、飞机及其他功能无需它。",
    navNews: "版本 %V 有什么新内容？", newsH: "版本 %V 更新内容",
    news: [
      ["飞机自动驾驶", "适用于喷气机：起飞，保持高度、航向和速度，按航线飞行，在跑道着陆，进近不理想时复飞。“载具”→“飞机”。"],
      ["直升机自动驾驶", "适用于共轴直升机和主旋翼加尾桨的布局：起转、起飞、悬停、最高 50 m/s 的航点飞行和着陆。失去信号时减速并降落，还会检查坡度和水面。需要 Breaking Ground。"],
      ["在地面选航点", "漫游车、直升机和飞机都可用：按“在地面上选”，每点一次地面就增加一个航点。直升机也可以选屋顶。"],
      ["发射窗口", "每一行显示最近的窗口；如果一年内有至少省 300 m/s 的窗口，下方会出现第二行。下一个窗口一行显示减速量，从卫星出发按放置节点的同一方案计算。"],
      ["路线与起飞", "卫星到卫星的直接转移现在计入大气制动，进入速度很高时旁边显示发动机代价。起飞会抛掉燃尽的固体助推器，低于 20 m/s 的变轨道面会跳过。稀薄大气（低于 1 kPa）不再视为制动，如果一年内有比最近窗口更省的窗口，路线表格下方会给出提示。"],
      ["评价插件", "启动游戏几次后会出现带五颗星的评分窗口，同一表单也可从设置（“评价插件”）打开。评论可选：表单会以您的语言在浏览器中打开，点击“提交”之前不会发送任何内容。"],
      ["修复", "从卫星出发不再朝它本身点火。观光合同会显示报酬。卡住的回收按钮恢复可用。调试模式在游戏启动时关闭。发射窗口已算出时，路线标签页不再使插件窗口显示错乱。"],
    ],
    ckanH: '通过 CKAN',
    ckanP: 'Kerb Navigator 已收录于 CKAN：在 CKAN 客户端中按名称搜索安装，更新也在那里获取。',
    aiH: '询问 AI',
    aiP: '窗口顶部的 AI 按钮会用游戏中的数据（载具、天体、航线）组成一个问题。“复制给 AI”只把文本放进剪贴板，可粘贴到任意 AI 聊天。“提问”用你自己的密钥（服务需兼容 OpenAI API）在窗口内给出回答。',
    aiNet: '这是模组唯一的联网功能。在你填写服务地址、模型和密钥并接受警告之前，不会发送任何内容。之后每按一次“提问”，仅通过 HTTPS 向你指定的地址发送：你的问题、附带的数据（不含载具名称）、模型名称和密钥。模组作者收不到任何内容。其他已安装的模组可以读取密钥，请使用带消费上限的单独密钥。',
    note: '<strong>早期版本。</strong>执行复杂机动前请先存档，并留意你的载具。',
    h2help: '帮助与反馈',
    bugH: '发现错误或有想法？',
    bugP: `请在 <a href="${ISSUES}">GitHub</a> 上提交 issue。报告错误时，请附上游戏文件夹中 <code>KSP.log</code> 里带有 <code>[KerbNavigator]</code> 的行。`,
    buildH: '从源代码构建',
    buildP: `需要 .NET SDK 和已安装的 KSP 1.12.5。构建步骤见 <a href="${README}">README</a>。`,
    navSupport: '支持', coffeeBtn: '请作者喝杯咖啡', supportH: '支持作者',
    supportP: 'Kerb Navigator 是免费的。如果它对你有帮助，可以请作者喝杯咖啡。',
    license: `Kerb Navigator 以 <a href="${LICENSE}">GNU GPL v3.0</a> 许可发布。`,
    trademark: 'Kerbal Space Program 是其权利人的商标。Kerb Navigator 是非官方的玩家模组，与 Squad、Intercept Games 和 Take-Two 无关。',
    info: '介绍',
    tag: '导航模组',
    short: '一个窗口，从规划飞行到执行飞行：载具、Δv 航线、发射窗口、带自动驾驶的机动和天体图鉴。',
    tiles: ['查找和清理载具', '节点与自动驾驶', '发射窗口倒计时', '逐步估算 Δv', '随时查看已接合同', '游戏中的所有天体'],
    details: '模组信息',
    facts: ['许可证', '游戏版本', '作者', '模组版本', '源代码', '语言数量', '支持模组', '依赖'],
    noDeps: "必需：HarmonyKSP<br>可选：Breaking Ground", toTop: '回到顶部',
    privacy: '访问量通过 GoatCounter 匿名统计：不使用 Cookie，也不收集个人信息。',
  },
};

const icon = (d) => `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${d}</svg>`;
const TABS = [
  ['spacecrafts', 'Spacecrafts Finder', 'tab1', 'Spacecrafts', icon('<circle cx="10.5" cy="10.5" r="6.5"/><path d="M15.5 15.5 21 21"/>')],
  ['maneuvers', 'Maneuvers', 'tab4', 'Maneuvers', icon('<path d="M12 3c4 3 5 8 3 13H9C7 11 8 6 12 3Z"/><circle cx="12" cy="10" r="1.8"/><path d="m9 13-3 4v2l3-2m6-4 3 4v2l-3-2M12 19v2"/>')],
  ['windows', 'Window Finder', 'tab3', 'Windows', icon('<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3.5 2"/>')],
  ['path', 'Path Finder', 'tab2', 'Path Finder', icon('<circle cx="5" cy="18" r="2.5"/><circle cx="19" cy="6" r="2.5"/><path d="M7.5 17C15 17 9 7 16.5 6.5"/>')],
  ['contracts', 'Contracts', 'tab6', 'Contracts', icon('<path d="M6 3h9l4 4v14H6Z"/><path d="M9 11h7M9 15h7M9 7h4"/>')],
  ['atlas', 'Atlas', 'tab5', 'Atlas', icon('<circle cx="12" cy="12" r="6"/><ellipse cx="12" cy="12" rx="11" ry="3.5" transform="rotate(-20 12 12)"/>')],
];

// Ракета на баннере: свой рисунок.
const ROCKET = `<svg class="art" viewBox="0 0 420 300" aria-hidden="true">
      <ellipse cx="210" cy="190" rx="190" ry="62" fill="none" stroke="#ffd36b" stroke-width="1.6" stroke-dasharray="3 7" transform="rotate(-14 210 190)"/>
      <path d="M70 232C90 130 170 70 268 62" fill="none" stroke="#ffd36b" stroke-width="3" stroke-linecap="round"/>
      <path d="m255 50 20 11-17 15" fill="none" stroke="#ffd36b" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"/>
      <g transform="translate(300 128) rotate(24)">
        <path d="M0-92C22-68 26-40 24 52h-48C-26-40-22-68 0-92Z" fill="#eef2f8"/>
        <circle cy="-38" r="10" fill="#5ec4ff" stroke="#7d8aa0" stroke-width="3"/>
        <rect x="-24" y="6" width="48" height="11" fill="#e0662b"/>
        <path d="M-24 20-44 66l20-8Zm48 0 20 46-20-8Z" fill="#c9501d"/>
        <path d="M-13 52h26l7 18h-40Z" fill="#7d8aa0"/>
        <path d="M-12 72c4 20 8 30 12 44 4-14 8-24 12-44Z" fill="#ffb23e"/>
      </g>
    </svg>`;

// Названия вкладок на языке окна (2026-12-17), как в игре (Ui/TabNames.cs): порядок как у TABS. Английская страница
// остаётся с прежними подписями: длинное название в карточке и короткое на плашке.
const NAMES = {
  ru: ['Поиск кораблей', 'Манёвры', 'Окна запуска', 'Маршруты', 'Контракты', 'Атлас'],
  pl: ['Szukaj statków', 'Manewry', 'Okna startowe', 'Trasy', 'Kontrakty', 'Atlas'],
  de: ['Raumschiffe', 'Manöver', 'Startfenster', 'Routen', 'Verträge', 'Atlas'],
  fr: ['Vaisseaux', 'Manœuvres', 'Fenêtres de tir', 'Trajets', 'Contrats', 'Atlas'],
  es: ['Naves', 'Maniobras', 'Ventanas', 'Rutas', 'Contratos', 'Atlas'],
  it: ['Veicoli', 'Manovre', 'Finestre', 'Percorsi', 'Contratti', 'Atlante'],
  pt: ['Naves', 'Manobras', 'Janelas', 'Rotas', 'Contratos', 'Atlas'],
  ja: ['機体検索', 'マニューバ', '打ち上げ窓', '経路', '契約', 'アトラス'],
  zh: ['载具查找', '机动', '发射窗口', '路线', '合同', '图集'],
};

const ONERR = `onerror="this.closest('.tab').classList.add('noshot');this.closest('figure').remove()"`;

function page(code) {
  const t = T[code];
  const home = code === 'en';
  const up = home ? '' : '../';
  // Снимок языка, а если такого файла нет (папки языка или одного снимка), английский.
  const shot = (file) => (existsSync(join(root, 'img', code, `${file}.png`)) ? code : 'en');

  const alternates = LANGS.filter(([c]) => c !== code)
    .map(([c]) => `  <link rel="alternate" hreflang="${c}" href="${c === 'en' ? up || './' : `${up}${c}/`}">`)
    .join('\n');
  const menu = LANGS.map(([c, name]) => {
    const href = c === 'en' ? up || './' : `${up}${c}/`;
    return `        <li><a href="${href}" hreflang="${c}"${c === code ? ' aria-current="true"' : ''}>${name}</a></li>`;
  }).join('\n');
  const name = LANGS.find(([c]) => c === code)[1];
  const tabs = TABS.map(([file, enTitle, key], i) => { const title = NAMES[code] ? NAMES[code][i] : enTitle; return `        <article class="tab" id="mod-${file}">
          <div>
            <h3>${title}</h3>
            <p>${t[key]}</p>
          </div>
          <figure class="shot"><img src="${up}img/${shot(file)}/${file}.png" alt="${t.alt(title)}" loading="lazy" ${ONERR}></figure>
        </article>
`; }).join('\n');

  const tiles = TABS.map(([file, , , enLabel, svg], i) => { const label = NAMES[code] ? NAMES[code][i] : enLabel; return `        <li><a href="#mod-${file}">${svg}<span><b>${label}</b><small>${t.tiles[i]}</small></span></a></li>`; }).join('\n');
  const values = [
    'GPL-3.0', '1.12.5', '<a href="https://github.com/SergiuszPi">SergiuszPi</a>', VERSION,
    `<a href="${REPO}">KerbNavigator</a>`, LANGS.length, `<a class="btn coffee" href="${COFFEE}"><span aria-hidden="true">&#9749;</span> ${t.coffeeBtn}</a> <a class="btn rate" href="${rateUrl(code)}"><span aria-hidden="true">&#9733;</span> ${RATE_BTN[code]}</a>`, t.noDeps,
  ];
  const facts = t.facts.map((k, i) => `            <div><dt>${k}</dt><dd>${values[i]}</dd></div>`).join('\n');
  const panes = [['info', t.info], ['news', t.navNews.replace('%V', VERSION)], ['install', t.navInstall], ['ai', t.aiH], ['help', t.navHelp], ['details', t.details]];

  return `<!DOCTYPE html>
<html lang="${code}">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>${t.title}</title>
  <meta name="description" content="${t.desc}">
${alternates}
  <link rel="icon" type="image/svg+xml" href="${up}img/icon.svg">
  <link rel="stylesheet" href="${up}style.css">
</head>
<body>
<header class="top">
  <div class="wrap">
    <a class="brand" href="#" aria-label="Kerb Navigator" title="Kerb Navigator"><img src="${up}img/icon.svg" alt="" width="30" height="30"><span>KSP 1.12.5</span></a>
    <nav>
      <a class="support-link" href="${rateUrl(code)}"><span aria-hidden="true">&#9733;</span> ${RATE_BTN[code]}</a>
      <a class="support-link" href="${COFFEE}"><span aria-hidden="true">&#9749;</span> ${t.navSupport}</a>
    </nav>
    <details class="langs">
      <summary>${name}</summary>
      <ul>
${menu}
      </ul>
    </details>
  </div>
</header>

<main>
  <div class="banner">
    ${ROCKET}
    <div class="wrap">
      <ul class="strip">
${tiles}
      </ul>
      <p class="eyebrow">Kerbal Space Program &bull; ${t.tag}</p>
      <p class="big" aria-hidden="true">KERB<br><span>NAVIGATOR</span></p>
    </div>
  </div>

  <div class="wrap">
    <div class="titlebar">
      <div>
        <h1>Kerb Navigator</h1>
        <p>${t.short}</p>
      </div>
      <div class="actions">
        <a class="btn rate" href="${rateUrl(code)}"><span aria-hidden="true">&#9733;</span> ${RATE_BTN[code]}</a>
        <a class="btn" href="${REL}">${t.download}</a>
      </div>
    </div>

    <div class="pane">
${panes.map(([id, label], i) => `      <input type="radio" name="pane" id="pane-${id}"${i ? '' : ' checked'}><label for="pane-${id}">${label}</label>`).join('\n')}

      <div class="p p-info">
    <section id="tabs">
      <h2>${t.h2tabs}</h2>
      <div class="tabs">

${tabs}
      </div>
    </section>

    <section id="languages">
      <h2>${t.h2lang}</h2>
      <div class="tabs">
        <article class="tab">
          <div>
            <h3>${t.l1h}</h3>
            <p>${t.l1p}</p>
          </div>
          <figure class="shot small"><img src="${up}img/languages.png" alt="${t.l1alt}" loading="lazy" ${ONERR}></figure>
        </article>
        <article class="tab">
          <div>
            <h3>${t.l2h}</h3>
            <p>${t.l2p}</p>
          </div>
          <figure class="shot"><img src="${up}img/${shot('help')}/help.png" alt="${t.l2alt}" loading="lazy" ${ONERR}></figure>
        </article>
      </div>
    </section>

      </div>

      <div class="p p-news">
    <section id="news">
      <h2>${t.newsH.replace("%V", VERSION)}</h2>
      <div class="cols">
${t.news.map(([h, p]) => `        <div class="card">
          <h3>${h}</h3>
          <p>${p}</p>
        </div>`).join('\n')}
      </div>
    </section>
      </div>

      <div class="p p-install">
    <section id="install">
      <h2>${t.h2install}</h2>
      <div class="cols">
        <div class="card">
          <h3>${t.byHand}</h3>
          <ol class="steps">
            <li>${t.s1}</li>
            <li>${t.s2}</li>
            <li>${t.s3}</li>
            <li>${t.s4}</li>
          </ol>
        </div>
        <div class="card">
          <h3>${t.ckanH}</h3>
          <p>${t.ckanP}</p>
        </div>
      </div>
      <div class="note">${t.note}</div>
    </section>

      </div>

      <div class="p p-ai">
    <section id="ai">
      <h2>${t.aiH}</h2>
      <div class="tabs">
        <article class="tab">
          <div class="stack">
            <div class="card">
              <p>${t.aiP}</p>
            </div>
            <div class="card">
              <p>${t.aiNet}</p>
            </div>
          </div>
          <figure class="shot"><img src="${up}img/${shot('ai')}/ai.png" alt="${t.aiH}" loading="lazy" ${ONERR}></figure>
        </article>
      </div>
    </section>

      </div>

      <div class="p p-help">
    <section id="help">
      <h2>${t.h2help}</h2>
      <div class="cols">
        <div class="card">
          <h3>${t.bugH}</h3>
          <p>${t.bugP}</p>
        </div>
        <div class="card">
          <h3>${t.buildH}</h3>
          <p>${t.buildP}</p>
        </div>
      </div>
    </section>

    <section class="support" id="support">
      <div>
        <h2>${t.supportH}</h2>
        <p>${t.supportP}</p>
      </div>
      <a class="btn coffee" href="${COFFEE}"><span aria-hidden="true">&#9749;</span> ${t.coffeeBtn}</a>
    </section>
      </div>

      <div class="p p-details">
        <section>
          <h2>${t.details}</h2>
          <dl>
${facts}
          </dl>
        </section>
      </div>
    </div>
  </div>
  <a class="up" href="#" aria-label="${t.toTop}" title="${t.toTop}">&#8593;</a>
</main>

<footer>
  <div class="wrap">
    <p>${t.license}</p>
    <p>${t.trademark}</p>
    <p>${t.privacy}</p>
  </div>
</footer>
<script>
// Разделы лежат на вкладках, и в скрытый браузер не прокручивает: сначала включается его вкладка. Так работают и плашки
// на баннере, и старые ссылки вида #install. Кнопка «вверх» видна, когда страница прокручена.
{
  const show = (hash) => {
    const el = /^#[\\w-]+$/.test(hash) && document.querySelector(hash);
    const pane = el && el.closest('.p');
    if (!pane) return;
    document.getElementById(pane.classList[1].replace('p-', 'pane-')).checked = true;
    el.scrollIntoView();
  };
  for (const a of document.querySelectorAll('.strip a')) {
    a.addEventListener('click', (e) => { e.preventDefault(); show(a.getAttribute('href')); });
  }
  addEventListener('hashchange', () => show(location.hash));
  show(location.hash);
  const up = document.querySelector('.up');
  const toggle = () => up.classList.toggle('on', scrollY > 400);
  addEventListener('scroll', toggle, { passive: true });
  toggle();
}
</script>
<!-- 2026-12-09: счётчик посещений GoatCounter (без cookie и личных данных), аккаунт kerbnavigator; о нём сказано в подвале -->
<script data-goatcounter="https://kerbnavigator.goatcounter.com/count" async src="https://gc.zgo.at/count.js"></script>
</body>
</html>
`;
}

// Фон первого экрана: web/img/space.svg. Рисуется здесь, а не лежит файлом, чтобы его можно было переделать и пересобрать
// (2026-12-04). Рисунок свой: звёзды, три планеты, кольцевая планета в духе значка мода и космонавт, нарисованный с нуля.
// Ничего из файлов игры и ничего от Squad здесь нет: на странице сказано, что мод неофициальный.
function spaceSvg() {
  // Детерминированные звёзды: страница пересобирается без случайных изменений в git.
  let seed = 20261204;
  const rnd = () => {
    seed = (seed + 0x6d2b79f5) | 0;
    let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
  let stars = '';
  for (let i = 0; i < 230; i++) {
    const x = (rnd() * 1600).toFixed(1);
    const y = (rnd() * 520).toFixed(1);
    const r = (0.4 + rnd() * rnd() * 1.6).toFixed(2);
    const o = (0.25 + rnd() * 0.75).toFixed(2);
    stars += `<circle cx="${x}" cy="${y}" r="${r}" fill="#fff" opacity="${o}"/>`;
  }
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1600 520" preserveAspectRatio="xMaxYMid slice">
  <defs>
    <radialGradient id="sky" cx="75%" cy="45%" r="85%">
      <stop offset="0" stop-color="#1b2a52"/>
      <stop offset="0.55" stop-color="#0d1530"/>
      <stop offset="1" stop-color="#070b1a"/>
    </radialGradient>
    <radialGradient id="blue" cx="35%" cy="30%" r="75%">
      <stop offset="0" stop-color="#9fd4ff"/>
      <stop offset="0.5" stop-color="#4f9be6"/>
      <stop offset="1" stop-color="#1e4a8a"/>
    </radialGradient>
    <radialGradient id="red" cx="35%" cy="30%" r="80%">
      <stop offset="0" stop-color="#ffb27a"/>
      <stop offset="0.55" stop-color="#d9622b"/>
      <stop offset="1" stop-color="#7a2a12"/>
    </radialGradient>
    <radialGradient id="teal" cx="30%" cy="25%" r="85%">
      <stop offset="0" stop-color="#5fd0c0"/>
      <stop offset="0.55" stop-color="#1f7f86"/>
      <stop offset="1" stop-color="#0c3a4d"/>
    </radialGradient>
    <radialGradient id="moon" cx="35%" cy="30%" r="80%">
      <stop offset="0" stop-color="#e3e6ee"/>
      <stop offset="1" stop-color="#7d8396"/>
    </radialGradient>
    <radialGradient id="glow" cx="50%" cy="50%" r="50%">
      <stop offset="0.7" stop-color="#5ec4ff" stop-opacity="0.35"/>
      <stop offset="1" stop-color="#5ec4ff" stop-opacity="0"/>
    </radialGradient>
    <linearGradient id="visor" x1="0" y1="0" x2="1" y2="1">
      <stop offset="0" stop-color="#5b7bd0"/>
      <stop offset="1" stop-color="#10183a"/>
    </linearGradient>
    <clipPath id="upper"><rect x="-300" y="-300" width="600" height="300"/></clipPath>
    <clipPath id="lower"><rect x="-300" y="0" width="600" height="300"/></clipPath>
  </defs>
  <rect width="1600" height="520" fill="url(#sky)"/>
  ${stars}
  <g fill="none" stroke="#5ec4ff" stroke-opacity="0.14" stroke-width="1.2">
    <ellipse cx="1300" cy="250" rx="520" ry="150" transform="rotate(-8 1300 250)"/>
    <ellipse cx="1300" cy="250" rx="360" ry="100" transform="rotate(-8 1300 250)"/>
  </g>

  <!-- большая бирюзовая планета в правом нижнем углу -->
  <circle cx="1500" cy="560" r="215" fill="url(#glow)"/>
  <circle cx="1500" cy="560" r="190" fill="url(#teal)"/>
  <g clip-path="circle(190px at 1500px 560px)" fill="#fff" opacity="0.12">
    <ellipse cx="1480" cy="420" rx="230" ry="9"/>
    <ellipse cx="1500" cy="455" rx="250" ry="14"/>
  </g>

  <!-- планета с кольцом, как на значке мода -->
  <g transform="translate(1290 150) rotate(-18)">
    <g clip-path="url(#upper)"><ellipse rx="128" ry="34" fill="none" stroke="#d9d9e6" stroke-opacity="0.7" stroke-width="5"/></g>
    <circle r="74" fill="url(#blue)"/>
    <ellipse cx="-8" cy="-10" rx="70" ry="6" fill="#fff" opacity="0.1"/>
    <ellipse cx="-4" cy="18" rx="72" ry="8" fill="#0b2f66" opacity="0.18"/>
    <g clip-path="url(#lower)"><ellipse rx="128" ry="34" fill="none" stroke="#d9d9e6" stroke-opacity="0.95" stroke-width="5"/></g>
  </g>

  <!-- красная планета и луна -->
  <circle cx="930" cy="410" r="40" fill="url(#red)"/>
  <ellipse cx="930" cy="400" rx="40" ry="4" fill="#fff" opacity="0.12"/>
  <circle cx="1090" cy="82" r="17" fill="url(#moon)"/>
  <circle cx="1084" cy="78" r="3.5" fill="#6d7386" opacity="0.5"/>
  <circle cx="1097" cy="90" r="2.2" fill="#6d7386" opacity="0.5"/>

  <!-- космонавт: свой рисунок, белый скафандр с оранжевой отделкой -->
  <g transform="translate(1085 300) rotate(-16) scale(1.35)">
    <rect x="-30" y="-8" width="14" height="46" rx="6" fill="#c9cfdc" transform="rotate(8 -23 15)"/>
    <rect x="-22" y="4" width="14" height="34" rx="7" fill="#e8ecf4" transform="rotate(-64 -15 10)"/>
    <rect x="-24" y="-12" width="48" height="56" rx="18" fill="#f1f3f8"/>
    <rect x="-12" y="2" width="24" height="16" rx="4" fill="#ff8a3d"/>
    <circle cx="-5" cy="10" r="2.4" fill="#fff"/><circle cx="5" cy="10" r="2.4" fill="#5ec4ff"/>
    <rect x="9" y="-2" width="14" height="34" rx="7" fill="#e8ecf4" transform="rotate(36 16 15)"/>
    <circle cx="28" cy="36" r="6" fill="#ff8a3d"/>
    <rect x="-18" y="40" width="15" height="34" rx="7" fill="#e8ecf4" transform="rotate(10 -10 42)"/>
    <rect x="3" y="40" width="15" height="34" rx="7" fill="#e8ecf4" transform="rotate(-14 10 42)"/>
    <rect x="-22" y="68" width="19" height="11" rx="5" fill="#ff8a3d" transform="rotate(10 -12 70)"/>
    <rect x="3" y="68" width="19" height="11" rx="5" fill="#ff8a3d" transform="rotate(-14 12 70)"/>
    <circle cx="0" cy="-30" r="30" fill="#f7f8fb"/>
    <ellipse cx="2" cy="-30" rx="22" ry="19" fill="url(#visor)"/>
    <ellipse cx="-6" cy="-37" rx="8" ry="4" fill="#fff" opacity="0.45" transform="rotate(-24 -6 -37)"/>
    <rect x="-3" y="-64" width="6" height="12" rx="3" fill="#ff8a3d"/>
  </g>
</svg>
`;
}

for (const [code] of LANGS) {
  const dir = code === 'en' ? root : join(root, code);
  mkdirSync(dir, { recursive: true });
  writeFileSync(join(dir, 'index.html'), page(code), 'utf8');
}
mkdirSync(join(root, 'img'), { recursive: true });
writeFileSync(join(root, 'img', 'space.svg'), spaceSvg(), 'utf8');
console.log(`Страниц: ${LANGS.length}, фон: img/space.svg`);
