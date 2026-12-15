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
        private float _limit, _rpmLimit, _brakePercent;

        public ModuleRoboticServoRotor Module { get; private set; }

        public RotorRole Role { get; private set; }

        public RotorGeometry Geometry { get; private set; }

        public List<HeliBlade> Blades { get; } = new List<HeliBlade>();

        /// <summary>Всё, что крутится вместе с винтом: лопасти и детали на роторе (для момента вращения).</summary>
        public List<Part> Rotating { get; } = new List<Part>();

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
                    _brakePercent = module.brakePercentage,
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
        /// <summary>
        /// Момент вращения винта, кН·м·с, в мировых осях (2026-12-11): момент инерции вращающихся деталей вокруг оси,
        /// умноженный на скорость вращения относительно ротора. У `Bell` около 170 - такой ротор сносит момент
        /// гироскопов вбок (<see cref="RotorSteer"/>). Нет жёстких тел - ноль.
        /// </summary>
        public Vector3 Momentum()
        {
            if (Module == null || Module.part.rb == null)
            {
                return Vector3.zero;
            }
            Transform servo = Module.part.FindModelTransform(Module.servoTransformName) ?? Module.part.transform;
            Vector3 axis = Axis();
            double inertia = 0.0, spin = 0.0, mass = 0.0;
            foreach (Part part in Rotating)
            {
                Rigidbody rb = part.rb;
                if (rb == null)
                {
                    continue;
                }
                Vector3 r = rb.worldCenterOfMass - servo.position;
                r -= axis * Vector3.Dot(r, axis);
                Vector3 local = Quaternion.Inverse(rb.rotation * rb.inertiaTensorRotation) * axis;
                Vector3 tensor = rb.inertiaTensor;
                inertia += rb.mass * r.sqrMagnitude
                    + tensor.x * local.x * local.x + tensor.y * local.y * local.y + tensor.z * local.z * local.z;
                spin += rb.mass * Vector3.Dot(rb.angularVelocity - Module.part.rb.angularVelocity, axis);
                mass += rb.mass;
            }
            return mass > 0.0 ? axis * (float)(inertia * spin / mass) : Vector3.zero;
        }

        /// <summary>Предел оборотов, сохранённый при чтении: <c>Module.rpmLimit</c> в остановке занижен (<see cref="StopTo"/>), а доля оборотов считается от этого.</summary>
        public double FullLimit
        {
            get { return _rpmLimit; }
        }

        public double Spin()
        {
            double rpm;
            TrySpin(out rpm);
            return rpm;
        }

        /// <summary>
        /// Обороты, об/мин, и измерены ли они. 2026-12-15: без жёстких тел у лопастей раньше возвращался 0, и окно считало
        /// хвостовой стоящим, а он крутился после посадки.
        /// </summary>
        public bool TrySpin(out double rpm)
        {
            rpm = 0.0;
            foreach (HeliBlade blade in Blades)
            {
                if (blade.Surface == null || blade.Surface.part == null)
                {
                    continue;
                }
                Part part = blade.Surface.part;
                if (part.rb != null && Module.part.rb != null)
                {
                    rpm = Vector3.Dot(part.rb.angularVelocity - Module.part.rb.angularVelocity, Axis()) * 60.0 / (2.0 * Math.PI);
                    return true;
                }
            }
            return false;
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
        /// <summary>
        /// Остановить ротор. <paramref name="hard"/> - на полную силу тормоза: у хвостового `Bell` в сохранении 1 %, и винт
        /// крутился ещё 25 секунд после посадки (2026-12-11), а окно ждало конца. У несущего так нельзя: момент вращения
        /// 170 кН·м·с за секунду развернул бы аппарат. Силу возвращают <see cref="Park"/> и <see cref="RestoreMotor"/>.
        /// </summary>
        public void Stop(bool hard = false)
        {
            Disengage();
            if (hard && Module != null)
            {
                Module.brakePercentage = 100f;
            }
            SetBrake(true);
        }

        /// <summary>
        /// Остановка несущего с долей <paramref name="share"/> сохранённого тормоза (2026-12-15): полный тормоз Bell давал
        /// реакцию около 15 кН·м, больше, чем держат гироскопы, и нос уходил на 114°. Доля приходит из
        /// <see cref="HeliOutput.SpinBrake"/>, ниже 1 % не опускаем: игра округляет и ниже винт не встанет.
        /// </summary>
        public void StopGently(double share)
        {
            Disengage();
            if (Module != null)
            {
                Module.brakePercentage = (float)Math.Max(1.0, _brakePercent * share);
            }
            SetBrake(true);
        }

        /// <summary>Мотор несущего в остановке работает тормозом: доля его момента, %, при свободных гироскопах.</summary>
        private const double MotorBrakePercent = 50.0;

        /// <summary>Ниже этой доли предела оборотов несущий добивают тормозом: инерции там мало.</summary>
        private const double FinishShare = 0.02;

        /// <summary>
        /// Тормоз добивания, %. 2026-12-15, журнал `90a83c0`: ниже 10 % предела (36 об/мин) включался полный тормоз 30 %, и последние
        /// секунды нос рывком уходил с -4,2° на -42,6°: импульс момента ротора на 36 об/мин гасился за долю секунды, а гироскопы
        /// (15 кН·м) его не держат. Теперь мотор ведёт до 2 % предела (7 об/мин, впятеро меньше импульс), а тормоз слабый.
        /// </summary>
        private const double FinishBrake = 10.0;

        /// <summary>
        /// Несущий в остановке ведёт мотор к целевой доле оборотов <paramref name="target"/>
        /// (<see cref="HeliOutput.SpinTarget"/>, падает по прямой за <see cref="HeliFlight.StopTime"/>), 2026-12-15.
        /// Журнал: тормоз ротора давал около 9 об/мин в секунду при 5, 30 и 100 % - сила тормоза от процента не зависит, и
        /// остановка занимала 43 с. Привод сустава (<c>OnModifyServo</c>) при включённом моторе тянет обороты к
        /// <c>rpmLimit</c> с моментом до <c>maxTorque</c> × <c>servoMotorLimit</c> в обе стороны, то есть мотор с
        /// пониженным пределом сам тормозит. Момент ограничен долей <paramref name="factor"/>
        /// (<see cref="HeliOutput.SpinBrake"/>: падает, когда гироскопы нагружены). Ниже <see cref="FinishShare"/>
        /// предела - прежний тормоз. Без замера оборотов - <see cref="StopGently"/>.
        /// </summary>
        public void StopTo(double target, double factor)
        {
            double rpm;
            if (Module == null || !TrySpin(out rpm))
            {
                StopGently(factor);
                return;
            }
            double full = _rpmLimit > 1f ? _rpmLimit : 1f;
            if (Math.Abs(rpm) < FinishShare * full)
            {
                Disengage();
                Module.brakePercentage = (float)Math.Max(1.0, Math.Min(_brakePercent, FinishBrake));
                SetBrake(true);
                return;
            }
            SetBrake(false);
            if (Module.servoIsLocked)
            {
                Module.DisengageServoLock();
            }
            if (!Module.servoMotorIsEngaged)
            {
                Module.servoMotorLimit = 0f;
                Module.EngageMotor();
            }
            Module.rpmLimit = (float)Math.Max(1.0, Math.Min(full, target * full));
            Module.servoMotorLimit = (float)Math.Max(5.0, Math.Min(100.0, MotorBrakePercent * factor));
            Apply();
        }

        /// <summary>
        /// Хвостовой в остановке ведёт мотор, а не катится (2026-12-15, журнал: с отключённым мотором он за секунду терял
        /// ход об воздух, со 160 до 22 об/мин, при отпущенном тормозе, и несущий ещё крутился на 313): мотор включён, предел
        /// оборотов - доля <paramref name="share"/> сохранённого. Ниже <see cref="DriveFloor"/> хвостовой тормозится.
        /// Мотор, замок и предел возвращают <see cref="Park"/> и <see cref="RestoreMotor"/>.
        /// </summary>
        public void Drive(double share)
        {
            double rpm;
            if (Module == null || !TrySpin(out rpm) || share < DriveFloor)
            {
                Stop(true);
                return;
            }
            SetBrake(false);
            if (Module.servoIsLocked)
            {
                Module.DisengageServoLock();
            }
            if (!Module.servoMotorIsEngaged)
            {
                Module.servoMotorLimit = 0f;
                Module.EngageMotor();
            }
            Module.rpmLimit = (float)Math.Max(1.0, Math.Min(_rpmLimit, share * _rpmLimit));
            Module.servoMotorLimit = 100f;
            Apply();
        }

        private const double DriveFloor = 0.03;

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
        public void Park(bool hard = false)
        {
            if (Module == null)
            {
                return;
            }
            // 2026-12-15: хвостовой после посадки не остановился, а тормоз ему возвращали сразу с 1 % из сохранения.
            // Пока винт крутится или обороты не измерены, тормоз держим и отпускаем в Finish.
            double rpm;
            bool measured = TrySpin(out rpm);
            if (!HeliFlight.IsStopped(Math.Abs(rpm), measured))
            {
                Stop(hard);
                _holding = true;
                _holdSince = Time.realtimeSinceStartup;
                return;
            }
            Release();
        }

        private bool _holding;
        private float _holdSince;


        /// <summary>Тормоз ещё держится: винт крутится или обороты неизвестны, см. <see cref="Park"/>.</summary>
        public bool Holding
        {
            get { return _holding; }
        }

        /// <summary>
        /// Каждый кадр, пока <see cref="Holding"/>: встал (измерено) или прошло <c>ParkTimeout</c> - отпустить. Возвращает
        /// <c>true</c>, когда отпустили; <paramref name="forced"/> - отпустили по времени, а не по остановке.
        /// </summary>
        public bool Finish(bool force, out bool forced)
        {
            forced = false;
            if (!_holding || Module == null)
            {
                _holding = false;
                return true;
            }
            double rpm;
            bool measured = TrySpin(out rpm);
            if (!HeliFlight.IsStopped(Math.Abs(rpm), measured))
            {
                if (!force && Time.realtimeSinceStartup - _holdSince < HeliFlight.ParkTimeout)
                {
                    return false;
                }
                forced = true;
            }
            Release();
            return true;
        }

        /// <summary>Строка журнала: обороты и, у хвостового, сила тормоза и включён ли он.</summary>
        public string Describe()
        {
            double rpm;
            bool measured = TrySpin(out rpm);
            string text = measured ? Math.Abs(rpm).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                : "не измерены";
            if (Module != null)
            {
                text += string.Format(System.Globalization.CultureInfo.InvariantCulture, ", тормоз {0:0} %, {1}",
                    Module.brakePercentage, BrakingMode != null && Braking(Module) ? "включён" : "выключен");
                text += string.Format(System.Globalization.CultureInfo.InvariantCulture, ", мотор {0} {1:0} %, предел {2:0}",
                    Module.servoMotorIsEngaged ? "вкл" : "выкл", Module.servoMotorLimit, Module.rpmLimit);
            }
            return text;
        }

        private void Release()
        {
            _holding = false;
            Module.rpmLimit = _rpmLimit;
            Module.brakePercentage = _brakePercent;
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
            Module.brakePercentage = _brakePercent;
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

        /// <summary>Лопасти не слушают управление аппаратом: только угол автопилота. Возвращает <see cref="Restore"/>.</summary>
        public void IgnoreControls()
        {
            foreach (HeliBlade blade in Blades)
            {
                if (blade.Surface != null)
                {
                    blade.Surface.ignorePitch = blade.Surface.ignoreRoll = blade.Surface.ignoreYaw = true;
                }
            }
        }

        /// <summary>Лопасти несущего не слушают рыскание: по курсу они ничего не дают, а дёргались бы от команды курса.</summary>
        public void IgnoreYaw()
        {
            foreach (HeliBlade blade in Blades)
            {
                if (blade.Surface != null)
                {
                    blade.Surface.ignoreYaw = true;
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
                Rotating.Add(child);
                AddBlades(child);
            }
        }
    }
}
