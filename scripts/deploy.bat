@echo off
title 图书馆管理系统 - 一键部署
color 0a
echo ================================
echo   图书馆管理系统 - 一键部署
echo ================================
echo.

REM 切换到项目根目录
cd /d "d:\School\G2\2nd_half\database\Library2025"

echo [1/3] 正在启动Web应用服务器...
echo.

REM 启动Web应用
start "WebLibrary" cmd /c "cd /d WebLibrary && dotnet run"

echo 等待Web应用启动...
timeout /t 15 /nobreak >nul

echo [2/3] 正在启动ngrok内网穿透...
echo.

REM 检查ngrok
if not exist "D:\Tools\ngrok\ngrok.exe" (
    echo 错误：找不到ngrok，请先安装ngrok
    pause
    exit /b 1
)

echo [3/3] 启动ngrok隧道...
echo.
echo ★ Web应用本地地址: http://localhost:5174
echo ★ ngrok管理面板: http://127.0.0.1:4040
echo.
echo 正在创建公网隧道，请稍候...
echo.

REM 启动ngrok（前台运行，显示公网地址）
"D:\Tools\ngrok\ngrok.exe" http 5174 --config "D:\Tools\ngrok\config\ngrok.yml"
