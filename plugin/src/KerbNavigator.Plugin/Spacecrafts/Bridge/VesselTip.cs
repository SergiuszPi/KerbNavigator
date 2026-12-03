using CommNet;
using KerbNavigator.Domain.Spacecrafts;

namespace KerbNavigator.Spacecrafts.Bridge
{
    internal enum CommsState
    {
        /// <summary>Связь отключена в настройках сложности.</summary>
        NotSimulated,

        /// <summary>У судна нет узла сети - сказать нечего.</summary>
        Unknown,

        Connected,
        NoSignal,
    }

    internal enum ControlAmount
    {
        None,
        Partial,
        Full,
    }

    /// <summary>
    /// Всё, что показывает подсказка, собранное за один проход. Окно больше к
    /// игре не ходит: отрисовка идёт дважды за кадр, и обход деталей судна в
    /// ней стоил бы дорого, а данные расходились бы между проходами.
    /// </summary>
    internal sealed class TipData
    {
        public string VesselId;

        /// <summary>Астероид или комета: показывается только это и масса.</summary>
        public bool SpaceObject;

        /// <summary>
        /// Масса целиком, с топливом и грузом, т (добавлено 2026-10-29). Ноль -
        /// не узнать: у судна нет ни деталей, ни снимка.
        /// </summary>
        public double Mass;

        /// <summary>
        /// Строка «Орбита» (добавлено 2026-11-11): её вид и высоты над уровнем моря, м. Есть и у астероида: по орбите
        /// его ищут и ловят.
        /// </summary>
        public TipOrbitKind OrbitKind;
        public double Periapsis;
        public double Apoapsis;

        public DeltaVEstimate DeltaV;
        public int Crew;

        public double Charge;
        public double ChargeMax;
        public double Mono;
        public double MonoMax;

        public CommsState Comms;
        public double Signal;
        public ControlAmount Control;

        /// <summary>Секунды с запуска. Меньше нуля - ещё не стартовал.</summary>
        public double MissionTime;
    }

    /// <summary>Сбор подсказки для одного судна. Вызывается из Update, раз в секунду.</summary>
    internal static class VesselTip
    {
        private const string Charge = "ElectricCharge";
        private const string Mono = "MonoPropellant";

        public static TipData Read(Vessel v)
        {
            var tip = new TipData { VesselId = v.id.ToString(), Mass = MassOf(v) };
            ReadOrbit(v, tip);
            if (v.vesselType == VesselType.SpaceObject)
            {
                tip.SpaceObject = true;
                return tip;
            }

            tip.DeltaV = DeltaVBridge.Estimate(v);
            tip.Crew = CrewOf(v);
            ReadResources(v, tip);
            ReadComms(v, tip);

            // Считается от времени запуска, а не берётся из missionTime: у
            // выгруженного судна поле застывает на момент последнего
            // сохранения, а разница с текущим временем верна всегда.
            tip.MissionTime = v.situation == Vessel.Situations.PRELAUNCH
                ? -1.0
                : Planetarium.GetUniversalTime() - v.launchTime;
            return tip;
        }

        /// <summary>
        /// Масса судна, т. Загруженное - как его считает игра
        /// (<c>Vessel.GetTotalMass</c>: детали и ресурсы). Выгруженное - по
        /// снимку деталей, как и Δv в <see cref="DeltaVBridge"/>: сухая масса
        /// детали (<c>ProtoPartSnapshot.mass</c>) плюс ресурсы по плотности.
        /// </summary>
        internal static double MassOf(Vessel v)
        {
            if (v.loaded)
            {
                return v.GetTotalMass();
            }
            if (v.protoVessel == null || v.protoVessel.protoPartSnapshots == null)
            {
                return 0.0;
            }

            double mass = 0.0;
            foreach (ProtoPartSnapshot pps in v.protoVessel.protoPartSnapshots)
            {
                if (pps == null)
                {
                    continue;
                }
                mass += pps.mass;
                if (pps.resources == null)
                {
                    continue;
                }
                foreach (ProtoPartResourceSnapshot res in pps.resources)
                {
                    if (res != null && res.definition != null)
                    {
                        mass += res.amount * res.definition.density;
                    }
                }
            }
            return mass;
        }

        /// <summary>
        /// Орбита есть и у выгруженного судна: оно на рельсах, <c>Vessel.orbit</c> стоит, и считать ничего не надо.
        /// Тело - по самой орбите, у кого она и задана.
        /// </summary>
        private static void ReadOrbit(Vessel v, TipData tip)
        {
            Orbit orbit = v.orbit;
            CelestialBody body = orbit != null ? orbit.referenceBody : null;
            if (body == null)
            {
                return;
            }

            bool onSurface = v.situation == Vessel.Situations.LANDED || v.situation == Vessel.Situations.SPLASHED
                || v.situation == Vessel.Situations.PRELAUNCH;
            tip.Periapsis = orbit.PeA;
            tip.Apoapsis = orbit.ApA;
            tip.OrbitKind = TipOrbit.Kind(onSurface, tip.Periapsis, tip.Apoapsis, orbit.eccentricity,
                body.sphereOfInfluence - body.Radius);
        }

        internal static int CrewOf(Vessel v)
        {
            if (v.loaded)
            {
                return v.GetCrewCount();
            }
            return v.protoVessel != null ? v.protoVessel.GetVesselCrew().Count : 0;
        }

        private static void ReadResources(Vessel v, TipData tip)
        {
            if (v.loaded && v.parts != null)
            {
                foreach (Part part in v.parts)
                {
                    if (part == null)
                    {
                        continue;
                    }
                    foreach (PartResource res in part.Resources)
                    {
                        Add(tip, res.resourceName, res.amount, res.maxAmount);
                    }
                }
                return;
            }

            if (v.protoVessel == null || v.protoVessel.protoPartSnapshots == null)
            {
                return;
            }

            foreach (ProtoPartSnapshot pps in v.protoVessel.protoPartSnapshots)
            {
                if (pps == null || pps.resources == null)
                {
                    continue;
                }
                foreach (ProtoPartResourceSnapshot res in pps.resources)
                {
                    Add(tip, res.resourceName, res.amount, res.maxAmount);
                }
            }
        }

        private static void Add(TipData tip, string name, double amount, double max)
        {
            if (name == Charge)
            {
                tip.Charge += amount;
                tip.ChargeMax += max;
            }
            else if (name == Mono)
            {
                tip.Mono += amount;
                tip.MonoMax += max;
            }
        }

        /// <summary>
        /// Связь и управляемость - из узла CommNet судна. <c>ControlState</c> -
        /// флаги: <c>Probe</c>/<c>Kerbal</c> говорят, кто управляет, а
        /// <c>Partial</c>/<c>Full</c> - насколько; нужно второе.
        /// </summary>
        private static void ReadComms(Vessel v, TipData tip)
        {
            if (!CommNetScenario.CommNetEnabled)
            {
                tip.Comms = CommsState.NotSimulated;
                return;
            }

            CommNetVessel node = v.Connection;
            if (node == null)
            {
                tip.Comms = CommsState.Unknown;
                return;
            }

            tip.Comms = node.IsConnected ? CommsState.Connected : CommsState.NoSignal;
            tip.Signal = node.SignalStrength;

            VesselControlState state = node.ControlState;
            if ((state & VesselControlState.Full) != 0)
            {
                tip.Control = ControlAmount.Full;
            }
            else if ((state & VesselControlState.Partial) != 0)
            {
                tip.Control = ControlAmount.Partial;
            }
            else
            {
                tip.Control = ControlAmount.None;
            }
        }
    }
}
