using System.Collections.Generic;
using KerbNavigator.Domain.Spacecrafts;
using KerbNavigator.Spacecrafts.Ui;
using KerbNavigator.Ui;

namespace KerbNavigator.Spacecrafts.Bridge
{
    /// <summary>
    /// Мост игра → домен для списка аппаратов и тел. Все обращения к
    /// <c>Vessel</c> и <c>CelestialBody</c>, нужные окну, - здесь, и только
    /// здесь приходится думать про их особенности.
    /// <para>
    /// Пространство имён - <c>Bridge</c>, а не <c>Game</c>: у KSP есть
    /// глобальный тип <c>Game</c> (это <c>HighLogic.CurrentGame</c>), и
    /// одноимённое пространство имён молча затенило бы его во всём плагине.
    /// </para>
    /// </summary>
    internal static class VesselScan
    {
        /// <summary>
        /// Есть ли экземпляр <c>FlightGlobals</c>. Инспектор показал, что
        /// <c>FlightGlobals.Vessels</c> и <c>FlightGlobals.Bodies</c> - это голое
        /// <c>fetch.vessels</c> без проверки: на переходе между сценами, пока
        /// экземпляра нет, каждый вызов был бы NullReferenceException, а список
        /// пересобирается раз в секунду.
        /// </summary>
        public static bool Ready
        {
            get { return FlightGlobals.fetch != null; }
        }

        /// <summary>
        /// Все суда сохранения из <c>FlightGlobals.Vessels</c>.
        /// <para>
        /// Источник один на все три сцены, и это проверено, а не предположено:
        /// инспектор показал, что <c>SpaceCenterMain.Start</c>,
        /// <c>SpaceTracking.Start</c> и <c>FlightDriver.Start</c> вызывают
        /// <c>Game.Load</c> → <c>FlightState.Load</c> → <c>ProtoVessel.Load</c>,
        /// то есть живые объекты судов есть и в центре управления.
        /// </para>
        /// </summary>
        /// <param name="byId">Заполняется заново: Guid строкой → судно.</param>
        public static List<VesselRecord> Vessels(Dictionary<string, Vessel> byId)
        {
            byId.Clear();
            var result = new List<VesselRecord>();
            // В цехе и ангаре игра не создаёт объектов аппаратов (сцена без планетария) - список из записей
            // сохранения (2026-12-22).
            if (HighLogic.LoadedSceneIsEditor)
            {
                SavedVessels(result);
                return result;
            }

            List<Vessel> vessels = Ready ? FlightGlobals.Vessels : null;
            if (vessels == null)
            {
                return result;
            }

            foreach (Vessel v in vessels)
            {
                if (v == null)
                {
                    continue;
                }

                CelestialBody body = BodyOf(v);
                if (body == null)
                {
                    continue;
                }

                string id = v.id.ToString();
                byId[id] = v;
                result.Add(new VesselRecord
                {
                    Id = id,
                    Name = v.GetDisplayName(),
                    Kind = Kind(v),
                    BodyId = body.bodyName,
                    Loaded = v.loaded,
                    CanFly = CanFly(v),
                    HasCrew = v.loaded ? v.GetVesselCrew().Count > 0 : HasCrew(v.protoVessel),
                });
            }
            return result;
        }

        private static void SavedVessels(List<VesselRecord> result)
        {
            List<CelestialBody> bodies = Ready ? FlightGlobals.Bodies : null;
            foreach (ProtoVessel pv in CrewRename.SavedVessels())
            {
                if (pv == null || pv.orbitSnapShot == null || bodies == null)
                {
                    continue;
                }
                int index = pv.orbitSnapShot.ReferenceBodyIndex;
                if (index < 0 || index >= bodies.Count)
                {
                    continue;
                }

                DiscoveryLevels level = SavedLevel(pv);
                CraftKind kind = Kind(pv.vesselType,
                    (level & DiscoveryLevels.StateVectors) != DiscoveryLevels.None);
                result.Add(new VesselRecord
                {
                    Id = pv.vesselID.ToString(),
                    Name = pv.GetDisplayName(),
                    Kind = kind,
                    BodyId = bodies[index].bodyName,
                    CanFly = level == DiscoveryLevels.Owned,
                    HasCrew = HasCrew(pv),
                });
            }
        }

        private static DiscoveryLevels SavedLevel(ProtoVessel pv)
        {
            int state;
            return pv.discoveryInfo != null && int.TryParse(pv.discoveryInfo.GetValue("state"), out state)
                ? (DiscoveryLevels)state
                : DiscoveryLevels.Owned;
        }

        private static bool HasCrew(ProtoVessel pv)
        {
            if (pv == null)
            {
                return false;
            }
            foreach (ProtoPartSnapshot part in pv.protoPartSnapshots)
            {
                if (part.protoCrewNames.Count > 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Отображение 17 игровых типов в короткий список домена. Всё, чего в
        /// списке не бывает, - <c>Other</c>: мусор, флаги, выброшенные детали,
        /// наземная наука и <c>Unknown</c>.
        /// </summary>
        public static CraftKind Kind(Vessel v)
        {
            return Kind(v.vesselType, v.vesselType == VesselType.SpaceObject && Tracked(v));
        }

        private static CraftKind Kind(VesselType type, bool tracked)
        {
            switch (type)
            {
                case VesselType.Probe: return CraftKind.Probe;
                case VesselType.Relay: return CraftKind.Relay;
                case VesselType.Ship: return CraftKind.Ship;
                case VesselType.Plane: return CraftKind.Plane;
                case VesselType.Station: return CraftKind.Station;
                case VesselType.Base: return CraftKind.Base;
                case VesselType.Rover: return CraftKind.Rover;
                case VesselType.Lander: return CraftKind.Lander;
                case VesselType.EVA: return CraftKind.Eva;
                case VesselType.SpaceObject:
                    return tracked ? CraftKind.SpaceObject : CraftKind.Other;
                default:
                    return CraftKind.Other;
            }
        }

        /// <summary>
        /// Отслеживается ли астероид: известна ли его орбита. Неотслеживаемый
        /// знает о себе только «где-то есть» (<c>Presence</c>), отслеживаемый -
        /// всё, кроме владения (<c>Unowned</c> = 29).
        /// </summary>
        private static bool Tracked(Vessel v)
        {
            DiscoveryInfo info = v.DiscoveryInfo;
            return info != null && info.HaveKnowledgeAbout(DiscoveryLevels.StateVectors);
        }

        /// <summary>
        /// Можно ли взять под управление. Ровно та проверка, которой игра сама
        /// отказывает в <c>SpaceTracking.FlyVessel</c> и
        /// <c>FlightGlobals.setActiveVessel</c>: уровень знания - <c>Owned</c>.
        /// </summary>
        public static bool CanFly(Vessel v)
        {
            DiscoveryInfo info = v.DiscoveryInfo;
            return info != null && info.Level == DiscoveryLevels.Owned;
        }

        /// <summary>
        /// Тело, у которого судно сейчас. <c>mainBody</c> у выгруженного судна
        /// берётся из его орбиты; если её почему-то нет, - из снимка орбиты в
        /// сохранении, иначе судно выпало бы из списка без объяснений.
        /// </summary>
        private static CelestialBody BodyOf(Vessel v)
        {
            if (v.mainBody != null)
            {
                return v.mainBody;
            }

            if (v.protoVessel != null && v.protoVessel.orbitSnapShot != null)
            {
                int index = v.protoVessel.orbitSnapShot.ReferenceBodyIndex;
                List<CelestialBody> bodies = Ready ? FlightGlobals.Bodies : null;
                if (bodies != null && index >= 0 && index < bodies.Count)
                {
                    return bodies[index];
                }
            }
            return null;
        }

        /// <summary>Тела системы для порядка вкладок и отступов в колонке.</summary>
        public static List<BodyNode> Bodies()
        {
            var result = new List<BodyNode>();
            List<CelestialBody> bodies = Ready ? FlightGlobals.Bodies : null;
            if (bodies == null)
            {
                return result;
            }

            foreach (CelestialBody body in bodies)
            {
                if (body == null)
                {
                    continue;
                }

                CelestialBody parent = body.referenceBody;
                result.Add(new BodyNode
                {
                    Id = body.bodyName,
                    // Светило ссылается само на себя. Для домена это отсутствие
                    // родителя - иначе BodyOrder не нашёл бы корня и выбросил
                    // светило вместе со всей системой (так было в первом
                    // плагине, см. KspBody.ParentId).
                    ParentId = parent == null || parent == body ? null : parent.bodyName,
                    // У светила орбиты нет вовсе.
                    SemiMajorAxis = body.orbit != null ? body.orbit.semiMajorAxis : 0.0,
                });
            }
            return result;
        }

        /// <summary>
        /// Отображаемые имена тел: внутреннее имя → то, что видит игрок.
        /// <para>
        /// Локализованное имя игры берётся, только пока язык окна совпадает с
        /// языком игры. Игра переводит названия на СВОЙ язык и переключателю
        /// окна не подчиняется: при русской игре и английском окне «Кербин»
        /// так и остался бы Кербином. Когда языки разошлись - внутреннее имя;
        /// сообщество на всех языках пишет Mun и Minmus латиницей.
        /// </para>
        /// </summary>
        public static Dictionary<string, string> BodyNames()
        {
            var result = new Dictionary<string, string>();
            List<CelestialBody> bodies = Ready ? FlightGlobals.Bodies : null;
            if (bodies == null)
            {
                return result;
            }

            bool localized = Strings.GameLanguageMatches;
            foreach (CelestialBody body in bodies)
            {
                if (body == null)
                {
                    continue;
                }

                string name = body.bodyName;
                if (localized && !string.IsNullOrEmpty(body.displayName))
                {
                    // Игра добавляет к названию суффикс склонения вида «^N».
                    string display = body.displayName;
                    int marker = display.IndexOf('^');
                    name = marker > 0 ? display.Substring(0, marker) : display;
                }
                // Светило - Кербол, а не «Солнце» игры, см. StarName.
                result[body.bodyName] = StarName.IsStockSun(body) ? StarName.Name : name;
            }
            return result;
        }
    }
}
