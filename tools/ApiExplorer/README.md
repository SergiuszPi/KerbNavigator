# ApiExplorer

Инспектор API Kerbal Space Program. Читает метаданные сборок игры **без их
исполнения** и печатает типы, поля, свойства и методы. Перенесён из
KerbPathFinder, где окупился десятки раз.

Официальной документации у игры нет, справочники в сети устаревшие, а память
про API KSP врёт уверенно и правдоподобно. Истина - `Assembly-CSharp.dll` на
диске. Каждое поле игры, которое использует плагин, сначала смотрится здесь.

## Как пользоваться

```bash
dotnet run --project tools/ApiExplorer -- Vessel ProtoVessel
```

Отфильтровать нужное - грепом:

```bash
dotnet run --project tools/ApiExplorer -- Vessel | grep -i crew
```

Чужой мод - ключом `--asm`, зависимости подхватятся из его же папки:

```bash
dotnet run --project tools/ApiExplorer -- --asm "<путь>\SomeMod.dll" SomeType
```

**Проверка имени перед тем, как назвать им свой класс.** Типы KSP лежат в
глобальном пространстве имён, и компилятор молча подставит чужой. Ответ
`НЕ НАЙДЕН` - имя свободно. То же касается пространств имён: своё
`…Game` затенило бы игровой тип `Game`.

Закрытые члены - ключом `--private`. Обработчики кнопок игры обычно
закрытые, а именно в них видно, как игра сама делает то, что нужно повторить:

```bash
dotnet run --project tools/ApiExplorer -- --private SpaceTracking
```

У констант печатается значение (`OVERWRITE = 0`), у типа - атрибуты
(`[KSPScenario(3198, [7, 8, 5, 6])]`): по ним видно, в каких сценах живёт
модуль игры.

## Тело метода: `--calls` и `--callers`

Метаданные говорят, ЧТО у игры есть, а поведение - в телах методов. Инспектор
разбирает IL без исполнения:

```bash
dotnet run --project tools/ApiExplorer -- --calls SpaceTracking.FlyVessel
dotnet run --project tools/ApiExplorer -- --callers FlightState.Load
```

`--calls` печатает, что метод вызывает, какие поля читает и пишет, какие
строки и числовые константы - целые и дробные - кладёт на стек. Повторы
схлопываются; `--raw` показывает последовательность как есть - например,
чтобы увидеть, что именно передаётся в `Object.DestroyImmediate`. Константы важны: перед
`HighLogic.LoadScene(GameScenes)` на стеке именно число, и только по нему
видно, какая сцена. `--callers` ищет по всей сборке методы, обращающиеся к
члену.

Так за минуту выяснилось то, на что иначе ушёл бы перезапуск игры:
`GoToAndFocusVessel` грузит центр отслеживания, а не полёт; лететь сажает
закрытый `FlyVessel`; суда в центре управления живые.

## Путь к игре

Берётся из переменной окружения `KSPRoot` - той же, что у сборки плагина.
Без неё - стандартный путь Steam.

## Что уже подтверждено для этого плагина

| Что | Результат |
|---|---|
| `FlightGlobals` | `Vessels`, `VesselsLoaded`, `VesselsUnloaded` - `List<Vessel>`; `FindVessel(Guid)`, `SetActiveVessel(Vessel) -> bool` |
| `Vessel` | `id` (Guid), `vesselName`, `vesselType`, `mainBody`, `situation`, `loaded`, `protoVessel`, `DiscoveryInfo`, `missionTime`, `CurrentControlLevel`, `Connection`, `VesselDeltaV`, `GetCrewCount()`, `GetDisplayName()` |
| `VesselType` | 17 значений: `Base, Debris, DeployedGroundPart, DeployedScienceController, DeployedSciencePart, DroppedPart, EVA, Flag, Lander, Plane, Probe, Relay, Rover, Ship, SpaceObject, Station, Unknown` |
| `Vessel.Situations` | `LANDED, SPLASHED, PRELAUNCH, FLYING, SUB_ORBITAL, ORBITING, ESCAPING, DOCKED` |
| `Vessel.ControlLevel` | `NONE, PARTIAL_UNMANNED, PARTIAL_MANNED, FULL` |
| `ProtoVessel` | `protoPartSnapshots`, `GetVesselCrew()`, `vesselType`, `situation`, `landedAt`, `missionTime` |
| `ProtoPartSnapshot` | `mass` (сухая), `resources`, `modules`, `partInfo` → `AvailablePart.partPrefab` |
| `ProtoPartResourceSnapshot` | `resourceName`, `amount`, `maxAmount`, `flowState`, `definition` → `PartResourceDefinition.density` |
| `ModuleEngines` | `atmosphereCurve` (`FloatCurve.Evaluate(float)`), `maxThrust`, `thrustPercentage`, `propellants` |
| `Propellant` | `name`, `ratio`, `ignoreForIsp` |
| `PhysicsGlobals.GravitationalAcceleration` | `static double` - им игра переводит Isp в скорость истечения |
| `VesselDeltaV` | `IsReady`, `TotalDeltaVVac`; `Create(Vessel)` есть, но у выгруженного судна нет деталей - считать ему не из чего |
| `SpaceTracking.GoToAndFocusVessel(Vessel)` | **Не «Полёт».** `ClearToSave`, сохранение, затем `LoadScene(8)` - грузит центр отслеживания и выделяет там судно |
| `SpaceTracking.FlyVessel(Vessel)` (private) | Настоящий «Полёт»: проверка `DiscoveryInfo.Level == Owned`, `SaveGame("persistent", …, OVERWRITE)`, `FlightDriver.StartAndFocusVessel("persistent", FlightGlobals.Vessels.IndexOf(v))` |
| `FlightGlobals.SetActiveVessel(Vessel)` | В полёте: `ClearToSave` и владение с сообщением о причине; загруженное - переключает на месте, далёкое - сохраняет и `StartAndFocusVessel` |
| `FlightGlobals.ClearToSave()` | `ClearToSaveStatus`: `CLEAR, NOT_IN_ATMOSPHERE, NOT_UNDER_ACCELERATION, NOT_WHILE_ABOUT_TO_CRASH, NOT_WHILE_MOVING_OVER_SURFACE, NOT_WHILE_ON_A_LADDER, NOT_WHILE_THROTTLED_UP, ORBIT_EVENT_IMMINENT` |
| `DiscoveryLevels` | `None=0, Presence=1, Name=4, StateVectors=8, Appearance=16, Unowned=29, Owned=-1`; отслеживаемый астероид - `Unowned` |
| Суда в центре управления | Есть: `SpaceCenterMain.Start` → `Game.Load` → `FlightState.Load` → `ProtoVessel.Load` |
| `CommNet.CommNetScenario` | `[KSPScenario(3198, [7, 8, 5, 6])]` - полёт, отслеживание, центр управления, редактор; `static CommNetEnabled` |
| `CommNet.CommNetVessel` | `IsConnected`, `SignalStrength`, `ControlState` - флаги `CommNet.VesselControlState`: `Probe=2, Kerbal=4, Partial=8, Full=16` |
| `PopupDialog.SpawnPopupDialog(...)` | `(Vector2, Vector2, MultiOptionDialog, bool, UISkinDef, bool, string)`; скин - `UISkinManager.defaultSkin` |
| `KSPUtil.PrintDateDeltaCompact(double, bool, bool, bool)` | Время по календарю игры - кербинскому или земному, как в настройках |
| `SpaceTracking.OnVesselDeleteConfirm` (private) | «Уничтожить»: `onVesselTerminated.Fire(protoVessel)`, экипажу `StartRespawnPeriod(-1)`, `DestroyImmediate(vessel.gameObject)`, `SaveGame("persistent")` |
| `SpaceTracking.BtnOnClick_DeleteSelectedVessel` (private) | Диалоги: свой аппарат - `#autoLOC_5050048` / `481625` / `481626` / `481627`; чужой объект - «прекратить слежение» `#autoLOC_5050047` / `481619` / `481620` / `481621` |
| `SpaceTracking.StopTrackingObject(Vessel)` | Статический: снимает с уровня знания бит орбиты (`Level & -9`) |
| `SpaceTracking.FlyButton`, `DeleteButton`, `RecoverButton` | Открытые поля `UnityEngine.UI.Button`; значки - в ресурсах сцены центра отслеживания; `SpaceTracking.Instance` - статический |
| `UnityEngine.UI.Selectable` (`--asm …/UnityEngine.UI.dll`) | `transition` (`None, ColorTint, SpriteSwap, Animation`), `colors`, `spriteState`, `targetGraphic` |
| `UnityEngine.UI.Image` | `sprite`, `type` (`Simple, Sliced, Tiled, Filled`), `preserveAspect`, `pixelsPerUnit` = `sprite.pixelsPerUnit / canvas.referencePixelsPerUnit`, `pixelsPerUnitMultiplier` |
| `Sprite` | `textureRect` (бросает у плотной упаковки), `rect`, `uv`, `border` (лево, низ, право, верх), `packed`, `pixelsPerUnit` |
| `Graphics.Blit(src, dest, scale, offset)` | Копия участка текстуры в `RenderTexture`; `ImageConversion.EncodeToPNG` / `LoadImage` - PNG |
| `SpaceTracking.onVesselDestroyed` (private) | Сам снимает выделение, метку на карте и перестраивает список, если судно уничтожил кто-то другой |
| `ProtoCrewMember.StartRespawnPeriod(double)` | Срок из `Difficulty.RespawnTimer`, затем `SetTimeForRespawn` → статус `Missing` (3) |
| `Vessel.OnDestroy` | `FlightGlobals.RemoveVessel`, `mapObject.Terminate()` - убирает и метку с карты |
| `Vessel.Die` | В полёте: `onVesselWillDestroy`, **снимает цель**, если умирает она, затем `DestroyVesselComponents` |
| `FlightGlobals.Vessels`, `Bodies` | Голое `fetch.vessels` без проверки: при `fetch == null` - NullReferenceException |
| `Vessel.RenameVessel()` | Открытый: игровой диалог переименования; тип выводит по деталям или по снимкам деталей у выгруженного |
| `KSP.UI.Screens.VesselRenameDialog.Spawn(Vessel, Callback<string, VesselType>, Callback, bool, VesselType)` | Заготовка - `AssetBase.GetPrefab("VesselRenameDialog")`, холст - `UIMasterController.dialogCanvas` |
| `Vessel.onVesselRenameAccept` (private) | `IsValidVesselName`, `vesselName`, `vesselType`, `vesselNamedBy.vesselNaming`, `onVesselRename` |
| `Vessel.BackupVessel` | У выгруженного судна переносит `vesselName`, `vesselType`, орбиту, `discoveryInfo` в снимок; у загруженного - новый `ProtoVessel` |
| `PlanetariumCamera.fetch.SetTarget(...)` | Наведение камеры карты без смены сцены |
| `KSPScenario` | Атрибут, `ctor(ScenarioCreationOptions, GameScenes[])` - для данных на сохранение |
| `GameScenes` | `SPACECENTER=5, EDITOR=6, FLIGHT=7, TRACKSTATION=8`; `EDITOR` - и Сборочный цех, и ангар; карта - не сцена, а режим `FLIGHT` |
| `LoadingBufferMask` | Заставка между сценами. Открытые `camera`, `loadingObject`, `loadingFrames` (75 в конструкторе); экземпляр - закрытое статическое `Instance`. `Show`/`Hide` включают и выключают камеру и картинку вместе, заодно `UIMasterController.HideUI`/`ShowUI` |
| `LoadingBufferMask.ShowDuration` (корутина) | Гасит заставку не раньше `loadingFrames` кадров после загрузки сцены; в полёте - ещё и когда `ActiveVessel` загружен и не `packed`. `FlightDriver.Start` зажигает её заново |
| `HighLogic.LoadScene(GameScenes)` | `SetLoadSceneEventsAndFlags`: `onGameSceneLoadRequested`, `onGameSceneSwitchRequested`, строка «Scene Change : From … to …» в `KSP.log`; затем `bufferedLoad` |
| `HighLogic.FireLoadedEventGUIReady` (корутина) | Один кадр ожидания, затем `onLevelWasLoadedGUIReady` - заставка в этот момент ещё на экране |
| `FlightGlobals.ready` | `true` ставит только `FixedUpdate` - в первом же тике с `activeVessel`, затем `OnFlightGlobalsReady`; `false` - `Awake`, `OnSceneChange`, `setActiveVessel` |
| `FlightGlobals.SetVesselTarget(ITargetable, bool)` | Первым делом `InputLockManager.IsUnlocked` - без `overrideInputLock = true` над окном мода молча не работает; затем `_vesselTarget`, режим цели по знанию, `orbitTargeter.SetTarget`, сообщение на экране. Тело аппарата **не** запрещает |
| `SetAsTarget` (`KSP.UI.Screens.Mapview.MapContextMenuOptions`) | Пункт карты «Назначить целью»: создаёт его `OrbitTargeter.SetMenuMode` по щелчку на орбите, цель - `OrbitDriver.Targetable`. `CheckAvailable` у тела - всегда `true`, у судна - знание `StateVectors` |
| `OrbitDriver.Targetable` | `vessel`, если есть, иначе `celestialBody`: карта ставит целью само тело - `VesselTarget as CelestialBody` |
| `FlightGlobals.UpdateInformation`, `OrbitTargeter.DropInvalidTargets` | `SetVesselTarget(null)`, если цель - тело аппарата или тело выше него (`currentMainBody.HasParent(тело)`). Второй пишет в лог «Dropping target because it is the current main body» / «… a parent of the current main body», первый снимает молча |
| `CelestialBody.HasParent(CelestialBody)` | Рекурсивно вверх по `referenceBody` - любой предок, не только прямой |
| `FlightGlobals.GetBodyByName(string)` | Статический: тело по внутреннему имени `bodyName` |
| `CelestialBody` для справки | `Radius` (экваториальный, м), `gravParameter`, `atmosphere`, `atmosphereDepth`, `atmospherePressureSeaLevel` (кПа), `atmosphereContainsOxygen`, `hasSolidSurface`, `pqsController`, `minOrbitalDistance` |
| `KSP.UI.Screens.KbApp_PlanetParameters` | Панель тела в игре: «экваториальный радиус» (`#autoLOC_462417`) - `Radius` в метрах, «высота атмосферы» (`#autoLOC_462453`) - `atmosphereDepth`; давление - через `PhysicsGlobals.KpaToAtmospheres` |
| `FinePrint.Utilities.CelestialUtilities.GetMinimumOrbitalDistance(body, margin)` | Из `CelestialBody.SetupConstants` в `minOrbitalDistance`: у светила - по нагреву, иначе атмосфера либо `GetHighestPeak` и `GetNextTimeWarp` - границы ускорения времени. Для «низкой орбиты» не взята |
| `CelestialUtilities.GetHighestPeak(body)` | Через отражение читает поля `deformity`, `heightMapDeformity`, `heightMapOffset` модов PQS |
| `PQS.radiusMax` | Наибольший радиус рельефа; минус `Radius` - высшая точка с запасом (Кербин 8735 м при 6764). Нет PQS - нет поверхности: Jool, Sun, Sarnus |
