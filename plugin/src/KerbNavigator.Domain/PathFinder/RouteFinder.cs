using System.Collections.Generic;

namespace KerbNavigator.Domain.PathFinder
{
    /// <summary>Настройки построения маршрута.</summary>
    public sealed class RouteOptions
    {
        /// <summary>Использовать аэродинамическое торможение, где возможно.</summary>
        public bool Aerobraking { get; set; }

        /// <summary>
        /// Считать обратный путь.
        /// <para>
        /// Обратный путь считается ЗАНОВО, а не отражается: направление рёбер
        /// меняется, и аэроторможение начинает работать в другую сторону.
        /// </para>
        /// </summary>
        public bool ReturnTrip { get; set; }

        public RouteOptions()
        {
            Aerobraking = true;
            ReturnTrip = false;
        }
    }

    /// <summary>Один манёвр маршрута.</summary>
    public sealed class Step
    {
        public ManeuverKind Kind { get; private set; }

        /// <summary>Ребро, породившее шаг. По нему сверяются эталонные векторы.</summary>
        public string EdgeId { get; private set; }

        /// <summary>В чьей системе выполняется - для подписи и цвета строки.</summary>
        public string BodyId { get; private set; }

        /// <summary>Минимальная цена, м/с.</summary>
        public double Dv { get; private set; }

        /// <summary>
        /// Максимальная цена, м/с. Отличается от <see cref="Dv"/> ТОЛЬКО у
        /// коррекций наклонения - больше диапазонов в маршруте нет.
        /// </summary>
        public double DvMax { get; private set; }

        /// <summary>Цена до применения аэроторможения. Ноль - оно не применялось.</summary>
        public double DvBeforeAerobraking { get; private set; }

        public bool Aerobraked { get; private set; }
        public bool IsReturn { get; private set; }

        /// <summary>Узлы перехода. У подшагов составного ребра не заданы.</summary>
        public NodeId? From { get; private set; }
        public NodeId? To { get; private set; }

        public Step(ManeuverKind kind, string edgeId, string bodyId,
                    double dv, double dvMax, bool aerobraked, bool isReturn,
                    double dvBeforeAerobraking = 0.0,
                    NodeId? from = null, NodeId? to = null)
        {
            Kind = kind;
            EdgeId = edgeId;
            BodyId = bodyId;
            Dv = dv;
            DvMax = dvMax;
            Aerobraked = aerobraked;
            IsReturn = isReturn;
            DvBeforeAerobraking = dvBeforeAerobraking;
            From = from;
            To = to;
        }
    }

    /// <summary>Готовый маршрут.</summary>
    public sealed class Route
    {
        public NodeId From { get; private set; }
        public NodeId To { get; private set; }
        public IReadOnlyList<Step> Steps { get; private set; }

        /// <summary>Сумма без коррекций наклонения.</summary>
        public double TotalMin { get; private set; }

        /// <summary>Сумма со всеми коррекциями.</summary>
        public double TotalMax { get; private set; }

        /// <summary>Сколько сэкономило аэроторможение, м/с.</summary>
        public double AerobrakingSavings { get; private set; }

        /// <summary>Маршрут содержит приближение - см. составные рёбра и хаб.</summary>
        public bool Approximate { get; private set; }

        public RouteOptions Options { get; private set; }

        /// <summary>
        /// С каких шагов начинаются участки после остановок. Низкую орбиту на
        /// остановке заказал игрок, поэтому <see cref="TransferWindows"/> не
        /// сливает её скругление с разгоном.
        /// </summary>
        internal List<int> LegStarts { get; private set; }

        internal Route(NodeId from, NodeId to, List<Step> steps, bool approximate,
                       RouteOptions options, List<int> legStarts = null)
        {
            From = from;
            To = to;
            Steps = steps;
            Approximate = approximate;
            Options = options;
            LegStarts = legStarts ?? new List<int>();

            foreach (Step s in steps)
            {
                TotalMin += s.Dv;
                TotalMax += s.DvMax;
                AerobrakingSavings += s.DvBeforeAerobraking;
            }
        }
    }

    /// <summary>
    /// Поиск маршрута по графу и разбор его на шаги.
    /// <para>
    /// Порт <c>site/src/domain/route.ts</c>. Последовательность шагов
    /// закреплена эталонными векторами (shared/vectors.json).
    /// </para>
    /// <para>
    /// Главное отличие от стороннего планировщика: шаги НЕ схлопываются.
    /// Один шаг - один манёвр, который игрок выполняет отдельным узлом,
    /// а коррекция наклонения выносится своей строкой.
    /// </para>
    /// </summary>
    public static class RouteFinder
    {
        /// <summary>Возвращает null, если пути нет.</summary>
        public static Route Find(Graph graph, NodeId from, NodeId to,
                                 RouteOptions options = null)
        {
            return Find(graph, new[] { from, to }, options);
        }

        /// <summary>
        /// Маршрут через промежуточные остановки: from → остановка → … → to.
        /// <para>
        /// Каждый участок ищется отдельно и они сшиваются подряд. Единый поиск
        /// «кратчайшего пути через заданные узлы» дал бы более дешёвый
        /// результат, но не тот: игрок хочет попасть В эти точки, а не мимо
        /// них, и порядок задаёт сам.
        /// </para>
        /// <para>
        /// Обратный путь ведёт прямо к старту, минуя остановки: возвращаться тем
        /// же кругом незачем.
        /// </para>
        /// </summary>
        public static Route Find(Graph graph, IList<NodeId> waypoints,
                                 RouteOptions options = null)
        {
            if (waypoints == null || waypoints.Count < 2)
            {
                return null;
            }

            RouteOptions opts = options ?? new RouteOptions();
            NodeId from = waypoints[0];
            NodeId to = waypoints[waypoints.Count - 1];

            var steps = new List<Step>();
            var legStarts = new List<int>();
            bool approximate = false;

            for (int leg = 0; leg + 1 < waypoints.Count; leg++)
            {
                List<Edge> legEdges;
                List<NodeId> legPath;
                if (!ShortestPath(graph, waypoints[leg], waypoints[leg + 1], opts,
                        out legPath, out legEdges))
                {
                    return null;
                }

                if (leg > 0)
                {
                    legStarts.Add(steps.Count);
                }
                AppendSteps(steps, legPath, legEdges, opts, false, graph.Bodies);
                approximate = approximate
                              || IsApproximate(legPath, graph)
                              || HasApproximateEdge(legEdges);
            }

            if (opts.ReturnTrip)
            {
                List<Edge> inbound;
                List<NodeId> inPath;
                if (ShortestPath(graph, to, from, opts, out inPath, out inbound))
                {
                    AppendSteps(steps, inPath, inbound, opts, true, graph.Bodies);
                    approximate = approximate
                                  || IsApproximate(inPath, graph)
                                  || HasApproximateEdge(inbound);
                }
            }

            return new Route(from, to, steps, approximate, opts, legStarts);
        }

        // -------------------------------------------------------------------
        // Дейкстра
        // -------------------------------------------------------------------

        /// <summary>
        /// Стоимость ребра с учётом настроек - по ней Дейкстра выбирает путь.
        /// <para>
        /// Внутри системы планеты в цену входит и коррекция наклонения, по
        /// худшему случаю (2026-10-29, на сайте так же с 2026-12-16). Без неё Кербин →
        /// Овок шёл через Текто: торможение о её атмосферу бесплатно, и путь
        /// дешевле прямого на 22 м/с, но коррекции у Текто (9,4°) до 1 500 м/с
        /// против 110 у прямого.
        /// </para>
        /// <para>
        /// Между планетами коррекция не прибавляется: там её заменяет поворот
        /// плоскости в разгоне по окну, а выбор межпланетного пути закреплён
        /// эталонными векторами.
        /// </para>
        /// </summary>
        private static double EdgeCost(Edge edge, NodeId from, RouteOptions opts, string rootId,
                                       IBodySet bodies)
        {
            double cost = opts.Aerobraking && edge.AerobrakeableDown && edge.IsDownward(from)
                ? 0.0
                : edge.Dv;

            if (CapturesByAir(edge, edge.A.Equals(from), opts, rootId, bodies))
            {
                cost -= edge.A.Equals(from) ? edge.Breakdown.DvAtB : edge.Breakdown.DvAtA;
            }

            if (AddsPlaneChange(edge, from) && !IsInterplanetary(edge, rootId))
            {
                cost += edge.PlaneChange;
            }
            return cost;
        }

        /// <summary>
        /// Захват на прямом перелёте между спутниками берёт на себя атмосфера
        /// цели: аппарат подходит к ней по гиперболе (2026-12-16). Прежде он был
        /// платным и с галочкой: Боп → Лейт уходил крюком через вытянутую орбиту
        /// Джула за 1 830 и выглядел дороже, чем без аэроторможения (1 416). У
        /// ребра один флаг AerobrakeableDown на оба конца, и он закреплён
        /// эталонными векторами, поэтому смотрим на само тело. Прямое ребро между
        /// планетами сюда не входит: его торможение считает TransferWindows.
        /// </summary>
        private static bool CapturesByAir(Edge edge, bool forward, RouteOptions opts,
                                          string rootId, IBodySet bodies)
        {
            if (!opts.Aerobraking || !edge.Composite || IsInterplanetary(edge, rootId) || bodies == null)
            {
                return false;
            }
            IBodyData target = bodies.ById(forward ? edge.B.BodyId : edge.A.BodyId);
            return target != null && target.HasAtmosphere();
        }

        /// <summary>
        /// Даст ли ребро строку коррекции наклонения - то же условие, что в
        /// <see cref="AppendSteps"/> и <see cref="AppendBreakdown"/>.
        /// </summary>
        private static bool AddsPlaneChange(Edge edge, NodeId from)
        {
            return edge.PlaneChange > 0.0 && (edge.Composite || !edge.IsDownward(from));
        }

        /// <summary>Ребро через межпланетное пространство или прямо между планетами.</summary>
        private static bool IsInterplanetary(Edge edge, string rootId)
        {
            return edge.A.IsTransferHub || edge.B.IsTransferHub
                   || (edge.Composite && rootId != null && edge.BodyId == rootId);
        }

        /// <summary>
        /// Прямое ребро между планетами, у которого хотя бы один конец - не
        /// планета отлёта и не планета цели участка.
        /// </summary>
        private static bool IsThirdPlanetEdge(Edge edge, string rootId,
                                              string planetFrom, string planetTo)
        {
            if (!edge.Composite || rootId == null || edge.BodyId != rootId)
            {
                return false;
            }
            string a = edge.A.BodyId, b = edge.B.BodyId;
            return !(a == planetFrom && b == planetTo || a == planetTo && b == planetFrom);
        }

        /// <summary>Прямое ребро между спутниками, ведущее не между этими двумя.</summary>
        private static bool IsThirdMoonEdge(Edge edge, string rootId, string moonFrom, string moonTo)
        {
            if (!edge.Composite || IsInterplanetary(edge, rootId))
            {
                return false;
            }
            string a = edge.A.BodyId, b = edge.B.BodyId;
            return !(a == moonFrom && b == moonTo || a == moonTo && b == moonFrom);
        }

        /// <summary>Планета, в чьей системе тело: сама планета или родитель спутника.</summary>
        private static string PlanetOf(IBodySet bodies, string id, string rootId)
        {
            IBodyData body = bodies != null ? bodies.ById(id) : null;
            while (body != null && body.ParentId != null && body.ParentId != rootId)
            {
                body = bodies.ById(body.ParentId);
            }
            return body != null ? body.Id : id;
        }

        /// <summary>
        /// Узлов меньше сотни, поэтому обычный перебор с линейным выбором
        /// минимума быстрее приоритетной очереди и читается понятнее.
        /// </summary>
        private static bool ShortestPath(Graph graph, NodeId from, NodeId to,
                                         RouteOptions opts,
                                         out List<NodeId> path, out List<Edge> edges)
        {
            path = new List<NodeId>();
            edges = new List<Edge>();

            if (from.Equals(to))
            {
                path.Add(from);
                return true;
            }

            if (!graph.Nodes.Contains(from) || !graph.Nodes.Contains(to))
            {
                return false;
            }

            var dist = new Dictionary<NodeId, double>();
            var prevNode = new Dictionary<NodeId, NodeId>();
            var prevEdge = new Dictionary<NodeId, Edge>();
            var unvisited = new HashSet<NodeId>(graph.Nodes);

            dist[from] = 0.0;
            string rootId = graph.Bodies != null && graph.Bodies.Root != null
                ? graph.Bodies.Root.Id
                : null;

            // Прямое ребро между планетами - только между планетой отлёта и
            // планетой цели (2026-12-07). Кербин → Дрес шёл через Дюну: захват
            // у неё атмосферой бесплатен, а прямое ребро Дюна → Дрес - точный
            // переход Хомана против чисел карты с запасом у пути через
            // межпланетное пространство (захват у Дреса 1 290). Крюк выходил
            // дешевле на 100 м/с и стоил игроку ожидания окна у Дюны 2 года.
            // Остановку у третьей планеты игрок заказывает сам, отдельным
            // участком. Внутри системы одной планеты крюк остаётся.
            string planetFrom = PlanetOf(graph.Bodies, from.BodyId, rootId);
            string planetTo = PlanetOf(graph.Bodies, to.BodyId, rootId);

            // С одного спутника на другой той же планеты - без захода к третьему
            // (2026-12-16). С бесплатным захватом у Лейта Боп → Лейт пошёл через
            // Пол: по худшему случаю поворота плоскости на 19 м/с дешевле, по
            // лучшему на 211 дороже, и ждать два перелёта вместо одного.
            // Тал у OPM - спутник Вала, а не Урлума, и Польта ему не пара:
            // смотрим на родителя, а не на планету системы.
            IBodyData moonFrom = graph.Bodies != null ? graph.Bodies.ById(from.BodyId) : null;
            IBodyData moonTo = graph.Bodies != null ? graph.Bodies.ById(to.BodyId) : null;
            bool moonPair = moonFrom != null && moonTo != null && moonFrom.ParentId != null
                            && moonFrom.ParentId != rootId && moonFrom.ParentId == moonTo.ParentId;

            while (unvisited.Count > 0)
            {
                bool found = false;
                NodeId current = default(NodeId);
                double best = double.PositiveInfinity;

                foreach (NodeId node in unvisited)
                {
                    double d;
                    if (dist.TryGetValue(node, out d) && d < best)
                    {
                        best = d;
                        current = node;
                        found = true;
                    }
                }

                if (!found) break;
                if (current.Equals(to)) break;

                unvisited.Remove(current);

                foreach (Edge edge in graph.EdgesAt(current))
                {
                    NodeId next = edge.OtherEnd(current);
                    if (!unvisited.Contains(next)) continue;
                    if (IsThirdPlanetEdge(edge, rootId, planetFrom, planetTo)) continue;
                    if (moonPair && IsThirdMoonEdge(edge, rootId, from.BodyId, to.BodyId)) continue;

                    double candidate = best + EdgeCost(edge, current, opts, rootId, graph.Bodies);
                    double known;
                    if (!dist.TryGetValue(next, out known) || candidate < known)
                    {
                        dist[next] = candidate;
                        prevNode[next] = current;
                        prevEdge[next] = edge;
                    }
                }
            }

            if (!dist.ContainsKey(to)) return false;

            // Обратный ход по пометкам «откуда пришли».
            var reversePath = new List<NodeId> { to };
            var reverseEdges = new List<Edge>();
            NodeId cursor = to;

            while (!cursor.Equals(from))
            {
                Edge edge;
                NodeId previous;
                if (!prevEdge.TryGetValue(cursor, out edge)
                    || !prevNode.TryGetValue(cursor, out previous))
                {
                    return false;
                }
                reverseEdges.Add(edge);
                reversePath.Add(previous);
                cursor = previous;
            }

            reversePath.Reverse();
            reverseEdges.Reverse();
            path = reversePath;
            edges = reverseEdges;
            return true;
        }

        // -------------------------------------------------------------------
        // Разбор пути на шаги
        // -------------------------------------------------------------------

        private static void AppendSteps(List<Step> steps, List<NodeId> path,
                                        List<Edge> edges, RouteOptions opts,
                                        bool isReturn, IBodySet bodies)
        {
            string rootId = bodies != null && bodies.Root != null ? bodies.Root.Id : null;

            for (int i = 0; i < edges.Count; i++)
            {
                Edge edge = edges[i];
                NodeId from = path[i];
                NodeId to = path[i + 1];

                bool aerobraked = opts.Aerobraking && edge.AerobrakeableDown
                                  && edge.IsDownward(from);
                double dv = aerobraked ? 0.0 : edge.Dv;

                // Нулевое служебное ребро - связь домашней планеты с хабом.
                if (edge.Dv == 0.0 && !aerobraked) continue;

                if (edge.Composite)
                {
                    bool forward = edge.A.Equals(from);
                    AppendBreakdown(steps, edge, forward, isReturn,
                        CapturesByAir(edge, forward, opts, rootId, bodies));
                    continue;
                }

                steps.Add(new Step(
                    edge.ManeuverFrom(from), edge.Id, edge.BodyId,
                    dv, dv, aerobraked, isReturn,
                    aerobraked ? edge.Dv : 0.0,
                    from, to));

                // Коррекция наклонения - ОТДЕЛЬНЫМ шагом сразу после перехода.
                //
                // Считается только при движении К телу: чтобы выйти на его
                // орбиту, надо совпасть с её плоскостью. На обратном пути
                // платить не за что - корабль падает в колодец исходного тела
                // и тормозит об атмосферу, наклонение подхода роли не играет.
                if (AddsPlaneChange(edge, from))
                {
                    steps.Add(new Step(
                        ManeuverKind.PlaneChange, edge.Id,
                        to.BodyId,
                        0.0, edge.PlaneChange, false, isReturn));
                }
            }
        }

        /// <summary>
        /// Разворачивает составное ребро: прямой перелёт между спутниками -
        /// это отлёт, коррекция и захват в трёх разных местах.
        /// </summary>
        private static void AppendBreakdown(List<Step> steps, Edge edge,
                                            bool forward, bool isReturn, bool byAir)
        {
            SiblingTransfer t = edge.Breakdown;
            string source = forward ? edge.A.BodyId : edge.B.BodyId;
            string target = forward ? edge.B.BodyId : edge.A.BodyId;
            double dvOut = forward ? t.DvAtA : t.DvAtB;
            double dvIn = forward ? t.DvAtB : t.DvAtA;

            steps.Add(new Step(ManeuverKind.Ejection, edge.Id, source,
                dvOut, dvOut, false, isReturn));

            if (t.PlaneChange > 0.0)
            {
                steps.Add(new Step(ManeuverKind.PlaneChange, edge.Id, target,
                    0.0, t.PlaneChange, false, isReturn));
            }

            double paid = byAir ? 0.0 : dvIn;
            steps.Add(new Step(ManeuverKind.Capture, edge.Id, target,
                paid, paid, byAir, isReturn, byAir ? dvIn : 0.0));
        }

        // -------------------------------------------------------------------

        /// <summary>
        /// Путь идёт между двумя планетами минуя домашнюю: карта Δv такие
        /// переходы не описывает, и сумма получается завышенной.
        /// </summary>
        private static bool IsApproximate(List<NodeId> path, Graph graph)
        {
            bool viaHub = false;
            bool viaHome = false;
            string homeId = graph.Bodies.Home != null ? graph.Bodies.Home.Id : null;

            foreach (NodeId node in path)
            {
                if (node.IsTransferHub) viaHub = true;
                if (homeId != null && node.BodyId == homeId) viaHome = true;
            }

            return viaHub && !viaHome;
        }

        private static bool HasApproximateEdge(List<Edge> edges)
        {
            foreach (Edge e in edges)
            {
                if (e.Approximate) return true;
            }
            return false;
        }
    }
}
