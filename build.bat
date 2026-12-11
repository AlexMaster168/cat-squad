@echo off
chcp 65001 >nul
setlocal
rem Путь к Unity можно переопределить переменной UNITY_EXE
if "%UNITY_EXE%"=="" set "UNITY_EXE=%ProgramFiles%\Unity\Hub\Editor\6000.0.77f1\Editor\Unity.exe"
set "PROJECT=%~dp0CatSquad"

if not exist "%UNITY_EXE%" (
  echo [!] Не найден Unity: %UNITY_EXE%
  echo     Укажи путь: set UNITY_EXE=C:\путь\к\Unity.exe
  exit /b 1
)
set "TARGET=BuildWindows"
if /i "%~1"=="web" set "TARGET=BuildWebGL"
echo [*] Сборка %TARGET% ... (Unity-редактор с этим проектом должен быть закрыт)
"%UNITY_EXE%" -batchmode -quit -nographics -projectPath "%PROJECT%" -executeMethod CatSquad.EditorTools.CatSquadSetup.%TARGET% -logFile "%~dp0build.log"
if errorlevel 1 (
  echo [!] Сборка упала. Смотри build.log
  exit /b 1
)
echo [+] Готово. Лог: build.log
exit /b 0
