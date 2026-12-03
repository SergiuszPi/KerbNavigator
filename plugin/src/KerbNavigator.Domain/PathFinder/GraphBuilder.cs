using System.Collections.Generic;

namespace KerbNavigator.Domain.PathFinder
{
    /// <summary>Готовый граф перелётов: узлы, рёбра и смежность.</summary>
    public sealed class Graph
    {
        public IReadOnlyList<Edge> Edges { get; private set; }
        public HashSet<NodeId> Nodes { get; private set; }
        public IBodySet Bodies { get; private set; }

        private readonly Dictionary<NodeId, List<Edge>> _adjacency;

        internal Graph(List<Edge> edges, HashSet<NodeId> nodes,
                       Dictionary<NodeId, List<Edge>> adjacency, IBodySet bodies)
        {
            Edges = edges;
            Nodes = nodes;
            Bodies = bodies;
            _adjacency = adjacency;
        }

        /// <summary>Рёбра, выходящие из узла. Пустой список, если узла нет.</summary>
        public IReadOnlyList<Edge> EdgesAt(NodeId node)
        {
            List<Edge> found;
            return _adjacency.TryGetValue(node, out found)
                ? (IReadOnlyList<Edge>)found
                : new Edge[0];
        }
    }

    /// <summary>
    /// Построение графа перелётов из набора тел.
    /// <para>
    /// Порт <c>site/src/domain/graph.ts</c>. Структура рёбер обязана совпадать
    /// с TypeScript один в один - это закреплено эталонными векторами
    /// (shared/vectors.json). Значения Δv приходят снаружи через
    /// <see cref="IDeltaVSource"/> и НЕ закрепляются.
    /// </para>
    /// </summary>
    public static class GraphBuilder
    {
        public static Graph Build(IBodySet bodies, IDeltaVSource dv)
        {
            var edges = new List<Edge>();

            foreach (IBodyData body in bodies.Bodies)
            {
                AddLocalEdges(edges, body, dv);

                Edge link = BuildLinkEdge(body, bodies, dv);
                if (link != null)
                {
                    edges.Add(link);
                }
            }

            AddSiblingEdges(edges, bodies, dv);

            var nodes = new HashSet<NodeId>();
            var adjacency = new Dictionary<NodeId, List<Edge>>();

            foreach (Edge e in edges)
            {
                Register(nodes, adjacency, e.A, e);
                Register(nodes, adjacency, e.B, e);
            }

            return new Graph(edges, nodes, adjacency, bodies);
        }

        private static void Register(HashSet<NodeId> nodes,
                                     Dictionary<NodeId, List<Edge>> adjacency,
                                     NodeId node, Edge edge)
        {
            nodes.Add(node);
            List<Edge> list;
            if (!adjacency.TryGetValue(node, out list))
            {
                list = new List<Edge>();
                adjacency[node] = list;
            }
            list.Add(edge);
        }

        // -------------------------------------------------------------------
        // Рёбра внутри одного тела
        // -------------------------------------------------------------------

        private static void AddLocalEdges(List<Edge> edges, IBodyData body,
                                          IDeltaVSource dv)
        {
            bool hasAir = body.HasAtmosphere();

            double? groundToLow = dv.GroundToLow(body);
            if (body.CanLand && groundToLow.HasValue)
            {
                edges.Add(new Edge(
                    new NodeId(body.Id, NodeKind.Surface),
                    new NodeId(body.Id, NodeKind.Low),
                    groundToLow.Value,
                    ManeuverKind.Ascent, ManeuverKind.Descent,
                    body.Id, hasAir));
            }

            double? lowToElliptical = dv.LowToElliptical(body);
            if (lowToElliptical.HasValue)
            {
                edges.Add(new Edge(
                    new NodeId(body.Id, NodeKind.Low),
                    new NodeId(body.Id, NodeKind.Elliptical),
                    lowToElliptical.Value,
                    ManeuverKind.Ejection, ManeuverKind.Circularize,
                    body.Id, hasAir));
            }

            double? ellipticalToIntercept = dv.EllipticalToIntercept(body);
            if (ellipticalToIntercept.HasValue)
            {
                edges.Add(new Edge(
                    new NodeId(body.Id, NodeKind.Elliptical),
                    new NodeId(body.Id, NodeKind.Intercept),
                    ellipticalToIntercept.Value,
                    ManeuverKind.Ejection, ManeuverKind.Capture,
                    body.Id, hasAir));
            }

            double? lowToIntercept = dv.LowToIntercept(body);
            if (lowToIntercept.HasValue)
            {
                edges.Add(new Edge(
                    new NodeId(body.Id, NodeKind.Low),
                    new NodeId(body.Id, NodeKind.Intercept),
                    lowToIntercept.Value,
                    ManeuverKind.Ejection, ManeuverKind.Capture,
                    body.Id, hasAir));
            }

            double? synchronous = dv.ToSynchronous(body);
            if (synchronous.HasValue)
            {
                edges.Add(new Edge(
                    new NodeId(body.Id, NodeKind.Low),
                    new NodeId(body.Id, NodeKind.Keostationary),
                    synchronous.Value,
                    ManeuverKind.OrbitRaise, ManeuverKind.OrbitRaise,
                    body.Id, false));
            }
        }

        // -------------------------------------------------------------------
        // Связь тела с системой родителя
        // -------------------------------------------------------------------

        private static Edge BuildLinkEdge(IBodyData body, IBodySet bodies,
                                          IDeltaVSource dv)
        {
            // Спутник: перехват стыкуется с орбитой родителя.
            if (body.ParentId != null && bodies.Root != null
                && body.ParentId != bodies.Root.Id)
            {
                IBodyData parent = bodies.ById(body.ParentId);
                if (parent == null)
                {
                    return null;
                }

                bool parentHasAir = parent.HasAtmosphere();
                double planeChange = dv.PlaneChange(body);

                double? toParentLow = dv.InterceptToParentLow(body);
                if (toParentLow.HasValue)
                {
                    return new Edge(
                        new NodeId(parent.Id, NodeKind.Low),
                        new NodeId(body.Id, NodeKind.Intercept),
                        toParentLow.Value,
                        ManeuverKind.Ejection, ManeuverKind.Capture,
                        parent.Id, parentHasAir, planeChange);
                }

                double? toParentElliptical = dv.InterceptToParentElliptical(body);
                if (toParentElliptical.HasValue)
                {
                    return new Edge(
                        new NodeId(parent.Id, NodeKind.Elliptical),
                        new NodeId(body.Id, NodeKind.Intercept),
                        toParentElliptical.Value,
                        ManeuverKind.Ejection, ManeuverKind.Capture,
                        parent.Id, parentHasAir, planeChange);
                }

                return null;
            }

            // Домашняя планета - точка отсчёта карты: край её сферы влияния
            // И ЕСТЬ хаб перелётов, поэтому ребро нулевое.
            if (bodies.Home != null && body.Id == bodies.Home.Id)
            {
                return new Edge(
                    new NodeId(body.Id, NodeKind.Elliptical),
                    NodeId.TransferHub,
                    0.0,
                    ManeuverKind.Transfer, ManeuverKind.Transfer,
                    body.Id, false);
            }

            // Прочие планеты цепляются к хабу.
            double? toHub = dv.ToTransferHub(body);
            if (toHub.HasValue)
            {
                return new Edge(
                    NodeId.TransferHub,
                    new NodeId(body.Id, NodeKind.Intercept),
                    toHub.Value,
                    ManeuverKind.Transfer, ManeuverKind.Transfer,
                    body.Id, false, dv.PlaneChange(body));
            }

            return null;
        }

        // -------------------------------------------------------------------
        // Прямые перелёты между спутниками одной планеты
        // -------------------------------------------------------------------

        /// <summary>
        /// Прямые перелёты между телами вокруг общего центра: спутниками одной
        /// планеты и планетами между собой.
        /// <para>
        /// Пары с домашней планетой не строятся: все маршруты от неё карта Δv
        /// описывает выверенными числами, и прямое ребро увело бы расчёт от
        /// них. Остальные пары карта не описывает вовсе - там прямой перелёт
        /// и точнее, и честнее.
        /// </para>
        /// </summary>
        private static void AddSiblingEdges(List<Edge> edges, IBodySet bodies,
                                            IDeltaVSource dv)
        {
            string homeId = bodies.Home != null ? bodies.Home.Id : null;

            foreach (IBodyData parent in bodies.Bodies)
            {
                var moons = new List<IBodyData>();
                foreach (IBodyData m in bodies.Bodies)
                {
                    if (m.ParentId == parent.Id && m.SemiMajorAxis > 0.0)
                    {
                        moons.Add(m);
                    }
                }

                for (int i = 0; i < moons.Count; i++)
                {
                    for (int j = i + 1; j < moons.Count; j++)
                    {
                        // ПАРЫ С ДОМАШНЕЙ ПЛАНЕТОЙ НЕ СТРОЯТСЯ: все маршруты
                        // от неё карта Δv описывает выверенными числами, и
                        // прямое ребро увело бы расчёт от них.
                        if (homeId != null
                            && (moons[i].Id == homeId || moons[j].Id == homeId))
                        {
                            continue;
                        }

                        SiblingTransfer t = dv.SiblingTransfer(moons[i], moons[j]);
                        if (t == null)
                        {
                            continue;
                        }

                        edges.Add(new Edge(
                            new NodeId(moons[i].Id, NodeKind.Low),
                            new NodeId(moons[j].Id, NodeKind.Low),
                            t.Dv,
                            ManeuverKind.Transfer, ManeuverKind.Transfer,
                            parent.Id,
                            // Ребро идёт между орбитами двух спутников и к
                            // поверхности не приближается - тормозить не обо что.
                            false,
                            t.PlaneChange,
                            t.Approximate,
                            t));
                    }
                }
            }
        }
    }
}
