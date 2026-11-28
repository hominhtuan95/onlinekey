@echo off
cd /d "%~dp0"
dotnet publish Music.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o publish
if errorlevel 1 (echo BUILD FAILED & pause & exit /b 1)
echo Hoan thanh: publish\Music.exe
pause
