using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace UnityEditorAIAssistant
{
    public class LLMEditorAssistant : EditorWindow
    {
        // ==========================================
        // 1. 编辑器窗口与全局配置
        // ==========================================
        public string apiUrl = "https://api.deepseek.com/v1/chat/completions";
        public string apiKey = "";
        public string modelName = "deepseek-v4-flash";
        public ReasoningEffort reasoningEffort = ReasoningEffort.High;
        public bool enableThinking = true;
        public bool enableStream = true;
        public string[] stopSequences = new string[0];
        public int maxToolCallTimes = 10;

        public static bool pendingAssetRefresh = false;

        // UI 状态
        private string userInput = "";
        [SerializeField] private Vector2 scrollPosition;
        [SerializeField] private bool isRequesting = false;

        // 折叠面板状态
        [SerializeField] private bool _showApiSettings = true;
        [SerializeField] private bool _showFunctionSettings = true;

        // Token 统计状态
        private int _lastCompletionTokens = 0;
        private int _lastPromptTokens = 0;
        private int _lastCacheHitTokens = 0;
        private int _lastCacheMissTokens = 0;
        private int _lastTotalTokens = 0;

        // 用于记录多个代码块的独立滚动位置
        private Dictionary<string, Vector2> _codeBlockScrollStates = new Dictionary<string, Vector2>();

        // ==========================================
        // 2. 核心数据结构与事件
        // ==========================================
        public event Action<string> OnLLMResponse;
        public event Action<string> OnLLMError;

        [SerializeField] private List<Message> _systemMessageList = new List<Message>();
        [SerializeField] private List<Message> _messageList = new List<Message>();
        private Dictionary<string, Func<string, Task<string>>> _toolFunctionMap = new Dictionary<string, Func<string, Task<string>>>();
        private List<Tool> toolList = new List<Tool>();

        // ==========================================
        // 3. 菜单入口与生命周期
        // ==========================================
        [MenuItem("Tools/AI 游戏开发助手")]
        public static void ShowWindow()
        {
            var window = GetWindow<LLMEditorAssistant>("AI 助手");
            window.minSize = new Vector2(400, 600);
        }

        private void OnEnable()
        {
            // 防止 Unity 编译代码 (Domain Reload) 导致 UI 永久锁死
            isRequesting = false;
            pendingAssetRefresh = false;

            // 统一使用 EditorApplication.update 处理重绘，避免跨线程报错
            EditorApplication.update += OnEditorUpdate;

            apiUrl = EditorPrefs.GetString("LLM_API_URL", apiUrl);
            apiKey = EditorPrefs.GetString("LLM_API_KEY", apiKey);
            modelName = EditorPrefs.GetString("LLM_MODEL_NAME", modelName);
            enableThinking = EditorPrefs.GetBool("LLM_ENABLE_THINKING", enableThinking);
            enableStream = EditorPrefs.GetBool("LLM_ENABLE_STREAM",enableStream);
            reasoningEffort = (ReasoningEffort)EditorPrefs.GetInt("LLM_REASONING_EFFORT", (int)reasoningEffort);
            maxToolCallTimes = EditorPrefs.GetInt("LLM_MAX_TOOL_CALL_TIMES", maxToolCallTimes);

            _showApiSettings = EditorPrefs.GetBool("LLM_SHOW_API_SETTINGS", true);
            _showFunctionSettings = EditorPrefs.GetBool("LLM_SHOW_FUNC_SETTINGS", true);

            _lastCompletionTokens = EditorPrefs.GetInt("LLM_TOKENS_COMPLETION", 0);
            _lastPromptTokens = EditorPrefs.GetInt("LLM_TOKENS_PROMPT", 0);
            _lastCacheHitTokens = EditorPrefs.GetInt("LLM_TOKENS_CACHE_HIT", 0);
            _lastCacheMissTokens = EditorPrefs.GetInt("LLM_TOKENS_CACHE_MISS", 0);
            _lastTotalTokens = EditorPrefs.GetInt("LLM_TOKENS_TOTAL", 0);

            OnLLMResponse += (res) => { isRequesting = false; Repaint(); };
            OnLLMError += (err) => { isRequesting = false; Repaint(); };

            _systemMessageList.Clear();
            _systemMessageList.Add(new Message
            {
                role = "system",
                content = "你是 Unity 引擎的专业 AI 助手。你的核心任务是协助开发者操作编辑器。只要用户的需求涉及到操控Unity引擎，你必须调用对应的工具(Tools)来完成，绝对不要仅用文字描述步骤！"
            });

            if (this != null)
            {
                _toolFunctionMap.Clear();
                toolList.Clear();
                Tools.ToolRegister.RegisterEditorTools(this);
                Repaint();
            }
        }

        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;

            EditorPrefs.SetString("LLM_API_URL", apiUrl);
            EditorPrefs.SetString("LLM_API_KEY", apiKey);
            EditorPrefs.SetString("LLM_MODEL_NAME", modelName);
            EditorPrefs.SetBool("LLM_ENABLE_THINKING", enableThinking);
            EditorPrefs.SetBool("LLM_ENABLE_STREAM",enableStream);
            EditorPrefs.SetInt("LLM_REASONING_EFFORT", (int)reasoningEffort);
            EditorPrefs.SetInt("LLM_MAX_TOOL_CALL_TIMES", maxToolCallTimes);

            EditorPrefs.SetBool("LLM_SHOW_API_SETTINGS", _showApiSettings);
            EditorPrefs.SetBool("LLM_SHOW_FUNC_SETTINGS", _showFunctionSettings);

            EditorPrefs.SetInt("LLM_TOKENS_COMPLETION", _lastCompletionTokens);
            EditorPrefs.SetInt("LLM_TOKENS_PROMPT", _lastPromptTokens);
            EditorPrefs.SetInt("LLM_TOKENS_CACHE_HIT", _lastCacheHitTokens);
            EditorPrefs.SetInt("LLM_TOKENS_CACHE_MISS", _lastCacheMissTokens);
            EditorPrefs.SetInt("LLM_TOKENS_TOTAL", _lastTotalTokens);

            OnLLMResponse = null;
            OnLLMError = null;
        }

        private void OnEditorUpdate()
        {
            if (isRequesting)
            {
                Repaint();
            }
        }

        // ==========================================
        // 4. GUI 渲染逻辑
        // ==========================================
        private void OnGUI()
        {
            _showApiSettings = EditorGUILayout.BeginFoldoutHeaderGroup(_showApiSettings, "API 设置");
            if (_showApiSettings)
            {
                EditorGUI.indentLevel++;
                apiUrl = EditorGUILayout.TextField("API URL", apiUrl);
                apiKey = EditorGUILayout.PasswordField("API Key", apiKey);
                modelName = EditorGUILayout.TextField("模型名称", modelName);
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
            EditorGUILayout.Space();

            _showFunctionSettings = EditorGUILayout.BeginFoldoutHeaderGroup(_showFunctionSettings, "功能设置");
            if (_showFunctionSettings)
            {
                EditorGUI.indentLevel++;
                enableStream=EditorGUILayout.Toggle("启动流式传输",enableStream);
                enableThinking = EditorGUILayout.Toggle("启用思考过程", enableThinking);
                reasoningEffort = (ReasoningEffort)EditorGUILayout.EnumPopup("思考强度", reasoningEffort);
                maxToolCallTimes = EditorGUILayout.IntField("最大工具调用次数", maxToolCallTimes);
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
            EditorGUILayout.Space();

            GUIStyle chatStyle = new GUIStyle(EditorStyles.wordWrappedLabel) { richText = true };
            GUILayout.Label("对话历史", EditorStyles.boldLabel);

            float chatWidth = EditorGUIUtility.currentViewWidth - 50f;

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.ExpandHeight(true));
            foreach (var msg in _messageList)
            {
                if (msg.role == "user")
                {
                    GUI.color = Color.cyan;
                    MarkdownRenderer.DrawSelectableText($"[You]: {msg.content}", chatStyle, chatWidth);
                }
                else if (msg.role == "assistant")
                {
                    GUI.color = Color.white;
                    if (!string.IsNullOrEmpty(msg.reasoning_content))
                    {
                        GUI.color = Color.gray;
                        MarkdownRenderer.DrawSelectableText($"[AI 思考中...]\n{msg.reasoning_content}", chatStyle, chatWidth);
                        GUI.color = Color.white;
                    }

                    GUILayout.Label("[AI]:", EditorStyles.boldLabel);
                    MarkdownRenderer.DrawMarkdownContent(msg.content, chatStyle, chatWidth,_codeBlockScrollStates);
                }
                else if (msg.role == "tool")
                {
                    GUI.color = Color.yellow;
                    MarkdownRenderer.DrawSelectableText($"[Tool Result] {msg.name}:\n{msg.content}", chatStyle, chatWidth);
                }
                GUI.color = Color.white;
            }
            EditorGUILayout.EndScrollView();

            GUILayout.FlexibleSpace();

            EditorGUILayout.BeginVertical(GUI.skin.box);

            if (_lastTotalTokens > 0)
            {
                float hitRate = _lastPromptTokens > 0 ? ((float)_lastCacheHitTokens / _lastPromptTokens) * 100f : 0f;
                GUIStyle statStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleRight,
                    normal = new GUIStyleState { textColor = Color.gray }
                };
                string statText = $"Tokens 消耗 - 总计: {_lastTotalTokens} | 输出: {_lastCompletionTokens} | 缓存命中: {_lastCacheHitTokens} | 未命中: {_lastCacheMissTokens} | 命中率: {hitRate:F1}%";
                GUILayout.Label(statText, statStyle);
            }

            GUI.enabled = !isRequesting;
            userInput = EditorGUILayout.TextArea(userInput, GUILayout.MinHeight(50), GUILayout.MaxHeight(100));

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("发送 (Send)", GUILayout.Height(30)))
            {
                if (!string.IsNullOrEmpty(userInput))
                {
                    string textToSend = userInput;
                    userInput = "";
                    GUI.FocusControl(null);
                    SendMessageToLLM("user", textToSend);
                }
            }
            if (GUILayout.Button("清空对话", GUILayout.Width(80), GUILayout.Height(30)))
            {
                ClearContext();
            }
            EditorGUILayout.EndHorizontal();
            GUI.enabled = true;

            if (isRequesting)
            {
                EditorGUILayout.HelpBox("AI 正在思考并执行操作中...", MessageType.Info);
            }

            EditorGUILayout.EndVertical();
            GUILayout.Space(2);
        }

        // ==========================================
        // 5. 核心调度与工具执行逻辑
        // ==========================================
        public void SendMessageToLLM(string role, string content)
        {
            Message message = new Message { role = role, content = content };
            AddMessage(message);
            isRequesting = true;
            _ = GetLLMResponseAsync(_messageList.ToArray());
        }

        public void AddMessage(Message message)
        {
            _messageList.Add(message);
            scrollPosition.y = float.MaxValue;
            Repaint();
        }

        public void ClearContext()
        {
            _messageList.Clear();
            _lastCompletionTokens = 0;
            _lastPromptTokens = 0;
            _lastCacheHitTokens = 0;
            _lastCacheMissTokens = 0;
            _lastTotalTokens = 0;
            _codeBlockScrollStates.Clear();

            EditorPrefs.DeleteKey("LLM_TOKENS_COMPLETION");
            EditorPrefs.DeleteKey("LLM_TOKENS_PROMPT");
            EditorPrefs.DeleteKey("LLM_TOKENS_CACHE_HIT");
            EditorPrefs.DeleteKey("LLM_TOKENS_CACHE_MISS");
            EditorPrefs.DeleteKey("LLM_TOKENS_TOTAL");

            Repaint();
        }

        public bool RegisterTool(string toolName, string description, object parameters, Func<string, Task<string>> function)
        {
            if (!_toolFunctionMap.ContainsKey(toolName))
            {
                _toolFunctionMap.Add(toolName, function);
                Tool tool = new Tool
                {
                    type = "function",
                    function = new RequestFunction { description = description, name = toolName, parameters = parameters }
                };
                toolList.Add(tool);
                return true;
            }
            return false;
        }

        public bool RegisterTool(string toolName, string description, object parameters, Func<string, string> function, bool useThreadPool = false)
        {
            if (useThreadPool) return RegisterTool(toolName, description, parameters, (input) => Task.Run(() => function(input)));
            else return RegisterTool(toolName, description, parameters, (input) => Task.FromResult(function(input)));
        }

        private async Task GetLLMResponseAsync(Message[] messages, int toolCallCount = 0)
        {
            try
            {
                List<Message> messageList = new List<Message>();
                messageList.AddRange(_systemMessageList);
                messageList.AddRange(messages);

                LLMResponse response = await LLMNetworkClient.SendChatRequestAsync(
                  apiUrl,
                  apiKey,
                  messageList.ToArray(),
                  modelName,
                  enableThinking,
                  reasoningEffort.ToString().ToLower(),
                  toolList.ToArray(),
                  stopSequences
                );

                if (response != null)
                {
                    if (response.usage != null)
                    {
                        _lastCompletionTokens = response.usage.completion_tokens;
                        _lastPromptTokens = response.usage.prompt_tokens;
                        _lastCacheHitTokens = response.usage.prompt_cache_hit_tokens;
                        _lastCacheMissTokens = response.usage.prompt_cache_miss_tokens;
                        _lastTotalTokens = response.usage.total_tokens;
                    }

                    if (response.choices != null && response.choices.Length > 0)
                    {
                        Choice choice = response.choices[0];
                        AddMessage(choice.message);

                        if (choice.message.tool_calls != null && choice.message.tool_calls.Length == 0)
                        {
                            choice.message.tool_calls = null;
                        }

                        if (choice.message.tool_calls != null && choice.message.tool_calls.Length > 0)
                        {
                            foreach (var toolCall in choice.message.tool_calls)
                            {
                                string toolResult = await ExecuteToolCallAsync(toolCall);
                                Message toolResponseMessage = new Message
                                {
                                    role = "tool",
                                    content = toolResult,
                                    tool_call_id = toolCall.id,
                                    name = toolCall.function.name
                                };
                                AddMessage(toolResponseMessage);
                            }
                        }

                        if (choice.finish_reason == "stop")
                        {
                            // 1. 发出完成信号，UI 解锁
                            OnLLMResponse?.Invoke(choice.message.content ?? "");

                            // 2. 【核心修复】：所有对话和操作都彻底结束后，检查是否需要统一刷新 Unity 资产
                            if (pendingAssetRefresh)
                            {
                                pendingAssetRefresh = false;
                                AssetDatabase.Refresh();
                            }
                        }
                        else if (choice.finish_reason == "tool_calls")
                        {
                            if (toolCallCount >= maxToolCallTimes)
                            {
                                OnLLMError?.Invoke("工具调用次数超过限制，强制结束对话。");
                                return;
                            }
                            // 带着工具调用的结果，去请求下一轮
                            await GetLLMResponseAsync(_messageList.ToArray(), toolCallCount + 1);
                        }
                        else
                        {
                            OnLLMError?.Invoke($"停止原因为: {choice.finish_reason}");
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError("AI 助手异常: " + e.Message);
                OnLLMError?.Invoke(e.Message);
            }
        }

        private async Task<string> ExecuteToolCallAsync(Tool_Call toolCall)
        {
            string name = toolCall.function.name;
            string arguments = toolCall.function.arguments;

            if (!_toolFunctionMap.ContainsKey(name))
                return $"未找到工具 {name} 的实现";

            try
            {
                return await _toolFunctionMap[name](arguments);
            }
            catch (Exception e)
            {
                return $"调用工具 {name} 时发生错误: {e.Message}";
            }
        }
    }
}