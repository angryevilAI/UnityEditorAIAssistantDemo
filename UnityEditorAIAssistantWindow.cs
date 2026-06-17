using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant
{
    /// <summary>
    /// 主要的编辑器窗口，提供与 LLM 交互的 UI。
    /// 包含 API 设置、对话历史显示和消息输入/控制面板。
    /// </summary>
    public class UnityEditorAIAssistantWindow : EditorWindow
    {
        private LLMEditorAssistantPresenter _presenter;
        private string userInput = "";
        [SerializeField] private Vector2 scrollPosition;
        [SerializeField] private bool _showApiSettings = true;
        [SerializeField] private bool _showFunctionSettings = true;
        private Dictionary<string, Vector2> _codeBlockScrollStates = new Dictionary<string, Vector2>();
        private Dictionary<string, bool> _toolResultFoldoutStates = new Dictionary<string, bool>();
        private Dictionary<int, bool> _reasoningFoldoutStates = new Dictionary<int, bool>();
        private HashSet<int> _autoCollapsedMessages = new HashSet<int>();
        private GUIStyle _chatStyle;
        private int _selectedLocaleIndex = 0;
        private string[] _localeOptions;

        private List<Message> _cachedMessages;
        private bool _cachedIsRequesting;
        private int _cachedLastTotalTokens;
        private int _cachedLastPromptTokens;
        private int _cachedLastCompletionTokens;
        private int _cachedLastCacheHitTokens;
        private int _cachedLastCacheMissTokens;
        private string _cachedCursorString = "";
        private string _cachedWaitingDotsString = "";

        [MenuItem("Tools/AI 游戏开发助手")]
        public static void ShowWindow()
        {
            var window = GetWindow<UnityEditorAIAssistantWindow>(LocalizationManager.Tr("window_title", "AI 助手"));
            window.minSize = new Vector2(400, 600);
        }

        private void OnEnable()
        {
            var model = new LLMEditorAssistant();
            _presenter = new LLMEditorAssistantPresenter(this, model);
            _showApiSettings = EditorPrefs.GetBool("LLM_SHOW_API_SETTINGS", true);
            _showFunctionSettings = EditorPrefs.GetBool("LLM_SHOW_FUNC_SETTINGS", true);
            RefreshLocaleOptions();
            EditorApplication.update += OnEditorUpdate;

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

        private void OnEditorUpdate()
        {
            if (_presenter == null) return;
            if (_presenter.IsRequesting)
            {
                scrollPosition.y = float.MaxValue;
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
                _cachedCursorString = (EditorApplication.timeSinceStartup % 1.0 < 0.5) ? " █" : "";
                _cachedWaitingDotsString = (EditorApplication.timeSinceStartup % 1.0 < 0.5) ? "..." : " ..";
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

            _showApiSettings = EditorGUILayout.BeginFoldoutHeaderGroup(_showApiSettings, LocalizationManager.Tr("api_settings"));
            if (_showApiSettings)
            {
                EditorGUI.indentLevel++;
                _presenter.Config.ApiUrl = EditorGUILayout.TextField(LocalizationManager.Tr("api_url"), _presenter.Config.ApiUrl);
                _presenter.Config.ApiKey = EditorGUILayout.PasswordField(LocalizationManager.Tr("api_key"), _presenter.Config.ApiKey);
                _presenter.Config.ModelName = EditorGUILayout.TextField(LocalizationManager.Tr("model_name"), _presenter.Config.ModelName);
                _presenter.Config.ContextLength = EditorGUILayout.IntField(LocalizationManager.Tr("context_length"), _presenter.Config.ContextLength);
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
            EditorGUILayout.Space();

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

        private void DrawChatHistory()
        {
            GUILayout.Label(LocalizationManager.Tr("chat_history"), EditorStyles.boldLabel);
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
                    MarkdownRenderer.DrawSelectableText($"{LocalizationManager.Tr("label_you")}: {msg.content}", _chatStyle, chatWidth);
                }
                else if (msg.role == "assistant")
                {
                    GUI.color = Color.white;

                    bool isLastMessage = (msg == messages[messages.Count - 1]);
                    bool hasReasoning = !string.IsNullOrEmpty(msg.reasoning_content);
                    bool isReasoningNow = _cachedIsRequesting && string.IsNullOrEmpty(msg.content) && isLastMessage && _presenter.Config.EnableThinking;

                    if (hasReasoning || isReasoningNow)
                    {
                        Color reasoningColor = EditorGUIUtility.isProSkin ? new Color(0.75f, 0.75f, 0.75f) : new Color(0.4f, 0.4f, 0.4f);
                        GUI.color = reasoningColor;

                        if (!_reasoningFoldoutStates.ContainsKey(msgIndex))
                            _reasoningFoldoutStates[msgIndex] = false;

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
                else if (msg.role == "tool")
                {
                    string displayContent = msg.content;
                    bool isSuccess = false;
                    bool isParsedJson = false;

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

                    string contentHash = msg.content != null ? msg.content.GetHashCode().ToString() : "null";
                    string toolKey = $"{msg.name}_{contentHash}";
                    if (!_toolResultFoldoutStates.ContainsKey(toolKey))
                        _toolResultFoldoutStates[toolKey] = false;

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
                string ctxText = $"{LocalizationManager.Tr("ctx_label")}: {usedTokens:N0} / {ctxTotal:N0} tokens ({ratio * 100:F1}%)";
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

            GUI.enabled = !_cachedIsRequesting;
            userInput = EditorGUILayout.TextArea(userInput, GUILayout.MinHeight(50), GUILayout.MaxHeight(100));

            EditorGUILayout.BeginHorizontal();
            GUI.enabled = true;

            if (_cachedIsRequesting)
            {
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
