using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Долгий разгон поворота плоскости (2026-12-04, по вылету «Рудовоза»): узел, который только поворачивает скорость
    /// вокруг радиуса (<see cref="Rendezvous.ToPlane"/>), нельзя вести «как узел относительно орбиты»
    /// (<see cref="Ejection.FromNode"/>), как долгий разгон. У поворота на 72° узел - 757 м/с по нормали и 556 м/с
    /// против хода: тяга с такими долями за 199 с (34° витка) уводит скорость с 793 до 320 м/с, перицентр на 235 км под
    /// поверхность Мохо, а плоскость - на 89,8° вместо 72,6° (проверка «Поворот плоскости долгим разгоном»).
    /// Здесь цель - остаток скорости до плоскости цели в нынешней точке: <see cref="Rendezvous.ToPlane"/> с
    /// нынешними положением и скоростью, тяга по нему и до его нуля, как у «обычного» разгона по остатку узла.
    /// </summary>
    public static class PlaneBurn
    {
        /// <summary>Скорость до и после узла различается меньше чем на эту долю - поворот, а не разгон.</summary>
        public const double SpeedShare = 0.02;

        /// <summary>Нормали плоскостей различаются меньше - не поворот: обычный узел, как прежде, градусы.</summary>
        public const double MinTurn = 3.0;

        /// <summary>
        /// Узел - поворот плоскости: в точке узла скорость до и после той же величины с той же радиальной частью, а
        /// нормали орбит разошлись больше <see cref="MinTurn"/>.
        /// </summary>
        /// <param name="position">Положение в момент узла.</param>
        /// <param name="before">Скорость до узла.</param>
        /// <param name="after">Скорость сразу после узла, по плану.</param>
        public static bool IsTurn(Vec3 position, Vec3 before, Vec3 after)
        {
            double speed = before.Length;
            if (speed <= 0.0 || after.Length <= 0.0 || position.Length <= 0.0)
            {
                return false;
            }
            if (Math.Abs(after.Length - speed) > SpeedShare * speed)
            {
                return false;
            }
            Vec3 up = position / position.Length;
            if (Math.Abs(Vec3.Dot(after, up) - Vec3.Dot(before, up)) > SpeedShare * speed)
            {
                return false;
            }
            return Degrees(Vec3.Cross(position, before), Vec3.Cross(position, after)) > MinTurn;
        }

        /// <summary>Нормаль плоскости цели - орбиты по плану узла: [r × v после].</summary>
        public static Vec3 Normal(Vec3 position, Vec3 after)
        {
            Vec3 normal = Vec3.Cross(position, after);
            return normal / normal.Length;
        }

        /// <summary>Удельная энергия орбиты по плану узла, Дж/кг: она остаётся у разгона до конца.</summary>
        public static double Energy(Vec3 position, Vec3 after, double mu)
        {
            return 0.5 * Vec3.Dot(after, after) - mu / position.Length;
        }

        /// <summary>Момент импульса орбиты по плану узла, м²/с: его величина тоже остаётся.</summary>
        public static double Momentum(Vec3 position, Vec3 after)
        {
            return Vec3.Cross(position, after).Length;
        }

        /// <summary>
        /// Остаток скорости до плана в нынешней точке: скорость орбиты плана, то есть плоскость цели, энергия и момент
        /// плана (поперечная часть - момент на радиус, радиальная - по энергии, знак - нынешний), минус нынешняя. Тяга идёт
        /// по нему, а длина - остаток разгона. Прежде остаток считали с нынешней горизонтальной скоростью
        /// (<see cref="Rendezvous.ToPlane"/>), и она за разгон убывала: перицентр уходил на 43 км под поверхность.
        /// </summary>
        public static bool ToGo(Vec3 position, Vec3 velocity, Vec3 normal, double mu, double energy, double momentum,
            out Vec3 remaining)
        {
            remaining = new Vec3();
            double radius = position.Length;
            Vec3 up = position / radius;
            double across = momentum / radius;
            double outward2 = 2.0 * (energy + mu / radius) - across * across;
            double outward = outward2 > 0.0 ? Math.Sqrt(outward2) : 0.0;
            if (Vec3.Dot(velocity, up) < 0.0)
            {
                outward = -outward;
            }
            Vec3 along = Vec3.Cross(normal / normal.Length, up);
            double length = along.Length;
            if (length <= 1e-9)
            {
                return false;
            }
            remaining = up * outward + along / length * across - velocity;
            return true;
        }

        /// <summary>Угол между двумя векторами, градусы.</summary>
        public static double Degrees(Vec3 a, Vec3 b)
        {
            double cos = Vec3.Dot(a, b) / (a.Length * b.Length);
            return Math.Acos(Math.Max(-1.0, Math.Min(1.0, cos))) * 180.0 / Math.PI;
        }
    }
}
