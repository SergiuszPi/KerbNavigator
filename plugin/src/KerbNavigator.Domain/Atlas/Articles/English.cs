using System.Collections.Generic;

namespace KerbNavigator.Domain.Atlas
{
    public static partial class BodyArticles
    {
        /// <summary>Статьи на английском - исходные, вместе с русскими. С них сделаны остальные переводы.</summary>
        private static Dictionary<string, string> EnglishTexts()
        {
            return new Dictionary<string, string>
            {
                { "sun",
                    "Kerbol is the star at the centre of the system: every planet, moon and stray asteroid "
                    + "ultimately orbits it. The game itself calls it simply the Sun; the name Kerbol "
                    + "(Kerbal + Sol) was coined by players and later adopted by the developers. It holds "
                    + "almost all of the system's mass, and its sphere of influence never ends - a ship can "
                    + "climb ever higher above it, but never truly escape.\n\n"
                    + "Landing is impossible. Long before a craft reaches the visible surface, the heat "
                    + "destroys anything that is not protected, and below the surface itself nothing "
                    + "survives. A close solar pass is a challenge rather than a mission: it takes "
                    + "heat-resistant parts, shields and a lot of Δv. A direct drop from Kerbin's orbit costs "
                    + "about 8 km/s; a bi-elliptic route through a distant apoapsis costs half as much but "
                    + "takes far longer.\n\n"
                    + "In everyday flights Kerbol matters in two ways. It feeds solar panels, and their "
                    + "output falls with the square of the distance: at Jool they give a few per cent of "
                    + "what they give at Kerbin, and further out they are almost useless. And high orbit "
                    + "around the star has the largest \"in space\" science multiplier in the system." },
                { "moho",
                    "Moho is the innermost planet, the system's Mercury: a small brown world with no "
                    + "atmosphere and no moons. Its orbit is the fastest in the system and also tilted and "
                    + "stretched, so a transfer from Kerbin fights both the plane difference and a huge "
                    + "arrival speed. Moho's weak gravity gives little help from the Oberth effect, and "
                    + "braking into orbit can cost three to four and a half kilometres per second - far more "
                    + "than the landing. Of the stock planets, Moho is the most expensive to reach.\n\n"
                    + "The surface is old and weathered: pale highlands, dark lowland basins and many "
                    + "worn-down craters; the highest peaks rise to about 6.8 km. At the north pole lies the "
                    + "Mohole, a shaft several kilometres deep that is famous among players and swallows "
                    + "careless landers whole.\n\n"
                    + "Moho turns very slowly, so its days and nights each last for weeks. Sunlight is many "
                    + "times stronger than at Kerbin, which suits solar panels during the day, but the long "
                    + "night has to be survived on batteries, fuel cells or RTGs, and drills and engines may "
                    + "need radiators in the heat." },
                { "eve",
                    "Eve is the second planet and Kerbin's nearest neighbour, a purple counterpart of Venus "
                    + "with one small moon, Gilly. Its atmosphere is the densest of any rocky body in the "
                    + "system - five times Kerbin's pressure at sea level and hot, well over a hundred "
                    + "degrees at the surface. Getting there is cheap and landing is easy: the air brakes an "
                    + "incoming ship almost for free (with a heat shield), and parachutes work superbly.\n\n"
                    + "Getting back is another matter. Eve has the strongest surface gravity of all the "
                    + "planets, and rocket engines lose much of their thrust in the thick air near the "
                    + "ground; reaching orbit from sea level takes about 8,000 m/s, more than twice the cost "
                    + "from Kerbin. Many ships sent to Eve were never meant to leave. Launching from high "
                    + "ground helps a lot: the highest peak reaches about 7.5 km, where the air is "
                    + "noticeably thinner.\n\n"
                    + "The landscape mixes dark seas, flat continents and rolling purple dunes, dotted with "
                    + "craters. The surface of Eve gives the largest landed science multiplier in the stock "
                    + "game, which tempts many players into a one-way probe." },
                { "gilly",
                    "Gilly is Eve's only moon and the smallest body of the stock system: a dark, lumpy "
                    + "captured asteroid about 26 km across. Its gravity is so weak that a kerbal's jump "
                    + "lasts for minutes, and the EVA jetpack alone is enough to reach orbit and come "
                    + "back.\n\n"
                    + "The tiny sphere of influence makes Gilly hard to hit with a single transfer burn "
                    + "from low Eve orbit, and its orbit is eccentric and inclined. It is easier to "
                    + "rendezvous with Gilly as if it were a ship.\n\n"
                    + "Landing costs almost nothing in Δv but needs a gentle hand: steep slopes, an "
                    + "irregular shape and fast rotation make it easy to bounce or tip over, so fine "
                    + "throttle control, RCS and SAS are your friends. Gilly is an excellent mining site - "
                    + "even a heavily loaded tanker lifts off - and a convenient stop on the way back from "
                    + "Eve." },
                { "kerbin",
                    "Kerbin is the home world of the kerbals and the site of the Space Center - the game's "
                    + "Earth. Oceans cover about half of the planet; the land is a patchwork of grassland, "
                    + "highlands, deserts, badlands, mountains and polar ice. The highest peak rises to "
                    + "about 6.8 km. Kerbin has two moons: the large grey Mun and the small, mint-green "
                    + "Minmus.\n\n"
                    + "Reaching low orbit takes about 3,400 m/s and is the first big milestone of every "
                    + "space program; players like to say that orbit is halfway to anywhere. The air is "
                    + "breathable and contains oxygen for jet engines, and it is dense enough for parachute "
                    + "landings on land or water and for aerobraking on the way home - a periapsis around "
                    + "30 km usually captures a returning ship.\n\n"
                    + "Science multipliers here are the lowest in the system, but each building, the runway "
                    + "and the launch pad of the Space Center count as separate mini-biomes, which makes "
                    + "Kerbin a handy source of early science in career mode." },
                { "mun",
                    "The Mun is Kerbin's larger moon and usually the first world a new space program "
                    + "visits - the game's counterpart of our Moon. It is grey, airless and covered in "
                    + "craters of every size, with canyons and highlands rising above 7 km. With no "
                    + "atmosphere, parachutes are useless: every landing is made on engines.\n\n"
                    + "Its orbit is circular and lies exactly in Kerbin's equatorial plane, which makes it "
                    + "easy to reach - about 860 m/s from low Kerbin orbit - and a handy reference for "
                    + "aiming other satellites. The Mun is tidally locked, so one side always faces "
                    + "Kerbin.\n\n"
                    + "The Mun has the most biomes of any stock body - seventeen, including several named "
                    + "craters and basins - so together with Minmus it is the main source of science in "
                    + "the early and middle game. Keen explorers also report a few strange, "
                    + "artificial-looking objects hidden on its surface." },
                { "minmus",
                    "Minmus is Kerbin's small outer moon, a pale mint-coloured ball of ice and crystal. "
                    + "It costs a little more to reach than the Mun, because its orbit lies far out and is "
                    + "tilted by about six degrees, but its gravity is so weak that landing and taking off "
                    + "again cost very little.\n\n"
                    + "Its best-known features are the flats - perfectly level plains, probably old frozen "
                    + "lakes - some of the easiest landing sites in the game. Between them rise slopes, "
                    + "highlands and mesas up to about 5.7 km; on top of the tallest mesas the navball may "
                    + "still consider a ship to be in orbit, so switch it to surface mode before touching "
                    + "down.\n\n"
                    + "Nine biomes and slightly better multipliers than the Mun make Minmus a favourite "
                    + "early science stop, and low gravity makes it an ideal place for a mining and "
                    + "refuelling base. Be careful on the way back: Minmus orbits so high that a careless "
                    + "burn can throw a ship out of Kerbin's sphere of influence." },
                { "duna",
                    "Duna is the fourth planet and the game's Mars: a rusty red world with white polar caps "
                    + "and one large moon, Ike. Its orbit lies almost in Kerbin's plane, which makes it one "
                    + "of the easiest and most popular interplanetary destinations; transfer windows open "
                    + "roughly every two Kerbin years.\n\n"
                    + "The atmosphere is thin - about a fifteenth of Kerbin's sea-level pressure. It is "
                    + "enough for aerobraking and aerocapture, and parachutes do open, but on their own "
                    + "they cannot slow a heavy lander to a safe speed: plan for a powered final descent, "
                    + "especially onto highlands. Low, dark plains are the gentlest places to land, while "
                    + "the mountains rise to more than 8 km.\n\n"
                    + "Duna has fourteen biomes - canyons, basins, craters and broad ice caps - and a few "
                    + "curious anomalies for explorers. Using the atmosphere for braking, a round trip from "
                    + "low Kerbin orbit to Duna orbit and back costs only about 1,700 m/s." },
                { "ike",
                    "Ike is Duna's only moon, a dark grey, airless rock. It is unusually large for its "
                    + "planet - about six per cent of Duna's mass - and the two are tidally locked to each "
                    + "other, like Pluto and Charon: Ike hangs almost motionless in Duna's sky, and each "
                    + "body always shows the other the same face.\n\n"
                    + "Its large sphere of influence makes an encounter on the way to Duna quite likely; it "
                    + "can be used for a gravity assist or as a cheap extra stop. From low Duna orbit to low "
                    + "Ike orbit is about 435 m/s.\n\n"
                    + "The terrain is extremely rugged: between the lowest valleys and the highest peaks "
                    + "lie more than 12 km, with steep slopes everywhere and almost no craters. Valley "
                    + "floors are the safest landing spots. A stationary orbit around Ike is impossible - "
                    + "it would lie outside the sphere of influence - but from a stationary orbit around "
                    + "Duna, Ike looks almost still." },
                { "dres",
                    "Dres is a grey dwarf planet between Duna and Jool, the game's Ceres. It has no "
                    + "atmosphere and no moons, but a loose ring of small asteroids circles it. Its orbit "
                    + "is inclined and noticeably eccentric, so transfers cost more than its position "
                    + "suggests; of all the planets it has the weakest gravity.\n\n"
                    + "The surface is rocky and rubble-strewn like the Mun's, with patches that look like "
                    + "ice. The most notable feature is the Dres Canyon, a gash several kilometres deep "
                    + "just south of the equator; the highest points rise to about 5.7 km. Craters are "
                    + "numerous but small.\n\n"
                    + "In the community Dres is famous as the most boring place in the system - or, by a "
                    + "long-running joke, as a place that does not exist at all. In return it offers fresh "
                    + "science multipliers, a cheap landing and a quiet spot for a long-term outpost." },
                { "jool",
                    "Jool is the green gas giant of the system - the game's Jupiter and, after the star, "
                    + "the largest and most massive body. It has no solid surface: a ship that sinks deep "
                    + "into it is crushed and destroyed. Its gravity makes manoeuvres near Jool expensive, "
                    + "but the same gravity makes it a powerful slingshot.\n\n"
                    + "The atmosphere is deep, cold and very dense lower down. It can be used for "
                    + "aerocapture on arrival - with a heat shield and a carefully chosen periapsis, around "
                    + "155 km for a transfer from Kerbin - and parachutes work well in it, but nothing comes "
                    + "back from the depths.\n\n"
                    + "What makes Jool a favourite destination is its family of five moons: the ocean world "
                    + "Laythe, icy Vall, huge airless Tylo and the small captured asteroids Bop and Pol. A "
                    + "flyby of Tylo or Laythe saves a lot of fuel when entering or leaving the system. Solar "
                    + "panels here give only a few per cent of their Kerbin output, so bring RTGs or plenty "
                    + "of panels." },
                { "laythe",
                    "Laythe is the innermost of Jool's moons and the only moon in the stock system with an "
                    + "atmosphere - and that atmosphere contains oxygen, so jet engines and spaceplanes "
                    + "work here as they do on Kerbin. Most of the surface is a salty ocean; land comes as "
                    + "scattered sandy and rocky islands, among them a ring-shaped archipelago that looks "
                    + "like the scar of a huge impact.\n\n"
                    + "The air is thinner than Kerbin's but warm enough for liquid water near the equator, "
                    + "probably thanks to tidal heating from Jool. Aerobraking and parachute landings work; "
                    + "reaching orbit again costs about 2,900 m/s.\n\n"
                    + "Laythe is tidally locked to Jool and is the most science-rich of its moons. With "
                    + "air, seas and islands it is the most popular landing site in the Jool system for "
                    + "long expeditions - and the best place to fly a plane far from home." },
                { "vall",
                    "Vall is the second of Jool's large moons, an icy world in the spirit of Europa. It "
                    + "has no atmosphere, and its blue-white surface is surprisingly free of craters: hilly "
                    + "lowlands are broken by mountain ridges and worn remains of circular structures, a "
                    + "hint of ice that slowly moves and renews the surface.\n\n"
                    + "There are almost no truly flat areas, and mountains reach about 8 km, so landing "
                    + "needs care and a good look at the terrain. A trip down to Vall and back is "
                    + "noticeably harder than a similar one on the Mun: gravity is stronger and there is "
                    + "no air to slow down.\n\n"
                    + "Vall is tidally locked to Jool. With Laythe and Tylo it forms a chain whose orbital "
                    + "periods relate as 1 : 2 : 4, like Jupiter's Io, Europa and Ganymede, so transfers "
                    + "between these moons repeat at regular intervals." },
                { "tylo",
                    "Tylo is the largest of Jool's moons - as wide as Kerbin - and the largest body in the "
                    + "system without an atmosphere. Its gravity is about eight-tenths of Kerbin's, so the "
                    + "whole landing is done on engines, and the climb back to orbit costs well over "
                    + "2 km/s. With Eve and Moho, Tylo is one of the hardest landings in the stock game.\n\n"
                    + "Its bright, rocky surface has fewer craters than the Mun's, with several large named "
                    + "craters and peaks above 11 km. Tylo is tidally locked to Jool.\n\n"
                    + "What Tylo lacks in air it makes up in gravity: a close flyby is the cheapest way to "
                    + "brake into the Jool system or to leave it. Its surface and orbit also give some of "
                    + "the highest science multipliers in the game." },
                { "bop",
                    "Bop is a small, lumpy moon of Jool, almost certainly a captured asteroid - brownish "
                    + "and irregular, much like Gilly. Its orbit is eccentric and tilted, and its gravity is "
                    + "weak, so, as on Minmus, landing and leaving are cheap.\n\n"
                    + "The surface is mostly mountains with very few flat spots, and Bop holds the highest "
                    + "peak of the stock system: about 21.8 km above datum, as tall as Olympus Mons on Mars. "
                    + "Keep that in mind when choosing a \"low\" orbit - anything below 22 km may hit the "
                    + "ground. A large crater with a pale rim dominates the northern hemisphere.\n\n"
                    + "Thanks to its low gravity, Bop is a convenient place to refuel in the outer Jool "
                    + "system." },
                { "pol",
                    "Pol is the smallest of Jool's moons, a yellowish captured asteroid on a high, "
                    + "inclined and eccentric orbit. Its surface is wrinkled with spiky ridges, bowl-shaped "
                    + "valleys and cliffs up to about 4 km high - kerbal astronomers long mistook it for a "
                    + "grain of pollen on their telescopes, hence the name.\n\n"
                    + "Pol's gravity is the second weakest of the stock system after Gilly's - a lander can "
                    + "manage with RCS alone - but the tiny sphere of influence and the rough terrain still "
                    + "make it a tricky target. Pol is tidally locked to Jool.\n\n"
                    + "Its high orbit and low gravity make Pol a good place to mine ore for a fuel depot in "
                    + "high Jool orbit." },
                { "eeloo",
                    "Eeloo is a small, icy dwarf planet - in the stock game the most distant body of the "
                    + "system, with an orbit like Pluto's and a surface like Europa's. Smooth grey-white "
                    + "ice is cut by deep canyons that expose brownish rock beneath; craters are few, and "
                    + "the highest points rise only to about 3.9 km. Gravity is just a little stronger than "
                    + "the Mun's, and there is no atmosphere.\n\n"
                    + "In the stock game Eeloo's orbit is distant, eccentric and inclined, and for part of "
                    + "its long year it comes closer to the star than Jool. Missions are long, encounters "
                    + "are tricky, and sunlight is only a few per cent of Kerbin's, so RTGs are the usual "
                    + "power source.\n\n"
                    + "With the Outer Planets Mod installed, Eeloo no longer orbits the star: the mod makes "
                    + "it a moon of Sarnus. That matches an old plan of the developers, who once intended "
                    + "Eeloo to be the moon of a second gas giant." },
                { "sarnus",
                    "Sarnus is a ringed gas giant, the seventh planet and the first world added by the "
                    + "Outer Planets Mod - the system's Saturn. It is slightly smaller than Jool, which "
                    + "makes it the third largest body in the system, and it is famous for its broad rings. "
                    + "Like Jool, it has no surface: a ship that sinks too deep is destroyed.\n\n"
                    + "The atmosphere is deep and cold; about 140 km above datum the pressure already "
                    + "matches Kerbin's sea level. Aerocapture is possible but punishing - arrival speeds "
                    + "are high and heating is fierce, so only a well-shielded craft with a precisely "
                    + "chosen periapsis survives it. Parachutes do work in this air.\n\n"
                    + "Sarnus has five moons: the tiny ring shepherd Hale, egg-shaped Ovok, Eeloo (moved "
                    + "here from its stock orbit), large rocky Slate and Tekto under its thick green "
                    + "atmosphere. The distance from Kerbin makes every mission long and expensive." },
                { "hale",
                    "Hale is the innermost moon of Sarnus and one of the smallest bodies in the system - "
                    + "a moonlet about 12 km across. It orbits inside a gap in Sarnus's rings and keeps it "
                    + "clear, like Saturn's shepherd moons, and it circles Sarnus faster than the planet "
                    + "itself turns.\n\n"
                    + "Its gravity is a tiny fraction of Kerbin's: walking is impractical, and the jetpack "
                    + "is the way to get around. The minuscule sphere of influence and high orbital speed "
                    + "close to Sarnus make an encounter hard to plan - rendezvous with Hale as if it were "
                    + "a ship.\n\n"
                    + "Once there, landing and leaving are almost free, and the terrain, where cliffs and "
                    + "plains swap places as you turn, makes for unusual exploration. Together with Jool's "
                    + "Bop the name points to Comet Hale–Bopp." },
                { "ovok",
                    "Ovok is the second moon of Sarnus, a small egg-shaped body orbiting just outside the "
                    + "rings. Its stretched form is probably the work of Sarnus's tides, and its very low "
                    + "density suggests it is made almost entirely of water ice; it has the weakest "
                    + "surface gravity of any body in the system. Ovok is tidally locked to Sarnus.\n\n"
                    + "With almost no gravity, landing is cheap but delicate: approach slowly and expect to "
                    + "bounce. Like Hale, Ovok is hard to encounter because of its tiny sphere of influence "
                    + "- a rendezvous works better than a direct intercept." },
                { "slate",
                    "Slate is the largest moon of Sarnus: a grey rocky world somewhat smaller than Kerbin, "
                    + "with no atmosphere. Thanks to its mass, an encounter with Slate is easy to arrange "
                    + "inside the Sarnus system.\n\n"
                    + "Its surface tells a puzzling story: craters typical of an airless moon lie next to "
                    + "dry lakebeds and valleys that look carved under a thick atmosphere, which Slate "
                    + "seems to have lost. There are even signs of a volcano that may still be active.\n\n"
                    + "Without air, the whole landing is made on engines and the climb back to orbit is "
                    + "expensive - check the ascent figure above before sending a crew. In return, Slate "
                    + "has a large number of biomes for science." },
                { "tekto",
                    "Tekto is the outermost moon of Sarnus and the system's Titan: a small, low-gravity "
                    + "world under a thick greenish atmosphere, with lakes and seas of liquid hydrocarbons "
                    + "on its surface. Its high, inclined orbit makes it a long trip even within the Sarnus "
                    + "system.\n\n"
                    + "The air at the surface is denser than Kerbin's and reaches very high, so aerobraking "
                    + "and parachutes make landing cheap - a small probe can reach the ground almost "
                    + "without fuel. Getting back up is harder, because the climb has to push through all "
                    + "that air.\n\n"
                    + "Varied terrain and seas give Tekto a great many biomes, which makes it one of the "
                    + "richest science targets in the outer system." },
                { "urlum",
                    "Urlum is a pale blue-green ice giant, the eighth planet - the system's Uranus, added "
                    + "by the Outer Planets Mod. It has faint rings and an unusual family of moons: Polta "
                    + "and Priax share a single orbit, and Wal has a moon of its own, Tal. Like the other "
                    + "giants, Urlum has no surface.\n\n"
                    + "Its cold, deep atmosphere can be used for aerocapture, but at these speeds heating "
                    + "is severe and the margin for error is very small. Solar panels are almost useless "
                    + "this far out - a fraction of a per cent of their Kerbin output - so plan on RTGs." },
                { "polta",
                    "Polta is a moon of Urlum known for its striking swirls of grey, brown and turquoise. "
                    + "It shares its orbit with the smaller Priax, which sits at one of Polta's Lagrangian "
                    + "points, so the two travel together and never collide - a pair found nowhere else "
                    + "in the game.\n\n"
                    + "Polta is an airless, icy, heavily cratered body; its colouring hints at chemistry "
                    + "similar to the green haze of Tekto. Its gravity is modest, so landing and returning "
                    + "are manageable, and a visit is easy to combine with Priax." },
                { "priax",
                    "Priax is a small moon of Urlum that shares an orbit with Polta, holding a stable "
                    + "position at one of the larger moon's Lagrangian points. Its heavily cratered surface "
                    + "and very low density suggest a captured asteroid - surprising so far from the "
                    + "star.\n\n"
                    + "Gravity is weak, so landing is cheap, but the terrain is rough: pick the landing "
                    + "site carefully. Since Priax and Polta travel together, one mission can visit both." },
                { "wal",
                    "Wal is the largest and most distant of Urlum's moons, with slightly stronger gravity "
                    + "than Duna. A patchwork of dark rock and golden material and a great equatorial "
                    + "ridge give it the look of a walnut - hence the name. There is no atmosphere, so "
                    + "landings are made on engines.\n\n"
                    + "Wal has a moon of its own, Tal - the only moon of a moon in the game. One theory "
                    + "says the two were once a single body split by a giant impact, which would explain "
                    + "their shared golden colouring.\n\n"
                    + "With many biomes and its own moon to visit, Wal is one of the most rewarding stops "
                    + "in the Urlum system." },
                { "tal",
                    "Tal is a tiny moon of Wal - the only moon of a moon in the game, a great-grandchild "
                    + "of the star. Its shiny golden surface suggests ice mixed with metals, and its "
                    + "density is unusually high for its size.\n\n"
                    + "Tal's gravity is negligible and its sphere of influence small, so plan the encounter "
                    + "as a rendezvous. Landing and taking off cost almost nothing; with only two biomes it "
                    + "is a quick but memorable stop on the way to Wal." },
                { "neidon",
                    "Neidon is a deep blue ice giant, the ninth planet - the system's Neptune, from the "
                    + "Outer Planets Mod. It has two moons on strange orbits: Thatmo, which circles "
                    + "backwards on a steeply inclined path, and Nissee on a highly eccentric one. Like the "
                    + "other giants, Neidon has no surface.\n\n"
                    + "At this distance the sunlight is extremely weak - around a tenth of a per cent of "
                    + "what panels get at Kerbin - so RTGs are a must. Aerocapture in the deep atmosphere "
                    + "is possible, but heating is fierce and the margins are very small. Transfers from "
                    + "Kerbin take many years." },
                { "thatmo",
                    "Thatmo is the larger moon of Neidon and the system's Triton: an icy world on a "
                    + "retrograde, steeply inclined orbit, which makes it hard to reach, especially from "
                    + "Nissee. It has a very thin, frigid atmosphere, mostly nitrogen - it slows a falling "
                    + "craft a little, but parachutes will not deploy in it.\n\n"
                    + "The surface is mostly rolling icy plains crossed by north–south chains of slab-like "
                    + "mountains, with almost no craters - a sign of cryovolcanism that keeps repaving it. "
                    + "The landing is made on engines." },
                { "nissee",
                    "Nissee is the small outer moon of Neidon, the system's Nereid. Its orbit is highly "
                    + "eccentric and inclined, and it runs opposite to Thatmo's, so travelling between the "
                    + "two moons is expensive.\n\n"
                    + "Unlike most icy worlds this far out, Nissee is dense and rocky. Its beige uplands "
                    + "and white lowlands are scarred by craters gathered around the huge Maximus Crater. "
                    + "Gravity is a little lower than on Minmus, which makes landing easy, but ridges and "
                    + "valleys make roving slow." },
                { "plock",
                    "Plock is the outermost planet of the Outer Planets Mod - the system's Pluto. It is a "
                    + "small, cold, airless world of brownish plains and grey mountain ranges with "
                    + "surprisingly few craters, mutually locked with its large moon Karen. Like Pluto, "
                    + "it is in a 3 : 2 resonance with the ice giant inside its orbit, Neidon.\n\n"
                    + "Getting there takes enormous Δv and many years - round trips can exceed a century "
                    + "of game time. Sunlight is only a few hundredths of a per cent of Kerbin's, so solar "
                    + "panels are useless and RTGs are the only practical power source." },
                { "karen",
                    "Karen is Plock's large companion, the system's Charon. The two are locked face to "
                    + "face, so from Plock, Karen hangs still in the sky. Their densities are almost the "
                    + "same, so both are probably a mix of ice and light rock.\n\n"
                    + "Karen's surface ranges from flat light-grey plains to rust-coloured slopes and grey "
                    + "mountains, and it is far more cratered than Plock - a sign of little geological "
                    + "activity. The reddish tints may come from tholins, as on the real Charon. Low "
                    + "gravity makes landing easy, and a trip to Karen is a natural add-on to any Plock "
                    + "mission." },
            };
        }
    }
}
