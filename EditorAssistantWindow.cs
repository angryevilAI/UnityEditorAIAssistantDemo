using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant
{
    /// <summary>
    /// AI 助手编辑器窗口，提供与 LLM 对话的 UI 界面，
    /// 包含 API 设置、功能设置、对话历史展示和输入面板。
    /// </summary>
    public class EditorAssistantWindow : EditorWindow
    {
        /// <summary>Presenter（MVP 模式中的协调层）</summary>
        private EditorAssistantPresenter _presenter;
        /// <summary>用户输入框中的文本</summary>
        private string userInput = "";
        /// <summary>对话区域的滚动位置</summary>
        [SerializeField] private Vector2 scrollPosition;
        /// <summary>API 设置面板是否展开</summary>
        [SerializeField] private bool _showApiSettings = true;
        /// <summary>功能设置面板是否展开</summary>
        [SerializeField] private bool _showFunctionSettings = true;
        /// <summary>代码块的滚动状态（键为代码块哈希，值为滚动位置）</summary>
        private Dictionary<string, Vector2> _codeBlockScrollStates = new Dictionary<string, Vector2>();
        /// <summary>工具调用结果的折叠状态</summary>
        private Dictionary<string, bool> _toolResultFoldoutStates = new Dictionary<string, bool>();
        /// <summary>思考过程（reasoning）区域的折叠状态</summary>
        private Dictionary<int, bool> _reasoningFoldoutStates = new Dictionary<int, bool>();
        /// <summary>已自动折叠过的消息索引集合</summary>
        private HashSet<int> _autoCollapsedMessages = new HashSet<int>();
        /// <summary>对话文本的 GUIStyle（支持富文本）</summary>
        private GUIStyle _chatStyle;
        /// <summary>当前选中的语言索引</summary>
        private int _selectedLocaleIndex = 0;
        /// <summary>语言选项的显示名称数组</summary>
        private string[] _localeOptions;

        // ---- Layout 阶段缓存的数据，避免在事件循环中反复查询 ----
        private List<Message> _cachedMessages;
        private bool _cachedIsRequesting;
        private int _cachedLastTotalTokens;
        private int _cachedLastPromptTokens;
        private int _cachedLastCompletionTokens;
        private int _cachedLastCacheHitTokens;
        private int _cachedLastCacheMissTokens;
        /// <summary>光标闪烁动画字符串（" █" 或 ""）</summary>
        private string _cachedCursorString = "";
        /// <summary>等待点的动画字符串（"..." 或 " .."）</summary>
        private string _cachedWaitingDotsString = "";

        /// <summary>是否启用智能自动滚动（用户手动滚动后自动关闭）</summary>
        private bool _autoScroll = true;
        /// <summary>滚动视图的最大滚动 Y 值</summary>
        private float _maxScrollY = 0f;

        /// <summary>
        /// 通过菜单栏 "Tools/AI 游戏开发助手" 打开窗口。
        /// </summary>
        [MenuItem("Tools/AI 游戏开发助手")]
        public static void ShowWindow()
        {
            var window = GetWindow<EditorAssistantWindow>(LocalizationManager.Tr("window_title", "AI 助手"));
            window.minSize = new Vector2(400, 600);
        }

        /// <summary>
        /// 窗口启用时初始化 Presenter、加载设置、刷新语言选项，
        /// 并检查是否有资产刷新后的系统通知需要发送。
        /// </summary>
        private void OnEnable()
        {
            var model = new EditorAssistantCore();
            _presenter = new EditorAssistantPresenter(this, model);
            _showApiSettings = EditorPrefs.GetBool("LLM_SHOW_API_SETTINGS", true);
            _showFunctionSettings = EditorPrefs.GetBool("LLM_SHOW_FUNC_SETTINGS", true);
            RefreshLocaleOptions();
            EditorApplication.update += OnEditorUpdate;

            // 检测到资产刷新后，发送系统通知消息让 LLM 感知环境已更新
            if (SessionState.GetBool("ASSET_REFRESH", false))
            {
                SessionState.EraseBool("ASSET_REFRESH");
                _presenter.SendMessageToLLM("user", "[系统通知] 代码编译且资产刷新已完成，运行环境已更新。除非你有工作未完成，否则必须停止本轮对话并询问用户是否继续。不要编造任务，以之前的发言为准。");
            }
        }

        /// <summary>
        /// 窗口关闭/禁用时持久化面板折叠状态，取消事件订阅并释放 Presenter。
        /// </summary>
        private void OnDisable()
        {
            EditorPrefs.SetBool("LLM_SHOW_API_SETTINGS", _showApiSettings);
            EditorPrefs.SetBool("LLM_SHOW_FUNC_SETTINGS", _showFunctionSettings);
            EditorApplication.update -= OnEditorUpdate;
            _presenter?.Dispose();
        }

        /// <summary>
        /// 刷新语言下拉选项列表。通过临时切换语言获取各语言的本地化名称。
        /// </summary>
        private void RefreshLocaleOptions()
        {
            var locales = LocalizationManager.AvailableLocales;
            _localeOptions = locales.Select(l =>
            {
                string currentLocale = l;
                string savedLocale = LocalizationManager.CurrentLocale;
                LocalizationManager.SetLocale(l);
                string name = LocalizationManager.Tr("lang_name", l);
                LocalizationManager.SetLocale(savedLocale);
                return name;
            }).ToArray();

            string current = LocalizationManager.CurrentLocale;
            _selectedLocaleIndex = locales.IndexOf(current);
            if (_selectedLocaleIndex < 0) _selectedLocaleIndex = 0;
        }

        /// <summary>
        /// Editor 每帧更新回调，在请求进行中时重绘窗口以刷新流式内容。
        /// </summary>
        private void OnEditorUpdate()
        {
            if (_presenter == null) return;
            if (_presenter.IsRequesting)
            {
                Repaint();
            }
        }

        /// <summary>
        /// 绘制主窗口 GUI，按顺序绘制设置面板、对话历史和底部输入面板。
        /// 在 Layout 事件中缓存数据，避免多次查询造成的性能开销。
        /// </summary>
        private void OnGUI()
        {
            if (_presenter == null) return;

            // Layout 阶段：缓存所有需要的数据，供后续 Repaint 使用
            if (Event.current.type == UnityEngine.EventType.Layout)
            {
                _cachedMessages = _presenter.GetMessages().Select(m => new Message
                {
                    role = m.role,
                    content = m.content,
                    reasoning_content = m.reasoning_content,
                    name = m.name,
                    tool_calls = m.tool_calls
                }).ToList();
                _cachedIsRequesting = _presenter.IsRequesting;
                _cachedLastTotalTokens = _presenter.LastTotalTokens;
                _cachedLastPromptTokens = _presenter.LastPromptTokens;
                _cachedLastCompletionTokens = _presenter.LastCompletionTokens;
                _cachedLastCacheHitTokens = _presenter.LastCacheHitTokens;
                _cachedLastCacheMissTokens = _presenter.LastCacheMissTokens;
                // 光标闪烁：每 0.5 秒切换
                _cachedCursorString = (EditorApplication.timeSinceStartup % 1.0 < 0.5) ? "█" : "";
                _cachedWaitingDotsString = (EditorApplication.timeSinceStartup % 1.0 < 0.5) ? "..." : " ..";
            }

            DrawSettingsPanels();
            DrawChatHistory();
            DrawBottomPanel();
        }

        /// <summary>
        /// 绘制设置面板，包含 API 设置和功能设置两个折叠区域。
        /// </summary>
        private void DrawSettingsPanels()
        {
            // 延迟初始化 _chatStyle
            if (_chatStyle == null)
            {
                _chatStyle = new GUIStyle(EditorStyles.wordWrappedLabel)
                {
                    richText = true,
                    normal = { textColor = EditorGUIUtility.isProSkin ? new Color(0.9f, 0.9f, 0.9f) : new Color(0.1f, 0.1f, 0.1f) }
                };
            }

            // 请求进行中时禁用输入
            GUI.enabled = !_cachedIsRequesting;

            // ---- API 设置折叠区 ----
            _showApiSettings = EditorGUILayout.BeginFoldoutHeaderGroup(_showApiSettings, LocalizationManager.Tr("api_settings"));
            if (_showApiSettings)
            {
                EditorGUI.indentLevel++;
                _presenter.Config.ApiFormat = (APIFormat)EditorGUILayout.EnumPopup(LocalizationManager.Tr("api_format"),_presenter.Config.ApiFormat);
                _presenter.Config.ApiUrl = EditorGUILayout.TextField(LocalizationManager.Tr("api_url"), _presenter.Config.ApiUrl);
                _presenter.Config.ApiKey = EditorGUILayout.PasswordField(LocalizationManager.Tr("api_key"), _presenter.Config.ApiKey);
                _presenter.Config.ModelName = EditorGUILayout.TextField(LocalizationManager.Tr("model_name"), _presenter.Config.ModelName);
                _presenter.Config.ContextLength = EditorGUILayout.IntField(LocalizationManager.Tr("context_length"), _presenter.Config.ContextLength);
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
            EditorGUILayout.Space();

            // ---- 功能设置折叠区 ----
            _showFunctionSettings = EditorGUILayout.BeginFoldoutHeaderGroup(_showFunctionSettings, LocalizationManager.Tr("fn_settings"));
            if (_showFunctionSettings)
            {
                EditorGUI.indentLevel++;
                _presenter.Config.EnableStream = EditorGUILayout.Toggle(LocalizationManager.Tr("enable_stream"), _presenter.Config.EnableStream);
                _presenter.Config.EnableThinking = EditorGUILayout.Toggle(LocalizationManager.Tr("enable_thinking"), _presenter.Config.EnableThinking);
                _presenter.Config.ReasoningEffort = (ReasoningEffort)EditorGUILayout.EnumPopup(LocalizationManager.Tr("reasoning_effort"), _presenter.Config.ReasoningEffort);
                _presenter.Config.MaxToolCallTimes = EditorGUILayout.IntField(LocalizationManager.Tr("max_tool_calls"), _presenter.Config.MaxToolCallTimes);
                EditorGUI.indentLevel--;

                EditorGUILayout.Space(5);

                // 语言选择行
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(15);
                EditorGUILayout.LabelField(LocalizationManager.Tr("language_setting"), GUILayout.Width(180));
                GUILayout.FlexibleSpace();
                if (_localeOptions != null && _localeOptions.Length > 0)
                {
                    int newIndex = EditorGUILayout.Popup(_selectedLocaleIndex, _localeOptions, GUILayout.Width(120));
                    if (newIndex != _selectedLocaleIndex)
                    {
                        _selectedLocaleIndex = newIndex;
                        var locales = LocalizationManager.AvailableLocales;
                        if (newIndex >= 0 && newIndex < locales.Count)
                        {
                            LocalizationManager.SetLocale(locales[newIndex]);
                            titleContent.text = LocalizationManager.Tr("window_title", "AI 助手");
                        }
                    }
                }
                GUILayout.Space(15);
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(5);

                // 工具设置按钮
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(15);
                if (GUILayout.Button(LocalizationManager.Tr("btn_tool_settings"), GUILayout.Height(25), GUILayout.Width(150)))
                {
                    ToolsSettingsWindow.ShowWindow();
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(5);
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
            EditorGUILayout.Space();

            GUI.enabled = true;
        }

        /// <summary>
        /// 绘制对话历史区域，支持用户消息、AI 回复（含 reasoning 折叠）、
        /// 工具调用结果等不同类型消息的渲染。
        /// </summary>
        private void DrawChatHistory()
        {
            GUILayout.Label(LocalizationManager.Tr("chat_history"), EditorStyles.boldLabel);
            float chatWidth = EditorGUIUtility.currentViewWidth - 50f;

            // 检测用户向上滚动 → 取消自动滚动
            if (Event.current.type == UnityEngine.EventType.ScrollWheel && Event.current.delta.y < 0)
            {
                _autoScroll = false;
                scrollPosition.y -= 20f;
            }

            bool isDraggingScrollbar = GUIUtility.hotControl != 0;

            // 自动滚动：请求进行中且用户未拖拽滚动条时置底
            if (_autoScroll && _cachedIsRequesting && !isDraggingScrollbar)
            {
                scrollPosition.y = float.MaxValue;
            }

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.ExpandHeight(true));

            EditorGUILayout.BeginVertical();

            // 逐条渲染对话消息
            var messages = _cachedMessages ?? new List<Message>();
            int msgIndex = 0;
            foreach (var msg in messages)
            {
                Color originalColor = GUI.color;

                // -- 用户消息 --
                if (msg.role == "user")
                {
                    GUI.color = Color.cyan;
                    MarkdownRenderer.DrawSelectableText($"{LocalizationManager.Tr("label_you")}: {msg.content}", _chatStyle, chatWidth);
                }
                // -- AI 助手消息 --
                else if (msg.role == "assistant")
                {
                    GUI.color = Color.white;

                    bool isLastMessage = (msg == messages[messages.Count - 1]);
                    bool hasReasoning = !string.IsNullOrEmpty(msg.reasoning_content);
                    bool isReasoningNow = _cachedIsRequesting && string.IsNullOrEmpty(msg.content) && isLastMessage && _presenter.Config.EnableThinking;

                    // 绘制思考过程（reasoning）折叠区
                    if (hasReasoning || isReasoningNow)
                    {
                        Color reasoningColor = EditorGUIUtility.isProSkin ? new Color(0.75f, 0.75f, 0.75f) : new Color(0.4f, 0.4f, 0.4f);
                        GUI.color = reasoningColor;

                        if (!_reasoningFoldoutStates.ContainsKey(msgIndex))
                            _reasoningFoldoutStates[msgIndex] = false;

                        // 正在思考中时自动展开，思考完成后自动折叠
                        if (isLastMessage && _cachedIsRequesting && isReasoningNow)
                        {
                            if (!_autoCollapsedMessages.Contains(msgIndex))
                                _reasoningFoldoutStates[msgIndex] = true;
                        }
                        else
                        {
                            if (!_autoCollapsedMessages.Contains(msgIndex))
                            {
                                _reasoningFoldoutStates[msgIndex] = false;
                                _autoCollapsedMessages.Add(msgIndex);
                            }
                        }

                        bool expanded = _reasoningFoldoutStates[msgIndex];
                        string foldoutTitle = isReasoningNow ? LocalizationManager.Tr("thinking") : LocalizationManager.Tr("thought");

                        GUIStyle foldoutStyle = new GUIStyle(EditorStyles.foldout);
                        foldoutStyle.normal.textColor = reasoningColor;
                        foldoutStyle.onNormal.textColor = reasoningColor;

                        expanded = EditorGUILayout.Foldout(expanded, foldoutTitle, true, foldoutStyle);
                        _reasoningFoldoutStates[msgIndex] = expanded;

                        if (expanded)
                        {
                            EditorGUI.indentLevel++;
                            string displayReasoning = msg.reasoning_content ?? "";
                            if (isReasoningNow) displayReasoning += _cachedCursorString;
                            MarkdownRenderer.DrawSelectableText(displayReasoning, _chatStyle, chatWidth - 15f);
                            EditorGUI.indentLevel--;
                        }
                        GUI.color = Color.white;
                    }

                    // 绘制 AI 回复内容
                    string displayContent = msg.content ?? "";
                    bool hasContent = !string.IsNullOrEmpty(displayContent);
                    bool isWaitingForContent = isLastMessage && _cachedIsRequesting && !isReasoningNow;

                    if (hasContent || isWaitingForContent)
                    {
                        GUILayout.Label($"{LocalizationManager.Tr("label_ai")}:", EditorStyles.boldLabel);

                        if (isWaitingForContent)
                        {
                            if (hasContent) displayContent += _cachedCursorString;
                            else displayContent = _cachedWaitingDotsString;
                        }

                        MarkdownRenderer.DrawMarkdownContent(displayContent, _chatStyle, chatWidth, _codeBlockScrollStates);
                    }
                }
                // -- 工具调用结果消息 --
                else if (msg.role == "tool")
                {
                    string displayContent = msg.content;
                    bool isSuccess = false;
                    bool isParsedJson = false;

                    // 尝试解析 JSON 格式的返回结果
                    if (!string.IsNullOrEmpty(msg.content))
                    {
                        try
                        {
                            var resultJson = JObject.Parse(msg.content);
                            if (resultJson["state"] != null)
                            {
                                isSuccess = resultJson["state"].ToString() == "success";
                                isParsedJson = true;
                                displayContent = resultJson["content"]?.ToString() ?? "";
                            }
                        }
                        catch { }
                    }

                    // 用内容哈希值生成唯一折叠键
                    string contentHash = msg.content != null ? msg.content.GetHashCode().ToString() : "null";
                    string toolKey = $"{msg.name}_{contentHash}";
                    if (!_toolResultFoldoutStates.ContainsKey(toolKey))
                        _toolResultFoldoutStates[toolKey] = false;

                    // 可解析的 JSON：绿色（成功）/ 红色（失败）
                    if (isParsedJson)
                    {
                        GUI.color = isSuccess ? Color.green : Color.red;
                        string prefix = isSuccess ? LocalizationManager.Tr("tool_success_prefix") : LocalizationManager.Tr("tool_fail_prefix");
                        string foldoutLabel = $"{prefix} {msg.name}";

                        bool expanded = _toolResultFoldoutStates[toolKey];
                        expanded = EditorGUILayout.BeginFoldoutHeaderGroup(expanded, foldoutLabel);
                        _toolResultFoldoutStates[toolKey] = expanded;

                        if (expanded)
                        {
                            EditorGUI.indentLevel++;
                            MarkdownRenderer.DrawSelectableText(displayContent, _chatStyle, chatWidth - 15f);
                            EditorGUI.indentLevel--;
                        }
                        EditorGUILayout.EndFoldoutHeaderGroup();
                    }
                    // 非 JSON 格式：黄色显示
                    else
                    {
                        GUI.color = Color.yellow;
                        string foldoutLabel = $"[Tool] {msg.name}";

                        bool expanded = _toolResultFoldoutStates[toolKey];
                        expanded = EditorGUILayout.BeginFoldoutHeaderGroup(expanded, foldoutLabel);
                        _toolResultFoldoutStates[toolKey] = expanded;

                        if (expanded)
                        {
                            EditorGUI.indentLevel++;
                            MarkdownRenderer.DrawSelectableText(msg.content, _chatStyle, chatWidth - 15f);
                            EditorGUI.indentLevel--;
                        }
                        EditorGUILayout.EndFoldoutHeaderGroup();
                    }
                }

                GUI.color = originalColor;
                msgIndex++;
            }

            EditorGUILayout.EndVertical();
            Rect contentRect = GUILayoutUtility.GetLastRect(); // 内容区域总大小

            EditorGUILayout.EndScrollView();

            Rect scrollViewRect = GUILayoutUtility.GetLastRect(); // 滚动视图可视区域

            // 根据用户滚动位置判断是否启用自动滚动
            if (Event.current.type == UnityEngine.EventType.Repaint)
            {
                _maxScrollY = Mathf.Max(0, contentRect.height - scrollViewRect.height);

                _autoScroll = scrollPosition.y >= _maxScrollY - 5f;
            }
        }

        /// <summary>
        /// 绘制底部面板，包含 Token 统计条、文本输入框和操作按钮（发送/停止/清空）。
        /// </summary>
        private void DrawBottomPanel()
        {
            GUILayout.FlexibleSpace();
            EditorGUILayout.BeginVertical(GUI.skin.box);

            // Token 统计样式
            GUIStyle statStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleRight,
                normal = new GUIStyleState { textColor = Color.gray }
            };

            // 绘制 Token 使用量进度条与统计数据
            int ctxTotal = _presenter.Config.ContextLength;
            if (_cachedLastTotalTokens > 0 && ctxTotal > 0)
            {
                int usedTokens = _cachedLastTotalTokens;
                float ratio = Mathf.Clamp01((float)usedTokens / ctxTotal);
                string ctxText = $"{LocalizationManager.Tr("ctx_label")}: {usedTokens:N0} / {ctxTotal:N0} tokens ({ratio * 100:F1}%)";
                GUILayout.Label(ctxText, statStyle);

                EditorGUILayout.BeginHorizontal();
                Rect barRect = GUILayoutUtility.GetRect(1, 6);
                if (barRect.width > 10)
                {
                    EditorGUI.DrawRect(barRect, new Color(0.15f, 0.15f, 0.15f));
                    // 颜色：低比例绿色，中比例黄色，高比例红色
                    Color barColor = ratio < 0.7f ? new Color(0.2f, 0.8f, 0.3f) :
                                   ratio < 0.9f ? new Color(0.9f, 0.7f, 0.1f) :
                                                  new Color(0.9f, 0.2f, 0.2f);
                    Rect filledRect = new Rect(barRect.x, barRect.y, barRect.width * ratio, barRect.height);
                    EditorGUI.DrawRect(filledRect, barColor);
                }
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(2);

                // 缓存命中率 = cache_hit / (cache_hit + cache_miss)，仅计算可缓存部分
                int cacheTotal = _cachedLastCacheHitTokens + _cachedLastCacheMissTokens;
                float hitRate = cacheTotal > 0 ? ((float)_cachedLastCacheHitTokens / cacheTotal) * 100f : 0f;

                string statText = $"{LocalizationManager.Tr("ctx_output")}: {_cachedLastCompletionTokens:N0} | " +
                    $"{LocalizationManager.Tr("ctx_cache_hit")}: {_cachedLastCacheHitTokens:N0} | " +
                    $"{LocalizationManager.Tr("ctx_cache_miss")}: {_cachedLastCacheMissTokens:N0} | " +
                    $"{LocalizationManager.Tr("ctx_hit_rate")}: {hitRate:F1}%";
                GUILayout.Label(statText, statStyle);
            }
            else
            {
                GUILayout.Label(LocalizationManager.Tr("ctx_no_info"), statStyle);
            }

            // 文本输入框
            GUI.enabled = !_cachedIsRequesting;
            userInput = EditorGUILayout.TextArea(userInput, GUILayout.MinHeight(50), GUILayout.MaxHeight(100));

            // 按钮行
            EditorGUILayout.BeginHorizontal();
            GUI.enabled = true;

            if (_cachedIsRequesting)
            {
                // 请求进行中显示红色 "停止" 按钮
                Color originalColor = GUI.backgroundColor;
                GUI.backgroundColor = Color.red;
                if (GUILayout.Button(LocalizationManager.Tr("btn_stop"), GUILayout.Height(30)))
                {
                    _presenter.CancelRequest();
                    GUIUtility.ExitGUI();
                }
                GUI.backgroundColor = originalColor;
            }
            else
            {
                // 空闲状态显示 "发送" 按钮
                if (GUILayout.Button(LocalizationManager.Tr("btn_send"), GUILayout.Height(30)))
                {
                    if (!string.IsNullOrEmpty(userInput))
                    {
                        string textToSend = userInput;
                        userInput = "";
                        GUI.FocusControl(null);
                        _presenter.SendMessageToLLM("user", textToSend);
                        GUIUtility.ExitGUI();
                    }
                }
            }

            // 清空对话按钮
            GUI.enabled = !_cachedIsRequesting;
            if (GUILayout.Button(LocalizationManager.Tr("btn_clear"), GUILayout.Width(80), GUILayout.Height(30)))
            {
                if (EditorUtility.DisplayDialog(
                    LocalizationManager.Tr("clear_confirm_title"),
                    LocalizationManager.Tr("clear_confirm_msg"),
                    LocalizationManager.Tr("clear_confirm_ok"),
                    LocalizationManager.Tr("clear_confirm_cancel")))
                {
                    _presenter.ClearContext();
                    _codeBlockScrollStates.Clear();
                    _toolResultFoldoutStates.Clear();
                    _reasoningFoldoutStates.Clear();
                    _autoCollapsedMessages.Clear();
                    GUIUtility.ExitGUI();
                }
            }
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();

            if (_cachedIsRequesting)
            {
                EditorGUILayout.HelpBox(LocalizationManager.Tr("hint_requesting"), MessageType.Info);
            }

            EditorGUILayout.EndVertical();
            GUILayout.Space(2);
        }
    }
}