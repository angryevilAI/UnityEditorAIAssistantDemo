using UnityEditor;
using UnityEngine;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant
{
    /// <summary>
    /// 工具设置窗口，用于配置 Web 搜索功能的开关、引擎选择（SearXNG / Tavily）及相关参数。
    /// </summary>
    public class ToolsSettingsWindow : EditorWindow
    {
        // ---- EditorPrefs 键名常量 ----
        private const string WebSearchEnableKey = "LLM_WEBSEARCH_ENABLE";
        private const string WebSearchEngineKey = "LLM_WEBSEARCH_ENGINE";
        private const string SearXNGUrlKey = "LLM_WEBSEARCH_SEARXNG_URL";
        private const string TavilyApiKeyKey = "LLM_WEBSEARCH_TAVILY_KEY";
        private const string TavilyMaxResultsKey = "LLM_WEBSEARCH_TAVILY_MAX";
        private const string TavilyDepthKey = "LLM_WEBSEARCH_TAVILY_DEPTH";

        // ---- UI 状态字段 ----
        private bool _isWebSearchEnabled = false;
        private string _engine = "searxng";
        private string _searxngUrl = "";
        private string _tavilyApiKey = "";
        private int _tavilyMaxResults = 5;
        private string _tavilyDepth = "basic";

        // ---- 下拉选项数据 ----
        private readonly string[] _engineOptions = { "SearXNG", "Tavily" };
        private readonly string[] _engineValues = { "searxng", "tavily" };
        private readonly string[] _depthOptions = { "basic", "advanced" };

        /// <summary>
        /// 打开工具设置窗口（模态对话框）。
        /// </summary>
        public static void ShowWindow()
        {
            var window = GetWindow<ToolsSettingsWindow>(true, LocalizationManager.Tr("tool_settings_title", "工具设置"), true);
            window.minSize = new Vector2(420, 300);
            window.maxSize = new Vector2(500, 400);
            window.ShowUtility();
        }

        /// <summary>
        /// 窗口启用时从 EditorPrefs 加载已保存的设置。
        /// </summary>
        private void OnEnable()
        {
            _isWebSearchEnabled = EditorPrefs.GetBool(WebSearchEnableKey, false);
            _engine = EditorPrefs.GetString(WebSearchEngineKey, "searxng");
            _searxngUrl = EditorPrefs.GetString(SearXNGUrlKey, "http://127.0.0.1:8080");
            _tavilyApiKey = EditorPrefs.GetString(TavilyApiKeyKey, "");
            _tavilyMaxResults = EditorPrefs.GetInt(TavilyMaxResultsKey, 5);
            _tavilyDepth = EditorPrefs.GetString(TavilyDepthKey, "basic");
        }

        /// <summary>
        /// 绘制设置窗口 GUI，包含总开关、引擎选择及各引擎的专属配置项。
        /// 所有改动即时保存到 EditorPrefs。
        /// </summary>
        private void OnGUI()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField(LocalizationManager.Tr("web_search_settings"), EditorStyles.boldLabel);

            EditorGUILayout.BeginVertical("helpbox");

            EditorGUI.BeginChangeCheck();

            // 1. 总开关：启用/禁用 Web 搜索
            _isWebSearchEnabled = EditorGUILayout.ToggleLeft(LocalizationManager.Tr("enable_web_search"), _isWebSearchEnabled, EditorStyles.boldLabel);

            if (_isWebSearchEnabled)
            {
                EditorGUILayout.Space(5);
                EditorGUI.indentLevel++;

                // 2. 搜索引擎选择（SearXNG / Tavily）
                int selectedIdx = System.Array.IndexOf(_engineValues, _engine);
                if (selectedIdx < 0) selectedIdx = 0;
                selectedIdx = EditorGUILayout.Popup(LocalizationManager.Tr("search_engine"), selectedIdx, _engineOptions);
                _engine = _engineValues[selectedIdx];

                EditorGUILayout.Space(5);

                // 3. 根据引擎显示不同的配置参数
                if (_engine == "searxng")
                {
                    EditorGUILayout.LabelField(LocalizationManager.Tr("searxng_config"), EditorStyles.miniBoldLabel);
                    _searxngUrl = EditorGUILayout.TextField(LocalizationManager.Tr("searxng_url"), _searxngUrl);
                    if (string.IsNullOrWhiteSpace(_searxngUrl))
                    {
                        EditorGUILayout.HelpBox(LocalizationManager.Tr("searxng_url_error"), MessageType.Error);
                    }
                }
                else if (_engine == "tavily")
                {
                    EditorGUILayout.LabelField(LocalizationManager.Tr("tavily_config"), EditorStyles.miniBoldLabel);
                    _tavilyApiKey = EditorGUILayout.PasswordField(LocalizationManager.Tr("tavily_api_key"), _tavilyApiKey);
                    _tavilyMaxResults = EditorGUILayout.IntSlider(LocalizationManager.Tr("tavily_max_results"), _tavilyMaxResults, 1, 10);

                    int depthIdx = System.Array.IndexOf(_depthOptions, _tavilyDepth);
                    if (depthIdx < 0) depthIdx = 0;
                    string[] depthLabels = { LocalizationManager.Tr("search_depth_basic"), LocalizationManager.Tr("search_depth_advanced") };
                    depthIdx = EditorGUILayout.Popup(LocalizationManager.Tr("search_depth"), depthIdx, depthLabels);
                    _tavilyDepth = _depthOptions[depthIdx];

                    if (string.IsNullOrWhiteSpace(_tavilyApiKey))
                    {
                        EditorGUILayout.HelpBox(LocalizationManager.Tr("tavily_key_warning"), MessageType.Warning);
                    }
                }

                EditorGUI.indentLevel--;
            }

            // 检测到任何改动时，立即持久化到 EditorPrefs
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

            // 底部关闭按钮
            GUILayout.FlexibleSpace();
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(LocalizationManager.Tr("btn_close"), GUILayout.Width(100), GUILayout.Height(30)))
            {
                this.Close();
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(5);
        }
    }
}