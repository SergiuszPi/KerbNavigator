using System.Collections.Generic;

namespace KerbNavigator.Domain.Atlas
{
    public static partial class BodyArticles
    {
        /// <summary>Статьи на итальянском - перевод с английского. Названия тел - латиницей, как в игре.</summary>
        private static Dictionary<string, string> ItalianTexts()
        {
            return new Dictionary<string, string>
            {
                { "sun",
                    "Kerbol è la stella al centro del sistema: tutti i pianeti, le lune e gli asteroidi, in "
                    + "fin dei conti, le orbitano attorno. Il gioco la chiama semplicemente Sole; il nome "
                    + "Kerbol (Kerbal + Sol) l'hanno inventato i giocatori, e poi l'hanno adottato anche gli "
                    + "sviluppatori. Racchiude quasi tutta la massa del sistema, e la sua sfera d'influenza "
                    + "non finisce mai: una nave può salire quanto vuole, ma non sfuggirle davvero.\n\n"
                    + "Atterrare è impossibile. Molto prima della superficie visibile il calore distrugge "
                    + "tutto ciò che non è protetto, e sotto la superficie non sopravvive nulla. Un passaggio "
                    + "ravvicinato è più una sfida che una missione: servono parti resistenti al calore, "
                    + "scudi e molto Δv. Una caduta diretta dall'orbita di Kerbin costa circa 8 km/s; un "
                    + "percorso bi-ellittico attraverso un apoapside lontano costa la metà, ma richiede molto "
                    + "più tempo.\n\n"
                    + "Nei voli di tutti i giorni Kerbol conta in due modi. Alimenta i pannelli solari, il "
                    + "cui rendimento cala col quadrato della distanza: vicino a Jool danno solo pochi punti "
                    + "percentuali di quanto danno vicino a Kerbin, e più lontano sono quasi inutili. E "
                    + "un'orbita alta attorno alla stella offre il più alto moltiplicatore scientifico «nello "
                    + "spazio» di tutto il sistema." },
                { "moho",
                    "Moho è il pianeta più interno, il Mercurio del sistema: un piccolo mondo marrone senza "
                    + "atmosfera né lune. La sua orbita è la più veloce del sistema, oltre che inclinata e "
                    + "allungata, così un trasferimento da Kerbin deve vincere sia la differenza di piano sia "
                    + "un'enorme velocità d'arrivo. La debole gravità di Moho aiuta poco con l'effetto "
                    + "Oberth, e frenare in orbita può costare da tre a quattro chilometri e mezzo al "
                    + "secondo, molto più dell'atterraggio. Tra i pianeti del gioco base, Moho è il più caro "
                    + "da raggiungere.\n\n"
                    + "La superficie è antica e consumata: altopiani chiari, bacini scuri e molti crateri "
                    + "erosi; le vette più alte toccano circa 6,8 km. Al polo nord c'è il Mohole, un pozzo "
                    + "profondo diversi chilometri, famoso tra i giocatori, che inghiotte interi i lander "
                    + "imprudenti.\n\n"
                    + "Moho ruota lentissimamente: giorno e notte durano settimane ciascuno. La luce è molto "
                    + "più forte che su Kerbin, il che di giorno va bene per i pannelli, ma la lunga notte va "
                    + "superata con batterie, celle a combustibile o RTG, e trivelle e motori possono aver "
                    + "bisogno di radiatori nel caldo." },
                { "eve",
                    "Eve è il secondo pianeta e il vicino più prossimo di Kerbin, una Venere viola con una "
                    + "piccola luna, Gilly. La sua atmosfera è la più densa fra tutti i corpi rocciosi del "
                    + "sistema: cinque volte la pressione di Kerbin al livello del mare, e calda, ben oltre "
                    + "cento gradi in superficie. Arrivarci costa poco e atterrare è facile: l'aria frena una "
                    + "nave in arrivo quasi gratis (con scudo termico) e i paracadute funzionano "
                    + "benissimo.\n\n"
                    + "Ripartire è un'altra storia. Eve ha la gravità superficiale più forte di tutti i "
                    + "pianeti, e i motori a razzo perdono gran parte della spinta nell'aria densa vicino al "
                    + "suolo; raggiungere l'orbita dal livello del mare costa circa 8.000 m/s, più del doppio "
                    + "che da Kerbin. Molte navi mandate su Eve non sono pensate per tornare. Partire da un "
                    + "punto elevato aiuta molto: la vetta più alta tocca circa 7,5 km, dove l'aria è "
                    + "sensibilmente più rarefatta.\n\n"
                    + "Il paesaggio mescola mari scuri, continenti piatti e dolci dune viola punteggiate di "
                    + "crateri. La superficie di Eve dà il più alto moltiplicatore scientifico per "
                    + "l'atterraggio nel gioco base, e questo spinge molti giocatori a inviarci una sonda "
                    + "senza ritorno." },
                { "gilly",
                    "Gilly è l'unica luna di Eve e il corpo più piccolo del sistema base: un asteroide "
                    + "catturato, scuro e bitorzoluto, largo circa 26 km. La sua gravità è così debole che il "
                    + "salto di un kerbal dura minuti, e basta lo zaino EVA per andare in orbita e "
                    + "tornare.\n\n"
                    + "La minuscola sfera d'influenza rende difficile centrare Gilly con una sola manovra "
                    + "dall'orbita bassa di Eve, e la sua orbita è eccentrica e inclinata. È più semplice un "
                    + "rendezvous con Gilly, come se fosse una nave.\n\n"
                    + "Atterrare non costa quasi Δv, ma serve mano leggera: pendii ripidi, forma irregolare e "
                    + "rotazione veloce fanno facilmente rimbalzare o ribaltare un veicolo, quindi spinta "
                    + "dosata, RCS e SAS sono tuoi amici. Gilly è un ottimo sito minerario -anche una "
                    + "cisterna molto carica decolla- e una comoda tappa sulla via del ritorno da Eve." },
                { "kerbin",
                    "Kerbin è il mondo natale dei kerbal e la sede del Centro Spaziale: la Terra del gioco. "
                    + "Gli oceani coprono circa metà del pianeta; le terre sono un mosaico di praterie, "
                    + "altopiani, deserti, calanchi, montagne e ghiacci polari. La vetta più alta tocca circa "
                    + "6,8 km. Kerbin ha due lune: la grande Mun grigia e il piccolo Minmus verde menta.\n\n"
                    + "Raggiungere l'orbita bassa costa circa 3.400 m/s ed è il primo grande traguardo di "
                    + "ogni programma spaziale; ai giocatori piace dire che l'orbita è a metà strada da "
                    + "qualunque posto. L'aria è respirabile, contiene ossigeno per i motori a getto ed è "
                    + "abbastanza densa per atterrare col paracadute su terra o in acqua e per "
                    + "l'aerofrenata al rientro: un periapside attorno ai 30 km di solito cattura una nave "
                    + "che torna.\n\n"
                    + "I moltiplicatori scientifici qui sono i più bassi del sistema, ma ogni edificio, la "
                    + "pista e la rampa di lancio del Centro Spaziale contano come mini-biomi a sé: una "
                    + "comoda fonte di scienza iniziale in modalità carriera." },
                { "mun",
                    "La Mun è la luna più grande di Kerbin e di solito il primo mondo che visita un giovane "
                    + "programma spaziale: l'equivalente della nostra Luna. È grigia, senz'aria e coperta di "
                    + "crateri di ogni dimensione, con canyon e altopiani oltre i 7 km. Senza atmosfera i "
                    + "paracadute non servono: ogni atterraggio si fa con i motori.\n\n"
                    + "La sua orbita è circolare e giace esattamente nel piano equatoriale di Kerbin, il che "
                    + "la rende facile da raggiungere -circa 860 m/s dall'orbita bassa di Kerbin- e un comodo "
                    + "riferimento per l'inclinazione di altri satelliti. La Mun ha rotazione sincrona: "
                    + "mostra sempre la stessa faccia a Kerbin.\n\n"
                    + "La Mun ha più biomi di qualsiasi corpo del gioco base -diciassette, tra cui diversi "
                    + "crateri e bacini con un nome-, perciò, insieme a Minmus, è la principale fonte di "
                    + "scienza nelle fasi iniziali e centrali del gioco. Gli esploratori attenti segnalano "
                    + "anche alcuni strani oggetti dall'aspetto artificiale nascosti sulla sua superficie." },
                { "minmus",
                    "Minmus è la piccola luna esterna di Kerbin, una pallida sfera color menta di ghiaccio e "
                    + "cristallo. Costa un po' più della Mun raggiungerla, perché la sua orbita è lontana e "
                    + "inclinata di circa sei gradi, ma la sua gravità è così debole che atterrare e ripartire "
                    + "costa pochissimo.\n\n"
                    + "Le sue caratteristiche più note sono i flats: pianure perfettamente piatte, "
                    + "probabilmente antichi laghi ghiacciati, tra i siti d'atterraggio più facili del gioco. "
                    + "Fra loro si alzano pendii, altopiani e mesa fino a circa 5,7 km; in cima alle mesa più "
                    + "alte la navball può ancora considerare il veicolo «in orbita», quindi passala in "
                    + "modalità superficie prima di toccare il suolo.\n\n"
                    + "Nove biomi e moltiplicatori un po' migliori della Mun fanno di Minmus una tappa "
                    + "preferita per la scienza iniziale, e la bassa gravità la rende ideale per una base "
                    + "mineraria e di rifornimento. Attenzione al ritorno: Minmus orbita così in alto che una "
                    + "manovra sbadata può scagliare una nave fuori dalla sfera d'influenza di Kerbin." },
                { "duna",
                    "Duna è il quarto pianeta e il Marte del gioco: un mondo rosso ruggine con calotte "
                    + "polari bianche e una grande luna, Ike. La sua orbita è quasi nel piano di Kerbin, il "
                    + "che ne fa una delle mete interplanetarie più facili e popolari; le finestre di "
                    + "trasferimento si aprono circa ogni due anni kerbiani.\n\n"
                    + "L'atmosfera è sottile: circa un quindicesimo della pressione di Kerbin al livello del "
                    + "mare. Basta per l'aerofrenata e l'aerocattura, e i paracadute si aprono, ma da soli "
                    + "non rallentano un lander pesante fino a una velocità sicura: prevedi una discesa "
                    + "finale a motore, soprattutto sugli altopiani. Le pianure basse e scure sono i luoghi "
                    + "più dolci per atterrare; le montagne superano gli 8 km.\n\n"
                    + "Duna ha quattordici biomi -canyon, bacini, crateri e ampie calotte di ghiaccio- e "
                    + "qualche curiosa anomalia per gli esploratori. Sfruttando l'atmosfera per frenare, "
                    + "andata e ritorno dall'orbita bassa di Kerbin all'orbita di Duna costano solo circa "
                    + "1.700 m/s." },
                { "ike",
                    "Ike è l'unica luna di Duna, una roccia grigio scuro senz'aria. È insolitamente grande "
                    + "per il suo pianeta -circa il sei per cento della massa di Duna- e i due sono in "
                    + "rotazione sincrona reciproca, come Plutone e Caronte: Ike resta quasi immobile nel "
                    + "cielo di Duna, e ciascuno mostra sempre all'altro la stessa faccia.\n\n"
                    + "La sua grande sfera d'influenza rende piuttosto probabile un incontro sulla rotta per "
                    + "Duna; si può usare per una fionda gravitazionale o come tappa extra economica. "
                    + "Dall'orbita bassa di Duna all'orbita bassa di Ike servono circa 435 m/s.\n\n"
                    + "Il terreno è estremamente accidentato: tra le valli più basse e le vette più alte ci "
                    + "sono più di 12 km, con pendii ripidi ovunque e quasi nessun cratere. Il fondo delle "
                    + "valli è il luogo più sicuro per atterrare. Un'orbita stazionaria attorno a Ike è "
                    + "impossibile -cadrebbe fuori dalla sua sfera d'influenza-, ma da un'orbita stazionaria "
                    + "di Duna Ike appare quasi immobile." },
                { "dres",
                    "Dres è un pianeta nano grigio tra Duna e Jool, la Cerere del gioco. Non ha atmosfera né "
                    + "lune, ma è circondato da un anello sparso di piccoli asteroidi. La sua orbita è "
                    + "inclinata e nettamente eccentrica, perciò i trasferimenti costano più di quanto "
                    + "suggerisca la sua posizione; fra tutti i pianeti ha la gravità più debole.\n\n"
                    + "La superficie è rocciosa e cosparsa di detriti come quella della Mun, con chiazze che "
                    + "sembrano ghiaccio. Il tratto più notevole è il Canyon di Dres, uno squarcio profondo "
                    + "diversi chilometri appena a sud dell'equatore; i punti più alti toccano circa 5,7 km. "
                    + "I crateri sono numerosi ma piccoli.\n\n"
                    + "Nella comunità Dres è famoso come il posto più noioso del sistema o, secondo una "
                    + "vecchia battuta, come un posto che non esiste affatto. In cambio offre moltiplicatori "
                    + "scientifici freschi, un atterraggio economico e un angolo tranquillo per un avamposto "
                    + "duraturo." },
                { "jool",
                    "Jool è il gigante gassoso verde del sistema: il Giove del gioco e, dopo la stella, il "
                    + "corpo più grande e massiccio. Non ha una superficie solida: una nave che vi sprofonda "
                    + "viene schiacciata e distrutta. La sua gravità rende costose le manovre nei pressi, ma "
                    + "la stessa gravità ne fa una potente fionda.\n\n"
                    + "L'atmosfera è profonda, fredda e molto densa negli strati bassi. Si può usare per "
                    + "l'aerocattura all'arrivo -con scudo termico e un periapside scelto con cura, circa "
                    + "155 km per un trasferimento da Kerbin- e i paracadute vi funzionano bene, ma dal "
                    + "profondo non torna nulla.\n\n"
                    + "Ciò che fa di Jool una meta prediletta è la sua famiglia di cinque lune: il mondo "
                    + "oceanico Laythe, la ghiacciata Vall, l'enorme Tylo senz'aria e i piccoli asteroidi "
                    + "catturati Bop e Pol. Un sorvolo di Tylo o Laythe fa risparmiare molto carburante "
                    + "entrando nel sistema o uscendone. Qui i pannelli solari danno solo pochi punti "
                    + "percentuali del loro rendimento su Kerbin: porta RTG o tanti pannelli." },
                { "laythe",
                    "Laythe è la più interna delle lune di Jool e l'unica luna del sistema base con "
                    + "un'atmosfera, che per di più contiene ossigeno: motori a getto e spazioplani qui "
                    + "funzionano come su Kerbin. Gran parte della superficie è un oceano salato; le terre "
                    + "sono isole sparse di sabbia e roccia, tra cui un arcipelago ad anello che sembra la "
                    + "cicatrice di un impatto enorme.\n\n"
                    + "L'aria è più rarefatta di quella di Kerbin, ma abbastanza calda da avere acqua liquida "
                    + "vicino all'equatore, probabilmente grazie al riscaldamento mareale di Jool. "
                    + "Aerofrenata e atterraggio col paracadute funzionano; tornare in orbita costa circa "
                    + "2.900 m/s.\n\n"
                    + "Laythe ha rotazione sincrona con Jool ed è la più ricca di scienza fra le sue lune. "
                    + "Con aria, mari e isole è il sito d'atterraggio più popolare del sistema di Jool per le "
                    + "lunghe spedizioni, e il posto migliore per pilotare un aereo lontano da casa." },
                { "vall",
                    "Vall è la seconda delle grandi lune di Jool, un mondo ghiacciato sullo stile di "
                    + "Europa. Non ha atmosfera, e la sua superficie bianco-azzurra è sorprendentemente "
                    + "povera di crateri: bassopiani collinari interrotti da creste montuose e resti consumati "
                    + "di strutture circolari, indizio di un ghiaccio che si muove lentamente e rinnova la "
                    + "superficie.\n\n"
                    + "Le zone davvero piane sono rare e le montagne arrivano a circa 8 km, quindi "
                    + "l'atterraggio richiede cura e un buon colpo d'occhio sul terreno. Scendere su Vall e "
                    + "tornare è nettamente più difficile di un viaggio simile sulla Mun: la gravità è più "
                    + "forte e non c'è aria per frenare.\n\n"
                    + "Vall ha rotazione sincrona con Jool. Con Laythe e Tylo forma una catena i cui periodi "
                    + "orbitali stanno nel rapporto 1 : 2 : 4, come Io, Europa e Ganimede attorno a Giove, "
                    + "perciò i trasferimenti fra queste lune si ripetono a intervalli regolari." },
                { "tylo",
                    "Tylo è la luna più grande di Jool -larga quanto Kerbin- e il corpo più grande del "
                    + "sistema senza atmosfera. La sua gravità è circa otto decimi di quella di Kerbin, "
                    + "quindi tutto l'atterraggio si fa a motore e risalire in orbita costa ben più di "
                    + "2 km/s. Insieme a Eve e Moho, Tylo è uno degli atterraggi più duri del gioco base.\n\n"
                    + "La sua superficie rocciosa e chiara ha meno crateri della Mun, con diversi grandi "
                    + "crateri con nome e vette oltre gli 11 km. Tylo ha rotazione sincrona con Jool.\n\n"
                    + "Ciò che a Tylo manca in aria lo compensa in gravità: un sorvolo ravvicinato è il modo "
                    + "più economico per frenare nel sistema di Jool o per uscirne. La sua superficie e la "
                    + "sua orbita offrono inoltre alcuni dei moltiplicatori scientifici più alti del gioco." },
                { "bop",
                    "Bop è una piccola luna bitorzoluta di Jool, quasi certamente un asteroide catturato: "
                    + "brunastra e irregolare, molto simile a Gilly. La sua orbita è eccentrica e inclinata "
                    + "e la gravità debole, così, come su Minmus, atterrare e ripartire costa poco.\n\n"
                    + "La superficie è quasi tutta montagne, con pochissimi punti piani, e Bop ospita la "
                    + "vetta più alta del sistema base: circa 21,8 km sopra il livello zero, alta quanto "
                    + "l'Olympus Mons su Marte. Tienilo a mente scegliendo un'orbita «bassa»: tutto ciò che "
                    + "sta sotto i 22 km può toccare il suolo. Un grande cratere dal bordo chiaro domina "
                    + "l'emisfero nord.\n\n"
                    + "Grazie alla bassa gravità, Bop è una comoda stazione di rifornimento nella parte "
                    + "esterna del sistema di Jool." },
                { "pol",
                    "Pol è la luna più piccola di Jool, un asteroide catturato giallastro su un'orbita alta, "
                    + "inclinata ed eccentrica. La sua superficie è corrugata da creste appuntite, valli a "
                    + "conca e scogliere fino a circa 4 km: gli astronomi kerbal l'hanno a lungo scambiata "
                    + "per un granello di polline sui loro telescopi, da cui il nome.\n\n"
                    + "La gravità di Pol è la seconda più debole del sistema base dopo quella di Gilly -un "
                    + "lander se la cava col solo RCS-, ma la minuscola sfera d'influenza e il terreno "
                    + "accidentato la rendono comunque un bersaglio insidioso. Pol ha rotazione sincrona con "
                    + "Jool.\n\n"
                    + "L'orbita alta e la bassa gravità fanno di Pol un buon posto per estrarre minerale per "
                    + "un deposito di carburante in orbita alta di Jool." },
                { "eeloo",
                    "Eeloo è un piccolo pianeta nano ghiacciato: nel gioco base il corpo più lontano del "
                    + "sistema, con un'orbita come quella di Plutone e una superficie come quella di Europa. "
                    + "Un ghiaccio liscio grigio-bianco è solcato da canyon profondi che lasciano vedere roccia "
                    + "brunastra; i crateri sono pochi e i punti più alti arrivano solo a circa 3,9 km. La "
                    + "gravità è appena più forte che sulla Mun, e non c'è atmosfera.\n\n"
                    + "Nel gioco base l'orbita di Eeloo è lontana, eccentrica e inclinata, e per parte del "
                    + "suo lungo anno si avvicina alla stella più di Jool. Le missioni sono lunghe, gli "
                    + "incontri difficili e la luce è solo pochi punti percentuali di quella di Kerbin, perciò "
                    + "gli RTG sono la solita fonte d'energia.\n\n"
                    + "Con Outer Planets Mod, Eeloo non orbita più attorno alla stella: la mod lo rende una "
                    + "luna di Sarnus. Ciò corrisponde a un vecchio progetto degli sviluppatori, che un tempo "
                    + "volevano fare di Eeloo la luna di un secondo gigante gassoso." },
                { "sarnus",
                    "Sarnus è un gigante gassoso con anelli, il settimo pianeta e il primo mondo aggiunto da "
                    + "Outer Planets Mod: il Saturno del sistema. È un po' più piccolo di Jool, il che lo "
                    + "rende il terzo corpo più grande del sistema, ed è famoso per i suoi ampi anelli. Come "
                    + "Jool non ha superficie: una nave che sprofonda troppo viene distrutta.\n\n"
                    + "L'atmosfera è profonda e fredda; a circa 140 km sopra il livello zero la pressione "
                    + "eguaglia già quella del livello del mare su Kerbin. L'aerocattura è possibile ma "
                    + "spietata: la velocità d'arrivo è alta e il riscaldamento feroce, così sopravvive solo "
                    + "un veicolo ben protetto con un periapside scelto con precisione. I paracadute "
                    + "funzionano in quest'aria.\n\n"
                    + "Sarnus ha cinque lune: la minuscola pastore degli anelli Hale, Ovok a forma d'uovo, "
                    + "Eeloo (spostato qui dalla sua orbita originale), la grande Slate rocciosa e Tekto sotto "
                    + "la sua densa atmosfera verde. La distanza da Kerbin rende ogni missione lunga e "
                    + "costosa." },
                { "hale",
                    "Hale è la luna più interna di Sarnus e uno dei corpi più piccoli del sistema: una "
                    + "lunetta larga circa 12 km. Orbita dentro una divisione degli anelli di Sarnus e la "
                    + "mantiene sgombra, come le lune pastore di Saturno, e compie un giro attorno a Sarnus "
                    + "più in fretta di quanto il pianeta ruoti su sé stesso.\n\n"
                    + "La sua gravità è una frazione infinitesimale di quella di Kerbin: camminare è poco "
                    + "pratico, ci si muove con lo zaino. La minuscola sfera d'influenza e l'alta velocità "
                    + "orbitale vicinissimo a Sarnus rendono difficile pianificare un incontro: fai un "
                    + "rendezvous con Hale come se fosse una nave.\n\n"
                    + "Sul posto atterrare e ripartire è quasi gratis, e il terreno, dove scogliere e "
                    + "pianure si scambiano i ruoli girandosi, regala un'esplorazione insolita. Insieme a "
                    + "Bop, la luna di Jool, il nome richiama la cometa Hale-Bopp." },
                { "ovok",
                    "Ovok è la seconda luna di Sarnus, un piccolo corpo a forma d'uovo appena fuori dagli "
                    + "anelli. La forma allungata è probabilmente opera delle maree di Sarnus, e la densità "
                    + "bassissima fa pensare a un corpo quasi interamente di ghiaccio d'acqua; ha la gravità "
                    + "superficiale più debole di tutto il sistema. Ovok ha rotazione sincrona con "
                    + "Sarnus.\n\n"
                    + "Con quasi nessuna gravità l'atterraggio è economico ma delicato: avvicinati piano e "
                    + "aspettati un rimbalzo. Come Hale, Ovok è difficile da incontrare per la minuscola "
                    + "sfera d'influenza: un rendezvous funziona meglio di un'intercettazione diretta." },
                { "slate",
                    "Slate è la luna più grande di Sarnus: un mondo roccioso grigio un po' più piccolo di "
                    + "Kerbin, senza atmosfera. Grazie alla sua massa, un incontro con Slate è facile da "
                    + "organizzare nel sistema di Sarnus.\n\n"
                    + "La sua superficie racconta una storia enigmatica: crateri tipici di una luna senz'aria "
                    + "convivono con letti di laghi prosciugati e valli che sembrano scavate sotto una densa "
                    + "atmosfera, che Slate pare aver perso. Ci sono persino segni di un vulcano forse ancora "
                    + "attivo.\n\n"
                    + "Senz'aria, tutto l'atterraggio si fa a motore e risalire in orbita costa caro: "
                    + "controlla il valore di salita qui sopra prima di inviare un equipaggio. In cambio, "
                    + "Slate ha moltissimi biomi per la scienza." },
                { "tekto",
                    "Tekto è la luna più lontana di Sarnus e il Titano del sistema: un piccolo mondo a "
                    + "bassa gravità sotto una densa atmosfera verdastra, con laghi e mari di idrocarburi "
                    + "liquidi. La sua orbita alta e inclinata rende lungo il viaggio anche all'interno del "
                    + "sistema di Sarnus.\n\n"
                    + "In superficie l'aria è più densa che su Kerbin e arriva molto in alto, così "
                    + "aerofrenata e paracadute rendono l'atterraggio economico: una piccola sonda può "
                    + "toccare il suolo quasi senza carburante. Risalire è più difficile, perché la salita "
                    + "deve attraversare tutta quell'aria.\n\n"
                    + "Terreno vario e mari danno a Tekto moltissimi biomi: è uno degli obiettivi "
                    + "scientifici più ricchi del sistema esterno." },
                { "urlum",
                    "Urlum è un gigante ghiacciato azzurro-verde pallido, l'ottavo pianeta: l'Urano del "
                    + "sistema, aggiunto da Outer Planets Mod. Ha anelli tenui e una famiglia di lune "
                    + "insolita: Polta e Priax condividono una stessa orbita, e Wal ha una luna tutta sua, "
                    + "Tal. Come gli altri giganti, Urlum non ha superficie.\n\n"
                    + "La sua atmosfera fredda e profonda permette l'aerocattura, ma a queste velocità il "
                    + "riscaldamento è forte e il margine d'errore minimo. I pannelli solari sono quasi "
                    + "inutili così lontano -una frazione di punto percentuale del loro rendimento su "
                    + "Kerbin-: conta sugli RTG." },
                { "polta",
                    "Polta è una luna di Urlum nota per i suoi vistosi vortici grigi, marroni e turchesi. "
                    + "Condivide l'orbita con la più piccola Priax, che sta in uno dei punti di Lagrange di "
                    + "Polta: viaggiano insieme senza mai scontrarsi, una coppia che non esiste altrove nel "
                    + "gioco.\n\n"
                    + "Polta è un corpo ghiacciato, senz'aria e pieno di crateri; i suoi colori suggeriscono "
                    + "una chimica simile alla foschia verde di Tekto. La gravità è moderata, quindi atterrare "
                    + "e tornare è fattibile, e la visita si combina facilmente con Priax." },
                { "priax",
                    "Priax è una piccola luna di Urlum che condivide l'orbita con Polta e si mantiene stabile "
                    + "in uno dei punti di Lagrange della luna maggiore. La superficie piena di crateri e la "
                    + "densità bassissima indicano un asteroide catturato, cosa sorprendente così lontano "
                    + "dalla stella.\n\n"
                    + "La gravità è debole e l'atterraggio economico, ma il terreno è accidentato: scegli con "
                    + "cura il punto d'atterraggio. Poiché Priax e Polta viaggiano insieme, una sola missione "
                    + "può visitarle entrambe." },
                { "wal",
                    "Wal è la più grande e la più lontana delle lune di Urlum, con una gravità un po' più "
                    + "forte di quella di Duna. Un mosaico di roccia scura e materiale dorato e una grande "
                    + "cresta equatoriale le danno l'aspetto di una noce -walnut in inglese-, da cui il nome. "
                    + "Non c'è atmosfera: si atterra a motore.\n\n"
                    + "Wal ha una luna tutta sua, Tal, l'unica luna di una luna nel gioco. Secondo una "
                    + "teoria, un tempo erano un solo corpo spezzato da un impatto gigantesco, il che "
                    + "spiegherebbe il loro comune colore dorato.\n\n"
                    + "Con molti biomi e una luna da visitare in più, Wal è una delle tappe più redditizie "
                    + "del sistema di Urlum." },
                { "tal",
                    "Tal è una minuscola luna di Wal, l'unica luna di una luna nel gioco: una pronipote "
                    + "della stella. La sua superficie dorata e lucente suggerisce ghiaccio misto a metalli, "
                    + "e la sua densità è insolitamente alta per le sue dimensioni.\n\n"
                    + "La gravità di Tal è trascurabile e la sfera d'influenza piccola, quindi pianifica "
                    + "l'incontro come un rendezvous. Atterrare e ripartire non costa quasi nulla; con soli "
                    + "due biomi è una tappa breve ma memorabile sulla via per Wal." },
                { "neidon",
                    "Neidon è un gigante ghiacciato blu intenso, il nono pianeta: il Nettuno del sistema, da "
                    + "Outer Planets Mod. Ha due lune dalle orbite strane: Thatmo, che gira all'indietro su "
                    + "un'orbita molto inclinata, e Nissee su un'orbita molto eccentrica. Come gli altri "
                    + "giganti, Neidon non ha superficie.\n\n"
                    + "A questa distanza la luce è debolissima -circa un decimo di punto percentuale di "
                    + "quella che ricevono i pannelli su Kerbin-, quindi gli RTG sono indispensabili. "
                    + "L'aerocattura nell'atmosfera profonda è possibile, ma il riscaldamento è feroce e i "
                    + "margini strettissimi. I trasferimenti da Kerbin durano molti anni." },
                { "thatmo",
                    "Thatmo è la luna maggiore di Neidon e il Tritone del sistema: un mondo ghiacciato su "
                    + "un'orbita retrograda e molto inclinata, che lo rende difficile da raggiungere, "
                    + "soprattutto da Nissee. Ha un'atmosfera sottilissima e gelida, per lo più azoto: "
                    + "rallenta un po' un veicolo in caduta, ma i paracadute non vi si aprono.\n\n"
                    + "La superficie è fatta soprattutto di pianure ghiacciate ondulate attraversate da "
                    + "catene di montagne a lastre orientate nord-sud, quasi senza crateri: segno di un "
                    + "criovulcanismo che la rinnova. Si atterra a motore." },
                { "nissee",
                    "Nissee è la piccola luna esterna di Neidon, la Nereide del sistema. La sua orbita è "
                    + "molto eccentrica e inclinata e procede in senso opposto a quella di Thatmo, perciò "
                    + "viaggiare fra le due lune è costoso.\n\n"
                    + "A differenza della maggior parte dei mondi ghiacciati così lontani, Nissee è densa e "
                    + "rocciosa. I suoi altopiani beige e i bassopiani bianchi sono segnati da crateri "
                    + "raccolti attorno all'enorme cratere Maximus. La gravità è un po' più bassa che su "
                    + "Minmus, il che facilita l'atterraggio, ma creste e valli rallentano i rover." },
                { "plock",
                    "Plock è il pianeta più lontano di Outer Planets Mod: il Plutone del sistema. Un mondo "
                    + "piccolo, freddo e senz'aria, fatto di pianure brunastre e catene montuose grigie, con "
                    + "sorprendentemente pochi crateri, in rotazione sincrona reciproca con la sua grande "
                    + "luna Karen. Come Plutone, è in risonanza 3 : 2 con il gigante ghiacciato interno alla "
                    + "sua orbita, Neidon.\n\n"
                    + "Arrivarci richiede un Δv enorme e molti anni: un viaggio di andata e ritorno può "
                    + "superare un secolo di tempo di gioco. La luce è solo pochi centesimi di punto "
                    + "percentuale di quella di Kerbin, quindi i pannelli solari sono inutili e gli RTG sono "
                    + "l'unica fonte d'energia pratica." },
                { "karen",
                    "Karen è la grande compagna di Plock, il Caronte del sistema. Le due si guardano sempre "
                    + "in faccia, così da Plock Karen resta immobile nel cielo. Le loro densità sono quasi "
                    + "uguali, quindi entrambe sono probabilmente un misto di ghiaccio e roccia leggera.\n\n"
                    + "La superficie di Karen va da pianure piatte grigio chiaro a pendii color ruggine e "
                    + "montagne grigie, ed è molto più craterizzata di Plock: segno di scarsa attività "
                    + "geologica. Le tinte rossastre potrebbero venire dalle toline, come sul vero Caronte. "
                    + "La bassa gravità rende facile l'atterraggio, e una deviazione verso Karen completa "
                    + "con naturalezza qualsiasi missione verso Plock." },
            };
        }
    }
}
