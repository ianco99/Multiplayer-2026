@echo off
setlocal

set "SCRIPT_DIR=%~dp0"

if "%~1"=="" (
    set "SOURCE_DIR=%SCRIPT_DIR%BaseDLL\bin\Release\netstandard2.1\"
) else (
    set "SOURCE_DIR=%~1"
)

set "TARGET_DIR=%SCRIPT_DIR%..\Multijugador-2026\Assets\Plugins\"

if not exist "%SOURCE_DIR%BaseDLL.dll" (
    echo [deploy-basedll] ERROR: BaseDLL.dll not found in "%SOURCE_DIR%"
    exit /b 1
)

copy /Y "%SOURCE_DIR%BaseDLL.dll" "%TARGET_DIR%BaseDLL.dll" >nul
if errorlevel 1 (
    echo [deploy-basedll] FAILED -^> "%TARGET_DIR%BaseDLL.dll"
    exit /b 1
)

echo [deploy-basedll] copied BaseDLL.dll -^> "%TARGET_DIR%"
exit /b 0
