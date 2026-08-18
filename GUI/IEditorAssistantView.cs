using UnityEngine;
using System.Collections.Generic;
namespace UnityEditorAIAssistant
{
    public interface IEditorAssistantView
    {
        void SetRequsetState(bool isRequesting);
        void SetErrorBanner(bool visiable, string message);
        void SetTokenStats(string contextText, string tokenDetailText, float ratio, Color progressColor, bool showProgress);
        void UpdateMessages(List<MessageItemViewModel> viewModels, bool scrollToBottom);
    }
}
