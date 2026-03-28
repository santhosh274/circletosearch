@echo off
cd /d "%~dp0bin\Debug\net8.0-windows"
cmd /k "CircleSearchAgent.exe 2>&1 & pause"
