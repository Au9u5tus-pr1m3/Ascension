@echo off
setlocal
set "ENGINE=D:\Godot_v4.8-stable_mono_win64"
set "PROJECT=%~dp0game\HeliosStudy"
if not exist "%PROJECT%\Helios.csproj" set "PROJECT=%~dp0."
if not exist "%PROJECT%\Helios.csproj" goto failed
if not exist "%ENGINE%\Godot_v4.8-stable_mono_win64.exe" goto failed
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
pushd "%PROJECT%" || goto failed
echo Preparing Helios...
dotnet build Helios.csproj --nologo -v:q -p:UseSharedCompilation=false --source "%ENGINE%\GodotSharp\Tools\nupkgs"
if errorlevel 1 goto failed
if /i "%~1"=="--check" goto check
start "" "%ENGINE%\Godot_v4.8-stable_mono_win64.exe" --path . --fullscreen
if errorlevel 1 goto failed
popd
exit /b 0

:check
"%ENGINE%\Godot_v4.8-stable_mono_win64_console.exe" --headless --path . -- --check
set "RESULT=%errorlevel%"
popd
exit /b %RESULT%

:failed
echo Helios could not start. Check the Helios folder, .NET 10 SDK and Godot .NET in %ENGINE%.
if /i not "%~1"=="--check" pause
exit /b 1
