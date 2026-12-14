@echo off
setlocal
cd /d "%~dp0"
if not exist demo.db goto launch
choice /M "Close the demo window first. Archive the current demo database and create a new one"
if errorlevel 2 exit /b
ren "demo.db" "demo-archive-%RANDOM%-%RANDOM%.db"
if errorlevel 1 (
  echo Cannot archive demo.db. Please close the application and try again.
  pause
  exit /b 1
)
:launch
start "" "%~dp0AIStudyQuest.exe" --demo
