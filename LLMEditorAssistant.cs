using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System;
using System.Threading.Tasks;
using System.Threading;
using System.IO;
using Newtonsoft.Json;

namespace UnityEditorAIAssistant
{
    public class LLMEditorAssistant
    {
        public string apiUrl = "https://api.deepseek.com/v1/chat/completions";
        public string apiKey = "";
        public string modelName = "deepseek-v4-flash";
        public ReasoningEffort reasoningEffort = ReasoningEffort.High;
        public bool enableThinking = true;
        public bool enableStream = true;
        public string[] stopSequences = new string[0];
        public int maxToolCallTimes = 10;

        public static bool pendingAssetRefresh = false;
        public bool IsRequesting { get; private set; } = false;
        public bool enableExternalTools = false;

        // Token 统计状态
        public int lastCompletionTokens = 0;
        public int lastPromptTokens = 0;
        public int lastCacheHitTokens = 0;
        public int lastCacheMissTokens = 0;
        public int lastTotalTokens = 0;

        public event Action<string> OnLLMResponse;
        public event Action<string> OnLLMError;
        public event Action OnRepaintRequested;

        private List<Message> _systemMessageList = new List<Message>();
        public List<Message> MessageList { get; set; } = new List<Message>();

        private Dictionary<string, Func<string, Task<string>>> _toolFunctionMap = new Dictionary<string, Func<string, Task<string>>>();
        private List<Tool> toolList = new List<Tool>();

        private CancellationTokenSource _cancellationTokenSource;

        private string _contextFilePath => Path.Combine(Application.dataPath, "../Library/LLM_Context.json");

        public void Initialize()
        {
            IsRequesting = false;
            pendingAssetRefresh = false;

            _systemMessageList.Clear();
            _systemMessageList.Add(new Message
            {
                role = "system",
                content = "你是 Unity 引擎的专业 AI 助手。你的核心任务是协助开发者操作编辑器。只要用户的需求涉及到操控Unity引擎，你必须调用对应的工具(Tools)来完成，绝对不要仅用文字描述步骤！\n\n【格式严格要求】：由于编辑器UI渲染器的限制，绝对不要在 Markdown 表格（Table）内部使用多行代码块（```）。如果需要展示代码，请务必将其单独放在表格外部展示。"
            });

            _toolFunctionMap.Clear();
            toolList.Clear();

            Tools.ToolRegister.RegisterEditorTools(this);
        }

        public void LoadSettings()
        {
            apiUrl = EditorPrefs.GetString("LLM_API_URL", apiUrl);
            apiKey = EditorPrefs.GetString("LLM_API_KEY", apiKey);
            modelName = EditorPrefs.GetString("LLM_MODEL_NAME", modelName);
            enableThinking = EditorPrefs.GetBool("LLM_ENABLE_THINKING", enableThinking);
            enableStream = EditorPrefs.GetBool("LLM_ENABLE_STREAM", enableStream);
            reasoningEffort = (ReasoningEffort)EditorPrefs.GetInt("LLM_REASONING_EFFORT", (int)reasoningEffort);
            maxToolCallTimes = EditorPrefs.GetInt("LLM_MAX_TOOL_CALL_TIMES", maxToolCallTimes);
            enableExternalTools = EditorPrefs.GetBool("LLM_ENABLE_EXTERNAL_TOOLS", enableExternalTools);

            lastCompletionTokens = EditorPrefs.GetInt("LLM_TOKENS_COMPLETION", 0);
            lastPromptTokens = EditorPrefs.GetInt("LLM_TOKENS_PROMPT", 0);
            lastCacheHitTokens = EditorPrefs.GetInt("LLM_TOKENS_CACHE_HIT", 0);
            lastCacheMissTokens = EditorPrefs.GetInt("LLM_TOKENS_CACHE_MISS", 0);
            lastTotalTokens = EditorPrefs.GetInt("LLM_TOKENS_TOTAL", 0);

            try
            {
                MessageList = File.Exists(_contextFilePath)
                    ? (JsonConvert.DeserializeObject<List<Message>>(File.ReadAllText(_contextFilePath)) ?? new List<Message>())
                    : new List<Message>();
            }
            catch
            {
                MessageList = new List<Message>();
            }
        }

        public void SaveSettings()
        {
            EditorPrefs.SetString("LLM_API_URL", apiUrl);
            EditorPrefs.SetString("LLM_API_KEY", apiKey);
            EditorPrefs.SetString("LLM_MODEL_NAME", modelName);
            EditorPrefs.SetBool("LLM_ENABLE_THINKING", enableThinking);
            EditorPrefs.SetBool("LLM_ENABLE_STREAM", enableStream);
            EditorPrefs.SetInt("LLM_REASONING_EFFORT", (int)reasoningEffort);
            EditorPrefs.SetInt("LLM_MAX_TOOL_CALL_TIMES", maxToolCallTimes);
            EditorPrefs.SetBool("LLM_ENABLE_EXTERNAL_TOOLS", enableExternalTools);
            EditorPrefs.SetInt("LLM_TOKENS_COMPLETION", lastCompletionTokens);
            EditorPrefs.SetInt("LLM_TOKENS_PROMPT", lastPromptTokens);
            EditorPrefs.SetInt("LLM_TOKENS_CACHE_HIT", lastCacheHitTokens);
            EditorPrefs.SetInt("LLM_TOKENS_CACHE_MISS", lastCacheMissTokens);
            EditorPrefs.SetInt("LLM_TOKENS_TOTAL", lastTotalTokens);

            try
            {
                File.WriteAllText(_contextFilePath, JsonConvert.SerializeObject(MessageList, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"保存对话历史失败: {e.Message}");
            }
        }

        public void ClearContext()
        {
            MessageList.Clear();

            // 清空对话的同时清空 Token 统计
            lastCompletionTokens = 0;
            lastPromptTokens = 0;
            lastCacheHitTokens = 0;
            lastCacheMissTokens = 0;
            lastTotalTokens = 0;

            EditorPrefs.DeleteKey("LLM_TOKENS_COMPLETION");
            EditorPrefs.DeleteKey("LLM_TOKENS_PROMPT");
            EditorPrefs.DeleteKey("LLM_TOKENS_CACHE_HIT");
            EditorPrefs.DeleteKey("LLM_TOKENS_CACHE_MISS");
            EditorPrefs.DeleteKey("LLM_TOKENS_TOTAL");

            // 清空上下文文件
            try
            {
                File.WriteAllText(_contextFilePath, "[]");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"清空上下文文件失败: {e.Message}");
            }

            OnRepaintRequested?.Invoke();
        }

        public void CancelRequest()
        {
            if (IsRequesting && _cancellationTokenSource != null)
            {
                _cancellationTokenSource.Cancel();
                IsRequesting = false;
                OnLLMError?.Invoke("AI 请求已被用户手动停止。");
                OnRepaintRequested?.Invoke();
            }
        }

        public void SendMessageToLLM(string role, string content)
        {
            Message message = new Message { role = role, content = content };
            AddMessage(message);
            IsRequesting = true;
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = new CancellationTokenSource();
            _ = GetLLMResponseAsync(MessageList.ToArray());
        }

        private void AddMessage(Message message)
        {
            MessageList.Add(message);
            OnRepaintRequested?.Invoke();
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
                Message streamingPlaceholder = null;
                if (enableStream)
                {
                    streamingPlaceholder = new Message { role = "assistant", content = "", reasoning_content = "" };
                    AddMessage(streamingPlaceholder);
                }

                LLMResponse response = await LLMNetworkClient.SendChatRequestAsync(
                  apiUrl, apiKey, messageList.ToArray(), modelName,
                  enableThinking, enableStream, reasoningEffort.ToString().ToLower(),
                  _cancellationTokenSource.Token, toolList.ToArray(), stopSequences,
                  (contentChunk, reasoningChunk) =>
                  {
                      if (streamingPlaceholder != null)
                      {
                          streamingPlaceholder.content += contentChunk;
                          streamingPlaceholder.reasoning_content += reasoningChunk;
                          OnRepaintRequested?.Invoke();
                      }
                  }
                );

                if (response != null)
                {
                    if (response.usage != null)
                    {
                        lastCompletionTokens = response.usage.completion_tokens;
                        lastPromptTokens = response.usage.prompt_tokens;
                        lastCacheHitTokens = response.usage.prompt_cache_hit_tokens;
                        lastCacheMissTokens = response.usage.prompt_cache_miss_tokens;
                        lastTotalTokens = response.usage.total_tokens;
                    }

                    if (response.choices != null && response.choices.Length > 0)
                    {
                        Choice choice = response.choices[0];
                        if (!enableStream)
                        {
                            AddMessage(choice.message);
                        }
                        else if (streamingPlaceholder != null)
                        {
                            streamingPlaceholder.tool_calls = choice.message.tool_calls;
                        }

                        if (choice.message.tool_calls != null && choice.message.tool_calls.Length == 0)
                        {
                            choice.message.tool_calls = null;
                        }

                        if (choice.message.tool_calls != null && choice.message.tool_calls.Length > 0)
                        {
                            foreach (var toolCall in choice.message.tool_calls)
                            {
                                if (_cancellationTokenSource == null || _cancellationTokenSource.IsCancellationRequested)
                                {
                                    throw new OperationCanceledException(_cancellationTokenSource?.Token ?? default);
                                }
                                string toolResult = await ExecuteToolCallAsync(toolCall);
                                Message toolResponseMessage = new Message
                                {
                                    role = "tool",
                                    content = toolResult,
                                    tool_call_id = toolCall.id,
                                    name = toolCall.function.name
                                };
                                AddMessage(toolResponseMessage);
                                await Task.Delay(10);
                            }
                        }

                        if (choice.finish_reason == "stop")
                        {
                            IsRequesting = false;
                            OnLLMResponse?.Invoke(choice.message.content ?? "");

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
                                IsRequesting = false;
                                OnLLMError?.Invoke("工具调用次数超过限制，强制结束对话。");
                                return;
                            }
                            await GetLLMResponseAsync(MessageList.ToArray(), toolCallCount + 1);
                        }
                        else
                        {
                            IsRequesting = false;
                            OnLLMError?.Invoke($"停止原因为: {choice.finish_reason}");
                        }
                    }
                }
            }
            catch (Exception e)
            {
                IsRequesting = false;
                if (_cancellationTokenSource != null && _cancellationTokenSource.IsCancellationRequested)
                {
                    Debug.Log(" AI 对话已手动停止。");
                    OnRepaintRequested?.Invoke();
                }
                else
                {
                    Debug.LogError("AI 助手异常: " + e.Message);
                    OnLLMError?.Invoke(e.Message);
                }
            }
            finally
            {
                IsRequesting = false;
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;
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
