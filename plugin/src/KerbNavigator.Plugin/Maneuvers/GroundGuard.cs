using System;
using System.Globalization;
using System.Text;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Флаг игры «на земле» у активного аппарата не врёт (2026-11-04, решения - <see cref="GroundWatch"/>). С автопилотом
    /// и без: упасть сквозь рельеф можно и от своей клавиши ускорения, и залипает флаг не от автопилота, а от столкновений
    /// (<c>KSP-PLUGIN-LESSONS.md</c>, §1). Правки Harmony нет: перед упаковкой игра сама даёт событие, а сброс контактов
    /// у неё открытый, им пользуется и она (<c>FlightGlobals.PrepForOrbitSet</c>).
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public sealed class GroundGuard : MonoBehaviour
    {
        private const string Tag = "[KerbNavigator] земля";

        /// <summary>Как часто считать просвет и размах, с: на каждом шаге незачем, деталей бывают сотни.</summary>
        private const float CheckEvery = 0.5f;

        private readonly GroundWatch _watch = new GroundWatch();
        private Vessel _vessel;
        private float _checkAt;
        private bool _inWater;
        private bool _broken;

        private void Start()
        {
            GameEvents.onVesselGoOnRails.Add(OnRails);
            GameEvents.onVesselGoOffRails.Add(OffRails);
        }

        private void OnDestroy()
        {
            GameEvents.onVesselGoOnRails.Remove(OnRails);
            GameEvents.onVesselGoOffRails.Remove(OffRails);
        }

        private void FixedUpdate()
        {
            if (_broken)
            {
                return;
            }
            try
            {
                Step();
            }
            catch (Exception e)
            {
                // Не мешать полёту: одна строка, дальше игра сама.
                _broken = true;
                Debug.LogError(Tag + ": остановлен: " + e);
            }
        }

        private void Step()
        {
            Vessel vessel = FlightGlobals.ready ? FlightGlobals.ActiveVessel : null;
            if (vessel == null || vessel.packed || vessel.isEVA)
            {
                return;
            }
            if (vessel != _vessel)
            {
                _vessel = vessel;
                _watch.Forget();
            }
            _watch.Step(vessel.LandedOrSplashed, Time.fixedDeltaTime);
            if (vessel.LandedOrSplashed)
            {
                _inWater = vessel.Splashed;
            }

            float now = Time.fixedTime;
            if (now < _checkAt)
            {
                return;
            }
            _checkAt = now + CheckEvery;
            bool landed = vessel.Landed && !Anchored(vessel);
            if (_watch.Stuck(landed, vessel.srfSpeed, landed ? Clearance(vessel) : 0.0, landed ? Reach(vessel) : 0.0, CheckEvery))
            {
                Release(vessel);
            }
        }

        /// <summary>
        /// Игра упаковывает аппарат: <c>Vessel.GoOnRails</c> дальше спросит флаг и по нему выберет, стоять или идти по орбите.
        /// </summary>
        private void OnRails(Vessel vessel)
        {
            if (vessel == null || vessel != _vessel || vessel.packed || _broken)
            {
                return;
            }
            try
            {
                if (DebugMode.On)
                {
                    Debug.Log(Tag + ": упаковка: " + State(vessel));
                }
                double clearance = Clearance(vessel);
                if (_watch.KeepOnGround(vessel.LandedOrSplashed, vessel.srfSpeed, clearance, Reach(vessel), FlightGlobals.overrideOrbit))
                {
                    if (_inWater)
                    {
                        vessel.Splashed = true;
                    }
                    else
                    {
                        vessel.Landed = true;
                    }
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "{0}: упаковка, а флаг «на земле» на миг снят: просвет {1:0.0} м, скорость {2:0.00} м/с - оставляю на месте, "
                        + "иначе пойдёт по орбите сквозь рельеф", Tag, clearance, vessel.srfSpeed));
                }
            }
            catch (Exception e)
            {
                _broken = true;
                Debug.LogError(Tag + ": остановлен: " + e);
            }
        }

        private void OffRails(Vessel vessel)
        {
            if (DebugMode.On && vessel != null && vessel == _vessel)
            {
                Debug.Log(Tag + ": распаковка: " + State(vessel));
            }
        }

        /// <summary>Контакт с землёй держится без земли: снять его, остальное игра пересчитает сама.</summary>
        private static void Release(Vessel vessel)
        {
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "{0}: флаг «на земле» при просвете {1:0} м: снимаю контакт; скорость {2:0.0} м/с; {3}", Tag, Clearance(vessel),
                vessel.srfSpeed, State(vessel)));
            vessel.ResetGroundContact();
            vessel.UpdateLandedSplashed();
        }

        /// <summary>Флаги, просвет и кто держит контакт: <c>Part.currentCollisions</c> - коллайдер и счётчик столкновений с ним.</summary>
        internal static string State(Vessel vessel)
        {
            var text = new StringBuilder(200);
            text.AppendFormat(CultureInfo.InvariantCulture, "Landed={0} Splashed={1} sit={2} просвет={3:0.0} контактов={4}",
                vessel.Landed, vessel.Splashed, vessel.situation, Clearance(vessel), vessel.GroundContacts.Count);
            int shown = 0;
            foreach (Part part in vessel.parts)
            {
                if (!part.GroundContact && !part.PermanentGroundContact)
                {
                    continue;
                }
                if (++shown > 4)
                {
                    text.Append(" …");
                    break;
                }
                text.Append(' ').Append(part.partInfo != null ? part.partInfo.name : part.name);
                if (part.PermanentGroundContact)
                {
                    text.Append(" (постоянный)");
                }
                text.Append(':');
                for (int i = 0; i < part.currentCollisions.Count; i++)
                {
                    Collider collider = part.currentCollisions.KeyAt(i);
                    text.Append(i > 0 ? ", " : " ");
                    if (collider == null)
                    {
                        text.Append("уничтожен");
                        continue;
                    }
                    text.AppendFormat(CultureInfo.InvariantCulture, "{0}×{1} слой {2}{3}", collider.name, part.currentCollisions[collider],
                        collider.gameObject.layer, collider.enabled ? string.Empty : " выключен");
                }
            }
            return text.ToString();
        }

        /// <summary>Просвет опорной детали над землёй, м (<see cref="GroundWatch.Clearance"/>).</summary>
        internal static double Clearance(Vessel vessel)
        {
            return GroundWatch.Clearance(vessel.heightFromTerrain, vessel.altitude, vessel.PQSAltitude());
        }

        /// <summary>Как далеко от опорной детали самая дальняя, м.</summary>
        private static double Reach(Vessel vessel)
        {
            Vector3 root = vessel.vesselTransform.position;
            float most = 0f;
            foreach (Part part in vessel.parts)
            {
                most = Mathf.Max(most, (part.transform.position - root).sqrMagnitude);
            }
            return Mathf.Sqrt(most);
        }

        /// <summary>Закреплён по-настоящему: пусковые опоры, флаг, наземная наука. Там флаг верен и на любой высоте рельефа.</summary>
        private static bool Anchored(Vessel vessel)
        {
            foreach (Part part in vessel.parts)
            {
                if (part.PermanentGroundContact)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
