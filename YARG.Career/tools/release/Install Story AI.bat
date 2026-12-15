@echo off
rem YARG Career - installs Ollama (the free local AI) and the story model the career mode uses.
rem Safe to run again: it skips what's already there and only fetches what's missing.
setlocal
set "MODEL=hermes3:8b"
title YARG Career - Story AI setup

echo.
echo  YARG Career - Story AI setup
echo  ============================
echo  This installs Ollama (https://ollama.com) and downloads the story model
echo  %MODEL% (about 4.7 GB). The manager's lines get written live by it.
echo  Without it the game still works; the lines are just less varied.
echo.
echo  Close this window to cancel, or
pause

rem 1. Find Ollama, or install it.
call :find_ollama
if defined OLLAMA goto have_ollama

echo.
echo  Installing Ollama...
where winget >nul 2>nul
if not errorlevel 1 (
  winget install --id Ollama.Ollama -e --accept-source-agreements --accept-package-agreements
  call :find_ollama
)
if defined OLLAMA goto have_ollama

echo  Downloading the Ollama installer from ollama.com...
set "SETUP=%TEMP%\OllamaSetup.exe"
curl -L --fail -o "%SETUP%" "https://ollama.com/download/OllamaSetup.exe"
if errorlevel 1 goto failed_download
echo  Running the installer. Follow its steps, then come back here.
start "" /wait "%SETUP%"
del "%SETUP%" >nul 2>nul
call :find_ollama
if not defined OLLAMA goto failed_install

:have_ollama
echo.
echo  Ollama: %OLLAMA%

rem 2. Make sure Ollama is running (the app normally starts itself).
"%OLLAMA%" list >nul 2>nul
if not errorlevel 1 goto running
echo  Starting Ollama...
start "" /min "%OLLAMA%" serve
for /l %%i in (1,1,15) do (
  timeout /t 2 /nobreak >nul
  "%OLLAMA%" list >nul 2>nul && goto running
)
goto failed_start

:running
rem 3. Download the story model.
echo.
echo  Downloading the story model %MODEL% (this can take a while)...
"%OLLAMA%" pull %MODEL%
if errorlevel 1 goto failed_pull

echo.
echo  All set! Start the game with "Play Career.bat".
echo  The story AI is used whenever Ollama is running.
echo.
pause
exit /b 0

:find_ollama
set "OLLAMA="
for /f "delims=" %%p in ('where ollama 2^>nul') do if not defined OLLAMA set "OLLAMA=%%p"
if not defined OLLAMA if exist "%LOCALAPPDATA%\Programs\Ollama\ollama.exe" set "OLLAMA=%LOCALAPPDATA%\Programs\Ollama\ollama.exe"
if not defined OLLAMA if exist "%ProgramFiles%\Ollama\ollama.exe" set "OLLAMA=%ProgramFiles%\Ollama\ollama.exe"
exit /b 0

:failed_download
echo.
echo  Couldn't download Ollama. Check your internet connection, or install it
echo  yourself from https://ollama.com and run this file again.
goto end_fail
:failed_install
echo.
echo  Ollama doesn't seem to be installed. Install it from https://ollama.com
echo  and run this file again.
goto end_fail
:failed_start
echo.
echo  Ollama is installed but didn't start. Open "Ollama" from the Start menu,
echo  then run this file again.
goto end_fail
:failed_pull
echo.
echo  The model download failed. Check your internet connection and free disk
echo  space (about 5 GB), then run this file again.
:end_fail
echo.
pause
exit /b 1
