using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Орбита после узла уходит в поверхность (2026-12-05, просьба автора после вылета «Рудовоза» у Мохо 2026-12-04):
    /// «Выполнить манёвр» и автопилоты такой узел не исполняют. Нужен перицентр ниже радиуса тела и перед аппаратом:
    /// у замкнутой орбиты он всегда впереди, у открытой - если аппарат ещё снижается (радиальная скорость вниз).
    /// Высота рельефа и атмосфера не считаются: граница - радиус тела.
    /// </summary>
    public static class SurfaceCheck
    {
        /// <summary>
        /// Уйдёт ли орбита по плану узла в поверхность.
        /// </summary>
        /// <param name="position">Положение в момент узла, от центра тела.</param>
        /// <param name="velocity">Скорость сразу после узла, по плану.</param>
        /// <param name="mu">Параметр тяготения тела.</param>
        /// <param name="radius">Радиус тела.</param>
        /// <param name="periapsis">Радиус перицентра плана; при открытой орбите, ушедшей от перицентра, не имеет значения.</param>
        public static bool Hits(Vec3 position, Vec3 velocity, double mu, double radius, out double periapsis)
        {
            OrbitShape shape = OrbitShape.Of(position, velocity, mu, 0.0);
            periapsis = shape.Periapsis;
            if (periapsis >= radius)
            {
                return false;
            }
            return shape.Eccentricity < 1.0 || Vec3.Dot(position, velocity) < 0.0;
        }
    }
}
