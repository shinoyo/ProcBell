@echo off
setlocal
cd /d "%~dp0"

set "FW_DIR=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FW_DIR%\csc.exe" set "FW_DIR=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
set "CSC=%FW_DIR%\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] .NET Framework 4.x compiler csc.exe was not found.
    if not defined CI pause
    exit /b 1
)

set "ICON_OPT="
if exist "icon.ico" set "ICON_OPT=/win32icon:icon.ico"

echo Building ProcBell.exe...
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /platform:anycpu %ICON_OPT% ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll ^
  /r:"%FW_DIR%\WPF\WindowsBase.dll" /r:"%FW_DIR%\WPF\PresentationCore.dll" ^
  /out:ProcBell.exe Program.cs Chimes.cs Interface.cs Drawing.cs

if errorlevel 1 (
    echo [ERROR] Build failed.
    if not defined CI pause
    exit /b 1
)

echo.
echo [OK] ProcBell.exe was created successfully!
for %%A in (ProcBell.exe) do echo Size: %%~zA bytes
echo.
if not defined CI pause
exit /b 0
