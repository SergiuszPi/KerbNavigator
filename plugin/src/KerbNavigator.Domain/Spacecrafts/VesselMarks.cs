using System.Collections.Generic;

namespace KerbNavigator.Domain.Spacecrafts
{
    /// <summary>
    /// Отметки аппаратов - множество Guid судов. Таких множеств два:
    /// избранное (звёздочка) и скрытые (глаз, 2026-10-27). С 2027-01-01 так же
    /// хранятся избранные контракты, по Guid контракта.
    /// <para>
    /// Хранится не здесь: домен не знает ни про файл сохранения, ни про
    /// ConfigNode. Хранением занимается сценарный модуль плагина, а это -
    /// само множество и правила работы с ним.
    /// </para>
    /// </summary>
    public sealed class VesselMarks
    {
        private readonly HashSet<string> _ids = new HashSet<string>();

        public bool Contains(string id)
        {
            return !string.IsNullOrEmpty(id) && _ids.Contains(id);
        }

        /// <summary>Переключает отметку. Возвращает новое состояние.</summary>
        public bool Toggle(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }
            if (_ids.Remove(id))
            {
                return false;
            }
            _ids.Add(id);
            return true;
        }

        public int Count
        {
            get { return _ids.Count; }
        }

        public void Load(IEnumerable<string> ids)
        {
            _ids.Clear();
            if (ids == null)
            {
                return;
            }
            foreach (string id in ids)
            {
                if (!string.IsNullOrEmpty(id))
                {
                    _ids.Add(id);
                }
            }
        }

        public List<string> Save()
        {
            return new List<string>(_ids);
        }

        /// <summary>
        /// Выбрасывает отметки о судах, которых больше нет: разобрали на
        /// орбите, вернули на Кербин, разбили.
        /// <para>
        /// Чистится по живому списку, а не по событию уничтожения судна:
        /// корабль может исчезнуть и в другой сессии - например, игрок
        /// откатил сохранение. Возвращает, сколько отметок убрано.
        /// </para>
        /// </summary>
        public int Prune(IEnumerable<string> existingIds)
        {
            var alive = new HashSet<string>();
            foreach (string id in existingIds)
            {
                if (!string.IsNullOrEmpty(id))
                {
                    alive.Add(id);
                }
            }

            var dead = new List<string>();
            foreach (string id in _ids)
            {
                if (!alive.Contains(id))
                {
                    dead.Add(id);
                }
            }
            foreach (string id in dead)
            {
                _ids.Remove(id);
            }
            return dead.Count;
        }
    }
}
