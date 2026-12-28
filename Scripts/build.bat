@echo off
setlocal
pushd "%~dp0.."
set "ROOT=%CD%"
popd

dotnet build "%ROOT%\QuickQuit.csproj" -c Release
if errorlevel 1 (
    echo.
    echo [ERROR] Build failed. Please read the message above.
    echo Most likely cause: the .NET SDK is not installed.
    echo Download it from: https://dotnet.microsoft.com/download
    echo.
    pause
    exit /b 1
)

rem Prepare the distributable mod files directly under out\ (no extra subfolder).
if exist "%ROOT%\out\QuickQuit" rmdir /s /q "%ROOT%\out\QuickQuit"
if not exist "%ROOT%\out" mkdir "%ROOT%\out"

copy /Y "%ROOT%\bin\Release\QuickQuit.dll" "%ROOT%\out\" >nul
copy /Y "%ROOT%\Info.json" "%ROOT%\out\" >nul

echo.
echo Build succeeded.
echo Output files: %ROOT%\out\QuickQuit.dll and %ROOT%\out\Info.json
echo Copy these two files into the game's "Mods\QuickQuit" folder to install manually.
echo.
pause
endlocal
