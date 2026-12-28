# QuickQuit（快速退出）

给《A Dance of Fire and Ice》(ADOFAI) 写的一个最小 Mod：

1. **游戏内按 `~` 键**，屏幕中央弹出快速退出窗口（打开关卡中会自动暂停游戏）：
   - 点击 **QUIT NOW** 按钮立即退出游戏；
   - 或在按钮下方的输入框里输入 `quit` 后按**回车**立即退出游戏；
   - 按 `~` 或 `Esc` 关闭窗口，不退出（关闭后恢复游戏）。
2. 在 UnityModManager（游戏中按 `Ctrl+F10` 呼出）的 Mod 列表里点开本 Mod 的「详情」面板，里面也有一个「退出游戏」按钮。

以上无论你在主菜单、关卡中、暂停还是结算界面，都会直接退出游戏。

## 安装

前置：游戏已安装 UnityModManager（UMM）。

1. 打开 [Releases](https://github.com/TMname1/QuickQuit/releases/latest) 页面，下载最新版的 `QuickQuit.zip`（**不需要解压**）。
2. 启动游戏，按 `Ctrl+F10` 呼出 UnityModManager，切到 **Mods** 标签页。
3. 点击 **Install Mod**（安装 Mod），在文件选择框里选中刚下载的 `QuickQuit.zip`。
4. 安装完成后，列表里会出现「Quick Quit (快速退出)」，确认已勾选启用即可。
5. 之后有新版本时，UMM 会根据 `Info.json` 里的 `Repository` 自动检查更新，在列表里点更新即可；也可以重新下载新版 zip 按上面步骤覆盖安装。

> 手动安装：把 `QuickQuit.zip` 解压，将 `QuickQuit.dll` 和 `Info.json` 放到 `游戏目录\Mods\QuickQuit\` 下，再在 UMM 里勾选启用。

## 构建

前置：安装 [.NET SDK](https://dotnet.microsoft.com/download)（8.0 或更高均可，本项目用 `LangVersion latest` 自动适配）以及已安装 UnityModManager 的 ADOFAI。

```
Scripts\build.bat
```

成功后会直接在 `out\` 下生成两个文件：

```
out\
├── QuickQuit.dll
└── Info.json
```

本地调试时可把这两个文件复制到 `游戏目录\Mods\QuickQuit\`，或把 `out\` 里的两个文件打包成 zip 后用 UMM 的 Install Mod 安装。