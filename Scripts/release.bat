@echo off
setlocal
pushd "%~dp0.."
set "ROOT=%CD%"
popd

echo === QuickQuit Release ===
echo.

rem --- 1. Ask for version ---
set /p VERSION=Enter version (e.g. 1.0.0): 
if "%VERSION%"=="" (
    echo [ERROR] Version is required.
    pause
    exit /b 1
)

rem --- 2. Bump version in Info.json ---
powershell -NoProfile -Command "$c=[IO.File]::ReadAllText('%ROOT%\Info.json');$c=$c -replace '(\x22Version\x22\s*:\s*\x22)[^\x22]*(\x22)','${1}%VERSION%${2}';[IO.File]::WriteAllText('%ROOT%\Info.json',$c)"

rem --- 3. Build ---
dotnet build "%ROOT%\QuickQuit.csproj" -c Release
if errorlevel 1 (
    echo [ERROR] Build failed.
    pause
    exit /b 1
)

rem --- 4. Prepare out\QuickQuit and pack zip ---
if exist "%ROOT%\out\QuickQuit" rmdir /s /q "%ROOT%\out\QuickQuit"
if not exist "%ROOT%\out" mkdir "%ROOT%\out"
mkdir "%ROOT%\out\QuickQuit"
copy /Y "%ROOT%\bin\Release\QuickQuit.dll" "%ROOT%\out\QuickQuit\" >nul
copy /Y "%ROOT%\Info.json" "%ROOT%\out\QuickQuit\" >nul
if exist "%ROOT%\out\QuickQuit.zip" del /f /q "%ROOT%\out\QuickQuit.zip"
powershell -NoProfile -Command "Compress-Archive -Path '%ROOT%\out\QuickQuit\*' -DestinationPath '%ROOT%\out\QuickQuit.zip' -Force"

rem --- 5. Generate Repository.json for UMM auto-update ---
powershell -NoProfile -Command "$obj=@{Releases=@(@{Id='QuickQuit';Version='%VERSION%';DownloadUrl=('https://github.com/TMname1/QuickQuit/releases/download/v'+'%VERSION%'+'/QuickQuit.zip')})};[IO.File]::WriteAllText('%ROOT%\out\Repository.json',($obj|ConvertTo-Json -Depth 5))"

rem --- 6. Publish release ---
gh release create -R TMname1/QuickQuit --title "QuickQuit v%VERSION%" --notes "QuickQuit v%VERSION%" "v%VERSION%" "%ROOT%\out\QuickQuit.zip" "%ROOT%\out\Repository.json"
if errorlevel 1 (
    echo [ERROR] Failed to create the release. It may already exist, or gh is not authenticated.
    pause
    exit /b 1
)

echo.
echo Done. Release v%VERSION% published (QuickQuit.zip + Repository.json).
echo Reminder: commit the Info.json version change to git if you want it in the repo.
echo.
pause
endlocal
