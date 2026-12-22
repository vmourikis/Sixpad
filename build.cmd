@echo off
cd /d "%~dp0"
set "compiler=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%compiler%" set "compiler=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%compiler%" /nologo /target:winexe /win32icon:Sixpad.ico /out:Sixpad.exe /r:System.Web.Extensions.dll /r:System.Management.dll Sixpad.cs Keypad.cs Lighting.cs ScreenBrightness.cs
exit /b %errorlevel%
