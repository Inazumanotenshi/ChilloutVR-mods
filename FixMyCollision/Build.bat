@echo off
setlocal EnableExtensions
title Build FixMyCollision
cd /d "%~dp0"

rem ======================================================================
rem  Settings
rem ======================================================================
if "%CVRPATH%"=="" set "CVRPATH=D:\SteamLibrary\steamapps\common\ChilloutVR"

set "CONFIG=Release"
if /i "%~1"=="debug" set "CONFIG=Debug"
set "MODS=%CVRPATH%\Mods"
set "DLL=bin\%CONFIG%\FixMyCollision.dll"

echo.
echo  FixMyCollision  ^|  %CONFIG%
echo  ChilloutVR: %CVRPATH%
echo.

if not exist "%MODS%" (
    echo [ERROR] Mods folder not found: "%MODS%"
    echo          Change the path at the top of Build.bat or set the CVRPATH environment variable
    goto :fail
)

rem ===== Is ChilloutVR still running? Then the DLL is locked =====
tasklist /FI "IMAGENAME eq ChilloutVR.exe" 2>nul | find /i "ChilloutVR.exe" >nul
if not errorlevel 1 (
    echo [ERROR] ChilloutVR is still running. Close it first, otherwise the DLL can't be replaced
    goto :fail
)

rem ===== Find a build tool: dotnet first, then MSBuild from Visual Studio =====
set "BUILDER="
dotnet --list-sdks 2>nul | findstr /r "." >nul
if not errorlevel 1 set "BUILDER=dotnet"
if defined BUILDER goto :havebuilder
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%VSWHERE%" goto :havebuilder
for /f "usebackq delims=" %%i in (`"%VSWHERE%" -latest -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe`) do set "MSBUILD=%%i"
if defined MSBUILD set "BUILDER=msbuild"
:havebuilder
if not defined BUILDER (
    echo [ERROR] Neither dotnet nor Visual Studio found
    goto :fail
)

rem ======================================================================
rem  Build
rem ======================================================================
echo [INFO] Building the mod with %BUILDER% ...
if "%BUILDER%"=="dotnet" (
    dotnet build "FixMyCollision.csproj" -c %CONFIG% "-p:CVRPath=%CVRPATH%" -nologo -v:minimal
) else (
    "%MSBUILD%" "FixMyCollision.csproj" -restore -p:Configuration=%CONFIG% "-p:CVRPath=%CVRPATH%" -nologo -v:minimal
)
if errorlevel 1 (
    echo.
    echo [ERROR] Building the mod failed, see the messages above
    goto :fail
)
if not exist "%DLL%" (
    echo [ERROR] Built DLL not found: "%DLL%"
    goto :fail
)

copy /y "%DLL%" "%MODS%\FixMyCollision.dll" >nul
if errorlevel 1 (
    echo [ERROR] Copying to "%MODS%" failed
    goto :fail
)
echo [OK] FixMyCollision.dll is now in "%MODS%"

echo.
echo [OK] Done
echo.
if /i not "%~2"=="nopause" pause
exit /b 0

:fail
echo.
if /i not "%~2"=="nopause" pause
exit /b 1
