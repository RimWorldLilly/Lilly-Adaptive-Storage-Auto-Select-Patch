[AI 작업 가이드](AI_WORK_GUIDE.md) | [공통 개발 지침](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)

# Lilly - Adaptive Storage Auto Select Patch

A standalone RimWorld 1.7 compatibility patch for [Adaptive Storage - Global Settings](https://github.com/RimWorldLilly/Adaptive-Storage---Global-Settings) by NuanKi.

Adds an **자동으로 모두 선택** option above each storage building's **Storage defaults** item filter.

## Features

- The setting is stored independently for each storage building definition.
- Enabling the option initially selects all items that RimWorld considers storable, matching the vanilla filter's Allow all behavior.
- After Adaptive Storage - Global Settings reapplies its saved filters, and after definition reloads, the patch compares the current storable ThingDef names with the last committed snapshot.
- Only newly introduced storable definitions are selected. Existing manual exclusions are preserved.
- Removed definitions are removed from the snapshot. If the same definition is added again later, it is treated as new and selected.
- Snapshot item names are Base64-encoded with XML-safe separators before being written through RimWorld Scribe, avoiding invalid XML control characters.
- Changes made in a building's filter editor are committed only when the user applies the building settings. Cancelling the editor does not consume the newly introduced definitions.
- The global building filter and unrelated RimWorld filter windows are not changed.

## Settings persistence

The per-storage enablement list and known-item snapshots are added to the original mod settings Scribe lifecycle. Snapshot entries use a versioned Base64 representation because XML 1.0 does not permit control characters such as U+001F in text nodes. The actual storage filter override remains in Adaptive Storage - Global Settings' existing `filterOverrides` data.

The original mod is a required dependency. This patch does not include, replace, or modify the original mod's DLL.

## Installation

1. Install **Adaptive Storage - Global Settings** and its dependencies.
2. Install this patch as a separate mod.
3. Enable the patch after the original mod in the mod list.

## Build

The project targets .NET SDK 10 and RimWorld 1.7.

For a local build, run `Build.bat` from the repository root. By default, the script assumes the repository is installed under `RimWorld\\Mods` and locates:

- `Assembly-CSharp.dll` in the RimWorld installation root.
- `UnityStubs.dll` in the RimWorld installation root.
- Harmony 3.0 at `workshop\\content\\294100\\2009463077\\1.7\\Assemblies\\0Harmony.dll`.

Set `RIMWORLD_DIR` or `HARMONY_DLL` before running the batch file to override those paths.

GitHub Actions uses the three reference assemblies from [RimWorldModBase/dll](https://github.com/RimWorldLilly/RimWorldModBase/tree/master/dll), performs a Release build on Windows with .NET SDK 10, verifies the output, and commits only `1.7/Assemblies/LillyAdaptiveStorageAutoSelect.dll`. See [build workflow](.github/workflows/build.yml).

The project intentionally does not reference `UnityEngine.CoreModule.dll`; it uses the RimWorld 1.7 `UnityStubs.dll` reference and accesses the original filter drawer's Rect and checkbox API through reflection.

## Attribution and license

The original mod and its implementation are by **NuanKi**. This repository contains a separate RimWorldLilly Harmony patch. The upstream repository does not declare a license; this patch does not claim or change the upstream license.
