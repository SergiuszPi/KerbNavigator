# site - модель маршрута на TypeScript

Бывший сайт KerbPathFinder, планировщика Δv для Kerbal Space Program 1.12.5.
Перенесён в Kerb Navigator 2026-11-11 (`DEVELOPMENT.md` §2). Интерфейса нет:
это доменный слой с проверками и скрипты, которые ведут два файла плагина.

Постановка сайта - [docs/KerbPathFinder.DEVELOPMENT.md](../docs/KerbPathFinder.DEVELOPMENT.md):
поведение в силе, пути в ней старые.

## Что здесь

```
src/data/     факты о телах: сток и Outer Planets Mod, реестр паков
src/domain/   граф перелётов, поиск маршрута, физика прямых переходов
scripts/      генераторы для плагина и сверка с игрой
```

## Первый запуск

`node_modules` не в git. В новой папке или worktree:

```bash
cd site && npm ci
```

## Проверки

```bash
cd site && npm run check
cd site && npm run typecheck
```

`check` - это четыре части: `check:route` печатает маршруты для глаза,
`check:transfer` сверяет калькулятор с общепринятой картой Δv, `check:packs`
проверяет переключение планетных паков, `check:vectors` сверяет маршрут
с `../shared/vectors.json`. На 2026-12-07 все зелёные, у векторов 30 из 30.

## Что пишет в плагин

| Команда | Файл | Откуда |
|---|---|---|
| `npm run gen:vectors` | `../shared/vectors.json` | маршруты `src/domain/route.ts`, их читают и проверки плагина |
| `npm run gen:known` | `../plugin/src/KerbNavigator.Plugin/PathFinder/Game/KnownDeltaV.cs` | стоковые числа `src/data/bodies.ts` |

Перегенерировать только осознанно и смотреть diff глазами (`../shared/README.md`).
Оба генератора 2026-11-11 дают нынешние файлы байт в байт; поменялся код
`KnownDeltaV.cs` - поменять и шаблон в `scripts/gen-known-dv.ts`, иначе
следующий запуск вернёт старый.

## Сверка с игрой

```bash
cd site && npm run compare
cd site && npm run compare -- "путь/к/bodies-truth.json"
```

Без аргумента берётся выгрузка мода из Steam:
`GameData/KerbNavigator/PluginData/bodies-truth.json`. Мод пишет её при
каждом запуске игры.

`npm run gen:opm` печатает набор тел OPM с Δv, посчитанными из физики: таблицу
и JSON. Файлов не пишет.

## Устройство

Доменная логика - **чистые функции**. На вход данные, на выход данные,
проверяется без отрисовки.

```
data/       только числа, ни логики, ни интерфейса
domain/     только структура и расчёт
```

## Visual Studio

Обёртка `KerbPathFinder.Site.esproj` не перенесена: в `KerbNavigator.slnx`
сборка зависела бы от SDK JavaScript из NuGet, а своей сборки у сайта нет,
всё живёт в npm. Открывать папку как есть или в VS Code.
