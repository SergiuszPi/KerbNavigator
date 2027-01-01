using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Ось управления вдоль тяги на время разгона (2026-12-05). SAS игры ведёт ось <c>ReferenceTransform.up</c>, а автопилоты
    /// и исполнитель узла считают, что двигатели толкают вдоль неё. После стыковки «Управление отсюда» остаётся на
    /// стыковочном узле, и его ось стоит поперёк двигателей: «Рудовоз» на Мохо при сходе узлом держал «до оси 0,4°»,
    /// а тяга шла на 90° вбок, остаток узла рос с 37,2 до 47,5 м/с, корабль вращался, и узел срывался. С окто, стоявшим
    /// вдоль двигателей, всё работало. Поэтому на время работы автопилота ось управления берётся у командной детали, чья ось
    /// совпадает с тягой, а потом возвращается на прежнюю. Владельцев несколько (посадка и исполнитель узла работают
    /// вместе): прежняя ось возвращается, когда отдал последний.
    /// </summary>
    internal static class ThrustReference
    {
        /// <summary>Ось годится, если тяга не дальше этого угла, °.</summary>
        private const double Fine = 20.0;

        /// <summary>Деталь берётся, только если её ось не дальше этого угла от тяги, °.</summary>
        private const double Good = 12.0;

        private static readonly HashSet<object> Owners = new HashSet<object>();
        private static Vessel _vessel;
        private static Part _original;

        /// <summary>Какую ось без подходящей детали уже назвали в журнале: Take зовут раз в секунду, и строка не должна повторяться.</summary>
        private static Part _said;

        /// <summary>
        /// Взять: если ось управления стоит не вдоль работающих двигателей - переключить на командную деталь вдоль них.
        /// Можно вызывать снова: уже переключено - ничего. Нет работающих двигателей или подходящей детали - ничего.
        /// </summary>
        public static void Take(object owner, Vessel vessel)
        {
            if (vessel == null || vessel.ReferenceTransform == null)
            {
                return;
            }
            if (_vessel != null && _vessel != vessel)
            {
                Release();
            }
            Owners.Add(owner);
            double thrust, lever, tilt;
            int engines;
            Vector3d direction;
            BurnProbe.EngineTorque(vessel, out thrust, out lever, out tilt, out engines, out direction);
            if (engines == 0 || direction.sqrMagnitude < 0.25 || tilt <= Fine)
            {
                return;
            }

            Part best = null;
            double bestAngle = Good;
            foreach (Part part in vessel.parts)
            {
                Transform axis = part.FindModuleImplementing<ModuleCommand>() != null ? part.GetReferenceTransform() : null;
                if (axis == null)
                {
                    continue;
                }
                double angle = Vector3d.Angle(axis.up, direction);
                if (angle < bestAngle)
                {
                    bestAngle = angle;
                    best = part;
                }
            }
            Part now = vessel.GetReferenceTransformPart();
            if (best == null && now == _said)
            {
                return;
            }
            if (best == null)
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] ось управления ({0}) на {1:0}° от тяги, командной детали вдоль тяги нет - оставляю как есть",
                    now != null && now.partInfo != null ? now.partInfo.name : "?", tilt));
                _said = now;
                return;
            }
            if (_original == null)
            {
                _vessel = vessel;
                _original = now;
            }
            vessel.SetReferenceTransform(best, false);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] ось управления ({0}) была на {1:0}° от тяги: на время разгона - {2} ({3:0.0}° от тяги)",
                now != null && now.partInfo != null ? now.partInfo.name : "?", tilt,
                best.partInfo != null ? best.partInfo.name : "?", bestAngle));
        }

        /// <summary>Деталь, с которой управляли до того, как ось взяли на время разгона; не брали - <c>null</c>.</summary>
        public static Part Original(Vessel vessel)
        {
            return vessel != null && _vessel == vessel ? _original : null;
        }

        /// <summary>Отдать: последний владелец возвращает прежнюю ось управления.</summary>
        public static void Give(object owner)
        {
            Owners.Remove(owner);
            if (Owners.Count == 0)
            {
                Release();
            }
        }

        private static void Release()
        {
            Vessel vessel = _vessel;
            Part original = _original;
            _vessel = null;
            _original = null;
            if (vessel == null || original == null || original.vessel != vessel)
            {
                return;
            }
            vessel.SetReferenceTransform(original, false);
            Debug.Log("[KerbNavigator] ось управления возвращена: " + (original.partInfo != null ? original.partInfo.name : "?"));
        }
    }
}
