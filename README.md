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

## Web UI

Web UI 是一个 Vue SPA，源码位于 `src/Sb.Nuget.Web/ClientApp`。

开发模式：

```bash
# 终端 1：启动后端
dotnet run --project src/Sb.Nuget/Sb.Nuget.csproj -- --urls http://localhost:5000

# 终端 2：启动前端
cd src/Sb.Nuget.Web/ClientApp
bun install
bun run dev
```

构建前端：

```bash
cd src/Sb.Nuget.Web/ClientApp
bun run build
```

产物输出到 `src/Sb.Nuget/wwwroot`，发布时会嵌入程序集。

单文件发布：

```powershell
# 默认同时发布 Windows x64 和 Linux x64
.\publish.ps1

# 只发布 Windows x64
.\publish.ps1 win

# 只发布 Linux x64
.\publish.ps1 linux

# 清理旧输出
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

如果直接运行 `Sb.Nuget.exe` 出现 `Failed to create directory [%TEMP%\.net\Sb.Nuget\...]`，说明当前环境不允许 apphost 在临时目录解包原生库；改用 `Sb.Nuget.cmd` 即可。它把解包目录设置到程序目录下的 `.bundle`。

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

编辑 `src/Sb.Nuget/appsettings.json`。默认数据库为：

```text
DataBase/sb.nuget.db
```

当前仅支持：

- `Database:Type`：`Sqlite`
- `Storage:Type`：`FileSystem`

完整配置说明（包括 HTTP 端口、h2c、Unix socket）见 [docs/configuration.md](docs/configuration.md)。

## 许可证

MIT
