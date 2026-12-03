/**
 * СВЕРКА расчётных данных с правдой из игры.
 *
 * Плагин выгружает характеристики тел в JSON (см. plugin/.../BodyExport.cs),
 * этот скрипт сравнивает их с тем, что лежит в data/bodies.ts и
 * data/bodies.opm.ts.
 *
 * Что сверяется и что нет:
 *   ✔ радиус, μ, сфера влияния, атмосфера, орбита - игра знает точно
 *   ✔ рельеф и высота низкой орбиты - то, ради чего всё затевалось
 *   ✘ Δv - таких чисел у игры нет, сверять не с чем
 *
 * Запуск:
 *   npm run compare -- "путь/к/bodies-truth.json"
 * Без аргумента берётся стандартный путь установки Steam.
 */

import { readFileSync, existsSync } from 'node:fs';
import { PACKS, type PackId } from '../src/data/packs';
import { G } from '../src/domain/transfer';
import type { Body } from '../src/data/bodies';

const DEFAULT_PATH =
  'C:/Program Files (x86)/Steam/steamapps/common/Kerbal Space Program/' +
  'GameData/KerbNavigator/PluginData/bodies-truth.json';

interface TruthBody {
  id: string;
  name: string;
  parent: string | null;
  radius: number;
  gravParameter: number;
  soiRadius: number | null;
  atmosphereHeight: number;
  highestTerrain: number;
  lowOrbitAltitude: number;
  semiMajorAxis: number;
  inclination: number;
  eccentricity: number;
  canLand: boolean;
}

interface Truth {
  kspVersion: string;
  bodyCount: number;
  homeBody: string;
  rootBody: string;
  mods: string[];
  bodies: TruthBody[];
}

/** Допустимое расхождение по каждому полю, доля. */
const TOLERANCE: Record<string, number> = {
  'радиус': 0.001,
  'μ': 0.005,
  'сфера влияния': 0.01,
  'атмосфера': 0.001,
  'большая полуось': 0.001,
  'наклонение': 0.02,
  'эксцентриситет': 0.05,
  'низкая орбита': 0.15,
};

let passed = 0;
let failed = 0;
const problems: string[] = [];

function compare(
  body: string,
  field: string,
  ours: number,
  truth: number | null | undefined,
): void {
  // Поля, которых нет в выгрузке, пропускаем молча: старая версия плагина
  // могла экспортировать меньше, чем умеет нынешняя.
  if (truth === null || truth === undefined) {
    return;
  }

  const tol = TOLERANCE[field] ?? 0.01;

  // Абсолютные нули сравниваем напрямую: относительная разница не определена.
  if (truth === 0 && ours === 0) {
    passed++;
    return;
  }
  if (truth === 0 || ours === 0) {
    const same = Math.abs(ours - truth) < 1;
    if (same) passed++;
    else {
      failed++;
      problems.push(`${body} · ${field}: наше ${fmt(ours)}, в игре ${fmt(truth)}`);
    }
    return;
  }

  const delta = Math.abs(ours - truth) / Math.abs(truth);
  if (delta <= tol) {
    passed++;
  } else {
    failed++;
    problems.push(
      `${body} · ${field}: наше ${fmt(ours)}, в игре ${fmt(truth)} ` +
        `(${(delta * 100).toFixed(1)}%)`,
    );
  }
}

/**
 * Игра зовёт звезду `Sun`, сообщество и карта Δv - `Kerbol`. Мы держим
 * второе имя, потому что все справочники пользуются им. Для сверки имена
 * приводятся к одному виду.
 */
function normaliseId(id: string | null): string | null {
  if (id === null) return null;
  return id === 'sun' ? 'kerbol' : id;
}

function fmt(v: number): string {
  if (Math.abs(v) >= 1e6) return v.toExponential(4);
  if (Number.isInteger(v)) return v.toLocaleString('ru-RU');
  return v.toFixed(3);
}

function ourLowOrbit(b: Body): number {
  return b.lowOrbitAltitude;
}

// ---------------------------------------------------------------------------

const path = process.argv[2] ?? DEFAULT_PATH;

if (!existsSync(path)) {
  console.error(`Файл выгрузки не найден: ${path}`);
  console.error('Запустите игру, откройте окно плагина и нажмите');
  console.error('«Выгрузить набор тел в файл».');
  process.exit(2);
}

// Старые выгрузки писались с меткой порядка байтов - JSON.parse на ней падает.
const raw = readFileSync(path, 'utf8').replace(/^﻿/, '');
const truth: Truth = JSON.parse(raw);

console.log('Сверка расчётных данных с правдой из игры');
console.log('='.repeat(70));
console.log(`KSP ${truth.kspVersion}, тел: ${truth.bodyCount}, ` +
            `домашнее: ${truth.homeBody}`);

// По количеству тел решаем, с каким паком сверять.
const packId: PackId = truth.bodyCount > 20 ? 'opm' : 'stock';
const pack = PACKS[packId];
console.log(`Сверяем с паком: ${pack.name} (${pack.bodies.length} тел)`);

const interesting = truth.mods.filter((m) =>
  /kopernicus|opm|outer|parallax|principia|realism|jnsq|sigma/i.test(m),
);
if (interesting.length > 0) {
  console.log(`Значимые моды: ${interesting.join(', ')}`);
}
console.log('='.repeat(70));

const ourById = new Map(pack.bodies.map((b) => [b.id as string, b]));
const truthById = new Map(
  truth.bodies.map((b) => [normaliseId(b.id) as string, b]),
);

/** Расхождения по высоте низкой орбиты, показываются отдельно. */
const lowOrbitNotes: string[] = [];

// --- тела, которых нет с той или другой стороны ---------------------------

const missingInOurs = truth.bodies.filter(
  (t) => !ourById.has(normaliseId(t.id) as string),
);
const missingInTruth = pack.bodies.filter((b) => !truthById.has(b.id as string));

if (missingInOurs.length > 0) {
  console.log(`\nЕсть в игре, нет у нас (${missingInOurs.length}):`);
  for (const b of missingInOurs) console.log(`  ${b.name} (родитель ${b.parent})`);
  failed += missingInOurs.length;
}
if (missingInTruth.length > 0) {
  console.log(`\nЕсть у нас, нет в игре (${missingInTruth.length}):`);
  for (const b of missingInTruth) console.log(`  ${b.name}`);
  failed += missingInTruth.length;
}

// --- поля -----------------------------------------------------------------

for (const t of truth.bodies) {
  const ours = ourById.get(normaliseId(t.id) as string);
  if (!ours) continue;

  compare(t.name, 'радиус', ours.physical.radius, t.radius);
  compare(t.name, 'μ', G * ours.physical.mass, t.gravParameter);

  if (t.soiRadius !== null && ours.physical.soiRadius !== null) {
    compare(t.name, 'сфера влияния', ours.physical.soiRadius, t.soiRadius);
  }

  compare(t.name, 'атмосфера',
    ours.atmosphere ? ours.atmosphere.height : 0, t.atmosphereHeight);

  if (ours.orbit) {
    compare(t.name, 'большая полуось', ours.orbit.semiMajorAxis, t.semiMajorAxis);
    compare(t.name, 'наклонение', ours.orbit.inclination, t.inclination);
    compare(t.name, 'эксцентриситет', ours.orbit.eccentricity, t.eccentricity);
  }

  // Высота низкой орбиты - соглашение, а не факт.
  //   • для стоковых тел эталон - карта Δv: её значения ниже, но именно под
  //     них посчитаны Δv, и менять их нельзя;
  //   • для тел OPM своего эталона нет, поэтому берём рельеф из игры.
  const fromMap = ours.dvProvenance !== 'computed';
  const lowDelta =
    Math.abs(ourLowOrbit(ours) - t.lowOrbitAltitude) / t.lowOrbitAltitude;

  if (lowDelta > 0.05) {
    const line =
      `${t.name.padEnd(9)} наше ${(ourLowOrbit(ours) / 1000).toFixed(1).padStart(6)} км` +
      `   в игре ${(t.lowOrbitAltitude / 1000).toFixed(1).padStart(6)} км` +
      `   (${(lowDelta * 100).toFixed(0)}%)`;
    if (fromMap) {
      lowOrbitNotes.push(`  · ${line}   [карта Δv, менять нельзя]`);
      passed++;
    } else {
      lowOrbitNotes.push(`  ✗ ${line}   [надо поправить]`);
      failed++;
    }
  } else {
    passed++;
  }

  // Родитель - не число, сверяем отдельно: у OPM Eeloo переезжает к Sarnus,
  // и ошибка здесь ломает весь граф.
  const ourParent = ours.parent ?? null;
  if (ourParent !== normaliseId(t.parent)) {
    failed++;
    problems.push(
      `${t.name} · родитель: наше ${ourParent ?? '-'}, ` +
        `в игре ${normaliseId(t.parent) ?? '-'}`,
    );
  } else {
    passed++;
  }
}

// --- рельеф: у нас его нет, у игры есть -----------------------------------

const noTerrain = pack.bodies.filter(
  (b) => b.physical.highestTerrain === null && truthById.has(b.id as string),
);
if (noTerrain.length > 0) {
  console.log(`\nРельеф известен из игры, но не заполнен у нас (${noTerrain.length}):`);
  for (const b of noTerrain) {
    const t = truthById.get(b.id as string)!;
    console.log(`  ${b.name.padEnd(9)} ${t.highestTerrain.toFixed(0).padStart(7)} м` +
                `  →  низкая орбита ${(t.lowOrbitAltitude / 1000).toFixed(1)} км`);
  }
}

// --- итог -----------------------------------------------------------------

if (lowOrbitNotes.length > 0) {
  console.log(`\nВысоты низких орбит (${lowOrbitNotes.length}):`);
  for (const n of lowOrbitNotes) console.log(n);
}

console.log('\n' + '='.repeat(70));
if (problems.length > 0) {
  console.log(`Расхождения (${problems.length}):`);
  for (const p of problems) console.log(`  ✗ ${p}`);
} else {
  console.log('  ✓ расхождений нет');
}
console.log('='.repeat(70));
console.log(`Совпало: ${passed}, разошлось: ${failed}`);

process.exit(failed === 0 ? 0 : 1);
