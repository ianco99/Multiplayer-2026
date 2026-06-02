@echo off
setlocal

set "SCRIPT_DIR=%~dp0"

if "%~1"=="" (
    set "SOURCE=%SCRIPT_DIR%BaseDLL\bin\Release\netstandard2.1\BaseDLL.dll"
) else (
    set "SOURCE=%~1"
)

if not exist "%SOURCE%" (
    echo [deploy-basedll] ERROR: source DLL not found: "%SOURCE%"
    exit /b 1
)

set "ERRORS=0"

call :copyto "%SCRIPT_DIR%..\Server\Server\lib\BaseDLL.dll"
call :copyto "%SCRIPT_DIR%..\Matchmaker\Matchmaker\lib\BaseDLL.dll"
call :copyto "%SCRIPT_DIR%..\Multijugador-2026\Assets\Plugins\BaseDLL.dll"

if "%ERRORS%"=="0" goto :ok
echo [deploy-basedll] Finished with %ERRORS% failed copies.
exit /b 1

:ok
echo [deploy-basedll] Done.
exit /b 0

:copyto
copy /Y "%SOURCE%" "%~1" >nul
if errorlevel 1 (
    echo [deploy-basedll] FAILED -^> "%~1"
    set /a ERRORS+=1
) else (
    echo [deploy-basedll] copied  -^> "%~1"
)
exit /b 0
