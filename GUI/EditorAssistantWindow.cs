using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditorAIAssistant.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditorAIAssistant
{
    public class EditorAssistantWindow : EditorWindow, IEditorAssistantView
    {
        private const string ReasoningFoldoutName = "reasoning-foldout";
        private const string ContentBodyName = "content-body";

        [SerializeField] private VisualTreeAsset _visualTree;

        private EditorAssistantPresenter _presenter;
        private LLMConfig _uiConfig;

        [SerializeField] private bool _showApiSettings = true;
        [SerializeField] private bool _showFunctionSettings = true;

        private int _selectedLocaleIndex = 0;
        private string[] _localeOptions = new string[0];

        private List<MessageItemViewModel> _cachedViewModels = new List<MessageItemViewModel>();
        private readonly List<VisualElement> _messageElements = new List<VisualElement>();

        private bool _autoScroll = true;
        private bool _isProgrammaticScroll;
        private bool _uiReady = false;

        private ScrollView _chatScroll;
        private VisualElement _messagesContainer;
        private VisualElement _errorBanner;
        private Label _errorLabel;
        private Foldout _apiFoldout;
        private Foldout _functionFoldout;
        private DropdownField _apiFormatField;
        private TextField _apiUrlField;
        private TextField _apiKeyField;
        private TextField _modelNameField;
        private Label _modelNameLabel;
        private IntegerField _contextLengthField;
        private Toggle _supportImageToggle;
        private Toggle _streamToggle;
        private Toggle _thinkingToggle;
        private DropdownField _effortField;
        private IntegerField _maxToolCallsField;
        private DropdownField _localeField;
        private Button _toolSettingsButton;
        private Label _contextLabel;
        private Label _tokenStatsLabel;
        private VisualElement _progressTrack;
        private VisualElement _progressFill;
        private TextField _inputField;
        private Button _sendButton;
        private Button _stopButton;
        private Button _clearButton;
        private HelpBox _requestHint;

        [MenuItem("Tools/AI 游戏开发助手")]
        public static void ShowWindow()
        {
            var window = GetWindow<EditorAssistantWindow>(LocalizationManager.Tr("window_title", "AI 助手"));
            window.minSize = new Vector2(400, 600);
        }

        private void OnEnable()
        {
            try
            {
                var model = new EditorAssistantCore();
                _presenter = new EditorAssistantPresenter(this, model);
                _uiConfig = _presenter.GetConfig();
                _showApiSettings = EditorPrefs.GetBool("LLM_SHOW_API_SETTINGS", true);
                _showFunctionSettings = EditorPrefs.GetBool("LLM_SHOW_FUNC_SETTINGS", true);
                RefreshLocaleOptions();

                if (SessionState.GetBool("ASSET_REFRESH", false))
                {
                    SessionState.EraseBool("ASSET_REFRESH");
                    _presenter.SendUserMessage(
                        LocalizationManager.Tr("sys_notice_asset_refreshed", "[系统通知] 代码编译且资产刷新已完成，运行环境已更新。除非你有工作未完成，否则必须停止本轮对话并询问用户是否继续。不要编造任务，以之前的发言为准。"));
                }
                _presenter.UpdateMCPServerState(EditorPrefs.GetBool("MCP_SERVER_ENABLE", false), EditorPrefs.GetInt("MCP_SERVER_PORT", 10492), EditorPrefs.GetBool("MCP_AUTO_APPROVE", false));
            }
            catch (Exception e)
            {
                Debug.LogError($"GUI初始化时发生错误:{e.Message}\n{e.StackTrace}");
                _presenter?.Dispose();
                _presenter = null;
            }
        }

        private void OnDisable()
        {
            _uiReady = false;
            bool api = _apiFoldout != null ? _apiFoldout.value : _showApiSettings;
            bool func = _functionFoldout != null ? _functionFoldout.value : _showFunctionSettings;
            EditorPrefs.SetBool("LLM_SHOW_API_SETTINGS", api);
            EditorPrefs.SetBool("LLM_SHOW_FUNC_SETTINGS", func);
            _presenter?.Dispose();
            _presenter = null;
            ToolsSettingsWindow.CloseWindow();
        }

        private void CreateGUI()
        {
            try
            {
                rootVisualElement.Clear();

                if (_visualTree == null)
                {
                    var script = MonoScript.FromScriptableObject(this);
                    string scriptPath = AssetDatabase.GetAssetPath(script);
                    string scriptDir = System.IO.Path.GetDirectoryName(scriptPath);
                    string uxmlPath = System.IO.Path.Combine(scriptDir, "EditorAssistantWindow.uxml");
                    _visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(uxmlPath);
                }

                if (_visualTree != null)
                {
                    _visualTree.CloneTree(rootVisualElement);
                }
                else
                {
                    rootVisualElement.Add(new HelpBox("Cannot find 'EditorAssistantWindow.uxml'. Please ensure 'EditorAssistantWindow.uxml' and 'EditorAssistantWindow.cs' are in the same folder, or assign the reference in the Inspector.\n" +
                    "无法找到文件 'EditorAssistantWindow.uxml'，请确保 'EditorAssistantWindow.uxml'和'EditorAssistantWindow.cs'在同一个文件夹下或在检查器中引用它",
                    HelpBoxMessageType.Error));
                    return;
                }

                if (_presenter == null || _uiConfig == null)
                {
                    rootVisualElement.Add(new HelpBox("初始化失败，请先检查上方错误信息。", HelpBoxMessageType.Error));
                    return;
                }

                // 控件绑定
                _apiFoldout = rootVisualElement.Q<Foldout>("ApiSettings");
                _apiFormatField = rootVisualElement.Q<DropdownField>("ApiFormatField");
                _apiUrlField = rootVisualElement.Q<TextField>("ApiUrlField");
                _apiKeyField = rootVisualElement.Q<TextField>("ApiKeyField");
                _modelNameField = rootVisualElement.Q<TextField>("ModelNameField");
                _modelNameLabel = rootVisualElement.Q<Label>("ModelNameLabel");
                _contextLengthField = rootVisualElement.Q<IntegerField>("ContextLengthField");
                _supportImageToggle = rootVisualElement.Q<Toggle>("SupportImageToggle");

                _functionFoldout = rootVisualElement.Q<Foldout>("FunctionSettings");
                _streamToggle = rootVisualElement.Q<Toggle>("StreamToggle");
                _thinkingToggle = rootVisualElement.Q<Toggle>("ThinkingToggle");
                _effortField = rootVisualElement.Q<DropdownField>("EffortField");
                _maxToolCallsField = rootVisualElement.Q<IntegerField>("MaxToolCallsField");
                _localeField = rootVisualElement.Q<DropdownField>("LocaleField");
                _toolSettingsButton = rootVisualElement.Q<Button>("ToolSettingsButton");

                _errorBanner = rootVisualElement.Q<VisualElement>("ErrorBanner");
                _errorLabel = rootVisualElement.Q<Label>("ErrorLabel");
                var errorCloseButton = rootVisualElement.Q<Button>("ErrorCloseButton");

                _chatScroll = rootVisualElement.Q<ScrollView>("ChatScroll");
                _messagesContainer = rootVisualElement.Q<VisualElement>("MessagesContainer");

                _contextLabel = rootVisualElement.Q<Label>("ContextLabel");
                _tokenStatsLabel = rootVisualElement.Q<Label>("TokenStatsLabel");
                _progressTrack = rootVisualElement.Q<VisualElement>("ProgressTrack");
                _progressFill = rootVisualElement.Q<VisualElement>("ProgressFill");
                _inputField = rootVisualElement.Q<TextField>("InputField");
                _sendButton = rootVisualElement.Q<Button>("SendButton");
                _stopButton = rootVisualElement.Q<Button>("StopButton");
                _clearButton = rootVisualElement.Q<Button>("ClearButton");
                _requestHint = rootVisualElement.Q<HelpBox>("RequestHint");

                InitControlBindings(errorCloseButton);

                RefreshAllTexts();

                _uiReady = true;
                _presenter.RefreshView();
            }
            catch (Exception e)
            {
                Debug.LogError($"创建GUI时发生错误:{e.Message}\n {e.StackTrace}");
                _presenter?.Dispose();
                _presenter = null;

            }

        }

        private void InitControlBindings(Button errorCloseButton)
        {
            _apiFoldout.value = _showApiSettings;
            _apiFormatField.choices = new List<string> { "Chat Completions", "Responses" };
            _apiFormatField.index = (int)_uiConfig.ApiFormat;
            _apiUrlField.value = _uiConfig.ApiUrl;
            _apiKeyField.value = _uiConfig.ApiKey;
            _modelNameField.SetValueWithoutNotify(_uiConfig.ModelName);
            _contextLengthField.value = _uiConfig.ContextLength;
            _supportImageToggle.value = _uiConfig.EnableImageInput;

            _functionFoldout.value = _showFunctionSettings;
            _streamToggle.value = _uiConfig.EnableStream;
            _thinkingToggle.value = _uiConfig.EnableThinking;
            _effortField.choices = new List<string>(Enum.GetNames(typeof(ReasoningEffort)));
            _effortField.index = (int)_uiConfig.ReasoningEffort;
            _maxToolCallsField.value = _uiConfig.MaxToolCallTimes;
            _localeField.choices = _localeOptions.ToList();
            _localeField.index = Mathf.Clamp(_selectedLocaleIndex, 0, Mathf.Max(0, _localeOptions.Length - 1));

            _apiFoldout.RegisterValueChangedCallback(evt => _showApiSettings = evt.newValue);
            _apiFormatField.RegisterValueChangedCallback(evt =>
            {
                _uiConfig.ApiFormat = evt.newValue == "Responses" ? APIFormat.Responses : APIFormat.ChatCompletions;
                _presenter.ApplyConfig(_uiConfig);
            });
            _apiUrlField.RegisterValueChangedCallback(evt => { _uiConfig.ApiUrl = evt.newValue; _presenter.ApplyConfig(_uiConfig); });
            _apiKeyField.RegisterValueChangedCallback(evt => { _uiConfig.ApiKey = evt.newValue; _presenter.ApplyConfig(_uiConfig); });
            _modelNameField.RegisterValueChangedCallback(evt =>
            {
                string newName = evt.newValue;
                if (string.IsNullOrWhiteSpace(newName) || newName == "Model Name" || newName == "模型名称")
                {
                    _modelNameField.SetValueWithoutNotify(_uiConfig.ModelName);
                    return;
                }
                _uiConfig.ModelName = newName;
                _presenter.ApplyConfig(_uiConfig);
            });
            _contextLengthField.RegisterValueChangedCallback(evt => { _uiConfig.ContextLength = Mathf.Max(1, evt.newValue); _presenter.ApplyConfig(_uiConfig); });
            _supportImageToggle.RegisterValueChangedCallback(evt => { _uiConfig.EnableImageInput = evt.newValue; _presenter.ApplyConfig(_uiConfig); });

            _functionFoldout.RegisterValueChangedCallback(evt => _showFunctionSettings = evt.newValue);
            _streamToggle.RegisterValueChangedCallback(evt => { _uiConfig.EnableStream = evt.newValue; _presenter.ApplyConfig(_uiConfig); });
            _thinkingToggle.RegisterValueChangedCallback(evt => { _uiConfig.EnableThinking = evt.newValue; _presenter.ApplyConfig(_uiConfig); });
            _effortField.RegisterValueChangedCallback(evt =>
            {
                int value = _effortField.choices.IndexOf(evt.newValue);
                if (value >= 0) { _uiConfig.ReasoningEffort = (ReasoningEffort)value; _presenter.ApplyConfig(_uiConfig); }
            });
            _maxToolCallsField.RegisterValueChangedCallback(evt => { _uiConfig.MaxToolCallTimes = Mathf.Max(1, evt.newValue); _presenter.ApplyConfig(_uiConfig); });
            _localeField.RegisterValueChangedCallback(evt => ApplyLocaleByChoice(evt.newValue));

            _toolSettingsButton.clicked += () => ToolsSettingsWindow.ShowWindow(
                (isEnable, port, autoApprove) =>
                {
                    _presenter.UpdateMCPServerState(isEnable, port, autoApprove);
                }
            );
            if (errorCloseButton != null) errorCloseButton.clicked += () => _presenter?.ClearError();

            if (_chatScroll != null)
            {
                _chatScroll.verticalScroller.valueChanged += OnVerticalScrollChanged;
            }

            _inputField.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Return && (evt.ctrlKey || evt.shiftKey))
                {
                    SendMessage();
                    evt.StopPropagation();
                }
            });

            _sendButton.clicked += SendMessage;
            _stopButton.clicked += StopRequest;
            _clearButton.clicked += ClearContext;
        }

        // ================= IEditorAssistantView 接口实现 =================

        public void SetRequsetState(bool isRequesting)
        {
            if (!_uiReady) return;
            _inputField.SetEnabled(!isRequesting);
            _apiFoldout.SetEnabled(!isRequesting);
            _functionFoldout.SetEnabled(!isRequesting);

            _sendButton.style.display = isRequesting ? DisplayStyle.None : DisplayStyle.Flex;
            _stopButton.style.display = isRequesting ? DisplayStyle.Flex : DisplayStyle.None;
            _clearButton.SetEnabled(!isRequesting);
            _requestHint.style.display = isRequesting ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetErrorBanner(bool visiable, string message)
        {
            if (!_uiReady) return;
            _errorBanner.style.display = visiable ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visiable) return;

            const int maxLen = 160;
            if (!string.IsNullOrEmpty(message) && message.Length > maxLen)
            {
                string truncated = message.Substring(0, maxLen).Replace("\n", " ").Replace("\r", "");
                _errorLabel.text = $"{truncated}... ";
                _errorLabel.tooltip = message; // 鼠标悬停可查看完整内容
            }
            else
            {
                _errorLabel.text = message;
                _errorLabel.tooltip = message;
            }
        }

        public void SetTokenStats(string contextText, string tokenDetailText, float ratio, Color progressColor, bool showProgress)
        {
            if (!_uiReady) return;
            _contextLabel.text = contextText;
            _tokenStatsLabel.text = tokenDetailText;
            _progressTrack.style.display = showProgress ? DisplayStyle.Flex : DisplayStyle.None;
            if (showProgress)
            {
                _progressFill.style.width = new Length(ratio * 100f, LengthUnit.Percent);
                _progressFill.style.backgroundColor = progressColor;
            }
        }

        public void UpdateMessages(List<MessageItemViewModel> viewModels, bool scrollToBottom)
        {
            if (!_uiReady) return;
            if (viewModels.Count < _messageElements.Count || _cachedViewModels.Count != _messageElements.Count)
            {
                _messagesContainer.Clear();
                _messageElements.Clear();
                _cachedViewModels.Clear();
            }

            int commonCount = Mathf.Min(viewModels.Count, _messageElements.Count);
            for (int i = 0; i < commonCount; i++)
            {
                if (!ViewModelsEqual(_cachedViewModels[i], viewModels[i]))
                {
                    PopulateMessageElement(_messageElements[i], viewModels[i]);
                }
            }

            for (int i = commonCount; i < viewModels.Count; i++)
            {
                var element = new VisualElement();
                PopulateMessageElement(element, viewModels[i]);
                _messagesContainer.Add(element);
                _messageElements.Add(element);
            }

            _cachedViewModels = new List<MessageItemViewModel>(viewModels);

            if (scrollToBottom && _autoScroll) ScheduleScrollToBottom();
        }

        // ================= 消息节点渲染 =================

        private void RebuildAllMessages(List<MessageItemViewModel> viewModels)
        {
            _messagesContainer.Clear();
            _messageElements.Clear();

            for (int i = 0; i < viewModels.Count; i++)
            {
                var element = new VisualElement();
                PopulateMessageElement(element, viewModels[i]);
                _messagesContainer.Add(element);
                _messageElements.Add(element);
            }
        }

        private void PopulateMessageElement(VisualElement element, MessageItemViewModel vm)
        {
            element.Clear();
            element.style.marginBottom = 8f;
            element.style.flexShrink = 0f;

            if (vm.Role == "user")
            {
                var label = new Label
                {
                    text = vm.UserText,
                    selection = { isSelectable = true }
                };
                label.style.whiteSpace = WhiteSpace.Normal;
                label.style.color = EditorGUIUtility.isProSkin
                    ? new Color(0.55f, 0.85f, 1f, 1f)
                    : new Color(0f, 0.25f, 0.55f, 1f);
                element.Add(label);
            }
            else if (vm.Role == "assistant")
            {
                PopulateAssistant(element, vm);
            }
            else if (vm.IsTool)
            {
                PopulateTool(element, vm);
            }
        }

        private void PopulateAssistant(VisualElement element, MessageItemViewModel vm)
        {
            if (vm.HasReasoning || vm.IsReasoningNow)
            {
                Color reasoningColor = EditorGUIUtility.isProSkin
                    ? new Color(0.75f, 0.75f, 0.75f, 1f)
                    : new Color(0.4f, 0.4f, 0.4f, 1f);

                var reasoningFoldout = new Foldout
                {
                    name = ReasoningFoldoutName,
                    text = vm.IsReasoningNow ? LocalizationManager.Tr("thinking") : LocalizationManager.Tr("thought"),
                    value = vm.ReasoningExpanded
                };
                reasoningFoldout.style.color = reasoningColor;

                int capturedIndex = vm.Index;
                reasoningFoldout.RegisterValueChangedCallback(evt =>
                    _presenter.SetReasoningFoldout(capturedIndex, evt.newValue));

                var body = new VisualElement();
                body.style.marginLeft = 12f;
                body.Add(MarkdownVisualElementBuilder.Build(vm.ReasoningContent ?? ""));

                reasoningFoldout.Add(body);
                element.Add(reasoningFoldout);
            }

            bool hasContent = !string.IsNullOrEmpty(vm.Content);
            if (hasContent || vm.IsWaitingForContent)
            {
                var header = new Label { text = $"{LocalizationManager.Tr("label_ai")}:" };
                header.style.unityFontStyleAndWeight = FontStyle.Bold;
                header.style.marginTop = 2f;
                element.Add(header);

                var body = new VisualElement { name = ContentBodyName };
                if (hasContent)
                {
                    body.Add(MarkdownVisualElementBuilder.Build(vm.Content));
                }
                element.Add(body);
            }
        }

        private void PopulateTool(VisualElement element, MessageItemViewModel vm)
        {
            var foldout = new Foldout
            {
                text = vm.ToolLabel,
                value = vm.ToolExpanded
            };
            foldout.style.color = vm.ToolColor;

            string capturedKey = vm.ToolKey;
            foldout.RegisterValueChangedCallback(evt =>
                _presenter.SetToolFoldout(capturedKey, evt.newValue));

            var body = new VisualElement();
            body.style.marginLeft = 12f;
            body.Add(MarkdownVisualElementBuilder.Build(vm.ToolBody ?? ""));
            foldout.Add(body);
            element.Add(foldout);
        }

        private static bool ViewModelsEqual(MessageItemViewModel a, MessageItemViewModel b)
        {
            if (a == null || b == null) return a == b;
            return a.Role == b.Role
                && a.UserText == b.UserText
                && a.Content == b.Content
                && a.ReasoningContent == b.ReasoningContent
                && a.ReasoningExpanded == b.ReasoningExpanded
                && a.IsReasoningNow == b.IsReasoningNow
                && a.IsWaitingForContent == b.IsWaitingForContent
                && a.IsTool == b.IsTool
                && a.ToolLabel == b.ToolLabel
                && a.ToolBody == b.ToolBody
                && a.ToolExpanded == b.ToolExpanded;
        }

        // ================= 用户交互响应 =================

        private void SendMessage()
        {
            if (_presenter == null) return;
            string text = _inputField.value;
            if (string.IsNullOrWhiteSpace(text)) return;

            _inputField.value = "";
            _presenter.SendUserMessage(text);
        }

        private void StopRequest()
        {
            _presenter?.CancelRequest();
            _inputField.Focus();
        }

        private void ClearContext()
        {
            if (_presenter == null) return;

            if (!EditorUtility.DisplayDialog(
                    LocalizationManager.Tr("clear_confirm_title"),
                    LocalizationManager.Tr("clear_confirm_msg"),
                    LocalizationManager.Tr("clear_confirm_ok"),
                    LocalizationManager.Tr("clear_confirm_cancel")))
                return;

            _cachedViewModels.Clear();
            _presenter.ClearContext();
        }

        private void RefreshLocaleOptions()
        {
            var locales = LocalizationManager.AvailableLocales;
            _localeOptions = locales.Select(l =>
            {
                string savedLocale = LocalizationManager.CurrentLocale;
                LocalizationManager.SetLocale(l);
                string name = LocalizationManager.Tr("lang_name", l);
                LocalizationManager.SetLocale(savedLocale);
                return name;
            }).ToArray();

            string current = LocalizationManager.CurrentLocale;
            _selectedLocaleIndex = locales.IndexOf(current);
            if (_selectedLocaleIndex < 0) _selectedLocaleIndex = 0;
        }

        private void ApplyLocaleByChoice(string choice)
        {
            int index = Array.IndexOf(_localeOptions, choice);
            if (index < 0) return;
            ApplyLocale(index);
        }

        private void ApplyLocale(int index)
        {
            var locales = LocalizationManager.AvailableLocales;
            if (index < 0 || index >= locales.Count) return;

            LocalizationManager.SetLocale(locales[index]);
            _selectedLocaleIndex = index;
            titleContent.text = LocalizationManager.Tr("window_title", "AI 助手");
            RefreshAllTexts();
        }

        private void RefreshAllTexts()
        {
            _apiFoldout.text = LocalizationManager.Tr("api_settings");
            _functionFoldout.text = LocalizationManager.Tr("fn_settings");
            _apiFormatField.label = LocalizationManager.Tr("api_format");
            _apiUrlField.label = LocalizationManager.Tr("api_url");
            _apiKeyField.label = LocalizationManager.Tr("api_key");
            if (_modelNameLabel != null) _modelNameLabel.text = LocalizationManager.Tr("model_name");
            if (_presenter != null && _presenter.GetConfig() != null)
            {
                _uiConfig.ModelName = _presenter.GetConfig().ModelName;
            }
            _modelNameField.SetValueWithoutNotify(_uiConfig.ModelName);
            _contextLengthField.label = LocalizationManager.Tr("context_length");
            _streamToggle.label = LocalizationManager.Tr("enable_stream");
            _thinkingToggle.label = LocalizationManager.Tr("enable_thinking");
            _effortField.label = LocalizationManager.Tr("reasoning_effort");
            _maxToolCallsField.label = LocalizationManager.Tr("max_tool_calls");
            _toolSettingsButton.text = LocalizationManager.Tr("btn_tool_settings");
            _localeField.label = LocalizationManager.Tr("language_setting");

            var chatHeader = rootVisualElement.Q<Label>("ChatHeader");
            if (chatHeader != null) chatHeader.text = LocalizationManager.Tr("chat_history");

            _sendButton.text = LocalizationManager.Tr("btn_send");
            _stopButton.text = LocalizationManager.Tr("btn_stop");
            _clearButton.text = LocalizationManager.Tr("btn_clear");
            _requestHint.text = LocalizationManager.Tr("hint_requesting");

            _cachedViewModels.Clear();
            _presenter.RefreshView();
        }


        private void OnVerticalScrollChanged(float value)
        {
            if (_isProgrammaticScroll || _chatScroll == null) return;

            var scroller = _chatScroll.verticalScroller;
            _autoScroll = value >= scroller.highValue - 5f;
        }

        private void ScheduleScrollToBottom()
        {
            if (_chatScroll == null) return;
            _chatScroll.schedule.Execute(() => ScrollToBottom()).ExecuteLater(16);
        }

        private void ScrollToBottom()
        {
            if (_chatScroll == null) return;

            var scroller = _chatScroll.verticalScroller;
            _isProgrammaticScroll = true;
            scroller.value = Mathf.Max(scroller.lowValue, scroller.highValue);
            _isProgrammaticScroll = false;
        }
    }
}
