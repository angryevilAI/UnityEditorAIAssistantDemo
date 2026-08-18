# UnityEditorAIAssistant

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Language](https://img.shields.io/badge/Language-C%23-178600)
![Unity](https://img.shields.io/badge/Unity-UI%20Toolkit-000000)

UnityEditorAIAssistant 是一个运行在 Unity Editor 中的 LLM 智能开发助手插件。它基于 Function Calling（工具调用）机制，让 AI 直接操作编辑器：搭建场景、修改组件、管理资产、编辑 Animator Controller、控制光照烘焙、读取 Console、读写脚本文件等，都可以通过自然语言完成。

插件兼容所有 OpenAI API 格式的模型（DeepSeek、OpenAI、通义千问、Kimi、GLM 等），同时支持 ChatCompletions 与 Responses 两种 API 格式。界面使用 UI Toolkit 构建，不再支持 Unity 2020 与旧版 IMGUI 界面。

---

## 核心特性

| 特性 | 说明 |
|------|------|
| Function Calling | 内置 63 个工具，覆盖系统、游戏对象、组件、资产、场景、动画、光照、编辑器、ScriptableObject 等领域 |
| 双 API 格式 | 支持 OpenAI ChatCompletions 与 Responses API，可在界面中切换 |
| 流式传输 | SSE 逐 token 实时显示 AI 回复 |
| 深度思考 | 支持 reasoning/thinking，思考过程可展开查看 |
| 网络搜索 | 支持 SearXNG 自建实例与 Tavily 云服务 |
| 工具自动发现 | 通过 TypeCache 自动扫描所有 IToolProvider，实现即自动注册 |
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
| 内置 MCP Server | 监听 localhost 并提供 tools/list、tools/call 等 MCP 能力 |

---

## 环境要求

- 支持 UI Toolkit 的 Unity 版本，建议 Unity 2021.3 LTS 或更高版本
- Newtonsoft.Json 包（`com.unity.nuget.newtonsoft-json`）
- 可访问 OpenAI 兼容 API 的模型服务

不再支持 Unity 2020，仓库中也不包含旧版 IMGUI 界面代码。

---

## 快速开始

### 1. 安装依赖

打开 `Window -> Package Manager`，点击 `+`，选择 `Add package by name...`，输入：

```text
com.unity.nuget.newtonsoft-json
```

### 2. 导入插件

将本仓库根目录下的 `Core`、`GUI`、`Localization`、`Tool` 四个目录连同其中的 `.meta` 文件，原样复制到项目的 `Assets/Editor/` 目录下，保持目录结构不变。例如：

```text
Assets/Editor/UnityEditorAIAssistant/
├── Core/
├── GUI/
├── Localization/
└── Tool/
```

仓库目录结构如下：

```text
UnityEditorAIAssistant/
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

### 4. 配置 API

在主窗口顶部的 API 设置折叠面板中填写配置：

| 字段 | 说明 |
|------|------|
| API 格式 | `Chat Completions`（OpenAI 标准）或 `Responses`（新版 API） |
| API URL | LLM API 端点，默认 `https://api.deepseek.com/v1/chat/completions` |
| API Key | API 密钥，以密码框显示 |
| 模型名称 | 模型名，如 `deepseek-v4-flash`、`gpt-4o` |
| 上下文长度 | 模型最大上下文 token 数，默认 `128000`，用于进度条计算 |

功能设置折叠面板中提供以下开关：

| 字段 | 说明 |
|------|------|
| 流式传输 | 开启后 SSE 逐 token 实时显示回复，默认开启 |
| 深度思考 | 开启后显示 reasoning 思考过程，默认开启 |
| 思考强度 | `Low` / `Medium` / `High` / `XHigh` / `Max`，默认 `High` |
| 最大工具调用次数 | 单轮对话 AI 连续调用工具的上限，默认 `10` |
| 语言设置 | 简体中文 / 美式英文，即时切换 |
| 工具设置 | 打开网络搜索与 MCP Server 配置窗口 |

### 5. 开始对话

在底部输入框输入需求，点击“发送”即可。例如：

```text
帮我建一个场景：地面用 Plane，上面摆 3 个不同颜色的球体
```

---

## 界面说明

主窗口布局：

```text
+------------------------------+
| API 设置（折叠面板）            |
| 功能设置（折叠面板）            |
+------------------------------+
| 对话历史                       |
| [You] 用户消息                |
| [AI] 回复内容                 |
| 工具调用结果 [成功] / [失败]    |
+------------------------------+
| 上下文: 12,345 / 128,000      |
| [输入框] [发送] [停止] [清空]  |
+------------------------------+
```

工具调用结果以折叠卡片显示。工具成功返回时显示“成功”，失败时显示“失败”，可展开查看详细结果。思考过程在 AI 思考时自动展开，完成后自动折叠，也可以手动展开。

上下文进度条根据 `ContextLength` 计算使用比例：低于 70% 为绿色，70% 到 90% 为黄色，高于 90% 为红色。聊天区域默认跟随滚动，手动向上滚动后停止跟随。

### 工具设置窗口

通过主窗口的“工具设置”按钮打开，包含网络搜索与 MCP Server 两组配置。

网络搜索：

| 配置 | 说明 |
|------|------|
| 开启网络搜索 | 总开关，必须开启后 AI 才能调用 `WebSearch` |
| 搜索引擎 | 在 SearXNG 与 Tavily 之间切换 |
| SearXNG | 填写自建实例 URL，默认 `http://127.0.0.1:8080` |
| Tavily | 填写 API Key，配置最大结果数（1 到 10）与搜索深度（basic / advanced） |

MCP Server：

| 配置 | 说明 |
|------|------|
| 启用 MCP 服务器 | 开关 MCP Server 生命周期 |
| MCP 服务器端口 | 默认 `8080`，修改后自动应用 |
| 自动批准 MCP 服务器操作 | 开启后 MCP 工具调用不再逐条弹确认框 |

---

## 内置 MCP Server

插件内置了基于 `HttpListener` 的 MCP Server，默认监听：

```text
http://127.0.0.1:8080/
```

支持能力：

| 项目 | 说明 |
|------|------|
| 协议版本 | `2024-11-05`、`2025-03-26`、`2025-06-18` |
| 方法 | `initialize`、`tools/list`、`tools/call` |
| SSE | 支持 SSE 会话，见 `Mcp-Session-Id` |
| CORS | 已启用跨域响应头 |
| 会话管理 | 会话 30 分钟无活动后清理，SSE 每 15 秒发送心跳 |
| 工具执行 | `tools/call` 在主线程执行，可调用插件已注册的全部工具 |
| 自动批准 | 开启后工具调用不再弹确认框，否则由 Unity 弹窗确认 |

MCP Server 会在程序集重载前自动停止，避免 Domain Reload 后端口被旧实例占用。端口被占用时会输出警告，可通过更换端口或关闭占用进程解决。

---

## 工具清单（63 个）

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

### 场景与编辑器工具（3）

| 工具名 | 功能 |
|--------|------|
| `OpenScene` | 打开现有游戏场景 |
| `GetConsoleMessages` | 读取编辑器 Console 日志，支持筛选 error |
| `HighlightAsset` | 在 Project 面板高亮并选中文件或文件夹 |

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

### 光照工具（6）

| 工具名 | 功能 |
|--------|------|
| `GetLightingStatus` | 获取光照烘焙状态与进度 |
| `BakeLighting` | 开始异步烘焙场景光照 |
| `CancelLightingBake` | 取消正在进行的烘焙 |
| `ClearLightingData` | 清除当前场景光照贴图数据 |
| `OpenLightingWindow` | 打开 Lighting 窗口 |
| `SetLightingSetting` | 修改贴图分辨率、图集、采样、烘焙器、弹射次数等 |

### 资产管理工具（14）

| 工具名 | 功能 |
|--------|------|
| `GetSelectedAssetInfo` | 获取 Project 面板选中资产信息 |
| `GetAllAssetsInDirectory` | 递归列出目录下所有资产 |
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

### ScriptableObject 工具（3）

| 工具名 | 功能 |
|--------|------|
| `CreateScriptableObject` | 创建 ScriptableObject 资产 |
| `GetScriptableObjectInfo` | 读取 ScriptableObject 资产信息 |
| `SetScriptableObjectProperty` | 修改 ScriptableObject 属性 |

---

## 架构设计

插件采用 MVP 结构：View 负责 UI，Presenter 负责协调，Core 负责对话与工具调度。

请求流程：

```text
用户输入
  -> EditorAssistantWindow（View）
  -> EditorAssistantPresenter（Presenter）
  -> EditorAssistantCore（模型与调度）
       -> 按 APIFormat 分发
            -> ChatCompletions / Responses
       -> EditorAssistantNetworkClient 发起 HTTP/SSE 请求
  -> 解析 tool_calls / reasoning / content
  -> 有工具调用则执行工具并追加结果，继续下一轮请求
  -> 全部结束后 AssetDatabase.Refresh()
  -> 刷新完成通过系统通知告知 AI
```

目录职责：

| 层 | 位置 | 职责 |
|----|------|------|
| View | `GUI/EditorAssistantWindow.cs` 等 | EditorWindow UI、对话渲染、Token 统计、输入交互 |
| Presenter | `Core/EditorAssistantPresenter.cs` | 桥接 View 与 Model，暴露只读接口 |
| Model | `Core/EditorAssistantCore.cs` | 对话管理、工具注册、工具循环、持久化、Token 统计 |
| Network | `Core/EditorAssistantNetworkClient.cs` | HttpClient、SSE 解析、双 API 序列化 |
| Data | `Core/LLMDataTypes.cs` | Message、Tool、ToolArguments、Usage 等数据模型 |
| Render | `GUI/MarkdownVisualElementBuilder.cs` | Markdown 到 VisualElement 的渲染 |
| Registry | `Tool/ToolRegister.cs` | IToolProvider 接口与 TypeCache 自动发现 |
| MCP | `Core/MCPServer.cs` | HTTP MCP Server 实现 |

关键设计：

- MVP 分层，UI 与逻辑解耦
- `TypeCache` 编译期缓存反射，新增工具无需修改现有注册代码
- 双 API 格式由 `LLMConfig.ApiFormat` 切换，网络层自动适配
- 工具链循环执行，达到 `MaxToolCallTimes` 后停止
- 资产刷新合并到工具链结束后执行
- Domain Reload 时窗口重建 Presenter 与 Model，MCP Server 在程序集重载前自动停止
- 请求期间锁定程序集重载，取消时使用 CancellationToken
- 文件操作限定项目目录内，删除与移动等操作弹确认框

---

## 添加自定义工具

实现 `IToolProvider` 接口即可被自动发现，不需要修改插件现有代码。

### 注册同步工具

```csharp
using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Tools;

public partial class MyTool : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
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

    AssetTool.AssetModificationTracker.MarkAssetModified();
    return Utility.Success($"纹理已下载到 {savePath}");
}
```

网络请求与文件 I/O 应使用异步工具，避免阻塞编辑器线程。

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
6. 修改资产后调用 `AssetTool.AssetModificationTracker.MarkAssetModified()`，统一延迟刷新
7. 破坏性操作使用 `Utility.ShowConfirmDialog` 弹确认框
8. 文件路径使用 `Utility.GetSafeAbsolutePath` 或先做 `Utility.IsPathInProject` 校验
9. 场景对象 ID 使用 `Utility.GetGameObjectId` / `Utility.IdToObject`，自动兼容不同 Unity 版本

---

## 常见问题

**Q：AI 不会调用某个工具怎么办？**

检查该工具的 `description` 是否写清了适用场景与参数示例。LLM 完全依靠描述理解工具，描述模糊时可能选出错误工具或直接跳过。

**Q：WebSearch 提示 Web search is not enabled？**

在“工具设置”窗口中开启网络搜索总开关，并配置 SearXNG 地址或 Tavily API Key。

**Q：MCP Server 提示端口已被占用？**

关闭占用端口的进程，或将 MCP Server 端口改为其他值。程序集重载前插件会自动停止 MCP Server，因此正常编译后不应遗留旧实例。

**Q：提示工具调用次数超限？**

`MaxToolCallTimes` 默认 10，复杂任务可调大，同时注意 token 消耗。

**Q：请求卡住或想中断？**

点击“停止”按钮，CancellationToken 会安全取消在途请求。

**Q：支持哪些模型？**

所有 OpenAI API 兼容格式的模型都可用。只需修改 API 格式、API URL、API Key 与模型名称。

**Q：对话历史存在哪里？**

`Library/LLM_Context.json`，位于项目 Library 目录，不会进入版本库。

**Q：Unity 2020 可以使用吗？**

不支持。当前版本基于 UI Toolkit 构建，已移除 IMGUI 旧版界面；Unity 2020 项目请使用历史提交中的旧版本。

---

## 许可证

MIT License，详见 [LICENSE](LICENSE)。
