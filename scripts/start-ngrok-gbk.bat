@echo off
echo 正在启动ngrok内网穿透...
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

echo 启动ngrok隧道...
echo 将端口5174映射到公网...
echo.

REM 启动ngrok
%NGROK_CMD% http 5174
