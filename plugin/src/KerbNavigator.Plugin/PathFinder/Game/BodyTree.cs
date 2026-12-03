using System.Collections.Generic;
using KerbNavigator.Domain.PathFinder;

namespace KerbNavigator.PathFinder.Game
{
    /// <summary>Строка списка тел: тело плюс глубина вложенности для отступа.</summary>
    public struct BodyRow
    {
        public readonly IBodyData Body;

        /// <summary>0 - планета, 1 - спутник, 2 - спутник спутника (Tal у Wal).</summary>
        public readonly int Depth;

        public BodyRow(IBodyData body, int depth)
        {
            Body = body;
            Depth = depth;
        }
    }

    /// <summary>
    /// Раскладывает тела в порядке, удобном для выбора: планета, сразу под ней
    /// её спутники с отступом, и так далее. Звезда уходит в конец - до неё
    /// летают редко, а первой строкой она только мешает.
    /// </summary>
    public static class BodyTree
    {
        public static List<BodyRow> Build(IBodySet set)
        {
            var rows = new List<BodyRow>();
            if (set == null || set.Root == null)
            {
                return rows;
            }

            foreach (IBodyData body in set.Bodies)
            {
                // Планеты - те, чей родитель звезда.
                if (body.ParentId != null && body.ParentId == set.Root.Id)
                {
                    rows.Add(new BodyRow(body, 0));
                    AddChildren(set, body, 1, rows);
                }
            }

            // Звезда последней.
            rows.Add(new BodyRow(set.Root, 0));
            return rows;
        }

        private static void AddChildren(IBodySet set, IBodyData parent, int depth,
                                        List<BodyRow> rows)
        {
            foreach (IBodyData body in set.Bodies)
            {
                if (body.ParentId == parent.Id)
                {
                    rows.Add(new BodyRow(body, depth));
                    AddChildren(set, body, depth + 1, rows);
                }
            }
        }

        /// <summary>Номер строки для тела. −1, если тела в списке нет.</summary>
        public static int IndexOf(List<BodyRow> rows, string bodyId)
        {
            if (bodyId == null)
            {
                return -1;
            }
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Body.Id == bodyId)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
