Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

# 配置路径
$projectPath = "d:\School\G2\2nd_half\database\Library2025\WebLibrary"
$ngrokPath = "D:\Tools\ngrok\ngrok.exe"
$ngrokConfig = "D:\Tools\ngrok\config\ngrok.yml"

# 全局变量
$webAppProcess = $null
$ngrokProcess = $null
$publicUrl = "未启动"

# 创建托盘图标
$notifyIcon = New-Object System.Windows.Forms.NotifyIcon
$notifyIcon.Icon = [System.Drawing.SystemIcons]::Application
$notifyIcon.Text = "图书馆管理系统"
$notifyIcon.Visible = $true

# 创建右键菜单
$contextMenu = New-Object System.Windows.Forms.ContextMenuStrip

# 添加菜单项
$startItem = $contextMenu.Items.Add("启动系统")
$stopItem = $contextMenu.Items.Add("停止系统")
$statusItem = $contextMenu.Items.Add("查看状态")
$urlItem = $contextMenu.Items.Add("复制公网地址")
$separatorItem = $contextMenu.Items.Add("-")
$exitItem = $contextMenu.Items.Add("退出")

# 设置菜单项事件
$startItem.Add_Click({
    Start-Services
})

$stopItem.Add_Click({
    Stop-Services
})

$statusItem.Add_Click({
    Show-Status
})

$urlItem.Add_Click({
    if ($publicUrl -ne "未启动" -and $publicUrl -ne "启动中...") {
        [System.Windows.Forms.Clipboard]::SetText($publicUrl)
        $notifyIcon.ShowBalloonTip(3000, "已复制", "公网地址已复制到剪贴板", [System.Windows.Forms.ToolTipIcon]::Info)
    } else {
        $notifyIcon.ShowBalloonTip(3000, "提示", "系统尚未启动或地址未获取", [System.Windows.Forms.ToolTipIcon]::Warning)
    }
})

$exitItem.Add_Click({
    Stop-Services
    $notifyIcon.Visible = $false
    [System.Windows.Forms.Application]::Exit()
})

$notifyIcon.ContextMenuStrip = $contextMenu

# 启动服务函数
function Start-Services {
    if ($webAppProcess -and !$webAppProcess.HasExited) {
        $notifyIcon.ShowBalloonTip(3000, "提示", "系统已在运行中", [System.Windows.Forms.ToolTipIcon]::Info)
        return
    }

    try {
        # 启动Web应用
        $global:webAppProcess = Start-Process -FilePath "dotnet" -ArgumentList "run" -WorkingDirectory $projectPath -PassThru -WindowStyle Hidden
        
        # 等待Web应用启动
        Start-Sleep -Seconds 10
        
        # 启动ngrok
        $global:ngrokProcess = Start-Process -FilePath $ngrokPath -ArgumentList "http", "5174", "--config", $ngrokConfig -PassThru -WindowStyle Hidden
        
        $notifyIcon.ShowBalloonTip(3000, "系统启动", "图书馆管理系统正在启动...", [System.Windows.Forms.ToolTipIcon]::Info)
        
        # 异步获取公网地址
        Start-Job -ScriptBlock {
            Start-Sleep -Seconds 15
            try {
                $response = Invoke-RestMethod -Uri "http://127.0.0.1:4040/api/tunnels" -TimeoutSec 10
                if ($response.tunnels -and $response.tunnels.Count -gt 0) {
                    return $response.tunnels[0].public_url
                }
            } catch {
                return "获取失败"
            }
            return "未知"
        } | Out-Null
        
    } catch {
        $notifyIcon.ShowBalloonTip(3000, "启动失败", $_.Exception.Message, [System.Windows.Forms.ToolTipIcon]::Error)
    }
}

# 停止服务函数
function Stop-Services {
    try {
        if ($webAppProcess -and !$webAppProcess.HasExited) {
            $webAppProcess.Kill()
        }
        if ($ngrokProcess -and !$ngrokProcess.HasExited) {
            $ngrokProcess.Kill()
        }
        
        # 强制停止相关进程
        Get-Process -Name "dotnet" -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "*WebLibrary*" } | Stop-Process -Force
        Get-Process -Name "ngrok" -ErrorAction SilentlyContinue | Stop-Process -Force
        
        $global:publicUrl = "未启动"
        $notifyIcon.ShowBalloonTip(3000, "系统停止", "图书馆管理系统已停止", [System.Windows.Forms.ToolTipIcon]::Info)
    } catch {
        $notifyIcon.ShowBalloonTip(3000, "停止失败", $_.Exception.Message, [System.Windows.Forms.ToolTipIcon]::Error)
    }
}

# 显示状态函数
function Show-Status {
    $status = "系统状态:`n"
    
    if ($webAppProcess -and !$webAppProcess.HasExited) {
        $status += "✓ Web应用: 运行中`n"
    } else {
        $status += "✗ Web应用: 已停止`n"
    }
    
    if ($ngrokProcess -and !$ngrokProcess.HasExited) {
        $status += "✓ 内网穿透: 运行中`n"
    } else {
        $status += "✗ 内网穿透: 已停止`n"
    }
    
    $status += "公网地址: $publicUrl`n"
    $status += "本地地址: http://localhost:5174"
    
    [System.Windows.Forms.MessageBox]::Show($status, "系统状态", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Information)
}

# 双击托盘图标事件
$notifyIcon.Add_DoubleClick({
    Show-Status
})

# 显示初始化消息
$notifyIcon.ShowBalloonTip(3000, "图书馆管理系统", "托盘服务已启动，右键查看选项", [System.Windows.Forms.ToolTipIcon]::Info)

# 运行消息循环
[System.Windows.Forms.Application]::Run()
