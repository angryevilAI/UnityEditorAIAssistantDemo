# UnityEditorAIAssistant 🧠🎮

**Unity编辑器AI助手** — 在 Unity Editor 中集成大语言模型（LLM）的智能对话插件，支持工具调用（Function Calling），让 AI 能直接操作编辑器。

---

## ✨ 特性

- 🤖 **接入 LLM API** — 支持任何 OpenAI 兼容的 API（DeepSeek、OpenAI、通义千问等）
- 🛠️ **工具调用（Function Calling）** — AI 可以调用注册好的 Unity 编辑器函数，直接操作场景、物体、组件
- 💬 **对话式交互** — 内置聊天窗口，支持多轮对话
- 🧠 **思考过程显示** — 支持显示模型的 reasoning/thinking 过程（如 DeepSeek R1）
- 🎨 **Markdown 渲染** — 代码块、加粗、列表等自动着色显示
- 🔌 **可扩展工具系统** — 通过 `ToolRegister` + `[InitializeOnLoadMethod]` 自动注册工具
- ↩️ **Undo 支持** — AI 操作默认注册 Undo，误操作一键撤销

---

## 🚀 快速开始

### 1. 导入项目

将以下文件放入 Unity 项目的 `Assets/Editor/` 目录：

```
Assets/Editor/
├── LLMEditorAssistant.cs       # 主窗口
├── LLMDataTypes.cs             # 数据模型
├── LLMNetworkClient.cs         # 网络层
└── Tool/
    ├── ToolRegister.cs         # 工具注册中心
    ├── ComponentTool.cs        # 组件管理工具
    └── SceneTool/
        ├── SceneTool.cs                    # 场景工具注册入口
        ├── GetAllGameObjectsInfo.cs        # 获取所有对象
        ├── GetSelectedGameObjectsInfo.cs   # 获取选中对象
        ├── GetGameObjectInfo.cs            # 按名查询对象
        ├── CreateGameObject.cs             # 创建空白对象
        ├── CreatePrimitive.cs              # 创建基础几何体
        ├── AlterGameObject.cs              # 修改对象属性
        ├── DeleteGameObject.cs             # 删除单个对象
        ├── DeleteGameObjects.cs            # 批量删除对象
        ├── GetSceneViewVisibleGameObjects.cs  # 🆕 Scene 视口可见对象
        └── GetGameViewVisibleGameObjects.cs   # 🆕 Game 视口可见对象
```

需要依赖：
- **Newtonsoft.Json** — 通过 Package Manager 安装 `com.unity.nuget.newtonsoft-json`

### 2. 打开窗口

Unity 顶部菜单栏点击 **Tools → AI 游戏开发助手**。

### 3. 配置 API

| 字段 | 说明 | 默认值 |
|------|------|--------|
| **API URL** | LLM 接口地址 | `https://api.deepseek.com/v1/chat/completions` |
| **API Key** | 你的 API 密钥 | （留空） |
| **模型名称** | 使用的模型名 | `deepseek-v4-flash` |
| **启用思考过程** | 是否显示模型推理过程 | ✅ |
| **思考强度** | low / medium / high / xhigh | high |
| **最大工具调用次数** | 单轮最大工具调用次数 | 10 |

> 💡 想用别的模型？切换 API URL 和模型名即可，比如 OpenAI 的 `https://api.openai.com/v1/chat/completions` + `gpt-4o`。

### 4. 开始对话

输入需求 → 点击 **「发送 (Send)"**，AI 就会开始思考并执行操作。

> ⚠️ 所有 `DeleteGameObject` 和 `DeleteGameObjects` 操作都会弹出确认对话框，防止误删。

---

## 🛠️ 已有工具清单

项目内置了一套完整的 Unity 场景/组件操作工具，由 AI 自动调用：

### 场景查询工具

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetAllGameObjectsInfo` | 获取场景中**所有**游戏对象的完整信息（慎用，场景大时数据量很大） | 无 |
| `GetSelectedGameObjectsInfo` | 获取当前在 Hierarchy 中选中的游戏对象信息 | 无 |
| `GetGameObjectInfo` | 按名称查询指定游戏对象的信息（Transform、组件列表等） | `name` |
| `GetSceneViewVisibleGameObjects` | 🆕 获取 **Scene 窗口**（开发者视角）视锥体内可见的、含 Renderer 的所有对象 | 无 |
| `GetGameViewVisibleGameObjects` | 🆕 获取 **Game 窗口**（玩家视角）视锥体内可见的、含 Renderer 的所有对象 | 无 |

### 场景创建/修改工具

| 工具名 | 功能 | 关键参数 |
|--------|------|----------|
| `CreateGameObject` | 创建空白游戏对象（仅 Transform） | `name`(必填), 可选: `local_position`, `local_rotation`, `local_scale`, `tag`, `layer`, `parent` |
| `CreatePrimitive` | 创建基础几何体 | `name`(必填), `type`(必填: Cube/Sphere/Cylinder/Capsule/Plane/Quad), 可选: 位置/旋转/缩放/标签/层级/父对象 |
| `AlterGameObject` | 修改游戏对象（改名、移动、旋转、缩放、标签、层级、父对象） | `name`(必填), 可选: `new_name`, `local_position`, `local_rotation`, `local_scale`, `tag`, `layer`, `parent` |
| `DeleteGameObject` | 删除单个游戏对象（确认弹窗 + Undo） | `name` |
| `DeleteGameObjects` | 批量删除游戏对象（确认弹窗 + Undo） | `names`（名称数组） |

### 组件工具

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `AddComponent` | 为指定游戏对象添加组件 | `gameObjectName`, `componentType`（如 `Rigidbody`, `BoxCollider`） |

### 执行流程示意

```
AI 发起工具调用 → JSON 参数传给 C# 函数
     → 函数操作 Unity Editor API → 返回结果字符串
     → AI 根据结果判断下一步（继续调工具 / 输出回复）
```

---

## ✏️ 如何添加新的工具

> 所有工具类目前使用 `namespace UnityEditorAIAssistant.Tools`，请保持统一。

### 数据模型说明

工具参数使用 `ToolArguments` 和 `ToolProperty` 定义（位于 `LLMDataTypes.cs`，`namespace UnityEditorAIAssistant`）：

```csharp
// 基础属性
new ToolProperty(ToolType.String, "描述")
new ToolProperty(ToolType.Number, "描述")
new ToolProperty(ToolType.Boolean, "描述")

// 带枚举值（限定 AI 只能从选项中选择）
new ToolProperty(ToolType.String, "描述", new[] { "选项1", "选项2" })

// 数组类型（必须指定 items）
new ToolProperty(ToolType.Array, "描述", new ToolProperty(ToolType.String, "元素描述"))

// 嵌套对象类型（必须指定 properties）
new ToolProperty(ToolType.Object, "描述", null, null, new Dictionary<string, ToolProperty>
{
    { "x", new ToolProperty(ToolType.Number, "X 坐标") },
    { "y", new ToolProperty(ToolType.Number, "Y 坐标") }
})
```

### 添加同步工具（推荐大部分场景）

在 `Tool/` 目录下新建 C# 文件，使用 `[InitializeOnLoadMethod]` 自动注册：

```csharp
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;
using System.Collections.Generic;
using System;
using UnityEditorAIAssistant.Tools;

namespace UnityEditorAIAssistant.Tools
{
    public static class MyCustomTool
    {
        [InitializeOnLoadMethod]
        public static void AutoRegister()
        {
            // ── 简单参数工具 ──
            ToolRegister.AddSyncTool(
                toolName: "SetTimeScale",
                description: "设置游戏的时间缩放 (Time.timeScale)",
                parameters: new ToolArguments
                {
                    properties = new Dictionary<string, ToolProperty>
                    {
                        { "scale", new ToolProperty(ToolType.Number, "时间缩放值，0=暂停，1=正常") }
                    },
                    required = new[] { "scale" }
                },
                function: SetTimeScale
            );

            // ── 带枚举选项的工具 ──
            ToolRegister.AddSyncTool(
                toolName: "SetQualityLevel",
                description: "设置游戏画质等级",
                parameters: new ToolArguments
                {
                    properties = new Dictionary<string, ToolProperty>
                    {
                        { "level", new ToolProperty(ToolType.String, "画质等级",
                            new[] { "Low", "Medium", "High", "Ultra" }) }
                    },
                    required = new[] { "level" }
                },
                function: SetQualityLevel
            );

            // ── 数组参数的工具 ──
            ToolRegister.AddSyncTool(
                toolName: "SelectGameObjects",
                description: "在 Hierarchy 中选中多个游戏对象",
                parameters: new ToolArguments
                {
                    properties = new Dictionary<string, ToolProperty>
                    {
                        { "names", new ToolProperty(ToolType.Array,
                            "要选中的游戏对象名称列表",
                            new ToolProperty(ToolType.String, "游戏对象名称")) }
                    },
                    required = new[] { "names" }
                },
                function: SelectGameObjects
            );

            // ── 无参数工具（传入 null）──
            ToolRegister.AddSyncTool(
                toolName: "ToggleMaximizeGameView",
                description: "最大化/还原 Game 窗口",
                parameters: null,
                function: ToggleMaximizeGameView
            );
        }

        private static string SetTimeScale(string args)
        {
            var json = JsonConvert.DeserializeObject<Dictionary<string, object>>(args);
            float scale = Convert.ToSingle(json["scale"]);
            Time.timeScale = scale;
            return $"时间缩放已设置为: {scale}";
        }

        private static string SetQualityLevel(string args)
        {
            var json = JsonConvert.DeserializeObject<Dictionary<string, string>>(args);
            int level = Array.IndexOf(new[] { "Low", "Medium", "High", "Ultra" }, json["level"]);
            QualitySettings.SetQualityLevel(level, true);
            return $"画质已设置为: {json["level"]}";
        }

        private static string SelectGameObjects(string args)
        {
            var json = JObject.Parse(args);
            var names = json["names"].Select(n => n.ToString()).ToArray();
            var objects = names.Select(GameObject.Find).Where(o => o != null).ToArray();
            Selection.objects = objects;
            return $"已选中 {objects.Length} 个游戏对象";
        }

        private static string ToggleMaximizeGameView(string args)
        {
            // 无参数工具直接忽略 args
            var gameView = EditorWindow.GetWindow(typeof(EditorWindow).Assembly
                .GetType("UnityEditor.GameView"));
            gameView.maximized = !gameView.maximized;
            return "Game 窗口最大化状态已切换";
        }
    }
}
```

### 添加异步工具（耗时/网络操作）

```csharp
using System.Threading.Tasks;
using UnityEditorAIAssistant.Tools;

namespace UnityEditorAIAssistant.Tools
{
    public static class MyAsyncTool
    {
        [InitializeOnLoadMethod]
        public static void AutoRegister()
        {
            ToolRegister.AddAsyncTool(
                toolName: "DownloadAsset",
                description: "从指定 URL 下载资源到项目",
                parameters: new ToolArguments
                {
                    properties = new Dictionary<string, ToolProperty>
                    {
                        { "url", new ToolProperty(ToolType.String, "资源的下载地址") },
                        { "savePath", new ToolProperty(ToolType.String, "保存路径，如 Assets/Textures/") }
                    },
                    required = new[] { "url", "savePath" }
                },
                function: async (args) => {
                    await Task.Delay(1000); // 模拟异步下载
                    return "下载完成";
                }
            );
        }
    }
}
```

### 拆分为多个文件（推荐）

当工具数量增多时可以参考 `SceneTool` 的做法：

1. 在 `Tool/` 下创建一个文件夹（如 `Tool/MyToolGroup/`）
2. 主文件只写注册代码，用 `partial class` 声明
3. 每个工具的实现写在独立的文件中

```csharp
// Tool/MyToolGroup/MyToolGroup.cs — 注册入口
namespace UnityEditorAIAssistant.Tools
{
    public static partial class MyToolGroup
    {
        [InitializeOnLoadMethod]
        public static void AutoRegister()
        {
            ToolRegister.AddSyncTool("ToolA", "...", ..., ToolA);
            ToolRegister.AddSyncTool("ToolB", "...", ..., ToolB);
        }
    }
}

// Tool/MyToolGroup/ToolA.cs — 具体实现
namespace UnityEditorAIAssistant.Tools
{
    public static partial class MyToolGroup
    {
        private static string ToolA(string args) { ... }
    }
}
```

### 工具函数编写规范

1. **签名**：`private static string 函数名(string args)` — 接收 JSON 字符串，返回结果描述
2. **解析**：用 `JsonConvert`、`JObject` 或 `Dictionary<string, string>` 解析 `args`
3. **错误处理**：始终用 try-catch 包裹，返回友好的错误信息
4. **Undo 支持**：修改场景时注册 Undo：
   ```csharp
   Undo.RegisterCreatedObjectUndo(obj, "AI Create");
   Undo.RecordObject(obj, "AI Modify");
   Undo.DestroyObjectImmediate(obj);
   ```
5. **危险操作确认**：删除等操作弹确认框：
   ```csharp
   bool ok = EditorUtility.DisplayDialog("确认", "AI 请求删除...", "确认", "取消");
   if (!ok) return "用户取消了操作";
   ```

---

## 📁 项目结构

```
Assets/Editor/
├── LLMEditorAssistant.cs        # 主窗口：UI 渲染、消息管理、工具调度
├── LLMDataTypes.cs              # 数据模型（Message, Tool, ToolArguments, ToolProperty...）
├── LLMNetworkClient.cs          # 网络层（复用 HttpClient）
└── Tool/
    ├── ToolRegister.cs          # 工具注册中心（RegisterEditorTools + ClearTools）
    ├── ComponentTool.cs         # 组件管理工具（1个工具）
    └── SceneTool/               # 场景工具集（11个工具，每个独立文件）
        ├── SceneTool.cs                    # 注册入口（partial class）
        ├── GetAllGameObjectsInfo.cs
        ├── GetSelectedGameObjectsInfo.cs
        ├── GetGameObjectInfo.cs
        ├── CreateGameObject.cs
        ├── CreatePrimitive.cs
        ├── AlterGameObject.cs
        ├── DeleteGameObject.cs
        ├── DeleteGameObjects.cs
        ├── GetSceneViewVisibleGameObjects.cs   # 🆕
        └── GetGameViewVisibleGameObjects.cs    # 🆕
```

### 核心流程图

```
用户输入
    ↓
LLMEditorAssistant.SendMessageToLLM()
    ↓
构建请求 → LLMNetworkClient.SendChatRequestAsync()
    ↓
LLM 返回响应
    ├── 普通文本 → 显示在聊天窗口 ✓
    └── tool_calls → ExecuteToolCallAsync()
         ↓
         执行 C# 函数（操作 Unity Editor）
         ↓
         结果作为 tool 消息追加入对话
         ↓
         递归送回 LLM 继续推理
         ↓
         最终回复 → 显示 ✓
```

### 工具注册机制

```
Unity 编译 / Domain Reload
    ↓
[InitializeOnLoadMethod] 触发每个工具类的 AutoRegister()
    ↓
ToolRegister.AddSyncTool() / AddAsyncTool() → 存入静态列表
    ↓
LLMEditorAssistant.OnEnable()
    ↓
ToolRegister.RegisterEditorTools(window) → 遍历静态列表注册到窗口
    ↓
窗口 OnDisable() → ToolRegister.ClearTools() 清理列表，避免重载时重复注册

每次 API 请求时，所有已注册工具作为 tools 参数传给 LLM
```

---

## ⚙️ 配置持久化

窗口关闭时自动保存到 `EditorPrefs`，下次打开无需重新配置：

| EditorPrefs Key | 对应字段 |
|----------------|----------|
| `LLM_API_URL` | API 地址 |
| `LLM_API_KEY` | API 密钥 |
| `LLM_MODEL_NAME` | 模型名称 |
| `LLM_ENABLE_THINKING` | 启用思考 |
| `LLM_REASONING_EFFORT` | 思考强度 |
| `LLM_MAX_TOOL_CALL_TIMES` | 最大工具调用次数 |

---

## 📌 注意事项

- 所有代码使用 `UnityEditorAIAssistant` / `UnityEditorAIAssistant.Tools` 命名空间，新增工具时请保持一致
- 需在 **Unity Editor** 环境下运行（依赖 `UnityEditor` 命名空间）
- 需网络连接以访问 LLM API
- API Key 请妥善保管，不要提交到版本控制
- 新增工具后需 **重新编译脚本**（保存文件或切换回 Unity 即可自动触发）
- `GetSceneViewVisibleGameObjects` 需要打开 Scene 窗口才能获取到摄像机
- 对话历史（`_messageList`）使用了 `[SerializeField]`，Unity 重编译时会保留，避免丢失上下文

---

## 📄 License

MIT
