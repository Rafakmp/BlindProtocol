@echo off
cd /d "%~dp0"
if not exist "BlindProtocol.exe" (
  echo BlindProtocol.exe is missing. Keep this launcher in the full Windows build folder.
  pause
  exit /b 1
)
start "" "%~dp0BlindProtocol.exe" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile "%~dp0Player.log"
