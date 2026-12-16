using System.Collections.Generic;

namespace KerbNavigator.Domain.Diagnostics
{
    /// <summary>
    /// Ограничитель повторов в журнале (2026-12-16, замечание автора): исключение из <c>Update</c> вкладки
    /// повторяется каждый кадр и за минуту пишет тысячи одинаковых стеков. Первая запись по ключу проходит
    /// сразу, следующая - не раньше чем через <see cref="Period"/> и с числом пропущенных.
    /// </summary>
    public sealed class LogThrottle
    {
        /// <summary>Пауза между записями по одному ключу, с.</summary>
        public const double Period = 60.0;

        private sealed class Entry
        {
            public double At;
            public int Skipped;
        }

        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>();

        /// <summary>Писать ли сейчас; <paramref name="skipped"/> - сколько повторов не записано с прошлой записи.</summary>
        public bool Allow(string key, double now, out int skipped)
        {
            skipped = 0;
            Entry entry;
            if (!_entries.TryGetValue(key, out entry))
            {
                _entries[key] = new Entry { At = now };
                return true;
            }

            if (now - entry.At < Period)
            {
                entry.Skipped++;
                return false;
            }

            skipped = entry.Skipped;
            entry.Skipped = 0;
            entry.At = now;
            return true;
        }
    }
}
