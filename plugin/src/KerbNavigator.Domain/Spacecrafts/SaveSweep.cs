using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Spacecrafts
{
    /// <summary>Файл сохранения, как его видит очистка. Мост заполняет из папки игры.</summary>
    public sealed class SaveRecord
    {
        /// <summary>Имя без расширения: persistent, quicksave, «Быстрое сохранение #12».</summary>
        public string Name;

        /// <summary>Время создания файла - по нему решается, какие пять новее (решено 2026-10-25).</summary>
        public DateTime Created;

        /// <summary>Время записи - только чтобы порядок при равном времени создания был один и тот же.</summary>
        public DateTime Modified;

        /// <summary>Размер вместе с .loadmeta, байты.</summary>
        public long Bytes;
    }

    /// <summary>Что сделает очистка: какие сохранения удалит и какие из обычных оставит.</summary>
    public sealed class SavePlan
    {
        /// <summary>Будут удалены - от новых к старым.</summary>
        public readonly List<SaveRecord> Delete = new List<SaveRecord>();

        /// <summary>Остаются из обычных сохранений - самые новые, от новых к старым.</summary>
        public readonly List<SaveRecord> Keep = new List<SaveRecord>();

        /// <summary>Сколько места освободится, байты.</summary>
        public long Bytes;
    }

    /// <summary>
    /// Очистка сохранений игры: удаляет все сохранения, кроме автосохранения,
    /// быстрого сохранения по F5 и пяти самых новых по времени создания
    /// (решено 2026-10-25).
    /// <para>
    /// Автосохранение игры - <c>persistent</c>, по F5 - <c>quicksave</c>; их
    /// имена от языка не зависят. Остальное - сохранения, названные игроком
    /// или игрой по Alt+F5 («Быстрое сохранение #N»): за долгую игру их
    /// набираются сотни по десятку мегабайт.
    /// </para>
    /// <para>
    /// Порядок - по времени создания, при равном - по времени записи, затем по
    /// имени: план не должен зависеть от порядка, в котором система отдала
    /// файлы.
    /// </para>
    /// </summary>
    public static class SaveSweep
    {
        /// <summary>Сколько обычных сохранений оставить.</summary>
        public const int KeepLatest = 5;

        /// <summary>Автосохранение и быстрое сохранение по F5 - не трогаются никогда.</summary>
        private static readonly string[] Protected = { "persistent", "quicksave" };

        public static bool IsProtected(string name)
        {
            foreach (string p in Protected)
            {
                if (string.Equals(name, p, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public static SavePlan Plan(IEnumerable<SaveRecord> saves, int keep)
        {
            var plan = new SavePlan();
            if (saves == null)
            {
                return plan;
            }

            var ordinary = new List<SaveRecord>();
            foreach (SaveRecord s in saves)
            {
                if (s != null && !string.IsNullOrEmpty(s.Name) && !IsProtected(s.Name))
                {
                    ordinary.Add(s);
                }
            }

            ordinary.Sort(delegate(SaveRecord a, SaveRecord b)
            {
                int byCreated = b.Created.CompareTo(a.Created);
                if (byCreated != 0)
                {
                    return byCreated;
                }
                int byModified = b.Modified.CompareTo(a.Modified);
                return byModified != 0 ? byModified : string.CompareOrdinal(a.Name, b.Name);
            });

            for (int i = 0; i < ordinary.Count; i++)
            {
                if (i < keep)
                {
                    plan.Keep.Add(ordinary[i]);
                }
                else
                {
                    plan.Delete.Add(ordinary[i]);
                    plan.Bytes += ordinary[i].Bytes;
                }
            }
            return plan;
        }
    }
}
