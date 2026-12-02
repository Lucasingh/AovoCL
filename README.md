# AovoCL

参考 [PCL2](https://github.com/Hex-Dragon/PCL2) 架构开发的 Minecraft 启动器，使用 C# / .NET 8 + Avalonia UI，支持 Windows / Linux / macOS。

## 功能

- **原版一键启动**：版本清单 → 补全文件 → 自动 Java → 拼装参数 → 拉起游戏
- **版本管理**：多游戏文件夹、自动分类（收藏 / 模组 / 原版类 / 其他）、语义化版本排序、收藏夹、版本隔离
- **下载加速**：默认 BMCLAPI 镜像、失败回退官方、多文件并发 + 大文件 Range 分片、SHA1 校验
- **自动 Java**：本机无 Java 时自动下载 JRE
- **离线账户**：离线 UUID 生成，与官方行为一致
- **独立日志页**：启动日志实时回流

## 下载

- 官网：<https://lucasingh.github.io/download>
- 蓝奏云（国内推荐）：<https://wwbgb.lanzoul.com/b01i61qfba>（密码 `i3xf`）
- GitHub Releases：<https://github.com/Lucasingh/Lucasingh.github.io/releases>

安装包自带 .NET 8 运行时，无需额外安装。

## 构建

需要 .NET 8 SDK。

```powershell
dotnet build AovoCL.sln
dotnet run --project src\AovoCL.Desktop
```

命令行验证工具：

```powershell
dotnet run --project src\AovoCL.Cli -- versions
dotnet run --project src\AovoCL.Cli -- install 1.20.1 --dir C:\path\to\game
dotnet run --project src\AovoCL.Cli -- launch 1.20.1 --dir C:\path\to\game --name Steve
```

## 目录结构

```
src/
├─ AovoCL.Core              # 启动核心（无 UI 依赖，跨平台）
│  ├─ VersionManagement/    # 多文件夹 / 扫描 / 分类 / 隔离 / 偏好持久化
│  ├─ Net.cs                # 镜像映射、并发下载、分片
│  ├─ GameInstaller.cs      # 客户端 / 依赖库 / 资源 / natives 补齐
│  ├─ Java.cs               # Java 探测与自动下载
│  └─ LauncherService.cs    # 对外门面
├─ AovoCL.Desktop          # Avalonia 界面
└─ AovoCL.Cli              # 命令行验证工具
installer/                  # Inno Setup 打包脚本
scripts/                    # 发布脚本（release.ps1 / publish-site.ps1）
web/docs/                   # 官网（VitePress）
release-notes/              # 各版本更新说明
```

## 发布

```powershell
# 打包（自包含 win-x64 + 安装包），产物在 dist/
powershell -ExecutionPolicy Bypass -File scripts\release.ps1

# 把网站同步到官网仓库
powershell -ExecutionPolicy Bypass -File scripts\publish-site.ps1 -Message "docs: 更新首页"
```

## 相关仓库

| 仓库 | 用途 |
| --- | --- |
| [Lucasingh/AovoCL](https://github.com/Lucasingh/AovoCL) | 源码（本仓库） |
| [Lucasingh/Lucasingh.github.io](https://github.com/Lucasingh/Lucasingh.github.io) | 官网部署与发行版下载 |

## 许可证

[MIT](LICENSE)
