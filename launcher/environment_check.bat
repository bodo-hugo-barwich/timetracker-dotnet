@ECHO OFF
ECHO --- Key System and User Variables ---
ECHO.
ECHO Username:         %USERNAME%
ECHO User Profile:     %USERPROFILE%
ECHO Temp Folder:      %TEMP%
ECHO.
ECHO Computer Name:    %COMPUTERNAME%
ECHO OS:               %OS%
ECHO System Root:      %SystemRoot%
ECHO Program Files:    %ProgramFiles%
ECHO Processor Arch:   %PROCESSOR_ARCHITECTURE%
ECHO.
ECHO ---------------------------------------
ECHO.
ECHO Press any key to see the full list of all environment variables...
PAUSE > NUL
CLS

ECHO --- Full Environment Variable List ---
ECHO.
SET

PAUSE