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
        private readonly EditorAssistantWindow _view;
        /// <summary>模型层引用（核心逻辑与数据）</summary>
        private readonly EditorAssistantCore _model;

        /// <summary>暴露 Model 层的配置对象（只读）</summary>
        public LLMConfig Config => _model.Config;

        /// <summary>
        /// 构造 Presenter，绑定视图与模型，订阅 Model 层的响应完成事件。
        /// </summary>
        /// <param name="view">视图窗口</param>
        /// <param name="model">核心模型</param>
        public EditorAssistantPresenter(EditorAssistantWindow view, EditorAssistantCore model)
        {
            _view = view;
            _model = model;

            // 监听 Model 层的核心事件
            //_model.OnDataChanged += HandleModelDataChanged;
            //_model.OnErrorOccurred += HandleModelError;
            _model.OnResponseCompleted += HandleModelResponseCompleted;
        }

        /// <summary>
        /// 释放资源：取消事件订阅并释放 Model。
        /// </summary>
        public void Dispose()
        {
            //_model.OnDataChanged -= HandleModelDataChanged;
            //_model.OnErrorOccurred -= HandleModelError;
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
            _model.SendMessageToLLM(role, text);
        }

        /// <summary>取消当前正在进行的 LLM 请求</summary>
        public void CancelRequest() => _model.CancelRequest();

        /// <summary>清空对话上下文与 Token 统计</summary>
        public void ClearContext() => _model.ClearContext();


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

        /// <summary>获取对话消息列表（只读枚举）</summary>
        public IEnumerable<Message> GetMessages() => _model.MessageList;

        //private void HandleModelDataChanged() => _view.RefreshUI();
        //private void HandleModelError(string errorMsg) => _view.RefreshUI();
        /// <summary>Model 回复完成时，通知 View 重绘</summary>
        private void HandleModelResponseCompleted(string response) => _view.Repaint();
    }
}