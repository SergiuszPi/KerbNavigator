using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Окно взлёта в плоскость цели: когда старт под ней и куда тогда лететь.</summary>
    public struct PlaneWindow
    {
        /// <summary>Через сколько секунд взлетать.</summary>
        public double Wait;

        /// <summary>Плоскость проходит над стартом: широта старта не больше наклонения цели.</summary>
        public bool Reachable;

        /// <summary>Угол от старта до плоскости в момент взлёта, °: у достижимой - 0, иначе - сколько останется.</summary>
        public double Miss;

        /// <summary>Курс по плоскости в момент взлёта, ° от севера по часовой, - в инерциальных осях, без поправки на вращение.</summary>
        public double Azimuth;
    }

    /// <summary>
    /// Взлёт в плоскость цели (2026-10-31, просьба автора: взлёт «в плоскость
    /// цели» с Минмуса вывел на 36,6° к плоскости станции). Старт
    /// вращается с телом и, если его широта не больше наклонения цели, дважды
    /// за сутки тела проходит через плоскость её орбиты: на одном проходе
    /// плоскость идёт над стартом к северу, на другом - к югу. Тогда и
    /// взлетать - курсом по плоскости. Широта больше наклонения - плоскость над
    /// стартом не проходит; ближе всего она, когда над стартом её самая
    /// северная (южная) точка: взлёт строго на восток даёт ту же долготу узла,
    /// а разница наклонений - широта минус наклонение.
    /// <para>
    /// Всё - в осях старта сейчас (<c>up</c>, <c>north</c>, <c>east</c>) и с
    /// нормалью <c>r × v</c> цели в тех же осях. Направление плоскости над
    /// точкой - <c>n × up</c>: по тождеству (r × v) × r ∥ v оно смотрит туда,
    /// куда движется цель, в правой системе осей и в левой, как у Unity, -
    /// знак наклонения отсюда не нужен.
    /// </para>
    /// </summary>
    public static class PlaneLaunch
    {
        /// <summary>
        /// Проход прошёл не больше стольких секунд назад - ещё он: взлетать
        /// сразу, а не ждать следующего через полсуток.
        /// </summary>
        public const double Late = 2.0;

        /// <summary>
        /// Ближайшее окно: старт на широте <paramref name="latitude"/>°
        /// поворачивается с телом на восток со скоростью <paramref name="rate"/>
        /// рад/с; <paramref name="normal"/> - нормаль плоскости цели.
        /// </summary>
        public static PlaneWindow Next(Vec3 up, Vec3 north, Vec3 east, double latitude, Vec3 normal, double rate)
        {
            const double deg = Math.PI / 180.0;
            double sinPhi = Math.Sin(latitude * deg);
            double cosPhi = Math.Cos(latitude * deg);
            Vec3 n = normal / normal.Length;
            // Ось тела к северному полюсу и направление от оси к старту.
            Vec3 axis = up * sinPhi + north * cosPhi;
            Vec3 outward = up * cosPhi - north * sinPhi;
            if (rate < 0.0)
            {
                // Тело вращается на запад: тот же счёт, восток наоборот.
                east = east * -1.0;
                rate = -rate;
            }

            // Синус угла от старта до плоскости через поворот θ:
            // A + B·cos θ + C·sin θ = A + R·cos(θ − δ).
            double a = sinPhi * Vec3.Dot(n, axis);
            double b = cosPhi * Vec3.Dot(n, outward);
            double c = cosPhi * Vec3.Dot(n, east);
            double r = Math.Sqrt(b * b + c * c);
            double delta = Math.Atan2(c, b);
            double late = rate * Late;

            var window = new PlaneWindow();
            double theta;
            if (rate <= 0.0 || r < 1e-12)
            {
                // Тело не вращается или плоскость - экватор: лучше уже не станет.
                theta = 0.0;
                window.Reachable = Math.Abs(a) < 1e-9;
            }
            else if (Math.Abs(a) <= r)
            {
                double half = Math.Acos(Math.Max(-1.0, Math.Min(1.0, -a / r)));
                theta = Math.Min(Ahead(delta + half, late), Ahead(delta - half, late));
                window.Reachable = true;
            }
            else
            {
                // Ближе всего: cos(θ − δ) = −знак A.
                theta = Ahead(a > 0.0 ? delta + Math.PI : delta, late);
                window.Reachable = false;
            }

            window.Wait = rate > 0.0 ? Math.Max(0.0, theta / rate) : 0.0;
            double sinMiss = a + b * Math.Cos(theta) + c * Math.Sin(theta);
            window.Miss = window.Reachable ? 0.0 : Math.Asin(Math.Min(1.0, Math.Abs(sinMiss))) / deg;

            // Оси старта в момент взлёта.
            Vec3 around = outward * Math.Cos(theta) + east * Math.Sin(theta);
            Vec3 upThen = axis * sinPhi + around * cosPhi;
            Vec3 northThen = axis * cosPhi - around * sinPhi;
            Vec3 eastThen = outward * -Math.Sin(theta) + east * Math.Cos(theta);
            window.Azimuth = Azimuth(upThen, northThen, eastThen, n);
            return window;
        }

        /// <summary>
        /// Курс плоскости над точкой, ° от севера по часовой: туда движется
        /// цель (а над точкой вне плоскости - параллельно ей).
        /// </summary>
        public static double Azimuth(Vec3 up, Vec3 north, Vec3 east, Vec3 normal)
        {
            Vec3 along = Vec3.Cross(normal, up);
            double azimuth = Math.Atan2(Vec3.Dot(along, east), Vec3.Dot(along, north)) * 180.0 / Math.PI;
            return azimuth < 0.0 ? azimuth + 360.0 : azimuth;
        }

        /// <summary>Угол поворота от «чуть позади» (<paramref name="late"/>) до полного оборота вперёд.</summary>
        private static double Ahead(double theta, double late)
        {
            const double turn = 2.0 * Math.PI;
            theta %= turn;
            if (theta < -late)
            {
                theta += turn;
            }
            else if (theta >= turn - late)
            {
                theta -= turn;
            }
            return theta;
        }
    }
}
