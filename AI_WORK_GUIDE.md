# AI Work Guide

1. Read README.md and CHANGELOG.txt before changing this repository.
2. This is a separate patch mod. Never commit patch files to the upstream Adaptive Storage - Global Settings repository.
3. Target RimWorld 1.7 only.
4. Keep the unique package ID `RimWorldLilly.AdaptiveStorageAutoSelectPatch`.
5. Do not include or replace the upstream AdaptiveGlobalSettings.dll. Integrate through the separate Harmony assembly.
6. Build using Build.bat or the project file with the RimWorld root Assembly-CSharp.dll and Harmony 3.0 1.7 assembly. Do not add a UnityEngine.CoreModule.dll reference.
7. Keep auto-select state per storage ThingDef. Never overwrite manual exclusions for item defs that already exist in the saved snapshot.
8. Update CHANGELOG.txt for each repository change. Clearly distinguish source changes, build verification, and in-game testing.
