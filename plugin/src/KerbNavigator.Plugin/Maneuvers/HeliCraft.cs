using System;
using System.Collections.Generic;
using System.Reflection;
using Expansions.Serenity;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>Лопасть и то, что в ней было до нас.</summary>
    internal sealed class HeliBlade
    {
        public ModuleControlSurface Surface;
        public float Angle;
        public bool Deploy, IgnorePitch, IgnoreRoll, IgnoreYaw;
    }

    /// <summary>
    /// Винт вертолёта в игре (2026-12-11): ротор Breaking Ground и лопасти на нём. Общее для пробы
    /// (<see cref="HeliProbe"/>) и автопилота (<see cref="HeliPilot"/>).
    /// </summary>
    internal sealed class HeliRotor
    {
        /// <summary>Включён ли тормоз ротора: открытого свойства у игры нет, только это поле.</summary>
        private static readonly FieldInfo BrakingMode =
            typeof(ModuleRoboticServoRotor).GetField("brakingMode", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// Силу мотора и обороты, к которым он тянет, игра считает из пределов только в этом методе; его зовут
        /// ползунки, KAL и действия детали. Запись в <c>servoMotorLimit</c> без него ничего не меняет: 2026-12-11 так
        /// винты не крутились при «моменте 100%», пока автор не щёлкнул тормозом - его действие метод вызывает.
        /// </summary>
        private static readonly MethodInfo ModifyServo =
            typeof(BaseServo).GetMethod("ModifyServo", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo BladeBase =
            typeof(ModuleLiftingSurface).GetField("baseTransform", BindingFlags.Instance | BindingFlags.NonPublic);

        // Что было у мотора до нас.
        private bool _engaged, _locked, _braked;
        private float _limit, _rpmLimit;

        public ModuleRoboticServoRotor Module { get; private set; }

        public RotorRole Role { get; private set; }

        public RotorGeometry Geometry { get; private set; }

        public List<HeliBlade> Blades { get; } = new List<HeliBlade>();

        /// <summary>Все роторы аппарата; оси - местные: <paramref name="x"/>, вверх <paramref name="up"/>, <paramref name="z"/>.</summary>
        public static List<HeliRotor> Read(Vessel vessel, Vector3 x, Vector3 up, Vector3 z)
        {
            var rotors = new List<HeliRotor>();
            foreach (ModuleRoboticServoRotor module in vessel.FindPartModulesImplementing<ModuleRoboticServoRotor>())
            {
                var rotor = new HeliRotor
                {
                    Module = module,
                    _engaged = module.servoMotorIsEngaged,
                    _locked = module.servoIsLocked,
                    _braked = Braking(module),
                    _limit = module.servoMotorLimit,
                    _rpmLimit = module.rpmLimit,
                };
                rotor.AddBlades(module.part);
                Vector3 axis = rotor.Axis();
                Vector3 offset = module.part.transform.position - (Vector3)vessel.CurrentCoM;
                rotor.Geometry = new RotorGeometry
                {
                    Axis = new Vec3(Vector3.Dot(axis, x), Vector3.Dot(axis, up), Vector3.Dot(axis, z)),
                    Offset = new Vec3(Vector3.Dot(offset, x), Vector3.Dot(offset, up), Vector3.Dot(offset, z)),
                    Blades = rotor.Blades.Count,
                };
                rotor.Role = HeliLayout.Role(rotor.Geometry);
                rotors.Add(rotor);
            }
            return rotors;
        }

        public static HeliScheme Scheme(List<HeliRotor> rotors)
        {
            var shapes = new List<RotorGeometry>();
            foreach (HeliRotor rotor in rotors)
            {
                shapes.Add(rotor.Geometry);
            }
            return HeliLayout.Scheme(shapes);
        }

        public Vector3 Axis()
        {
            Transform servo = Module.part.FindModelTransform(Module.servoTransformName) ?? Module.part.transform;
            return servo.TransformDirection(Module.GetMainAxis()).normalized;
        }

        /// <summary>
        /// Расстояние от оси до точки лопасти, по скорости которой игра считает подъёмную силу, м: нужно, чтобы
        /// заранее поправить угол на поток в горизонтальном полёте. Точка - та же, что в
        /// <c>ModuleLiftingSurface.FixedUpdate</c>. 0 - лопастей нет.
        /// </summary>
        public double Radius()
        {
            Transform servo = Module.part.FindModelTransform(Module.servoTransformName) ?? Module.part.transform;
            Vector3 axis = Axis();
            double sum = 0.0;
            int count = 0;
            foreach (HeliBlade blade in Blades)
            {
                if (blade.Surface == null || blade.Surface.part == null)
                {
                    continue;
                }
                Transform from = (BladeBase != null ? BladeBase.GetValue(blade.Surface) as Transform : null)
                    ?? blade.Surface.part.transform;
                Vector3 at = blade.Surface.displaceVelocity
                    ? from.TransformPoint(blade.Surface.velocityOffset)
                    : from.position;
                sum += Vector3.ProjectOnPlane(at - servo.position, axis).magnitude;
                count++;
            }
            return count > 0 ? sum / count : 0.0;
        }

        /// <summary>
        /// Обороты винта, об/мин, по лопастям: угловая скорость первой относительно ротора, на его ось.
        /// Поле <c>currentRPM</c> брать нельзя: это надпись меню детали, его пишет только <c>UpdatePAWUI</c>, и у ротора с
        /// неоткрытым меню там ноль. 2026-12-11 из-за этого проба отвечала «Сначала раскрутите винты» соосному
        /// вертолёту, у которого оба крутились на 460.
        /// </summary>
        public double Spin()
        {
            foreach (HeliBlade blade in Blades)
            {
                if (blade.Surface == null || blade.Surface.part == null)
                {
                    continue;
                }
                Part part = blade.Surface.part;
                if (part.rb != null && Module.part.rb != null)
                {
                    return Vector3.Dot(part.rb.angularVelocity - Module.part.rb.angularVelocity, Axis()) * 60.0 / (2.0 * Math.PI);
                }
            }
            return 0.0;
        }

        /// <summary>Мотор включён, момент не нулевой и винт крутится: с выключенным винт ещё долго вращается по инерции.</summary>
        public bool Powered(double floor)
        {
            return Module.servoMotorIsEngaged && Module.servoMotorLimit > 0f && Math.Abs(Spin()) >= floor;
        }

        /// <summary>Доля предела момента, с которой мотор крутит; у выключенного 0.</summary>
        public double Torque
        {
            get { return Module.servoMotorIsEngaged ? Module.servoMotorLimit / 100.0 : 0.0; }
        }

        /// <summary>
        /// Включить или снять тормоз ротора: то же действие, что вешают на клавишу тормозов. Выключенного мотора мало:
        /// винт крутится по инерции минутами (2026-12-11, первый полёт с автозапуском: за минуту с 459 до 451), а на
        /// тормозе мотор его не раскрутит.
        /// </summary>
        public void SetBrake(bool on)
        {
            if (Module == null || (BrakingMode != null && Braking(Module) == on))
            {
                return;
            }
            Module.BrakeAction(new KSPActionParam(KSPActionGroup.None,
                on ? KSPActionType.Activate : KSPActionType.Deactivate));
        }

        /// <summary>
        /// Раскручивать: снять тормоз и замок, включить мотор и поднять предел момента не ниже доли <paramref name="power"/>.
        /// Нулевой предел оборотов - полный: иначе мотору некуда крутить.
        /// </summary>
        public void Spool(double power, double floor)
        {
            SetBrake(false);
            if (Module.servoIsLocked)
            {
                Module.DisengageServoLock();
            }
            if (!Module.servoMotorIsEngaged)
            {
                // Включать с нуля: с сохранённым пределом мотор дёрнул бы сразу в полную силу.
                Module.servoMotorLimit = 0f;
                Module.EngageMotor();
            }
            var range = Module.Fields["rpmLimit"].uiControlFlight as UI_FloatRange;
            if (Module.rpmLimit < floor && range != null)
            {
                Module.rpmLimit = range.maxValue;
            }
            Module.servoMotorLimit = Mathf.Max(Module.servoMotorLimit, (float)(100.0 * power));
            Apply();
        }

        /// <summary>Пересчитать мотор по записанным пределам, см. <see cref="ModifyServo"/>.</summary>
        private void Apply()
        {
            if (ModifyServo != null)
            {
                ModifyServo.Invoke(Module, new object[] { null });
            }
            else
            {
                Module.OnModifyServo();
            }
        }

        /// <summary>Остановить винт: выключить мотор и включить тормоз, с силой, настроенной игроком.</summary>
        public void Stop()
        {
            Disengage();
            SetBrake(true);
        }

        private void Disengage()
        {
            if (Module != null && Module.servoMotorIsEngaged)
            {
                Module.DisengageMotor();
            }
        }

        /// <summary>
        /// Винт встал: тормоз отпущен, мотор и замок - как были, но так, чтобы он не закрутил снова. Включённый до нас мотор остаётся
        /// включённым с нулевым пределом момента: иначе игрок не раскрутил бы винт своими ползунками или KAL.
        /// </summary>
        public void Park()
        {
            if (Module == null)
            {
                return;
            }
            Module.rpmLimit = _rpmLimit;
            if (_engaged)
            {
                Module.servoMotorLimit = 0f;
                Module.EngageMotor();
            }
            else
            {
                Disengage();
                Module.servoMotorLimit = _limit;
            }
            Apply();
            SetBrake(false);
            if (_locked)
            {
                Module.EngageServoLock();
            }
        }

        /// <summary>Мотор в точности как был: автопилот бросили на земле до посадки.</summary>
        public void RestoreMotor()
        {
            if (Module == null)
            {
                return;
            }
            Module.rpmLimit = _rpmLimit;
            Module.servoMotorLimit = _limit;
            if (_engaged)
            {
                Module.EngageMotor();
            }
            else
            {
                Disengage();
            }
            Apply();
            SetBrake(_braked);
        }

        private static bool Braking(ModuleRoboticServoRotor module)
        {
            return BrakingMode != null && (bool)BrakingMode.GetValue(module);
        }

        /// <summary>Раскрыть все лопасти винта на угол, в их пределах.</summary>
        public void Turn(double angle)
        {
            foreach (HeliBlade blade in Blades)
            {
                if (blade.Surface != null)
                {
                    Vector2 limits = blade.Surface.deployAngleLimits;
                    blade.Surface.deploy = true;
                    blade.Surface.deployAngle = Mathf.Clamp((float)angle, limits.x, limits.y);
                }
            }
        }

        /// <summary>Вернуть лопасти, как были.</summary>
        public void Restore()
        {
            foreach (HeliBlade blade in Blades)
            {
                if (blade.Surface != null)
                {
                    blade.Surface.deployAngle = blade.Angle;
                    blade.Surface.deploy = blade.Deploy;
                    blade.Surface.ignorePitch = blade.IgnorePitch;
                    blade.Surface.ignoreRoll = blade.IgnoreRoll;
                    blade.Surface.ignoreYaw = blade.IgnoreYaw;
                }
            }
        }

        private void AddBlades(Part part)
        {
            foreach (Part child in part.children)
            {
                foreach (ModuleControlSurface surface in child.FindModulesImplementing<ModuleControlSurface>())
                {
                    Blades.Add(new HeliBlade
                    {
                        Surface = surface,
                        Angle = surface.deployAngle,
                        Deploy = surface.deploy,
                        IgnorePitch = surface.ignorePitch,
                        IgnoreRoll = surface.ignoreRoll,
                        IgnoreYaw = surface.ignoreYaw,
                    });
                }
                AddBlades(child);
            }
        }
    }
}
