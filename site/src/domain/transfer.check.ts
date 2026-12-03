/**
 * Валидация физического калькулятора. Запуск:
 *   npx tsx src/domain/transfer.check.ts
 *
 * Логика проверки: числа карты Δv получены таким же расчётом. Значит если
 * наш калькулятор воспроизводит карту там, где она есть, ему можно верить
 * там, где её нет (перелёты между спутниками).
 */

import { getBody, lowOrbitRadius } from '../data/bodies';
import { escapeBurn, hohmann, mu, planeChangeAtNode, siblingPair } from './transfer';
import { findRoute, findRouteVia, formatDv, MANEUVER_LABEL } from './route';

const kerbin = getBody('kerbin');
const muKerbin = mu(kerbin);
const rLKO = lowOrbitRadius(kerbin);

let failures = 0;

function near(label: string, actual: number, expected: number, tolPct = 5) {
  const diff = Math.abs(actual - expected);
  const pct = (diff / expected) * 100;
  const ok = pct <= tolPct;
  if (!ok) failures++;
  console.log(
    `  ${ok ? '✓' : '✗'} ${label.padEnd(38)} расчёт ${Math.round(actual)
      .toString()
      .padStart(6)}   карта ${expected.toString().padStart(6)}   Δ ${pct.toFixed(1)}%`,
  );
}

console.log('\n=== Калькулятор против чисел карты Δv ===\n');

// Отлёт с низкой орбиты Kerbin к лунам - карта даёт 860 и 930.
for (const [id, mapValue] of [['mun', 860], ['minmus', 930]] as const) {
  const moon = getBody(id);
  const leg = hohmann(muKerbin, rLKO, moon.orbit!.semiMajorAxis);
  near(`LKO → перехват ${moon.name}`, leg.vPeriapsis - Math.sqrt(muKerbin / rLKO), mapValue);
}

// Коррекция наклонения Minmus - карта даёт 340.
{
  const minmus = getBody('minmus');
  const leg = hohmann(muKerbin, rLKO, minmus.orbit!.semiMajorAxis);
  near(
    'коррекция наклонения Minmus',
    planeChangeAtNode(leg.vPeriapsis, minmus.orbit!.inclination),
    340,
    5,
  );
}

// Захват у луны с подлётной траектории - карта даёт 310 и 160.
for (const [id, mapValue] of [['mun', 310], ['minmus', 160]] as const) {
  const moon = getBody(id);
  const leg = hohmann(muKerbin, rLKO, moon.orbit!.semiMajorAxis);
  near(
    `захват у ${moon.name}`,
    escapeBurn(mu(moon), lowOrbitRadius(moon), leg.vInfArrival),
    mapValue,
    12,
  );
}

// Уход к другой планете - карта даёт dvLE + dvK.
for (const [id, mapValue] of [['duna', 1080], ['eve', 1040]] as const) {
  const planet = getBody(id);
  const leg = hohmann(mu(getBody('kerbol')), kerbin.orbit!.semiMajorAxis, planet.orbit!.semiMajorAxis);
  near(
    `LKO → перехват ${planet.name}`,
    escapeBurn(muKerbin, rLKO, leg.vInfDeparture),
    mapValue,
    12,
  );
}

console.log('\n=== Прямые перелёты между спутниками (карта их не знает) ===\n');

for (const [parentId, aId, bId] of [
  ['kerbin', 'mun', 'minmus'],
  ['jool', 'laythe', 'vall'],
  ['jool', 'vall', 'tylo'],
  ['jool', 'tylo', 'bop'],
] as const) {
  const t = siblingPair(getBody(parentId), getBody(aId), getBody(bId));
  const total = t.dvAtA + t.dvAtB;
  console.log(
    `  ${getBody(aId).name} ↔ ${getBody(bId).name}`.padEnd(24) +
      `отлёт ${t.dvAtA.toString().padStart(5)}   захват ${t.dvAtB.toString().padStart(5)}` +
      `   наклонение 0–${t.planeChangeMax}` +
      `   итого ${total}–${total + t.planeChangeMax}` +
      (t.approximate ? '  ⚠ эксцентриситет' : ''),
  );
}

console.log('\n=== Mun → Minmus: прямой перелёт против крюка через Kerbin ===\n');
{
  const r = findRoute('mun:low', 'minmus:low', { aerobraking: false })!;
  for (const s of r.steps) {
    console.log(
      `  ${formatDv(s.dv, s.dvMax).padStart(14)}  ${MANEUVER_LABEL[s.kind].padEnd(24)} ${s.from} → ${s.to}`,
    );
  }
  console.log(`  ИТОГО: ${formatDv(r.totalMin, r.totalMax)}`);
  console.log('  (без этих рёбер граф уходил через низкую орбиту Kerbin за ~1400+ м/с)');
}

console.log('\n=== Промежуточная точка: Kerbin → Mun → Minmus ===\n');
{
  const r = findRouteVia('kerbin:surface', ['mun:surface'], 'minmus:surface', {
    aerobraking: true,
  })!;
  for (const s of r.steps) {
    console.log(
      `  ${formatDv(s.dv, s.dvMax).padStart(14)}  ${MANEUVER_LABEL[s.kind].padEnd(24)} ${s.from} → ${s.to}`,
    );
  }
  console.log(`  ИТОГО: ${formatDv(r.totalMin, r.totalMax)}`);

  const direct = findRoute('kerbin:surface', 'minmus:surface', { aerobraking: true })!;
  console.log(`  Напрямую без Mun: ${formatDv(direct.totalMin, direct.totalMax)}`);
}

console.log(failures === 0 ? '\nВсе сверки пройдены.\n' : `\nНе сошлось: ${failures}\n`);
