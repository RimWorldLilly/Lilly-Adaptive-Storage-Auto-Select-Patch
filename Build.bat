@echo off
setlocal

set "MOD_ROOT=%~dp0"
cd /d "%MOD_ROOT%"
if errorlevel 1 (
    echo [ERROR] Could not enter the mod root: "%MOD_ROOT%"
    exit /b 1
)

where dotnet >nul 2>&1
if errorlevel 1 (
    echo [ERROR] .NET SDK 10 is required but dotnet was not found.
    exit /b 1
)

dotnet --list-sdks | findstr /R "^10\." >nul
if errorlevel 1 (
    echo [ERROR] .NET SDK 10 was not found.
    exit /b 1
)

set "GAME_DIR=%RIMWORLD_DIR%"
if not defined GAME_DIR (
    for %%I in ("%MOD_ROOT%..\..") do set "GAME_DIR=%%~fI"
)
for %%I in ("%GAME_DIR%") do set "GAME_DIR=%%~fI"

set "HARMONY_PATH=%HARMONY_DLL%"
if not defined HARMONY_PATH (
    set "HARMONY_PATH=%GAME_DIR%\..\..\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll"
)
for %%I in ("%HARMONY_PATH%") do set "HARMONY_PATH=%%~fI"

if not exist "%GAME_DIR%\Assembly-CSharp.dll" (
    echo [ERROR] Assembly-CSharp.dll was not found: "%GAME_DIR%\Assembly-CSharp.dll"
    echo Set RIMWORLD_DIR to the RimWorld 1.7 installation directory.
    exit /b 1
)

if not exist "%GAME_DIR%\UnityStubs.dll" (
    echo [ERROR] UnityStubs.dll was not found: "%GAME_DIR%\UnityStubs.dll"
    echo The RimWorld 1.7 reference DLL set must include UnityStubs.dll.
    exit /b 1
)

if not exist "%HARMONY_PATH%" (
    echo [ERROR] Harmony 3.0 assembly was not found: "%HARMONY_PATH%"
    echo Set HARMONY_DLL to the 1.7 0Harmony.dll path.
    exit /b 1
)

dotnet build "Source\AdaptiveStorageAutoSelectPatch\AdaptiveStorageAutoSelectPatch.csproj" --configuration Release --nologo "-p:RimWorldDir=%GAME_DIR%" "-p:HarmonyDll=%HARMONY_PATH%"
if errorlevel 1 (
    echo [ERROR] Build failed.
    exit /b 1
)

if not exist "1.7\Assemblies\LillyAdaptiveStorageAutoSelect.dll" (
    echo [ERROR] Build completed without producing the expected mod DLL.
    exit /b 1
)

echo [OK] Build succeeded: 1.7\Assemblies\LillyAdaptiveStorageAutoSelect.dll
exit /b 0
