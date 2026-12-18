@echo off
setlocal
cd /d "%~dp0"
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" (
  echo Missing .NET Framework 4.x compiler.
  exit /b 1
)
if not exist build mkdir build
set "flags=/nologo /unsafe /platform:x64 /optimize+ /codepage:65001 /r:System.Drawing.dll,System.Windows.Forms.dll,PresentationFramework.dll,PresentationCore.dll,WindowsBase.dll,System.Xaml.dll /win32icon:src\Duofono.ico /resource:src\Studio.xaml,Studio.xaml /resource:src\Languages.txt,Languages.txt"
"%fx%\csc.exe" /lib:"%fx%\WPF" %flags% /target:winexe /out:build\Duofono.exe src\*.cs
if errorlevel 1 exit /b 1
if /I not "%~1"=="test" exit /b 0
for %%T in (Gain Verify Render) do (
  "%fx%\csc.exe" /lib:"%fx%\WPF" %flags% /main:%%T /out:build\%%T.exe src\*.cs tests\*.cs
  if errorlevel 1 exit /b 1
  "build\%%T.exe"
  if errorlevel 1 exit /b 1
)
echo All checks passed.
