using System.Collections.Generic;

namespace UnityEditorAIAssistant
{
    public class LLMEditorAssistantPresenter
    {
        private readonly UnityEditorAIAssistantWindow _view;
        private readonly LLMEditorAssistant _model;
        public LLMConfig Config => _model.Config;

        public LLMEditorAssistantPresenter(UnityEditorAIAssistantWindow view, LLMEditorAssistant model)
        {
            _view = view;
            _model = model;

            // 监听 Model 层的核心事件
            _model.OnDataChanged += HandleModelDataChanged;
            _model.OnErrorOccurred += HandleModelError;
            _model.OnResponseCompleted += HandleModelResponseCompleted;
        }

        public void Deinitialize()
        {
            _model.OnDataChanged -= HandleModelDataChanged;
            _model.OnErrorOccurred -= HandleModelError;
            _model.OnResponseCompleted -= HandleModelResponseCompleted;
        }

        // ==========================================
        // 生命周期与行为转发
        // ==========================================
        public void LoadSettings() => _model.LoadSettings();
        public void SaveSettings() => _model.SaveSettings();
        public void SendUserMessage(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            _model.SendMessageToLLM("user", text);
        }
        public void CancelRequest() => _model.CancelRequest();
        public void ClearContext() => _model.ClearContext();

        // ==========================================
        // 数据代理通道 (隔离 View 与 Model)
        // ==========================================
        public bool IsRequesting => _model.IsRequesting;
        
        // Token 统计 (只读)
        public int LastTotalTokens => _model.lastTotalTokens;
        public int LastCompletionTokens => _model.lastCompletionTokens;
        public int LastPromptTokens => _model.lastPromptTokens;
        public int LastCacheHitTokens => _model.lastCacheHitTokens;
        public int LastCacheMissTokens => _model.lastCacheMissTokens;
        
        // 聊天记录拉取
        public IEnumerable<Message> GetMessages() => _model.MessageList;

        private void HandleModelDataChanged() => _view.RefreshUI();
        private void HandleModelError(string errorMsg) => _view.RefreshUI();
        private void HandleModelResponseCompleted(string response) => _view.RefreshUI();
    }
}