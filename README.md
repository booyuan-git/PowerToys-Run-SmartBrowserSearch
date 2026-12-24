# Smart Browser Search for PowerToys Run

A PowerToys Run plugin that searches Chromium browser **history** and **bookmarks** with Omnibox-style ranking, URL deduplication, and offline website favicons.

一个提供类 Chrome 地址栏（Omnibox）排序体验的 PowerToys Run 浏览器历史与书签搜索插件，支持 URL 归一化去重与离线网站图标显示。

## 主要特性

- **多维相关性排序**：基于 `visit_count`、`typed_count`、最近访问时间（半衰期衰减）、书签权重、匹配位置（域名 / 路径段 / 标题前缀与词边界）及 `Network Action Predictor` 预测记录综合评分；支持空格多词 AND 匹配（如 `androws git`）。
- **URL 归一化与去重**：自动剔除常见跟踪参数（如 `utm_*`、`fbclid`、`gclid`、`spm`、`clickStart`、`qt_source`、`scode` 等），合并重复的历史与书签记录并累加访问次数。
- **书签与历史融合**：同时检索 `Bookmarks`、`History` 与预测记录，副标题标注书签文件夹及访问次数（如 `[★ Work · 16x] URL`）。
- **离线 Favicon 图标**：直接从浏览器本地 `Favicons` 数据库提取最高分辨率图标，按内容哈希去重缓存至 `%LOCALAPPDATA%\SmartBrowserSearch\Favicons\`，支持内网站点，无网络请求。
- **快捷操作**：`Ctrl+C` 复制 URL，`Ctrl+M` 复制为 Markdown 链接 `[Title](URL)`。

## 支持的浏览器

Google Chrome（含 Beta / Dev / Canary）、Microsoft Edge（含 Beta / Dev / Canary）、Brave、Vivaldi、Arc、Opera / Opera GX、Chromium、Cent Browser、Thorium、NAVER Whale、Wavebox。

## 安装

1. 前往 [Releases](https://github.com/booyuan-git/PowerToys-Run-SmartBrowserSearch/releases/latest) 下载对应架构的压缩包：
   - 大多数 Windows 电脑：`SmartBrowserSearch-<version>-x64.zip`
   - ARM64 设备：`SmartBrowserSearch-<version>-ARM64.zip`
2. 退出 PowerToys，将解压出的 `SmartBrowserSearch` 文件夹放入：
   ```text
   %LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins\
   ```
3. 重新启动 PowerToys。

> 升级版本时请先退出 PowerToys，删除旧的 `SmartBrowserSearch` 目录后再放入新版本。

## 使用说明

- **默认触发词**：`bs`（如 `bs androws`），同时支持全局搜索（`IsGlobal: true`）。可在 PowerToys 设置页自行修改触发词。
- **常用配置项**（PowerToys 设置 → PowerToys Run → 插件 → Smart Browser Search）：
  - `Maximum number of results`：最大返回条数（默认 `15`）
  - `Browser profile`：指定浏览器配置文件名称；留空则加载全部 Profile
  - `Include bookmarks` / `Include history`：是否包含书签 / 历史
  - `Deduplicate URLs` / `Extra ignored query params`：是否去重及追加忽略的查询参数（逗号分隔）
  - `Bookmark score bonus`：书签额外加分（默认 `25`）
  - `Global score boost`：全局搜索分数偏移（默认 `0`）
  - `Show website favicons`：是否显示网站图标（默认开启）

## 本地构建与测试

需要 .NET 9 SDK（Windows 安装插件）与 .NET 8 SDK（运行核心库单元测试）。

```powershell
# Windows 本地构建并安装到 PowerToys
.\publish.ps1 -Platform x64
```

```bash
# 运行跨平台核心库单元测试
dotnet test tests/SmartBrowserSearch.Core.Tests/SmartBrowserSearch.Core.Tests.csproj -c Release
```
