using System.Collections.Generic;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Функции плагина, которые открываются наукой (2026-11-03) - <see cref="Research"/>.</summary>
    public enum PluginFeature
    {
        /// <summary>«Построить манёвр» и «Выполнить манёвр».</summary>
        Nodes,
        Ascent,
        Landing,
        Rendezvous,
        Docking,
        Rover,
    }

    /// <summary>Узел дерева технологий: столько, чтобы сказать, как до него дойти.</summary>
    public sealed class ResearchNode
    {
        public string Id;
        public string Title;

        /// <summary>Цена, очков науки.</summary>
        public int Cost;
        public bool Researched;

        /// <summary>Хватает одного изученного родителя; иначе нужны все.</summary>
        public bool AnyParent;
        public List<string> Parents = new List<string>();
    }

    /// <summary>
    /// Что открывает какой узел науки и что изучить, чтобы до него дойти (2026-11-03, по просьбе автора:
    /// функции открываются по мере развития науки, как в других автопилотах). Таблица - как у других автопилотов
    /// (конфиг узла другого автопилота): планировщик и редактор узлов -
    /// advFlightControl, взлёт и посадка - unmannedTech, сближение и стыковка - advUnmanned, ровер - fieldScience.
    /// Те же узлы и в той же логике, чтобы карьера с этим плагином шла так же.
    /// </summary>
    public static class Research
    {
        public static string TechOf(PluginFeature feature)
        {
            switch (feature)
            {
                case PluginFeature.Nodes:
                    return "advFlightControl";
                case PluginFeature.Ascent:
                case PluginFeature.Landing:
                    return "unmannedTech";
                case PluginFeature.Rendezvous:
                case PluginFeature.Docking:
                    return "advUnmanned";
                default:
                    return "fieldScience";
            }
        }

        /// <summary>
        /// Что изучить по порядку, чтобы открыть узел <paramref name="id"/>: родители раньше детей, сам узел
        /// последним. Уже изучен - пусто. Такого узла нет или до него не дойти (дерево от мода с циклом) -
        /// <c>null</c>. Хватает одного родителя - идём через того, что дешевле всего; нужны все - через всех,
        /// общий предок один раз. Родителя нет в дереве - он не мешает: требовать нечего.
        /// </summary>
        public static List<ResearchNode> Path(IDictionary<string, ResearchNode> tree, string id)
        {
            ResearchNode node;
            return tree.TryGetValue(id, out node)
                ? Walk(tree, node, new HashSet<string>(), new Dictionary<string, List<ResearchNode>>())
                : null;
        }

        public static int Cost(IEnumerable<ResearchNode> path)
        {
            int cost = 0;
            foreach (ResearchNode node in path)
            {
                cost += node.Cost;
            }
            return cost;
        }

        /// <param name="visiting">Узлы на пути сюда: снова встретить такой - цикл.</param>
        /// <param name="known">Уже посчитанные пути: иначе узел с многими потомками считался бы раз на каждого.</param>
        private static List<ResearchNode> Walk(IDictionary<string, ResearchNode> tree, ResearchNode node,
            HashSet<string> visiting, Dictionary<string, List<ResearchNode>> known)
        {
            List<ResearchNode> path;
            if (known.TryGetValue(node.Id, out path))
            {
                return path;
            }
            path = new List<ResearchNode>();
            if (node.Researched)
            {
                return path;
            }
            if (!visiting.Add(node.Id))
            {
                return null;
            }

            bool reached = true;
            List<ResearchNode> cheapest = null;
            bool anyKnown = false;
            foreach (string id in node.Parents)
            {
                ResearchNode parent;
                if (!tree.TryGetValue(id, out parent))
                {
                    continue;
                }
                anyKnown = true;
                List<ResearchNode> steps = Walk(tree, parent, visiting, known);
                if (!node.AnyParent)
                {
                    reached = reached && steps != null;
                    if (steps != null)
                    {
                        Merge(path, steps);
                    }
                }
                else if (steps != null && (cheapest == null || Cost(steps) < Cost(cheapest)))
                {
                    cheapest = steps;
                }
            }
            visiting.Remove(node.Id);

            if (node.AnyParent && anyKnown)
            {
                reached = cheapest != null;
                if (reached)
                {
                    Merge(path, cheapest);
                }
            }
            if (!reached)
            {
                return null;
            }
            path.Add(node);
            known[node.Id] = path;
            return path;
        }

        private static void Merge(List<ResearchNode> path, List<ResearchNode> steps)
        {
            foreach (ResearchNode step in steps)
            {
                if (!path.Contains(step))
                {
                    path.Add(step);
                }
            }
        }
    }
}
