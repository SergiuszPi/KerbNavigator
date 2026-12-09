using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Окно взлёта в плоскость цели: когда старт под ней и куда тогда лететь.</summary>
    public struct PlaneWindow
    {
        /// <summary>Через сколько секунд взлетать.</summary>
        public double Wait;

        /// <summary>Взлёт в плоскость: она проходит над стартом или в момент взлёта ближе <see cref="PlaneLaunch.Close"/>.</summary>
        public bool Reachable;

        /// <summary>Угол от старта до плоскости в момент взлёта, °: у прохода - 0, иначе - сколько останется.</summary>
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
        /// Ждать ради стольких градусов и меньше незачем, °: взлёт сразу (2026-12-08). С экватора Дюны (широта 0,026°) в
        /// плоскость Дюнолета (наклонение около 0°) окно звало ждать 1 д 5 ч, чтобы вместо 0,0° осталось 0,0°: строка
        /// «широта 0,0° больше её наклонения 0,0°». 0,1° - 4 м/с поворота плоскости на низкой орбите Кербина, 2 м/с у Дюны;
        /// остаток выравнивает «Сближение».
        /// </summary>
        public const double Close = 0.1;

        /// <summary>
        /// Ближайшее окно: старт на широте <paramref name="latitude"/>°
        /// поворачивается с телом на восток со скоростью <paramref name="rate"/>
        /// рад/с; <paramref name="normal"/> - нормаль плоскости цели.
        /// </summary>
        public static PlaneWindow Next(Vec3 up, Vec3 north, Vec3 east, double latitude, Vec3 normal, double rate)
        {
            return Next(up, north, east, latitude, normal, rate, double.NaN, 0.0);
        }

        /// <summary>
        /// Аргумент широты точки старта в окне, °: сколько от восходящего узла плоскости до старта по её ходу
        /// (2026-12-09). Идущий на север проход - восходящая ветвь, <c>u = asin(sin φ / sin i)</c>; на юг - <c>180° - u</c>.
        /// Курс <paramref name="azimuth"/> - ° от севера: север в нём - косинус больше нуля. Широта выше наклонения
        /// (плоскость не проходит над стартом) - берётся предел asin.
        /// </summary>
        public static double ArgumentOfLatitude(double latitude, double inclination, double azimuth)
        {
            const double deg = Math.PI / 180.0;
            double sinI = Math.Sin(inclination * deg);
            if (Math.Abs(sinI) < 1e-9)
            {
                return 0.0;
            }
            double u = Math.Asin(Math.Max(-1.0, Math.Min(1.0, Math.Sin(latitude * deg) / sinI))) / deg;
            if (Math.Cos(azimuth * deg) < 0.0)
            {
                u = 180.0 - u;
            }
            return ((u % 360.0) + 360.0) % 360.0;
        }

        /// <summary>
        /// Ближайшее окно; <paramref name="argument"/> - аргумент перицентра орбиты, ° (<c>NaN</c> - не задан), у плоскости
        /// <paramref name="inclination"/>°. Окон в плоскость два в сутки, на север и на юг; с аргументом берётся то, где
        /// старт ближе к нему по аргументу широты (2026-12-09: орбита «Тундра» контракта - наклонение 63,4°, узел 96,6°,
        /// аргумент перицентра 270°: подъём кончается у перицентра, а он над южной точкой орбиты). Дуга подъёма -
        /// десятки градусов, а окна различаются на полукруг, так что ошибка в ней выбор не меняет.
        /// </summary>
        public static PlaneWindow Next(Vec3 up, Vec3 north, Vec3 east, double latitude, Vec3 normal, double rate,
            double argument, double inclination)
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

            bool reachable;
            double theta;
            double other = double.NaN;
            if (rate <= 0.0 || r < 1e-12)
            {
                // Тело не вращается или плоскость - экватор: лучше уже не станет.
                theta = 0.0;
                reachable = Math.Abs(a) < 1e-9;
            }
            else if (Math.Abs(a) <= r)
            {
                double half = Math.Acos(Math.Max(-1.0, Math.Min(1.0, -a / r)));
                double first = Ahead(delta + half, late);
                double second = Ahead(delta - half, late);
                theta = Math.Min(first, second);
                other = Math.Max(first, second);
                reachable = true;
            }
            else
            {
                // Ближе всего: cos(θ − δ) = −знак A.
                theta = Ahead(a > 0.0 ? delta + Math.PI : delta, late);
                reachable = false;
            }

            // Окно через поворот t; сейчас до плоскости почти столько же, сколько будет в окне, - ждать незачем (Close).
            Func<double, bool, PlaneWindow> build = (t, mayShortcut) =>
            {
                if (mayShortcut && t != 0.0 && Off(a + b) - Off(a + b * Math.Cos(t) + c * Math.Sin(t)) <= Close)
                {
                    t = 0.0;
                }
                var w = new PlaneWindow();
                w.Wait = rate > 0.0 ? Math.Max(0.0, t / rate) : 0.0;
                w.Miss = Off(a + b * Math.Cos(t) + c * Math.Sin(t));
                // Останется не больше Close - это взлёт в плоскость: курсом по ней, а не строкой «над стартом не проходит».
                w.Reachable = reachable || w.Miss <= Close;

                // Оси старта в момент взлёта.
                Vec3 around = outward * Math.Cos(t) + east * Math.Sin(t);
                Vec3 upThen = axis * sinPhi + around * cosPhi;
                Vec3 northThen = axis * cosPhi - around * sinPhi;
                Vec3 eastThen = outward * -Math.Sin(t) + east * Math.Cos(t);
                w.Azimuth = Azimuth(upThen, northThen, eastThen, n);
                return w;
            };

            bool choose = !double.IsNaN(argument) && !double.IsNaN(other);
            PlaneWindow window = build(theta, !choose);
            if (choose)
            {
                PlaneWindow second = build(other, false);
                if (Gap(latitude, inclination, second.Azimuth, argument) < Gap(latitude, inclination, window.Azimuth, argument))
                {
                    window = second;
                }
            }
            return window;
        }

        /// <summary>Расстояние по кругу от аргумента широты старта в окне до заданного аргумента, °, 0 - 180.</summary>
        private static double Gap(double latitude, double inclination, double azimuth, double argument)
        {
            double d = Math.Abs(ArgumentOfLatitude(latitude, inclination, azimuth) - argument) % 360.0;
            return d > 180.0 ? 360.0 - d : d;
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

        /// <summary>Угол до плоскости по его синусу, °; меньше миллионной градуса - ноль.</summary>
        private static double Off(double sine)
        {
            double angle = Math.Asin(Math.Min(1.0, Math.Abs(sine))) * 180.0 / Math.PI;
            return angle < 1e-6 ? 0.0 : angle;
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
