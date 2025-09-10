@echo off
title 图书馆管理系统 - 一键部署
color 0a
echo ================================
echo   图书馆管理系统 - 一键部署
echo ================================
echo.

REM 获取脚本所在目录的上级目录作为项目根目录
cd /d "%~dp0.."

echo [1/3] 正在启动Web应用服务器...
echo.

REM 启动Web应用
start "WebLibrary" cmd /c "cd /d WebLibrary && dotnet run"

echo 等待Web应用启动...
timeout /t 15 /nobreak >nul

echo [2/3] 正在启动ngrok内网穿透...
echo.

REM 首先尝试PATH中的ngrok
where ngrok >nul 2>&1
if %errorlevel% equ 0 (
    set NGROK_CMD=ngrok
) else (
    REM 如果PATH中找不到，尝试常见的安装位置
    if exist "D:\Tools\ngrok\ngrok.exe" (
        set NGROK_CMD="D:\Tools\ngrok\ngrok.exe"
    ) else if exist "C:\Users\%USERNAME%\AppData\Local\Microsoft\WinGet\Links\ngrok.exe" (
        set NGROK_CMD="C:\Users\%USERNAME%\AppData\Local\Microsoft\WinGet\Links\ngrok.exe"
    ) else (
        echo 错误：找不到ngrok，请确保已安装ngrok
        echo 可尝试的解决方案：
        echo 1. 将ngrok添加到PATH环境变量
        echo 2. 或将ngrok.exe放到 D:\Tools\ngrok\ 目录下
        pause
        exit /b 1
    )
)

echo [3/3] 启动ngrok隧道...
echo.
echo ★ Web应用本地地址: http://localhost:5174
echo ★ ngrok管理面板: http://127.0.0.1:4040
echo.
echo 正在创建公网隧道，请稍候...
echo.

REM 启动ngrok（前台运行，显示公网地址）
%NGROK_CMD% http 5174
