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
Database__ConnectionString=Data Source=/var/lib/sbnuget/sb.nuget.db
UiAuth__Users__0__Username=admin
UiAuth__Users__0__Password=change-me
```

Windows PowerShell：

```powershell
$env:Database__ConnectionString = "Data Source=D:/SbNuget/DataBase/sb.nuget.db"
```

## 默认数据目录

默认 SQLite 数据库路径：

```json
"Database": {
  "Type": "Sqlite",
  "ConnectionString": "Data Source=DataBase/sb.nuget.db"
}
```

启动时会自动创建 `DataBase` 目录和数据库文件。该目录已加入 `.gitignore`。

包文件默认存储路径为程序当前工作目录下的 `packages`。如需集中管理，可改为：

```json
"Storage": {
  "Type": "FileSystem",
  "Path": "DataBase/packages"
}
```

## 基础配置

| 配置项 | 默认值 | 说明 |
|---|---|---|
| `ApiKey` | 空 | 旧版单 API Key，留空表示不启用 |
| `PathBase` | 空 | 应用挂载路径，例如 `/nuget`；为空表示 `/` |
| `RunMigrationsAtStartup` | `true` | 启动时自动执行数据库迁移 |
| `PackageDeletionBehavior` | `Unlist` | `Unlist` 或 `HardDelete` |
| `AllowPackageOverwrites` | `false` | 是否允许覆盖同版本包 |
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
  "MaxPackageSizeGiB": 8
}
```

使用 `PathBase` 时，前端构建需要设置相同的 base：

```powershell
$env:VITE_BASE_PATH = "/nuget/"
bun run build
```

## NuGet API 鉴权

NuGet 客户端使用 API Key 或 Basic Auth。它与 Web UI 登录完全独立。

推荐使用 `Authentication:ApiKeys`：

```json
"Authentication": {
  "ApiKeys": [
    { "Key": "replace-with-a-long-random-key" }
  ]
}
```

也可以使用 Basic Auth：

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

推送示例：

```bash
dotnet nuget push package.1.0.0.nupkg \
  -s http://localhost:5000/v3/index.json \
  --api-key replace-with-a-long-random-key \
  --allow-insecure-connections
```

## Web UI 登录

```json
"UiAuth": {
  "Enabled": true,
  "CookieName": "SbNuget.Ui",
  "SessionMinutes": 480,
  "Users": [
    { "Username": "admin", "Password": "change-me" }
  ]
}
```

说明：

- 密码按明文保存，仅适合本地或内网部署
- 生产环境请通过环境变量或 secrets 注入，不要提交真实密码
- `Enabled: false` 时跳过 UI 登录
- UI Cookie 与 NuGet API Key / Basic Auth 不共享

## Web UI 选项

```json
"Ui": {
  "Title": "Sb.Nuget",
  "PageSize": 20,
  "MaxUploadFiles": 20,
  "UseEmbeddedAssets": false
}
```

| 配置项 | 说明 |
|---|---|
| `Title` | 浏览器标题和页面品牌 |
| `PageSize` | 包列表每页数量 |
| `MaxUploadFiles` | 单次批量上传文件数上限 |
| `UseEmbeddedAssets` | 是否强制使用程序集内嵌前端；发布时通常由程序自动判断 |

## 数据库

当前仅支持 SQLite：

```json
"Database": {
  "Type": "Sqlite",
  "ConnectionString": "Data Source=DataBase/sb.nuget.db"
}
```

SQLite 连接字符串可包含绝对路径：

```json
"Database": {
  "Type": "Sqlite",
  "ConnectionString": "Data Source=/var/lib/sbnuget/DataBase/sb.nuget.db"
}
```

目录不存在时会自动创建。

## 存储

当前仅支持本地文件系统：

```json
"Storage": {
  "Type": "FileSystem",
  "Path": "DataBase/packages"
}
```

`Path` 为空时使用程序当前工作目录下的 `packages`。相对路径相对于工作目录。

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
      "Url": "unix:/var/run/sbnuget/sbnuget.sock"
    }
  }
}
```

说明：

- 确保 socket 所在目录存在且对运行用户可写
- 启动前删除残留 socket 文件，或由 systemd 的 `RuntimeDirectory` 管理
- 可以使用 `curl --unix-socket /var/run/sbnuget/sbnuget.sock http://localhost/health` 测试
- Windows 下建议使用 HTTP 端口；Unix socket 主要用于 Linux 部署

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
      "Url": "unix:/var/run/sbnuget/sbnuget.sock"
    }
  }
}
```

## 日志

```json
"Logging": {
  "IncludeScopes": false,
  "Console": {
    "LogLevel": {
      "Microsoft.Hosting.Lifetime": "Information",
      "Default": "Warning"
    }
  }
}
```

单文件发布默认只启用 Console provider，避免 Windows EventLog 权限问题。

## 只读模式

```json
"IsReadOnlyMode": true
```

只读模式下：

- NuGet 推送、删除、UI 上传返回禁止操作
- 查询、下载、搜索、统计仍可用
