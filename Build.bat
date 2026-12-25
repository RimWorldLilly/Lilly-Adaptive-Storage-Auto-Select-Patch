@echo off
setlocal

set "MOD_ROOT=%~dp0"
set "GAME_DIR=%RIMWORLD_DIR%"
if not defined GAME_DIR (
    for %%I in ("%MOD_ROOT%..\..") do set "GAME_DIR=%%~fI"
)

set "HARMONY_PATH=%HARMONY_DLL%"
if not defined HARMONY_PATH (
    set "HARMONY_PATH=%GAME_DIR%\..\..\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll"
)

if not exist "%GAME_DIR%\Assembly-CSharp.dll" (
    echo [ERROR] Assembly-CSharp.dll was not found: "%GAME_DIR%\Assembly-CSharp.dll"
    echo Set RIMWORLD_DIR to the RimWorld 1.7 installation directory.
    exit /b 1
)

if not exist "%HARMONY_PATH%" (
    echo [ERROR] Harmony 3.0 assembly was not found: "%HARMONY_PATH%"
    echo Set HARMONY_DLL to the 1.7 0Harmony.dll path.
    exit /b 1
)

dotnet build "%MOD_ROOT%Source\AdaptiveStorageAutoSelectPatch\AdaptiveStorageAutoSelectPatch.csproj" --configuration Release -p:RimWorldDir="%GAME_DIR%" -p:HarmonyDll="%HARMONY_PATH%"
if errorlevel 1 (
    echo [ERROR] Build failed.
    exit /b 1
)

echo [OK] LillyAdaptiveStorageAutoSelect.dll was written to 1.7\Assemblies.
exit /b 0
