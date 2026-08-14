using System.Collections.Generic;

namespace UnityEditorAIAssistant
{
    /// <summary>
    /// 编辑器 AI 助手的 Presenter（MVP 模式），负责协调 View（窗口）和 Model（核心逻辑）之间的交互。
    /// 对外暴露 Model 层的功能接口，并监听 Model 事件以驱动 UI 刷新。
    /// </summary>
    public class EditorAssistantPresenter
    {
        /// <summary>视图层引用（Unity 编辑器窗口）</summary>
        private readonly IEditorAssistantView _view;
        /// <summary>模型层引用（核心逻辑与数据）</summary>
        private readonly EditorAssistantCore _model;

        /// <summary>最近一次错误/取消提示，View 据此绘制横幅</summary>
        public string LastError { get; private set; }

        /// <summary>
        /// 构造 Presenter，绑定视图与模型，订阅 Model 层的响应完成事件。
        /// </summary>
        /// <param name="view">视图窗口</param>
        /// <param name="model">核心模型</param>
        public EditorAssistantPresenter(IEditorAssistantView view, EditorAssistantCore model)
        {
            _view = view;
            _model = model;

            _model.OnDataChanged += HandleModelDataChanged;
            _model.OnErrorOccurred += HandleModelError;
            _model.OnCancelled += HandleModelCancelled;
            _model.OnResponseCompleted += HandleModelResponseCompleted;
        }

        /// <summary>
        /// 释放资源：取消事件订阅并释放 Model。
        /// </summary>
        public void Dispose()
        {
            _model.OnDataChanged -= HandleModelDataChanged;
            _model.OnErrorOccurred -= HandleModelError;
            _model.OnCancelled -= HandleModelCancelled;
            _model.OnResponseCompleted -= HandleModelResponseCompleted;
            _model.Dispose();
        }

        /// <summary>持久化当前配置与对话历史到磁盘</summary>
        public void SaveSettings() => _model.SaveSettings();

        /// <summary>
        /// 向 LLM 发送一条用户/系统消息。
        /// </summary>
        /// <param name="role">消息角色（user / system）</param>
        /// <param name="text">消息文本</param>
        public void SendMessageToLLM(string role, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            LastError = null;
            _model.SendMessageToLLM(role, text);
        }

        /// <summary>取消当前正在进行的 LLM 请求</summary>
        public void CancelRequest() => _model.CancelRequest();

        /// <summary>清空对话上下文与 Token 统计</summary>
        public void ClearContext()
        {
            LastError = null;
            _model.ClearContext();
        }

        /// <summary>清除错误提示</summary>
        public void ClearError()
        {
            LastError = null;
            _view.Repaint();
        }


        /// <summary>是否正在等待 LLM 响应</summary>
        public bool IsRequesting => _model.IsRequesting;

        // Token 统计 (只读)
        /// <summary>总消耗 Token 数</summary>
        public int LastTotalTokens => _model.lastTotalTokens;
        /// <summary>输出（完成）Token 数</summary>
        public int LastCompletionTokens => _model.lastCompletionTokens;
        /// <summary>输入（提示词）Token 数</summary>
        public int LastPromptTokens => _model.lastPromptTokens;
        /// <summary>缓存命中 Token 数</summary>
        public int LastCacheHitTokens => _model.lastCacheHitTokens;
        /// <summary>缓存未命中 Token 数</summary>
        public int LastCacheMissTokens => _model.lastCacheMissTokens;

        /// <summary>获取配置副本，避免 View 直接持有 Model 内部对象</summary>
        public LLMConfig GetConfig()
        {
            var src = _model.Config;
            return new LLMConfig
            {
                ApiFormat = src.ApiFormat,
                ApiUrl = src.ApiUrl,
                ApiKey = src.ApiKey,
                ModelName = src.ModelName,
                EnableStream = src.EnableStream,
                EnableThinking = src.EnableThinking,
                ReasoningEffort = src.ReasoningEffort,
                stopSequences = src.stopSequences != null ? (string[])src.stopSequences.Clone() : new string[0],
                MaxToolCallTimes = src.MaxToolCallTimes,
                ContextLength = src.ContextLength
            };
        }

        /// <summary>将 View 修改后的配置写回 Model 并持久化</summary>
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
            target.ReasoningEffort = config.ReasoningEffort;
            target.stopSequences = config.stopSequences != null ? (string[])config.stopSequences.Clone() : new string[0];
            target.MaxToolCallTimes = config.MaxToolCallTimes;
            target.ContextLength = config.ContextLength;
            _model.SaveSettings();
        }

        /// <summary>获取对话消息的快照（浅拷贝），避免外部修改 Model 列表</summary>
        public List<Message> GetMessageSnapshot()
        {
            var snapshot = new List<Message>(_model.MessageList.Count);
            foreach (var msg in _model.MessageList)
            {
                snapshot.Add(new Message
                {
                    role = msg.role,
                    content = msg.content,
                    reasoning_content = msg.reasoning_content,
                    name = msg.name,
                    tool_call_id = msg.tool_call_id,
                    tool_calls = msg.tool_calls
                });
            }
            return snapshot;
        }

        private void HandleModelDataChanged() => _view.Repaint();

        private void HandleModelError(string errorMsg)
        {
            LastError = errorMsg;
            _view.Repaint();
        }

        private void HandleModelCancelled()
        {
            LastError = "AI 请求已被用户手动停止。";
            _view.Repaint();
        }

        /// <summary>Model 回复完成时，清除错误提示并通知 View 重绘</summary>
        private void HandleModelResponseCompleted(string response)
        {
            LastError = null;
            _view.Repaint();
        }
    }
}
