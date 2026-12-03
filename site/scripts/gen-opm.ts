/** Генератор набора тел OPM. Числа Δv считаются из физики. */
import { getBody, lowOrbitRadius } from '../src/data/bodies';
import { G, circularSpeed, escapeBurn, hohmann, mu, planeChangeAtNode, relativeInclination }
  from '../src/domain/transfer';

const kerbol = getBody('kerbol');
const kerbin = getBody('kerbin');
const muKerbol = mu(kerbol);
const muKerbin = mu(kerbin);
const rLKO = lowOrbitRadius(kerbin);
const KERBIN_EJECTION = kerbin.dv.lowToElliptical!; // 950

interface Raw {
  id: string; name: string; parent: string;
  radius: number; geeASL: number;
  sma: number; ecc: number; inc: number;
  rotation?: number; soi?: number;
  atm?: { height: number; pressure: number };
  /**
   * Высшая точка рельефа, м - из игры, через `PQS.radiusMax` (см. плагин).
   * В конфигах Kopernicus этого нет, поэтому раньше высоты низких орбит
   * брались соглашением «max(10 км, 5% радиуса)». Сверка показала, что оно
   * занижало до 79%: у Priax рельеф 37 км при радиусе 74.
   * Ноль - поверхности нет (газовые гиганты).
   */
  terrain: number;
}

const RAW: Raw[] = [
  { id:'sarnus', name:'Sarnus', parent:'kerbol', radius:5_300_000, geeASL:0.298, sma:125_798_522_368, ecc:0.0534, inc:2.02, rotation:28_500, atm:{height:580_000,pressure:1418.55} , terrain: 0 },
  { id:'urlum',  name:'Urlum',  parent:'kerbol', radius:2_177_000, geeASL:0.257, sma:254_317_012_787, ecc:0.045214674, inc:0.64, rotation:41_000, atm:{height:325_000,pressure:709.275} , terrain: 0 },
  { id:'neidon', name:'Neidon', parent:'kerbol', radius:2_145_000, geeASL:0.314, sma:409_355_191_706, ecc:0.0127567, inc:1.27, rotation:40_250, atm:{height:260_000,pressure:607.95} , terrain: 0 },
  { id:'plock',  name:'Plock',  parent:'kerbol', radius:189_000,   geeASL:0.148, sma:535_833_706_086, ecc:0.26, inc:6.15, rotation:106_309.6 , terrain: 4200 },

  { id:'hale',  name:'Hale',  parent:'sarnus', radius:6_000,   geeASL:0.0023, sma:10_488_231, ecc:0,     inc:1,   soi:41_000 , terrain: 7660 },
  { id:'ovok',  name:'Ovok',  parent:'sarnus', radius:26_000,  geeASL:0.002,  sma:12_169_413, ecc:0.01,  inc:1.5, soi:94_000 , terrain: 14000 },
  { id:'slate', name:'Slate', parent:'sarnus', radius:540_000, geeASL:0.692,  sma:42_592_946, ecc:0.04,  inc:2.3 , terrain: 19000 },
  { id:'tekto', name:'Tekto', parent:'sarnus', radius:280_000, geeASL:0.2503, sma:97_355_304, ecc:0.028, inc:9.4, atm:{height:95_000,pressure:124.62975} , terrain: 6575 },

  { id:'polta', name:'Polta', parent:'urlum', radius:220_000, geeASL:0.19,  sma:11_727_895, ecc:0.0015, inc:2.45 , terrain: 24200 },
  { id:'priax', name:'Priax', parent:'urlum', radius:74_000,  geeASL:0.063, sma:11_727_895, ecc:0.0015, inc:2.5 , terrain: 37300 },
  { id:'wal',   name:'Wal',   parent:'urlum', radius:370_000, geeASL:0.37,  sma:67_553_668, ecc:0.023,  inc:1.9 , terrain: 22000 },
  { id:'tal',   name:'Tal',   parent:'wal',   radius:22_000,  geeASL:0.045, sma:3_109_163,  ecc:0,      inc:1.9, rotation:36_134.6 , terrain: 12400 },

  { id:'thatmo', name:'Thatmo', parent:'neidon', radius:286_000, geeASL:0.232, sma:32_300_895,  ecc:0.00043, inc:161.1, atm:{height:35_000,pressure:1.01325} , terrain: 6100 },
  { id:'nissee', name:'Nissee', parent:'neidon', radius:30_000,  geeASL:0.045, sma:487_743_514, ecc:0.72,    inc:29.56, rotation:27_924.9 , terrain: 12500 },

  { id:'karen', name:'Karen', parent:'plock', radius:85_050, geeASL:0.066, sma:2_457_800, ecc:0, inc:0 , terrain: 4900 },
];

const g0 = 9.81;
const massOf = (r: Raw) => (r.geeASL * g0 * r.radius ** 2) / G;
const muOf = (r: Raw) => G * massOf(r);

/** SOI = a·(m/M)^0.4. */
function soiOf(r: Raw, parentMass: number): number {
  if (r.soi) return r.soi;
  return r.sma * Math.pow(massOf(r) / parentMass, 0.4);
}

/**
 * Высота низкой орбиты по правилу карты Δv: 10 км над атмосферой либо над
 * рельефом.
 *
 * Рельеф теперь берётся из игры (`PQS.radiusMax` через плагин), а не
 * угадывается. Прежнее соглашение «max(10 км, 5% радиуса)» занижало высоту до
 * 79%: у Priax рельеф 37 км при радиусе 74, и «низкая орбита» на 10 км
 * проходила бы внутри горы.
 */
function lowAltOf(r: Raw): number {
  const baseline = r.atm ? r.atm.height : r.terrain;
  return Math.round((baseline + 10_000) / 100) * 100;
}

/**
 * Подъём с поверхности на низкую орбиту.
 * Для безатмосферных калибровано по стоку: отношение dvGL к круговой скорости
 * У ПОВЕРХНОСТИ лежит в 1.02–1.09 (Mun 1.017, Tylo 1.046, Moho 1.059,
 * Dres 1.090), берём 1.06. Для атмосферных - множитель по аналогу:
 * Kerbin при 1 атм даёт 1.40, Eve при 5 атм - 2.34.
 */
function ascentOf(r: Raw): number {
  const vSurf = circularSpeed(muOf(r), r.radius);
  if (!r.atm) return Math.round((vSurf * 1.06) / 10) * 10;
  const atm = r.atm.pressure / 101.325;
  // Калибровка по стоку (отношение dvGL к круговой скорости у поверхности):
  //   Duna 0.07 атм → 1.494   Laythe 0.6 → 1.464   Kerbin 1.0 → 1.401
  //   Eve  5.0  атм → 2.341   Jool  15.0 → 2.040
  // Немонотонно: у тонких атмосфер сказывается низкая тяговооружённость.
  // Кусочная аппроксимация вместо линейной экстраполяции, которая на
  // плотных атмосферах завышала втрое.
  const factor =
    atm < 0.05 ? 1.06 + 8 * atm       // почти вакуум → плавный переход
    : atm <= 1.5 ? 1.45               // Duna/Laythe/Kerbin/Tekto
    : atm <= 5 ? 1.45 + 0.25 * (atm - 1.5)  // → 2.34 у Eve
    : 2.04;                           // плотные гиганты, по Jool
  return Math.round((vSurf * factor) / 10) * 10;
}

const rawById = new Map(RAW.map((r) => [r.id, r]));
const massById = new Map(RAW.map((r) => [r.id, massOf(r)]));
massById.set('kerbol', kerbol.physical.mass);

function parentMu(r: Raw): number {
  if (r.parent === 'kerbol') return muKerbol;
  return muOf(rawById.get(r.parent)!);
}

const out: string[] = [];
const table: string[] = [];

for (const r of RAW) {
  const m = massOf(r);
  const muB = muOf(r);
  const lowAlt = lowAltOf(r);
  const rLow = r.radius + lowAlt;
  const soi = soiOf(r, r.parent === 'kerbol' ? kerbol.physical.mass : massById.get(r.parent)!);
  const gSurf = r.geeASL * g0;
  const vEsc = Math.sqrt((2 * muB) / r.radius);
  const period = 2 * Math.PI * Math.sqrt(r.sma ** 3 / parentMu(r));

  const dv: Record<string, number> = {};
  dv.groundToLow = ascentOf(r);

  if (r.parent === 'kerbol') {
    // Планета: отлёт от Kerbin.
    const leg = hohmann(muKerbol, kerbin.orbit!.semiMajorAxis, r.sma);
    const fromLKO = escapeBurn(muKerbin, rLKO, leg.vInfDeparture);
    dv.toKerbolTransfer = Math.round((fromLKO - KERBIN_EJECTION) / 10) * 10;

    // Газовым гигантам - разбиение через эллиптическую орбиту, как у Jool.
    if (r.atm) {
      const a = (rLow + soi) / 2;
      const vPeri = Math.sqrt(muB * (2 / rLow - 1 / a));
      dv.lowToElliptical = Math.round((vPeri - circularSpeed(muB, rLow)) / 10) * 10;
      const vApo = Math.sqrt(muB * (2 / soi - 1 / a));
      dv.ellipticalToIntercept = Math.max(10, Math.round((Math.sqrt((2 * muB) / soi) - vApo) / 10) * 10);
    } else {
      dv.lowToIntercept = Math.round(escapeBurn(muB, rLow, leg.vInfArrival) / 10) * 10;
    }
    dv.planeChange = Math.round(planeChangeAtNode(leg.vPeriapsis, relativeInclination(kerbin.orbit!.inclination, r.inc)) / 10) * 10;
  } else {
    // Луна: перелёт от родителя.
    const p = rawById.get(r.parent)!;
    const pLow = p.radius + lowAltOf(p);
    const pSoi = soiOf(p, p.parent === 'kerbol' ? kerbol.physical.mass : massById.get(p.parent)!);
    const pMu = muOf(p);

    // Газовый гигант-родитель: заход с эллиптической орбиты, иначе с низкой.
    const useElliptical = Boolean(p.atm);
    const vCircMoon = circularSpeed(pMu, r.sma);

    if (useElliptical) {
      const a = (r.sma + pSoi) / 2;
      const vPeri = Math.sqrt(pMu * (2 / r.sma - 1 / a));
      const vInf = vPeri - vCircMoon;
      dv.interceptToParentElliptical = Math.round(vInf / 10) * 10;
      dv.lowToIntercept = Math.round(escapeBurn(muB, rLow, vInf) / 10) * 10;
      dv.planeChange = Math.round(planeChangeAtNode(vPeri, r.inc) / 10) * 10;
    } else {
      const leg = hohmann(pMu, pLow, r.sma);
      dv.interceptToParentLow = Math.round(escapeBurn(pMu, pLow, leg.vInfDeparture) / 10) * 10;
      dv.lowToIntercept = Math.round(escapeBurn(muB, rLow, leg.vInfArrival) / 10) * 10;
      dv.planeChange = Math.round(planeChangeAtNode(leg.vPeriapsis, r.inc) / 10) * 10;
    }
  }

  table.push(
    `${r.name.padEnd(8)} r=${(r.radius / 1000).toFixed(0).padStart(5)}км  ` +
    `g=${gSurf.toFixed(2).padStart(5)}  масса=${m.toExponential(4)}  ` +
    `SOI=${(soi / 1000).toFixed(0).padStart(8)}км  НО=${(lowAlt / 1000).toFixed(0).padStart(4)}км  ` +
    Object.entries(dv).map(([k, v]) => `${k}=${v}`).join(' '),
  );

  out.push(JSON.stringify({
    id: r.id, name: r.name, parent: r.parent,
    radius: r.radius, surfaceGravity: +gSurf.toFixed(3), mass: +m.toPrecision(8),
    escapeVelocity: +vEsc.toFixed(2), rotation: r.rotation ?? null,
    soi: Math.round(soi), lowAlt,
    sma: r.sma, period: Math.round(period), inc: r.inc, ecc: r.ecc,
    atm: r.atm ?? null, dv,
  }));
}

console.log(table.join('\n'));
console.log('\n----- JSON -----');
console.log('[\n' + out.join(',\n') + '\n]');
