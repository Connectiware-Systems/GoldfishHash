@echo off
rem Builds GoldfishHash.exe using the C# compiler included with Windows (.NET Framework 4.x).
cd /d "%~dp0"

set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Could not find csc.exe. .NET Framework 4.x is required ^(it is built into Windows 10 and 11^).
  pause
  exit /b 1
)

set ICON=
if exist GoldfishHash.ico set ICON=/win32icon:GoldfishHash.ico

"%CSC%" /nologo /target:winexe /optimize+ /out:GoldfishHash.exe %ICON% ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll GoldfishHash.cs

if errorlevel 1 (
  echo.
  echo Build failed - see the messages above.
) else (
  echo.
  echo Built GoldfishHash.exe in %~dp0
)
pause
