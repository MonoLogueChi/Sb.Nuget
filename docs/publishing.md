# 发布说明

`publish.ps1` 会构建前端，并发布 self-contained 单文件程序，不依赖目标机器安装 .NET 运行时。

## 简单用法

```powershell
# 同时发布 Windows x64 和 Linux x64
.\publish.ps1

# 只发布 Windows x64
.\publish.ps1 win

# 只发布 Linux x64
.\publish.ps1 linux

# 清理旧输出后重新发布
.\publish.ps1 -Clean

# 跳过前端构建（前端已构建过）
.\publish.ps1 -SkipFrontendBuild

# 发布到 /nuget/ 子路径
.\publish.ps1 -BasePath /nuget/
```

`-BasePath /nuget/` 会：

- 用 `VITE_BASE_PATH=/nuget/` 构建前端
- 把发布目录 `appsettings.json` 的 `PathBase` 设置为 `/nuget`
- 适配 Vue Router、API 请求、静态资源和 Configure 页面生成的源地址

如果配合 `-SkipFrontendBuild` 使用，必须确保之前已经用相同的 `VITE_BASE_PATH` 构建过前端。

## 参数

| 参数 | 可选值 | 默认值 | 说明 |
|---|---|---|---|
| `Platform` | `all` / `win` / `linux` | `all` | 发布目标平台 |
| `BasePath` | 路径字符串 | 空 | 应用的子路径，例如 `/nuget/`；会同时设置前端 base 和发布配置的 `PathBase` |
| `Clean` | 开关 | 关闭 | 发布前清理生成文件；保留 `Data` |
| `SkipFrontendBuild` | 开关 | 关闭 | 跳过 `bun install` / `bun run build` |

## 输出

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

Windows：

```powershell
.\artifacts\win-x64\Sb.Nuget.cmd
```

Linux：

```bash
chmod +x artifacts/linux-x64/Sb.Nuget artifacts/linux-x64/Sb.Nuget.sh
./artifacts/linux-x64/Sb.Nuget.sh
```

启动器会先切换到程序所在目录，并把 `TMP` / `TEMP` / `TMPDIR` 设置到程序目录下的 `Data/.tmp`。这样 ASP.NET Core 处理 multipart 上传不依赖系统临时目录权限。因此 `appsettings.json` 和默认的 `Data/` 都相对于程序目录解析。

单文件程序仍需要把 SQLite 原生库解包到 `Data/.bundle`。启动器会在每次启动前清理一次 `Data/.bundle`；程序退出时不清理，目录会保留到下次启动时再删除。

## 发布参数

脚本固定使用：

```text
PublishSingleFile=true
SelfContained=true
IncludeNativeLibrariesForSelfExtract=true
EnableCompressionInSingleFile=true
```

同时关闭调试符号、XML 文档、静态 Web 资产清单和 IIS `web.config`，发布目录只保留程序、启动器和 `appsettings.json`。

## 配置

发布目录中的 `appsettings.json` 是可编辑的运行时配置。完整配置说明见 [configuration.md](configuration.md)。

Linux systemd service 文件、目录权限、升级和备份见 [deployment.md](deployment.md)。
