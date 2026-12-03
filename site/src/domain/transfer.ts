/**
 * ФИЗИКА прямых переходов: патч-коники + уравнение vis-viva.
 *
 * Карта Δv не покрывает перелёты спутник ↔ спутник (Mun → Minmus,
 * Laythe → Tylo). Эти числа СЧИТАЮТСЯ здесь из данных bodies.ts:
 * масс, больших полуосей и высот низких орбит.
 *
 * Модель: круговое приближение по большой полуоси, переход Хомана вокруг
 * родителя, отлёт/захват с низкой орбиты с учётом эффекта Оберта.
 *
 * ВАЛИДАЦИЯ (автоматическая, в route.check.ts): калькулятор воспроизводит
 * числа карты Δv с точностью < 1.5% - LKO → Mun 856 (карта 860),
 * LKO → Minmus 921 (карта 930), коррекция Minmus 335 (карта 340),
 * LKO → перехват Duna 1072 (карта 950 + 130 = 1080). Источник чисел карты -
 * ровно такой же расчёт.
 */

import { lowOrbitRadius, type Body } from '../data/bodies';

/**
 * Гравитационная постоянная. KSP внутри использует 6.67408e-11 -
 * расхождение в пятом знаке, на фоне округления карты незаметно.
 */
export const G = 6.6743e-11;

/** Гравитационный параметр тела μ = G·M, м³/с². */
export function mu(body: Body): number {
  return G * body.physical.mass;
}

/** Скорость круговой орбиты радиуса r. */
export function circularSpeed(muCentral: number, r: number): number {
  return Math.sqrt(muCentral / r);
}

export interface HohmannLeg {
  /** Гиперболический избыток на стороне отправления, м/с. */
  readonly vInfDeparture: number;
  /** Гиперболический избыток на стороне прибытия, м/с. */
  readonly vInfArrival: number;
  /** Скорость в перицентре переходной орбиты (внутренний конец), м/с. */
  readonly vPeriapsis: number;
  /** Скорость в апоцентре переходной орбиты (внешний конец), м/с. */
  readonly vApoapsis: number;
}

/**
 * Переход Хомана вокруг центрального тела с орбиты rFrom на орбиту rTo.
 * Возвращает скорости на переходной орбите и избытки скорости
 * относительно тел, движущихся по этим орбитам.
 */
export function hohmann(
  muParent: number,
  rFrom: number,
  rTo: number,
): HohmannLeg {
  const rIn = Math.min(rFrom, rTo);
  const rOut = Math.max(rFrom, rTo);
  const a = (rIn + rOut) / 2;

  const vPeriapsis = Math.sqrt(muParent * (2 / rIn - 1 / a));
  const vApoapsis = Math.sqrt(muParent * (2 / rOut - 1 / a));

  const vInfInner = Math.abs(vPeriapsis - circularSpeed(muParent, rIn));
  const vInfOuter = Math.abs(circularSpeed(muParent, rOut) - vApoapsis);

  const fromIsInner = rFrom <= rTo;
  return {
    vInfDeparture: fromIsInner ? vInfInner : vInfOuter,
    vInfArrival: fromIsInner ? vInfOuter : vInfInner,
    vPeriapsis,
    vApoapsis,
  };
}

/**
 * Δv манёвра с низкой круговой орбиты на гиперболу с избытком vInf
 * (или зеркально - захвата с такой гиперболы). Эффект Оберта учтён:
 * жечь у перицентра выгодно, поэтому формула даёт меньше, чем vInf + запас.
 */
export function escapeBurn(
  muBody: number,
  rLow: number,
  vInf: number,
): number {
  return Math.sqrt(vInf * vInf + (2 * muBody) / rLow) - circularSpeed(muBody, rLow);
}

/**
 * Верхняя оценка коррекции наклонения: 2·v·sin(Δi/2) на скорости v в узле.
 * Худший случай - узел в перицентре перехода, где скорость максимальна.
 * Реальная цена от 0 (плоскости совпали) до этого значения.
 */
export function planeChangeAtNode(vAtNode: number, relIncDeg: number): number {
  return 2 * vAtNode * Math.sin(((relIncDeg / 2) * Math.PI) / 180);
}

/**
 * Взаимное наклонение двух орбит - худший случай, когда узлы противоположны.
 *
 * Наивная сумма наклонений ломается на ретроградных орбитах: у Thatmo в OPM
 * наклонение 161.1°, и сумма с любым спутником даёт больше 180°, чего не
 * бывает - угол между плоскостями всегда ≤ 180°. Отражаем через 360°.
 */
export function relativeInclination(incA: number, incB: number): number {
  const sum = incA + incB;
  return Math.min(sum, 360 - sum);
}

export interface SiblingTransfer {
  /** Манёвр на низкой орбите первого спутника, м/с. */
  readonly dvAtA: number;
  /** Манёвр на низкой орбите второго спутника, м/с. */
  readonly dvAtB: number;
  /** Верхняя оценка коррекции наклонения, м/с. */
  readonly planeChangeMax: number;
  /** Взаимное наклонение - худший случай, градусы. */
  readonly relInclinationDeg: number;
  /** Оценка грубая: эксцентричные орбиты либо троянская пара. */
  readonly approximate: boolean;
  /** Тела делят одну орбиту - нужна перефазировка, а не переход Хомана. */
  readonly coOrbital: boolean;
}

/**
 * Пара манёвров для прямого перелёта между двумя спутниками одного тела.
 * Симметрична: dvAtA - это и отлёт от A в сторону B, и захват у A
 * при движении от B (по обратимости той же переходной орбиты).
 */
export function siblingPair(parent: Body, a: Body, b: Body): SiblingTransfer {
  if (!a.orbit || !b.orbit) {
    throw new Error(`Нет орбитальных данных: ${a.name} / ${b.name}`);
  }

  const leg = hohmann(mu(parent), a.orbit.semiMajorAxis, b.orbit.semiMajorAxis);

  const dvAtA = Math.round(escapeBurn(mu(a), lowOrbitRadius(a), leg.vInfDeparture));
  const dvAtB = Math.round(escapeBurn(mu(b), lowOrbitRadius(b), leg.vInfArrival));

  const relInclinationDeg = relativeInclination(
    a.orbit.inclination,
    b.orbit.inclination,
  );
  const planeChangeMax = Math.round(
    planeChangeAtNode(leg.vPeriapsis, relInclinationDeg),
  );

  // Круговое приближение честно только для почти круговых орбит.
  // Стоковые Bop (e=0.235) и Pol (0.171), в OPM - Nissee (0.72).
  const eccentric = Math.max(a.orbit.eccentricity, b.orbit.eccentricity) > 0.1;

  // Троянские пары (OPM: Polta и Priax) делят одну орбиту. Переход Хомана
  // вырождается в нулевой, хотя реально нужна перефазировка - счёт не тот.
  const coOrbital =
    Math.abs(a.orbit.semiMajorAxis - b.orbit.semiMajorAxis) /
      a.orbit.semiMajorAxis <
    0.01;

  return {
    dvAtA,
    dvAtB,
    planeChangeMax,
    relInclinationDeg,
    approximate: eccentric || coOrbital,
    coOrbital,
  };
}
