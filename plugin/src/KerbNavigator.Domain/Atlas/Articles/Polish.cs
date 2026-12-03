using System.Collections.Generic;

namespace KerbNavigator.Domain.Atlas
{
    public static partial class BodyArticles
    {
        /// <summary>Статьи на польском - перевод с английского. Названия тел - латиницей, как в игре.</summary>
        private static Dictionary<string, string> PolishTexts()
        {
            return new Dictionary<string, string>
            {
                { "sun",
                    "Kerbol to gwiazda w centrum układu: wszystkie planety, księżyce i planetoidy krążą "
                    + "ostatecznie wokół niej. Sama gra nazywa ją po prostu Słońcem; nazwę Kerbol "
                    + "(Kerbal + Sol) wymyślili gracze, a później przejęli ją też twórcy. Skupia prawie całą "
                    + "masę układu, a jej strefa wpływu nie ma końca: statek może wznieść się dowolnie "
                    + "wysoko, ale nigdy naprawdę jej nie opuści.\n\n"
                    + "Lądowanie jest niemożliwe. Na długo przed widoczną powierzchnią żar niszczy wszystko, "
                    + "co nie jest osłonięte, a poniżej powierzchni nic nie przetrwa. Bliski przelot to "
                    + "raczej wyzwanie niż misja: wymaga części odpornych na ciepło, osłon i mnóstwa Δv. "
                    + "Bezpośredni spadek z orbity Kerbinu kosztuje około 8 km/s; trasa bieliptyczna przez "
                    + "odległe apocentrum kosztuje o połowę mniej, ale trwa znacznie dłużej.\n\n"
                    + "Na co dzień Kerbol liczy się podwójnie. Zasila panele słoneczne, a ich wydajność "
                    + "spada z kwadratem odległości: przy Joolu dają zaledwie kilka procent tego, co przy "
                    + "Kerbinie, a dalej są prawie bezużyteczne. A wysoka orbita wokół gwiazdy daje "
                    + "największy w całym układzie mnożnik nauki „w kosmosie”." },
                { "moho",
                    "Moho to najbliższa gwiazdy planeta, Merkury układu: mały brązowy świat bez atmosfery i "
                    + "bez księżyców. Jego orbita jest najszybsza w układzie, a do tego nachylona i "
                    + "wydłużona, więc przelot z Kerbinu walczy zarówno z różnicą płaszczyzn, jak i z ogromną "
                    + "prędkością przylotu. Słaba grawitacja Moho niewiele pomaga dzięki efektowi Obertha, a "
                    + "hamowanie na orbitę może kosztować od trzech do czterech i pół kilometra na sekundę - "
                    + "znacznie więcej niż samo lądowanie. Spośród planet podstawowej gry do Moho najdrożej "
                    + "dotrzeć.\n\n"
                    + "Powierzchnia jest stara i zwietrzała: jasne wyżyny, ciemne niziny i mnóstwo "
                    + "zatartych kraterów; najwyższe szczyty sięgają około 6,8 km. Na biegunie północnym "
                    + "leży Mohole, szyb głęboki na kilka kilometrów, słynny wśród graczy, który połyka w "
                    + "całości nieostrożne lądowniki.\n\n"
                    + "Moho obraca się bardzo wolno: dzień i noc trwają tam po kilka tygodni. Światło jest "
                    + "wielokrotnie silniejsze niż przy Kerbinie, co w dzień służy panelom, ale długą noc "
                    + "trzeba przetrwać na akumulatorach, ogniwach paliwowych lub RTG, a wiertła i silniki "
                    + "w upale mogą potrzebować radiatorów." },
                { "eve",
                    "Eve to druga planeta i najbliższy sąsiad Kerbinu, fioletowy odpowiednik Wenus z jednym "
                    + "małym księżycem, Gilly. Jej atmosfera jest najgęstsza spośród wszystkich skalistych "
                    + "ciał układu - pięciokrotnie wyższe ciśnienie niż na Kerbinie przy powierzchni i upał "
                    + "grubo powyżej stu stopni. Dolot jest tani, a lądowanie łatwe: powietrze wyhamowuje "
                    + "przylatujący statek niemal za darmo (z osłoną termiczną), a spadochrony działają "
                    + "znakomicie.\n\n"
                    + "Powrót to zupełnie inna sprawa. Eve ma najsilniejszą grawitację powierzchniową ze "
                    + "wszystkich planet, a silniki rakietowe tracą sporą część ciągu w gęstym powietrzu przy "
                    + "ziemi; wejście na orbitę z poziomu morza kosztuje około 8000 m/s, ponad dwa razy więcej "
                    + "niż z Kerbinu. Wiele statków wysłanych na Eve nigdy nie miało wracać. Start z wysoko "
                    + "położonego miejsca bardzo pomaga: najwyższy szczyt sięga około 7,5 km, gdzie "
                    + "powietrze jest wyraźnie rzadsze.\n\n"
                    + "Krajobraz łączy ciemne morza, płaskie kontynenty i łagodne fioletowe wydmy usiane "
                    + "kraterami. Powierzchnia Eve daje największy w podstawowej grze mnożnik nauki za "
                    + "lądowanie, co kusi wielu graczy do wysłania tam sondy w jedną stronę." },
                { "gilly",
                    "Gilly to jedyny księżyc Eve i najmniejsze ciało podstawowego układu: ciemna, "
                    + "bryłowata przechwycona planetoida o średnicy około 26 km. Jej grawitacja jest tak "
                    + "słaba, że skok kerbala trwa minuty, a sam plecak EVA wystarcza, by wejść na orbitę i "
                    + "wrócić.\n\n"
                    + "Maleńka strefa wpływu sprawia, że trudno trafić w Gilly jednym manewrem z niskiej "
                    + "orbity Eve, a jej orbita jest ekscentryczna i nachylona. Łatwiej zbliżyć się do Gilly "
                    + "spotkaniem orbitalnym, jak do statku.\n\n"
                    + "Lądowanie prawie nic nie kosztuje, ale wymaga delikatnej ręki: strome zbocza, "
                    + "nieregularny kształt i szybki obrót łatwo wywracają i odbijają pojazd, więc "
                    + "precyzyjny ciąg, RCS i SAS są twoimi przyjaciółmi. Gilly to świetne miejsce do "
                    + "wydobycia - nawet ciężko załadowany tankowiec wystartuje - i wygodny przystanek w "
                    + "drodze powrotnej z Eve." },
                { "kerbin",
                    "Kerbin to rodzinny świat kerbali i siedziba Centrum Kosmicznego - Ziemia tej gry. Oceany "
                    + "pokrywają około połowy planety; ląd to mozaika łąk, wyżyn, pustyń, nieużytków, gór i "
                    + "lodu polarnego. Najwyższy szczyt sięga około 6,8 km. Kerbin ma dwa księżyce: duży "
                    + "szary Mun i mały, miętowozielony Minmus.\n\n"
                    + "Wejście na niską orbitę kosztuje około 3400 m/s i jest pierwszym wielkim kamieniem "
                    + "milowym każdego programu kosmicznego; gracze lubią mówić, że z orbity jest już pół "
                    + "drogi dokądkolwiek. Powietrzem można oddychać, zawiera tlen dla silników "
                    + "odrzutowych i jest dość gęste, by lądować na spadochronach na lądzie lub wodzie i "
                    + "hamować aerodynamicznie w drodze do domu - perycentrum około 30 km zwykle "
                    + "przechwytuje powracający statek.\n\n"
                    + "Mnożniki nauki są tu najniższe w układzie, ale każdy budynek, pas startowy i "
                    + "wyrzutnia Centrum Kosmicznego liczą się jako osobne minibiomy - w trybie kariery to "
                    + "wygodne źródło pierwszych punktów nauki." },
                { "mun",
                    "Mun to większy księżyc Kerbinu i zwykle pierwszy świat, który odwiedza młody program "
                    + "kosmiczny - odpowiednik naszego Księżyca. Jest szary, pozbawiony powietrza i pokryty "
                    + "kraterami wszelkich rozmiarów, z kanionami i wyżynami powyżej 7 km. Bez atmosfery "
                    + "spadochrony są bezużyteczne: każde lądowanie odbywa się na silnikach.\n\n"
                    + "Jego orbita jest kołowa i leży dokładnie w płaszczyźnie równika Kerbinu, dzięki czemu "
                    + "łatwo do niego dotrzeć - około 860 m/s z niskiej orbity Kerbinu - a przy tym to "
                    + "wygodny punkt odniesienia dla nachylenia innych satelitów. Mun wykonuje obrót "
                    + "synchroniczny: zawsze zwraca się do Kerbinu tą samą stroną.\n\n"
                    + "Mun ma najwięcej biomów spośród ciał podstawowej gry - siedemnaście, w tym kilka "
                    + "nazwanych kraterów i basenów - więc razem z Minmusem jest głównym źródłem nauki na "
                    + "początku i w środku gry. Uważni odkrywcy donoszą też o kilku dziwnych, sztucznie "
                    + "wyglądających obiektach ukrytych na jego powierzchni." },
                { "minmus",
                    "Minmus to mały, zewnętrzny księżyc Kerbinu, bladomiętowa kula z lodu i kryształu. "
                    + "Dotarcie do niego kosztuje nieco więcej niż do Muna, bo jego orbita leży daleko i jest "
                    + "nachylona o około sześć stopni, ale grawitacja jest tak słaba, że lądowanie i ponowny "
                    + "start kosztują bardzo mało.\n\n"
                    + "Najbardziej znane są równiny flats - idealnie płaskie, zapewne dawne zamarznięte "
                    + "jeziora - jedne z najłatwiejszych miejsc do lądowania w grze. Między nimi wznoszą się "
                    + "zbocza, wyżyny i płaskowyże do około 5,7 km; na szczytach najwyższych płaskowyżów "
                    + "navball może wciąż uważać pojazd za będący „na orbicie”, więc przed przyziemieniem "
                    + "przełącz go w tryb powierzchni.\n\n"
                    + "Dziewięć biomów i nieco lepsze mnożniki niż na Munie czynią Minmusa ulubionym "
                    + "przystankiem po wczesną naukę, a niska grawitacja - idealnym miejscem na bazę "
                    + "wydobywczą i tankowania. Ostrożnie w drodze powrotnej: Minmus krąży tak wysoko, że "
                    + "nieuważny manewr może wyrzucić statek ze strefy wpływu Kerbinu." },
                { "duna",
                    "Duna to czwarta planeta i Mars tej gry: rdzawoczerwony świat z białymi czapami "
                    + "polarnymi i jednym dużym księżycem, Ike. Jej orbita leży prawie w płaszczyźnie "
                    + "Kerbinu, co czyni ją jednym z najłatwiejszych i najpopularniejszych celów "
                    + "międzyplanetarnych; okna startowe otwierają się mniej więcej co dwa lata "
                    + "kerbińskie.\n\n"
                    + "Atmosfera jest rzadka - około jednej piętnastej ciśnienia na Kerbinie przy poziomie "
                    + "morza. Wystarcza do hamowania aerodynamicznego i przechwycenia, spadochrony się "
                    + "otwierają, ale same nie wyhamują ciężkiego lądownika do bezpiecznej prędkości: "
                    + "zaplanuj końcowe zejście na silnikach, zwłaszcza na wyżyny. Niskie, ciemne równiny to "
                    + "najłagodniejsze miejsca do lądowania; góry wznoszą się na ponad 8 km.\n\n"
                    + "Duna ma czternaście biomów - kaniony, baseny, kratery i rozległe czapy lodowe - oraz "
                    + "kilka ciekawych anomalii dla odkrywców. Przy hamowaniu w atmosferze lot z niskiej "
                    + "orbity Kerbinu na orbitę Duny i z powrotem kosztuje tylko około 1700 m/s." },
                { "ike",
                    "Ike to jedyny księżyc Duny, ciemnoszara skała bez powietrza. Jak na swoją planetę jest "
                    + "niezwykle duży - około sześciu procent masy Duny - a oba ciała mają wzajemny obrót "
                    + "synchroniczny, jak Pluton i Charon: Ike wisi niemal nieruchomo na niebie Duny, a każde "
                    + "z nich zwraca się do drugiego zawsze tą samą stroną.\n\n"
                    + "Duża strefa wpływu sprawia, że spotkanie po drodze na Dunę jest dość "
                    + "prawdopodobne; można je wykorzystać do asysty grawitacyjnej lub jako tani dodatkowy "
                    + "przystanek. Z niskiej orbity Duny na niską orbitę Ike to około 435 m/s.\n\n"
                    + "Teren jest skrajnie nierówny: między najniższymi dolinami a najwyższymi szczytami jest "
                    + "ponad 12 km, wszędzie strome zbocza i prawie żadnych kraterów. Dna dolin to "
                    + "najbezpieczniejsze miejsca do lądowania. Orbita stacjonarna wokół Ike jest niemożliwa "
                    + "- leżałaby poza jego strefą wpływu - ale z orbity stacjonarnej Duny Ike wydaje się "
                    + "niemal nieruchomy." },
                { "dres",
                    "Dres to szara planeta karłowata między Duną a Joolem, Ceres tej gry. Nie ma atmosfery "
                    + "ani księżyców, ale krąży wokół niej luźny pierścień małych planetoid. Jej orbita jest "
                    + "nachylona i wyraźnie ekscentryczna, więc przeloty kosztują więcej, niż sugeruje jej "
                    + "położenie; spośród wszystkich planet ma najsłabszą grawitację.\n\n"
                    + "Powierzchnia jest skalista i zasłana gruzem jak na Munie, z plamami przypominającymi "
                    + "lód. Najbardziej charakterystyczny jest Kanion Dres, kilkukilometrowej głębokości "
                    + "rozpadlina tuż na południe od równika; najwyższe punkty sięgają około 5,7 km. "
                    + "Kraterów jest wiele, ale wszystkie małe.\n\n"
                    + "W społeczności Dres słynie jako najnudniejsze miejsce układu - albo, według starego "
                    + "żartu, jako miejsce, które w ogóle nie istnieje. W zamian oferuje świeże mnożniki "
                    + "nauki, tanie lądowanie i spokojny kąt na długotrwałą placówkę." },
                { "jool",
                    "Jool to zielony gazowy olbrzym układu - Jowisz tej gry i, po gwieździe, największe i "
                    + "najmasywniejsze ciało. Nie ma stałej powierzchni: statek, który zanurzy się głęboko, "
                    + "zostanie zgnieciony i zniszczony. Jego grawitacja sprawia, że manewry w pobliżu są "
                    + "drogie, ale ta sama grawitacja czyni go potężną procą.\n\n"
                    + "Atmosfera jest głęboka, zimna i bardzo gęsta w dolnych warstwach. Nadaje się do "
                    + "przechwycenia aerodynamicznego po przylocie - z osłoną termiczną i starannie "
                    + "wybranym perycentrum, około 155 km przy przelocie z Kerbinu - a spadochrony dobrze w "
                    + "niej działają, ale z głębin nic nie wraca.\n\n"
                    + "Ulubionym celem czyni Joola rodzina pięciu księżyców: oceaniczny Laythe, lodowy Vall, "
                    + "ogromny, pozbawiony powietrza Tylo oraz małe przechwycone planetoidy Bop i Pol. "
                    + "Przelot obok Tylo lub Laythe oszczędza mnóstwo paliwa przy wejściu do układu i "
                    + "wyjściu z niego. Panele słoneczne dają tu zaledwie kilka procent wydajności z "
                    + "Kerbinu - zabierz RTG albo dużo paneli." },
                { "laythe",
                    "Laythe to najbliższy Joolowi z jego księżyców i jedyny księżyc podstawowego układu z "
                    + "atmosferą - w dodatku z tlenem, więc silniki odrzutowe i samoloty kosmiczne działają "
                    + "tu jak na Kerbinie. Większość powierzchni zajmuje słony ocean; ląd to rozrzucone "
                    + "piaszczyste i skaliste wyspy, wśród nich pierścieniowy archipelag wyglądający jak "
                    + "blizna po potężnym uderzeniu.\n\n"
                    + "Powietrze jest rzadsze niż na Kerbinie, ale dość ciepłe, by przy równiku istniała "
                    + "ciekła woda - zapewne dzięki ogrzewaniu pływowemu od Joola. Hamowanie "
                    + "aerodynamiczne i lądowanie na spadochronach działają; powrót na orbitę kosztuje "
                    + "około 2900 m/s.\n\n"
                    + "Laythe ma obrót synchroniczny względem Joola i jest najbogatszym w naukę z jego "
                    + "księżyców. Z powietrzem, morzami i wyspami to najpopularniejsze miejsce lądowania w "
                    + "układzie Joola dla długich wypraw - i najlepsze miejsce, by polatać samolotem daleko "
                    + "od domu." },
                { "vall",
                    "Vall to drugi z dużych księżyców Joola, lodowy świat w duchu Europy. Nie ma atmosfery, "
                    + "a jego biało-niebieska powierzchnia jest zaskakująco uboga w kratery: pagórkowate "
                    + "niziny przecinają grzbiety górskie i zatarte resztki kolistych struktur - znak lodu, "
                    + "który powoli się przemieszcza i odnawia powierzchnię.\n\n"
                    + "Naprawdę płaskich miejsc prawie nie ma, a góry sięgają około 8 km, więc lądowanie "
                    + "wymaga ostrożności i dobrego przyjrzenia się terenowi. Zejście na Vall i powrót są "
                    + "wyraźnie trudniejsze niż podobna wyprawa na Muna: grawitacja jest silniejsza, a "
                    + "powietrza do hamowania brak.\n\n"
                    + "Vall ma obrót synchroniczny względem Joola. Razem z Laythe i Tylo tworzy łańcuch, "
                    + "którego okresy obiegu mają się do siebie jak 1 : 2 : 4 - jak Io, Europa i Ganimedes "
                    + "Jowisza - więc przeloty między tymi księżycami powtarzają się w regularnych "
                    + "odstępach." },
                { "tylo",
                    "Tylo to największy księżyc Joola - szeroki jak Kerbin - i największe ciało układu bez "
                    + "atmosfery. Jego grawitacja wynosi około ośmiu dziesiątych kerbińskiej, więc całe "
                    + "lądowanie odbywa się na silnikach, a powrót na orbitę kosztuje sporo ponad 2 km/s. "
                    + "Obok Eve i Moho to jedno z najtrudniejszych lądowań w podstawowej grze.\n\n"
                    + "Jego jasna, skalista powierzchnia ma mniej kraterów niż Mun, z kilkoma dużymi "
                    + "nazwanymi kraterami i szczytami powyżej 11 km. Tylo ma obrót synchroniczny względem "
                    + "Joola.\n\n"
                    + "Czego Tylo brakuje w powietrzu, nadrabia grawitacją: bliski przelot to najtańszy "
                    + "sposób, by wyhamować w układzie Joola albo go opuścić. Jego powierzchnia i orbita dają "
                    + "też jedne z najwyższych mnożników nauki w grze." },
                { "bop",
                    "Bop to mały, bryłowaty księżyc Joola, niemal na pewno przechwycona planetoida - "
                    + "brązowawa i nieregularna, bardzo podobna do Gilly. Jego orbita jest ekscentryczna i "
                    + "nachylona, a grawitacja słaba, więc jak na Minmusie lądowanie i odlot są tanie.\n\n"
                    + "Powierzchnia to niemal same góry z bardzo nielicznymi płaskimi miejscami, a Bop ma "
                    + "najwyższy szczyt podstawowego układu: około 21,8 km nad poziomem zerowym, tyle co "
                    + "Olympus Mons na Marsie. Pamiętaj o tym, wybierając „niską” orbitę - wszystko poniżej "
                    + "22 km może zahaczyć o grunt. Półkulę północną zdominował duży krater o jasnym "
                    + "brzegu.\n\n"
                    + "Dzięki niskiej grawitacji Bop to wygodna stacja tankowania w zewnętrznej części "
                    + "układu Joola." },
                { "pol",
                    "Pol to najmniejszy księżyc Joola, żółtawa przechwycona planetoida na wysokiej, "
                    + "nachylonej i ekscentrycznej orbicie. Jego powierzchnię pomarszczyły kolczaste "
                    + "grzbiety, misowate doliny i urwiska do około 4 km - kerbalscy astronomowie długo "
                    + "brali go za ziarnko pyłku na obiektywie, stąd nazwa.\n\n"
                    + "Grawitacja Pola jest druga najsłabsza w podstawowym układzie po Gilly - lądownikowi "
                    + "wystarczy samo RCS - ale maleńka strefa wpływu i nierówny teren i tak czynią go "
                    + "trudnym celem. Pol ma obrót synchroniczny względem Joola.\n\n"
                    + "Wysoka orbita i niska grawitacja czynią z Pola dobre miejsce do wydobycia rudy dla "
                    + "składu paliwa na wysokiej orbicie Joola." },
                { "eeloo",
                    "Eeloo to mała, lodowa planeta karłowata - w podstawowej grze najdalsze ciało układu, z "
                    + "orbitą jak u Plutona i powierzchnią jak u Europy. Gładki szarobiały lód przecinają "
                    + "głębokie kaniony odsłaniające brązowawą skałę; kraterów jest niewiele, a najwyższe "
                    + "punkty sięgają tylko około 3,9 km. Grawitacja jest tylko trochę silniejsza niż na "
                    + "Munie, a atmosfery brak.\n\n"
                    + "W podstawowej grze orbita Eeloo jest odległa, ekscentryczna i nachylona, a przez część "
                    + "swojego długiego roku Eeloo znajduje się bliżej gwiazdy niż Jool. Misje są długie, "
                    + "spotkania trudne, a światła jest zaledwie kilka procent tego przy Kerbinie, więc "
                    + "zwykłym źródłem energii są RTG.\n\n"
                    + "Z Outer Planets Mod Eeloo nie krąży już wokół gwiazdy: mod czyni go księżycem "
                    + "Sarnusa. To zgodne z dawnym planem twórców, którzy kiedyś chcieli uczynić Eeloo "
                    + "księżycem drugiego gazowego olbrzyma." },
                { "sarnus",
                    "Sarnus to gazowy olbrzym z pierścieniami, siódma planeta i pierwszy świat dodany przez "
                    + "Outer Planets Mod - Saturn układu. Jest nieco mniejszy od Joola, co czyni go trzecim "
                    + "co do wielkości ciałem układu; słynie z szerokich pierścieni. Podobnie jak Jool nie ma "
                    + "powierzchni: statek, który zanurzy się zbyt głęboko, ginie.\n\n"
                    + "Atmosfera jest głęboka i zimna; już około 140 km nad poziomem zerowym ciśnienie "
                    + "równa się temu przy poziomie morza na Kerbinie. Przechwycenie aerodynamiczne jest "
                    + "możliwe, ale bezlitosne - prędkość przylotu jest duża, a nagrzewanie gwałtowne, więc "
                    + "przetrwa tylko dobrze osłonięty pojazd z precyzyjnie dobranym perycentrum. "
                    + "Spadochrony w tym powietrzu działają.\n\n"
                    + "Sarnus ma pięć księżyców: maleńkiego pasterza pierścieni Hale, jajowatego Ovoka, Eeloo "
                    + "(przeniesionego tu z podstawowej orbity), dużego skalistego Slate'a i Tekto pod gęstą "
                    + "zieloną atmosferą. Odległość od Kerbinu sprawia, że każda misja jest długa i droga." },
                { "hale",
                    "Hale to najbliższy księżyc Sarnusa i jedno z najmniejszych ciał układu - księżyc o "
                    + "średnicy około 12 km. Krąży w przerwie pierścieni Sarnusa i utrzymuje ją w czystości, "
                    + "jak księżyce pasterskie Saturna, a okrąża Sarnusa szybciej, niż planeta obraca się "
                    + "wokół własnej osi.\n\n"
                    + "Jego grawitacja to znikomy ułamek kerbińskiej: chodzenie jest niepraktyczne, porusza "
                    + "się na plecaku. Maleńka strefa wpływu i duża prędkość orbitalna tuż przy Sarnusie "
                    + "utrudniają zaplanowanie spotkania - zbliż się do Hale spotkaniem orbitalnym, jak do "
                    + "statku.\n\n"
                    + "Na miejscu lądowanie i odlot są niemal darmowe, a teren, w którym urwiska i równiny "
                    + "zamieniają się rolami, gdy się obrócisz, daje niezwykłe wrażenia z eksploracji. Razem "
                    + "z Bopem przy Joolu nazwa nawiązuje do komety Hale'a-Boppa." },
                { "ovok",
                    "Ovok to drugi księżyc Sarnusa, małe jajowate ciało krążące tuż za pierścieniami. Jego "
                    + "wydłużony kształt to zapewne dzieło pływów Sarnusa, a bardzo niska gęstość wskazuje, "
                    + "że składa się niemal wyłącznie z lodu wodnego; ma najsłabszą grawitację "
                    + "powierzchniową w całym układzie. Ovok ma obrót synchroniczny względem Sarnusa.\n\n"
                    + "Przy prawie zerowej grawitacji lądowanie jest tanie, ale delikatne: podchodź powoli i "
                    + "licz się z odbiciem. Podobnie jak w Hale, trudno trafić w Ovoka przez maleńką strefę "
                    + "wpływu - spotkanie orbitalne sprawdza się lepiej niż bezpośrednie przechwycenie." },
                { "slate",
                    "Slate to największy księżyc Sarnusa: szary, skalisty świat nieco mniejszy od Kerbinu, "
                    + "bez atmosfery. Dzięki jego masie spotkanie ze Slate'em łatwo zaplanować w układzie "
                    + "Sarnusa.\n\n"
                    + "Jego powierzchnia opowiada zagadkową historię: kratery typowe dla księżyca bez "
                    + "powietrza sąsiadują z wyschniętymi korytami jezior i dolinami, które wyglądają na "
                    + "wyrzeźbione pod gęstą atmosferą, najwyraźniej utraconą przez Slate'a. Są nawet ślady "
                    + "wulkanu, być może wciąż aktywnego.\n\n"
                    + "Bez powietrza całe lądowanie odbywa się na silnikach, a powrót na orbitę jest drogi - "
                    + "sprawdź wartość startu powyżej, zanim wyślesz załogę. W zamian Slate ma bardzo wiele "
                    + "biomów dla nauki." },
                { "tekto",
                    "Tekto to najdalszy księżyc Sarnusa i Tytan układu: mały świat o słabej grawitacji pod "
                    + "gęstą, zielonkawą atmosferą, z jeziorami i morzami ciekłych węglowodorów. Wysoka, "
                    + "nachylona orbita sprawia, że podróż jest długa nawet w obrębie układu Sarnusa.\n\n"
                    + "Przy powierzchni powietrze jest gęstsze niż na Kerbinie i sięga bardzo wysoko, więc "
                    + "hamowanie aerodynamiczne i spadochrony czynią lądowanie tanim - mała sonda dotrze do "
                    + "gruntu prawie bez paliwa. Powrót jest trudniejszy, bo start musi przebić się przez "
                    + "całą tę warstwę powietrza.\n\n"
                    + "Urozmaicony teren i morza dają Tekto bardzo wiele biomów - to jeden z najbogatszych w "
                    + "naukę celów zewnętrznego układu." },
                { "urlum",
                    "Urlum to bladoniebiesko-zielony lodowy olbrzym, ósma planeta - Uran układu, dodany "
                    + "przez Outer Planets Mod. Ma słabe pierścienie i niezwykłą rodzinę księżyców: Polta i "
                    + "Priax dzielą jedną orbitę, a Wal ma własny księżyc, Tal. Jak inne olbrzymy Urlum nie "
                    + "ma powierzchni.\n\n"
                    + "Jego zimną, głęboką atmosferą można wyhamować w przechwyceniu, ale przy takich "
                    + "prędkościach nagrzewanie jest silne, a margines błędu bardzo mały. Panele słoneczne "
                    + "tak daleko są prawie bezużyteczne - ułamek procenta wydajności z Kerbinu - więc "
                    + "planuj RTG." },
                { "polta",
                    "Polta to księżyc Urluma znany z wyrazistych zawirowań szarości, brązu i turkusu. Dzieli "
                    + "orbitę z mniejszym Priaksem, który przebywa w jednym z punktów Lagrange'a Polty, więc "
                    + "oba lecą razem i nigdy się nie zderzają - takiej pary nie ma nigdzie indziej w grze.\n\n"
                    + "Polta jest lodowym, pozbawionym powietrza ciałem pełnym kraterów; jej barwy sugerują "
                    + "chemię podobną do zielonej mgiełki Tekto. Grawitacja jest umiarkowana, więc lądowanie "
                    + "i powrót są wykonalne, a wizytę łatwo połączyć z Priaksem." },
                { "priax",
                    "Priax to mały księżyc Urluma, który dzieli orbitę z Poltą, stabilnie utrzymując się w "
                    + "jednym z punktów Lagrange'a większego księżyca. Gęsto pokryta kraterami powierzchnia i "
                    + "bardzo niska gęstość wskazują na przechwyconą planetoidę - zaskakujące tak daleko od "
                    + "gwiazdy.\n\n"
                    + "Grawitacja jest słaba, a lądowanie tanie, ale teren jest nierówny: starannie wybierz "
                    + "miejsce. Ponieważ Priax i Polta lecą razem, jedna misja może odwiedzić oba." },
                { "wal",
                    "Wal to największy i najdalszy z księżyców Urluma, o grawitacji nieco silniejszej niż na "
                    + "Dunie. Mozaika ciemnej skały i złocistego materiału oraz potężny grzbiet równikowy "
                    + "nadają mu wygląd orzecha włoskiego - po angielsku walnut, stąd nazwa. Atmosfery brak, "
                    + "ląduje się na silnikach.\n\n"
                    + "Wal ma własny księżyc, Tal - jedyny księżyc księżyca w grze. Według jednej z teorii "
                    + "oba były kiedyś jednym ciałem rozbitym przez gigantyczne uderzenie, co wyjaśniałoby "
                    + "ich wspólny złocisty kolor.\n\n"
                    + "Z wieloma biomami i własnym księżycem do odwiedzenia Wal jest jednym z "
                    + "najbardziej opłacalnych przystanków w układzie Urluma." },
                { "tal",
                    "Tal to maleńki księżyc Wala - jedyny księżyc księżyca w grze, prawnuk gwiazdy. Jego "
                    + "lśniąca, złocista powierzchnia sugeruje lód z domieszką metali, a gęstość jest "
                    + "niezwykle wysoka jak na jego rozmiar.\n\n"
                    + "Grawitacja Tala jest znikoma, a strefa wpływu mała, więc zaplanuj spotkanie jako "
                    + "spotkanie orbitalne. Lądowanie i start prawie nic nie kosztują; z zaledwie dwoma "
                    + "biomami to krótki, ale zapadający w pamięć przystanek w drodze do Wala." },
                { "neidon",
                    "Neidon to ciemnoniebieski lodowy olbrzym, dziewiąta planeta - Neptun układu, z Outer "
                    + "Planets Mod. Ma dwa księżyce na dziwnych orbitach: Thatmo, który krąży wstecz po "
                    + "mocno nachylonej orbicie, i Nissee na bardzo wydłużonej. Jak inne olbrzymy Neidon nie "
                    + "ma powierzchni.\n\n"
                    + "Z tej odległości światło jest skrajnie słabe - około jednej dziesiątej procenta tego, "
                    + "co panele dostają przy Kerbinie - więc RTG są obowiązkowe. Przechwycenie w głębokiej "
                    + "atmosferze jest możliwe, ale nagrzewanie jest gwałtowne, a marginesy bardzo wąskie. "
                    + "Przeloty z Kerbinu trwają wiele lat." },
                { "thatmo",
                    "Thatmo to większy księżyc Neidona i Tryton układu: lodowy świat na wstecznej, mocno "
                    + "nachylonej orbicie, przez co trudno do niego dotrzeć, zwłaszcza z Nissee. Ma bardzo "
                    + "rzadką, mroźną atmosferę, głównie azotową - trochę hamuje spadający pojazd, ale "
                    + "spadochrony się w niej nie otworzą.\n\n"
                    + "Powierzchnia to głównie faliste lodowe równiny przecięte biegnącymi z północy na "
                    + "południe łańcuchami płytowych gór, prawie bez kraterów - znak kriowulkanizmu, który ją "
                    + "odnawia. Ląduje się na silnikach." },
                { "nissee",
                    "Nissee to mały, zewnętrzny księżyc Neidona, Nereida układu. Jego orbita jest bardzo "
                    + "ekscentryczna i nachylona, a biegnie w przeciwną stronę niż orbita Thatmo, więc podróż "
                    + "między tymi księżycami jest droga.\n\n"
                    + "W przeciwieństwie do większości lodowych światów tak daleko od gwiazdy Nissee jest "
                    + "gęsty i skalisty. Jego beżowe wyżyny i białe niziny znaczą kratery skupione wokół "
                    + "ogromnego krateru Maximus. Grawitacja jest nieco słabsza niż na Minmusie, co ułatwia "
                    + "lądowanie, ale grzbiety i doliny spowalniają jazdę łazikiem." },
                { "plock",
                    "Plock to najdalsza planeta Outer Planets Mod - Pluton układu. Mały, zimny świat bez "
                    + "powietrza, z brązowawymi równinami i szarymi łańcuchami górskimi, o zaskakująco "
                    + "niewielu kraterach, we wzajemnym obrocie synchronicznym z dużym księżycem Karen. Jak "
                    + "Pluton jest w rezonansie 3 : 2 z lodowym olbrzymem wewnątrz swojej orbity, "
                    + "Neidonem.\n\n"
                    + "Dotarcie tam wymaga ogromnego Δv i wielu lat - lot w obie strony może trwać ponad "
                    + "stulecie czasu gry. Światła jest tu zaledwie kilka setnych procenta tego przy "
                    + "Kerbinie, więc panele słoneczne są bezużyteczne, a RTG to jedyne praktyczne źródło "
                    + "energii." },
                { "karen",
                    "Karen to duży towarzysz Plocka, Charon układu. Oba ciała są zwrócone do siebie zawsze "
                    + "tą samą stroną, więc z Plocka Karen wisi nieruchomo na niebie. Ich gęstości są "
                    + "niemal jednakowe, więc oba zapewne składają się z mieszaniny lodu i lekkiej skały.\n\n"
                    + "Powierzchnia Karen to płaskie jasnoszare równiny, rdzawe zbocza i szare góry, a "
                    + "kraterów jest na niej znacznie więcej niż na Plocku - znak słabej aktywności "
                    + "geologicznej. Czerwonawe odcienie mogą pochodzić od tolin, jak na prawdziwym "
                    + "Charonie. Niska grawitacja ułatwia lądowanie, a wypad na Karen naturalnie uzupełnia "
                    + "każdą misję na Plocka." },
            };
        }
    }
}
