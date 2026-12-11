@echo off
chcp 65001 >nul
setlocal
rem Путь к Unity можно переопределить переменной UNITY_EXE
if "%UNITY_EXE%"=="" set "UNITY_EXE=%ProgramFiles%\Unity\Hub\Editor\6000.0.77f1\Editor\Unity.exe"
set "PROJECT=%~dp0CatSquad"

rem deploy.bat          - Windows-билд в zip (dist\)
rem deploy.bat web      - WebGL-билд в zip (для itch.io / любого хостинга)
rem Если установлен butler и задана переменная ITCH_TARGET (например user/cat-squad),
rem архив сразу уйдёт на itch.io.
set "MODE=win"
if /i "%~1"=="web" set "MODE=web"
if "%MODE%"=="web" (
  call "%~dp0build.bat" web || exit /b 1
  set "SRC=%PROJECT%\BuildWebGL"
  set "CHANNEL=html5"
) else (
  call "%~dp0build.bat" || exit /b 1
  set "SRC=%PROJECT%\Build"
  set "CHANNEL=windows"
)
for /f %%i in ('powershell -NoProfile -Command "Get-Date -Format yyyyMMdd_HHmm"') do set "STAMP=%%i"
if not exist "%~dp0dist" mkdir "%~dp0dist"
set "ZIP=%~dp0dist\CatSquad_%MODE%_%STAMP%.zip"
echo [*] Упаковка в %ZIP%
powershell -NoProfile -Command "Compress-Archive -Path '%SRC%\*' -DestinationPath '%ZIP%' -Force" || exit /b 1
if exist "%SRC%\CatSquad_BurstDebugInformation_DoNotShip" echo [i] Папку BurstDebugInformation в архив класть не обязательно.
where butler >nul 2>nul
if %errorlevel%==0 if not "%ITCH_TARGET%"=="" (
  echo [*] Заливаю на itch.io: %ITCH_TARGET%:%CHANNEL%
  butler push "%SRC%" "%ITCH_TARGET%:%CHANNEL%" || exit /b 1
  echo [+] Залито на itch.io
  exit /b 0
)
echo [+] Готово: %ZIP%
echo     Для автозаливки на itch.io: поставь butler и set ITCH_TARGET=твой_ник/cat-squad
exit /b 0
