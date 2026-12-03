namespace KerbNavigator.Domain.Spacecrafts
{
    /// <summary>Что строка «Орбита» в подсказке аппарата говорит о его траектории.</summary>
    public enum TipOrbitKind
    {
        /// <summary>Строки нет: аппарат на поверхности, или игра дала негодные числа.</summary>
        None,

        /// <summary>Орбита замкнута внутри сферы тела: «перицентр x апоцентр».</summary>
        Closed,

        /// <summary>Аппарат уйдёт из сферы тела: апоцентра нет или он за сферой, остаётся перицентр и «уход».</summary>
        Escape,
    }

    /// <summary>
    /// Строка «Орбита» в подсказке аппарата (2026-11-11, по просьбе автора: до этого высоты орбиты в подсказке не
    /// было, постановка прежнего плагина её не называла). Высоты - над уровнем моря, как у игры (<c>PeA</c>,
    /// <c>ApA</c>). Суборбитальный перицентр под землёй показывается как есть, с минусом: это правда о траектории.
    /// </summary>
    public static class TipOrbit
    {
        /// <param name="onSurface">Стоит, плавает или ждёт старта: высоты орбиты у такого аппарата ничего не значат.</param>
        /// <param name="periapsis">Высота перицентра, м.</param>
        /// <param name="apoapsis">Высота апоцентра, м. У гиперболы игра даёт отрицательную.</param>
        /// <param name="eccentricity">Эксцентриситет: с единицы и выше орбита не замкнута.</param>
        /// <param name="sphereAltitude">Высота края сферы тела, м. У Солнца бесконечность: уйти некуда.</param>
        public static TipOrbitKind Kind(bool onSurface, double periapsis, double apoapsis, double eccentricity,
            double sphereAltitude)
        {
            if (onSurface || double.IsNaN(periapsis) || double.IsInfinity(periapsis))
            {
                return TipOrbitKind.None;
            }

            // Эллипс с апоцентром за краем сферы тоже уход: до апоцентра аппарат не долетит.
            if (eccentricity >= 1.0 || double.IsNaN(apoapsis) || double.IsInfinity(apoapsis) || apoapsis < 0.0
                || apoapsis > sphereAltitude)
            {
                return TipOrbitKind.Escape;
            }
            return TipOrbitKind.Closed;
        }
    }
}
