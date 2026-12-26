# AI Work Guide

## Required reading and project boundaries

1. Read README.md and CHANGELOG.txt before changing this repository.
2. Read the common [RimWorldModBase development rules](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD), plus the relevant `.agents/skills/rimworld-development/SKILL.md` and `.agents/skills/rimworld-build/SKILL.md`.
3. This is a separate patch mod. Never commit patch files to the upstream Adaptive Storage - Global Settings repository.
4. Target RimWorld 1.7 only.
5. Keep the unique package ID `RimWorldLilly.AdaptiveStorageAutoSelectPatch`.
6. Do not include or replace the upstream `AdaptiveGlobalSettings.dll`. Integrate through the separate Harmony assembly.

## Project and build configuration

- Project: `Source/AdaptiveStorageAutoSelectPatch/AdaptiveStorageAutoSelectPatch.csproj`.
- Target framework: .NET 10 (`net10.0`).
- Assembly name: `LillyAdaptiveStorageAutoSelect`.
- Output: `1.7/Assemblies/LillyAdaptiveStorageAutoSelect.dll`.
- References: RimWorld root `Assembly-CSharp.dll`, RimWorld root `UnityStubs.dll`, and Harmony 3.0 / 1.7 `0Harmony.dll`.
- Local build entry point: repository-root `Build.bat`. It checks for .NET SDK 10 and all three reference assemblies before invoking the actual project.
- CI: `.github/workflows/build.yml` builds on Windows using the three reference DLLs checked out from `RimWorldLilly/RimWorldModBase/dll`. The workflow commits only the generated mod DLL after a successful build and output check.
- Never add a `UnityEngine.CoreModule.dll` reference.
- Keep all machine-specific paths out of the project and repository. `RIMWORLD_DIR` and `HARMONY_DLL` are optional local overrides.

## Patch behavior that must be preserved

- Keep auto-select state independently per storage `ThingDef`.
- When first enabled, match the vanilla Allow all behavior.
- On later updates, only select storable ThingDefs absent from the last committed snapshot.
- Never overwrite manual exclusions for item defs already present in the saved snapshot.
- Treat removed defs as absent from the snapshot; if they are later introduced again, select them as new.
- Commit the editor snapshot only when the building settings are applied. Cancelling the editor must not consume new definitions.
- Do not modify the global building filter or unrelated RimWorld filter windows.

## Source integration notes

- Startup must run through a public `[StaticConstructorOnStartup]` type so RimWorld's startup scanner invokes it. Do not rely only on a C# `[ModuleInitializer]` in an otherwise unreferenced patch assembly.
- The target mod is detected by its actual loaded assembly types; the patch must not require or replace the original assembly.
- The checkbox UI is attached only while the target building settings dialog is active. It is drawn immediately above the per-building Storage defaults filter.
- Startup logs each Harmony target registered so a missing UI hook can be diagnosed from Player.log.
- Reflection is used for private target-mod members and for the target drawer's Rect/checkbox surface. Validate reflected names and signatures against the supported upstream version before changing them.
- Keep snapshot serialization in the original mod settings lifecycle, and keep filter override persistence compatible with its existing `filterOverrides` data.
- Every string written through Scribe/XML must contain only XML 1.0 legal characters. Never write raw control separators such as U+001F; encode arbitrary Def-name collections (for example, Base64 entries separated by a printable ASCII delimiter) before serialization.
- Keep a recognizable encoding prefix on serialized snapshots so readers can distinguish the safe representation from legacy in-memory values.

## Verification and change tracking

- Update CHANGELOG.txt for every repository change.
- Report source checks, .NET compilation, and in-game tests as separate results.
- Never report the build as successful unless the .NET SDK 10 Release build actually ran and the expected DLL exists.
- A successful compile does not count as an in-game test.
