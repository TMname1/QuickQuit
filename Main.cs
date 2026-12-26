using UnityEngine;
using UnityModManagerNet;

namespace QuickQuit
{
    /// <summary>
    /// 快速退出 Mod：在 UnityModManager (Ctrl+F10) 的 Mod 列表里点开本 Mod 的
    /// “详情”面板，即可看到一个“退出游戏”按钮，点击后立即退出游戏。
    /// 原理：直接调用 UnityEngine.Application.Quit()，与当前所处界面（主菜单、
    /// 关卡中、暂停、结算）无关。
    /// </summary>
    public static class Main
    {
        /// <summary>
        /// UMM 通过 Info.json 的 EntryMethod 反射调用此方法作为 Mod 入口。
        /// </summary>
        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            // 把详情/设置面板的绘制交给 OnGUI
            modEntry.OnGUI = OnGUI;

            modEntry.Logger.Log("QuickQuit 已加载：在 UMM 详情面板中点击“退出游戏”即可退出。");
            return true;
        }

        /// <summary>
        /// 绘制 Mod 的详情面板（UMM 中点击本 Mod 后显示）。
        /// </summary>
        private static void OnGUI(UnityModManager.ModEntry modEntry)
        {
            GUILayout.Space(10);

            GUILayout.Label(
                "点击下方按钮立即退出游戏（无论在哪个界面）。",
                new GUIStyle(GUI.skin.label) { wordWrap = true });

            GUILayout.Space(12);

            if (GUILayout.Button("退出游戏", GUILayout.Height(48)))
            {
                modEntry.Logger.Log("QuickQuit：正在退出游戏…");
                Application.Quit();
            }
        }
    }
}
