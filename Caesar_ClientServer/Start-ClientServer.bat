@echo off
set "ROOT=%~dp0"
start "Caesar Server" cmd /k dotnet run --project "%ROOT%Caesar.Server\Caesar.Server.csproj"
timeout /t 2 /nobreak >nul
start "Caesar Client" cmd /k dotnet run --project "%ROOT%Caesar.Client\Caesar.Client.csproj"
