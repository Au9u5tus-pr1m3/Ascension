@echo off
rem Starts Ascension, the fourth build. Saves and the shader cache are kept in the "Saves" folder here, so the game needs no room on drive C.
set "BUILD=Ascension_v4"
set "GAME=%~dp0%BUILD%"
set "DATA=%~dp0Saves\Ascension First Expedition"
if not exist "%DATA%" mkdir "%DATA%"
rem Pictures worked out beforehand, so that the first start is as quick as the others. Only copied when they are newer. Saves are not touched.
if exist "%GAME%\warm" (echo Getting ready... & xcopy "%GAME%\warm" "%DATA%" /D /E /I /Q /Y >nul 2>nul)
rem The programs of the graphics card go by more than the date. running.txt is still there: the last session was cut off, and the file it left is often useless, which
rem would cost a minute without a picture. build.txt names another build: the file belongs to that one. In both cases the one that came with this build goes back in.
set "LAST="
if exist "%DATA%\build.txt" set /p LAST=<"%DATA%\build.txt"
set "FRESH="
if exist "%DATA%\running.txt" set "FRESH=1"
if not "%LAST%"=="%BUILD%" set "FRESH=1"
if defined FRESH if exist "%GAME%\warm\vulkan" (xcopy "%GAME%\warm\vulkan" "%DATA%\vulkan" /E /I /Q /Y >nul 2>nul & >"%DATA%\build.txt" echo %BUILD%)
set "APPDATA=%~dp0Saves"
cd /d "%GAME%"
start "" "Ascension.exe"
