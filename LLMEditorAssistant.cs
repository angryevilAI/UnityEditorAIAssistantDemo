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
        // 1. 编辑器窗口与配置
        // ==========================================
        public string apiUrl = "https://api.deepseek.com/v1/chat/completions";
        public string apiKey = "";
        public string modelName = "deepseek-v4-flash";
        public ReasoningEffort reasoningEffort = ReasoningEffort.High;
        public bool enableThinking = true;
        public string[] stopSequences = new string[0];
        public int maxToolCallTimes = 10;

        // UI 状态
        private string userInput = "";
        [SerializeField] private Vector2 scrollPosition;
        [SerializeField] private bool isRequesting = false;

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
        // 3. 菜单入口与 GUI 渲染
        // ==========================================
        [MenuItem("Tools/AI 游戏开发助手")]
        public static void ShowWindow()
        {
            var window = GetWindow<LLMEditorAssistant>("AI 助手");
            window.minSize = new Vector2(400, 600);
        }

        private void OnEnable()
        {
            apiUrl = EditorPrefs.GetString("LLM_API_URL", apiUrl);
            apiKey = EditorPrefs.GetString("LLM_API_KEY", apiKey);
            modelName = EditorPrefs.GetString("LLM_MODEL_NAME", modelName);
            enableThinking = EditorPrefs.GetBool("LLM_ENABLE_THINKING", enableThinking);
            reasoningEffort = (ReasoningEffort)EditorPrefs.GetInt("LLM_REASONING_EFFORT", (int)reasoningEffort);
            maxToolCallTimes = EditorPrefs.GetInt("LLM_MAX_TOOL_CALL_TIMES", maxToolCallTimes);

            OnLLMResponse += (res) => { isRequesting = false; Repaint(); };
            OnLLMError += (err) => { isRequesting = false; Repaint(); };

            EditorApplication.delayCall += () =>
            {
                if (this == null) return; // 防止窗口刚好被关掉
                _toolFunctionMap.Clear();
                toolList.Clear();
                Tools.ToolRegister.RegisterEditorTools(this);
                Repaint();
            };
        }

        private void OnDisable()
        {
            EditorPrefs.SetString("LLM_API_URL", apiUrl);
            EditorPrefs.SetString("LLM_API_KEY", apiKey);
            EditorPrefs.SetString("LLM_MODEL_NAME", modelName);
            EditorPrefs.SetBool("LLM_ENABLE_THINKING", enableThinking);
            EditorPrefs.SetInt("LLM_REASONING_EFFORT", (int)reasoningEffort);
            EditorPrefs.SetInt("LLM_MAX_TOOL_CALL_TIMES", maxToolCallTimes);
            Tools.ToolRegister.ClearTools();
            OnLLMResponse = null;
            OnLLMError = null;
        }

        private void OnGUI()
        {
            GUILayout.Label("API 设置", EditorStyles.boldLabel);
            apiUrl = EditorGUILayout.TextField("API URL", apiUrl);
            apiKey = EditorGUILayout.PasswordField("API Key", apiKey);
            modelName = EditorGUILayout.TextField("模型名称", modelName);
            EditorGUILayout.Space();

            GUILayout.Label("功能设置", EditorStyles.boldLabel);
            enableThinking = EditorGUILayout.Toggle("启用思考过程", enableThinking);
            reasoningEffort = (ReasoningEffort)EditorGUILayout.EnumPopup("思考强度", reasoningEffort);
            maxToolCallTimes = EditorGUILayout.IntField("最大工具调用次数", maxToolCallTimes);
            EditorGUILayout.Space();

            GUIStyle chatStyle = new GUIStyle(EditorStyles.wordWrappedLabel) { richText = true };

            GUILayout.Label("对话历史", EditorStyles.boldLabel);
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(300), GUILayout.ExpandHeight(true));
            foreach (var msg in _messageList)
            {
                if (msg.role == "user")
                {
                    GUI.color = Color.cyan;
                    GUILayout.Label($"[You]: {msg.content}", chatStyle);
                }
                else if (msg.role == "assistant")
                {
                    GUI.color = Color.white;
                    if (!string.IsNullOrEmpty(msg.reasoning_content))
                    {
                        GUI.color = Color.gray;
                        GUILayout.Label($"[AI 思考中...]\n{msg.reasoning_content}", chatStyle);
                        GUI.color = Color.white;
                    }
                    string formattedContent = ParseMarkdownToRichText(msg.content);
                    GUILayout.Label($"[AI]: {formattedContent}", chatStyle);
                }
                else if (msg.role == "tool")
                {
                    GUI.color = Color.yellow;
                    GUILayout.Label($"[Tool Result] {msg.name}: {msg.content}", chatStyle);
                }
                GUI.color = Color.white;
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.Space();

            GUI.enabled = !isRequesting;
            userInput = EditorGUILayout.TextArea(userInput, GUILayout.Height(60));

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
        }

        // ==========================================
        // 4. 核心调度与工具执行逻辑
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
            Repaint();
        }

        public void ClearContext()
        {
            _messageList.Clear();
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
            Debug.LogWarning($"工具函数 {toolName} 已注册，无法重复注册");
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

                // 调用刚刚抽离出来的网络层方法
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

                if (response != null && response.choices != null && response.choices.Length > 0)
                {
                    Choice choice = response.choices[0];
                    AddMessage(choice.message);
                    if (choice.message.tool_calls != null && choice.message.tool_calls.Length == 0)
                    {
                        choice.message.tool_calls = null;
                    }
                    // 处理工具调用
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
                    // 判断流程是结束还是继续
                    if (choice.finish_reason == "stop")
                    {
                        OnLLMResponse?.Invoke(choice.message.content ?? "");
                    }
                    else if (choice.finish_reason == "tool_calls")
                    {
                        if (toolCallCount >= maxToolCallTimes)
                        {
                            OnLLMError?.Invoke("工具调用次数超过限制，强制结束对话。");
                            return;
                        }
                        // 递归调用以将工具结果传回大模型
                        await GetLLMResponseAsync(_messageList.ToArray(), toolCallCount + 1);
                    }
                    else
                    {
                        OnLLMError?.Invoke($"停止原因为: {choice.finish_reason}");
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError(e.Message);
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

        // ==========================================
        // 5. 渲染辅助方法
        // ==========================================
        private string ParseMarkdownToRichText(string markdown)
        {
            if (string.IsNullOrEmpty(markdown)) return markdown;

            string text = markdown;
            text = Regex.Replace(text, @"```[^\n]*\n(.*?)```", "\n<color=#00FFFF>$1</color>\n", RegexOptions.Singleline);
            text = Regex.Replace(text, @"\`(.*?)\`", "<color=#FF00FF>$1</color>");
            text = Regex.Replace(text, @"\*\*(.*?)\*\*", "<b>$1</b>");
            text = Regex.Replace(text, @"\*(.*?)\*", "<i>$1</i>");
            text = Regex.Replace(text, @"^###\s(.*?)$", "<size=14><b><color=#FCE205>$1</color></b></size>", RegexOptions.Multiline);
            text = Regex.Replace(text, @"^##\s(.*?)$", "<size=16><b><color=#FCE205>$1</color></b></size>", RegexOptions.Multiline);
            text = Regex.Replace(text, @"^\#\s(.*?)$", "<size=18><b><color=#FCE205>$1</color></b></size>", RegexOptions.Multiline);

            return text;
        }
    }
}