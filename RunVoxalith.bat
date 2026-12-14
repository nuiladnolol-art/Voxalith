@echo off
rem ── Запуск Voxalith (игра напрямую) ──────────────────────────────────────
cd /d "%~dp0" || exit /b 1

set "INSTALLED_EXE="
for /d %%D in ("versions\*") do (
    if exist "%%~fD\Voxalith.exe" set "INSTALLED_EXE=%%~fD\Voxalith.exe"
)
if defined INSTALLED_EXE (
    echo Запуск установленной версии: "%INSTALLED_EXE%"...
    for %%I in ("%INSTALLED_EXE%") do start "" /d "%%~dpI" "%%~fI"
    if errorlevel 1 exit /b 1
    exit /b 0
)

echo Проверка и сборка Voxalith (Release)...
dotnet build src\Voxalith.Game\Voxalith.Game.csproj -c Release -v q
if errorlevel 1 exit /b 1
set "DIR=%~dp0src\Voxalith.Game\bin\Release\net10.0"
set "EXE=%DIR%\Voxalith.exe"

if not exist "%EXE%" (
    echo Не удалось найти Voxalith.exe. Убедитесь, что установлен .NET 10 SDK.
    pause
    exit /b 1
)

start "" /d "%DIR%" "%EXE%"
if errorlevel 1 exit /b 1
exit /b 0
