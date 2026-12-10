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

echo Running the checks...
if not defined RINGTONE6_GAME_DIRECTORY goto checks_without_game
dotnet run --project tests/Ringtone6.Checks/Ringtone6.Checks.csproj -c Release -- "%RINGTONE6_GAME_DIRECTORY%"
if errorlevel 1 goto failed
goto publish

:checks_without_game
dotnet run --project tests/Ringtone6.Checks/Ringtone6.Checks.csproj -c Release
if errorlevel 1 goto failed

:publish
echo Publishing the Windows x64 app...
dotnet publish src/Ringtone6.App/Ringtone6.App.csproj -c Release -r win-x64 --self-contained false --output "%RINGTONE6_OUTPUT_DIRECTORY%" --nologo
if errorlevel 1 goto failed
if not exist "%RINGTONE6_OUTPUT_DIRECTORY%\Ringtone6.exe" goto failed

echo Build complete. Run "%CD%\%RINGTONE6_OUTPUT_DIRECTORY%\Ringtone6.exe".
popd
exit /b 0

:failed
echo Build failed. 1>&2
popd
exit /b 1
