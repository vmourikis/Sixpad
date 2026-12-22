@echo off
cd /d "%~dp0"
set "compiler=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%compiler%" set "compiler=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%compiler%" /nologo /target:exe /main:RunTests /win32icon:Sixpad.ico /out:KeypadTests.exe /r:System.Web.Extensions.dll /r:System.Management.dll Sixpad.cs Keypad.cs Lighting.cs ScreenBrightness.cs KeypadTests.cs || exit /b 1
KeypadTests.exe
