using System.Collections.Generic;

namespace KerbNavigator.Domain.Atlas
{
    public static partial class BodyArticles
    {
        /// <summary>Статьи на испанском - перевод с английского. Названия тел - латиницей, как в игре.</summary>
        private static Dictionary<string, string> SpanishTexts()
        {
            return new Dictionary<string, string>
            {
                { "sun",
                    "Kerbol es la estrella en el centro del sistema: todos los planetas, lunas y asteroides "
                    + "orbitan, en última instancia, a su alrededor. El juego la llama simplemente el Sol; el "
                    + "nombre Kerbol (Kerbal + Sol) lo inventaron los jugadores y luego lo adoptaron los "
                    + "desarrolladores. Reúne casi toda la masa del sistema, y su esfera de influencia no "
                    + "tiene fin: una nave puede alejarse tanto como quiera, pero nunca escapar del todo.\n\n"
                    + "Aterrizar es imposible. Mucho antes de la superficie visible, el calor destruye todo "
                    + "lo que no está protegido, y bajo la superficie nada sobrevive. Un paso cercano es más "
                    + "un desafío que una misión: exige piezas resistentes al calor, escudos y mucho Δv. Una "
                    + "caída directa desde la órbita de Kerbin cuesta unos 8 km/s; una ruta bielíptica por "
                    + "un apoapsis lejano cuesta la mitad, pero tarda mucho más.\n\n"
                    + "En los vuelos de cada día, Kerbol importa por dos motivos. Alimenta los paneles "
                    + "solares, cuyo rendimiento cae con el cuadrado de la distancia: en Jool dan solo unos "
                    + "pocos por ciento de lo que dan en Kerbin, y más lejos son casi inútiles. Y una órbita "
                    + "alta alrededor de la estrella da el mayor multiplicador científico «en el espacio» de "
                    + "todo el sistema." },
                { "moho",
                    "Moho es el planeta más interior, el Mercurio del sistema: un pequeño mundo marrón sin "
                    + "atmósfera ni lunas. Su órbita es la más rápida del sistema y además está inclinada y "
                    + "alargada, así que una transferencia desde Kerbin lucha contra la diferencia de planos y "
                    + "contra una enorme velocidad de llegada. La débil gravedad de Moho apenas ayuda con el "
                    + "efecto Oberth, y frenar en órbita puede costar de tres a cuatro kilómetros y medio por "
                    + "segundo, mucho más que el aterrizaje. De los planetas del juego base, Moho es el más "
                    + "caro de alcanzar.\n\n"
                    + "La superficie es vieja y erosionada: tierras altas claras, cuencas bajas oscuras y "
                    + "muchos cráteres desgastados; las cumbres más altas rondan los 6,8 km. En el polo norte "
                    + "está el Mohole, un pozo de varios kilómetros de profundidad, famoso entre los "
                    + "jugadores, que se traga enteros a los módulos de aterrizaje descuidados.\n\n"
                    + "Moho gira muy despacio: el día y la noche duran semanas cada uno. La luz es muchas "
                    + "veces más fuerte que en Kerbin, lo que viene bien a los paneles de día, pero la larga "
                    + "noche hay que pasarla con baterías, pilas de combustible o RTG, y los taladros y "
                    + "motores pueden necesitar radiadores con el calor." },
                { "eve",
                    "Eve es el segundo planeta y el vecino más cercano de Kerbin, una Venus morada con una "
                    + "pequeña luna, Gilly. Su atmósfera es la más densa de todos los cuerpos rocosos del "
                    + "sistema: cinco veces la presión de Kerbin al nivel del mar y caliente, muy por encima "
                    + "de cien grados en la superficie. Llegar es barato y aterrizar fácil: el aire frena una "
                    + "nave que llega casi gratis (con escudo térmico) y los paracaídas funcionan de "
                    + "maravilla.\n\n"
                    + "Volver es otra historia. Eve tiene la mayor gravedad superficial de todos los "
                    + "planetas, y los motores cohete pierden buena parte de su empuje en el aire espeso junto "
                    + "al suelo; llegar a órbita desde el nivel del mar cuesta unos 8.000 m/s, más del doble "
                    + "que desde Kerbin. Muchas naves que van a Eve no están pensadas para volver. Despegar "
                    + "desde un lugar alto ayuda mucho: la cumbre más alta ronda los 7,5 km, donde el aire es "
                    + "bastante más ligero.\n\n"
                    + "El paisaje mezcla mares oscuros, continentes llanos y suaves dunas moradas salpicadas "
                    + "de cráteres. La superficie de Eve da el mayor multiplicador científico de aterrizaje "
                    + "del juego base, lo que tienta a muchos jugadores a enviar una sonda sin billete de "
                    + "vuelta." },
                { "gilly",
                    "Gilly es la única luna de Eve y el cuerpo más pequeño del sistema base: un asteroide "
                    + "capturado, oscuro y abultado, de unos 26 km de ancho. Su gravedad es tan débil que el "
                    + "salto de un kerbal dura minutos, y basta la mochila EVA para llegar a órbita y "
                    + "volver.\n\n"
                    + "Su diminuta esfera de influencia hace difícil acertar a Gilly con una sola maniobra "
                    + "desde la órbita baja de Eve, y su órbita es excéntrica e inclinada. Es más fácil hacer "
                    + "un encuentro con Gilly como si fuera una nave.\n\n"
                    + "Aterrizar apenas cuesta Δv, pero pide mano suave: pendientes empinadas, forma "
                    + "irregular y rotación rápida hacen que una nave rebote o vuelque con facilidad, así "
                    + "que el empuje fino, el RCS y el SAS son tus amigos. Gilly es un sitio excelente para "
                    + "la minería -incluso un cisterna muy cargado despega- y una parada cómoda en el regreso "
                    + "desde Eve." },
                { "kerbin",
                    "Kerbin es el mundo natal de los kerbals y la sede del Centro Espacial: la Tierra del "
                    + "juego. Los océanos cubren cerca de la mitad del planeta; la tierra es un mosaico de "
                    + "praderas, tierras altas, desiertos, tierras baldías, montañas y hielo polar. La cumbre "
                    + "más alta ronda los 6,8 km. Kerbin tiene dos lunas: la gran Mun gris y el pequeño "
                    + "Minmus verde menta.\n\n"
                    + "Llegar a órbita baja cuesta unos 3.400 m/s y es el primer gran hito de todo programa "
                    + "espacial; a los jugadores les gusta decir que la órbita es medio camino a cualquier "
                    + "parte. El aire es respirable y tiene oxígeno para los motores a reacción, y es lo "
                    + "bastante denso para aterrizar en paracaídas en tierra o en el agua y para el "
                    + "aerofrenado de vuelta a casa: un periapsis de unos 30 km suele capturar una nave que "
                    + "regresa.\n\n"
                    + "Los multiplicadores científicos aquí son los más bajos del sistema, pero cada "
                    + "edificio, la pista y la plataforma de lanzamiento del Centro Espacial cuentan como "
                    + "minibiomas propios, una fuente práctica de ciencia temprana en el modo carrera." },
                { "mun",
                    "La Mun es la luna mayor de Kerbin y casi siempre el primer mundo que visita un programa "
                    + "espacial novato: la equivalente de nuestra Luna. Es gris, sin aire y cubierta de "
                    + "cráteres de todos los tamaños, con cañones y tierras altas que superan los 7 km. Sin "
                    + "atmósfera, los paracaídas no sirven: cada aterrizaje se hace con motores.\n\n"
                    + "Su órbita es circular y está justo en el plano ecuatorial de Kerbin, lo que la hace "
                    + "fácil de alcanzar -unos 860 m/s desde la órbita baja de Kerbin- y una referencia "
                    + "práctica para la inclinación de otros satélites. La Mun tiene rotación sincrónica: "
                    + "siempre muestra la misma cara a Kerbin.\n\n"
                    + "La Mun tiene más biomas que cualquier otro cuerpo del juego base -diecisiete, entre "
                    + "ellos varios cráteres y cuencas con nombre-, así que, junto con Minmus, es la fuente "
                    + "principal de ciencia al principio y a mitad de partida. Los exploradores atentos "
                    + "hablan también de unos cuantos objetos extraños, de aspecto artificial, ocultos en su "
                    + "superficie." },
                { "minmus",
                    "Minmus es la pequeña luna exterior de Kerbin, una bola pálida color menta de hielo y "
                    + "cristal. Cuesta un poco más llegar que a la Mun, porque su órbita está lejos e "
                    + "inclinada unos seis grados, pero su gravedad es tan débil que aterrizar y despegar de "
                    + "nuevo cuesta muy poco.\n\n"
                    + "Lo más conocido son sus llanuras, los flats: superficies perfectamente planas, "
                    + "probablemente antiguos lagos helados, algunos de los lugares de aterrizaje más fáciles "
                    + "del juego. Entre ellas se alzan laderas, tierras altas y mesetas de hasta unos 5,7 km; "
                    + "en lo alto de las mesetas más altas la navball aún puede creer que la nave está «en "
                    + "órbita», así que cámbiala a modo superficie antes de tocar el suelo.\n\n"
                    + "Nueve biomas y multiplicadores algo mejores que los de la Mun hacen de Minmus una "
                    + "parada favorita para la ciencia temprana, y su baja gravedad lo hace ideal para una "
                    + "base minera y de repostaje. Cuidado al volver: Minmus orbita tan alto que una maniobra "
                    + "descuidada puede sacar a una nave de la esfera de influencia de Kerbin." },
                { "duna",
                    "Duna es el cuarto planeta y el Marte del juego: un mundo rojo óxido con casquetes "
                    + "polares blancos y una gran luna, Ike. Su órbita está casi en el plano de Kerbin, lo que "
                    + "la convierte en uno de los destinos interplanetarios más fáciles y populares; las "
                    + "ventanas de transferencia se abren más o menos cada dos años kerbales.\n\n"
                    + "La atmósfera es tenue: alrededor de una quinceava parte de la presión de Kerbin al "
                    + "nivel del mar. Basta para el aerofrenado y la aerocaptura, y los paracaídas se abren, "
                    + "pero por sí solos no frenan un módulo pesado hasta una velocidad segura: planifica un "
                    + "descenso final con motores, sobre todo en tierras altas. Las llanuras bajas y oscuras "
                    + "son los lugares más suaves para aterrizar; las montañas superan los 8 km.\n\n"
                    + "Duna tiene catorce biomas -cañones, cuencas, cráteres y amplios casquetes de hielo- y "
                    + "algunas anomalías curiosas para los exploradores. Usando la atmósfera para frenar, un "
                    + "viaje de ida y vuelta desde la órbita baja de Kerbin a la órbita de Duna cuesta solo "
                    + "unos 1.700 m/s." },
                { "ike",
                    "Ike es la única luna de Duna, una roca gris oscura sin aire. Es inusualmente grande "
                    + "para su planeta -cerca del seis por ciento de la masa de Duna- y ambos tienen rotación "
                    + "sincrónica mutua, como Plutón y Caronte: Ike permanece casi inmóvil en el cielo de "
                    + "Duna, y cada uno muestra siempre la misma cara al otro.\n\n"
                    + "Su gran esfera de influencia hace bastante probable un encuentro camino de Duna; se "
                    + "puede aprovechar para una asistencia gravitatoria o como parada extra barata. De la "
                    + "órbita baja de Duna a la órbita baja de Ike hay unos 435 m/s.\n\n"
                    + "El terreno es extremadamente abrupto: entre los valles más bajos y las cumbres más "
                    + "altas hay más de 12 km, con pendientes empinadas por todas partes y casi ningún "
                    + "cráter. El fondo de los valles es el lugar más seguro para aterrizar. Una órbita "
                    + "estacionaria alrededor de Ike es imposible -quedaría fuera de su esfera de "
                    + "influencia-, pero desde una órbita estacionaria de Duna, Ike parece casi inmóvil." },
                { "dres",
                    "Dres es un planeta enano gris entre Duna y Jool, la Ceres del juego. No tiene atmósfera "
                    + "ni lunas, pero lo rodea un anillo disperso de pequeños asteroides. Su órbita está "
                    + "inclinada y es notablemente excéntrica, así que las transferencias cuestan más de lo "
                    + "que sugiere su posición; de todos los planetas, es el de gravedad más débil.\n\n"
                    + "La superficie es rocosa y cubierta de escombros como la de la Mun, con manchas que "
                    + "parecen hielo. El rasgo más notable es el Cañón de Dres, una hendidura de varios "
                    + "kilómetros de profundidad justo al sur del ecuador; los puntos más altos rondan los "
                    + "5,7 km. Los cráteres son numerosos pero pequeños.\n\n"
                    + "En la comunidad, Dres es famoso como el lugar más aburrido del sistema o, según un "
                    + "viejo chiste, como un lugar que no existe. A cambio ofrece multiplicadores científicos "
                    + "nuevos, un aterrizaje barato y un rincón tranquilo para una base duradera." },
                { "jool",
                    "Jool es el gigante gaseoso verde del sistema: el Júpiter del juego y, tras la estrella, "
                    + "el cuerpo más grande y masivo. No tiene superficie sólida: una nave que se hunde en él "
                    + "queda aplastada y destruida. Su gravedad encarece las maniobras cerca de Jool, pero esa "
                    + "misma gravedad lo convierte en una potente honda gravitatoria.\n\n"
                    + "La atmósfera es profunda, fría y muy densa en las capas bajas. Sirve para la "
                    + "aerocaptura a la llegada -con escudo térmico y un periapsis bien elegido, unos 155 km "
                    + "para una transferencia desde Kerbin- y los paracaídas funcionan bien en ella, pero "
                    + "nada vuelve de las profundidades.\n\n"
                    + "Lo que hace de Jool un destino favorito es su familia de cinco lunas: el mundo "
                    + "oceánico Laythe, la helada Vall, la enorme Tylo sin aire y los pequeños asteroides "
                    + "capturados Bop y Pol. Un sobrevuelo de Tylo o Laythe ahorra mucho combustible al "
                    + "entrar o salir del sistema. Los paneles solares aquí dan solo unos pocos por ciento de "
                    + "su rendimiento en Kerbin: lleva RTG o muchos paneles." },
                { "laythe",
                    "Laythe es la más interior de las lunas de Jool y la única luna del sistema base con "
                    + "atmósfera, y esa atmósfera contiene oxígeno: los motores a reacción y los aviones "
                    + "espaciales funcionan aquí como en Kerbin. Casi toda la superficie es un océano salado; "
                    + "la tierra son islas dispersas de arena y roca, entre ellas un archipiélago en forma de "
                    + "anillo que parece la cicatriz de un impacto enorme.\n\n"
                    + "El aire es más ligero que el de Kerbin, pero lo bastante cálido para tener agua "
                    + "líquida cerca del ecuador, probablemente gracias al calentamiento por mareas de Jool. "
                    + "El aerofrenado y el aterrizaje en paracaídas funcionan; volver a órbita cuesta unos "
                    + "2.900 m/s.\n\n"
                    + "Laythe tiene rotación sincrónica con Jool y es la más rica en ciencia de sus lunas. "
                    + "Con aire, mares e islas, es el lugar de aterrizaje más popular del sistema de Jool "
                    + "para expediciones largas, y el mejor sitio para pilotar un avión lejos de casa." },
                { "vall",
                    "Vall es la segunda de las grandes lunas de Jool, un mundo helado al estilo de Europa. "
                    + "No tiene atmósfera, y su superficie blanco azulada tiene sorprendentemente pocos "
                    + "cráteres: tierras bajas onduladas cortadas por crestas montañosas y restos gastados de "
                    + "estructuras circulares, señal de un hielo que se mueve despacio y renueva la "
                    + "superficie.\n\n"
                    + "Casi no hay zonas realmente llanas y las montañas llegan a unos 8 km, así que el "
                    + "aterrizaje exige cuidado y mirar bien el terreno. Bajar a Vall y volver es bastante "
                    + "más difícil que un viaje parecido a la Mun: la gravedad es mayor y no hay aire para "
                    + "frenar.\n\n"
                    + "Vall tiene rotación sincrónica con Jool. Con Laythe y Tylo forma una cadena cuyos "
                    + "periodos orbitales guardan la proporción 1 : 2 : 4, como Ío, Europa y Ganímedes en "
                    + "Júpiter, de modo que las transferencias entre estas lunas se repiten a intervalos "
                    + "regulares." },
                { "tylo",
                    "Tylo es la luna más grande de Jool -tan ancha como Kerbin- y el cuerpo más grande del "
                    + "sistema sin atmósfera. Su gravedad es de unas ocho décimas de la de Kerbin, así que "
                    + "todo el aterrizaje se hace con motores y volver a órbita cuesta bastante más de "
                    + "2 km/s. Junto con Eve y Moho, Tylo es uno de los aterrizajes más difíciles del juego "
                    + "base.\n\n"
                    + "Su superficie rocosa y clara tiene menos cráteres que la Mun, con varios grandes "
                    + "cráteres con nombre y cumbres de más de 11 km. Tylo tiene rotación sincrónica con "
                    + "Jool.\n\n"
                    + "Lo que a Tylo le falta de aire lo compensa con gravedad: un sobrevuelo cercano es la "
                    + "forma más barata de frenar en el sistema de Jool o de salir de él. Su superficie y su "
                    + "órbita dan además algunos de los multiplicadores científicos más altos del juego." },
                { "bop",
                    "Bop es una pequeña luna abultada de Jool, casi seguro un asteroide capturado: parduzca "
                    + "e irregular, muy parecida a Gilly. Su órbita es excéntrica e inclinada y su gravedad "
                    + "débil, así que, como en Minmus, aterrizar y despegar es barato.\n\n"
                    + "La superficie es casi toda montaña, con muy pocos lugares llanos, y Bop tiene la "
                    + "cumbre más alta del sistema base: unos 21,8 km sobre el nivel cero, tan alta como el "
                    + "Monte Olimpo de Marte. Tenlo en cuenta al elegir una órbita «baja»: todo lo que esté "
                    + "por debajo de 22 km puede chocar con el suelo. Un gran cráter de borde claro domina el "
                    + "hemisferio norte.\n\n"
                    + "Gracias a su baja gravedad, Bop es un punto de repostaje cómodo en la parte exterior "
                    + "del sistema de Jool." },
                { "pol",
                    "Pol es la luna más pequeña de Jool, un asteroide capturado amarillento en una órbita "
                    + "alta, inclinada y excéntrica. Su superficie está arrugada con crestas puntiagudas, "
                    + "valles en forma de cuenco y acantilados de hasta unos 4 km: los astrónomos kerbales la "
                    + "confundieron mucho tiempo con un grano de polen en sus telescopios, de ahí su "
                    + "nombre.\n\n"
                    + "La gravedad de Pol es la segunda más débil del sistema base tras la de Gilly -un "
                    + "módulo de aterrizaje se arregla solo con RCS-, pero su diminuta esfera de influencia "
                    + "y su terreno abrupto la siguen haciendo un objetivo complicado. Pol tiene rotación "
                    + "sincrónica con Jool.\n\n"
                    + "Su órbita alta y su baja gravedad hacen de Pol un buen lugar para extraer mineral para "
                    + "un depósito de combustible en órbita alta de Jool." },
                { "eeloo",
                    "Eeloo es un pequeño planeta enano helado: en el juego base, el cuerpo más lejano del "
                    + "sistema, con una órbita como la de Plutón y una superficie como la de Europa. Un hielo "
                    + "liso gris blanquecino está surcado por cañones profundos que dejan ver roca parduzca; "
                    + "hay pocos cráteres y los puntos más altos apenas llegan a unos 3,9 km. La gravedad es "
                    + "solo un poco mayor que en la Mun y no hay atmósfera.\n\n"
                    + "En el juego base, la órbita de Eeloo es lejana, excéntrica e inclinada, y durante "
                    + "parte de su largo año se acerca a la estrella más que Jool. Las misiones son largas, "
                    + "los encuentros difíciles y la luz es solo unos pocos por ciento de la de Kerbin, así "
                    + "que los RTG son la fuente de energía habitual.\n\n"
                    + "Con Outer Planets Mod, Eeloo ya no orbita la estrella: el mod lo convierte en luna de "
                    + "Sarnus. Esto coincide con un viejo plan de los desarrolladores, que en su día "
                    + "pensaron hacer de Eeloo la luna de un segundo gigante gaseoso." },
                { "sarnus",
                    "Sarnus es un gigante gaseoso con anillos, el séptimo planeta y el primer mundo añadido "
                    + "por Outer Planets Mod: el Saturno del sistema. Es algo más pequeño que Jool, lo que lo "
                    + "convierte en el tercer cuerpo más grande del sistema, y es famoso por sus anchos "
                    + "anillos. Como Jool, no tiene superficie: una nave que se hunde demasiado queda "
                    + "destruida.\n\n"
                    + "La atmósfera es profunda y fría; a unos 140 km sobre el nivel cero la presión ya "
                    + "iguala la del nivel del mar en Kerbin. La aerocaptura es posible pero implacable: la "
                    + "velocidad de llegada es alta y el calentamiento feroz, así que solo sobrevive una nave "
                    + "bien protegida con un periapsis elegido con precisión. Los paracaídas funcionan en "
                    + "este aire.\n\n"
                    + "Sarnus tiene cinco lunas: la diminuta pastora de los anillos Hale, la ovalada Ovok, "
                    + "Eeloo (traída aquí desde su órbita original), la gran Slate rocosa y Tekto bajo su "
                    + "densa atmósfera verde. La distancia a Kerbin hace que cada misión sea larga y cara." },
                { "hale",
                    "Hale es la luna más interior de Sarnus y uno de los cuerpos más pequeños del sistema: "
                    + "una lunita de unos 12 km de ancho. Orbita dentro de un hueco de los anillos de Sarnus "
                    + "y lo mantiene despejado, como las lunas pastoras de Saturno, y da la vuelta a Sarnus "
                    + "más rápido de lo que el planeta gira sobre sí mismo.\n\n"
                    + "Su gravedad es una fracción ínfima de la de Kerbin: caminar no es práctico y hay que "
                    + "moverse con la mochila. Su diminuta esfera de influencia y su alta velocidad orbital "
                    + "muy cerca de Sarnus hacen difícil planear un encuentro: haz un encuentro con Hale como "
                    + "si fuera una nave.\n\n"
                    + "Una vez allí, aterrizar y despegar es casi gratis, y el terreno, donde acantilados y "
                    + "llanuras intercambian sus papeles al girar, da para una exploración insólita. Junto "
                    + "con Bop, la luna de Jool, el nombre remite al cometa Hale-Bopp." },
                { "ovok",
                    "Ovok es la segunda luna de Sarnus, un pequeño cuerpo con forma de huevo justo fuera de "
                    + "los anillos. Su forma alargada probablemente se debe a las mareas de Sarnus, y su "
                    + "densidad muy baja indica que está hecho casi por completo de hielo de agua; tiene la "
                    + "gravedad superficial más débil de todo el sistema. Ovok tiene rotación sincrónica con "
                    + "Sarnus.\n\n"
                    + "Con casi nada de gravedad, el aterrizaje es barato pero delicado: acércate despacio y "
                    + "cuenta con rebotar. Como Hale, Ovok es difícil de alcanzar por su diminuta esfera de "
                    + "influencia: un encuentro funciona mejor que una intercepción directa." },
                { "slate",
                    "Slate es la luna más grande de Sarnus: un mundo rocoso gris algo más pequeño que "
                    + "Kerbin, sin atmósfera. Gracias a su masa, un encuentro con Slate es fácil de preparar "
                    + "dentro del sistema de Sarnus.\n\n"
                    + "Su superficie cuenta una historia desconcertante: cráteres típicos de una luna sin aire "
                    + "conviven con lechos de lagos secos y valles que parecen tallados bajo una atmósfera "
                    + "densa, que Slate parece haber perdido. Incluso hay indicios de un volcán quizá todavía "
                    + "activo.\n\n"
                    + "Sin aire, todo el aterrizaje se hace con motores y volver a órbita es caro: revisa el "
                    + "valor de ascenso de arriba antes de enviar una tripulación. A cambio, Slate tiene "
                    + "muchísimos biomas para la ciencia." },
                { "tekto",
                    "Tekto es la luna más lejana de Sarnus y el Titán del sistema: un pequeño mundo de baja "
                    + "gravedad bajo una densa atmósfera verdosa, con lagos y mares de hidrocarburos "
                    + "líquidos. Su órbita alta e inclinada hace que el viaje sea largo incluso dentro del "
                    + "sistema de Sarnus.\n\n"
                    + "En la superficie el aire es más denso que en Kerbin y llega muy alto, así que el "
                    + "aerofrenado y los paracaídas abaratan el aterrizaje: una sonda pequeña puede llegar al "
                    + "suelo casi sin combustible. Subir de vuelta es más difícil, porque el ascenso tiene que "
                    + "atravesar todo ese aire.\n\n"
                    + "Un terreno variado y sus mares dan a Tekto muchísimos biomas: es uno de los objetivos "
                    + "científicos más ricos del sistema exterior." },
                { "urlum",
                    "Urlum es un gigante helado de un azul verdoso pálido, el octavo planeta: el Urano del "
                    + "sistema, añadido por Outer Planets Mod. Tiene anillos tenues y una familia de lunas "
                    + "poco común: Polta y Priax comparten una misma órbita, y Wal tiene su propia luna, Tal. "
                    + "Como los demás gigantes, Urlum no tiene superficie.\n\n"
                    + "Su atmósfera fría y profunda sirve para la aerocaptura, pero a estas velocidades el "
                    + "calentamiento es fuerte y el margen de error muy pequeño. Los paneles solares son casi "
                    + "inútiles tan lejos -una fracción de un por ciento de su rendimiento en Kerbin-, así "
                    + "que cuenta con RTG." },
                { "polta",
                    "Polta es una luna de Urlum conocida por sus llamativos remolinos grises, marrones y "
                    + "turquesa. Comparte órbita con la pequeña Priax, situada en uno de los puntos de "
                    + "Lagrange de Polta, así que viajan juntas y nunca chocan: una pareja que no existe en "
                    + "ningún otro lugar del juego.\n\n"
                    + "Polta es un cuerpo helado, sin aire y lleno de cráteres; su color sugiere una química "
                    + "parecida a la bruma verde de Tekto. Su gravedad es moderada, así que aterrizar y "
                    + "volver es asumible, y la visita se combina fácilmente con Priax." },
                { "priax",
                    "Priax es una pequeña luna de Urlum que comparte órbita con Polta y se mantiene estable "
                    + "en uno de los puntos de Lagrange de la luna mayor. Su superficie llena de cráteres y su "
                    + "densidad muy baja apuntan a un asteroide capturado, algo sorprendente tan lejos de la "
                    + "estrella.\n\n"
                    + "La gravedad es débil y el aterrizaje barato, pero el terreno es abrupto: elige con "
                    + "cuidado el sitio. Como Priax y Polta viajan juntas, una sola misión puede visitar "
                    + "ambas." },
                { "wal",
                    "Wal es la mayor y más lejana de las lunas de Urlum, con una gravedad algo mayor que la "
                    + "de Duna. Un mosaico de roca oscura y material dorado y una gran cresta ecuatorial le "
                    + "dan aspecto de nuez -walnut en inglés-, de ahí su nombre. No tiene atmósfera: se "
                    + "aterriza con motores.\n\n"
                    + "Wal tiene su propia luna, Tal, la única luna de una luna del juego. Según una teoría, "
                    + "ambas fueron un solo cuerpo partido por un impacto gigante, lo que explicaría su color "
                    + "dorado común.\n\n"
                    + "Con muchos biomas y una luna propia que visitar, Wal es una de las paradas más "
                    + "provechosas del sistema de Urlum." },
                { "tal",
                    "Tal es una diminuta luna de Wal, la única luna de una luna del juego: bisnieta de la "
                    + "estrella. Su superficie dorada y brillante sugiere hielo mezclado con metales, y su "
                    + "densidad es inusualmente alta para su tamaño.\n\n"
                    + "La gravedad de Tal es despreciable y su esfera de influencia pequeña, así que planea "
                    + "el encuentro como una cita. Aterrizar y despegar no cuesta casi nada; con solo dos "
                    + "biomas, es una parada breve pero memorable camino de Wal." },
                { "neidon",
                    "Neidon es un gigante helado de azul profundo, el noveno planeta: el Neptuno del "
                    + "sistema, de Outer Planets Mod. Tiene dos lunas de órbitas extrañas: Thatmo, que gira "
                    + "en sentido contrario en una órbita muy inclinada, y Nissee en una muy excéntrica. Como "
                    + "los demás gigantes, Neidon no tiene superficie.\n\n"
                    + "A esta distancia la luz es extremadamente débil -alrededor de una décima de por ciento "
                    + "de lo que reciben los paneles en Kerbin-, así que los RTG son imprescindibles. La "
                    + "aerocaptura en su atmósfera profunda es posible, pero el calentamiento es feroz y los "
                    + "márgenes muy estrechos. Las transferencias desde Kerbin duran muchos años." },
                { "thatmo",
                    "Thatmo es la luna mayor de Neidon y el Tritón del sistema: un mundo helado en una "
                    + "órbita retrógrada y muy inclinada, lo que lo hace difícil de alcanzar, sobre todo desde "
                    + "Nissee. Tiene una atmósfera muy tenue y gélida, sobre todo de nitrógeno: frena un poco "
                    + "a una nave que cae, pero los paracaídas no se despliegan en ella.\n\n"
                    + "La superficie son sobre todo llanuras heladas onduladas atravesadas por cadenas de "
                    + "montañas en losa de norte a sur, casi sin cráteres: señal de un criovulcanismo que la "
                    + "renueva. Se aterriza con motores." },
                { "nissee",
                    "Nissee es la pequeña luna exterior de Neidon, la Nereida del sistema. Su órbita es muy "
                    + "excéntrica e inclinada y va en sentido contrario a la de Thatmo, así que viajar entre "
                    + "las dos lunas es caro.\n\n"
                    + "A diferencia de la mayoría de mundos helados tan lejanos, Nissee es denso y rocoso. "
                    + "Sus tierras altas beige y sus tierras bajas blancas están marcadas por cráteres "
                    + "agrupados alrededor del enorme cráter Maximus. La gravedad es algo menor que en "
                    + "Minmus, lo que facilita el aterrizaje, pero crestas y valles hacen lento el avance "
                    + "en rover." },
                { "plock",
                    "Plock es el planeta más lejano de Outer Planets Mod: el Plutón del sistema. Un mundo "
                    + "pequeño, frío y sin aire, de llanuras parduzcas y cordilleras grises, con "
                    + "sorprendentemente pocos cráteres, en rotación sincrónica mutua con su gran luna "
                    + "Karen. Como Plutón, está en resonancia 3 : 2 con el gigante helado interior a su "
                    + "órbita, Neidon.\n\n"
                    + "Llegar exige un Δv enorme y muchos años: un viaje de ida y vuelta puede superar un "
                    + "siglo de tiempo de juego. La luz es solo unas centésimas de por ciento de la de "
                    + "Kerbin, así que los paneles solares no sirven y los RTG son la única fuente de energía "
                    + "práctica." },
                { "karen",
                    "Karen es la gran compañera de Plock, el Caronte del sistema. Ambas se miran siempre de "
                    + "frente, así que desde Plock Karen permanece inmóvil en el cielo. Sus densidades son "
                    + "casi iguales, por lo que ambas son probablemente una mezcla de hielo y roca ligera.\n\n"
                    + "La superficie de Karen va de llanuras planas gris claro a laderas color óxido y "
                    + "montañas grises, y tiene muchos más cráteres que Plock, señal de poca actividad "
                    + "geológica. Los tonos rojizos pueden deberse a tolinas, como en el Caronte real. La "
                    + "baja gravedad facilita el aterrizaje, y una visita a Karen completa con naturalidad "
                    + "cualquier misión a Plock." },
            };
        }
    }
}
