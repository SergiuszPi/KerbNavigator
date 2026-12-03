using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Взлёт на орбиту - автопилот «Взлёт» вкладки Kerb Maneuvers
    /// (2026-10-30), по классическому профилю: вертикально до начала
    /// разворота, затем тангаж по степенной кривой к горизонту к концу
    /// разворота; курс - на заданное наклонение с поправкой на вращение тела;
    /// у целевого апоцентра тяга убывает до нуля. Здесь только числа и
    /// векторы - без типов игры, под проверками.
    /// </summary>
    public static class AscentProfile
    {
        /// <summary>
        /// Форма разворота - показатель степени кривой тангажа, 50,8 %: так у автора
        /// в другом автопилоте для последних ракет, с ней «Mission-To-Urlum» вышел на орбиту
        /// (2026-11-02). Было 40 %: 72° уже через километр разворота, у другого автопилота - 79°.
        /// </summary>
        public const double Shape = 0.508;

        /// <summary>Кербин, скорость начала разворота, м/с: опора формулы (<see cref="DefaultTurnSpeed"/>).</summary>
        public const double KerbinTurnSpeed = 130.0;

        /// <summary>Кербин, высота начала разворота, м: опора формулы (<see cref="DefaultTurnStart"/>).</summary>
        public const double KerbinTurnStart = 2000.0;

        /// <summary>Тяготение у поверхности Кербина, м/с².</summary>
        public const double KerbinGravity = 9.81;

        /// <summary>Одна атмосфера, кПа: давление у поверхности Кербина.</summary>
        public const double OneAtmosphere = 101.325;

        /// <summary>Скорость начала разворота не меньше этой доли орбитальной у поверхности.</summary>
        public const double OrbitalShare = 0.03;

        /// <summary>Высота начала разворота не меньше этой, м: от рельефа, а он от размера тела почти не зависит.</summary>
        public const double MinTurnStart = 200.0;

        /// <summary>Угол атаки не больше стольких градусов, когда скоростной напор набран.</summary>
        public const double MaxAngleOfAttack = 5.0;

        /// <summary>Ниже этого скоростного напора, кПа, предел угла атаки растёт обратно напору.</summary>
        public const double AoaFadeout = 2.5;

        /// <summary>За такую долю до целевого апоцентра тяга начинает убывать.</summary>
        public const double ApoapsisTail = 0.03;

        /// <summary>Меньше этой доли тяга у апоцентра не опускается, иначе хвост тянется бесконечно.</summary>
        public const double MinThrottle = 0.05;

        /// <summary>
        /// Вертикальный подъём ещё идёт: над стартом поднялись на
        /// <paramref name="climb"/> м, меньше <paramref name="turnStart"/>, и скорость
        /// <paramref name="speed"/> меньше <paramref name="turnSpeed"/> - разворот с того, что
        /// раньше. С 2026-11-02 и без атмосферы: строка полей одна на все тела. Слабая
        /// ракета кончает подъём по высоте, сильная - по скорости. Со 2 ноября скорость -
        /// поле: были постоянные 115,86, как у других автопилотов, и автор, поставив 2 км, всё равно
        /// получал разворот на 1,2 км.
        /// </summary>
        public static bool StillVertical(double climb, double turnStart, double speed, double turnSpeed)
        {
            return climb < turnStart && speed < turnSpeed;
        }

        /// <summary>
        /// Тангаж - угол оси над горизонтом, градусы - на высоте
        /// <paramref name="altitude"/>: до <paramref name="start"/> - 90,
        /// после <paramref name="end"/> - 0, между ними -
        /// 90·(1 − ((h − h₀)/(h₁ − h₀))^<paramref name="shape"/>).
        /// </summary>
        public static double Pitch(double altitude, double start, double end, double shape)
        {
            if (altitude <= start)
            {
                return 90.0;
            }
            if (altitude >= end || end <= start)
            {
                return 0.0;
            }
            double part = (altitude - start) / (end - start);
            return 90.0 * (1.0 - Math.Pow(part, shape));
        }

        /// <summary>
        /// Курс от севера по часовой, градусы, для выхода на наклонение
        /// <paramref name="inclination"/> с широты <paramref name="latitude"/>:
        /// в инерциальных осях sin A = cos i / cos φ, затем из орбитальной
        /// скорости вычитается скорость вращения поверхности на восток.
        /// Наклонение меньше широты
        /// недостижимо - тогда ближайшее, строго на восток. Обратные орбиты
        /// (больше 90°) идут на запад.
        /// </summary>
        /// <param name="orbitSpeed">Круговая скорость на целевой высоте, м/с.</param>
        /// <param name="surfaceSpeed">Скорость вращения поверхности на этой широте, м/с.</param>
        public static double Heading(double inclination, double latitude, double orbitSpeed, double surfaceSpeed)
        {
            const double deg = Math.PI / 180.0;
            double cosLat = Math.Cos(latitude * deg);
            double sinInertial = cosLat > 1e-9 ? Math.Cos(inclination * deg) / cosLat : 0.0;
            double inertial = Math.Asin(Math.Max(-1.0, Math.Min(1.0, sinInertial)));
            return HeadingFromAzimuth(inertial / deg, orbitSpeed, surfaceSpeed);
        }

        /// <summary>
        /// Курс от севера по часовой, градусы, чтобы скорость на орбите шла
        /// инерциальным курсом <paramref name="azimuth"/>°: из орбитальной
        /// скорости вычитается скорость вращения поверхности на восток.
        /// Вынесено из <see cref="Heading"/> 2026-10-31 для взлёта в плоскость
        /// цели: там инерциальный курс - из самой плоскости
        /// (<see cref="PlaneLaunch.Azimuth"/>), к северу или к югу.
        /// </summary>
        public static double HeadingFromAzimuth(double azimuth, double orbitSpeed, double surfaceSpeed)
        {
            const double deg = Math.PI / 180.0;
            double east = orbitSpeed * Math.Sin(azimuth * deg) - surfaceSpeed;
            double north = orbitSpeed * Math.Cos(azimuth * deg);
            double heading = Math.Atan2(east, north) / deg;
            return heading < 0.0 ? heading + 360.0 : heading;
        }

        /// <summary>
        /// Конец разворота по умолчанию, м: в атмосфере - 0,85 её высоты; без
        /// атмосферы - половина целевой высоты: там
        /// сопротивления нет, и ложиться на горизонт выгодно рано.
        /// </summary>
        public static double DefaultTurnEnd(bool atmosphere, double atmosphereDepth, double target)
        {
            return atmosphere && atmosphereDepth > 0.0 ? 0.85 * atmosphereDepth : 0.5 * target;
        }

        /// <summary>
        /// Скорость начала разворота по умолчанию, м/с (2026-11-02, просьба автора: своя
        /// на каждое тело): v₀ = max(130·p^¾, 3 %·√(g·R)). p - давление у поверхности в
        /// атмосферах, ноль без атмосферы; g и R - тяготение и радиус тела.
        /// <list type="bullet">
        /// <item>Опора - Кербин, 130 м/с: на модели при тяговооружённости 1,3–1,6 почти
        /// лучшая цена, 150 дороже на 30–50 м/с, а «Mission-To-Urlum» без дросселя уводит
        /// апоцентр к 118 км вместо 106.</item>
        /// <item>Чем гуще воздух, тем дороже лечь в нём рано. Показатель ¾ подобран по
        /// модели. Предел снизу на Еве - звуковой барьер: ракета стоит на 300 м/с до
        /// 20 км, и разворот раньше 400 м/с кладёт путь в плотном воздухе, она падает.
        /// 435 его проходят.</item>
        /// <item>Без воздуха вертикальный подъём - только потеря на тяготение, поэтому
        /// доля орбитальной скорости: 3 %, Муна 17 м/с, Гилли 0,8. Единые 130 м/с там
        /// бессмысленны: у Гилли вторая космическая 36 м/с.</item>
        /// </list>
        /// </summary>
        /// <param name="pressure">Давление у поверхности, кПа; без атмосферы - ноль.</param>
        /// <param name="gravity">Тяготение у поверхности, м/с².</param>
        /// <param name="radius">Радиус тела, м.</param>
        public static double DefaultTurnSpeed(double pressure, double gravity, double radius)
        {
            double air = KerbinTurnSpeed * Math.Pow(pressure / OneAtmosphere, 0.75);
            return Math.Max(air, OrbitalShare * Math.Sqrt(gravity * radius));
        }

        /// <summary>
        /// Высота начала разворота по умолчанию, м над стартом (2026-11-02):
        /// h₀ = max(200 м, 2 км·p²·(9,81/g)). Она срабатывает у слабой ракеты, которая не
        /// набирает скорость: это высота, где скорость v = 130·p^¾ наберёт ТВ 1,43 без
        /// сопротивления, v²/(2·0,43·g), с поправкой √p на густой воздух; у Кербина 2 км, и
        /// там же лучший разворот при ТВ ниже 1,3. Без атмосферы и в разреженной подъём не
        /// окупается, и остаётся 200 м от рельефа: Дюна, Муна, Тайло.
        /// </summary>
        /// <param name="pressure">Давление у поверхности, кПа; без атмосферы - ноль.</param>
        /// <param name="gravity">Тяготение у поверхности, м/с².</param>
        public static double DefaultTurnStart(double pressure, double gravity)
        {
            double atmospheres = pressure / OneAtmosphere;
            return Math.Max(MinTurnStart, KerbinTurnStart * atmospheres * atmospheres * KerbinGravity / gravity);
        }

        /// <summary>
        /// Доля тяги у целевого апоцентра: полная, пока до него больше 3 %
        /// цели, дальше - пропорционально остатку, но не меньше 5 %; дотянули -
        /// ноль.
        /// </summary>
        public static double ApoapsisThrottle(double apoapsis, double target)
        {
            if (apoapsis >= target)
            {
                return 0.0;
            }
            double window = ApoapsisTail * target;
            if (window <= 0.0 || target - apoapsis >= window)
            {
                return 1.0;
            }
            return Math.Max(MinThrottle, (target - apoapsis) / window);
        }

        /// <summary>
        /// Предел угла атаки при скоростном напоре <paramref name="dynamicPressure"/>,
        /// кПа: <see cref="MaxAngleOfAttack"/> при <see cref="AoaFadeout"/> и выше, ниже -
        /// обратно напору, не больше 180°, как у других автопилотов:
        /// сила на оси при пределе не растёт, пока напор падает. До 2026-11-02 предел рос
        /// линейно до 180° при нуле - при 1 кПа 110° вместо 12,5°: ракету можно
        /// было положить поперёк потока на 30–40 км, где воздух ещё держит.
        /// </summary>
        public static double AngleOfAttackLimit(double dynamicPressure)
        {
            if (dynamicPressure >= AoaFadeout)
            {
                return MaxAngleOfAttack;
            }
            return dynamicPressure > 0.0 ? Math.Min(180.0, MaxAngleOfAttack * AoaFadeout / dynamicPressure) : 180.0;
        }

        /// <summary>
        /// Ось <paramref name="nose"/>, отведённая к скорости
        /// <paramref name="velocity"/> так, чтобы угол между ними был не больше
        /// <paramref name="limit"/> градусов: поворот в их общей плоскости.
        /// Скорости нет - ось как есть.
        /// </summary>
        public static Vec3 LimitAngle(Vec3 nose, Vec3 velocity, double limit)
        {
            double speed = velocity.Length;
            if (speed <= 1e-6 || limit >= 180.0)
            {
                return nose / nose.Length;
            }
            Vec3 v = velocity / speed;
            Vec3 n = nose / nose.Length;
            double angle = Math.Acos(Math.Max(-1.0, Math.Min(1.0, Vec3.Dot(n, v))));
            double max = limit * Math.PI / 180.0;
            if (angle <= max)
            {
                return n;
            }
            // Перпендикуляр к скорости в плоскости «ось - скорость».
            Vec3 side = n - v * Vec3.Dot(n, v);
            double sideLength = side.Length;
            if (sideLength <= 1e-9)
            {
                // Ось против скорости: плоскость не определена - держим скорость.
                return v;
            }
            side = side / sideLength;
            return v * Math.Cos(max) + side * Math.Sin(max);
        }

        /// <summary>
        /// Ось и «низ» аппарата для тангажа <paramref name="pitch"/> и курса
        /// <paramref name="heading"/> в местных осях: вверх, север, восток.
        /// Ось - cos p·h + sin p·вверх, где h - горизонталь по курсу; низ
        /// поворачивается вместе с осью вокруг s = h × вверх, а угол
        /// <paramref name="roll"/> отсчитывается от h к s, как у ракеты на
        /// старте, - крен при развороте не меняется.
        /// </summary>
        public static void Attitude(Vec3 up, Vec3 north, Vec3 east, double pitch, double heading, double roll,
            out Vec3 nose, out Vec3 belly)
        {
            const double deg = Math.PI / 180.0;
            Vec3 h = north * Math.Cos(heading * deg) + east * Math.Sin(heading * deg);
            Vec3 s = Vec3.Cross(h, up);
            double p = pitch * deg;
            nose = h * Math.Cos(p) + up * Math.Sin(p);
            Vec3 tilted = h * Math.Sin(p) - up * Math.Cos(p);
            belly = tilted * Math.Cos(roll * deg) + s * Math.Sin(roll * deg);
        }

        /// <summary>
        /// Крен для <see cref="Attitude"/> по нынешним оси и низу аппарата: угол
        /// низа от h к s в плоскости, перпендикулярной оси, при нынешнем тангаже.
        /// Так при включении автопилот не крутит аппарат вокруг оси.
        /// </summary>
        public static double Roll(Vec3 up, Vec3 north, Vec3 east, double heading, Vec3 nose, Vec3 belly)
        {
            const double deg = Math.PI / 180.0;
            Vec3 h = north * Math.Cos(heading * deg) + east * Math.Sin(heading * deg);
            Vec3 s = Vec3.Cross(h, up);
            double sinP = Vec3.Dot(nose / nose.Length, up);
            double p = Math.Asin(Math.Max(-1.0, Math.Min(1.0, sinP)));
            Vec3 tilted = h * Math.Sin(p) - up * Math.Cos(p);
            return Math.Atan2(Vec3.Dot(belly, s), Vec3.Dot(belly, tilted)) / deg;
        }
    }
}
