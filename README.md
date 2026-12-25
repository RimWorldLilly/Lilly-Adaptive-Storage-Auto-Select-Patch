# Lilly - Adaptive Storage Auto Select Patch

A standalone RimWorld 1.7 compatibility patch for [Adaptive Storage - Global Settings](https://github.com/RimWorldLilly/Adaptive-Storage---Global-Settings) by NuanKi.

Adds an **자동으로 모두 선택** option above each storage building's **Storage defaults** item filter.

## Features

- The setting is stored independently for each storage building definition.
- Enabling the option initially selects all items that RimWorld considers storable, matching the vanilla filter's Allow all behavior.
- After Adaptive Storage - Global Settings reapplies its saved filters, and after definition reloads, the patch compares the current storable ThingDef names with the last committed snapshot.
- Only newly introduced storable definitions are selected. Existing manual exclusions are preserved.
- Removed definitions are removed from the snapshot. If the same definition is added again later, it is treated as new and selected.
- Changes made in a building's filter editor are committed only when the user applies the building settings. Cancelling the editor does not consume the newly introduced definitions.
- The global building filter and unrelated RimWorld filter windows are not changed.

The original mod is a required dependency. This patch does not include, replace, or modify the original mod's DLL.

## Installation

1. Install **Adaptive Storage - Global Settings** and its dependencies.
2. Install this patch as a separate mod.
3. Enable the patch after the original mod in the mod list.

## Build

Run `Build.bat` from this repository's root. The script assumes the repository is installed under `RimWorld\Mods` and locates:

- `Assembly-CSharp.dll` in the RimWorld installation root.
- Harmony 3.0 in `workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll`.

Set `RIMWORLD_DIR` or `HARMONY_DLL` before running the batch file to override those paths.

The project targets .NET 10 for RimWorld 1.7. It intentionally does not reference `UnityEngine.CoreModule.dll`; the patch accesses the original filter drawer's Rect and checkbox API through reflection.

## Attribution and license

The original mod and its implementation are by **NuanKi**. This repository contains a separate RimWorldLilly Harmony patch. The upstream repository does not declare a license; this patch does not claim or change the upstream license.
