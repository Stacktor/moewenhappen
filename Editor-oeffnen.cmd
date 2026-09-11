@echo off
cd /d "%~dp0"
if exist ".tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe" (
  start "" ".tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe" --editor --path .
) else (
  echo Bitte zuerst tools\Setup.ps1 ausfuehren.
  pause
)
