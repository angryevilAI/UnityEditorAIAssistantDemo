using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;
using UnityEngine;

namespace UnityEditorAIAssistant
{
    public class MessageItemViewModel
    {
        public int Index { get; set; }
        public string Role { get; set; }
        public string UserText { get; set; }

        // Assistant
        public string Content { get; set; }
        public string ReasoningContent { get; set; }
        public bool HasReasoning { get; set; }
        public bool IsReasoningNow { get; set; }
        public bool ReasoningExpanded { get; set; }
        public bool IsWaitingForContent { get; set; }

        // Tool
        public bool IsTool { get; set; }
        public string ToolKey { get; set; }
        public string ToolLabel { get; set; }
        public Color ToolColor { get; set; }
        public string ToolBody { get; set; }
        public bool ToolExpanded { get; set; }
    }

    public class EditorAssistantPresenter
    {
        private readonly IEditorAssistantView _view;
        private readonly EditorAssistantCore _model;
        private readonly Dictionary<string, bool> _toolResultFoldoutStates = new Dictionary<string, bool>();
        private readonly Dictionary<int, bool> _reasoningFoldoutStates = new Dictionary<int, bool>();
        private readonly HashSet<int> _autoCollapsedMessages = new HashSet<int>();
        public string LastError { get; private set; }
        public bool IsRequesting => _model.IsRequesting;
        public EditorAssistantPresenter(IEditorAssistantView view, EditorAssistantCore model)
        {
            _view = view;
            _model = model;

            _model.OnDataChanged += HandleModelDataChanged;
            _model.OnErrorOccurred += HandleModelError;
            _model.OnCancelled += HandleModelCancelled;
            _model.OnResponseCompleted += HandleModelResponseCompleted;
        }

        public void Dispose()
        {
            _model.OnDataChanged -= HandleModelDataChanged;
            _model.OnErrorOccurred -= HandleModelError;
            _model.OnCancelled -= HandleModelCancelled;
            _model.OnResponseCompleted -= HandleModelResponseCompleted;
            _model.Dispose();
        }

        public void SendUserMessage(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            LastError = null;
            _model.SendMessageToLLM("user",text);
        }

        public void CancelRequest() => _model.CancelRequest();
        public void ClearContext()
        {
            LastError = null;
            _toolResultFoldoutStates.Clear();
            _reasoningFoldoutStates.Clear();
            _autoCollapsedMessages.Clear();
            _model.ClearContext();
            RefreshView();
        }

        public void ClearError()
        {
            LastError = null;
            _view.SetErrorBanner(false, string.Empty);
        }

        public void SetReasoningFoldout(int index, bool expanded)
        {
            _reasoningFoldoutStates[index] = expanded;
        }
        public void SetToolFoldout(string key, bool expanded)
        {
            _toolResultFoldoutStates[key] = expanded;
        }
        public void RefreshView()
        {
            UpdateErrorBanner();
            UpdateRequestState();
            UpdateTokenStats();
            UpdateMessages();
        }
        public void UpdateMCPServerState(bool isEnable , int port,bool autoApprove)
        {
            _model.ApplyMCPServerSettings(isEnable,port,autoApprove);
        }
        private void UpdateErrorBanner()
        {
            bool hasError = !string.IsNullOrEmpty(LastError);
            _view.SetErrorBanner(hasError,LastError ?? string.Empty);
        }
        private void UpdateRequestState()
        {
            _view.SetRequsetState(_model.IsRequesting);
        }
        private void UpdateTokenStats()
        {
            int ctxTotal = _model.Config?.ContextLength ?? 1;
            int total = _model.lastTotalTokens;

            if (total > 0 && ctxTotal > 0)
            {
                float ratio = Mathf.Clamp01((float)total / ctxTotal);
                string contextText = $"{LocalizationManager.Tr("ctx_label")}: {total:N0} / {ctxTotal:N0} tokens ({ratio * 100:F1}%)";

                int cachedHit = _model.lastCacheHitTokens;
                int cachedMiss = _model.lastCacheMissTokens;
                int cacheTotal = cachedHit + cachedMiss;
                float hitRate = cacheTotal > 0 ? ((float)cachedHit / cacheTotal) * 100f : 0f;

                string tokenDetailText =
                    $"{LocalizationManager.Tr("ctx_output")}: {_model.lastCompletionTokens:N0} | " +
                    $"{LocalizationManager.Tr("ctx_cache_hit")}: {cachedHit:N0} | " +
                    $"{LocalizationManager.Tr("ctx_cache_miss")}: {cachedMiss:N0} | " +
                    $"{LocalizationManager.Tr("ctx_hit_rate")}: {hitRate:F1}%";

                Color fillColor = ratio < 0.7f
                    ? new Color(0.2f, 0.8f, 0.3f, 1f)
                    : ratio < 0.9f
                        ? new Color(0.9f, 0.7f, 0.1f, 1f)
                        : new Color(0.9f, 0.2f, 0.2f, 1f);

                _view.SetTokenStats(contextText, tokenDetailText, ratio, fillColor, true);
            }
            else if(_model.MessageList.Count > 0)
            {
                _view.SetTokenStats(LocalizationManager.Tr("ctx_error"), string.Empty, 0f, Color.clear, false);
            }
            else
            {
                _view.SetTokenStats(LocalizationManager.Tr("ctx_no_info"), string.Empty, 0f, Color.clear, false);
            }
        }

        private void UpdateMessages()
        {
            var rawMessages = _model.MessageList;
            var viewModels = new List<MessageItemViewModel>(rawMessages.Count);

            for (int i = 0; i < rawMessages.Count; i++)
            {
                var msg = rawMessages[i];
                bool isLast = i == rawMessages.Count - 1;

                var vm = new MessageItemViewModel
                {
                    Index = i,
                    Role = msg.role
                };

                if (msg.role == "user")
                {
                    vm.UserText = $"{LocalizationManager.Tr("label_you")}: {msg.content}";
                }
                else if (msg.role == "assistant")
                {
                    vm.Content = (string)msg.content;
                    vm.ReasoningContent = msg.reasoning_content;
                    vm.HasReasoning = !string.IsNullOrEmpty(msg.reasoning_content);
                    vm.IsReasoningNow = _model.IsRequesting
                        && string.IsNullOrEmpty((string)msg.content)
                        && isLast
                        && _model.Config != null
                        && _model.Config.EnableThinking;

                    if (vm.HasReasoning || vm.IsReasoningNow)
                    {
                        if (!_reasoningFoldoutStates.ContainsKey(i))
                            _reasoningFoldoutStates[i] = false;

                        if (isLast && _model.IsRequesting && vm.IsReasoningNow)
                        {
                            if (!_autoCollapsedMessages.Contains(i))
                                _reasoningFoldoutStates[i] = true;
                        }
                        else if (!_autoCollapsedMessages.Contains(i))
                        {
                            _reasoningFoldoutStates[i] = false;
                            _autoCollapsedMessages.Add(i);
                        }

                        vm.ReasoningExpanded = _reasoningFoldoutStates[i];
                    }

                    vm.IsWaitingForContent = isLast && _model.IsRequesting && !vm.IsReasoningNow;
                }
                else if (msg.role == "tool")
                {
                    vm.IsTool = true;
                    ParseToolMessage(msg, vm);
                }

                viewModels.Add(vm);
            }

            _view.UpdateMessages(viewModels, true);
        }
        private void ParseToolMessage(Message msg, MessageItemViewModel vm)
        {
            string displayContent = (string)(msg.content ?? "");
            bool isSuccess = false;
            bool isParsedJson = false;

            if (!string.IsNullOrEmpty((string)msg.content))
            {
                try
                {
                    var resultJson = JObject.Parse((string)msg.content);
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

            vm.ToolKey = toolKey;
            vm.ToolExpanded = _toolResultFoldoutStates[toolKey];
            vm.ToolBody = (string)(isParsedJson ? displayContent : msg.content);

            if (isParsedJson)
            {
                string prefix = isSuccess ? LocalizationManager.Tr("tool_success_prefix") : LocalizationManager.Tr("tool_fail_prefix");
                vm.ToolLabel = $"{prefix} {msg.name}";
                vm.ToolColor = isSuccess ? new Color(0.2f, 0.85f, 0.3f, 1f) : new Color(0.95f, 0.3f, 0.25f, 1f);
            }
            else
            {
                vm.ToolLabel = $"[Tool] {msg.name}";
                vm.ToolColor = new Color(0.95f, 0.8f, 0.2f, 1f);
            }
        }


        private void HandleModelDataChanged() => RefreshView();

        private void HandleModelError(string errorMsg)
        {
            LastError = errorMsg;
            RefreshView();
        }

        private void HandleModelCancelled()
        {
            LastError = "AI 请求已被用户手动停止。";
            RefreshView();
        }

        private void HandleModelResponseCompleted(string response)
        {
            LastError = null;
            RefreshView();
        }


        public LLMConfig GetConfig() => _model.Config;
        
        public void ApplyConfig(LLMConfig config)
        {
            if (config == null) return;
            var target = _model.Config;
            target.ApiFormat = config.ApiFormat;
            target.ApiUrl = config.ApiUrl;
            target.ApiKey = config.ApiKey;
            target.ModelName = config.ModelName;
            target.EnableStream = config.EnableStream;
            target.EnableThinking = config.EnableThinking;
            target.EnableImageInput = config.EnableImageInput;
            target.ReasoningEffort = config.ReasoningEffort;
            target.stopSequences = config.stopSequences != null ? (string[])config.stopSequences.Clone() : new string[0];
            target.MaxToolCallTimes = config.MaxToolCallTimes;
            target.ContextLength = config.ContextLength;
            _model.SaveSettings();
        }
    }

    }
