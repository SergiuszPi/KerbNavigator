using System.Collections.Generic;

namespace KerbNavigator.Domain.Spacecrafts
{
    /// <summary>Тело системы - ровно то, что нужно для порядка вкладок.</summary>
    public sealed class BodyNode
    {
        public string Id;

        /// <summary>Вокруг кого обращается. <c>null</c> - центральное светило.</summary>
        public string ParentId;

        /// <summary>Большая полуось, м. Чем меньше, тем раньше в списке.</summary>
        public double SemiMajorAxis;
    }

    /// <summary>
    /// Порядок вкладок: обход системы сверху вниз - светило, его планеты по
    /// удалению, спутники каждой планеты сразу за ней.
    /// <para>
    /// Алфавитный порядок был бы проще, но читается хуже: Муна и Минмус должны
    /// стоять за Кербином, а не между Джулом и Дресом. Это тот же обход, что в
    /// KerbPathFinder делал BodyTree.
    /// </para>
    /// </summary>
    public static class BodyOrder
    {
        public static List<string> Build(IEnumerable<BodyNode> bodies)
        {
            var children = new Dictionary<string, List<BodyNode>>();
            var roots = new List<BodyNode>();

            foreach (BodyNode body in bodies)
            {
                if (string.IsNullOrEmpty(body.ParentId))
                {
                    roots.Add(body);
                    continue;
                }

                List<BodyNode> list;
                if (!children.TryGetValue(body.ParentId, out list))
                {
                    list = new List<BodyNode>();
                    children[body.ParentId] = list;
                }
                list.Add(body);
            }

            roots.Sort(ByDistance);
            var result = new List<string>();
            foreach (BodyNode root in roots)
            {
                Walk(root, children, result);
            }
            return result;
        }

        /// <summary>
        /// Родитель каждого тела: <c>null</c> - у светила. Одна таблица и для
        /// глубин колонки, и для запрета целей (<see cref="BodyTargeting"/>).
        /// </summary>
        public static Dictionary<string, string> Parents(IEnumerable<BodyNode> bodies)
        {
            var result = new Dictionary<string, string>();
            foreach (BodyNode body in bodies)
            {
                result[body.Id] = body.ParentId;
            }
            return result;
        }

        /// <summary>
        /// Глубина тела в системе: светило - 0, планета - 1, спутник - 2.
        /// Нужна колонке тел, где спутники стоят с отступом под своей планетой.
        /// Тело с неизвестным или замкнутым родителем получает 0, а не уводит
        /// подсчёт в бесконечность.
        /// </summary>
        public static Dictionary<string, int> Depths(IEnumerable<BodyNode> bodies)
        {
            Dictionary<string, string> parent = Parents(bodies);

            var result = new Dictionary<string, int>();
            foreach (string id in parent.Keys)
            {
                int depth = 0;
                string current = id;
                var seen = new HashSet<string> { id };
                string up;
                while (parent.TryGetValue(current, out up) && !string.IsNullOrEmpty(up)
                       && parent.ContainsKey(up) && seen.Add(up))
                {
                    depth++;
                    current = up;
                }
                result[id] = depth;
            }
            return result;
        }

        private static void Walk(BodyNode body, Dictionary<string, List<BodyNode>> children,
            List<string> result)
        {
            // Защита от цикла: родитель, замкнутый сам на себя, в конфигах
            // Kopernicus встречается, и обход по нему не должен уходить в
            // бесконечность.
            if (result.Contains(body.Id))
            {
                return;
            }
            result.Add(body.Id);

            List<BodyNode> kids;
            if (!children.TryGetValue(body.Id, out kids))
            {
                return;
            }

            kids.Sort(ByDistance);
            foreach (BodyNode kid in kids)
            {
                Walk(kid, children, result);
            }
        }

        private static int ByDistance(BodyNode a, BodyNode b)
        {
            int byOrbit = a.SemiMajorAxis.CompareTo(b.SemiMajorAxis);
            return byOrbit != 0 ? byOrbit : string.CompareOrdinal(a.Id, b.Id);
        }
    }
}
