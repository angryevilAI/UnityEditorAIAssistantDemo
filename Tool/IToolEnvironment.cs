namespace UnityEditorAIAssistant.Tools
{
    public interface IToolEnvironment
    {
        IToolConfig Config { get; }
        /// <summary>本轮请求内“本回合全部自动确认”标记。请求开始清零、request 结束后复位。</summary>
        bool ConfirmAllRemaining { get; set; }
        void NotifyAssetModified();
    }
    public interface IToolConfig
    {
        bool EnableImageInput { get; }
        bool EnableWebSearch { get; }
    }
}