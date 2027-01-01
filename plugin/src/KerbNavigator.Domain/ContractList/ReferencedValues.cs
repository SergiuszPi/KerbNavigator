using System;
using System.Collections.Generic;
using System.Reflection;

namespace KerbNavigator.Domain.ContractList
{
    /// <summary>
    /// Все значения заданного типа в полях объекта - и закрытых, и унаследованных, и в списках. Так узнаётся, к каким
    /// телам относится контракт (2027-01-01): общего поля «тело» у игры нет, каждый класс контракта и задачи держит
    /// своё (<c>targetBody</c>, <c>TargetBody</c>, <c>Destination</c>, <c>targetBodies</c>, <c>deliveryBody</c>), а
    /// перечень имён отстал бы от первого же мода с контрактами. Поэтому смотрится тип поля, а не имя.
    /// <para>
    /// В домене, а не в плагине, ради проверок: тип значения - параметр, и вместо тела игры подставляется любой класс.
    /// </para>
    /// </summary>
    public static class ReferencedValues<TValue> where TValue : class
    {
        private static readonly Dictionary<Type, FieldInfo[]> Fields = new Dictionary<Type, FieldInfo[]>();

        /// <summary>Дописывает в <paramref name="into"/> значения из полей <paramref name="holder"/> без повторов.</summary>
        public static void Collect(object holder, ICollection<TValue> into)
        {
            if (holder == null)
            {
                return;
            }

            foreach (FieldInfo field in Of(holder.GetType()))
            {
                object value = field.GetValue(holder);
                var one = value as TValue;
                if (one != null)
                {
                    Add(one, into);
                    continue;
                }

                var many = value as IEnumerable<TValue>;
                if (many != null)
                {
                    foreach (TValue item in many)
                    {
                        Add(item, into);
                    }
                }
            }
        }

        private static void Add(TValue value, ICollection<TValue> into)
        {
            if (value != null && !into.Contains(value))
            {
                into.Add(value);
            }
        }

        /// <summary>Подходящие поля класса и всех его предков - ищутся раз на класс.</summary>
        private static FieldInfo[] Of(Type type)
        {
            FieldInfo[] found;
            if (Fields.TryGetValue(type, out found))
            {
                return found;
            }

            const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                                     | BindingFlags.DeclaredOnly;
            var list = new List<FieldInfo>();
            for (Type level = type; level != null; level = level.BaseType)
            {
                // Закрытое поле предка сам потомок не отдаёт, поэтому обход по ступеням.
                foreach (FieldInfo field in level.GetFields(Own))
                {
                    if (typeof(TValue).IsAssignableFrom(field.FieldType)
                        || typeof(IEnumerable<TValue>).IsAssignableFrom(field.FieldType))
                    {
                        list.Add(field);
                    }
                }
            }
            found = list.ToArray();
            Fields[type] = found;
            return found;
        }
    }
}
