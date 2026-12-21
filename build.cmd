@echo off
setlocal
cd /d "%~dp0"
set "CSC=csc.exe"
if not "%~1"=="" set "CSC=%~1"
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:KoiRush.exe /reference:System.Drawing.dll /reference:System.Windows.Forms.dll Assets\Core\*.cs Packages\com.metelsky.syncshoal\Runtime\Core\*.cs Desktop\Runner.cs
