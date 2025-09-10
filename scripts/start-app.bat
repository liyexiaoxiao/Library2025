@echo off
echo 正在启动图书馆管理系统...
echo.

REM 切换到项目目录
cd /d "d:\School\G2\2nd_half\database\Library2025\WebLibrary"

REM 启动ASP.NET Core应用
echo 启动Web应用服务器...
start "WebLibrary" cmd /k "dotnet run"

REM 等待应用启动
echo 等待应用启动中...
timeout /t 10 /nobreak >nul

echo.
echo Web应用已启动！
echo 本地访问地址: http://localhost:5174
echo.
echo 按任意键继续...
pause >nul
