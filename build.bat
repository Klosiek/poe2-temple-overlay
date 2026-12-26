@echo off
rem Rebuilds Poe2TempleOverlay.exe with the C# compiler that ships with Windows.
setlocal enabledelayedexpansion
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (echo .NET Framework 4 is missing. & pause & exit /b 1)
set RES=
for %%f in (icons\*.png) do set RES=!RES! /resource:%%f,%%~nxf
"%CSC%" /nologo /optimize+ /target:winexe /codepage:65001 /win32icon:src\app.ico /out:Poe2TempleOverlay.exe /r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll!RES! src\*.cs
if errorlevel 1 (echo Build failed. If the overlay is running, exit it from the tray icon and try again. & pause & exit /b 1)
