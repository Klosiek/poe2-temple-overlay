@echo off
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (echo Brak .NET Framework 4. & pause & exit /b 1)
if exist TempleOverlay.exe del TempleOverlay.exe
"%CSC%" /nologo /optimize+ /target:winexe /codepage:65001 /out:TempleOverlay.exe /r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll src\Vision.cs src\Rules.cs src\Planner.cs src\TreePlan.cs src\Painter.cs src\Program.cs
if not exist TempleOverlay.exe (echo Nie udalo sie zbudowac albo overlay juz dziala. Zamknij go ikona przy zegarze i sprobuj ponownie. & pause & exit /b 1)
start "" TempleOverlay.exe
