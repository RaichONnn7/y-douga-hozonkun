@echo off
rem Build with the C# compiler bundled with Windows (.NET Framework 4.8). No SDK needed.
rem chcp 65001: this file is UTF-8, needed for the Japanese output file name.
chcp 65001 >nul
cd /d "%~dp0"
rem Read the version from AssemblyVersion("x.x.x.x") in YtExtractor.cs
for /f tokens^=2^ delims^=^" %%v in ('findstr /c:"AssemblyVersion(" YtExtractor.cs') do set VER=%%v
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 ^
  /win32icon:app.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:Y動画保存君_%VER%.exe YtExtractor.cs
