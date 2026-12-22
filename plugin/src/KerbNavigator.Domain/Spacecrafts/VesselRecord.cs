using System.Collections.Generic;

namespace KerbNavigator.Domain.Spacecrafts
{
    /// <summary>
    /// Аппарат, как его видит окно. Простые поля вместо типов игры: мост
    /// заполняет запись один раз, домен и отрисовка больше к игре не ходят.
    /// <para>
    /// Δv здесь нет намеренно. Её оценка требует обхода всех деталей судна, а
    /// в списке аппаратов могут быть сотни - считается она только для того,
    /// на который навели курсор. См. <see cref="DeltaV"/>.
    /// </para>
    /// </summary>
    public sealed class VesselRecord
    {
        /// <summary>Guid судна строкой. Ключ избранного и единственное, что
        /// переживает переименование аппарата игроком.</summary>
        public string Id;

        public string Name;
        public CraftKind Kind;

        /// <summary>Внутреннее имя тела, у которого судно сейчас. Ключ вкладки.</summary>
        public string BodyId;

        /// <summary>Загружено ли судно сейчас: у загруженного Δv берётся
        /// стоковая, у остальных считается нами.</summary>
        public bool Loaded;

        /// <summary>
        /// Можно ли взять аппарат под управление. Нельзя - у астероидов и
        /// комет: игра пускает только к своим судам, и кнопка перехода у
        /// таких аппаратов погашена, а не отказывает после нажатия.
        /// </summary>
        public bool CanFly;

        /// <summary>Есть ли кто на борту - тогда в строке значок кербонавта.</summary>
        public bool HasCrew;
    }

    /// <summary>
    /// Распределение аппаратов по вкладкам: по одной на тело, у которого
    /// аппараты есть. Тело без аппаратов вкладки не получает - иначе с крупным
    /// планетным паком их было бы под сорок при пяти занятых.
    /// </summary>
    public static class VesselGrouping
    {
        /// <summary>
        /// Телам возвращается порядок из <paramref name="bodyOrder"/>, а не
        /// алфавитный: вкладки должны идти как в системе - Солнце, планеты по
        /// удалению, спутники сразу за своей планетой.
        /// </summary>
        public static List<BodyGroup> ByBody(IEnumerable<VesselRecord> vessels,
            IList<string> bodyOrder, FilterOptions options)
        {
            var byId = new Dictionary<string, BodyGroup>();
            var order = new Dictionary<string, int>();
            for (int i = 0; i < bodyOrder.Count; i++)
            {
                order[bodyOrder[i]] = i;
            }

            foreach (VesselRecord vessel in vessels)
            {
                if (!CraftFilter.Shown(vessel, options) || vessel.BodyId == null)
                {
                    continue;
                }

                BodyGroup group;
                if (!byId.TryGetValue(vessel.BodyId, out group))
                {
                    group = new BodyGroup { BodyId = vessel.BodyId };
                    byId[vessel.BodyId] = group;
                }
                group.Vessels.Add(vessel);
            }

            var result = new List<BodyGroup>(byId.Values);
            result.Sort(delegate(BodyGroup a, BodyGroup b)
            {
                int ia, ib;
                // Тело, которого нет в порядке, уезжает в конец, а не падает:
                // планетный пак мог добавить тело после построения порядка.
                if (!order.TryGetValue(a.BodyId, out ia)) ia = int.MaxValue;
                if (!order.TryGetValue(b.BodyId, out ib)) ib = int.MaxValue;
                return ia != ib ? ia.CompareTo(ib) : string.CompareOrdinal(a.BodyId, b.BodyId);
            });

            // Внутри вкладки - по имени. Порядок из FlightGlobals.Vessels
            // соответствует времени запуска и игроку ни о чём не говорит.
            foreach (BodyGroup group in result)
            {
                SortByName(group.Vessels);
            }
            return result;
        }

        /// <summary>
        /// Вкладка «Избранное»: отмеченные аппараты со всех тел, по имени.
        /// <para>
        /// Фильтр тот же, что у вкладок тел: иначе скрытый вид аппарата или
        /// скрытый игроком аппарат пропадал бы из списка тела, но оставался в
        /// избранном, и игрок не понимал бы, почему вкладки расходятся.
        /// </para>
        /// <para>
        /// Отметка о судне, которого больше нет, здесь просто не находит
        /// пары и не показывается - чистит такие отметки сценарный модуль.
        /// </para>
        /// </summary>
        public static List<VesselRecord> FavoritesOf(IEnumerable<VesselRecord> vessels,
            VesselMarks favorites, FilterOptions options)
        {
            var result = new List<VesselRecord>();
            if (favorites == null)
            {
                return result;
            }

            foreach (VesselRecord vessel in vessels)
            {
                if (CraftFilter.Shown(vessel, options) && favorites.Contains(vessel.Id))
                {
                    result.Add(vessel);
                }
            }
            SortByName(result);
            return result;
        }

        /// <summary>
        /// Строки колонки тел: все тела системы по порядку - любое можно сделать
        /// целью (§16) и открыть о нём справку (§17), а целью чаще ставят
        /// планету, куда ещё только летят. У тела без аппаратов строка есть,
        /// вкладки нет.
        /// </summary>
        public static List<BodyRow> Column(IList<string> bodyOrder, IList<BodyGroup> groups)
        {
            var result = new List<BodyRow>();
            var seen = new HashSet<string>();
            var byId = new Dictionary<string, BodyGroup>();
            foreach (BodyGroup group in groups)
            {
                byId[group.BodyId] = group;
            }

            foreach (string id in bodyOrder)
            {
                if (!seen.Add(id))
                {
                    continue;
                }

                BodyGroup group;
                byId.TryGetValue(id, out group);
                result.Add(new BodyRow { BodyId = id, Group = group });
            }

            // Тело с аппаратами, которого нет в порядке системы, - в конец, как
            // в ByBody: его аппараты не должны пропасть из колонки.
            foreach (BodyGroup group in groups)
            {
                if (seen.Add(group.BodyId))
                {
                    result.Add(new BodyRow { BodyId = group.BodyId, Group = group });
                }
            }
            return result;
        }

        private static void SortByName(List<VesselRecord> list)
        {
            list.Sort(delegate(VesselRecord a, VesselRecord b)
            {
                int byName = string.Compare(a.Name, b.Name, System.StringComparison.CurrentCultureIgnoreCase);
                // Два аппарата с одним именем - обычное дело («Зонд», «Зонд»):
                // без второго ключа они менялись бы местами между пересборками.
                return byName != 0 ? byName : string.CompareOrdinal(a.Id, b.Id);
            });
        }
    }

    public sealed class BodyGroup
    {
        public string BodyId;
        public readonly List<VesselRecord> Vessels = new List<VesselRecord>();
    }

    /// <summary>Строка колонки тел.</summary>
    public sealed class BodyRow
    {
        public string BodyId;

        /// <summary>Аппараты тела. <c>null</c> - аппаратов нет, и вкладки у строки нет.</summary>
        public BodyGroup Group;
    }
}
