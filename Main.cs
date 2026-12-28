using System;
using UnityEngine;
using UnityModManagerNet;

namespace QuickQuit
{
    /// <summary>
    /// 快速退出 Mod 入口：
    /// 1) 游戏内按 ~ 在屏幕中央弹出快速退出弹窗（见 QuickQuitOverlay）；
    /// 2) 保留 UnityModManager (Ctrl+F10) 详情面板里的“退出游戏”按钮。
    /// 两者最终都调用 UnityEngine.Application.Quit()，与当前所处界面无关。
    /// </summary>
    public static class Main
    {
        private static GameObject? _overlayObject;
        private static QuickQuitOverlay? _overlay;

        /// <summary>
        /// UMM 通过 Info.json 的 EntryMethod 反射调用此方法作为 Mod 入口。
        /// </summary>
        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            // 把详情/设置面板的绘制交给 OnGUI
            modEntry.OnGUI = OnGUI;

            try
            {
                if (_overlay == null)
                {
                    // 独立的常驻物体：不随场景切换销毁，由它监听 ~ 键并绘制居中弹窗
                    _overlayObject = new GameObject("QuickQuitOverlay");
                    UnityEngine.Object.DontDestroyOnLoad(_overlayObject);
                    _overlay = _overlayObject.AddComponent<QuickQuitOverlay>();
                    _overlay.Init(modEntry.Logger);
                }
            }
            catch (Exception ex)
            {
                modEntry.Logger.Log("QuickQuit 弹窗初始化失败：" + ex);
                return false;
            }

            modEntry.Logger.Log("QuickQuit 已加载：游戏内按 ~ 打开快速退出弹窗，或在 UMM 详情面板点击“退出游戏”。");
            return true;
        }

        /// <summary>
        /// 绘制 Mod 的详情面板（UMM 中点击本 Mod 后显示）。
        /// </summary>
        private static void OnGUI(UnityModManager.ModEntry modEntry)
        {
            GUIStyle wrap = new GUIStyle(GUI.skin.label) { wordWrap = true };

            GUILayout.Space(10);
            GUILayout.Label("点击下方按钮立即退出游戏（无论在哪个界面）。", wrap);

            GUILayout.Space(8);
            GUILayout.Label(
                "游戏内快捷方式：按 ~ 在屏幕中央弹出快速退出窗口\n" +
                "· 点击 QUIT NOW 按钮立即退出\n" +
                "· 或在输入框输入 quit 后按回车退出\n" +
                "· 按 ~ 或 Esc 关闭窗口（关卡中打开时会自动暂停游戏）",
                wrap);

            GUILayout.Space(12);

            if (GUILayout.Button("退出游戏", GUILayout.Height(48)))
            {
                modEntry.Logger.Log("QuickQuit：正在退出游戏…");
                Application.Quit();
            }
        }
    }
}
