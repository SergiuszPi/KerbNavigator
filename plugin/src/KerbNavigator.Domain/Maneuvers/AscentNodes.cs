using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Узлы взлёта после круговой орбиты (2026-12-09, контракт «Тундра»: 103,5 × 5623 км, наклонение 63,4°, Ω 96,6°,
    /// ω 270°). Перенесены из плагина в домен, чтобы ошибки ловили проверки, а не полёт.
    /// <list type="number">
    /// <item><see cref="Raise"/> - подъём апоцентра прогревом по ходу в точке с аргументом широты ω: перицентр остаётся
    /// в точке прогрева, апоцентр напротив.</item>
    /// <item><see cref="PlaneTurn"/> - поворот в заданную плоскость на линии пересечения плоскостей.</item>
    /// </list>
    /// </summary>
    public static class AscentNodes
    {
        /// <summary>Узел не раньше стольких секунд после предыдущего: развернуться и начать разгон.</summary>
        public const double Gap = 120.0;

        /// <summary>
        /// Подъём апоцентра с круговой орбиты <paramref name="circle"/> до радиуса <paramref name="apoapsisRadius"/>.
        /// Точка - где аргумент широты равен <paramref name="argument"/>° (восходящий узел по линии N × h, как у игры,
        /// плюс ω/360 периода), не раньше <paramref name="after"/> + <see cref="Gap"/>; ω не число - через четверть
        /// периода после <paramref name="after"/>. Скорость по vis-viva <c>v² = 2μ·ra / (rp·(ra + rp))</c>, где
        /// <c>rp</c> - радиус точки. <c>false</c> - апоцентр не выше орбиты: узел не нужен.
        /// </summary>
        public static bool Raise(OrbitShape circle, double after, double argument, Vec3 north, double apoapsisRadius,
            out double at, out Vec3 position, out Vec3 velocity, out Vec3 deltaV)
        {
            at = double.NaN;
            position = circle.Position;
            velocity = circle.Velocity;
            deltaV = new Vec3(0.0, 0.0, 0.0);
            if (apoapsisRadius <= circle.Position.Length)
            {
                return false;
            }
            at = after + circle.Period * 0.25;
            if (!double.IsNaN(argument))
            {
                double node = circle.NextNode(north, true, after + 1.0);
                if (!double.IsNaN(node))
                {
                    // Ближайшая точка с этим ω не раньше after + Gap: она может прийти и до следующего узла (2026-12-09:
                    // отсчёт только вперёд от узла терял виток - 3278 с вместо около 1300 при периоде 1970 с).
                    at = node + argument / 360.0 * circle.Period;
                    while (at - circle.Period >= after + Gap)
                    {
                        at -= circle.Period;
                    }
                    while (at < after + Gap)
                    {
                        at += circle.Period;
                    }
                }
            }
            circle.StateAt(at, out position, out velocity);
            double rp = position.Length;
            double speed = Math.Sqrt(2.0 * circle.Mu * apoapsisRadius / (rp * (apoapsisRadius + rp)));
            deltaV = velocity * ((speed - velocity.Length) / velocity.Length);
            return true;
        }

        /// <summary>
        /// Поворот орбиты <paramref name="shape"/> в плоскость с нормалью <paramref name="target"/>. Повернуть можно только
        /// на линии <c>n × nₜ</c>; из двух точек (не раньше <paramref name="after"/> + <see cref="Gap"/>) берётся та, где
        /// Δv меньше - у вытянутой орбиты ближе к апоцентру. Радиальная скорость остаётся, горизонтальная той же величины
        /// ложится в нужную плоскость: форма орбиты не меняется. <paramref name="angle"/> - угол между плоскостями, °.
        /// <c>false</c> - угол вне [<paramref name="minAngle"/>; <paramref name="maxAngle"/>], точки нет или Δv меньше
        /// <paramref name="minDeltaV"/> (2026-12-15: узлы в 2-5 м/с, около 0,05-0,12°, не стоили разворота и прогрева).
        /// </summary>
        public static bool PlaneTurn(OrbitShape shape, double after, Vec3 target, double minAngle, double maxAngle, double minDeltaV,
            out double at, out Vec3 position, out Vec3 velocity, out Vec3 deltaV, out double angle)
        {
            at = double.NaN;
            position = shape.Position;
            velocity = shape.Velocity;
            deltaV = new Vec3(0.0, 0.0, 0.0);
            angle = OrbitShape.Angle(shape.Normal, target);
            if (angle < minAngle || angle > maxAngle)
            {
                return false;
            }
            Vec3 unit = target / target.Length;
            Vec3 line = Vec3.Cross(shape.Normal, unit);
            line = line / line.Length;

            double best = double.PositiveInfinity;
            foreach (Vec3 direction in new[] { line, line * -1.0 })
            {
                double t = shape.NextAnomaly(shape.AnomalyOf(direction), after + Gap);
                if (double.IsNaN(t))
                {
                    continue;
                }
                Vec3 r, v;
                shape.StateAt(t, out r, out v);
                Vec3 up = r / r.Length;
                double radial = Vec3.Dot(v, up);
                Vec3 horizontal = v - up * radial;
                Vec3 along = Vec3.Cross(unit, up);
                along = along / along.Length;
                if (Vec3.Dot(along, horizontal) < 0.0)
                {
                    along = along * -1.0;
                }
                Vec3 dv = up * radial + along * horizontal.Length - v;
                if (dv.Length < best)
                {
                    best = dv.Length;
                    at = t;
                    position = r;
                    velocity = v;
                    deltaV = dv;
                }
            }
            return !double.IsNaN(at) && deltaV.Length >= minDeltaV;
        }
    }
}
