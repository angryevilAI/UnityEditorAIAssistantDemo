using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

namespace UnityEditorAIAssistant
{
    public class UnityEditorAIAssistantWindow : EditorWindow
    {
        private LLMEditorAssistantPresenter _presenter;
        private string userInput = "";
        [SerializeField] private Vector2 scrollPosition;
        [SerializeField] private bool _showApiSettings = true;
        [SerializeField] private bool _showFunctionSettings = true;

        private Dictionary<string, Vector2> _codeBlockScrollStates = new Dictionary<string, Vector2>();
        private Dictionary<string, bool> _toolResultFoldoutStates = new Dictionary<string, bool>();
        private Dictionary<int, bool> _reasoningFoldoutStates = new Dictionary<int, bool>(); // 记录思考过程折叠状态
        
        // 🌟 使用 HashSet 记录已经触发过“自动折叠”的消息索引，彻底解决折叠逻辑漏洞
        private HashSet<int> _autoCollapsedMessages = new HashSet<int>(); 
        
        private GUIStyle _chatStyle;

        // 缓存字段：在 Layout 事件中快照所有可变状态，确保同一帧内 Layout 和 Repaint 一致
        private List<Message> _cachedMessages;
        private bool _cachedIsRequesting;
        private int _cachedLastTotalTokens;
        private int _cachedLastPromptTokens;
        private int _cachedLastCompletionTokens;
        private int _cachedLastCacheHitTokens;
        private int _cachedLastCacheMissTokens;

        [MenuItem("Tools/AI 游戏开发助手")]
        public static void ShowWindow()
        {
            var window = GetWindow<UnityEditorAIAssistantWindow>("AI 助手");
            window.minSize = new Vector2(400, 600);
        }

        private void OnEnable()
        {
            var model = new LLMEditorAssistant();
            _presenter = new LLMEditorAssistantPresenter(this, model);

            _showApiSettings = EditorPrefs.GetBool("LLM_SHOW_API_SETTINGS", true);
            _showFunctionSettings = EditorPrefs.GetBool("LLM_SHOW_FUNC_SETTINGS", true);

            EditorApplication.update += OnEditorUpdate;

            // 🌟 核心唤醒：检测是否刚刚经历了一次真实的 Domain Reload
            if (SessionState.GetBool("ASSET_REFRESH", false))
            {
                SessionState.EraseBool("ASSET_REFRESH");
                _presenter.SendMessageToLLM("system", "[系统通知] 代码编译且资产刷新已完成，运行环境已更新。除非你有工作未完成，否则必须停止本轮对话并询问用户是否继续。不要编造任务，以之前的发言为准。");
            }
        }

        private void OnDisable()
        {
            EditorPrefs.SetBool("LLM_SHOW_API_SETTINGS", _showApiSettings);
            EditorPrefs.SetBool("LLM_SHOW_FUNC_SETTINGS", _showFunctionSettings);

            EditorApplication.update -= OnEditorUpdate;

            _presenter?.Dispose();
        }

        public void RefreshUI()
        {
            scrollPosition.y = float.MaxValue;
        }

        private void OnEditorUpdate()
        {
            if (_presenter == null) return;
            if (_presenter.IsRequesting)
            {
                Repaint();
            }
        }

        private void OnGUI()
        {
            if (_presenter == null) return;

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
            }

            DrawSettingsPanels();
            DrawChatHistory();
            DrawBottomPanel();
        }

        private void DrawSettingsPanels()
        {
            if (_chatStyle == null)
            {
                _chatStyle = new GUIStyle(EditorStyles.wordWrappedLabel) { richText = true };
            }

            GUI.enabled = !_cachedIsRequesting;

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

        private void DrawChatHistory()
        {
            GUILayout.Label("对话历史", EditorStyles.boldLabel);

            float chatWidth = EditorGUIUtility.currentViewWidth - 50f;
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.ExpandHeight(true));

            var messages = _cachedMessages ?? new List<Message>();

            int msgIndex = 0;
            foreach (var msg in messages)
            {
                Color originalColor = GUI.color;

                if (msg.role == "user")
                {
                    GUI.color = Color.cyan;
                    MarkdownRenderer.DrawSelectableText($"[You]: {msg.content}", _chatStyle, chatWidth);
                }
                else if (msg.role == "assistant")
                {
                    GUI.color = Color.white;

                    bool isLastMessage = (msg == messages[messages.Count - 1]);
                    bool hasReasoning = !string.IsNullOrEmpty(msg.reasoning_content);
                    
                    bool isReasoningNow = _cachedIsRequesting && string.IsNullOrEmpty(msg.content) && isLastMessage && _presenter.Config.EnableThinking;

                    if (hasReasoning || isReasoningNow)
                    {
                        // 🌟 使用自适应的亮灰色，彻底解决暗色主题下看不清的问题
                        Color reasoningColor = EditorGUIUtility.isProSkin ? new Color(0.75f, 0.75f, 0.75f) : new Color(0.4f, 0.4f, 0.4f);
                        GUI.color = reasoningColor;

                        if (!_reasoningFoldoutStates.ContainsKey(msgIndex))
                        {
                            _reasoningFoldoutStates[msgIndex] = false; 
                        }

                        // 🌟 更严谨的阅后即焚逻辑 (使用 HashSet)
                        if (isLastMessage && _cachedIsRequesting && isReasoningNow)
                        {
                            // 正在思考时，如果还没记录过折叠，保持展开
                            if (!_autoCollapsedMessages.Contains(msgIndex))
                            {
                                _reasoningFoldoutStates[msgIndex] = true;
                            }
                        }
                        else
                        {
                            // 思考结束（不论是开始输出正文，还是发出了工具调用导致它不再是最后一条消息）
                            // 只要没被自动折叠过，就强制折叠一次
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
                            if (isReasoningNow) displayReasoning += (EditorApplication.timeSinceStartup % 1.0 < 0.5) ? " █" : "";
                            MarkdownRenderer.DrawSelectableText(displayReasoning, _chatStyle, chatWidth - 15f);
                            EditorGUI.indentLevel--;
                        }
                        GUI.color = Color.white;
                    }

                    // 🌟 只有当真正有内容输出，或者正在等待正文输出时，才渲染 [AI]: 标签
                    string displayContent = msg.content ?? "";
                    bool hasContent = !string.IsNullOrEmpty(displayContent);
                    bool isWaitingForContent = isLastMessage && _cachedIsRequesting && !isReasoningNow;

                    if (hasContent || isWaitingForContent)
                    {
                        GUILayout.Label("[AI]:", EditorStyles.boldLabel);

                        if (isWaitingForContent)
                        {
                            if (hasContent) displayContent += (EditorApplication.timeSinceStartup % 1.0 < 0.5) ? " █" : "";
                            else displayContent = (EditorApplication.timeSinceStartup % 1.0 < 0.5) ? "..." : " ..";
                        }

                        MarkdownRenderer.DrawMarkdownContent(displayContent, _chatStyle, chatWidth, _codeBlockScrollStates);
                    }
                }
                else if (msg.role == "tool")
                {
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

        private void DrawBottomPanel()
        {
            GUILayout.FlexibleSpace();
            EditorGUILayout.BeginVertical(GUI.skin.box);

            GUIStyle statStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleRight,
                normal = new GUIStyleState { textColor = Color.gray }
            };

            int ctxTotal = _presenter.Config.ContextLength;
            if (_cachedLastTotalTokens > 0 && ctxTotal > 0)
            {
                int usedTokens = _cachedLastTotalTokens;
                float ratio = Mathf.Clamp01((float)usedTokens / ctxTotal);
                string ctxText = $"上下文: {usedTokens:N0} / {ctxTotal:N0} tokens ({ratio * 100:F1}%)";
                GUILayout.Label(ctxText, statStyle);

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

                float hitRate = _cachedLastPromptTokens > 0 ? ((float)_cachedLastCacheHitTokens / _cachedLastPromptTokens) * 100f : 0f;
                string statText = $"输出: {_cachedLastCompletionTokens:N0} | 缓存命中: {_cachedLastCacheHitTokens:N0} | 未命中: {_cachedLastCacheMissTokens:N0} | 命中率: {hitRate:F1}%";
                GUILayout.Label(statText, statStyle);
            }
            else
            {
                GUILayout.Label("暂无上下文信息，快发送一条消息吧！", statStyle);
            }

            GUI.enabled = !_cachedIsRequesting;
            userInput = EditorGUILayout.TextArea(userInput, GUILayout.MinHeight(50), GUILayout.MaxHeight(100));

            EditorGUILayout.BeginHorizontal();
            GUI.enabled = true;

            if (_cachedIsRequesting)
            {
                Color originalColor = GUI.backgroundColor;
                GUI.backgroundColor = Color.red;
                if (GUILayout.Button("停止 (Stop)", GUILayout.Height(30)))
                {
                    _presenter.CancelRequest();
                }
                GUI.backgroundColor = originalColor;
            }
            else
            {
                if (GUILayout.Button("发送 (Send)", GUILayout.Height(30)))
                {
                    if (!string.IsNullOrEmpty(userInput))
                    {
                        string textToSend = userInput;
                        userInput = "";
                        GUI.FocusControl(null);
                        _presenter.SendMessageToLLM("user", textToSend);
                    }
                }
            }

            GUI.enabled = !_cachedIsRequesting;
            if (GUILayout.Button("清空对话", GUILayout.Width(80), GUILayout.Height(30)))
            {
                _presenter.ClearContext();
                _codeBlockScrollStates.Clear();
                _toolResultFoldoutStates.Clear();
                _reasoningFoldoutStates.Clear();
                _autoCollapsedMessages.Clear(); // 🌟 清空 HashSet
            }
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();

            if (_cachedIsRequesting)
            {
                EditorGUILayout.HelpBox("AI 正在思考并执行操作中...", MessageType.Info);
            }

            EditorGUILayout.EndVertical();
            GUILayout.Space(2);
        }
    }
}