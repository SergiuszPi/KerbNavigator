/**
 * Генерирует справочник выверенных значений Δv для плагина.
 *
 * Источник - стоковые данные сайта, то есть общепринятая карта Δv. Таблица
 * из семнадцати тел по восемь полей набирается руками ровно один раз - с
 * гарантированной опечаткой, поэтому она генерируется.
 *
 * Запуск: npm run gen:known
 */

import { writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { BODIES } from '../src/data/bodies';

const OUT = resolve(
  import.meta.dirname,
  '../../plugin/src/KerbNavigator.Plugin/PathFinder/Game/KnownDeltaV.cs',
);

/** Поля, зависящие только от самого тела: переезд орбиты их не портит. */
const LOCAL = ['groundToLow', 'lowToElliptical', 'ellipticalToIntercept',
               'toKeostationary'] as const;

/** Поля, зависящие от орбиты и родителя: при переносе тела недействительны. */
const LINK = ['lowToIntercept', 'toKerbolTransfer', 'interceptToParentLow',
              'interceptToParentElliptical', 'planeChange'] as const;

function csDouble(v: number | null | undefined): string {
  return v === null || v === undefined ? 'null' : String(v);
}

const rows = BODIES.map((b) => {
  const dv = b.dv as unknown as Record<string, number | null | undefined>;
  const fields = [...LOCAL, ...LINK]
    .map((f) => `${f}: ${csDouble(dv[f])}`)
    .join(', ');

  return `                // ${b.name}: ${fields}
                Add("${b.id}", ${b.physical.radius}, ${b.parent === null ? 'null' : `"${b.parent}"`}, ${b.orbit ? b.orbit.semiMajorAxis : 0},
                    ${csDouble(dv.groundToLow)}, ${csDouble(dv.lowToElliptical)}, ${csDouble(dv.ellipticalToIntercept)}, ${csDouble(dv.toKeostationary)},
                    ${csDouble(dv.lowToIntercept)}, ${csDouble(dv.toKerbolTransfer)}, ${csDouble(dv.interceptToParentLow)}, ${csDouble(dv.interceptToParentElliptical)}, ${csDouble(dv.planeChange)});`;
});

const source = `using System;
using System.Collections.Generic;

namespace KerbNavigator.PathFinder.Game
{
    /// <summary>
    /// Выверенные сообществом значения Δv из общепринятой карты Δv.
    /// <para>
    /// ФАЙЛ СГЕНЕРИРОВАН: site/scripts/gen-known-dv.ts, источник -
    /// site/src/data/bodies.ts. Править руками бессмысленно, изменения
    /// затрутся. Перегенерировать: cd site &amp;&amp; npm run gen:known
    /// </para>
    /// <para>
    /// ИЕРАРХИЯ ИСТОЧНИКОВ: известное значение бьёт расчётное. Эти числа
    /// получены из тысяч реальных полётов; формулы плагина под них же и
    /// калибровались, поэтому приближать ими карту - заведомо хуже.
    /// Расчёт остаётся для тел планетных паков, где выверенных чисел нет.
    /// </para>
    /// <para>
    /// ДВА УРОВНЯ ПРОВЕРКИ ПРИМЕНИМОСТИ:
    /// «местные» величины (подъём, отлёт с орбиты, синхронная орбита)
    /// зависят только от самого тела и проверяются по радиусу;
    /// «связные» (перелёт к родителю, к хабу, коррекция наклонения) зависят
    /// от орбиты и родителя - при переносе тела недействительны. Именно этот
    /// случай даёт OPM: Eeloo переезжает от Кербол к Sarnus, и её стоковые
    /// 1140 м/с до хаба перестают что-либо значить.
    /// </para>
    /// </summary>
    public static class KnownDeltaV
    {
        /// <summary>Допуск на радиус и большую полуось: 1%.</summary>
        private const double Tolerance = 0.01;

        private sealed class Entry
        {
            public double Radius;
            public string ParentId;
            public double SemiMajorAxis;

            public double? GroundToLow;
            public double? LowToElliptical;
            public double? EllipticalToIntercept;
            public double? ToKeostationary;

            public double? LowToIntercept;
            public double? ToKerbolTransfer;
            public double? InterceptToParentLow;
            public double? InterceptToParentElliptical;
            public double? PlaneChange;
        }

        private static readonly Dictionary<string, Entry> Table =
            new Dictionary<string, Entry>();

        static KnownDeltaV()
        {
${rows.join('\n')}
        }

        private static void Add(string id, double radius, string parentId,
                                double semiMajorAxis,
                                double? groundToLow, double? lowToElliptical,
                                double? ellipticalToIntercept, double? toKeostationary,
                                double? lowToIntercept, double? toKerbolTransfer,
                                double? interceptToParentLow,
                                double? interceptToParentElliptical,
                                double? planeChange)
        {
            Table[id] = new Entry
            {
                Radius = radius,
                ParentId = parentId,
                SemiMajorAxis = semiMajorAxis,
                GroundToLow = groundToLow,
                LowToElliptical = lowToElliptical,
                EllipticalToIntercept = ellipticalToIntercept,
                ToKeostationary = toKeostationary,
                LowToIntercept = lowToIntercept,
                ToKerbolTransfer = toKerbolTransfer,
                InterceptToParentLow = interceptToParentLow,
                InterceptToParentElliptical = interceptToParentElliptical,
                PlaneChange = planeChange,
            };
        }

        /// <summary>
        /// Игра зовёт звезду Sun, карта Δv и сообщество - Kerbol. Без этой
        /// нормализации проверка на перенос тела считала, что ВСЕ планеты
        /// переехали на другую орбиту, и связные значения карты не применялись
        /// ни к одной из них: коррекция наклонения Moho падала с 2520 до 850.
        /// </summary>
        private static string Normalise(string id)
        {
            return id == "sun" ? "kerbol" : id;
        }

        private static bool Close(double actual, double expected)
        {
            if (expected == 0.0) return actual == 0.0;
            return Math.Abs(actual - expected) / expected <= Tolerance;
        }

        private static Entry Lookup(KerbNavigator.Domain.PathFinder.IBodyData body, bool needsOrbit)
        {
            Entry entry;
            if (body.Id == null || !Table.TryGetValue(Normalise(body.Id), out entry))
            {
                return null;
            }

            // Переразмерено модом - выверенные числа к телу не относятся.
            if (!Close(body.Radius, entry.Radius))
            {
                return null;
            }

            if (!needsOrbit)
            {
                return entry;
            }

            // Тело перенесено на другую орбиту: связные величины недействительны.
            if (Normalise(body.ParentId) != entry.ParentId)
            {
                return null;
            }
            if (entry.SemiMajorAxis > 0.0 && !Close(body.SemiMajorAxis, entry.SemiMajorAxis))
            {
                return null;
            }

            return entry;
        }

        public static double? GroundToLow(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, false);
            return e != null ? e.GroundToLow : null;
        }

        public static double? LowToElliptical(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, false);
            return e != null ? e.LowToElliptical : null;
        }

        public static double? EllipticalToIntercept(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, false);
            return e != null ? e.EllipticalToIntercept : null;
        }

        public static double? ToKeostationary(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, false);
            return e != null ? e.ToKeostationary : null;
        }

        public static double? LowToIntercept(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, true);
            return e != null ? e.LowToIntercept : null;
        }

        public static double? ToKerbolTransfer(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, true);
            return e != null ? e.ToKerbolTransfer : null;
        }

        public static double? InterceptToParentLow(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, true);
            return e != null ? e.InterceptToParentLow : null;
        }

        public static double? InterceptToParentElliptical(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, true);
            return e != null ? e.InterceptToParentElliptical : null;
        }

        public static double? PlaneChange(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, true);
            return e != null ? e.PlaneChange : null;
        }
    }
}
`;

writeFileSync(OUT, source, 'utf8');
console.log(`Справочник записан: ${OUT}`);
console.log(`  тел: ${BODIES.length}`);
