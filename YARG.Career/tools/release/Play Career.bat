@echo off
rem YARG Career - keeps career saves next to the game; uses YARC Launcher's songs if installed.
cd /d "%~dp0"
set "YARC=%LOCALAPPDATA%\YARC"
if exist "%YARC%" (
  start "" "YARG.exe" -persistent-data-path "%~dp0career-data" -download-location "%YARC%"
) else (
  start "" "YARG.exe" -persistent-data-path "%~dp0career-data"
)
