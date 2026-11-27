# 部署说明

本文以 Linux + systemd 为主。Sb.Nuget 发布产物是 self-contained 单文件程序，目标机器不需要安装 .NET 运行时。

## 1. 发布 Linux 版本

在开发机执行：

```powershell
.\publish.ps1 linux
```

输出：

```text
artifacts/linux-x64/
  Sb.Nuget
  Sb.Nuget.sh
  appsettings.json
```

将整个目录复制到服务器即可。

## 2. 准备用户和目录

以下以 `/opt/sbnuget` 为部署目录，使用独立的 `sbnuget` 用户运行：

```bash
sudo useradd --system \
  --home /opt/sbnuget \
  --shell /usr/sbin/nologin \
  sbnuget

sudo mkdir -p /opt/sbnuget
sudo cp -a artifacts/linux-x64/. /opt/sbnuget/

sudo mkdir -p /opt/sbnuget/Data /opt/sbnuget/Logs
sudo chown -R sbnuget:sbnuget /opt/sbnuget

sudo chmod +x /opt/sbnuget/Sb.Nuget
sudo chmod +x /opt/sbnuget/Sb.Nuget.sh
sudo chmod 600 /opt/sbnuget/appsettings.json
```

`appsettings.json` 可能包含 UI 明文密码、NuGet API Key 和 Basic Auth 密码，必须限制权限。

目录最终结构：

```text
/opt/sbnuget/
  Sb.Nuget
  Sb.Nuget.sh
  appsettings.json
  Data/
    DataBase/
    packages/
    symbols/
    .tmp/
    .bundle/      # 首次启动后生成
  Logs/
```

## 3. systemd service 文件

创建：

```bash
sudo nano /etc/systemd/system/sbnuget.service
```

内容：

```ini
[Unit]
Description=Sb.Nuget package repository
After=network-online.target
Wants=network-online.target

[Service]
Type=simple
User=sbnuget
Group=sbnuget
WorkingDirectory=/opt/sbnuget

# 使用发布包中的启动器：
# - 设置单文件原生库解包目录
# - 设置 Data/.tmp 临时目录
# - 启动前清理旧的 .bundle
ExecStart=/opt/sbnuget/Sb.Nuget.sh --urls http://0.0.0.0:5000

Environment=ASPNETCORE_ENVIRONMENT=Production

# Sb.Nuget.sh 会根据脚本所在目录自动设置：
#   TMPDIR=/opt/sbnuget/Data/.tmp
#   DOTNET_BUNDLE_EXTRACT_BASE_DIR=/opt/sbnuget/Data/.bundle
#
# systemd 的 Environment= 不会展开 ${WorkingDirectory}，
# 因此如果直接运行 Sb.Nuget（不用启动器），只能写绝对路径：
# Environment=TMPDIR=/opt/sbnuget/Data/.tmp
# Environment=DOTNET_BUNDLE_EXTRACT_BASE_DIR=/opt/sbnuget/Data/.bundle

# 可选：从单独文件加载密钥，避免写进 unit 文件
# EnvironmentFile=-/etc/sbnuget/sbnuget.env

Restart=always
RestartSec=5
TimeoutStopSec=30
KillSignal=SIGTERM

# 基础安全加固
NoNewPrivileges=true
PrivateTmp=true
ProtectSystem=strict
ProtectHome=true
ReadWritePaths=/opt/sbnuget
UMask=0027

[Install]
WantedBy=multi-user.target
```

说明：

- 必须使用 `Sb.Nuget.sh`，不要直接使用 `Sb.Nuget`；启动器负责 `Data/.bundle`、`Data/.tmp` 和工作目录
- `WorkingDirectory=/opt/sbnuget` 保证 `appsettings.json`、`Data/`、`Logs/` 的相对路径正确
- `ASPNETCORE_ENVIRONMENT=Production` 时默认不输出到命令行，日志写入 `Logs/`
- `ReadWritePaths=/opt/sbnuget` 允许程序写入 `Data/`（含 `.tmp`、`.bundle`）和 `Logs/`
- 如果放在 Nginx 后面，把 `--urls` 改为 `http://127.0.0.1:5000`，只监听本机回环地址
- `ProtectHome=true` 不影响本目录，部署路径不要放在用户 home 下

## 4. systemd 进程监控与 PID 文件

`Sb.Nuget.sh` 最后使用的是：

```sh
exec "$DIR/Sb.Nuget" "$@"
```

`exec` 会让 shell 进程被实际程序替换，而不是留下一个 shell 父进程。因此：

- systemd 跟踪的主进程就是 `Sb.Nuget`
- `Type=simple` 可以正常判断进程是否退出
- `Restart=always` 可以在程序崩溃或退出后自动拉起
- systemd 默认使用 cgroup 管理服务进程，不需要 PID 文件

查看主进程：

```bash
systemctl show -p MainPID sbnuget
systemctl status sbnuget
```

**不需要额外写 PID 文件。** `PIDFile=` 主要用于 `Type=forking` 的传统守护进程；当前服务使用 `Type=simple` + `exec`，PID 文件反而可能过期或与 systemd 的主进程判断不一致。

需要注意 systemd 只能监控“进程是否存活”，不能自动判断 HTTP 服务是否健康。`Restart=always` 不会重启一个进程仍在、但 HTTP 接口卡住的服务。需要 HTTP 健康检查时，请使用外部监控：

```bash
curl --fail --silent http://127.0.0.1:5000/health
```

不建议直接依赖 `WatchdogSec=`，除非应用主动实现 `sd_notify` 心跳；当前程序没有这套集成。

如果希望启动判定更严格，可以把 `Type=simple` 改为：

```ini
Type=exec
```

`Type=exec` 会等待 `execve` 成功；但它仍然不等于 HTTP 健康检查。

## 5. 启动和管理

```bash
sudo systemctl daemon-reload
sudo systemctl enable --now sbnuget
sudo systemctl status sbnuget
```

查看实时服务状态：

```bash
sudo journalctl -u sbnuget -f
```

生产和调试日志主要写入：

```text
/opt/sbnuget/Logs/yyyy-MM_000.log
```

查看日志：

```bash
ls -lh /opt/sbnuget/Logs/
tail -f /opt/sbnuget/Logs/$(date +%Y-%m)-000.log
```

健康检查：

```bash
curl http://127.0.0.1:5000/health
```

停止 / 重启：

```bash
sudo systemctl stop sbnuget
sudo systemctl restart sbnuget
```

## 6. 配置密钥

不要把真实密码和 API Key 提交到仓库。推荐做法：

### 方式 A：直接写 `appsettings.json`

```json
"Authentication": {
  "Credentials": [
    {
      "Username": "publisher",
      "Password": "replace-with-a-strong-password"
    }
  ],
  "ApiKeys": [
    { "Key": "replace-with-a-long-random-key" }
  ]
}
```

然后：

```bash
sudo chown sbnuget:sbnuget /opt/sbnuget/appsettings.json
sudo chmod 600 /opt/sbnuget/appsettings.json
```

### 方式 B：systemd EnvironmentFile

创建：

```bash
sudo mkdir -p /etc/sbnuget
sudo nano /etc/sbnuget/sbnuget.env
```

内容：

```text
Authentication__Credentials__0__Username=publisher
Authentication__Credentials__0__Password=replace-with-a-strong-password
Authentication__ApiKeys__0__Key=replace-with-a-long-random-key
```

设置权限：

```bash
sudo chown root:sbnuget /etc/sbnuget/sbnuget.env
sudo chmod 640 /etc/sbnuget/sbnuget.env
```

在 service 中启用：

```ini
EnvironmentFile=-/etc/sbnuget/sbnuget.env
```

然后重启：

```bash
sudo systemctl restart sbnuget
```

## 7. 升级

```bash
sudo systemctl stop sbnuget
sudo cp -a artifacts/linux-x64/. /opt/sbnuget/
sudo chown -R sbnuget:sbnuget /opt/sbnuget
sudo chmod +x /opt/sbnuget/Sb.Nuget /opt/sbnuget/Sb.Nuget.sh
sudo systemctl start sbnuget
```

升级时保留：

```text
Data/
Logs/
```

不要删除 `Data/`，它包含 SQLite 数据库、包和符号文件。

## 8. 备份

备份 `Data/` 和 `Logs/`：

```bash
sudo systemctl stop sbnuget
sudo tar -czf sbnuget-backup-$(date +%F).tar.gz -C /opt/sbnuget Data Logs appsettings.json
sudo systemctl start sbnuget
```

## 9. Windows 部署

Windows 不建议直接把当前 exe 注册成 Windows Service；它是控制台程序。可以使用 NSSM 或计划任务：

```powershell
nssm install Sb.Nuget "C:\SbNuget\Sb.Nuget.cmd"
nssm set Sb.Nuget AppDirectory "C:\SbNuget"
nssm set Sb.Nuget Start SERVICE_AUTO_START
nssm start Sb.Nuget
```

Windows 下依然通过 `Sb.Nuget.cmd` 启动，以保留 `Data/.bundle` 清理和临时目录设置。

## 10. Nginx 子路径 `/nuget/` 部署

不能只靠 Nginx 把按 `/` 构建的 SPA 改到 `/nuget/`。前端资源路径、Vue Router base 和 API base 都是构建时写入的，必须重新构建前端并设置应用 `PathBase`。

### 应用配置

`appsettings.json`：

```json
"PathBase": "/nuget"
```

### 重新构建前端并发布

使用发布脚本的 `-BasePath` 参数：

```powershell
.\publish.ps1 -BasePath /nuget/
```

Linux：

```bash
pwsh ./publish.ps1 -Platform linux -BasePath /nuget/
```

脚本会自动：

- 用 `VITE_BASE_PATH=/nuget/` 构建前端
- 将发布目录 `appsettings.json` 的 `PathBase` 设置为 `/nuget`

也可以手动设置：

```powershell
$env:VITE_BASE_PATH = "/nuget/"
.\publish.ps1
```

并同步修改 `appsettings.json`：

```json
"PathBase": "/nuget"
```

`VITE_BASE_PATH` 必须是 `/nuget/`，`PathBase` 写成 `/nuget`，两者不要带错斜杠。

构建后：

- 页面地址：`https://example.com/nuget/`
- 源地址：`https://example.com/nuget/v3/index.json`
- 登录地址：`https://example.com/nuget/login`

### Nginx 配置

保留 `/nuget/` 前缀转发给后端，同时让应用自己配置 `PathBase=/nuget`：

```nginx
location = /nuget {
    return 301 /nuget/;
}

location /nuget/ {
    proxy_pass http://127.0.0.1:5000/nuget/;

    proxy_http_version 1.1;
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_set_header X-Forwarded-Host $host;
    proxy_set_header X-Forwarded-Prefix /nuget;

    # 允许大包上传；按需调整
    client_max_body_size 8g;
    proxy_request_buffering off;
    proxy_read_timeout 300s;
    proxy_send_timeout 300s;
}
```

注意：

- `proxy_pass` 末尾要保留 `/nuget/`，不要把前缀剥掉
- 应用配置 `PathBase=/nuget` 后，`/nuget/login`、`/nuget/api/ui/*`、`/nuget/v3/*` 才能正确生成
- 不要使用 `proxy_pass http://127.0.0.1:5000/;` 再期望应用自己知道 `/nuget`；路径处理会不一致
- 如果前端只按 `/` 构建，Nginx 改写路径后 Vue Router 和 API 仍会请求 `/api`、`/assets`，不能完整支持子路径
- 如果不想重新构建前端，建议直接部署在独立域名或根路径，例如 `https://nuget.example.com/`

### 验证

```bash
curl https://example.com/nuget/health
curl https://example.com/nuget/v3/index.json
```

NuGet 客户端使用的源：

```text
https://example.com/nuget/v3/index.json
```

Push 和私有源还原的地址也要使用这个带 `/nuget/` 的 URL。
