# GitHub 发布清单

按顺序完成以下事项，即可把“桌面之窗”推到 GitHub 并发布 1.17.0。

## 1. 本地仓库检查

在项目根目录 `D:\DesktopWindow` 执行：

```bat
git status
```

确认根目录下已有：

- `README.md`
- `LICENSE`（GPL-3.0）
- `CHANGELOG.md`
- `THIRD_PARTY_NOTICES.md`
- `.gitignore`
- `docs/`
- `.github/ISSUE_TEMPLATE/`

`dist/`、`src/bin/`、`src/obj/` 等构建产物应被 `.gitignore` 排除。

## 2. 初始化并提交

如果还不是 Git 仓库：

```bat
git init
git add .
git commit -m "docs: add GitHub release materials for 1.17.0"
```

## 3. 创建远程仓库

在 GitHub 新建仓库，建议：

- 仓库名：`desktop-window` 或 `桌面之窗`
- 描述：`Windows 桌面快捷面板，内置任务栏与开始菜单美化`
- 可见性：Public
- 不要勾选“使用 README / LICENSE 初始化仓库”，避免与本地文件冲突
- Topics 建议：`windows`、`wpf`、`desktop`、`taskbar`、`windhawk`、`csharp`

关联并推送：

```bat
git remote add origin https://github.com/<你的用户名>/<仓库名>.git
git branch -M main
git push -u origin main
```

## 4. 发布 Release

创建标签 `v1.17.0`，上传以下文件：

- `桌面之窗-Setup-1.17.0.exe`
- `桌面之窗-1.17.0-portable.zip`
- `使用说明.txt`（从 `dist\桌面之窗-1.17.0\` 复制）

Release 说明可以直接使用 `CHANGELOG.md` 中 1.17.0 部分，并补充下载地址与校验值（可选）。

```bat
git tag v1.17.0
git push origin v1.17.0
```

## 5. 截图补充

当前 README 使用 `docs/banner.svg` 作为横幅。建议按 `docs/screenshots/README.md` 采集无隐私信息的截图，放入 `docs/screenshots/`，然后在 README 的“截图与发布”章节插入图片链接。

## 6. 发布前核对

- [ ] README 中 Releases 链接的 `yourname/desktop-window` 已替换为实际仓库路径
- [ ] README 中的版本号与 `AssemblyInfo.cs` 一致（1.17.0）
- [ ] 六项美化默认全开的表述与代码 / ini 一致
- [ ] 安装包可以正常安装、卸载、开启 / 关闭自启
- [ ] Windhawk 运行目录与 GPL 许可证随包分发
- [ ] 截图不含个人文件路径、聊天内容或敏感信息
- [ ] Issues 模板可用
- [ ] Release 附件已上传
