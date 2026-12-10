@echo off
setlocal EnableExtensions DisableDelayedExpansion
set "RINGTONE6_GAME_DIRECTORY=%~f1"
set "RINGTONE6_OUTPUT_DIRECTORY=bin\latest"
pushd "%~dp0" || exit /b 1

where dotnet.exe >nul 2>&1 || (
    echo Missing build tool: dotnet.exe. Install the .NET 10 SDK. 1>&2
    popd
    exit /b 1
)

set "RINGTONE6_BUILD_STEP=restore packages"
echo Restoring packages...
dotnet restore Ringtone6.slnx --nologo
if errorlevel 1 goto failed

set "RINGTONE6_BUILD_STEP=verify formatting (run: dotnet format Ringtone6.slnx)"
echo Verifying formatting...
dotnet format Ringtone6.slnx --verify-no-changes --no-restore
if errorlevel 1 goto failed

set "RINGTONE6_BUILD_STEP=build the solution"
echo Building...
dotnet build Ringtone6.slnx -c Release --no-restore --nologo
if errorlevel 1 goto failed

set "RINGTONE6_BUILD_STEP=run the checks"
echo Running the checks...
if not defined RINGTONE6_GAME_DIRECTORY goto checks_without_game
dotnet run --project tests/Ringtone6.Checks/Ringtone6.Checks.csproj -c Release --no-build -- "%RINGTONE6_GAME_DIRECTORY%"
if errorlevel 1 goto failed
goto publish

:checks_without_game
dotnet run --project tests/Ringtone6.Checks/Ringtone6.Checks.csproj -c Release --no-build
if errorlevel 1 goto failed

:publish
set "RINGTONE6_BUILD_STEP=publish the Windows x64 app"
echo Publishing the Windows x64 app...
dotnet publish src/Ringtone6.App/Ringtone6.App.csproj -c Release -r win-x64 --self-contained false --output "%RINGTONE6_OUTPUT_DIRECTORY%" --nologo
if errorlevel 1 goto failed

set "RINGTONE6_BUILD_STEP=verify the published files"
for %%F in (Ringtone6.exe Ringtone6.dll Ringtone6.Core.dll LICENSE THIRD_PARTY_NOTICES.md licenses\CONCENTUS-LICENSE.txt licenses\NAUDIO-LICENSE.txt) do (
    if not exist "%RINGTONE6_OUTPUT_DIRECTORY%\%%F" (
        echo Missing published file: %RINGTONE6_OUTPUT_DIRECTORY%\%%F 1>&2
        goto failed
    )
)

echo Build complete. Run "%CD%\%RINGTONE6_OUTPUT_DIRECTORY%\Ringtone6.exe".
popd
exit /b 0

:failed
echo Build failed while trying to %RINGTONE6_BUILD_STEP%. 1>&2
popd
exit /b 1
