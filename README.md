# UnityEditorAIAssistant 🧠🎮

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Language](https://img.shields.io/badge/Language-C%23-178600)
![Unity: 2020.3+](https://img.shields.io/badge/Unity-2020.3%2B-000000)

[🇬🇧 **English**](#english)


在 Unity Editor 中集成 LLM 的智能对话插件。基于 Function Calling 机制，让 AI 直接操控编辑器——创建场景、修改组件、管理资产、搜索网络，一切通过自然语言完成。

**支持模型：** OpenAI API 兼容的模型

---

## 🚀 快速开始

1. **安装依赖** — Package Manager 安装 `com.unity.nuget.newtonsoft-json`
2. **导入脚本** — 全部 `.cs` 放入 `Assets/Editor/`
3. **打开窗口** — 菜单 **Tools → AI 游戏开发助手**
4. **配置 API** — 在窗口中填写 API URL / Key / 模型名
5. **开始对话** — 输入需求，点击发送

> 切换模型只需修改 API URL 和模型名。
> 默认 API 指向 DeepSeek：`https://api.deepseek.com/v1/chat/completions`

---

## ✨ 核心特性

| 特性 | 说明 |
|------|------|
| **Function Calling** | 29 个内置工具，覆盖场景/组件/资产/编辑器全方位操作 |
| **流式传输** | 实时显示 AI 回复和思考过程，无需等待完整响应 |
| **深度思考** | 支持模型的 reasoning/thinking 能力 |
| **网络搜索** | 支持 SearXNG 和 Tavily 两种搜索引擎，让 AI 获取实时信息 |
| **工具扩展** | 基于 `IToolProvider` 接口 + `TypeCache` 自动发现，一行注册 |
| **对话持久化** | 自动保存会话历史到 `Library/LLM_Context.json`，重启不丢 |
| **Markdown 渲染** | 代码块可复制、表格美观展示、内联富文本高亮 |
| **Token 统计** | 实时显示 Prompt/Completion/Cache 用量 |
| **Undo 支持** | 关键操作（删除、修改属性等）支持 Unity Undo 撤销 |
| **资产自动刷新** | 写入文件后自动触发 AssetDatabase 刷新 |

---
## 🧩 项目文件结构

```
Assets/Editor/
├── UnityEditorAIAssistantWindow.cs      # 主窗口 UI
├── LLMEditorAssistantPresenter.cs       # Presenter 层
├── LLMEditorAssistant.cs                # 核心模型
├── LLMNetworkClient.cs                  # 网络客户端
├── LLMDataTypes.cs                      # 数据模型
├── MarkdownRenderer.cs                  # Markdown 渲染
├── ToolsSettingsWindow.cs               # 工具设置窗口
└── Tool/
    ├── ToolRegister.cs                  # 注册系统 + IToolProvider 接口
    ├── Utility.cs                       # 通用工具
    ├── SystemTool/                      # 系统工具
    ├── SceneTool/                       # 场景工具
    ├── ComponentTool/                   # 组件工具
    ├── EditorTool/                      # 编辑器工具
    └── AssetTool/                       # 资产管理工具
```

---

## 🛠️ 工具清单（29 个）

### 系统工具

| 工具名 | 功能 |
|--------|------|
| `WebSearch` | 通过 SearXNG / Tavily 搜索引擎获取信息 |
| `WebFetch` | 访问网页并获取内容 |
| `GetLocalTime` | 获取本地时间 |

### 场景工具

| 工具名 | 功能 |
|--------|------|
| `GetAllGameObjectsInfo` | 获取场景中所有游戏对象信息 |
| `GetSelectedGameObjectsInfo` | 获取选中的游戏对象信息 |
| `GetGameObjectDetailInfo` | 获取游戏对象详细信息 |
| `GetSceneViewVisibleGameObjects` | 获取 Scene 视口中可见的对象 |
| `GetGameViewVisibleGameObjects` | 获取 Game 视口中可见的对象 |
| `CreateGameObject` | 创建空白游戏对象 |
| `CreatePrimitive` | 创建基础几何体（Cube/Sphere/Cylinder/Plane 等） |
| `AlterGameObject` | 修改对象属性（位置/旋转/缩放/父级等） |
| `DeleteGameObjects` | 批量删除（弹窗确认 + Undo 支持） |

### 组件工具

| 工具名 | 功能 |
|--------|------|
| `AddComponent` | 添加组件 |
| `RemoveComponent` | 删除组件 |
| `GetComponentInfo` | 反射读取组件字段/属性/方法签名 |
| `SetComponentProperty` | 修改组件属性（自动解析 int/float/bool/Enum/Vector/Color） |
| `SetComponentReference` | 设置组件引用（场景对象或 Project 资产） |

### 编辑器工具

| 工具名 | 功能 |
|--------|------|
| `GetConsoleMessages` | 读取编辑器控制台日志 |
| `HighlightAsset` | 在 Project 面板高亮文件或文件夹 |

### 资产管理工具

| 工具名 | 功能 |
|--------|------|
| `GetSelectedAssetInfo` | 获取选中的资产信息 |
| `GetAllAssetsInDirectory` | 递归列出目录下所有资产 |
| `ReadFiles` | 异步批量读取文件 |
| `WriteFiles` | 异步批量写入文件 |
| `CreateDirectories` | 批量创建文件夹 |
| `MoveAssets` | 批量移动资产 |
| `MoveDirectories` | 批量移动文件夹 |
| `DeleteAssets` | 批量删除资产 |
| `CreateMaterial` | 创建材质 |
| `AlterMaterial` | 修改材质属性（颜色、纹理等） |

---

## ⚙️ 配置说明

### API 设置

在窗口的 **API 设置** 面板中配置：

| 字段 | 说明 |
|------|------|
| **API URL** | LLM API 端点（默认 DeepSeek） |
| **API Key** | 你的 API 密钥 |
| **模型名称** | 使用的模型名（如 `deepseek-v4-flash`） |
| **上下文长度** | 模型最大上下文长度（默认 128000） |

### 功能设置

| 字段 | 说明 |
|------|------|
| **流式传输** | 开启后实时显示 AI 回复，无需等待完整响应 |
| **深度思考** | 开启后模型会启用深度思考 |
| **思考强度** | Low / Medium / High / XHigh，控制推理深度 |
| **最大工具调用次数** | 限制单轮对话中 AI 调工具的次数（默认 10） |

### 网络搜索设置

点击 **工具设置** 按钮打开搜索配置窗口：

- **引擎选择：** SearXNG（自托管）或 Tavily（云服务）
- **SearXNG：** 填写自建实例 URL（默认 `http://127.0.0.1:8080`）
- **Tavily：** 填写 API Key，配置最大结果数和搜索深度

---

## 💡 使用示例

```
🎯 "帮我建一个场景：地面用 Plane，上面摆 3 个不同颜色的球体"
🎯 "给玩家添加 Rigidbody，质量设为 10"
🎯 "生成一个移动脚本放在 Assets/Scripts/ 下"
🎯 "帮我把 Console 报错读出来分析一下"
🎯 "帮我搜一下 Unity 6 的新特性"
```

---

## 🔌 扩展自定义工具

工具系统通过 `IToolProvider` 接口 + `UnityEngine.TypeCache` 自动发现机制运作。只需三步添加新工具：

1. 新建一个 C# 类文件（放在 `Assets/Editor/` 下任意位置）
2. 实现 `IToolProvider` 接口的 `RegisterTools` 方法
3. 在方法内调用 `toolRegister.AddSyncTool` 或 `AddAsyncTool`

> `TypeCache` 是 Unity 编译时缓存的反射机制，启动后自动扫描所有 `IToolProvider` 实现，无需手动注册。

```csharp
using UnityEditorAIAssistant.Tools;

public class MyTools : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
        // 注册同步工具
        toolRegister.AddSyncTool("GetUnityVersion",
            "获取当前 Unity 编辑器的版本号",
            null,
            (args) => $"Unity {UnityEngine.Application.unityVersion}");

        // 注册异步工具（网络请求/文件 I/O 必须用 async）
        toolRegister.AddAsyncTool("DownloadTexture",
            "从 URL 下载纹理并保存到 Assets/",
            new ToolArguments { ... },
            async (args) => { ... });
    }
}
```

### 数据模型
**`ToolArguments`** — 描述工具有哪些参数：

| 字段 | 类型 | 说明 |
|------|------|------|
| `type` | `string` | 固定 `"object"` |
| `properties` | `Dictionary<string, ToolProperty>` | 参数名到定义的映射 |
| `required` | `string[]` | 必填参数名列表 |

**`ToolProperty`** — 描述一个参数：

| 字段 | 类型 | 说明 |
|------|------|------|
| `type` | `ToolType` | 参数类型 |
| `description` | `string` | 【核心提示词】参数含义描述，LLM 完全依赖此字段理解用途 |
| `enum` | `string[]` | （可选）限制 AI 只能从指定值中选择 |
| `items` | `ToolProperty` | （Array 必填）数组元素类型定义 |
| `properties` | `Dictionary<string, ToolProperty>` | （Object 必填）嵌套对象的子属性定义 |
| `required` | `string[]` | （仅 Object 有效）指定子属性中哪些是必填的 |

#### ToolType 类型表

| ToolType | C# 对应 | 额外要求 |
|----------|---------|----------|
| `String` | `string` | 可选 `enumValues` |
| `Number` | `float` / `double` | — |
| `Integer` | `int` | — |
| `Boolean` | `bool` | — |
| `Array` | `JArray` / `List<T>` | **必须传 `items`** |
| `Object` | `JObject` / `Dictionary` | **必须传 `properties`** |

**构造函数重载：**

```csharp
// 基础类型（string, number, boolean 等）
new ToolProperty(ToolType.String, "文件名")

// 数组类型 — 必须传 items
new ToolProperty(ToolType.Array, "名称列表",
    items: new ToolProperty(ToolType.String, "名称"))

// 全功能构造（支持 enum/Object/required）
new ToolProperty(ToolType type,
    string description,
    string[] enumValues = null,
    ToolProperty items = null,
    Dictionary<string, ToolProperty> properties = null,
    string[] required = null)
```

---

## 📝 示例场景

### 场景 1：无参数工具

适合查询状态、获取信息的场景。`parameters` 传 `null`：

```csharp
public class MyTools : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
        toolRegister.AddSyncTool("GetUnityVersion",
            "获取当前 Unity 编辑器的版本号",
            null,
            (args) => $"Unity {UnityEngine.Application.unityVersion}");
    }
}
```

AI 传参：无

### 场景 2：单个基础参数

```csharp
toolRegister.AddSyncTool("SetTimeScale",
    "设置游戏的时间缩放。0=暂停，1=正常，2=两倍速",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"scale", new ToolProperty(ToolType.Number, "时间缩放值")}
        },
        required = new[] { "scale" }
    },
    (args) =>
    {
        var d = Newtonsoft.Json.JsonConvert
            .DeserializeObject<Dictionary<string, object>>(args);
        float scale = System.Convert.ToSingle(d["scale"]);
        UnityEngine.Time.timeScale = scale;
        return $"时间缩放已设置为: {scale}";
    });
```

AI 传参：`{"scale": 2.0}`

### 场景 3：字符串 + 枚举约束

用 `enumValues` 限制 AI 只能从指定选项中选择：

```csharp
toolRegister.AddSyncTool("SetRenderPipeline",
    "切换项目的渲染管线类型",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"pipeline", new ToolProperty(ToolType.String, "目标渲染管线",
                enumValues: new[] { "Standard", "URP", "HDRP" })}
        },
        required = new[] { "pipeline" }
    },
    (args) =>
    {
        var d = Newtonsoft.Json.JsonConvert
            .DeserializeObject<Dictionary<string, string>>(args);
        return $"准备切换到: {d["pipeline"]}";
    });
```

AI 传参：`{"pipeline": "URP"}`

### 场景 4：多参数 + 错误处理 + Undo

```csharp
toolRegister.AddSyncTool("SetLightIntensity",
    "修改场景中指定灯光组件的 Intensity 属性",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"objectName", new ToolProperty(ToolType.String, "游戏对象名称")},
            {"intensity", new ToolProperty(ToolType.Number, "光照强度，0-8")}
        },
        required = new[] { "objectName", "intensity" }
    },
    (args) =>
    {
        try
        {
            var d = Newtonsoft.Json.JsonConvert
                .DeserializeObject<Dictionary<string, object>>(args);
            string objName = d["objectName"].ToString();
            float intensity = System.Convert.ToSingle(d["intensity"]);

            GameObject go = GameObject.Find(objName);
            if (go == null) return $"未找到对象: {objName}";

            Light light = go.GetComponent<Light>();
            if (light == null) return $"{objName} 上没有 Light 组件";

            Undo.RecordObject(light, "修改光照强度");
            light.intensity = intensity;
            return $"已将 {objName} 光照强度设为 {intensity}";
        }
        catch (System.Exception e)
        {
            return $"执行出错: {e.Message}";
        }
    });
```

AI 传参：`{"objectName": "Directional Light", "intensity": 2.0}`

### 场景 5：异步工具（网络请求）

网络和文件 I/O 必须使用 async，避免阻塞 Unity 主线程：

```csharp
toolRegister.AddAsyncTool("DownloadTexture",
    "从 URL 下载纹理并保存到 Assets/ 目录下",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"url", new ToolProperty(ToolType.String, "资源下载地址")},
            {"savePath", new ToolProperty(ToolType.String, "保存路径，相对 Assets/")}
        },
        required = new[] { "url", "savePath" }
    },
    async (args) =>
    {
        try
        {
            var d = Newtonsoft.Json.JsonConvert
                .DeserializeObject<Dictionary<string, string>>(args);
            using var client = new System.Net.Http.HttpClient();
            var bytes = await client.GetByteArrayAsync(d["url"]);

            var fullPath = System.IO.Path.Combine(
                UnityEngine.Application.dataPath, d["savePath"]);
            System.IO.Directory.CreateDirectory(
                System.IO.Path.GetDirectoryName(fullPath));
            await System.IO.File.WriteAllBytesAsync(fullPath, bytes);

            AssetTool.AssetModificationTracker.MarkAssetModified();
            return $"已下载 {bytes.Length} 字节到 {d["savePath"]}";
        }
        catch (System.Exception e) { return $"下载失败: {e.Message}"; }
    });
```

AI 传参：`{"url": "https://...", "savePath": "Textures/tex.png"}`

---

## ⚠️ 注意事项

1. **同步工具不要做网络请求** — 阻塞主线程会导致 Unity Editor 卡住
2. **修改资源要标记刷新** — 文件写入后调用 `AssetTool.AssetModificationTracker.MarkAssetModified()`
3. **`description` 决定 AI 会不会用它** — 写清楚什么场景调用、参数含义
4. **返回值会被 LLM 消费** — 返回有用信息让 AI 做后续决策，失败返回原因而不是抛出异常
5. **`required` 遗漏导致 AI 不传参** — 必填参数必须加 `required`，否则 AI 可能选择性忽略

---

*Made with ❤️ by evilAI · MIT License*
---
<a name="english"></a>
---

# UnityEditorAIAssistant 🧠🎮

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Language](https://img.shields.io/badge/Language-C%23-178600)
![Unity: 2020.3+](https://img.shields.io/badge/Unity-2020.3%2B-000000)

An LLM-powered chat assistant integrated directly into the Unity Editor. Built on Function Calling, it lets AI agents manipulate your scene, modify components, manage assets, and search the web — all through natural language commands.

**Compatible with:** Any OpenAI API-compatible LLM (DeepSeek, GPT, Claude, Gemini, etc.)

---

## 🚀 Quick Start

1. **Install dependency** — Package Manager → install `com.unity.nuget.newtonsoft-json`
2. **Import scripts** — Drop all `.cs` files into `Assets/Editor/`
3. **Open window** — Menu **Tools → AI 游戏开发助手**
4. **Configure API** — Fill in API URL, Key, and Model name in the window
5. **Start chatting** — Describe what you need and hit send

> Switch models anytime by changing the API URL and model name.
> Default API endpoint: DeepSeek `https://api.deepseek.com/v1/chat/completions`

---

## ✨ Core Features

| Feature | Description |
|---------|-------------|
| **Function Calling** | 29 built-in tools covering scene, component, asset, and editor operations |
| **Streaming** | Real-time display of AI responses and reasoning, no waiting |
| **Deep Thinking** | Supports model reasoning/thinking capabilities with collapsible UI |
| **Web Search** | Integrates SearXNG and Tavily for real-time information retrieval |
| **Tool Extensibility** | `IToolProvider` + `TypeCache` auto-discovery — register tools in one step |
| **Conversation Persistence** | Auto-saves chat history to `Library/LLM_Context.json` across sessions |
| **Markdown Rendering** | Code blocks with copy button, formatted tables, inline rich text |
| **Token Statistics** | Live display of Prompt/Completion/Cache token usage |
| **Undo Support** | Critical operations (delete, property changes) support Unity Undo |
| **Auto Asset Refresh** | Triggers AssetDatabase refresh automatically after file writes |

---

## 🧩 Project Structure

```
Assets/Editor/
├── UnityEditorAIAssistantWindow.cs      # Main editor window UI
├── LLMEditorAssistantPresenter.cs       # Presenter layer
├── LLMEditorAssistant.cs                # Core model
├── LLMNetworkClient.cs                  # Network client
├── LLMDataTypes.cs                      # Data models
├── MarkdownRenderer.cs                  # Markdown rendering
├── ToolsSettingsWindow.cs               # Settings window
└── Tool/
    ├── ToolRegister.cs                  # Registration system + IToolProvider interface
    ├── Utility.cs                       # Utility functions
    ├── SystemTool/                      # System tools
    ├── SceneTool/                       # Scene tools
    ├── ComponentTool/                   # Component tools
    ├── EditorTool/                      # Editor tools
    └── AssetTool/                       # Asset management tools
```

---

## 🛠️ Tool Reference (29 Tools)

### System Tools

| Tool | Description |
|------|-------------|
| `WebSearch` | Query SearXNG or Tavily for real-time info |
| `WebFetch` | Fetch and extract content from a URL |
| `GetLocalTime` | Get local system time |

### Scene Tools

| Tool | Description |
|------|-------------|
| `GetAllGameObjectsInfo` | List all GameObjects in the scene |
| `GetSelectedGameObjectsInfo` | Get selected GameObjects info |
| `GetGameObjectDetailInfo` | Get detailed info of a specific GameObject |
| `GetSceneViewVisibleGameObjects` | Get objects visible in Scene view |
| `GetGameViewVisibleGameObjects` | Get objects visible in Game view |
| `CreateGameObject` | Create an empty GameObject |
| `CreatePrimitive` | Create primitives (Cube/Sphere/Cylinder/Plane, etc.) |
| `AlterGameObject` | Modify transform properties (position/rotation/scale/parent) |
| `DeleteGameObjects` | Batch delete with confirmation dialog + Undo support |

### Component Tools

| Tool | Description |
|------|-------------|
| `AddComponent` | Add a component to a GameObject |
| `RemoveComponent` | Remove a component |
| `GetComponentInfo` | Reflect component fields, properties, and methods |
| `SetComponentProperty` | Set component properties (auto-detect int/float/bool/Enum/Vector/Color) |
| `SetComponentReference` | Set component references (scene objects or Project assets) |

### Editor Tools

| Tool | Description |
|------|-------------|
| `GetConsoleMessages` | Read console log messages |
| `HighlightAsset` | Highlight a file or folder in the Project panel |

### Asset Management Tools

| Tool | Description |
|------|-------------|
| `GetSelectedAssetInfo` | Get info of the selected asset |
| `GetAllAssetsInDirectory` | Recursively list all assets in a directory |
| `ReadFiles` | Batch read files (async) |
| `WriteFiles` | Batch write files (async) |
| `CreateDirectories` | Batch create folders |
| `MoveAssets` | Batch move assets |
| `MoveDirectories` | Batch move folders |
| `DeleteAssets` | Batch delete assets |
| `CreateMaterial` | Create a new material |
| `AlterMaterial` | Modify material properties (color, textures, etc.) |

---

## ⚙️ Configuration

### API Settings

Configured in the **API Settings** foldout panel:

| Field | Description |
|-------|-------------|
| **API URL** | LLM API endpoint (default: DeepSeek) |
| **API Key** | Your API key (password input) |
| **Model Name** | Model to use (e.g., `deepseek-v4-flash`) |
| **Context Length** | Max context window (default: 128000) |

### Feature Settings

| Field | Description |
|-------|-------------|
| **Enable Streaming** | Real-time streaming response |
| **Enable Deep Thinking** | Show model reasoning (reasoning_content) |
| **Reasoning Effort** | Low / Medium / High / XHigh |
| **Max Tool Calls** | Limit AI tool calls per round (default: 10) |

### Web Search Settings

Click the **Tool Settings** button in the settings panel:

- **Engine:** SearXNG (self-hosted) or Tavily (cloud)
- **SearXNG:** Instance URL (default `http://127.0.0.1:8080`)
- **Tavily:** API Key, max results, search depth

---

## 💡 Usage Examples

```
🎯 "Create a scene with a Plane as ground and 3 spheres of different colors on top"
🎯 "Add a Rigidbody to the player and set its mass to 10"
🎯 "Generate a movement script and save it under Assets/Scripts/"
🎯 "Read the Console errors and analyze them for me"
🎯 "Search for Unity 6 new features"
```

---

## 🔌 Extending with Custom Tools

The tool system uses `IToolProvider` + `UnityEngine.TypeCache` auto-discovery. Add a new tool in 3 steps:

1. Create a new C# file (anywhere under `Assets/Editor/`)
2. Implement the `IToolProvider` interface with `RegisterTools` method
3. Call `toolRegister.AddSyncTool` or `AddAsyncTool`

> `TypeCache` is Unity's compile-time cached reflection — it automatically scans for all `IToolProvider` implementations at startup. No manual registration needed.

```csharp
using UnityEditorAIAssistant.Tools;

public class MyTools : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
        // Register a sync tool
        toolRegister.AddSyncTool("GetUnityVersion",
            "Get the current Unity Editor version",
            null,
            (args) => $"Unity {UnityEngine.Application.unityVersion}");

        // Register an async tool (network/file I/O must use async)
        toolRegister.AddAsyncTool("DownloadTexture",
            "Download a texture from a URL and save to Assets/",
            new ToolArguments { ... },
            async (args) => { ... });
    }
}
```

### Data Model

**`ToolArguments`** — Describes the parameters a tool accepts:

| Field | Type | Description |
|-------|------|-------------|
| `type` | `string` | Always `"object"` |
| `properties` | `Dictionary<string, ToolProperty>` | Parameter name → definition mapping |
| `required` | `string[]` | List of required parameter names |

**`ToolProperty`** — Describes a single parameter:

| Field | Type | Description |
|-------|------|-------------|
| `type` | `ToolType` | Parameter type |
| `description` | `string` | [Core prompt] Parameter meaning — LLM relies entirely on this field |
| `enum` | `string[]` | (Optional) Restrict AI to specific values |
| `items` | `ToolProperty` | (Required for Array) Element type definition |
| `properties` | `Dictionary<string, ToolProperty>` | (Required for Object) Nested property definitions |
| `required` | `string[]` | (Object only) Required sub-property names |

#### ToolType Reference

| ToolType | C# Type | Constraints |
|----------|---------|-------------|
| `String` | `string` | Optional `enumValues` |
| `Number` | `float` / `double` | — |
| `Integer` | `int` | — |
| `Boolean` | `bool` | — |
| `Array` | `JArray` / `List<T>` | **Must provide `items`** |
| `Object` | `JObject` / `Dictionary` | **Must provide `properties`** |

**Constructor overloads:**

```csharp
// Basic type (string, number, boolean, etc.)
new ToolProperty(ToolType.String, "file name")

// Array type — must pass items
new ToolProperty(ToolType.Array, "name list",
    items: new ToolProperty(ToolType.String, "name"))

// Full constructor (supports enum/Object/required)
new ToolProperty(ToolType type,
    string description,
    string[] enumValues = null,
    ToolProperty items = null,
    Dictionary<string, ToolProperty> properties = null,
    string[] required = null)
```

---

## 📝 Example Scenarios

### Scenario 1: Parameterless Tool

Good for status queries and info retrieval. `parameters` = `null`:

```csharp
public class MyTools : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
        toolRegister.AddSyncTool("GetUnityVersion",
            "Get the current Unity Editor version",
            null,
            (args) => $"Unity {UnityEngine.Application.unityVersion}");
    }
}
```

AI input: none

### Scenario 2: Single Basic Parameter

```csharp
toolRegister.AddSyncTool("SetTimeScale",
    "Set the game time scale. 0=paused, 1=normal, 2=double speed",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"scale", new ToolProperty(ToolType.Number, "time scale value")}
        },
        required = new[] { "scale" }
    },
    (args) =>
    {
        var d = Newtonsoft.Json.JsonConvert
            .DeserializeObject<Dictionary<string, object>>(args);
        float scale = System.Convert.ToSingle(d["scale"]);
        UnityEngine.Time.timeScale = scale;
        return $"Time scale set to: {scale}";
    });
```

AI input: `{"scale": 2.0}`

### Scenario 3: String with Enum Constraint

Use `enumValues` to restrict the AI to specific options:

```csharp
toolRegister.AddSyncTool("SetRenderPipeline",
    "Switch the project's render pipeline",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"pipeline", new ToolProperty(ToolType.String, "Target render pipeline",
                enumValues: new[] { "Standard", "URP", "HDRP" })}
        },
        required = new[] { "pipeline" }
    },
    (args) =>
    {
        var d = Newtonsoft.Json.JsonConvert
            .DeserializeObject<Dictionary<string, string>>(args);
        return $"Switching to: {d["pipeline"]}";
    });
```

AI input: `{"pipeline": "URP"}`

### Scenario 4: Multiple Parameters + Error Handling + Undo

```csharp
toolRegister.AddSyncTool("SetLightIntensity",
    "Modify the Intensity property of a Light component in the scene",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"objectName", new ToolProperty(ToolType.String, "GameObject name")},
            {"intensity", new ToolProperty(ToolType.Number, "Light intensity, 0-8")}
        },
        required = new[] { "objectName", "intensity" }
    },
    (args) =>
    {
        try
        {
            var d = Newtonsoft.Json.JsonConvert
                .DeserializeObject<Dictionary<string, object>>(args);
            string objName = d["objectName"].ToString();
            float intensity = System.Convert.ToSingle(d["intensity"]);

            GameObject go = GameObject.Find(objName);
            if (go == null) return $"GameObject not found: {objName}";

            Light light = go.GetComponent<Light>();
            if (light == null) return $"{objName} has no Light component";

            Undo.RecordObject(light, "Change Light Intensity");
            light.intensity = intensity;
            return $"Set {objName} light intensity to {intensity}";
        }
        catch (System.Exception e)
        {
            return $"Error: {e.Message}";
        }
    });
```

AI input: `{"objectName": "Directional Light", "intensity": 2.0}`

### Scenario 5: Async Tool (Network Request)

Network and file I/O must use async to avoid blocking the Unity main thread:

```csharp
toolRegister.AddAsyncTool("DownloadTexture",
    "Download a texture from a URL and save to Assets/",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"url", new ToolProperty(ToolType.String, "Download URL")},
            {"savePath", new ToolProperty(ToolType.String, "Save path, relative to Assets/")}
        },
        required = new[] { "url", "savePath" }
    },
    async (args) =>
    {
        try
        {
            var d = Newtonsoft.Json.JsonConvert
                .DeserializeObject<Dictionary<string, string>>(args);
            using var client = new System.Net.Http.HttpClient();
            var bytes = await client.GetByteArrayAsync(d["url"]);

            var fullPath = System.IO.Path.Combine(
                UnityEngine.Application.dataPath, d["savePath"]);
            System.IO.Directory.CreateDirectory(
                System.IO.Path.GetDirectoryName(fullPath));
            await System.IO.File.WriteAllBytesAsync(fullPath, bytes);

            AssetTool.AssetModificationTracker.MarkAssetModified();
            return $"Downloaded {bytes.Length} bytes to {d["savePath"]}";
        }
        catch (System.Exception e) { return $"Download failed: {e.Message}"; }
    });
```

AI input: `{"url": "https://...", "savePath": "Textures/tex.png"}`

---

## ⚠️ Notes

1. **Sync tools must not do network requests** — blocking the main thread will freeze the Unity Editor
2. **Mark asset refresh after writes** — call `AssetTool.AssetModificationTracker.MarkAssetModified()` after writing files under `Assets/`
3. **`description` decides if AI uses it** — write clear context and parameter meanings
4. **Return values are consumed by LLM** — return useful info for AI decision-making; return error reasons instead of throwing exceptions
5. **Missing `required` causes AI to skip parameters** — always add `required` for mandatory parameters

---

*Made with ❤️ by evilAI · MIT License*
