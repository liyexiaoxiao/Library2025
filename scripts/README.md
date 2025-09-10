# Library Management System Deployment Scripts

## Features

✅ **Portable** - Uses relative paths, supports moving project anywhere  
✅ **Automated** - One-click start for Web App and ngrok tunnel  
✅ **Multi-version** - English and Chinese versions available  
✅ **Smart Detection** - Auto-detects dependencies and environment  

## Script List

### 1. deploy.bat (Recommended)
**One-Click Deployment Script** - Simplest usage
- Automatically starts Web application  
- Automatically starts ngrok tunnel
- Shows access URLs
- **English interface** - No encoding issues

**Usage:**
```
Double-click deploy.bat or run in command line (in scripts directory):
deploy.bat
```

### 2. Chinese Versions (may have encoding issues)
- `deploy-gbk.bat` - GBK encoded Chinese version
- `deploy-en.bat` - Full English version with detailed output

### 3. stop.bat
**Stop All Services**
- Stops Web application processes
- Stops ngrok processes

## Environment Requirements

1. **.NET 8.0 SDK** - To run ASP.NET Core application
2. **ngrok** - Tunnel tool, requires:
   - Installed and added to PATH environment variable
   - Configured authtoken (free account)
3. **Oracle Database** - Ensure database connection is available

## First Time Setup

1. **Install and configure ngrok:**
   ```bash
   # Register account: https://dashboard.ngrok.com/signup
   # Get authtoken: https://dashboard.ngrok.com/get-started/your-authtoken
   ngrok config add-authtoken YOUR_TOKEN
   ```

2. **Test environment:**
   ```bash
   # Check if .NET is installed
   dotnet --version
   
   # Check if ngrok is available
   ngrok version
   ```

## Usage Flow

### First Time Use:
1. Ensure ngrok authtoken is configured
2. Double-click `deploy.bat`
3. Wait for startup to complete
4. Copy the displayed public URL to share

### Daily Use:
- **Start:** Double-click `deploy.bat`
- **Stop:** Double-click `stop.bat` or close the window

### Access URLs:
- **Local Access:** http://localhost:5174
- **Public Access:** ngrok URL shown in script (changes each restart)
- **Management Panel:** http://127.0.0.1:4040

## Troubleshooting

### If Web Application fails to start:
1. Check if port 5174 is in use
2. Ensure .NET 8.0 SDK is installed  
3. Check database connection

### If ngrok fails to start:
1. Check if ngrok is in PATH environment variable
2. Check if authtoken is configured correctly
3. Check network connection
4. Try manual run: `ngrok http 5174`

### If cannot access:
1. Check firewall settings
2. Ensure application has fully started (may need longer wait)
3. Check ngrok management panel for tunnel status

## Notes

1. **Database Connection:** Ensure Oracle database is accessible
2. **Free Limitations:** ngrok free tier has connection and time limits
3. **URL Changes:** Public URL changes each time ngrok restarts
4. **Performance:** Access through ngrok may be slower than direct connection

## Advanced Configuration

### Custom ngrok Configuration
For fixed domain or advanced features, create ngrok config file:
```yaml
# Create ~/.ngrok2/ngrok.yml or use --config parameter
authtoken: YOUR_TOKEN
tunnels:
  web:
    addr: 5174
    proto: http
    domain: your-custom-domain.ngrok.io
```

### Portability Notes
- All scripts use relative paths, supports moving entire project
- Only requires ngrok to be in PATH environment variable
- Can copy entire project to other computers
