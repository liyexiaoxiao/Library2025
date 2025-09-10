# 创建桌面快捷方式的PowerShell脚本

# 获取脚本所在目录
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$deployBatPath = Join-Path $scriptDir "deploy.bat"

# 检查deploy.bat是否存在
if (-not (Test-Path $deployBatPath)) {
    Write-Host "错误：找不到deploy.bat文件" -ForegroundColor Red
    Read-Host "按回车键退出"
    exit 1
}

$WshShell = New-Object -comObject WScript.Shell
$Shortcut = $WshShell.CreateShortcut("$env:USERPROFILE\Desktop\图书馆系统部署.lnk")
$Shortcut.TargetPath = $deployBatPath
$Shortcut.WorkingDirectory = $scriptDir
$Shortcut.Description = "图书馆管理系统一键部署"
$Shortcut.IconLocation = "shell32.dll,21"  # 网络图标
$Shortcut.Save()

Write-Host "桌面快捷方式已创建！" -ForegroundColor Green
Write-Host "快捷方式名称: 图书馆系统部署.lnk" -ForegroundColor Yellow
Write-Host "现在可以直接双击桌面快捷方式启动系统了！" -ForegroundColor Cyan

Read-Host "按回车键退出"
