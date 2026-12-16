/**
 * ПОСТРОЕНИЕ МАРШРУТА: поиск пути по графу и разбор его на шаги.
 *
 * Чистые функции, ни одного импорта из React. Всё тестируется без рендеринга.
 *
 * Главное отличие от стороннего планировщика: здесь шаги НЕ схлопываются.
 * Один шаг = одно ребро графа = один манёвр, который игрок выполняет
 * отдельным узлом. Коррекция наклонения тоже отдельный шаг, а не диапазон,
 * подмешанный в соседний.
 */

import { getBody, type BodyId } from '../data/bodies';
import {
  GRAPH,
  TRANSFER_HUB,
  describeNode,
  isDownward,
  maneuverFrom,
  otherEnd,
  parseNode,
  type Edge,
  type Graph,
  type ManeuverKind,
  type NodeId,
} from './graph';

export interface RouteOptions {
  /** Включить аэроторможение там, где оно возможно. */
  readonly aerobraking: boolean;
  /**
   * Считать обратный путь.
   * ВАЖНО: обратный путь - это не зеркало прямого. При включённом
   * аэроторможении захват у исходного тела бесплатен, поэтому возврат
   * зачастую в разы дешевле, чем в стороннем планировщике.
   */
  readonly returnTrip: boolean;
}

export const DEFAULT_OPTIONS: RouteOptions = {
  aerobraking: true,
  returnTrip: false,
};

export interface Step {
  /** Тип манёвра - определяет иконку и формулировку. */
  readonly kind: ManeuverKind;
  /** Откуда, человекочитаемо. */
  readonly from: string;
  /** Куда. */
  readonly to: string;
  /**
   * Идентификатор ребра графа, породившего шаг.
   *
   * Нужен эталонным векторам: подписи `from` и `to` человекочитаемые и
   * локализованные, опираться на них в контракте между TypeScript и C#
   * нельзя. Одно ребро может дать несколько шагов - составное ребро
   * прямого перелёта и вынесенная коррекция плоскости.
   */
  readonly edgeId: string;
  /** В чьей системе происходит - для цвета строки. */
  readonly body: BodyId;
  /** Минимальная цена, м/с. */
  readonly dv: number;
  /**
   * Максимальная цена, м/с. Отличается от dv ТОЛЬКО у шагов plane-change.
   * У всех остальных шагов dvMax === dv - никаких диапазонов.
   */
  readonly dvMax: number;
  /** Исходная цена до применения аэроторможения. */
  readonly dvBeforeAerobraking?: number;
  /** Шаг обнулён аэроторможением. */
  readonly aerobraked: boolean;
  /** Шаг относится к обратному пути. */
  readonly isReturn: boolean;
}

export interface Route {
  readonly from: NodeId;
  readonly to: NodeId;
  readonly steps: readonly Step[];
  /** Сумма без коррекций плоскости. */
  readonly totalMin: number;
  /** Сумма со всеми коррекциями плоскости. */
  readonly totalMax: number;
  /** Сколько сэкономило аэроторможение, м/с. */
  readonly aerobrakingSavings: number;
  /**
   * Маршрут содержит приближение.
   * Возникает при перелёте между двумя планетами минуя Kerbin: карта Δv
   * такие переходы не описывает, и сумма получается завышенной.
   */
  readonly approximate: boolean;
  readonly options: RouteOptions;
}

// ---------------------------------------------------------------------------
// Поиск пути
// ---------------------------------------------------------------------------

/**
 * Стоимость ребра с учётом настроек. Внутри системы планеты входит и поворот
 * плоскости по худшему случаю, как в плагине (RouteFinder.EdgeCost): без него
 * с бесплатным захватом на прямом ребре Kerbin → Thatmo пошёл бы через Nissee
 * (2026-12-16). Между планетами поворот не прибавляется.
 */
function edgeCost(graph: Graph, edge: Edge, from: NodeId, opts: RouteOptions): number {
  if (opts.aerobraking && edge.aerobrakeableDown && isDownward(edge, from)) {
    return 0;
  }
  const byAir = captureByAir(graph, edge, edge.a === from, opts);
  const cost = byAir === undefined ? edge.dv : edge.dv - byAir;

  const adds = edge.planeChange && (edge.breakdown || !isDownward(edge, from));
  const interplanetary =
    edge.a === TRANSFER_HUB ||
    edge.b === TRANSFER_HUB ||
    (edge.breakdown && graph.bodyById.get(edge.body)?.parent === null);
  return adds && !interplanetary ? cost + (edge.planeChange ?? 0) : cost;
}

/**
 * Захват на прямом перелёте между спутниками берёт на себя атмосфера цели
 * (2026-12-16, так же в плагине: RouteFinder.CapturesByAir). Возвращает цену
 * захвата, которую снимает атмосфера, или undefined, если платит двигатель.
 * Прямое ребро между планетами сюда не входит.
 */
function captureByAir(
  graph: Graph,
  edge: Edge,
  forward: boolean,
  opts: RouteOptions,
): number | undefined {
  if (!opts.aerobraking || !edge.breakdown) return undefined;
  if (graph.bodyById.get(edge.body)?.parent === null) return undefined;
  const target = parseNode(forward ? edge.b : edge.a)?.body;
  if (!target || !graph.bodyById.get(target)?.atmosphere) return undefined;
  return edge.breakdown(forward).find((s) => s.kind === 'capture')?.dv;
}

/** Планета, в чьей системе тело: сама планета или родитель спутника. */
function planetOf(graph: Graph, id: BodyId | undefined): BodyId | undefined {
  let body = id !== undefined ? graph.bodyById.get(id) : undefined;
  while (body && body.parent !== null) {
    const parent = graph.bodyById.get(body.parent);
    if (!parent || parent.parent === null) break;
    body = parent;
  }
  return body?.id ?? id;
}

/**
 * Дейкстра. Узлов меньше сотни, так что обычная очередь с линейным выбором
 * минимума быстрее любой кучи и читается лучше.
 */
function shortestPath(
  graph: Graph,
  from: NodeId,
  to: NodeId,
  opts: RouteOptions,
): { path: NodeId[]; edges: Edge[] } | null {
  if (from === to) return { path: [from], edges: [] };

  const dist = new Map<NodeId, number>([[from, 0]]);
  const prev = new Map<NodeId, { node: NodeId; edge: Edge }>();
  const unvisited = new Set<NodeId>(graph.nodes);

  // Прямое ребро между планетами - только между планетой отлёта и планетой
  // цели (2026-12-07, так же в плагине: RouteFinder.ShortestPath). Kerbin →
  // Dres шёл через Duna: захват у неё атмосферой бесплатен, а прямое ребро
  // Duna → Dres - точный переход Хомана против чисел карты с запасом у пути
  // через хаб. Крюк выходил дешевле на 100 м/с и стоил игроку ожидания окна
  // у Duna 2 года. Остановку у третьей планеты задают через findRouteVia.
  const planetFrom = planetOf(graph, parseNode(from)?.body);
  const planetTo = planetOf(graph, parseNode(to)?.body);
  const thirdPlanet = (edge: Edge): boolean => {
    if (!edge.breakdown || graph.bodyById.get(edge.body)?.parent !== null) return false;
    const a = parseNode(edge.a)?.body;
    const b = parseNode(edge.b)?.body;
    return !((a === planetFrom && b === planetTo) || (a === planetTo && b === planetFrom));
  };

  // С одного спутника на другой той же планеты - без захода к третьему
  // (2026-12-16, так же в плагине: RouteFinder.ShortestPath). Bop → Laythe шёл
  // через Pol ради 19 м/с в худшем случае и двух перелётов вместо одного.
  const bodyFrom = parseNode(from)?.body;
  const bodyTo = parseNode(to)?.body;
  // Tal - спутник Wal, а не Urlum: смотрим на родителя, а не на планету системы.
  const parentOf = (id: BodyId | undefined) =>
    id !== undefined ? graph.bodyById.get(id)?.parent : undefined;
  const parent = parentOf(bodyFrom);
  const moonPair =
    !!parent && parent === parentOf(bodyTo) && graph.bodyById.get(parent)?.parent !== null;
  const thirdMoon = (edge: Edge): boolean => {
    if (!moonPair || !edge.breakdown || graph.bodyById.get(edge.body)?.parent === null) return false;
    const a = parseNode(edge.a)?.body;
    const b = parseNode(edge.b)?.body;
    return !((a === bodyFrom && b === bodyTo) || (a === bodyTo && b === bodyFrom));
  };

  while (unvisited.size > 0) {
    let current: NodeId | null = null;
    let best = Infinity;
    for (const node of unvisited) {
      const d = dist.get(node) ?? Infinity;
      if (d < best) {
        best = d;
        current = node;
      }
    }
    if (current === null || best === Infinity) break;
    if (current === to) break;

    unvisited.delete(current);

    for (const edge of graph.adjacency.get(current) ?? []) {
      const next = otherEnd(edge, current);
      if (!unvisited.has(next)) continue;
      if (thirdPlanet(edge) || thirdMoon(edge)) continue;
      const candidate = best + edgeCost(graph, edge, current, opts);
      if (candidate < (dist.get(next) ?? Infinity)) {
        dist.set(next, candidate);
        prev.set(next, { node: current, edge });
      }
    }
  }

  if (!dist.has(to)) return null;

  const path: NodeId[] = [to];
  const edges: Edge[] = [];
  let cursor = to;
  while (cursor !== from) {
    const step = prev.get(cursor);
    if (!step) return null;
    edges.unshift(step.edge);
    path.unshift(step.node);
    cursor = step.node;
  }
  return { path, edges };
}

// ---------------------------------------------------------------------------
// Разбор пути на шаги
// ---------------------------------------------------------------------------

function toSteps(
  path: NodeId[],
  edges: Edge[],
  opts: RouteOptions,
  isReturn: boolean,
  graph: Graph,
): Step[] {
  const steps: Step[] = [];
  // Тела берём из графа, а не из стокового справочника: при подключённом
  // планетном паке набор другой, и у Eeloo в OPM своя орбита и родитель.
  const bodies = graph.bodyById;
  const lookup = (id: BodyId) => bodies.get(id) ?? getBody(id);

  for (let i = 0; i < edges.length; i++) {
    const edge = edges[i];
    const from = path[i];
    const to = path[i + 1];

    const aerobraked =
      opts.aerobraking && edge.aerobrakeableDown && isDownward(edge, from);
    const dv = aerobraked ? 0 : edge.dv;

    // Нулевое служебное ребро (Kerbin ↔ хаб) в маршруте не показываем.
    if (edge.dv === 0 && !aerobraked) continue;

    // Составное ребро разворачивается в свои манёвры: прямой перелёт между
    // спутниками - это отлёт, коррекция и захват в трёх разных местах.
    if (edge.breakdown) {
      const byAir = captureByAir(graph, edge, edge.a === from, opts);
      for (const sub of edge.breakdown(edge.a === from)) {
        const braked = sub.kind === 'capture' && byAir !== undefined;
        steps.push({
          kind: sub.kind,
          edgeId: edge.id,
          from: sub.from,
          to: sub.to,
          body: sub.at,
          dv: braked ? 0 : sub.dv,
          dvMax: braked ? 0 : (sub.dvMax ?? sub.dv),
          dvBeforeAerobraking: braked ? sub.dv : undefined,
          aerobraked: braked,
          isReturn,
        });
      }
      continue;
    }

    steps.push({
      kind: maneuverFrom(edge, from),
      edgeId: edge.id,
      from: describeNode(from, bodies),
      to: describeNode(to, bodies),
      body: edge.body,
      dv,
      dvMax: dv,
      dvBeforeAerobraking: aerobraked ? edge.dv : undefined,
      aerobraked,
      isReturn,
    });

    // Коррекция плоскости - ОТДЕЛЬНЫМ шагом сразу после перехода.
    // Это единственное место, где появляется диапазон.
    //
    // Считается только при движении К телу: чтобы выйти на его орбиту, надо
    // совпасть с её плоскостью. На обратном пути платить не за что - корабль
    // падает в колодец исходного тела и тормозит об атмосферу, наклонение
    // подхода роли не играет. Сторонний планировщик берёт коррекцию
    // симметрично и потому завышает возврат вдвое.
    if (edge.planeChange && !isDownward(edge, from)) {
      const target = parseNode(to)?.body ?? edge.body;
      const body = lookup(target);
      steps.push({
        kind: 'plane-change',
        edgeId: edge.id,
        from: `наклонение ${body.orbit?.inclination ?? 0}°`,
        to: body.name,
        body: target,
        dv: 0,
        dvMax: edge.planeChange,
        aerobraked: false,
        isReturn,
      });
    }
  }

  return steps;
}

/** Проходит ли путь между двумя планетами минуя Kerbin. */
function isApproximate(path: NodeId[]): boolean {
  const hubIndex = path.indexOf(TRANSFER_HUB);
  if (hubIndex === -1) return false;
  return !path.some((n) => parseNode(n)?.body === 'kerbin');
}

/**
 * Маршрут прошёл через ребро с приближённой оценкой.
 *
 * Это про прямые перелёты между спутниками: `buildSiblingEdge` помечает
 * эксцентричные орбиты и троянские пары, где переход Хомана вырождается.
 * Раньше флаг вычислялся, ставился на ребро - и не читался никем, поэтому
 * Polta → Priax показывался как точный. Нашлось при сверке с портом на C#.
 */
function hasApproximateEdge(edges: Edge[]): boolean {
  return edges.some((e) => e.approximate);
}

// ---------------------------------------------------------------------------
// Публичный API
// ---------------------------------------------------------------------------

/**
 * Построить маршрут между двумя узлами.
 * Возвращает null, если пути нет (например, выбрана поверхность газового гиганта).
 */
export function findRoute(
  from: NodeId,
  to: NodeId,
  options: Partial<RouteOptions> = {},
  graph: Graph = GRAPH,
): Route | null {
  const opts: RouteOptions = { ...DEFAULT_OPTIONS, ...options };

  const outbound = shortestPath(graph, from, to, opts);
  if (!outbound) return null;

  const steps: Step[] = toSteps(outbound.path, outbound.edges, opts, false, graph);
  let approximate = isApproximate(outbound.path)
    || hasApproximateEdge(outbound.edges);

  if (opts.returnTrip) {
    // Обратный путь считается ЗАНОВО, а не отражается: направление рёбер
    // меняется, и аэроторможение начинает работать в другую сторону.
    const inbound = shortestPath(graph, to, from, opts);
    if (inbound) {
      steps.push(...toSteps(inbound.path, inbound.edges, opts, true, graph));
      approximate = approximate
        || isApproximate(inbound.path)
        || hasApproximateEdge(inbound.edges);
    }
  }

  const totalMin = steps.reduce((sum, s) => sum + s.dv, 0);
  const totalMax = steps.reduce((sum, s) => sum + s.dvMax, 0);
  const aerobrakingSavings = steps.reduce(
    (sum, s) => sum + (s.dvBeforeAerobraking ?? 0),
    0,
  );

  return {
    from,
    to,
    steps,
    totalMin,
    totalMax,
    aerobrakingSavings,
    approximate,
    options: opts,
  };
}

/**
 * Маршрут через промежуточные точки: Kerbin → Mun → Minmus.
 *
 * Каждый участок ищется отдельно, поэтому промежуточная точка - это
 * настоящая остановка (корабль выходит на её орбиту или садится),
 * а не просто гравитационный манёвр по пути.
 *
 * @param via узлы-остановки по порядку. Пустой массив = обычный findRoute.
 */
export function findRouteVia(
  from: NodeId,
  via: readonly NodeId[],
  to: NodeId,
  options: Partial<RouteOptions> = {},
  graph: Graph = GRAPH,
): Route | null {
  const opts: RouteOptions = { ...DEFAULT_OPTIONS, ...options };
  const legs = [from, ...via, to];

  const steps: Step[] = [];
  let approximate = false;

  for (let i = 0; i < legs.length - 1; i++) {
    if (legs[i] === legs[i + 1]) continue;
    // Возврат приклеивается один раз в конце, а не на каждом участке.
    const leg = findRoute(legs[i], legs[i + 1], { ...opts, returnTrip: false }, graph);
    if (!leg) return null;
    steps.push(...leg.steps);
    approximate = approximate || leg.approximate;
  }

  if (opts.returnTrip) {
    const back = findRoute(to, from, { ...opts, returnTrip: false }, graph);
    if (back) {
      steps.push(...back.steps.map((s) => ({ ...s, isReturn: true })));
      approximate = approximate || back.approximate;
    }
  }

  return {
    from,
    to,
    steps,
    totalMin: steps.reduce((sum, s) => sum + s.dv, 0),
    totalMax: steps.reduce((sum, s) => sum + s.dvMax, 0),
    aerobrakingSavings: steps.reduce(
      (sum, s) => sum + (s.dvBeforeAerobraking ?? 0),
      0,
    ),
    approximate,
    options: opts,
  };
}

/** Форматирование Δv для интерфейса: «930 м/с» либо «0 – 340 м/с». */
export function formatDv(min: number, max: number): string {
  const round = (v: number) => Math.round(v).toLocaleString('ru-RU');
  return min === max ? `${round(min)} м/с` : `${round(min)} – ${round(max)} м/с`;
}

/** Формулировка шага для интерфейса. */
export const MANEUVER_LABEL: Record<ManeuverKind, string> = {
  ascent: 'Взлёт',
  descent: 'Посадка',
  ejection: 'Отлётный манёвр',
  capture: 'Торможение для захвата',
  circularize: 'Скругление орбиты',
  transfer: 'Межпланетный перелёт',
  'orbit-raise': 'Переход на другую орбиту',
  'plane-change': 'Коррекция наклонения',
};
