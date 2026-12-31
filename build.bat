@echo off
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist dist mkdir dist
"%CSC%" -nologo -target:winexe -optimize -platform:x64 -codepage:65001 -win32manifest:src\app.manifest -win32icon:src\app.ico -resource:src\app.ico,app.ico -resource:src\logo.png,logo.png -out:dist\yoruldum-fps-limiter.exe src\*.cs
if errorlevel 1 exit /b 1
echo dist\yoruldum-fps-limiter.exe
