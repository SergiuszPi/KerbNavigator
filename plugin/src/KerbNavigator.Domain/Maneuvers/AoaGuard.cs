using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Предел угла атаки по запасу момента (2026-11-03). Повод - «Хватальщик-Керб-Орбита-v1»
    /// автора: вторая ступень переворачивалась сразу при включении двигателя. Постоянные 5°
    /// (<see cref="AscentProfile.AngleOfAttackLimit"/>) не знают, чем ракете рулить: у этой
    /// ступени подвеса нет, маховики дают 16 кН·м, а при напоре 20 кПа воздух на 5° забирает
    /// столько же. Пока ускорители с плавниками держат ракету в потоке, маховики упираются в
    /// них на 100 %; сброс - и нос идёт к 5°, откуда его уже не вернуть. Двигатель ни при чём:
    /// на модели кувырок тот же и при ТВР 0,5, и вовсе без включения.
    /// <para>
    /// Правило: воздух уводит нос дальше от скорости и забирает больше <see cref="Share"/>
    /// момента управления - угол не растёт, предел сжимается; иначе предел растёт к
    /// <see cref="AscentProfile.MaxAngleOfAttack"/>. Устойчивую ракету воздух возвращает сам, и
    /// предел у неё прежний. При сбросе деталей предел начинается с нынешнего угла
    /// (<see cref="Dropped"/>), иначе нос успевает набрать скорость вращения к 5°, пока
    /// момент воздуха ещё мал: с постоянными 5° и этой долей ступень всё равно кувыркалась.
    /// </para>
    /// <para>
    /// Числа - по модели этой ракеты (кубы сопротивления игры, регулятор плагина): кувырка нет и
    /// при моменте воздуха втрое больше расчётного. Где управления хватает (подвес, сильные
    /// маховики), предел стоит 0–7 м/с. Самой ракете - 30–40 м/с против неё же с подвесом: путь
    /// остаётся круче. Доля 0,3–0,7 меняет цену на ±15 м/с, скорость открытия 0,5–2 °/с - на 1–2 м/с.
    /// </para>
    /// </summary>
    public sealed class AoaGuard
    {
        /// <summary>Такую долю момента управления можно отдать воздуху, остальное - на доворот и торможение.</summary>
        public const double Share = 0.5;

        /// <summary>Предел растёт так быстро, °/с.</summary>
        public const double OpenRate = 1.0;

        /// <summary>Предел сжимается так быстро, °/с: быстрее, чем растёт, - момент воздуха растёт с углом быстрее линейного.</summary>
        public const double CloseRate = 2.0;

        public AoaGuard()
        {
            Reset();
        }

        /// <summary>Предел сейчас, градусы.</summary>
        public double Allowed { get; private set; }

        /// <summary>Момент воздуха, уводящий нос от скорости, кН·м; меньше нуля - возвращает.</summary>
        public double Away { get; private set; }

        /// <summary>Момент управления вокруг той же оси, кН·м.</summary>
        public double Control { get; private set; }

        /// <summary>На последнем шаге предел сжимался.</summary>
        public bool Closing { get; private set; }

        /// <summary>Заново: новый взлёт или напор упал и воздух больше не опасен.</summary>
        public void Reset()
        {
            Allowed = AscentProfile.MaxAngleOfAttack;
            Away = 0.0;
            Control = 0.0;
            Closing = false;
        }

        /// <summary>Детали отвалились: предел - не больше нынешнего угла <paramref name="angle"/>, градусы.</summary>
        public void Dropped(double angle)
        {
            Allowed = Math.Min(Allowed, angle);
        }

        /// <summary>
        /// Шаг физики: предел угла атаки, градусы. Оси аппарата <paramref name="right"/>,
        /// <paramref name="nose"/>, <paramref name="forward"/> и скорость относительно воздуха
        /// <paramref name="velocity"/> - в одной системе, как и <paramref name="air"/>, момент
        /// воздуха относительно центра масс, кН·м. <paramref name="torque"/> - наибольший момент
        /// управления по осям аппарата (x - вправо, z - «низ»), кН·м.
        /// </summary>
        public double Step(Vec3 right, Vec3 nose, Vec3 forward, Vec3 velocity, Vec3 air, Vec3 torque, double dt)
        {
            // Поворот вокруг velocity × nose уводит нос от скорости - в правых осях и в левых, как у
            // Unity: момент r × F считается той же формулой.
            Vec3 axis = Vec3.Cross(velocity, nose);
            double length = axis.Length;
            if (length > 1e-9)
            {
                axis = axis / length;
                Away = Vec3.Dot(air, axis);
                // Оси управляются порознь, поэтому вокруг косой оси момент больше: сумма проекций.
                Control = Math.Abs(Vec3.Dot(axis, right)) * torque.X + Math.Abs(Vec3.Dot(axis, forward)) * torque.Z;
            }
            else
            {
                Away = 0.0;
                Control = 0.0;
            }

            Closing = Away > Share * Control;
            Allowed = Closing
                ? Math.Max(0.0, Math.Min(Allowed, OrbitShape.Angle(nose, velocity)) - CloseRate * dt)
                : Math.Min(AscentProfile.MaxAngleOfAttack, Allowed + OpenRate * dt);
            return Allowed;
        }
    }
}
