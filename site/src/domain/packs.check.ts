/**
 * Проверка переключения планетных паков.
 * Запуск: npx tsx src/domain/packs.check.ts
 */

import { getPack, PACK_LIST } from '../data/packs';
import { buildGraph, type NodeId } from './graph';
import { findRoute, formatDv, MANEUVER_LABEL } from './route';

let failures = 0;
function check(label: string, ok: boolean, detail = '') {
  if (!ok) failures++;
  console.log(`  ${ok ? '✓' : '✗'} ${label}${detail ? '  - ' + detail : ''}`);
}

console.log('\n=== Паки ===\n');
for (const p of PACK_LIST) {
  const g = buildGraph(p.bodies);
  console.log(
    `  ${p.name.padEnd(22)} тел ${String(p.bodies.length).padStart(2)}  ` +
      `узлов ${String(g.nodes.size).padStart(3)}  рёбер ${String(g.edges.length).padStart(3)}  ` +
      `Δv ${p.dvFromMap ? 'с карты' : 'расчётные'}`,
  );
}

const stock = buildGraph(getPack('stock').bodies);
const opm = buildGraph(getPack('opm').bodies);

console.log('\n=== Регрессия: сток не изменился ===\n');
{
  const r = findRoute('kerbin:surface', 'minmus:surface', { returnTrip: false }, stock)!;
  check('Kerbin → Minmus = 4670 – 5010', r.totalMin === 4670 && r.totalMax === 5010,
    formatDv(r.totalMin, r.totalMax));
  const d = findRoute('kerbin:surface', 'duna:surface', { aerobraking: false }, stock)!;
  check('Kerbin → Duna = 6540 – 6550', d.totalMin === 6540 && d.totalMax === 6550,
    formatDv(d.totalMin, d.totalMax));
  const e = findRoute('kerbin:surface', 'eeloo:surface', { aerobraking: false }, stock);
  check('Eeloo в стоке - планета, маршрут есть', e !== null,
    e ? formatDv(e.totalMin, e.totalMax) : 'нет');
}

console.log('\n=== OPM: Eeloo переехала к Sarnus ===\n');
{
  const eeloo = getPack('opm').bodies.find((b) => b.id === 'eeloo')!;
  check('type = moon', eeloo.type === 'moon', eeloo.type);
  check('parent = sarnus', eeloo.parent === 'sarnus', String(eeloo.parent));
  check('нет toKerbolTransfer', eeloo.dv.toKerbolTransfer === undefined);
  check('физика стоковая (радиус 210 км)', eeloo.physical.radius === 210_000);
}

function show(title: string, from: NodeId, to: NodeId, opts = {}) {
  console.log(`\n--- ${title} ---`);
  const r = findRoute(from, to, opts, opm);
  if (!r) { console.log('  маршрута нет'); return null; }
  for (const s of r.steps) {
    console.log(
      `  ${formatDv(s.dv, s.dvMax).padStart(15)}  ${MANEUVER_LABEL[s.kind].padEnd(24)} ${s.from} → ${s.to}` +
        (s.aerobraked ? `  (было ${s.dvBeforeAerobraking})` : ''),
    );
  }
  console.log(`  ИТОГО: ${formatDv(r.totalMin, r.totalMax)}${r.approximate ? '   ⚠ приблизительно' : ''}`);
  return r;
}

console.log('\n=== OPM: маршруты ===');
show('Kerbin → Eeloo (теперь через систему Sarnus)', 'kerbin:surface', 'eeloo:surface', { aerobraking: false });
show('Kerbin → Tekto, аэроторможение', 'kerbin:surface', 'tekto:surface', { aerobraking: true });
show('Kerbin → Thatmo - ретроградная орбита', 'kerbin:surface', 'thatmo:low', { aerobraking: true });
show('Tal - луна луны Urlum', 'kerbin:surface', 'tal:surface', { aerobraking: false });
show('Slate ↔ Tekto - прямой перелёт между спутниками Sarnus', 'slate:low', 'tekto:low', { aerobraking: false });
show('Polta ↔ Priax - троянская пара', 'polta:low', 'priax:low', { aerobraking: false });

console.log('\n=== Достижимость всех тел OPM от Kerbin ===\n');
for (const b of getPack('opm').bodies) {
  if (b.id === 'kerbin' || b.id === 'kerbol') continue;
  const target = b.canLand ? `${b.id}:surface` : `${b.id}:low`;
  const r = findRoute('kerbin:surface', target, { aerobraking: false }, opm);
  check(b.name.padEnd(8), r !== null, r ? formatDv(r.totalMin, r.totalMax) : 'НЕДОСТИЖИМО');
}

console.log(failures === 0 ? '\nВсе проверки пройдены.\n' : `\nНе сошлось: ${failures}\n`);
