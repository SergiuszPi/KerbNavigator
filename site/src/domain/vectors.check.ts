/**
 * ПРОВЕРКА ПО ЭТАЛОННЫМ ВЕКТОРАМ.
 *
 * Держит реализацию на TypeScript в согласии с зафиксированным контрактом.
 * Тот же файл читают тесты на C# - расхождение реализаций становится
 * падающей проверкой, а не сюрпризом через полгода.
 *
 * Если проверка упала, есть ровно два honest варианта:
 *   1. Изменение непреднамеренное - чинить код;
 *   2. Изменение осознанное - перегенерировать векторы (`npm run gen:vectors`)
 *      и посмотреть глазами на диff: он покажет, что именно поехало.
 *
 * Перегенерировать «чтобы позеленело», не читая диффа, - значит выбросить
 * весь смысл этой проверки.
 */

import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { PACKS, type PackId } from '../data/packs';
import { buildGraph } from './graph';
import { findRoute } from './route';

const VECTORS = resolve(import.meta.dirname, '../../../shared/vectors.json');

let passed = 0;
let failed = 0;

function ok(what: string): void {
  passed++;
  console.log(`  ✓ ${what}`);
}

/** Сколько различий печатать, прежде чем оборвать. */
const MAX_DIFFS = 6;

function short(v: unknown): string {
  const s = JSON.stringify(v);
  return s !== undefined && s.length > 160 ? s.slice(0, 157) + '…' : String(s);
}

/** Ключи, значения которых разошлись, в виде «ключ: было → стало». */
function diffFields(expected: unknown, actual: unknown): string[] {
  if (
    !expected || !actual ||
    typeof expected !== 'object' || typeof actual !== 'object' ||
    Array.isArray(expected) || Array.isArray(actual)
  ) {
    return [];
  }

  const e = expected as Record<string, unknown>;
  const a = actual as Record<string, unknown>;
  const out: string[] = [];

  for (const key of new Set([...Object.keys(e), ...Object.keys(a)])) {
    if (JSON.stringify(e[key]) !== JSON.stringify(a[key])) {
      out.push(`${key}: ${short(e[key])} → ${short(a[key])}`);
    }
  }
  return out;
}

/**
 * Печатает РАЗЛИЧИЯ, а не оба значения целиком.
 *
 * Наивный вывод обеих сторон на массиве из 123 рёбер даёт 40 КБ, в которых
 * ничего не найти. Здесь сравнение поэлементное, и видно ровно то, что поехало.
 */
function bad(what: string, expected: unknown, actual: unknown): void {
  failed++;
  console.log(`  ✗ ${what}`);

  if (Array.isArray(expected) && Array.isArray(actual)) {
    if (expected.length !== actual.length) {
      console.log(`      длина: ожидалось ${expected.length}, получено ${actual.length}`);
    }

    const byKey = (v: unknown) =>
      v && typeof v === 'object' && 'id' in (v as object)
        ? String((v as { id: unknown }).id)
        : null;

    let shown = 0;
    const seen = new Set<string>();

    for (const item of expected) {
      const key = byKey(item);
      const match = key === null
        ? actual[expected.indexOf(item)]
        : actual.find((a) => byKey(a) === key);

      if (JSON.stringify(match) === JSON.stringify(item)) continue;
      if (key !== null) seen.add(key);

      if (shown++ < MAX_DIFFS) {
        console.log(`      ${key ?? '#' + expected.indexOf(item)}`);
        const fields = diffFields(item, match);
        if (fields.length > 0) {
          // Показываем только поехавшие поля: объект целиком не влезает,
          // и обрезка съедает как раз то, что отличается.
          for (const f of fields) console.log(`        ${f}`);
        } else {
          console.log(`        было:  ${short(item)}`);
          console.log(`        стало: ${short(match)}`);
        }
      }
    }

    // Появившееся с нашей стороны, чего нет в эталоне.
    for (const item of actual) {
      const key = byKey(item);
      if (key === null || seen.has(key)) continue;
      if (!expected.some((e) => byKey(e) === key) && shown++ < MAX_DIFFS) {
        console.log(`      ${key} - лишнее, в эталоне отсутствует`);
      }
    }

    if (shown > MAX_DIFFS) {
      console.log(`      … и ещё ${shown - MAX_DIFFS}`);
    }
    return;
  }

  console.log(`      ожидалось: ${short(expected)}`);
  console.log(`      получено:  ${short(actual)}`);
}

function eq(what: string, actual: unknown, expected: unknown): void {
  if (JSON.stringify(actual) === JSON.stringify(expected)) ok(what);
  else bad(what, expected, actual);
}

// ---------------------------------------------------------------------------

console.log('Проверка по эталонным векторам');
console.log('='.repeat(70));

const vectors = JSON.parse(readFileSync(VECTORS, 'utf8').replace(/^﻿/, ''));

console.log(`Версия контракта: ${vectors.version}`);
console.log('-'.repeat(70));

// --- структура графов ------------------------------------------------------

console.log('Графы:');
for (const packId of Object.keys(vectors.graphs) as PackId[]) {
  const expected = vectors.graphs[packId];
  const graph = buildGraph(PACKS[packId].bodies);

  eq(`${packId}: число узлов`, graph.nodes.size, expected.nodeCount);
  eq(`${packId}: число рёбер`, graph.edges.length, expected.edgeCount);
  eq(`${packId}: состав узлов`, [...graph.nodes].sort(), expected.nodes);

  const actualEdges = graph.edges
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
      approximate: Boolean(e.approximate),
    }))
    .sort((x, y) => x.id.localeCompare(y.id));

  // Поля *Reference из сравнения выкидываются: они лежат в файле как вход
  // для проверок C# и справка для человека, но ничего не утверждают.
  const expectedEdges = expected.edges.map((e: Record<string, unknown>) => {
    const { dvReference, planeChangeReference, ...structure } = e;
    void dvReference;
    void planeChangeReference;
    return structure;
  });

  eq(`${packId}: состав рёбер`, actualEdges, expectedEdges);
}

// --- маршруты --------------------------------------------------------------

console.log('\nМаршруты:');
for (const expected of vectors.routes) {
  const graph = buildGraph(PACKS[expected.pack as PackId].bodies);
  const route = findRoute(expected.from, expected.to, expected.options, graph);

  if (!route) {
    bad(`${expected.name}: маршрут построен`, 'маршрут', null);
    continue;
  }

  const actualSteps = route.steps.map((s) => ({
    kind: s.kind,
    edgeId: s.edgeId,
    body: s.body,
    aerobraked: s.aerobraked,
    isReturn: s.isReturn,
    isRange: s.dvMax !== s.dv,
  }));

  const expectedSteps = expected.steps.map((s: Record<string, unknown>) => ({
    kind: s.kind,
    edgeId: s.edgeId,
    body: s.body,
    aerobraked: s.aerobraked,
    isReturn: s.isReturn,
    isRange: s.isRange,
  }));

  eq(`${expected.name}: последовательность шагов`, actualSteps, expectedSteps);
  eq(`${expected.name}: пометка приближения`, route.approximate, expected.approximate);
}

// ---------------------------------------------------------------------------

console.log('\n' + '='.repeat(70));
console.log(`Зелёных: ${passed}, красных: ${failed}`);

if (failed > 0) {
  console.log('\nЕсли расхождение осознанное - `npm run gen:vectors`,');
  console.log('затем посмотреть diff shared/vectors.json глазами.');
}

process.exit(failed === 0 ? 0 : 1);
