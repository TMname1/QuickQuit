# QuickQuit（快速退出）

给《A Dance of Fire and Ice》(ADOFAI) 写的一个最小 Mod：在 UnityModManager（游戏中按 `Ctrl+F10` 呼出）的 Mod 列表里点开本 Mod 的「详情」面板，里面就一个「退出游戏」按钮，点击后**无论你在主菜单、关卡中、暂停还是结算界面，都会直接退出游戏**。

## 原理

- 一个 UMM Mod = `QuickQuit.dll` + `Info.json`，放在 `游戏目录/Mods/QuickQuit/` 下。
- 入口 `QuickQuit.Main.Load` 把 `modEntry.OnGUI` 指向我们的绘制方法，从而在 UMM 详情面板里画出一个按钮。
- 按钮点击后调用 `UnityEngine.Application.Quit()`。这是引擎级退出，与当前场景/状态无关，因此在任意界面都生效。

## 目录结构

```
QuickQuit/
├── QuickQuit.csproj   # 项目文件（net48，引用游戏自带 Mono BCL）
├── Main.cs            # Mod 入口 + 详情面板按钮
├── Info.json          # UMM 清单（Author=TMname1, AssemblyName=QuickQuit.dll）
└── Scripts/
    ├── build.bat      # 编译，并生成 out\QuickQuit\ 成品文件夹
    └── release.bat    # 构建 → 打包 zip → 输入版本号 → 发布 GitHub Release
```

## 前置要求

- 安装 [.NET SDK](https://dotnet.microsoft.com/download)（8.0 或更高均可，本项目用 `LangVersion latest` 自动适配）。
- 已安装 UnityModManager 的 ADOFAI。

## 构建

```
Scripts\build.bat
```

成功后会生成：

```
out\QuickQuit\
├── QuickQuit.dll
└── Info.json
```

## 安装

把 `out\QuickQuit` 这个文件夹整个复制到游戏目录的 `Mods\` 下，即得到 `游戏目录\Mods\QuickQuit\`，然后在 UMM 里勾选启用即可。

## 使用

1. 启动游戏，按 `Ctrl+F10` 打开 UMM。
2. 在列表里找到「Quick Quit (快速退出)」，确认已勾选启用。
3. 点击该 Mod 打开详情面板，点击「退出游戏」按钮即可退出。

## 发布 Release（含 UMM 自动更新）

运行 `Scripts\release.bat`，它会依次完成：

1. 询问版本号（如 `1.1.0`）；
2. 把 `Info.json` 里的 `Version` 改成该版本；
3. 编译；
4. 打包 `out\QuickQuit.zip`；
5. 生成 `out\Repository.json`（UMM 自动更新清单）；
6. 用 `gh` 创建 GitHub Release `v<版本号>`，同时上传 zip 和 Repository.json。

`Info.json` 的 `Repository` 字段已指向：

```
https://github.com/TMname1/QuickQuit/releases/latest/download/Repository.json
```

UMM 会读取这个文件来判断是否有新版本，从而实现**自动更新**（玩家在 UMM 里点一下即可升级）。

> 前置：需要已安装并登录 `gh` CLI（`gh auth status` 可查）。发布前建议先 `git commit` 当前代码；release.bat 会改动 `Info.json` 的版本号，发布后记得把这个改动也提交。

## 常见问题：双击 build.bat 没反应 / 窗口一闪而过

这几乎总是因为**没装 .NET SDK**。运行 `dotnet --list-sdks` 若为空，就是没装。安装方法：

```
winget install Microsoft.DotNet.SDK.8
```

装完后重新打开一个命令行窗口（让 PATH 生效），再运行 `Scripts\build.bat`。脚本末尾已加 `pause`，出错时窗口会停住显示错误信息。

如果游戏不在默认路径 `D:\Steam\steamapps\common\A Dance of Fire and Ice`，编译时可指定游戏程序集目录：

```
dotnet build QuickQuit.csproj -c Release -p:GameManagedPath="D:\你的路径\A Dance of Fire and Ice_Data\Managed"
```
