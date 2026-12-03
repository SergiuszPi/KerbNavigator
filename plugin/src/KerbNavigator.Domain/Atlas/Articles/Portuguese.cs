using System.Collections.Generic;

namespace KerbNavigator.Domain.Atlas
{
    public static partial class BodyArticles
    {
        /// <summary>
        /// Статьи на португальском - перевод с английского, бразильский вариант: игра знает
        /// именно его (pt-br). Названия тел - латиницей, как в игре.
        /// </summary>
        private static Dictionary<string, string> PortugueseTexts()
        {
            return new Dictionary<string, string>
            {
                { "sun",
                    "Kerbol é a estrela no centro do sistema: todos os planetas, luas e asteroides orbitam, "
                    + "em última análise, ao seu redor. O jogo a chama simplesmente de Sol; o nome Kerbol "
                    + "(Kerbal + Sol) foi inventado pelos jogadores e depois adotado pelos desenvolvedores. "
                    + "Ela concentra quase toda a massa do sistema, e sua esfera de influência não tem fim: "
                    + "uma nave pode subir o quanto quiser, mas nunca escapar de verdade.\n\n"
                    + "Pousar é impossível. Muito antes da superfície visível, o calor destrói tudo o que não "
                    + "está protegido, e abaixo da superfície nada sobrevive. Uma passagem próxima é mais um "
                    + "desafio do que uma missão: exige peças resistentes ao calor, escudos e muito Δv. Uma "
                    + "queda direta a partir da órbita de Kerbin custa cerca de 8 km/s; uma rota bielíptica "
                    + "por um apoastro distante custa a metade, mas leva muito mais tempo.\n\n"
                    + "No dia a dia, Kerbol importa de duas formas. Ele alimenta os painéis solares, cujo "
                    + "rendimento cai com o quadrado da distância: em Jool eles dão só alguns por cento do "
                    + "que dão em Kerbin, e mais longe são quase inúteis. E uma órbita alta ao redor da "
                    + "estrela dá o maior multiplicador científico “no espaço” de todo o sistema." },
                { "moho",
                    "Moho é o planeta mais interno, o Mercúrio do sistema: um pequeno mundo marrom sem "
                    + "atmosfera nem luas. Sua órbita é a mais rápida do sistema e, além disso, inclinada e "
                    + "alongada, então uma transferência a partir de Kerbin luta contra a diferença de planos "
                    + "e contra uma enorme velocidade de chegada. A gravidade fraca de Moho ajuda pouco com "
                    + "o efeito Oberth, e frear em órbita pode custar de três a quatro quilômetros e meio "
                    + "por segundo - muito mais que o pouso. Entre os planetas do jogo base, Moho é o mais "
                    + "caro de alcançar.\n\n"
                    + "A superfície é antiga e desgastada: planaltos claros, bacias baixas escuras e muitas "
                    + "crateras erodidas; os picos mais altos chegam a cerca de 6,8 km. No polo norte fica o "
                    + "Mohole, um poço com vários quilômetros de profundidade, famoso entre os jogadores, "
                    + "que engole inteiros os módulos de pouso descuidados.\n\n"
                    + "Moho gira muito devagar: o dia e a noite duram semanas cada um. A luz é muitas vezes "
                    + "mais forte que em Kerbin, o que ajuda os painéis de dia, mas a longa noite precisa ser "
                    + "atravessada com baterias, células de combustível ou RTGs, e brocas e motores podem "
                    + "precisar de radiadores no calor." },
                { "eve",
                    "Eve é o segundo planeta e o vizinho mais próximo de Kerbin, uma Vênus roxa com uma "
                    + "pequena lua, Gilly. Sua atmosfera é a mais densa de todos os corpos rochosos do "
                    + "sistema: cinco vezes a pressão de Kerbin ao nível do mar e quente, bem acima de cem "
                    + "graus na superfície. Chegar é barato e pousar é fácil: o ar freia uma nave que chega "
                    + "quase de graça (com escudo térmico), e os paraquedas funcionam muito bem.\n\n"
                    + "Voltar é outra história. Eve tem a maior gravidade superficial de todos os planetas, e "
                    + "os motores de foguete perdem boa parte do empuxo no ar espesso perto do solo; chegar "
                    + "à órbita a partir do nível do mar custa cerca de 8.000 m/s, mais que o dobro de "
                    + "Kerbin. Muitas naves enviadas a Eve não foram feitas para voltar. Decolar de um ponto "
                    + "alto ajuda muito: o pico mais alto chega a cerca de 7,5 km, onde o ar é bem mais "
                    + "rarefeito.\n\n"
                    + "A paisagem mistura mares escuros, continentes planos e suaves dunas roxas cheias de "
                    + "crateras. A superfície de Eve dá o maior multiplicador científico de pouso do jogo "
                    + "base, o que tenta muitos jogadores a mandar para lá uma sonda só de ida." },
                { "gilly",
                    "Gilly é a única lua de Eve e o menor corpo do sistema base: um asteroide capturado, "
                    + "escuro e irregular, com cerca de 26 km de largura. Sua gravidade é tão fraca que o "
                    + "pulo de um kerbal dura minutos, e a mochila de EVA sozinha basta para chegar à órbita "
                    + "e voltar.\n\n"
                    + "A minúscula esfera de influência torna Gilly difícil de acertar com uma única manobra "
                    + "a partir da órbita baixa de Eve, e sua órbita é excêntrica e inclinada. É mais fácil "
                    + "fazer um encontro com Gilly como se fosse uma nave.\n\n"
                    + "Pousar quase não custa Δv, mas pede mão leve: encostas íngremes, forma irregular e "
                    + "rotação rápida fazem uma nave quicar ou tombar com facilidade, então empuxo fino, RCS "
                    + "e SAS são seus amigos. Gilly é um ótimo local de mineração - até um tanque bem "
                    + "carregado decola - e uma parada conveniente na volta de Eve." },
                { "kerbin",
                    "Kerbin é o planeta natal dos kerbals e a sede do Centro Espacial: a Terra do jogo. Os "
                    + "oceanos cobrem cerca de metade do planeta; a terra é uma colcha de retalhos de campos, "
                    + "planaltos, desertos, terras áridas, montanhas e gelo polar. O pico mais alto chega a "
                    + "cerca de 6,8 km. Kerbin tem duas luas: a grande Mun cinzenta e o pequeno Minmus verde "
                    + "menta.\n\n"
                    + "Chegar à órbita baixa custa cerca de 3.400 m/s e é o primeiro grande marco de todo "
                    + "programa espacial; os jogadores gostam de dizer que a órbita é meio caminho para "
                    + "qualquer lugar. O ar é respirável, tem oxigênio para motores a jato e é denso o "
                    + "bastante para pousar de paraquedas em terra ou na água e para a aerofrenagem na volta "
                    + "para casa - um periastro em torno de 30 km costuma capturar uma nave que retorna.\n\n"
                    + "Os multiplicadores científicos aqui são os mais baixos do sistema, mas cada prédio, a "
                    + "pista e a plataforma de lançamento do Centro Espacial contam como minibiomas "
                    + "próprios - uma fonte prática de ciência no começo do modo carreira." },
                { "mun",
                    "A Mun é a lua maior de Kerbin e quase sempre o primeiro mundo que um programa espacial "
                    + "iniciante visita - o equivalente da nossa Lua. É cinzenta, sem ar e coberta de "
                    + "crateras de todos os tamanhos, com cânions e planaltos acima de 7 km. Sem atmosfera, "
                    + "os paraquedas não servem: todo pouso é feito com motores.\n\n"
                    + "Sua órbita é circular e fica exatamente no plano equatorial de Kerbin, o que a torna "
                    + "fácil de alcançar - cerca de 860 m/s a partir da órbita baixa de Kerbin - e uma "
                    + "referência prática para a inclinação de outros satélites. A Mun tem rotação "
                    + "sincronizada: mostra sempre a mesma face para Kerbin.\n\n"
                    + "A Mun tem mais biomas que qualquer outro corpo do jogo base - dezessete, entre eles "
                    + "várias crateras e bacias com nome -, então, junto com Minmus, é a principal fonte de "
                    + "ciência no começo e no meio do jogo. Exploradores atentos também falam de alguns "
                    + "objetos estranhos, de aparência artificial, escondidos em sua superfície." },
                { "minmus",
                    "Minmus é a pequena lua externa de Kerbin, uma bola pálida cor de menta feita de gelo e "
                    + "cristal. Custa um pouco mais chegar lá do que à Mun, porque sua órbita é distante e "
                    + "inclinada cerca de seis graus, mas sua gravidade é tão fraca que pousar e decolar de "
                    + "novo custa muito pouco.\n\n"
                    + "Seus traços mais conhecidos são os flats - planícies perfeitamente planas, "
                    + "provavelmente antigos lagos congelados -, alguns dos locais de pouso mais fáceis do "
                    + "jogo. Entre eles se erguem encostas, planaltos e mesas de até cerca de 5,7 km; no topo "
                    + "das mesas mais altas a navball ainda pode achar que a nave está “em órbita”, então "
                    + "mude-a para o modo superfície antes de tocar o solo.\n\n"
                    + "Nove biomas e multiplicadores um pouco melhores que os da Mun fazem de Minmus uma "
                    + "parada favorita para a ciência inicial, e a baixa gravidade a torna ideal para uma "
                    + "base de mineração e reabastecimento. Cuidado na volta: Minmus orbita tão alto que uma "
                    + "manobra descuidada pode jogar uma nave para fora da esfera de influência de Kerbin." },
                { "duna",
                    "Duna é o quarto planeta e o Marte do jogo: um mundo vermelho-ferrugem com calotas "
                    + "polares brancas e uma grande lua, Ike. Sua órbita fica quase no plano de Kerbin, o que "
                    + "a torna um dos destinos interplanetários mais fáceis e populares; as janelas de "
                    + "transferência se abrem mais ou menos a cada dois anos kerbais.\n\n"
                    + "A atmosfera é rarefeita - cerca de um quinze avos da pressão de Kerbin ao nível do "
                    + "mar. Basta para aerofrenagem e aerocaptura, e os paraquedas abrem, mas sozinhos não "
                    + "freiam um módulo pesado até uma velocidade segura: planeje uma descida final com "
                    + "motores, sobretudo em planaltos. As planícies baixas e escuras são os lugares mais "
                    + "suaves para pousar; as montanhas passam de 8 km.\n\n"
                    + "Duna tem catorze biomas - cânions, bacias, crateras e amplas calotas de gelo - e "
                    + "algumas anomalias curiosas para exploradores. Usando a atmosfera para frear, uma ida "
                    + "e volta da órbita baixa de Kerbin até a órbita de Duna custa só cerca de 1.700 m/s." },
                { "ike",
                    "Ike é a única lua de Duna, uma rocha cinza-escura sem ar. É incomumente grande para o "
                    + "seu planeta - cerca de seis por cento da massa de Duna - e os dois têm rotação "
                    + "sincronizada mútua, como Plutão e Caronte: Ike fica quase imóvel no céu de Duna, e "
                    + "cada um mostra sempre a mesma face ao outro.\n\n"
                    + "Sua grande esfera de influência torna bem provável um encontro a caminho de Duna; dá "
                    + "para usá-lo em uma assistência gravitacional ou como parada extra barata. Da órbita "
                    + "baixa de Duna à órbita baixa de Ike são cerca de 435 m/s.\n\n"
                    + "O terreno é extremamente acidentado: entre os vales mais baixos e os picos mais altos "
                    + "há mais de 12 km, com encostas íngremes por toda parte e quase nenhuma cratera. O "
                    + "fundo dos vales é o lugar mais seguro para pousar. Uma órbita estacionária ao redor "
                    + "de Ike é impossível - ficaria fora da sua esfera de influência -, mas de uma órbita "
                    + "estacionária de Duna Ike parece quase parado." },
                { "dres",
                    "Dres é um planeta anão cinzento entre Duna e Jool, a Ceres do jogo. Não tem atmosfera "
                    + "nem luas, mas um anel disperso de pequenos asteroides gira ao seu redor. Sua órbita é "
                    + "inclinada e bem excêntrica, então as transferências custam mais do que a posição "
                    + "sugere; de todos os planetas, é o de gravidade mais fraca.\n\n"
                    + "A superfície é rochosa e cheia de detritos como a da Mun, com manchas que parecem "
                    + "gelo. O traço mais notável é o Cânion de Dres, um rasgo de vários quilômetros de "
                    + "profundidade logo ao sul do equador; os pontos mais altos chegam a cerca de 5,7 km. "
                    + "As crateras são numerosas, mas pequenas.\n\n"
                    + "Na comunidade, Dres é famoso como o lugar mais chato do sistema - ou, segundo uma "
                    + "piada antiga, como um lugar que nem existe. Em troca, oferece multiplicadores "
                    + "científicos novos, um pouso barato e um canto tranquilo para um posto avançado "
                    + "duradouro." },
                { "jool",
                    "Jool é o gigante gasoso verde do sistema - o Júpiter do jogo e, depois da estrela, o "
                    + "corpo maior e mais massivo. Não tem superfície sólida: uma nave que afunda nele é "
                    + "esmagada e destruída. Sua gravidade encarece as manobras perto de Jool, mas essa mesma "
                    + "gravidade faz dele um poderoso estilingue.\n\n"
                    + "A atmosfera é profunda, fria e muito densa nas camadas baixas. Serve para aerocaptura "
                    + "na chegada - com escudo térmico e um periastro bem escolhido, cerca de 155 km para uma "
                    + "transferência a partir de Kerbin -, e os paraquedas funcionam bem nela, mas nada volta "
                    + "das profundezas.\n\n"
                    + "O que faz de Jool um destino favorito é sua família de cinco luas: o mundo oceânico "
                    + "Laythe, a gelada Vall, a enorme Tylo sem ar e os pequenos asteroides capturados Bop e "
                    + "Pol. Um sobrevoo de Tylo ou Laythe economiza muito combustível ao entrar no sistema ou "
                    + "sair dele. Os painéis solares aqui dão só alguns por cento do rendimento em Kerbin - "
                    + "leve RTGs ou muitos painéis." },
                { "laythe",
                    "Laythe é a mais interna das luas de Jool e a única lua do sistema base com atmosfera - "
                    + "e essa atmosfera tem oxigênio, então motores a jato e aviões espaciais funcionam aqui "
                    + "como em Kerbin. Quase toda a superfície é um oceano salgado; a terra são ilhas "
                    + "espalhadas de areia e rocha, entre elas um arquipélago em forma de anel que parece a "
                    + "cicatriz de um impacto enorme.\n\n"
                    + "O ar é mais rarefeito que o de Kerbin, mas quente o bastante para haver água líquida "
                    + "perto do equador, provavelmente graças ao aquecimento por marés de Jool. Aerofrenagem "
                    + "e pouso de paraquedas funcionam; voltar à órbita custa cerca de 2.900 m/s.\n\n"
                    + "Laythe tem rotação sincronizada com Jool e é a mais rica em ciência de suas luas. Com "
                    + "ar, mares e ilhas, é o local de pouso mais popular do sistema de Jool para longas "
                    + "expedições - e o melhor lugar para pilotar um avião longe de casa." },
                { "vall",
                    "Vall é a segunda das grandes luas de Jool, um mundo gelado no estilo de Europa. Não "
                    + "tem atmosfera, e sua superfície branco-azulada tem surpreendentemente poucas crateras: "
                    + "planícies onduladas cortadas por cristas montanhosas e restos gastos de estruturas "
                    + "circulares, sinal de um gelo que se move devagar e renova a superfície.\n\n"
                    + "Quase não há áreas realmente planas, e as montanhas chegam a cerca de 8 km, então o "
                    + "pouso exige cuidado e um bom olhar sobre o terreno. Descer em Vall e voltar é bem mais "
                    + "difícil do que uma viagem parecida à Mun: a gravidade é maior e não há ar para "
                    + "frear.\n\n"
                    + "Vall tem rotação sincronizada com Jool. Com Laythe e Tylo forma uma cadeia cujos "
                    + "períodos orbitais estão na proporção 1 : 2 : 4, como Io, Europa e Ganimedes em "
                    + "Júpiter, por isso as transferências entre essas luas se repetem em intervalos "
                    + "regulares." },
                { "tylo",
                    "Tylo é a maior lua de Jool - tão larga quanto Kerbin - e o maior corpo do sistema sem "
                    + "atmosfera. Sua gravidade é cerca de oito décimos da de Kerbin, então todo o pouso é "
                    + "feito com motores, e voltar à órbita custa bem mais de 2 km/s. Junto com Eve e Moho, "
                    + "Tylo é um dos pousos mais difíceis do jogo base.\n\n"
                    + "Sua superfície rochosa e clara tem menos crateras que a Mun, com várias grandes "
                    + "crateras com nome e picos acima de 11 km. Tylo tem rotação sincronizada com Jool.\n\n"
                    + "O que falta a Tylo em ar ele compensa em gravidade: um sobrevoo próximo é o jeito mais "
                    + "barato de frear no sistema de Jool ou de sair dele. Sua superfície e sua órbita também "
                    + "dão alguns dos maiores multiplicadores científicos do jogo." },
                { "bop",
                    "Bop é uma pequena lua irregular de Jool, quase certamente um asteroide capturado - "
                    + "amarronzada e disforme, muito parecida com Gilly. Sua órbita é excêntrica e inclinada "
                    + "e sua gravidade fraca, então, como em Minmus, pousar e partir é barato.\n\n"
                    + "A superfície é quase só montanha, com pouquíssimos lugares planos, e Bop tem o pico "
                    + "mais alto do sistema base: cerca de 21,8 km acima do nível zero, tão alto quanto o "
                    + "Monte Olimpo em Marte. Lembre-se disso ao escolher uma órbita “baixa”: tudo abaixo de "
                    + "22 km pode bater no chão. Uma grande cratera de borda clara domina o hemisfério "
                    + "norte.\n\n"
                    + "Graças à baixa gravidade, Bop é um ponto de reabastecimento conveniente na parte "
                    + "externa do sistema de Jool." },
                { "pol",
                    "Pol é a menor lua de Jool, um asteroide capturado amarelado em uma órbita alta, "
                    + "inclinada e excêntrica. Sua superfície é enrugada por cristas pontudas, vales em forma "
                    + "de tigela e penhascos de até cerca de 4 km - os astrônomos kerbais a confundiram por "
                    + "muito tempo com um grão de pólen em seus telescópios, daí o nome.\n\n"
                    + "A gravidade de Pol é a segunda mais fraca do sistema base, depois da de Gilly - um "
                    + "módulo de pouso se vira só com RCS -, mas a minúscula esfera de influência e o terreno "
                    + "acidentado ainda a tornam um alvo complicado. Pol tem rotação sincronizada com "
                    + "Jool.\n\n"
                    + "A órbita alta e a baixa gravidade fazem de Pol um bom lugar para minerar minério para "
                    + "um depósito de combustível na órbita alta de Jool." },
                { "eeloo",
                    "Eeloo é um pequeno planeta anão gelado - no jogo base, o corpo mais distante do sistema, "
                    + "com uma órbita como a de Plutão e uma superfície como a de Europa. Um gelo liso "
                    + "cinza-esbranquiçado é cortado por cânions profundos que expõem rocha amarronzada; há "
                    + "poucas crateras, e os pontos mais altos chegam só a cerca de 3,9 km. A gravidade é só "
                    + "um pouco maior que a da Mun, e não há atmosfera.\n\n"
                    + "No jogo base, a órbita de Eeloo é distante, excêntrica e inclinada, e durante parte do "
                    + "seu longo ano ele chega mais perto da estrela do que Jool. As missões são longas, os "
                    + "encontros difíceis, e a luz é só alguns por cento da de Kerbin, então os RTGs são a "
                    + "fonte de energia habitual.\n\n"
                    + "Com o Outer Planets Mod, Eeloo deixa de orbitar a estrela: o mod faz dele uma lua de "
                    + "Sarnus. Isso coincide com um plano antigo dos desenvolvedores, que um dia pretendiam "
                    + "fazer de Eeloo a lua de um segundo gigante gasoso." },
                { "sarnus",
                    "Sarnus é um gigante gasoso com anéis, o sétimo planeta e o primeiro mundo adicionado "
                    + "pelo Outer Planets Mod - o Saturno do sistema. É um pouco menor que Jool, o que faz "
                    + "dele o terceiro maior corpo do sistema, e é famoso por seus anéis largos. Como Jool, "
                    + "não tem superfície: uma nave que afunda demais é destruída.\n\n"
                    + "A atmosfera é profunda e fria; a cerca de 140 km acima do nível zero a pressão já "
                    + "iguala a do nível do mar em Kerbin. A aerocaptura é possível, mas implacável - a "
                    + "velocidade de chegada é alta e o aquecimento feroz, então só sobrevive uma nave bem "
                    + "protegida com um periastro escolhido com precisão. Os paraquedas funcionam neste "
                    + "ar.\n\n"
                    + "Sarnus tem cinco luas: a minúscula pastora dos anéis Hale, a ovalada Ovok, Eeloo "
                    + "(trazido para cá de sua órbita original), a grande Slate rochosa e Tekto sob sua "
                    + "densa atmosfera verde. A distância de Kerbin torna toda missão longa e cara." },
                { "hale",
                    "Hale é a lua mais interna de Sarnus e um dos menores corpos do sistema - uma luazinha "
                    + "com cerca de 12 km de largura. Ela orbita dentro de uma divisão dos anéis de Sarnus e "
                    + "a mantém limpa, como as luas pastoras de Saturno, e dá a volta em Sarnus mais rápido "
                    + "do que o próprio planeta gira.\n\n"
                    + "Sua gravidade é uma fração ínfima da de Kerbin: andar é impraticável, e o jeito é se "
                    + "mover de mochila. A minúscula esfera de influência e a alta velocidade orbital bem "
                    + "perto de Sarnus tornam o encontro difícil de planejar - faça um encontro com Hale como "
                    + "se fosse uma nave.\n\n"
                    + "Lá, pousar e partir é quase de graça, e o terreno, onde penhascos e planícies trocam "
                    + "de papel quando você gira, rende uma exploração inusitada. Junto com Bop, a lua de "
                    + "Jool, o nome lembra o cometa Hale-Bopp." },
                { "ovok",
                    "Ovok é a segunda lua de Sarnus, um pequeno corpo em forma de ovo logo além dos anéis. "
                    + "Sua forma alongada provavelmente se deve às marés de Sarnus, e sua densidade muito "
                    + "baixa sugere que é feito quase só de gelo de água; tem a gravidade superficial mais "
                    + "fraca de todo o sistema. Ovok tem rotação sincronizada com Sarnus.\n\n"
                    + "Com quase nenhuma gravidade, o pouso é barato, mas delicado: aproxime-se devagar e "
                    + "conte com quiques. Como Hale, Ovok é difícil de alcançar por causa da minúscula esfera "
                    + "de influência - um encontro funciona melhor do que uma interceptação direta." },
                { "slate",
                    "Slate é a maior lua de Sarnus: um mundo rochoso cinzento um pouco menor que Kerbin, sem "
                    + "atmosfera. Graças à sua massa, um encontro com Slate é fácil de preparar dentro do "
                    + "sistema de Sarnus.\n\n"
                    + "Sua superfície conta uma história intrigante: crateras típicas de uma lua sem ar "
                    + "convivem com leitos de lagos secos e vales que parecem escavados sob uma atmosfera "
                    + "densa, que Slate parece ter perdido. Há até sinais de um vulcão talvez ainda ativo.\n\n"
                    + "Sem ar, todo o pouso é feito com motores, e voltar à órbita é caro - confira o valor "
                    + "de subida acima antes de mandar uma tripulação. Em troca, Slate tem muitíssimos "
                    + "biomas para a ciência." },
                { "tekto",
                    "Tekto é a lua mais distante de Sarnus e o Titã do sistema: um pequeno mundo de baixa "
                    + "gravidade sob uma densa atmosfera esverdeada, com lagos e mares de hidrocarbonetos "
                    + "líquidos. Sua órbita alta e inclinada torna a viagem longa mesmo dentro do sistema de "
                    + "Sarnus.\n\n"
                    + "Na superfície, o ar é mais denso que o de Kerbin e chega muito alto, então "
                    + "aerofrenagem e paraquedas barateiam o pouso - uma sonda pequena chega ao chão quase "
                    + "sem combustível. Subir de volta é mais difícil, porque a subida precisa atravessar "
                    + "todo esse ar.\n\n"
                    + "Terreno variado e mares dão a Tekto muitíssimos biomas - um dos alvos científicos mais "
                    + "ricos do sistema externo." },
                { "urlum",
                    "Urlum é um gigante gelado verde-azulado pálido, o oitavo planeta - o Urano do sistema, "
                    + "adicionado pelo Outer Planets Mod. Tem anéis tênues e uma família de luas incomum: "
                    + "Polta e Priax dividem a mesma órbita, e Wal tem sua própria lua, Tal. Como os outros "
                    + "gigantes, Urlum não tem superfície.\n\n"
                    + "Sua atmosfera fria e profunda serve para aerocaptura, mas nessas velocidades o "
                    + "aquecimento é forte e a margem de erro, mínima. Os painéis solares são quase inúteis "
                    + "tão longe - uma fração de um por cento do rendimento em Kerbin -, então conte com "
                    + "RTGs." },
                { "polta",
                    "Polta é uma lua de Urlum conhecida por seus redemoinhos chamativos em cinza, marrom e "
                    + "turquesa. Divide a órbita com a pequena Priax, que fica em um dos pontos de Lagrange "
                    + "de Polta, então as duas viajam juntas e nunca colidem - um par que não existe em "
                    + "nenhum outro lugar do jogo.\n\n"
                    + "Polta é um corpo gelado, sem ar e cheio de crateras; suas cores sugerem uma química "
                    + "parecida com a névoa verde de Tekto. A gravidade é moderada, então pousar e voltar é "
                    + "viável, e a visita se combina facilmente com Priax." },
                { "priax",
                    "Priax é uma pequena lua de Urlum que divide a órbita com Polta e se mantém estável em "
                    + "um dos pontos de Lagrange da lua maior. Sua superfície cheia de crateras e sua "
                    + "densidade muito baixa indicam um asteroide capturado - algo surpreendente tão longe "
                    + "da estrela.\n\n"
                    + "A gravidade é fraca e o pouso barato, mas o terreno é acidentado: escolha o local com "
                    + "cuidado. Como Priax e Polta viajam juntas, uma única missão pode visitar as duas." },
                { "wal",
                    "Wal é a maior e mais distante das luas de Urlum, com gravidade um pouco maior que a de "
                    + "Duna. Uma colcha de rocha escura e material dourado e uma grande crista equatorial "
                    + "lhe dão o aspecto de uma noz - walnut em inglês -, daí o nome. Não há atmosfera: "
                    + "pousa-se com motores.\n\n"
                    + "Wal tem sua própria lua, Tal - a única lua de uma lua no jogo. Segundo uma teoria, as "
                    + "duas já foram um só corpo partido por um impacto gigante, o que explicaria a cor "
                    + "dourada em comum.\n\n"
                    + "Com muitos biomas e uma lua própria para visitar, Wal é uma das paradas mais "
                    + "proveitosas do sistema de Urlum." },
                { "tal",
                    "Tal é uma minúscula lua de Wal - a única lua de uma lua no jogo, bisneta da estrela. "
                    + "Sua superfície dourada e brilhante sugere gelo misturado com metais, e sua densidade "
                    + "é incomumente alta para o tamanho.\n\n"
                    + "A gravidade de Tal é desprezível e sua esfera de influência pequena, então planeje o "
                    + "encontro como um encontro orbital. Pousar e decolar quase não custa nada; com só dois "
                    + "biomas, é uma parada breve, mas marcante, a caminho de Wal." },
                { "neidon",
                    "Neidon é um gigante gelado azul-profundo, o nono planeta - o Netuno do sistema, do Outer "
                    + "Planets Mod. Tem duas luas de órbitas estranhas: Thatmo, que gira ao contrário em uma "
                    + "órbita muito inclinada, e Nissee em uma órbita muito excêntrica. Como os outros "
                    + "gigantes, Neidon não tem superfície.\n\n"
                    + "A essa distância a luz é extremamente fraca - cerca de um décimo de por cento do que "
                    + "os painéis recebem em Kerbin -, então os RTGs são indispensáveis. A aerocaptura na "
                    + "atmosfera profunda é possível, mas o aquecimento é feroz e as margens, estreitíssimas. "
                    + "As transferências a partir de Kerbin levam muitos anos." },
                { "thatmo",
                    "Thatmo é a lua maior de Neidon e o Tritão do sistema: um mundo gelado em uma órbita "
                    + "retrógrada e muito inclinada, o que o torna difícil de alcançar, sobretudo a partir de "
                    + "Nissee. Tem uma atmosfera muito tênue e gélida, principalmente de nitrogênio - ela "
                    + "freia um pouco uma nave em queda, mas os paraquedas não abrem nela.\n\n"
                    + "A superfície é feita sobretudo de planícies geladas onduladas, cortadas por cadeias de "
                    + "montanhas em placas no sentido norte-sul, quase sem crateras - sinal de um "
                    + "criovulcanismo que a renova. Pousa-se com motores." },
                { "nissee",
                    "Nissee é a pequena lua externa de Neidon, a Nereida do sistema. Sua órbita é muito "
                    + "excêntrica e inclinada e segue no sentido oposto à de Thatmo, então viajar entre as "
                    + "duas luas é caro.\n\n"
                    + "Ao contrário da maioria dos mundos gelados tão distantes, Nissee é densa e rochosa. "
                    + "Seus planaltos bege e suas planícies brancas são marcados por crateras agrupadas em "
                    + "torno da enorme cratera Maximus. A gravidade é um pouco menor que a de Minmus, o que "
                    + "facilita o pouso, mas cristas e vales deixam o rover lento." },
                { "plock",
                    "Plock é o planeta mais distante do Outer Planets Mod - o Plutão do sistema. Um mundo "
                    + "pequeno, frio e sem ar, de planícies amarronzadas e cordilheiras cinzentas, com "
                    + "surpreendentemente poucas crateras, em rotação sincronizada mútua com sua grande lua "
                    + "Karen. Como Plutão, está em ressonância 3 : 2 com o gigante gelado interno à sua "
                    + "órbita, Neidon.\n\n"
                    + "Chegar lá exige um Δv enorme e muitos anos - uma ida e volta pode passar de um século "
                    + "de tempo de jogo. A luz é só alguns centésimos de por cento da de Kerbin, então os "
                    + "painéis solares não servem, e os RTGs são a única fonte de energia prática." },
                { "karen",
                    "Karen é a grande companheira de Plock, o Caronte do sistema. As duas se encaram sempre, "
                    + "então, vista de Plock, Karen fica imóvel no céu. Suas densidades são quase iguais, "
                    + "por isso as duas devem ser uma mistura de gelo e rocha leve.\n\n"
                    + "A superfície de Karen vai de planícies planas cinza-claras a encostas cor de ferrugem "
                    + "e montanhas cinzentas, e tem muito mais crateras que Plock - sinal de pouca atividade "
                    + "geológica. Os tons avermelhados podem vir de tolinas, como no Caronte de verdade. A "
                    + "baixa gravidade facilita o pouso, e uma passada por Karen completa com naturalidade "
                    + "qualquer missão a Plock." },
            };
        }
    }
}
