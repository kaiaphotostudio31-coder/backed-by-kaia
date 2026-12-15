@echo off
rem Build di Windows memakai compiler C# bawaan .NET Framework 4.x (tidak perlu install apa-apa)
if not exist dist mkdir dist
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /out:dist\BackedByKaia.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll src\BackedByKaia.cs
if errorlevel 1 (echo Build gagal & pause & exit /b 1)
echo OK: dist\BackedByKaia.exe
pause
