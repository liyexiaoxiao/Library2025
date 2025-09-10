@echo off
title Library Management System - One-Click Deploy
color 0a
echo ================================
echo   Library Management System
echo      One-Click Deploy
echo ================================
echo.

REM Get project root directory (one level up from scripts)
cd /d "%~dp0.."

echo [1/3] Starting Web Application Server...
echo.

REM Start Web Application
start "WebLibrary" cmd /c "cd /d WebLibrary && dotnet run"

echo Waiting for Web Application to start...
timeout /t 15 /nobreak >nul

echo [2/3] Starting ngrok tunnel...
echo.

REM Try to find ngrok in PATH first
where ngrok >nul 2>&1
if %errorlevel% equ 0 (
    set NGROK_CMD=ngrok
) else (
    REM If not found in PATH, try common installation locations
    if exist "D:\Tools\ngrok\ngrok.exe" (
        set NGROK_CMD="D:\Tools\ngrok\ngrok.exe"
    ) else if exist "C:\Users\%USERNAME%\AppData\Local\Microsoft\WinGet\Links\ngrok.exe" (
        set NGROK_CMD="C:\Users\%USERNAME%\AppData\Local\Microsoft\WinGet\Links\ngrok.exe"
    ) else (
        echo ERROR: ngrok not found, please make sure ngrok is installed
        echo Possible solutions:
        echo 1. Add ngrok to PATH environment variable
        echo 2. Or place ngrok.exe in D:\Tools\ngrok\ directory
        pause
        exit /b 1
    )
)

echo [3/3] Creating public tunnel...
echo.
echo * Local Web App: http://localhost:5174
echo * ngrok Dashboard: http://127.0.0.1:4040
echo.
echo Creating public tunnel, please wait...
echo.

REM Start ngrok (foreground, shows public URL)
%NGROK_CMD% http 5174
