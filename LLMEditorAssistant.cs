using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System;
using System.Threading.Tasks;
using System.Threading;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace UnityEditorAIAssistant
{
    public class LLMEditorAssistant
    {
        public LLMConfig Config { get; private set; } = new LLMConfig();
        private bool _pendingAssetRefresh = false;
        public bool IsRequesting { get; private set; } = false;

        // Token 统计
        public int lastCompletionTokens = 0;
        public int lastPromptTokens = 0;
        public int lastCacheHitTokens = 0;
        public int lastCacheMissTokens = 0;
        public int lastTotalTokens = 0;

        public List<Message> MessageList { get; set; } = new List<Message>();
        private List<Message> _systemMessageList = new List<Message>();

        public event Action OnDataChanged;
        public event Action<string> OnErrorOccurred;
        public event Action<string> OnResponseCompleted;

        private Dictionary<string, Func<string, Task<string>>> _toolFunctionMap = new Dictionary<string, Func<string, Task<string>>>();
        private List<Tool> toolList = new List<Tool>();
        private CancellationTokenSource _cancellationTokenSource;

        // 使用 StringBuilder 优化流式字符串拼接，减少 GC 压力
        private StringBuilder _streamingContentBuilder = new StringBuilder();
        private StringBuilder _streamingReasoningBuilder = new StringBuilder();

        private string _contextFilePath => Path.Combine(Application.dataPath, "../Library/LLM_Context.json");

        public LLMEditorAssistant()
        {
            LoadSettings();
            IsRequesting = false;
            _pendingAssetRefresh = false;
            Tools.AssetTool.AssetModificationTracker.OnAssetModified += OnAssetModified;
            _systemMessageList.Clear();
            _systemMessageList.Add(new Message
            {
                role = "system",
                content = "你是 Unity 引擎的专业 AI 助手。你的核心任务是协助开发者操作编辑器。" +
                "只要用户的需求涉及到操控Unity引擎，你必须调用对应的工具(Tools)来完成，绝对不要仅用文字描述步骤！" +
                "【格式严格要求】：由于编辑器UI渲染器的限制，绝对不要在 Markdown 表格（Table）内部使用多行代码块（```）。" +
                "如果需要展示代码，请务必将其单独放在表格外部展示。Markdown最多只能使用到三级标题（###）。" +
                "当你写入文件后，需要停止对话让Unity编辑器刷新资产。"
            });
            var toolRegister = new Tools.ToolRegister();
            toolRegister.RegisterEditorTools(this);
        }
        public void Dispose()
        {
            Tools.AssetTool.AssetModificationTracker.OnAssetModified -= OnAssetModified;
            _cancellationTokenSource?.Dispose();
            SaveSettings();
        }
        private void LoadSettings()
        {
            Config = new LLMConfig
            {
                ApiUrl = EditorPrefs.GetString("LLM_API_URL", Config.ApiUrl),
                ApiKey = EditorPrefs.GetString("LLM_API_KEY", Config.ApiKey),
                ModelName = EditorPrefs.GetString("LLM_MODEL_NAME", Config.ModelName),
                EnableThinking = EditorPrefs.GetBool("LLM_ENABLE_THINKING", Config.EnableThinking),
                EnableStream = EditorPrefs.GetBool("LLM_ENABLE_STREAM", Config.EnableStream),
                ReasoningEffort = (ReasoningEffort)EditorPrefs.GetInt("LLM_REASONING_EFFORT", (int)Config.ReasoningEffort),
                MaxToolCallTimes = EditorPrefs.GetInt("LLM_MAX_TOOL_CALL_TIMES", Config.MaxToolCallTimes),
                ContextLength = EditorPrefs.GetInt("LLM_CONTEXT_LENGTH", Config.ContextLength)
            };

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

            OnDataChanged?.Invoke();
        }

        public void SaveSettings()
        {
            EditorPrefs.SetString("LLM_API_URL", Config.ApiUrl);
            EditorPrefs.SetString("LLM_API_KEY", Config.ApiKey);
            EditorPrefs.SetString("LLM_MODEL_NAME", Config.ModelName);
            EditorPrefs.SetBool("LLM_ENABLE_THINKING", Config.EnableThinking);
            EditorPrefs.SetBool("LLM_ENABLE_STREAM", Config.EnableStream);
            EditorPrefs.SetInt("LLM_REASONING_EFFORT", (int)Config.ReasoningEffort);
            EditorPrefs.SetInt("LLM_MAX_TOOL_CALL_TIMES", Config.MaxToolCallTimes);
            EditorPrefs.SetInt("LLM_CONTEXT_LENGTH", Config.ContextLength);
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
            lastCompletionTokens = 0; lastPromptTokens = 0; lastCacheHitTokens = 0; lastCacheMissTokens = 0; lastTotalTokens = 0;

            EditorPrefs.DeleteKey("LLM_TOKENS_COMPLETION");
            EditorPrefs.DeleteKey("LLM_TOKENS_PROMPT");
            EditorPrefs.DeleteKey("LLM_TOKENS_CACHE_HIT");
            EditorPrefs.DeleteKey("LLM_TOKENS_CACHE_MISS");
            EditorPrefs.DeleteKey("LLM_TOKENS_TOTAL");

            try { File.WriteAllText(_contextFilePath, "[]"); }
            catch (Exception e) { Debug.LogWarning($"清空上下文文件失败: {e.Message}"); }

            OnDataChanged?.Invoke();
        }

        public void CancelRequest()
        {
            if (IsRequesting && _cancellationTokenSource != null)
            {
                _cancellationTokenSource.Cancel();
                IsRequesting = false;
                OnErrorOccurred?.Invoke("AI 请求已被用户手动停止。");
                OnDataChanged?.Invoke();
            }
        }

        public void SendMessageToLLM(string role, string content)
        {
            Message message = new Message { role = role, content = content };
            MessageList.Add(message);
            OnDataChanged?.Invoke();

            IsRequesting = true;
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = new CancellationTokenSource();
            _ = GetLLMResponseAsync(MessageList.ToArray());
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

                _streamingContentBuilder.Clear();
                _streamingReasoningBuilder.Clear();

                if (Config.EnableStream)
                {
                    streamingPlaceholder = new Message { role = "assistant", content = "", reasoning_content = "" };
                    MessageList.Add(streamingPlaceholder);
                    OnDataChanged?.Invoke();
                }

                LLMResponse response = await LLMNetworkClient.SendChatRequestAsync(
                  Config.ApiUrl, Config.ApiKey, messageList.ToArray(), Config.ModelName,
                  Config.EnableThinking, Config.EnableStream, Config.ReasoningEffort.ToString().ToLower(),
                  _cancellationTokenSource.Token, toolList.ToArray(), Config.stopSequences,
                  (contentChunk, reasoningChunk) =>
                  {
                      if (streamingPlaceholder != null)
                      {
                          if (!string.IsNullOrEmpty(contentChunk))
                              _streamingContentBuilder.Append(contentChunk);
                          if (!string.IsNullOrEmpty(reasoningChunk))
                              _streamingReasoningBuilder.Append(reasoningChunk);
                          streamingPlaceholder.content = _streamingContentBuilder.ToString();
                          streamingPlaceholder.reasoning_content = _streamingReasoningBuilder.ToString();

                          OnDataChanged?.Invoke();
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
                        if (!Config.EnableStream)
                        {
                            MessageList.Add(choice.message);
                            OnDataChanged?.Invoke();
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
                                    throw new OperationCanceledException(_cancellationTokenSource?.Token ?? default);

                                string toolResult = await ExecuteToolCallAsync(toolCall);
                                Message toolResponseMessage = new Message
                                {
                                    role = "tool",
                                    content = toolResult,
                                    tool_call_id = toolCall.id,
                                    name = toolCall.function.name
                                };
                                MessageList.Add(toolResponseMessage);
                                OnDataChanged?.Invoke();
                                await Task.Delay(10);
                            }
                        }

                        if (choice.finish_reason == "stop")
                        {
                            OnResponseCompleted?.Invoke(choice.message.content ?? "");
                            OnDataChanged?.Invoke();
                            SaveSettings();
                        }
                        else if (choice.finish_reason == "tool_calls")
                        {
                            if (toolCallCount >= Config.MaxToolCallTimes)
                            {
                                IsRequesting = false;
                                OnErrorOccurred?.Invoke("工具调用次数超过限制，强制结束对话。");
                                OnDataChanged?.Invoke();
                                return;
                            }
                            await GetLLMResponseAsync(MessageList.ToArray(), toolCallCount + 1);
                        }
                        else
                        {
                            IsRequesting = false;
                            OnErrorOccurred?.Invoke($"停止原因为: {choice.finish_reason}");
                            OnDataChanged?.Invoke();
                        }
                    }
                }
            }
            catch (Exception e)
            {
                IsRequesting = false;
                if (_cancellationTokenSource != null && _cancellationTokenSource.IsCancellationRequested)
                    Debug.Log(" AI 对话已手动停止。");
                else
                {
                    Debug.LogError("AI 助手异常: " + e.Message);
                    OnErrorOccurred?.Invoke(e.Message);
                }
                OnDataChanged?.Invoke();
            }
            finally
            {
                if (toolCallCount == 0)
                {
                    IsRequesting = false;
                    _cancellationTokenSource?.Dispose();
                    _cancellationTokenSource = null;
                    if (_pendingAssetRefresh)
                    {
                        SessionState.SetBool("ASSET_REFRESH", true);
                        _pendingAssetRefresh = false;
                        AssetDatabase.Refresh();
                        // EditorApplication.delayCall += () =>
                        // {
                        //     if (SessionState.GetBool("ASSET_REFRESH", false))
                        //     {
                        //         SessionState.EraseBool("ASSET_REFRESH");
                        //         SendMessageToLLM("system", "资产刷新已完成（免编译），运行环境已更新，除非你有工作未完成，否则必须停止询问用户是否继续。");
                        //     }
                        // };
                    }
                }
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

        private void OnAssetModified()
        {
            _pendingAssetRefresh = true;
        }
    }
}
