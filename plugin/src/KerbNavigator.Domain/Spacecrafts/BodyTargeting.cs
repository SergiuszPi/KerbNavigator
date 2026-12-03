using System.Collections.Generic;

namespace KerbNavigator.Domain.Spacecrafts
{
    /// <summary>
    /// Какие тела можно сделать целью (DEVELOPMENT.md §16).
    /// <para>
    /// Тело, в сфере влияния которого аппарат, и все тела выше него игра целью
    /// не держит: снимает такую цель в следующем же такте -
    /// <c>FlightGlobals.UpdateInformation</c> и
    /// <c>OrbitTargeter.DropInvalidTargets</c>, проверено инспектором. Прицел у
    /// них был бы обманом: клик - и цель тут же пропала.
    /// </para>
    /// </summary>
    public static class BodyTargeting
    {
        /// <summary>
        /// Можно ли сделать тело целью, когда аппарат в сфере влияния тела
        /// <paramref name="mainBodyId"/>. Светило - никогда: оно выше любого
        /// тела. Неизвестное тело - тоже нет: не из чего понять, где оно.
        /// </summary>
        /// <param name="parents">Родители тел - <see cref="BodyOrder.Parents"/>.</param>
        public static bool Allowed(IDictionary<string, string> parents, string mainBodyId, string bodyId)
        {
            string parent;
            if (bodyId == null || !parents.TryGetValue(bodyId, out parent) || string.IsNullOrEmpty(parent))
            {
                return false;
            }

            // Вверх от тела аппарата до светила. Счётчик - от замкнутых
            // родителей: в конфигах Kopernicus они встречаются (см. BodyOrder).
            string current = mainBodyId;
            for (int step = 0; current != null && step <= parents.Count; step++)
            {
                if (current == bodyId)
                {
                    return false;
                }

                string up;
                current = parents.TryGetValue(current, out up) && !string.IsNullOrEmpty(up) ? up : null;
            }
            return true;
        }
    }
}
