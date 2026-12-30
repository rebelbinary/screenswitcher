@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:Switch.ico /resource:Tray.ico,Tray.ico /out:ScreenSwitcher.exe Switch.cs
exit /b %errorlevel%
