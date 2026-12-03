using System.Collections.Generic;

namespace KerbNavigator.Domain.Atlas
{
    public static partial class BodyArticles
    {
        /// <summary>Статьи на немецком - перевод с английского. Названия тел - латиницей, как в игре.</summary>
        private static Dictionary<string, string> GermanTexts()
        {
            return new Dictionary<string, string>
            {
                { "sun",
                    "Kerbol ist der Stern im Zentrum des Systems: Alle Planeten, Monde und Asteroiden "
                    + "kreisen letztlich um ihn. Das Spiel selbst nennt ihn einfach Sonne; den Namen Kerbol "
                    + "(Kerbal + Sol) haben Spieler erfunden, später übernahmen ihn auch die Entwickler. Er "
                    + "vereint fast die gesamte Masse des Systems, und seine Einflusssphäre endet nie - ein "
                    + "Schiff kann beliebig hoch steigen, ihm aber nie wirklich entkommen.\n\n"
                    + "Landen ist unmöglich. Lange vor der sichtbaren Oberfläche zerstört die Hitze alles "
                    + "Ungeschützte, und unterhalb der Oberfläche überlebt nichts. Ein naher Vorbeiflug ist "
                    + "eher eine Herausforderung als eine Mission: Er verlangt hitzefeste Teile, Schilde und "
                    + "viel Δv. Ein direkter Sturz aus Kerbins Umlaufbahn kostet etwa 8 km/s; ein "
                    + "bielliptischer Weg über eine ferne Apoapsis kostet die Hälfte, dauert aber viel "
                    + "länger.\n\n"
                    + "Im Alltag zählt Kerbol zweifach. Er speist die Solarpaneele, und deren Leistung fällt "
                    + "mit dem Quadrat der Entfernung: Bei Jool liefern sie nur noch wenige Prozent dessen, "
                    + "was sie bei Kerbin liefern, weiter draußen sind sie fast nutzlos. Und ein hoher "
                    + "Orbit um den Stern bringt den größten Wissenschaftsfaktor „im Weltraum“ im ganzen "
                    + "System." },
                { "moho",
                    "Moho ist der innerste Planet, der Merkur des Systems: eine kleine braune Welt ohne "
                    + "Atmosphäre und ohne Monde. Seine Bahn ist die schnellste im System und dazu geneigt "
                    + "und gestreckt, sodass ein Transfer von Kerbin gegen den Bahnebenenunterschied und "
                    + "eine enorme Ankunftsgeschwindigkeit kämpft. Mohos schwache Schwerkraft hilft kaum "
                    + "über den Oberth-Effekt, und das Abbremsen in den Orbit kann drei bis viereinhalb "
                    + "Kilometer pro Sekunde kosten - weit mehr als die Landung. Von den Standardplaneten ist "
                    + "Moho am teuersten zu erreichen.\n\n"
                    + "Die Oberfläche ist alt und verwittert: helle Hochländer, dunkle Tieflandbecken und "
                    + "viele abgetragene Krater; die höchsten Gipfel erreichen etwa 6,8 km. Am Nordpol liegt "
                    + "das Mohole, ein mehrere Kilometer tiefer Schacht, unter Spielern berühmt, der "
                    + "unvorsichtige Lander ganz verschluckt.\n\n"
                    + "Moho dreht sich sehr langsam, Tag und Nacht dauern dort jeweils Wochen. Das Licht ist "
                    + "um ein Vielfaches stärker als bei Kerbin, was tagsüber den Solarpaneelen nützt, doch "
                    + "die lange Nacht muss man mit Batterien, Brennstoffzellen oder RTGs überstehen, und "
                    + "Bohrer und Triebwerke brauchen in der Hitze womöglich Radiatoren." },
                { "eve",
                    "Eve ist der zweite Planet und Kerbins nächster Nachbar, ein violettes Gegenstück zur "
                    + "Venus mit einem kleinen Mond, Gilly. Ihre Atmosphäre ist die dichteste aller "
                    + "Gesteinskörper des Systems - am Boden fünfmal so viel Druck wie auf Kerbin und heiß, "
                    + "weit über hundert Grad. Hinzukommen ist billig und die Landung leicht: Die Luft bremst "
                    + "ein ankommendes Schiff fast umsonst ab (mit Hitzeschild), und Fallschirme wirken "
                    + "hervorragend.\n\n"
                    + "Der Rückweg ist eine andere Sache. Eve hat die stärkste Oberflächenschwerkraft aller "
                    + "Planeten, und Raketentriebwerke verlieren in der dichten Luft am Boden viel Schub; "
                    + "der Weg in den Orbit kostet ab Meereshöhe etwa 8.000 m/s, mehr als doppelt so viel "
                    + "wie von Kerbin. Viele Schiffe, die zu Eve fliegen, sollen nie zurückkehren. Ein Start "
                    + "aus großer Höhe hilft sehr: Der höchste Gipfel liegt bei etwa 7,5 km, wo die Luft "
                    + "spürbar dünner ist.\n\n"
                    + "Die Landschaft mischt dunkle Meere, flache Kontinente und sanfte violette Dünen voller "
                    + "Krater. Eves Oberfläche bringt den größten Wissenschaftsfaktor für Landungen im "
                    + "Standardspiel - das verleitet viele Spieler zu einer Sonde ohne Rückfahrkarte." },
                { "gilly",
                    "Gilly ist Eves einziger Mond und der kleinste Körper des Standardsystems: ein dunkler, "
                    + "klumpiger eingefangener Asteroid von etwa 26 km Durchmesser. Seine Schwerkraft ist so "
                    + "schwach, dass der Sprung eines Kerbals Minuten dauert, und der EVA-Rucksack allein "
                    + "genügt, um in den Orbit zu gelangen und zurückzukehren.\n\n"
                    + "Die winzige Einflusssphäre macht Gilly mit einem einzigen Transferbrand aus dem "
                    + "niedrigen Eve-Orbit schwer zu treffen, und seine Bahn ist exzentrisch und geneigt. "
                    + "Einfacher ist ein Rendezvous mit Gilly, als wäre es ein Schiff.\n\n"
                    + "Die Landung kostet kaum Δv, verlangt aber eine sanfte Hand: Steile Hänge, eine "
                    + "unregelmäßige Form und schnelle Rotation lassen ein Fahrzeug leicht hüpfen oder "
                    + "umkippen, also sind feine Schubregelung, RCS und SAS deine Freunde. Gilly ist ein "
                    + "hervorragender Abbauort - selbst ein schwer beladener Tanker hebt ab - und ein "
                    + "bequemer Halt auf dem Rückweg von Eve." },
                { "kerbin",
                    "Kerbin ist die Heimatwelt der Kerbals und Standort des Raumfahrtzentrums - die Erde des "
                    + "Spiels. Ozeane bedecken etwa die Hälfte des Planeten; das Land ist ein Flickenteppich "
                    + "aus Grasland, Hochland, Wüsten, Ödland, Gebirgen und Polareis. Der höchste Gipfel "
                    + "erreicht etwa 6,8 km. Kerbin hat zwei Monde: den großen grauen Mun und den kleinen, "
                    + "mintgrünen Minmus.\n\n"
                    + "Der Weg in den niedrigen Orbit kostet etwa 3.400 m/s und ist der erste große "
                    + "Meilenstein jedes Raumfahrtprogramms; Spieler sagen gern, der Orbit sei schon der "
                    + "halbe Weg überallhin. Die Luft ist atembar und enthält Sauerstoff für Strahltriebwerke, "
                    + "und sie ist dicht genug für Fallschirmlandungen an Land oder auf dem Wasser und für "
                    + "das Aerobremsen auf dem Heimweg - eine Periapsis um 30 km fängt ein heimkehrendes "
                    + "Schiff meist ein.\n\n"
                    + "Die Wissenschaftsfaktoren sind hier die niedrigsten im System, doch jedes Gebäude, die "
                    + "Startbahn und die Startrampe des Raumfahrtzentrums zählen als eigene Mini-Biome - im "
                    + "Karrieremodus eine bequeme Quelle früher Wissenschaft." },
                { "mun",
                    "Der Mun ist Kerbins größerer Mond und meist die erste Welt, die ein junges "
                    + "Raumfahrtprogramm besucht - das Gegenstück unseres Mondes. Er ist grau, luftlos und "
                    + "mit Kratern jeder Größe übersät, mit Schluchten und Hochländern über 7 km. Ohne "
                    + "Atmosphäre sind Fallschirme nutzlos: Jede Landung erfolgt mit Triebwerken.\n\n"
                    + "Seine Bahn ist kreisförmig und liegt genau in Kerbins Äquatorebene, was ihn leicht "
                    + "erreichbar macht - etwa 860 m/s aus dem niedrigen Kerbin-Orbit - und zu einem "
                    + "praktischen Bezugspunkt für die Neigung anderer Satelliten. Der Mun ist gebunden "
                    + "rotierend und zeigt Kerbin stets dieselbe Seite.\n\n"
                    + "Der Mun hat die meisten Biome aller Standardkörper - siebzehn, darunter mehrere "
                    + "benannte Krater und Becken - und ist daher zusammen mit Minmus die wichtigste "
                    + "Wissenschaftsquelle in der frühen und mittleren Spielphase. Eifrige Forscher berichten "
                    + "zudem von einigen seltsamen, künstlich wirkenden Objekten auf seiner Oberfläche." },
                { "minmus",
                    "Minmus ist Kerbins kleiner äußerer Mond, eine blass mintfarbene Kugel aus Eis und "
                    + "Kristall. Er ist etwas teurer zu erreichen als der Mun, weil seine Bahn weit draußen "
                    + "liegt und um etwa sechs Grad geneigt ist, doch seine Schwerkraft ist so schwach, dass "
                    + "Landung und Start kaum etwas kosten.\n\n"
                    + "Am bekanntesten sind die Flats - vollkommen ebene Flächen, wohl alte gefrorene Seen -, "
                    + "einige der einfachsten Landeplätze im Spiel. Zwischen ihnen erheben sich Hänge, "
                    + "Hochländer und Tafelberge bis etwa 5,7 km; auf den höchsten Tafelbergen kann der "
                    + "Navball ein Fahrzeug noch „im Orbit“ sehen, also schalte ihn vor dem Aufsetzen auf den "
                    + "Oberflächenmodus.\n\n"
                    + "Neun Biome und etwas bessere Faktoren als beim Mun machen Minmus zu einem beliebten "
                    + "frühen Wissenschaftsziel, und die geringe Schwerkraft macht ihn ideal für eine Abbau- "
                    + "und Tankbasis. Vorsicht auf dem Rückweg: Minmus kreist so hoch, dass ein unbedachter "
                    + "Brand ein Schiff aus Kerbins Einflusssphäre werfen kann." },
                { "duna",
                    "Duna ist der vierte Planet und der Mars des Spiels: eine rostrote Welt mit weißen "
                    + "Polkappen und einem großen Mond, Ike. Ihre Bahn liegt fast in Kerbins Ebene, was sie "
                    + "zu einem der einfachsten und beliebtesten interplanetaren Ziele macht; Startfenster "
                    + "öffnen sich etwa alle zwei Kerbin-Jahre.\n\n"
                    + "Die Atmosphäre ist dünn - etwa ein Fünfzehntel des Kerbiner Drucks auf Meereshöhe. "
                    + "Das reicht für Aerobremsen und Aerocapture, und Fallschirme öffnen sich, können einen "
                    + "schweren Lander allein aber nicht auf eine sichere Geschwindigkeit abbremsen: Plane "
                    + "einen angetriebenen Endanflug ein, besonders auf Hochland. Tiefe, dunkle Ebenen sind "
                    + "die sanftesten Landeplätze, die Gebirge ragen über 8 km auf.\n\n"
                    + "Duna hat vierzehn Biome - Schluchten, Becken, Krater und breite Eiskappen - und einige "
                    + "merkwürdige Anomalien für Entdecker. Nutzt man die Atmosphäre zum Bremsen, kostet ein "
                    + "Hin- und Rückflug vom niedrigen Kerbin-Orbit in den Duna-Orbit nur etwa 1.700 m/s." },
                { "ike",
                    "Ike ist Dunas einziger Mond, ein dunkelgrauer, luftloser Fels. Für seinen Planeten ist "
                    + "er ungewöhnlich groß - etwa sechs Prozent von Dunas Masse -, und beide sind "
                    + "gegenseitig gebunden wie Pluto und Charon: Ike hängt fast reglos an Dunas Himmel, und "
                    + "jeder Körper zeigt dem anderen stets dieselbe Seite.\n\n"
                    + "Seine große Einflusssphäre macht eine Begegnung auf dem Weg zu Duna recht "
                    + "wahrscheinlich; man kann sie für ein Swing-by oder als günstigen Zusatzhalt nutzen. Vom "
                    + "niedrigen Duna-Orbit in den niedrigen Ike-Orbit sind es etwa 435 m/s.\n\n"
                    + "Das Gelände ist extrem zerklüftet: Zwischen den tiefsten Tälern und den höchsten "
                    + "Gipfeln liegen über 12 km, überall steile Hänge und kaum Krater. Talböden sind die "
                    + "sichersten Landeplätze. Eine stationäre Umlaufbahn um Ike ist unmöglich - sie läge "
                    + "außerhalb der Einflusssphäre -, doch aus einem stationären Duna-Orbit wirkt Ike fast "
                    + "unbewegt." },
                { "dres",
                    "Dres ist ein grauer Zwergplanet zwischen Duna und Jool, die Ceres des Spiels. Er hat "
                    + "keine Atmosphäre und keine Monde, wird aber von einem lockeren Ring kleiner Asteroiden "
                    + "umkreist. Seine Bahn ist geneigt und merklich exzentrisch, deshalb kosten Transfers "
                    + "mehr, als seine Lage vermuten lässt; von allen Planeten hat er die schwächste "
                    + "Schwerkraft.\n\n"
                    + "Die Oberfläche ist felsig und schuttbedeckt wie beim Mun, mit Flecken, die wie Eis "
                    + "aussehen. Das auffälligste Merkmal ist der Dres-Canyon, eine mehrere Kilometer tiefe "
                    + "Furche knapp südlich des Äquators; die höchsten Punkte erreichen etwa 5,7 km. Krater "
                    + "gibt es viele, aber nur kleine.\n\n"
                    + "In der Community gilt Dres als der langweiligste Ort des Systems - oder, nach einem "
                    + "alten Scherz, als Ort, den es gar nicht gibt. Dafür bietet er frische "
                    + "Wissenschaftsfaktoren, eine günstige Landung und einen ruhigen Platz für einen "
                    + "dauerhaften Außenposten." },
                { "jool",
                    "Jool ist der grüne Gasriese des Systems - der Jupiter des Spiels und nach dem Stern der "
                    + "größte und massereichste Körper. Eine feste Oberfläche hat er nicht: Ein Schiff, das "
                    + "tief in ihn sinkt, wird zerdrückt und zerstört. Seine Schwerkraft macht Manöver in "
                    + "seiner Nähe teuer, doch dieselbe Schwerkraft macht ihn zu einer kräftigen "
                    + "Gravitationsschleuder.\n\n"
                    + "Die Atmosphäre ist tief, kalt und weiter unten sehr dicht. Sie eignet sich für "
                    + "Aerocapture bei der Ankunft - mit Hitzeschild und sorgfältig gewählter Periapsis, um "
                    + "155 km bei einem Transfer von Kerbin -, und Fallschirme wirken gut darin, doch aus der "
                    + "Tiefe kommt nichts zurück.\n\n"
                    + "Zum Lieblingsziel macht Jool seine Familie aus fünf Monden: die Ozeanwelt Laythe, das "
                    + "eisige Vall, das riesige luftlose Tylo und die kleinen eingefangenen Asteroiden Bop "
                    + "und Pol. Ein Vorbeiflug an Tylo oder Laythe spart viel Treibstoff beim Ein- und "
                    + "Ausflug. Solarpaneele liefern hier nur wenige Prozent ihrer Kerbin-Leistung - nimm "
                    + "RTGs oder viele Paneele mit." },
                { "laythe",
                    "Laythe ist der innerste der Monde Jools und der einzige Mond des Standardsystems mit "
                    + "Atmosphäre - und diese enthält Sauerstoff, sodass Strahltriebwerke und Raumflugzeuge "
                    + "hier wie auf Kerbin funktionieren. Der größte Teil der Oberfläche ist ein salziger "
                    + "Ozean; Land gibt es nur als verstreute Sand- und Felsinseln, darunter ein ringförmiger "
                    + "Archipel, der wie die Narbe eines gewaltigen Einschlags aussieht.\n\n"
                    + "Die Luft ist dünner als auf Kerbin, aber warm genug für flüssiges Wasser am Äquator, "
                    + "vermutlich dank Gezeitenheizung durch Jool. Aerobremsen und Fallschirmlandungen "
                    + "funktionieren; zurück in den Orbit kostet es etwa 2.900 m/s.\n\n"
                    + "Laythe ist gebunden rotierend und der wissenschaftlich ergiebigste der Monde Jools. "
                    + "Mit Luft, Meeren und Inseln ist er der beliebteste Landeplatz im Jool-System für lange "
                    + "Expeditionen - und der beste Ort, um fern der Heimat ein Flugzeug zu fliegen." },
                { "vall",
                    "Vall ist der zweite der großen Monde Jools, eine Eiswelt im Stil von Europa. Er hat "
                    + "keine Atmosphäre, und seine blauweiße Oberfläche ist erstaunlich kraterarm: Hügeliges "
                    + "Tiefland wird von Gebirgskämmen und abgetragenen Resten kreisförmiger Strukturen "
                    + "durchbrochen - ein Hinweis auf Eis, das sich langsam bewegt und die Oberfläche "
                    + "erneuert.\n\n"
                    + "Wirklich ebene Flächen gibt es kaum, und die Berge erreichen etwa 8 km, also verlangt "
                    + "die Landung Sorgfalt und einen guten Blick aufs Gelände. Ein Ausflug hinab zu Vall und "
                    + "zurück ist deutlich schwerer als ein ähnlicher auf dem Mun: Die Schwerkraft ist "
                    + "stärker, und es gibt keine Luft zum Bremsen.\n\n"
                    + "Vall ist gebunden rotierend. Mit Laythe und Tylo bildet er eine Kette, deren "
                    + "Umlaufzeiten sich wie 1 : 2 : 4 verhalten - wie bei Jupiters Io, Europa und "
                    + "Ganymed -, daher wiederholen sich Transfers zwischen diesen Monden in regelmäßigen "
                    + "Abständen." },
                { "tylo",
                    "Tylo ist der größte Mond Jools - so breit wie Kerbin - und der größte Körper des "
                    + "Systems ohne Atmosphäre. Seine Schwerkraft beträgt etwa acht Zehntel der Kerbins, "
                    + "daher erfolgt die ganze Landung mit Triebwerken, und der Rückweg in den Orbit kostet "
                    + "deutlich über 2 km/s. Neben Eve und Moho ist Tylo eine der schwersten Landungen im "
                    + "Standardspiel.\n\n"
                    + "Seine helle, felsige Oberfläche hat weniger Krater als der Mun, mit mehreren großen "
                    + "benannten Kratern und Gipfeln über 11 km. Tylo ist gebunden rotierend.\n\n"
                    + "Was Tylo an Luft fehlt, macht er mit Schwerkraft wett: Ein naher Vorbeiflug ist der "
                    + "günstigste Weg, ins Jool-System einzubremsen oder es zu verlassen. Seine Oberfläche "
                    + "und sein Orbit bringen zudem einige der höchsten Wissenschaftsfaktoren im Spiel." },
                { "bop",
                    "Bop ist ein kleiner, klumpiger Mond Jools, fast sicher ein eingefangener Asteroid - "
                    + "bräunlich und unregelmäßig, Gilly sehr ähnlich. Seine Bahn ist exzentrisch und "
                    + "geneigt, seine Schwerkraft schwach, sodass Landen und Abheben wie auf Minmus günstig "
                    + "sind.\n\n"
                    + "Die Oberfläche besteht fast nur aus Bergen mit sehr wenigen ebenen Stellen, und Bop "
                    + "trägt den höchsten Gipfel des Standardsystems: etwa 21,8 km über Nullniveau, so hoch "
                    + "wie der Olympus Mons auf dem Mars. Denk daran, wenn du einen „niedrigen“ Orbit wählst "
                    + "- alles unter 22 km kann den Boden treffen. Ein großer Krater mit hellem Rand prägt "
                    + "die Nordhalbkugel.\n\n"
                    + "Dank der geringen Schwerkraft ist Bop ein bequemer Tankstopp im äußeren Jool-System." },
                { "pol",
                    "Pol ist der kleinste Mond Jools, ein gelblicher eingefangener Asteroid auf einer hohen, "
                    + "geneigten und exzentrischen Bahn. Seine Oberfläche ist von stacheligen Graten, "
                    + "schüsselförmigen Tälern und bis zu etwa 4 km hohen Klippen zerfurcht - die "
                    + "Kerbal-Astronomen hielten ihn lange für ein Pollenkorn auf ihren Teleskopen, daher "
                    + "der Name.\n\n"
                    + "Pols Schwerkraft ist nach Gilly die zweitschwächste im Standardsystem - ein Lander "
                    + "kommt allein mit RCS aus -, doch die winzige Einflusssphäre und das raue Gelände "
                    + "machen ihn dennoch zu einem kniffligen Ziel. Pol ist gebunden rotierend.\n\n"
                    + "Hoher Orbit und geringe Schwerkraft machen Pol zu einem guten Ort, um Erz für ein "
                    + "Treibstoffdepot im hohen Jool-Orbit abzubauen." },
                { "eeloo",
                    "Eeloo ist ein kleiner, eisiger Zwergplanet - im Standardspiel der fernste Körper des "
                    + "Systems, mit einer Bahn wie Pluto und einer Oberfläche wie Europa. Glattes "
                    + "grauweißes Eis wird von tiefen Schluchten durchzogen, die bräunliches Gestein "
                    + "freilegen; Krater sind selten, und die höchsten Punkte erreichen nur etwa 3,9 km. Die "
                    + "Schwerkraft ist nur wenig stärker als auf dem Mun, eine Atmosphäre gibt es nicht.\n\n"
                    + "Im Standardspiel ist Eeloos Bahn fern, exzentrisch und geneigt, und einen Teil seines "
                    + "langen Jahres kommt er dem Stern näher als Jool. Missionen dauern lange, Begegnungen "
                    + "sind knifflig, und das Sonnenlicht beträgt nur wenige Prozent des Kerbiner, daher "
                    + "sind RTGs die übliche Energiequelle.\n\n"
                    + "Mit dem Outer Planets Mod umkreist Eeloo nicht mehr den Stern: Der Mod macht ihn zu "
                    + "einem Mond von Sarnus. Das entspricht einem alten Plan der Entwickler, die Eeloo einst "
                    + "als Mond eines zweiten Gasriesen vorgesehen hatten." },
                { "sarnus",
                    "Sarnus ist ein beringter Gasriese, der siebte Planet und die erste Welt des Outer "
                    + "Planets Mod - der Saturn des Systems. Er ist etwas kleiner als Jool und damit der "
                    + "drittgrößte Körper des Systems; berühmt ist er für seine breiten Ringe. Wie Jool hat "
                    + "er keine Oberfläche: Ein Schiff, das zu tief sinkt, wird zerstört.\n\n"
                    + "Die Atmosphäre ist tief und kalt; etwa 140 km über Nullniveau entspricht der Druck "
                    + "bereits dem auf Kerbins Meereshöhe. Aerocapture ist möglich, aber gnadenlos - die "
                    + "Ankunftsgeschwindigkeit ist hoch und die Erhitzung heftig, nur ein gut geschütztes "
                    + "Fahrzeug mit genau gewählter Periapsis übersteht sie. Fallschirme funktionieren in "
                    + "dieser Luft.\n\n"
                    + "Sarnus hat fünf Monde: den winzigen Ringhirten Hale, das eiförmige Ovok, Eeloo (aus "
                    + "seinem Standardorbit hierher verlegt), das große felsige Slate und Tekto unter seiner "
                    + "dichten grünen Atmosphäre. Die Entfernung zu Kerbin macht jede Mission lang und "
                    + "teuer." },
                { "hale",
                    "Hale ist der innerste Mond von Sarnus und einer der kleinsten Körper des Systems - ein "
                    + "Mondchen von etwa 12 km Durchmesser. Er kreist in einer Lücke der Sarnus-Ringe und "
                    + "hält sie frei, wie die Hirtenmonde des Saturn, und umrundet Sarnus schneller, als sich "
                    + "der Planet selbst dreht.\n\n"
                    + "Seine Schwerkraft ist ein winziger Bruchteil der Kerbins: Gehen ist unpraktisch, man "
                    + "bewegt sich mit dem Rucksack. Die winzige Einflusssphäre und die hohe "
                    + "Bahngeschwindigkeit dicht an Sarnus machen eine Begegnung schwer planbar - triff Hale "
                    + "per Rendezvous, als wäre er ein Schiff.\n\n"
                    + "Vor Ort sind Landen und Abheben fast umsonst, und das Gelände, in dem Klippen und "
                    + "Ebenen beim Drehen die Rollen tauschen, sorgt für ungewöhnliche Erkundungen. Zusammen "
                    + "mit Jools Bop verweist der Name auf den Kometen Hale-Bopp." },
                { "ovok",
                    "Ovok ist der zweite Mond von Sarnus, ein kleiner eiförmiger Körper knapp außerhalb der "
                    + "Ringe. Seine gestreckte Form verdankt er wohl den Gezeiten von Sarnus, und seine sehr "
                    + "geringe Dichte deutet auf fast reines Wassereis hin; er hat die schwächste "
                    + "Oberflächenschwerkraft aller Körper im System. Ovok ist gebunden rotierend.\n\n"
                    + "Bei fast fehlender Schwerkraft ist die Landung billig, aber heikel: Nähere dich "
                    + "langsam und rechne mit Abprallen. Wie Hale ist Ovok wegen seiner winzigen "
                    + "Einflusssphäre schwer zu treffen - ein Rendezvous funktioniert besser als ein direkter "
                    + "Abfangkurs." },
                { "slate",
                    "Slate ist der größte Mond von Sarnus: eine graue Felswelt, etwas kleiner als Kerbin, "
                    + "ohne Atmosphäre. Dank seiner Masse ist eine Begegnung mit Slate im Sarnus-System "
                    + "leicht herbeizuführen.\n\n"
                    + "Seine Oberfläche erzählt eine rätselhafte Geschichte: Krater wie auf einem luftlosen "
                    + "Mond liegen neben ausgetrockneten Seebetten und Tälern, die wie unter einer dichten "
                    + "Atmosphäre geformt aussehen, die Slate offenbar verloren hat. Es gibt sogar Anzeichen "
                    + "eines womöglich noch aktiven Vulkans.\n\n"
                    + "Ohne Luft erfolgt die ganze Landung mit Triebwerken, und der Rückweg in den Orbit ist "
                    + "teuer - prüfe den Aufstiegswert oben, bevor du eine Crew schickst. Dafür hat Slate "
                    + "sehr viele Biome für die Wissenschaft." },
                { "tekto",
                    "Tekto ist der äußerste Mond von Sarnus und der Titan des Systems: eine kleine Welt mit "
                    + "geringer Schwerkraft unter einer dichten grünlichen Atmosphäre, mit Seen und Meeren "
                    + "aus flüssigen Kohlenwasserstoffen. Seine hohe, geneigte Bahn macht ihn selbst "
                    + "innerhalb des Sarnus-Systems zu einer langen Reise.\n\n"
                    + "Die Luft am Boden ist dichter als auf Kerbin und reicht sehr hoch, sodass Aerobremsen "
                    + "und Fallschirme die Landung billig machen - eine kleine Sonde erreicht den Boden fast "
                    + "ohne Treibstoff. Der Rückweg ist schwerer, denn der Aufstieg muss sich durch all diese "
                    + "Luft kämpfen.\n\n"
                    + "Abwechslungsreiches Gelände und Meere geben Tekto sehr viele Biome - eines der "
                    + "ergiebigsten Wissenschaftsziele im äußeren System." },
                { "urlum",
                    "Urlum ist ein blass blaugrüner Eisriese, der achte Planet - der Uranus des Systems aus "
                    + "dem Outer Planets Mod. Er hat schwache Ringe und eine ungewöhnliche Mondfamilie: Polta "
                    + "und Priax teilen sich eine Bahn, und Wal hat einen eigenen Mond, Tal. Wie die anderen "
                    + "Riesen hat Urlum keine Oberfläche.\n\n"
                    + "Seine kalte, tiefe Atmosphäre eignet sich für Aerocapture, doch bei diesen "
                    + "Geschwindigkeiten ist die Erhitzung stark und die Fehlertoleranz sehr gering. "
                    + "Solarpaneele sind so weit draußen fast nutzlos - ein Bruchteil eines Prozents ihrer "
                    + "Kerbin-Leistung -, plane mit RTGs." },
                { "polta",
                    "Polta ist ein Mond von Urlum, bekannt für seine auffälligen Wirbel in Grau, Braun und "
                    + "Türkis. Er teilt seine Bahn mit dem kleineren Priax, der in einem von Poltas "
                    + "Lagrange-Punkten sitzt, sodass beide gemeinsam reisen und nie zusammenstoßen - ein "
                    + "Paar, das es sonst nirgends im Spiel gibt.\n\n"
                    + "Polta ist ein luftloser, eisiger, stark verkraterter Körper; seine Färbung deutet auf "
                    + "eine Chemie hin, die dem grünen Dunst von Tekto ähnelt. Die Schwerkraft ist mäßig, "
                    + "Landung und Rückkehr sind gut machbar, und ein Besuch lässt sich leicht mit Priax "
                    + "verbinden." },
                { "priax",
                    "Priax ist ein kleiner Mond von Urlum, der sich die Bahn mit Polta teilt und eine "
                    + "stabile Position in einem Lagrange-Punkt des größeren Mondes hält. Seine stark "
                    + "verkraterte Oberfläche und sehr geringe Dichte deuten auf einen eingefangenen "
                    + "Asteroiden - überraschend so weit vom Stern.\n\n"
                    + "Die Schwerkraft ist schwach, die Landung also billig, doch das Gelände ist rau: Wähle "
                    + "den Landeplatz sorgfältig. Da Priax und Polta gemeinsam reisen, kann eine Mission "
                    + "beide besuchen." },
                { "wal",
                    "Wal ist der größte und fernste der Monde Urlums, mit etwas stärkerer Schwerkraft als "
                    + "Duna. Ein Flickenteppich aus dunklem Gestein und goldfarbenem Material und ein "
                    + "mächtiger Äquatorkamm geben ihm das Aussehen einer Walnuss - daher der Name. Eine "
                    + "Atmosphäre gibt es nicht, gelandet wird mit Triebwerken.\n\n"
                    + "Wal hat einen eigenen Mond, Tal - den einzigen Mond eines Mondes im Spiel. Einer "
                    + "Theorie zufolge waren beide einst ein Körper, gespalten durch einen gewaltigen "
                    + "Einschlag, was ihre gemeinsame goldene Färbung erklären würde.\n\n"
                    + "Mit vielen Biomen und einem eigenen Mond ist Wal einer der lohnendsten Halte im "
                    + "Urlum-System." },
                { "tal",
                    "Tal ist ein winziger Mond von Wal - der einzige Mond eines Mondes im Spiel, ein "
                    + "Urenkel des Sterns. Seine glänzende goldene Oberfläche deutet auf Eis mit "
                    + "Metallbeimengungen hin, und seine Dichte ist für seine Größe ungewöhnlich hoch.\n\n"
                    + "Tals Schwerkraft ist vernachlässigbar und seine Einflusssphäre klein, plane die "
                    + "Begegnung also als Rendezvous. Landen und Abheben kosten fast nichts; mit nur zwei "
                    + "Biomen ist Tal ein kurzer, aber einprägsamer Halt auf dem Weg zu Wal." },
                { "neidon",
                    "Neidon ist ein tiefblauer Eisriese, der neunte Planet - der Neptun des Systems aus dem "
                    + "Outer Planets Mod. Er hat zwei Monde auf seltsamen Bahnen: Thatmo, der rückläufig auf "
                    + "einer steil geneigten Bahn kreist, und Nissee auf einer stark exzentrischen. Wie die "
                    + "anderen Riesen hat Neidon keine Oberfläche.\n\n"
                    + "In dieser Entfernung ist das Sonnenlicht extrem schwach - etwa ein Zehntel Prozent "
                    + "dessen, was Paneele bei Kerbin bekommen -, RTGs sind also Pflicht. Aerocapture in der "
                    + "tiefen Atmosphäre ist möglich, doch die Erhitzung ist heftig und der Spielraum sehr "
                    + "klein. Transfers von Kerbin dauern viele Jahre." },
                { "thatmo",
                    "Thatmo ist der größere Mond Neidons und der Triton des Systems: eine Eiswelt auf einer "
                    + "rückläufigen, steil geneigten Bahn, die ihn schwer erreichbar macht, besonders von "
                    + "Nissee aus. Er hat eine sehr dünne, eisige Atmosphäre, überwiegend Stickstoff - sie "
                    + "bremst ein fallendes Fahrzeug ein wenig, doch Fallschirme öffnen sich darin nicht.\n\n"
                    + "Die Oberfläche besteht überwiegend aus welligen Eisebenen, die von Nord-Süd-Ketten "
                    + "plattenartiger Berge durchzogen sind, mit kaum Kratern - ein Zeichen für "
                    + "Kryovulkanismus, der sie immer wieder erneuert. Gelandet wird mit Triebwerken." },
                { "nissee",
                    "Nissee ist der kleine äußere Mond Neidons, die Nereide des Systems. Seine Bahn ist "
                    + "stark exzentrisch und geneigt und läuft der von Thatmo entgegen, daher ist die Reise "
                    + "zwischen den beiden Monden teuer.\n\n"
                    + "Anders als die meisten Eiswelten so weit draußen ist Nissee dicht und felsig. Seine "
                    + "beigen Hochländer und weißen Tiefländer sind von Kratern rund um den riesigen "
                    + "Maximus-Krater gezeichnet. Die Schwerkraft ist etwas geringer als auf Minmus, was die "
                    + "Landung leicht macht, doch Grate und Täler verlangsamen jede Rover-Fahrt." },
                { "plock",
                    "Plock ist der äußerste Planet des Outer Planets Mod - der Pluto des Systems. Eine "
                    + "kleine, kalte, luftlose Welt aus bräunlichen Ebenen und grauen Gebirgszügen mit "
                    + "überraschend wenigen Kratern, gegenseitig gebunden mit ihrem großen Mond Karen. Wie "
                    + "Pluto steht Plock in einer 3 : 2-Resonanz mit dem Eisriesen innerhalb seiner Bahn, "
                    + "Neidon.\n\n"
                    + "Der Weg dorthin kostet enorm viel Δv und viele Jahre - Hin- und Rückflüge können mehr "
                    + "als ein Jahrhundert Spielzeit dauern. Das Sonnenlicht beträgt nur wenige Hundertstel "
                    + "Prozent des Kerbiner, Solarpaneele sind nutzlos, und RTGs sind die einzige praktische "
                    + "Energiequelle." },
                { "karen",
                    "Karen ist Plocks großer Begleiter, der Charon des Systems. Beide sind einander "
                    + "zugewandt gebunden, daher hängt Karen von Plock aus reglos am Himmel. Ihre Dichten "
                    + "sind fast gleich, beide bestehen wohl aus einer Mischung aus Eis und leichtem "
                    + "Gestein.\n\n"
                    + "Karens Oberfläche reicht von flachen hellgrauen Ebenen bis zu rostfarbenen Hängen und "
                    + "grauen Bergen, und sie ist weit stärker verkratert als Plock - ein Zeichen geringer "
                    + "geologischer Aktivität. Die rötlichen Töne stammen womöglich von Tholinen, wie auf dem "
                    + "echten Charon. Die geringe Schwerkraft macht die Landung leicht, und ein Abstecher zu "
                    + "Karen ergänzt jede Plock-Mission ganz natürlich." },
            };
        }
    }
}
