using System.Collections.Generic;

namespace KerbNavigator.Domain.Atlas
{
    public static partial class BodyArticles
    {
        /// <summary>Статьи на французском - перевод с английского. Названия тел - латиницей, как в игре.</summary>
        private static Dictionary<string, string> FrenchTexts()
        {
            return new Dictionary<string, string>
            {
                { "sun",
                    "Kerbol est l'étoile au centre du système : toutes les planètes, lunes et astéroïdes "
                    + "tournent finalement autour d'elle. Le jeu l'appelle simplement le Soleil ; le nom "
                    + "Kerbol (Kerbal + Sol) a été inventé par les joueurs, puis adopté par les développeurs. "
                    + "Elle concentre presque toute la masse du système, et sa sphère d'influence n'a pas de "
                    + "fin : un vaisseau peut monter aussi haut qu'il veut, sans jamais vraiment "
                    + "s'échapper.\n\n"
                    + "Impossible de s'y poser. Bien avant la surface visible, la chaleur détruit tout ce qui "
                    + "n'est pas protégé, et sous la surface rien ne survit. Un passage rapproché est un défi "
                    + "plus qu'une mission : il faut des pièces résistantes à la chaleur, des boucliers et "
                    + "beaucoup de Δv. Une chute directe depuis l'orbite de Kerbin coûte environ 8 km/s ; un "
                    + "trajet bi-elliptique par une apoapside lointaine coûte deux fois moins, mais prend "
                    + "bien plus de temps.\n\n"
                    + "Au quotidien, Kerbol compte de deux façons. Il alimente les panneaux solaires, dont le "
                    + "rendement diminue avec le carré de la distance : près de Jool, ils ne donnent que "
                    + "quelques pour cent de leur rendement près de Kerbin, et plus loin ils sont presque "
                    + "inutiles. Et une orbite haute autour de l'étoile offre le plus grand multiplicateur "
                    + "scientifique « dans l'espace » du système." },
                { "moho",
                    "Moho est la planète la plus proche de l'étoile, le Mercure du système : un petit monde "
                    + "brun sans atmosphère ni lune. Son orbite est la plus rapide du système, inclinée et "
                    + "allongée de surcroît : un transfert depuis Kerbin lutte à la fois contre l'écart de "
                    + "plan et contre une énorme vitesse d'arrivée. La faible gravité de Moho aide peu par "
                    + "l'effet Oberth, et freiner en orbite peut coûter de trois à quatre kilomètres et demi "
                    + "par seconde - bien plus que l'atterrissage. Parmi les planètes de base, Moho est la "
                    + "plus chère à atteindre.\n\n"
                    + "La surface est vieille et usée : hauts plateaux clairs, bassins sombres et nombreux "
                    + "cratères érodés ; les plus hauts sommets atteignent environ 6,8 km.\n\n"
                    + "Moho tourne très lentement : le jour et la nuit y durent chacun des semaines. La "
                    + "lumière est bien plus forte que près de Kerbin, ce qui profite aux panneaux le jour, "
                    + "mais la longue nuit se passe sur batteries, piles à combustible ou RTG, et les foreuses "
                    + "et moteurs peuvent avoir besoin de radiateurs dans la chaleur." },
                { "eve",
                    "Eve est la deuxième planète et la plus proche voisine de Kerbin, une Vénus violette "
                    + "dotée d'une petite lune, Gilly. Son atmosphère est la plus dense de tous les corps "
                    + "rocheux du système - cinq fois la pression de Kerbin au niveau de la mer, et chaude, "
                    + "bien au-delà de cent degrés en surface. Y aller est bon marché et s'y poser facile : "
                    + "l'air freine un vaisseau qui arrive presque gratuitement (avec un bouclier "
                    + "thermique), et les parachutes y font merveille.\n\n"
                    + "Repartir est une autre affaire. Eve a la plus forte gravité de surface de toutes les "
                    + "planètes, et les moteurs-fusées perdent une bonne part de leur poussée dans l'air "
                    + "épais près du sol ; atteindre l'orbite depuis le niveau de la mer demande environ "
                    + "8 000 m/s, plus du double de Kerbin. Beaucoup de vaisseaux envoyés sur Eve ne sont "
                    + "pas faits pour repartir. Décoller d'un point élevé aide beaucoup : le plus haut "
                    + "sommet atteint environ 7,5 km, là où l'air est nettement plus léger.\n\n"
                    + "Le paysage mêle mers sombres, continents plats et dunes violettes ondulées, criblées "
                    + "de cratères. La surface d'Eve donne le plus grand multiplicateur scientifique au sol "
                    + "du jeu de base, ce qui pousse beaucoup de joueurs à y envoyer une sonde sans retour." },
                { "gilly",
                    "Gilly est l'unique lune d'Eve et le plus petit corps du système de base : un astéroïde "
                    + "capturé, sombre et bosselé, d'environ 26 km de large. Sa gravité est si faible qu'un "
                    + "saut de kerbal dure des minutes, et le seul sac à dos EVA suffit pour atteindre "
                    + "l'orbite et revenir.\n\n"
                    + "Sa minuscule sphère d'influence rend Gilly difficile à atteindre en une seule "
                    + "manœuvre depuis l'orbite basse d'Eve, et son orbite est excentrique et inclinée. Il "
                    + "est plus simple de faire un rendez-vous avec Gilly comme avec un vaisseau.\n\n"
                    + "L'atterrissage ne coûte presque rien en Δv, mais demande de la douceur : pentes "
                    + "raides, forme irrégulière et rotation rapide font facilement rebondir ou basculer "
                    + "un engin, alors poussée fine, RCS et SAS sont vos amis. Gilly est un excellent site "
                    + "minier - même un ravitailleur lourdement chargé décolle - et une escale pratique sur "
                    + "le retour depuis Eve." },
                { "kerbin",
                    "Kerbin est le monde natal des kerbals et le site du Centre spatial - la Terre du jeu. "
                    + "Les océans couvrent environ la moitié de la planète ; les terres sont un patchwork de "
                    + "prairies, hauts plateaux, déserts, badlands, montagnes et glaces polaires. Le plus "
                    + "haut sommet atteint environ 6,8 km. Kerbin a deux lunes : la grande Mun grise et le "
                    + "petit Minmus vert menthe.\n\n"
                    + "Atteindre l'orbite basse coûte environ 3 400 m/s et constitue la première grande "
                    + "étape de tout programme spatial ; les joueurs aiment dire qu'une fois en orbite, on "
                    + "est à mi-chemin de n'importe où. L'air est respirable, contient de l'oxygène pour les "
                    + "réacteurs et suffit pour atterrir en parachute sur terre ou sur l'eau et pour "
                    + "l'aérofreinage au retour - une périapside vers 30 km capture en général un vaisseau "
                    + "qui rentre.\n\n"
                    + "Les multiplicateurs scientifiques sont ici les plus bas du système, mais chaque "
                    + "bâtiment, la piste et le pas de tir du Centre spatial comptent comme des mini-biomes "
                    + "distincts - une source pratique de science au début d'une carrière." },
                { "mun",
                    "La Mun est la plus grande lune de Kerbin et souvent le premier monde que visite un "
                    + "jeune programme spatial - l'équivalent de notre Lune. Grise, sans air, couverte de "
                    + "cratères de toutes tailles, avec des canyons et des hauts plateaux dépassant 7 km. "
                    + "Sans atmosphère, les parachutes ne servent à rien : chaque atterrissage se fait au "
                    + "moteur.\n\n"
                    + "Son orbite est circulaire et exactement dans le plan équatorial de Kerbin, ce qui la "
                    + "rend facile à atteindre - environ 860 m/s depuis l'orbite basse de Kerbin - et en "
                    + "fait un repère pratique pour l'inclinaison d'autres satellites. La Mun est en "
                    + "rotation synchrone : elle montre toujours la même face à Kerbin.\n\n"
                    + "La Mun a le plus de biomes de tous les corps de base - dix-sept, dont plusieurs cratères "
                    + "et bassins nommés -, et avec Minmus c'est la principale source de science en début et "
                    + "milieu de partie." },
                { "minmus",
                    "Minmus est la petite lune extérieure de Kerbin, une boule pâle couleur menthe faite de "
                    + "glace et de cristaux. Elle coûte un peu plus cher à atteindre que la Mun, car son "
                    + "orbite est lointaine et inclinée d'environ six degrés, mais sa gravité est si faible "
                    + "que s'y poser et redécoller ne coûte presque rien.\n\n"
                    + "Ses traits les plus connus sont les flats - des plaines parfaitement planes, sans "
                    + "doute d'anciens lacs gelés -, parmi les sites d'atterrissage les plus faciles du jeu. "
                    + "Entre elles s'élèvent pentes, hauts plateaux et mesas jusqu'à environ 5,7 km ; au "
                    + "sommet des plus hautes mesas, la navball peut encore considérer un engin « en "
                    + "orbite », alors passez-la en mode surface avant de toucher le sol.\n\n"
                    + "Neuf biomes et des multiplicateurs un peu meilleurs que la Mun font de Minmus une "
                    + "escale scientifique prisée en début de partie, et sa faible gravité en fait un lieu "
                    + "idéal pour une base minière et de ravitaillement. Prudence au retour : Minmus orbite "
                    + "si haut qu'une manœuvre maladroite peut éjecter un vaisseau de la sphère d'influence "
                    + "de Kerbin." },
                { "duna",
                    "Duna est la quatrième planète et le Mars du jeu : un monde rouge rouille aux calottes "
                    + "polaires blanches, avec une grande lune, Ike. Son orbite est presque dans le plan de "
                    + "Kerbin, ce qui en fait l'une des destinations interplanétaires les plus faciles et les "
                    + "plus populaires ; les fenêtres de transfert s'ouvrent environ tous les deux ans "
                    + "kerbiens.\n\n"
                    + "L'atmosphère est mince - environ un quinzième de la pression de Kerbin au niveau de la "
                    + "mer. C'est assez pour l'aérofreinage et l'aérocapture, et les parachutes s'ouvrent, "
                    + "mais seuls ils ne ralentissent pas un atterrisseur lourd à une vitesse sûre : prévoyez "
                    + "une descente finale propulsée, surtout sur les hauteurs. Les plaines basses et sombres "
                    + "sont les sites les plus doux ; les montagnes dépassent 8 km.\n\n"
                    + "Duna compte quatorze biomes - canyons, bassins, cratères et vastes calottes glaciaires. "
                    + "En freinant dans l'atmosphère, un aller-retour de l'orbite basse de Kerbin à l'orbite de "
                    + "Duna ne coûte qu'environ 1 700 m/s." },
                { "ike",
                    "Ike est l'unique lune de Duna, un rocher gris sombre sans air. Il est inhabituellement "
                    + "grand pour sa planète - environ six pour cent de la masse de Duna - et les deux sont "
                    + "en rotation synchrone l'un avec l'autre, comme Pluton et Charon : Ike reste presque "
                    + "immobile dans le ciel de Duna, et chacun montre toujours la même face à l'autre.\n\n"
                    + "Sa grande sphère d'influence rend une rencontre sur le chemin de Duna assez probable ; "
                    + "on peut s'en servir pour une assistance gravitationnelle ou comme escale bon marché. "
                    + "De l'orbite basse de Duna à l'orbite basse d'Ike, comptez environ 435 m/s.\n\n"
                    + "Le terrain est extrêmement accidenté : plus de 12 km séparent les vallées les plus "
                    + "basses des plus hauts sommets, avec des pentes raides partout et presque aucun "
                    + "cratère. Le fond des vallées offre les atterrissages les plus sûrs. Une orbite "
                    + "stationnaire autour d'Ike est impossible - elle serait hors de sa sphère "
                    + "d'influence -, mais depuis une orbite stationnaire de Duna, Ike paraît presque "
                    + "immobile." },
                { "dres",
                    "Dres est une planète naine grise entre Duna et Jool, la Cérès du jeu. Elle n'a ni "
                    + "atmosphère ni lune, mais un anneau lâche de petits astéroïdes tourne autour d'elle. "
                    + "Son orbite est inclinée et nettement excentrique, si bien que les transferts coûtent "
                    + "plus que sa position ne le laisse croire ; de toutes les planètes, c'est elle qui a "
                    + "la gravité la plus faible.\n\n"
                    + "La surface est rocheuse et jonchée de débris comme celle de la Mun, avec des taches qui "
                    + "ressemblent à de la glace. Le trait le plus marquant est le canyon de Dres, une "
                    + "entaille de plusieurs kilomètres de profondeur juste au sud de l'équateur ; les points "
                    + "les plus hauts atteignent environ 5,7 km. Les cratères sont nombreux mais petits.\n\n"
                    + "Dans la communauté, Dres est célèbre comme l'endroit le plus ennuyeux du système - ou, "
                    + "selon une vieille plaisanterie, comme un endroit qui n'existe pas. En échange, il "
                    + "offre des multiplicateurs scientifiques neufs, un atterrissage bon marché et un coin "
                    + "tranquille pour un avant-poste durable." },
                { "jool",
                    "Jool est la géante gazeuse verte du système - le Jupiter du jeu et, après l'étoile, le "
                    + "corps le plus grand et le plus massif. Elle n'a pas de surface solide : un vaisseau "
                    + "qui s'y enfonce est écrasé et détruit. Sa gravité rend les manœuvres coûteuses à "
                    + "proximité, mais cette même gravité en fait une puissante fronde.\n\n"
                    + "L'atmosphère est profonde, froide et très dense en bas. Elle permet l'aérocapture à "
                    + "l'arrivée - avec un bouclier thermique et une périapside bien choisie, vers 155 km "
                    + "pour un transfert depuis Kerbin -, et les parachutes y fonctionnent bien, mais rien "
                    + "ne revient des profondeurs.\n\n"
                    + "Ce qui fait de Jool une destination favorite, c'est sa famille de cinq lunes : le "
                    + "monde océanique Laythe, Vall la glacée, l'immense Tylo sans air et les petits "
                    + "astéroïdes capturés Bop et Pol. Un survol de Tylo ou de Laythe économise beaucoup de "
                    + "carburant pour entrer dans le système ou en sortir. Les panneaux solaires n'y donnent "
                    + "que quelques pour cent de leur rendement près de Kerbin - emportez des RTG ou beaucoup "
                    + "de panneaux." },
                { "laythe",
                    "Laythe est la plus proche des lunes de Jool et la seule lune du système de base dotée "
                    + "d'une atmosphère - qui contient de l'oxygène : réacteurs et avions spatiaux y "
                    + "fonctionnent comme sur Kerbin. L'essentiel de la surface est un océan salé ; les terres "
                    + "sont des îles de sable et de roche éparses, dont un archipel en anneau qui ressemble à "
                    + "la cicatrice d'un énorme impact.\n\n"
                    + "L'air est plus léger que celui de Kerbin, mais assez chaud pour de l'eau liquide près "
                    + "de l'équateur, sans doute grâce au chauffage par marées de Jool. Aérofreinage et "
                    + "atterrissage en parachute fonctionnent ; regagner l'orbite coûte environ 2 900 m/s.\n\n"
                    + "Laythe est en rotation synchrone avec Jool et c'est la plus riche en science de ses "
                    + "lunes. Avec de l'air, des mers et des îles, c'est le site d'atterrissage le plus "
                    + "populaire du système de Jool pour les longues expéditions - et le meilleur endroit "
                    + "pour piloter un avion loin de chez soi." },
                { "vall",
                    "Vall est la deuxième des grandes lunes de Jool, un monde glacé dans l'esprit d'Europe. "
                    + "Elle n'a pas d'atmosphère, et sa surface bleu-blanc est étonnamment pauvre en cratères : "
                    + "des plaines vallonnées sont coupées de crêtes montagneuses et de restes usés de "
                    + "cratères, signe d'une glace qui bouge lentement et renouvelle la surface.\n\n"
                    + "Les zones vraiment planes sont rares, et les montagnes atteignent environ 8 km : "
                    + "l'atterrissage demande du soin et un bon coup d'œil sur le terrain. Descendre sur Vall "
                    + "et revenir est nettement plus dur qu'un voyage semblable sur la Mun : la gravité est "
                    + "plus forte et il n'y a pas d'air pour freiner.\n\n"
                    + "Vall est en rotation synchrone avec Jool. Avec Laythe et Tylo, elle forme une chaîne "
                    + "dont les périodes orbitales sont dans le rapport 1 : 2 : 4, comme Io, Europe et "
                    + "Ganymède autour de Jupiter : les transferts entre ces lunes se répètent à intervalles "
                    + "réguliers." },
                { "tylo",
                    "Tylo est la plus grande lune de Jool - aussi large que Kerbin - et le plus grand corps "
                    + "du système sans atmosphère. Sa gravité vaut environ huit dixièmes de celle de Kerbin : "
                    + "tout l'atterrissage se fait au moteur, et remonter en orbite coûte bien plus de "
                    + "2 km/s. Avec Eve et Moho, Tylo est l'un des atterrissages les plus durs du jeu de "
                    + "base.\n\n"
                    + "Sa surface rocheuse et claire a moins de cratères que la Mun, avec plusieurs grands "
                    + "cratères nommés et des sommets au-delà de 11 km. Tylo est en rotation synchrone avec "
                    + "Jool.\n\n"
                    + "Ce que Tylo n'a pas en air, il le rend en gravité : un survol rapproché est la façon "
                    + "la moins chère de freiner dans le système de Jool ou d'en sortir. Sa surface et son "
                    + "orbite offrent aussi certains des plus hauts multiplicateurs scientifiques du jeu." },
                { "bop",
                    "Bop est une petite lune bosselée de Jool, presque certainement un astéroïde capturé - "
                    + "brunâtre et irrégulier, très semblable à Gilly. Son orbite est excentrique et "
                    + "inclinée, sa gravité faible : comme sur Minmus, se poser et repartir coûte peu.\n\n"
                    + "La surface n'est presque que montagnes, avec très peu de zones planes, et Bop porte le "
                    + "plus haut sommet du système de base : environ 21,8 km au-dessus du niveau zéro, aussi "
                    + "haut qu'Olympus Mons sur Mars. Pensez-y en choisissant une orbite « basse » : tout ce "
                    + "qui est sous 22 km peut toucher le sol. Un grand cratère au rebord clair domine "
                    + "l'hémisphère nord.\n\n"
                    + "Grâce à sa faible gravité, Bop est une station de ravitaillement pratique dans la "
                    + "partie extérieure du système de Jool." },
                { "pol",
                    "Pol est la plus petite lune de Jool, un astéroïde capturé jaunâtre sur une orbite "
                    + "haute, inclinée et excentrique. Sa surface est plissée de crêtes pointues, de vallées "
                    + "en cuvette et de falaises jusqu'à environ 4 km - les astronomes kerbals l'ont "
                    + "longtemps prise pour un grain de pollen sur leurs télescopes, d'où son nom.\n\n"
                    + "La gravité de Pol est la deuxième plus faible du système de base après celle de Gilly "
                    + "- un atterrisseur peut se contenter du RCS -, mais sa minuscule sphère d'influence et "
                    + "son terrain accidenté en font quand même une cible délicate. Pol est en rotation "
                    + "synchrone avec Jool.\n\n"
                    + "Son orbite haute et sa faible gravité font de Pol un bon endroit pour extraire du "
                    + "minerai pour un dépôt de carburant en orbite haute de Jool." },
                { "eeloo",
                    "Eeloo est une petite planète naine glacée - dans le jeu de base, le corps le plus "
                    + "lointain du système, avec une orbite comme celle de Pluton et une surface comme celle "
                    + "d'Europe. Une glace lisse gris-blanc est entaillée de canyons profonds qui laissent "
                    + "voir une roche brunâtre ; les cratères sont rares et les points les plus hauts ne "
                    + "dépassent pas environ 3,9 km. La gravité est à peine plus forte que sur la Mun, et il "
                    + "n'y a pas d'atmosphère.\n\n"
                    + "Dans le jeu de base, l'orbite d'Eeloo est lointaine, excentrique et inclinée, et pendant "
                    + "une partie de sa longue année il passe plus près de l'étoile que Jool. Les missions "
                    + "sont longues, les rencontres délicates, et la lumière ne vaut que quelques pour cent "
                    + "de celle de Kerbin : les RTG sont la source d'énergie habituelle.\n\n"
                    + "Avec Outer Planets Mod, Eeloo ne tourne plus autour de l'étoile : le mod en fait une "
                    + "lune de Sarnus. Cela rejoint un ancien projet des développeurs, qui voulaient autrefois "
                    + "faire d'Eeloo la lune d'une seconde géante gazeuse." },
                { "sarnus",
                    "Sarnus est une géante gazeuse à anneaux, la septième planète et le premier monde ajouté "
                    + "par Outer Planets Mod - le Saturne du système. Un peu plus petite que Jool, c'est le "
                    + "troisième plus grand corps du système, célèbre pour ses larges anneaux. Comme Jool, "
                    + "elle n'a pas de surface : un vaisseau qui s'enfonce trop est détruit.\n\n"
                    + "L'atmosphère est profonde et froide ; vers 140 km au-dessus du niveau zéro, la "
                    + "pression égale déjà celle de Kerbin au niveau de la mer. L'aérocapture est possible "
                    + "mais impitoyable - la vitesse d'arrivée est élevée et l'échauffement violent : seul "
                    + "un engin bien protégé avec une périapside précise y survit. Les parachutes "
                    + "fonctionnent dans cet air.\n\n"
                    + "Sarnus a cinq lunes : la minuscule bergère des anneaux Hale, Ovok en forme d'œuf, "
                    + "Eeloo (déplacée ici depuis son orbite de base), la grande Slate rocheuse et Tekto sous "
                    + "son épaisse atmosphère verte. La distance de Kerbin rend chaque mission longue et "
                    + "coûteuse." },
                { "hale",
                    "Hale est la lune la plus proche de Sarnus et l'un des plus petits corps du système - "
                    + "un satellite d'environ 12 km de large. Elle orbite dans une division des anneaux de "
                    + "Sarnus et la garde dégagée, comme les lunes bergères de Saturne, et fait le tour de "
                    + "Sarnus plus vite que la planète ne tourne sur elle-même.\n\n"
                    + "Sa gravité est une infime fraction de celle de Kerbin : marcher est peu pratique, on "
                    + "se déplace au sac à dos. Sa minuscule sphère d'influence et sa grande vitesse "
                    + "orbitale tout près de Sarnus rendent la rencontre difficile à planifier - faites un "
                    + "rendez-vous avec Hale comme avec un vaisseau.\n\n"
                    + "Sur place, se poser et repartir est presque gratuit, et le terrain, où falaises et "
                    + "plaines échangent leurs rôles quand on tourne, offre une exploration insolite. Avec "
                    + "Bop, la lune de Jool, son nom évoque la comète Hale-Bopp." },
                { "ovok",
                    "Ovok est la deuxième lune de Sarnus, un petit corps en forme d'œuf juste au-delà des "
                    + "anneaux. Sa forme étirée est sans doute l'œuvre des marées de Sarnus, et sa très "
                    + "faible densité suggère une composition presque entièrement de glace d'eau ; c'est le "
                    + "corps à la gravité de surface la plus faible du système. Ovok est en rotation "
                    + "synchrone avec Sarnus.\n\n"
                    + "Avec presque pas de gravité, l'atterrissage est bon marché mais délicat : approchez "
                    + "lentement et attendez-vous à rebondir. Comme Hale, Ovok est difficile à rencontrer à "
                    + "cause de sa minuscule sphère d'influence - un rendez-vous marche mieux qu'une "
                    + "interception directe." },
                { "slate",
                    "Slate est la plus grande lune de Sarnus : un monde rocheux gris un peu plus petit que "
                    + "Kerbin, sans atmosphère. Grâce à sa masse, une rencontre avec Slate est facile à "
                    + "organiser dans le système de Sarnus.\n\n"
                    + "Sa surface raconte une histoire déroutante : des cratères typiques d'une lune sans air "
                    + "côtoient des lits de lacs asséchés et des vallées qui semblent creusés sous une épaisse "
                    + "atmosphère, que Slate paraît avoir perdue.\n\n"
                    + "Sans air, tout l'atterrissage se fait au moteur, et remonter en orbite coûte cher - "
                    + "vérifiez la valeur de montée ci-dessus avant d'envoyer un équipage. En échange, Slate "
                    + "a un grand nombre de biomes pour la science." },
                { "tekto",
                    "Tekto est la lune la plus lointaine de Sarnus et le Titan du système : un petit monde "
                    + "à faible gravité sous une épaisse atmosphère verdâtre, avec des lacs et des mers "
                    + "d'hydrocarbures liquides. Son orbite haute et inclinée en fait un long voyage, même "
                    + "au sein du système de Sarnus.\n\n"
                    + "Au sol, l'air est plus dense que sur Kerbin et monte très haut : aérofreinage et "
                    + "parachutes rendent l'atterrissage bon marché - une petite sonde peut atteindre le sol "
                    + "presque sans carburant. Remonter est plus dur, car la montée doit traverser toute "
                    + "cette épaisseur d'air.\n\n"
                    + "Un terrain varié et des mers donnent à Tekto un très grand nombre de biomes : c'est "
                    + "l'une des cibles scientifiques les plus riches du système extérieur." },
                { "urlum",
                    "Urlum est une géante de glace bleu-vert pâle, la huitième planète - l'Uranus du "
                    + "système, ajoutée par Outer Planets Mod. Elle a de faibles anneaux et une curieuse "
                    + "famille de lunes : Polta et Priax partagent une même orbite, et Wal a sa propre lune, "
                    + "Tal. Comme les autres géantes, Urlum n'a pas de surface.\n\n"
                    + "Son atmosphère froide et profonde permet l'aérocapture, mais à ces vitesses "
                    + "l'échauffement est sévère et la marge d'erreur très faible. Les panneaux solaires "
                    + "sont presque inutiles si loin - une fraction de pour cent de leur rendement près de "
                    + "Kerbin -, prévoyez des RTG." },
                { "polta",
                    "Polta est une lune d'Urlum connue pour ses étonnantes volutes grises, brunes et "
                    + "turquoise. Elle partage son orbite avec la petite Priax, installée à l'un des points "
                    + "de Lagrange de Polta : elles voyagent ensemble sans jamais se heurter - un duo unique "
                    + "dans le jeu.\n\n"
                    + "Polta est un corps glacé, sans air, criblé de cratères ; ses couleurs évoquent une "
                    + "chimie proche de la brume verte de Tekto. Sa gravité est modérée : se poser et "
                    + "revenir est faisable, et la visite se combine facilement avec Priax." },
                { "priax",
                    "Priax est une petite lune d'Urlum qui partage l'orbite de Polta et se tient de façon "
                    + "stable à l'un des points de Lagrange de la grande lune. Sa surface criblée de "
                    + "cratères et sa très faible densité suggèrent un astéroïde capturé - surprenant si "
                    + "loin de l'étoile.\n\n"
                    + "La gravité est faible et l'atterrissage bon marché, mais le terrain est accidenté : "
                    + "choisissez bien votre site. Comme Priax et Polta voyagent ensemble, une seule mission "
                    + "peut visiter les deux." },
                { "wal",
                    "Wal est la plus grande et la plus lointaine des lunes d'Urlum, avec une gravité un "
                    + "peu plus forte que celle de Duna. Un patchwork de roche sombre et de matière dorée et "
                    + "une grande crête équatoriale lui donnent l'air d'une noix - walnut en anglais, d'où "
                    + "son nom. Il n'y a pas d'atmosphère : on se pose au moteur.\n\n"
                    + "Wal a sa propre lune, Tal - la seule lune d'une lune du jeu. Selon une théorie, les "
                    + "deux formaient autrefois un seul corps brisé par un impact géant, ce qui expliquerait "
                    + "leur teinte dorée commune.\n\n"
                    + "Avec de nombreux biomes et une lune à visiter en prime, Wal est l'une des escales les "
                    + "plus fructueuses du système d'Urlum." },
                { "tal",
                    "Tal est une minuscule lune de Wal - la seule lune d'une lune du jeu, arrière-petite-"
                    + "fille de l'étoile. Sa surface dorée et brillante suggère de la glace mêlée de "
                    + "métaux, et sa densité est étonnamment élevée pour sa taille.\n\n"
                    + "La gravité de Tal est négligeable et sa sphère d'influence petite : planifiez la "
                    + "rencontre comme un rendez-vous. Se poser et repartir ne coûte presque rien ; avec "
                    + "seulement deux biomes, c'est une escale brève mais mémorable sur la route de Wal." },
                { "neidon",
                    "Neidon est une géante de glace d'un bleu profond, la neuvième planète - le Neptune du "
                    + "système, issue d'Outer Planets Mod. Elle a deux lunes aux orbites étranges : Thatmo, "
                    + "qui tourne à rebours sur une orbite très inclinée, et Nissee sur une orbite très "
                    + "excentrique. Comme les autres géantes, Neidon n'a pas de surface.\n\n"
                    + "À cette distance, la lumière est extrêmement faible - environ un dixième de pour cent "
                    + "de ce que reçoivent les panneaux près de Kerbin -, les RTG sont donc indispensables. "
                    + "L'aérocapture dans l'atmosphère profonde est possible, mais l'échauffement est violent "
                    + "et les marges très étroites. Les transferts depuis Kerbin prennent de nombreuses "
                    + "années." },
                { "thatmo",
                    "Thatmo est la plus grande lune de Neidon et le Triton du système : un monde glacé sur "
                    + "une orbite rétrograde et très inclinée, ce qui le rend difficile à atteindre, surtout "
                    + "depuis Nissee. Il a une atmosphère très ténue et glaciale, surtout d'azote - elle "
                    + "freine un peu un engin qui tombe, mais les parachutes ne s'y déploient pas.\n\n"
                    + "La surface est surtout faite de plaines glacées ondulées traversées de chaînes de "
                    + "montagnes en dalles orientées nord-sud, presque sans cratères - signe d'un "
                    + "cryovolcanisme qui la renouvelle. L'atterrissage se fait au moteur." },
                { "nissee",
                    "Nissee est la petite lune extérieure de Neidon, la Néréide du système. Son orbite est "
                    + "très excentrique et inclinée, et va en sens inverse de celle de Thatmo : voyager "
                    + "entre les deux lunes coûte cher.\n\n"
                    + "Contrairement à la plupart des mondes glacés aussi lointains, Nissee est dense et "
                    + "rocheux. Ses hauteurs beiges et ses plaines blanches sont marquées de cratères "
                    + "groupés autour de l'immense cratère Maximus. La gravité est un peu plus faible que "
                    + "sur Minmus, ce qui facilite l'atterrissage, mais crêtes et vallées ralentissent les "
                    + "rovers." },
                { "plock",
                    "Plock est la planète la plus lointaine d'Outer Planets Mod - le Pluton du système. Un "
                    + "petit monde froid et sans air, fait de plaines brunâtres et de chaînes de montagnes "
                    + "grises, avec étonnamment peu de cratères, en rotation synchrone mutuelle avec sa "
                    + "grande lune Karen. Comme Pluton, il est en résonance 3 : 2 avec la géante de glace "
                    + "intérieure à son orbite, Neidon.\n\n"
                    + "Y aller demande un Δv énorme et de nombreuses années - un aller-retour peut dépasser "
                    + "un siècle de temps de jeu. La lumière n'y vaut que quelques centièmes de pour cent de "
                    + "celle de Kerbin : les panneaux solaires sont inutiles et les RTG sont la seule source "
                    + "d'énergie pratique." },
                { "karen",
                    "Karen est la grande compagne de Plock, le Charon du système. Les deux se font face en "
                    + "permanence : depuis Plock, Karen reste immobile dans le ciel. Leurs densités sont "
                    + "presque identiques, si bien que les deux sont sans doute un mélange de glace et de "
                    + "roche légère.\n\n"
                    + "La surface de Karen va de plaines plates gris clair à des pentes couleur rouille et "
                    + "des montagnes grises, et elle est bien plus cratérisée que Plock - signe d'une faible "
                    + "activité géologique. Les teintes rougeâtres viennent peut-être de tholins, comme sur "
                    + "le vrai Charon. La faible gravité rend l'atterrissage facile, et un détour par Karen "
                    + "complète naturellement toute mission vers Plock." },
            };
        }
    }
}
