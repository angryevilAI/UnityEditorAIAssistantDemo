using UnityEditor;
using UnityEngine;

namespace UnityEditorAIAssistant
{
    public class ToolsSettingsWindow : EditorWindow
    {
        private const string WebSearchEnableKey = "LLM_WEBSEARCH_ENABLE";
        private const string WebSearchUrlKey = "LLM_WEBSEARCH_SEARXNG_URL";
        
        private bool _isWebSearchEnabled = false;
        private string _webSearchUrl = "";

        public static void ShowWindow()
        {
            var window = GetWindow<ToolsSettingsWindow>(true, "工具设置", true);
            window.minSize = new Vector2(380, 150);
            window.maxSize = new Vector2(450, 200);
            window.ShowUtility(); 
        }

        private void OnEnable()
        {
            // 每次打开窗口时，读取最新的配置
            _isWebSearchEnabled = EditorPrefs.GetBool(WebSearchEnableKey, false);
            _webSearchUrl = EditorPrefs.GetString(WebSearchUrlKey, "http://127.0.0.1:8080");
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("网络搜索 (SearXNG)", EditorStyles.boldLabel);
            
            // 使用 HelpBox 样式做一个包裹背景
            EditorGUILayout.BeginVertical("helpbox");
            
            EditorGUI.BeginChangeCheck();

            // 1. 开启网络搜索的开关
            _isWebSearchEnabled = EditorGUILayout.ToggleLeft(" 开启网络搜索", _isWebSearchEnabled, EditorStyles.boldLabel);

            // 2. 如果开启，才显示 URL 设置
            if (_isWebSearchEnabled)
            {
                EditorGUILayout.Space(5);
                EditorGUI.indentLevel++;
                
                _webSearchUrl = EditorGUILayout.TextField(">> 实例 URL", _webSearchUrl);

                if (string.IsNullOrWhiteSpace(_webSearchUrl))
                {
                    EditorGUILayout.HelpBox("警告：必须填写有效的 SearXNG 实例地址！", MessageType.Error);
                }
                
                EditorGUI.indentLevel--;
            }

            // 发生任何更改，立即保存
            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetBool(WebSearchEnableKey, _isWebSearchEnabled);
                EditorPrefs.SetString(WebSearchUrlKey, _webSearchUrl);
            }
            
            EditorGUILayout.EndVertical();

            // 底部关闭按钮
            GUILayout.FlexibleSpace();
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("关闭", GUILayout.Width(100), GUILayout.Height(30)))
            {
                this.Close();
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(5);
        }
    }
}