# 图书馆管理系统 - PowerShell启动脚本

Write-Host "================================" -ForegroundColor Green
Write-Host "   图书馆管理系统 - 一键部署" -ForegroundColor Green  
Write-Host "================================" -ForegroundColor Green
Write-Host ""

# 设置项目路径
$projectPath = "d:\School\G2\2nd_half\database\Library2025\WebLibrary"
$ngrokPath = "D:\Tools\ngrok\ngrok.exe"
$ngrokConfig = "D:\Tools\ngrok\config\ngrok.yml"

# 检查项目是否存在
if (-not (Test-Path $projectPath)) {
    Write-Host "错误：找不到项目路径 $projectPath" -ForegroundColor Red
    Read-Host "按回车键退出"
    exit 1
}

# 检查ngrok是否存在
if (-not (Test-Path $ngrokPath)) {
    Write-Host "错误：找不到ngrok，请确保已安装到 $ngrokPath" -ForegroundColor Red
    Read-Host "按回车键退出"
    exit 1
}

Write-Host "[1/3] 正在启动Web应用服务器..." -ForegroundColor Yellow
Write-Host ""

# 启动Web应用（后台）
$webApp = Start-Process -FilePath "dotnet" -ArgumentList "run" -WorkingDirectory $projectPath -PassThru -WindowStyle Minimized

Write-Host "Web应用进程ID: $($webApp.Id)" -ForegroundColor Green
Write-Host "等待Web应用启动..." -ForegroundColor Yellow
Start-Sleep -Seconds 15

Write-Host "[2/3] 检查Web应用状态..." -ForegroundColor Yellow
try {
    $response = Invoke-WebRequest -Uri "http://localhost:5174" -TimeoutSec 5 -ErrorAction Stop
    Write-Host "✓ Web应用启动成功！" -ForegroundColor Green
} catch {
    Write-Host "⚠ Web应用可能还在启动中..." -ForegroundColor Yellow
}

Write-Host "[3/3] 启动ngrok内网穿透..." -ForegroundColor Yellow
Write-Host ""
Write-Host "★ Web应用本地地址: http://localhost:5174" -ForegroundColor Cyan
Write-Host "★ ngrok管理面板: http://127.0.0.1:4040" -ForegroundColor Cyan
Write-Host ""
Write-Host "正在创建公网隧道..." -ForegroundColor Yellow
Write-Host ""

# 启动ngrok
& $ngrokPath http 5174 --config $ngrokConfig
