@echo off
echo 正在启动ngrok内网穿透...
echo.

REM 检查ngrok是否存在
if not exist "D:\Tools\ngrok\ngrok.exe" (
    echo 错误：找不到ngrok.exe，请确保已安装ngrok到D:\Tools\ngrok\
    pause
    exit /b 1
)

REM 检查配置文件是否存在
if not exist "D:\Tools\ngrok\config\ngrok.yml" (
    echo 错误：找不到ngrok配置文件，请确保配置文件存在于D:\Tools\ngrok\config\ngrok.yml
    pause
    exit /b 1
)

echo 启动ngrok隧道...
echo 将端口5174映射到公网...
echo.

REM 启动ngrok
"D:\Tools\ngrok\ngrok.exe" http 5174 --config "D:\Tools\ngrok\config\ngrok.yml"
