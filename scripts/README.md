# 图书馆管理系统部署脚本使用说明

## 特性

✅ **便携性** - 使用相对路径，支持项目移动到任意位置  
✅ **自动化** - 一键启动Web应用和内网穿透  
✅ **多平台** - 支持批处理(.bat)和PowerShell(.ps1)  
✅ **智能检测** - 自动检查依赖和环境  

## 脚本列表

### 1. deploy.bat (推荐)
**一键部署脚本** - 最简单的使用方式
- 自动启动Web应用
- 自动启动ngrok内网穿透
- 显示访问地址

**使用方法：**
```
双击运行 deploy.bat 或在命令行执行（在scripts目录下）：
deploy.bat
```

### 2. deploy.ps1
**PowerShell版本的部署脚本** - 功能更强大
- 包含错误检查和状态验证
- 更好的用户反馈
- 彩色输出

**使用方法：**
```powershell
# 在scripts目录下执行：
PowerShell -ExecutionPolicy Bypass -File "deploy.ps1"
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

## 环境要求

1. **.NET 8.0 SDK** - 运行ASP.NET Core应用
2. **ngrok** - 内网穿透工具，需要：
   - 已安装并添加到PATH环境变量中
   - 已配置authtoken（免费账户）
3. **Oracle数据库** - 确保数据库连接可用

## 首次设置

1. **安装ngrok并配置：**
   ```bash
   # 注册账户：https://dashboard.ngrok.com/signup
   # 获取authtoken：https://dashboard.ngrok.com/get-started/your-authtoken
   ngrok config add-authtoken YOUR_TOKEN
   ```

2. **测试环境：**
   ```bash
   # 检查.NET是否安装
   dotnet --version
   
   # 检查ngrok是否可用
   ngrok version
   ```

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
1. 检查ngrok是否在PATH环境变量中
2. 检查authtoken是否配置正确
3. 检查网络连接
4. 尝试手动运行：`ngrok http 5174`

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

### 自定义ngrok配置
如需固定域名或其他高级配置，可创建ngrok配置文件：
```yaml
# 在用户目录创建 ~/.ngrok2/ngrok.yml 或使用 --config 参数
authtoken: YOUR_TOKEN
tunnels:
  web:
    addr: 5174
    proto: http
    domain: your-custom-domain.ngrok.io
```

### 便携性说明
- 所有脚本使用相对路径，支持项目整体移动
- 只需确保ngrok在PATH环境变量中即可
- 可以将整个项目复制到其他电脑使用
