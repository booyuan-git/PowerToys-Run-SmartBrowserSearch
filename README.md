# PowerToys Run - Smart Browser Search

一个更接近 **Chrome 地址栏（Omnibox）** 排序体验的 PowerToys Run 浏览器历史 + 书签搜索插件。

## 为什么写这个插件？

现有的 `TBM13/BrowserSearch` 插件存在几个核心问题：
1. **打分公式只看长度占比**：`query.Length / title.Length`，导致短标题文档很容易碾压长标题的 Git 仓库/常用页面。
2. **忽略关键排序信号**：SQL 查了 `ORDER BY visit_count DESC`，但没有把 `visit_count`、`typed_count`、`last_visit_time` 读出来参与打分。
3. **没有 URL 去重**：同一篇企微文档等页面因为 `clickStart=`、`qt_source=`、`scode=` 等参数不同，会占满整个推荐列表。
4. **不支持书签**：只读 `History`，不读 `Bookmarks`。

## 核心改进

- **Chrome Omnibox 风格多维打分**（[`SearchScorer.cs`](src/SmartBrowserSearch.Core/SearchScorer.cs)）：
  - **空格多词 AND 匹配**（例如 `androws git`）
  - 匹配位置权重：域名 > 路径段精准匹配 > 标题前缀/词边界 > 子串 > 查询参数
  - `log(1 + visit_count)` 访问频次加权
  - `log(1 + typed_count)` 地址栏手动输入加权
  - `last_visit_time` 时间衰减（默认半衰期 14 天）
  - `Bookmarks` 书签额外加分（默认 `+25`，可在设置中调整）
  - `Network Action Predictor` 精准匹配 + 前缀匹配加分
  - 超长跟踪参数 URL 轻微降权
- **URL 归一化与自动去重**（[`UrlNormalizer.cs`](src/SmartBrowserSearch.Core/UrlNormalizer.cs)、[`EntryDeduplicator.cs`](src/SmartBrowserSearch.Core/EntryDeduplicator.cs)）：
  - 默认剥离 `utm_*`、`fbclid`、`gclid`、`spm`、`clickStart`、`qt_source`、`qt_report_identifier`、`scode`、`version`、`platform` 等参数，保留 `tab` 等有效标识
  - 支持在设置中追加自定义忽略参数（逗号分隔）
  - 同一 URL 的历史与书签自动合并，累加访问/输入次数，保留最新访问时间和书签文件夹
- **右键 / 快捷操作**：
  - `Ctrl+C` 复制 URL
  - `Ctrl+M` 复制为 Markdown 链接 `[Title](URL)`
- **可配置项**（PowerToys 设置页）：
  - `Maximum number of results`（默认 15）
  - `Browser profile`（留空则加载全部 Profile）
  - `Include bookmarks` / `Include history`
  - `Deduplicate URLs` / `Extra ignored query params`
  - `Bookmark score bonus`（默认 25）
  - `Global score boost`（用于在全局搜索中微调浏览器结果的排序位置）

## 默认触发词

- **`bs`**（刻意避开原 `BrowserSearch` 的 `b?`，方便共存对比；可在 PowerToys 设置里自行改成 `b?` 或其他）
- 同时支持 **全局搜索**（`IsGlobal: true`）

## 支持的浏览器

基于 Chromium 内核的浏览器：Google Chrome（含 Beta/Dev/Canary）、Microsoft Edge（含 Beta/Dev/Canary）、Brave、Vivaldi、Arc、Opera / Opera GX、Chromium、Cent Browser、Thorium、NAVER Whale、Wavebox。

## 安装方法

### 方式一：下载 GitHub Actions 构建好的安装包
1. 打开本仓库的 **Actions** 页面，进入最新一次成功的 `Build and Test` 运行记录。
2. 下载 `SmartBrowserSearch-x64`（大多数电脑）或 `SmartBrowserSearch-ARM64` artifact 并解压。
3. 退出 PowerToys，将解压出的 `SmartBrowserSearch` 文件夹放入：
   ```text
   %LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins\
   ```
4. 重新启动 PowerToys。

### 方式二：本地构建安装（Windows）
需要 .NET 9 SDK：
```powershell
.\publish.ps1 -Platform x64
```

## 开发与测试

核心算法与数据读取抽离在跨平台类库 `SmartBrowserSearch.Core`（`net8.0`）中，可在 Linux / macOS / Windows 直接运行单元测试：
```bash
dotnet test tests/SmartBrowserSearch.Core.Tests/SmartBrowserSearch.Core.Tests.csproj -c Release
```
