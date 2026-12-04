# Kerb Navigator

Мод для Kerbal Space Program 1.12.5: одно окно и пять вкладок для планирования полётов и управления ими.
До 2026-10-29 назывался Kerb Info. Страница мода: https://sergiuszpi.github.io/KerbNavigator/

**English:** a Kerbal Space Program 1.12.5 mod with one window and five tabs - a spacecraft finder, a delta-v route
planner, launch windows with a countdown, maneuver nodes with autopilots (ascent, landing, rover, rendezvous and
docking) and a body atlas. The interface and in-game help are in 10 languages: English, Russian, Polish, German,
French, Spanish, Italian, Portuguese, Japanese and Chinese.

## Вкладки

| Вкладка | Что делает |
|---|---|
| Kerb Spacecrafts Finder | Список аппаратов: поиск, переход к аппарату, уборка мусора и старых сохранений |
| Kerb Path Finder | Планировщик Δv: маршрут между телами с учётом пусковых окон |
| Kerb Window Finder | Пусковые окна с обратным отсчётом |
| Kerb Maneuvers | Узлы манёвров и их исполнение; автопилоты взлёта, посадки, ровера, сближения и стыковки |
| Kerb Atlas | Справочник по телам: параметры из игры, описание, отметка «Посещено» |

Работает со стоковой системой и с планетными паками: числа для тел пака считаются по данным вашей игры.

## Состояние

Версия 0.1.0, ранняя. Расчёты проверяются автоматически (консольный прогон модели без игры), но не всё проверено
в самой игре, особенно автопилоты. Список того, что ещё не проверено, - в `DEVELOPMENT.md`, §8. Автопилоты не
заменяют внимания игрока: следите за аппаратом и сохраняйтесь перед сложными манёврами.

## Установка

1. Скачайте `KerbNavigator-<версия>.zip` со страницы [Releases](https://github.com/SergiuszPi/KerbNavigator/releases).
2. Скопируйте папку `GameData/KerbNavigator` из архива в `GameData` вашей игры.
3. Желательно поставьте [HarmonyKSP](https://github.com/KSPModdingLibs/HarmonyKSP) (папка `GameData/000_Harmony`).
   Без него мод работает, но не правит выбор тел для туров: дальние туры просто снимаются с предложения.

Установка через [CKAN](https://github.com/KSP-CKAN/CKAN) - после включения мода в каталог.

## Сборка из исходников

Нужны .NET SDK и установленная KSP 1.12.5. Плагин: C# 7.3, net472.

```bash
# путь к игре: свойство KSPRoot (plugin/Directory.Build.props) или файл KSP.local.props
dotnet build KerbNavigator.slnx -c Release -p:DeployToKSP=false   # сборка без выкладки
dotnet build KerbNavigator.slnx -c Release                        # сборка с выкладкой в GameData
dotnet run --project plugin/tests/KerbNavigator.Checks -c Release # проверки домена
```

Устройство и правила проекта - в `AGENTS.md`, спецификация - в `DEVELOPMENT.md`, список проверок в игре - в
`plugin/README.md`. Релизный архив собирает `tools/pack-release.sh`.

## Поддержка

Ошибки и предложения - в [Issues](https://github.com/SergiuszPi/KerbNavigator/issues). К сообщению об ошибке
приложите строки `[KerbNavigator]` из `KSP.log` в папке игры.

Мод бесплатный. Если он вам пригодился, автору можно сказать спасибо: [Buy Me a Coffee](https://buymeacoffee.com/sergiuszpi).
_English:_ the mod is free; if you find it useful, you can [buy the author a coffee](https://buymeacoffee.com/sergiuszpi).

## Лицензия

[GNU GPL v3.0](LICENSE). Kerbal Space Program - товарный знак правообладателя; Kerb Navigator - неофициальный
фанатский мод и не связан с Squad, Intercept Games и Take-Two.
