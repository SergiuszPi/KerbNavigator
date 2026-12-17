#!/usr/bin/env bash
# Собирает релизный архив KerbNavigator-<версия>.zip для GitHub Releases и CKAN.
#
# Запуск из корня репозитория, в Git Bash. Только из закоммиченного дерева: в DLL зашит
# хеш коммита, а чужие незакоммиченные правки в архив попадать не должны (AGENTS.md, «Выкладка»).
#
# В архив идёт только то, что мод ставит сам: две DLL, файл версии, лицензия и README.
# Значки центра отслеживания (GameData/KerbNavigator/PluginData/icons) мод снимает на компьютере
# игрока с игры Squad; в архив и в репозиторий их класть нельзя.
set -euo pipefail

cd "$(dirname "$0")/.."

if [ -n "$(git status --porcelain)" ]; then
    echo "Есть незакоммиченные правки: релиз собирается только из чистого дерева." >&2
    git status --short >&2
    exit 1
fi

version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' plugin/Directory.Build.props | head -1)
if [ -z "$version" ]; then
    echo "Не нашёл <Version> в plugin/Directory.Build.props." >&2
    exit 1
fi

dotnet build KerbNavigator.slnx -c Release -p:DeployToKSP=false
dotnet run --project plugin/tests/KerbNavigator.Checks -c Release | tail -1

out="plugin/src/KerbNavigator.Plugin/bin/Release/net472"
stage="release/stage"
# 2026-12-17: раньше здесь было rm -rf release, и сборка 0.8.2 стёрла старые архивы, заметки релизов и папку
# netkan-pr. Чистится только промежуточная папка; архив этой версии tar перезапишет сам.
rm -rf "$stage"
mkdir -p "$stage/GameData/KerbNavigator/Plugins"

cp "$out/KerbNavigator.dll" "$out/KerbNavigator.Domain.dll" "$stage/GameData/KerbNavigator/Plugins/"
cp KerbNavigator.version LICENSE README.md "$stage/GameData/KerbNavigator/"

# bsdtar из Windows пишет настоящий zip с прямыми слэшами; tar из Git Bash - нет.
/c/Windows/System32/tar.exe -a -c -f "release/KerbNavigator-$version.zip" -C "$stage" GameData

echo "Готово: release/KerbNavigator-$version.zip"
echo "Коммит: $(git rev-parse --short HEAD). Проверьте хеш в DLL: grep -ac $(git rev-parse --short HEAD) $out/KerbNavigator.dll"
