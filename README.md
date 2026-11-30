# Sb.Nuget

Sb.Nuget 是一个专注于搭建**本地 NuGet 仓库**的轻量级 NuGet 服务器。

本项目继承自以下两个开源项目：

- [bagetter/BaGetter](https://github.com/bagetter/BaGetter.git)
- [loic-sharma/BaGet](https://github.com/loic-sharma/BaGet.git)

## 特点

- 仅使用本地文件系统存储包内容
- 仅使用 SQLite 数据库
- 支持 NuGet 包上传、查询、下载和符号包
- 基于 .NET 11

## 快速开始

```bash
dotnet run --project src/Sb.Nuget/Sb.Nuget.csproj -- --urls http://localhost:5000
```

推送包：

```bash
dotnet nuget push your-package.1.0.0.nupkg \
  -s http://localhost:5000/v3/index.json \
  --allow-insecure-connections
```

递归推送当前目录下所有 `.nupkg`（必须显式指定源）：

```powershell
.\push-nupkgs.ps1 -Source bsd-nuget
```

常用参数：

```powershell
.\push-nupkgs.ps1 -Source bsd-nuget -AllowInsecureConnections
.\push-nupkgs.ps1 -Source bsd-nuget -Path D:\packages -SkipDuplicate
.\push-nupkgs.ps1 -Source bsd-nuget -ApiKey "your-api-key"
.\push-nupkgs.ps1 -Source bsd-nuget -IncludeSymbols
```

`-Source` 是必填参数，可以为 NuGet 源名称或源 URL。如果没有传 `-ApiKey`，脚本会使用环境变量 `NUGET_API_KEY`（由 `dotnet nuget push` 自动读取）。默认不推送符号包，需要时加 `-IncludeSymbols`。

## Web UI

Web UI 使用 ASP.NET Core Razor Pages + HTMX，由服务端直接渲染，不使用 Vue。

UI 样式和本地静态资源源码位于：

```text
src/Sb.Nuget/UI/
  styles/
  static/
```

构建 UI 静态资源：

```bash
cd src/Sb.Nuget/UI
bun install
bun run build
```

产物输出到 `src/Sb.Nuget/UI/dist`，然后作为 `ui/**` 嵌入程序集。源码和发布目录都不需要 `wwwroot`。

开发运行：

```bash
dotnet run --project src/Sb.Nuget/Sb.Nuget.csproj -- --urls http://localhost:5000
```

`PathBase` 是运行时配置，修改后不需要重新构建 UI。

单文件发布：

单文件发布：

```powershell
# 默认同时发布 Windows x64 和 Linux x64
.\publish.ps1

# 只发布 Windows x64
.\publish.ps1 win

# 只发布 Linux x64
.\publish.ps1 linux

# 清理旧输出（保留 Data/ 数据目录）
.\publish.ps1 -Clean
```

发布产物：

```text
artifacts/
  win-x64/
    Sb.Nuget.exe
    Sb.Nuget.cmd
    appsettings.json
  linux-x64/
    Sb.Nuget
    Sb.Nuget.sh
    appsettings.json
```

Windows 使用启动器：

```powershell
.\artifacts\win-x64\Sb.Nuget.cmd
```

Linux：

```bash
chmod +x artifacts/linux-x64/Sb.Nuget artifacts/linux-x64/Sb.Nuget.sh
./artifacts/linux-x64/Sb.Nuget.sh
```

SQLite 原生库需要单文件运行时解包到 `Data/.bundle`。启动器会在每次启动前清理一次 `Data/.bundle`；程序退出时不清理，目录会保留到下次启动时再删除。

如果直接运行 `Sb.Nuget.exe` 出现 `Failed to create directory [%TEMP%\.net\Sb.Nuget\...]`，说明当前环境不允许 apphost 在临时目录解包原生库；改用 `Sb.Nuget.cmd` 即可。它把解包目录设置到程序目录下的 `Data/.bundle`。

发布细节见 [docs/publishing.md](docs/publishing.md)。

登录配置在 `src/Sb.Nuget/appsettings.json` 的 `UiAuth` 节点：

```json
"UiAuth": {
  "Enabled": true,
  "Users": [
    { "Username": "admin", "Password": "change-me" }
  ]
}
```

请修改默认密码。前端登录与 NuGet API 的 API Key / Basic Auth 是两套独立机制。

## 配置

编辑 `src/Sb.Nuget/appsettings.json`。默认所有数据放在 `Data/`：

```text
Data/
  DataBase/sb.nuget.db
  packages/
  symbols/
  .tmp/
```

当前仅支持：

- `Database:Type`：`Sqlite`
- `Storage:Type`：`FileSystem`
- `PackageOverwriteWindowHours`：上传后允许覆盖的小时数，默认 `24`

日志使用 ZLogger，默认写入 `Logs/`，按月滚动、单文件 30 MB，日志永久保留。生产环境默认不输出到命令行，可通过 `Logging:Console:Enabled` 打开。

完整配置说明（包括 HTTP 端口、h2c、Unix socket）见 [docs/configuration.md](docs/configuration.md)。

Linux systemd 部署、service 文件、权限和升级说明见 [docs/deployment.md](docs/deployment.md)。

## 许可证

MIT
