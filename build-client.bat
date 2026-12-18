@echo off
setlocal
cd /d "%~dp0"

dotnet build .\client\ExtraSpecialSlots.Client.csproj -c Release
if errorlevel 1 (
  echo Build failed. Read the compiler errors above.
  pause
  exit /b 1
)

echo Built: client\bin\Release\netstandard2.1\BlackHawk-ExtraSpecialSlots.Client.dll
pause
