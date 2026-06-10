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
        private GUIStyle _chatStyle;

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
            _presenter.LoadSettings();
            //EditorApplication.update += OnEditorUpdate;
        }

        private void OnDisable()
        {
            EditorPrefs.SetBool("LLM_SHOW_API_SETTINGS", _showApiSettings);
            EditorPrefs.SetBool("LLM_SHOW_FUNC_SETTINGS", _showFunctionSettings);
            
            _presenter?.SaveSettings();
            //EditorApplication.update -= OnEditorUpdate;
            _presenter?.Deinitialize();
        }

        public void RefreshUI()
        {
            // 当 Presenter 下发重绘通知时，强制滚动条置底并刷新
            scrollPosition.y = float.MaxValue; 
            Repaint();
        }

        // private void OnEditorUpdate()
        // {
        //     // 如果处于思考中，为了体现打字机逐字输出的光标闪烁，需要每帧刷新 UI
        //     if (_presenter != null && _presenter.IsRequesting)
        //     {
        //         Repaint();
        //     }
        // }

        private void OnGUI()
        {
            if (_presenter == null) return;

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

            GUI.enabled = !_presenter.IsRequesting;
            
            _showApiSettings = EditorGUILayout.BeginFoldoutHeaderGroup(_showApiSettings, "API 设置");
            if (_showApiSettings)
            {
                EditorGUI.indentLevel++;
                // 所有的读写全部通过 Presenter 的安全通道进行
                _presenter.Config.ApiUrl = EditorGUILayout.TextField("API URL", _presenter.Config.ApiUrl);
                _presenter.Config.ApiKey = EditorGUILayout.PasswordField("API Key", _presenter.Config.ApiKey);
                _presenter.Config.ModelName = EditorGUILayout.TextField("模型名称", _presenter.Config.ModelName);
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
            EditorGUILayout.Space();

            _showFunctionSettings = EditorGUILayout.BeginFoldoutHeaderGroup(_showFunctionSettings, "功能设置");
            if (_showFunctionSettings)
            {
                EditorGUI.indentLevel++;
                _presenter.Config.EnableStream = EditorGUILayout.Toggle("启动流式传输", _presenter.Config.EnableStream);
                _presenter.Config.EnableThinking = EditorGUILayout.Toggle("启用思考过程", _presenter.Config.EnableThinking);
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

            // 通过 Presenter 拉取上下文
            var messages = _presenter.GetMessages().ToList();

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
                    bool isReasoningNow = _presenter.IsRequesting && string.IsNullOrEmpty(msg.content) && isLastMessage;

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

                    if (isLastMessage && _presenter.IsRequesting)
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

            // 通过 Presenter 获取 Token 统计
            if (_presenter.LastTotalTokens > 0)
            {
                float hitRate = _presenter.LastPromptTokens > 0 ? ((float)_presenter.LastCacheHitTokens / _presenter.LastPromptTokens) * 100f : 0f;
                string statText = $"Tokens 消耗 - 总计: {_presenter.LastTotalTokens} | 输出: {_presenter.LastCompletionTokens} | 缓存命中: {_presenter.LastCacheHitTokens} | 未命中: {_presenter.LastCacheMissTokens} | 命中率: {hitRate:F1}%";
                GUILayout.Label(statText, statStyle);
            }
            else
            {
                GUILayout.Label("Tokens 消耗 - 暂无数据（发送消息后将自动统计）", statStyle);
            }

            GUI.enabled = !_presenter.IsRequesting;
            userInput = EditorGUILayout.TextArea(userInput, GUILayout.MinHeight(50), GUILayout.MaxHeight(100));

            EditorGUILayout.BeginHorizontal();
            GUI.enabled = true;
            
            if (_presenter.IsRequesting)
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
                        GUI.FocusControl(null); // 清除焦点
                        _presenter.SendUserMessage(textToSend); // 触发发送意图
                    }
                }
            }
            
            GUI.enabled = !_presenter.IsRequesting;
            if (GUILayout.Button("清空对话", GUILayout.Width(80), GUILayout.Height(30)))
            {
                _presenter.ClearContext(); 
                _codeBlockScrollStates.Clear();
                _toolResultFoldoutStates.Clear();
            }
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();

            if (_presenter.IsRequesting)
            {
                EditorGUILayout.HelpBox("AI 正在思考并执行操作中...", MessageType.Info);
            }

            EditorGUILayout.EndVertical();
            GUILayout.Space(2);
        }
    }
}