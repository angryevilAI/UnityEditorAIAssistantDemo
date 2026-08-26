using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System;
using System.Threading.Tasks;
using System.Threading;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;
using UnityEditorAIAssistant.Tools;
using Cysharp.Threading.Tasks;


namespace UnityEditorAIAssistant
{
    /// <summary>
    /// 编辑器 AI 助手的核心模型类，负责与 LLM 通信、管理对话上下文、注册工具函数以及处理响应。
    /// </summary>
    public class EditorAssistantCore : IToolEnvironment , IToolConfig
    {
        /// <summary>
        /// LLM 配置对象（API URL、模型名称等）。
        /// </summary>
        public LLMConfig Config { get; private set; } = new LLMConfig();

        bool IToolConfig.EnableImageInput => Config.EnableImageInput;
        bool IToolConfig.EnableWebSearch  => Config.EnableWebSearch;
        IToolConfig IToolEnvironment.Config => this;
        bool IToolEnvironment.ConfirmAllRemaining { get => _confirmAllRemaining; set => _confirmAllRemaining = value; }
        void IToolEnvironment.NotifyAssetModified() => _pendingAssetRefresh = true;

        // 本轮请求内的“本回合全部自动确认”标记：请求开始清零、顶部请求结束后复位
        private bool _confirmAllRemaining = false;

        // 标记在请求处理过程中是否有资产被修改，需要在请求完成后刷新资产数据库
        private bool _pendingAssetRefresh = false;

        /// <summary>
        /// 是否正在等待 LLM 响应（包括工具调用阶段）。
        /// </summary>
        public bool IsRequesting { get; private set; } = false;

        // Token 统计信息，来自最后一次成功响应的 usage 数据
        public int lastCompletionTokens = 0;
        public int lastPromptTokens = 0;
        public int lastCacheHitTokens = 0;
        public int lastCacheMissTokens = 0;
        public int lastTotalTokens = 0;

        /// <summary>
        /// 对话消息列表（不包含系统消息）。
        /// </summary>
        public List<Message> MessageList { get; set; } = new List<Message>();

        // 系统消息列表（在发送请求时始终前置）
        private List<Message> _systemMessageList = new List<Message>();

        // 当对话数据发生变化时触发（用于刷新 UI）
        public event Action OnDataChanged;
        // 发生错误时触发，传递错误信息
        public event Action<string> OnErrorOccurred;
        // 请求被用户手动取消时触发
        public event Action OnCancelled;
        // 一次完整的 LLM 请求（所有工具调用完成）结束时触发，传递最终回复内容
        public event Action<string> OnResponseCompleted;

        // 工具名称到工具执行委托的映射
        private Dictionary<string, Func<string, Task<string>>> _toolFunctionMap = new Dictionary<string, Func<string, Task<string>>>();
        // 已注册的工具列表（发送给 LLM 的函数定义）
        private List<Tool> toolList = new List<Tool>();
        // 取消令牌源，用于中止当前请求
        private CancellationTokenSource _cancellationTokenSource;

        // 用于流式接收时拼接内容块，减少字符串分配
        private StringBuilder _streamingContentBuilder = new StringBuilder();
        private StringBuilder _streamingReasoningBuilder = new StringBuilder();
        private MCPServer _mcpServer;

        // 对话历史持久化文件路径
        private string _contextFilePath => Path.Combine(Application.dataPath, "../Library/LLM_Context.json");

        // 标记程序集重载是否已被锁定，防止在请求过程中 Unity 重载程序集导致中断
        private bool _ReloadAssembliesIsLocked = false;
        private bool _disposed = false;

        /// <summary>
        /// 构造函数：加载保存的配置，初始化系统消息并注册内置工具。
        /// </summary>
        public EditorAssistantCore()
        {
            LoadSettings();
            IsRequesting = false;
            _pendingAssetRefresh = false;

            // 初始化时重置"确认本轮所有操作"标记
            _confirmAllRemaining = false;

            _systemMessageList.Clear();
            _systemMessageList.Add(new Message
            {
                role = "system",
                content = LocalizationManager.Tr("system_prompt", "")
            });
            var toolRegister = new ToolRegister();
            toolRegister.RegisterEditorTools(this);
            _mcpServer = new MCPServer(toolList, _toolFunctionMap, this);
        }


        /// <summary>
        /// 释放资源：取消资产修改订阅，释放取消令牌，保存配置与对话历史。
        /// </summary>
        public void Dispose()
        {
            _disposed = true;
            if (_cancellationTokenSource != null)
            {
                _cancellationTokenSource.Cancel();
                _cancellationTokenSource.Dispose();
                _cancellationTokenSource = null;
            }
            IsRequesting = false;
            SaveSettings();
            if (_ReloadAssembliesIsLocked)
            {
                EditorApplication.UnlockReloadAssemblies();
                _ReloadAssembliesIsLocked = false;
            }
            _mcpServer?.Dispose();
            _mcpServer = null;
        }

        /// <summary>
        /// 从 EditorPrefs 和文件加载配置及对话历史。
        /// </summary>
        private void LoadSettings()
        {
            string savedModelName = EditorPrefs.GetString("LLM_MODEL_NAME", Config.ModelName);

            Config = new LLMConfig
            {
                ApiFormat = (APIFormat)EditorPrefs.GetInt("LLM_API_FORMAT", (int)Config.ApiFormat),
                ApiUrl = EditorPrefs.GetString("LLM_API_URL", Config.ApiUrl),
                ApiKey = EditorPrefs.GetString("LLM_API_KEY", Config.ApiKey),
                ModelName = savedModelName,
                EnableThinking = EditorPrefs.GetBool("LLM_ENABLE_THINKING", Config.EnableThinking),
                EnableStream = EditorPrefs.GetBool("LLM_ENABLE_STREAM", Config.EnableStream),
                EnableImageInput = EditorPrefs.GetBool("LLM_ENABLE_IMAGE_INPUT",Config.EnableImageInput),
                EnableWebSearch = EditorPrefs.GetBool("LLM_WEBSEARCH_ENABLE",  false),
                ReasoningEffort = (ReasoningEffort)EditorPrefs.GetInt("LLM_REASONING_EFFORT", (int)Config.ReasoningEffort),
                MaxToolCallTimes = EditorPrefs.GetInt("LLM_MAX_TOOL_CALL_TIMES", Config.MaxToolCallTimes),
                ContextLength = EditorPrefs.GetInt("LLM_CONTEXT_LENGTH", Config.ContextLength)
            };

            lastCompletionTokens = EditorPrefs.GetInt("LLM_TOKENS_COMPLETION", 0);
            lastPromptTokens = EditorPrefs.GetInt("LLM_TOKENS_PROMPT", 0);
            lastCacheHitTokens = EditorPrefs.GetInt("LLM_TOKENS_CACHE_HIT", 0);
            lastCacheMissTokens = EditorPrefs.GetInt("LLM_TOKENS_CACHE_MISS", 0);
            lastTotalTokens = EditorPrefs.GetInt("LLM_TOKENS_TOTAL", 0);

            // 从 JSON 文件恢复对话历史，若失败则初始化为空列表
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

        /// <summary>
        /// 将当前配置、Token 统计和对话历史持久化到 EditorPrefs 和文件。
        /// </summary>
        public void SaveSettings()
        {
            EditorPrefs.SetInt("LLM_API_FORMAT", (int)Config.ApiFormat);
            EditorPrefs.SetString("LLM_API_URL", Config.ApiUrl);
            EditorPrefs.SetString("LLM_API_KEY", Config.ApiKey);
            EditorPrefs.SetString("LLM_MODEL_NAME", Config.ModelName);
            EditorPrefs.SetBool("LLM_ENABLE_THINKING", Config.EnableThinking);
            EditorPrefs.SetBool("LLM_ENABLE_STREAM", Config.EnableStream);
            EditorPrefs.SetBool("LLM_ENABLE_IMAGE_INPUT",Config.EnableImageInput);
            EditorPrefs.SetBool("LLM_WEBSEARCH_ENABLE",  Config.EnableWebSearch);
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

        /// <summary>
        /// 清空对话上下文（包括消息列表和 Token 统计），并持久化空列表。
        /// </summary>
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

        /// <summary>
        /// 取消当前正在进行的 LLM 请求，触发取消通知并刷新 UI。
        /// </summary>
        public void CancelRequest()
        {
            if (IsRequesting && _cancellationTokenSource != null)
            {
                _cancellationTokenSource.Cancel();
                OnCancelled?.Invoke();
                OnDataChanged?.Invoke();
            }
        }

        /// <summary>
        /// 获取所有已注册的工具名称列表。
        /// </summary>
        public IEnumerable<string> GetRegisteredToolNames()
        {
            return _toolFunctionMap.Keys;
        }

        /// <summary>
        /// 根据工具名称获取对应的执行函数。
        /// </summary>
        public Func<string, Task<string>> GetToolFunction(string toolName)
        {
            if (_toolFunctionMap.TryGetValue(toolName, out var func))
                return func;
            return null;
        }

        /// <summary>
        /// 向 LLM 发送一条消息，启动异步请求流程。
        /// </summary>
        /// <param name="role">消息角色（user/assistant/system）</param>
        /// <param name="content">消息文本内容</param>
        public void SendMessageToLLM(string role, object content)
        {
            if (_disposed || IsRequesting) return;

            // 每次发起请求前先从 EditorPrefs 刷新开关配置，保证设置面板改动即时生效
            RefreshToggleConfigFromPrefs();

            Message message = new Message { role = role, content = content };
            MessageList.Add(message);
            IsRequesting = true;
            OnDataChanged?.Invoke();
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = new CancellationTokenSource();
            // 启动异步请求，不等待
            if (Config.ApiFormat == APIFormat.ChatCompletions)
                _ = GetChatCompletionsFormatLLMResponseAsync(MessageList.ToArray());
            else if (Config.ApiFormat == APIFormat.Responses)
            {
                _ = GetResponsesFormatLLMResponsesAsync(MessageList.ToArray());
            }
        }

        /// <summary>
        /// 仅重读“开关类”配置（不重读历史/URL/Key），用于让设置面板改动的开关在下次请求前生效。
        /// </summary>
        private void RefreshToggleConfigFromPrefs()
        {
            if (Config == null) return;
            Config.EnableImageInput = EditorPrefs.GetBool("LLM_ENABLE_IMAGE_INPUT", Config.EnableImageInput);
            Config.EnableWebSearch  = EditorPrefs.GetBool("LLM_WEBSEARCH_ENABLE",  Config.EnableWebSearch);
        }

        /// <summary>
        /// 注册一个基于 Task 的异步工具函数。
        /// </summary>
        /// <param name="toolName">工具名称</param>
        /// <param name="description">工具功能描述</param>
        /// <param name="parameters">工具参数 JSON Schema</param>
        /// <param name="function">工具执行委托</param>
        /// <returns>注册成功返回 true，重复名称返回 false</returns>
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

        /// <summary>
        /// 注册一个同步工具函数（可选择在线程池中运行以避免阻塞主线程）。
        /// </summary>
        /// <param name="toolName">工具名称</param>
        /// <param name="description">工具功能描述</param>
        /// <param name="parameters">工具参数 JSON Schema</param>
        /// <param name="function">同步执行委托</param>
        /// <param name="useThreadPool">是否在线程池中异步执行</param>
        /// <returns>注册成功返回 true，重复名称返回 false</returns>
        public bool RegisterTool(string toolName, string description, object parameters, Func<string, string> function, bool useThreadPool = false)
        {
            if (useThreadPool) return RegisterTool(toolName, description, parameters, (input) => Task.Run(() => function(input)));
            else return RegisterTool(toolName, description, parameters, (input) => Task.FromResult(function(input)));
        }

        public void ApplyMCPServerSettings(bool isEnabled, int port, bool autoApprove)
        {
            try
            {
                if (isEnabled)
                {
                    //_mcpServer.Start(port,autoApprove);
                    // 无条件先释放：Dispose 已幂等，能清理启动中途失败的孤儿监听器
                    _mcpServer?.Dispose();
                    _mcpServer?.Start(port, autoApprove);
                }
                else
                {
                    //_mcpServer.Stop();
                    _mcpServer?.Dispose();
                }
            }
            catch(MCPServerException)
            {
                
            }
            catch(Exception e)
            {
                Debug.LogError($"MCP服务器初始化失败:{e.Message}\n{e.StackTrace}");
                _mcpServer?.Dispose();
            }
        }

        /// <summary>
        /// 核心异步方法：发送消息数组到 LLM，处理流式输出与工具调用循环。
        /// </summary>
        /// <param name="messages">当前对话消息数组（不含系统消息）</param>
        /// <param name="toolCallCount">当前工具调用深度，用于限制递归</param>
        private async Task GetChatCompletionsFormatLLMResponseAsync(Message[] messages, int toolCallCount = 0)
        {
            if (toolCallCount == 0)
            {
                if (!_ReloadAssembliesIsLocked)
                {
                    EditorApplication.LockReloadAssemblies();
                    _ReloadAssembliesIsLocked = true;
                }
            }
            bool assistantCommitted = false;
            Message streamingPlaceholder = null;
            try
            {
                // 构建请求消息：系统消息 + 对话消息
                List<Message> messageList = new List<Message>();
                messageList.AddRange(_systemMessageList);
                // 修复不完整的工具调用历史，并创建副本：完整回传 reasoning_content（DeepSeek 工具调用要求）
                List<Message> requestMessages = new List<Message>();
                foreach (var msg in SanitizeToolCallHistory(messages))
                {
                    if (msg.role == "assistant" && string.IsNullOrEmpty((string)msg.content) &&
                        (msg.tool_calls == null || msg.tool_calls.Length == 0))
                        continue;
                    requestMessages.Add(new Message
                    {
                        role = msg.role,
                        content = msg.content,
                        reasoning_content = msg.reasoning_content,
                        tool_call_id = msg.tool_call_id,
                        name = msg.name,
                        tool_calls = msg.tool_calls
                    });
                }
                messageList.AddRange(requestMessages);

                _streamingContentBuilder.Clear();
                _streamingReasoningBuilder.Clear();

                // 启用流式输出时，先在消息列表中加入占位对象，随后逐块更新
                if (Config.EnableStream)
                {
                    streamingPlaceholder = new Message { role = "assistant", content = "", reasoning_content = "" };
                    MessageList.Add(streamingPlaceholder);
                    OnDataChanged?.Invoke();
                }

                // 发送网络请求，并传入流式回调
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

                if (response == null)
                    throw new Exception("LLM 返回了空响应");

                if (response.choices == null || response.choices.Length == 0 || response.choices[0] == null || response.choices[0].message == null)
                    throw new Exception("LLM 响应中没有有效的 choices/message");

                if (response != null)
                {
                    // 更新 Token 统计信息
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

                        // 若 tool_calls 为空数组则视为 null
                        if (choice.message.tool_calls != null && choice.message.tool_calls.Length == 0)
                        {
                            choice.message.tool_calls = null;
                        }

                        // 先执行工具并收集结果，全部成功后再一次性写入消息列表，避免留下不完整的 assistant/tool 历史
                        List<Message> toolResponses = null;
                        if (choice.message.tool_calls != null && choice.message.tool_calls.Length > 0)
                        {
                            toolResponses = new List<Message>();
                            foreach (var toolCall in choice.message.tool_calls)
                            {
                                // 检查是否已取消
                                if (_cancellationTokenSource == null || _cancellationTokenSource.IsCancellationRequested)
                                    throw new OperationCanceledException(_cancellationTokenSource?.Token ?? default);

                                string toolResult = await ExecuteToolCallAsync(toolCall);
                                toolResponses.Add(new Message
                                {
                                    role = "tool",
                                    content = toolResult,
                                    tool_call_id = toolCall.id,
                                    name = toolCall.function.name
                                });
                                OnDataChanged?.Invoke();
                                // 短暂等待以保证 UI 刷新并可能响应取消
                                await Task.Delay(10);
                            }
                        }

                        // 工具结果收集完成后，一次性提交 assistant 与 tool 消息
                        if (!Config.EnableStream)
                        {
                            MessageList.Add(choice.message);
                        }
                        else if (streamingPlaceholder != null)
                        {
                            // 流式模式下更新占位消息的工具调用字段
                            streamingPlaceholder.tool_calls = choice.message.tool_calls;
                        }
                        if (toolResponses != null && toolResponses.Count > 0)
                        {
                            MessageList.AddRange(toolResponses);
                        }
                        assistantCommitted = true;
                        OnDataChanged?.Invoke();

                        // 根据完成原因决定下一步动作
                        if (choice.finish_reason == "stop")
                        {
                            // 正常结束
                            // 流式模式下，如果占位消息内容仍为空且无 tool_calls，则从 MessageList 中移除，防止被持久化
                            if (Config.EnableStream && streamingPlaceholder != null &&
                                string.IsNullOrEmpty((string)streamingPlaceholder.content) &&
                                (streamingPlaceholder.tool_calls == null || streamingPlaceholder.tool_calls.Length == 0))
                            {
                                MessageList.Remove(streamingPlaceholder);
                            }
                            OnResponseCompleted?.Invoke((string)(choice.message.content ?? ""));
                            OnDataChanged?.Invoke();
                            SaveSettings();
                        }
                        else if (choice.finish_reason == "tool_calls")
                        {
                            // 还有工具调用，若未超过最大调用次数则递归
                            if (toolCallCount + 1 >= Math.Max(1, Config.MaxToolCallTimes))
                            {
                                IsRequesting = false;
                                OnErrorOccurred?.Invoke("工具调用次数超过限制，强制结束对话。");
                                OnDataChanged?.Invoke();
                                return;
                            }
                            await GetChatCompletionsFormatLLMResponseAsync(MessageList.ToArray(), toolCallCount + 1);
                        }
                        else
                        {
                            // 其他停止原因（如长度截断等）
                            IsRequesting = false;
                            OnErrorOccurred?.Invoke($"停止原因为: {choice.finish_reason}");
                            OnDataChanged?.Invoke();
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (Config.EnableStream && streamingPlaceholder != null && !assistantCommitted)
                {
                    bool hasText = !string.IsNullOrEmpty((string)streamingPlaceholder.content) ||
                                   !string.IsNullOrEmpty(streamingPlaceholder.reasoning_content);

                    if (hasText)
                    {
                        streamingPlaceholder.tool_calls = null;
                    }
                    else
                    {
                        MessageList.Remove(streamingPlaceholder);
                    }
                }

                IsRequesting = false;
                if (_cancellationTokenSource != null && _cancellationTokenSource.IsCancellationRequested)
                {
                    Debug.Log(" AI 对话已手动停止。");
                }
                else
                {
                    Debug.LogError("AI 助手异常: " + e.Message);
                    OnErrorOccurred?.Invoke(e.Message);
                }
                OnDataChanged?.Invoke();
            }
            finally
            {
                // 仅在顶层请求结束时处理资源清理与资产刷新
                if (toolCallCount == 0 && !_disposed)
                {
                    _confirmAllRemaining = false;

                    var requestSource = _cancellationTokenSource;
                    _cancellationTokenSource = null;
                    requestSource?.Dispose();
                    IsRequesting = false;
                    OnDataChanged?.Invoke();

                    if (_ReloadAssembliesIsLocked)
                    {
                        EditorApplication.UnlockReloadAssemblies();
                        _ReloadAssembliesIsLocked = false;
                    }
                    // 如果请求过程中有资产被修改，刷新资产数据库并通知 UI 重新编译后继续
                    if (_pendingAssetRefresh)
                    {
                        SessionState.SetBool("ASSET_REFRESH", true);
                        _pendingAssetRefresh = false;
                        AssetDatabase.Refresh();
                    }
                }
            }
        }

        /// <summary>
        /// Responses API 格式的核心异步方法：组装请求、发送、处理流式输出与工具调用循环。
        /// </summary>
        /// <param name="messages">当前对话消息数组（不含系统消息）</param>
        /// <param name="toolCallCount">当前工具调用深度，用于限制递归</param>
        private async Task GetResponsesFormatLLMResponsesAsync(Message[] messages, int toolCallCount = 0)
        {
            if (toolCallCount == 0)
            {
                if (!_ReloadAssembliesIsLocked)
                {
                    EditorApplication.LockReloadAssemblies();
                    _ReloadAssembliesIsLocked = true;
                }
            }
            bool assistantCommitted = false;
            Message streamingPlaceholder = null;
            try
            {
                // 1. 将通用消息数组转换为 Responses API 的 input 条目
                List<ResponsesAPIFormatInputItem> items = new List<ResponsesAPIFormatInputItem>();
                foreach (var msg in SanitizeToolCallHistory(messages))
                {
                    if (msg == null) continue;
                    switch (msg.role)
                    {
                        case "user":
                            items.Add(new ResponsesAPIFormatInputItem
                            {
                                type = "message",
                                role = "user",
                                content = (string)msg.content
                            });
                            break;
                        case "assistant":
                            if (!string.IsNullOrEmpty((string)msg.content))
                            {
                                items.Add(new ResponsesAPIFormatInputItem
                                {
                                    type = "message",
                                    role = "assistant",
                                    content = (string)msg.content
                                });
                            }
                            if (msg.tool_calls != null && msg.tool_calls.Length > 0)
                            {
                                foreach (var call in msg.tool_calls)
                                {
                                    items.Add(new ResponsesAPIFormatInputItem
                                    {
                                        type = "function_call",
                                        call_id = call.id,
                                        name = call.function?.name,
                                        arguments = call.function?.arguments
                                    });
                                }
                            }
                            break;
                        case "tool":
                            items.Add(new ResponsesAPIFormatInputItem
                            {
                                type = "function_call_output",
                                call_id = msg.tool_call_id,
                                output = (string)msg.content
                            });
                            break;
                    }
                }

                // 2. 组装工具定义（空列表时传 null，避免发送空数组）
                List<ResponsesAPIFormatTool> tools = new List<ResponsesAPIFormatTool>();
                foreach (var tool in toolList)
                {
                    if (tool?.function == null) continue;
                    tools.Add(new ResponsesAPIFormatTool
                    {
                        type = tool.type,
                        name = tool.function.name,
                        description = tool.function.description,
                        parameters = tool.function.parameters
                    });
                }

                // 3. 组装请求体
                ResponsesAPIFormatRequest request = new ResponsesAPIFormatRequest
                {
                    model = Config.ModelName,
                    input = items.ToArray(),
                    instructions = (string)(_systemMessageList.Count > 0 ? _systemMessageList[0].content : null),
                    reasoning = new ResponsesAPIFormatReasoning { effort = Config.EnableThinking ? Config.ReasoningEffort.ToString().ToLower() : "none" },
                    stream = Config.EnableStream,
                    tools = tools.Count > 0 ? tools.ToArray() : null
                };

                // 4. 流式输出时添加占位消息，供逐块更新
                _streamingContentBuilder.Clear();
                _streamingReasoningBuilder.Clear();
                if (Config.EnableStream)
                {
                    streamingPlaceholder = new Message { role = "assistant", content = "", reasoning_content = "" };
                    MessageList.Add(streamingPlaceholder);
                    OnDataChanged?.Invoke();
                }

                // 5. 发送请求（原生 Responses API）
                ResponsesAPIFormatResponse response = await LLMNetworkClient.SendResponsesRequestAsync(
                    Config.ApiUrl, Config.ApiKey, request, _cancellationTokenSource.Token,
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
                    });

                if (response == null)
                    throw new Exception("Responses API 返回了空响应");

                if (response.output == null && string.IsNullOrEmpty(response.status))
                    throw new Exception("Responses API 响应中没有有效输出");

                if (response != null)
                {
                    // 6. 更新 Token 统计（Responses 原生 usage）
                    if (response.usage != null)
                    {
                        int cached = response.usage.input_tokens_details?.cached_tokens ?? 0;
                        lastCompletionTokens = response.usage.output_tokens;
                        lastPromptTokens = response.usage.input_tokens;
                        lastCacheHitTokens = cached;
                        lastCacheMissTokens = Math.Max(0, response.usage.input_tokens - cached);
                        lastTotalTokens = response.usage.total_tokens;
                        // 兜底：网关未返回 total_tokens 时用 prompt + completion 补齐
                        if (lastTotalTokens <= 0)
                            lastTotalTokens = lastPromptTokens + lastCompletionTokens;
                    }

                    // 7. 从原生 output 提取文本与工具调用
                    StringBuilder contentSb = new StringBuilder();
                    StringBuilder reasoningSb = new StringBuilder();
                    List<Tool_Call> toolCalls = new List<Tool_Call>();
                    if (response.output != null)
                    {
                        foreach (var item in response.output)
                        {
                            if (item == null) continue;
                            switch (item.type)
                            {
                                case "function_call":
                                    toolCalls.Add(new Tool_Call
                                    {
                                        id = !string.IsNullOrEmpty(item.call_id) ? item.call_id : item.id,
                                        type = "function",
                                        function = new ResponsesFunction { name = item.name, arguments = item.arguments ?? "" }
                                    });
                                    break;
                                case "message":
                                    AppendResponsesText(contentSb, item.content);
                                    break;
                                case "reasoning":
                                    AppendResponsesText(reasoningSb, item.summary);
                                    if (reasoningSb.Length == 0)
                                        AppendResponsesText(reasoningSb, item.content);
                                    break;
                            }
                        }
                    }

                    // 8. 构造本轮 assistant 消息（暂不写入消息列表）
                    Message assistantMsg = null;
                    if (!Config.EnableStream)
                    {
                        // 非流式：构造完整 assistant 消息
                        string content = contentSb.ToString();
                        string reasoning = reasoningSb.ToString();
                        if (content.Length > 0 || reasoning.Length > 0 || toolCalls.Count > 0)
                        {
                            assistantMsg = new Message
                            {
                                role = "assistant",
                                content = content.Length > 0 ? content : null,
                                reasoning_content = reasoning.Length > 0 ? reasoning : null,
                                tool_calls = toolCalls.Count > 0 ? toolCalls.ToArray() : null
                            };
                        }
                    }
                    else if (streamingPlaceholder != null)
                    {
                        // 流式：更新占位消息的工具调用字段
                        streamingPlaceholder.tool_calls = toolCalls.Count > 0 ? toolCalls.ToArray() : null;
                        if (string.IsNullOrEmpty((string)streamingPlaceholder.content) && contentSb.Length > 0)
                            streamingPlaceholder.content = contentSb.ToString();
                        if (string.IsNullOrEmpty(streamingPlaceholder.reasoning_content) && reasoningSb.Length > 0)
                            streamingPlaceholder.reasoning_content = reasoningSb.ToString();
                    }

                    // 9. 先执行工具并收集结果，全部成功后再一次性写入消息列表
                    List<Message> toolResponses = null;
                    if (toolCalls.Count > 0)
                    {
                        toolResponses = new List<Message>();
                        foreach (var toolCall in toolCalls)
                        {
                            if (_cancellationTokenSource == null || _cancellationTokenSource.IsCancellationRequested)
                                throw new OperationCanceledException(_cancellationTokenSource?.Token ?? default);

                            string toolResult = await ExecuteToolCallAsync(toolCall);
                            toolResponses.Add(new Message
                            {
                                role = "tool",
                                content = toolResult,
                                tool_call_id = toolCall.id,
                                name = toolCall.function?.name
                            });
                            OnDataChanged?.Invoke();
                            await Task.Delay(10);
                        }
                    }

                    // 10. 工具结果收集完成后，一次性提交 assistant 与 tool 消息
                    if (assistantMsg != null)
                    {
                        MessageList.Add(assistantMsg);
                    }
                    if (toolResponses != null && toolResponses.Count > 0)
                    {
                        MessageList.AddRange(toolResponses);
                    }
                    assistantCommitted = true;
                    OnDataChanged?.Invoke();

                    if (toolCalls.Count > 0)
                    {
                        // 11. 超过最大工具调用次数则强制结束
                        if (toolCallCount + 1 >= Math.Max(1, Config.MaxToolCallTimes))
                        {
                            IsRequesting = false;
                            OnErrorOccurred?.Invoke("工具调用次数超过限制，强制结束对话。");
                            OnDataChanged?.Invoke();
                            return;
                        }
                        await GetResponsesFormatLLMResponsesAsync(MessageList.ToArray(), toolCallCount + 1);
                    }
                    else
                    {
                        // 12. 正常结束
                        if (Config.EnableStream && streamingPlaceholder != null &&
                            string.IsNullOrEmpty((string)streamingPlaceholder.content) &&
                            (streamingPlaceholder.tool_calls == null || streamingPlaceholder.tool_calls.Length == 0))
                        {
                            MessageList.Remove(streamingPlaceholder);
                        }
                        string finalContent = (string)(Config.EnableStream && streamingPlaceholder != null
                            ? (streamingPlaceholder.content ?? "")
                            : contentSb.ToString());
                        OnResponseCompleted?.Invoke(finalContent);
                        OnDataChanged?.Invoke();
                        SaveSettings();
                    }
                }
            }
            catch (Exception e)
            {
                if (Config.EnableStream && streamingPlaceholder != null && !assistantCommitted)
                {
                    bool hasText = !string.IsNullOrEmpty((string)streamingPlaceholder.content) ||
                                   !string.IsNullOrEmpty(streamingPlaceholder.reasoning_content);

                    if (hasText)
                    {
                        streamingPlaceholder.tool_calls = null;
                    }
                    else
                    {
                        MessageList.Remove(streamingPlaceholder);
                    }
                }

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
                // 仅在顶层请求结束时处理资源清理与资产刷新
                if (toolCallCount == 0 && !_disposed)
                {
                    _confirmAllRemaining = false;

                    var requestSource = _cancellationTokenSource;
                    _cancellationTokenSource = null;
                    requestSource?.Dispose();
                    IsRequesting = false;
                    OnDataChanged?.Invoke();

                    if (_ReloadAssembliesIsLocked)
                    {
                        EditorApplication.UnlockReloadAssemblies();
                        _ReloadAssembliesIsLocked = false;
                    }
                    // 如果请求过程中有资产被修改，刷新资产数据库并通知 UI 重新编译后继续
                    if (_pendingAssetRefresh)
                    {
                        SessionState.SetBool("ASSET_REFRESH", true);
                        _pendingAssetRefresh = false;
                        AssetDatabase.Refresh();
                    }
                }
            }
        }

        /// <summary>
        /// 从 Responses API 的 content / summary 对象中提取纯文本。
        /// 兼容字符串形式与 [{"type":"output_text","text":"..."}] 数组形式。
        /// </summary>
        private static void AppendResponsesText(StringBuilder sb, object parts)
        {
            if (parts == null) return;
            if (parts is JArray arr)
            {
                foreach (var part in arr)
                {
                    if (part is JObject obj)
                    {
                        string text = obj["text"]?.ToString();
                        if (!string.IsNullOrEmpty(text)) sb.Append(text);
                    }
                }
            }
            else if (parts is string str)
            {
                sb.Append(str);
            }
        }

        /// <summary>
        /// 根据 LLM 返回的工具调用信息执行具体的工具函数。
        /// </summary>
        /// <param name="toolCall">工具调用对象（包含函数名和参数）</param>
        /// <returns>工具执行结果的字符串</returns>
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

        /// <summary>
        /// 过滤不完整的工具调用历史：assistant 消息带 tool_calls 时，必须随后有
        /// 覆盖每个 tool_call_id 的 tool 消息；否则连同孤立的 tool 消息一起丢弃。
        /// </summary>
        private List<Message> SanitizeToolCallHistory(IEnumerable<Message> source)
        {
            List<Message> result = new List<Message>();
            Message pendingAssistant = null;
            HashSet<string> pendingIds = null;
            List<Message> pendingToolMessages = null;
            bool hasInvalidCall = false;

            foreach (var msg in source)
            {
                if (msg == null) continue;

                if (msg.role == "tool")
                {
                    // 只保留能匹配到当前未完成 assistant tool_calls 的 tool 消息
                    if (pendingIds != null && !string.IsNullOrEmpty(msg.tool_call_id) && pendingIds.Remove(msg.tool_call_id))
                    {
                        pendingToolMessages.Add(msg);
                    }
                    continue;
                }

                // 遇到非 tool 消息时，先结算上一组工具调用
                if (pendingAssistant != null)
                {
                    if (!hasInvalidCall && pendingIds != null && pendingIds.Count == 0)
                    {
                        result.Add(pendingAssistant);
                        result.AddRange(pendingToolMessages);
                    }
                    pendingAssistant = null;
                    pendingIds = null;
                    pendingToolMessages = null;
                    hasInvalidCall = false;
                }

                if (msg.role == "assistant" && msg.tool_calls != null && msg.tool_calls.Length > 0)
                {
                    pendingAssistant = msg;
                    pendingIds = new HashSet<string>();
                    pendingToolMessages = new List<Message>();
                    hasInvalidCall = false;
                    foreach (var call in msg.tool_calls)
                    {
                        if (call == null) { hasInvalidCall = true; continue; }
                        if (string.IsNullOrEmpty(call.id)) hasInvalidCall = true;
                        else pendingIds.Add(call.id);
                    }
                }
                else
                {
                    result.Add(msg);
                }
            }

            // 处理到达末尾时仍未结算的工具调用组
            if (pendingAssistant != null)
            {
                if (!hasInvalidCall && pendingIds != null && pendingIds.Count == 0)
                {
                    result.Add(pendingAssistant);
                    result.AddRange(pendingToolMessages);
                }
            }
            return result;
        }
    }
}
