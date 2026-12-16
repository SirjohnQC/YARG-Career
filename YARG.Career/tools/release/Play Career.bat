@echo off
rem YARG Career - keeps career saves next to the game, in career-data.
rem - Uses the official YARG songs and venues from wherever the YARC Launcher downloaded them.
rem - The first time, copies your normal YARG settings (song folders), profiles, bindings and custom presets
rem   into career-data, so career finds your profile and songs. Your normal YARG is never changed.
rem - Checks GitHub for a newer YARG Career and offers to update (update-career.ps1). Saves are kept.
setlocal
cd /d "%~dp0"
set "DATA=%~dp0career-data"
set "MARK=%DATA%\imported-from-yarg.txt"

rem 1. First launch: copy the normal YARG data (stable first, then nightly).
if exist "%MARK%" goto find_songs
set "SRC="
for %%v in (release nightly) do (
  if not defined SRC if exist "%USERPROFILE%\AppData\LocalLow\YARC\YARG\%%v\settings.json" set "SRC=%USERPROFILE%\AppData\LocalLow\YARC\YARG\%%v"
)
if not defined SRC goto find_songs

echo Copying your YARG profile, bindings and song folders from:
echo   %SRC%
if not exist "%DATA%" mkdir "%DATA%"
rem Keep whatever career-data already had, just in case.
if exist "%DATA%\settings.json" (
  if not exist "%DATA%\before-import" mkdir "%DATA%\before-import"
  copy /y "%DATA%\settings.json" "%DATA%\before-import\settings.json" >nul
  if exist "%DATA%\profiles" robocopy "%DATA%\profiles" "%DATA%\before-import\profiles" /e /njh /njs /nfl /ndl >nul
)
copy /y "%SRC%\settings.json" "%DATA%\settings.json" >nul
if exist "%SRC%\profiles" robocopy "%SRC%\profiles" "%DATA%\profiles" /e /njh /njs /nfl /ndl >nul
if exist "%SRC%\custom" robocopy "%SRC%\custom" "%DATA%\custom" /e /njh /njs /nfl /ndl >nul
rem Career rebuilds its own song cache for the copied song folders.
if exist "%DATA%\songcache.bin" del "%DATA%\songcache.bin"
> "%MARK%" echo Copied from %SRC%. Delete this file to copy again on the next launch.

:find_songs
rem 2. Where the YARC Launcher put the official songs: its settings, else the default folder.
set "YARC="
set "LSET=%APPDATA%\in.yarg.launcher\settings.json"
if exist "%LSET%" (
  for /f "usebackq delims=" %%p in (`powershell -NoProfile -Command "try { (Get-Content -Raw -LiteralPath $env:LSET | ConvertFrom-Json).downloadLocation } catch {}"`) do set "YARC=%%p"
)
if defined YARC if not exist "%YARC%\Setlists" set "YARC="
if not defined YARC if exist "%LOCALAPPDATA%\YARC\Setlists" set "YARC=%LOCALAPPDATA%\YARC"

rem 3. A newer YARG Career on GitHub? (Skipped quietly when offline.)
set "NEWVER="
set "DOUPDATE="
if exist "%~dp0update-career.ps1" (
  for /f "usebackq delims=" %%v in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0update-career.ps1" -Check`) do set "NEWVER=%%v"
)
if defined NEWVER (
  echo.
  echo  A new YARG Career is out: v%NEWVER%
  choice /c YN /t 15 /d Y /m " Update now (Y starts in 15 seconds)"
  if not errorlevel 2 set "DOUPDATE=1"
)

rem 4. Update if asked, then play. One block: cmd reads it whole, so the update may replace this file.
(
  if defined DOUPDATE powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0update-career.ps1" -Apply -To "%NEWVER%"
  if defined YARC (
    start "" "YARG.exe" -persistent-data-path "%DATA%" -download-location "%YARC%"
  ) else (
    start "" "YARG.exe" -persistent-data-path "%DATA%"
  )
  exit /b 0
)
