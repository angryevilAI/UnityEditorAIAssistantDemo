using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

namespace UnityEditorAIAssistant
{
    public class UnityEditorAIAssistantWindow : EditorWindow
    {
        // 核心逻辑处理器
        private LLMEditorAssistant _assistant = new LLMEditorAssistant();

        // UI 专属状态
        private string userInput = "";
        [SerializeField] private Vector2 scrollPosition;
        [SerializeField] private bool _showApiSettings = true;
        [SerializeField] private bool _showFunctionSettings = true;

        private Dictionary<string, Vector2> _codeBlockScrollStates = new Dictionary<string, Vector2>();
        private Dictionary<string, bool> _toolResultFoldoutStates = new Dictionary<string, bool>();

        private GUIStyle _chatStyle;

        [MenuItem("Tools/AI 游戏开发助手")]
        public static void ShowWindow()
        {
            var window = GetWindow<UnityEditorAIAssistantWindow>("AI 助手");
            window.minSize = new Vector2(400, 600);
        }

        private void OnEnable()
        {
            LoadSettings();
            _assistant.OnLLMResponse += HandleResponse;
            _assistant.OnLLMError += HandleError;
            _assistant.OnRepaintRequested += HandleRepaint;
            EditorApplication.update += OnEditorUpdate;
            _assistant.Initialize();
        }

        private void OnDisable()
        {
            SaveSettings();

            if (_assistant != null)
            {
                _assistant.OnLLMResponse -= HandleResponse;
                _assistant.OnLLMError -= HandleError;
                _assistant.OnRepaintRequested -= HandleRepaint;
            }

            EditorApplication.update -= OnEditorUpdate;
        }

        private void LoadSettings()
        {
            _showApiSettings = EditorPrefs.GetBool("LLM_SHOW_API_SETTINGS", true);
            _showFunctionSettings = EditorPrefs.GetBool("LLM_SHOW_FUNC_SETTINGS", true);
            _assistant.LoadSettings();
        }

        private void SaveSettings()
        {
            if (_assistant == null) return;
            EditorPrefs.SetBool("LLM_SHOW_API_SETTINGS", _showApiSettings);
            EditorPrefs.SetBool("LLM_SHOW_FUNC_SETTINGS", _showFunctionSettings);
            _assistant.SaveSettings();
        }

        private void HandleResponse(string res) => Repaint();
        private void HandleError(string err) => Repaint();
        private void HandleRepaint()
        {
            scrollPosition.y = float.MaxValue;
            Repaint();
        }

        private void OnEditorUpdate()
        {
            if (_assistant != null && _assistant.IsRequesting)
            {
                Repaint();
            }
        }

        private void OnGUI()
        {
            if (_assistant == null) return;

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

            GUI.enabled = !_assistant.IsRequesting;
            
            // --- 1. API 设置 ---
            _showApiSettings = EditorGUILayout.BeginFoldoutHeaderGroup(_showApiSettings, "API 设置");
            if (_showApiSettings)
            {
                EditorGUI.indentLevel++;
                _assistant.apiUrl = EditorGUILayout.TextField("API URL", _assistant.apiUrl);
                _assistant.apiKey = EditorGUILayout.PasswordField("API Key", _assistant.apiKey);
                _assistant.modelName = EditorGUILayout.TextField("模型名称", _assistant.modelName);
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
            EditorGUILayout.Space();

            // --- 2. 功能设置 ---
            _showFunctionSettings = EditorGUILayout.BeginFoldoutHeaderGroup(_showFunctionSettings, "功能设置");
            if (_showFunctionSettings)
            {
                EditorGUI.indentLevel++;
                _assistant.enableStream = EditorGUILayout.Toggle("启动流式传输", _assistant.enableStream);
                _assistant.enableThinking = EditorGUILayout.Toggle("启用思考过程", _assistant.enableThinking);
                _assistant.reasoningEffort = (ReasoningEffort)EditorGUILayout.EnumPopup("思考强度", _assistant.reasoningEffort);
                _assistant.maxToolCallTimes = EditorGUILayout.IntField("最大工具调用次数", _assistant.maxToolCallTimes);
                EditorGUI.indentLevel--;

                // ==========================================
                // 仅放置一个进入独立设置窗口的入口按钮
                // ==========================================
                EditorGUILayout.Space(5);
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(15); // 跟随缩进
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

            var messages = _assistant.MessageList.ToList();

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
                    bool isReasoningNow = _assistant.IsRequesting && string.IsNullOrEmpty(msg.content) && isLastMessage;

                    if (hasReasoning || isReasoningNow)
                    {
                        GUI.color = Color.gray;
                        string displayReasoning = msg.reasoning_content ?? "";

                        if (isReasoningNow)
                        {
                            displayReasoning += (EditorApplication.timeSinceStartup % 1.0 < 0.5) ? " █" : "";
                        }

                        MarkdownRenderer.DrawSelectableText($"[AI 思考中...]\n{displayReasoning}", _chatStyle, chatWidth);
                        GUI.color = Color.white;
                    }

                    GUILayout.Label("[AI]:", EditorStyles.boldLabel);

                    string displayContent = msg.content ?? "";

                    if (isLastMessage && _assistant.IsRequesting)
                    {
                        if (!string.IsNullOrEmpty(msg.content))
                        {
                            if (EditorApplication.timeSinceStartup % 1.0 < 0.5) displayContent += " █";
                        }
                        else if (string.IsNullOrEmpty(msg.reasoning_content))
                        {
                            displayContent = (EditorApplication.timeSinceStartup % 1.0 < 0.5) ? "..." : " ..";
                        }
                    }

                    MarkdownRenderer.DrawMarkdownContent(displayContent, _chatStyle, chatWidth, _codeBlockScrollStates);
                }
                else if (msg.role == "tool")
                {
                    string toolKey = $"{msg.name}_{msg.GetHashCode()}";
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
                        MarkdownRenderer.DrawSelectableText(msg.content, _chatStyle, chatWidth);
                        EditorGUI.indentLevel--;
                    }
                    EditorGUILayout.EndFoldoutHeaderGroup();
                }

                GUI.color = originalColor;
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

            if (_assistant.lastTotalTokens > 0)
            {
                float hitRate = _assistant.lastPromptTokens > 0 ? ((float)_assistant.lastCacheHitTokens / _assistant.lastPromptTokens) * 100f : 0f;
                string statText = $"Tokens 消耗 - 总计: {_assistant.lastTotalTokens} | 输出: {_assistant.lastCompletionTokens} | 缓存命中: {_assistant.lastCacheHitTokens} | 未命中: {_assistant.lastCacheMissTokens} | 命中率: {hitRate:F1}%";
                GUILayout.Label(statText, statStyle);
            }
            else
            {
                GUILayout.Label("Tokens 消耗 - 暂无数据（发送消息后将自动统计）", statStyle);
            }

            GUI.enabled = !_assistant.IsRequesting;
            userInput = EditorGUILayout.TextArea(userInput, GUILayout.MinHeight(50), GUILayout.MaxHeight(100));

            EditorGUILayout.BeginHorizontal();
            GUI.enabled = true;
            if (_assistant.IsRequesting)
            {
                Color originalColor = GUI.backgroundColor;
                GUI.backgroundColor = Color.red;
                if (GUILayout.Button("停止 (Stop)", GUILayout.Height(30)))
                {
                    _assistant.CancelRequest();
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
                        _assistant.SendMessageToLLM("user", textToSend);
                    }
                }
            }
            GUI.enabled = !_assistant.IsRequesting;
            if (GUILayout.Button("清空对话", GUILayout.Width(80), GUILayout.Height(30)))
            {
                _assistant.ClearContext();
                _codeBlockScrollStates.Clear();
                _toolResultFoldoutStates.Clear();
            }
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();

            if (_assistant.IsRequesting)
            {
                EditorGUILayout.HelpBox("AI 正在思考并执行操作中...", MessageType.Info);
            }

            EditorGUILayout.EndVertical();
            GUILayout.Space(2);
        }
    }
}