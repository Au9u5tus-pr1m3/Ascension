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

echo.
echo Building...
dotnet build Ascension.csproj -v q
if errorlevel 1 (
    echo.
    echo Build failed. Check that the .NET 10 SDK is installed, then copy the errors above to Claude.
    pause
    exit /b 1
)

echo.
echo Done. Open the project in Godot 4.8 and press Play.
pause
