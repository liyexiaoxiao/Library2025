@echo off
echo 正在启动ngrok内网穿透...
echo.

REM 检查ngrok是否在PATH中
where ngrok >nul 2>&1
if %errorlevel% neq 0 (
    echo 错误：找不到ngrok命令，请确保ngrok已安装并添加到PATH环境变量
    echo 或者手动指定ngrok.exe的完整路径
    pause
    exit /b 1
)

echo 启动ngrok隧道...
echo 将端口5174映射到公网...
echo.

REM 启动ngrok
ngrok http 5174
