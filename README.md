# Kerb.Navigator

A mod for Kerbal Space Program 1.12.5: one window with tabs for planning flights and flying them.
Called Kerb Info until 2026-10-29. Mod page: https://sergiuszpi.github.io/KerbNavigator/

**English** | [Русский](README.ru.md). The interface and in-game help are in 10 languages: English, Russian, Polish,
German, French, Spanish, Italian, Portuguese, Japanese and Chinese.

## Tabs

| Tab | What it does |
|---|---|
| Spacecrafts Finder | A list of your vessels: search, jump to a vessel, cleanup of debris and old saves |
| Maneuvers | Maneuver nodes and their execution; autopilots for ascent, landing, rover, helicopter, airplane (jets), rendezvous and docking (or grabbing with the Klaw) |
| Flights | Two pages: Window Finder - launch windows with a countdown; Path Finder - a delta-v planner, a route between bodies with launch windows taken into account |
| Contracts | Your accepted contracts in one list: reward, full text on click, search and archive |
| Atlas | A body reference: parameters from the game, a description, a "Visited" mark |
| Kerb Mods | Only when the toolbar button of another Kerb mod is hidden in the settings: its window lives here |

Works with the stock system and with planet packs: the numbers for a pack's bodies are computed from your game's data.

## Ask AI

The AI button in the window header builds a question with the numbers from your game (ship, body, route, launch
window). "Copy for AI" only puts that text into the clipboard.

**The mod goes online only when you press a button:** "Ask" next to "Copy for AI", and "Send" on the feedback page
(below). "Ask" sends nothing until you type
your own service address, model and key (section "Your own key") and accept the warning. On each click the mod sends, over HTTPS and only to
the address you typed: your question, the attached data (ship situation, orbit, mass, crew count, stage delta-v and
thrust, part counts and charge, body facts, route and launch window; not the ship name), the model name, and your key.
None of this goes to the mod author, and the mod collects no statistics. The key is kept until you quit the game, or, if you
tick "remember the key", as plain text in `GameData/KerbNavigator/PluginData/ai-settings.txt`.

Other installed mods run with the same rights and can read the AI key, from that file or from memory; no setting prevents
that. Install mods you trust, make a separate key with a spending limit just for this one, and revoke it if in doubt.

## Feedback

"Rate the plugin" and "Report a problem" (in the settings) open a page inside the mod window. "Send" posts it to the
author's Google Form: your rating or description, the mod and game versions, the window
language and, if the box is ticked, this mod's lines and exceptions from the end of `KSP.log` with the Windows user
name removed from paths. "Buy the author a coffee" only opens a page in your browser.

Problem reports are kept for a year at most, then deleted, e-mail copies included. To have yours deleted earlier, open
an issue on GitHub with the date and time you sent it; do not repeat the text there.

## Status

Version 0.9.2, early. The calculations are checked automatically (a console run of the model without the game).
Autopilots do not replace the player's attention: watch the vessel and
save before complex maneuvers.

## Installation

1. Download `KerbNavigator-<version>.zip` from the Assets list on the [Releases](https://github.com/SergiuszPi/KerbNavigator/releases) page.
   GitHub adds "Source code (zip)" and "Source code (tar.gz)" by itself: those are the sources and contain no DLLs.
2. Copy the `GameData/KerbNavigator` folder from the archive into your game's `GameData`.
3. Required: install [HarmonyKSP](https://github.com/KSPModdingLibs/HarmonyKSP) (the `GameData/000_Harmony` folder).
   Put it into `GameData` before the first start.
4. Optional: the Breaking Ground expansion (Squad's official DLC, not a mod). Only the helicopter autopilot needs it,
   because the rotors are its parts; without it the helicopter page says so. The rover, plane and the other tabs
   work without it. The rover's dodging of rocks and other surface objects also needs it.

The mod is also in [CKAN](https://github.com/KSP-CKAN/CKAN): find it by name, install it and get updates there.

If you delete the old `GameData/KerbNavigator` folder before updating by hand, save your own files from `PluginData`
first and put them back afterwards: `settings.cfg` (your settings and your answer to the rating question),
`ai-settings.txt` (your AI key, if you asked the mod to remember it) and `flight-log.csv` (the flight log).

## Building from source

You need the .NET SDK and an installed KSP 1.12.5. Plugin: C# 7.3, net472.

```bash
# game path: the KSPRoot property (plugin/Directory.Build.props) or the KSP.local.props file
dotnet build KerbNavigator.slnx -c Release -p:DeployToKSP=false   # build without deploying
dotnet build KerbNavigator.slnx -c Release                        # build and deploy into GameData
dotnet run --project plugin/tests/KerbNavigator.Checks -c Release # domain checks
```

The project's structure and rules are in `AGENTS.md`, the specification is in `DEVELOPMENT.md`, and the list of
in-game checks is in `plugin/README.md`. These documents are written in Russian. The release archive is built by
`tools/pack-release.sh`.

## Kerb.Igni

A planet mod by the same author: **[Kerb.Igni](https://github.com/SergiuszPi/KerbIgni)**, a small scorching world between
Kerbol and Moho, with lava seas, a giant volcano and a narrow twilight belt where you can live. Its atmosphere is yellow
with sulfur, sulfur vents steam and hiss, and sulfur crystals grow on the ground. It is a separate mod for
Windows with its own requirements; CKAN installs them for you. Kerb.Navigator works without it.

## Support

Bugs and suggestions go to [Issues](https://github.com/SergiuszPi/KerbNavigator/issues). With a bug report, please
attach the `[KerbNavigator]` lines from `KSP.log` in the game folder.

The mod is free. If you find it useful, you can say thanks to the author: [Buy Me a Coffee](https://buymeacoffee.com/sergiuszpi).

## License

[GNU GPL v3.0](LICENSE). Kerbal Space Program is a trademark of its owner; Kerb.Navigator is an unofficial fan mod and is
not affiliated with Squad, Intercept Games or Take-Two.
