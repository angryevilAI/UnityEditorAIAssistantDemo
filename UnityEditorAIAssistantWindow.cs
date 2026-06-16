using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

namespace UnityEditorAIAssistant
{
    /// <summary>
    /// 主要的编辑器窗口，提供与 LLM 交互的 UI。
    /// 包含 API 设置、对话历史显示和消息输入/控制面板。
    /// </summary>
    public class UnityEditorAIAssistantWindow : EditorWindow
    {
        // 与 LLM 通信和业务逻辑的中间层
        private LLMEditorAssistantPresenter _presenter;

        // 用户输入的文本
        private string userInput = "";

        // 对话历史区域的滚动位置
        [SerializeField] private Vector2 scrollPosition;

        // 是否展开 API 设置折叠面板
        [SerializeField] private bool _showApiSettings = true;

        // 是否展开功能设置折叠面板
        [SerializeField] private bool _showFunctionSettings = true;

        // 每个代码块独立滚动状态，键为代码块唯一标识
        private Dictionary<string, Vector2> _codeBlockScrollStates = new Dictionary<string, Vector2>();

        // 工具调用结果折叠状态，键为工具名称+内容哈希
        private Dictionary<string, bool> _toolResultFoldoutStates = new Dictionary<string, bool>();

        // 推理内容折叠状态，键为消息索引
        private Dictionary<int, bool> _reasoningFoldoutStates = new Dictionary<int, bool>();

        // 已经自动折叠过的推理消息索引集合（用于“阅后即焚”逻辑）
        private HashSet<int> _autoCollapsedMessages = new HashSet<int>();

        // 对话文本的通用样式
        private GUIStyle _chatStyle;

        // 缓存最近一次布局时的消息快照，避免在 OnGUI 中多次访问 Presenter 导致频繁序列化
        private List<Message> _cachedMessages;
        private bool _cachedIsRequesting;
        private int _cachedLastTotalTokens;
        private int _cachedLastPromptTokens;
        private int _cachedLastCompletionTokens;
        private int _cachedLastCacheHitTokens;
        private int _cachedLastCacheMissTokens;
        private string _cachedCursorString = "";
        private string _cachedWaitingDotsString = "";

        /// <summary>
        /// 添加菜单项以打开窗口。
        /// </summary>
        [MenuItem("Tools/AI 游戏开发助手")]
        public static void ShowWindow()
        {
            var window = GetWindow<UnityEditorAIAssistantWindow>("AI 助手");
            window.minSize = new Vector2(400, 600);
        }

        /// <summary>
        /// 窗口启用时初始化 Presenter 和设置，并注册编辑器更新回调。
        /// 若检测到脚本重新编译完成，自动发送系统通知给 LLM。
        /// </summary>
        private void OnEnable()
        {
            var model = new LLMEditorAssistant();
            _presenter = new LLMEditorAssistantPresenter(this, model);

            // 从 EditorPrefs 读取设置面板的展开状态
            _showApiSettings = EditorPrefs.GetBool("LLM_SHOW_API_SETTINGS", true);
            _showFunctionSettings = EditorPrefs.GetBool("LLM_SHOW_FUNC_SETTINGS", true);

            EditorApplication.update += OnEditorUpdate;

            // 处理脚本重新编译后的续接逻辑
            if (SessionState.GetBool("ASSET_REFRESH", false))
            {
                SessionState.EraseBool("ASSET_REFRESH");
                _presenter.SendMessageToLLM("system", "[系统通知] 代码编译且资产刷新已完成，运行环境已更新。除非你有工作未完成，否则必须停止本轮对话并询问用户是否继续。不要编造任务，以之前的发言为准。");
            }
        }

        /// <summary>
        /// 窗口禁用时保存设置状态，注销回调，并释放 Presenter 资源。
        /// </summary>
        private void OnDisable()
        {
            EditorPrefs.SetBool("LLM_SHOW_API_SETTINGS", _showApiSettings);
            EditorPrefs.SetBool("LLM_SHOW_FUNC_SETTINGS", _showFunctionSettings);

            EditorApplication.update -= OnEditorUpdate;

            _presenter?.Dispose();
        }

        // 注释掉的强制滚动到底部方法，可能后续会启用
        // public void RefreshUI()
        // {
        //     scrollPosition.y = float.MaxValue;
        // }

        /// <summary>
        /// 每帧检查请求状态，若正在请求则自动滚动到底部并重绘窗口。
        /// </summary>
        private void OnEditorUpdate()
        {
            if (_presenter == null) return;
            if (_presenter.IsRequesting)
            {
                scrollPosition.y = float.MaxValue;
                Repaint();
            }
        }

        /// <summary>
        /// 绘制整个窗口的内容：设置面板、对话历史、底部输入区。
        /// </summary>
        private void OnGUI()
        {
            if (_presenter == null) return;

            // 在布局阶段缓存 Presenter 状态快照，避免在绘制阶段重复计算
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
                _cachedCursorString = (EditorApplication.timeSinceStartup % 1.0 < 0.5) ? " █" : "";
                _cachedWaitingDotsString = (EditorApplication.timeSinceStartup % 1.0 < 0.5) ? "..." : " ..";
            }

            DrawSettingsPanels();
            DrawChatHistory();
            DrawBottomPanel();
        }

        /// <summary>
        /// 绘制 API 设置和功能设置两个折叠面板。
        /// </summary>
        private void DrawSettingsPanels()
        {
            // 初始化对话文本样式（富文本支持）
            if (_chatStyle == null)
            {
                _chatStyle = new GUIStyle(EditorStyles.wordWrappedLabel) { richText = true };
            }

            // 请求期间禁止修改设置
            GUI.enabled = !_cachedIsRequesting;

            // API 设置折叠面板
            _showApiSettings = EditorGUILayout.BeginFoldoutHeaderGroup(_showApiSettings, "API 设置");
            if (_showApiSettings)
            {
                EditorGUI.indentLevel++;
                _presenter.Config.ApiUrl = EditorGUILayout.TextField("API URL", _presenter.Config.ApiUrl);
                _presenter.Config.ApiKey = EditorGUILayout.PasswordField("API Key", _presenter.Config.ApiKey);
                _presenter.Config.ModelName = EditorGUILayout.TextField("模型名称", _presenter.Config.ModelName);
                _presenter.Config.ContextLength = EditorGUILayout.IntField("上下文长度", _presenter.Config.ContextLength);
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
            EditorGUILayout.Space();

            // 功能设置折叠面板
            _showFunctionSettings = EditorGUILayout.BeginFoldoutHeaderGroup(_showFunctionSettings, "功能设置");
            if (_showFunctionSettings)
            {
                EditorGUI.indentLevel++;
                _presenter.Config.EnableStream = EditorGUILayout.Toggle("启动流式传输", _presenter.Config.EnableStream);
                _presenter.Config.EnableThinking = EditorGUILayout.Toggle("启用深度思考", _presenter.Config.EnableThinking);
                _presenter.Config.ReasoningEffort = (ReasoningEffort)EditorGUILayout.EnumPopup("思考强度", _presenter.Config.ReasoningEffort);
                _presenter.Config.MaxToolCallTimes = EditorGUILayout.IntField("最大工具调用次数", _presenter.Config.MaxToolCallTimes);
                EditorGUI.indentLevel--;

                EditorGUILayout.Space(5);
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(15);
                if (GUILayout.Button("工具设置", GUILayout.Height(25), GUILayout.Width(150)))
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
        /// 绘制对话历史消息列表，支持不同角色显示、推理内容折叠、工具结果折叠等。
        /// </summary>
        private void DrawChatHistory()
        {
            GUILayout.Label("对话历史", EditorStyles.boldLabel);

            // 计算可用宽度
            float chatWidth = EditorGUIUtility.currentViewWidth - 50f;
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.ExpandHeight(true));

            var messages = _cachedMessages ?? new List<Message>();

            int msgIndex = 0;
            foreach (var msg in messages)
            {
                Color originalColor = GUI.color;

                // 用户消息显示为青色
                if (msg.role == "user")
                {
                    GUI.color = Color.cyan;
                    MarkdownRenderer.DrawSelectableText($"[You]: {msg.content}", _chatStyle, chatWidth);
                }
                // 助手消息
                else if (msg.role == "assistant")
                {
                    GUI.color = Color.white;

                    bool isLastMessage = (msg == messages[messages.Count - 1]);
                    bool hasReasoning = !string.IsNullOrEmpty(msg.reasoning_content);

                    // 判断是否正在流式输出推理内容
                    bool isReasoningNow = _cachedIsRequesting && string.IsNullOrEmpty(msg.content) && isLastMessage && _presenter.Config.EnableThinking;

                    if (hasReasoning || isReasoningNow)
                    {
                        // 根据皮肤模式选择适合阅读的灰色
                        Color reasoningColor = EditorGUIUtility.isProSkin ? new Color(0.75f, 0.75f, 0.75f) : new Color(0.4f, 0.4f, 0.4f);
                        GUI.color = reasoningColor;

                        // 初始化折叠状态，默认折叠
                        if (!_reasoningFoldoutStates.ContainsKey(msgIndex))
                        {
                            _reasoningFoldoutStates[msgIndex] = false;
                        }

                        // 阅后即焚逻辑：当推理完成/被中断时，自动折叠一次
                        if (isLastMessage && _cachedIsRequesting && isReasoningNow)
                        {
                            // 正在思考时保持展开（除非已自动折叠过）
                            if (!_autoCollapsedMessages.Contains(msgIndex))
                            {
                                _reasoningFoldoutStates[msgIndex] = true;
                            }
                        }
                        else
                        {
                            // 思考结束或消息已非最后一条，执行一次自动折叠
                            if (!_autoCollapsedMessages.Contains(msgIndex))
                            {
                                _reasoningFoldoutStates[msgIndex] = false;
                                _autoCollapsedMessages.Add(msgIndex);
                            }
                        }

                        bool expanded = _reasoningFoldoutStates[msgIndex];
                        string foldoutTitle = isReasoningNow ? " ⚡ AI 思考中..." : " 💡 已深度思考";

                        GUIStyle foldoutStyle = new GUIStyle(EditorStyles.foldout);
                        foldoutStyle.normal.textColor = reasoningColor;
                        foldoutStyle.onNormal.textColor = reasoningColor;

                        expanded = EditorGUILayout.Foldout(expanded, foldoutTitle, true, foldoutStyle);
                        _reasoningFoldoutStates[msgIndex] = expanded;

                        if (expanded)
                        {
                            EditorGUI.indentLevel++;
                            string displayReasoning = msg.reasoning_content ?? "";
                            // 思考中时添加光标闪烁效果
                            if (isReasoningNow) displayReasoning += _cachedCursorString;
                            MarkdownRenderer.DrawSelectableText(displayReasoning, _chatStyle, chatWidth - 15f);
                            EditorGUI.indentLevel--;
                        }
                        GUI.color = Color.white;
                    }

                    // 显示正文内容
                    string displayContent = msg.content ?? "";
                    bool hasContent = !string.IsNullOrEmpty(displayContent);
                    bool isWaitingForContent = isLastMessage && _cachedIsRequesting && !isReasoningNow;

                    if (hasContent || isWaitingForContent)
                    {
                        GUILayout.Label("[AI]:", EditorStyles.boldLabel);

                        if (isWaitingForContent)
                        {
                            // 等待正文流式输出时，追加光标或省略号效果
                            if (hasContent) displayContent += _cachedCursorString;
                            else displayContent = _cachedWaitingDotsString;
                        }

                        // 使用 Markdown 渲染器显示内容，包括代码块独立滚动
                        MarkdownRenderer.DrawMarkdownContent(displayContent, _chatStyle, chatWidth, _codeBlockScrollStates);
                    }
                }
                // 工具调用结果消息
                else if (msg.role == "tool")
                {
                    // 为工具结果生成唯一键（名称+内容哈希），维持折叠状态
                    string contentHash = msg.content != null ? msg.content.GetHashCode().ToString() : "null";
                    string toolKey = $"{msg.name}_{contentHash}";
                    if (!_toolResultFoldoutStates.ContainsKey(toolKey))
                    {
                        _toolResultFoldoutStates[toolKey] = false;
                    }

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

                GUI.color = originalColor;
                msgIndex++;
            }
            EditorGUILayout.EndScrollView();
        }

        /// <summary>
        /// 绘制底部的用户输入区域、发送/停止按钮、上下文信息条等。
        /// </summary>
        private void DrawBottomPanel()
        {
            GUILayout.FlexibleSpace();
            EditorGUILayout.BeginVertical(GUI.skin.box);

            // 用于显示统计信息的样式
            GUIStyle statStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleRight,
                normal = new GUIStyleState { textColor = Color.gray }
            };

            int ctxTotal = _presenter.Config.ContextLength;
            if (_cachedLastTotalTokens > 0 && ctxTotal > 0)
            {
                // 上下文用量显示
                int usedTokens = _cachedLastTotalTokens;
                float ratio = Mathf.Clamp01((float)usedTokens / ctxTotal);
                string ctxText = $"上下文: {usedTokens:N0} / {ctxTotal:N0} tokens ({ratio * 100:F1}%)";
                GUILayout.Label(ctxText, statStyle);

                // 绘制进度条，颜色根据用量改变
                EditorGUILayout.BeginHorizontal();
                Rect barRect = GUILayoutUtility.GetRect(1, 6);
                if (barRect.width > 10)
                {
                    EditorGUI.DrawRect(barRect, new Color(0.15f, 0.15f, 0.15f));
                    Color barColor = ratio < 0.7f ? new Color(0.2f, 0.8f, 0.3f) :
                                   ratio < 0.9f ? new Color(0.9f, 0.7f, 0.1f) :
                                                  new Color(0.9f, 0.2f, 0.2f);
                    Rect filledRect = new Rect(barRect.x, barRect.y, barRect.width * ratio, barRect.height);
                    EditorGUI.DrawRect(filledRect, barColor);
                }
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(2);

                // 详细统计：输出、缓存命中/未命中
                float hitRate = _cachedLastPromptTokens > 0 ? ((float)_cachedLastCacheHitTokens / _cachedLastPromptTokens) * 100f : 0f;
                string statText = $"输出: {_cachedLastCompletionTokens:N0} | 缓存命中: {_cachedLastCacheHitTokens:N0} | 未命中: {_cachedLastCacheMissTokens:N0} | 命中率: {hitRate:F1}%";
                GUILayout.Label(statText, statStyle);
            }
            else
            {
                GUILayout.Label("暂无上下文信息，快发送一条消息吧！", statStyle);
            }

            // 请求中禁用输入框
            GUI.enabled = !_cachedIsRequesting;
            userInput = EditorGUILayout.TextArea(userInput, GUILayout.MinHeight(50), GUILayout.MaxHeight(100));

            EditorGUILayout.BeginHorizontal();
            GUI.enabled = true;

            if (_cachedIsRequesting)
            {
                // 停止按钮，红色背景突出显示
                Color originalColor = GUI.backgroundColor;
                GUI.backgroundColor = Color.red;
                if (GUILayout.Button("停止 (Stop)", GUILayout.Height(30)))
                {
                    _presenter.CancelRequest();
                    GUIUtility.ExitGUI();
                }
                GUI.backgroundColor = originalColor;
            }
            else
            {
                // 发送按钮
                if (GUILayout.Button("发送 (Send)", GUILayout.Height(30)))
                {
                    if (!string.IsNullOrEmpty(userInput))
                    {
                        string textToSend = userInput;
                        userInput = "";
                        // 移除焦点，使界面更新
                        GUI.FocusControl(null);
                        _presenter.SendMessageToLLM("user", textToSend);
                        GUIUtility.ExitGUI();
                    }
                }
            }

            GUI.enabled = !_cachedIsRequesting;
            // 清空对话按钮，同时重置所有折叠和滚动状态
            if (GUILayout.Button("清空对话", GUILayout.Width(80), GUILayout.Height(30)))
            {
                _presenter.ClearContext();
                _codeBlockScrollStates.Clear();
                _toolResultFoldoutStates.Clear();
                _reasoningFoldoutStates.Clear();
                _autoCollapsedMessages.Clear();
                GUIUtility.ExitGUI();
            }
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();

            // 正在请求时给出提示
            if (_cachedIsRequesting)
            {
                EditorGUILayout.HelpBox("AI 正在思考并执行操作中...", MessageType.Info);
            }

            EditorGUILayout.EndVertical();
            GUILayout.Space(2);
        }
    }
}