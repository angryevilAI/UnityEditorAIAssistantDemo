using System;
using System.Collections.Generic;
using System.IO;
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
        // 待发送的图片：key 为文件绝对路径，value 为不含 data URI 前缀的 base64。
        // 生命周期：选图时写入，发送成功后清空；Window 只负责显示缩略图，真实数据以这里为准。
        // 注意：base64 会随消息一并落到 Library/LLM_Context.json，这是“历史里能保留图片”的代价。
        private readonly Dictionary<string, string> _imageDict = new Dictionary<string, string>();
        /// <summary>是否存在待发送的图片。</summary>
        public bool HasPendingImages => _imageDict.Count > 0;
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

        /// <summary>
        /// 发送一条用户消息。
        /// 返回 false 表示没有任何可发送内容（未开图片输入且文字为空，或既没文字也没待发图片）。
        /// 只有图片、没有文字时同样允许发送。
        /// </summary>
        public bool SendUserMessage(string text)
        {
            LastError = null;

            bool hasText = !string.IsNullOrWhiteSpace(text);

            // 未开启图片输入：按纯文本发送
            if (!_model.Config.EnableImageInput)
            {
                if (!hasText) return false;
                return _model.SendMessageToLLM("user", text);
            }

            // 只有图片没有文字时也要允许发送
            if (!hasText && _imageDict.Count == 0) return false;

            MessageContent content = new MessageContent(text);
            foreach (var pair in _imageDict)
            {
                string mimeType = GetImageMimeType(pair.Key);
                if (mimeType == null) continue;

                content.Images.Add(new MessageImage
                {
                    Base64 = pair.Value,
                    MimeType = mimeType,
                    FileName = Path.GetFileName(pair.Key),
                    Detail = "auto"
                });
            }
            // 发送失败（例如请求进行中）时保留待发送图片，避免用户重新选图
            if (!_model.SendMessageToLLM("user", content)) return false;

            _imageDict.Clear();
            return true;
        }

        public void CancelRequest() => _model.CancelRequest();
        public void ClearContext()
        {
            LastError = null;
            _toolResultFoldoutStates.Clear();
            _reasoningFoldoutStates.Clear();
            _autoCollapsedMessages.Clear();
            _imageDict.Clear();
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

        /// <summary>
        /// 将图片加入待发送列表。返回 false 表示文件不存在、格式不支持或已经添加过。
        /// </summary>
        public bool AddImage(string imagePath)
        {
            if (string.IsNullOrEmpty(imagePath)) return false;
            if (_imageDict.ContainsKey(imagePath)) return false;   // 同一张图只允许加一次，避免重复计费与重复缩略图
            if (!File.Exists(imagePath)) return false;
            if (GetImageMimeType(imagePath) == null) return false;

            _imageDict.Add(imagePath, Convert.ToBase64String(File.ReadAllBytes(imagePath)));
            return true;
        }

        /// <summary>
        /// 清空待发送图片（关闭图片输入、清空对话时调用）。
        /// </summary>
        public void ClearPendingImages()
        {
            _imageDict.Clear();
        }

        /// <summary>
        /// 根据扩展名返回图片 MIME 类型，不支持的格式返回 null。
        /// </summary>
        private static string GetImageMimeType(string imagePath)
        {
            switch (Path.GetExtension(imagePath).ToLowerInvariant())
            {
                case ".png": return "image/png";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                case ".gif": return "image/gif";
                case ".webp": return "image/webp";
                default: return null;
            }
        }

        // data URI 现在由 MessageImage.ToDataUrl() 在序列化时生成，此处不再需要拼装方法

        /// <summary>
        /// 将 user 消息内容转为对话区文本：多模态时提取文字并标注图片数量，避免把 base64 打印到界面。
        /// </summary>
        private static string BuildUserText(MessageContent content)
        {
            string text = content?.Text ?? string.Empty;
            int imageCount = content?.Images?.Count ?? 0;
            if (imageCount <= 0) return text;

            string imageLabel = $"{LocalizationManager.Tr("label_image", "[图片]")} x{imageCount}";
            return string.IsNullOrEmpty(text) ? imageLabel : $"{text} {imageLabel}";
        }
        public void RemoveImage(string imagePath)
        {
            if(_imageDict.ContainsKey(imagePath))
            {
                _imageDict.Remove(imagePath);
            }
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
                    vm.UserText = $"{LocalizationManager.Tr("label_you")}: {BuildUserText(msg.content)}";
                }
                else if (msg.role == "assistant")
                {
                    vm.Content = msg.content?.Text;
                    vm.ReasoningContent = msg.reasoning_content;
                    vm.HasReasoning = !string.IsNullOrEmpty(msg.reasoning_content);
                    vm.IsReasoningNow = _model.IsRequesting
                        && string.IsNullOrEmpty(msg.content?.Text)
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
            // 工具消息的 content 就是工具返回的 JSON 字符串（Utility.Success/Fail 的产物），
            // 这里尝试解析 {state, content} 以决定折叠标题的颜色，解析失败则原样展示
            string rawContent = msg.content?.Text ?? "";
            string displayContent = rawContent;
            bool isSuccess = false;
            bool isParsedJson = false;

            if (!string.IsNullOrEmpty(rawContent))
            {
                try
                {
                    var resultJson = JObject.Parse(rawContent);
                    if (resultJson["state"] != null)
                    {
                        isSuccess = resultJson["state"].ToString() == "success";
                        isParsedJson = true;
                        displayContent = resultJson["content"]?.ToString() ?? "";
                    }
                }
                catch { }
            }

            string contentHash = rawContent.GetHashCode().ToString();
            string toolKey = $"{msg.name}_{contentHash}";
            if (!_toolResultFoldoutStates.ContainsKey(toolKey))
                _toolResultFoldoutStates[toolKey] = false;

            vm.ToolKey = toolKey;
            vm.ToolExpanded = _toolResultFoldoutStates[toolKey];
            vm.ToolBody = isParsedJson ? displayContent : rawContent;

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
            target.ApiUrl = config.ApiUrl;
            target.ApiKey = config.ApiKey;
            target.ModelName = config.ModelName;
            target.EnableStream = config.EnableStream;
            target.EnableThinking = config.EnableThinking;
            target.EnableImageInput = config.EnableImageInput;
            target.EnableWebSearch = config.EnableWebSearch;
            target.ReasoningEffort = config.ReasoningEffort;
            target.stopSequences = config.stopSequences != null ? (string[])config.stopSequences.Clone() : new string[0];
            target.MaxToolCallTimes = config.MaxToolCallTimes;
            target.ContextLength = config.ContextLength;
            _model.SaveSettings();
        }
    }

    }
