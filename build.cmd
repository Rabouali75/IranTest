@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Install .NET Framework 4.8 and check that csc.exe is available.
  exit /b 1
)
"%CSC%" /nologo /codepage:65001 /target:winexe /r:System.Management.dll /r:System.Web.Extensions.dll /out:IranTest10.exe IranTest10.cs
if errorlevel 1 exit /b 1
echo Built IranTest10.exe
