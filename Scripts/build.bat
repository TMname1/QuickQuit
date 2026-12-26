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

rem Prepare the distributable mod folder out\QuickQuit.
if exist "%ROOT%\out\QuickQuit" rmdir /s /q "%ROOT%\out\QuickQuit"
if not exist "%ROOT%\out" mkdir "%ROOT%\out"
mkdir "%ROOT%\out\QuickQuit"

copy /Y "%ROOT%\bin\Release\QuickQuit.dll" "%ROOT%\out\QuickQuit\" >nul
copy /Y "%ROOT%\Info.json" "%ROOT%\out\QuickQuit\" >nul

echo.
echo Build succeeded.
echo Output mod folder: %ROOT%\out\QuickQuit
echo Copy the "QuickQuit" folder into the game's "Mods" folder to install manually.
echo.
pause
endlocal
