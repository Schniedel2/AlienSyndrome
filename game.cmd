@echo off
setlocal
cd /d "%~dp0"

dotnet build "%~dp0AlienSyndrome.csproj" -c Release
if errorlevel 1 (
    echo.
    echo Build fehlgeschlagen. Das Spiel wird nicht gestartet.
    pause
    exit /b 1
)

start "" "%~dp0bin\Release\net10.0\VoidRelay.exe"

endlocal
