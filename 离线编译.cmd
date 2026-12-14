@echo off
setlocal
cd /d "%~dp0"
dotnet restore AIStudyQuest.sln --source "%~dp0packages\offline" -p:NuGetAudit=false
if errorlevel 1 goto fail
dotnet build AIStudyQuest.sln --no-restore -c Release
if errorlevel 1 goto fail
echo Build complete: AIStudyQuest\bin\Release\net10.0-windows\AIStudyQuest.exe
pause
exit /b 0
:fail
echo Check that the Windows x64 .NET 10 SDK is installed.
pause
exit /b 1
