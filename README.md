# 桌面之窗（DesktopWindow）

![桌面之窗](docs/banner.svg)

![版本 1.17.0](https://img.shields.io/badge/version-1.17.0-blue.svg)
[![平台 Windows](https://img.shields.io/badge/platform-Windows%2011-blue.svg)](https://www.microsoft.com/windows/)
[![许可证 GPL-3.0](https://img.shields.io/badge/license-GPL--3.0-green.svg)](LICENSE)
[![.NET Framework 4.7.2](https://img.shields.io/badge/.NET-4.7.2-9cf.svg)](src/DesktopWindow.csproj)

一个把**桌面快捷方式、硬件监控、音乐播放、最近文件**收进左侧玻璃面板的 Windows 桌面工具。  
内置便携版 Windhawk 1.7.3 引擎，**不需要安装系统 Windhawk**，即可获得任务栏 Dock 动画、玻璃任务栏、滚轮调音量、开始菜单与设置应用毛玻璃等效果。

> 当前版本：**1.17.0**  
> 推荐系统：**Windows 11**（任务栏 / 开始菜单类效果依赖 Windows 11 的界面结构）  
> 安装方式：当前用户目录安装，**不需要管理员权限 / 不写 HKLM / 不需要系统服务**

版本更新记录见 [CHANGELOG.md](CHANGELOG.md)。

---

## 目录

- [亮点速览](#亮点速览)
- [安装与卸载](#安装与卸载)
- [快速上手](#快速上手)
- [功能详解](#功能详解)
  - [桌面快捷面板](#桌面快捷面板)
  - [外观、主题与动画](#外观主题与动画)
  - [硬件监控](#硬件监控)
  - [音乐面板](#音乐面板)
  - [快速访问](#快速访问)
  - [内置任务栏与系统美化](#内置任务栏与系统美化)
  - [其他设置](#其他设置)
- [界面截图](#界面截图)
- [设置项速查](#设置项速查)
- [文件与配置位置](#文件与配置位置)
- [技术架构](#技术架构)
- [从源码构建](#从源码构建)
- [项目结构](#项目结构)
- [常见问题](#常见问题)
- [已知限制](#已知限制)
- [许可证与致谢](#许可证与致谢)
- [截图与发布](#截图与发布)

---

## 亮点速览

- **左边缘呼出**：鼠标移到屏幕最左边缘，或按 `Alt + 空格`，玻璃面板从左侧展开。
- **桌面图标自动收纳**：11 个内置分类 + “其他”兜底，支持拖拽换组、标签、文件夹、自定义排序。
- **完整桌面信息**：CPU / GPU / 内存使用率，CPU 温度，NVIDIA 显卡温度，时钟与音乐频谱。
- **音乐与文件侧栏**：跟随系统播放器显示封面、歌词与进度；常用文件夹与最近打开一键到达。
- **六项系统美化全部内置**：任务栏 Dock 动画、玻璃任务栏、滚轮调音量、开始菜单毛玻璃、设置应用毛玻璃、中键关闭程序。
- **真正的开机自启**：登录时计划任务 + 当前用户 Run 项双重保障，每次启动自动刷新程序路径。
- **退出即清理**：退出“桌面之窗”时同时退出自带的 Windhawk 引擎，不留后台进程。
- **免管理员安装**：默认装到 `%LOCALAPPDATA%\DesktopWindow`，卸载时同步清理私有 Windhawk 运行目录。

---

## 安装与卸载

### 下载

在仓库的 [Releases 页面](https://github.com/yourname/desktop-window/releases) 下载以下任一文件（发布前请把地址中的 `yourname/desktop-window` 替换为你的仓库路径）：

| 文件 | 说明 |
|---|---|
| `桌面之窗-Setup-1.17.0.exe` | 安装版，默认安装到 `%LOCALAPPDATA%\DesktopWindow` |
| `桌面之窗-1.17.0-portable.zip` | 免安装版，解压后运行 `桌面之窗.exe`，配置保存在 exe 同目录 |

### 安装版

双击安装包，按提示选择：

- 安装位置（默认 `%LOCALAPPDATA%\DesktopWindow`）
- 开机自动启动（默认勾选）
- 创建桌面快捷方式（默认勾选，点击直接展开面板）
- 安装完成后立即运行（默认勾选）

静默安装示例：

```bat
桌面之窗-Setup-1.17.0.exe --silent --dir "D:\Apps\DesktopWindow"
```

可选参数：

| 参数 | 作用 |
|---|---|
| `--silent` | 静默安装，不显示界面 |
| `--dir <路径>` | 指定安装目录 |
| `--no-autostart` | 不写入开机自启 |
| `--no-desktop` | 不创建桌面快捷方式 |
| `--uninstall` | 静默卸载（可配合 `--silent`） |

### 卸载

任选一种方式：

1. Windows 设置 → 应用 → 已安装的应用 → **桌面之窗** → 卸载；
2. 运行安装目录中的 `Uninstall.exe`；
3. 静默卸载：`Uninstall.exe --uninstall --silent`。

卸载会清理：桌面 / 开始菜单快捷方式、开机自启项、`%LOCALAPPDATA%\桌面之窗\Windhawk` 运行目录以及卸载注册表项。面板配置 `desktopwindow.json` 位于安装目录，卸载时随安装目录一并删除。

---

## 快速上手

| 操作 | 方法 |
|---|---|
| 呼出面板 | 鼠标移到屏幕最左边缘，或按 `Alt + 空格` |
| 收起面板 | 点击面板外任意位置；也可在“其他”中关闭该行为 |
| 固定面板 | 点击顶部 `●` 按钮，固定后不自动收回 |
| 打开设置 | 在面板空白处点击**右键** |
| 退出程序 | 点击右上角电源按钮，**3.2 秒内再点一次**确认 |
| 开启自启 | 右键 →「其他」→「开机自启（登录时）」 |

快捷键可以在设置中修改；若 `Alt + 空格` 被输入法或其他软件占用，程序会尝试回退到 `Ctrl + D`。

---

## 功能详解

### 桌面快捷面板

- **自动分类**：扫描桌面快捷方式，按名称、目标文件、目标目录、网址等线索打分，归入 11 个内置分类（游戏 / 社交 / 影音 / 办公 / 设计 / AI / 开发 / 系统 / 工具 / 网络 / 学习），无法识别的进入“其他”。
- **重新收纳**：设置中“按规则重新收纳所有图标”可一键按当前规则重排；手动调整过的顺序会被覆盖，操作前会二次确认。
- **分类管理**：新建、重命名、删除分类；删除分类只把快捷方式退回自动扫描结果，不删除磁盘文件。
- **图标拖拽**：跟手位移、浮起阴影、虚线占位框；悬停同组图标会高亮并放大，松手交换位置；悬停分类标题可跨组移动；文件夹、标签栏、标签面板也可作为投放目标；非法位置会缓动弹回且不改配置。
- **图标右键菜单**：打开 / 以管理员身份运行 / 打开所在位置 / 移动到… / 删除快捷方式（含源文件）/ 从面板移除（不删文件）/ 占位大小（1×1、2×2、3×3）/ 重命名文件夹 / 解散文件夹。
- **分类标题右键菜单**：上移 / 下移 / 移到最上面 / 移到最下面 / 重命名 / 删除。
- **标签与文件夹**：支持标签栏、标签面板、快捷方式文件夹，以及从标签移除、解散文件夹等操作。
- **排序方式**：图标支持“拖入顺序 / 名称 A→Z”；分类支持“创建时间 / 名称 A→Z / 手动拖动”。
- **恢复网格**：一键重置所有图标坐标并重建布局。
- **桌面图标开关**：可在“其他”中显示 / 隐藏系统桌面图标。
- **图标大小**：小（40）、中（52）、大（66）、特大（82）四档。

### 外观、主题与动画

- **透明效果**：自动（只在桌面时透明）/ 始终透明 / 纯色底，定时探测当前窗口状态。
- **主题**：浅色 / 深色，支持一行预设主题色与自定义颜色。
- **时钟**：显示 / 隐藏，文字黑 / 白，数字字体可选 Candara、Bahnschrift、Segoe UI、Microsoft YaHei UI、Consolas 或系统字体；日期格式为 `M月d日 星期X`。
- **音频条**：模拟跳动（低负载）或跟拍跳动（跟随实际播放状态）。
- **收起把手配色**：默认浅色，可切换为更醒目的深色。
- **面板宽度**：预设 35% / 45% / 55% / 65% / 75%，自定义范围 30%–90%；修改后保存配置并自动重启面板以应用新尺寸。
- **开合动画**：

| 模式 | 名称 | 效果 |
|---|---|---|
| 0 | 无 | 瞬间显示 / 隐藏 |
| 1 | 翻页（默认） | 以左边缘为轴展开，侧边面板带缩放与位移 |
| 2 | 平移 | 面板从左侧滑入，带轻微过冲惯性 |
| 3 | 依次 | 主面板、音乐面板、快速访问依次错开淡入淡出 |

- **设置折叠记忆**：每个设置分组可点击折叠 / 展开，展开状态写入 `desktopwindow.json`，下次打开保持原样；菜单高度会随面板高度自适应。

### 硬件监控

- 三列卡片：**CPU / GPU / 内存**，显示百分比与进度条。
- 内存副文本显示“已用 X.X / Y.Y GB”，CPU 副文本显示 CPU 型号。
- **CPU 温度**：通过 WMI / PDH 采集，温度块内嵌在 CPU 列，可单独开关。
- **NVIDIA 显卡温度**：通过 `nvml.dll` 读取，温度块内嵌在 GPU 列，可单独开关；AMD / Intel 显卡不显示温度。
- **GPU 占用模式**：自动识别 / 双显卡（显示 `x% / y%`）/ 单显卡。
- 时钟每秒刷新，硬件卡片约每 3 秒刷新。

### 音乐面板

- 通过 Windows Media Control（SMTC）跟随系统播放器，显示封面、模糊背景、曲名、歌手、进度条与时间。
- 支持上一曲 / 播放暂停 / 下一曲。
- 歌词支持本地 LRC、lrclib API、QQ 音乐、网易云音乐接口，并带缓存；无歌词时显示“暂无歌词”，未播放时显示空状态。
- “跟拍跳动”模式下，音频条跟随真实播放状态驱动。
- 可在「侧边面板」中单独开启 / 关闭。

### 快速访问

- 顶部“快速访问”标题，提供“添加常用文件夹”和“刷新最近打开”。
- 常用文件夹默认包含桌面、Downloads、文档、图片，可自行增删。
- “最近打开”列表支持友好时间显示（昨天 / N 天前 / M月d日）。
- 文件右键：打开 / 在资源管理器中打开 / 从快速访问移除；文件夹右键：打开 / 打开文件所在位置 / 复制文件路径。
- 可在「侧边面板」中单独开启 / 关闭。

### 内置任务栏与系统美化

右键 →「任务栏美化（内置）」，共六项，**1.17.0 默认全部开启**：

| 设置项 | Mod | 作用 | 注入目标 |
|---|---|---|---|
| 任务栏 Dock 动画 | `taskbar-dock-animation` | macOS 式任务栏图标悬停缩放，最大缩放 130%，作用半径 100 | `explorer.exe` |
| 任务栏玻璃 · WindowGlass | `windows-11-taskbar-styler` | 悬浮圆角玻璃任务栏，`theme=WindowGlass` | `explorer.exe` |
| 任务栏滚轮调音量 | `taskbar-volume-control` | 在通知区域滚轮调音量，2% 步进，Windows 11 风格指示条；中键静音 | `explorer.exe` / `ShellExperienceHost.exe` / `SndVol.exe` |
| 开始菜单 · FrostyGlass | `windows-11-start-menu-styler` | 开始菜单 / 搜索毛玻璃主题，`theme=FrostyGlass` | `StartMenuExperienceHost.exe` / `SearchHost.exe` / `SearchApp.exe` |
| 设置应用 · StoreFrame11 | `windows-11-settings-styler` | Win+I 设置窗口毛玻璃主题，`theme=StoreFrame11` | `SystemSettings.exe` |
| 任务栏中键关闭程序 | `taskbar-button-click` | 任务栏图标中键关闭程序，按住 `Ctrl` 中键强制结束 | `explorer.exe` |

**快捷调音量怎么用**：开启后，把鼠标移到任务栏右侧通知区域（时间 / 音量图标一带）滚动滚轮即可调节音量；在任务栏上单击鼠标中键可快速静音 / 取消静音。无需打开音量合成器，也不用先点开托盘图标。

**任务栏中键关闭程序怎么用**：在任务栏程序图标上单击鼠标中键，关闭该程序的所有窗口；按住 `Ctrl` 再中键则强制结束任务。同一程序多个窗口时默认一次关闭全部。

**运行机制**：

- 使用随软件分发的便携 Windhawk 1.7.3，运行目录为 `%LOCALAPPDATA%\桌面之窗\Windhawk`。
- 不需要安装 Windhawk，不需要系统服务，不写 HKLM，不需要 UAC 提权。
- 六项全关时引擎自动退出；退出“桌面之窗”时引擎也会一同退出。
- 首次运行若缺少 `explorer` / `taskbar.view` / `StartMenuExperienceHost` / `SystemSettings` 调试符号，引擎会自动从微软符号服务器下载并缓存，可能需要联网并稍等片刻。
- 如果本机已安装官方 Windhawk 且启用了同样模组，建议先关闭它们，避免双重注入。
- 改开关后若任务栏或开始菜单暂时没变化，重启一次 `explorer.exe` 或注销重新登录即可。

### 其他设置

| 项目 | 说明 |
|---|---|
| 点击面板外收回 | 开启后点击面板外部任意位置即收起，可关闭 |
| 显示 / 隐藏桌面图标 | 快速切换系统桌面图标 |
| 图标重新排列 | 恢复网格，重置图标坐标 |
| 编辑配置文件 | 用记事本打开 `desktopwindow.json` |
| 开机自启（登录时） | 同时写入登录计划任务与当前用户 Run 项，关闭时两者都清除 |
| 退出 | 与右上角电源按钮相同，需二次确认 |

---

## 界面截图

> 以下截图均来自实际运行界面，并对设备名、个人文件等信息做了裁切或遮盖。

### 设置菜单

![设置菜单](docs/screenshots/01-settings.png)

### 任务栏 Dock 动画

![任务栏 Dock 动画](docs/screenshots/02-taskbar-dock.png)

### 滚轮调音量

![滚轮调音量](docs/screenshots/03-volume.png)

### 设置应用毛玻璃

![设置应用毛玻璃](docs/screenshots/04-settings-app.png)

### 音乐面板

![音乐面板](docs/screenshots/05-music.png)

### 快速访问

![快速访问](docs/screenshots/06-quick-access.png)

---

## 设置项速查

配置文件：`desktopwindow.json`。完整说明见 [docs/configuration.md](docs/configuration.md)，示例见 [docs/example-desktopwindow.json](docs/example-desktopwindow.json)。

| 配置键 | 默认值 | 说明 |
|---|---|---|
| `iconSize` | `52` | 图标大小：40 / 52 / 66 / 82 |
| `showClock` | `true` | 显示时钟与日期 |
| `pinned` | `false` | 固定面板，不自动收回 |
| `musicPanel` | `true` | 音乐面板 |
| `quickPanel` | `true` | 快速访问面板 |
| `animMode` | `1` | 开合动画：0 无 / 1 翻页 / 2 平移 / 3 依次 |
| `numberFont` | `"Candara"` | 时钟数字字体 |
| `showCpuTemp` | `true` | CPU 温度 |
| `showGpuTemp` | `true` | NVIDIA GPU 温度 |
| `taskbarDockFx` | `true` | 任务栏 Dock 动画 |
| `taskbarGlassFx` | `true` | 任务栏玻璃 · WindowGlass |
| `volumeControlFx` | `true` | 任务栏滚轮调音量 |
| `startMenuFx` | `true` | 开始菜单 · FrostyGlass |
| `settingsStylerFx` | `true` | 设置应用 · StoreFrame11 |
| `middleClickCloseFx` | `true` | 任务栏中键关闭程序 |
| `spectrumMode` | `1` | 音频条：0 模拟 / 1 跟拍 |
| `quickFolders` | `[]` | 常用文件夹路径列表 |
| `widthRatio` | `0.5` | 面板宽度比例，有效范围 0.3–0.9 |
| `opacityLevel` | `1` | 透明度级别（配置文件项，菜单中无开关） |
| `blurLevel` | `0` | 模糊级别，当前版本加载时固定为 0 |
| `groupSort` | `0` | 分类排序：0 创建时间 / 1 名称 / 2 手动 |
| `iconSort` | `0` | 图标排序：0 拖入顺序 / 1 名称 |
| `clockColor` | `0` | 时钟文字：0 黑 / 1 白 |
| `rainEffect` | `false` | 雨滴特效（配置文件项，菜单中无开关） |
| `hideTagged` | `true` | 隐藏已标签项（配置文件项，菜单中无开关） |
| `closeOnOutside` | `true` | 点击面板外收回 |
| `gpuMode` | `0` | GPU 模式：0 自动 / 1 双显卡 / 2 单显卡 |
| `glassMode` | `0` | 透明效果：0 自动 / 1 始终透明 / 2 纯色底 |
| `themeMode` | `0` | 主题：0 浅色 / 1 深色 |
| `accentColor` | `-6895361` | 主题色，ARGB 整数（默认 `0xFF96C8FF`） |
| `hotMod` | `1` | 快捷键修饰键，`1` = Alt |
| `hotVk` | `32` | 快捷键虚拟键，`32` = 空格 |
| `retractDark` | `false` | 收起把手深色配色 |
| `settingsOpen` | `[]` | 已展开的设置分组标题 |
| `pins` / `groups` / `tags` / `dock` / `folders` | `[]` | 快捷方式、分类、标签、停靠项、文件夹数据 |

---

## 文件与配置位置

| 内容 | 路径 |
|---|---|
| 安装目录 | `%LOCALAPPDATA%\DesktopWindow` |
| 主程序 | `%LOCALAPPDATA%\DesktopWindow\桌面之窗.exe` |
| 配置文件 | `%LOCALAPPDATA%\DesktopWindow\desktopwindow.json` |
| 运行日志 | `%LOCALAPPDATA%\DesktopWindow\log.txt` |
| 便携 Windhawk 引擎 | `%LOCALAPPDATA%\桌面之窗\Windhawk` |
| Mod 开关文件 | `%LOCALAPPDATA%\桌面之窗\Windhawk\Data\Engine\Mods\*.ini` |
| 开机自启 Run 项 | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` → `桌面之窗` |
| 登录计划任务 | `桌面之窗-开机启动` |
| 卸载注册表项 | `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\桌面之窗` |

> 便携版把 `desktopwindow.json` 和 `log.txt` 放在 exe 同目录；安装版放在安装目录。配置不可写时会回退到 `%LOCALAPPDATA%\DesktopWindow\desktopwindow.json`。

---

## 技术架构

```mermaid
flowchart LR
    U[用户] --> E[左边缘悬停 / Alt+空格]
    E --> P[桌面之窗 WPF 面板]
    P --> C[desktopwindow.json]
    P --> W[内置便携 Windhawk 1.7.3]
    W --> M[6 个 Mod]
    M --> X[explorer / StartMenuExperienceHost / SystemSettings / SndVol]
    P --> H[CPU / GPU / 内存 · 音乐 · 快速访问]
    P --> S[登录计划任务 + 当前用户 Run 项]
```

- **主程序**：C# / WPF，`.NET Framework 4.7.2`，SDK 风格项目，单文件源码 `src/SideDrawer/All.cs`。
- **系统交互**：Win32 API（`RegisterHotKey`、`SetWindowLong`、`SendMessage`）、WinRT SMTC 媒体控制、WASAPI 音频峰值。
- **硬件监控**：WMI / PDH 采集 CPU 信息，`nvml.dll` 读取 NVIDIA GPU 温度。
- **系统美化**：便携 Windhawk 1.7.3 + 6 个 Mod DLL，部署到 `%LOCALAPPDATA%\桌面之窗\Windhawk`，通过 `-tray-only` 后台运行。
- **单实例**：`DesktopWindow.Local.SingleInstance` 互斥体。
- **自启**：登录时计划任务（主程序每次启动刷新为 `/RL HIGHEST`）+ 当前用户 Run 项。
- **日志**：运行日志写入 exe 同目录 `log.txt`，便于排查美化与自启问题。

---

## 从源码构建

需要 .NET SDK 8 或更高版本，并具备 .NET Framework 4.7.2 引用程序集（项目已通过 NuGet 引用 `Microsoft.NETFramework.ReferenceAssemblies.net472`）。

项目中的 `ApplicationIcon` 指向仓库根目录的 `桌面之窗.ico`。若你从发布包中取出源码，请先补回图标：

```bat
copy "dist\桌面之窗-1.17.0\桌面之窗.ico" "桌面之窗.ico"
dotnet build src\DesktopWindow.csproj -c Release
```

产物位于：

```text
src\bin\Release\net472\DesktopWindow.exe
```

安装器构建：

```bat
dotnet build installer\DesktopWindowSetup.csproj -c Release
```

> `installer\payload.zip` 是安装器的内嵌负载，包含主程序、图标、使用说明与 Windhawk 引擎。更新版本后需要重新生成该 zip。  
> 当前 `src/SideDrawer/All.cs` 是从既有构建反编译恢复的单文件源码，行为与 1.17.0 一致，但结构与原始工程不完全相同。

---

## 项目结构

```text
DesktopWindow/
├─ README.md                     # 本说明
├─ LICENSE                       # GPL-3.0 许可证
├─ CHANGELOG.md                  # 版本更新记录
├─ THIRD_PARTY_NOTICES.md        # 第三方组件与致谢
├─ .gitignore
├─ src/                          # 主程序源码
│  ├─ DesktopWindow.csproj
│  ├─ Properties/AssemblyInfo.cs
│  └─ SideDrawer/All.cs
├─ installer/                    # WinForms 安装 / 卸载程序
│  ├─ DesktopWindowSetup.csproj
│  ├─ Installer.cs
│  ├─ SetupForm.cs
│  ├─ Uninstaller.cs
│  └─ payload.zip
├─ assets/
│  ├─ windhawk-portable/         # 便携 Windhawk 1.7.3 引擎与 6 个 Mod
│  └─ windhawk/                  # Mod DLL 与源码备份
├─ docs/
│  ├─ banner.svg
│  ├─ configuration.md
│  ├─ example-desktopwindow.json
│  ├─ release-checklist.md
│  └─ screenshots/
├─ dist/                         # 构建 / 发布产物（通常不提交）
└─ .github/ISSUE_TEMPLATE/
```

---

## 常见问题

**Q：安装后任务栏 / 开始菜单没有变化？**

1. 确认右键 →「任务栏美化（内置）」中六项均为开启状态（1.17.0 默认全开）。
2. 首次运行可能需要联网下载调试符号，等待片刻后重启 `explorer.exe` 或注销重新登录。
3. 如果本机装了官方 Windhawk 并启用了相同 Mod，请先关闭它们，避免双重注入。
4. 查看 `%LOCALAPPDATA%\DesktopWindow\log.txt` 中的引擎启动记录。
5. 注意：Dock 动画 Mod 标注 Beta，且不支持 StartAllBack。

**Q：开机自启没有生效？**

- 右键 →「其他」→「开机自启（登录时）」确认已勾选。
- 打开任务计划程序，查看任务 `桌面之窗-开机启动` 是否存在且状态为“就绪”。
- 每次正常启动程序都会用当前路径刷新 Run 项和计划任务，覆盖安装到新目录后无需重设。
- 自启时只启动后台引擎，不会弹出面板，这是预期行为。

**Q：滚轮调音量在哪里用？**

在任务栏右侧通知区域（时间 / 音量图标一带）滚动滚轮；任务栏上单击鼠标中键静音。步进为 2%。若无效，请确认 `volumeControlFx` 已开启，并重启 `explorer.exe`。

**Q：为什么没有显卡温度？**

温度读取依赖 NVIDIA `nvml.dll`，仅 NVIDIA 显卡支持；AMD / Intel 显卡不显示温度。CPU 温度与 GPU 温度可在「硬件监控」中分别开关。

**Q：把面板调窄后温度块会消失吗？**

不会。温度块已内嵌到 CPU / GPU 列中，不会再因面板变窄被挤出可视区。

**Q：旧说明里写“开始菜单与设置应用美化默认关闭”，哪个为准？**

以本 README 为准：**1.17.0 六项美化全部默认开启**。旧说明中的那句话是遗留表述。

**Q：退出程序后 Windhawk 还在后台吗？**

不会。退出“桌面之窗”时会调用引擎停止逻辑，六项美化随之关闭；六项开关全关时引擎也会自动退出。

**Q：便携版的配置放在哪里？**

在 `桌面之窗.exe` 同目录的 `desktopwindow.json`，已有配置会保留。

---

## 已知限制

- `src/SideDrawer/All.cs` 为反编译恢复源码，非原始工程文件；欢迎基于当前行为继续整理与重构。
- 任务栏 Dock 动画 Mod 为 Beta 版本，仅 Windows 11 推荐，图标可能被裁切或放大模糊，建议最大缩放不超过 130%，且不支持 StartAllBack。
- 显卡温度仅支持 NVIDIA；AMD / Intel 无温度显示。
- `opacityLevel`、`rainEffect`、`hideTagged` 目前只存在于配置文件中，设置菜单没有对应开关。
- `blurLevel` 在当前版本加载时固定为 0。
- 首次使用系统美化功能可能需要联网下载微软调试符号。
- 与系统 Windhawk 同时启用相同 Mod 可能冲突，建议二选一。

---

## 许可证与致谢

本仓库整体以 **GPL-3.0** 发布，详见 [LICENSE](LICENSE)。

内置组件与来源详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)，主要包括：

- Windhawk 1.7.3（m417z，GPL-3.0）
- `taskbar-dock-animation`（Ph0en1x-dev）
- `windows-11-taskbar-styler`、`taskbar-volume-control`、`windows-11-start-menu-styler`、`windows-11-settings-styler`、`taskbar-button-click`（m417z）
- NVIDIA NVML、Microsoft WinRT / 调试符号服务

如果你是原始工程作者，或希望改用其他许可证，请在替换 / 清理 GPL 组件后调整根目录 `LICENSE`。

---

## 截图与发布

- 横幅：`docs/banner.svg`
- 截图：`docs/screenshots/`（已裁切 / 遮盖设备名与个人文件信息）
- 截图采集与替换说明：[docs/screenshots/README.md](docs/screenshots/README.md)
- GitHub 发布清单：[docs/release-checklist.md](docs/release-checklist.md)
