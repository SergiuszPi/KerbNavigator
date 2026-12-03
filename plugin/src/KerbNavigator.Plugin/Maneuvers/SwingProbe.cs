using System.Collections.Generic;
using KerbNavigator.Domain.Launch;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Отсчёт кадра для <see cref="CalmWatch"/> (2026-11-04): куда смотрит ось аппарата и как стоит каждая деталь
    /// относительно корневой. Решает домен, здесь только чтение игры.
    /// </summary>
    internal static class SwingProbe
    {
        /// <summary>
        /// Ось - <c>ReferenceTransform.up</c>, как и угол до направления разгона. Мировые оси ниже высоты, где система
        /// отсчёта вращается с телом, поворачиваются с ним, но у Кербина это 0,017°/с и за окно 3 с меньше предела в 20
        /// раз. Детали без своего <c>rb</c> движутся с родителем и ничего не добавляют, как и в
        /// <see cref="ManeuverExecutor.Flex"/>.
        /// </summary>
        public static void Feed(Vessel vessel, CalmWatch watch)
        {
            Vector3d axis = vessel.ReferenceTransform.up;
            watch.AddAxis(new Vec3(axis.x, axis.y, axis.z));

            Part root = vessel.rootPart;
            if (root == null || root.rb == null)
            {
                return;
            }
            Quaternion rootInverse = Quaternion.Inverse(root.rb.rotation);
            List<Part> parts = vessel.parts;
            for (int i = 0; i < parts.Count; i++)
            {
                Part part = parts[i];
                if (part != null && part != root && part.rb != null)
                {
                    Quaternion pose = rootInverse * part.rb.rotation;
                    watch.AddPart(i, pose.x, pose.y, pose.z, pose.w);
                }
            }
        }
    }
}
