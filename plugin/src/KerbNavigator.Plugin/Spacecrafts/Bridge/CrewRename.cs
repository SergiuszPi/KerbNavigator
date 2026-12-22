using System;
using System.Collections.Generic;
using Contracts;
using KSP.UI;
using UnityEngine;

namespace KerbNavigator.Spacecrafts.Bridge
{
    /// <summary>
    /// Экипаж аппарата и переименование кербонавта (2026-12-22).
    /// <para>
    /// Игровой <c>ProtoCrewMember.ChangeName</c> меняет имя только в составе (инспектор:
    /// <c>KerbalRoster.ChangeNameCalledFromPCM</c>). Выгруженный аппарат записывает занятые места отдельным списком
    /// имён (<c>ProtoPartSnapshot.protoCrewNames</c>), и сохраняется именно он: без правки списка кербонавт при
    /// следующей загрузке исчез бы из аппарата (<c>KerbalRoster.ValidateAssignments</c>). Имя ещё держат: кербонавт
    /// на EVA (имя аппарата), портрет (<c>Kerbal.crewMemberName</c>) и расстановка экипажа в цехе.
    /// </para>
    /// </summary>
    internal static class CrewRename
    {
        private const string Tag = "[KerbNavigator]";

        /// <summary>Аппарат в сохранении по Guid. В цехе и ангаре объектов аппаратов нет, есть только эти записи.</summary>
        public static ProtoVessel Saved(string id)
        {
            foreach (ProtoVessel pv in SavedVessels())
            {
                if (pv != null && pv.vesselID.ToString() == id)
                {
                    return pv;
                }
            }
            return null;
        }

        public static List<ProtoVessel> SavedVessels()
        {
            Game game = HighLogic.CurrentGame;
            return game != null && game.flightState != null && game.flightState.protoVessels != null
                ? game.flightState.protoVessels
                : new List<ProtoVessel>();
        }

        /// <summary>Экипаж аппарата: у загруженного - по деталям, у остальных - по записи в сохранении.</summary>
        public static List<ProtoCrewMember> Crew(Vessel v, ProtoVessel saved)
        {
            if (v != null && v.loaded)
            {
                return new List<ProtoCrewMember>(v.GetVesselCrew());
            }

            var result = new List<ProtoCrewMember>();
            ProtoVessel pv = v != null ? v.protoVessel : saved;
            KerbalRoster roster = HighLogic.CurrentGame != null ? HighLogic.CurrentGame.CrewRoster : null;
            if (pv == null || roster == null)
            {
                return result;
            }
            foreach (ProtoPartSnapshot part in pv.protoPartSnapshots)
            {
                foreach (string name in part.protoCrewNames)
                {
                    ProtoCrewMember member = roster[name];
                    if (member != null)
                    {
                        result.Add(member);
                    }
                }
            }
            return result;
        }

        public static bool Exists(string name)
        {
            return HighLogic.CurrentGame.CrewRoster.Exists(name);
        }

        /// <summary>
        /// Записан ли кербонавт по имени в принятом контракте - турист, спасаемый. Контракт помнит имя строкой и о
        /// переименовании не узнаёт (у <c>onKerbalNameChange</c> нет подписчиков), значит стал бы невыполнимым.
        /// </summary>
        public static bool InContract(string name)
        {
            ContractSystem system = ContractSystem.Instance;
            if (system == null)
            {
                return false;
            }
            foreach (Contract contract in system.Contracts)
            {
                if (contract == null || contract.ContractState != Contract.State.Active)
                {
                    continue;
                }
                try
                {
                    var node = new ConfigNode("CONTRACT");
                    contract.Save(node);
                    if (Mentions(node, name))
                    {
                        return true;
                    }
                }
                catch (Exception e)
                {
                    // Контракт чужого мода: не смогли прочитать - переименованию он не помеха.
                    Debug.LogWarning(Tag + " контракт не прочитался: " + e.Message);
                }
            }
            return false;
        }

        private static bool Mentions(ConfigNode node, string name)
        {
            foreach (ConfigNode.Value value in node.values)
            {
                if (value.value == name)
                {
                    return true;
                }
            }
            foreach (ConfigNode child in node.nodes)
            {
                if (Mentions(child, name))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Переименовать и поправить все места, где игра держит имя строкой.</summary>
        public static bool Rename(ProtoCrewMember crew, string newName)
        {
            string old = crew.name;
            if (!crew.ChangeName(newName))
            {
                return false;
            }

            foreach (ProtoVessel pv in SavedVessels())
            {
                Patch(pv, old, newName);
            }
            List<Vessel> vessels = FlightGlobals.fetch != null ? FlightGlobals.Vessels : null;
            if (vessels != null)
            {
                foreach (Vessel v in vessels)
                {
                    if (v == null)
                    {
                        continue;
                    }
                    Patch(v.protoVessel, old, newName);
                    if (v.vesselType == VesselType.EVA && v.vesselName == old)
                    {
                        v.vesselName = newName;
                        GameEvents.onVesselRename.Fire(
                            new GameEvents.HostedFromToAction<Vessel, string>(v, old, newName));
                    }
                }
            }

            if (crew.KerbalRef != null)
            {
                crew.KerbalRef.crewMemberName = newName;
            }
            PatchEditor(old, newName);

            Debug.Log(Tag + " кербонавт переименован: «" + old + "» - «" + newName + "»");
            VesselTerminate.SaveOutsideFlight();
            return true;
        }

        private static void Patch(ProtoVessel pv, string old, string newName)
        {
            if (pv == null)
            {
                return;
            }
            foreach (ProtoPartSnapshot part in pv.protoPartSnapshots)
            {
                for (int i = 0; i < part.protoCrewNames.Count; i++)
                {
                    if (part.protoCrewNames[i] == old)
                    {
                        part.protoCrewNames[i] = newName;
                    }
                }
            }
            if (pv.vesselType == VesselType.EVA && pv.vesselName == old)
            {
                pv.vesselName = newName;
            }
        }

        /// <summary>Расстановка экипажа в цехе и ангаре - тоже имена: без правки на старт вышел бы пустой отсек.</summary>
        private static void PatchEditor(string old, string newName)
        {
            if (!HighLogic.LoadedSceneIsEditor || ShipConstruction.ShipManifest == null)
            {
                return;
            }
            foreach (PartCrewManifest part in ShipConstruction.ShipManifest.PartManifests)
            {
                for (int i = 0; i < part.partCrew.Length; i++)
                {
                    if (part.partCrew[i] == old)
                    {
                        part.partCrew[i] = newName;
                    }
                }
            }
            if (CrewAssignmentDialog.Instance != null)
            {
                CrewAssignmentDialog.Instance.RefreshCrewLists(ShipConstruction.ShipManifest, false, true, null);
            }
        }
    }
}
