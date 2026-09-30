# UnityEditorAIAssistant

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Language](https://img.shields.io/badge/Language-C%23-178600)
![Unity](https://img.shields.io/badge/Unity-2021.3%2B-000000)

UnityEditorAIAssistant 是一个运行在 Unity Editor 中的 LLM 智能开发助手。它基于 Function Calling（工具调用），让 AI 直接操作编辑器：搭建场景、改组件、管资产、编动画、烘光照、看画面、查报错。

插件兼容 OpenAI API 格式（Chat Completions），内置 **65 个工具**，支持**图片输入**与**内置 MCP Server**。

---

## 核心特性

| 特性 | 说明 |
|------|------|
| Function Calling | 内置 65 个工具，覆盖系统、游戏对象、组件、资产、场景、动画、光照、画面捕获、ScriptableObject 等领域 |
| 图片输入 | 上传本地图片或截图，AI 能真看到画面；工具也能把图片回传给模型 |
| 画面捕获 | `CaptureView` 可截取 Game 视图 / Scene 视图 / 指定相机交给模型 |
| 流式传输 | SSE 逐 token 实时显示 AI 回复 |
| 深度思考 | 支持 reasoning/thinking，思考过程可展开查看 |
| 网络搜索 | 支持 SearXNG 自建实例与 Tavily 云服务 |
| 工具自动发现 | 通过 TypeCache 自动扫描所有 IToolProvider，新增工具无需改注册代码 |
| 工具链循环 | AI 可连续调用多个工具，默认上限 10 次，全部执行完后再给出最终答复 |
| 对话持久化 | 会话历史自动保存到 `Library/LLM_Context.json` |
| Markdown 渲染 | 代码块可复制，支持表格、标题与行内样式 |
| Token 统计 | 实时显示 Prompt、Completion、Cache 用量与上下文进度条 |
| Undo 支持 | 删除对象、修改属性等关键操作支持 Unity Undo |
| 延迟资产刷新 | 工具链结束后统一执行 `AssetDatabase.Refresh()`，避免频繁刷新卡顿 |
| 刷新感知 | 编译与资产刷新完成后自动向 AI 注入系统通知 |
| 本地化 | 内置简体中文与美式英文，界面即时切换 |
| 取消机制 | 可随时点击“停止”中断请求，使用 CancellationToken 安全退出 |
| 程序集锁 | 请求期间锁定程序集重载，避免编译打断对话 |
| 内置 MCP Server | 监听 localhost，提供 tools/list、tools/call 等 MCP 能力，可被外部 AI 客户端调用 |

---

## 环境要求

- 支持 UI Toolkit 的 Unity 版本，建议 Unity 2021.3 LTS 或更高（当前实测：Unity 6000.3 LTS）
- Newtonsoft.Json 包（`com.unity.nuget.newtonsoft-json`）
- 可访问 OpenAI 兼容 Chat Completions 接口的模型服务
- 渲染管线不限：内置管线与 URP/HDRP 均可（画面捕获对两种管线分别适配）

---

## 快速开始

### 1. 安装依赖

打开 `Window -> Package Manager`，点击 `+`，选择 `Add package by name...`，输入：

```text
com.unity.nuget.newtonsoft-json
```

### 2. 导入插件

把 `UnityEditorAIAssistant` 整个文件夹放到项目的 `Assets/Editor/` 下，保持目录结构不变：

```text
Assets/Editor/UnityEditorAIAssistant/
├── Core/
│   ├── EditorAssistantCore.cs
│   ├── EditorAssistantNetworkClient.cs
│   ├── EditorAssistantPresenter.cs
│   ├── LLMDataTypes.cs
│   └── MCPServer.cs
├── GUI/
│   ├── EditorAssistantWindow.cs
│   ├── EditorAssistantWindow.uxml
│   ├── EditorAssistantWindow.uss
│   ├── IEditorAssistantView.cs
│   ├── MarkdownVisualElementBuilder.cs
│   └── ToolsSettingsWindow.cs
├── Localization/
│   ├── LocalizationManager.cs
│   ├── en-US.json
│   └── zh-CN.json
└── Tool/
    ├── ToolRegister.cs
    ├── Utility.cs
    ├── IToolEnvironment.cs
    ├── SystemTool/
    ├── SceneTool/
    ├── GameObjectTool/
    ├── ComponentTool/
    ├── EditorTool/
    │   ├── AnimationTool/
    │   └── LightingTool/
    └── AssetTool/
        ├── MaterialTool/
        ├── PrefabTool/
        └── ScriptableObjectTool/
```

### 3. 打开主窗口

菜单栏选择：

```text
Tools -> AI 游戏开发助手
```

窗口可以像普通面板一样拖到编辑器侧边停靠（例如与 Inspector 并列成标签页）。

### 4. 配置 API

在顶部「API 设置」折叠面板中填写：

| 字段 | 说明 |
|------|------|
| API URL | 接口端点，默认 `https://api.deepseek.com/v1/chat/completions`；只填到 `/v1` 也会自动补全端点 |
| API Key | 密钥 |
| 模型名称 | 如 `deepseek-flash` |
| 上下文长度 | 模型最大上下文 token 数，用于底部进度条，默认 `128000` |
| 支持图片输入 | 开启后可上传图片、工具可回传画面（见下文） |

### 5. 功能设置

| 字段 | 说明 |
|------|------|
| 启动流式传输 | 开启后 SSE 逐 token 实时显示回复，默认开启 |
| 启用深度思考 | 开启后显示 reasoning 思考过程，默认开启 |
| 思考强度 | `Low` / `Medium` / `High` / `XHigh` / `Max`，默认 `High` |
| 最大工具调用次数 | 单轮对话 AI 连续调用工具的上限，默认 `10` |
| 语言设置 | 简体中文 / 美式英文 |
| 工具设置 | 打开网络搜索与 MCP Server 配置窗口 |

### 6. 开始对话

在底部输入框输入需求，点「发送」即可，`Ctrl+Enter` 或 `Shift+Enter` 也能发送。例如：

```text
帮我建一个场景：地面用 Plane，上面摆 3 个不同颜色的球体
```

---

## 图片输入

勾选「支持图片输入」后，底部会多一个「上传图片」按钮；取消勾选则按钮隐藏（避免出现点了没反应的按钮）。

### 上传与取消

- 支持 PNG / JPEG / GIF / WebP；
- 选好的图片会在输入框上方以缩略图排列，每张右上角有 `×` 可以单独移除；
- 可以只发图不打字；
- 发送成功后缩略图自动清空；关闭开关、清空对话、关闭窗口时也会一并清理（纹理同步销毁，不会泄漏）。

### 图片是怎么发出去的

图片以 base64 保存在消息内容里，发请求时拼成 OpenAI 兼容的 data URL（`data:image/png;base64,...`）。历史文件里也存 base64，所以重开窗口后图片仍在。

**注意成本**：图片会随历史保留，并会在后续每一轮请求里重新上传，token 消耗会明显上升。长对话建议定期「清空对话」。

### detail（清晰度）

| 取值 | 效果 |
|------|------|
| `low` | 图片被压到 512×512，最省 token，但 UI 文字基本读不清 |
| `high` / `original` / `auto` | 保留原图细节（各服务端实现略有差异） |

上传的图片默认用 `auto`，截图工具默认用 `high`。

### 未开启图片输入时

- 发送请求前会**自动剥离历史里的图片**，只把文字发给模型（本地历史不受影响）；
- 工具如果回传了图片，也会被同样剥掉，因此工具内部应先检查开关并直接返回失败，避免“静默降级”。

> ⚠️ 「支持图片输入」只代表你勾选了这个开关，**不代表模型真的支持视觉**。没法可靠探测模型能力，选错模型会收到 API 报错。

---

## 画面捕获（CaptureView 工具）

让 AI 直接“看到”当前画面，需要先开启「支持图片输入」。

| 参数 | 说明 |
|------|------|
| `source` | `game`=Game 视图（默认）、`scene`=Scene 视图、`camera`=指定相机 |
| `camera` | `source=camera` 时的相机名；不填则用 `Tag=MainCamera` 的相机，再退到第一台启用相机 |
| `max_size` | 长边最大像素，默认 1024，范围 64–2048（在渲染尺寸上直接缩放，不做二次采样） |
| `detail` | 传给模型的图片精度，默认 `high` |

实现要点：

- **不调用 `Camera.Render()`**——它在 SRP（URP/HDRP）下不生效；改为“临时相机 + `targetTexture` + 等这一帧真渲染完”（URP 走 `RenderPipelineManager.endCameraRendering`，内置管线走 `Camera.onPostRender`），并带 1.5s 超时；
- 镜像相机复制目标相机的全部设置**与机位**，但不会复制编辑器叠层（gizmo/图标/手柄），画面更干净；
- **编辑模式下 `game` 走主相机渲染**（`ScreenCapture` 在非播放模式拿不到数据），因此**不含 Screen Space - Overlay 的 UI**；Play 模式下用引擎级捕获，和玩家看到的完全一致；
- 截图只在内存里编码，不落盘、不写 `Assets/`，所以不会触发资产刷新或程序集重载。

---

## 工具设置窗口

通过主窗口的「工具设置」按钮打开，含网络搜索与 MCP Server 两组配置。

窗口内的改动先保存在内存草稿里：点「确认」才会写入并立即应用（MCP 服务器随之启动/停止），点「关闭」则丢弃本次修改。

### 网络搜索

| 配置 | 说明 |
|------|------|
| 开启网络搜索 | 总开关，必须开启后 AI 才能调用 `WebSearch` |
| 搜索引擎 | 在 SearXNG 与 Tavily 之间切换 |
| SearXNG | 填写自建实例 URL，默认 `http://127.0.0.1:8080` |
| Tavily | 填写 API Key，配置最大结果数（1–10）与搜索深度（basic / advanced） |

### MCP Server

| 配置 | 说明 |
|------|------|
| 启用 MCP 服务器 | 开关 MCP Server 生命周期 |
| MCP 服务器端口 | 默认 `8080`，修改后自动应用 |
| 自动批准 MCP 服务器操作 | 开启后 MCP 工具调用不再需要在 Unity 中确认 |

---

## 内置 MCP Server

插件内置基于 `HttpListener` 的 MCP Server，默认监听 `http://127.0.0.1:8080/`。

| 项目 | 说明 |
|------|------|
| 协议版本 | `2025-06-18` |
| 方法 | `initialize`、`notifications/initialized`、`tools/list`、`tools/call`、`shutdown` |
| SSE | 支持 `GET` + `text/event-stream` 会话，见 `Mcp-Session-Id`；每 15 秒心跳 |
| 会话管理 | 10 分钟无活动后清理 |
| CORS | 已启用跨域响应头 |
| 工具执行 | `tools/call` 在主线程执行，可调用插件已注册的全部工具，单次超时 30 秒 |
| 图片结果 | 工具回传的图片会映射为 MCP 原生 `image` 内容类型 |
| 自动批准 | 开启后工具调用不再弹确认框，否则由 Unity 弹窗确认 |

MCP Server 会在程序集重载前自动停止，避免 Domain Reload 后端口被旧实例占用。端口被占用时会输出警告，可通过更换端口或关闭占用进程解决。

---

## 工具清单（65 个）

### 系统工具（3）

| 工具名 | 功能 |
|--------|------|
| `WebSearch` | 通过 SearXNG / Tavily 搜索引擎获取实时信息 |
| `WebFetch` | 访问网页并获取内容 |
| `GetLocalTime` | 获取计算机本地日期、时间、星期等信息 |

### 游戏对象工具（10）

| 工具名 | 功能 |
|--------|------|
| `GetAllGameObjectsInfo` | 获取场景中所有游戏对象信息 |
| `GetSelectedGameObjectsInfo` | 获取当前选中游戏对象信息 |
| `GetGameObjectDetailInfo` | 按 ID 获取指定游戏对象的详细信息 |
| `GetIdsByName` | 按名称查找游戏对象 ID，支持重名 |
| `GetSceneViewVisibleGameObjects` | 获取 Scene 视口内可见的含渲染器对象 |
| `GetGameViewVisibleGameObjects` | 获取 Game 视口内可见的含渲染器对象 |
| `CreateGameObject` | 创建只有 Transform 组件的空对象 |
| `CreatePrimitive` | 创建 Cube、Sphere、Cylinder、Capsule、Plane、Quad |
| `AlterGameObject` | 修改位置、旋转、缩放、父级、激活、标签、层级 |
| `DeleteGameObjects` | 批量删除游戏对象，带确认弹窗与 Undo |

### 组件工具（5）

| 工具名 | 功能 |
|--------|------|
| `AddComponent` | 为游戏对象添加组件，自动搜索程序集 |
| `RemoveComponent` | 删除组件，带确认弹窗与 Undo |
| `GetComponentInfo` | 通过反射读取组件字段、属性、方法签名与当前值 |
| `SetComponentProperty` | 智能修改组件属性，支持常用类型自动解析 |
| `SetComponentReference` | 设置组件引用，支持场景对象与 Project 资产 |

### 场景、编辑器与光照工具（10）

| 工具名 | 功能 |
|--------|------|
| `OpenScene` | 打开现有游戏场景 |
| `GetConsoleMessages` | 读取编辑器 Console 日志，支持筛选 error |
| `HighlightAsset` | 在 Project 面板高亮并选中文件或文件夹 |
| `CaptureView` | 截取 Game 视图 / Scene 视图 / 指定相机，作为图片交给模型 |
| `GetLightingStatus` | 获取光照烘焙状态与进度 |
| `BakeLighting` | 开始异步烘焙场景光照 |
| `CancelLightingBake` | 取消正在进行的烘焙 |
| `ClearLightingData` | 清除当前场景光照贴图数据 |
| `OpenLightingWindow` | 打开 Lighting 窗口 |
| `SetLightingSetting` | 修改光照贴图分辨率、图集、采样、烘焙器、弹射次数等 |

### 动画控制器工具（19）

| 工具名 | 功能 |
|--------|------|
| `CreateAnimatorController` | 创建 Animator Controller 文件 |
| `GetAnimatorControllerInfo` | 获取层、参数、状态与过渡完整数据 |
| `AddAnimatorLayer` | 添加动画层 |
| `SetAnimatorLayerProperties` | 修改图层 weight、blending、mask、IK Pass 等属性 |
| `DeleteAnimatorLayer` | 删除动画层，Base Layer 不可删除 |
| `AddSubStateMachine` | 添加子状态机 |
| `DeleteSubStateMachine` | 删除子状态机 |
| `RenameAnimatorNode` | 重命名状态或子状态机 |
| `SetDefaultState` | 设置状态机默认状态 |
| `AddAnimationToAnimator` | 添加动画状态并绑定动画片段 |
| `DeleteAnimatorState` | 删除状态 |
| `SetAnimatorStateProperties` | 修改状态 speed、animation、mirror、tag |
| `SetAnimatorStatePosition` | 设置状态在 Animator 窗口中的位置 |
| `AddAnimatorTransition` | 添加 normal / anyState / entry 过渡 |
| `DeleteAnimatorTransition` | 删除过渡 |
| `SetAnimatorTransitionProperties` | 修改 exit time、duration、conditions 等 |
| `AnimatorParameter` | 参数管理，支持 add / remove / set |
| `CreateBlendTree` | 创建 1D 或 2D Blend Tree |
| `SetBlendTreeProperties` | 修改 Blend Tree 属性与子动画 |

### 资产管理工具（18）

| 工具名 | 功能 |
|--------|------|
| `GetSelectedAssetInfo` | 获取 Project 面板选中资产信息 |
| `GetAllAssetsInDirectory` | 列出目录下所有资产 |
| `SearchAssetsByName` | 按名称搜索资产 |
| `RenameAsset` | 重命名资产 |
| `ReadFiles` | 异步批量读取文件 |
| `WriteFiles` | 异步批量写入或修改文件，支持 overwrite / replace |
| `CreateDirectories` | 批量创建文件夹 |
| `MoveAssets` | 批量移动资产 |
| `MoveDirectories` | 批量移动文件夹 |
| `DeleteAssets` | 批量删除资产，带确认弹窗 |
| `CreateMaterial` | 创建材质 |
| `AlterMaterial` | 修改材质 shader、颜色、纹理与向量属性 |
| `GetMaterialInfo` | 获取材质完整信息 |
| `CreatePrefabs` | 将场景对象保存为预制体 |
| `InstantiatePrefab` | 将预制体实例化到当前场景 |
| `CreateScriptableObject` | 创建 ScriptableObject 资产 |
| `GetScriptableObjectInfo` | 读取 ScriptableObject 资产信息 |
| `SetScriptableObjectProperty` | 修改 ScriptableObject 属性 |

---

## 架构设计

插件采用 MVP 结构：View 负责 UI，Presenter 负责协调，Core 负责对话与工具调度。

### 分层架构

![UnityEditorAIAssistant 架构图](docs/architecture.png)

> 实线为插件内调用与数据流，虚线为外部边界与依赖；矢量版见 [`docs/architecture.svg`](docs/architecture.svg)。

<details>
<summary>Mermaid 源码（可编辑）</summary>

```mermaid
flowchart TB
    User(["🙋 用户"])
    LLM(["🤖 LLM 服务<br/>OpenAI 兼容 Chat Completions"])
    MCPClient(["🔌 外部 MCP 客户端"])

    subgraph V["🖥 GUI 层 · View（UI Toolkit）"]
        direction LR
        W["EditorAssistantWindow<br/>EditorWindow · IEditorAssistantView"]
        MD["MarkdownVisualElementBuilder<br/>Markdown → VisualElement"]
        TS["ToolsSettingsWindow<br/>网络搜索 · MCP Server 开关"]
        UXML["EditorAssistantWindow.uxml / .uss"]
        W --- MD
        W --- TS
        W --- UXML
    end

    subgraph CORE["🧠 Core 层 · 对话与调度"]
        P["EditorAssistantPresenter<br/>组装 MessageContent · 暂存待发图片"]
        C["EditorAssistantCore<br/>消息管理 · 工具循环 · 持久化 · Token 统计"]
        N["LLMNetworkClient<br/>HttpClient · SSE 解析 · 端点补全"]
        D["LLMDataTypes<br/>Message · MessageContent · Tool · Usage"]
        M["MCPServer<br/>localhost · initialize · tools/list · tools/call"]
        P --> C
        C --> N
        C -.-> D
        C --> M
    end

    subgraph TOOL["🧰 Tool 层 · IToolProvider"]
        R["ToolRegister<br/>TypeCache 自动发现 · 同步 / 异步注册"]
        FAMS["工具族 · 共 65 个<br/>System · GameObject · Component · Scene<br/>Editor · Animation · Lighting · Asset"]
        U["Utility<br/>确认框 · Success · SuccessWithImages"]
        R --> FAMS
        FAMS --> U
    end

    subgraph UNITY["🎬 Unity Editor 运行时"]
        API["EditorApplication · AssetDatabase · Undo<br/>EditorSceneManager · SessionState · EditorPrefs"]
        RES["场景 · 预制体 · 材质 · 动画控制器 · 资产文件"]
        API --> RES
    end

    User --> W
    W --> P
    N -->|HTTP / SSE| LLM
    MCPClient -.->|tools/list · tools/call| M
    C -->|工具链循环| R
    U -->|读写场景与资产| API

    classDef gui fill:#FFFFFF,stroke:#4C8DFF,stroke-width:1.5px,color:#1E293B
    classDef core fill:#FFFFFF,stroke:#8B5CF6,stroke-width:1.5px,color:#1E293B
    classDef coreMain fill:#F5F0FF,stroke:#7C3AED,stroke-width:2.5px,color:#1E293B
    classDef tool fill:#FFFFFF,stroke:#10B981,stroke-width:1.5px,color:#1E293B
    classDef unity fill:#FFFFFF,stroke:#F59E0B,stroke-width:1.5px,color:#1E293B
    classDef ext fill:#F1F5F9,stroke:#64748B,stroke-width:1.5px,stroke-dasharray:5 3,color:#334155

    class W,MD,TS,UXML gui
    class P,N,D,M core
    class C coreMain
    class R,FAMS,U tool
    class API,RES unity
    class User,LLM,MCPClient ext

    style V fill:#EEF4FF,stroke:#4C8DFF,stroke-width:1.5px,color:#1E293B
    style CORE fill:#F5F0FF,stroke:#8B5CF6,stroke-width:1.5px,color:#1E293B
    style TOOL fill:#E9FAF2,stroke:#10B981,stroke-width:1.5px,color:#1E293B
    style UNITY fill:#FFF6E6,stroke:#F59E0B,stroke-width:1.5px,color:#1E293B
    linkStyle default stroke:#94A3B8,stroke-width:1.5px
```

</details>

### 请求流程

```mermaid
sequenceDiagram
    autonumber
    actor User as 🙋 用户
    participant View as 🖥 EditorAssistantWindow
    participant Pres as 🎛 Presenter
    participant Core as 🧠 Core
    participant Net as 🌐 NetworkClient
    participant LLM as 🤖 LLM 服务
    participant Tool as 🧰 工具
    participant Unity as 🎬 Unity Editor

    User->>View: 输入文字 / 选择图片
    View->>Pres: SendUserMessage(text)
    Pres->>Core: SendMessageToLLM("user", MessageContent)
    activate Core
    Note over Core: 锁定程序集重载<br/>系统消息 + 历史（未开图片输入时剥离图片）
    Core->>Net: SendChatRequestAsync(tools, stream)
    Net->>LLM: POST /chat/completions
    LLM-->>Net: SSE 增量流（content / reasoning）
    Net-->>Core: onStreamDelta 回调
    Core-->>Pres: OnDataChanged
    Pres-->>View: UpdateMessages（流式渲染）
    LLM-->>Net: finish_reason
    alt finish_reason = "tool_calls"（工具链循环）
        Core->>Tool: ExecuteToolCallAsync(名称, 参数)
        opt 危险操作需要确认
            Tool->>User: EditorUtility 确认框
            User-->>Tool: 确认 / 本轮全部确认
        end
        Tool->>Unity: 操作场景 / 组件 / 资产
        Unity-->>Tool: 执行结果
        Tool-->>Core: JSON 字符串 或 内容块数组（含图片）
        Core->>Core: 追加 tool 消息，递归下一轮请求
    else finish_reason = "stop"（正常结束）
        Core-->>Pres: OnResponseCompleted
        Core->>Unity: AssetDatabase.Refresh()
        Note over Core: 注入刷新完成系统通知<br/>解锁程序集重载
    end
    deactivate Core
```
### 目录职责

| 层 | 位置 | 职责 |
|----|------|------|
| View | `GUI/EditorAssistantWindow.cs` 等 | EditorWindow UI、对话渲染、缩略图、Token 统计、输入交互 |
| Presenter | `Core/EditorAssistantPresenter.cs` | 桥接 View 与 Model，组装待发送内容，暴露只读接口 |
| Model | `Core/EditorAssistantCore.cs` | 对话管理、工具注册与执行、工具循环、持久化、Token 统计 |
| Network | `Core/EditorAssistantNetworkClient.cs` | HttpClient、SSE 解析、端点补全 |
| Data | `Core/LLMDataTypes.cs` | Message / MessageContent / MessageImage / Tool 等数据模型与 JSON 转换 |
| Render | `GUI/MarkdownVisualElementBuilder.cs` | Markdown 到 VisualElement 的渲染 |
| Registry | `Tool/ToolRegister.cs` | IToolProvider 接口与 TypeCache 自动发现 |
| MCP | `Core/MCPServer.cs` | HTTP MCP Server 实现 |

### 关键设计

- **MVP 分层**，UI 与逻辑解耦；
- **单一 API 通路**：只支持 Chat Completions，避免两套请求/响应实现各自演进；
- **强类型消息内容**：`Message.content` 是 `MessageContent`（文字 + 图片），磁盘格式由 `MessageContentConverter` 负责——纯文字写成字符串、含图片写成内容块数组，与历史文件格式兼容；
- **工具返回值统一为 `object`**：普通工具返回 JSON 字符串，需要回传图片的工具返回内容块数组（`Func` 的返回值协变让绝大多数既有工具无需改动）；
- `TypeCache` 编译期缓存反射，新增工具无需修改现有注册代码；
- 工具链循环执行，达到 `MaxToolCallTimes` 后停止；
- 资产刷新合并到工具链结束后执行；
- Domain Reload 时窗口重建 Presenter 与 Model，MCP Server 在程序集重载前自动停止；
- 请求期间锁定程序集重载，取消时使用 CancellationToken；
- 文件操作限定项目目录内，删除与移动等操作弹确认框；
- 截图在内存中完成，不写入 `Assets/`，不触发资产刷新。

---

## 添加自定义工具

实现 `IToolProvider` 接口即可被自动发现，不需要修改插件现有代码。

### 注册同步工具

```csharp
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Tools;

public partial class MyTool : IToolProvider
{
    private IToolEnvironment _toolEnvironment;

    public void RegisterTools(ToolRegister toolRegister)
    {
        _toolEnvironment = toolRegister.ToolEnvironment;

        toolRegister.AddSyncTool(
            "GetUnityVersion",
            "获取当前 Unity 编辑器的版本号",
            null,
            GetUnityVersion
        );
    }

    private string GetUnityVersion(string args)
    {
        return Utility.Success(UnityEngine.Application.unityVersion);
    }
}
```

同步工具签名固定为 `string Method(string args)`，`args` 是 LLM 生成的参数 JSON 字符串。

### 注册带参数的工具

```csharp
toolRegister.AddSyncTool("CreateSphere",
    "在场景中创建一个球体，可指定名称、半径和位置",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            { "name", new ToolProperty(ToolType.String, "球体名称，默认 Sphere") },
            { "radius", new ToolProperty(ToolType.Number, "球体半径，默认 0.5") },
            { "position", new ToolProperty(ToolType.String, "世界坐标 [x, y, z]") }
        },
        required = new[] { "name" }
    },
    CreateSphere);
```

### 注册异步工具

```csharp
toolRegister.AddAsyncTool("DownloadTexture",
    "从 URL 下载纹理并保存到 Assets 目录",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            { "url", new ToolProperty(ToolType.String, "图片下载地址") },
            { "save_path", new ToolProperty(ToolType.String, "保存路径") }
        },
        required = new[] { "url", "save_path" }
    },
    DownloadTextureAsync);

private async System.Threading.Tasks.Task<string> DownloadTextureAsync(string args)
{
    var j = JObject.Parse(args);
    string url = j["url"].ToString();
    string savePath = j["save_path"].ToString();

    using (var client = new System.Net.Http.HttpClient())
    {
        var bytes = await client.GetByteArrayAsync(url);
        System.IO.File.WriteAllBytes(Utility.GetSafeAbsolutePath(savePath), bytes);
    }

    _toolEnvironment.NotifyAssetModified();
    return Utility.Success($"纹理已下载到 {savePath}");
}
```

网络请求与文件 I/O 应使用异步工具，避免阻塞编辑器线程。

### 返回图片的工具

需要把图片交给模型时，用 `SuccessWithImages`，并且**方法必须声明为返回 `object`**（`string` 装不下内容块数组）：

```csharp
// 方法返回类型必须是 object
private object CaptureSomething(string args)
{
    if (!_toolEnvironment.Config.EnableImageInput)
        return Utility.Fail("当前未开启“支持图片输入”，无法把图片交给模型。");

    byte[] png = /* 截图或读取到的图片字节 */;

    return Utility.SuccessWithImages(
        "已截取画面",                                  // 给模型的文字说明
        new[] { Utility.ToDataUrl(png, "image/png") },  // 完整 data URL 或 http(s) 链接
        "high");                                       // 精度：low 会压到 512x512
}
```

- 图片参数请传 `Utility.ToDataUrl(bytes)` 或完整的 `data:image/...;base64,...`（传裸 base64 会按 PNG 自动补前缀，但建议显式带上）；
- 文本部分仍保持 `{"state","content"}` 结构，对话区的工具折叠面板照常解析；
- 图片会作为 `image_url` 内容块随该条 tool 消息发给模型；关闭「支持图片输入」时会被自动剥离，所以**先检查开关并返回 `Fail` 更友好**。

### 读取设置开关

`RegisterTools` 里注入的 `IToolEnvironment` 可以读配置与审批状态：

```csharp
bool imageEnabled  = _toolEnvironment.Config.EnableImageInput;
bool searchEnabled = _toolEnvironment.Config.EnableWebSearch;   // WebSearch 工具就是这么判断的
bool autoApprove   = _toolEnvironment.ConfirmAllRemaining;
```

### 参数定义

`ToolArguments` 是工具参数的 JSON Schema 顶层，固定为 `object` 类型。

`ToolProperty` 字段：

| 字段 | 类型 | 说明 |
|------|------|------|
| `type` | `string` | `string`、`number`、`integer`、`boolean`、`array`、`object` |
| `description` | `string` | 参数含义、格式与示例，LLM 依赖它理解参数 |
| `enum` | `string[]` | 可选，限制可选值 |
| `items` | `ToolProperty` | `array` 类型必填，元素定义 |
| `properties` | `Dictionary` | `object` 类型必填，嵌套子属性 |
| `required` | `string[]` | 仅 `object` 类型可用 |

构造函数内置校验：`array` 不传 `items`、`object` 不传 `properties`、非 object 设置 `required` 都会抛异常。

### 自定义工具建议

1. 纯计算与编辑器 API 操作使用同步工具，网络、文件 I/O、耗时操作使用异步工具
2. `description` 决定 AI 是否调用该工具，应写清适用场景、参数格式、默认值与失败原因
3. 必填参数放在 `required` 中，避免工具内部大量判空
4. 成功返回 `Utility.Success(content)`，失败返回 `Utility.Fail(reason)`
5. 失败返回原因而不是直接抛异常，AI 可以根据原因自我修正
6. 修改资产后调用 `IToolEnvironment.NotifyAssetModified()`，统一延迟刷新
7. 破坏性操作使用 `Utility.ShowConfirmDialog(_toolEnvironment, ...)` 弹确认框
8. 文件路径使用 `Utility.GetSafeAbsolutePath` 或先做 `Utility.IsPathInProject` 校验
9. 场景对象 ID 使用 `Utility.GetGameObjectId` / `Utility.IdToObject`，自动兼容不同 Unity 版本
10. 需要回传图片时记得先判断 `Config.EnableImageInput`，不要让图片被静默剥离

---

## 常见问题

**Q：AI 不会调用某个工具怎么办？**

检查该工具的 `description` 是否写清了适用场景与参数示例。LLM 完全依靠描述理解工具，描述模糊时可能选出错误工具或直接跳过。

**Q：WebSearch 提示 Web search is not enabled？**

在「工具设置」窗口中开启网络搜索总开关，并配置 SearXNG 地址或 Tavily API Key。

**Q：MCP Server 提示端口已被占用？**

关闭占用端口的进程，或将 MCP Server 端口改为其他值。程序集重载前插件会自动停止 MCP Server，因此正常编译后不应遗留旧实例。

**Q：提示工具调用次数超限？**

`MaxToolCallTimes` 默认 10，复杂任务可调大，同时注意 token 消耗。

**Q：请求卡住或想中断？**

点击「停止」按钮，CancellationToken 会安全取消在途请求。

**Q：上传的图片看不清细节？**

`detail` 为 `low` 时图片会被压到 512×512，UI 文字基本读不出来。上传图片当前用 `auto`（保留原图），截图工具用 `high`。

**Q：截图是黑图或者旧画面？**

画面捕获依赖编辑器重绘：请让 Game 视图或 Scene 视图保持可见后再重试；编辑模式下的 `game` 走主相机渲染，不含 Overlay UI，需要完整画面请进入 Play 模式。

**Q：底部上下文占用飙升？**

历史里的大块内容（整份源码、图片 base64）都会被反复上传。定期「清空对话」，或让工具只返回必要信息。

**Q：支持哪些模型？**

所有兼容 OpenAI Chat Completions 格式的模型。填写 API URL、API Key 与模型名称即可。需要图片输入时，所选模型必须支持视觉。

**Q：对话历史存在哪里？**

`Library/LLM_Context.json`，位于项目 Library 目录，不会进入版本库。

---

## 许可证

MIT License。
