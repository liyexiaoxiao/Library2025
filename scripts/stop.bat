@echo off
echo 正在停止图书馆管理系统...
echo.

REM 停止所有相关进程
echo 停止Web应用进程...
taskkill /f /im dotnet.exe 2>nul
if %errorlevel% equ 0 (
    echo Web应用已停止
) else (
    echo 没有找到运行中的Web应用进程
)

echo.
echo 停止ngrok进程...
taskkill /f /im ngrok.exe 2>nul
if %errorlevel% equ 0 (
    echo ngrok已停止
) else (
    echo 没有找到运行中的ngrok进程
)

echo.
echo 所有服务已停止！
echo.
pause
