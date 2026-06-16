using UnityEditor;
using UnityEngine;

namespace UnityEditorAIAssistant
{
    public class ToolsSettingsWindow : EditorWindow
    {
        private const string WebSearchEnableKey = "LLM_WEBSEARCH_ENABLE";
        private const string WebSearchEngineKey = "LLM_WEBSEARCH_ENGINE";
        private const string SearXNGUrlKey = "LLM_WEBSEARCH_SEARXNG_URL";
        private const string TavilyApiKeyKey = "LLM_WEBSEARCH_TAVILY_KEY";
        private const string TavilyMaxResultsKey = "LLM_WEBSEARCH_TAVILY_MAX";
        private const string TavilyDepthKey = "LLM_WEBSEARCH_TAVILY_DEPTH";

        private bool _isWebSearchEnabled = false;
        private string _engine = "searxng";
        private string _searxngUrl = "";
        private string _tavilyApiKey = "";
        private int _tavilyMaxResults = 5;
        private string _tavilyDepth = "basic";

        private readonly string[] _engineOptions = { "SearXNG", "Tavily" };
        private readonly string[] _engineValues = { "searxng", "tavily" };
        private readonly string[] _depthOptions = { "basic", "advanced" };

        public static void ShowWindow()
        {
            var window = GetWindow<ToolsSettingsWindow>(true, "工具设置", true);
            window.minSize = new Vector2(420, 300);
            window.maxSize = new Vector2(500, 400);
            window.ShowUtility();
        }

        private void OnEnable()
        {
            _isWebSearchEnabled = EditorPrefs.GetBool(WebSearchEnableKey, false);
            _engine = EditorPrefs.GetString(WebSearchEngineKey, "searxng");
            _searxngUrl = EditorPrefs.GetString(SearXNGUrlKey, "http://127.0.0.1:8080");
            _tavilyApiKey = EditorPrefs.GetString(TavilyApiKeyKey, "");
            _tavilyMaxResults = EditorPrefs.GetInt(TavilyMaxResultsKey, 5);
            _tavilyDepth = EditorPrefs.GetString(TavilyDepthKey, "basic");
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("网络搜索设置", EditorStyles.boldLabel);

            EditorGUILayout.BeginVertical("helpbox");

            EditorGUI.BeginChangeCheck();

            // 1. 总开关
            _isWebSearchEnabled = EditorGUILayout.ToggleLeft(" 开启网络搜索", _isWebSearchEnabled, EditorStyles.boldLabel);

            if (_isWebSearchEnabled)
            {
                EditorGUILayout.Space(5);
                EditorGUI.indentLevel++;

                // 2. 搜索引擎选择
                int selectedIdx = System.Array.IndexOf(_engineValues, _engine);
                if (selectedIdx < 0) selectedIdx = 0;
                selectedIdx = EditorGUILayout.Popup("搜索引擎", selectedIdx, _engineOptions);
                _engine = _engineValues[selectedIdx];

                EditorGUILayout.Space(5);

                // 3. 根据引擎显示不同配置
                if (_engine == "searxng")
                {
                    EditorGUILayout.LabelField("SearXNG 配置", EditorStyles.miniBoldLabel);
                    _searxngUrl = EditorGUILayout.TextField("实例 URL", _searxngUrl);
                    if (string.IsNullOrWhiteSpace(_searxngUrl))
                    {
                        EditorGUILayout.HelpBox("必须填写有效的 SearXNG 实例地址！", MessageType.Error);
                    }
                }
                else if (_engine == "tavily")
                {
                    EditorGUILayout.LabelField("Tavily 配置", EditorStyles.miniBoldLabel);
                    _tavilyApiKey = EditorGUILayout.TextField("API Key", _tavilyApiKey);
                    _tavilyMaxResults = EditorGUILayout.IntSlider("最大结果数", _tavilyMaxResults, 1, 10);

                    int depthIdx = System.Array.IndexOf(_depthOptions, _tavilyDepth);
                    if (depthIdx < 0) depthIdx = 0;
                    depthIdx = EditorGUILayout.Popup("搜索深度", depthIdx, _depthOptions);
                    _tavilyDepth = _depthOptions[depthIdx];

                    if (string.IsNullOrWhiteSpace(_tavilyApiKey))
                    {
                        EditorGUILayout.HelpBox("需要 Tavily API Key，请在 https://tavily.com 注册获取", MessageType.Warning);
                    }
                }

                EditorGUI.indentLevel--;
            }

            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetBool(WebSearchEnableKey, _isWebSearchEnabled);
                EditorPrefs.SetString(WebSearchEngineKey, _engine);
                EditorPrefs.SetString(SearXNGUrlKey, _searxngUrl);
                EditorPrefs.SetString(TavilyApiKeyKey, _tavilyApiKey);
                EditorPrefs.SetInt(TavilyMaxResultsKey, _tavilyMaxResults);
                EditorPrefs.SetString(TavilyDepthKey, _tavilyDepth);
            }

            EditorGUILayout.EndVertical();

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
