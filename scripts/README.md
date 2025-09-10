# 图书馆管理系统部署脚本使用说明

## 脚本列表

### 1. deploy.bat (推荐)
**一键部署脚本** - 最简单的使用方式
- 自动启动Web应用
- 自动启动ngrok内网穿透
- 显示访问地址

**使用方法：**
```
双击运行 deploy.bat 或在命令行执行：
d:\School\G2\2nd_half\database\Library2025\scripts\deploy.bat
```

### 2. deploy.ps1
**PowerShell版本的部署脚本** - 功能更强大
- 包含错误检查和状态验证
- 更好的用户反馈
- 彩色输出

**使用方法：**
```powershell
PowerShell -ExecutionPolicy Bypass -File "d:\School\G2\2nd_half\database\Library2025\scripts\deploy.ps1"
```

### 3. start-app.bat
**仅启动Web应用**
- 只启动ASP.NET Core应用
- 不启动ngrok

### 4. start-ngrok.bat  
**仅启动ngrok**
- 只启动内网穿透
- 需要Web应用已经运行

### 5. stop.bat
**停止所有服务**
- 停止Web应用进程
- 停止ngrok进程

## 使用流程

### 首次使用：
1. 确保ngrok已配置好authtoken
2. 双击运行 `deploy.bat`
3. 等待启动完成
4. 复制显示的公网地址分享给他人

### 日常使用：
- **启动：** 双击 `deploy.bat`
- **停止：** 双击 `stop.bat` 或直接关闭窗口

### 访问地址：
- **本地访问：** http://localhost:5174
- **公网访问：** 脚本显示的ngrok地址（每次启动可能不同）
- **管理面板：** http://127.0.0.1:4040

## 故障排除

### 如果Web应用启动失败：
1. 检查端口5174是否被占用
2. 确保.NET 8.0 SDK已安装
3. 检查数据库连接

### 如果ngrok启动失败：
1. 检查authtoken是否配置正确
2. 确保ngrok.exe在正确位置
3. 检查网络连接

### 如果无法访问：
1. 检查防火墙设置
2. 确认应用已完全启动（可能需要等待更长时间）
3. 查看ngrok管理面板确认隧道状态

## 注意事项

1. **数据库连接：** 确保Oracle数据库可访问
2. **免费限制：** ngrok免费版有连接数和时间限制
3. **地址变化：** 每次重启ngrok，公网地址会改变
4. **性能：** 通过ngrok访问可能比直连稍慢

## 高级配置

如需固定域名或其他高级配置，可编辑：
- `D:\Tools\ngrok\config\ngrok.yml`
- 各个脚本文件中的参数
