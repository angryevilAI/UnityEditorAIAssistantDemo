# UnityEditorAIAssistant

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Language](https://img.shields.io/badge/Language-C%23-178600)
![Unity](https://img.shields.io/badge/Unity-2021.2%2B-000000)

### UnityEditorAIAssistant 是一个跑在 Unity Editor 里的 AI 开发助手。它通过 Function Calling 让模型直接操作编辑器，能够搭场景、改组件、管资产、编动画、烘光照、截画面、读报错等。该插件使用的API格式是 Chat Completions，内置 **66 个工具**，支持**图片输入**与**内置 MCP Server**。
---

## 环境要求

- Unity 2021.2 或更高（UI Toolkit + `EditorWindow.CreateGUI`；Unity 6 的 `EntityId` API 已适配）
- Newtonsoft Json 包（`com.unity.nuget.newtonsoft-json`）
- 任意 OpenAI 兼容的 Chat Completions 服务
- 渲染管线不限：内置管线与 URP / HDRP 均可（画面捕获对两种管线分别适配）

---

## 安装与配置

### 1. 安装依赖

`Window ▸ Package Manager ▸ + ▸ Add package by name...`，输入：

```text
com.unity.nuget.newtonsoft-json
```

### 2. 导入插件

把整个 `UnityEditorAIAssistant` 文件夹放到项目的 `Assets/Editor/` 下，保持目录结构不变。

### 3. 打开窗口

菜单栏 `Tools ▸ AI 游戏开发助手`。窗口可以像普通面板一样停靠（例如与 Inspector 并列成标签页）。

### 4. API 设置（折叠面板）

| 字段 | 默认值 | 说明 |
|------|--------|------|
| API URL | `https://api.deepseek.com/v1/chat/completions` | 只填到 `/v1` 会自动补全端点；已知端点会规范化为 `/v1/chat/completions` |
| API Key | 空 | Bearer Token |
| 模型名称 | `deepseek-v4-flash` | 需要支持 Function Calling |
| 上下文长度 | `128000` | 仅用于底部进度条换算 |
| 支持图片输入 | 关 | 开启后才能上传图片、工具才能回传画面 |

### 5. 功能设置

| 开关 | 默认值 | 说明 |
|------|--------|------|
| 流式输出 | 开 | 关闭则一次性返回 |
| 深度思考 | 开 | 对应请求里的 `thinking.type` |
| 思考强度 | `High` | `Low / Medium / High / XHigh / Max` |
| 最大工具调用次数 | `10` | 工具链循环上限，超限会中断并报错 |
| 语言 | 保存值 | 简体中文 / English |

### 6. 工具设置窗口

「工具设置」按钮打开独立窗口，配置**网络搜索**与 **MCP Server**；窗口内所有改动先写内存草稿，点「确认」才一次性写入 `EditorPrefs` 并立即应用。

| 分组 | 项目 | 默认值 |
|------|------|--------|
| 网络搜索 | 总开关 | 关 |
| 网络搜索 | 搜索引擎 | `SearXNG` |
| SearXNG | 实例地址 | `http://127.0.0.1:8080` |
| Tavily | API Key / 结果数 / 搜索深度 | 空 / `5` / `basic` |
| MCP Server | 启用 / 端口 / 自动批准工具操作 | 关 / `8080` / 关 |

### 7. 图片输入

- 仅在开启「支持图片输入」后可上传，支持 `png / jpg / jpeg / gif / webp`。
- 支持多张，缩略图右上角 `×` 单独移除；同一张图不会重复加入。
- **关闭图片输入时**：请求载荷里的图片会被剥离（只发文字），但本地历史与磁盘文件仍保留原图，重新开启后不会丢。
- 图片随历史一起写入 `Library/LLM_Context.json`（base64）。

### 8. 内置 MCP Server

开启后插件会在本机监听一个 HTTP JSON-RPC 服务，把 66 个工具原样暴露给外部 AI 客户端。

| 项目 | 值 |
|------|-----|
| 监听地址 | `127.0.0.1` / `localhost` / `[::1]` |
| 端口 | 默认 `8080`（工具设置中可改） |
| 协议版本 | `2025-06-18` |
| 支持方法 | `initialize`、`notifications/initialized`、`tools/list`、`tools/call`、`shutdown` |
| 会话 | 返回 `Mcp-Session-Id` 响应头，空闲 10 分钟过期 |
| 心跳 | 15 秒（SSE 保活） |
| 线程模型 | 工具调用入队后由 `EditorApplication.update` 在主线程执行，与 Unity API 同线程 |
| 自动批准 | 开启后不会再弹窗询问，直接执行所有操作 |

---

## 工具清单（8 类 · 共 66 个工具）

### 系统（3）

| 工具 | 说明 |
|------|------|
| `WebSearch` | 通过 SearXNG / Tavily 搜索，支持图片结果（需在工具设置中开启） |
| `WebFetch` | 抓取网页内容（类似 curl） |
| `GetLocalTime` | 获取本机日期、时间、星期 |

### 游戏对象（10）

| 工具 | 说明 |
|------|------|
| `GetAllGameObjectsInfo` | 获取所有对象信息（大查询，建议先用按名查询） |
| `GetSelectedGameObjectsInfo` | 获取当前选中对象的信息 |
| `GetGameObjectDetailInfo` | 按 ID 获取详情：name、transform、layer、tag、active、is_static、components、parent |
| `GetIdsByName` | 按名字取 ID，重名会返回多个 |
| `CreateGameObject` | 创建只有 Transform 的新对象 |
| `CreatePrimitive` | 创建立方体 / 球体 / 圆柱 / 胶囊 / 平面 / 四边形 |
| `AlterGameObject` | 修改名称、父物体、位置、旋转、缩放、layer、tag、激活状态 |
| `DeleteGameObjects` | 删除一个或多个对象 |
| `GetSceneViewVisibleGameObjects` | Scene 视图（开发者视角）视野内可见的渲染对象 |
| `GetGameViewVisibleGameObjects` | Game 视图（玩家视角）视野内可见的渲染对象 |

### 组件（5）

| 工具 | 说明 |
|------|------|
| `AddComponent` | 添加组件 |
| `RemoveComponent` | 移除组件 |
| `GetComponentInfo` | 读取组件信息（改属性前先用它确认字段名） |
| `SetComponentProperty` | 修改组件的公开属性 / 字段值 |
| `SetComponentReference` | 设置 public 或 `[SerializeField]` 引用（场景对象或资产） |

### 场景、编辑器与光照（10）

| 工具 | 说明 |
|------|------|
| `OpenScene` | 打开已有场景 |
| `GetConsoleMessages` | 读取控制台信息 |
| `HighlightAsset` | 在 Project 面板高亮并选中文件 / 文件夹 |
| `CaptureView` | 截取 Game / Scene / 指定相机画面交给模型 |
| `GetLightingStatus` | 查询光照烘焙状态与进度 |
| `BakeLighting` | 异步烘焙场景光照 |
| `CancelLightingBake` | 取消正在进行的烘焙 |
| `ClearLightingData` | 清除场景光照贴图数据 |
| `OpenLightingWindow` | 打开 Lighting 窗口 |
| `SetLightingSetting` | 修改光照设置（分辨率、图集大小、采样数、烘焙器、弹射次数、过滤模式、混合模式） |

### 动画控制器（19）

| 工具 | 说明 |
|------|------|
| `CreateAnimatorController` | 创建 Animator Controller 文件 |
| `GetAnimatorControllerInfo` | 读取层、参数、状态、过渡数据 |
| `AddAnimatorLayer` / `SetAnimatorLayerProperties` / `DeleteAnimatorLayer` | 图层增删改（Base Layer 不可删） |
| `AddSubStateMachine` / `DeleteSubStateMachine` | 子状态机增删 |
| `RenameAnimatorNode` | 重命名状态或子状态机 |
| `SetDefaultState` | 设置状态机默认状态 |
| `AddAnimationToAnimator` | 添加动画状态 |
| `DeleteAnimatorState` | 删除状态 |
| `SetAnimatorStateProperties` | 修改播放速度、动画、镜像、标签 |
| `SetAnimatorStatePosition` | 设置状态在 Animator 窗口中的位置 |
| `AddAnimatorTransition` / `DeleteAnimatorTransition` | 过渡增删（normal / anyState / entry） |
| `SetAnimatorTransitionProperties` | 修改退出时间、持续时间、条件等 |
| `AnimatorParameter` | 参数管理（add / remove / set） |
| `CreateBlendTree` | 创建 Blend Tree（1D / 2D） |
| `SetBlendTreeProperties` | 修改已有 Blend Tree 的属性与子动画 |

### 资产（19）

| 工具 | 说明 |
|------|------|
| `GetSelectedAssetInfo` | 获取 Project 面板当前选中的资产信息 |
| `GetAllAssetsInDirectory` | 遍历指定目录下的所有资产 |
| `SearchAssetsByName` | 按名称搜索资产路径（支持同名） |
| `ReadFiles` | 批量读取文本文件（UTF-8） |
| `ReadImage` | 读取项目中的图片 |
| `WriteFiles` | 批量写入 / 修改文件（新建用 overwrite，改现有文件用 replace） |
| `CreateDirectories` / `MoveDirectories` | 批量创建 / 移动文件夹 |
| `DeleteAssets` / `MoveAssets` / `RenameAsset` | 删除 / 移动 / 重命名资产 |
| `CreateMaterial` / `AlterMaterial` / `GetMaterialInfo` | 材质创建、修改与查询（含 Shader 与属性） |
| `CreatePrefabs` / `InstantiatePrefab` | 保存预制体 / 实例化预制体到场景 |
| `GetScriptableObjectInfo` | 读取 ScriptableObject 的序列化字段（名、类型、值） |
| `CreateScriptableObject` | 按类型名创建 `.asset` 文件 |
| `SetScriptableObjectProperty` | 修改 SO 字段，支持数组下标路径如 `phases[0].field` |

---

## 添加自定义工具

实现 `IToolProvider` 即可被自动发现，不需要改插件现有代码：

```csharp
using UnityEditorAIAssistant.Tools;

public class MyTool : IToolProvider
{
    private IToolEnvironment _env;

    public void RegisterTools(ToolRegister toolRegister)
    {
        _env = toolRegister.ToolEnvironment;
        toolRegister.AddSyncTool("MyHello", "打个招呼", new ToolArguments(), MyHello);
    }

    private string MyHello(string args) => Utility.Success("hello");
}
```

### 带参数

```csharp
toolRegister.AddSyncTool(
    "RenameObject",
    "重命名游戏对象",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            { "id",   new ToolProperty(ToolType.Integer, "游戏对象 ID") },
            { "name", new ToolProperty(ToolType.String,  "新名字") }
        },
        required = new string[] { "id", "name" }
    },
    RenameObject);
```

`ToolType` 支持 `String / Number / Integer / Boolean / Array / Object`；`Array` 必须传 `items`，`Object` 必须传 `properties`，否则构造时直接抛异常。

### 异步与线程池

```csharp
toolRegister.AddAsyncTool("DownloadSomething", "异步下载", new ToolArguments(),
    async (args) => await DoWorkAsync(args));

toolRegister.AddSyncTool("SlowThing", "耗时同步任务", new ToolArguments(),
    (args) => DoSlowThing(args), useThreadPool: true);
```

### 返回图片给模型

```csharp
return Utility.SuccessWithImages("截图完成", new[] { Utility.ToDataUrl(pngBytes) }, "high");
```

工具返回值统一是 `object`：普通工具返回 JSON 字符串（`Utility.Success` / `Utility.Fail`），需要回传图片的工具返回内容块数组，Core 会把它拆成带图片的 `MessageContent` 发给模型。

### 读取功能开关 / 申请确认

```csharp
bool canImage = _env.Config.EnableImageInput;   // 图片输入开关
bool canWeb   = _env.Config.EnableWebSearch;    // 网络搜索开关

if (!Utility.ShowConfirmDialog(_env, "确认", "要删除 3 个对象", "确定", "取消"))
    return Utility.Fail("用户取消");

_env.NotifyAssetModified();                     // 标记需要刷新资产
```

`NotifyAssetModified()` 会把资产刷新合并到本轮工具链结束之后统一执行。

---

## 架构一览

![UnityEditorAIAssistant 架构图](docs/architecture.svg)


| 层 | 主要位置 | 职责 |
|----|----------|------|
| ① View 层 | `GUI/EditorAssistantWindow.cs`、`EditorAssistantWindow.uxml/.uss`、`IEditorAssistantView.cs`、`MarkdownVisualElementBuilder.cs`、`ToolsSettingsWindow.cs` | UI Toolkit 界面、对话渲染、缩略图、Token 进度、输入交互、Markdown 渲染 |
| ② Presenter 层 | `Core/EditorAssistantPresenter.cs` | 桥接 View 与 Model：组装 `MessageContent`、暂存待发图片、把 `MessageList` 转成 `MessageItemViewModel`、把用户操作翻译成模型调用 |
| ③ Model 层 | `Core/EditorAssistantCore.cs`、`EditorAssistantNetworkClient.cs`、`LLMDataTypes.cs`、`MCPServer.cs` | 配置与历史持久化、工具注册与执行、工具链循环、Token 统计、程序集锁与资产刷新；HTTP/SSE 客户端、数据模型与 MCP Server 同属该层 |
| ④ Tool 层 | `Tool/**`（`ToolRegister.cs`、`IToolEnvironment.cs`、`Utility.cs`、各 `*Tool/` 目录） | 66 个工具的实现，`IToolProvider` + `TypeCache` 自动注册与调用分发 |
| ⑤ Unity Editor API | UnityEditor / 项目资产 | 场景、组件、资产、动画、光照、Undo、EditorPrefs 等宿主能力 |

层与层之间是**两个方向**：图中左侧灰色粗箭头为「下行调用」，右侧绿色粗箭头为「上行回传」；同一层内部也有明确的调用方向：

| 调用方向 | 内容 |
|----------|------|
| View → Presenter | `SendUserMessage(text)` |
| Presenter → View | `UpdateMessages` · `SetRequsetState` · `SetTokenStats` · `SetErrorBanner` |
| Presenter → Model | `SendMessageToLLM` · `ApplyConfig` · `UpdateMCPServerState` |
| Model → Presenter | `OnDataChanged` · `OnErrorOccurred` · `OnCancelled` · `OnResponseCompleted` |
| Model → Tool | `ExecuteToolCallAsync(名称, 参数)` |
| Tool → Model | JSON 字符串，或含图片的内容块数组 |
| Tool → Unity | 读写场景 / 组件 / 资产 |
| Unity → Tool | 执行结果 · Undo 记录 · 刷新完成 |
| View 层内部 | `EditorAssistantWindow` 用 `MarkdownVisualElementBuilder` 渲染回复、打开 `ToolsSettingsWindow`，并按 `IEditorAssistantView` 的约定更新界面 |
| Presenter 层内部 | `EditorAssistantPresenter` 产出 `MessageItemViewModel` 交给 View |
| Model 层内部 | `EditorAssistantCore` 调 `LLMNetworkClient` 发请求、调 `MCPServer` 启停、以 `LLMDataTypes` 为消息模型 |
| Tool 层内部 | `ToolRegister` 按名分发到各工具族，工具族调 `Utility` 做确认与返回值包装 |

### 一次请求发生了什么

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

---

## 数据落盘与配置项

| 位置 | 内容 |
|------|------|
| `Library/LLM_Context.json` | 对话历史（`Message` 列表，含图片 base64） |
| `EditorPrefs ▸ LLM_*` | API 地址、Key、模型名、开关、思考强度、工具上限、上下文长度、Token 统计 |
| `EditorPrefs ▸ LLM_WEBSEARCH_*` | 搜索引擎、SearXNG 地址、Tavily Key / 结果数 / 深度 |
| `EditorPrefs ▸ MCP_*` | MCP 启用、端口、自动批准 |
| `EditorPrefs ▸ LLM_LOCALE` | 界面语言 |
| `SessionState ▸ ASSET_REFRESH` | 标记「工具链改过资产」，窗口重建后注入刷新完成通知 |

---

## 目录结构

```text
UnityEditorAIAssistant/
├── Core/
│   ├── EditorAssistantCore.cs            # Model：对话、工具循环、持久化
│   ├── EditorAssistantPresenter.cs       # Presenter：视图模型与用户操作桥接
│   ├── EditorAssistantNetworkClient.cs   # HTTP / SSE 客户端
│   ├── LLMDataTypes.cs                   # 数据模型与 JSON 转换
│   └── MCPServer.cs                      # 内置 MCP Server
├── GUI/
│   ├── EditorAssistantWindow.cs          # View：主窗口
│   ├── EditorAssistantWindow.uxml/.uss   # 界面结构与样式
│   ├── IEditorAssistantView.cs           # View 接口
│   ├── MarkdownVisualElementBuilder.cs   # Markdown 渲染
│   └── ToolsSettingsWindow.cs            # 工具设置窗口
├── Localization/
│   ├── LocalizationManager.cs
│   ├── zh-CN.json
│   └── en-US.json
├── Tool/
│   ├── ToolRegister.cs                   # IToolProvider 与自动注册
│   ├── IToolEnvironment.cs               # 工具运行环境契约
│   ├── Utility.cs                        # 确认框、Success/Fail、路径校验
│   ├── SystemTool/  SceneTool/  GameObjectTool/  ComponentTool/
│   ├── EditorTool/（AnimationTool/  LightingTool/）
│   └── AssetTool/（MaterialTool/  PrefabTool/  ScriptableObjectTool/）
└── docs/
    ├── architecture.png
    └── architecture.svg
```

---

## 许可证

[MIT](LICENSE)
