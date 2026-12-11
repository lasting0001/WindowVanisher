@echo off
setlocal
cd /d "%~dp0"

taskkill /f /im WindowVanisher.exe >nul 2>&1
if exist "WindowVanisher.exe" del /q "WindowVanisher.exe"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo [ERROR] csc.exe not found. .NET Framework 4.x is required.
  pause
  exit /b 1
)

echo Compiling with: %CSC%
echo.

"%CSC%" /nologo /codepage:65001 /target:winexe /platform:anycpu /optimize+ /win32icon:app.ico ^
 /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
 /out:"WindowVanisher.exe" "Program.cs"

if errorlevel 1 (
  echo.
  echo [FAILED] Build failed.
  exit /b 1
)

echo.
echo [OK] WindowVanisher.exe generated.
exit /b 0
