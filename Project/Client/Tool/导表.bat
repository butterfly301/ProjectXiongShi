@echo off
setlocal
set "command=%~1"
if "%command%"=="" set "command=export"
dotnet run --project "%~dp0ExcelTool\ExcelTool.csproj" -- "%command%" "%~dp0ExcelToolConfig.json"
set "result=%errorlevel%"
pause
exit /b %result%
