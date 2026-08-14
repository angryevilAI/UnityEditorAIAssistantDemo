using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditorAIAssistant.Localization;
using System.Collections.Generic;

namespace UnityEditorAIAssistant
{
    /// <summary>
    /// 工具设置窗口，用于配置 Web 搜索功能的开关、引擎选择及相关参数。
    /// 使用纯 UI Toolkit (C#) 构建。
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

        // ---- UI 容器引用 ----
        private VisualElement _settingsContainer;
        private VisualElement _searxngContainer;
        private VisualElement _tavilyContainer;
        private HelpBox _searxngErrorBox;
        private HelpBox _tavilyWarningBox;

        public static void ShowWindow()
        {
            var window = GetWindow<ToolsSettingsWindow>(true, LocalizationManager.Tr("tool_settings_title", "工具设置"), true);
            window.minSize = new Vector2(420, 300);
            window.maxSize = new Vector2(500, 400);
            window.ShowUtility();
        }

        private void OnEnable()
        {
            // 加载配置
            _isWebSearchEnabled = EditorPrefs.GetBool(WebSearchEnableKey, false);
            _engine = EditorPrefs.GetString(WebSearchEngineKey, "searxng");
            _searxngUrl = EditorPrefs.GetString(SearXNGUrlKey, "http://127.0.0.1:8080");
            _tavilyApiKey = EditorPrefs.GetString(TavilyApiKeyKey, "");
            _tavilyMaxResults = EditorPrefs.GetInt(TavilyMaxResultsKey, 5);
            _tavilyDepth = EditorPrefs.GetString(TavilyDepthKey, "basic");
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            root.style.paddingTop = 10f;
            root.style.paddingLeft = 10f;
            root.style.paddingRight = 10f;
            root.style.paddingBottom = 10f;

            // 标题
            var titleLabel = new Label(LocalizationManager.Tr("web_search_settings"));
            titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            titleLabel.style.marginBottom = 10f;
            root.Add(titleLabel);

            // 主面板 (HelpBox 风格)
            var mainPanel = new VisualElement();
            mainPanel.style.backgroundColor = EditorGUIUtility.isProSkin ? new Color(0.2f, 0.2f, 0.2f) : new Color(0.8f, 0.8f, 0.8f);
            mainPanel.style.borderTopWidth = 1f;
            mainPanel.style.borderBottomWidth = 1f;
            mainPanel.style.borderLeftWidth = 1f;
            mainPanel.style.borderRightWidth = 1f;
            mainPanel.style.borderTopColor = Color.gray;
            mainPanel.style.borderBottomColor = Color.gray;
            mainPanel.style.borderLeftColor = Color.gray;
            mainPanel.style.borderRightColor = Color.gray;
            mainPanel.style.paddingTop = 10f;
            mainPanel.style.paddingBottom = 10f;
            mainPanel.style.paddingLeft = 10f;
            mainPanel.style.paddingRight = 10f;
            root.Add(mainPanel);

            // 1. 总开关
            var enableToggle = new Toggle(LocalizationManager.Tr("enable_web_search")) { value = _isWebSearchEnabled };
            enableToggle.style.unityFontStyleAndWeight = FontStyle.Bold;
            enableToggle.RegisterValueChangedCallback(evt =>
            {
                _isWebSearchEnabled = evt.newValue;
                EditorPrefs.SetBool(WebSearchEnableKey, _isWebSearchEnabled);
                UpdateVisibility();
            });
            mainPanel.Add(enableToggle);

            // 包裹下方设置的容器（用于控制显隐）
            _settingsContainer = new VisualElement();
            _settingsContainer.style.marginLeft = 15f;
            _settingsContainer.style.marginTop = 10f;
            mainPanel.Add(_settingsContainer);

            // 2. 搜索引擎选择
            var engineDropdown = new DropdownField(LocalizationManager.Tr("search_engine"), new List<string> { "SearXNG", "Tavily" }, _engine == "tavily" ? 1 : 0);
            engineDropdown.RegisterValueChangedCallback(evt =>
            {
                _engine = evt.newValue.ToLower();
                EditorPrefs.SetString(WebSearchEngineKey, _engine);
                UpdateVisibility();
            });
            _settingsContainer.Add(engineDropdown);

            // --- SearXNG 配置区 ---
            _searxngContainer = new VisualElement();
            _searxngContainer.style.marginTop = 10f;
            
            var searxngTitle = new Label(LocalizationManager.Tr("searxng_config"));
            searxngTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            searxngTitle.style.fontSize = 11f;
            _searxngContainer.Add(searxngTitle);

            var searxngUrlField = new TextField(LocalizationManager.Tr("searxng_url")) { value = _searxngUrl };
            _searxngErrorBox = new HelpBox(LocalizationManager.Tr("searxng_url_error"), HelpBoxMessageType.Error);
            
            searxngUrlField.RegisterValueChangedCallback(evt =>
            {
                _searxngUrl = evt.newValue;
                EditorPrefs.SetString(SearXNGUrlKey, _searxngUrl);
                _searxngErrorBox.style.display = string.IsNullOrWhiteSpace(_searxngUrl) ? DisplayStyle.Flex : DisplayStyle.None;
            });
            _searxngErrorBox.style.display = string.IsNullOrWhiteSpace(_searxngUrl) ? DisplayStyle.Flex : DisplayStyle.None;
            
            _searxngContainer.Add(searxngUrlField);
            _searxngContainer.Add(_searxngErrorBox);
            _settingsContainer.Add(_searxngContainer);

            // --- Tavily 配置区 ---
            _tavilyContainer = new VisualElement();
            _tavilyContainer.style.marginTop = 10f;

            var tavilyTitle = new Label(LocalizationManager.Tr("tavily_config"));
            tavilyTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            tavilyTitle.style.fontSize = 11f;
            _tavilyContainer.Add(tavilyTitle);

            var tavilyKeyField = new TextField(LocalizationManager.Tr("tavily_api_key")) { value = _tavilyApiKey, isPasswordField = true };
            _tavilyWarningBox = new HelpBox(LocalizationManager.Tr("tavily_key_warning"), HelpBoxMessageType.Warning);
            
            tavilyKeyField.RegisterValueChangedCallback(evt =>
            {
                _tavilyApiKey = evt.newValue;
                EditorPrefs.SetString(TavilyApiKeyKey, _tavilyApiKey);
                _tavilyWarningBox.style.display = string.IsNullOrWhiteSpace(_tavilyApiKey) ? DisplayStyle.Flex : DisplayStyle.None;
            });
            _tavilyWarningBox.style.display = string.IsNullOrWhiteSpace(_tavilyApiKey) ? DisplayStyle.Flex : DisplayStyle.None;

            // SliderInt (1-10)
            var tavilyMaxSlider = new SliderInt(LocalizationManager.Tr("tavily_max_results"), 1, 10) { value = _tavilyMaxResults };
            tavilyMaxSlider.showInputField = true;
            tavilyMaxSlider.RegisterValueChangedCallback(evt =>
            {
                _tavilyMaxResults = evt.newValue;
                EditorPrefs.SetInt(TavilyMaxResultsKey, _tavilyMaxResults);
            });

            var tavilyDepthDropdown = new DropdownField(LocalizationManager.Tr("search_depth"), 
                new List<string> { LocalizationManager.Tr("search_depth_basic"), LocalizationManager.Tr("search_depth_advanced") }, 
                _tavilyDepth == "advanced" ? 1 : 0);
            
            tavilyDepthDropdown.RegisterValueChangedCallback(evt =>
            {
                _tavilyDepth = evt.newValue == LocalizationManager.Tr("search_depth_advanced") ? "advanced" : "basic";
                EditorPrefs.SetString(TavilyDepthKey, _tavilyDepth);
            });

            _tavilyContainer.Add(tavilyKeyField);
            _tavilyContainer.Add(tavilyMaxSlider);
            _tavilyContainer.Add(tavilyDepthDropdown);
            _tavilyContainer.Add(_tavilyWarningBox);
            _settingsContainer.Add(_tavilyContainer);

            // --- 底部关闭按钮 ---
            var bottomContainer = new VisualElement();
            bottomContainer.style.flexGrow = 1f;
            bottomContainer.style.justifyContent = Justify.FlexEnd;
            bottomContainer.style.flexDirection = FlexDirection.Row;
            bottomContainer.style.alignItems = Align.FlexEnd;

            var closeBtn = new Button(Close) { text = LocalizationManager.Tr("btn_close") };
            closeBtn.style.width = 100f;
            closeBtn.style.height = 30f;
            bottomContainer.Add(closeBtn);
            root.Add(bottomContainer);

            // 初始化显隐状态
            UpdateVisibility();
        }

        /// <summary>
        /// 根据当前状态动态切换面板的显示和隐藏
        /// </summary>
        private void UpdateVisibility()
        {
            _settingsContainer.style.display = _isWebSearchEnabled ? DisplayStyle.Flex : DisplayStyle.None;
            _searxngContainer.style.display = _engine == "searxng" ? DisplayStyle.Flex : DisplayStyle.None;
            _tavilyContainer.style.display = _engine == "tavily" ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}