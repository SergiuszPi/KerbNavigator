/**
 * Проверка модели маршрутов. Запуск: `npx tsx src/domain/route.check.ts`
 *
 * Сверяет расчёт с двумя источниками:
 *   1. Сторонний планировщик Δv - там, где он прав.
 *   2. Ожидаемая физика - там, где он ошибается.
 */

import { findRoute, formatDv, MANEUVER_LABEL } from './route';
import type { NodeId } from './graph';

function show(title: string, from: NodeId, to: NodeId, opts = {}) {
  console.log(`\n${'='.repeat(72)}\n${title}\n${'='.repeat(72)}`);
  const route = findRoute(from, to, opts);
  if (!route) {
    console.log('  Маршрут не найден');
    return null;
  }

  let leg = '';
  for (const s of route.steps) {
    const nextLeg = s.isReturn ? 'ОБРАТНО' : 'ТУДА';
    if (nextLeg !== leg) {
      leg = nextLeg;
      console.log(`\n  --- ${leg} ---`);
    }
    const dv = formatDv(s.dv, s.dvMax).padStart(16);
    const saved = s.aerobraked ? `  (было ${s.dvBeforeAerobraking}, аэроторможение)` : '';
    console.log(`  ${dv}  ${MANEUVER_LABEL[s.kind].padEnd(24)} ${s.from} → ${s.to}${saved}`);
  }

  console.log(`\n  ИТОГО: ${formatDv(route.totalMin, route.totalMax)}`);
  if (route.aerobrakingSavings) {
    console.log(`  Аэроторможение сэкономило: ${route.aerobrakingSavings} м/с`);
  }
  if (route.approximate) console.log('  ⚠ маршрут приблизительный');
  return route;
}

function expect(label: string, actual: number, wanted: number) {
  const ok = actual === wanted;
  console.log(`  ${ok ? '✓' : '✗'} ${label}: получено ${actual}, ожидалось ${wanted}`);
  return ok;
}

// --- 1. Kerbin → Minmus, только туда. Сверка со сторонним планировщиком. -----------------
show('Kerbin → Minmus, посадка, без возврата', 'kerbin:surface', 'minmus:surface', {
  aerobraking: true,
  returnTrip: false,
});
console.log('\n  Сверка со сторонним планировщиком:');
{
  const r = findRoute('kerbin:surface', 'minmus:surface', { returnTrip: false })!;
  expect('туда, минимум (сторонний: 3400+1090+180)', r.totalMin, 4670);
  expect('туда, максимум (сторонний: 3400+1430+180)', r.totalMax, 5010);
}

// --- 2. Тот же маршрут с возвратом. Здесь сторонний планировщик завышает. ---------------
show('Kerbin → Minmus, посадка + возврат, аэроторможение', 'kerbin:surface', 'minmus:surface', {
  aerobraking: true,
  returnTrip: true,
});
console.log('\n  Сторонний планировщик даёт 5940 – 6620 м/с. Ожидаем существенно меньше:');
{
  const r = findRoute('kerbin:surface', 'minmus:surface', {
    aerobraking: true,
    returnTrip: true,
  })!;
  expect('возврат = 180 (взлёт) + 160 (отлёт) + 0 + 0', r.totalMin, 5010);
}

// --- 3. Kerbin → Duna. Полная цепочка через эллиптические орбиты. ----------
show('Kerbin → Duna, посадка, без возврата, БЕЗ аэроторможения', 'kerbin:surface', 'duna:surface', {
  aerobraking: false,
  returnTrip: false,
});
console.log('\n  Сверка со сторонним планировщиком (3400 + 1690 транзит + 1450 посадка):');
{
  const r = findRoute('kerbin:surface', 'duna:surface', {
    aerobraking: false,
    returnTrip: false,
  })!;
  expect('туда, минимум', r.totalMin, 6540);
  expect('туда, максимум (+10 наклонение)', r.totalMax, 6550);
}

// --- 4. Аэроторможение у Duna. --------------------------------------------
show('Kerbin → Duna, посадка, С аэроторможением', 'kerbin:surface', 'duna:surface', {
  aerobraking: true,
  returnTrip: false,
});

// --- 5. Межпланетный маршрут минуя Kerbin - должен быть помечен. -----------
show('Duna → Jool (низкая орбита), проверка флага approximate', 'duna:low', 'jool:low', {
  aerobraking: false,
});

// --- 6. Kerbin → кеосинхронная орбита. Данные есть, сторонний планировщик не использует. -
show('Kerbin → кеосинхронная орбита', 'kerbin:surface', 'kerbin:keostationary', {
  aerobraking: false,
});

// --- 7. Tylo: самая тяжёлая посадка, аэроторможение не помогает. -----------
show('Kerbin → Tylo, посадка + возврат', 'kerbin:surface', 'tylo:surface', {
  aerobraking: true,
  returnTrip: true,
});
