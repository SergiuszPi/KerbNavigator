using System.Globalization;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Замер разгона для журнала (2026-12-05): у «Выполнить манёвр» не было строк разгона, и жалоба автора «пока двигатели
    /// работают, корабль всё время поворачивается, и узел срывается» (Мохо, «Рудовоз» с 24 двигателями, остаток вырос с
    /// 37,2 до 47,5 м/с) осталась без причины. Главная гипотеза - момент от тяги: сумма тяг не проходит через центр масс,
    /// и рулей не хватает. Строка при начале разгона пишется всегда, строки раз в секунду - с отладкой.
    /// </summary>
    internal static class BurnProbe
    {
        private const double Rad = 180.0 / System.Math.PI;

        /// <summary>
        /// Момент тяги вокруг центра масс, кН·м, и тяга, кН: по каждому работающему двигателю на полном рычаге.
        /// <paramref name="lever"/> - плечо суммарной тяги, м; <paramref name="tilt"/> - угол суммарной тяги к носу аппарата, °.
        /// </summary>
        public static double EngineTorque(Vessel vessel, out double thrust, out double lever, out double tilt, out int engines,
            out Vector3d direction)
        {
            Vector3d com = vessel.CoMD;
            Vector3d torque = Vector3d.zero;
            Vector3d sum = Vector3d.zero;
            thrust = 0.0;
            engines = 0;
            foreach (ModuleEngines engine in vessel.FindPartModulesImplementing<ModuleEngines>())
            {
                if (!engine.isOperational || engine.independentThrottle || engine.thrustTransforms == null
                    || engine.thrustTransforms.Count == 0)
                {
                    continue;
                }
                engines++;
                double force = engine.maxThrust * engine.thrustPercentage / 100.0 / engine.thrustTransforms.Count;
                foreach (Transform transform in engine.thrustTransforms)
                {
                    // Выхлоп идёт вдоль +forward, тяга - в обратную сторону.
                    Vector3d push = -(Vector3d)transform.forward * force;
                    torque += Vector3d.Cross((Vector3d)transform.position - com, push);
                    sum += push;
                    thrust += force;
                }
            }
            lever = sum.magnitude > 1e-9 ? torque.magnitude / sum.magnitude : 0.0;
            tilt = sum.magnitude > 1e-9 ? Vector3d.Angle(sum, vessel.ReferenceTransform.up) : 0.0;
            direction = sum.magnitude > 1e-9 ? sum.normalized : Vector3d.zero;
            return torque.magnitude;
        }

        /// <summary>Начало разгона: одна строка всегда - что даст тяга и что есть у рулей.</summary>
        public static void Start(Vessel vessel, double remaining, double angle)
        {
            double thrust, lever, tilt;
            int engines;
            Vector3d direction;
            double torque = EngineTorque(vessel, out thrust, out lever, out tilt, out engines, out direction);
            Part reference = vessel.GetReferenceTransformPart();
            Vector3d local = vessel.ReferenceTransform.InverseTransformDirection((Vector3)direction);
            Vector3 moi = vessel.MOI;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] разгон: начало, осталось {0:0.0} м/с, до оси {1:0.0}°, двигателей {2}, тяга {3:0} кН, масса {4:0.0} т, "
                + "момент тяги {5:0.0} кН·м (плечо {6:0.00} м, суммарная тяга {7:0.0}° от носа), момент инерции {8:0} / {9:0} / {10:0} т·м², "
                + "вращение при полной тяге около {11:0.00} °/с²; управление от {12}, тяга в его осях ({13:0.00}, {14:0.00}, {15:0.00})",
                remaining, angle, engines, thrust, vessel.GetTotalMass(), torque, lever, tilt, moi.x, moi.y, moi.z,
                torque / System.Math.Max(1e-6, System.Math.Min(moi.x, moi.z)) * Rad,
                reference != null && reference.partInfo != null ? reference.partInfo.name : "?", local.x, local.y, local.z));
        }

        /// <summary>Раз в секунду с отладкой: остаток, угол, рычаг, вращение.</summary>
        public static void Tick(Vessel vessel, double remaining, double angle, float throttle)
        {
            Vector3d rate = vessel.angularVelocityD;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] разгон: осталось {0:0.00} м/с, до оси {1:0.0}°, рычаг {2:0.00}, тяга {3:0} кН, вращение {4:0.00} °/с, "
                + "SAS {5}",
                remaining, angle, throttle, SumThrust(vessel), rate.magnitude * Rad,
                vessel.Autopilot != null && vessel.Autopilot.Enabled ? vessel.Autopilot.Mode.ToString() : "выкл"));
        }

        private static double SumThrust(Vessel vessel)
        {
            double sum = 0.0;
            foreach (ModuleEngines engine in vessel.FindPartModulesImplementing<ModuleEngines>())
            {
                sum += engine.finalThrust;
            }
            return sum;
        }
    }
}
