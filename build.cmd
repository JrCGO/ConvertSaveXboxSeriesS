@echo off
setlocal
set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERRO] csc.exe nao encontrado em %CSC%
    exit /b 1
)
if not exist "dist" mkdir "dist"
"%CSC%" /nologo /target:winexe /optimize+ /out:dist\XboxSaveConverter.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll XboxSaveConverter.cs
if errorlevel 1 exit /b 1
echo [OK] Compilado em dist\XboxSaveConverter.exe
