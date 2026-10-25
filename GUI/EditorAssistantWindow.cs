using System;
using System.Collections.Generic;
using System.IO;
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

        private List<MessageItemViewModel> _cachedViewModels = new List<MessageItemViewModel>();
        private readonly List<VisualElement> _messageElements = new List<VisualElement>();

        private bool _autoScroll = true;
        private bool _isProgrammaticScroll;
        private bool _uiReady = false;

        private ScrollView _chatScroll;
        private VisualElement _messagesContainer;
        private VisualElement _errorBanner;
        private Label _errorLabel;
        private Button _settingsButton;
        private Label _contextLabel;
        private Label _tokenStatsLabel;
        private VisualElement _progressTrack;
        private VisualElement _progressFill;
        private ScrollView _imageScrollView;
        private readonly List<PendingThumbnail> _thumbnails = new List<PendingThumbnail>();

        /// <summary>待发送图片的缩略图：记录文件路径、控件与纹理，便于单独移除并销毁纹理。</summary>
        private class PendingThumbnail
        {
            public string Path;
            public VisualElement Root;
            public Texture2D Texture;
        }

        private VisualElement _buttonPanel;
        private TextField _inputField;
        private Button _sendButton;
        private Button _stopButton;
        private Button _uploadButton;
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

                if (SessionState.GetBool("ASSET_REFRESH", false))
                {
                    SessionState.EraseBool("ASSET_REFRESH");
                    _presenter.SendUserMessage(
                        LocalizationManager.Tr("sys_notice_asset_refreshed", "[系统通知] 代码编译且资产刷新已完成，运行环境已更新。除非你有工作未完成，否则必须停止本轮对话并询问用户是否继续。不要编造任务，以之前的发言为准。"));
                }
                _presenter.UpdateMCPServerState(EditorPrefs.GetBool("MCP_SERVER_ENABLE", false), EditorPrefs.GetInt("MCP_SERVER_PORT", 8080), EditorPrefs.GetBool("MCP_AUTO_APPROVE", false));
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
            ClearThumbnails();
            _presenter?.Dispose();
            _presenter = null;
            SettingsWindow.CloseWindow();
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
                _settingsButton = rootVisualElement.Q<Button>("SettingsButton");

                _errorBanner = rootVisualElement.Q<VisualElement>("ErrorBanner");
                _errorLabel = rootVisualElement.Q<Label>("ErrorLabel");
                var errorCloseButton = rootVisualElement.Q<Button>("ErrorCloseButton");

                _chatScroll = rootVisualElement.Q<ScrollView>("ChatScroll");
                _messagesContainer = rootVisualElement.Q<VisualElement>("MessagesContainer");

                _contextLabel = rootVisualElement.Q<Label>("ContextLabel");
                _tokenStatsLabel = rootVisualElement.Q<Label>("TokenStatsLabel");
                _progressTrack = rootVisualElement.Q<VisualElement>("ProgressTrack");
                _progressFill = rootVisualElement.Q<VisualElement>("ProgressFill");
                _buttonPanel = rootVisualElement.Q<VisualElement>("ButtonPanel");
                _imageScrollView = rootVisualElement.Q<ScrollView>("ImageScrollView");
                _inputField = rootVisualElement.Q<TextField>("InputField");
                _sendButton = rootVisualElement.Q<Button>("SendButton");
                _stopButton = rootVisualElement.Q<Button>("StopButton");
                _uploadButton = rootVisualElement.Q<Button>("UploadButton");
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
            UpdateUploadButtonVisibility();

            if (_settingsButton != null)
            {
                _settingsButton.clicked += () => SettingsWindow.ShowWindow(this, _presenter);
            }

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
            _uploadButton.clicked += UploadImage;
            _clearButton.clicked += ClearContext;
        }

        /// <summary>
        /// 同步「上传图片」按钮的显隐：未开启图片输入时隐藏，避免出现点了没反应的按钮。
        /// </summary>
        private void UpdateUploadButtonVisibility()
        {
            if (_uploadButton == null) return;

            bool isEnabled = _uiConfig != null && _uiConfig.EnableImageInput;
            _uploadButton.style.display = isEnabled ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // ================= IEditorAssistantView 接口实现 =================

        public void SetRequsetState(bool isRequesting)
        {
            if (!_uiReady) return;
            _inputField.SetEnabled(!isRequesting);
            _settingsButton?.SetEnabled(!isRequesting);

            _sendButton.style.display = isRequesting ? DisplayStyle.None : DisplayStyle.Flex;
            _stopButton.style.display = isRequesting ? DisplayStyle.Flex : DisplayStyle.None;
            _uploadButton.SetEnabled(!isRequesting);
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

        /// <summary>
        /// 发送输入框内容（可以只带图片，也可以只有文字）。
        /// 只有 Presenter 确认消息真的发出去了才清空缩略图，避免发送失败时图片被误清。
        /// </summary>
        private void SendMessage()
        {
            if (_presenter == null) return;

            string text = _inputField.value;
            bool hasImage = _uiConfig.EnableImageInput && _presenter.HasPendingImages;
            if (string.IsNullOrWhiteSpace(text) && !hasImage) return;

            _inputField.value = "";
            if (_presenter.SendUserMessage(text))
            {
                ClearThumbnails();
            }
        }

        private void StopRequest()
        {
            _presenter?.CancelRequest();
            _inputField.Focus();
        }

        /// <summary>缩略图边长（像素）。</summary>
        private const float ThumbnailSize = 48f;

        private void UploadImage()
        {
            if (_presenter == null || _uiConfig == null || !_uiConfig.EnableImageInput) return;

            string path = EditorUtility.OpenFilePanelWithFilters(
                LocalizationManager.Tr("dialog_upload_image_title", "选择图片"), "",
                new string[] { "Image files", "png,jpg,jpeg,gif,webp" });
            if (string.IsNullOrEmpty(path)) return;

            if (!_presenter.AddImage(path))
            {
                Debug.LogWarning($"无法添加图片（文件不存在或格式不支持）: {path}");
                return;
            }

            AddThumbnail(path);
        }

        /// <summary>
        /// 为待发送图片添加缩略图，右上角带移除按钮。纹理由本窗口负责销毁，避免反复选图造成泄漏。
        /// </summary>
        private void AddThumbnail(string path)
        {
            if (_imageScrollView == null) return;

            // 纹理由本窗口自己创建，所以也必须由本窗口在移除/清空时 DestroyImmediate，
            // 否则反复选图会持续泄漏（给 2x2 只是初始值，LoadImage 会按图片实际尺寸重建）
            Texture2D texture = new Texture2D(2, 2);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                UnityEngine.Object.DestroyImmediate(texture);
                Debug.LogWarning($"无法解析图片: {path}");
                return;
            }

            // 用一个固定尺寸的容器承载缩略图与删除按钮（按钮绝对定位叠在图片右上角）
            VisualElement root = new VisualElement();
            root.style.width = ThumbnailSize;
            root.style.height = ThumbnailSize;
            root.style.marginRight = 6f;
            root.style.flexShrink = 0f;

            Image thumbnail = new Image
            {
                // Image 控件必须显式赋值纹理，否则只占位、不绘制任何内容
                image = texture,
                scaleMode = ScaleMode.ScaleToFit,
                tooltip = Path.GetFileName(path)
            };
            thumbnail.style.position = Position.Absolute;
            thumbnail.style.left = 0f;
            thumbnail.style.top = 0f;
            thumbnail.style.width = ThumbnailSize;
            thumbnail.style.height = ThumbnailSize;
            thumbnail.style.backgroundColor = new Color(0f, 0f, 0f, 0.15f);

            Button removeButton = new Button(() => RemoveThumbnail(path))
            {
                text = "×",
                tooltip = LocalizationManager.Tr("btn_remove_image", "Remove image")
            };
            removeButton.style.position = Position.Absolute;
            removeButton.style.right = 0f;
            removeButton.style.top = 0f;
            removeButton.style.width = 16f;
            removeButton.style.height = 16f;
            removeButton.style.paddingLeft = 0f;
            removeButton.style.paddingRight = 0f;
            removeButton.style.paddingTop = 0f;
            removeButton.style.paddingBottom = 0f;
            removeButton.style.fontSize = 11f;
            removeButton.style.color = Color.white;
            removeButton.style.backgroundColor = new Color(0.85f, 0.25f, 0.2f, 0.9f);
            removeButton.style.borderTopLeftRadius = 3f;
            removeButton.style.borderTopRightRadius = 3f;
            removeButton.style.borderBottomLeftRadius = 3f;
            removeButton.style.borderBottomRightRadius = 3f;

            root.Add(thumbnail);
            root.Add(removeButton);
            _imageScrollView.Add(root);

            _thumbnails.Add(new PendingThumbnail { Path = path, Root = root, Texture = texture });
        }

        /// <summary>
        /// 移除单张待发送图片：同步清理 Presenter 中的待发送数据、缩略图节点与纹理。
        /// </summary>
        private void RemoveThumbnail(string path)
        {
            _presenter?.RemoveImage(path);

            for (int i = _thumbnails.Count - 1; i >= 0; i--)
            {
                if (_thumbnails[i].Path != path) continue;

                _thumbnails[i].Root?.RemoveFromHierarchy();
                if (_thumbnails[i].Texture != null) UnityEngine.Object.DestroyImmediate(_thumbnails[i].Texture);
                _thumbnails.RemoveAt(i);
            }
        }

        /// <summary>
        /// 清空缩略图区域并销毁纹理（发送成功、关闭图片输入、清空对话、窗口关闭时调用）。
        /// </summary>
        private void ClearThumbnails()
        {
            _imageScrollView?.Clear();

            foreach (var thumbnail in _thumbnails)
            {
                if (thumbnail.Texture != null) UnityEngine.Object.DestroyImmediate(thumbnail.Texture);
            }
            _thumbnails.Clear();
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
            ClearThumbnails();
            _presenter.ClearContext();
        }

        /// <summary>
        /// 设置窗口点击“确定”后由主窗口调用：同步配置、图片按钮与本地化文案。
        /// </summary>
        public void OnSettingsApplied()
        {
            if (_presenter == null) return;

            _uiConfig = _presenter.GetConfig();

            // 设置窗口里关闭图片输入时，主窗口要同步丢弃已选图片与待发送数据。
            if (_uiConfig != null && !_uiConfig.EnableImageInput)
            {
                ClearThumbnails();
                _presenter.ClearPendingImages();
            }

            UpdateUploadButtonVisibility();
            RefreshAllTexts();
        }

        private void RefreshAllTexts()
        {
            titleContent.text = LocalizationManager.Tr("window_title", "AI 助手");
            if (_settingsButton != null) _settingsButton.text = LocalizationManager.Tr("btn_settings", "设置");

            var chatHeader = rootVisualElement.Q<Label>("ChatHeader");
            if (chatHeader != null) chatHeader.text = LocalizationManager.Tr("chat_history");

            _sendButton.text = LocalizationManager.Tr("btn_send");
            _stopButton.text = LocalizationManager.Tr("btn_stop");
            _uploadButton.text = LocalizationManager.Tr("btn_upload");
            _clearButton.text = LocalizationManager.Tr("btn_clear");
            _requestHint.text = LocalizationManager.Tr("hint_requesting");

            _cachedViewModels.Clear();
            _presenter?.RefreshView();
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
