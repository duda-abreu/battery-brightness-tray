@echo off
rem Compila o Leitor.exe. Uso: compilar.cmd pasta-de-saida
setlocal
set "SAIDA=%~f1"
set "FONTES=%~dp0..\..\terceiros\wireless-device-battery-monitor\src"
set "OBJ=%~dp0obj"

set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
for /f "usebackq tokens=*" %%i in (`"%VSWHERE%" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VS=%%i"
if not defined VS echo Falta o Visual Studio (ou Build Tools) com C++. & exit /b 1
call "%VS%\VC\Auxiliary\Build\vcvarsall.bat" x64 >nul || exit /b 1

if not exist "%OBJ%" mkdir "%OBJ%"
if not exist "%SAIDA%" mkdir "%SAIDA%"
cl /nologo /MP /std:c++17 /permissive- /O1 /Gy /EHsc /utf-8 /W1 /MT ^
   /DNOMINMAX /DUNICODE /D_UNICODE /D_CRT_SECURE_NO_WARNINGS /D_WIN32_WINNT=0x0A00 /I "%FONTES%" ^
   /c "%~dp0leitor.cpp" "%FONTES%\devices.cpp" "%FONTES%\hid.cpp" "%FONTES%\drivers\*.cpp" /Fo"%OBJ%\\" || exit /b 1
link /nologo /SUBSYSTEM:CONSOLE /OPT:REF /OPT:ICF /OUT:"%SAIDA%\Leitor.exe" "%OBJ%\*.obj" ^
   hid.lib setupapi.lib cfgmgr32.lib ole32.lib oleaut32.lib user32.lib shell32.lib advapi32.lib ^
   runtimeobject.lib ws2_32.lib bcrypt.lib version.lib bluetoothapis.lib || exit /b 1
