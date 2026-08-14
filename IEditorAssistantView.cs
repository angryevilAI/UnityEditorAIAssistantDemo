namespace UnityEditorAIAssistant
{
    /// <summary>
    /// Presenter 依赖的视图最小接口，便于测试时替换为假 View。
    /// </summary>
    public interface IEditorAssistantView
    {
        void Repaint();
    }
}
