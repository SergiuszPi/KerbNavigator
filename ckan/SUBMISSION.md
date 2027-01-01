# Заявка в CKAN (KSP-CKAN/NetKAN)

Состояние на 2026-12-10: **принята**, [KSP-CKAN/NetKAN#11968](https://github.com/KSP-CKAN/NetKAN/pull/11968) слит 2026-12-09, мод есть в каталоге CKAN. Новые релизы бот берёт сам.

2026-12-07: выпущен релиз [v0.2.0](https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.2.0) со всеми правками после
0.1.0. Заявку менять не нужно: `$kref` указывает на репозиторий, и бот CKAN берёт последний релиз GitHub сам, после
слияния заявки - каждый новый. В CKAN попадает только релиз с архивом, коммиты в `master` - нет. Новый релиз:
поднять версию в `plugin/Directory.Build.props`, `KerbNavigator.version`, `README.md` и `README.ru.md`, собрать
`tools/pack-release.sh` из чистой копии `master`, тег `v<версия>` и релиз с архивом.

2026-12-08: релиз [v0.3.0](https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.3.0): подвкладка «Вертолёт»,
«Безопасный поворот» длинных станций, ускорение времени не рядом с длинным соседом, быстрее подход стыковки.
2026-12-08: релиз [v0.3.1](https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.3.1): панель режимов SAS
пересобирается сама, если игра оставила её с пустым списком.
2026-12-08: релиз [v0.4.0](https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.4.0): «Посадка где придётся»
сдвигает касание со склона вдоль хода.
2026-12-08: релиз [v0.5.0](https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.5.0): посадка в точку при слабой тяге называет
апоцентр, с которого хватит остановиться; расчёт посадки с воздухом без прежнего запуска на этом теле; «Напомнить»
видна бледной с причиной; «Безопасный поворот» сам - от 50 м.
2026-12-09: релиз [v0.5.1](https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.5.1): «Поддержать автора» не сразу -
блок с 5-го запуска игры, «Больше не показывать» с 10-го, текст над кнопкой мягче; посадка и взлёт: правки 2026-12-08
(сопротивление после устоявшейся тяги, взлёт в плоскость цели без ожидания).
2026-12-09: релиз [v0.6.0](https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.6.0): взлёт с перицентром, апоцентром,
долготой узла и аргументом перицентра (орбиты контрактов вроде «Тундры»), цепочка узлов после скругления; сближение
без ожидания окна на сутки.
2026-12-09: релиз [v0.6.1](https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.6.1): ускорение времени ждёт высоты, если
игра не даёт его низко над телом (взлёт с Мохо).
2026-12-09: релиз [v0.6.2](https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.6.2): «Напомнить» и с «Выполнять все узлы
подряд»; исполнитель останавливает ускорение, которое игра оставила за целью.
2026-12-10: релиз [v0.7.0](https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.7.0): вкладка Contracts, «Спросить ИИ», новый
порядок вкладок, настройки панелью, правки посадки, наклонения и ровера.
2026-12-10: релиз [v0.7.1](https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.7.1): столбец «факт» в Path Finder
считает этап до начала следующего; «Спросить ИИ» берёт тела из вопроса; крупнее шрифт подвкладок Maneuvers.
2026-12-16: релиз [v0.8.0](https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.8.0): автопилоты самолёта и
вертолёта, точки маршрута кликом по местности, выбор окна в Window Finder, исправления.
2026-12-16: релиз [v0.8.1](https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.8.1): кнопки точек и посадки
самолёта на всю ширину окна.
2027-01-01: [KSP-CKAN/NetKAN#12192](https://github.com/KSP-CKAN/NetKAN/pull/12192) добавляет `suggests: KerbIgni`, чтобы CKAN предлагал мод при установке навигатора.

## Что готово

- `ckan/KerbNavigator.netkan` - файл заявки в формате YAML, сверен с правилами ревьюеров NetKAN
  (`.claude/skills/netkan-pr-review` в репозитории NetKAN).
- Релиз [v0.1.0](https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.1.0): архив с `GameData/KerbNavigator/`,
  `KerbNavigator.version` внутри архива (CKAN читает по нему версию и совместимость) и в корне репозитория.
- GitHub определил лицензию как GPL-3.0, CKAN возьмёт её сам.

## Почему файл именно такой

| Поле | Почему |
|---|---|
| YAML, без `spec_version` | Ревьюеры просят YAML, а `spec_version` пишет бот при сборке |
| `$kref` из GitHub | Версия, ссылка на архив, лицензия, репозиторий и баг-трекер берутся из релиза и репозитория |
| `$vref: ksp-avc` | В архиве есть свой `.version`, по нему считается совместимость с KSP (1.12.5) |
| `x_netkan_version_edit` | Тег `v0.1.0` превращается в версию `0.1.0` |
| Нет блока `install` | Идентификатор совпадает с единственной папкой `GameData/KerbNavigator`, установка по умолчанию подходит |
| Нет `license`, `author`, `abstract` | GitHub даёт их сам (ревьюеры не любят повторы) |
| `tags: plugin, control, information` | Из принятого списка: есть DLL, автопилоты, справочные вкладки |
| `depends: Harmony2` | Сначала было `suggests`, потому что без Harmony мод работает (`HarmonyCheck.cs`). 2026-12-09 модератор Phantomical в заявке #11968 сделал его `depends`: Harmony есть почти в любой установке KSP, а пользователь не знает, нужен ли он, и геймплея Harmony не добавляет. Страница мода и README с 2026-12-15 тоже говорят «обязательно» |
| `homepage` | Темы на форуме KSP нет, поэтому домашняя страница - страница мода на GitHub Pages (с 2026-12-04). Поле `repository` модератор убрал как лишнее (адрес репозитория CKAN берёт из GitHub) |

Проверить `netkan.exe` у себя я не смог: его надо скачивать, а запускается он под Mono. Проверку сделает CI в самой
заявке (проверка Inflate).

## Что сделать перед отправкой

1. Убедиться, что на странице Contributors остался только `SergiuszPi` (сейчас API показывает `noreply`).
2. По желанию поправить описание репозитория: CKAN берёт его как краткое описание мода. Сейчас оно начинается с
   «Kerb Navigator: a KSP 1.12.5 mod - …», лучше без названия и без «mod».
3. По желанию завести тему на форуме KSP и указать её в `homepage` (ревьюеры предпочитают форум).

## Отправка

```bash
gh repo fork KSP-CKAN/NetKAN --clone=false
git clone https://github.com/SergiuszPi/NetKAN.git <папка>
cd <папка>
git switch -c add-kerbnavigator
cp <репозиторий>/ckan/KerbNavigator.netkan NetKAN/KerbNavigator.netkan
git add NetKAN/KerbNavigator.netkan
git commit -m "Add Kerb Navigator"
git push -u origin add-kerbnavigator
gh pr create --repo KSP-CKAN/NetKAN --title "Add Kerb Navigator" --body-file <файл с текстом ниже>
```

Файл кладётся в `NetKAN/KerbNavigator.netkan`. Все вклады в NetKAN идут под CC0: это относится к самому файлу
метаданных, а не к моду.

## Текст pull request

```markdown
Adds **Kerb Navigator**, my own mod (I am the owner of the GitHub repository).

- Repository: https://github.com/SergiuszPi/KerbNavigator
- Release: https://github.com/SergiuszPi/KerbNavigator/releases/tag/v0.1.0
- License: GPL-3.0 (detected by GitHub; `LICENSE` is in the repository and in the release ZIP)
- Game: KSP 1.12.5 only. The ZIP ships `GameData/KerbNavigator/KerbNavigator.version`, so `$vref` is used.

What it is: one in-game window with five tabs - spacecraft finder, delta-v route planner, launch windows,
maneuver nodes with autopilots (ascent, landing, rover, rendezvous, docking) and a body atlas.
Interface and help are in 10 languages.

Notes for review:

- `depends: Harmony2` (made `depends` by the moderator in this request): the plugin has a guard (`HarmonyCheck.cs`), but
  Harmony is on nearly every KSP install and adds no gameplay, so it is a hard dependency.
- The main DLL references `0Harmony`, but only inside methods that run when Harmony is present.
- No `install` stanza: the identifier equals the only GameData folder.
- Tags: `plugin` (ships a DLL), `control` (autopilots), `information` (finder, planner, atlas).
- There is no forum thread yet, so `homepage` is the GitHub repository.
```
