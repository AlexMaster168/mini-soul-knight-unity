@echo off
setlocal
title Soul Knight - Build
cd /d "%~dp0"

rem Override the Unity path if needed: set UNITY=C:\...\Unity.exe
if "%UNITY%"=="" set "UNITY=C:\Program Files\Unity\Hub\Editor\6000.0.77f1\Editor\Unity.exe"

if not exist "%UNITY%" (
    echo [ERROR] Unity not found: %UNITY%
    echo Set the UNITY variable to your Unity.exe path and run again.
    pause
    exit /b 1
)

if not exist "Builds" mkdir "Builds"

echo Building Soul Knight for Windows x64...
echo Close the Unity Editor first if this project is open in it.
echo.

"%UNITY%" -batchmode -quit -nographics -projectPath "%~dp0." -executeMethod BuildScript.Build -logFile "Builds\build.log"
set ERR=%ERRORLEVEL%

if not "%ERR%"=="0" (
    echo.
    echo [ERROR] Build failed, code %ERR%. See Builds\build.log
    pause
    exit /b %ERR%
)

echo.
echo Done: Builds\SoulKnight\SoulKnight.exe

rem Zip for the release
powershell -NoProfile -Command "Compress-Archive -Path 'Builds\SoulKnight\*' -DestinationPath 'Builds\SoulKnight-Windows.zip' -Force"
if exist "Builds\SoulKnight-Windows.zip" echo Archive: Builds\SoulKnight-Windows.zip

rem Pass any argument (Build.bat nopause) to skip the pause
if "%~1"=="" pause
exit /b 0
