using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Регулятор ориентации автопилота взлёта (2026-11-02) - вместо SAS игры,
    /// по схеме и числам регулятора другого автопилота (сверено,
    /// ПИ-контур с предсказанием). Повод - «Mission-To-Urlum» автора, 3020 т на 16
    /// Clydesdale: с SAS на 67-й секунде 11 км и траектория 10° над горизонтом при
    /// профиле 45°, с другим автопилотом - орбита с первого раза, хотя профиль и предел угла
    /// атаки почти те же. На модели с настоящими законами обоих регуляторов
    /// Другой автопилот выдерживает в 1,5 раза большее опрокидывание; его числа при SAS
    /// этого не дают, его регулятор при наших числах - даёт.
    /// <para>
    /// У SAS усиление по ошибке постоянно, и при такой ракете (подвес даёт 1,7°/с²)
    /// опрокидывание отводит ось от цели; тормозит он в последний момент. Здесь на
    /// каждую ось два контура. Угол → нужная скорость вращения: вдали - по корню
    /// из 2εφ, с запасом <see cref="Soften"/>, чтобы успеть затормозить, вблизи - ПИ,
    /// он добирает постоянную ошибку. Скорость → доля момента: разность скоростей
    /// с усилением <see cref="RateGain"/>, в долях наибольшего ускорения ε -
    /// момент/инерция, так что подстраиваться под аппарат нечему.
    /// </para>
    /// <para>
    /// Оси и знаки - как у <c>Vessel.angularVelocity</c> и <c>Quaternion.AngleAxis</c>:
    /// x - вправо, y - нос, z - «низ» (<c>ReferenceTransform.forward</c>); поворот на +φ
    /// вокруг y ведёт z к x. Управление игры даёт момент против оси, поэтому вход
    /// <c>FlightCtrlState</c> - доля со знаком минус: pitch = −x, roll = −y, yaw = −z
    /// (<c>_actuation = −targetTorque/controlTorque</c> у другого автопилота).
    /// </para>
    /// </summary>
    public sealed class AttitudeRegulator
    {
        /// <summary>Запас торможения: нужная скорость - эта доля предельной по корню, тормозить есть чем.</summary>
        public const double Soften = 0.5;

        /// <summary>Усиление по углу вблизи цели, 1/с.</summary>
        public const double AngleGain = 2.03;

        /// <summary>Постоянная времени интеграла вблизи цели, с: с этим усилением - без перелёта.</summary>
        public const double IntegralTime = 1.97;

        /// <summary>Усиление по скорости вращения, 1/с.</summary>
        public const double RateGain = 7.98;

        /// <summary>Скорость вращения - такая, чтобы остановиться за это время, с.</summary>
        public const double StoppingTime = 2.0;

        /// <summary>...но не меньше, чем на полуоборот за это время, с: при слабом моменте всё равно поворачивать.</summary>
        public const double FlipTime = 120.0;

        /// <summary>Нос дальше этого от цели, рад, - крен только гасится: сначала нос, 5°.</summary>
        public const double RollRange = 5.0 * Math.PI / 180.0;

        /// <summary>Доля нового момента за шаг: момент рулей скачет вместе с напором.</summary>
        public const double TorqueSmoothing = 0.1;

        private readonly double[] _integral = new double[3];
        private Vec3 _torque;
        private bool _hasTorque;

        /// <summary>Забыть интегралы и момент: новый аппарат или новый взлёт.</summary>
        public void Reset()
        {
            ResetTilt();
            ResetRoll();
            _hasTorque = false;
            _torque = new Vec3();
        }

        /// <summary>Забыть интегралы носа: тангажом и рысканием правит пилот.</summary>
        public void ResetTilt()
        {
            _integral[0] = 0.0;
            _integral[2] = 0.0;
        }

        /// <summary>Забыть интеграл крена: креном правит пилот.</summary>
        public void ResetRoll()
        {
            _integral[1] = 0.0;
        }

        /// <summary>
        /// Поворот к нужной ориентации, рад, в осях аппарата. Нос - кратчайшим путём;
        /// крен - после этого пути (<see cref="Docking.RollError"/>): у большого
        /// разворота ложного крена нет. Оси аппарата <paramref name="right"/>,
        /// <paramref name="up"/>, <paramref name="forward"/> и нужные нос и низ - в
        /// одной системе, единичные.
        /// </summary>
        public static Vec3 Error(Vec3 right, Vec3 up, Vec3 forward, Vec3 wantUp, Vec3 wantForward)
        {
            double x = Vec3.Dot(wantUp, right);
            double z = Vec3.Dot(wantUp, forward);
            double side = Math.Sqrt(x * x + z * z);
            double angle = Math.Atan2(side, Vec3.Dot(wantUp, up));
            double roll = Docking.RollError(up, forward, wantUp, wantForward) * Math.PI / 180.0;
            return side > 1e-12
                ? new Vec3(angle * z / side, -roll, -angle * x / side)
                : new Vec3(0.0, -roll, 0.0);
        }

        /// <summary>
        /// За сколько секунд регулятор повернёт аппарат на <paramref name="angle"/> рад при
        /// наибольшем ускорении вращения <paramref name="accel"/>, рад/с² (2026-11-03, для запаса
        /// посадки, <see cref="Descent.TurnReserve"/>): разгон до кривой или предела скорости, ход
        /// на пределе, торможение по кривой из <see cref="TargetRate"/>, ω² = 2ε·Soften²·φ. Нет
        /// момента - бесконечность.
        /// </summary>
        public static double TurnTime(double angle, double accel)
        {
            if (angle <= 0.0)
            {
                return 0.0;
            }
            if (accel <= 0.0)
            {
                return double.PositiveInfinity;
            }
            double limit = Math.Max(accel * StoppingTime, Math.PI / FlipTime);
            double curve = 2.0 * accel * Soften * Soften;
            double onCurve = limit * limit / curve;
            double rise = 0.5 * limit * limit / accel;
            if (angle >= rise + onCurve)
            {
                return limit / accel + (angle - rise - onCurve) / limit + 2.0 * Math.Sqrt(onCurve / curve);
            }
            // До предела не дойдёт: разгон прямо до кривой, 0,5·ω²/ε + ω²/curve = φ.
            double square = angle / (0.5 / accel + 1.0 / curve);
            return Math.Sqrt(square) / accel + 2.0 * Math.Sqrt(square) / curve;
        }

        /// <summary>
        /// Шаг: доля наибольшего момента по каждой оси, −1…1, - ускорение вращения
        /// равно ей, умноженной на ε. <paramref name="error"/> - из <see cref="Error"/>,
        /// <paramref name="rate"/> - скорость вращения, рад/с,
        /// <paramref name="torque"/> - наибольший момент, кН·м,
        /// <paramref name="inertia"/> - момент инерции, т·м². Нет момента - ноль.
        /// </summary>
        public Vec3 Step(Vec3 error, Vec3 rate, Vec3 torque, Vec3 inertia, double dt)
        {
            _torque = _hasTorque
                ? new Vec3(Smooth(_torque.X, torque.X), Smooth(_torque.Y, torque.Y), Smooth(_torque.Z, torque.Z))
                : torque;
            _hasTorque = true;

            bool turning = Math.Sqrt(error.X * error.X + error.Z * error.Z) > RollRange;
            return new Vec3(
                Axis(0, error.X, rate.X, _torque.X, inertia.X, dt, false),
                Axis(1, error.Y, rate.Y, _torque.Y, inertia.Y, dt, turning),
                Axis(2, error.Z, rate.Z, _torque.Z, inertia.Z, dt, false));
        }

        private static double Smooth(double was, double now)
        {
            return now == 0.0 ? 0.0 : was + TorqueSmoothing * (now - was);
        }

        private double Axis(int axis, double error, double rate, double torque, double inertia, double dt, bool hold)
        {
            if (torque <= 0.0 || inertia <= 0.0)
            {
                _integral[axis] = 0.0;
                return 0.0;
            }
            double accel = torque / inertia;
            double target = hold ? Hold(axis) : TargetRate(axis, error, accel, dt);
            return Clamp(RateGain * (target - rate) / accel, 1.0);
        }

        private double Hold(int axis)
        {
            _integral[axis] = 0.0;
            return 0.0;
        }

        /// <summary>Нужная скорость вращения: корень вдали, ПИ вблизи; стык - на удвоенном угле <c>knee</c>, там они равны.</summary>
        private double TargetRate(int axis, double error, double accel, double dt)
        {
            double limit = Math.Max(accel * StoppingTime, Math.PI / FlipTime);
            double knee = Soften * Soften * accel / (2.0 * AngleGain * AngleGain);
            double size = Math.Abs(error);
            if (size > 2.0 * knee)
            {
                _integral[axis] = 0.0;
                return Clamp(Soften * Math.Sqrt(2.0 * accel * (size - knee)) * Math.Sign(error), limit);
            }
            _integral[axis] = Clamp(_integral[axis] + AngleGain * error / IntegralTime * dt, limit);
            return Clamp(AngleGain * error + _integral[axis], limit);
        }

        private static double Clamp(double value, double limit)
        {
            return Math.Max(-limit, Math.Min(limit, value));
        }
    }
}
