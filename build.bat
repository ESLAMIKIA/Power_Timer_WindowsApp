@echo off
setlocal
where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET 8 SDK is required. Install it from https://dotnet.microsoft.com/download/dotnet/8.0
  pause
  exit /b 1
)
dotnet publish "%~dp0PowerTimer.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
if errorlevel 1 (
  echo Build failed.
  pause
  exit /b 1
)
echo.
echo EXE created:
echo %~dp0bin\Release\net8.0-windows\win-x64\publish\PowerTimer.exe
pause
