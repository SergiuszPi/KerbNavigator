/**
 * ФАКТЫ о небесных телах системы Кербола.
 *
 * В этом файле нет ни логики, ни React - только данные.
 * Всё, что здесь лежит, - это либо измеримые характеристики игры,
 * либо общепринятые в сообществе значения Δv. Авторским правом не охраняется.
 *
 * СТАТУС ВЕРИФИКАЦИИ каждого поля - см. DEVELOPMENT.md, раздел «Данные».
 * Коротко:
 *   dv.*              - сверено с общепринятой картой Δv (KSP 1.7.3)
 *   atmosphere.height - KSP 1.0+, жёсткая граница (НЕ pre-1.0 значения!)
 *   physical.*        - требует контрольной сверки с вики
 *   lowOrbitAltitude  - соглашение карты, не физическая константа
 */

export type BodyId =
  // Сток
  | 'kerbol'
  | 'moho'
  | 'eve' | 'gilly'
  | 'kerbin' | 'mun' | 'minmus'
  | 'duna' | 'ike'
  | 'dres'
  | 'jool' | 'laythe' | 'vall' | 'tylo' | 'bop' | 'pol'
  | 'eeloo'
  // Outer Planets Mod. Перечислены здесь, а не в отдельном типе, чтобы
  // маршруты и граф работали с обоими наборами без параметризации типов.
  | 'sarnus' | 'hale' | 'ovok' | 'slate' | 'tekto'
  | 'urlum' | 'polta' | 'priax' | 'wal' | 'tal'
  | 'neidon' | 'thatmo' | 'nissee'
  | 'plock' | 'karen';

/**
 * Откуда взяты значения Δv тела.
 *   map      - из общепринятой карты Δv, выверено сообществом
 *   computed - посчитано из массы и орбиты (см. domain/transfer.ts)
 * Интерфейс должен показывать расчётные значения с оговоркой.
 */
export type DvProvenance = 'map' | 'computed';

export type BodyType = 'star' | 'planet' | 'moon';

/** Атмосфера. null - тело безатмосферное. */
export interface Atmosphere {
  /** Верхняя граница, м. Выше неё аэродинамики нет вообще (KSP 1.0+). */
  readonly height: number;
  /** Давление на «уровне моря», кПа. */
  readonly seaLevelPressure: number;
  /** Есть ли кислород - работают ли воздушно-реактивные двигатели. */
  readonly hasOxygen: boolean;
}

/**
 * Стоимости манёвров в м/с.
 *
 * Именование узлов:
 *   ground     - поверхность
 *   low        - низкая орбита
 *   elliptical - эллиптическая орбита до края сферы влияния
 *   intercept  - точка перехвата (уже в сфере влияния родителя)
 *
 * У тела задан ЛИБО путь через elliptical (lowToElliptical + ellipticalToIntercept),
 * ЛИБО прямой lowToIntercept. Это различие пришло из карты Δv:
 * для крупных тел выгодно считать отлёт в два этапа, для мелких - в один.
 */
export interface DeltaV {
  /** Поверхность ↔ низкая орбита. */
  readonly groundToLow: number | null;
  /** Низкая орбита ↔ эллиптическая до края SOI. */
  readonly lowToElliptical?: number;
  /** Эллиптическая ↔ перехват. */
  readonly ellipticalToIntercept?: number;
  /** Низкая орбита ↔ перехват (для тел без разбиения на эллиптическую). */
  readonly lowToIntercept?: number;
  /** Перехват ↔ межпланетное пространство. Только для планет. */
  readonly toKerbolTransfer?: number;
  /** Перехват ↔ низкая орбита родителя. Только для лун. */
  readonly interceptToParentLow?: number;
  /** Перехват ↔ эллиптическая орбита родителя. Только для лун. */
  readonly interceptToParentElliptical?: number;
  /**
   * Максимальная коррекция наклонения при входе в систему тела, м/с.
   * ВАЖНО: это единственный источник диапазонов «от–до» во всём приложении.
   * Реальная цена - от 0 (идеальное окно) до этого значения.
   */
  readonly planeChange: number;
  /** Низкая орбита ↔ кеосинхронная. Только Kerbin. */
  readonly toKeostationary?: number;
}

export interface Physical {
  /** Экваториальный радиус, м. */
  readonly radius: number;
  /** Ускорение свободного падения у поверхности, м/с². */
  readonly surfaceGravity: number;
  /** Масса, кг. */
  readonly mass: number;
  /** Вторая космическая у поверхности, м/с. */
  readonly escapeVelocity: number;
  /** Сидерический период вращения, с. */
  readonly siderealRotation: number | null;
  /** Радиус сферы влияния, м. null у Кербола - она бесконечна. */
  readonly soiRadius: number | null;
  /** Высшая точка рельефа, м. Определяет безопасную низкую орбиту. */
  readonly highestTerrain: number | null;
}

export interface Orbit {
  /** Большая полуось, м. */
  readonly semiMajorAxis: number;
  /** Орбитальный период, с. */
  readonly period: number;
  /** Наклонение, градусы. Главный источник цены коррекции плоскости. */
  readonly inclination: number;
  /** Эксцентриситет. */
  readonly eccentricity: number;
}

export interface Body {
  readonly id: BodyId;
  readonly name: string;
  readonly type: BodyType;
  /** Вокруг чего вращается. null только у Кербола. */
  readonly parent: BodyId | null;
  /** Цвет тела в интерфейсе. Используется и картой, и процедурной иконкой. */
  readonly color: string;
  /** Можно ли сесть. У газовых гигантов - нет. */
  readonly canLand: boolean;

  readonly physical: Physical;
  readonly atmosphere: Atmosphere | null;
  /**
   * Высота низкой орбиты, м.
   * СОГЛАШЕНИЕ карты Δv: ~10 км над атмосферой либо над рельефом.
   * Не физическая константа - именно то значение, для которого посчитаны Δv.
   */
  readonly lowOrbitAltitude: number;
  readonly orbit: Orbit | null;
  readonly dv: DeltaV;
  /** Происхождение значений Δv. Отсутствует - считается 'map'. */
  readonly dvProvenance?: DvProvenance;

  /** Текст для информационной модалки. */
  readonly description: string;
}

export const BODIES: readonly Body[] = [
  {
    id: 'kerbol',
    name: 'Kerbol',
    type: 'star',
    parent: null,
    color: '#EFAB01',
    canLand: false,
    physical: {
      radius: 261_600_000,
      surfaceGravity: 17.1,
      mass: 1.7565459e28,
      escapeVelocity: 94_672.01,
      siderealRotation: 432_000,
      soiRadius: null,
      highestTerrain: null,
    },
    atmosphere: { height: 600_000, seaLevelPressure: 16.0, hasOxygen: false },
    lowOrbitAltitude: 600_000,
    orbit: null,
    dv: {
      groundToLow: 67_000,
      lowToIntercept: 13_700,
      toKerbolTransfer: 6_000,
      planeChange: 0,
    },
    description:
      'Жёлтый карлик в центре системы. Сесть нельзя - «поверхность» условна, ' +
      'а Δv до неё запретительная. Низкая орбита вокруг Кербола - самая ' +
      'дорогая цель в стоковой игре.',
  },

  {
    id: 'moho',
    name: 'Moho',
    type: 'planet',
    parent: 'kerbol',
    color: '#D38D5F',
    canLand: true,
    physical: {
      radius: 250_000,
      surfaceGravity: 2.70,
      mass: 2.5263314e21,
      escapeVelocity: 1_161.41,
      siderealRotation: 1_210_000,
      soiRadius: 9_646_663,
      highestTerrain: 6_900,
    },
    atmosphere: null,
    lowOrbitAltitude: 20_000,
    orbit: {
      semiMajorAxis: 5_263_138_304,
      period: 2_215_754,
      inclination: 7.0,
      eccentricity: 0.2,
    },
    dv: {
      groundToLow: 870,
      lowToIntercept: 2_410,
      toKerbolTransfer: 760,
      planeChange: 2_520,
    },
    description:
      'Ближайшая к Кербол планета. Обманчиво дешёвая по числу на карте: ' +
      'наклонение 7° и эксцентриситет 0.2 дают до 2520 м/с только на коррекцию ' +
      'плоскости - больше, чем сам перелёт. Самая сложная цель во внутренней системе.',
  },

  {
    id: 'eve',
    name: 'Eve',
    type: 'planet',
    parent: 'kerbol',
    color: '#7137c7',
    canLand: true,
    physical: {
      radius: 700_000,
      surfaceGravity: 16.7,
      mass: 1.2243980e23,
      escapeVelocity: 4_831.96,
      siderealRotation: 80_500,
      soiRadius: 85_109_365,
      highestTerrain: 7_540,
    },
    atmosphere: { height: 90_000, seaLevelPressure: 506.625, hasOxygen: false },
    lowOrbitAltitude: 100_000,
    orbit: {
      semiMajorAxis: 9_832_684_544,
      period: 5_657_995,
      inclination: 2.1,
      eccentricity: 0.01,
    },
    dv: {
      groundToLow: 8_000,
      lowToElliptical: 1_330,
      ellipticalToIntercept: 80,
      toKerbolTransfer: 90,
      planeChange: 430,
    },
    description:
      'Сесть легко - атмосфера плотная, парашюты работают отлично. Взлететь ' +
      'почти невозможно: 8000 м/с при давлении 5 атм у поверхности. Классический ' +
      'вызов сообщества - вернуть кербонавта с Eve.',
  },

  {
    id: 'gilly',
    name: 'Gilly',
    type: 'moon',
    parent: 'eve',
    color: '#8a5cd1',
    canLand: true,
    physical: {
      radius: 13_000,
      surfaceGravity: 0.049,
      mass: 1.2420363e17,
      escapeVelocity: 35.71,
      siderealRotation: 28_255,
      soiRadius: 126_123,
      highestTerrain: 6_400,
    },
    atmosphere: null,
    lowOrbitAltitude: 10_000,
    orbit: {
      semiMajorAxis: 31_500_000,
      period: 388_587,
      inclination: 12.0,
      eccentricity: 0.55,
    },
    dv: {
      groundToLow: 30,
      lowToIntercept: 410,
      interceptToParentElliptical: 60,
      planeChange: 0,
    },
    description:
      'Самое маленькое тело в игре. Гравитация 0.05 м/с² - кербонавт может ' +
      'уйти на орбиту на реактивном ранце. Посадка стоит 30 м/с, но «сесть» ' +
      'сложно: корабль отскакивает.',
  },

  {
    id: 'kerbin',
    name: 'Kerbin',
    type: 'planet',
    parent: 'kerbol',
    color: '#2A7EFE',
    canLand: true,
    physical: {
      radius: 600_000,
      surfaceGravity: 9.81,
      mass: 5.2915793e22,
      escapeVelocity: 3_431.03,
      siderealRotation: 21_549.425,
      soiRadius: 84_159_286,
      highestTerrain: 6_764,
    },
    atmosphere: { height: 70_000, seaLevelPressure: 101.325, hasOxygen: true },
    lowOrbitAltitude: 80_000,
    orbit: {
      semiMajorAxis: 13_599_840_256,
      period: 9_203_545,
      inclination: 0,
      eccentricity: 0,
    },
    dv: {
      groundToLow: 3_400,
      lowToElliptical: 950,
      planeChange: 0,
      toKeostationary: 1_115,
    },
    description:
      'Родная планета. Точка отсчёта для всей карты Δv. Атмосфера до 70 км, ' +
      'кислородная - работают воздушно-реактивные двигатели. Кеосинхронная ' +
      'орбита на высоте 2868.75 км.',
  },

  {
    id: 'mun',
    name: 'Mun',
    type: 'moon',
    parent: 'kerbin',
    color: '#7F7F80',
    canLand: true,
    physical: {
      radius: 200_000,
      surfaceGravity: 1.63,
      mass: 9.7599066e20,
      escapeVelocity: 807.08,
      siderealRotation: 138_984.38,
      soiRadius: 2_429_559,
      highestTerrain: 7_061,
    },
    atmosphere: null,
    lowOrbitAltitude: 14_000,
    orbit: {
      semiMajorAxis: 12_000_000,
      period: 138_984,
      inclination: 0,
      eccentricity: 0,
    },
    dv: {
      groundToLow: 580,
      lowToIntercept: 310,
      interceptToParentLow: 860,
      planeChange: 0,
    },
    description:
      'Ближняя луна Kerbin, нулевое наклонение - коррекция плоскости не нужна. ' +
      'Первая цель почти любой кампании. Гравитация 1/6 земной, посадка ' +
      'требует аккуратности: 580 м/с и никакой атмосферы.',
  },

  {
    id: 'minmus',
    name: 'Minmus',
    type: 'moon',
    parent: 'kerbin',
    color: '#51C47F',
    canLand: true,
    physical: {
      radius: 60_000,
      surfaceGravity: 0.491,
      mass: 2.6457580e19,
      escapeVelocity: 242.61,
      siderealRotation: 40_400,
      soiRadius: 2_247_428,
      highestTerrain: 5_800,
    },
    atmosphere: null,
    lowOrbitAltitude: 10_000,
    orbit: {
      semiMajorAxis: 47_000_000,
      period: 1_077_311,
      inclination: 6.0,
      eccentricity: 0,
    },
    dv: {
      groundToLow: 180,
      lowToIntercept: 160,
      interceptToParentLow: 930,
      planeChange: 340,
    },
    description:
      'Дальше Mun, но садиться дешевле: всего 180 м/с. Плоские «озёра» - ' +
      'идеальные площадки. Плата за это - наклонение 6°, до 340 м/с на ' +
      'коррекцию плоскости, если не поймать узел.',
  },

  {
    id: 'duna',
    name: 'Duna',
    type: 'planet',
    parent: 'kerbol',
    color: '#fd4001',
    canLand: true,
    physical: {
      radius: 320_000,
      surfaceGravity: 2.94,
      mass: 4.5154270e21,
      escapeVelocity: 1_372.41,
      siderealRotation: 65_517.859,
      soiRadius: 47_921_949,
      highestTerrain: 8_264,
    },
    atmosphere: { height: 50_000, seaLevelPressure: 6.755, hasOxygen: false },
    lowOrbitAltitude: 60_000,
    orbit: {
      semiMajorAxis: 20_726_155_264,
      period: 17_315_400,
      inclination: 0.06,
      eccentricity: 0.05,
    },
    dv: {
      groundToLow: 1_450,
      lowToElliptical: 360,
      ellipticalToIntercept: 250,
      toKerbolTransfer: 130,
      planeChange: 10,
    },
    description:
      'Самая доступная планета: наклонение 0.06°, коррекция плоскости всего ' +
      '10 м/с. Разреженная атмосфера позволяет аэроторможение, но для посадки ' +
      'парашютов мало - нужен тормозной импульс.',
  },

  {
    id: 'ike',
    name: 'Ike',
    type: 'moon',
    parent: 'duna',
    color: '#fd612c',
    canLand: true,
    physical: {
      radius: 130_000,
      surfaceGravity: 1.10,
      mass: 2.7821615e20,
      escapeVelocity: 534.48,
      siderealRotation: 65_517.862,
      soiRadius: 1_049_599,
      highestTerrain: 12_800,
    },
    atmosphere: null,
    lowOrbitAltitude: 20_000,
    orbit: {
      semiMajorAxis: 3_200_000,
      period: 65_518,
      inclination: 0.2,
      eccentricity: 0.03,
    },
    dv: {
      groundToLow: 390,
      lowToIntercept: 180,
      interceptToParentElliptical: 30,
      planeChange: 0,
    },
    description:
      'Крупная луна Duna в приливном захвате - всегда повёрнута одной стороной. ' +
      'Часто попадается «случайно»: её сфера влияния перехватывает корабли, ' +
      'идущие к Duna. Высший рельеф 12.8 км - низкую орбиту ниже 20 км не ставить.',
  },

  {
    id: 'dres',
    name: 'Dres',
    type: 'planet',
    parent: 'kerbol',
    color: '#989898',
    canLand: true,
    physical: {
      radius: 138_000,
      surfaceGravity: 1.13,
      mass: 3.2190937e20,
      escapeVelocity: 558.00,
      siderealRotation: 34_800,
      soiRadius: 32_832_840,
      highestTerrain: 5_700,
    },
    atmosphere: null,
    lowOrbitAltitude: 12_000,
    orbit: {
      semiMajorAxis: 40_839_348_203,
      period: 47_893_063,
      inclination: 5.0,
      eccentricity: 0.145,
    },
    dv: {
      groundToLow: 430,
      lowToIntercept: 1_290,
      toKerbolTransfer: 610,
      planeChange: 1_010,
    },
    description:
      'Карликовая планета в поясе астероидов. Наклонение 5° и эксцентриситет ' +
      '0.145 делают перелёт капризным: 1010 м/с на коррекцию плоскости. ' +
      'Предмет давней шутки сообщества, что Dres не существует.',
  },

  {
    id: 'jool',
    name: 'Jool',
    type: 'planet',
    parent: 'kerbol',
    color: '#71c737',
    canLand: false,
    physical: {
      radius: 6_000_000,
      surfaceGravity: 7.85,
      mass: 4.2332127e24,
      escapeVelocity: 9_704.43,
      siderealRotation: 36_000,
      soiRadius: 2_455_985_200,
      highestTerrain: null,
    },
    atmosphere: { height: 200_000, seaLevelPressure: 1_519.875, hasOxygen: false },
    lowOrbitAltitude: 210_000,
    orbit: {
      semiMajorAxis: 68_773_560_320,
      period: 104_661_432,
      inclination: 1.304,
      eccentricity: 0.05,
    },
    dv: {
      groundToLow: 14_000,
      lowToElliptical: 2_810,
      ellipticalToIntercept: 160,
      toKerbolTransfer: 980,
      planeChange: 270,
    },
    description:
      'Газовый гигант, сесть нельзя - «поверхность» под 200-километровой ' +
      'атмосферой убивает корабль. Зато аэроторможение здесь экономит тысячи м/с. ' +
      'Пять лун делают систему Jool главной целью поздней игры.',
  },

  {
    id: 'laythe',
    name: 'Laythe',
    type: 'moon',
    parent: 'jool',
    color: '#87c75d',
    canLand: true,
    physical: {
      radius: 500_000,
      surfaceGravity: 7.85,
      mass: 2.9397311e22,
      escapeVelocity: 2_801.85,
      siderealRotation: 52_980.879,
      soiRadius: 3_723_646,
      highestTerrain: 6_079,
    },
    atmosphere: { height: 50_000, seaLevelPressure: 60.795, hasOxygen: true },
    lowOrbitAltitude: 60_000,
    orbit: {
      semiMajorAxis: 27_184_000,
      period: 52_981,
      inclination: 0,
      eccentricity: 0,
    },
    dv: {
      groundToLow: 2_900,
      lowToIntercept: 1_070,
      interceptToParentElliptical: 930,
      planeChange: 0,
    },
    description:
      'Единственная луна с атмосферой, и единственное тело кроме Kerbin, ' +
      'где есть кислород - работают реактивные двигатели. Океаны воды. ' +
      'Взлёт стоит 2900 м/с, так что обратный билет надо планировать заранее.',
  },

  {
    id: 'vall',
    name: 'Vall',
    type: 'moon',
    parent: 'jool',
    color: '#6aae3c',
    canLand: true,
    physical: {
      radius: 300_000,
      surfaceGravity: 2.31,
      mass: 3.1087655e21,
      escapeVelocity: 1_176.10,
      siderealRotation: 105_962.09,
      soiRadius: 2_406_401,
      highestTerrain: 7_976,
    },
    atmosphere: null,
    lowOrbitAltitude: 15_000,
    orbit: {
      semiMajorAxis: 43_152_000,
      period: 105_962,
      inclination: 0,
      eccentricity: 0,
    },
    dv: {
      groundToLow: 860,
      lowToIntercept: 910,
      interceptToParentElliptical: 620,
      planeChange: 0,
    },
    description:
      'Ледяная луна Jool. Разумный компромисс в системе: садиться заметно ' +
      'дешевле, чем на Tylo, а долететь проще, чем до Laythe. Нулевое наклонение.',
  },

  {
    id: 'tylo',
    name: 'Tylo',
    type: 'moon',
    parent: 'jool',
    color: '#5a9333',
    canLand: true,
    physical: {
      radius: 600_000,
      surfaceGravity: 7.85,
      mass: 4.2332127e22,
      escapeVelocity: 3_068.81,
      siderealRotation: 211_926.36,
      soiRadius: 10_856_518,
      highestTerrain: 12_904,
    },
    atmosphere: null,
    lowOrbitAltitude: 20_000,
    orbit: {
      semiMajorAxis: 68_500_000,
      period: 211_926,
      inclination: 0.025,
      eccentricity: 0,
    },
    dv: {
      groundToLow: 2_270,
      lowToIntercept: 1_100,
      interceptToParentElliptical: 400,
      planeChange: 0,
    },
    description:
      'Размером с Kerbin и с той же гравитацией, но БЕЗ атмосферы. ' +
      'Значит никакого аэроторможения и никаких парашютов: 2270 м/с на посадку ' +
      'и столько же на взлёт, всё на двигателе. Самая тяжёлая посадка в игре.',
  },

  {
    id: 'bop',
    name: 'Bop',
    type: 'moon',
    parent: 'jool',
    color: '#416a24',
    canLand: true,
    physical: {
      radius: 65_000,
      surfaceGravity: 0.589,
      mass: 3.7261090e19,
      escapeVelocity: 276.62,
      siderealRotation: 544_507.43,
      soiRadius: 1_221_061,
      highestTerrain: 21_758,
    },
    atmosphere: null,
    lowOrbitAltitude: 30_000,
    orbit: {
      semiMajorAxis: 128_500_000,
      period: 544_507,
      inclination: 15.0,
      eccentricity: 0.235,
    },
    dv: {
      groundToLow: 230,
      lowToIntercept: 900,
      interceptToParentElliptical: 220,
      planeChange: 2_440,
    },
    description:
      'Захваченный астероид на наклонной орбите 15°: коррекция плоскости до ' +
      '2440 м/с - рекорд среди лун. Рельеф до 21.8 км при радиусе всего 65 км, ' +
      'поэтому низкая орбита здесь аж 30 км.',
  },

  {
    id: 'pol',
    name: 'Pol',
    type: 'moon',
    parent: 'jool',
    color: '#2d4a19',
    canLand: true,
    physical: {
      radius: 44_000,
      surfaceGravity: 0.373,
      mass: 1.0813507e19,
      escapeVelocity: 181.12,
      siderealRotation: 901_902.62,
      soiRadius: 1_042_139,
      highestTerrain: 4_891,
    },
    atmosphere: null,
    lowOrbitAltitude: 10_000,
    orbit: {
      semiMajorAxis: 179_890_000,
      period: 901_903,
      inclination: 4.25,
      eccentricity: 0.171,
    },
    dv: {
      groundToLow: 130,
      lowToIntercept: 820,
      interceptToParentElliptical: 160,
      planeChange: 700,
    },
    description:
      'Самая дальняя луна Jool. Посадка - 130 м/с, дешевле только Gilly. ' +
      'Характерный шипастый рельеф с крутыми обрывами: ровную площадку ' +
      'искать придётся.',
  },

  {
    id: 'eeloo',
    name: 'Eeloo',
    type: 'planet',
    parent: 'kerbol',
    color: '#a9a9a9',
    canLand: true,
    physical: {
      radius: 210_000,
      surfaceGravity: 1.69,
      mass: 1.1149224e21,
      escapeVelocity: 841.83,
      siderealRotation: 19_460,
      soiRadius: 119_082_942,
      highestTerrain: 3_876,
    },
    atmosphere: null,
    lowOrbitAltitude: 10_000,
    orbit: {
      semiMajorAxis: 90_118_820_000,
      period: 156_992_048,
      inclination: 6.15,
      eccentricity: 0.26,
    },
    dv: {
      groundToLow: 620,
      lowToIntercept: 1_370,
      toKerbolTransfer: 1_140,
      planeChange: 1_330,
    },
    description:
      'Самое дальнее тело стоковой системы. Наклонение 6.15° и эксцентриситет ' +
      '0.26 дают 1330 м/с на коррекцию плоскости. Садиться при этом дёшево - ' +
      '620 м/с. Перелёт занимает десятилетия игрового времени.',
  },
] as const;

/** Индекс по id - для O(1) доступа. */
export const BODY_BY_ID: ReadonlyMap<BodyId, Body> = new Map(
  BODIES.map((b) => [b.id, b]),
);

export function getBody(id: BodyId): Body {
  const body = BODY_BY_ID.get(id);
  if (!body) throw new Error(`Неизвестное тело: ${id}`);
  return body;
}

/** Спутники тела. */
export function moonsOf(id: BodyId): Body[] {
  return BODIES.filter((b) => b.parent === id && b.type === 'moon');
}

/** Радиус низкой орбиты от центра тела, м. Для расчёта орбитальной скорости. */
export function lowOrbitRadius(body: Body): number {
  return body.physical.radius + body.lowOrbitAltitude;
}
