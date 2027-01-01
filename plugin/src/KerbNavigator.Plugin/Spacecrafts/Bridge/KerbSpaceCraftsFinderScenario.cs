using System.Collections.Generic;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Domain.Spacecrafts;

namespace KerbNavigator.Spacecrafts.Bridge
{
    /// <summary>
    /// Данные мода в файле сохранения: избранные и скрытые аппараты, избранные контракты, настройка
    /// туров, посещённые тела.
    /// <para>
    /// ИМЯ КЛАССА СТАНОВИТСЯ ИМЕНЕМ УЗЛА в сохранении
    /// (<c>SCENARIO { name = KerbSpaceCraftsFinderScenario }</c>).
    /// Переименование стёрло бы избранное у всех игроков. Поэтому и имя дано
    /// по моду, а не «Favorites»: если появятся другие данные на сохранение,
    /// они лягут сюда же, и переименовывать ничего не придётся.
    /// </para>
    /// <para>
    /// Сценарный модуль, а не VesselModule: нужен список, который читается
    /// целиком и сразу, а не флаг, за которым пришлось бы обходить все суда.
    /// Избранное и скрытые свои у каждого сохранения.
    /// </para>
    /// <para>
    /// Сцены - те же, где есть окно. В редакторе модуль не создаётся, но его
    /// узел в сохранении игра оставляет нетронутым. Трогаем его там только мы -
    /// отметки «Посещено» (2026-11-01, см. ниже).
    /// </para>
    /// <para>
    /// Здесь же - настройка «туристы только в системе родной планеты»
    /// (2026-10-30, см. <see cref="Tours.TourFilter"/>): правило карьеры, и
    /// в другой карьере оно своё.
    /// </para>
    /// <para>
    /// И отметки «Посещено» у тел (2026-10-30, ставит Kerb Atlas):
    /// <c>visitedCrew = Duna</c>,
    /// <c>visitedRover</c>, <c>visitedProbe</c> - по ключу на значок (с
    /// 2026-11-01; прежняя галочка писала <c>visited</c>), внутренними
    /// именами тел, не переводными. В ангаре модуля нет - там отметки
    /// читаются из записи игры о нём (<see cref="Saved"/>) и с 2026-11-01
    /// пишутся в неё же (<see cref="WriteVisited"/>), см.
    /// <see cref="Atlas.Visited"/>.
    /// </para>
    /// </summary>
    [KSPScenario(ScenarioCreationOptions.AddToAllGames,
        new[] { GameScenes.SPACECENTER, GameScenes.FLIGHT, GameScenes.TRACKSTATION, GameScenes.EDITOR })]
    public class KerbSpaceCraftsFinderScenario : ScenarioModule
    {
        private const string FavoriteKey = "favorite";
        private const string HiddenKey = "hidden";
        private const string ContractKey = "favoriteContract";
        private const string HomeToursKey = "homeTours";

        /// <summary>
        /// Ключ прежней галочки «Посещено» (2026-10-30): отметка была одна на
        /// тело. С 2026-11-01 значков три, и при чтении она становится значком
        /// космонавта; пишутся уже ключи видов (<see cref="VisitedKey"/>), а
        /// этот снимается.
        /// </summary>
        private const string LegacyVisitedKey = "visited";

        /// <summary>Модуль текущей сцены. <c>null</c> - сохранение ещё не загружено.</summary>
        public static KerbSpaceCraftsFinderScenario Instance { get; private set; }

        public readonly VesselMarks Favorites = new VesselMarks();

        /// <summary>Скрытые из списка аппараты (глаз в строке, 2026-10-27).</summary>
        public readonly VesselMarks Hidden = new VesselMarks();

        /// <summary>
        /// Контракты со звёздочкой (2027-01-01), по Guid. Не вычищаются: законченные игра держит в архиве, а чистка
        /// до загрузки списка контрактов стёрла бы все отметки разом.
        /// </summary>
        public readonly VesselMarks FavoriteContracts = new VesselMarks();

        /// <summary>Туристы только в системе родной планеты. По умолчанию выключено: игра как была.</summary>
        public bool HomeTours;

        /// <summary>
        /// Тела, отмеченные в Kerb Atlas как посещённые (2026-10-30): значки в
        /// колонке тел - космонавт, ровер, зонд, с 2026-11-01; до того - галочка.
        /// </summary>
        public readonly VisitedBodies Visited = new VisitedBodies();

        public override void OnAwake()
        {
            base.OnAwake();
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            Favorites.Load(node != null ? node.GetValues(FavoriteKey) : null);
            Hidden.Load(node != null ? node.GetValues(HiddenKey) : null);
            FavoriteContracts.Load(node != null ? node.GetValues(ContractKey) : null);

            bool homeTours;
            HomeTours = node != null && bool.TryParse(node.GetValue(HomeToursKey), out homeTours) && homeTours;

            ReadVisited(node, Visited);
        }

        public override void OnSave(ConfigNode node)
        {
            base.OnSave(node);
            if (node == null)
            {
                return;
            }

            // Отметки об исчезнувших судах вычищаются здесь, по живому списку.
            // Пустой список - не повод чистить: при пустом FlightGlobals.Vessels
            // (сцена ещё не догрузилась) иначе стёрлось бы всё избранное разом.
            // А в сохранении, где судов действительно нет, и чистить нечего.
            List<Vessel> vessels = VesselScan.Ready ? FlightGlobals.Vessels : null;
            // В цехе и ангаре (модуль есть там с 2026-12-22) объектов аппаратов нет - не чистить.
            if (!HighLogic.LoadedSceneIsEditor && vessels != null && vessels.Count > 0)
            {
                var alive = new List<string>(vessels.Count);
                foreach (Vessel v in vessels)
                {
                    if (v != null)
                    {
                        alive.Add(v.id.ToString());
                    }
                }
                Favorites.Prune(alive);
                Hidden.Prune(alive);
            }

            foreach (string id in Favorites.Save())
            {
                node.AddValue(FavoriteKey, id);
            }
            foreach (string id in Hidden.Save())
            {
                node.AddValue(HiddenKey, id);
            }
            foreach (string id in FavoriteContracts.Save())
            {
                node.AddValue(ContractKey, id);
            }
            node.AddValue(HomeToursKey, HomeTours);

            // Отметки тел не вычищаются, в отличие от отметок аппаратов: тело
            // убирает планетный пак, а его могут вернуть (см. VisitedBodies).
            WriteVisited(node, Visited);
        }

        /// <summary>
        /// Отметки «Посещено» из узла модуля - и при загрузке, и из записи
        /// игры (<see cref="Saved"/>). Узла нет - не посещено ничего. Отметки
        /// прежней галочки (<see cref="LegacyVisitedKey"/>) - значком
        /// космонавта: чем тело посещено, галочка не говорила, а первым в
        /// строке автор назвал космонавта.
        /// </summary>
        public static void ReadVisited(ConfigNode node, VisitedBodies into)
        {
            foreach (Visit kind in VisitedBodies.Kinds)
            {
                var ids = new List<string>();
                AddValues(ids, node, VisitedKey(kind));
                if (kind == Visit.Crew)
                {
                    AddValues(ids, node, LegacyVisitedKey);
                }
                into.Load(kind, ids);
            }
        }

        /// <summary>
        /// Отметки «Посещено» - в узел модуля: при сохранении модуля и, в
        /// ангаре, в запись игры о нём (2026-11-01). Прежние значения
        /// снимаются, и прежней галочки тоже: <c>RemoveValues</c> сравнивает
        /// имя целиком, хоть его параметр и назван <c>startsWith</c>, - сверено
        /// инспектором; <c>visited</c> не снимет <c>visitedCrew</c>.
        /// </summary>
        public static void WriteVisited(ConfigNode node, VisitedBodies from)
        {
            node.RemoveValues(LegacyVisitedKey);
            foreach (Visit kind in VisitedBodies.Kinds)
            {
                string key = VisitedKey(kind);
                node.RemoveValues(key);
                foreach (string id in from.Save(kind))
                {
                    node.AddValue(key, id);
                }
            }
        }

        /// <summary>Ключ отметок одного вида: <c>visitedCrew = Duna</c>.</summary>
        private static string VisitedKey(Visit kind)
        {
            switch (kind)
            {
                case Visit.Crew:
                    return "visitedCrew";
                case Visit.Rover:
                    return "visitedRover";
                default:
                    return "visitedProbe";
            }
        }

        /// <summary>Значения ключа из узла - к списку. Узла или значений нет - ничего.</summary>
        private static void AddValues(List<string> into, ConfigNode node, string key)
        {
            string[] values = node != null ? node.GetValues(key) : null;
            if (values != null)
            {
                into.AddRange(values);
            }
        }

        /// <summary>
        /// Запись игры о модуле - узел из <c>HighLogic.CurrentGame.scenarios</c>;
        /// <c>null</c>, если записи нет. Нужна там, где самого модуля нет, - в
        /// ангаре. Перед входом туда игра сохраняет «persistent»
        /// (<c>VehicleAssemblyBuilding.OnClicked</c>,
        /// <c>SpacePlaneHangarBuilding.OnClicked</c>,
        /// <c>FlightDriver.ReturnToEditor</c>), и <c>Game.Updated</c> при этом
        /// переписывает записи живых модулей (<c>GetUpdatedProtoModules</c>), а
        /// ангар загружает игру из этого файла (<c>EditorDriver.Start</c> →
        /// <c>GamePersistence.LoadGame</c> → <c>Game.Load</c>) - сверено
        /// инспектором.
        /// <para>
        /// Узел - сама запись (<c>GetData</c> отдаёт поле
        /// <c>moduleValues</c>), а её список - тот же, что у
        /// <c>ScenarioRunner</c> (<c>Game.Load</c> →
        /// <c>SetProtoModules</c>). Правка узла в ангаре поэтому уходит в файл
        /// при первом же сохранении игры: <c>Game.Updated</c> заменяет записи
        /// только живых модулей, а записи без модуля пишет как есть
        /// (<c>ProtoScenarioModule.Save</c> → <c>moduleValues.CopyTo</c>).
        /// </para>
        /// </summary>
        public static ConfigNode Saved()
        {
            Game game = HighLogic.CurrentGame;
            if (game == null || game.scenarios == null)
            {
                return null;
            }

            // Узел в сохранении игра называет коротким именем класса - см. выше.
            string name = typeof(KerbSpaceCraftsFinderScenario).Name;
            foreach (ProtoScenarioModule proto in game.scenarios)
            {
                if (proto != null && proto.moduleName == name)
                {
                    return proto.GetData();
                }
            }
            return null;
        }
    }
}
