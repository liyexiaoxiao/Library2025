# 创建桌面快捷方式的PowerShell脚本

$WshShell = New-Object -comObject WScript.Shell
$Shortcut = $WshShell.CreateShortcut("$env:USERPROFILE\Desktop\图书馆系统部署.lnk")
$Shortcut.TargetPath = "d:\School\G2\2nd_half\database\Library2025\scripts\deploy.bat"
$Shortcut.WorkingDirectory = "d:\School\G2\2nd_half\database\Library2025\scripts"
$Shortcut.Description = "图书馆管理系统一键部署"
$Shortcut.IconLocation = "shell32.dll,21"  # 网络图标
$Shortcut.Save()

Write-Host "桌面快捷方式已创建！" -ForegroundColor Green
Write-Host "快捷方式名称: 图书馆系统部署.lnk" -ForegroundColor Yellow
Write-Host "现在可以直接双击桌面快捷方式启动系统了！" -ForegroundColor Cyan

Read-Host "按回车键退出"
