@echo off
REM Get the directory where this batch file is located
set SCRIPT_DIR=%~dp0

REM Path to where the TimeTracker application should be installed
set "APP_PATH=%ProgramFiles%\TimeTracker\timetracker.exe"

REM Check if the app exists
if not exist "%APP_PATH%" (
    REM If not found in 'Program Files', check 'Program Files (x86)' for 32-bit installations on 64-bit Windows
    set "APP_PATH=%ProgramFiles(x86)%\TimeTracker\timetracker.exe"
)

REM Check if the app exists
if not exist "%APP_PATH%" (
    echo "Error: TimeTracker not found at %ProgramFiles% or %ProgramFiles(x86)%! Is TimeTracker installed?"
    dir "%APP_PATH%"
    exit /b 1
)

REM Run the app with all arguments passed to the batch file
"%APP_PATH%" %*
exit /b %ERRORLEVEL%