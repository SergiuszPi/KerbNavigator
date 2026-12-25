using System.Collections.Generic;
using KerbNavigator.Ui;

namespace KerbNavigator.PathFinder.Ui
{
    /// <summary>
    /// Текст справки на десяти языках.
    /// <para>
    /// Пишется БЕЗ приукрашивания: где точность хуже - так и сказано. Игрок,
    /// спланировавший миссию по завышенному числу, потеряет корабль, и «мы не
    /// уточнили» будет плохим оправданием.
    /// </para>
    /// <para>
    /// Русская версия - исходная и самая подробная. Остальные короче, но
    /// содержат то же самое: справка выигрывает от плотности.
    /// </para>
    /// </summary>
    public static class HelpText
    {
        public struct Section
        {
            public readonly string Title;
            public readonly string Body;

            public Section(string title, string body)
            {
                Title = title;
                Body = body;
            }
        }

        public static Section[] Sections
        {
            get
            {
                Section[] found;
                return ByLang.TryGetValue(Strings.Current, out found)
                    ? found
                    : ByLang[Lang.English];
            }
        }

        private static readonly Dictionary<Lang, Section[]> ByLang =
            new Dictionary<Lang, Section[]>
        {
            { Lang.Russian, new[] {
                new Section("Что делает плагин",
                    "Считает, во сколько обойдётся перелёт, и разбивает цену на этапы: "
                    + "взлёт, отлётный манёвр, торможение для захвата, посадка. Выберите "
                    + "откуда и куда - увидите цену каждого шага и полную сумму.\n\n"
                    + "Главное его время - когда ракета ещё проектируется. В ангаре сразу "
                    + "видно, хватает ли запаса на задуманное и на каком этапе он кончится.\n\n"
                    + "В полёте показывает то же самое от текущего места: пройденные этапы "
                    + "отмечены зелёным, а «Итого» отвечает, сколько осталось отсюда.\n\n"
                    + "Работает с любым планетным паком: массы, орбиты и рельеф читаются "
                    + "прямо из вашей игры."),
                new Section(global::KerbNavigator.Launch.TravelHelp.ModesTitle(Lang.Russian), global::KerbNavigator.Launch.TravelHelp.Modes(Lang.Russian)),
                new Section(global::KerbNavigator.Launch.TravelHelp.IncludedTitle(Lang.Russian), global::KerbNavigator.Launch.TravelHelp.Included(Lang.Russian)),
                new Section("Чего плагин не делает",
                    "Не учитывает гравитационные манёвры: перелёт к Jool через Eve заметно "
                    + "дешевле показанного.\n\n"
                    + "Даты сам не выбирает: перелёт между планетами считается по ближайшему окну запуска, которое ищет вкладка «Окна запуска»."),
                new Section("Что делают галочки",
                    "Взлёт - маршрут начинается с поверхности. Снимите, если корабль или "
                    + "станция уже на орбите.\n\n"
                    + "Посадка - маршрут заканчивается на поверхности цели, а не на низкой "
                    + "орбите. У остановки своя отдельная галочка, см. ниже.\n\n"
                    + "Аэроторможение - торможение об атмосферу вместо двигателя. Работает "
                    + "только у тел с атмосферой и только при движении вниз.\n\n"
                    + "Возврат - считать обратный путь. Он возвращается туда же, откуда "
                    + "стартовали: был взлёт - будет и посадка."),
                new Section("Сумма выделенных этапов",
                    "Щёлкните по строкам таблицы - они подсветятся, а под таблицей появится их сумма. "
                    + "Повторный щелчок снимает строку, «×» - всё сразу. Щелчок по заголовку «Обратный "
                    + "путь» выделяет весь обратный путь: видно, сколько Δv оставить на возвращение.\n\n"
                    + "Складывается ровно то, что написано в выделенных строках: диапазон - от и до, "
                    + "строка «аэро» - вместе с коррекцией наклонения, у начатого подъёма - его остаток, "
                    + "у пройденных этапов - план, а не факт.\n\n"
                    + "Выделение - черновик: в сохранение не пишется и снимается, как только меняется "
                    + "маршрут. Окна запуска меняют только числа, и сумма идёт вслед за ними."),
                new Section("Учитывать пройденное (в полёте)",
                    "В полёте плагин смотрит, где корабль сейчас, и помечает выполненные "
                    + "этапы зелёным. Из таблицы они не пропадают - без них не видно, из "
                    + "чего состоит полёт, - но в «Итого» больше не входят. Число внизу "
                    + "отвечает на вопрос: сколько осталось отсюда.\n\n"
                    + "Снимите галочку - и «Итого» снова считает весь маршрут от старта до "
                    + "возврата. Это то, ради чего плагин нужен в ангаре: сколько Δv "
                    + "закладывать в ракету.\n\n"
                    + "Различаются только поверхность и орбита. Пока вы идёте по переходной "
                    + "траектории, отлётный манёвр числится предстоящим, хотя он уже сделан: "
                    + "порог, где кончается низкая орбита, пришлось бы взять с потолка.\n\n"
                    + "Обратный путь распознаётся как прямой. Вернулись на орбиту старта - "
                    + "плагин посчитает, что вам ещё лететь: одну и ту же орбиту маршрут "
                    + "проходит дважды, и отличить их не по чему. Ошибка всегда в одну "
                    + "сторону - остаток показан с запасом, а не меньше настоящего.\n\n"
                    + "Если плагин ошибся - щёлкните по строке в таблице правой кнопкой мыши, и всё до неё включительно будет помечено пройденным. Повторный правый щелчок по той же строке возвращает автоматику, так что испортить ничего нельзя. Левый щелчок по строке - для суммы этапов, см. выше.\n\nПосадки плагин запоминает и хранит вместе с кораблём в сохранении: именно факт посадки отличает орбиту по дороге туда от неё же по дороге обратно, а по состоянию корабля они неразличимы. У полёта, начатого до установки мода, такой записи нет - там пометьте вручную.\n\n"
                    + "У пройденных этапов вместо слова «пройдено» стоит фактический расход - сколько Δv ушло на самом деле. Он считается интегрированием тяги двигателей, а не убылью запаса: сброшенная ступень с остатком топлива уменьшила бы запас без единого прожига. Под «Итого» той же величиной идёт общий расход за полёт.\n\nЭтап считается, пока не начался следующий: отлётный манёвр закрывает взлёт, прилёт к телу открывает торможение для захвата, прожиг, уводящий перицентр под поверхность или в атмосферу, открывает посадку, отрыв от поверхности - взлёт. Всё между ними идёт в одну строку, сколько бы прожигов ни было и с какими угодно паузами: скругление - во взлёт, манёвры на орбите у цели - в захват. Пока следующий этап не начат, число растёт.\n\nЕсли начала этапа плагин не видел - маршрут составлен или изменён, когда этап был уже позади, - у него останется «пройдено». То же у строк, у которых нет своего начала: расход стоит в соседней. Общий итог при этом верен.\n\nСтрока «Израсходовано на перелёт» под таблицей - весь расход на перелёт, выбранный в «Откуда», «Остановка» и «Куда». Счёт идёт с первого прожига после этого выбора, галочки его не меняют. Прожиг при другом выборе начинает счёт заново.\n\nКнопка «Построить манёвр» внизу окна ставит узел следующего этапа, как в «Окнах запуска», и открывает «Манёвры»: переход к луне или планете, возврат с луны, скругление. На взлёте и посадке она бледная: узлов там нет."),
                new Section("Остановка по дороге",
                    "Маршрут можно провести через промежуточное тело: Kerbin → Mun → Minmus.\n\n"
                    + "Остановка предлагается только внутри ОДНОЙ системы - планеты и её "
                    + "спутников. Останавливаться у Ike по пути на Duna бессмысленно: Ike "
                    + "лежит внутри системы Duna, и попадают в него после прилёта.\n\n"
                    + "Обратный путь идёт прямо к старту, минуя остановки.\n\n"
                    + "Садиться ли на остановке - отдельная галочка рядом с её выбором. Пролететь мимо Муны и сесть на ней с последующим взлётом отличаются больше чем на тысячу Δv, и одной общей галочкой с конечной целью это не выразить. У тел без поверхности галочка не показывается."),
                new Section("Откуда берутся числа",
                    "Стоковые тела - значения выверены сообществом "
                    + "на тысячах реальных полётов.\n\n"
                    + "Тела планетных паков - расчёт по данным вашей игры: массы, орбиты и "
                    + "рельеф читаются из KSP напрямую, поэтому поддерживается любой пак.\n\n"
                    + "Если мод переразмерил систему (JNSQ, Sigma Dimensions), выверенные "
                    + "числа не применяются и всё считается заново."),
                new Section("Перелёт между планетами - по окну запуска",
                    "Отлёт к другой планете - одна строка, «Разгон на перелёт». Выход из сферы влияния и сам перелёт - один импульс у низкой орбиты: карта Δv делит его на две строки, но жгут его разом.\n\n"
                    + "Цены разгона и торможения берутся у окна запуска - того же, что показывает вкладка «Окна запуска»: старт с круговой орбиты 0° на высоте низкой орбиты (у Кербина 80 км), поворот плоскости - вместе с разгоном, торможение - на низкую орбиту цели. Поэтому диапазона у такого перелёта нет.\n\n"
                    + "Со спутника аппарат приходит к планете по вытянутой орбите: перицентр на низкой высоте. Скругляться незачем: разгон в перицентре меньше разгона окна на уже набранную скорость. У спутника Кербина или безатмосферной планеты строки захвата нет, разгон меньше на цену перехода к спутнику; у остальных захват на вытянутую орбиту остаётся строкой, а разгон меньше на долю «низкая ↔ вытянутая». Уход со спутника и этот разгон складываются в один импульс по ходу, атмосфера его не заменит, поэтому такой захват платный и с галочкой «Аэроторможение». К спутнику так же: торможение окна меньше на ту же долю, разгона с низкой орбиты нет.\n\n"
                    + "Окно - ближайшее. У обратного пути и следующих перелётов - первое окно после прилёта. Под таблицей подписано, по какому окну посчитан каждый перелёт и когда оно.\n\n"
                    + "Пока окно ищется - это доли секунды - или если окна нет, строки считаются по карте Δv, с коррекцией наклонения диапазоном.\n\nТак же, по окну своей пары, считается прямой перелёт между спутниками одной планеты (Муна → Минмус, Лейт → Тило).\n\nОтлёт со спутника к другой планете считается по тому же плану отлёта, что в «Окнах запуска»: первый разгон - в строке спутника, второй, если он есть, - в «Разгоне на перелёт». С аппаратом на орбите спутника отлёт считается с его орбиты, без него - с низкой круговой; с другой орбиты цена может быть другой. Пока план считается или если его нет, действует расчёт по карте. «?» рядом с аэроторможением говорит, где ноль не совсем верен."),
                new Section("Почему у торможения диапазон",
                    "«От и до» даёт коррекция наклонения, и своей строкой она больше не "
                    + "показывается - она свёрнута в торможение у того же тела.\n\n"
                    + "Так честнее. Плоскость, не выправленная в пути, никуда не девается: "
                    + "она приходит лишней скоростью на подлёте и целиком падает в цену "
                    + "захвата. Отдельная строка «0 – 2520» выглядела необязательной, и на "
                    + "торможение закладывали только нижнюю границу.\n\n"
                    + "Нижняя граница означает, что узел орбиты совпал с перелётом. У тел "
                    + "с большим наклонением - Мохо наклонён на 7° и вдобавок вытянут - "
                    + "этого почти не бывает, и закладывать надо верхнюю.\n\n"
                    + "Дешевле всего наклонение покупается в отлётном манёвре от дома: там "
                    + "оно складывается с разгоном векторно. Отдельная коррекция на "
                    + "солнечной орбите у Мохо обходится дороже, чем экономит на "
                    + "торможении.\n\n"
                    + "Внутри системы планеты путь выбирается по верхней границе: крюк "
                    + "через спутник с атмосферой, дешёвый без коррекции, но наклонённый, "
                    + "проигрывает прямому перелёту.\n\n"
                    + "Все остальные шаги - одно число."),
                new Section("Высота низкой орбиты",
                    "10 километров над атмосферой либо над рельефом - соглашение карты Δv.\n\n"
                    + "Для тел из модов рельеф берётся прямо из игры, и орбита может оказаться "
                    + "выше привычной. У Priax горы высотой 37 км при радиусе тела 74 км."),
                new Section("Атмосфера и вакуум: зачем подытоги",
                    "У двигателя удельный импульс в атмосфере ниже вакуумного примерно на "
                    + "треть, поэтому одно общее число ступени планировать не помогает.\n\n"
                    + "Стартовые ступени считайте по ASL и держите тяговооружённость выше 1.2, "
                    + "верхние - по вакууму. Так же раскладывается и запас ракеты, "
                    + "см. ниже.\n\n"
                    + "Запас ракеты считается по среде: ступени берутся в порядке работы, снизу вверх, и пока не закрыт атмосферный участок маршрута, идут по показателю у поверхности, дальше - по вакууму. Поэтому он может немного отличаться от числа, которое показывает игра. Ни показание игры, ни вакуумный итог для сравнения с маршрутом не годятся: первое занижает верхние ступени, второе завышает нижние. В космосе «У ракеты» - ровно число игры. Расчёт по среде остаётся для стартового стола, полёта в атмосфере и ангара, и у земли в нём берутся только взлёт или спуск прямо впереди. Воздух тоньше 1 кПа за атмосферу не идёт.\n\n"
                    + "Тяговооружённость на старте плагин теперь проверяет сам, а не только советует. Тяга стартовой ступени и масса ракеты есть в данных игры, а тяжесть берётся у того тела, откуда взлетаем, - поэтому проверка верна и для Муны. Ниже 1.2 появится предупреждение; ниже единицы - прямое: ракета не оторвётся, и разбивке для неё верить нельзя.\n\nУ ступени, которая работает прямо сейчас, берётся Δv при фактическом забортном давлении: это считает сама игра. На стартовом столе оно совпадает с показателем у земли, а на высоте уже почти вакуумное."),
                new Section("Что означает «оценка приближённая»",
                    "Маршрут проходит там, где карта Δv переходов не описывает: между двумя "
                    + "планетами минуя домашнюю, либо между телами на почти одинаковых "
                    + "орбитах.\n\nЧисло в таких случаях ЗАВЫШЕНО."),
                new Section("Точность",
                    "Перелёты, захваты и коррекции - около 1.5%: это чистая орбитальная "
                    + "механика.\n\n"
                    + "Подъём с поверхности - до 10% у мелких тел неправильной формы. "
                    + "Правильного числа тут не существует: оно зависит от ракеты, "
                    + "тяговооружённости и профиля выведения.\n\n"
                    + "Аэроторможение считается бесплатным. На практике нужны несколько "
                    + "проходов и коррекции - закладывайте запас. «двигателем N» рядом с нулём - столько стоило бы это торможение двигателем. Чем больше число, тем меньше можно надеяться на атмосферу: при высокой скорости входа одного прохода мало, держите запас в баках.\n\n"
                    + "Числа предполагают манёвр в правильной точке: захват и отлёт - в перицентре, подъём - с ранним наклоном. Выполненный иначе манёвр обходится дороже, иногда в полтора раза: торможение у границы сферы влияния вместо перицентра стоит примерно вдвое.\n\nПодъём с безатмосферного тела вдобавок недостижим в принципе. Указана Δv идеального горизонтального старта у самой поверхности - лететь так пришлось бы сквозь грунт. Хороший профиль тратит на 5–10% больше, а вертикальный подъём с последующим довыведением - примерно на треть."),
                new Section("Журнал полётов",
                    "Каждый завершённый этап дописывается в файл\n"
                    + "GameData/KerbNavigator/PluginData/flight-log.csv: дата, корабль, "
                    + "маршрут, манёвр, план и факт.\n\n"
                    + "Пишется сразу, а не по кнопке: вылет игры не должен уносить "
                    + "накопленное. Формат - CSV с точкой с запятой, открывается таблицей.\n\n"
                    + "Зачем это нужно. Числа для стоковых тел выверены сообществом на "
                    + "тысячах полётов, а для планетных паков они посчитаны и в игре не "
                    + "проверены никем. Расхождение в одну и ту же сторону на многих "
                    + "полётах - признак ошибки в формулах, а не в пилотировании.\n\n"
                    + "Никуда ничего не отправляется. Файл просто лежит на диске."),
            } },

            { Lang.English, new[] {
                new Section("What this plugin does",
                    "It works out what a trip costs and breaks that cost into steps: "
                    + "ascent, ejection burn, capture burn, landing. Pick where from and "
                    + "where to, and you get the price of every step and the total.\n\n"
                    + "Its real moment is while the rocket is still being designed. In the "
                    + "hangar you see at once whether the Δv covers the mission and at "
                    + "which step it would run out.\n\n"
                    + "In flight it shows the same from where you are: completed steps are "
                    + "green, and the total answers how much is left from here.\n\n"
                    + "Works with any planet pack: masses, orbits and terrain are read "
                    + "straight from your game."),
                new Section(global::KerbNavigator.Launch.TravelHelp.ModesTitle(Lang.English), global::KerbNavigator.Launch.TravelHelp.Modes(Lang.English)),
                new Section(global::KerbNavigator.Launch.TravelHelp.IncludedTitle(Lang.English), global::KerbNavigator.Launch.TravelHelp.Included(Lang.English)),
                new Section("What this plugin does not do",
                    "It ignores gravity assists: a trip to Jool via Eve is noticeably cheaper "
                    + "than shown.\n\n"
                    + "It does not pick dates itself: interplanetary transfers are costed by the nearest launch window found by the Window Finder tab."),
                new Section("What the checkboxes do",
                    "Ascent - the route starts from the surface. Uncheck it if your craft is "
                    + "already in orbit.\n\n"
                    + "Landing - the route ends on the target's surface rather than in low "
                    + "orbit. A stopover has its own separate checkbox, see below.\n\n"
                    + "Aerobraking - braking against the atmosphere instead of burning fuel. "
                    + "Only works on bodies with an atmosphere, and only going down.\n\n"
                    + "Return - include the trip back. It returns to wherever you started: "
                    + "if you took off, you also land."),
                new Section("Sum of selected steps",
                    "Click lines in the table - they light up, and their sum appears under the table. "
                    + "Clicking a line again removes it, \"×\" clears everything. Clicking the \"Return "
                    + "trip\" header selects the whole way back: you see how much Δv to keep for coming home.\n\n"
                    + "It adds exactly what the selected lines show: a range from low to high, an \"aero\" "
                    + "line together with its plane change, a started ascent by what is left of it, finished "
                    + "steps by plan, not by actual spend.\n\n"
                    + "The selection is a scratchpad: it is not saved and is cleared as soon as the route "
                    + "changes. Launch windows change only the numbers, and the sum follows them."),
                new Section("Count progress (in flight)",
                    "In flight the plugin looks at where the vessel is now and marks "
                    + "completed steps green. They stay in the table - without them you "
                    + "cannot see what the flight consists of - but they no longer count "
                    + "towards the total. The figure below answers: how much is left from "
                    + "here.\n\n"
                    + "Clear the checkbox and the total covers the whole route again, from "
                    + "launch to return. That is what the plugin is for in the hangar.\n\n"
                    + "Only surface and orbit are told apart. While you coast along a "
                    + "transfer trajectory the ejection burn still counts as pending, "
                    + "although it is done: the threshold where low orbit ends would have "
                    + "to be invented.\n\n"
                    + "The return leg reads as the outbound one. Back in the orbit you "
                    + "started from, the plugin will say you still have to fly out: the "
                    + "route passes that orbit twice and nothing tells them apart. The "
                    + "error is always one way - what is left is shown with margin.\n\n"
                    + "If the plugin gets it wrong, right-click a line in the table and everything up to and including it is marked done. Right-clicking the same line again returns to automatic, so nothing can be broken. A left click is for the sum of steps, see above.\n\nLandings are remembered and stored with the vessel in the save file: it is the landing that tells an orbit on the way out from the same orbit on the way back, and the vessel state alone cannot. A flight begun before the mod was installed has no such record - mark it by hand there.\n\n"
                    + "Passed steps show the actual spend instead of the word done - how much Δv really went. It is measured by integrating engine thrust, not by the drop in the remaining figure: a jettisoned stage with fuel left would lower that without a single burn. The same value totalled for the whole flight sits under the route total.\n\nA step is counted until the next one begins: the departure burn closes the ascent, arriving at a body opens the capture, the burn that takes the periapsis below the surface or into the atmosphere opens the landing, lifting off opens an ascent. Everything in between goes into one line, however many burns and pauses it takes: circularisation belongs to the ascent, manoeuvres in orbit around the target to the capture. Until the next step begins the number keeps growing.\n\nIf the plugin did not see a step begin - the route was made or changed when the step was already behind - it keeps the plain done. So do lines with no start of their own: their spend is in the line next to them. The overall total stays correct.\n\nThe line \"Spent on this trip\" under the table is all the Δv spent on the trip chosen in From, Stopover and To. Counting starts with the first burn after that choice; the checkboxes do not change it. A burn under a different choice starts the count again.\n\nThe button \"Build maneuver\" at the bottom creates the node for the next step, as in Launch Windows, and opens Maneuvers: transfer to a moon or planet, return from a moon, circularization. On ascent and landing it is greyed out: there is no node there."),
                new Section("Stopover on the way",
                    "A route can pass through an intermediate body: Kerbin → Mun → Minmus.\n\n"
                    + "Stopovers are only offered within ONE system - a planet and its moons. "
                    + "Stopping at Ike on the way to Duna makes no sense: Ike sits inside "
                    + "Duna's system, so you get there after arriving.\n\n"
                    + "The return leg goes straight home, skipping stopovers.\n\n"
                    + "Whether to land at the stopover is a separate checkbox next to its picker. Flying past the Mun and landing on it before flying on differ by more than a thousand Δv, and one shared checkbox with the destination cannot express both. Bodies without a surface do not show it."),
                new Section("Where the numbers come from",
                    "Stock bodies - values verified across "
                    + "thousands of real flights.\n\n"
                    + "Planet-pack bodies - computed from your game: masses, orbits and "
                    + "terrain are read from KSP directly, so any pack works.\n\n"
                    + "If a mod rescales the system (JNSQ, Sigma Dimensions), the verified "
                    + "values no longer apply and everything is recomputed."),
                new Section("Interplanetary transfer - by the launch window",
                    "Leaving for another planet is one line, “Transfer burn”. Escaping the sphere of influence and the transfer itself are one burn at low orbit: the Δv map splits it in two lines, but you fire it at once.\n\n"
                    + "The ejection and capture costs come from the launch window - the same one the Window Finder tab shows: start from a circular 0° low orbit (80 km at Kerbin), the plane change folded into the ejection, capture into the target's low orbit. That is why such a transfer has no range.\n\n"
                    + "From a moon the vessel comes to the planet on a stretched orbit with periapsis at low altitude. There is no need to circularize: the burn at periapsis is smaller than the window's by the speed it already has. For a moon of Kerbin or of a planet without an atmosphere there is no capture line, and the burn is smaller by the price of the transfer to that moon; for the others the capture onto the stretched orbit stays as a line, and the burn is smaller by the low ↔ stretched share. Leaving the moon and this burn add up to one prograde burn that the atmosphere cannot replace, so that capture is paid even with “Aerobraking” ticked. Flying to a moon works the same way: the window's capture is smaller by the same share, with no burn up from low orbit.\n\n"
                    + "The window is the nearest one. The return trip and later transfers use the first window after arrival. The lines under the table say which window each transfer uses and when it is.\n\n"
                    + "While the window is being searched - a fraction of a second - or if there is none, the lines use the Δv map, with the plane change as a range.\n\nA direct transfer between moons of one planet (Mun → Minmus, Laythe → Tylo) is priced the same way, by the window of that pair.\n\nA departure from a moon to another planet is costed by the same ejection plan as in Launch Windows: the first burn goes into the moon’s row, the second, if there is one, into the transfer burn. With a ship in orbit around the moon it is costed from that orbit, otherwise from a low circular one; from another orbit the price may differ. While the plan is being computed, or if there is none, the map figures are used. The “?” next to the aerobraking switch says where a zero is not quite true."),
                new Section("Why the capture shows a range",
                    "The range comes from the plane change, which no longer gets a row of "
                    + "its own: it is folded into the capture at the same body.\n\n"
                    + "That is more honest. A plane not corrected en route does not go "
                    + "away - it arrives as extra speed and lands entirely in the price of "
                    + "capture. A separate 0 – 2520 row looked optional, and people budgeted "
                    + "only the low end for braking.\n\n"
                    + "The low end means the orbital node lined up with the transfer. For "
                    + "steeply inclined bodies - Moho is 7° off and eccentric on top of "
                    + "that - it almost never does, so budget the high end.\n\n"
                    + "Inclination is cheapest bought in the ejection burn at home, where it "
                    + "adds to the burn as a vector. A separate correction in solar orbit "
                    + "costs Moho more than it saves on capture.\n\n"
                    + "Within a planet's system the route is chosen by the upper bound: a "
                    + "detour via an atmospheric moon, cheaper without the correction but "
                    + "inclined, loses to the direct transfer.\n\n"
                    + "Every other step is a single number."),
                new Section("Low orbit altitude",
                    "10 km above the atmosphere or above the terrain - the Δv map's "
                    + "convention.\n\n"
                    + "For modded bodies the terrain comes straight from the game, so the "
                    + "orbit may sit higher than you expect. Priax has 37 km mountains on a "
                    + "74 km radius."),
                new Section("Atmosphere and vacuum: why the subtotals",
                    "An engine's specific impulse in atmosphere is about a third lower than "
                    + "in vacuum, so a single combined figure does not help you plan stages.\n\n"
                    + "Size launch stages by ASL figures and keep thrust-to-weight above 1.2; "
                    + "upper stages by vacuum. The vessel's own Δv is split the same way, "
                    + "see below.\n\n"
                    + "The rocket’s stock is computed by environment: stages are taken in firing order, bottom first, and while the atmospheric part of the route is not covered they count at sea level, after that in vacuum. So it may differ a little from the figure the game shows. Neither the game figure nor the vacuum total fits the comparison: the first understates the upper stages, the second overstates the lower ones. In space the figure is exactly the game's own. The split by environment is used on the pad, in atmospheric flight and in the editor, and sea level there covers only an ascent or descent that comes next. Air thinner than 1 kPa does not count as atmosphere.\n\n"
                    + "Launch thrust-to-weight is now checked, not merely advised. Stage thrust and vessel mass come from the game, and gravity is taken from the body you launch from, so the check holds on the Mun too. Below 1.2 you get a warning; below 1.0 a blunt one: the rocket will not lift, and the split above means nothing for it.\n\nFor the stage burning right now the Δv is taken at the actual outside pressure, as the game computes it. On the pad that equals the sea-level figure; high up it is nearly the vacuum one."),
                new Section("What \"rough estimate\" means",
                    "The route passes where the Δv map describes no transfer: between two "
                    + "planets bypassing the home world, or between bodies on nearly identical "
                    + "orbits.\n\nIn those cases the figure is an OVERestimate."),
                new Section("Accuracy",
                    "Transfers, captures and corrections - around 1.5%: pure orbital "
                    + "mechanics.\n\n"
                    + "Surface ascent - up to 10% off on small irregular bodies. There is no "
                    + "correct number here: it depends on the rocket, its thrust-to-weight and "
                    + "the ascent profile.\n\n"
                    + "Aerobraking is treated as free. In practice it takes several passes and "
                    + "corrections - leave margin. “engine N” next to a zero is what this braking would cost with engines. The bigger it is, the less you can count on the atmosphere: at a high entry speed one pass is not enough, so keep a reserve in the tanks.\n\n"
                    + "The figures assume the burn is made at the right point: capture and ejection at periapsis, ascent with an early pitch-over. Done elsewhere a burn costs more, sometimes half again: braking at the edge of the sphere of influence instead of at periapsis costs about twice as much.\n\nAscent from an airless body is on top of that unreachable by nature. The figure is the Δv of an ideal horizontal launch at the surface - flying that would mean flying through the ground. A good profile spends 5–10% more, and a vertical climb followed by circularization about a third more."),
                new Section("Flight log",
                    "Every finished step is appended to\n"
                    + "GameData/KerbNavigator/PluginData/flight-log.csv: date, vessel, "
                    + "route, maneuver, plan and actual.\n\n"
                    + "It is written immediately rather than on a button: a game crash "
                    + "should not take the collected data with it. The format is "
                    + "semicolon-separated CSV, opens in any spreadsheet.\n\n"
                    + "Why it matters. Stock figures are community-verified over thousands "
                    + "of flights, while planet-pack figures are computed and verified by "
                    + "nobody in game. A discrepancy leaning the same way across many "
                    + "flights points at the formulas, not at your piloting.\n\n"
                    + "Nothing is sent anywhere. The file just sits on disk."),
            } },

            { Lang.Polish, new[] {
                new Section("Co robi ta wtyczka",
                    "Liczy, ile kosztuje przelot, i dzieli ten koszt na etapy: start, "
                    + "manewr odlotu, hamowanie, lądowanie. Wybierz skąd i dokąd - "
                    + "zobaczysz cenę każdego kroku i sumę.\n\n"
                    + "Najbardziej przydaje się, gdy rakieta dopiero powstaje. W hangarze "
                    + "od razu widać, czy zapasu wystarczy i na którym etapie się skończy.\n\n"
                    + "W locie pokazuje to samo od bieżącego miejsca: wykonane etapy są "
                    + "zielone, a suma mówi, ile zostało stąd.\n\n"
                    + "Działa z każdym pakietem planet: masy, orbity i teren czytane są "
                    + "wprost z twojej gry."),
                new Section(global::KerbNavigator.Launch.TravelHelp.ModesTitle(Lang.Polish), global::KerbNavigator.Launch.TravelHelp.Modes(Lang.Polish)),
                new Section(global::KerbNavigator.Launch.TravelHelp.IncludedTitle(Lang.Polish), global::KerbNavigator.Launch.TravelHelp.Included(Lang.Polish)),
                new Section("Czego wtyczka nie robi",
                    "Nie uwzględnia asyst grawitacyjnych: lot do Joola przez Eve jest wyraźnie "
                    + "tańszy niż pokazano.\n\n"
                    + "Sama nie wybiera dat: przelot międzyplanetarny liczy się według najbliższego okna startowego, które znajduje karta „Okna startowe”."),
                new Section("Co robią pola wyboru",
                    "Start - trasa zaczyna się na powierzchni. Odznacz, jeśli statek jest już "
                    + "na orbicie.\n\n"
                    + "Lądowanie - trasa kończy się na powierzchni celu, a nie na niskiej "
                    + "orbicie. Przystanek ma własne pole wyboru, patrz niżej.\n\n"
                    + "Hamowanie aerodynamiczne - hamowanie o atmosferę zamiast silnikiem. "
                    + "Działa tylko przy ciałach z atmosferą i tylko w dół.\n\n"
                    + "Powrót - policz też drogę powrotną. Wraca tam, skąd wystartowałeś."),
                new Section("Suma zaznaczonych etapów",
                    "Kliknij wiersze w tabeli - podświetlą się, a pod tabelą pojawi się ich suma. "
                    + "Ponowne kliknięcie zdejmuje wiersz, „×” - wszystko naraz. Kliknięcie nagłówka "
                    + "„Droga powrotna” zaznacza całą drogę powrotną: widać, ile Δv zostawić na powrót.\n\n"
                    + "Sumuje się dokładnie to, co stoi w zaznaczonych wierszach: zakres - od i do, wiersz "
                    + "„aero” - razem z korektą nachylenia, rozpoczęte wznoszenie - tym, co z niego zostało, "
                    + "wykonane etapy - według planu, nie faktu.\n\n"
                    + "Zaznaczenie to brudnopis: nie trafia do zapisu i znika, gdy zmienia się trasa. Okna "
                    + "startowe zmieniają tylko liczby, a suma idzie za nimi."),
                new Section("Licz postęp (w locie)",
                    "W locie wtyczka patrzy, gdzie statek jest teraz, i zaznacza wykonane "
                    + "etapy na zielono. Zostają w tabeli, ale nie wchodzą już do sumy. "
                    + "Liczba na dole odpowiada: ile zostało stąd.\n\n"
                    + "Odznacz pole, a suma znów obejmie całą trasę, od startu do powrotu. "
                    + "Po to wtyczka jest w hangarze.\n\n"
                    + "Rozróżniane są tylko powierzchnia i orbita. Podczas lotu po "
                    + "trajektorii przelotowej manewr odlotu wciąż liczy się jako "
                    + "nadchodzący, choć już go wykonano.\n\n"
                    + "Droga powrotna czytana jest jak droga tam. Po powrocie na orbitę "
                    + "startu wtyczka uzna, że masz jeszcze lecieć: trasa przechodzi tę "
                    + "orbitę dwa razy. Błąd zawsze w jedną stronę - reszta pokazana z "
                    + "zapasem.\n\n"
                    + "Jeśli wtyczka się pomyli, kliknij wiersz w tabeli prawym przyciskiem - wszystko do niego włącznie zostanie oznaczone jako wykonane. Ponowne kliknięcie prawym przyciskiem tego samego wiersza przywraca automat. Lewy przycisk służy do sumy etapów, patrz wyżej.\n\nLądowania są zapamiętywane i zapisywane razem ze statkiem: to właśnie lądowanie odróżnia orbitę w drodze tam od tej samej orbity w drodze powrotnej.\n\n"
                    + "Wykonane etapy pokazują rzeczywiste zużycie zamiast słowa wykonano. Liczone jest przez całkowanie ciągu silników, a nie ze spadku zapasu.\n\nEtap liczy się, dopóki nie zacznie się następny: manewr odlotowy zamyka start, przylot do ciała otwiera hamowanie do przechwycenia, odpalenie sprowadzające perycentrum pod powierzchnię lub w atmosferę otwiera lądowanie, oderwanie od powierzchni - start. Wszystko pomiędzy trafia do jednego wiersza, bez względu na liczbę odpaleń i przerwy: zaokrąglenie orbity - do startu, manewry na orbicie celu - do przechwycenia. Póki następny etap się nie zaczął, liczba rośnie.\n\nJeśli wtyczka nie widziała początku etapu - trasę ułożono lub zmieniono, gdy był już za statkiem - zostaje samo wykonano. Tak samo w wierszach bez własnego początku: ich zużycie jest w sąsiednim. Suma pozostaje poprawna.\n\nWiersz „Zużyto na ten przelot” pod tabelą to całe zużycie na przelot wybrany w polach „Skąd”, „Przystanek” i „Dokąd”. Liczenie zaczyna się od pierwszego odpalenia po tym wyborze, pola wyboru go nie zmieniają. Odpalenie przy innym wyborze zaczyna liczenie od nowa.\n\nPrzycisk „Zbuduj manewr” na dole tworzy węzeł następnego etapu, tak jak w „Oknach startowych”, i otwiera „Manewry”: przelot do księżyca lub planety, powrót z księżyca, ukołowienie. Przy starcie i lądowaniu jest wyszarzony: tam nie ma węzłów."),
                new Section("Przystanek po drodze",
                    "Trasa może prowadzić przez ciało pośrednie: Kerbin → Mun → Minmus.\n\n"
                    + "Przystanek proponowany jest tylko wewnątrz JEDNEGO układu - planety i "
                    + "jej księżyców. Zatrzymanie się przy Ike w drodze na Dunę nie ma sensu: "
                    + "Ike leży wewnątrz układu Duny.\n\n"
                    + "Droga powrotna prowadzi prosto do startu, z pominięciem przystanków.\n\n"
                    + "Czy lądować na przystanku - osobne pole wyboru obok jego listy. Przelot obok i lądowanie z późniejszym startem różnią się o ponad tysiąc Δv."),
                new Section("Skąd biorą się liczby",
                    "Ciała podstawowe - wartości sprawdzone przez "
                    + "społeczność na tysiącach lotów.\n\n"
                    + "Ciała z modów - obliczane z danych twojej gry: masy, orbity i rzeźba "
                    + "terenu czytane wprost z KSP, więc działa każdy pakiet planet.\n\n"
                    + "Jeśli mod zmienia skalę układu (JNSQ, Sigma Dimensions), sprawdzone "
                    + "wartości przestają obowiązywać i wszystko liczone jest na nowo."),
                new Section("Przelot międzyplanetarny - według okna startowego",
                    "Odlot do innej planety to jedna linia, „Rozpęd na przelot”. Wyjście ze strefy wpływów i sam przelot to jedno odpalenie na niskiej orbicie: mapa Δv dzieli je na dwie linie, ale wykonuje się je naraz.\n\n"
                    + "Koszt rozpędu i hamowania pochodzi z okna startowego - tego samego, które pokazuje karta „Okna startowe”: start z kołowej orbity 0° na wysokości niskiej orbity (przy Kerbinie 80 km), zmiana płaszczyzny razem z rozpędem, hamowanie na niską orbitę celu. Dlatego taki przelot nie ma zakresu.\n\n"
                    + "Z księżyca statek dociera do planety po wydłużonej orbicie z perycentrum na niskiej wysokości. Kołowanie nie jest potrzebne: rozpęd w perycentrum jest mniejszy od rozpędu okna o już posiadaną prędkość. Przy księżycu Kerbina lub planety bez atmosfery nie ma linii przechwycenia, a rozpęd jest mniejszy o koszt przelotu do księżyca; przy pozostałych przechwycenie na orbitę wydłużoną zostaje osobną linią, a rozpęd jest mniejszy o udział „niska ↔ wydłużona”. Odlot z księżyca i ten rozpęd składają się na jedno odpalenie do przodu, którego atmosfera nie zastąpi, dlatego takie przechwycenie jest płatne także z zaznaczonym polem „Hamowanie aerodyn.”. Lot do księżyca wygląda tak samo: hamowanie okna jest mniejsze o ten sam udział, bez rozpędu z niskiej orbity.\n\n"
                    + "Okno jest najbliższe. Droga powrotna i kolejne przeloty liczą się od pierwszego okna po przylocie. Pod tabelą widać, według którego okna liczony jest każdy przelot i kiedy ono jest.\n\n"
                    + "Dopóki okno jest szukane - to ułamek sekundy - albo gdy go nie ma, linie liczą się wg mapy Δv, z korektą nachylenia jako zakresem.\n\nTak samo, według okna danej pary, liczony jest bezpośredni przelot między księżycami jednej planety (Mun → Minmus, Laythe → Tylo).\n\nOdlot z księżyca ku innej planecie liczony jest według tego samego planu odlotu co na karcie „Okna startowe”: pierwszy rozpęd w wierszu księżyca, drugi, jeśli jest, w rozpędzie na przelot. Gdy plan jest liczony lub go nie ma, obowiązują opisane wyżej wartości z mapy. „?” przy hamowaniu aerodynamicznym mówi, gdzie zero nie jest całkiem prawdziwe.\n\nTak samo, według okna swojej pary, liczony jest bezpośredni przelot między księżycami jednej planety (Mun → Minmus, Laythe → Tylo).\n\nOdlot z księżyca do innej planety liczony jest według tego samego planu odlotu co w oknach startowych: pierwszy rozpęd w wierszu księżyca, drugi, jeśli jest, w rozpędzie na przelot. Gdy statek jest na orbicie księżyca, liczy się z jego orbity, w przeciwnym razie z niskiej kołowej; z innej orbity cena może być inna. Dopóki plan się liczy lub gdy go nie ma, obowiązują liczby z mapy. „?” obok hamowania aerodynamicznego mówi, gdzie zero nie jest do końca prawdziwe."),
                new Section("Dlaczego hamowanie ma zakres",
                    "Zakres daje korekta nachylenia, która nie ma już własnego wiersza: "
                    + "jest wliczona w hamowanie przy tym samym ciele.\n\n"
                    + "Tak jest uczciwiej. Nienaprawiona w drodze płaszczyzna wraca jako "
                    + "nadmiarowa prędkość na dolocie i w całości trafia w cenę "
                    + "przechwycenia.\n\n"
                    + "Dolna granica oznacza, że węzeł orbity zgrał się z przelotem. Przy "
                    + "Moho - 7° nachylenia i do tego wydłużona orbita - to się nie zdarza, "
                    + "licz górną.\n\n"
                    + "Najtaniej nachylenie kupuje się w manewrze odlotu z domu.\n\n"
                    + "W układzie planety trasę wybiera się według górnej granicy: objazd "
                    + "przez księżyc z atmosferą, tańszy bez korekty, ale nachylony, "
                    + "przegrywa z bezpośrednim przelotem.\n\n"
                    + "Każdy inny krok to jedna liczba."),
                new Section("Wysokość niskiej orbity",
                    "10 km nad atmosferą albo nad terenem - konwencja mapy Δv.\n\n"
                    + "Dla ciał z modów teren pobierany jest wprost z gry, więc orbita bywa "
                    + "wyżej niż zwykle. Priax ma góry wysokie na 37 km przy promieniu 74 km."),
                new Section("Atmosfera i próżnia: po co sumy częściowe",
                    "Impuls właściwy silnika w atmosferze jest niższy o około jedną trzecią "
                    + "niż w próżni, więc jedna wspólna liczba nie pomaga planować stopni.\n\n"
                    + "Stopnie startowe licz wg ASL i utrzymuj stosunek ciągu do masy powyżej "
                    + "1,2; górne wg próżni. Zapas rakiety dzielony jest tak samo, patrz "
                    + "niżej.\n\n"
                    + "Zapas rakiety liczony jest według środowiska: stopnie brane są w kolejności pracy, od dołu, i dopóki część atmosferyczna trasy nie jest pokryta, liczą się przy ziemi, potem w próżni. Dlatego może się nieco różnić od liczby pokazywanej przez grę. Ani liczba z gry, ani suma w próżni nie nadają się do porównania: pierwsza zaniża górne stopnie, druga zawyża dolne. W kosmosie jest to dokładnie liczba z gry. Liczenie według środowiska zostaje dla stanowiska startowego, lotu w atmosferze i hangaru, a przy ziemi obejmuje tylko start lub zejście tuż przed tobą. Powietrze rzadsze niż 1 kPa nie liczy się jako atmosfera.\n\n"
                    + "Stosunek ciągu do masy przy starcie jest teraz sprawdzany, a nie tylko zalecany. Ciąg stopnia i masa rakiety pochodzą z gry, a grawitacja z ciała, z którego startujesz. Poniżej 1,2 pojawi się ostrzeżenie, poniżej 1,0 - wprost: rakieta nie wystartuje.\n\nDla stopnia pracującego w tej chwili Δv brane jest przy rzeczywistym ciśnieniu za burtą, tak jak liczy je gra."),
                new Section("Co znaczy „szacunek przybliżony”",
                    "Trasa prowadzi tam, gdzie mapa Δv nie opisuje przelotu: między dwiema "
                    + "planetami z pominięciem macierzystej, albo między ciałami na niemal "
                    + "identycznych orbitach.\n\nW takich razach liczba jest ZAWYŻONA."),
                new Section("Dokładność",
                    "Przeloty, przechwyty i korekty - około 1,5%: czysta mechanika orbitalna.\n\n"
                    + "Start z powierzchni - do 10% błędu przy małych ciałach o nieregularnym "
                    + "kształcie. Poprawnej liczby tu nie ma: zależy od rakiety i profilu lotu.\n\n"
                    + "Hamowanie aerodynamiczne liczone jest jako darmowe. W praktyce wymaga "
                    + "kilku przelotów i korekt - zostaw zapas. „silnik N” obok zera to koszt tego hamowania silnikiem. Im większa liczba, tym mniej można liczyć na atmosferę: przy dużej prędkości wejścia jedno przejście nie wystarczy, miej zapas w zbiornikach.\n\n"
                    + "Liczby zakładają manewr wykonany we właściwym punkcie: przechwycenie i odlot w perycentrum, start z wczesnym pochyleniem. Wykonany gdzie indziej kosztuje więcej, czasem półtora raza.\n\nStart z ciała bez atmosfery jest w dodatku nieosiągalny z zasady: podana jest Δv idealnego poziomego startu przy samej powierzchni. Dobry profil wydaje o 5–10% więcej, pionowy wznios z późniejszym dokołowieniem - mniej więcej o jedną trzecią."),
                new Section("Dziennik lotów",
                    "Każdy ukończony etap dopisywany jest do pliku\n"
                    + "GameData/KerbNavigator/PluginData/flight-log.csv: data, statek, "
                    + "trasa, manewr, plan i fakt.\n\n"
                    + "Zapisywany od razu, nie na przycisk: awaria gry nie powinna zabierać "
                    + "zebranych danych. Format to CSV ze średnikami.\n\n"
                    + "Po co. Wartości dla ciał podstawowych sprawdziła społeczność, a dla "
                    + "pakietów planet są tylko wyliczone i nikt ich w grze nie sprawdził.\n\n"
                    + "Nic nigdzie nie jest wysyłane. Plik po prostu leży na dysku."),
            } },

            { Lang.German, new[] {
                new Section("Was dieses Plugin tut",
                    "Es rechnet aus, was ein Flug kostet, und zerlegt die Kosten in "
                    + "Etappen: Start, Abflugmanöver, Einbremsen, Landung. Wähle Start und "
                    + "Ziel - und du siehst den Preis jedes Schrittes und die Summe.\n\n"
                    + "Seine eigentliche Zeit ist, solange die Rakete noch entsteht. Im "
                    + "Hangar sieht man sofort, ob das Δv reicht und wo es ausgehen würde.\n\n"
                    + "Im Flug zeigt es dasselbe ab der aktuellen Stelle: erledigte Etappen "
                    + "sind grün, und die Summe sagt, was von hier aus bleibt.\n\n"
                    + "Funktioniert mit jedem Planetenpaket: Massen, Bahnen und Gelände "
                    + "kommen direkt aus deinem Spiel."),
                new Section(global::KerbNavigator.Launch.TravelHelp.ModesTitle(Lang.German), global::KerbNavigator.Launch.TravelHelp.Modes(Lang.German)),
                new Section(global::KerbNavigator.Launch.TravelHelp.IncludedTitle(Lang.German), global::KerbNavigator.Launch.TravelHelp.Included(Lang.German)),
                new Section("Was dieses Plugin nicht tut",
                    "Es berücksichtigt keine Swing-by-Manöver: ein Flug zu Jool über Eve ist "
                    + "deutlich günstiger als angezeigt.\n\n"
                    + "Es wählt keine Daten selbst: interplanetare Flüge werden nach dem nächsten Startfenster berechnet, das der Reiter „Startfenster“ findet."),
                new Section("Was die Kontrollkästchen tun",
                    "Aufstieg - die Route beginnt an der Oberfläche. Abwählen, wenn das Schiff "
                    + "bereits im Orbit ist.\n\n"
                    + "Landung - die Route endet auf der Oberfläche des Ziels statt im "
                    + "niedrigen Orbit. Der Zwischenstopp hat ein eigenes Kästchen, siehe unten.\n\n"
                    + "Aerobremsung - Abbremsen an der Atmosphäre statt mit dem Triebwerk. "
                    + "Nur bei Körpern mit Atmosphäre und nur abwärts.\n\n"
                    + "Rückkehr - den Rückweg mitrechnen. Er führt dorthin zurück, wo gestartet "
                    + "wurde."),
                new Section("Summe markierter Etappen",
                    "Klicke Zeilen der Tabelle an - sie werden hervorgehoben, und unter der Tabelle "
                    + "erscheint ihre Summe. Ein erneuter Klick nimmt die Zeile heraus, „×“ alles auf "
                    + "einmal. Ein Klick auf die Überschrift „Rückflug“ markiert den ganzen Rückweg: so "
                    + "sieht man, wie viel Δv für die Heimkehr bleiben muss.\n\n"
                    + "Addiert wird genau, was in den markierten Zeilen steht: eine Spanne von–bis, eine "
                    + "„aero“-Zeile samt Bahnneigungskorrektur, ein begonnener Aufstieg mit seinem Rest, "
                    + "erledigte Etappen nach Plan, nicht nach Verbrauch.\n\n"
                    + "Die Markierung ist ein Notizzettel: Sie wird nicht gespeichert und verschwindet, "
                    + "sobald sich die Route ändert. Startfenster ändern nur die Zahlen, und die Summe "
                    + "folgt ihnen."),
                new Section("Fortschritt zählen (im Flug)",
                    "Im Flug schaut das Plugin, wo das Schiff gerade ist, und markiert "
                    + "erledigte Etappen grün. Sie bleiben in der Tabelle, zählen aber "
                    + "nicht mehr zur Summe. Die Zahl unten beantwortet: wie viel bleibt "
                    + "von hier aus.\n\n"
                    + "Häkchen weg - und die Summe umfasst wieder die ganze Route, vom "
                    + "Start bis zur Rückkehr. Dafür ist das Plugin im Hangar da.\n\n"
                    + "Unterschieden werden nur Oberfläche und Orbit. Während des Transfers "
                    + "gilt das Abflugmanöver weiter als bevorstehend, obwohl es erledigt "
                    + "ist.\n\n"
                    + "Der Rückweg wird wie der Hinweg gelesen. Zurück im Startorbit sagt "
                    + "das Plugin, du müsstest noch hinfliegen: die Route durchläuft diesen "
                    + "Orbit zweimal. Der Fehler geht immer in eine Richtung - der Rest "
                    + "wird mit Reserve angezeigt.\n\n"
                    + "Irrt sich das Plugin, klicke eine Zeile in der Tabelle mit der rechten Maustaste an: alles bis einschließlich dieser Zeile gilt dann als erledigt. Ein erneuter Rechtsklick auf dieselbe Zeile stellt die Automatik wieder her. Der Linksklick gehört der Summe der Etappen, siehe oben.\n\nLandungen werden gemerkt und mit dem Schiff im Spielstand abgelegt: erst die Landung unterscheidet die Bahn auf dem Hinweg von derselben Bahn auf dem Rückweg.\n\n"
                    + "Erledigte Etappen zeigen statt des Wortes erledigt den tatsächlichen Verbrauch. Gemessen wird durch Integration des Triebwerksschubs, nicht am Rückgang der Reserve.\n\nEine Etappe zählt, bis die nächste beginnt: das Abflugmanöver schließt den Aufstieg, die Ankunft am Körper eröffnet das Einfangen, die Zündung, die die Periapsis unter die Oberfläche oder in die Atmosphäre bringt, eröffnet die Landung, das Abheben einen Aufstieg. Alles dazwischen kommt in eine Zeile, egal wie viele Zündungen und Pausen: das Zirkularisieren zum Aufstieg, Manöver im Orbit des Ziels zum Einfangen. Solange die nächste Etappe nicht begonnen hat, wächst die Zahl.\n\nHat das Plugin den Beginn einer Etappe nicht gesehen - die Route wurde erstellt oder geändert, als sie schon hinter dem Schiff lag -, bleibt es beim schlichten erledigt. Ebenso in Zeilen ohne eigenen Beginn: ihr Verbrauch steht in der Nachbarzeile. Die Gesamtsumme bleibt richtig.\n\nDie Zeile „Auf diesem Flug verbraucht“ unter der Tabelle zeigt den ganzen Verbrauch für den Flug, der in „Von“, „Zwischenstopp“ und „Nach“ gewählt ist. Gezählt wird ab der ersten Zündung nach dieser Wahl, die Häkchen ändern daran nichts. Eine Zündung bei anderer Wahl beginnt die Zählung neu.\n\nDie Schaltfläche „Manöver erstellen“ unten setzt den Knoten der nächsten Etappe, wie in den Startfenstern, und öffnet die Manöver: Transfer zu einem Mond oder Planeten, Rückkehr von einem Mond, Zirkularisieren. Bei Aufstieg und Landung ist sie ausgegraut: dort gibt es keine Knoten."),
                new Section("Zwischenstopp unterwegs",
                    "Eine Route kann über einen Zwischenkörper führen: Kerbin → Mun → Minmus.\n\n"
                    + "Zwischenstopps werden nur innerhalb EINES Systems angeboten - Planet und "
                    + "seine Monde. Ein Halt bei Ike auf dem Weg zu Duna ergibt keinen Sinn: "
                    + "Ike liegt innerhalb des Duna-Systems.\n\n"
                    + "Der Rückweg führt direkt zum Start, ohne Zwischenstopps.\n\n"
                    + "Ob am Zwischenstopp gelandet wird, ist ein eigenes Kästchen neben seiner Auswahl. Vorbeiflug und Landung mit anschließendem Start unterscheiden sich um über tausend Δv."),
                new Section("Woher die Zahlen stammen",
                    "Standardkörper - von der Community über "
                    + "tausende Flüge geprüfte Werte.\n\n"
                    + "Körper aus Planetenpaketen - aus deinem Spiel berechnet: Massen, Bahnen "
                    + "und Gelände werden direkt aus KSP gelesen.\n\n"
                    + "Skaliert ein Mod das System um (JNSQ, Sigma Dimensions), gelten die "
                    + "geprüften Werte nicht mehr und alles wird neu berechnet."),
                new Section("Interplanetarer Flug - nach dem Startfenster",
                    "Der Abflug zu einem anderen Planeten ist eine Zeile, „Transferzündung“. Das Verlassen der Einflusssphäre und der Transfer selbst sind eine Zündung im niedrigen Orbit: die Δv-Karte teilt sie in zwei Zeilen, gezündet wird aber in einem Zug.\n\n"
                    + "Die Kosten für Abflug und Einfangen stammen aus dem Startfenster - demselben, das der Reiter „Startfenster“ zeigt: Start aus einem kreisförmigen 0°-Orbit in niedriger Höhe (bei Kerbin 80 km), die Bahnneigung in der Abflugzündung, Einfangen in den niedrigen Orbit des Ziels. Deshalb hat ein solcher Transfer keine Spanne.\n\n"
                    + "Von einem Mond kommt das Fahrzeug auf einem gestreckten Orbit mit Periapsis in niedriger Höhe zum Planeten. Zirkularisieren ist unnötig: die Zündung in der Periapsis ist um die bereits vorhandene Geschwindigkeit kleiner als die des Fensters. Bei einem Mond von Kerbin oder eines Planeten ohne Atmosphäre gibt es keine Einfangzeile, und die Zündung ist um den Preis des Übergangs zum Mond kleiner; bei den übrigen bleibt das Einfangen in den gestreckten Orbit eine eigene Zeile, und die Zündung ist um den Anteil „niedrig ↔ gestreckt“ kleiner. Der Abflug vom Mond und diese Zündung ergeben einen einzigen Schub in Flugrichtung, den die Atmosphäre nicht ersetzen kann, deshalb kostet dieses Einfangen auch mit dem Häkchen „Aerobremsung“. Der Flug zu einem Mond läuft genauso: das Einfangen des Fensters ist um denselben Anteil kleiner, ohne Zündung aus dem niedrigen Orbit.\n\n"
                    + "Das Fenster ist das nächste. Rückflug und weitere Transfers nehmen das erste Fenster nach der Ankunft. Unter der Tabelle steht, nach welchem Fenster jeder Transfer berechnet ist und wann es ist.\n\n"
                    + "Solange das Fenster gesucht wird - Bruchteile einer Sekunde - oder wenn es keines gibt, gelten die Werte der Δv-Karte, mit der Bahnneigung als Spanne.\n\nGenauso, nach dem Fenster des jeweiligen Paars, wird ein direkter Flug zwischen Monden eines Planeten berechnet (Mun → Minmus, Laythe → Tylo).\n\nEin Abflug von einem Mond zu einem anderen Planeten wird nach demselben Abflugplan berechnet wie im Reiter „Startfenster“: die erste Zündung in der Zeile des Mondes, die zweite, falls vorhanden, in der Transferzündung. Solange der Plan berechnet wird oder keiner existiert, gelten die Kartenwerte von oben. Das „?“ bei der Aerobremsung sagt, wo eine Null nicht ganz stimmt.\n\nEbenso, nach dem Fenster des Paares, wird der direkte Transfer zwischen Monden eines Planeten berechnet (Mun → Minmus, Laythe → Tylo).\n\nDer Abflug von einem Mond zu einem anderen Planeten wird nach demselben Abflugplan wie in den Startfenstern berechnet: der erste Schub in der Zeile des Mondes, ein zweiter, falls nötig, beim Transferschub. Ist ein Schiff in der Mondbahn, gilt seine Bahn, sonst eine niedrige Kreisbahn; aus anderer Bahn kann der Preis abweichen. Solange der Plan berechnet wird oder fehlt, gelten die Kartenwerte. Das „?“ neben dem Aerobraking sagt, wo eine Null nicht ganz stimmt."),
                new Section("Warum das Bremsen eine Spanne zeigt",
                    "Die Spanne kommt von der Bahnneigung, die keine eigene Zeile mehr "
                    + "hat: sie steckt im Bremsen beim selben Körper.\n\n"
                    + "Das ist ehrlicher. Eine unterwegs nicht korrigierte Bahnebene "
                    + "verschwindet nicht - sie kommt als zusätzliche Geschwindigkeit beim "
                    + "Anflug und landet vollständig im Preis des Einbremsens.\n\n"
                    + "Der untere Wert heißt: der Bahnknoten passte zum Transfer. Bei stark "
                    + "geneigten Körpern - Moho steht 7° schief und ist dazu exzentrisch - "
                    + "passt er fast nie, rechne mit dem oberen.\n\n"
                    + "Am billigsten kauft man Neigung im Abflugmanöver zu Hause.\n\n"
                    + "Innerhalb eines Planetensystems wird die Route nach der oberen Grenze "
                    + "gewählt: ein Umweg über einen Mond mit Atmosphäre, ohne Korrektur "
                    + "billiger, aber geneigt, verliert gegen den direkten Transfer.\n\n"
                    + "Jeder andere Schritt ist eine einzelne Zahl."),
                new Section("Höhe des niedrigen Orbits",
                    "10 km über der Atmosphäre oder über dem Gelände - die Konvention der "
                    + "Δv-Karte.\n\n"
                    + "Bei Mod-Körpern kommt das Gelände direkt aus dem Spiel, der Orbit kann "
                    + "also höher liegen als gewohnt. Priax hat 37 km hohe Berge bei 74 km "
                    + "Radius."),
                new Section("Atmosphäre und Vakuum: wozu die Teilsummen",
                    "Der spezifische Impuls eines Triebwerks ist in der Atmosphäre etwa ein "
                    + "Drittel geringer als im Vakuum - eine einzelne Gesamtzahl hilft bei der "
                    + "Stufenplanung nicht.\n\n"
                    + "Startstufen nach ASL auslegen und ein Schub-Gewicht-Verhältnis über 1,2 "
                    + "halten, obere Stufen nach Vakuum. Das Δv der Rakete wird genauso "
                    + "aufgeteilt, siehe unten.\n\n"
                    + "Der Vorrat der Rakete wird nach Umgebung gerechnet: die Stufen werden in Zündreihenfolge genommen, von unten, und solange der atmosphärische Teil der Route nicht gedeckt ist, zählen sie am Boden, danach im Vakuum. Deshalb kann er leicht von der Zahl des Spiels abweichen. Weder die Spielanzeige noch die Vakuumsumme taugen zum Vergleich: die erste unterschätzt die oberen Stufen, die zweite überschätzt die unteren. Im All steht hier genau die Zahl des Spiels. Die Rechnung nach Umgebung gilt auf der Startrampe, im Flug durch die Atmosphäre und im Hangar, und Bodenwerte erfassen dort nur einen unmittelbar bevorstehenden Auf- oder Abstieg. Luft unter 1 kPa zählt nicht als Atmosphäre.\n\n"
                    + "Das Schub-Gewicht-Verhältnis beim Start wird jetzt geprüft, nicht nur empfohlen. Schub der Stufe und Masse der Rakete kommen aus dem Spiel, die Schwerkraft vom Startkörper. Unter 1,2 gibt es eine Warnung, unter 1,0 eine deutliche: die Rakete hebt nicht ab.\n\nFür die gerade brennende Stufe wird das Δv beim tatsächlichen Außendruck genommen, so wie das Spiel es berechnet."),
                new Section("Was „grobe Schätzung“ bedeutet",
                    "Die Route führt dorthin, wo die Δv-Karte keinen Transfer beschreibt: "
                    + "zwischen zwei Planeten unter Umgehung der Heimatwelt oder zwischen "
                    + "Körpern auf nahezu gleichen Bahnen.\n\n"
                    + "In diesen Fällen ist der Wert ZU HOCH."),
                new Section("Genauigkeit",
                    "Transfers, Einfangmanöver und Korrekturen - etwa 1,5%: reine "
                    + "Bahnmechanik.\n\n"
                    + "Aufstieg von der Oberfläche - bis zu 10% Abweichung bei kleinen "
                    + "unregelmäßigen Körpern. Eine richtige Zahl gibt es hier nicht: sie hängt "
                    + "von Rakete und Aufstiegsprofil ab.\n\n"
                    + "Aerobremsung gilt als kostenlos. In der Praxis braucht es mehrere "
                    + "Durchgänge und Korrekturen - Reserve einplanen. „Triebwerk N“ neben einer Null: so viel würde dieses Bremsen mit dem Triebwerk kosten. Je größer die Zahl, desto weniger hilft die Atmosphäre: bei hoher Eintrittsgeschwindigkeit reicht ein Durchgang nicht, halte eine Reserve im Tank.\n\n"
                    + "Die Zahlen setzen ein Manöver am richtigen Punkt voraus: Einbremsen und Abflug im Periapsis, Start mit frühem Neigen. Anderswo ausgeführt kostet ein Manöver mehr, manchmal das Anderthalbfache.\n\nDer Start von einem luftlosen Körper ist zudem grundsätzlich unerreichbar: angegeben ist das Δv eines idealen waagerechten Starts direkt an der Oberfläche. Ein gutes Profil braucht 5–10% mehr, ein senkrechter Aufstieg mit anschließendem Zirkularisieren rund ein Drittel mehr."),
                new Section("Flugbuch",
                    "Jede abgeschlossene Etappe wird an\n"
                    + "GameData/KerbNavigator/PluginData/flight-log.csv angehängt: Datum, "
                    + "Schiff, Route, Manöver, Plan und Ist.\n\n"
                    + "Geschrieben wird sofort, nicht auf Knopfdruck: ein Absturz soll die "
                    + "gesammelten Daten nicht mitnehmen. Format ist CSV mit Semikolon.\n\n"
                    + "Wozu. Werte für Standardkörper sind von der Community geprüft, die "
                    + "für Planetenpakete sind berechnet und im Spiel von niemandem "
                    + "nachgemessen.\n\n"
                    + "Es wird nichts irgendwohin gesendet. Die Datei liegt einfach da."),
            } },

            { Lang.French, new[] {
                new Section("Ce que fait ce plugin",
                    "Il calcule le coût d un trajet et le décompose en étapes : décollage, "
                    + "manœuvre de départ, freinage de capture, atterrissage. Choisissez le "
                    + "départ et la destination, vous voyez le prix de chaque étape et le "
                    + "total.\n\n"
                    + "Son vrai moment, c est quand la fusée est encore en conception. Au "
                    + "hangar on voit tout de suite si le Δv suffit et où il manquerait.\n\n"
                    + "En vol il montre la même chose depuis votre position : les étapes "
                    + "faites sont en vert, et le total dit ce qui reste d ici.\n\n"
                    + "Fonctionne avec n importe quel pack de planètes : masses, orbites et "
                    + "relief sont lus directement dans votre partie."),
                new Section(global::KerbNavigator.Launch.TravelHelp.ModesTitle(Lang.French), global::KerbNavigator.Launch.TravelHelp.Modes(Lang.French)),
                new Section(global::KerbNavigator.Launch.TravelHelp.IncludedTitle(Lang.French), global::KerbNavigator.Launch.TravelHelp.Included(Lang.French)),
                new Section("Ce que ce plugin ne fait pas",
                    "Il ignore les assistances gravitationnelles : un vol vers Jool via Eve "
                    + "est nettement moins cher qu'affiché.\n\n"
                    + "Il ne choisit pas les dates lui-même : les transferts interplanétaires sont chiffrés selon la prochaine fenêtre de tir trouvée par l'onglet «Fenêtres de tir»."),
                new Section("Ce que font les cases à cocher",
                    "Ascension - le trajet part de la surface. Décochez si le vaisseau est "
                    + "déjà en orbite.\n\n"
                    + "Atterrissage - le trajet se termine à la surface de la cible plutôt "
                    + "qu'en orbite basse. L'escale a sa propre case, voir plus bas.\n\n"
                    + "Aérofreinage - freiner sur l'atmosphère au lieu de brûler du carburant. "
                    + "Seulement sur les corps avec atmosphère, et seulement en descente.\n\n"
                    + "Retour - calculer aussi le trajet retour. Il revient là d'où vous êtes "
                    + "parti."),
                new Section("Somme des étapes sélectionnées",
                    "Cliquez des lignes du tableau : elles s'allument, et leur somme apparaît sous le "
                    + "tableau. Un nouveau clic retire la ligne, « × » efface tout. Un clic sur l'en-tête "
                    + "« Trajet retour » sélectionne tout le chemin du retour : on voit combien de Δv "
                    + "garder pour rentrer.\n\n"
                    + "On additionne exactement ce qu'affichent les lignes sélectionnées : une plage de bas "
                    + "en haut, une ligne « aéro » avec sa correction d'inclinaison, une ascension entamée "
                    + "pour ce qu'il en reste, les étapes faites selon le plan, pas la dépense réelle.\n\n"
                    + "La sélection est un brouillon : elle n'est pas sauvegardée et s'efface dès que "
                    + "l'itinéraire change. Les fenêtres de tir ne changent que les chiffres, et la somme "
                    + "les suit."),
                new Section("Compter la progression (en vol)",
                    "En vol, le plugin regarde où se trouve le vaisseau et marque en vert "
                    + "les étapes accomplies. Elles restent dans le tableau mais ne "
                    + "comptent plus dans le total. Le chiffre du bas répond : combien "
                    + "reste-t-il d ici.\n\n"
                    + "Décochez la case et le total couvre de nouveau toute la route, du "
                    + "décollage au retour. C est à cela que sert le plugin au hangar.\n\n"
                    + "Seuls la surface et l orbite sont distingués. Pendant le transfert, "
                    + "la manœuvre de départ reste comptée comme à venir, bien qu elle soit "
                    + "faite.\n\n"
                    + "Le retour est lu comme l aller. De retour sur l orbite de départ, le "
                    + "plugin dira qu il reste à partir : la route passe deux fois par "
                    + "cette orbite. L erreur va toujours dans le même sens - le reste est "
                    + "affiché avec une marge.\n\n"
                    + "Si le plugin se trompe, faites un clic droit sur une ligne du tableau : tout jusqu'à elle incluse est marqué comme fait. Un nouveau clic droit sur la même ligne rend la main à l'automatique. Le clic gauche sert à la somme des étapes, voir plus haut.\n\nLes atterrissages sont mémorisés et enregistrés avec le vaisseau dans la sauvegarde : c est l atterrissage qui distingue une orbite à l aller de la même orbite au retour.\n\n"
                    + "Les étapes faites affichent la dépense réelle au lieu du mot effectué. Elle est mesurée en intégrant la poussée des moteurs, pas d après la baisse de la réserve.\n\nUne étape est comptée tant que la suivante n a pas commencé : la manœuvre de départ clôt le décollage, l arrivée près d un astre ouvre la capture, la poussée qui fait passer le périastre sous la surface ou dans l atmosphère ouvre l atterrissage, quitter le sol ouvre un décollage. Tout ce qui se trouve entre les deux va sur une seule ligne, quels que soient le nombre de poussées et les pauses : la circularisation au décollage, les manœuvres en orbite autour de la cible à la capture. Tant que l étape suivante n a pas commencé, le nombre augmente.\n\nSi le plugin n a pas vu une étape commencer - trajet créé ou modifié alors qu elle était déjà passée -, le simple effectué reste. De même pour les lignes sans début propre : leur dépense est sur la ligne voisine. Le total reste juste.\n\nLa ligne « Dépensé pour ce trajet » sous le tableau donne toute la dépense du trajet choisi dans Départ, Escale et Arrivée. Le compte commence à la première poussée après ce choix, les cases à cocher ne le changent pas. Une poussée avec un autre choix le recommence.\n\nLe bouton « Créer la manœuvre » en bas crée le nœud de l'étape suivante, comme dans les fenêtres de lancement, et ouvre les manœuvres : transfert vers une lune ou une planète, retour d'une lune, circularisation. Au décollage et à l'atterrissage il est grisé : il n'y a pas de nœud."),
                new Section("Escale en chemin",
                    "Un trajet peut passer par un corps intermédiaire : Kerbin → Mun → Minmus.\n\n"
                    + "Les escales ne sont proposées qu'à l'intérieur d'UN système - une "
                    + "planète et ses lunes. S'arrêter à Ike en allant vers Duna n'a pas de "
                    + "sens : Ike se trouve dans le système de Duna.\n\n"
                    + "Le retour va directement au départ, sans escale.\n\n"
                    + "Se poser ou non à l escale est une case distincte, à côté de son choix. Passer à côté et se poser avant de repartir diffèrent de plus de mille Δv."),
                new Section("D'où viennent les chiffres",
                    "Corps d'origine - valeurs vérifiées par la "
                    + "communauté sur des milliers de vols.\n\n"
                    + "Corps des packs de planètes - calculés depuis votre partie : masses, "
                    + "orbites et relief sont lus directement dans KSP.\n\n"
                    + "Si un mod redimensionne le système (JNSQ, Sigma Dimensions), les "
                    + "valeurs vérifiées ne s'appliquent plus et tout est recalculé."),
                new Section("Transfert interplanétaire - selon la fenêtre de tir",
                    "Le départ vers une autre planète tient en une ligne, « Injection de transfert ». Sortir de la sphère d'influence et le transfert lui-même ne font qu'une poussée en orbite basse : la carte Δv la coupe en deux lignes, mais on l'exécute d'un seul coup.\n\n"
                    + "Les coûts d'éjection et de capture viennent de la fenêtre de tir - celle que montre l'onglet «Fenêtres de tir» : départ d'une orbite basse circulaire à 0° (80 km à Kerbin), changement de plan inclus dans l'éjection, capture en orbite basse de la cible. C'est pourquoi un tel transfert n'a pas de plage.\n\n"
                    + "Depuis une lune, le véhicule arrive à la planète sur une orbite allongée, périapside à basse altitude. Inutile de circulariser : la poussée au périapside est plus faible que celle de la fenêtre de la vitesse déjà acquise. Pour une lune de Kerbin ou d'une planète sans atmosphère, il n'y a pas de ligne de capture et la poussée est plus faible du prix du transfert vers la lune ; pour les autres, la capture sur l'orbite allongée reste une ligne et la poussée est plus faible de la part « basse ↔ allongée ». Quitter la lune et cette poussée ne font qu'une seule poussée vers l'avant, que l'atmosphère ne peut pas remplacer : cette capture reste donc payante même avec « Aérofreinage » coché. Vers une lune, c'est pareil : la capture de la fenêtre est plus faible de la même part, sans poussée depuis l'orbite basse.\n\n"
                    + "La fenêtre est la prochaine. Le retour et les transferts suivants prennent la première fenêtre après l'arrivée. Les lignes sous le tableau indiquent quelle fenêtre sert à chaque transfert et quand elle tombe.\n\n"
                    + "Tant que la fenêtre est cherchée - une fraction de seconde - ou s'il n'y en a pas, les lignes suivent la carte Δv, avec le changement de plan en plage.\n\nUn transfert direct entre les lunes d'une même planète (Mun → Minmus, Laythe → Tylo) est chiffré de même, selon la fenêtre de la paire.\n\nUn départ d’une lune vers une autre planète est chiffré selon le même plan de départ que dans «Fenêtres de tir» : la première poussée sur la ligne de la lune, la seconde, s’il y en a une, sur l’injection de transfert. Tant que le plan se calcule, ou s’il n’existe pas, les chiffres de la carte ci-dessus s’appliquent. Le « ? » près de l’aérofreinage indique où un zéro n’est pas tout à fait vrai.\n\nDe même, d'après la fenêtre du couple, est chiffré le transfert direct entre lunes d'une même planète (Mun → Minmus, Laythe → Tylo).\n\nLe départ d'une lune vers une autre planète suit le même plan de départ que les fenêtres de tir : la première poussée va sur la ligne de la lune, la seconde, s'il y en a une, sur la poussée de transfert. Avec un vaisseau en orbite de la lune, on part de son orbite, sinon d'une orbite circulaire basse ; depuis une autre orbite, le prix peut différer. Tant que le plan se calcule ou manque, les chiffres de la carte s'appliquent. Le « ? » près de l'aérofreinage dit où un zéro n'est pas tout à fait vrai."),
                new Section("Pourquoi le freinage affiche une plage",
                    "La plage vient du changement de plan, qui n a plus de ligne propre : "
                    + "il est fondu dans le freinage au même corps.\n\n"
                    + "C est plus honnête. Un plan non corrigé en route ne disparaît pas : "
                    + "il revient en vitesse supplémentaire à l arrivée et tombe entièrement "
                    + "dans le prix de la capture.\n\n"
                    + "La borne basse suppose que le nœud coïncidait avec le transfert. Pour "
                    + "Moho - 7° d inclinaison et une orbite allongée - cela n arrive "
                    + "presque jamais : prévoyez la borne haute.\n\n"
                    + "L inclinaison s achète au meilleur prix dans la manœuvre de départ.\n\n"
                    + "Dans le système d une planète, l itinéraire est choisi selon la borne "
                    + "haute : un détour par une lune à atmosphère, moins cher sans "
                    + "correction mais incliné, perd face au transfert direct.\n\n"
                    + "Toutes les autres étapes sont un chiffre unique."),
                new Section("Altitude de l'orbite basse",
                    "10 km au-dessus de l'atmosphère ou du relief - la convention de la carte "
                    + "Δv.\n\n"
                    + "Pour les corps moddés le relief vient directement du jeu, l'orbite peut "
                    + "donc être plus haute que prévu. Priax a des montagnes de 37 km pour un "
                    + "rayon de 74 km."),
                new Section("Atmosphère et vide : à quoi servent les sous-totaux",
                    "L'impulsion spécifique d'un moteur est environ un tiers plus faible en "
                    + "atmosphère qu'au vide, donc un chiffre global n'aide pas à dimensionner "
                    + "les étages.\n\n"
                    + "Dimensionnez les étages de lancement selon les valeurs ASL avec un "
                    + "rapport poussée/poids supérieur à 1,2 ; les étages supérieurs au vide. "
                    + "Le Δv de la fusée est découpé de la même façon, voir plus bas.\n\n"
                    + "La réserve de la fusée est calculée par milieu : les étages sont pris dans l ordre d allumage, du bas, et tant que la part atmosphérique du trajet n est pas couverte, ils comptent au sol, ensuite sous vide. Elle peut donc différer un peu du chiffre affiché par le jeu. Ni ce chiffre ni le total sous vide ne conviennent à la comparaison : le premier sous-estime les étages supérieurs, le second surestime les inférieurs. Dans l'espace, c'est exactement le chiffre du jeu. Le calcul par milieu sert sur le pas de tir, en vol atmosphérique et au hangar, et les valeurs au sol n'y couvrent qu'une montée ou une descente qui vient tout de suite. Un air sous 1 kPa ne compte pas comme atmosphère.\n\n"
                    + "Le rapport poussée/poids au décollage est désormais vérifié, pas seulement conseillé. La poussée de l étage et la masse viennent du jeu, la gravité du corps de départ. Sous 1,2 un avertissement apparaît ; sous 1,0 il est net : la fusée ne décollera pas.\n\nPour l étage qui brûle en ce moment, le Δv est pris à la pression extérieure réelle, telle que le jeu la calcule."),
                new Section("Ce que signifie « estimation approximative »",
                    "Le trajet passe là où la carte Δv ne décrit aucun transfert : entre deux "
                    + "planètes en contournant le monde d'origine, ou entre des corps sur des "
                    + "orbites presque identiques.\n\n"
                    + "Dans ces cas le chiffre est SURESTIMÉ."),
                new Section("Précision",
                    "Transferts, captures et corrections - environ 1,5% : mécanique orbitale "
                    + "pure.\n\n"
                    + "Ascension depuis la surface - jusqu'à 10% d'écart sur les petits corps "
                    + "irréguliers. Il n'y a pas de chiffre correct ici : cela dépend de la "
                    + "fusée et du profil d'ascension.\n\n"
                    + "L'aérofreinage est compté comme gratuit. En pratique il faut plusieurs "
                    + "passages et corrections - prévoyez une marge. « moteur N » à côté d\'un zéro : ce que coûterait ce freinage au moteur. Plus le nombre est grand, moins on peut compter sur l\'atmosphère : à grande vitesse d\'entrée un passage ne suffit pas, gardez une réserve.\n\n"
                    + "Les chiffres supposent une manœuvre au bon endroit : capture et départ au périapside, ascension avec basculement précoce. Ailleurs, la même manœuvre coûte plus cher, parfois une fois et demie.\n\nL ascension depuis un corps sans atmosphère est de plus inatteignable par nature : le chiffre est le Δv d un lancement horizontal idéal au ras du sol. Un bon profil dépense 5–10% de plus, une montée verticale suivie d une circularisation environ un tiers de plus."),
                new Section("Journal de vol",
                    "Chaque étape terminée est ajoutée au fichier\n"
                    + "GameData/KerbNavigator/PluginData/flight-log.csv : date, vaisseau, "
                    + "trajet, manœuvre, plan et réel.\n\n"
                    + "L écriture est immédiate et non sur bouton : un plantage ne doit pas "
                    + "emporter les données. Le format est un CSV à point-virgule.\n\n"
                    + "À quoi bon. Les chiffres des corps d origine sont vérifiés par la "
                    + "communauté ; ceux des packs de planètes sont calculés et vérifiés "
                    + "par personne en jeu.\n\n"
                    + "Rien n est envoyé nulle part. Le fichier reste sur le disque."),
            } },

            { Lang.Spanish, new[] {
                new Section("Qué hace este plugin",
                    "Calcula cuánto cuesta un viaje y reparte ese coste en etapas: "
                    + "despegue, maniobra de salida, frenado de captura, aterrizaje. Elige "
                    + "origen y destino y verás el precio de cada paso y el total.\n\n"
                    + "Su momento es mientras el cohete aún se diseña. En el hangar se ve "
                    + "de inmediato si el Δv alcanza y en qué etapa se acabaría.\n\n"
                    + "En vuelo muestra lo mismo desde donde estás: las etapas cumplidas "
                    + "van en verde y el total dice cuánto queda desde aquí.\n\n"
                    + "Funciona con cualquier pack de planetas: masas, órbitas y relieve se "
                    + "leen directamente de tu partida."),
                new Section(global::KerbNavigator.Launch.TravelHelp.ModesTitle(Lang.Spanish), global::KerbNavigator.Launch.TravelHelp.Modes(Lang.Spanish)),
                new Section(global::KerbNavigator.Launch.TravelHelp.IncludedTitle(Lang.Spanish), global::KerbNavigator.Launch.TravelHelp.Included(Lang.Spanish)),
                new Section("Qué no hace este plugin",
                    "No tiene en cuenta las asistencias gravitatorias: un viaje a Jool vía Eve "
                    + "es bastante más barato de lo mostrado.\n\n"
                    + "No elige fechas por sí mismo: las transferencias interplanetarias se calculan según la ventana de lanzamiento más próxima que encuentra la pestaña «Ventanas»."),
                new Section("Qué hacen las casillas",
                    "Ascenso - la ruta empieza en la superficie. Desmárquela si la nave ya "
                    + "está en órbita.\n\n"
                    + "Aterrizaje - la ruta termina en la superficie del destino en lugar de "
                    + "en órbita baja. La escala tiene su propia casilla, véase más abajo.\n\n"
                    + "Aerofrenado - frenar contra la atmósfera en vez de gastar combustible. "
                    + "Solo en cuerpos con atmósfera y solo al descender.\n\n"
                    + "Regreso - calcular también la vuelta. Regresa al mismo punto de partida."),
                new Section("Suma de etapas seleccionadas",
                    "Haz clic en líneas de la tabla: se iluminan y su suma aparece bajo la tabla. Otro "
                    + "clic quita la línea, «×» lo borra todo. Un clic en el encabezado «Viaje de vuelta» "
                    + "selecciona todo el camino de regreso: se ve cuánto Δv guardar para volver.\n\n"
                    + "Se suma exactamente lo que muestran las líneas seleccionadas: un rango de mínimo a "
                    + "máximo, una línea «aero» junto con su corrección de inclinación, un ascenso empezado "
                    + "por lo que le queda, las etapas hechas según el plan, no el gasto real.\n\n"
                    + "La selección es un borrador: no se guarda y se borra en cuanto cambia la ruta. Las "
                    + "ventanas de lanzamiento solo cambian los números, y la suma los sigue."),
                new Section("Contar el progreso (en vuelo)",
                    "En vuelo el plugin mira dónde está la nave y marca en verde las etapas "
                    + "cumplidas. Siguen en la tabla, pero ya no cuentan en el total. La "
                    + "cifra de abajo responde: cuánto queda desde aquí.\n\n"
                    + "Desmarca la casilla y el total vuelve a cubrir toda la ruta, del "
                    + "despegue al regreso. Para eso sirve el plugin en el hangar.\n\n"
                    + "Solo se distinguen superficie y órbita. Durante la transferencia la "
                    + "maniobra de salida sigue contando como pendiente, aunque ya esté "
                    + "hecha.\n\n"
                    + "El regreso se lee como la ida. De vuelta en la órbita de partida el "
                    + "plugin dirá que aún debes salir: la ruta pasa dos veces por esa "
                    + "órbita. El error va siempre en un sentido - lo que queda se muestra "
                    + "con margen.\n\n"
                    + "Si el plugin se equivoca, haz clic derecho en una línea de la tabla: todo hasta ella inclusive queda marcado como hecho. Otro clic derecho en la misma línea devuelve el modo automático. El clic izquierdo es para la suma de etapas, ver arriba.\n\nLos aterrizajes se recuerdan y se guardan con la nave en la partida: es el aterrizaje lo que distingue una órbita de ida de la misma órbita de vuelta.\n\n"
                    + "Las etapas hechas muestran el gasto real en vez de la palabra hecho. Se mide integrando el empuje de los motores, no por la caída de la reserva.\n\nUna etapa se cuenta hasta que empieza la siguiente: la maniobra de salida cierra el despegue, la llegada a un cuerpo abre la captura, el encendido que lleva el periapsis bajo la superficie o dentro de la atmósfera abre el aterrizaje, separarse del suelo abre un despegue. Todo lo que queda en medio va a una sola línea, sean cuantos sean los encendidos y las pausas: la circularización al despegue, las maniobras en órbita del destino a la captura. Mientras no empiece la etapa siguiente, el número crece.\n\nSi el complemento no vio empezar una etapa - la ruta se creó o cambió cuando ya había quedado atrás -, queda el simple hecho. Igual en las líneas sin comienzo propio: su gasto está en la línea de al lado. El total sigue siendo correcto.\n\nLa línea «Gastado en este viaje» bajo la tabla es todo el gasto del viaje elegido en Desde, Escala y Hasta. La cuenta empieza con el primer encendido tras esa elección, las casillas no la cambian. Un encendido con otra elección la empieza de nuevo.\n\nEl botón «Crear maniobra» de abajo crea el nodo de la etapa siguiente, como en las ventanas de lanzamiento, y abre las maniobras: transferencia a una luna o planeta, regreso desde una luna, circularización. En ascenso y aterrizaje está en gris: allí no hay nodos."),
                new Section("Escala en el camino",
                    "Una ruta puede pasar por un cuerpo intermedio: Kerbin → Mun → Minmus.\n\n"
                    + "Las escalas solo se ofrecen dentro de UN sistema - un planeta y sus "
                    + "lunas. Parar en Ike camino a Duna no tiene sentido: Ike está dentro del "
                    + "sistema de Duna.\n\n"
                    + "El regreso va directo al inicio, sin escalas.\n\n"
                    + "Aterrizar o no en la escala es una casilla aparte, junto a su selector. Pasar de largo y posarse antes de seguir difieren en más de mil Δv."),
                new Section("De dónde salen los números",
                    "Cuerpos originales - valores verificados por la "
                    + "comunidad en miles de vuelos.\n\n"
                    + "Cuerpos de packs de planetas - calculados desde su partida: masas, "
                    + "órbitas y relieve se leen directamente de KSP.\n\n"
                    + "Si un mod reescala el sistema (JNSQ, Sigma Dimensions), los valores "
                    + "verificados dejan de aplicarse y todo se recalcula."),
                new Section("Transferencia interplanetaria - según la ventana de lanzamiento",
                    "La salida hacia otro planeta es una sola línea, «Impulso de transferencia». Salir de la esfera de influencia y la transferencia misma son un solo encendido en órbita baja: el mapa Δv lo divide en dos líneas, pero se hace de una vez.\n\n"
                    + "Los costes de eyección y captura salen de la ventana de lanzamiento, la misma que muestra la pestaña «Ventanas»: salida desde una órbita baja circular de 0° (80 km en Kerbin), cambio de plano dentro de la eyección, captura en la órbita baja del destino. Por eso esa transferencia no tiene rango.\n\n"
                    + "Desde una luna la nave llega al planeta por una órbita alargada con periapsis a baja altura. No hace falta circularizar: el encendido en el periapsis es menor que el de la ventana en la velocidad que ya lleva. En una luna de Kerbin o de un planeta sin atmósfera no hay línea de captura y el encendido es menor en el coste de la transferencia a la luna; en las demás la captura a la órbita alargada sigue como línea y el encendido es menor en la parte «baja ↔ alargada». Salir de la luna y este encendido forman un solo impulso hacia adelante que la atmósfera no puede sustituir, por eso esa captura se paga aunque esté marcado «Aerofrenado». Hacia una luna es igual: la captura de la ventana es menor en la misma parte, sin encendido desde la órbita baja.\n\n"
                    + "La ventana es la más próxima. El regreso y las transferencias siguientes usan la primera ventana tras la llegada. Bajo la tabla se indica qué ventana usa cada transferencia y cuándo es.\n\n"
                    + "Mientras se busca la ventana -una fracción de segundo- o si no la hay, las líneas siguen el mapa Δv, con el cambio de plano como rango.\n\nDel mismo modo, según la ventana de la pareja, se calcula la transferencia directa entre lunas de un mismo planeta (Mun → Minmus, Laythe → Tylo).\n\nLa salida de una luna hacia otro planeta se calcula con el mismo plan de salida que en «Ventanas»: el primer impulso en la fila de la luna y el segundo, si lo hay, en el impulso de transferencia. Mientras se calcula el plan, o si no lo hay, valen las cifras del mapa descritas arriba. El «?» junto al aerofrenado explica dónde un cero no es del todo cierto.\n\nDel mismo modo, por la ventana de la pareja, se calcula el traslado directo entre lunas de un planeta (Mun → Minmus, Laythe → Tylo).\n\nLa salida de una luna hacia otro planeta usa el mismo plan de salida que las ventanas de lanzamiento: el primer impulso va en la fila de la luna y el segundo, si lo hay, en el impulso de traslado. Con una nave en órbita de la luna se calcula desde su órbita; si no, desde una circular baja; desde otra órbita el precio puede cambiar. Mientras el plan se calcula o si no existe, valen las cifras del mapa. El «?» junto al aerofrenado dice dónde un cero no es del todo cierto."),
                new Section("Por qué el frenado muestra un rango",
                    "El rango viene del cambio de plano, que ya no tiene fila propia: va "
                    + "incluido en el frenado del mismo cuerpo.\n\n"
                    + "Es más honesto. Un plano no corregido en ruta no desaparece: vuelve "
                    + "como velocidad extra en la llegada y cae entero en el precio de la "
                    + "captura.\n\n"
                    + "El extremo bajo supone que el nodo coincidió con la transferencia. "
                    + "Con Moho - 7° de inclinación y órbita alargada - no pasa casi nunca: "
                    + "presupuesta el extremo alto.\n\n"
                    + "La inclinación sale más barata en la maniobra de salida de casa.\n\n"
                    + "Dentro del sistema de un planeta la ruta se elige por el extremo alto: "
                    + "un rodeo por una luna con atmósfera, más barato sin la corrección pero "
                    + "inclinado, pierde frente a la transferencia directa.\n\n"
                    + "Todos los demás pasos son una cifra única."),
                new Section("Altura de la órbita baja",
                    "10 km sobre la atmósfera o sobre el relieve - convención del mapa Δv.\n\n"
                    + "Para cuerpos de mods el relieve viene directo del juego, así que la "
                    + "órbita puede quedar más alta de lo habitual. Priax tiene montañas de "
                    + "37 km con un radio de 74 km."),
                new Section("Atmósfera y vacío: para qué los subtotales",
                    "El impulso específico de un motor en atmósfera es un tercio menor que en "
                    + "vacío, así que una cifra única no ayuda a planificar etapas.\n\n"
                    + "Dimensione las etapas de lanzamiento con valores ASL y mantenga la "
                    + "relación empuje/peso por encima de 1,2; las superiores, con vacío. El "
                    + "Δv del cohete se divide igual, véase más abajo.\n\n"
                    + "La reserva del cohete se calcula por medio: las etapas se toman en orden de encendido, de abajo arriba, y mientras no se cubra la parte atmosférica de la ruta cuentan al nivel del mar, después en vacío. Por eso puede diferir un poco de la cifra que muestra el juego. Ni esa cifra ni el total en vacío sirven para comparar: la primera subestima las etapas superiores, la segunda sobrestima las inferiores. En el espacio es exactamente la cifra del juego. El cálculo por medio se usa en la plataforma, en vuelo atmosférico y en el hangar, y allí los valores en superficie solo cubren un ascenso o descenso que viene a continuación. El aire por debajo de 1 kPa no cuenta como atmósfera.\n\n"
                    + "La relación empuje/peso al despegar ahora se comprueba, no solo se aconseja. El empuje de la etapa y la masa vienen del juego; la gravedad, del cuerpo de partida. Por debajo de 1,2 aparece un aviso; por debajo de 1,0 es tajante: el cohete no despegará.\n\nPara la etapa que está encendida ahora, el Δv se toma a la presión exterior real, tal como la calcula el juego."),
                new Section("Qué significa «estimación aproximada»",
                    "La ruta pasa por donde el mapa Δv no describe transferencias: entre dos "
                    + "planetas evitando el mundo natal, o entre cuerpos en órbitas casi "
                    + "idénticas.\n\nEn esos casos la cifra está SOBRESTIMADA."),
                new Section("Precisión",
                    "Transferencias, capturas y correcciones - alrededor del 1,5%: mecánica "
                    + "orbital pura.\n\n"
                    + "Ascenso desde la superficie - hasta un 10% de desviación en cuerpos "
                    + "pequeños e irregulares. Aquí no existe un número correcto: depende del "
                    + "cohete y del perfil de ascenso.\n\n"
                    + "El aerofrenado se cuenta como gratuito. En la práctica requiere varias "
                    + "pasadas y correcciones - deje margen. «motor N» junto a un cero es lo que costaría este frenado con el motor. Cuanto mayor, menos se puede contar con la atmósfera: con mucha velocidad de entrada una pasada no basta, lleve una reserva.\n\n"
                    + "Las cifras suponen la maniobra en el punto correcto: captura y salida en el periapsis, ascenso con inclinación temprana. Hecha en otro sitio cuesta más, a veces vez y media.\n\nEl ascenso desde un cuerpo sin atmósfera es además inalcanzable por naturaleza: la cifra es el Δv de un lanzamiento horizontal ideal a ras de superficie. Un buen perfil gasta un 5–10% más, y una subida vertical con circularización posterior alrededor de un tercio más."),
                new Section("Registro de vuelos",
                    "Cada etapa terminada se añade al archivo\n"
                    + "GameData/KerbNavigator/PluginData/flight-log.csv: fecha, nave, ruta, "
                    + "maniobra, plan y real.\n\n"
                    + "Se escribe al momento y no con un botón: un cierre inesperado no debe "
                    + "llevarse lo reunido. El formato es CSV con punto y coma.\n\n"
                    + "Para qué. Las cifras de los cuerpos originales están verificadas por "
                    + "la comunidad; las de los packs de planetas están calculadas y nadie "
                    + "las ha comprobado en el juego.\n\n"
                    + "No se envía nada a ninguna parte. El archivo solo está en el disco."),
            } },

            { Lang.Italian, new[] {
                new Section("Cosa fa questo plugin",
                    "Calcola quanto costa un viaggio e divide il costo in tappe: decollo, "
                    + "manovra di partenza, frenata di cattura, atterraggio. Scegli da dove "
                    + "e verso dove: vedrai il prezzo di ogni passo e il totale.\n\n"
                    + "Il suo momento è mentre il razzo è ancora in progetto. Nell hangar "
                    + "si vede subito se il Δv basta e a quale tappa finirebbe.\n\n"
                    + "In volo mostra lo stesso a partire da dove sei: le tappe compiute "
                    + "sono verdi e il totale dice quanto manca da qui.\n\n"
                    + "Funziona con qualsiasi pacchetto planetario: masse, orbite e rilievo "
                    + "sono letti direttamente dalla tua partita."),
                new Section(global::KerbNavigator.Launch.TravelHelp.ModesTitle(Lang.Italian), global::KerbNavigator.Launch.TravelHelp.Modes(Lang.Italian)),
                new Section(global::KerbNavigator.Launch.TravelHelp.IncludedTitle(Lang.Italian), global::KerbNavigator.Launch.TravelHelp.Included(Lang.Italian)),
                new Section("Cosa questo plugin non fa",
                    "Non tiene conto delle fionde gravitazionali: un viaggio verso Jool "
                    + "passando per Eve è nettamente più economico di quanto mostrato.\n\n"
                    + "Non sceglie le date da solo: i trasferimenti interplanetari sono calcolati secondo la finestra di lancio più vicina trovata dalla scheda «Finestre»."),
                new Section("Cosa fanno le caselle",
                    "Ascesa - la rotta parte dalla superficie. Deselezionala se il veicolo è "
                    + "già in orbita.\n\n"
                    + "Atterraggio - la rotta termina sulla superficie del bersaglio anziché "
                    + "in orbita bassa. Lo scalo ha una sua casella, vedi sotto.\n\n"
                    + "Aerofrenata - frenare contro l'atmosfera invece di usare il motore. "
                    + "Solo su corpi con atmosfera e solo in discesa.\n\n"
                    + "Ritorno - calcolare anche il viaggio di rientro. Torna là da dove sei "
                    + "partito."),
                new Section("Somma delle tappe selezionate",
                    "Clicca le righe della tabella: si illuminano e sotto la tabella compare la loro "
                    + "somma. Un altro clic toglie la riga, «×» toglie tutto. Un clic sull'intestazione "
                    + "«Viaggio di ritorno» seleziona tutto il ritorno: si vede quanto Δv tenere per "
                    + "tornare a casa.\n\n"
                    + "Si somma esattamente ciò che mostrano le righe selezionate: un intervallo dal minimo "
                    + "al massimo, una riga «aero» insieme alla sua correzione d'inclinazione, un'ascesa "
                    + "iniziata per quanto ne resta, le tappe fatte secondo il piano, non la spesa reale.\n\n"
                    + "La selezione è una brutta copia: non viene salvata e si azzera appena cambia il "
                    + "percorso. Le finestre di lancio cambiano solo i numeri, e la somma li segue."),
                new Section("Conta il progresso (in volo)",
                    "In volo il plugin guarda dove si trova la nave e segna in verde le "
                    + "tappe compiute. Restano nella tabella, ma non entrano più nel "
                    + "totale. Il numero in basso risponde: quanto manca da qui.\n\n"
                    + "Togli la spunta e il totale copre di nuovo l intero percorso, dal "
                    + "decollo al ritorno. È a questo che serve il plugin nell hangar.\n\n"
                    + "Si distinguono solo superficie e orbita. Durante il trasferimento la "
                    + "manovra di partenza conta ancora come da fare, benché sia già "
                    + "eseguita.\n\n"
                    + "Il ritorno viene letto come l andata. Tornato nell orbita di "
                    + "partenza, il plugin dirà che devi ancora partire: il percorso passa "
                    + "due volte per quell orbita. L errore va sempre in una direzione - il "
                    + "resto è mostrato con margine.\n\n"
                    + "Se il plugin sbaglia, fai clic destro su una riga della tabella: tutto fino a essa compresa viene segnato come fatto. Un altro clic destro sulla stessa riga restituisce l'automatico. Il clic sinistro serve per la somma delle tappe, vedi sopra.\n\nGli atterraggi vengono ricordati e salvati con la nave: è l atterraggio a distinguere un orbita all andata dalla stessa orbita al ritorno.\n\n"
                    + "Le tappe compiute mostrano la spesa reale al posto della parola fatto. È misurata integrando la spinta dei motori, non dal calo della riserva.\n\nUna tappa si conta finché non inizia la successiva: la manovra di partenza chiude il decollo, l arrivo presso un corpo apre la cattura, l accensione che porta il periasse sotto la superficie o in atmosfera apre l atterraggio, lo stacco dal suolo apre un decollo. Tutto ciò che sta in mezzo va in una sola riga, qualunque sia il numero di accensioni e di pause: la circolarizzazione al decollo, le manovre in orbita attorno alla meta alla cattura. Finché la tappa successiva non inizia, il numero cresce.\n\nSe il plugin non ha visto iniziare una tappa - rotta creata o cambiata quando era già alle spalle -, resta il semplice fatto. Così anche le righe senza un inizio proprio: la loro spesa è nella riga accanto. Il totale resta corretto.\n\nLa riga «Speso in questo viaggio» sotto la tabella è tutta la spesa del viaggio scelto in Da, Scalo e A. Il conto parte dalla prima accensione dopo quella scelta, le caselle non lo cambiano. Un'accensione con una scelta diversa lo fa ripartire.\n\nIl pulsante «Crea manovra» in basso crea il nodo della tappa successiva, come nelle finestre di lancio, e apre le manovre: trasferimento a una luna o a un pianeta, ritorno da una luna, circolarizzazione. In decollo e atterraggio è grigio: lì non ci sono nodi."),
                new Section("Scalo lungo il percorso",
                    "Una rotta può passare per un corpo intermedio: Kerbin → Mun → Minmus.\n\n"
                    + "Gli scali sono proposti solo all'interno di UN sistema - un pianeta e "
                    + "le sue lune. Fermarsi a Ike andando verso Duna non ha senso: Ike si "
                    + "trova dentro il sistema di Duna.\n\n"
                    + "Il ritorno va dritto alla partenza, saltando gli scali.\n\n"
                    + "Se atterrare allo scalo è una casella a parte, accanto alla sua scelta. Passare oltre e atterrare prima di ripartire differiscono di oltre mille Δv."),
                new Section("Da dove vengono i numeri",
                    "Corpi di base - valori verificati dalla "
                    + "comunità su migliaia di voli.\n\n"
                    + "Corpi dei pacchetti planetari - calcolati dalla tua partita: masse, "
                    + "orbite e rilievo sono letti direttamente da KSP.\n\n"
                    + "Se un mod riscala il sistema (JNSQ, Sigma Dimensions), i valori "
                    + "verificati non valgono più e tutto viene ricalcolato."),
                new Section("Trasferimento interplanetario - secondo la finestra di lancio",
                    "La partenza verso un altro pianeta è una sola riga, «Accensione di trasferimento». Uscire dalla sfera d'influenza e il trasferimento stesso sono un'unica accensione in orbita bassa: la mappa Δv la divide in due righe, ma si esegue in una volta.\n\n"
                    + "I costi di espulsione e cattura vengono dalla finestra di lancio, la stessa che mostra la scheda «Finestre»: partenza da un'orbita bassa circolare a 0° (80 km a Kerbin), cambio di piano dentro l'espulsione, cattura nell'orbita bassa del bersaglio. Per questo un tale trasferimento non ha intervallo.\n\n"
                    + "Da una luna il veicolo arriva al pianeta su un'orbita allungata con periasse a bassa quota. Non serve circolarizzare: l'accensione al periasse è minore di quella della finestra per la velocità già acquisita. Per una luna di Kerbin o di un pianeta senza atmosfera non c'è la riga di cattura e l'accensione è minore del costo del trasferimento verso la luna; per le altre la cattura sull'orbita allungata resta una riga e l'accensione è minore della quota «bassa ↔ allungata». Lasciare la luna e questa accensione formano un'unica spinta in avanti che l'atmosfera non può sostituire, perciò quella cattura si paga anche con «Aerofrenata» spuntata. Verso una luna è lo stesso: la cattura della finestra è minore della stessa quota, senza accensione dall'orbita bassa.\n\n"
                    + "La finestra è la più vicina. Il ritorno e i trasferimenti successivi usano la prima finestra dopo l'arrivo. Sotto la tabella è scritto quale finestra usa ogni trasferimento e quando cade.\n\n"
                    + "Finché la finestra viene cercata - una frazione di secondo - o se non c'è, le righe seguono la mappa Δv, con il cambio di piano come intervallo.\n\nAllo stesso modo, secondo la finestra della coppia, è calcolato il trasferimento diretto tra lune dello stesso pianeta (Mun → Minmus, Laythe → Tylo).\n\nLa partenza da una luna verso un altro pianeta è calcolata con lo stesso piano di partenza di «Finestre»: la prima accensione nella riga della luna, la seconda, se c’è, nell’accensione di trasferimento. Mentre il piano si calcola, o se manca, valgono i valori della mappa descritti sopra. Il «?» accanto all’aerofrenata dice dove uno zero non è del tutto vero.\n\nAllo stesso modo, con la finestra della coppia, si calcola il trasferimento diretto tra lune di un pianeta (Mun → Minmus, Laythe → Tylo).\n\nLa partenza da una luna verso un altro pianeta segue lo stesso piano di partenza delle finestre di lancio: la prima spinta nella riga della luna, la seconda, se c'è, nella spinta di trasferimento. Con una nave in orbita attorno alla luna si parte dalla sua orbita, altrimenti da una circolare bassa; da un'altra orbita il prezzo può cambiare. Finché il piano si calcola o manca, valgono i dati della mappa. Il «?» accanto all'aerofrenata dice dove uno zero non è del tutto vero."),
                new Section("Perché la frenata mostra un intervallo",
                    "L intervallo viene dal cambio di piano, che non ha più una riga "
                    + "propria: è compreso nella frenata allo stesso corpo.\n\n"
                    + "È più onesto. Un piano non corretto in rotta non sparisce: torna come "
                    + "velocità in più all arrivo e finisce tutto nel prezzo della "
                    + "cattura.\n\n"
                    + "L estremo basso presuppone che il nodo coincidesse col trasferimento. "
                    + "Con Moho - 7° di inclinazione e orbita allungata - non accade quasi "
                    + "mai: prevedi l estremo alto.\n\n"
                    + "L inclinazione costa meno nella manovra di partenza da casa.\n\n"
                    + "Nel sistema di un pianeta il percorso si sceglie sull estremo alto: "
                    + "una deviazione per una luna con atmosfera, più economica senza "
                    + "correzione ma inclinata, perde contro il trasferimento diretto.\n\n"
                    + "Ogni altro passo è un numero solo."),
                new Section("Quota dell'orbita bassa",
                    "10 km sopra l'atmosfera o sopra il rilievo - convenzione della mappa Δv.\n\n"
                    + "Per i corpi dei mod il rilievo arriva direttamente dal gioco, quindi "
                    + "l'orbita può essere più alta del solito. Priax ha montagne di 37 km con "
                    + "un raggio di 74 km."),
                new Section("Atmosfera e vuoto: a cosa servono i parziali",
                    "L'impulso specifico di un motore in atmosfera è circa un terzo più basso "
                    + "che nel vuoto, quindi un numero unico non aiuta a progettare gli stadi.\n\n"
                    + "Dimensiona gli stadi di lancio sui valori ASL mantenendo il rapporto "
                    + "spinta/peso sopra 1,2; quelli superiori sul vuoto. Il Δv del razzo "
                    + "è suddiviso allo stesso modo, vedi sotto.\n\n"
                    + "La riserva del razzo è calcolata per ambiente: gli stadi si prendono in ordine di accensione, dal basso, e finché la parte atmosferica del percorso non è coperta contano al suolo, poi nel vuoto. Perciò può differire un poco dalla cifra mostrata dal gioco. Né quella cifra né il totale nel vuoto vanno bene per il confronto: la prima sottostima gli stadi superiori, il secondo sovrastima gli inferiori. Nello spazio è esattamente il numero del gioco. Il calcolo per ambiente vale sulla rampa, in volo atmosferico e nell'hangar, e lì i valori al suolo coprono solo una salita o discesa che viene subito. L'aria sotto 1 kPa non conta come atmosfera.\n\n"
                    + "Il rapporto spinta/peso al lancio ora viene verificato, non solo consigliato. Spinta dello stadio e massa vengono dal gioco, la gravità dal corpo di partenza. Sotto 1,2 compare un avviso; sotto 1,0 è netto: il razzo non si stacca.\n\nPer lo stadio acceso in questo momento il Δv è preso alla pressione esterna reale, come la calcola il gioco."),
                new Section("Cosa significa «stima approssimativa»",
                    "La rotta passa dove la mappa Δv non descrive trasferimenti: tra due "
                    + "pianeti evitando il mondo natale, o tra corpi su orbite quasi "
                    + "identiche.\n\nIn questi casi il valore è SOVRASTIMATO."),
                new Section("Precisione",
                    "Trasferimenti, catture e correzioni - circa 1,5%: pura meccanica "
                    + "orbitale.\n\n"
                    + "Ascesa dalla superficie - fino al 10% di scarto su corpi piccoli e "
                    + "irregolari. Qui non esiste un numero corretto: dipende dal razzo e dal "
                    + "profilo di salita.\n\n"
                    + "L'aerofrenata è contata come gratuita. In pratica servono più passaggi "
                    + "e correzioni - lascia margine. «motore N» accanto a uno zero è quanto costerebbe questa frenata col motore. Più è grande, meno si può contare sull\'atmosfera: ad alta velocità d\'ingresso un passaggio non basta, tieni una riserva.\n\n"
                    + "I numeri presuppongono la manovra nel punto giusto: cattura e partenza al periasse, salita con inclinazione precoce. Fatta altrove costa di più, a volte una volta e mezza.\n\nLa salita da un corpo senza atmosfera è inoltre irraggiungibile per natura: la cifra è il Δv di un lancio orizzontale ideale a filo di superficie. Un buon profilo spende il 5–10% in più, una salita verticale con successiva circolarizzazione circa un terzo in più."),
                new Section("Registro dei voli",
                    "Ogni tappa conclusa viene aggiunta al file\n"
                    + "GameData/KerbNavigator/PluginData/flight-log.csv: data, nave, "
                    + "percorso, manovra, piano e reale.\n\n"
                    + "Si scrive subito e non su pulsante: un crash non deve portarsi via "
                    + "quanto raccolto. Il formato è CSV con punto e virgola.\n\n"
                    + "A che serve. Le cifre dei corpi di base sono verificate dalla "
                    + "comunità, quelle dei pacchetti planetari sono calcolate e non "
                    + "verificate da nessuno in gioco.\n\n"
                    + "Non viene inviato nulla da nessuna parte. Il file sta sul disco."),
            } },

            { Lang.Portuguese, new[] {
                new Section("O que este plugin faz",
                    "Calcula quanto custa uma viagem e divide o custo em etapas: "
                    + "decolagem, manobra de saída, frenagem de captura, pouso. Escolha de "
                    + "onde e para onde e verá o preço de cada passo e o total.\n\n"
                    + "A hora dele é enquanto o foguete ainda está sendo projetado. No "
                    + "hangar dá para ver na hora se o Δv chega e em que etapa acabaria.\n\n"
                    + "Em voo mostra o mesmo a partir de onde você está: as etapas "
                    + "cumpridas ficam verdes e o total diz quanto falta daqui.\n\n"
                    + "Funciona com qualquer pacote de planetas: massas, órbitas e relevo "
                    + "são lidos direto do seu jogo."),
                new Section(global::KerbNavigator.Launch.TravelHelp.ModesTitle(Lang.Portuguese), global::KerbNavigator.Launch.TravelHelp.Modes(Lang.Portuguese)),
                new Section(global::KerbNavigator.Launch.TravelHelp.IncludedTitle(Lang.Portuguese), global::KerbNavigator.Launch.TravelHelp.Included(Lang.Portuguese)),
                new Section("O que este plugin não faz",
                    "Não considera assistências gravitacionais: uma viagem a Jool via Eve é "
                    + "bem mais barata do que o mostrado.\n\n"
                    + "Não escolhe datas sozinho: as transferências interplanetárias são calculadas pela janela de lançamento mais próxima encontrada pela aba “Janelas”."),
                new Section("O que fazem as caixas de seleção",
                    "Subida - a rota começa na superfície. Desmarque se a nave já está em "
                    + "órbita.\n\n"
                    + "Pouso - a rota termina na superfície do destino, não em órbita baixa. "
                    + "A escala tem a sua própria caixa, veja abaixo.\n\n"
                    + "Aerofrenagem - frear contra a atmosfera em vez de gastar combustível. "
                    + "Só em corpos com atmosfera e só na descida.\n\n"
                    + "Retorno - calcular também a volta. Ela retorna ao ponto de partida."),
                new Section("Soma das etapas selecionadas",
                    "Clique em linhas da tabela: elas se acendem, e a soma aparece sob a tabela. Outro "
                    + "clique tira a linha, «×» limpa tudo. Um clique no título «Viagem de volta» seleciona "
                    + "todo o caminho de volta: dá para ver quanto Δv guardar para voltar.\n\n"
                    + "Soma-se exatamente o que as linhas selecionadas mostram: um intervalo do mínimo ao "
                    + "máximo, uma linha «aero» junto com sua correção de inclinação, uma subida já começada "
                    + "pelo que falta, as etapas feitas pelo plano, não pelo gasto real.\n\n"
                    + "A seleção é um rascunho: não vai para o save e some assim que a rota muda. As janelas "
                    + "de lançamento só mudam os números, e a soma acompanha."),
                new Section("Contar o progresso (em voo)",
                    "Em voo o plugin olha onde a nave está e marca de verde as etapas "
                    + "cumpridas. Continuam na tabela, mas já não contam no total. O número "
                    + "abaixo responde: quanto falta daqui.\n\n"
                    + "Desmarque a caixa e o total volta a cobrir a rota inteira, da "
                    + "decolagem ao retorno. É para isso que o plugin serve no hangar.\n\n"
                    + "Só se distinguem superfície e órbita. Durante a transferência a "
                    + "manobra de saída ainda conta como pendente, embora já esteja "
                    + "feita.\n\n"
                    + "O retorno é lido como a ida. De volta à órbita de partida o plugin "
                    + "dirá que ainda falta sair: a rota passa duas vezes por essa órbita. "
                    + "O erro vai sempre no mesmo sentido - o que falta é mostrado com "
                    + "folga.\n\n"
                    + "Se o plugin errar, clique com o botão direito numa linha da tabela: tudo até ela inclusive fica marcado como feito. Outro clique com o botão direito na mesma linha devolve o automático. O clique esquerdo é para a soma das etapas, veja acima.\n\nOs pousos são lembrados e guardados junto com a nave no save: é o pouso que distingue uma órbita na ida da mesma órbita na volta.\n\n"
                    + "As etapas cumpridas mostram o gasto real em vez da palavra feito. É medido integrando o empuxo dos motores, não pela queda da reserva.\n\nUma etapa é contada até começar a seguinte: a manobra de partida encerra a decolagem, a chegada a um corpo abre a captura, o acionamento que leva o periápside para baixo da superfície ou para dentro da atmosfera abre o pouso, sair do chão abre uma decolagem. Tudo entre elas vai para uma só linha, quaisquer que sejam os acionamentos e as pausas: a circularização para a decolagem, as manobras em órbita do destino para a captura. Enquanto a etapa seguinte não começa, o número cresce.\n\nSe o plugin não viu uma etapa começar - a rota foi criada ou mudada quando ela já tinha ficado para trás -, fica o simples feito. O mesmo nas linhas sem começo próprio: o gasto delas está na linha ao lado. O total continua correto.\n\nA linha «Gasto nesta viagem» abaixo da tabela é todo o gasto da viagem escolhida em De, Escala e Para. A contagem começa na primeira queima depois dessa escolha, as caixas de marcação não a mudam. Uma queima com outra escolha reinicia a contagem.\n\nO botão «Criar manobra» embaixo cria o nó da próxima etapa, como nas janelas de lançamento, e abre as manobras: transferência para uma lua ou planeta, retorno de uma lua, circularização. Na subida e no pouso fica cinza: não há nós ali."),
                new Section("Escala pelo caminho",
                    "Uma rota pode passar por um corpo intermediário: Kerbin → Mun → Minmus.\n\n"
                    + "Escalas só são oferecidas dentro de UM sistema - um planeta e suas "
                    + "luas. Parar em Ike a caminho de Duna não faz sentido: Ike fica dentro "
                    + "do sistema de Duna.\n\n"
                    + "A volta vai direto para o início, sem escalas.\n\n"
                    + "Pousar ou não na escala é uma caixa separada, ao lado da sua escolha. Passar direto e pousar antes de seguir diferem em mais de mil Δv."),
                new Section("De onde vêm os números",
                    "Corpos originais - valores verificados pela "
                    + "comunidade em milhares de voos.\n\n"
                    + "Corpos de pacotes de planetas - calculados a partir do seu jogo: "
                    + "massas, órbitas e relevo são lidos direto do KSP.\n\n"
                    + "Se um mod redimensiona o sistema (JNSQ, Sigma Dimensions), os valores "
                    + "verificados deixam de valer e tudo é recalculado."),
                new Section("Transferência interplanetária - pela janela de lançamento",
                    "A partida para outro planeta é uma linha só, «Queima de transferência». Sair da esfera de influência e a própria transferência são uma única queima em órbita baixa: o mapa Δv a divide em duas linhas, mas ela é feita de uma vez.\n\n"
                    + "Os custos de ejeção e captura vêm da janela de lançamento, a mesma que a aba “Janelas” mostra: partida de uma órbita baixa circular de 0° (80 km em Kerbin), mudança de plano dentro da ejeção, captura na órbita baixa do destino. Por isso essa transferência não tem intervalo.\n\n"
                    + "De uma lua a nave chega ao planeta por uma órbita alongada com periapside em baixa altitude. Não é preciso circularizar: a queima no periapside é menor que a da janela pela velocidade que já tem. Numa lua de Kerbin ou de um planeta sem atmosfera não há linha de captura e a queima é menor pelo custo da transferência até a lua; nas demais a captura para a órbita alongada continua como linha e a queima é menor pela parcela «baixa ↔ alongada». Sair da lua e esta queima formam um único impulso para a frente que a atmosfera não substitui, por isso essa captura é paga mesmo com «Aerofrenagem» marcada. Rumo a uma lua é igual: a captura da janela é menor pela mesma parcela, sem queima a partir da órbita baixa.\n\n"
                    + "A janela é a mais próxima. O retorno e as transferências seguintes usam a primeira janela após a chegada. Sob a tabela está escrito qual janela cada transferência usa e quando ela é.\n\n"
                    + "Enquanto a janela é procurada - uma fração de segundo - ou se não houver nenhuma, as linhas seguem o mapa Δv, com a mudança de plano como intervalo.\n\nDo mesmo modo, pela janela do par, é calculada a transferência direta entre luas do mesmo planeta (Mun → Minmus, Laythe → Tylo).\n\nA partida de uma lua para outro planeta é calculada pelo mesmo plano de partida do “Janelas”: a primeira queima na linha da lua e a segunda, se houver, na queima de transferência. Enquanto o plano é calculado, ou se não houver, valem os valores do mapa descritos acima. O «?» ao lado da aerofrenagem diz onde um zero não é bem verdade.\n\nDo mesmo modo, pela janela do par, calcula-se a transferência direta entre luas de um planeta (Mun → Minmus, Laythe → Tylo).\n\nA partida de uma lua para outro planeta segue o mesmo plano de partida das janelas de lançamento: a primeira queima vai na linha da lua, a segunda, se houver, na queima de transferência. Com uma nave em órbita da lua, parte-se da órbita dela; sem ela, de uma circular baixa; de outra órbita o preço pode mudar. Enquanto o plano é calculado ou se não existir, valem os números do mapa. O «?» ao lado da aerofrenagem diz onde um zero não é bem verdade."),
                new Section("Por que a frenagem mostra intervalo",
                    "O intervalo vem da mudança de plano, que já não tem linha própria: "
                    + "está incluída na frenagem no mesmo corpo.\n\n"
                    + "É mais honesto. Um plano não corrigido na rota não some: volta como "
                    + "velocidade extra na chegada e cai inteiro no preço da captura.\n\n"
                    + "O extremo baixo pressupõe que o nó coincidiu com a transferência. Com "
                    + "Moho - 7° de inclinação e órbita alongada - quase nunca coincide: "
                    + "orce pelo extremo alto.\n\n"
                    + "A inclinação sai mais barata na manobra de saída de casa.\n\n"
                    + "Dentro do sistema de um planeta a rota é escolhida pelo extremo alto: "
                    + "um desvio por uma lua com atmosfera, mais barato sem a correção mas "
                    + "inclinado, perde para a transferência direta.\n\n"
                    + "Todos os outros passos são um número só."),
                new Section("Altitude da órbita baixa",
                    "10 km acima da atmosfera ou do relevo - convenção do mapa Δv.\n\n"
                    + "Para corpos de mods o relevo vem direto do jogo, então a órbita pode "
                    + "ficar mais alta que o habitual. Priax tem montanhas de 37 km com raio "
                    + "de 74 km."),
                new Section("Atmosfera e vácuo: para que os subtotais",
                    "O impulso específico de um motor na atmosfera é cerca de um terço menor "
                    + "que no vácuo, então um número único não ajuda a planejar estágios.\n\n"
                    + "Dimensione os estágios de lançamento por valores ASL mantendo a relação "
                    + "empuxo/peso acima de 1,2; os superiores, por vácuo. O Δv do foguete é "
                    + "dividido do mesmo jeito, veja abaixo.\n\n"
                    + "A reserva do foguete é calculada por ambiente: os estágios são tomados na ordem de acionamento, de baixo para cima, e enquanto a parte atmosférica da rota não estiver coberta contam ao nível do mar; depois, no vácuo. Por isso pode diferir um pouco do número mostrado pelo jogo. Nem esse número nem o total no vácuo servem para a comparação: o primeiro subestima os estágios superiores, o segundo superestima os inferiores. No espaço é exatamente o número do jogo. O cálculo por ambiente vale na plataforma, em voo atmosférico e no hangar, e ali os valores ao nível do solo cobrem só uma subida ou descida que vem em seguida. Ar abaixo de 1 kPa não conta como atmosfera.\n\n"
                    + "A relação empuxo/peso na decolagem agora é verificada, não apenas aconselhada. O empuxo do estágio e a massa vêm do jogo; a gravidade, do corpo de partida. Abaixo de 1,2 aparece um aviso; abaixo de 1,0 ele é direto: o foguete não sai do chão.\n\nPara o estágio aceso agora, o Δv é tomado à pressão externa real, como o jogo a calcula."),
                new Section("O que significa «estimativa aproximada»",
                    "A rota passa onde o mapa Δv não descreve transferências: entre dois "
                    + "planetas evitando o mundo natal, ou entre corpos em órbitas quase "
                    + "idênticas.\n\nNesses casos o valor está SUPERESTIMADO."),
                new Section("Precisão",
                    "Transferências, capturas e correções - cerca de 1,5%: mecânica orbital "
                    + "pura.\n\n"
                    + "Subida da superfície - até 10% de desvio em corpos pequenos e "
                    + "irregulares. Aqui não existe número correto: depende do foguete e do "
                    + "perfil de subida.\n\n"
                    + "A aerofrenagem é contada como gratuita. Na prática exige várias "
                    + "passagens e correções - deixe margem. «motor N» ao lado de um zero é quanto esta frenagem custaria com o motor. Quanto maior, menos se pode contar com a atmosfera: com alta velocidade de entrada uma passagem não basta, leve uma reserva.\n\n"
                    + "Os números pressupõem a manobra no ponto certo: captura e saída no periapsis, subida com inclinação cedo. Feita em outro lugar custa mais, às vezes uma vez e meia.\n\nA subida de um corpo sem atmosfera é ainda inalcançável por natureza: o número é o Δv de um lançamento horizontal ideal rente à superfície. Um bom perfil gasta 5–10% a mais, e uma subida vertical com circularização depois cerca de um terço a mais."),
                new Section("Registro de voos",
                    "Cada etapa concluída é acrescentada ao arquivo\n"
                    + "GameData/KerbNavigator/PluginData/flight-log.csv: data, nave, rota, "
                    + "manobra, plano e real.\n\n"
                    + "É gravado na hora e não por botão: uma queda do jogo não deve levar "
                    + "o que foi reunido. O formato é CSV com ponto e vírgula.\n\n"
                    + "Para quê. Os números dos corpos originais são verificados pela "
                    + "comunidade; os dos pacotes de planetas são calculados e ninguém os "
                    + "conferiu no jogo.\n\n"
                    + "Nada é enviado a lugar nenhum. O arquivo apenas fica no disco."),
            } },

            { Lang.Japanese, new[] {
                new Section("このプラグインがすること",
                    "飛行にかかる Δv を計算し、段階ごとに分けて示します。打ち上げ、出発噴射、"
                    + "捕獲噴射、着陸。出発地と目的地を選べば、各段階の費用と合計が出ます。\n\n"
                    + "本領はロケットを設計している最中です。格納庫で、計画した任務に足りるか、"
                    + "どの段階で尽きるかがその場でわかります。\n\n"
                    + "飛行中は現在地を起点に同じものを示します。済んだ段階は緑になり、"
                    + "合計は「ここからあとどれだけ必要か」を答えます。\n\n"
                    + "どの惑星 MOD でも動きます。質量・軌道・地形はあなたのゲームから"
                    + "直接読み取ります。"),
                new Section(global::KerbNavigator.Launch.TravelHelp.ModesTitle(Lang.Japanese), global::KerbNavigator.Launch.TravelHelp.Modes(Lang.Japanese)),
                new Section(global::KerbNavigator.Launch.TravelHelp.IncludedTitle(Lang.Japanese), global::KerbNavigator.Launch.TravelHelp.Included(Lang.Japanese)),
                new Section("このプラグインがしないこと",
                    "スイングバイを考慮しません。Eve 経由で Jool へ向かう飛行は表示より大幅に安く済みます。\n\n"
                    + "日付は自分では選びません。惑星間の移動は、「打ち上げ窓」タブが見つけた直近の打ち上げウィンドウで計算します。"),
                new Section("チェックボックスの意味",
                    "上昇 - 経路が地表から始まります。機体がすでに軌道上にある場合は外してください。\n\n"
                    + "着陸 - 経路が低軌道ではなく目的地の地表で終わります。経由地には別のチェックボックスがあります。\n\n"
                    + "大気ブレーキ - 噴射の代わりに大気で減速します。大気のある天体で、降下時のみ有効です。\n\n"
                    + "帰還 - 復路も計算します。出発した場所へ戻ります。"),
                new Section("選んだ段階の合計",
                    "表の行をクリックすると強調表示され、表の下にその合計が出ます。もう一度クリックすると外れ、"
                    + "「×」ですべて解除されます。「帰路」の見出しをクリックすると帰路全体が選ばれ、帰還に残す"
                    + "Δvがひと目でわかります。\n\n"
                    + "足されるのは選んだ行に表示されている数値そのものです。範囲は下限から上限まで、「(大気)」の"
                    + "行は軌道傾斜の補正込み、始まった上昇は残りの分、完了した段階は実績ではなく計画値です。\n\n"
                    + "選択は下書きです。セーブには残らず、ルートが変わると解除されます。打ち上げウィンドウで"
                    + "変わるのは数値だけで、合計もそれに合わせて変わります。"),
                new Section("進捗を反映（飛行中）",
                    "飛行中、プラグインは船の現在位置を見て、完了した段階を緑で示します。"
                    + "表からは消えません。ただし合計には入りません。下の数字は"
                    + "「ここからあとどれだけ必要か」を答えます。\n\n"
                    + "チェックを外すと、合計はふたたび打ち上げから帰還までの全行程を"
                    + "示します。格納庫でプラグインが必要なのはこのためです。\n\n"
                    + "区別するのは地表と軌道だけです。遷移軌道を飛んでいる間は、"
                    + "出発噴射は済んでいても未実施として数えられます。\n\n"
                    + "復路は往路として読まれます。出発時の軌道に戻ると、プラグインは"
                    + "まだ出発が残っていると判断します。経路は同じ軌道を二度通るからです。"
                    + "誤差は常に一方向で、残量は多めに表示されます。\n\n"
                    + "プラグインが間違えたら、表の行を右クリックしてください。その行までが完了として扱われます。同じ行をもう一度右クリックすれば自動に戻るので、壊す心配はありません。左クリックは段階の合計用です（上記参照）。\n\n着陸は記憶され、機体と一緒にセーブデータへ保存されます。往路の軌道と復路の同じ軌道を区別できるのは着陸の有無だけだからです。\n\n"
                    + "完了した段階には「完了」の代わりに実際の消費量が出ます。エンジン推力を積分して測っており、残量の減りから求めているのではありません。\n\nある段階は次の段階が始まるまで数えます。出発噴射が上昇を締めくくり、天体への到着が捕獲の減速を開き、近点を地表の下や大気内へ下げる噴射が着陸を開き、地表を離れると上昇が始まります。その間の消費は、噴射が何回あっても、間がどれだけ空いても一つの行に入ります。円軌道化は上昇に、目的地の軌道上の操作は捕獲に含まれます。次の段階が始まるまで数値は増えます。\n\n段階の始まりをプラグインが見ていない場合 - その段階を過ぎてから経路を作ったり変えたりした場合 - は「完了」のままです。固有の始まりを持たない行も同じで、消費は隣の行にあります。合計は正しいままです。\n\n表の下の「この飛行で消費」は、「出発地」「経由」「目的地」で選んだ飛行に使った量の合計です。選んだ後の最初の噴射から数え始め、チェックボックスを変えても変わりません。別の選択で噴射すると数え直しになります。\n\n下の「マニューバーを作成」ボタンは、「打ち上げウィンドウ」と同じく次の段階のノードを置いて「マニューバ」を開きます。衛星や惑星への遷移、衛星からの帰還、円軌道化です。上昇と着陸ではノードがないため押せません。"),
                new Section("途中の経由地",
                    "経路は中継天体を経由できます: Kerbin → Mun → Minmus。\n\n"
                    + "経由地は同じ系の中でのみ選べます - 惑星とその衛星です。Duna へ向かう途中で "
                    + "Ike に寄る意味はありません。Ike は Duna の系の内側にあるからです。\n\n"
                    + "復路は経由地を通らず、出発地へ直接戻ります。\n\n"
                    + "経由地に着陸するかどうかは、その選択欄の隣にある別のチェックボックスで決めます。通過するだけの場合と、着陸してから再び飛び立つ場合とでは、千 Δv 以上違います。"),
                new Section("数値の出どころ",
                    "標準天体 - 数千回の実飛行でコミュニティが検証した値です。\n\n"
                    + "惑星 MOD の天体 - あなたのゲームから計算。質量・軌道・地形を KSP から直接読むため、"
                    + "どの MOD でも動作します。\n\n"
                    + "MOD が系の大きさを変えている場合 (JNSQ、Sigma Dimensions)、検証済みの値は適用されず"
                    + "すべて再計算されます。"),
                new Section("惑星間の移動 - 打ち上げウィンドウで計算",
                    "別の惑星への出発は「遷移噴射」の1行です。重力圏からの離脱と遷移そのものは低軌道での1回の噴射で、Δv マップは2行に分けますが、実際は一度に噴きます。\n\n"
                    + "離脱と捕獲のコストは打ち上げウィンドウ -「打ち上げ窓」タブが示すのと同じもの - から取ります。出発は低軌道高度の傾斜 0° の円軌道(Kerbin なら 80 km)、軌道面の変更は離脱噴射に含め、捕獲は目的地の低軌道へ。そのためこの移動には幅がありません。\n\n"
                    + "衛星から来る機体は、近点が低軌道の高さにある細長い軌道で惑星に到達します。円軌道化は不要で、近点での噴射はウィンドウの噴射より既に持っている速度の分だけ小さくなります。Kerbin または大気のない惑星の衛星では捕獲の行がなく、噴射は衛星への遷移の分だけ小さくなります。それ以外では細長い軌道への捕獲が1行残り、噴射は「低軌道 ↔ 細長い軌道」の分だけ小さくなります。衛星からの離脱とこの噴射は進行方向への1回の噴射にまとまり、大気では代替できないため、この捕獲は「大気ブレーキ」をオンにしても Δv がかかります。衛星へ向かう場合も同じで、ウィンドウの捕獲は同じ分だけ小さくなり、低軌道からの噴射はありません。\n\n"
                    + "ウィンドウは直近のものです。帰路と以降の移動は到着後最初のウィンドウを使います。表の下に、各移動がどのウィンドウで計算されたか、それがいつかを表示します。\n\n"
                    + "ウィンドウを探している間(一瞬です)やウィンドウがない場合は Δv マップの値で、傾斜補正は幅として表示します。\n\n同じ惑星の衛星どうしの直接遷移（Mun → Minmus、Laythe → Tylo）も、その組の打ち上げウィンドウで計算します。\n\n衛星から他の惑星への出発は、「打ち上げ窓」と同じ出発プランで計算します。1回目の噴射は衛星の行、2回目があれば遷移噴射の行です。プランの計算中や、プランがない場合は、上記のマップの値を使います。大気ブレーキの横の「?」で、0が正確でない所を確認できます。\n\n同じ惑星の衛星どうしの直接遷移（Mun → Minmus、Laythe → Tylo）も、その組のウィンドウで同じように計算します。\n\n衛星から別の惑星への出発は、打ち上げウィンドウと同じ離脱計画で計算します。最初の噴射は衛星の行に、二回目があれば遷移噴射の行に入ります。衛星の軌道に機体があればその軌道から、なければ低い円軌道からで、別の軌道からは値段が変わることがあります。計画の計算中や計画がない場合はマップの値を使います。エアロブレーキ横の「?」は、ゼロが正確でない場合を説明します。"),
                new Section("減速に幅がある理由",
                    "幅を生むのは軌道傾斜の補正です。独立した行としては表示されなくなり、"
                    + "同じ天体の減速にまとめられました。\n\n"
                    + "そのほうが正直だからです。途中で直さなかった傾斜は消えてなくならず、"
                    + "到着時の余分な速度となって、そのまま捕獲の費用に乗ります。\n\n"
                    + "下限は軌道の節が遷移と一致した場合を意味します。"
                    + "傾斜の大きい天体 - モホは 7° 傾いたうえ軌道も細長い - では"
                    + "まず一致しないので、上限で見積もってください。\n\n"
                    + "傾斜を買うなら出発時の噴射が一番安上がりです。\n\n"
                    + "惑星系の内部では経路を上限で選びます。大気のある衛星を経由する回り道は、"
                    + "修正なしでは安くても傾いていれば、直行の遷移に負けます。\n\n"
                    + "それ以外の行はすべて単一の数値です。"),
                new Section("低軌道の高度",
                    "大気または地形の 10 km 上 - Δv マップの取り決めです。\n\n"
                    + "MOD 天体では地形をゲームから直接取るため、軌道が想定より高くなることがあります。"
                    + "Priax は半径 74 km に対して高さ 37 km の山があります。"),
                new Section("大気と真空: 小計の意味",
                    "エンジンの比推力は大気中では真空中より約三分の一低いため、合計値ひとつでは"
                    + "段の設計に役立ちません。\n\n"
                    + "打ち上げ段は ASL 値で、推力重量比 1.2 以上を保って設計してください。上段は真空値で。"
                    + "機体の Δv も同じように分けて数えます。下記参照。\n\n"
                    + "ロケットの残量は環境ごとに計算します。段を点火順に下から取り、経路の大気部分が埋まるまでは地表の値で、その先は真空の値で数えます。そのため、ゲームが表示する数値と少し違うことがあります。ゲームの数値も真空の合計も比較には向きません。前者は上段を低く、後者は下段を高く見積もります。宇宙では、ゲームの数値そのものを表示します。環境ごとの計算は発射台、大気中の飛行、ハンガーで使い、地表の値はすぐ次の上昇か降下にだけ適用します。1 kPa未満の薄い大気は大気とみなしません。\n\n"
                    + "打ち上げ時の推力重量比は、助言するだけでなく実際に確認するようになりました。段の推力と機体質量はゲームから、重力は出発する天体から取ります。1.2 を下回ると警告が、1.0 を下回るとはっきりした警告が出ます。\n\n今まさに燃焼している段については、実際の外気圧での Δv を使います。発射台では地表の値と同じで、高空ではほぼ真空の値になります。"),
                new Section("「概算」の意味",
                    "Δv マップが遷移を記述していない区間を経路が通っています: 母星を経由しない"
                    + "惑星間の移動、またはほぼ同じ軌道にある天体間の移動です。\n\n"
                    + "この場合、数値は過大に出ます。"),
                new Section("精度",
                    "遷移・捕獲・補正 - 約 1.5%。純粋な軌道力学です。\n\n"
                    + "地表からの上昇 - 小さく不規則な天体では最大 10% ずれます。ここに正解の数値は"
                    + "存在しません。機体と上昇プロファイル次第です。\n\n"
                    + "大気ブレーキは無料として計算しています。実際には複数回の通過と補正が必要です。"
                    + "余裕を持たせてください。ゼロの横の「エンジン N」は、この減速をエンジンで行う場合のコストです。大きいほど大気に頼れません。突入速度が高いと1回の通過では足りないので、燃料を残しておきましょう。\n\n"
                    + "数値は噴射を正しい地点で行うことを前提にしています。捕獲と出発は近点で、上昇は早めの傾斜で。別の地点で行えば費用は増え、ときに一・五倍になります。影響圏の縁で減速すると近点での減速の約二倍かかります。\n\n大気のない天体からの上昇は、そもそも到達できない値です。示してあるのは地表すれすれを水平に発進する理想値で、実際にそう飛べば地面を突き抜けます。良い飛び方でも 5〜10% 多くかかり、垂直に上げてから円軌道化する方式では三割ほど多くかかります。"),
                new Section("飛行記録",
                    "完了した段階はそのつど\n"
                    + "GameData/KerbNavigator/PluginData/flight-log.csv に追記されます。"
                    + "日付、機体、経路、マニューバ、計画値と実績値。\n\n"
                    + "ボタンではなく即座に書き込みます。ゲームが落ちても集めた記録を"
                    + "失わないためです。形式はセミコロン区切りの CSV です。\n\n"
                    + "何のために。標準天体の数値はコミュニティが多数の飛行で検証済みですが、"
                    + "惑星 MOD の数値は計算されただけで、ゲーム内で誰も確かめていません。\n\n"
                    + "どこにも送信されません。ファイルはディスクに置かれるだけです。"),
            } },

            { Lang.Chinese, new[] {
                new Section("本插件做什么",
                    "计算一次飞行需要多少 Δv，并把它拆成各个阶段: 起飞、出发点火、"
                    + "捕获制动、着陆。选好出发地和目的地，就能看到每一步的花费和总量。\n\n"
                    + "它最有用的时候是火箭还在设计阶段。在机库里一眼就能看出储备够不够，"
                    + "以及会在哪一步用完。\n\n"
                    + "飞行中它从你当前的位置给出同样的结果: 已完成的阶段标为绿色，"
                    + "总量回答的是从这里出发还需要多少。\n\n"
                    + "支持任何行星包: 质量、轨道和地形都直接从你的游戏中读取。"),
                new Section(global::KerbNavigator.Launch.TravelHelp.ModesTitle(Lang.Chinese), global::KerbNavigator.Launch.TravelHelp.Modes(Lang.Chinese)),
                new Section(global::KerbNavigator.Launch.TravelHelp.IncludedTitle(Lang.Chinese), global::KerbNavigator.Launch.TravelHelp.Included(Lang.Chinese)),
                new Section("本插件不做什么",
                    "不考虑引力弹弓: 经由 Eve 前往 Jool 的实际花费明显低于显示值。\n\n"
                    + "不自行选择日期：星际转移按“发射窗口”标签页找到的最近发射窗口计算。"),
                new Section("复选框的作用",
                    "上升 - 路线从地表开始。如果飞船已在轨道上，请取消勾选。\n\n"
                    + "着陆 - 路线终点在目标地表，而非低轨道。中途停留另有自己的复选框，见下。\n\n"
                    + "大气制动 - 用大气减速而非点火。仅对有大气的天体、且仅在下降时有效。\n\n"
                    + "返回 - 同时计算返程。返回到出发的同一位置。"),
                new Section("所选步骤合计",
                    "点击表中的行，它们会高亮显示，表格下方出现它们的合计。再次点击可取消该行，「×」一次全部清除。"
                    + "点击「返程」标题会选中整个返程：一眼看出回程要留多少 Δv。\n\n"
                    + "相加的正是所选行里显示的数字：范围从下限到上限，「(气动)」行连同其中的倾角修正，已开始的"
                    + "上升按剩余部分，已完成的步骤按计划而不是实际消耗。\n\n"
                    + "选择只是草稿：不写进存档，路线一变就清除。发射窗口只改变数字，合计会随之更新。"),
                new Section("计入已完成（飞行中）",
                    "飞行中插件会查看飞船当前所在位置，把已完成的阶段标为绿色。"
                    + "它们仍留在表格里，但不再计入总计。下面的数字回答的是："
                    + "从这里出发还需要多少。\n\n"
                    + "取消勾选，总计就重新覆盖从起飞到返回的整条路线。"
                    + "这正是插件在机库里的用途。\n\n"
                    + "只区分地面和轨道。沿转移轨道飞行期间，出发点火仍算作待执行，"
                    + "尽管它已经完成。\n\n"
                    + "返程会被当作去程。回到出发轨道时，插件会认为你还没出发："
                    + "路线两次经过同一条轨道，无从区分。误差始终偏向一边 - "
                    + "剩余量显示得偏多。\n\n"
                    + "如果插件判断错了，右键点击表中的某一行，该行及之前的所有步骤都会标为已完成。再次右键点击同一行即可恢复自动，不会弄坏任何东西。左键点击用于步骤合计，见上文。\n\n着陆会被记住，并随飞船一起存进存档: 去程的轨道和回程的同一条轨道，只有着陆这件事能把它们区分开。\n\n"
                    + "已完成的阶段会显示实际消耗，而不是「已完成」这个词。它由发动机推力积分测得，而不是根据剩余量的下降推算。\n\n一个阶段一直计到下一阶段开始：出发机动结束上升，抵达天体开始捕获减速，把近点降到地表以下或大气层内的点火开始着陆，离开地面开始上升。其间的消耗无论点火多少次、中间停多久，都记在同一行：圆化轨道记入上升，在目标轨道上的机动记入捕获。下一阶段开始之前，数字会一直增加。\n\n如果插件没有看到某个阶段开始 - 路线是在该阶段已经过去后才制定或修改的 - 该行仍显示「已完成」。没有自己起点的行也一样：消耗记在相邻的行里。总计仍然正确。\n\n表格下方的“本次航程消耗”是在“出发”“中途停留”“目标”中所选航程的全部消耗。从做出该选择后的第一次点火开始计算，勾选框不影响它。在其他选择下点火会重新计算。\n\n下方的“创建机动”按钮与“发射窗口”中一样，为下一阶段设置节点并打开“机动”：前往卫星或行星的转移、从卫星返回、圆化轨道。上升和着陆时按钮为灰色：那里没有节点。"),
                new Section("途中停留",
                    "路线可以经过中间天体: Kerbin → Mun → Minmus。\n\n"
                    + "停留只在同一星系内提供 - 即一颗行星及其卫星。前往 Duna 途中在 Ike 停留没有意义: "
                    + "Ike 位于 Duna 星系内部。\n\n"
                    + "返程直接回到起点，不经过停留点。\n\n"
                    + "是否在停留点着陆由旁边单独的复选框决定。仅仅飞掠和着陆后再起飞，两者相差一千多 Δv。"),
                new Section("数值的来源",
                    "原版天体 - 社区在数千次飞行中验证过的数值。\n\n"
                    + "行星包天体 - 根据你的游戏计算: 质量、轨道和地形直接从 KSP 读取，因此任何行星包都能用。\n\n"
                    + "如果模组改变了星系尺度 (JNSQ、Sigma Dimensions)，验证过的数值不再适用，全部重新计算。"),
                new Section("星际转移-按发射窗口计算",
                    "前往另一颗行星只占一行：「转移点火」。离开引力范围和转移本身是在低轨道上的一次点火；Δv 图把它拆成两行，实际上一次完成。\n\n"
                    + "逃逸和捕获的花费取自发射窗口-与“发射窗口”标签页显示的相同：从低轨道高度的 0° 圆轨道出发（Kerbin 为 80 km），轨道面变更并入逃逸点火，捕获到目标的低轨道。因此这种转移没有区间。\n\n"
                    + "从卫星出发的载具沿大椭圆轨道到达行星，近拱点在低轨道高度。无需圆化：在近拱点的点火比窗口的点火少已有的那部分速度。Kerbin 或无大气行星的卫星没有捕获这一行，点火少的是转移到该卫星的花费；其他卫星保留到大椭圆轨道的捕获这一行，点火少「低轨道 ↔ 大椭圆轨道」这一份。离开卫星和这次点火合成一次朝前的点火，大气无法替代，所以即使勾选「大气制动」，这次捕获也要花费 Δv。前往卫星也一样：窗口的捕获少同样一份，不再从低轨道点火。\n\n"
                    + "窗口取最近的一个。返程和之后的转移使用到达后的第一个窗口。表格下方注明每段转移按哪个窗口计算以及它在何时。\n\n"
                    + "在寻找窗口期间（不到一秒）或没有窗口时，各行按 Δv 图计算，倾角修正显示为区间。\n\n同一行星的卫星之间的直接转移（Mun → Minmus、Laythe → Tylo）也按这一对天体的发射窗口计算。\n\n从卫星前往其他行星的出发按与“发射窗口”相同的出发方案计算：第一次点火列在卫星行，若有第二次则列在转移点火行。方案计算中或没有方案时，使用上述地图数值。大气制动旁的“?”说明0在哪些地方并不完全准确。\n\n同一行星的卫星之间的直接转移（Mun → Minmus、Laythe → Tylo）也按该组合的窗口同样计算。\n\n从卫星前往其他行星的出发，按与发射窗口相同的逃逸计划计算：第一次点火记在卫星一行，若有第二次，记在转移点火一行。卫星轨道上有飞船时按其轨道计算，否则按低圆轨道计算；从其他轨道出发价格可能不同。计划计算中或没有计划时使用地图数值。气动刹车旁的“?”说明哪里的零并不完全准确。"),
                new Section("为何制动显示区间",
                    "区间来自变轨倾角的修正。它不再单独占一行，而是并入了同一天体的制动。\n\n"
                    + "这样更诚实。途中没有修正的倾角不会消失: 它会以多余的速度在抵达时出现，"
                    + "并且全部落在捕获的开销里。\n\n"
                    + "下限意味着轨道节点恰好与转移吻合。对倾角大的天体 - "
                    + "莫霍倾斜 7°，轨道还很扁 - 这几乎不会发生，请按上限预算。\n\n"
                    + "倾角最划算的购买时机是在母星的出发点火。\n\n"
                    + "在行星系内部，路线按上限选择：经由有大气卫星的绕行，即使不算修正更便宜，"
                    + "只要轨道倾斜，就输给直接转移。\n\n"
                    + "其余每一步都是单一数值。"),
                new Section("低轨道高度",
                    "大气层或地形之上 10 公里 - 这是 Δv 图的约定。\n\n"
                    + "模组天体的地形直接取自游戏，因此轨道可能比预想的更高。Priax 半径 74 公里，"
                    + "却有 37 公里高的山。"),
                new Section("大气与真空: 小计的用处",
                    "发动机在大气中的比冲比真空低约三分之一，因此单一总数无助于规划分级。\n\n"
                    + "起飞级按海平面数值设计并保持推重比高于 1.2，上面级按真空数值。"
                    + "火箭的 Δv 也按同样方式拆分，见下。\n\n"
                    + "火箭余量按环境计算：级按点火顺序自下而上，在航线的大气段未被覆盖之前按地面数值计，之后按真空数值计。因此它可能与游戏显示的数值略有差别。游戏数值和真空总和都不适合用来比较：前者低估上面级，后者高估下面级。在太空中显示的就是游戏自己的数值。按环境计算用于发射台、大气层内飞行和机库，其中地面数值只用于紧接着的上升或下降。低于1 kPa的稀薄空气不算大气。\n\n"
                    + "起飞推重比现在会实际检查，而不只是给建议。级推力和火箭质量取自游戏，重力取自起飞所在的天体。低于 1.2 会给出提示，低于 1.0 则直接说明：火箭离不开地面。\n\n对于此刻正在工作的级，Δv 按实际舱外压力计算 - 这是游戏自己算的。在发射台上等同于地面值，到了高空就接近真空值。"),
                new Section("「粗略估算」的含义",
                    "路线经过了 Δv 图未描述转移的区段: 绕开母星的两颗行星之间，"
                    + "或轨道几乎相同的天体之间。\n\n这些情况下数值偏高。"),
                new Section("精度",
                    "转移、捕获与修正 - 约 1.5%: 纯粹的轨道力学。\n\n"
                    + "地表上升 - 在小而不规则的天体上偏差可达 10%。这里不存在正确数值: "
                    + "它取决于火箭、推重比和上升方式。\n\n"
                    + "大气制动按免费计算。实际需要多次通过和修正，请留出余量。零旁边的“发动机 N”是用发动机完成这次减速的代价。数字越大，越不能指望大气：进入速度高时一次穿越不够，请在燃料箱里留有余量。\n\n"
                    + "这些数值假定点火发生在正确的位置: 捕获和出发在近点，上升要尽早转弯。在别处点火花费更多，有时会多出一半 - 在影响球边缘减速大约是近点减速的两倍。\n\n而从无大气天体起飞的数值本身就无法达到: 给出的是贴着地面水平发射的理想 Δv，真那样飞会撞进地里。好的爬升方案要多花 5～10%，先垂直上升再圆化的方式则要多花约三分之一。"),
                new Section("飞行日志",
                    "每个完成的阶段都会追加写入\n"
                    + "GameData/KerbNavigator/PluginData/flight-log.csv: 日期、飞船、航线、"
                    + "机动、计划值与实际值。\n\n"
                    + "写入是即时的，而不是靠按钮: 游戏崩溃不应带走已积累的记录。"
                    + "格式为分号分隔的 CSV。\n\n"
                    + "为什么需要它。原版天体的数值经社区大量飞行验证，"
                    + "而行星包的数值只是算出来的，游戏里没有人核对过。\n\n"
                    + "不会发送到任何地方。文件只是存在磁盘上。"),
            } },
        };
    }
}
