# 配置说明

`desktopwindow.json` 保存“桌面之窗”的全部面板设置、图标数据和任务栏美化开关。

## 文件位置

| 版本 | 路径 |
|---|---|
| 安装版 | `%LOCALAPPDATA%\DesktopWindow\desktopwindow.json` |
| 便携版 | `桌面之窗.exe` 同目录 |
| 不可写时的回退路径 | `%LOCALAPPDATA%\DesktopWindow\desktopwindow.json` |

程序启动时会读取配置，修改设置后立即保存。旧版本 `drawer.json` 会自动迁移。

> 修改配置前建议先退出程序并备份文件。配置写入使用 UTF-8（无 BOM）。

## 字段总览

### 面板与外观

| 键 | 类型 | 默认值 | 说明 |
|---|---|---|---|
| `iconSize` | number | `52` | 图标大小：40 / 52 / 66 / 82 |
| `showClock` | bool | `true` | 显示时钟与日期 |
| `pinned` | bool | `false` | 固定面板；顶部 `●` 按钮切换 |
| `animMode` | int | `1` | 开合动画：0 无 / 1 翻页 / 2 平移 / 3 依次 |
| `numberFont` | string | `"Candara"` | 时钟数字字体 |
| `clockColor` | int | `0` | 0 黑字 / 1 白字 |
| `accentColor` | int | `-6895361` | 主题色 ARGB 整数，默认 `0xFF96C8FF` |
| `themeMode` | int | `0` | 0 浅色 / 1 深色 |
| `glassMode` | int | `0` | 透明效果：0 自动 / 1 始终透明 / 2 纯色底 |
| `retractDark` | bool | `false` | 收起把手使用深色配色 |
| `widthRatio` | number | `0.5` | 面板宽度比例，有效范围 0.3–0.9 |
| `opacityLevel` | number | `1` | 透明度级别；设置菜单中无开关 |
| `blurLevel` | number | `0` | 模糊级别；当前版本加载时固定为 0 |
| `spectrumMode` | int | `1` | 音频条：0 模拟 / 1 跟拍 |
| `rainEffect` | bool | `false` | 雨滴特效；设置菜单中无开关 |
| `hideTagged` | bool | `true` | 隐藏已标签项；设置菜单中无开关 |
| `closeOnOutside` | bool | `true` | 点击面板外收回 |
| `settingsOpen` | string[] | `[]` | 已展开的设置分组标题 |

### 功能开关

| 键 | 类型 | 默认值 | 说明 |
|---|---|---|---|
| `musicPanel` | bool | `true` | 音乐面板 |
| `quickPanel` | bool | `true` | 快速访问面板 |
| `showCpuTemp` | bool | `true` | CPU 温度 |
| `showGpuTemp` | bool | `true` | NVIDIA GPU 温度 |
| `taskbarDockFx` | bool | `true` | 任务栏 Dock 动画 |
| `taskbarGlassFx` | bool | `true` | 任务栏玻璃 · WindowGlass |
| `volumeControlFx` | bool | `true` | 任务栏滚轮调音量 |
| `startMenuFx` | bool | `true` | 开始菜单 · FrostyGlass |
| `settingsStylerFx` | bool | `true` | 设置应用 · StoreFrame11 |
| `middleClickCloseFx` | bool | `true` | 任务栏中键关闭程序 |

### 数据与行为

| 键 | 类型 | 默认值 | 说明 |
|---|---|---|---|
| `gpuMode` | int | `0` | GPU 模式：0 自动 / 1 双显卡 / 2 单显卡 |
| `groupSort` | int | `0` | 分类排序：0 创建时间 / 1 名称 / 2 手动 |
| `iconSort` | int | `0` | 图标排序：0 拖入顺序 / 1 名称 |
| `quickFolders` | string[] | `[]` | 常用文件夹路径；为空时使用桌面 / Downloads / 文档 / 图片 |
| `hotMod` | int | `1` | 快捷键修饰键，`1` = Alt |
| `hotVk` | int | `32` | 快捷键虚拟键，`32` = 空格 |
| `pins` | string[] | `[]` | 首页快捷方式路径 |
| `groups` | object[] | `[]` | 分类，含 `name` / `expanded` / `items` |
| `tags` | object[] | `[]` | 标签数据 |
| `dock` | string[] | `[]` | 停靠项 |
| `folders` | object[] | `[]` | 快捷方式文件夹 |

完整示例：[example-desktopwindow.json](example-desktopwindow.json)。

## 恢复默认设置

退出程序后删除 `desktopwindow.json`，下次启动会重新生成默认配置。  
如果只想恢复某一项，可以编辑对应键，例如把 `"animMode": 2` 改回 `"animMode": 1`。

## 关于任务栏美化开关

六个 `taskbar*Fx` / `startMenuFx` / `settingsStylerFx` / `middleClickCloseFx` / `volumeControlFx` 开关对应 `Windhawk\Data\Engine\Mods\*.ini` 中的 `Disabled` 字段。通过右键菜单切换即可，程序会自动改写 ini 并通知引擎重载；不建议同时手工编辑 ini，以免编码格式被破坏。
