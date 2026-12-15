using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Наклон одиночного несущего винта гироскопами (2026-12-11). У `Bell` ротор с четырьмя лопастями несёт момент
    /// вращения около 170 кН·м·с: по разгону на земле (привод давал 12,7 кН·м при ускорении винта 2,8 рад/с², значит
    /// момент инерции винта около 4,6 т·м², на 360 об/мин это 173). Гироскоп с 15 кН·м тогда не поворачивает аппарат
    /// туда, куда приложен, а прецессирует в перпендикулярную сторону со скоростью момент/H, около 5°/с. Это и видно в
    /// журнале: наклон ходил с постоянной скоростью 2-5°/с и периодом 17-20 с, а общий регулятор по каждой оси
    /// раскачивал его. У соосного моменты винтов гасят друг друга, поэтому там обычный регулятор годится.
    /// <para>
    /// Закон: нужная скорость поворота ω = K·ошибка (не выше предельной по моменту), момент τ = ω × H - так
    /// прецессия идёт, куда надо - и добавка гашения нутации (ω - ω нужная), с запасом по моменту.
    /// </para>
    /// </summary>
    public static class RotorSteer
    {
        /// <summary>Скорость возврата на ошибку наклона, 1/с, и гашение нутации, 1/с.</summary>
        public const double Gain = 1.0, Damping = 3.0;

        /// <summary>Доля момента, которую отдаём на ход: остальное - запас на гашение.</summary>
        public const double Share = 0.7;

        /// <summary>
        /// Момент гироскопов, кН·м, в мировых осях. <paramref name="error"/> - поворот оси винта к нужной, рад;
        /// <paramref name="omega"/> - угловая скорость аппарата; <paramref name="momentum"/> - момент вращения ротора;
        /// <paramref name="up"/> - вертикаль (по ней момент не даём: курс держит хвостовой); <paramref name="inertia"/> -
        /// инерция поперёк оси, т·м²; <paramref name="limit"/> - наибольший момент по оси.
        /// </summary>
        public static Vec3 Torque(Vec3 error, Vec3 omega, Vec3 momentum, Vec3 up, double inertia, double limit)
        {
            double h = momentum.Length;
            if (h < 1e-6 || limit <= 0.0)
            {
                return new Vec3();
            }
            Vec3 want = Flat(error, up) * Gain;
            double fastest = Share * limit / h;
            if (want.Length > fastest)
            {
                want = want * (fastest / want.Length);
            }
            Vec3 torque = Vec3.Cross(want, momentum) + (want - Flat(omega, up)) * (inertia * Damping);
            torque = Flat(torque, up);
            return torque.Length > limit ? torque * (limit / torque.Length) : torque;
        }

        /// <summary>Скорость наклона, до которой доходит нужная скорость поворота, рад/с: предел хода.</summary>
        public static double TiltRate(double momentum, double limit)
        {
            return momentum > 1e-6 ? Share * limit / momentum : double.PositiveInfinity;
        }

        private static Vec3 Flat(Vec3 v, Vec3 up)
        {
            return v - up * Vec3.Dot(v, up);
        }
    }
}
