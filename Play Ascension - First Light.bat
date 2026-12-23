@echo off
setlocal
set "GODOT=D:\Godot_v4.8-stable_mono_win64"
set "GAME=%~dp0game\HeliosStudy"
set "FILM=%~dp0game\ProloguePreview"
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
pushd "%GAME%" || exit /b 1
dotnet build Helios.csproj --nologo -v:q -p:UseSharedCompilation=false --source "%GODOT%\GodotSharp\Tools\nupkgs"
if errorlevel 1 goto failed
if /i "%~1"=="--chart" goto chart
if /i "%~1"=="--waking" goto waking
if not exist "%FILM%\.godot\imported\prologue.ogg-*.oggvorbisstr" (
    "%GODOT%\Godot_v4.8-stable_mono_win64_console.exe" --headless --path "%FILM%" --import
    if errorlevel 1 goto failed
)
if /i "%~1"=="--check" goto check
echo Ascension  /  Space pauses the film. Esc skips to waking.
"%GODOT%\Godot_v4.8-stable_mono_win64_console.exe" --path "%FILM%" --fullscreen --script "%GAME%\FirstLight\FirstLightFilm.gd" -- --captions
if errorlevel 1 goto failed
:waking
start "" "%GODOT%\Godot_v4.8-stable_mono_win64.exe" --path "%GAME%" --fullscreen -- --waking
popd
exit /b 0
:chart
start "" "%GODOT%\Godot_v4.8-stable_mono_win64.exe" --path "%GAME%" --fullscreen -- --chart
popd
exit /b 0
:check
"%GODOT%\Godot_v4.8-stable_mono_win64_console.exe" --headless --path "%FILM%" --script "%GAME%\FirstLight\FirstLightFilm.gd" -- --captions --check
if errorlevel 1 goto failed
"%GODOT%\Godot_v4.8-stable_mono_win64_console.exe" --headless --path "%GAME%" -- --check
if errorlevel 1 goto failed
popd
exit /b 0
:failed
echo First Light could not start.
popd
if /i not "%~1"=="--check" pause
exit /b 1
