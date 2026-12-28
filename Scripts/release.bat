@echo off
setlocal
pushd "%~dp0.."
set "ROOT=%CD%"
popd

echo === QuickQuit Release ===
echo.

rem --- 1. Ask for version ---
set /p VERSION=Enter version (e.g. 1.0.1): 
if "%VERSION%"=="" (
    echo [ERROR] Version is required.
    pause
    exit /b 1
)

rem --- 2. Read the current version from Info.json ---
set "CURRENT_VERSION="
for /f "usebackq delims=" %%v in (`powershell -NoProfile -Command "$c=[IO.File]::ReadAllText('%ROOT%\Info.json');if($c -match '\x22Version\x22\s*:\s*\x22([^\x22]*)\x22'){[Console]::Write($Matches[1])}"`) do set "CURRENT_VERSION=%%v"
echo Current version in Info.json: %CURRENT_VERSION%

rem --- 3. Write the new version into Info.json ---
powershell -NoProfile -Command "$c=[IO.File]::ReadAllText('%ROOT%\Info.json');$c=$c -replace '(\x22Version\x22\s*:\s*\x22)[^\x22]*(\x22)','${1}%VERSION%${2}';[IO.File]::WriteAllText('%ROOT%\Info.json',$c)"

rem --- 4. Commit and push Info.json only when the version actually changed ---
if /i "%CURRENT_VERSION%"=="%VERSION%" (
    echo Version unchanged ^(%VERSION%^): skipping git commit and push.
) else (
    echo Version changed: %CURRENT_VERSION% -^> %VERSION%. Committing and pushing Info.json...
    pushd "%ROOT%"
    git add Info.json
    if errorlevel 1 (
        popd
        echo [ERROR] git add failed.
        pause
        exit /b 1
    )
    git commit -m "Bump version to v%VERSION%" -- Info.json
    if errorlevel 1 (
        popd
        echo [ERROR] git commit failed. Check git user.name / user.email.
        pause
        exit /b 1
    )
    git push origin HEAD
    if errorlevel 1 (
        popd
        echo [ERROR] git push failed.
        pause
        exit /b 1
    )
    popd
)

rem --- 5. Build ---
dotnet build "%ROOT%\QuickQuit.csproj" -c Release
if errorlevel 1 (
    echo [ERROR] Build failed.
    pause
    exit /b 1
)

rem --- 6. Copy files to out\ and pack zip ---
if exist "%ROOT%\out\QuickQuit" rmdir /s /q "%ROOT%\out\QuickQuit"
if not exist "%ROOT%\out" mkdir "%ROOT%\out"
copy /Y "%ROOT%\bin\Release\QuickQuit.dll" "%ROOT%\out\" >nul
copy /Y "%ROOT%\Info.json" "%ROOT%\out\" >nul
if exist "%ROOT%\out\QuickQuit.zip" del /f /q "%ROOT%\out\QuickQuit.zip"
powershell -NoProfile -Command "Compress-Archive -Path '%ROOT%\out\QuickQuit.dll','%ROOT%\out\Info.json' -DestinationPath '%ROOT%\out\QuickQuit.zip' -Force"

rem --- 7. Generate Repository.json for UMM auto-update ---
powershell -NoProfile -Command "$obj=@{Releases=@(@{Id='QuickQuit';Version='%VERSION%';DownloadUrl=('https://github.com/TMname1/QuickQuit/releases/download/v'+'%VERSION%'+'/QuickQuit.zip')})};[IO.File]::WriteAllText('%ROOT%\out\Repository.json',($obj|ConvertTo-Json -Depth 5))"

rem --- 8. Publish release ---
gh release create -R TMname1/QuickQuit --title "QuickQuit v%VERSION%" --notes "QuickQuit v%VERSION%" "v%VERSION%" "%ROOT%\out\QuickQuit.zip" "%ROOT%\out\Repository.json"
if errorlevel 1 (
    echo [ERROR] Failed to create the release. It may already exist, or gh is not authenticated.
    pause
    exit /b 1
)

echo.
echo Done. Release v%VERSION% published (QuickQuit.zip + Repository.json).
echo.
pause
endlocal
