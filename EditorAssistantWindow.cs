using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditorAIAssistant.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditorAIAssistant
{
    /// <summary>
    /// AI 助手编辑器窗口，使用 UIToolkit（纯 C#，无 UXML/USS）构建。
    /// 通过 IEditorAssistantView.Repaint 接收 Presenter 通知，并只刷新发生变化的区域。
    /// </summary>
    public class EditorAssistantWindow : EditorWindow, IEditorAssistantView
    {
        void IEditorAssistantView.Repaint() => RefreshAll();

        private const string ReasoningFoldoutName = "reasoning-foldout";
        private const string ContentBodyName = "content-body";
        private const string CursorLabelName = "cursor-label";

        private enum StreamingCursorMode
        {
            None,
            Block,
            Dots
        }

        private EditorAssistantPresenter _presenter;
        private LLMConfig _uiConfig;

        /// <summary>API 设置面板是否展开（EditorPrefs 持久化）</summary>
        [SerializeField] private bool _showApiSettings = true;
        /// <summary>功能设置面板是否展开（EditorPrefs 持久化）</summary>
        [SerializeField] private bool _showFunctionSettings = true;

        /// <summary>当前选中的语言索引</summary>
        private int _selectedLocaleIndex = 0;
        /// <summary>语言选项的显示名称数组</summary>
        private string[] _localeOptions = new string[0];

        // ---- 缓存数据，避免每次刷新重复查询 Presenter ----
        private List<Message> _cachedMessages = new List<Message>();
        private bool _cachedIsRequesting;
        private int _cachedLastTotalTokens;
        private int _cachedLastPromptTokens;
        private int _cachedLastCompletionTokens;
        private int _cachedLastCacheHitTokens;
        private int _cachedLastCacheMissTokens;
        private string _cachedLastError;

        /// <summary>工具调用结果 foldout 的展开状态</summary>
        private Dictionary<string, bool> _toolResultFoldoutStates = new Dictionary<string, bool>();
        /// <summary>reasoning 区域的展开状态</summary>
        private Dictionary<int, bool> _reasoningFoldoutStates = new Dictionary<int, bool>();
        /// <summary>已完成自动折叠的消息索引</summary>
        private HashSet<int> _autoCollapsedMessages = new HashSet<int>();

        /// <summary>用户是否已滚回顶部，关闭自动滚动</summary>
        private bool _autoScroll = true;
        /// <summary>程序触发的滚动，避免回调递归修改状态</summary>
        private bool _isProgrammaticScroll;
        /// <summary>光标闪烁相位</summary>
        private bool _cursorVisible = true;
        /// <summary>当前流式消息的光标 Label，只更新它而不是重绘整个窗口</summary>
        private Label _streamingCursorLabel;
        private StreamingCursorMode _streamingCursorMode = StreamingCursorMode.None;

        // ---- UIToolkit 控件引用 ----
        private ScrollView _chatScroll;
        private VisualElement _messagesContainer;
        private readonly List<VisualElement> _messageElements = new List<VisualElement>();
        private VisualElement _errorBanner;
        private Label _errorLabel;
        private Foldout _apiFoldout;
        private Foldout _functionFoldout;
        private DropdownField _apiFormatField;
        private TextField _apiUrlField;
        private TextField _apiKeyField;
        private TextField _modelNameField;
        private IntegerField _contextLengthField;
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

        /// <summary>
        /// 通过菜单 "Tools/AI 游戏开发助手" 打开窗口。
        /// </summary>
        [MenuItem("Tools/AI 游戏开发助手")]
        public static void ShowWindow()
        {
            var window = GetWindow<EditorAssistantWindow>(LocalizationManager.Tr("window_title", "AI 助手"));
            window.minSize = new Vector2(400, 600);
        }

        private void OnEnable()
        {
            var model = new EditorAssistantCore();
            _presenter = new EditorAssistantPresenter(this, model);
            _uiConfig = _presenter.GetConfig();
            _showApiSettings = EditorPrefs.GetBool("LLM_SHOW_API_SETTINGS", true);
            _showFunctionSettings = EditorPrefs.GetBool("LLM_SHOW_FUNC_SETTINGS", true);
            RefreshLocaleOptions();

            // 检测到资产刷新后，发送系统通知让 LLM 感知环境已更新
            if (SessionState.GetBool("ASSET_REFRESH", false))
            {
                SessionState.EraseBool("ASSET_REFRESH");
                _presenter.SendMessageToLLM("user",
                    "[系统通知] 代码编译且资产刷新已完成，运行环境已更新。除非你有工作未完成，否则必须停止本轮对话并询问用户是否继续。不要编造任务，以之前的发言为准。");
            }
        }

        private void OnDisable()
        {
            bool api = _apiFoldout != null ? _apiFoldout.value : _showApiSettings;
            bool func = _functionFoldout != null ? _functionFoldout.value : _showFunctionSettings;
            EditorPrefs.SetBool("LLM_SHOW_API_SETTINGS", api);
            EditorPrefs.SetBool("LLM_SHOW_FUNC_SETTINGS", func);
            _presenter?.Dispose();
            _presenter = null;
        }

        private void CreateGUI()
        {
            rootVisualElement.Clear();
            rootVisualElement.style.flexGrow = 1f;

            rootVisualElement.Add(BuildSettingsArea());
            rootVisualElement.Add(BuildErrorBanner());

            var chatHeader = new Label { text = LocalizationManager.Tr("chat_history") };
            chatHeader.name = "chat-header";
            chatHeader.style.unityFontStyleAndWeight = FontStyle.Bold;
            chatHeader.style.marginTop = 6f;
            chatHeader.style.marginBottom = 4f;
            chatHeader.style.flexShrink = 0f;
            rootVisualElement.Add(chatHeader);

            _chatScroll = new ScrollView(ScrollViewMode.Vertical);
            _chatScroll.style.flexGrow = 1f;
            _chatScroll.style.flexShrink = 1f;
            _chatScroll.verticalScroller.valueChanged += OnVerticalScrollChanged;
            _messagesContainer = new VisualElement();
            _chatScroll.Add(_messagesContainer);
            rootVisualElement.Add(_chatScroll);

            rootVisualElement.Add(BuildBottomPanel());

            // 光标闪烁通过调度器驱动，只更新流式消息的 Label
            rootVisualElement.schedule.Execute(() => OnBlinkTick()).Every(500);

            RefreshAll();
        }

        private void RefreshAll()
        {
            if (_presenter == null || _messagesContainer == null) return;

            CachePresenterData();
            RefreshErrorBanner();
            RefreshMessages();
            RefreshTokenStats();
            RefreshRequestState();
        }

        private void CachePresenterData()
        {
            _cachedLastError = _presenter.LastError;
            _cachedIsRequesting = _presenter.IsRequesting;
            _cachedLastTotalTokens = _presenter.LastTotalTokens;
            _cachedLastPromptTokens = _presenter.LastPromptTokens;
            _cachedLastCompletionTokens = _presenter.LastCompletionTokens;
            _cachedLastCacheHitTokens = _presenter.LastCacheHitTokens;
            _cachedLastCacheMissTokens = _presenter.LastCacheMissTokens;
        }

        private void RefreshLocaleOptions()
        {
            var locales = LocalizationManager.AvailableLocales;
            _localeOptions = locales.Select(l =>
            {
                string currentLocale = l;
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

        // ---- 设置区域 ----

        private VisualElement BuildSettingsArea()
        {
            var container = new VisualElement();
            container.style.flexShrink = 0f;

            _apiFoldout = new Foldout { text = LocalizationManager.Tr("api_settings"), value = _showApiSettings };
            _apiFoldout.RegisterValueChangedCallback(evt => _showApiSettings = evt.newValue);

            _apiFormatField = new DropdownField { label = LocalizationManager.Tr("api_format") };
            _apiFormatField.choices = new List<string> { "Chat Completions", "Responses" };
            _apiFormatField.index = _uiConfig.ApiFormat == APIFormat.Responses ? 1 : 0;
            _apiFormatField.style.marginLeft = 10f;
            _apiFormatField.style.marginBottom = 2f;
            AlignFieldLabelWidth(_apiFormatField);
            _apiFormatField.RegisterValueChangedCallback(evt =>
            {
                _uiConfig.ApiFormat = evt.newValue == "Responses" ? APIFormat.Responses : APIFormat.ChatCompletions;
                _presenter.ApplyConfig(_uiConfig);
            });

            _apiUrlField = new TextField { label = LocalizationManager.Tr("api_url"), value = _uiConfig.ApiUrl };
            _apiUrlField.style.marginLeft = 10f;
            _apiUrlField.style.marginBottom = 2f;
            AlignFieldLabelWidth(_apiUrlField);
            _apiUrlField.RegisterValueChangedCallback(evt =>
            {
                _uiConfig.ApiUrl = evt.newValue;
                _presenter.ApplyConfig(_uiConfig);
            });

            _apiKeyField = new TextField
            {
                label = LocalizationManager.Tr("api_key"),
                value = _uiConfig.ApiKey,
                isPasswordField = true
            };
            _apiKeyField.style.marginLeft = 10f;
            _apiKeyField.style.marginBottom = 2f;
            AlignFieldLabelWidth(_apiKeyField);
            _apiKeyField.RegisterValueChangedCallback(evt =>
            {
                _uiConfig.ApiKey = evt.newValue;
                _presenter.ApplyConfig(_uiConfig);
            });

            _modelNameField = new TextField { label = LocalizationManager.Tr("model_name"), value = _uiConfig.ModelName };
            _modelNameField.style.marginLeft = 10f;
            _modelNameField.style.marginBottom = 2f;
            AlignFieldLabelWidth(_modelNameField);
            _modelNameField.RegisterValueChangedCallback(evt =>
            {
                _uiConfig.ModelName = evt.newValue;
                _presenter.ApplyConfig(_uiConfig);
            });

            _contextLengthField = new IntegerField
            {
                label = LocalizationManager.Tr("context_length"),
                value = _uiConfig.ContextLength
            };
            _contextLengthField.style.marginLeft = 10f;
            _contextLengthField.style.marginBottom = 2f;
            AlignFieldLabelWidth(_contextLengthField);
            _contextLengthField.RegisterValueChangedCallback(evt =>
            {
                _uiConfig.ContextLength = Mathf.Max(1, evt.newValue);
                _presenter.ApplyConfig(_uiConfig);
            });

            _apiFoldout.Add(_apiFormatField);
            _apiFoldout.Add(_apiUrlField);
            _apiFoldout.Add(_apiKeyField);
            _apiFoldout.Add(_modelNameField);
            _apiFoldout.Add(_contextLengthField);

            _functionFoldout = new Foldout { text = LocalizationManager.Tr("fn_settings"), value = _showFunctionSettings };
            _functionFoldout.RegisterValueChangedCallback(evt => _showFunctionSettings = evt.newValue);

            _streamToggle = new Toggle { label = LocalizationManager.Tr("enable_stream"), value = _uiConfig.EnableStream };
            _streamToggle.style.marginLeft = 10f;
            _streamToggle.style.marginBottom = 2f;
            AlignFieldLabelWidth(_streamToggle);
            _streamToggle.RegisterValueChangedCallback(evt =>
            {
                _uiConfig.EnableStream = evt.newValue;
                _presenter.ApplyConfig(_uiConfig);
            });

            _thinkingToggle = new Toggle
            {
                label = LocalizationManager.Tr("enable_thinking"),
                value = _uiConfig.EnableThinking
            };
            _thinkingToggle.style.marginLeft = 10f;
            _thinkingToggle.style.marginBottom = 2f;
            AlignFieldLabelWidth(_thinkingToggle);
            _thinkingToggle.RegisterValueChangedCallback(evt =>
            {
                _uiConfig.EnableThinking = evt.newValue;
                _presenter.ApplyConfig(_uiConfig);
            });

            _effortField = new DropdownField { label = LocalizationManager.Tr("reasoning_effort") };
            _effortField.choices = new List<string>(Enum.GetNames(typeof(ReasoningEffort)));
            _effortField.index = (int)_uiConfig.ReasoningEffort;
            _effortField.style.marginLeft = 10f;
            _effortField.style.marginBottom = 2f;
            AlignFieldLabelWidth(_effortField);
            _effortField.RegisterValueChangedCallback(evt =>
            {
                int value = _effortField.choices.IndexOf(evt.newValue);
                if (value >= 0)
                {
                    _uiConfig.ReasoningEffort = (ReasoningEffort)value;
                    _presenter.ApplyConfig(_uiConfig);
                }
            });

            _maxToolCallsField = new IntegerField
            {
                label = LocalizationManager.Tr("max_tool_calls"),
                value = _uiConfig.MaxToolCallTimes
            };
            _maxToolCallsField.style.marginLeft = 10f;
            _maxToolCallsField.style.marginBottom = 2f;
            AlignFieldLabelWidth(_maxToolCallsField);
            _maxToolCallsField.RegisterValueChangedCallback(evt =>
            {
                _uiConfig.MaxToolCallTimes = Mathf.Max(1, evt.newValue);
                _presenter.ApplyConfig(_uiConfig);
            });

            var actionRow = new VisualElement();
            actionRow.style.flexDirection = FlexDirection.Row;
            actionRow.style.alignItems = Align.Center;
            actionRow.style.marginLeft = 10f;
            actionRow.style.marginTop = 4f;

            _localeField = new DropdownField { label = LocalizationManager.Tr("language_setting") };
            _localeField.choices = _localeOptions.ToList();
            _localeField.index = Mathf.Clamp(_selectedLocaleIndex, 0, Mathf.Max(0, _localeOptions.Length - 1));
            _localeField.style.flexGrow = 1f;
            AlignFieldLabelWidth(_localeField);
            _localeField.RegisterValueChangedCallback(evt => ApplyLocaleByChoice(evt.newValue));

            _toolSettingsButton = new Button(() => ToolsSettingsWindow.ShowWindow())
            {
                text = LocalizationManager.Tr("btn_tool_settings")
            };
            _toolSettingsButton.style.width = 130f;
            _toolSettingsButton.style.height = 24f;
            _toolSettingsButton.style.marginLeft = 8f;

            actionRow.Add(_localeField);
            actionRow.Add(_toolSettingsButton);

            _functionFoldout.Add(_streamToggle);
            _functionFoldout.Add(_thinkingToggle);
            _functionFoldout.Add(_effortField);
            _functionFoldout.Add(_maxToolCallsField);
            _functionFoldout.Add(actionRow);

            container.Add(_apiFoldout);
            container.Add(_functionFoldout);
            return container;
        }

        private static void AlignFieldLabelWidth(VisualElement field, float width = 110f)
        {
            var label = field.Q<Label>(className: "unity-base-field__label");
            if (label != null)
            {
                label.style.minWidth = width;
                label.style.maxWidth = width;
            }
        }

        // ---- 错误横幅 ----

        private VisualElement BuildErrorBanner()
        {
            _errorBanner = new VisualElement();
            _errorBanner.style.flexDirection = FlexDirection.Row;
            _errorBanner.style.alignItems = Align.Center;
            _errorBanner.style.backgroundColor = new Color(0.45f, 0.08f, 0.06f, 0.35f);
            _errorBanner.style.borderTopWidth = 1f;
            _errorBanner.style.borderBottomWidth = 1f;
            _errorBanner.style.borderTopColor = new Color(0.85f, 0.25f, 0.2f, 0.8f);
            _errorBanner.style.borderBottomColor = new Color(0.85f, 0.25f, 0.2f, 0.8f);
            _errorBanner.style.paddingTop = 4f;
            _errorBanner.style.paddingBottom = 4f;
            _errorBanner.style.paddingLeft = 8f;
            _errorBanner.style.paddingRight = 8f;
            _errorBanner.style.flexShrink = 0f;
            _errorBanner.style.display = DisplayStyle.None;

            _errorLabel = new Label();
            _errorLabel.style.flexGrow = 1f;
            _errorLabel.style.whiteSpace = WhiteSpace.Normal;
            _errorLabel.style.color = new Color(1f, 0.65f, 0.6f, 1f);
            _errorBanner.Add(_errorLabel);

            var closeButton = new Button(() => _presenter?.ClearError()) { text = "X" };
            closeButton.style.width = 24f;
            closeButton.style.height = 22f;
            _errorBanner.Add(closeButton);

            return _errorBanner;
        }

        private void RefreshErrorBanner()
        {
            bool hasError = !string.IsNullOrEmpty(_cachedLastError);
            _errorBanner.style.display = hasError ? DisplayStyle.Flex : DisplayStyle.None;
            if (hasError) _errorLabel.text = _cachedLastError;
        }

        // ---- 聊天历史 ----

        private void RefreshMessages()
        {
            var messages = _presenter.GetMessageSnapshot();

            if (messages.Count != _cachedMessages.Count || messages.Count != _messageElements.Count)
            {
                RebuildAllMessages(messages);
            }
            else
            {
                // 数量未变时只重建内容发生变化的消息，避免整段历史重绘
                for (int i = 0; i < messages.Count; i++)
                {
                    if (!MessagesEqual(_cachedMessages[i], messages[i]))
                        PopulateMessageElement(_messageElements[i], i, messages, messages[i]);
                }
            }

            _cachedMessages = messages;
            if (_autoScroll) ScheduleScrollToBottom();
        }

        private void RebuildAllMessages(List<Message> messages)
        {
            _messagesContainer.Clear();
            _messageElements.Clear();
            _streamingCursorLabel = null;
            _streamingCursorMode = StreamingCursorMode.None;

            for (int i = 0; i < messages.Count; i++)
            {
                var element = new VisualElement();
                PopulateMessageElement(element, i, messages, messages[i]);
                _messagesContainer.Add(element);
                _messageElements.Add(element);
            }
        }

        private void PopulateMessageElement(VisualElement element, int index, List<Message> messages, Message msg)
        {
            element.Clear();
            element.style.marginBottom = 8f;
            element.style.flexShrink = 0f;

            if (msg.role == "user")
            {
                var label = new Label();
                label.style.whiteSpace = WhiteSpace.Normal;
                label.style.color = EditorGUIUtility.isProSkin
                    ? new Color(0.55f, 0.85f, 1f, 1f)
                    : new Color(0f, 0.25f, 0.55f, 1f);
                label.text = $"{LocalizationManager.Tr("label_you")}: {msg.content}";
                label.selection.isSelectable = true;
                element.Add(label);
            }
            else if (msg.role == "assistant")
            {
                PopulateAssistant(element, index, messages, msg);
            }
            else if (msg.role == "tool")
            {
                PopulateTool(element, msg);
            }
        }

        private void PopulateAssistant(VisualElement element, int index, List<Message> messages, Message msg)
        {
            bool isLast = index == messages.Count - 1;
            bool hasReasoning = !string.IsNullOrEmpty(msg.reasoning_content);
            bool isReasoningNow = _cachedIsRequesting
                && string.IsNullOrEmpty(msg.content)
                && isLast
                && _uiConfig != null
                && _uiConfig.EnableThinking;

            if (hasReasoning || isReasoningNow)
            {
                if (!_reasoningFoldoutStates.ContainsKey(index))
                    _reasoningFoldoutStates[index] = false;

                // 思考中自动展开，思考完成后自动折叠一次
                if (isLast && _cachedIsRequesting && isReasoningNow)
                {
                    if (!_autoCollapsedMessages.Contains(index))
                        _reasoningFoldoutStates[index] = true;
                }
                else if (!_autoCollapsedMessages.Contains(index))
                {
                    _reasoningFoldoutStates[index] = false;
                    _autoCollapsedMessages.Add(index);
                }

                Color reasoningColor = EditorGUIUtility.isProSkin
                    ? new Color(0.75f, 0.75f, 0.75f, 1f)
                    : new Color(0.4f, 0.4f, 0.4f, 1f);

                var reasoningFoldout = new Foldout
                {
                    name = ReasoningFoldoutName,
                    text = isReasoningNow ? LocalizationManager.Tr("thinking") : LocalizationManager.Tr("thought"),
                    value = _reasoningFoldoutStates[index]
                };
                reasoningFoldout.style.color = reasoningColor;

                int capturedIndex = index;
                reasoningFoldout.RegisterValueChangedCallback(evt =>
                    _reasoningFoldoutStates[capturedIndex] = evt.newValue);

                var body = new VisualElement();
                body.style.marginLeft = 12f;
                body.Add(MarkdownVisualElementBuilder.Build(msg.reasoning_content ?? ""));

                if (isReasoningNow)
                {
                    var cursor = new Label { name = CursorLabelName };
                    cursor.style.whiteSpace = WhiteSpace.Normal;
                    cursor.style.color = reasoningColor;
                    cursor.text = _cursorVisible ? "\u258d \n" : "\n";
                    body.Add(cursor);
                    _streamingCursorLabel = cursor;
                    _streamingCursorMode = StreamingCursorMode.Block;
                }

                reasoningFoldout.Add(body);
                element.Add(reasoningFoldout);
            }

            bool hasContent = !string.IsNullOrEmpty(msg.content);
            bool isWaitingForContent = isLast && _cachedIsRequesting && !isReasoningNow;

            if (hasContent || isWaitingForContent)
            {
                var header = new Label { text = $"{LocalizationManager.Tr("label_ai")}:" };
                header.style.unityFontStyleAndWeight = FontStyle.Bold;
                header.style.marginTop = 2f;
                element.Add(header);

                var body = new VisualElement { name = ContentBodyName };
                if (hasContent)
                    body.Add(MarkdownVisualElementBuilder.Build(msg.content));
                element.Add(body);

                if (isWaitingForContent)
                {
                    var cursor = new Label { name = CursorLabelName };
                    cursor.style.whiteSpace = WhiteSpace.Normal;
                    cursor.style.color = EditorGUIUtility.isProSkin
                        ? new Color(0.92f, 0.92f, 0.92f, 1f)
                        : new Color(0.15f, 0.15f, 0.15f, 1f);
                    cursor.text = hasContent
                        ? (_cursorVisible ? "\u258d" : "")
                        : (_cursorVisible ? "..." : " ..");
                    element.Add(cursor);
                    _streamingCursorLabel = cursor;
                    _streamingCursorMode = hasContent ? StreamingCursorMode.Block : StreamingCursorMode.Dots;
                }
            }
        }

        private void PopulateTool(VisualElement element, Message msg)
        {
            string displayContent = msg.content;
            bool isSuccess = false;
            bool isParsedJson = false;

            if (!string.IsNullOrEmpty(msg.content))
            {
                try
                {
                    var resultJson = JObject.Parse(msg.content);
                    if (resultJson["state"] != null)
                    {
                        isSuccess = resultJson["state"].ToString() == "success";
                        isParsedJson = true;
                        displayContent = resultJson["content"]?.ToString() ?? "";
                    }
                }
                catch
                {
                    // 非 JSON 结果走普通工具消息分支
                }
            }

            string contentHash = msg.content != null ? msg.content.GetHashCode().ToString() : "null";
            string toolKey = $"{msg.name}_{contentHash}";
            if (!_toolResultFoldoutStates.ContainsKey(toolKey))
                _toolResultFoldoutStates[toolKey] = false;

            string foldoutLabel;
            Color foldoutColor;
            string bodyText;

            if (isParsedJson)
            {
                string prefix = isSuccess
                    ? LocalizationManager.Tr("tool_success_prefix")
                    : LocalizationManager.Tr("tool_fail_prefix");
                foldoutLabel = $"{prefix} {msg.name}";
                foldoutColor = isSuccess
                    ? new Color(0.2f, 0.85f, 0.3f, 1f)
                    : new Color(0.95f, 0.3f, 0.25f, 1f);
                bodyText = displayContent;
            }
            else
            {
                foldoutLabel = $"[Tool] {msg.name}";
                foldoutColor = new Color(0.95f, 0.8f, 0.2f, 1f);
                bodyText = msg.content;
            }

            var foldout = new Foldout { text = foldoutLabel, value = _toolResultFoldoutStates[toolKey] };
            foldout.style.color = foldoutColor;
            string capturedKey = toolKey;
            foldout.RegisterValueChangedCallback(evt => _toolResultFoldoutStates[capturedKey] = evt.newValue);

            var body = new VisualElement();
            body.style.marginLeft = 12f;
            body.Add(MarkdownVisualElementBuilder.Build(bodyText));
            foldout.Add(body);
            element.Add(foldout);
        }

        private static bool MessagesEqual(Message a, Message b)
        {
            if (a == null || b == null) return a == b;
            return a.role == b.role
                && a.content == b.content
                && a.reasoning_content == b.reasoning_content
                && a.name == b.name
                && a.tool_call_id == b.tool_call_id;
        }

        // ---- 底部输入区 ----

        private VisualElement BuildBottomPanel()
        {
            var panel = new VisualElement();
            panel.style.borderTopWidth = 1f;
            panel.style.borderTopColor = new Color(0.35f, 0.35f, 0.35f, 0.6f);
            panel.style.paddingTop = 6f;
            panel.style.paddingBottom = 6f;
            panel.style.paddingLeft = 6f;
            panel.style.paddingRight = 6f;
            panel.style.flexShrink = 0f;

            var statsRow = new VisualElement();
            statsRow.style.flexDirection = FlexDirection.Row;
            statsRow.style.alignItems = Align.Center;

            _contextLabel = new Label();
            _contextLabel.style.flexGrow = 1f;
            _contextLabel.style.color = Color.gray;
            _contextLabel.style.whiteSpace = WhiteSpace.Normal;

            _tokenStatsLabel = new Label();
            _tokenStatsLabel.style.color = Color.gray;
            _tokenStatsLabel.style.marginLeft = 6f;
            _tokenStatsLabel.style.whiteSpace = WhiteSpace.Normal;

            statsRow.Add(_contextLabel);
            statsRow.Add(_tokenStatsLabel);
            panel.Add(statsRow);

            _progressTrack = new VisualElement();
            _progressTrack.style.height = 6f;
            _progressTrack.style.marginTop = 4f;
            _progressTrack.style.marginBottom = 4f;
            _progressTrack.style.backgroundColor = new Color(0.12f, 0.12f, 0.12f, 1f);
            _progressTrack.style.display = DisplayStyle.None;

            _progressFill = new VisualElement();
            _progressFill.style.height = 6f;
            _progressFill.style.width = 0f;
            _progressFill.style.backgroundColor = new Color(0.2f, 0.8f, 0.3f, 1f);
            _progressTrack.Add(_progressFill);
            panel.Add(_progressTrack);

            _inputField = new TextField { multiline = true };
            _inputField.style.minHeight = 50f;
            _inputField.style.maxHeight = 120f;
            _inputField.style.marginTop = 4f;
            _inputField.style.whiteSpace = WhiteSpace.Normal;
            _inputField.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Return && (evt.ctrlKey || evt.shiftKey))
                {
                    SendMessage();
                    evt.StopPropagation();
                }
            });
            panel.Add(_inputField);

            var buttonRow = new VisualElement();
            buttonRow.style.flexDirection = FlexDirection.Row;
            buttonRow.style.marginTop = 6f;

            _sendButton = new Button(SendMessage) { text = LocalizationManager.Tr("btn_send") };
            _sendButton.style.flexGrow = 1f;
            _sendButton.style.height = 28f;
            _sendButton.style.marginRight = 4f;

            _stopButton = new Button(StopRequest) { text = LocalizationManager.Tr("btn_stop") };
            _stopButton.style.flexGrow = 1f;
            _stopButton.style.height = 28f;
            _stopButton.style.marginRight = 4f;
            _stopButton.style.display = DisplayStyle.None;
            _stopButton.style.color = new StyleColor(new Color(1.0f, 1.0f, 1.0f));
            _stopButton.style.backgroundColor = new Color(0.75f, 0.2f, 0.2f, 1f); // 警示红背景
            _stopButton.style.color = Color.white;                                 // 白色文字
            _stopButton.style.unityFontStyleAndWeight = FontStyle.Bold;            // 粗体加粗
            _stopButton.style.borderTopColor = new Color(0.9f, 0.3f, 0.3f, 1f);   // 边框高亮红
            _stopButton.style.borderBottomColor = new Color(0.6f, 0.15f, 0.15f, 1f);
            _stopButton.style.borderLeftColor = new Color(0.9f, 0.3f, 0.3f, 1f);
            _stopButton.style.borderRightColor = new Color(0.6f, 0.15f, 0.15f, 1f);

            _clearButton = new Button(ClearContext) { text = LocalizationManager.Tr("btn_clear") };
            _clearButton.style.width = 90f;
            _clearButton.style.height = 28f;

            buttonRow.Add(_sendButton);
            buttonRow.Add(_stopButton);
            buttonRow.Add(_clearButton);
            panel.Add(buttonRow);

            _requestHint = new HelpBox(LocalizationManager.Tr("hint_requesting"), HelpBoxMessageType.Info);
            _requestHint.style.marginTop = 6f;
            _requestHint.style.display = DisplayStyle.None;
            panel.Add(_requestHint);

            return panel;
        }

        private void RefreshTokenStats()
        {
            if (_uiConfig == null) return;

            int ctxTotal = _uiConfig.ContextLength;
            if (_cachedLastTotalTokens > 0 && ctxTotal > 0)
            {
                float ratio = Mathf.Clamp01((float)_cachedLastTotalTokens / ctxTotal);
                _contextLabel.text =
                    $"{LocalizationManager.Tr("ctx_label")}: {_cachedLastTotalTokens:N0} / {ctxTotal:N0} tokens ({ratio * 100:F1}%)";

                int cacheTotal = _cachedLastCacheHitTokens + _cachedLastCacheMissTokens;
                float hitRate = cacheTotal > 0 ? ((float)_cachedLastCacheHitTokens / cacheTotal) * 100f : 0f;
                _tokenStatsLabel.text =
                    $"{LocalizationManager.Tr("ctx_output")}: {_cachedLastCompletionTokens:N0} | " +
                    $"{LocalizationManager.Tr("ctx_cache_hit")}: {_cachedLastCacheHitTokens:N0} | " +
                    $"{LocalizationManager.Tr("ctx_cache_miss")}: {_cachedLastCacheMissTokens:N0} | " +
                    $"{LocalizationManager.Tr("ctx_hit_rate")}: {hitRate:F1}%";

                _progressTrack.style.display = DisplayStyle.Flex;
                Color fillColor = ratio < 0.7f
                    ? new Color(0.2f, 0.8f, 0.3f, 1f)
                    : ratio < 0.9f
                        ? new Color(0.9f, 0.7f, 0.1f, 1f)
                        : new Color(0.9f, 0.2f, 0.2f, 1f);
                _progressFill.style.width = new Length(ratio * 100f, LengthUnit.Percent);
                _progressFill.style.backgroundColor = fillColor;
            }
            else
            {
                _contextLabel.text = LocalizationManager.Tr("ctx_no_info");
                _tokenStatsLabel.text = "";
                _progressTrack.style.display = DisplayStyle.None;
            }
        }

        private void RefreshRequestState()
        {
            bool requesting = _cachedIsRequesting;

            _inputField.SetEnabled(!requesting);
            _apiFoldout.SetEnabled(!requesting);
            _functionFoldout.SetEnabled(!requesting);

            _sendButton.style.display = requesting ? DisplayStyle.None : DisplayStyle.Flex;
            _stopButton.style.display = requesting ? DisplayStyle.Flex : DisplayStyle.None;
            _clearButton.SetEnabled(!requesting);
            _requestHint.style.display = requesting ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void SendMessage()
        {
            if (_presenter == null) return;

            string text = _inputField.value;
            if (string.IsNullOrWhiteSpace(text)) return;

            _inputField.value = "";
            _presenter.SendMessageToLLM("user", text);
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

            _presenter.ClearContext();
            _toolResultFoldoutStates.Clear();
            _reasoningFoldoutStates.Clear();
            _autoCollapsedMessages.Clear();
            _cachedMessages.Clear();
            RefreshAll();
        }

        // ---- 语言切换 ----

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
            _modelNameField.label = LocalizationManager.Tr("model_name");
            _contextLengthField.label = LocalizationManager.Tr("context_length");
            _streamToggle.label = LocalizationManager.Tr("enable_stream");
            _thinkingToggle.label = LocalizationManager.Tr("enable_thinking");
            _effortField.label = LocalizationManager.Tr("reasoning_effort");
            _maxToolCallsField.label = LocalizationManager.Tr("max_tool_calls");
            _toolSettingsButton.text = LocalizationManager.Tr("btn_tool_settings");
            _localeField.label = LocalizationManager.Tr("language_setting");

            var chatHeader = rootVisualElement.Q<Label>("chat-header");
            if (chatHeader != null) chatHeader.text = LocalizationManager.Tr("chat_history");

            _sendButton.text = LocalizationManager.Tr("btn_send");
            _stopButton.text = LocalizationManager.Tr("btn_stop");
            _clearButton.text = LocalizationManager.Tr("btn_clear");
            _requestHint.text = LocalizationManager.Tr("hint_requesting");

            // 历史消息中的角色标签、foldout 标题等需要重新按新语言生成
            _cachedMessages.Clear();
            RefreshMessages();
            RefreshTokenStats();
            RefreshRequestState();
            RefreshErrorBanner();
        }

        // ---- 光标闪烁与滚动 ----

        private void OnBlinkTick()
        {
            if (_presenter == null || !_presenter.IsRequesting) return;

            _cursorVisible = !_cursorVisible;

            if (_streamingCursorLabel == null || _streamingCursorLabel.parent == null)
            {
                _streamingCursorLabel = null;
                _streamingCursorMode = StreamingCursorMode.None;
                return;
            }

            if (_streamingCursorMode == StreamingCursorMode.Block)
                _streamingCursorLabel.text = _cursorVisible ? "\u258d \n" : "\n";
            else if (_streamingCursorMode == StreamingCursorMode.Dots)
                _streamingCursorLabel.text = _cursorVisible ? "..." : " ..";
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