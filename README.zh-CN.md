# Smart Browser Search

[English](README.md) | **简体中文**

提供类 Chrome 地址栏（Omnibox）排序体验的 Chromium 浏览器**历史记录与书签**搜索工具，支持 URL 归一化去重与离线网站图标显示。现已同时支持 **PowerToys Run** 与 **PowerToys Command Palette（命令面板）**。

## 主要特性

- **多维相关性排序**：基于 `visit_count`、`typed_count`、最近访问时间（14 天半衰期衰减）、书签权重、匹配位置（域名 / 路径段 / 标题前缀与词边界）及 `Network Action Predictor` 预测记录综合评分；支持空格多词 `AND` 匹配（如 `androws git`）。
- **URL 归一化与去重**：自动剔除常见跟踪参数（如 `utm_*`、`fbclid`、`gclid`、`spm`、`clickStart`、`qt_source`、`scode` 等），合并重复的历史与书签记录并累加访问次数。
- **书签与历史融合**：同时检索 `Bookmarks`、`History` 与预测记录，并显示书签文件夹及访问次数标记。
- **离线 Favicon 图标**：直接从浏览器本地 `Favicons` 数据库提取最高分辨率图标，按内容哈希去重缓存至 `%LOCALAPPDATA%\SmartBrowserSearch\Favicons\`，支持内网站点，无网络请求。
- **中英双语适配**：根据 Windows 系统界面语言自动切换描述、设置项与右键菜单文案。
- **快捷操作**：`Ctrl+C` 复制链接，`Ctrl+M` 复制为 Markdown 链接 `[Title](URL)`。

## 支持的浏览器

Google Chrome（含 Beta / Dev / Canary）、Microsoft Edge（含 Beta / Dev / Canary）、Brave、Vivaldi、Arc、Opera / Opera GX、Chromium、Cent Browser、Thorium、NAVER Whale、Wavebox。

## 版本与安装

前往 [Releases](https://github.com/booyuan-git/PowerToys-Run-SmartBrowserSearch/releases/latest) 下载对应版本：

### PowerToys Run 插件（`Smart Browser Search`）

1. 下载 `SmartBrowserSearch-<version>-x64.zip`（或 `ARM64`）。
2. 退出 PowerToys，将解压出的 `SmartBrowserSearch` 文件夹放入：
   ```text
   %LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins\
   ```
3. 重新启动 PowerToys。

> 升级版本时请先退出 PowerToys，删除旧的 `SmartBrowserSearch` 目录后再放入新版本。

- **默认触发词**：`bs`（默认开启全局搜索，可在 PowerToys 设置页自定义）。
- **常用配置项**（`PowerToys 设置 → PowerToys Run → 插件 → Smart Browser Search`）：
  - `最大结果数`（默认 `15`）
  - `浏览器配置 (Profile)`（留空则加载全部 Profile）
  - `包含书签` / `包含历史记录`
  - `URL 去重` / `额外忽略的查询参数`
  - `书签加分权重`（默认 `25`）
  - `全局搜索分数偏移`（默认 `0`）
  - `显示网站图标`（默认开启）

### Command Palette 扩展（`Smart Browser Search for CmdPal`）

以独立进程方式运行，在命令面板中同时提供独立搜索页与全局回退推荐（Fallback）。

> **说明**：CI 生成的 `.msix` 未经过商业签名，安装前需信任自签名证书（证书 `Subject` 须与 `src/SmartBrowserSearch.CmdPal/Package.appxmanifest` 中的 `Identity/@Publisher` 保持一致），或在开发者模式下使用散包注册。

- **方式一：自签名 MSIX 安装**：
  1. 首次在**管理员 PowerShell** 中生成并信任自签名证书：
     ```powershell
     .\scripts\New-DevCert.ps1 -Subject "CN=<Identity-Publisher>"
     Import-Certificate -FilePath ".\certs\SmartBrowserSearch.cer" -CertStoreLocation Cert:\LocalMachine\Root
     ```
     *（将 `<Identity-Publisher>` 替换为 `Package.appxmanifest` 中的 `Publisher` 值；若直接使用 CI 预构建包，则填 `booyuan-git`。）*
  2. 下载 `SmartBrowserSearch-CmdPal-x64.msix`（或 `ARM64`），使用 `signtool` 签名后双击安装：
     ```powershell
     $signtool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin" -Recurse -Filter signtool.exe |
       Where-Object { $_.FullName -like "*\x64\signtool.exe" } |
       Sort-Object FullName -Descending |
       Select-Object -First 1
     & $signtool.FullName sign /fd SHA256 /f ".\certs\SmartBrowserSearch.pfx" /p "SmartBrowserSearchDev!" "SmartBrowserSearch-CmdPal-x64.msix"
     ```
- **方式二：开发者模式调试（免签名）**：
  打开 Windows **设置 → 系统 → 开发者选项 → 开发人员模式**，运行：
  ```powershell
  .\scripts\Register-Dev.ps1 -Platform x64
  ```
- **别名说明**：Command Palette SDK 目前不支持扩展预设默认别名，可在 **命令面板设置 → 扩展 → Smart Browser Search for CmdPal** 中手动设置 `bs`。

## 项目结构

```text
src/
├── SmartBrowserSearch.Core/                          # 共享核心库（排序、去重、SQLite/书签/图标读取）
├── Community.PowerToys.Run.Plugin.SmartBrowserSearch/ # PowerToys Run 插件（ZIP）
└── SmartBrowserSearch.CmdPal/                         # Command Palette 扩展（MSIX）
tests/
└── SmartBrowserSearch.Core.Tests/                     # 跨平台 xUnit 单元测试
scripts/
├── New-DevCert.ps1                                    # 生成 MSIX 自签名证书
└── Register-Dev.ps1                                   # 开发者模式散包注册
```

## 本地构建与测试

需要 .NET 8 SDK（核心库测试）、.NET 9 SDK（PowerToys Run 插件）与 .NET 10 SDK（Command Palette 扩展）。

```powershell
# Windows 本地构建并安装 PowerToys Run 插件
.\publish.ps1 -Platform x64
```

```bash
# 运行跨平台核心库单元测试
dotnet test tests/SmartBrowserSearch.Core.Tests/SmartBrowserSearch.Core.Tests.csproj -c Release
```

## 开源协议

[MIT](LICENSE) © booyuan
