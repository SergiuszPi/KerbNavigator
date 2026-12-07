/**
 * ГЕНЕРАТОР ЭТАЛОННЫХ ВЕКТОРОВ - контракт между реализациями на TypeScript
 * и C# (DEVELOPMENT.md §7, шаг A).
 *
 * ЧТО ЗАКРЕПЛЯЕТСЯ: структура и логика.
 *   • какие узлы и рёбра строятся из набора тел;
 *   • какая последовательность рёбер выбирается под заданные «откуда/куда»;
 *   • какие рёбра обнуляет аэроторможение;
 *   • где коррекция плоскости выносится отдельным шагом.
 *
 * ЧТО НЕ ЗАКРЕПЛЯЕТСЯ: сами значения Δv. Плагин считает их через `Orbit`
 * самой игры, а не портом `transfer.ts` - если зафиксировать числа, сравнивать
 * будет не с чем и весь смысл сверки пропадёт. Числа кладутся в поле
 * `dvReference` СПРАВОЧНО и ничего не утверждают.
 *
 * Запуск: npm run gen:vectors
 */

import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { PACKS, type PackId } from '../src/data/packs';
import { buildGraph, type Graph } from '../src/domain/graph';
import { findRoute, type RouteOptions } from '../src/domain/route';

const OUT = resolve(import.meta.dirname, '../../shared/vectors.json');

interface Case {
  readonly name: string;
  readonly pack: PackId;
  readonly from: string;
  readonly to: string;
  readonly options: Partial<RouteOptions>;
  /** Что именно проверяет случай - чтобы падение было понятным. */
  readonly checks: string;
}

/**
 * Случаи подобраны так, чтобы каждый закрывал отдельную ветку логики.
 * Добавляя новый, пиши в `checks`, ЗАЧЕМ он - иначе через полгода никто не
 * поймёт, можно ли его трогать.
 */
const CASES: readonly Case[] = [
  {
    name: 'kerbin-minmus-landing-return',
    pack: 'stock',
    from: 'kerbin:surface',
    to: 'minmus:surface',
    options: { aerobraking: true, returnTrip: true },
    checks:
      'Обратный путь считается заново, а не отражается: аэроторможение ' +
      'обнуляет захват у Kerbin, коррекция плоскости на возврате не берётся.',
  },
  {
    name: 'kerbin-minmus-no-aerobraking',
    pack: 'stock',
    from: 'kerbin:surface',
    to: 'minmus:surface',
    options: { aerobraking: false, returnTrip: true },
    checks: 'Без аэроторможения возврат дороже - проверяет, что флаг вообще влияет.',
  },
  {
    name: 'kerbin-duna-landing',
    pack: 'stock',
    from: 'kerbin:surface',
    to: 'duna:surface',
    options: { aerobraking: true, returnTrip: false },
    checks:
      'Межпланетный маршрут через хаб: отлёт, перелёт, коррекция плоскости ' +
      'отдельным шагом, захват, скругление, посадка.',
  },
  {
    name: 'mun-minmus-siblings',
    pack: 'stock',
    from: 'mun:surface',
    to: 'minmus:surface',
    options: { aerobraking: true, returnTrip: false },
    checks:
      'Прямой перелёт между спутниками одной планеты - составное ребро, ' +
      'разворачивается в отлёт, коррекцию и захват.',
  },
  {
    name: 'kerbin-jool-orbit',
    pack: 'stock',
    from: 'kerbin:surface',
    to: 'jool:low',
    options: { aerobraking: true, returnTrip: false },
    checks: 'Газовый гигант: посадки нет, маршрут заканчивается низкой орбитой.',
  },
  {
    name: 'duna-jool-approximate',
    pack: 'stock',
    from: 'duna:low',
    to: 'jool:low',
    options: { aerobraking: true, returnTrip: false },
    checks: 'Перелёт между планетами минуя Kerbin - маршрут помечается приближённым.',
  },
  {
    name: 'kerbin-dres-no-detour',
    pack: 'stock',
    from: 'kerbin:low',
    to: 'dres:low',
    options: { aerobraking: true, returnTrip: false },
    checks:
      'Без остановок к третьей планете не заходит: через Duna с бесплатным ' +
      'аэроторможением и прямым ребром к Dres было дешевле на 100 м/с ' +
      '(2026-12-07), путь обязан идти через хаб.',
  },
  {
    name: 'kerbin-keostationary',
    pack: 'stock',
    from: 'kerbin:surface',
    to: 'kerbin:keostationary',
    options: { aerobraking: true, returnTrip: false },
    checks: 'Синхронная орбита - узел, до которого сторонний планировщик не дошёл.',
  },
  {
    name: 'opm-kerbin-eeloo',
    pack: 'opm',
    from: 'kerbin:surface',
    to: 'eeloo:surface',
    options: { aerobraking: true, returnTrip: false },
    checks:
      'Eeloo в OPM - спутник Sarnus, а не планета. Маршрут обязан идти ' +
      'через систему Sarnus, иначе перенос тела не отработал.',
  },
  {
    name: 'opm-polta-priax-coorbital',
    pack: 'opm',
    from: 'polta:low',
    to: 'priax:low',
    options: { aerobraking: true, returnTrip: false },
    checks:
      'Троянская пара на одной орбите: переход Хомана вырождается, ' +
      'маршрут помечается приближённым.',
  },
  {
    name: 'opm-kerbin-thatmo',
    pack: 'opm',
    from: 'kerbin:surface',
    to: 'thatmo:surface',
    options: { aerobraking: true, returnTrip: false },
    checks:
      'Ретроградная орбита (наклонение 161°): взаимное наклонение должно ' +
      'отражаться через 360°, иначе выйдет больше 180°, чего не бывает.',
  },
];

function graphShape(graph: Graph) {
  return {
    nodeCount: graph.nodes.size,
    edgeCount: graph.edges.length,
    nodes: [...graph.nodes].sort(),
    edges: graph.edges
      .map((e) => ({
        id: e.id,
        a: e.a,
        b: e.b,
        up: e.up,
        down: e.down,
        body: e.body,
        aerobrakeableDown: e.aerobrakeableDown,
        hasPlaneChange: Boolean(e.planeChange),
        composite: Boolean(e.breakdown),
        /** СПРАВОЧНО и как вход для проверок C#. Не утверждается. */
        dvReference: e.dv,
        planeChangeReference: e.planeChange ?? 0,
        approximate: Boolean(e.approximate),
      }))
      .sort((x, y) => x.id.localeCompare(y.id)),
  };
}

/**
 * Исходные данные для проверок на C#.
 *
 * У C# нет `bodies.ts` - в игре тела приходят из `FlightGlobals`. Но чтобы
 * проверить порт БЕЗ запуска игры, нужен тот же вход, из которого строил граф
 * TypeScript. Это тестовая оснастка, а не источник для рантайма: плагин эти
 * числа не читает.
 */
function bodyFixture(packId: PackId) {
  return PACKS[packId].bodies.map((b) => ({
    id: b.id,
    name: b.name,
    type: b.type,
    parent: b.parent ?? null,
    canLand: b.canLand,
    radius: b.physical.radius,
    soiRadius: b.physical.soiRadius,
    atmosphereHeight: b.atmosphere ? b.atmosphere.height : 0,
    lowOrbitAltitude: b.lowOrbitAltitude,
    inclination: b.orbit ? b.orbit.inclination : 0,
    eccentricity: b.orbit ? b.orbit.eccentricity : 0,
    semiMajorAxis: b.orbit ? b.orbit.semiMajorAxis : 0,
    /** Значения Δv, которыми пользовался TypeScript при построении графа. */
    dv: { ...b.dv },
  }));
}

const graphs: Record<string, ReturnType<typeof graphShape>> = {};
const bodies: Record<string, ReturnType<typeof bodyFixture>> = {};
for (const id of ['stock', 'opm'] as const) {
  graphs[id] = graphShape(buildGraph(PACKS[id].bodies));
  bodies[id] = bodyFixture(id);
}

const routes = CASES.map((c) => {
  const graph = buildGraph(PACKS[c.pack].bodies);
  const route = findRoute(c.from, c.to, c.options, graph);

  if (!route) {
    throw new Error(`Случай ${c.name}: маршрут не построен`);
  }

  return {
    name: c.name,
    checks: c.checks,
    pack: c.pack,
    from: c.from,
    to: c.to,
    options: { ...c.options },
    approximate: route.approximate,
    stepCount: route.steps.length,
    steps: route.steps.map((s) => ({
      kind: s.kind,
      edgeId: s.edgeId,
      body: s.body,
      aerobraked: s.aerobraked,
      isReturn: s.isReturn,
      /** Шаг даёт диапазон, а не одно число. Верно только для коррекций. */
      isRange: s.dvMax !== s.dv,
      /** СПРАВОЧНО. Не утверждается: C# считает Δv через Orbit игры. */
      dvReference: s.dv,
      dvMaxReference: s.dvMax,
    })),
    totalMinReference: route.totalMin,
    totalMaxReference: route.totalMax,
  };
});

const vectors = {
  version: 1,
  generatedBy: 'site/scripts/gen-vectors.ts',
  note:
    'Контракт между реализациями на TypeScript и C#. Закрепляет СТРУКТУРУ ' +
    'графа и маршрутов, но НЕ значения Δv: плагин считает их через Orbit ' +
    'игры, и поля *Reference приведены справочно. Перегенерировать: ' +
    'npm run gen:vectors',
  packs: { stock: PACKS.stock.name, opm: PACKS.opm.name },
  bodies,
  graphs,
  routes,
};

mkdirSync(dirname(OUT), { recursive: true });
writeFileSync(OUT, JSON.stringify(vectors, null, 2) + '\n', 'utf8');

console.log(`Эталонные векторы записаны: ${OUT}`);
console.log(`  графов: ${Object.keys(graphs).length}`);
for (const [id, g] of Object.entries(graphs)) {
  console.log(`    ${id.padEnd(6)} узлов ${g.nodeCount}, рёбер ${g.edgeCount}`);
}
console.log(`  маршрутов: ${routes.length}`);
for (const r of routes) {
  console.log(`    ${r.name.padEnd(32)} шагов ${r.stepCount}`);
}
