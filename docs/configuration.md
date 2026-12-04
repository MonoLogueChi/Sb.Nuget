# 配置说明

Sb.Nuget 使用 ASP.NET Core 标准配置系统。主配置文件：

```text
src/Sb.Nuget/appsettings.json
```

发布后为发布目录下的：

```text
appsettings.json
```

`appsettings.json` 只包含有效 JSON，不支持注释。下面的示例都是可选的配置片段，按需合并到 `appsettings.json`。

## 配置来源

优先级从低到高：

1. `appsettings.json`
2. `appsettings.{Environment}.json`
3. 环境变量
4. 命令行参数
5. `/run/secrets` 下的 key-per-file

环境变量使用双下划线表示层级，例如：

```text
Database__ConnectionString=Data Source=/var/lib/sbnuget/Data/DataBase/sb.nuget.db
UiAuth__Users__0__Username=admin
UiAuth__Users__0__Password=change-me
```

Windows PowerShell：

```powershell
$env:Database__ConnectionString = "Data Source=D:/SbNuget/Data/DataBase/sb.nuget.db"
```

## 默认数据目录

默认所有运行时数据统一放在 `Data/` 下：

```text
Data/
  DataBase/
    sb.nuget.db
  packages/
  symbols/
  .tmp/
  .bundle/
```

默认 SQLite 数据库路径：

```json
"Database": {
  "Type": "Sqlite",
  "ConnectionString": "Data Source=Data/DataBase/sb.nuget.db"
}
```

包和符号文件的默认存储根目录：

```json
"Storage": {
  "Type": "FileSystem",
  "Path": "Data"
}
```

启动时会自动创建所需目录。`Data/` 已加入 `.gitignore`。

上传大文件时 ASP.NET Core 和上传服务都使用 `Data/.tmp`。发布启动器也会把 `TMP` / `TEMP` / `TMPDIR` 设置到程序目录下的 `Data/.tmp`。

## 基础配置

| 配置项 | 默认值 | 说明 |
|---|---|---|
| `ApiKey` | 空 | 旧版单 API Key，留空表示不启用 |
| `PathBase` | 空 | 应用挂载路径，例如 `/nuget`；为空表示 `/` |
| `RunMigrationsAtStartup` | `true` | 启动时自动执行数据库迁移 |
| `PackageDeletionBehavior` | `Unlist` | `Unlist` 或 `HardDelete` |
| `AllowPackageOverwrites` | `false` | 是否允许覆盖同版本包 |
| `PackageOverwriteWindowHours` | `24` | 上传后多少小时内允许覆盖同版本包；`0` 关闭窗口 |
| `IsReadOnlyMode` | `false` | 只读模式，禁止上传和删除 |
| `Urls` | 空 | 见下方 Kestrel 配置说明 |
| `MaxPackageSizeGiB` | `8` | 单个包最大大小 |
| `MaxVersionsPerPackage` | 空 | 每个包最大版本数，空表示不限制 |

示例：

```json
{
  "PathBase": "/nuget",
  "IsReadOnlyMode": false,
  "AllowPackageOverwrites": false,
  "PackageOverwriteWindowHours": 24,
  "MaxPackageSizeGiB": 8
}
```

### 上传后覆盖窗口

默认允许在上传后的 24 小时内覆盖同一个包 ID + 版本号：

```json
"PackageOverwriteWindowHours": 24
```

- `24`：上传后 24 小时内允许覆盖
- `0`：关闭时间窗口
- `AllowPackageOverwrites: true` 仍然表示始终允许覆盖
- `AllowPackageOverwrites: PrereleaseOnly` 仍然表示仅允许覆盖预发布包

覆盖窗口与上传顺序无关，只比较数据库中该版本的 `Published` 时间。

Razor Pages UI 会在运行时根据 `PathBase` 生成页面、静态资源和链接，因此修改子路径不需要重新构建 UI。可以手动修改配置，或使用发布脚本写入发布配置：

```powershell
.\publish.ps1 -BasePath /nuget/
```

Nginx 子路径部署的完整示例见 [deployment.md](deployment.md#10-nginx-子路径-nuget-部署)。

## NuGet 鉴权

NuGet 客户端有两套独立机制：

- **私有源还原**：使用 Basic Auth 的 `Username` + `Password`
- **Push 包**：使用 API Key

API Key 不能用于还原私有源。Web UI 登录与这两者完全独立。

### 1. 私有源还原（主要场景）

#### 服务端配置

在 `appsettings.json` 中配置允许还原的用户名和密码：

```json
"Authentication": {
  "Credentials": [
    {
      "Username": "publisher",
      "Password": "replace-with-a-strong-password"
    }
  ]
}
```

也可以用环境变量：

```powershell
$env:Authentication__Credentials__0__Username = "publisher"
$env:Authentication__Credentials__0__Password = "replace-with-a-strong-password"
```

如果没有配置 `Authentication:Credentials`，NuGet 还原接口就是匿名的，客户端不需要提供用户名和密码。

#### 客户端 `NuGet.config`

在项目或解决方案根目录创建 `NuGet.config`：

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="Sb.Nuget" value="http://localhost:5000/v3/index.json" />
  </packageSources>
  <packageSourceCredentials>
    <Sb.Nuget>
      <add key="Username" value="publisher" />
      <add key="ClearTextPassword" value="replace-with-a-strong-password" />
    </Sb.Nuget>
  </packageSourceCredentials>
</configuration>
```

说明：

- `packageSourceCredentials` 下的 XML 元素名必须和 `<add key="...">` 的源名称一致
- 源名称应使用合法 XML 元素名，不要包含空格；推荐使用 `Sb.Nuget`
- `ClearTextPassword` 是明文密码；生产环境请限制 `NuGet.config` 的访问权限
- Windows 下也可以使用 `Password` 保存加密后的密码，通过 `dotnet nuget add source` 生成
- 这个 `NuGet.config` 可以放在仓库根目录，`dotnet restore` 会自动读取
- 也可以合并到用户级 NuGet 配置：`%AppData%\NuGet\NuGet.Config`

#### 用 .NET CLI 添加凭据

```powershell
dotnet nuget add source http://localhost:5000/v3/index.json `
  --name Sb.Nuget `
  --username publisher `
  --password replace-with-a-strong-password `
  --store-password-in-clear-text
```

Windows 上如果希望保存加密密码，可以去掉 `--store-password-in-clear-text`。

#### 用 nuget.exe 添加凭据

```powershell
nuget sources add `
  -Name Sb.Nuget `
  -Source http://localhost:5000/v3/index.json `
  -UserName publisher `
  -Password replace-with-a-strong-password
```

#### 验证还原

```powershell
dotnet nuget list source
dotnet restore
```

如果还原仍然失败，请确认：

1. `NuGet.config` 的源名称与凭据节点名称完全一致
2. 服务端 `Authentication:Credentials` 中的用户名、密码与客户端一致
3. 客户端访问的是 `/v3/index.json`，不是站点根地址
4. 使用了 HTTP 时，命令行需要加 `--allow-insecure-connections`

### 2. Push 包（API Key）

Push 使用 API Key，和还原凭据是两套机制。

服务端配置：

```json
"Authentication": {
  "ApiKeys": [
    { "Key": "replace-with-a-long-random-key" }
  ]
}
```

环境变量：

```powershell
$env:Authentication__ApiKeys__0__Key = "replace-with-a-long-random-key"
```

`dotnet nuget push`：

```bash
dotnet nuget push package.1.0.0.nupkg \
  -s http://localhost:5000/v3/index.json \
  --api-key replace-with-a-long-random-key \
  --allow-insecure-connections
```

`nuget.exe`：

```powershell
nuget push package.1.0.0.nupkg `
  -Source http://localhost:5000/v3/index.json `
  -ApiKey replace-with-a-long-random-key
```

### 3. 永久保存 Push 的 API Key

`--api-key` 本身是单次参数，但 `dotnet nuget push` 在未传 `--api-key` 时会读取
`NUGET_API_KEY` 环境变量。把变量保存到用户环境即可实现永久保存。

Windows PowerShell：

```powershell
[Environment]::SetEnvironmentVariable(
  "NUGET_API_KEY",
  "replace-with-a-long-random-key",
  "User"
)
```

重新打开终端后推送：

```powershell
dotnet nuget push <package.nupkg> --source "Sb.Nuget" --allow-insecure-connections
```

Linux / macOS：

```bash
echo 'export NUGET_API_KEY="replace-with-a-long-random-key"' >> ~/.bashrc
source ~/.bashrc
```

符号包使用单独的环境变量：

```powershell
$env:NUGET_SYMBOL_API_KEY = "replace-with-a-symbol-key"
```

传统 `nuget.exe` 可以为源保存 API Key：

```powershell
nuget setApiKey "replace-with-a-long-random-key" `
  -Source http://localhost:5000/v3/index.json
```

说明：

- `NUGET_API_KEY` 是用户级环境变量，不需要每次传 `--api-key`
- 环境变量会暴露给当前用户启动的进程，不要使用机器级变量或提交到仓库
- API Key 只用于 Push，不要写进还原用的 `NuGet.config`
- `Authentication:Credentials` 也可以用于 Push 的 Basic Auth
- NuGet CLI 凭据与 Web UI 登录完全独立
- API Key 可以配置多个，轮换时保留旧 key 一段时间即可

## Web UI 登录

```json
"UiAuth": {
  "Enabled": true,
  "CookieName": "SbNuget.Ui",
  "SessionMinutes": 480,
  "Users": [
    { "Username": "admin", "Password": "change-me", "Role": "Admin" },
    { "Username": "reader", "Password": "change-me-too", "Role": "User" }
  ]
}
```

说明：

- `Role: "Admin"`：可以访问 Upload、Manage，并调用上传和 List/Unlist API
- `Role: "User"`：只读用户，不显示 Upload 和 Manage 页面
- `Role` 省略时默认为 `User`
- 至少应配置一个 `Admin` 用户，否则没有用户能上传或管理包
- 密码按明文保存，仅适合本地或内网部署
- 生产环境请通过环境变量或 secrets 注入，不要提交真实密码
- `Enabled: false` 时跳过 UI 登录，并视为拥有管理权限（仅适合本地开发）
- UI Cookie 与 NuGet API Key / Basic Auth 不共享

## Web UI 选项

```json
"Ui": {
  "Title": "Sb.Nuget",
  "SourceName": "Sb.Nuget",
  "PageSize": 20,
  "MaxUploadFiles": 20
}
```

| 配置项 | 说明 |
|---|---|
| `Title` | 浏览器标题和页面品牌 |
| `SourceName` | Configure 页面显示的默认 NuGet 源名称 |
| `PageSize` | 包列表每页数量 |
| `MaxUploadFiles` | 单次批量上传文件数上限 |

UI 静态资源始终从程序集内嵌资源 `ui/**` 提供，不需要 `wwwroot` 目录。

## 数据库

当前仅支持 SQLite：

```json
"Database": {
  "Type": "Sqlite",
  "ConnectionString": "Data Source=Data/DataBase/sb.nuget.db"
}
```

SQLite 连接字符串可包含绝对路径：

```json
"Database": {
  "Type": "Sqlite",
  "ConnectionString": "Data Source=/var/lib/sbnuget/Data/DataBase/sb.nuget.db"
}
```

目录不存在时会自动创建。

## 存储

当前仅支持本地文件系统：

```json
"Storage": {
  "Type": "FileSystem",
  "Path": "Data"
}
```

`Path` 为空时使用程序当前工作目录；默认配置明确使用 `Data`。包存放在 `Data/packages`，符号存放在 `Data/symbols`。相对路径相对于工作目录。

## 搜索

```json
"Search": {
  "Type": "Database"
}
```

当前仅支持数据库搜索。

## 镜像

```json
"Mirror": {
  "Enabled": false,
  "PackageSource": "https://api.nuget.org/v3/index.json",
  "Legacy": false,
  "PackageDownloadTimeoutSeconds": 600
}
```

启用后会从上游 NuGet 源镜像缺失的包。`Legacy: true` 表示使用 v2 协议。需要认证时：

```json
"Mirror": {
  "Enabled": true,
  "PackageSource": "https://private.example.com/v3/index.json",
  "Authentication": {
    "Type": "Basic",
    "Username": "mirror-user",
    "Password": "mirror-password"
  }
}
```

## 健康检查与统计

```json
"HealthCheck": {
  "Path": "/health",
  "StatusPropertyName": "Status"
},
"Statistics": {
  "EnableStatisticsPage": true,
  "ListConfiguredServices": true
}
```

## 监听端口、h2c 与 Unix Socket

Kestrel 通过 `Kestrel:Endpoints` 配置监听地址。可以同时配置多个 endpoint。

### HTTP 端口

```json
"Kestrel": {
  "Endpoints": {
    "Http": {
      "Url": "http://0.0.0.0:5000"
    }
  }
}
```

也可以使用命令行：

```powershell
.\Sb.Nuget.exe --urls http://0.0.0.0:5000
```

或环境变量：

```powershell
$env:ASPNETCORE_URLS = "http://0.0.0.0:5000"
```

### h2c（明文 HTTP/2）

h2c 是无需 TLS 的 HTTP/2，需要客户端使用 HTTP/2 prior knowledge。建议使用单独端口：

```json
"Kestrel": {
  "Endpoints": {
    "Http": {
      "Url": "http://0.0.0.0:5000"
    },
    "Http2": {
      "Url": "http://0.0.0.0:5001",
      "Protocols": "Http2"
    }
  }
}
```

说明：

- `Protocols: "Http2"` 表示该端口只接受 HTTP/2，可直接用于 h2c
- 同一端口不要同时配置明文 HTTP/1.1 和 h2c；需要协议协商时使用 TLS + `Http1AndHttp2`
- 使用 curl 测试：

```bash
curl --http2-prior-knowledge http://localhost:5001/health
```

### Unix Domain Socket

Linux/macOS 可以使用 Unix socket：

```json
"Kestrel": {
  "Endpoints": {
    "Unix": {
      "Url": "http://unix:/var/run/sbnuget/sbnuget.sock"
    }
  }
}
```

说明：

- Kestrel 配置要求 `http://unix:/absolute/path.sock` 格式
- socket 路径必须是绝对路径
- 确保 socket 所在目录存在且对运行用户可写
- Unix socket 路径长度通常限制在约 107 字节以内
- 启动前删除残留 socket 文件，或由 systemd 的 `RuntimeDirectory` 管理
- 可以使用 `curl --unix-socket /var/run/sbnuget/sbnuget.sock http://localhost/health` 测试
- Windows 下建议使用 HTTP 端口；Unix socket 主要用于 Linux 部署
- 为兼容旧配置，程序会自动把 `unix:/absolute/path.sock` 补成 `http://unix:/absolute/path.sock`

### 同时监听多个 endpoint

```json
"Kestrel": {
  "Endpoints": {
    "Http": {
      "Url": "http://0.0.0.0:5000"
    },
    "Http2": {
      "Url": "http://0.0.0.0:5001",
      "Protocols": "Http2"
    },
    "Unix": {
      "Url": "http://unix:/var/run/sbnuget/sbnuget.sock"
    }
  }
}
```

## 日志（ZLogger）

日志使用 ZLogger。生产环境默认：

- 不输出到命令行
- 写入 `Logs/` 目录
- 按月滚动，单文件最大 30 MB
- 日志永久保留，不自动删除

默认配置：

```json
"Logging": {
  "LogLevel": {
    "Default": "Information",
    "Microsoft.AspNetCore": "Warning",
    "Microsoft.EntityFrameworkCore": "Warning",
    "Microsoft.Hosting.Lifetime": "Information"
  },
  "Console": {
    "Enabled": false
  },
  "File": {
    "Enabled": true,
    "Path": "Logs",
    "RollingInterval": "Month",
    "MaxFileSizeMB": 30
  }
}
```

日志文件示例：

```text
Logs/
  2026-11_000.log
  2026-11_001.log
```

说明：

- `Console:Enabled`：生产默认 `false`；设为 `true` 可在命令行显示日志。Development 环境默认开启
- `File:Enabled`：是否写入日志文件
- `File:Path`：日志目录；相对路径相对于内容根目录
- `File:RollingInterval`：`Day`、`Month`、`Hour`、`Minute`、`Year` 或 `Infinite`，默认 `Month`
- `File:MaxFileSizeMB`：单文件大小上限，默认 `30`
- 日志永久保留，不会自动删除
- `Logging:LogLevel`：全局日志级别，Console 和文件共用

环境变量示例：

```powershell
$env:Logging__Console__Enabled = "true"
$env:Logging__File__Path = "D:/SbNuget/Logs"
$env:Logging__File__MaxFileSizeMB = "30"
```

## 只读模式

```json
"IsReadOnlyMode": true
```

只读模式下：

- NuGet 推送、删除、UI 上传返回禁止操作
- 查询、下载、搜索、统计仍可用
