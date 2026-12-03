/**
 * ТЕЛА ИЗ OUTER PLANETS MOD (Poodmund/Outer-Planets-Mod).
 *
 * Физика и орбиты взяты напрямую из конфигов Kopernicus мода - это игровые
 * константы, точнее любой вики. Масса выведена из `geeASL` и `radius`,
 * сфера влияния - по формуле a·(m/M)^0.4 там, где в конфиге не задана явно.
 *
 * ЗНАЧЕНИЯ Δv ЗДЕСЬ РАСЧЁТНЫЕ, а не срисованные с карты - у OPM нет карты
 * такого же качества, как стоковая. Считает domain/transfer.ts, который
 * воспроизводит стоковую карту с точностью лучше 1.5% (переходы, захваты,
 * коррекции) и лучше 3.5% на подъёме с поверхности.
 *
 * Поэтому все тела помечены `dvProvenance: 'computed'` - интерфейс обязан
 * показывать эти числа с оговоркой. Точность подъёма с поверхности -
 * эмпирическая калибровка, ±5%.
 *
 * РЕЛЬЕФ И ВЫСОТЫ НИЗКИХ ОРБИТ СВЕРЕНЫ С ИГРОЙ. Плагин выгружает
 * `PQS.radiusMax` для каждого тела, скрипт `compare-truth.ts` сличает.
 * Прежнее соглашение «max(10 км, 5% радиуса)» занижало высоту до 79%:
 * у Priax рельеф 37 км при радиусе 74, и «низкая орбита» на 10 км прошла бы
 * внутри горы. Теперь везде правило карты: 10 км над атмосферой либо рельефом.
 *
 * ГЛАВНОЕ СТРУКТУРНОЕ ОТЛИЧИЕ: мод переносит Eeloo из планет в спутники
 * Sarnus (`%referenceBody = Sarnus` в SarnusMoons/Eeloo.cfg). Размер и масса
 * остаются стоковыми, но сфера влияния меняется - она зависит от массы
 * родителя и расстояния: было 119 083 км, стало 1158.
 */

import { BODIES, type Body, type BodyId } from './bodies';

/** Новые тела, добавляемые модом. */
const OPM_NEW: readonly Body[] = [
  // ---------------------------------------------------------------- Sarnus
  {
    id: 'sarnus',
    name: 'Sarnus',
    type: 'planet',
    parent: 'kerbol',
    color: '#D4B483',
    canLand: false,
    physical: {
      radius: 5_300_000,
      surfaceGravity: 2.923,
      mass: 1.2303574e24,
      escapeVelocity: 5_566.67,
      siderealRotation: 28_500,
      soiRadius: 2_740_464_961,
      highestTerrain: null,
    },
    atmosphere: { height: 580_000, seaLevelPressure: 1_418.55, hasOxygen: false },
    lowOrbitAltitude: 590_000,
    orbit: {
      semiMajorAxis: 125_798_522_368,
      period: 258_916_999,
      inclination: 2.02,
      eccentricity: 0.0534,
    },
    dv: {
      groundToLow: 8030,
      lowToElliptical: 1540,
      ellipticalToIntercept: 230,
      toKerbolTransfer: 1300,
      planeChange: 440,
    },
    dvProvenance: 'computed',
    description:
      'Аналог Сатурна: газовый гигант с кольцами. Пять спутников, включая ' +
      'перенесённую сюда Eeloo и Tekto с плотной атмосферой. Первая цель ' +
      'за Jool - и самая доступная из внешних планет.',
  },
  {
    id: 'hale',
    name: 'Hale',
    type: 'moon',
    parent: 'sarnus',
    color: '#8C8478',
    canLand: true,
    physical: {
      radius: 6_000,
      surfaceGravity: 0.023,
      mass: 1.217e16,
      escapeVelocity: 16.45,
      siderealRotation: null,
      soiRadius: 41_000,
      highestTerrain: 7660,
    },
    atmosphere: null,
    lowOrbitAltitude: 17_700,
    orbit: {
      semiMajorAxis: 10_488_231,
      period: 23_551,
      inclination: 1,
      eccentricity: 0,
    },
    dv: {
      groundToLow: 10,
      lowToIntercept: 1150,
      interceptToParentElliptical: 1150,
      planeChange: 70,
    },
    dvProvenance: 'computed',
    description:
      'Крошечный пастуший спутник внутри колец Sarnus, радиус 6 км. Сесть ' +
      'стоит 10 м/с - дешевле всего в системе. Но добраться дорого: Hale ' +
      'глубоко в гравитационном колодце Sarnus, и захватывать почти нечем.',
  },
  {
    id: 'ovok',
    name: 'Ovok',
    type: 'moon',
    parent: 'sarnus',
    color: '#B8C4C9',
    canLand: true,
    physical: {
      radius: 26_000,
      surfaceGravity: 0.02,
      mass: 1.9871927e17,
      escapeVelocity: 31.94,
      siderealRotation: null,
      soiRadius: 94_000,
      highestTerrain: 14_000,
    },
    atmosphere: null,
    lowOrbitAltitude: 24_000,
    orbit: {
      semiMajorAxis: 12_169_413,
      period: 29_435,
      inclination: 1.5,
      eccentricity: 0.01,
    },
    dv: {
      groundToLow: 20,
      lowToIntercept: 1050,
      interceptToParentElliptical: 1070,
      planeChange: 100,
    },
    dvProvenance: 'computed',
    description:
      'Ледяной спутник характерной вытянутой формы - почти эллипсоид. ' +
      'Гравитация 0.02 м/с², сесть практически невозможно: корабль ' +
      'отскакивает, как и на Gilly.',
  },
  {
    id: 'slate',
    name: 'Slate',
    type: 'moon',
    parent: 'sarnus',
    color: '#6E7377',
    canLand: true,
    physical: {
      radius: 540_000,
      surfaceGravity: 6.789,
      mass: 2.9659027e22,
      escapeVelocity: 2_707.69,
      siderealRotation: null,
      soiRadius: 9_598_159,
      highestTerrain: 19_000,
    },
    atmosphere: null,
    lowOrbitAltitude: 29_000,
    orbit: {
      semiMajorAxis: 42_592_946,
      period: 192_738,
      inclination: 2.3,
      eccentricity: 0.04,
    },
    dv: {
      groundToLow: 2030,
      lowToIntercept: 830,
      interceptToParentElliptical: 560,
      planeChange: 80,
    },
    dvProvenance: 'computed',
    description:
      'Крупнейший спутник Sarnus: радиус 540 км при гравитации 6.8 м/с² ' +
      'и полном отсутствии атмосферы. Прямой аналог Tylo по сложности - ' +
      '2030 м/с на посадку и столько же на взлёт, всё на двигателе.',
  },
  {
    id: 'tekto',
    name: 'Tekto',
    type: 'moon',
    parent: 'sarnus',
    color: '#C99A4E',
    canLand: true,
    physical: {
      radius: 280_000,
      surfaceGravity: 2.455,
      mass: 2.8842984e21,
      escapeVelocity: 1_172.62,
      siderealRotation: null,
      soiRadius: 8_637_005,
      highestTerrain: 6575,
    },
    atmosphere: { height: 95_000, seaLevelPressure: 124.62975, hasOxygen: false },
    lowOrbitAltitude: 105_000,
    orbit: {
      semiMajorAxis: 97_355_304,
      period: 666_041,
      inclination: 9.4,
      eccentricity: 0.028,
    },
    dv: {
      groundToLow: 1200,
      lowToIntercept: 360,
      interceptToParentElliptical: 360,
      planeChange: 210,
    },
    dvProvenance: 'computed',
    description:
      'Аналог Титана: плотная атмосфера в 1.23 атмосферы при малой ' +
      'гравитации. Отличное аэроторможение и парашюты работают прекрасно. ' +
      'Наклонение 9.4° - самое большое среди спутников Sarnus.',
  },

  // ----------------------------------------------------------------- Urlum
  {
    id: 'urlum',
    name: 'Urlum',
    type: 'planet',
    parent: 'kerbol',
    color: '#8FD4D4',
    canLand: false,
    physical: {
      radius: 2_177_000,
      surfaceGravity: 2.521,
      mass: 1.7902483e23,
      escapeVelocity: 3_313.18,
      siderealRotation: 41_000,
      soiRadius: 2_562_576_969,
      highestTerrain: null,
    },
    atmosphere: { height: 325_000, seaLevelPressure: 709.275, hasOxygen: false },
    lowOrbitAltitude: 335_000,
    orbit: {
      semiMajorAxis: 254_317_012_787,
      period: 744_235_489,
      inclination: 0.64,
      eccentricity: 0.045214674,
    },
    dv: {
      groundToLow: 4780,
      lowToElliptical: 900,
      ellipticalToIntercept: 90,
      toKerbolTransfer: 1530,
      planeChange: 140,
    },
    dvProvenance: 'computed',
    description:
      'Аналог Урана: ледяной гигант с сильно наклонённой осью вращения. ' +
      'Наклонение орбиты всего 0.64° - самое малое среди внешних планет, ' +
      'так что коррекция плоскости почти не нужна.',
  },
  {
    id: 'polta',
    name: 'Polta',
    type: 'moon',
    parent: 'urlum',
    color: '#7FA86B',
    canLand: true,
    physical: {
      radius: 220_000,
      surfaceGravity: 1.864,
      mass: 1.3516438e21,
      escapeVelocity: 905.6,
      siderealRotation: null,
      soiRadius: 1_661_115,
      highestTerrain: 24_200,
    },
    atmosphere: null,
    lowOrbitAltitude: 34_200,
    orbit: {
      semiMajorAxis: 11_727_895,
      period: 73_005,
      inclination: 2.45,
      eccentricity: 0.0015,
    },
    dv: {
      groundToLow: 680,
      lowToIntercept: 340,
      interceptToParentElliptical: 410,
      planeChange: 60,
    },
    dvProvenance: 'computed',
    description:
      'Зеленоватый спутник Urlum. Делит орбиту с Priax - они троянская ' +
      'пара, идут по одной траектории с разносом по фазе. Перелёт между ' +
      'ними требует не перехода Хомана, а перефазировки.',
  },
  {
    id: 'priax',
    name: 'Priax',
    type: 'moon',
    parent: 'urlum',
    color: '#6B7F63',
    canLand: true,
    physical: {
      radius: 74_000,
      surfaceGravity: 0.618,
      mass: 5.0706925e19,
      escapeVelocity: 302.44,
      siderealRotation: null,
      soiRadius: 446_768,
      highestTerrain: 37_300,
    },
    atmosphere: null,
    lowOrbitAltitude: 47_300,
    orbit: {
      semiMajorAxis: 11_727_895,
      period: 73_005,
      inclination: 2.5,
      eccentricity: 0.0015,
    },
    dv: {
      groundToLow: 230,
      lowToIntercept: 310,
      interceptToParentElliptical: 410,
      planeChange: 60,
    },
    dvProvenance: 'computed',
    description:
      'Троянский спутник: делит орбиту с Polta, отставая или опережая её ' +
      'на 60°. Единственная такая пара в игре - стоковая система ничего ' +
      'подобного не содержит.',
  },
  {
    id: 'wal',
    name: 'Wal',
    type: 'moon',
    parent: 'urlum',
    color: '#A8906B',
    canLand: true,
    physical: {
      radius: 370_000,
      surfaceGravity: 3.63,
      mass: 7.4450644e21,
      escapeVelocity: 1_638.9,
      siderealRotation: null,
      soiRadius: 18_933_505,
      highestTerrain: 22_000,
    },
    atmosphere: null,
    lowOrbitAltitude: 32_000,
    orbit: {
      semiMajorAxis: 67_553_668,
      period: 1_009_238,
      inclination: 1.9,
      eccentricity: 0.023,
    },
    dv: {
      groundToLow: 1230,
      lowToIntercept: 470,
      interceptToParentElliptical: 170,
      planeChange: 20,
    },
    dvProvenance: 'computed',
    description:
      'Крупнейший спутник Urlum, и единственное тело в игре, у которого ' +
      'есть собственный спутник - Tal. Луна луны, чего в стоковой ' +
      'системе не бывает.',
  },
  {
    id: 'tal',
    name: 'Tal',
    type: 'moon',
    parent: 'wal',
    color: '#B0AAA0',
    canLand: true,
    physical: {
      radius: 22_000,
      surfaceGravity: 0.441,
      mass: 3.2012616e18,
      escapeVelocity: 139.37,
      siderealRotation: 36_134.6,
      soiRadius: 139_967,
      highestTerrain: 12_400,
    },
    atmosphere: null,
    lowOrbitAltitude: 22_400,
    orbit: {
      semiMajorAxis: 3_109_163,
      period: 48_866,
      inclination: 1.9,
      eccentricity: 0,
    },
    dv: {
      groundToLow: 100,
      lowToIntercept: 160,
      interceptToParentLow: 500,
      planeChange: 50,
    },
    dvProvenance: 'computed',
    description:
      'Субспутник - обращается вокруг Wal, который сам обращается вокруг ' +
      'Urlum. Три уровня вложенности вместо обычных двух. Радиус 22 км, ' +
      'посадка стоит 100 м/с.',
  },

  // ---------------------------------------------------------------- Neidon
  {
    id: 'neidon',
    name: 'Neidon',
    type: 'planet',
    parent: 'kerbol',
    color: '#3B6FD4',
    canLand: false,
    physical: {
      radius: 2_145_000,
      surfaceGravity: 3.08,
      mass: 2.1234768e23,
      escapeVelocity: 3_635.2,
      siderealRotation: 40_250,
      soiRadius: 4_416_268_926,
      highestTerrain: null,
    },
    atmosphere: { height: 260_000, seaLevelPressure: 607.95, hasOxygen: false },
    lowOrbitAltitude: 270_000,
    orbit: {
      semiMajorAxis: 409_355_191_706,
      period: 1_519_839_436,
      inclination: 1.27,
      eccentricity: 0.0127567,
    },
    dv: {
      groundToLow: 5240,
      lowToElliptical: 1000,
      ellipticalToIntercept: 80,
      toKerbolTransfer: 1630,
      planeChange: 290,
    },
    dvProvenance: 'computed',
    description:
      'Аналог Нептуна: глубокий синий ледяной гигант. Орбитальный период ' +
      'около 48 лет игрового времени. Два спутника, оба с сюрпризом - ' +
      'ретроградный Thatmo и Nissee на дикой вытянутой орбите.',
  },
  {
    id: 'thatmo',
    name: 'Thatmo',
    type: 'moon',
    parent: 'neidon',
    color: '#A8C4D4',
    canLand: true,
    physical: {
      radius: 286_000,
      surfaceGravity: 2.276,
      mass: 2.7892236e21,
      escapeVelocity: 1_140.98,
      siderealRotation: null,
      soiRadius: 5_709_379,
      highestTerrain: 6100,
    },
    atmosphere: { height: 35_000, seaLevelPressure: 1.01325, hasOxygen: false },
    lowOrbitAltitude: 45_000,
    orbit: {
      semiMajorAxis: 32_300_895,
      period: 306_390,
      inclination: 161.1,
      eccentricity: 0.00043,
    },
    dv: {
      groundToLow: 920,
      lowToIntercept: 340,
      interceptToParentElliptical: 270,
      planeChange: 1840,
    },
    dvProvenance: 'computed',
    description:
      'Аналог Тритона, и как Тритон - на РЕТРОГРАДНОЙ орбите, наклонение ' +
      '161°. Летит навстречу вращению системы, поэтому выход на его орбиту ' +
      'стоит до 1840 м/с только на смену плоскости - дороже самого перелёта. ' +
      'Тонкая атмосфера в 0.01 атмосферы почти не помогает тормозить.',
  },
  {
    id: 'nissee',
    name: 'Nissee',
    type: 'moon',
    parent: 'neidon',
    color: '#5E5A56',
    canLand: true,
    physical: {
      radius: 30_000,
      surfaceGravity: 0.441,
      mass: 5.9527591e18,
      escapeVelocity: 162.75,
      siderealRotation: 27_924.9,
      soiRadius: 7_366_477,
      highestTerrain: 12_500,
    },
    atmosphere: null,
    lowOrbitAltitude: 22_500,
    orbit: {
      semiMajorAxis: 487_743_514,
      period: 17_977_964,
      inclination: 29.56,
      eccentricity: 0.72,
    },
    dv: {
      groundToLow: 120,
      lowToIntercept: 50,
      interceptToParentElliptical: 60,
      planeChange: 120,
    },
    dvProvenance: 'computed',
    description:
      'Захваченный объект на экстремальной орбите: эксцентриситет 0.72 и ' +
      'наклонение 29.6°. Далеко от Neidon, поэтому долететь дёшево - ' +
      'но круговое приближение здесь работает плохо, числа ориентировочные.',
  },

  // ----------------------------------------------------------------- Plock
  {
    id: 'plock',
    name: 'Plock',
    type: 'planet',
    parent: 'kerbol',
    color: '#9C8A7A',
    canLand: true,
    physical: {
      radius: 189_000,
      surfaceGravity: 1.452,
      mass: 7.770494e20,
      escapeVelocity: 740.82,
      siderealRotation: 106_309.6,
      soiRadius: 612_837_978,
      highestTerrain: 4200,
    },
    atmosphere: null,
    lowOrbitAltitude: 14_200,
    orbit: {
      semiMajorAxis: 535_833_706_086,
      period: 2_276_105_031,
      inclination: 6.15,
      eccentricity: 0.26,
    },
    dv: {
      groundToLow: 560,
      lowToIntercept: 850,
      toKerbolTransfer: 1660,
      planeChange: 1390,
    },
    dvProvenance: 'computed',
    description:
      'Аналог Плутона: карликовая планета на краю системы, яйцевидной ' +
      'формы. Наклонение 6.15° и эксцентриситет 0.26 - те же, что были у ' +
      'стоковой Eeloo, чьё место Plock и занял. Самая дальняя цель мода.',
  },
  {
    id: 'karen',
    name: 'Karen',
    type: 'moon',
    parent: 'plock',
    color: '#A8A29A',
    canLand: true,
    physical: {
      radius: 85_050,
      surfaceGravity: 0.647,
      mass: 7.0170707e19,
      escapeVelocity: 331.86,
      siderealRotation: null,
      soiRadius: 939_354,
      highestTerrain: 4900,
    },
    atmosphere: null,
    lowOrbitAltitude: 14_900,
    orbit: {
      semiMajorAxis: 2_457_800,
      period: 106_310,
      inclination: 0,
      eccentricity: 0,
    },
    dv: {
      groundToLow: 250,
      lowToIntercept: 100,
      interceptToParentLow: 230,
      planeChange: 0,
    },
    dvProvenance: 'computed',
    description:
      'Аналог Харона: спутник настолько крупный относительно Plock, что ' +
      'они образуют двойную систему и обращаются вокруг общего центра масс. ' +
      'Нулевое наклонение, перелёт от Plock дешёвый.',
  },
];

/**
 * Патч стоковой Eeloo: мод переносит её к Sarnus.
 *
 * Размер, масса и рельеф остаются прежними, но **сфера влияния меняется**:
 * она зависит от массы родителя и расстояния до него, а Eeloo переезжает
 * от Кербол к Sarnus на 19 106 км. Было 119 083 км, стало 1158 -
 * в сто раз меньше. Сверка с игрой это и поймала.
 */
function reparentEeloo(stock: Body): Body {
  return {
    ...stock,
    type: 'moon',
    parent: 'sarnus',
    physical: {
      ...stock.physical,
      // a · (m/M)^0.4 при a = 19 105 978, M = масса Sarnus.
      soiRadius: 1_157_800,
      // Рельеф из игры (PQS.radiusMax): в стоке его не было.
      highestTerrain: 4_940,
    },
    // 10 км над рельефом, как требует правило карты Δv.
    lowOrbitAltitude: 14_900,
    orbit: {
      semiMajorAxis: 19_105_978,
      period: 57_905,
      inclination: 2.3,
      eccentricity: 0.0034,
    },
    dv: {
      groundToLow: stock.dv.groundToLow,
      // Больше не планета: вместо ухода к Кербол - связь с родителем.
      lowToIntercept: 600,
      interceptToParentElliptical: 850,
      planeChange: 120,
    },
    dvProvenance: 'computed',
    description:
      'В Outer Planets Mod Eeloo перестаёт быть планетой и становится ' +
      'спутником Sarnus - как Мимас или Энцелад у Сатурна. Физически тело ' +
      'то же самое, но добираться до него теперь надо через систему Sarnus.',
  };
}

/**
 * Полный набор тел при установленном OPM: сток с перенесённой Eeloo
 * плюс пятнадцать новых тел.
 */
export const BODIES_OPM: readonly Body[] = [
  ...BODIES.map((b) => (b.id === 'eeloo' ? reparentEeloo(b) : b)),
  ...OPM_NEW,
];

/** Идентификаторы тел, которых нет в стоке. */
export const OPM_ONLY_IDS: readonly BodyId[] = OPM_NEW.map((b) => b.id);
