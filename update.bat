@echo off
rem Updates Ascension to the latest version and rebuilds it.
cd /d "%~dp0"

echo Getting the latest version...
git pull --ff-only origin main
if errorlevel 1 (
    echo.
    echo Update failed. If you changed files yourself, save or undo those changes and run this again.
    pause
    exit /b 1
)

if not exist "game\project.godot" (
    echo.
    echo Up to date. The game has not been built yet: Astra starts with phase 1.
    pause
    exit /b 0
)

echo.
echo Building...
pushd game
dotnet build -v q
if errorlevel 1 (
    popd
    echo.
    echo Build failed. Check that the .NET 10 SDK is installed, then copy the errors above to Astra.
    pause
    exit /b 1
)
popd

echo.
echo Done. Open game\project.godot in Godot 4.8 and press Play.
echo What to test is in tracking\STATE.md
pause
