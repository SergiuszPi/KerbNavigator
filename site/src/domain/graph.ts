/**
 * ГРАФ перелётов: узлы (орбитальные состояния) и рёбра (манёвры).
 *
 * Здесь нет React и нет чисел - только структура. Все Δv берутся из data/bodies.ts.
 *
 * Зачем граф, а не хардкод шагов:
 *   1. Каждое ребро = один манёвр, который игрок реально выполняет.
 *      Значит маршрут показывается пошагово, без схлопывания в «транзит».
 *   2. Маршруты не только от Kerbin. Duna → Jool считается тем же обходом.
 *   3. Карту можно рисовать из этого же графа, а не хранить отдельным SVG.
 */

import {
  BODIES,
  type Body,
  type BodyId,
  getBody,
} from '../data/bodies';
import { siblingPair } from './transfer';

/** Орбитальное состояние. */
export type NodeKind =
  /** На поверхности. */
  | 'surface'
  /** Низкая круговая орбита (высота - в body.lowOrbitAltitude). */
  | 'low'
  /** Эллиптическая орбита до края сферы влияния. */
  | 'elliptical'
  /** Точка перехвата - уже в сфере влияния родителя, но ещё не захвачен. */
  | 'intercept'
  /** Кеосинхронная орбита. Только Kerbin. */
  | 'keostationary';

export type NodeId = string;

/**
 * Общий узел межпланетного пространства.
 *
 * ВАЖНО - это упрощение, унаследованное от карты Δv. В данных карты величина
 * `toKerbolTransfer` означает «от края сферы влияния Kerbin до перехвата
 * планеты». Мы делаем этот узел общим хабом, поэтому:
 *   • маршруты ОТ Kerbin считаются точно;
 *   • маршруты между двумя другими планетами (Duna → Jool) получаются
 *     как сумма двух таких величин - это ЗАВЫШЕННАЯ оценка, потому что
 *     реальный прямой перелёт дешевле.
 * Такие маршруты помечаются флагом `approximate` и должны показываться
 * в интерфейсе с оговоркой.
 */
export const TRANSFER_HUB: NodeId = 'system:transfer';

/**
 * Домашняя планета - точка отсчёта карты Δv. Прямые рёбра к ней не строятся:
 * все маршруты от неё карта описывает выверенными числами.
 */
const HOME_ID: BodyId = 'kerbin';

export type ManeuverKind =
  /** Подъём с поверхности на орбиту. */
  | 'ascent'
  /** Спуск с орбиты на поверхность. */
  | 'descent'
  /** Разгон на отлёт / подъём апоцентра. */
  | 'ejection'
  /** Торможение для захвата в сферу влияния. */
  | 'capture'
  /** Скругление орбиты. */
  | 'circularize'
  /** Межпланетный перелёт. */
  | 'transfer'
  /** Переход между орбитами одного тела (например, на кеосинхронную). */
  | 'orbit-raise'
  /** Коррекция наклонения. Всегда отдельным шагом. */
  | 'plane-change';

/**
 * Один манёвр внутри составного ребра.
 *
 * Нужен там, где переход физически состоит из нескольких жжений в разных
 * местах - например, перелёт Mun → Minmus: отлёт у Mun, коррекция плоскости
 * в узле, захват у Minmus. Без разбивки такой переход схлопнулся бы в одну
 * строку, а вся идея проекта - не схлопывать.
 */
export interface SubManeuver {
  readonly kind: ManeuverKind;
  readonly dv: number;
  /** У какого тела выполняется - для подписи и цвета строки. */
  readonly at: BodyId;
  /** Готовая формулировка «откуда → куда». */
  readonly from: string;
  readonly to: string;
  /** Максимум, если у манёвра есть диапазон (коррекция плоскости). */
  readonly dvMax?: number;
}

export interface Edge {
  readonly id: string;
  /** Конец, который «ниже» - ближе к поверхности либо к центральному телу. */
  readonly a: NodeId;
  /** Конец, который «выше». */
  readonly b: NodeId;
  /** Стоимость манёвра, м/с. Одинакова в обе стороны. */
  readonly dv: number;
  /** Название манёвра при движении a → b. */
  readonly up: ManeuverKind;
  /** Название манёвра при движении b → a. */
  readonly down: ManeuverKind;
  /** В чьей системе происходит манёвр - для подписи и цвета. */
  readonly body: BodyId;
  /**
   * Можно ли заменить манёвр b → a аэродинамическим торможением.
   * Только для тел с атмосферой. Если включена галочка «аэроторможение»,
   * такое ребро в этом направлении стоит 0.
   */
  readonly aerobrakeableDown: boolean;
  /**
   * Максимальная цена коррекции наклонения при прохождении этого ребра, м/с.
   * Выносится в маршрут ОТДЕЛЬНЫМ шагом, а не прибавляется к dv.
   * Именно отсюда берутся все диапазоны «от–до».
   */
  readonly planeChange?: number;
  /** Ребро даёт лишь приблизительную оценку. */
  readonly approximate?: boolean;
  /**
   * Разбивка составного перехода на отдельные манёвры.
   *
   * Функция, а не массив: у коррекции плоскости поля `from`/`to`
   * описательные, а не направленные, поэтому механический разворот массива
   * читался бы задом наперёд. Проще собрать шаги сразу для нужной стороны.
   *
   * @param forward true - движение a → b, false - b → a.
   */
  readonly breakdown?: (forward: boolean) => SubManeuver[];
}

export interface Graph {
  readonly nodes: ReadonlySet<NodeId>;
  readonly edges: readonly Edge[];
  readonly adjacency: ReadonlyMap<NodeId, readonly Edge[]>;
  /**
   * Тела, из которых построен граф.
   *
   * Носится вместе с графом, а не берётся из глобального индекса: при
   * подключённом планетном паке состав тел другой, и у некоторых -
   * например у Eeloo в OPM - отличаются орбита и родитель. Резолвить их
   * через стоковый справочник значило бы показывать чужие числа.
   */
  readonly bodyById: ReadonlyMap<BodyId, Body>;
}

export function nodeId(body: BodyId, kind: NodeKind): NodeId {
  return `${body}:${kind}`;
}

export function parseNode(id: NodeId): { body: BodyId; kind: NodeKind } | null {
  if (id === TRANSFER_HUB) return null;
  const [body, kind] = id.split(':');
  return { body: body as BodyId, kind: kind as NodeKind };
}

/** Второй конец ребра относительно заданного узла. */
export function otherEnd(edge: Edge, from: NodeId): NodeId {
  return edge.a === from ? edge.b : edge.a;
}

/** Манёвр при прохождении ребра из узла `from`. */
export function maneuverFrom(edge: Edge, from: NodeId): ManeuverKind {
  return edge.a === from ? edge.up : edge.down;
}

/** Направление «вниз» - то, где может сработать аэроторможение. */
export function isDownward(edge: Edge, from: NodeId): boolean {
  return edge.b === from;
}

// ---------------------------------------------------------------------------
// Построение
// ---------------------------------------------------------------------------

function edge(e: Omit<Edge, 'id'>): Edge {
  return { ...e, id: `${e.a}->${e.b}` };
}

/** Внутрисистемные рёбра одного тела: поверхность ↔ орбиты ↔ перехват. */
function buildLocalEdges(body: Body): Edge[] {
  const out: Edge[] = [];
  const hasAir = body.atmosphere !== null;
  const { dv } = body;

  if (body.canLand && dv.groundToLow !== null) {
    out.push(
      edge({
        a: nodeId(body.id, 'surface'),
        b: nodeId(body.id, 'low'),
        dv: dv.groundToLow,
        up: 'ascent',
        down: 'descent',
        body: body.id,
        aerobrakeableDown: hasAir,
      }),
    );
  }

  if (dv.lowToElliptical !== undefined) {
    out.push(
      edge({
        a: nodeId(body.id, 'low'),
        b: nodeId(body.id, 'elliptical'),
        dv: dv.lowToElliptical,
        up: 'ejection',
        down: 'circularize',
        body: body.id,
        aerobrakeableDown: hasAir,
      }),
    );
  }

  if (dv.ellipticalToIntercept !== undefined) {
    out.push(
      edge({
        a: nodeId(body.id, 'elliptical'),
        b: nodeId(body.id, 'intercept'),
        dv: dv.ellipticalToIntercept,
        up: 'ejection',
        down: 'capture',
        body: body.id,
        aerobrakeableDown: hasAir,
      }),
    );
  }

  if (dv.lowToIntercept !== undefined) {
    out.push(
      edge({
        a: nodeId(body.id, 'low'),
        b: nodeId(body.id, 'intercept'),
        dv: dv.lowToIntercept,
        up: 'ejection',
        down: 'capture',
        body: body.id,
        aerobrakeableDown: hasAir,
      }),
    );
  }

  if (dv.toKeostationary !== undefined) {
    out.push(
      edge({
        a: nodeId(body.id, 'low'),
        b: nodeId(body.id, 'keostationary'),
        dv: dv.toKeostationary,
        up: 'orbit-raise',
        down: 'orbit-raise',
        body: body.id,
        aerobrakeableDown: false,
      }),
    );
  }

  return out;
}

/** Ребро, связывающее тело с системой родителя. */
function buildLinkEdge(body: Body, lookup: (id: BodyId) => Body): Edge | null {
  const { dv } = body;

  // Луна: перехват стыкуется с орбитой родителя.
  if (body.type === 'moon' && body.parent) {
    const parent = lookup(body.parent);
    const parentHasAir = parent.atmosphere !== null;

    if (dv.interceptToParentLow !== undefined) {
      return edge({
        a: nodeId(parent.id, 'low'),
        b: nodeId(body.id, 'intercept'),
        dv: dv.interceptToParentLow,
        up: 'ejection',
        down: 'capture',
        body: parent.id,
        aerobrakeableDown: parentHasAir,
        planeChange: dv.planeChange || undefined,
      });
    }
    if (dv.interceptToParentElliptical !== undefined) {
      return edge({
        a: nodeId(parent.id, 'elliptical'),
        b: nodeId(body.id, 'intercept'),
        dv: dv.interceptToParentElliptical,
        up: 'ejection',
        down: 'capture',
        body: parent.id,
        aerobrakeableDown: parentHasAir,
        planeChange: dv.planeChange || undefined,
      });
    }
    return null;
  }

  // Kerbin - точка отсчёта карты: край его сферы влияния И ЕСТЬ хаб перелётов.
  if (body.id === 'kerbin') {
    return edge({
      a: nodeId('kerbin', 'elliptical'),
      b: TRANSFER_HUB,
      dv: 0,
      up: 'transfer',
      down: 'transfer',
      body: 'kerbin',
      aerobrakeableDown: false,
    });
  }

  // Прочие планеты (и Кербол) цепляются к хабу.
  if (dv.toKerbolTransfer !== undefined) {
    return edge({
      a: TRANSFER_HUB,
      b: nodeId(body.id, 'intercept'),
      dv: dv.toKerbolTransfer,
      up: 'transfer',
      down: 'transfer',
      body: body.id,
      aerobrakeableDown: false,
      planeChange: dv.planeChange || undefined,
    });
  }

  return null;
}

/**
 * Прямой перелёт между двумя спутниками одного тела: Mun → Minmus,
 * Laythe → Tylo и так далее.
 *
 * Карта Δv такие переходы НЕ описывает - она вся построена относительно
 * Kerbin. Без этих рёбер граф найдёт путь Mun → Minmus через низкую орбиту
 * Kerbin: физически абсурдный крюк примерно за 1400 м/с там, где прямой
 * перелёт стоит около 330.
 *
 * Числа считаются из физики (см. domain/transfer.ts) по массам и орбитам
 * из bodies.ts. Тот же расчёт воспроизводит числа самой карты с точностью
 * лучше 1.5%, так что величины сопоставимы между собой.
 */
function buildSiblingEdge(parent: Body, a: Body, b: Body): Edge | null {
  if (!a.orbit || !b.orbit) return null;

  const t = siblingPair(parent, a, b);
  const aLow = nodeId(a.id, 'low');
  const bLow = nodeId(b.id, 'low');

  // Локальный индекс: describeNode иначе полезет в стоковый справочник,
  // где тел из планетного пака нет.
  const local = new Map<BodyId, Body>([[a.id, a], [b.id, b]]);
  const describe = (id: NodeId) => describeNode(id, local);

  const orbitLabel = (body: Body) => `переходная орбита к ${body.name}`;

  const breakdown = (forward: boolean): SubManeuver[] => {
    const [src, dst] = forward ? [a, b] : [b, a];
    const [dvOut, dvIn] = forward ? [t.dvAtA, t.dvAtB] : [t.dvAtB, t.dvAtA];

    const steps: SubManeuver[] = [
      {
        kind: 'ejection',
        dv: dvOut,
        at: src.id,
        from: describe(nodeId(src.id, 'low')),
        to: orbitLabel(dst),
      },
    ];

    if (t.planeChangeMax > 0) {
      steps.push({
        kind: 'plane-change',
        dv: 0,
        dvMax: t.planeChangeMax,
        at: dst.id,
        from: `взаимное наклонение ${t.relInclinationDeg.toFixed(2)}°`,
        to: dst.name,
      });
    }

    steps.push({
      kind: 'capture',
      dv: dvIn,
      at: dst.id,
      from: orbitLabel(dst),
      to: describe(nodeId(dst.id, 'low')),
    });

    return steps;
  };

  return edge({
    a: aLow,
    b: bLow,
    dv: t.dvAtA + t.dvAtB,
    up: 'transfer',
    down: 'transfer',
    body: parent.id,
    // Атмосфера родителя тут ни при чём: корабль остаётся в его системе
    // и к поверхности не приближается.
    aerobrakeableDown: false,
    planeChange: t.planeChangeMax || undefined,
    approximate: t.approximate,
    breakdown,
  });
}

export function buildGraph(bodies: readonly Body[] = BODIES): Graph {
  const edges: Edge[] = [];

  // Индекс строится ПЕРВЫМ: рёбра резолвят родителей через него, а не через
  // стоковый справочник, иначе тела планетного пака не находятся.
  const bodyById = new Map(bodies.map((b) => [b.id, b]));
  const lookup = (id: BodyId): Body => {
    const b = bodyById.get(id);
    if (!b) throw new Error(`Тело ${id} отсутствует в наборе`);
    return b;
  };

  for (const body of bodies) {
    edges.push(...buildLocalEdges(body));
    const link = buildLinkEdge(body, lookup);
    if (link) edges.push(link);
  }

  // Прямые перелёты между телами, вращающимися вокруг общего центра:
  // спутники одной планеты и планеты между собой.
  //
  // ПАРЫ С ДОМАШНЕЙ ПЛАНЕТОЙ НЕ СТРОЯТСЯ. Все маршруты от неё карта Δv
  // описывает выверенными числами, и прямое ребро увело бы расчёт от них:
  // Kerbin → Duna пошёл бы мимо хаба и разошёлся с тем, что видит игрок
  // в любом справочнике. Остальные пары карта не описывает вовсе, там
  // прямой перелёт и точнее, и честнее - Duna → Jool через хаб выходит
  // процентов на десять дороже, чем есть на самом деле.
  for (const parent of bodies) {
    const children = bodies.filter((m) => m.parent === parent.id && m.orbit);

    for (let i = 0; i < children.length; i++) {
      for (let j = i + 1; j < children.length; j++) {
        const a = children[i];
        const b = children[j];
        if (a.id === HOME_ID || b.id === HOME_ID) continue;

        const sibling = buildSiblingEdge(parent, a, b);
        if (sibling) edges.push(sibling);
      }
    }
  }

  const nodes = new Set<NodeId>();
  const adjacency = new Map<NodeId, Edge[]>();

  for (const e of edges) {
    for (const n of [e.a, e.b]) {
      nodes.add(n);
      if (!adjacency.has(n)) adjacency.set(n, []);
      adjacency.get(n)!.push(e);
    }
  }

  return { nodes, edges, adjacency, bodyById };
}

/** Готовый граф стоковой системы. Строится один раз при импорте. */
export const GRAPH: Graph = buildGraph();

// ---------------------------------------------------------------------------
// Подписи
// ---------------------------------------------------------------------------

const KIND_LABEL: Record<NodeKind, string> = {
  surface: 'поверхность',
  low: 'низкая орбита',
  elliptical: 'эллиптическая орбита',
  intercept: 'перехват',
  keostationary: 'кеосинхронная орбита',
};

/**
 * Человекочитаемое имя узла.
 * Для низкой орбиты подставляет высоту - без неё шаг неинформативен.
 *
 * @param bodies набор тел активного пака. Без него берётся стоковый.
 */
export function describeNode(
  id: NodeId,
  bodies?: ReadonlyMap<BodyId, Body>,
): string {
  if (id === TRANSFER_HUB) return 'межпланетное пространство';

  const parsed = parseNode(id);
  if (!parsed) return id;

  const body = bodies?.get(parsed.body) ?? getBody(parsed.body);
  const label = KIND_LABEL[parsed.kind];

  if (parsed.kind === 'low') {
    const km = Math.round(body.lowOrbitAltitude / 1000);
    return `${body.name}: ${label} ${km} км`;
  }
  if (parsed.kind === 'keostationary') {
    return `${body.name}: ${label} 2868 км`;
  }
  return `${body.name}: ${label}`;
}

/** Тела, до которых можно построить маршрут (есть хотя бы одно ребро). */
export function reachableBodies(graph: Graph = GRAPH): Body[] {
  return BODIES.filter((b) =>
    [...graph.nodes].some((n) => parseNode(n)?.body === b.id),
  );
}

/**
 * Узел по умолчанию для тела: поверхность, если можно сесть, иначе низкая орбита.
 * Используется, когда пользователь выбрал тело, но не выбрал орбиту.
 */
export function defaultNodeFor(body: Body, landing: boolean): NodeId {
  if (landing && body.canLand && body.dv.groundToLow !== null) {
    return nodeId(body.id, 'surface');
  }
  return nodeId(body.id, 'low');
}
