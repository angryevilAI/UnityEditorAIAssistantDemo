using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditorAIAssistant.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditorAIAssistant
{
    /// <summary>
    /// AI 助手设置窗口：集中管理 API、生成参数、语言、网络搜索和 MCP 服务器。
    /// 主窗口只保留一个“设置”入口，避免配置区长期占用聊天空间。
    /// 交互约定：窗口内修改的是草稿，点击“确定”后一次性应用；点击“关闭”丢弃本次修改。
    /// </summary>
    public class SettingsWindow : EditorWindow
    {
        // ---- 工具设置 EditorPrefs 键名 ----
        private const string WebSearchEnableKey = "LLM_WEBSEARCH_ENABLE";
        private const string WebSearchEngineKey = "LLM_WEBSEARCH_ENGINE";
        private const string SearXNGUrlKey = "LLM_WEBSEARCH_SEARXNG_URL";
        private const string TavilyApiKeyKey = "LLM_WEBSEARCH_TAVILY_KEY";
        private const string SearchMaxResultsKey = "LLM_WEBSEARCH_Search_MAX";
        private const string TavilyDepthKey = "LLM_WEBSEARCH_TAVILY_DEPTH";

        private const string MCPServerEnableKey = "MCP_SERVER_ENABLE";
        private const string MCPServerPort = "MCP_SERVER_PORT";
        private const string MCPAutoApprove = "MCP_AUTO_APPROVE";

        // ---- 工具设置草稿 ----
        private bool _isWebSearchEnabled;
        private string _engine = "searxng";
        private string _searxngUrl = "";
        private string _tavilyApiKey = "";
        private int _searchMaxResults = 5;
        private string _tavilyDepth = "basic";
        private bool _isMCPServerEnabled;
        private int _mcpServerPort = 8080;
        private bool _mcpAutoApprove;

        // ---- AI 助手配置草稿 ----
        private LLMConfig _configDraft;
        private string _originalLocale;
        private string _selectedLocale;
        private DropdownField _localeDropdown;

        // ---- 对外引用 ----
        private EditorAssistantPresenter _presenter;
        private EditorAssistantWindow _ownerWindow;
        private static EditorAssistantWindow _pendingOwner;
        private static EditorAssistantPresenter _pendingPresenter;

        // ---- UI 容器 ----
        private VisualElement _settingsContainer;
        private VisualElement _searxngContainer;
        private VisualElement _tavilyContainer;
        private VisualElement _deepseekContainer;
        private VisualElement _mcpContainer;
        private HelpBox _searxngErrorBox;
        private HelpBox _tavilyWarningBox;

        private static SettingsWindow _window;

        public static void ShowWindow(EditorAssistantWindow owner, EditorAssistantPresenter presenter)
        {
            // 每次打开都重建，确保草稿从当前配置重新加载，避免显示过期值。
            if (_window != null)
            {
                _window.Close();
                _window = null;
            }

            // 旧窗口的 OnDestroy 会清空 pending 引用，因此必须在关闭之后再赋值。
            _pendingOwner = owner;
            _pendingPresenter = presenter;

            _window = GetWindow<SettingsWindow>(true,
                LocalizationManager.Tr("assistant_settings_title", "AI 助手设置"), true);
            _window.minSize = new Vector2(520, 620);
            _window.ShowUtility();
        }

        public static void CloseWindow()
        {
            if (_window != null)
            {
                _window.Close();
                _window = null;
            }
        }

        private void OnEnable()
        {
            _ownerWindow = _pendingOwner;
            _presenter = _pendingPresenter;

            LoadToolSettings();

            var sourceConfig = _presenter != null ? _presenter.GetConfig() : null;
            _configDraft = CloneConfig(sourceConfig);

            _originalLocale = LocalizationManager.CurrentLocale;
            _selectedLocale = _originalLocale;
        }

        private void OnDestroy()
        {
            if (_window == this) _window = null;
            _pendingOwner = null;
            _pendingPresenter = null;
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();

            // 复用主窗口的样式，保证输入框、卡片和主界面一致。
            var uss = AssetDatabase.LoadAssetAtPath<StyleSheet>(
                "Assets/Editor/UnityEditorAIAssistant/GUI/EditorAssistantWindow.uss");
            if (uss != null) root.styleSheets.Add(uss);

            root.style.paddingTop = 10f;
            root.style.paddingLeft = 10f;
            root.style.paddingRight = 10f;
            root.style.paddingBottom = 10f;

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            root.Add(scroll);

            BuildApiSettings(scroll);
            BuildFunctionSettings(scroll);
            BuildWebSearchSettings(scroll);
            BuildMcpSettings(scroll);

            root.Add(BuildBottomBar());
            UpdateVisibility();
        }

        // ==================== API 设置 ====================

        private void BuildApiSettings(VisualElement root)
        {
            AddSectionTitle(root, LocalizationManager.Tr("api_settings"));

            var panel = new VisualElement();
            panel.AddToClassList("settings-container");
            root.Add(panel);

            var urlField = new TextField(LocalizationManager.Tr("api_url"))
            {
                value = _configDraft.ApiUrl
            };
            urlField.AddToClassList("aligned-field");
            urlField.RegisterValueChangedCallback(evt => _configDraft.ApiUrl = evt.newValue);
            panel.Add(urlField);

            var keyField = new TextField(LocalizationManager.Tr("api_key"))
            {
                value = _configDraft.ApiKey,
                isPasswordField = true
            };
            keyField.AddToClassList("aligned-field");
            keyField.RegisterValueChangedCallback(evt => _configDraft.ApiKey = evt.newValue);
            panel.Add(keyField);

            var modelField = new TextField(LocalizationManager.Tr("model_name"))
            {
                value = _configDraft.ModelName
            };
            modelField.AddToClassList("aligned-field");
            modelField.RegisterValueChangedCallback(evt => _configDraft.ModelName = evt.newValue);
            panel.Add(modelField);

            var contextField = new IntegerField(LocalizationManager.Tr("context_length"))
            {
                value = _configDraft.ContextLength
            };
            contextField.AddToClassList("aligned-field");
            contextField.RegisterValueChangedCallback(evt =>
            {
                _configDraft.ContextLength = Mathf.Max(1, evt.newValue);
            });
            panel.Add(contextField);

            var imageToggle = new Toggle(LocalizationManager.Tr("support_image_input", "支持图片输入"))
            {
                value = _configDraft.EnableImageInput
            };
            imageToggle.AddToClassList("aligned-field");
            imageToggle.RegisterValueChangedCallback(evt => _configDraft.EnableImageInput = evt.newValue);
            panel.Add(imageToggle);
        }

        // ==================== 功能设置 ====================

        private void BuildFunctionSettings(VisualElement root)
        {
            AddSectionTitle(root, LocalizationManager.Tr("fn_settings"));

            var panel = new VisualElement();
            panel.AddToClassList("settings-container");
            root.Add(panel);

            var streamToggle = new Toggle(LocalizationManager.Tr("enable_stream"))
            {
                value = _configDraft.EnableStream
            };
            streamToggle.AddToClassList("aligned-field");
            streamToggle.RegisterValueChangedCallback(evt => _configDraft.EnableStream = evt.newValue);
            panel.Add(streamToggle);

            var thinkingToggle = new Toggle(LocalizationManager.Tr("enable_thinking"))
            {
                value = _configDraft.EnableThinking
            };
            thinkingToggle.AddToClassList("aligned-field");
            thinkingToggle.RegisterValueChangedCallback(evt => _configDraft.EnableThinking = evt.newValue);
            panel.Add(thinkingToggle);

            var effortChoices = new List<string>(Enum.GetNames(typeof(ReasoningEffort)));
            var effortField = new DropdownField(
                LocalizationManager.Tr("reasoning_effort"),
                effortChoices,
                Mathf.Clamp((int)_configDraft.ReasoningEffort, 0, effortChoices.Count - 1));
            effortField.AddToClassList("aligned-field");
            effortField.RegisterValueChangedCallback(evt =>
            {
                int index = effortField.choices.IndexOf(evt.newValue);
                if (index >= 0) _configDraft.ReasoningEffort = (ReasoningEffort)index;
            });
            panel.Add(effortField);

            var maxCallsField = new IntegerField(LocalizationManager.Tr("max_tool_calls"))
            {
                value = _configDraft.MaxToolCallTimes
            };
            maxCallsField.AddToClassList("aligned-field");
            maxCallsField.RegisterValueChangedCallback(evt =>
            {
                _configDraft.MaxToolCallTimes = Mathf.Max(1, evt.newValue);
            });
            panel.Add(maxCallsField);

            int selectedLocaleIndex;
            var localeChoices = BuildLocaleChoices(out selectedLocaleIndex);
            _localeDropdown = new DropdownField(
                LocalizationManager.Tr("language_setting"),
                localeChoices,
                selectedLocaleIndex);
            _localeDropdown.AddToClassList("aligned-field");
            _localeDropdown.RegisterValueChangedCallback(evt =>
            {
                int index = _localeDropdown.choices.IndexOf(evt.newValue);
                var locales = LocalizationManager.AvailableLocales;
                if (index >= 0 && index < locales.Count) _selectedLocale = locales[index];
            });
            panel.Add(_localeDropdown);
        }

        /// <summary>
        /// 构造语言下拉框的显示名，并返回当前语言对应的索引。
        /// 为取得各语言自己的“中文 / English”名称，需要临时切换语言后恢复。
        /// </summary>
        private List<string> BuildLocaleChoices(out int selectedIndex)
        {
            var locales = LocalizationManager.AvailableLocales;
            var names = new List<string>(locales.Count);
            string savedLocale = LocalizationManager.CurrentLocale;

            foreach (string locale in locales)
            {
                LocalizationManager.SetLocale(locale);
                names.Add(LocalizationManager.Tr("lang_name", locale));
            }

            LocalizationManager.SetLocale(savedLocale);

            selectedIndex = locales.IndexOf(_selectedLocale);
            if (selectedIndex < 0) selectedIndex = 0;
            return names;
        }

        // ==================== 网络搜索 ====================

        private void BuildWebSearchSettings(VisualElement root)
        {
            AddSectionTitle(root, LocalizationManager.Tr("web_search_settings"));

            var mainPanel = new VisualElement();
            mainPanel.AddToClassList("settings-container");
            root.Add(mainPanel);

            var enableToggle = new Toggle(LocalizationManager.Tr("enable_web_search"))
            {
                value = _isWebSearchEnabled
            };
            enableToggle.style.unityFontStyleAndWeight = FontStyle.Bold;
            enableToggle.RegisterValueChangedCallback(evt =>
            {
                _isWebSearchEnabled = evt.newValue;
                UpdateVisibility();
            });
            mainPanel.Add(enableToggle);

            _settingsContainer = new VisualElement();
            _settingsContainer.style.marginLeft = 15f;
            _settingsContainer.style.marginTop = 10f;
            mainPanel.Add(_settingsContainer);

            var engineDropdown = new DropdownField(
                LocalizationManager.Tr("search_engine"),
                new List<string> { "SearXNG", "Tavily","Deepseek"},
                (_engine == "searxng")? 0 : _engine == "tavily"? 1 : 2);
            engineDropdown.RegisterValueChangedCallback(evt =>
            {
                _engine = evt.newValue.ToLowerInvariant();
                UpdateVisibility();
            });
            _settingsContainer.Add(engineDropdown);

            // --- SearXNG ---
            _searxngContainer = new VisualElement();
            _searxngContainer.style.marginTop = 10f;

            var searxngTitle = new Label(LocalizationManager.Tr("searxng_config"));
            searxngTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            searxngTitle.style.fontSize = 11f;
            _searxngContainer.Add(searxngTitle);

            var searxngUrlField = new TextField(LocalizationManager.Tr("searxng_url"))
            {
                value = _searxngUrl
            };
            _searxngErrorBox = new HelpBox(
                LocalizationManager.Tr("searxng_url_error"),
                HelpBoxMessageType.Error);

            searxngUrlField.RegisterValueChangedCallback(evt =>
            {
                _searxngUrl = evt.newValue;
                _searxngErrorBox.style.display = string.IsNullOrWhiteSpace(_searxngUrl)
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            });
            _searxngErrorBox.style.display = string.IsNullOrWhiteSpace(_searxngUrl)
                ? DisplayStyle.Flex
                : DisplayStyle.None;

            _searxngContainer.Add(searxngUrlField);
            _searxngContainer.Add(_searxngErrorBox);
            _settingsContainer.Add(_searxngContainer);

            // --- Tavily ---
            _tavilyContainer = new VisualElement();
            _tavilyContainer.style.marginTop = 10f;

            var tavilyTitle = new Label(LocalizationManager.Tr("tavily_config"));
            tavilyTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            tavilyTitle.style.fontSize = 11f;
            _tavilyContainer.Add(tavilyTitle);

            var tavilyKeyField = new TextField(LocalizationManager.Tr("tavily_api_key"))
            {
                value = _tavilyApiKey,
                isPasswordField = true
            };
            _tavilyWarningBox = new HelpBox(
                LocalizationManager.Tr("tavily_key_warning"),
                HelpBoxMessageType.Warning);

            tavilyKeyField.RegisterValueChangedCallback(evt =>
            {
                _tavilyApiKey = evt.newValue;
                _tavilyWarningBox.style.display = string.IsNullOrWhiteSpace(_tavilyApiKey)
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
            });
            _tavilyWarningBox.style.display = string.IsNullOrWhiteSpace(_tavilyApiKey)
                ? DisplayStyle.Flex
                : DisplayStyle.None;

            var tavilyMaxSlider = new SliderInt(LocalizationManager.Tr("search_max_results"),1,10)
            {
                value = Mathf.Clamp(_searchMaxResults, 1, 10),
                showInputField = true
            };
            tavilyMaxSlider.RegisterValueChangedCallback(evt => _searchMaxResults = evt.newValue);

            var tavilyDepthDropdown = new DropdownField(
                LocalizationManager.Tr("search_depth"),
                new List<string>
                {
                    LocalizationManager.Tr("search_depth_basic"),
                    LocalizationManager.Tr("search_depth_advanced")
                },
                _tavilyDepth == "advanced" ? 1 : 0);

            tavilyDepthDropdown.RegisterValueChangedCallback(evt =>
            {
                _tavilyDepth = evt.newValue == LocalizationManager.Tr("search_depth_advanced")
                    ? "advanced"
                    : "basic";
            });
            _tavilyContainer.Add(tavilyKeyField);
            _tavilyContainer.Add(tavilyMaxSlider);
            _tavilyContainer.Add(tavilyDepthDropdown);
            _tavilyContainer.Add(_tavilyWarningBox);
            _settingsContainer.Add(_tavilyContainer);

            //Deepseek
            _deepseekContainer = new VisualElement();
            _deepseekContainer.style.marginTop = 10f;
            var deepseekTitle = new Label(LocalizationManager.Tr("deepseek_config"));
            deepseekTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            deepseekTitle.style.fontSize = 11f;
            _deepseekContainer.Add(deepseekTitle);
            SliderInt maxReturnSlider = new SliderInt(LocalizationManager.Tr("search_max_results"), 1, 50)
            {
                value = Mathf.Clamp(_searchMaxResults, 1, 50),
                showInputField = true
            };
            maxReturnSlider.RegisterValueChangedCallback(evt => _searchMaxResults = evt.newValue);
            _deepseekContainer.Add(deepseekTitle);
            _deepseekContainer.Add(maxReturnSlider);
            _settingsContainer.Add(_deepseekContainer);
        }

        // ==================== MCP ====================

        private void BuildMcpSettings(VisualElement root)
        {
            AddSectionTitle(root, LocalizationManager.Tr("mcp_server_settings", "MCP 服务器设置"));

            var mainPanel = new VisualElement();
            mainPanel.AddToClassList("settings-container");
            root.Add(mainPanel);

            var enableToggle = new Toggle(LocalizationManager.Tr("enable_mcp_server", "启用MCP服务器"))
            {
                value = _isMCPServerEnabled
            };
            enableToggle.style.unityFontStyleAndWeight = FontStyle.Bold;
            enableToggle.RegisterValueChangedCallback(evt =>
            {
                _isMCPServerEnabled = evt.newValue;
                UpdateVisibility();
            });
            mainPanel.Add(enableToggle);

            _mcpContainer = new VisualElement();
            _mcpContainer.style.marginLeft = 15f;
            _mcpContainer.style.marginTop = 10f;
            mainPanel.Add(_mcpContainer);

            var portField = new IntegerField(LocalizationManager.Tr("mcp_server_port", "MCP服务器端口"))
            {
                value = _mcpServerPort
            };
            portField.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue < 0 || evt.newValue > 65535)
                {
                    EditorUtility.DisplayDialog(
                        LocalizationManager.Tr("assistant_settings_title", "AI 助手设置"),
                        LocalizationManager.Tr("mcp_port_error", "端口设置错误,端口必须在0-65535之间"),
                        LocalizationManager.Tr("btn_ok", "确定"));
                    portField.SetValueWithoutNotify(_mcpServerPort);
                }
                else
                {
                    _mcpServerPort = evt.newValue;
                }
            });
            _mcpContainer.Add(portField);

            var autoApproveToggle = new Toggle(
                LocalizationManager.Tr("mcp_auto_approve", "自动批准MCP服务器操作"))
            {
                value = _mcpAutoApprove
            };
            autoApproveToggle.style.unityFontStyleAndWeight = FontStyle.Bold;
            autoApproveToggle.RegisterValueChangedCallback(evt => _mcpAutoApprove = evt.newValue);
            _mcpContainer.Add(autoApproveToggle);
        }

        // ==================== 底部按钮与保存 ====================

        private VisualElement BuildBottomBar()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.FlexEnd;
            row.style.marginTop = 8f;

            var saveButton = new Button(() =>
            {
                if (!ValidateDraft()) return;
                SaveSettings();
                Close();
            })
            {
                text = LocalizationManager.Tr("btn_ok", "确定")
            };
            saveButton.style.width = 100f;
            saveButton.style.height = 30f;

            var closeButton = new Button(Close)
            {
                text = LocalizationManager.Tr("btn_close", "关闭")
            };
            closeButton.style.width = 100f;
            closeButton.style.height = 30f;
            closeButton.style.marginLeft = 6f;

            row.Add(saveButton);
            row.Add(closeButton);
            return row;
        }

        private bool ValidateDraft()
        {
            bool valid = !string.IsNullOrWhiteSpace(_configDraft.ApiUrl)
                && !string.IsNullOrWhiteSpace(_configDraft.ModelName)
                && _configDraft.ContextLength > 0
                && _configDraft.MaxToolCallTimes > 0;

            if (!valid)
            {
                EditorUtility.DisplayDialog(
                    LocalizationManager.Tr("assistant_settings_title", "AI 助手设置"),
                    LocalizationManager.Tr("settings_invalid_config",
                        "请填写 API URL 和模型名称，并确保上下文长度、最大工具调用次数为正数。"),
                    LocalizationManager.Tr("btn_ok", "确定"));
            }

            return valid;
        }

        /// <summary>
        /// 将草稿一次性应用到 Presenter/EditorPrefs，并让主窗口刷新语言与图片按钮状态。
        /// </summary>
        private void SaveSettings()
        {
            // 只有 MCP 配置真的变化时才重启服务器，避免仅改 API/模型时断开已有 MCP 连接。
            bool oldMcpEnabled = EditorPrefs.GetBool(MCPServerEnableKey, false);
            int oldMcpPort = EditorPrefs.GetInt(MCPServerPort, 8080);
            bool oldMcpAutoApprove = EditorPrefs.GetBool(MCPAutoApprove, false);

            // 工具设置
            EditorPrefs.SetBool(WebSearchEnableKey, _isWebSearchEnabled);
            EditorPrefs.SetString(WebSearchEngineKey, _engine);
            EditorPrefs.SetString(SearXNGUrlKey, _searxngUrl);
            EditorPrefs.SetString(TavilyApiKeyKey, _tavilyApiKey);
            EditorPrefs.SetInt(SearchMaxResultsKey, _searchMaxResults);
            EditorPrefs.SetString(TavilyDepthKey, _tavilyDepth);

            EditorPrefs.SetBool(MCPServerEnableKey, _isMCPServerEnabled);
            EditorPrefs.SetInt(MCPServerPort, _mcpServerPort);
            EditorPrefs.SetBool(MCPAutoApprove, _mcpAutoApprove);

            // AI 助手配置
            _configDraft.EnableWebSearch = _isWebSearchEnabled;
            _presenter?.ApplyConfig(_configDraft);

            if (!string.Equals(_selectedLocale, LocalizationManager.CurrentLocale, StringComparison.Ordinal))
            {
                LocalizationManager.SetLocale(_selectedLocale);
            }

            bool mcpChanged = oldMcpEnabled != _isMCPServerEnabled
                || oldMcpPort != _mcpServerPort
                || oldMcpAutoApprove != _mcpAutoApprove;
            if (mcpChanged)
            {
                _presenter?.UpdateMCPServerState(_isMCPServerEnabled, _mcpServerPort, _mcpAutoApprove);
            }

            if (_ownerWindow != null)
            {
                _ownerWindow.OnSettingsApplied();
            }
        }

        private void LoadToolSettings()
        {
            _isWebSearchEnabled = EditorPrefs.GetBool(WebSearchEnableKey, false);
            _engine = EditorPrefs.GetString(WebSearchEngineKey, "searxng");
            _searxngUrl = EditorPrefs.GetString(SearXNGUrlKey, "http://127.0.0.1:8080");
            _tavilyApiKey = EditorPrefs.GetString(TavilyApiKeyKey, "");
            _searchMaxResults = EditorPrefs.GetInt(SearchMaxResultsKey, 5);
            _tavilyDepth = EditorPrefs.GetString(TavilyDepthKey, "basic");
            _isMCPServerEnabled = EditorPrefs.GetBool(MCPServerEnableKey, false);
            _mcpServerPort = EditorPrefs.GetInt(MCPServerPort, 8080);
            _mcpAutoApprove = EditorPrefs.GetBool(MCPAutoApprove, false);
        }

        private static LLMConfig CloneConfig(LLMConfig source)
        {
            if (source == null) return new LLMConfig();

            return new LLMConfig
            {
                ApiUrl = source.ApiUrl,
                ApiKey = source.ApiKey,
                ModelName = source.ModelName,
                EnableStream = source.EnableStream,
                EnableThinking = source.EnableThinking,
                EnableImageInput = source.EnableImageInput,
                EnableWebSearch = source.EnableWebSearch,
                ReasoningEffort = source.ReasoningEffort,
                MaxToolCallTimes = source.MaxToolCallTimes,
                ContextLength = source.ContextLength,
                stopSequences = source.stopSequences != null
                    ? (string[])source.stopSequences.Clone()
                    : new string[0]
            };
        }

        private static void AddSectionTitle(VisualElement root, string text)
        {
            var label = new Label(text);
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.marginTop = 6f;
            label.style.marginBottom = 8f;
            root.Add(label);
        }

        private void UpdateVisibility()
        {
            if (_settingsContainer == null || _searxngContainer == null ||
                _tavilyContainer == null || _mcpContainer == null)
            {
                return;
            }

            _settingsContainer.style.display = _isWebSearchEnabled ? DisplayStyle.Flex : DisplayStyle.None;
            _searxngContainer.style.display = _engine == "searxng" ? DisplayStyle.Flex : DisplayStyle.None;
            _tavilyContainer.style.display = _engine == "tavily" ? DisplayStyle.Flex : DisplayStyle.None;
            _deepseekContainer.style.display = _engine == "deepseek" ? DisplayStyle.Flex : DisplayStyle.None;
            _mcpContainer.style.display = _isMCPServerEnabled ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
