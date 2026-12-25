using System.Collections.Generic;

namespace KerbNavigator.Domain.PathFinder
{
    /// <summary>
    /// Сколько Δv маршрута стартовые ступени отработают в плотном воздухе: только это берётся по расходу у земли, когда
    /// запас корабля сравнивается с маршрутом.
    /// </summary>
    public static class AirBudget
    {
        /// <summary>Манёвр в плотном воздухе: подъём или спуск у тела, чей воздух от 1 кПа.</summary>
        public static bool InAir(Step step, IBodySet bodies)
        {
            if (step.Kind != ManeuverKind.Ascent && step.Kind != ManeuverKind.Descent)
            {
                return false;
            }

            IBodyData body = bodies != null ? bodies.ById(step.BodyId) : null;
            return body != null && body.CanAerobrake();
        }

        /// <summary>
        /// Атмосферные участки в начале оставшегося пути, до первого прожига в вакууме.
        /// <para>
        /// 2026-12-25, снимок автора: в сумму шли все атмосферные участки, и взлёт с Игни после двух перелётов
        /// пересчитывал станцию на орбите по расходу у земли: «У ракеты» 552 вместо 2 387 (ядерные двигатели, 185 с вместо
        /// 800 с). Ступени тратятся по порядку, и то, что после перелёта, нижним ступеням не достанется.
        /// </para>
        /// </summary>
        /// <param name="dv">Цены оставшихся участков по порядку; нулевые (торможение воздухом) не в счёт.</param>
        /// <param name="air">Идёт ли участок в плотном воздухе.</param>
        public static double Leading(IReadOnlyList<double> dv, IReadOnlyList<bool> air)
        {
            double sum = 0.0;
            for (int i = 0; i < dv.Count; i++)
            {
                if (dv[i] <= 0.0)
                {
                    continue;
                }
                if (!air[i])
                {
                    break;
                }
                sum += dv[i];
            }
            return sum;
        }
    }
}
