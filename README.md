# UnityEditorAIAssistant

在 Unity Editor 中调用大语言模型。模型可通过工具完成场景、游戏对象、组件和资产操作，也可处理动画、光照和画面检查。内置的本地 MCP Server 让外部 AI 客户端也能复用同一套工具。

这是一个个人项目，主要用于作者自己的 Unity 工作流，以及练习 AI Agent 与编辑器工具的集成：工具设计、主线程调度、操作确认、工具调用历史完整性、流式对话与 MCP 协议。

当前内置 68 个工具，支持流式回复、深度思考、图片输入、本地 MCP Server，以及简体中文和美式英文界面。

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Language](https://img.shields.io/badge/Language-C%23-178600)
![Unity](https://img.shields.io/badge/Unity-2021.3%2B-000000)

<!-- 演示：录制 60–90 秒 GIF 放到 docs/demo.gif 后，取消下一行的注释。 -->
<!-- ![演示](docs/demo.gif) -->

## 目录

- [功能](#功能)
- [环境要求](#环境要求)
- [安装](#安装)
- [首次配置](#首次配置)
- [使用](#使用)
- [MCP Server](#mcp-server)
- [架构与设计](#架构与设计)
- [图片输入](#图片输入)
- [网络搜索](#网络搜索)
- [内置工具](#内置工具)
- [添加自定义工具](#添加自定义工具)
- [已知限制](#已知限制)
- [开发与验证](#开发与验证)
- [相关项目](#相关项目)
- [常见问题](#常见问题)
- [许可证](#许可证)

## 功能

| 能力 | 当前实现 |
|---|---|
| 工具调用 | 内置 68 个工具，通过 `IToolProvider` 和 `TypeCache` 自动发现 |
| 对话 | 支持流式输出、深度思考、停止请求和 Markdown 渲染 |
| 多模态 | 可上传图片，也可由工具把截图或项目图片交给模型 |
| 编辑器操作 | 覆盖场景、游戏对象、组件、资产、材质、预制体和 ScriptableObject |
| 动画与光照 | 可查询和修改 Animator Controller，也可控制光照烘焙 |
| 外部接入 | 内置 Streamable HTTP MCP Server，可向其他 AI 客户端暴露全部工具 |
| 状态显示 | 显示上下文进度、Token 用量和缓存命中信息 |
| 安全控制 | 关键操作弹出确认框，常用对象修改支持 Unity Undo |
| 本地化 | 内置 `zh-CN` 和 `en-US` 两种界面语言 |

## 环境要求

- Unity 2021.3 LTS 或更高版本。当前仓库使用 Unity 6000.3.23f1。
- `com.unity.nuget.newtonsoft-json` 包。
- 可访问 Chat Completions 接口的模型服务。
- 使用图片功能时，所选模型必须支持视觉输入。

插件程序集只会在 Editor 平台编译，不会进入运行时构建。

## 安装

克隆或下载本仓库。

### 1. 安装 Newtonsoft.Json

打开 `Window > Package Manager`，点击左上角的 `+`，选择 `Add package by name` 对应的选项，输入：

```text
com.unity.nuget.newtonsoft-json
```

### 2. 复制插件目录

把插件目录放到项目的 `Assets/Editor/` 下。目录名保持 `UnityEditorAIAssistant`，内部结构保持不变。

```text
Assets/
└── Editor/
    └── UnityEditorAIAssistant/
        ├── Core/
        ├── GUI/
        ├── Localization/
        ├── Tool/
        └── UnityEditorAIAssistant.asmdef
```

目录缺少 UXML、USS 或程序集定义时，窗口可能无法加载或无法编译。

### 3. 打开窗口

等待 Unity 编译完成，然后选择：

```text
Tools > AI 游戏开发助手
```

窗口可以拖到编辑器侧边停靠。关闭窗口后，待发送图片会被清空，对话历史会保留。

## 首次配置

打开主窗口，点击「设置」。在「API 设置」和「功能设置」中填写以下内容。

| 字段 | 默认值 | 说明 |
|---|---|---|
| API URL | `https://api.deepseek.com/v1/chat/completions` | 可填完整端点，也可填到 `/v1`，插件会自动补全 |
| API Key | 空 | 以 Bearer Token 方式发送 |
| 模型名称 | `deepseek-v4-flash` | 必须与服务端支持的模型名一致 |
| 上下文长度 | `128000` | 仅用于计算 Token 进度条 |
| 支持图片输入 | 关闭 | 开启后才显示「上传图片」按钮 |
| 启动流式传输 | 开启 | 使用 SSE 增量显示回复 |
| 启用深度思考 | 开启 | 请求 `reasoning_content` 并显示思考过程 |
| 思考强度 | `High` | 可选 `Low`、`Medium`、`High`、`XHigh`、`Max` |
| 最大工具调用次数 | `10` | 单轮对话中连续调用工具的上限 |
| 语言设置 | 跟随当前语言 | 可切换简体中文和美式英文 |

插件按 Chat Completions 格式发送请求。请求还包含 `thinking`、`reasoning_effort`、`tools` 和 `stream` 字段。

默认配置适配 DeepSeek。接入其他服务前，请确认服务端接受这些字段。只替换 API URL 不一定兼容所有模型服务。

> DeepSeek 当前文档推荐模型名为 `deepseek-flash`，旧名 `deepseek-v4-flash` 仍可调用。
> 上下文长度按所接服务的要求调整；当前 DeepSeek 官方模型的上下文长度为 1M，默认 `128000` 只影响进度条显示。

配置点击「确定」后立即应用。API Key 和其他设置保存在 Unity `EditorPrefs` 中。项目内没有明文配置文件。

## 使用

在底部输入框描述任务，然后点击「发送」，或按 `Ctrl+Enter`、`Shift+Enter`。

```text
帮我创建一个测试场景：地面用 Plane，上面放 3 个不同颜色的球体，再把相机对准中心。
```

模型会先查询必要的对象和组件信息，再调用工具执行操作。部分工具会弹出确认框。

确认框中的「确认本轮所有操作」会让当前请求通过。后续工具调用不再逐个弹窗。

请求进行中，输入框、设置按钮和清空按钮会被禁用。点击「停止」会取消当前 HTTP 请求，并结束工具链。

### 对话历史

对话历史保存在：

```text
Library/LLM_Context.json
```

`Library` 通常不会进入版本库。图片会以 base64 保存在历史中，因此长对话可能占用较多磁盘空间和 Token。需要重新开始时，点击「清空对话」。

### 资产刷新

写入脚本或修改资产后，插件会等待当前工具链结束。随后统一执行 `AssetDatabase.Refresh()`。编译和刷新完成后，主窗口会向模型发送系统通知，避免模型在编译完成前继续操作旧环境。

请求期间插件会锁定程序集重载。请求结束或取消时解除锁定；一轮对话正常完成或窗口关闭时会保存历史。

## MCP Server

MCP Server 默认关闭。在设置窗口的 MCP 区域启用后，它在本地监听：

```text
http://127.0.0.1:8080/
```

外部 MCP 客户端可使用 Streamable HTTP 方式连接。不同客户端的配置字段不同，下面是支持 HTTP 传输的客户端常见的配置形式（字段名以客户端文档为准）：

```json
{
  "mcpServers": {
    "unity-ai-assistant": {
      "type": "http",
      "url": "http://127.0.0.1:8080/"
    }
  }
}
```

连接前确认 MCP Server 已启用、端口一致，并且客户端支持 Streamable HTTP 和 `2025-06-18` 协议版本。

| 项目 | 当前实现 |
|---|---|
| 协议版本 | `2025-06-18` |
| 方法 | `initialize`、`notifications/initialized`、`tools/list`、`tools/call`、`shutdown` |
| 工具范围 | 插件当前注册的全部工具 |
| 工具超时 | 30 秒 |
| 会话超时 | 10 分钟无活动后清理 |
| SSE | 支持 `GET` 和 `text/event-stream`，每 15 秒发送一次心跳 |
| CORS | 已启用跨域响应头（`Access-Control-Allow-Origin: *`） |
| 鉴权 | 暂无 |
| 自动批准 | 开启后，MCP 工具调用不再逐个弹出 Unity 确认框 |

> **安全提示**：当前 MCP Server 没有鉴权和来源校验，并允许跨域请求。开启自动批准后，能访问本机端口的程序都可以调用编辑器工具。请只在可信的本机环境使用；共享机器或不可信网络环境中不要启用自动批准。

端口被占用时，Unity Console 会输出错误。请修改端口，或关闭占用该端口的进程。窗口关闭、插件释放或程序集重载前，MCP Server 会停止监听。

## 架构与设计

插件使用 MVP 结构。View 负责 UI，Presenter 负责组装消息和协调状态，Core 负责模型请求、工具调度和持久化。

```text
用户输入
  -> EditorAssistantWindow
  -> EditorAssistantPresenter
  -> EditorAssistantCore
  -> LLMNetworkClient
  -> 解析 content、reasoning_content 和 tool_calls
  -> 执行工具并追加 tool 消息
  -> 继续请求，直到 finish_reason 为 stop
  -> 统一刷新资产并保存历史
```

外部 MCP 客户端的路径：

```text
外部 MCP 客户端
  -> POST /（Streamable HTTP）
  -> MCPServer：协议版本、JSON-RPC 与会话校验
  -> 工具调用队列
  -> EditorApplication.update 回到主线程执行
  -> 工具结果转换后返回
```

| 位置 | 职责 |
|---|---|
| `GUI/EditorAssistantWindow.cs` | 主窗口、消息渲染、输入、图片缩略图和 Token 进度 |
| `GUI/SettingsWindow.cs` | API、功能、搜索和 MCP 设置 |
| `Core/EditorAssistantPresenter.cs` | 连接 View 和 Core，组装多模态消息 |
| `Core/EditorAssistantCore.cs` | 请求循环、工具执行、历史持久化和刷新 |
| `Core/EditorAssistantNetworkClient.cs` | HTTP、SSE、端点补全和流式解析 |
| `Core/MCPServer.cs` | 本地 MCP Server、会话和工具映射 |
| `Core/LLMDataTypes.cs` | 消息、图片、工具和请求数据模型 |
| `Tool/ToolRegister.cs` | 工具注册接口和自动发现 |
| `Tool/Utility.cs` | 确认框、返回值、路径和对象 ID 工具 |
| `GUI/MarkdownVisualElementBuilder.cs` | Markdown 到 UI Toolkit 元素的渲染 |

关键设计：

- 工具通过 `IToolProvider` 注册，`TypeCache` 在编译完成后自动发现，新增工具不需要修改中心注册表。
- 请求期间锁定程序集重载，避免工具执行到一半时 Unity 重新编译。
- 对话历史中的工具调用会先做完整性检查，丢弃缺少结果的残留调用。
- 图片只在请求副本中按需剥离，不会修改本地历史。
- 工具既可以返回文字，也可以返回包含图片的内容块。
- 资产修改标记会延迟到整轮工具链结束后再刷新。
- 工具结果统一记录到对话历史，下一次请求可以继续使用。
- MCP 的工具调用通过队列在 `EditorApplication.update` 中执行，保证 Unity API 在主线程调用。

## 图片输入

在「API 设置」中开启「支持图片输入」后，底部会出现「上传图片」按钮。

插件支持 PNG、JPEG、GIF 和 WebP。选中的图片会显示为缩略图，可以单独移除。发送时，图片会转换为 OpenAI 兼容的 data URL，并作为 `image_url` 内容块发送。

上传图片默认使用 `auto` 精度。图片会随历史保留，并在后续每次请求中重新发送。图片较多时，建议及时清空对话，或改用 `CaptureView` 按需截图。

关闭「支持图片输入」后：

- 「上传图片」按钮会隐藏。
- 请求中的历史图片会被剥离，只发送文字。
- 本地历史中的图片不会被删除。
- `CaptureView` 和 `ReadImage` 会直接返回失败，避免模型收到空图片结果。

「支持图片输入」开关只表示插件允许发送图片，不代表模型具备视觉能力。选错模型时，服务端会返回请求错误。

### ReadImage

`ReadImage` 可以读取项目内的 PNG 或 JPEG 图片，并交给模型。路径必须是 Unity 项目内的相对路径。

### CaptureView

`CaptureView` 可以截取 Game 视图、Scene 视图或指定相机。截图在内存中编码，不写入 `Assets/`，也不会触发资产刷新。

| 参数 | 默认值 | 说明 |
|---|---|---|
| `source` | `game` | `game`、`scene` 或 `camera` |
| `camera` | 空 | `source=camera` 时使用；不填时优先 `MainCamera` |
| `max_size` | `1024` | 长边最大像素，范围 64 至 2048 |
| `detail` | `high` | 传给模型的图片精度 |

画面捕获有以下限制：

- 播放模式下，Game 视图使用引擎截图，可包含 Screen Space Overlay UI。
- 编辑模式下，Game 视图改用主相机渲染，不包含 Overlay UI。
- Scene 视图必须保持可见，否则可能得到旧帧或黑图。
- 相机渲染最多等待 1.5 秒。超时后仍会返回图片，并附带警告文字。

## 网络搜索

在「设置」中开启「网络搜索」，再选择搜索引擎。关闭总开关时，`WebSearch` 会返回失败。

| 搜索引擎 | 配置 | 说明 |
|---|---|---|
| SearXNG | 实例 URL | 默认 `http://127.0.0.1:8080`，实例需要允许 JSON 格式输出 |
| Tavily | API Key | 支持最大结果数和 `basic`、`advanced` 两种搜索深度 |

SearXNG 可返回普通结果和图片结果。Tavily 默认最多返回 10 条结果。`WebFetch` 不依赖搜索总开关，可直接访问指定网页并读取内容。

设置窗口中的 `DeepSeek` 搜索选项尚未实现，当前会返回不支持错误。需要联网搜索时，请使用 SearXNG 或 Tavily。

## 内置工具

工具总数由 `AddSyncTool` 和 `AddAsyncTool` 的实际注册项决定。当前共有 68 个。

### 系统工具（3）

| 工具 | 功能 |
|---|---|
| `WebSearch` | 通过 SearXNG 或 Tavily 获取实时信息 |
| `WebFetch` | 访问网页并读取内容 |
| `GetLocalTime` | 获取本机日期、时间和星期 |

### 游戏对象工具（10）

| 工具 | 功能 |
|---|---|
| `GetAllGameObjectsInfo` | 获取场景内全部游戏对象信息 |
| `GetSelectedGameObjectsInfo` | 获取当前选中的游戏对象信息 |
| `GetGameObjectDetailInfo` | 按 ID 获取对象、Transform、组件和父级信息 |
| `GetIdsByName` | 按名称查找游戏对象 ID，支持重名 |
| `GetSceneViewVisibleGameObjects` | 获取 Scene 视口内可见的渲染对象 |
| `GetGameViewVisibleGameObjects` | 获取 Game 视口内可见的渲染对象 |
| `CreateGameObject` | 创建只带 Transform 的空对象 |
| `CreatePrimitive` | 创建 Cube、Sphere、Cylinder、Capsule、Plane 或 Quad |
| `AlterGameObject` | 修改名称、位置、旋转、缩放、父级、激活状态、标签和层级 |
| `DeleteGameObjects` | 批量删除游戏对象，支持确认和 Undo |

### 组件工具（5）

| 工具 | 功能 |
|---|---|
| `AddComponent` | 为游戏对象添加组件 |
| `RemoveComponent` | 删除组件，支持确认和 Undo |
| `GetComponentInfo` | 读取组件字段、属性、方法和当前值 |
| `SetComponentProperty` | 修改组件属性，支持基础类型、Vector 和 Color |
| `SetComponentReference` | 设置场景对象或项目资产引用 |

### 场景和编辑器工具（4）

| 工具 | 功能 |
|---|---|
| `OpenScene` | 打开现有场景，操作前检查未保存修改 |
| `GetConsoleMessages` | 读取 Console 日志，可只返回错误 |
| `HighlightAsset` | 在 Project 面板中高亮并选中资产 |
| `CaptureView` | 截取 Game 视图、Scene 视图或指定相机 |

### 光照工具（6）

| 工具 | 功能 |
|---|---|
| `GetLightingStatus` | 查询烘焙状态和进度 |
| `BakeLighting` | 开始异步烘焙 |
| `CancelLightingBake` | 取消正在进行的烘焙 |
| `ClearLightingData` | 清除当前场景的光照贴图数据 |
| `OpenLightingWindow` | 打开 Lighting 窗口 |
| `SetLightingSetting` | 修改光照贴图、采样、烘焙器、弹射次数等设置 |

### 动画控制器工具（19）

| 工具 | 功能 |
|---|---|
| `CreateAnimatorController` | 创建 Animator Controller |
| `GetAnimatorControllerInfo` | 获取层、参数、状态和过渡数据 |
| `AddAnimatorLayer` | 添加动画层 |
| `SetAnimatorLayerProperties` | 修改权重、混合模式、遮罩和 IK Pass |
| `DeleteAnimatorLayer` | 删除动画层，Base Layer 不可删除 |
| `AddSubStateMachine` | 添加子状态机 |
| `DeleteSubStateMachine` | 删除子状态机 |
| `RenameAnimatorNode` | 重命名状态或子状态机 |
| `SetDefaultState` | 设置默认状态 |
| `AddAnimationToAnimator` | 添加动画状态并绑定动画片段 |
| `DeleteAnimatorState` | 删除动画状态 |
| `SetAnimatorStateProperties` | 修改速度、动画片段、镜像和标签 |
| `SetAnimatorStatePosition` | 修改状态在 Animator 窗口中的位置 |
| `AddAnimatorTransition` | 添加 normal、Any State 或 Entry 过渡 |
| `DeleteAnimatorTransition` | 删除过渡 |
| `SetAnimatorTransitionProperties` | 修改退出时间、持续时间、条件和目标 |
| `AnimatorParameter` | 添加、删除或修改参数 |
| `CreateBlendTree` | 创建 1D 或 2D Blend Tree |
| `SetBlendTreeProperties` | 修改 Blend Tree 属性和子动画 |

### 资产、材质和预制体工具（18）

| 工具 | 功能 |
|---|---|
| `GetSelectedAssetInfo` | 获取 Project 面板选中的资产信息 |
| `GetAllAssetsInDirectory` | 列出目录中的资产 |
| `SearchAssetsByName` | 按名称搜索资产，不包含扩展名 |
| `RenameAsset` | 重命名文件或文件夹 |
| `ReadFiles` | 批量读取 UTF-8 文本文件 |
| `ReadImage` | 读取项目内的 PNG 或 JPEG 图片并交给模型 |
| `WriteFiles` | 批量创建文件，或按旧文本块替换文件内容 |
| `CreateDirectories` | 批量创建文件夹 |
| `MoveAssets` | 批量移动资产 |
| `MoveDirectories` | 批量移动文件夹 |
| `DeleteAssets` | 批量删除资产，操作前弹出确认框 |
| `CreateMaterial` | 创建材质 |
| `AlterMaterial` | 修改 Shader、颜色、纹理和向量属性 |
| `GetMaterialInfo` | 获取材质和 Shader 属性信息 |
| `CreatePrefabs` | 把场景对象保存为预制体 |
| `InstantiatePrefab` | 把预制体实例化到当前场景 |
| `EnterPrefabMode` | 进入预制体模式 |
| `ExitPrefabMode` | 退出预制体模式 |

### ScriptableObject 工具（3）

| 工具 | 功能 |
|---|---|
| `GetScriptableObjectInfo` | 读取序列化字段、类型和当前值 |
| `CreateScriptableObject` | 按完整类型名创建 `.asset` 文件 |
| `SetScriptableObjectProperty` | 修改字段，支持数组索引和嵌套字段 |

## 添加自定义工具

实现 `IToolProvider` 后，`TypeCache` 会在编译完成时自动发现该类型。不需要修改插件注册表。

```csharp
using UnityEditor;
using UnityEditorAIAssistant.Tools;
using UnityEngine;

namespace UnityEditorAIAssistant.Tools
{
    public sealed class UnityVersionTool : IToolProvider
    {
        public void RegisterTools(ToolRegister register)
        {
            register.AddSyncTool(
                "GetUnityVersion",
                "获取当前 Unity Editor 的版本号",
                null,
                GetUnityVersion
            );
        }

        private string GetUnityVersion(string args)
        {
            return Utility.Success(Application.unityVersion);
        }
    }
}
```

同步工具接收 JSON 字符串，返回 `object`。普通文字结果使用 `Utility.Success` 或 `Utility.Fail`。

异步工具可以注册 `Task<string>` 或 `Task<object>`：

```csharp
register.AddAsyncTool(
    "ReadRemoteText",
    "读取远程文本",
    arguments,
    ReadRemoteTextAsync
);
```

实现工具时注意以下事项：

- 网络请求和文件 I/O 使用异步工具，避免阻塞编辑器。
- 修改资产后调用 `IToolEnvironment.NotifyAssetModified()`。
- 删除、覆盖、移动等操作使用 `Utility.ShowConfirmDialog`。
- 读写文件前使用 `Utility.IsPathInProject` 或 `Utility.GetSafeAbsolutePath`。
- 返回图片时，先检查 `Config.EnableImageInput`，再使用 `Utility.SuccessWithImages`。
- 返回图片的方法必须声明为 `object`，不能声明为 `string`。
- 工具描述要写清适用场景、参数格式、默认值和失败原因。

完整的工具参数由 `ToolArguments` 和 `ToolProperty` 定义。`array` 类型必须提供 `items`，`object` 类型必须提供 `properties`。

## 已知限制

- 这是一个个人项目，不是生产级工具；目前没有自动化测试和 CI。
- 对话历史只增不减，没有自动上下文压缩或旧消息裁剪。长对话需要手动「清空对话」，或减少整份源码和图片的回传。
- MCP Server 没有鉴权和来源校验，并允许跨域请求；自动批准模式会跳过所有工具确认。只建议在本机可信环境中使用。
- 仓库忽略了 `*.meta`。克隆后 Unity 会重新生成 GUID，`EditorAssistantWindow.uxml` 中按 GUID 引用的 USS 样式可能失效；遇到时需要在本地重新绑定样式，或改为按路径加载。
- 上下文长度默认 `128000`，只用于计算进度条显示，需要按所接服务的实际上下文调整。
- 中英文文案仍有少量 key 未对齐。

## 开发与验证

目前没有自动化测试。修改后建议手动验证以下流程：

- 通过对话创建场景对象并修改组件，确认工具调用和 Undo 正常。
- 触发删除资产或对象，确认确认框的确认、取消和「本轮全部确认」路径。
- 开启 MCP Server，用外部客户端调用 `tools/list` 和 `tools/call`。
- 请求进行中点击「停止」，确认请求被取消、程序集重载锁释放，窗口可继续使用。
- 切换中文和英文界面，确认主要设置项和确认框文案正常。

## 相关项目

- [CoplayDev/unity-mcp](https://github.com/CoplayDev/unity-mcp)：MIT 许可的 Unity MCP 客户端桥接，支持较广的 Unity 版本和工具范围。
- [IvanMurzak/Unity-MCP](https://github.com/IvanMurzak/Unity-MCP)：提供 RQL、C# 编译与测试、运行时工具、CLI 和扩展包等能力。
- Unity 官方 `com.unity.ai.assistant` 包自带 MCP Server；其文档已说明 MCP server 弃用，并转向 [Unity CLI](https://docs.unity.com/en-us/unity-cli)。

本项目主要作为个人学习和作品集展示，不代表以上项目的能力水平。

## 常见问题

| 问题 | 检查项 |
|---|---|
| 请求返回 401 或 403 | 检查 API Key、接口地址和服务端权限 |
| 服务端提示未知字段 | 关闭深度思考，或改用支持 `thinking`、`reasoning_effort` 的服务 |
| AI 没有调用预期工具 | 检查工具描述的适用场景和参数说明，必要时让模型先查询对象 ID |
| 图片请求失败 | 确认已开启图片输入，并确认模型支持视觉 |
| 截图是黑图或旧帧 | 保持 Scene 或 Game 视图可见，再重试；编辑模式下优先检查主相机 |
| MCP 无法连接 | 确认服务器已启用、端口正确，且客户端支持 `2025-06-18` 和 Streamable HTTP |
| MCP 提示端口占用 | 修改端口，或关闭占用该端口的进程 |
| 工具调用次数超限 | 提高「最大工具调用次数」，同时注意 Token 消耗 |
| 上下文占用过高 | 清空对话，减少整份源码和图片回传，或让工具只返回必要信息 |
| 搜索没有结果 | 确认搜索总开关已开启，并检查 SearXNG JSON 或 Tavily API Key |
| 修改代码后窗口没有恢复 | 等待 Unity 编译和资产刷新完成，再查看 Console |

## 许可证

MIT License。详见 [LICENSE](LICENSE)。
