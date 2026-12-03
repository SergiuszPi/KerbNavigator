using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Atlas
{
    /// <summary>
    /// Чем тело посещено - значки в строке Kerb Atlas, в этом порядке слева
    /// направо (2026-11-01, по просьбе автора: вместо одной галочки).
    /// </summary>
    public enum Visit
    {
        Crew,
        Rover,
        Probe,
    }

    /// <summary>
    /// Отметки «Посещено» у тел (2026-10-30) - по множеству внутренних имён
    /// тел на каждый вид посещения (<see cref="Visit"/>, с 2026-11-01; до того
    /// отметка была одна): <c>bodyName</c> игры («Kerbin», «Mun»), а не
    /// названий на языке окна. Язык окна и игры можно сменить, а отметка
    /// остаётся при теле.
    /// <para>
    /// Хранится не здесь: файл сохранения и ConfigNode - дело сценарного
    /// модуля плагина, как у отметок аппаратов
    /// (<see cref="Spacecrafts.VesselMarks"/>), а это - сами множества и
    /// правила работы с ними.
    /// </para>
    /// <para>
    /// В отличие от отметок аппаратов, отметки тел, которых в игре нет, не
    /// вычищаются: тело само не исчезает, его убирает планетный пак, а пак
    /// могут вернуть - и отметки вернутся вместе с ним. Лишняя строка в
    /// сохранении ничего не стоит.
    /// </para>
    /// </summary>
    public sealed class VisitedBodies
    {
        /// <summary>Все виды посещения - по порядку значков.</summary>
        public static readonly Visit[] Kinds = { Visit.Crew, Visit.Rover, Visit.Probe };

        /// <summary>
        /// Имена - как есть, с учётом регистра: так их сравнивает и игра
        /// (<c>FlightGlobals.GetBodyByName</c> - по словарю имён), и колонка
        /// тел Kerb Atlas. По множеству на вид.
        /// </summary>
        private readonly HashSet<string>[] _ids =
        {
            new HashSet<string>(StringComparer.Ordinal),
            new HashSet<string>(StringComparer.Ordinal),
            new HashSet<string>(StringComparer.Ordinal),
        };

        public bool Contains(string bodyId, Visit kind)
        {
            return !string.IsNullOrEmpty(bodyId) && _ids[(int)kind].Contains(bodyId);
        }

        /// <summary>
        /// Значок этого вида к телу применим (2026-11-02, просьба автора:
        /// «убери несоответствующие иконки с тел, к которым они неприменимы»).
        /// Ровер - только где есть твёрдая поверхность: у газовых гигантов и
        /// светила её нет. Экипаж - куда угодно, кроме светила: орбита и пролёт
        /// газового гиганта - тоже посещение. Зонд - везде, и к светилу тоже.
        /// </summary>
        public static bool Applies(Visit kind, bool star, bool surface)
        {
            switch (kind)
            {
                case Visit.Crew:
                    return !star;
                case Visit.Rover:
                    return !star && surface;
                default:
                    return true;
            }
        }

        /// <summary>Переключает отметку одного вида. Возвращает новое состояние.</summary>
        public bool Toggle(string bodyId, Visit kind)
        {
            if (string.IsNullOrEmpty(bodyId))
            {
                return false;
            }
            HashSet<string> ids = _ids[(int)kind];
            if (ids.Remove(bodyId))
            {
                return false;
            }
            ids.Add(bodyId);
            return true;
        }

        /// <summary>Сколько тел посещено хоть чем-то.</summary>
        public int Count
        {
            get
            {
                var all = new HashSet<string>(StringComparer.Ordinal);
                foreach (HashSet<string> ids in _ids)
                {
                    all.UnionWith(ids);
                }
                return all.Count;
            }
        }

        /// <summary>
        /// Отметки одного вида из сохранения - вместо прежних этого вида.
        /// Пробелы по краям срезаются, пустые строки и повторы пропускаются:
        /// сохранение могли поправить руками.
        /// </summary>
        public void Load(Visit kind, IEnumerable<string> bodyIds)
        {
            HashSet<string> into = _ids[(int)kind];
            into.Clear();
            if (bodyIds == null)
            {
                return;
            }
            foreach (string id in bodyIds)
            {
                string trimmed = id != null ? id.Trim() : null;
                if (!string.IsNullOrEmpty(trimmed))
                {
                    into.Add(trimmed);
                }
            }
        }

        /// <summary>
        /// Отметки одного вида для сохранения - по алфавиту: порядок множества
        /// случаен, а так файл между сохранениями без нужды не меняется.
        /// </summary>
        public List<string> Save(Visit kind)
        {
            var ids = new List<string>(_ids[(int)kind]);
            ids.Sort(StringComparer.Ordinal);
            return ids;
        }
    }
}
