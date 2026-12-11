@echo off
chcp 65001 >nul
setlocal
rem Путь к Unity можно переопределить переменной UNITY_EXE
if "%UNITY_EXE%"=="" set "UNITY_EXE=%ProgramFiles%\Unity\Hub\Editor\6000.0.77f1\Editor\Unity.exe"
set "PROJECT=%~dp0CatSquad"

set "EXE=%PROJECT%\Build\CatSquad.exe"
if not exist "%EXE%" (
  echo [*] Билда ещё нет — собираю...
  call "%~dp0build.bat" || exit /b 1
)
echo [*] Запуск Кошачьего отряда! Мяу!
start "" "%EXE%"
