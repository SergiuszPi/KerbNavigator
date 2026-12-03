/**
 * РЕЕСТР ПЛАНЕТНЫХ ПАКОВ - то, что стоит за переключателем в интерфейсе.
 *
 * Граф строится функцией `buildGraph(bodies)`, поэтому смена пака - это
 * подстановка другого массива тел. Ни `graph.ts`, ни `route.ts`, ни
 * `transfer.ts` про паки не знают и знать не должны.
 */

import { BODIES, type Body } from './bodies';
import { BODIES_OPM } from './bodies.opm';

export type PackId = 'stock' | 'opm';

export interface PlanetPack {
  readonly id: PackId;
  readonly name: string;
  /** Короткое пояснение под переключателем. */
  readonly note: string;
  readonly bodies: readonly Body[];
  /**
   * Значения Δv выверены сообществом (сток) либо посчитаны нами (OPM).
   * Интерфейс показывает предупреждение, когда false.
   */
  readonly dvFromMap: boolean;
}

export const PACKS: Record<PackId, PlanetPack> = {
  stock: {
    id: 'stock',
    name: 'Стоковая система',
    note: 'KSP 1.12.5 без модов. Значения Δv из общепринятой карты Δv.',
    bodies: BODIES,
    dvFromMap: true,
  },
  opm: {
    id: 'opm',
    name: 'Outer Planets Mod',
    note:
      'Добавляет Sarnus, Urlum, Neidon и Plock с одиннадцатью спутниками. ' +
      'Eeloo становится спутником Sarnus. Значения Δv расчётные.',
    bodies: BODIES_OPM,
    dvFromMap: false,
  },
};

export const DEFAULT_PACK: PackId = 'stock';

export function getPack(id: PackId): PlanetPack {
  return PACKS[id];
}

/** Список для дропдауна. */
export const PACK_LIST: readonly PlanetPack[] = Object.values(PACKS);
