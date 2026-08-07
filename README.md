# UnityEditorAIAssistant 🧠🎮

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Language](https://img.shields.io/badge/Language-C%23-178600)
![Unity: 2020.3+](https://img.shields.io/badge/Unity-2020.3%2B-000000)

在 Unity Editor 中集成 LLM 的智能对话插件。基于 **Function Calling（工具调用）** 机制，让 AI 直接操控编辑器——创建场景、修改组件、管理资产、编辑动画控制器、控制光照烘焙……一切通过自然语言完成。

**支持模型：** 所有 OpenAI API 兼容的模型（DeepSeek、OpenAI、通义千问、Kimi、GLM 等），同时支持 **ChatCompletions** 与 **Responses** 两种 API 格式。

---

## ✨ 核心特性

| 特性 | 说明 |
|------|------|
| **Function Calling** | 63 个内置工具，覆盖游戏对象/组件/资产/动画/光照/编辑器/系统/网络八大领域 |
| **双 API 格式** | 同时支持 OpenAI ChatCompletions 与新版 Responses API，可下拉切换 |
| **流式传输** | SSE 逐 token 实时显示 AI 回复与思考过程 |
| **深度思考** | 支持模型的 reasoning/thinking 能力，思考中自动展开、完成后自动折叠 |
| **网络搜索** | 支持 SearXNG（自托管）与 Tavily（云服务）双引擎，让 AI 获取实时信息 |
| **工具自动发现** | `TypeCache` 编译期缓存反射，实现 `IToolProvider` 即可自动注册，零配置 |
| **工具链自动循环** | AI 可连续调用多个工具（默认上限 10 次），全部执行完再给最终答复 |
| **对话持久化** | 自动保存会话历史到 `Library/LLM_Context.json`，重启不丢 |
| **Markdown 渲染** | 代码块可复制、表格展示、标题着色、行内富文本 |
| **Token 统计** | 实时显示 Prompt/Completion/Cache 用量、缓存命中率与上下文进度条（绿/黄/红三色） |
| **Undo 支持** | 关键操作（删除、属性修改等）支持 Unity Undo 撤销 |
| **资产延迟刷新** | 工具链全部执行完毕后才统一 `AssetDatabase.Refresh()`，避免频繁卡顿 |
| **资产刷新感知** | 编译刷新完成后自动向 AI 发送系统通知，AI 知道环境已更新 |
| **本地化** | 内置简体中文、美式英文，UI 即时切换 |
| **取消机制** | 随时点击「停止」中断请求，CancellationToken 安全退出 |
| **程序集锁** | 请求期间 `LockReloadAssemblies`，防止编译重载打断对话 |

---

## 🚀 快速开始

### 1. 安装依赖

通过 Package Manager 安装 **Newtonsoft.Json**（`com.unity.nuget.newtonsoft-json`）：

`Window → Package Manager → + → Add package by name...` 输入 `com.unity.nuget.newtonsoft-json`

### 2. 导入脚本

将本仓库全部 `.cs` 文件放入 `Assets/Editor/` 下，**保持目录结构不变**：

```
Assets/Editor/
├── EditorAssistantWindow.cs          # 主窗口（View）
├── EditorAssistantPresenter.cs       # Presenter（MVP 协调层）
├── EditorAssistantCore.cs            # 核心调度（Model）
├── EditorAssistantNetworkClient.cs   # HTTP/SSE 网络层（双 API 格式）
├── LLMDataTypes.cs                   # 数据模型（Message/Tool/Config 等）
├── MarkdownRenderer.cs               # Markdown 富文本渲染器
├── ToolsSettingsWindow.cs            # 工具设置窗口（搜索配置）
├── Localization/
│   ├── LocalizationManager.cs        # 本地化管理器
│   ├── zh-CN.json                    # 简体中文
│   └── en-US.json                    # 美式英文
└── Tool/
    ├── ToolRegister.cs               # 注册中心 + IToolProvider 接口
    ├── Utility.cs                    # 通用工具（路径校验/确认弹窗/ID 转换）
    ├── SystemTool/                   # 系统与网络工具
    ├── GameObjectTool/               # 游戏对象工具
    ├── SceneTool/                    # 场景工具
    ├── ComponentTool/                # 组件工具
    ├── EditorTool/                   # 编辑器工具（含 AnimationTool / LightingTool）
    └── AssetTool/                    # 资产管理工具（含 MaterialTool / PrefabTool / ScriptableObjectTool）
```

> 本仓库只包含最新架构（`EditorAssistant*`），不再包含旧版文件，导入后可直接编译使用。

### 3. 打开窗口

菜单栏 **Tools → AI 游戏开发助手**

### 4. 配置 API

在窗口顶部的 **API 设置** 折叠面板中填写：

| 字段 | 说明 |
|------|------|
| **API 格式** | `ChatCompletions`（OpenAI 标准）或 `Responses`（OpenAI 新版 API） |
| **API URL** | LLM API 端点，默认 `https://api.deepseek.com/v1/chat/completions` |
| **API Key** | 你的 API 密钥（密码框显示） |
| **模型名称** | 使用的模型名，如 `deepseek-v4-flash`、`gpt-4o` |
| **上下文长度** | 模型最大上下文 token 数（默认 128000），用于进度条计算 |

### 5. 开始对话

在底部输入框输入需求，点击 **发送**。就这么简单。

---

## 🎮 使用指南

### 界面布局

```
┌─────────────────────────────────────────────┐
│ ▸ API 设置（折叠）                            │
│ ▸ 功能设置（折叠）                            │
│ ─────────────────────────────────────────── │
│ 对话历史                                     │
│   🧑 你: 帮我建一个场景…                      │
│   🤖 AI: [思考过程 ▾] [回复内容]              │
│   🛠 [✅ 成功] CreatePrimitive ▾             │
│ ─────────────────────────────────────────── │
│ 上下文: 12,345 / 128,000 tokens (9.6%) ███  │
│ [输入框…]                                    │
│ [发送] [清空对话]                             │
└─────────────────────────────────────────────┘
```

- **工具调用结果**以折叠卡片显示：绿色 `✅ 成功` / 红色 `❌ 失败`（解析到 JSON 时），点击可展开查看详情
- **思考过程**在思考时自动展开，完成后自动折叠，可手动展开查看完整 reasoning
- **上下文进度条**：<70% 绿色，70-90% 黄色，>90% 红色；滚动到底部自动跟随（手动上滚即暂停跟随）

### 功能设置

| 字段 | 说明 |
|------|------|
| **流式传输** | 开启后 SSE 逐 token 实时显示回复 |
| **深度思考** | 开启后显示模型的 reasoning_content（思考过程） |
| **思考强度** | Low / Medium / High / XHigh / Max，影响推理投入 |
| **最大工具调用次数** | 单轮对话 AI 连续调工具的上限（默认 10） |
| **语言** | zh-CN / en-US 即时切换 |
| **工具设置** | 打开 Web 搜索配置窗口 |

### 网络搜索配置

点击「工具设置」打开配置窗口：

- **总开关**：启用后才允许 AI 调用 `WebSearch`
- **SearXNG**（默认）：填写自建实例 URL（默认 `http://127.0.0.1:8080`）
- **Tavily**：填写 API Key，配置最大结果数（1-10）与搜索深度（basic/advanced）

### 使用示例

```
🎯 "帮我建一个场景：地面用 Plane，上面摆 3 个不同颜色的球体"
🎯 "给玩家添加 Rigidbody，质量设为 10"
🎯 "生成一个移动脚本放在 Assets/Scripts/ 下，用 WASD 控制"
🎯 "帮我把 Console 报错读出来分析一下"
🎯 "搜索一下 Unity 6 的新特性"
🎯 "创建一个 Blend Tree，用速度控制 Idle→Walk→Run 的混合"
🎯 "把场景里所有灯光改为暖色调，然后烘焙光照"
🎯 "在 Assets 里按名字搜索 Player 相关的资产"
```

### ⚠️ 使用注意事项

1. **涉及引擎操作必须调工具**：系统提示词要求 AI 操控引擎时调用工具，不要只给文字步骤
2. **写文件后等刷新**：`WriteFiles` 等工具完成后 AI 会停止对话，等 Unity 编译 + 资产刷新完成（此时窗口会自动收到系统通知继续）
3. **不要手动操作 Unity**：请求进行中输入框禁用，等待期间避免手动改动场景（可能造成状态错乱）
4. **Markdown 限制**：由于渲染器限制，表格内不能有多行代码块；标题最多三级

---

## 🛠️ 工具清单（63 个）

### 系统工具（3）

| 工具名 | 功能 |
|--------|------|
| `WebSearch` | 通过 SearXNG / Tavily 搜索引擎获取实时信息 |
| `WebFetch` | 访问网页并获取内容（类似 curl） |
| `GetLocalTime` | 获取计算机本地时间（日期、时间、星期等） |

### 游戏对象工具（10）

| 工具名 | 功能 |
|--------|------|
| `GetAllGameObjectsInfo` | 获取场景中所有游戏对象信息（name/transform/layer/tag/active/is_static/components/parent） |
| `GetSelectedGameObjectsInfo` | 获取选中游戏对象信息 |
| `GetGameObjectDetailInfo` | 按 ID 获取指定游戏对象的详细信息 |
| `GetIdsByName` | 通过名称获取游戏对象 ID（支持重名，返回多个） |
| `GetSceneViewVisibleGameObjects` | 获取 Scene 视口内可见的含渲染器对象 |
| `GetGameViewVisibleGameObjects` | 获取 Game 视口内可见的含渲染器对象 |
| `CreateGameObject` | 创建空白游戏对象 |
| `CreatePrimitive` | 创建基础几何体（Cube/Sphere/Cylinder/Capsule/Plane/Quad） |
| `AlterGameObject` | 修改对象属性（位置/旋转/缩放/父级/激活/标签/层级） |
| `DeleteGameObjects` | 批量删除（确认弹窗 + Undo） |

### 组件工具（5）

| 工具名 | 功能 |
|--------|------|
| `AddComponent` | 添加组件（自动搜索所有程序集） |
| `RemoveComponent` | 删除组件（弹窗确认 + Undo） |
| `GetComponentInfo` | 反射读取组件字段/属性/方法签名及当前值 |
| `SetComponentProperty` | 智能修改属性（自动解析 int/float/bool/Enum/Vector/Color） |
| `SetComponentReference` | 设置组件引用（场景对象或 Project 资产） |

### 场景 / 编辑器工具（3）

| 工具名 | 功能 |
|--------|------|
| `OpenScene` | 打开现有的游戏场景 |
| `GetConsoleMessages` | 读取编辑器控制台日志（支持筛选 error） |
| `HighlightAsset` | 在 Project 面板高亮并选中指定文件/文件夹 |

### 🎬 动画控制器工具（19）

| 工具名 | 功能 |
|--------|------|
| `CreateAnimatorController` | 创建 Animator Controller 文件 |
| `GetAnimatorControllerInfo` | 获取层/参数/状态/过渡完整数据 |
| `AddAnimatorLayer` | 添加动画层 |
| `SetAnimatorLayerProperties` | 修改图层属性（weight/blending/mask/IK Pass） |
| `DeleteAnimatorLayer` | 删除图层（不能删 Base Layer） |
| `AddSubStateMachine` | 添加子状态机 |
| `DeleteSubStateMachine` | 删除子状态机 |
| `RenameAnimatorNode` | 重命名状态或子状态机 |
| `SetDefaultState` | 设置状态机默认状态 |
| `AddAnimationToAnimator` | 添加动画状态（绑定动画片段） |
| `DeleteAnimatorState` | 删除状态 |
| `SetAnimatorStateProperties` | 修改状态属性（speed/animation/mirror/tag） |
| `SetAnimatorStatePosition` | 设置状态在 Animator 窗口中的位置 |
| `AddAnimatorTransition` | 添加过渡（normal/anyState/entry） |
| `DeleteAnimatorTransition` | 删除过渡 |
| `SetAnimatorTransitionProperties` | 修改过渡属性（exit time/duration/conditions） |
| `AnimatorParameter` | 参数管理（add/remove/set，Float/Int/Bool/Trigger） |
| `CreateBlendTree` | 创建 Blend Tree（1D/2D SimpleDirectional/2D Freeform） |
| `SetBlendTreeProperties` | 修改 Blend Tree 属性/子动画 |

### ☀️ 光照工具（6）

| 工具名 | 功能 |
|--------|------|
| `GetLightingStatus` | 获取光照烘焙状态（是否烘焙中、进度） |
| `BakeLighting` | 开始异步烘焙场景光照 |
| `CancelLightingBake` | 取消正在进行的烘焙 |
| `ClearLightingData` | 清除当前场景所有光照贴图数据 |
| `OpenLightingWindow` | 打开 Lighting 窗口 |
| `SetLightingSetting` | 修改光照设置（分辨率/图集/采样/烘焙器/弹射次数等） |

### 📦 资产管理工具（14）

| 工具名 | 功能 |
|--------|------|
| `GetSelectedAssetInfo` | 获取 Project 面板选中资产信息 |
| `GetAllAssetsInDirectory` | 递归列出指定目录下所有资产 |
| `SearchAssetsByName` | 按名称搜索资产（支持同名，返回全部） |
| `RenameAsset` | 重命名资产 |
| `ReadFiles` | 异步批量读取文件（支持编码/读取方式） |
| `WriteFiles` | 异步批量写入/修改文件（overwrite/replace 模式） |
| `CreateDirectories` | 批量创建文件夹 |
| `MoveAssets` | 批量移动资产 |
| `MoveDirectories` | 批量移动文件夹 |
| `DeleteAssets` | 批量删除资产 |
| `CreateMaterial` | 创建材质 |
| `AlterMaterial` | 修改材质（shader/颜色/纹理/向量属性） |
| `GetMaterialInfo` | 获取材质完整信息 |
| `CreatePrefabs` | 将场景对象保存为预制体 |

### 🧩 ScriptableObject 工具（3）

| 工具名 | 功能 |
|--------|------|
| `CreateScriptableObject` | 创建 ScriptableObject 资产 |
| `GetScriptableObjectInfo` | 读取 ScriptableObject 资产信息 |
| `SetScriptableObjectProperty` | 修改 ScriptableObject 属性 |

---

## 🏗️ 架构设计

### 整体流程

```
用户输入
  ↓
EditorAssistantWindow (View / EditorWindow)
  └─ OnGUI()
       ↓
EditorAssistantPresenter (Presenter)
  └─ SendMessageToLLM()
       ↓
EditorAssistantCore (Model / 核心调度)
  ├─ MessageList 追加用户消息
  └─ 按 Config.ApiFormat 分发：
  │   ├─ ChatCompletions → GetChatCompletionsFormatLLMResponseAsync()
  │   └─ Responses      → GetResponsesFormatLLMResponsesAsync()
       ↓
EditorAssistantNetworkClient ──HTTP/SSE──→ LLM API
  ├─ ChatCompletions 格式：POST /chat/completions
  └─ Responses 格式：POST /responses
       ↓
  解析响应 → 提取 tool_calls / reasoning / content
├─ tool_calls? → ExecuteToolCallAsync()
│     ↓
│   _toolFunctionMap[name] → 执行工具函数
│     ↓
│   工具结果 → 追加为 tool 角色消息
│     ↓
│   递归下一轮请求（直到 finish_reason=stop 或达到次数上限）
│
└─ 正常结束 → 解锁程序集 + 统一 AssetDatabase.Refresh()
     ↓
  （刷新完成 → 窗口自动注入系统通知 → AI 感知环境已更新）
```

### 目录职责

| 层 | 文件 | 职责 |
|----|------|------|
| **View** | `EditorAssistantWindow.cs` | EditorWindow UI：设置面板、对话渲染、Token 统计、输入框 |
| **Presenter** | `EditorAssistantPresenter.cs` | View 与 Model 的桥接，暴露只读接口，转发事件 |
| **Model** | `EditorAssistantCore.cs` | 对话管理、工具注册表、工具调用循环、Token 统计、持久化 |
| **Network** | `EditorAssistantNetworkClient.cs` | HttpClient 复用、SSE 流式解析、双 API 格式序列化 |
| **Data** | `LLMDataTypes.cs` | Message/Tool/ToolArguments/ToolProperty/Usage 等全部模型 |
| **Render** | `MarkdownRenderer.cs` | Markdown → 富文本渲染，代码块可复制 |
| **Registry** | `Tool/ToolRegister.cs` | 注册中心 + IToolProvider 接口 + TypeCache 自动发现 |

### 关键设计要点

- **MVP 架构**：View ↔ Presenter ↔ Model 清晰分层，UI 与逻辑解耦
- **TypeCache 自动发现**：Unity 编译期缓存反射，启动自动注册所有 `IToolProvider` 实现，加新工具无需改任何现有代码
- **双 API 格式**：`LLMConfig.ApiFormat` 切换 ChatCompletions / Responses，网络层自动适配请求与解析
- **工具链自动循环**：支持 AI 连续调用多个工具，全部执行完后再给最终答复
- **统一刷新策略**：`_pendingAssetRefresh` 标记 → 工具链结束后一次 `AssetDatabase.Refresh()`，刷新完成后通过 SessionState 通知窗口注入系统消息
- **Domain Reload 安全**：`OnEnable` 重建 Presenter 与 Model，状态自动恢复
- **取消令牌**：`CancellationTokenSource` 安全中断，不残留请求
- **安全防护**：文件操作限定项目根目录内（`IsPathInProject` 校验）；删除操作弹确认框（支持"本轮全部确认"）；资产路径防穿越

---

## 🔌 如何添加自定义工具

工具系统由 **`IToolProvider` 接口 + `TypeCache` 自动发现** 驱动：只要实现接口，Unity 启动时自动扫描并注册，**不需要修改任何现有代码**。

### 三步添加一个工具

#### ① 新建工具类文件

在 `Assets/Editor/` 下任意位置（建议放在 `Tool/` 对应子目录）新建 C# 文件：

```csharp
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Tools;

namespace UnityEditorAIAssistant.Tools
{
    // 实现 IToolProvider 接口即可被自动发现
    public partial class MyTool : IToolProvider
    {
        public void RegisterTools(ToolRegister toolRegister)
        {
            // ② 在这里注册工具（见下文）
        }
    }
}
```

> 类名不一定要叫 `MyTool`，也可以是 `MyCustomTools`；`partial class` 便于按功能拆文件组织。

#### ② 在 `RegisterTools` 中注册

**注册同步工具**（快速、不阻塞）：

```csharp
public void RegisterTools(ToolRegister toolRegister)
{
    toolRegister.AddSyncTool(
        "GetUnityVersion",                    // 工具名（AI 调用时使用的名字，唯一）
        "获取当前 Unity 编辑器的版本号",       // 功能描述（AI 决定何时调用它的依据）
        null,                                 // 参数定义（无参数传 null）
        GetUnityVersion                       // 实现方法（string 参数，string 返回值）
    );
}

private string GetUnityVersion(string args)
{
    return Utility.Success(UnityEngine.Application.unityVersion);
}
```

**注册带参数的同步工具**：

```csharp
toolRegister.AddSyncTool("CreateSphere",
    "在场景中创建一个球体，可指定名称、半径和位置",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            { "name", new ToolProperty(ToolType.String, "球体名称，默认 Sphere") },
            { "radius", new ToolProperty(ToolType.Number, "球体半径，默认 0.5") },
            { "position", new ToolProperty(ToolType.String, "世界坐标 [x, y, z]，默认 [0, 0, 0]") }
        },
        required = new string[] { "name" }    // 必填参数（可选）
    },
    CreateSphere);
```

**注册异步工具**（网络请求 / 文件 I/O 必须用异步，避免卡死编辑器）：

```csharp
toolRegister.AddAsyncTool("DownloadTexture",
    "从 URL 下载纹理并保存到 Assets 目录",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            { "url", new ToolProperty(ToolType.String, "图片下载地址") },
            { "save_path", new ToolProperty(ToolType.String, "保存路径，如 Assets/Textures/xx.png") }
        },
        required = new string[] { "url", "save_path" }
    },
    DownloadTextureAsync);
```

#### ③ 实现工具函数

**同步工具**：签名固定为 `string 方法名(string args)`，`args` 是 LLM 生成的参数 JSON 字符串：

```csharp
private string CreateSphere(string args)
{
    try
    {
        var j = JObject.Parse(args);
        string name = j["name"]?.ToString() ?? "Sphere";

        // 创建球体...
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;

        // 返回结构化结果（LLM 会读取并据此决策）
        return Utility.Success($"已创建球体 {name}，ID={Utility.GetGameObjectId(go)}");
    }
    catch (Exception e)
    {
        // 失败返回原因而非抛异常——LLM 需要知道发生了什么
        return Utility.Fail($"创建球体失败: {e.Message}");
    }
}
```

**异步工具**：签名固定为 `async Task<string> 方法名(string args)`：

```csharp
private async Task<string> DownloadTextureAsync(string args)
{
    try
    {
        var j = JObject.Parse(args);
        string url = j["url"].ToString();
        string savePath = j["save_path"].ToString();

        using (var client = new HttpClient())
        {
            var bytes = await client.GetByteArrayAsync(url);
            File.WriteAllBytes(Utility.GetSafeAbsolutePath(savePath), bytes);
        }

        // 标记资产已修改 → 本轮工具链结束后自动 AssetDatabase.Refresh()
        AssetTool.AssetModificationTracker.MarkAssetModified();

        return Utility.Success($"纹理已下载到 {savePath}");
    }
    catch (Exception e)
    {
        return Utility.Fail($"下载失败: {e.Message}");
    }
}
```

完成！重启编辑器（或等脚本编译完成）后，AI 就能调用你的新工具了。

---

### 📐 参数定义详解

**`ToolArguments`** — 工具参数集合：

| 字段 | 类型 | 说明 |
|------|------|------|
| `type` | `string` | 固定 `"object"`（JSON Schema 顶层） |
| `properties` | `Dictionary<string, ToolProperty>` | 参数名 → 参数定义 |
| `required` | `string[]` | 必填参数名列表（可选，但强烈建议） |

**`ToolProperty`** — 单个参数定义：

| 字段 | 类型 | 说明 |
|------|------|------|
| `type` | `string` | `string` / `number` / `integer` / `boolean` / `array` / `object` |
| `description` | `string` | **【核心】参数含义描述**——LLM 完全依赖它理解参数，写清格式、默认值、示例 |
| `enum` | `string[]` | （可选）枚举限制，AI 只能从这些值中选 |
| `items` | `ToolProperty` | （`array` 必填）数组元素定义 |
| `properties` | `Dictionary<string, ToolProperty>` | （`object` 必填）嵌套子属性定义 |
| `required` | `string[]` | （仅 `object`）子属性必填列表 |

**构造函数重载：**

```csharp
// 基础类型
new ToolProperty(ToolType.String, "文件名")

// 带枚举限制
new ToolProperty(ToolType.String, "渲染管线", new[] { "Standard", "URP", "HDRP" })

// 数组类型 — 必须传 items
new ToolProperty(ToolType.Array, "文件列表",
    items: new ToolProperty(ToolType.String, "文件相对路径"))

// 嵌套对象 — 必须传 properties（可再套 required）
new ToolProperty(ToolType.Object, "写入操作",
    properties: new Dictionary<string, ToolProperty>
    {
        { "file_path", new ToolProperty(ToolType.String, "文件相对路径") },
        { "content",   new ToolProperty(ToolType.String, "文件内容") }
    },
    required: new[] { "file_path", "content" })
```

> 构造函数内置防呆校验：`array` 不传 `items`、`object` 不传 `properties`、非 object 设 `required` 都会直接抛异常。

---

### 💡 工具开发最佳实践

1. **同步 vs 异步**：纯计算、编辑器 API 操作用 `AddSyncTool`；网络请求、文件读写、耗时操作用 `AddAsyncTool`
2. **`description` 决定 AI 会不会用你的工具**——写清楚：什么场景调用、每个参数的含义、格式与示例、可能的失败原因
3. **必填参数必须加 `required`**，否则 AI 可能选择性忽略，导致工具内部到处判空
4. **返回结构化 JSON**：成功用 `Utility.Success(content)`，失败用 `Utility.Fail(reason)`——UI 会据此显示绿色/红色卡片，LLM 也能清晰判断结果
5. **失败返回原因而不是抛异常**：异常会被上层捕获转为错误串，但显式返回原因能让 AI 理解并自我修正
6. **修改资产要标记刷新**：文件写入/资产变更后调用 `AssetTool.AssetModificationTracker.MarkAssetModified()`，工具链结束后统一刷新，避免频繁 Refresh 卡顿
7. **破坏性操作弹确认框**：用 `Utility.ShowConfirmDialog(title, message, okText, cancelText)`，支持用户勾选"本轮全部确认"
8. **路径安全**：读写文件用 `Utility.GetSafeAbsolutePath(relativePath)` 或先 `Utility.IsPathInProject()` 校验，防止越出项目根目录
9. **同步工具内可直接调用 Unity API**（`AssetDatabase`、`Selection`、`EditorSceneManager` 等），但耗时操作务必异步化
10. **对象 ID 兼容 Unity 6**：场景对象 ID 用 `Utility.GetGameObjectId(go)` / `Utility.IdToObject(id)`，自动适配新旧 API

---

## ❓ 常见问题

**Q：从旧版升级后编译报错或出现两个「AI 游戏开发助手」菜单？**
旧版（`UnityEditorAIAssistantWindow.cs`、`LLMEditorAssistant.cs`、`LLMEditorAssistantPresenter.cs`、`LLMNetworkClient.cs`）与新架构存在同名类、同名菜单冲突。请删除这四个旧文件后重新编译；当前仓库已不再包含旧版文件。

**Q：AI 不会调用某个工具怎么办？**
检查该工具 `description` 是否写清了适用场景；参数描述是否给了格式示例。LLM 完全靠描述理解工具。

**Q：WebSearch 报 "Web search is not enabled"？**
需要在「工具设置」窗口中启用 Web 搜索总开关并配置 SearXNG 地址或 Tavily Key。

**Q：提示工具调用次数超限？**
`MaxToolCallTimes` 默认 10 次，复杂任务可调大，但要留意 token 消耗。

**Q：请求卡住 / 想中断？**
点击红色「停止」按钮，CancellationToken 会安全取消在途请求。

**Q：支持哪些模型？**
所有 OpenAI API 兼容格式的模型（ChatCompletions 或 Responses）。切换只需改 API URL、模型名和 API 格式。

**Q：对话历史存在哪里？**
`Library/LLM_Context.json`（项目 Library 目录，不入版本库）。

---

## 📄 许可证

MIT License — 详见 [LICENSE](LICENSE)

---

*Made with ❤️ by evilAI · MIT License*
