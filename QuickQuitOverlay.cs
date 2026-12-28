using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityModManagerNet;

namespace QuickQuit
{
    /// <summary>
    /// 屏幕中央的快速退出弹窗（挂在 DontDestroyOnLoad 的隐藏物体上）。
    /// 按 ~ 打开/关闭，Esc 关闭；点击 QUIT NOW 按钮，或在输入框输入 quit 后按回车，
    /// 都会立刻调用 Application.Quit() 退出游戏。
    /// 弹窗在关卡进行中打开时会暂停游戏（不弹出游戏自带的暂停菜单），关闭后恢复。
    /// </summary>
    public class QuickQuitOverlay : MonoBehaviour
    {
        private const string InputControlName = "QuickQuitInput";
        private const string QuitKeyword = "quit";
        private const int MaxInputLength = 32;

        // 弹窗布局（以 900p 高度为基准的虚拟像素，再按屏幕高度整体缩放）
        private const float PanelWidth = 520f;
        private const float PanelHeight = 320f;

        // ---- 调色板 ----
        private static readonly Color DimColor = new Color(0f, 0f, 0f, 0.62f);
        private static readonly Color PanelFill = new Color32(23, 24, 31, 248);
        private static readonly Color PanelBorder = new Color32(68, 72, 92, 255);
        private static readonly Color Accent = new Color32(224, 57, 63, 255);
        private static readonly Color AccentHover = new Color32(242, 85, 90, 255);
        private static readonly Color AccentActive = new Color32(184, 42, 48, 255);
        private static readonly Color InputFill = new Color32(13, 14, 19, 255);
        private static readonly Color InputBorder = new Color32(62, 66, 84, 255);
        private static readonly Color TextMain = new Color32(245, 246, 250, 255);
        private static readonly Color TextMuted = new Color32(154, 160, 180, 255);
        private static readonly Color TextHint = new Color32(196, 200, 216, 255);
        private static readonly Color TextError = new Color32(255, 122, 122, 255);
        private static readonly Color PlaceholderColor = new Color32(107, 112, 134, 255);

        private UnityModManager.ModEntry.ModLogger? _logger;

        // ---- 弹窗状态 ----
        private bool _open;
        private bool _focusPending;
        private bool _quitRequested;
        private string _input = string.Empty;
        private string _error = string.Empty;

        // ---- 暂停 / 光标 / 事件系统状态 ----
        private bool _pausedByUs;
        private bool _pendingResume;
        private scrController? _pausedController;
        private bool _cursorSaved;
        private bool _prevCursorVisible;
        private CursorLockMode _prevCursorLock;
        private bool _imeSaved;
        private IMECompositionMode _prevImeMode;
        private EventSystem? _disabledEventSystem;

        // ---- 懒加载的纹理与样式（只在 OnGUI 中初始化） ----
        private Texture2D? _dimTexture;
        private Texture2D? _panelTexture;
        private Texture2D? _buttonNormalTexture;
        private Texture2D? _buttonHoverTexture;
        private Texture2D? _buttonActiveTexture;
        private Texture2D? _inputNormalTexture;
        private Texture2D? _inputFocusedTexture;

        private GUIStyle? _panelStyle;
        private GUIStyle? _titleStyle;
        private GUIStyle? _subtitleStyle;
        private GUIStyle? _hintStyle;
        private GUIStyle? _errorStyle;
        private GUIStyle? _buttonStyle;
        private GUIStyle? _textFieldStyle;
        private GUIStyle? _placeholderStyle;

        private float _virtualWidth;
        private float _virtualHeight;

        public void Init(UnityModManager.ModEntry.ModLogger logger)
        {
            _logger = logger;
        }

        // ============================================================
        // 生命周期
        // ============================================================

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.BackQuote))
            {
                if (_open)
                {
                    Close();
                }
                else
                {
                    Open();
                }
            }
            else if (_open && Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
            }
            else if (_open && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            {
                Submit();
            }

            if (_open)
            {
                // 关卡中游戏可能隐藏/锁定光标，弹窗打开期间强制显示，保证能点到按钮
                if (!Cursor.visible)
                {
                    Cursor.visible = true;
                }
                if (Cursor.lockState != CursorLockMode.None)
                {
                    Cursor.lockState = CursorLockMode.None;
                }

                // 输入框只需要输入英文关键字 quit：弹窗期间关闭输入法，避免中文输入法抢先吃掉
                // 回车 / ~ 或把按键变成拼音组合过程；输入框聚焦时 Unity 可能又把 IME 打开，所以每帧兜底
                if (Input.imeCompositionMode != IMECompositionMode.Off)
                {
                    Input.imeCompositionMode = IMECompositionMode.Off;
                }
            }
        }

        private void OnDestroy()
        {
            // 极端情况（Mod 被卸载、场景强制切换）下也要把暂停和光标还回去
            try
            {
                if (_open)
                {
                    Close(immediateResume: true);
                }
                else if (_pausedByUs)
                {
                    ResumeGameIfPausedByUs();
                }
            }
            catch (Exception ex)
            {
                _logger?.LogException(ex);
            }
        }

        private void Open()
        {
            _open = true;
            _focusPending = true;
            _quitRequested = false;
            _input = string.Empty;
            _error = string.Empty;

            _prevCursorVisible = Cursor.visible;
            _prevCursorLock = Cursor.lockState;
            _cursorSaved = true;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            _prevImeMode = Input.imeCompositionMode;
            _imeSaved = true;
            Input.imeCompositionMode = IMECompositionMode.Off;

            DisableEventSystem();
            PauseGameIfNeeded();
        }

        private void LateUpdate()
        {
            // 恢复游戏放在 LateUpdate：此刻游戏自己的 Update 已经跑完，不会把关闭弹窗的那下
            // Esc 当成新的按键再触发一次暂停
            if (_pendingResume)
            {
                _pendingResume = false;
                ResumeGameIfPausedByUs();
            }
        }

        private void Close(bool immediateResume = false)
        {
            if (!_open)
            {
                return;
            }

            _open = false;
            _input = string.Empty;
            _error = string.Empty;

            RestoreCursor();
            RestoreIme();
            RestoreEventSystem();

            if (_pausedByUs)
            {
                if (immediateResume)
                {
                    _pendingResume = false;
                    ResumeGameIfPausedByUs();
                }
                else
                {
                    _pendingResume = true;
                }
            }
        }

        private void Submit()
        {
            string text = _input.Trim();
            if (string.Equals(text, QuitKeyword, StringComparison.OrdinalIgnoreCase))
            {
                QuitGame("输入框");
            }
            else
            {
                _error = "Type \"" + QuitKeyword + "\" and press Enter to quit.";
            }
        }

        private void QuitGame(string source)
        {
            if (_quitRequested)
            {
                return;
            }
            _quitRequested = true;

            try
            {
                _logger?.Log("QuickQuit：通过" + source + "退出游戏…");
            }
            catch
            {
                // 日志失败不影响退出
            }

            Application.Quit();
        }

        // ============================================================
        // 暂停 / 恢复（复用游戏自己的暂停状态，但不显示暂停菜单）
        // ============================================================

        private void PauseGameIfNeeded()
        {
            // 只在关卡进行中暂停；主菜单、编辑器等界面没有可暂停的流程
            if (!ADOBase.isScnGame)
            {
                return;
            }

            try
            {
                scrController? controller = ADOBase.controller;
                if (controller == null)
                {
                    return;
                }

                // 玩家自己已经暂停（暂停菜单开着）时保持原状
                if (controller.paused)
                {
                    return;
                }

                // 场景切换/转场途中不暂停，避免和转场流程打架
                scrUIController? ui = scrUIController.instance;
                if (ui != null && ui.transitionPanel != null && ui.transitionPanel.gameObject.activeSelf)
                {
                    return;
                }

                // 与 scrController.TogglePauseGame() 的暂停状态保持一致，只是不调用 pauseMenu.Show()
                controller.paused = true;
                controller.audioPaused = true;
                controller.enabled = false;
                Time.timeScale = 0f;

                _pausedByUs = true;
                _pausedController = controller;
            }
            catch (Exception ex)
            {
                _logger?.LogException(ex);
            }
        }

        private void ResumeGameIfPausedByUs()
        {
            if (!_pausedByUs)
            {
                return;
            }

            _pausedByUs = false;
            scrController? controller = _pausedController;
            _pausedController = null;

            try
            {
                Time.timeScale = 1f;

                // 若原控制器已经随场景销毁，则不再触碰新场景里的控制器
                if (controller != null)
                {
                    controller.enabled = true;
                    controller.audioPaused = false;
                    controller.paused = false;
                    scrController.CheckForAudioOutputChange();
                }
            }
            catch (Exception ex)
            {
                _logger?.LogException(ex);
                Time.timeScale = 1f;
            }
        }

        // ============================================================
        // 光标 / 事件系统：弹窗打开期间让玩家能正常操作鼠标
        // ============================================================

        private void RestoreCursor()
        {
            if (!_cursorSaved)
            {
                return;
            }

            _cursorSaved = false;
            Cursor.visible = _prevCursorVisible;
            Cursor.lockState = _prevCursorLock;
        }

        private void RestoreIme()
        {
            if (!_imeSaved)
            {
                return;
            }

            _imeSaved = false;
            Input.imeCompositionMode = _prevImeMode;
        }

        private void DisableEventSystem()
        {
            // 防止点击弹窗时穿透点到下层游戏的 uGUI 按钮
            try
            {
                EventSystem? es = EventSystem.current;
                if (es != null && es.enabled)
                {
                    es.enabled = false;
                    _disabledEventSystem = es;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogException(ex);
            }
        }

        private void RestoreEventSystem()
        {
            if (_disabledEventSystem == null)
            {
                return;
            }

            try
            {
                if (_disabledEventSystem != null)
                {
                    _disabledEventSystem.enabled = true;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogException(ex);
            }
            finally
            {
                _disabledEventSystem = null;
            }
        }

        // ============================================================
        // IMGUI 绘制
        // ============================================================

        private void OnGUI()
        {
            if (!_open)
            {
                return;
            }

            // 输入框获得键盘焦点（或系统输入法激活）时，Update 里的 Input.GetKeyDown 可能收不到
            // 回车 / ~ / Esc，所以在 IMGUI 事件层再拦一次：先于输入框处理，并用 Use() 消费掉事件，
            // 避免 ~ 被当成字符写进输入框、回车被输入框吃掉。
            if (HandleKeyEvent())
            {
                return;
            }

            float screenWidth = Screen.width;
            float screenHeight = Screen.height;
            if (screenWidth <= 0f || screenHeight <= 0f)
            {
                return;
            }

            EnsureResources();

            // 以 900p 为基准整体缩放，高分屏下弹窗不会太小
            float scale = Mathf.Clamp(screenHeight / 900f, 1f, 3f);
            _virtualWidth = screenWidth / scale;
            _virtualHeight = screenHeight / scale;

            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            try
            {
                DrawPopup();
            }
            finally
            {
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
            }
        }

        /// <summary>
        /// 在 IMGUI 事件层拦截回车 / ~ / Esc（输入框聚焦时同样有效）。
        /// 返回 true 表示事件已处理，本次 OnGUI 不再继续绘制。
        /// </summary>
        private bool HandleKeyEvent()
        {
            Event? current = Event.current;
            if (current == null || current.type != EventType.KeyDown)
            {
                return false;
            }

            KeyCode key = current.keyCode;
            char ch = current.character;

            if (key == KeyCode.BackQuote || ch == '`' || ch == '~')
            {
                current.Use();
                Close();
                return true;
            }

            if (key == KeyCode.Escape)
            {
                current.Use();
                Close();
                return true;
            }

            if (key == KeyCode.Return || key == KeyCode.KeypadEnter || ch == '\n' || ch == '\r')
            {
                current.Use();
                Submit();
                return true;
            }

            return false;
        }

        private void DrawPopup()
        {
            // 半透明遮罩，铺满整个屏幕
            GUI.color = DimColor;
            GUI.DrawTexture(new Rect(0f, 0f, _virtualWidth, _virtualHeight), _dimTexture);
            GUI.color = Color.white;

            float x = Mathf.Round((_virtualWidth - PanelWidth) * 0.5f);
            float y = Mathf.Round((_virtualHeight - PanelHeight) * 0.5f);

            GUI.Box(new Rect(x, y, PanelWidth, PanelHeight), GUIContent.none, _panelStyle);

            GUI.Label(new Rect(x, y + 24f, PanelWidth, 44f), "QUIT GAME?", _titleStyle);
            GUI.Label(new Rect(x, y + 72f, PanelWidth, 22f), "Press ~ or Esc to close", _subtitleStyle);

            // 立即退出按钮
            Rect buttonRect = new Rect(x + 40f, y + 110f, PanelWidth - 80f, 68f);
            if (GUI.Button(buttonRect, "QUIT NOW", _buttonStyle))
            {
                QuitGame("按钮");
                return;
            }

            // 输入框提示
            GUI.Label(new Rect(x + 40f, y + 196f, PanelWidth - 80f, 22f), "Or type \"quit\" and press Enter:", _hintStyle);

            Rect inputRect = new Rect(x + 40f, y + 222f, PanelWidth - 80f, 48f);

            if (_input.Length == 0)
            {
                // 占位符先画，上层的 TextField 仍可正常接收点击和输入
                GUI.Label(inputRect, QuitKeyword, _placeholderStyle);
            }

            GUI.SetNextControlName(InputControlName);
            string newInput = GUI.TextField(inputRect, _input, MaxInputLength, _textFieldStyle);

            if (_focusPending)
            {
                _focusPending = false;
                GUI.FocusControl(InputControlName);
            }

            if (newInput != _input)
            {
                _input = newInput;
                _error = string.Empty;
            }

            if (_error.Length > 0)
            {
                GUI.Label(new Rect(x + 40f, y + 276f, PanelWidth - 80f, 24f), _error, _errorStyle);
            }
        }

        // ============================================================
        // 资源与样式（首次打开弹窗时创建，之后复用）
        // ============================================================

        private void EnsureResources()
        {
            if (_dimTexture == null)
            {
                _dimTexture = CreateSolidTexture();
                _panelTexture = CreateRoundedTexture(64, 16f, PanelFill, PanelBorder, 1.5f);
                _buttonNormalTexture = CreateRoundedTexture(64, 10f, Accent, Accent, 0f);
                _buttonHoverTexture = CreateRoundedTexture(64, 10f, AccentHover, AccentHover, 0f);
                _buttonActiveTexture = CreateRoundedTexture(64, 10f, AccentActive, AccentActive, 0f);
                _inputNormalTexture = CreateRoundedTexture(64, 6f, InputFill, InputBorder, 1f);
                _inputFocusedTexture = CreateRoundedTexture(64, 6f, InputFill, Accent, 2f);
            }

            if (_panelStyle == null)
            {
                BuildStyles();
            }
        }

        private void BuildStyles()
        {
            // 面板背景
            _panelStyle = new GUIStyle(GUI.skin.box)
            {
                border = new RectOffset(20, 20, 20, 20),
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _panelStyle.normal.background = _panelTexture;
            _panelStyle.hover.background = _panelTexture;
            _panelStyle.active.background = _panelTexture;

            // 标题
            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 30,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                richText = false,
                clipping = TextClipping.Clip,
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0)
            };
            _titleStyle.normal.textColor = TextMain;

            // 副标题
            _subtitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                richText = false,
                clipping = TextClipping.Clip,
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0)
            };
            _subtitleStyle.normal.textColor = TextMuted;

            // 输入框上方提示
            _hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                richText = false,
                clipping = TextClipping.Clip,
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0)
            };
            _hintStyle.normal.textColor = TextHint;

            // 错误提示
            _errorStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                richText = false,
                clipping = TextClipping.Clip,
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0)
            };
            _errorStyle.normal.textColor = TextError;

            // 退出按钮
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                border = new RectOffset(12, 12, 12, 12),
                padding = new RectOffset(16, 16, 4, 4),
                margin = new RectOffset(0, 0, 0, 0),
                fixedWidth = 0,
                fixedHeight = 0,
                wordWrap = false,
                richText = false,
                clipping = TextClipping.Clip
            };
            _buttonStyle.normal.background = _buttonNormalTexture;
            _buttonStyle.hover.background = _buttonHoverTexture;
            _buttonStyle.active.background = _buttonActiveTexture;
            _buttonStyle.focused.background = _buttonNormalTexture;
            _buttonStyle.normal.textColor = Color.white;
            _buttonStyle.hover.textColor = Color.white;
            _buttonStyle.active.textColor = Color.white;
            _buttonStyle.focused.textColor = Color.white;

            // 输入框
            _textFieldStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 22,
                alignment = TextAnchor.MiddleLeft,
                border = new RectOffset(8, 8, 8, 8),
                padding = new RectOffset(10, 10, 2, 2),
                margin = new RectOffset(0, 0, 0, 0),
                fixedWidth = 0,
                fixedHeight = 0,
                wordWrap = false,
                richText = false,
                clipping = TextClipping.Clip
            };
            _textFieldStyle.normal.background = _inputNormalTexture;
            _textFieldStyle.hover.background = _inputNormalTexture;
            _textFieldStyle.active.background = _inputFocusedTexture;
            _textFieldStyle.focused.background = _inputFocusedTexture;
            _textFieldStyle.normal.textColor = TextMain;
            _textFieldStyle.hover.textColor = TextMain;
            _textFieldStyle.active.textColor = TextMain;
            _textFieldStyle.focused.textColor = TextMain;

            // 输入框占位符（border/padding 与输入框一致，保证文字起点对齐）
            _placeholderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                alignment = TextAnchor.MiddleLeft,
                border = new RectOffset(8, 8, 8, 8),
                padding = new RectOffset(10, 10, 2, 2),
                margin = new RectOffset(0, 0, 0, 0),
                wordWrap = false,
                richText = false,
                clipping = TextClipping.Clip
            };
            _placeholderStyle.normal.textColor = PlaceholderColor;
        }

        private static Texture2D CreateSolidTexture()
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
                name = "QuickQuitSolid"
            };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// 生成可九宫格拉伸的圆角矩形纹理：内部填充 fill，边缘 borderWidth 像素描边 border。
        /// </summary>
        private static Texture2D CreateRoundedTexture(int size, float radius, Color fill, Color border, float borderWidth)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
                name = "QuickQuitRounded"
            };

            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;
            float innerHalf = half - radius;

            for (int y = 0; y < size; y++)
            {
                float py = y + 0.5f - half;
                float qy = Mathf.Abs(py) - innerHalf;

                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - half;
                    float qx = Mathf.Abs(px) - innerHalf;

                    // 圆角矩形有向距离场：负值在内部，0 在边缘
                    float outsideX = Mathf.Max(qx, 0f);
                    float outsideY = Mathf.Max(qy, 0f);
                    float outside = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY);
                    float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
                    float signedDistance = outside + inside - radius;

                    float coverage = Mathf.Clamp01(0.5f - signedDistance); // 约 1 像素抗锯齿

                    Color c = fill;
                    if (borderWidth > 0f)
                    {
                        float borderBlend = Mathf.Clamp01(signedDistance + borderWidth + 0.5f);
                        c = Color.Lerp(fill, border, borderBlend);
                    }

                    pixels[y * size + x] = new Color(c.r, c.g, c.b, c.a * coverage);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }
}
