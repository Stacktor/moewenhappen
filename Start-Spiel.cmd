@echo off
cd /d "%~dp0"
if exist "dist\Moewenhappen-0.2\Moewenhappen.exe" (
  start "" "dist\Moewenhappen-0.2\Moewenhappen.exe"
) else (
  echo Bitte zuerst tools\Build.ps1 -Export ausfuehren.
  pause
)

