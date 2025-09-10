@echo off
echo Stopping Library Management System...
echo.

REM Stop all related processes
echo Stopping Web Application processes...
taskkill /f /im dotnet.exe 2>nul
if %errorlevel% equ 0 (
    echo Web Application stopped
) else (
    echo No running Web Application processes found
)

echo.
echo Stopping ngrok processes...
taskkill /f /im ngrok.exe 2>nul
if %errorlevel% equ 0 (
    echo ngrok stopped
) else (
    echo No running ngrok processes found
)

echo.
echo All services stopped!
echo.
pause
