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
    ├── SceneTool.cs            # 场景工具集
    └── ComponentTool.cs        # 组件工具集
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
| **思考强度** | low / medium / high | high |
| **最大工具调用次数** | 单轮最大工具调用次数 | 10 |

> 💡 想用别的模型？切换 API URL 和模型名即可，比如 OpenAI 的 `https://api.openai.com/v1/chat/completions` + `gpt-4o`。

### 4. 开始对话

输入需求 → 点击 **「发送 (Send)」**，AI 就会开始思考并执行操作。

> 所有 `DeleteGameObject` 和 `DeleteGameObjects` 操作都会弹出确认对话框，防止误删。

---

## 🛠️ 已有工具清单

项目内置了一套完整的 Unity 场景/组件操作工具，由 AI 自动调用：

### SceneTool.cs — 场景管理工具

| 工具名 | 功能 | 关键参数 |
|--------|------|----------|
| `GetAllGameObjectsInfo` | 获取场景中所有游戏对象的信息 | 无参数 |
| `GetSelectedGameObjectsInfo` | 获取当前选中的游戏对象信息 | 无参数 |
| `GetGameObjectInfo` | 按名称查询指定游戏对象 | `name` |
| `CreateGameObject` | 创建空白游戏对象（仅 Transform） | `name`(必填), 可选: `local_position`, `local_rotation`, `local_scale`, `tag`, `layer`, `parent` |
| `CreatePrimitive` | 创建基础几何体 | `name`(必填), `type`(必填: Cube/Sphere/Cylinder/Capsule/Plane/Quad), 可选: 位置/旋转/缩放/标签/层级/父对象 |
| `AlterGameObject` | 修改游戏对象（改名/移动/旋转/缩放/标签/层级/父对象） | `name`(必填), 可选: `new_name`, `local_position`, `local_rotation`, `local_scale`, `tag`, `layer`, `parent` |
| `DeleteGameObject` | 删除单个游戏对象（确认弹窗 + Undo） | `name` |
| `DeleteGameObjects` | 批量删除游戏对象（确认弹窗 + Undo） | `names` |

### ComponentTool.cs — 组件管理工具

| 工具名 | 功能 | 关键参数 |
|--------|------|----------|
| `AddComponent` | 为指定游戏对象添加组件 | `gameObjectName`, `componentType`（如 `Rigidbody`、`BoxCollider`） |

### 执行流程示意

```
AI 发起工具调用
    ↓ JSON 参数传给函数
Unity C# 函数执行操作
    ↓ 返回结果字符串
AI 根据结果判断下一步 → 继续调用工具 or 输出回复
```

---

## ✏️ 如何添加新的工具

### 数据模型说明

工具参数使用 `ToolArguments` 和 `ToolProperty` 定义（位于 `LLMDataTypes.cs`）：

```csharp
// 基础属性
new ToolProperty(ToolType.String, "描述")
new ToolProperty(ToolType.Number, "描述")
new ToolProperty(ToolType.Boolean, "描述")

// 带枚举值
new ToolProperty(ToolType.String, "描述", new[] { "选项1", "选项2", "选项3" })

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

在 `Tool/` 目录下新建 C# 脚本，使用 `[InitializeOnLoadMethod]` 自动注册：

```csharp
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;
using System.Collections.Generic;
using System;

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
                    { "scale", new ToolProperty(ToolType.Number, "时间缩放值，0=暂停，1=正常速度") }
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
                    { "level", new ToolProperty(ToolType.String, "画质等级", new[] { "Low", "Medium", "High", "Ultra" }) }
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
                    { "names", new ToolProperty(ToolType.Array, "要选中的游戏对象名称列表", new ToolProperty(ToolType.String, "游戏对象名称")) }
                },
                required = new[] { "names" }
            },
            function: SelectGameObjects
        );
    }

    // 工具函数实现 — 接收 JSON 字符串，返回结果字符串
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
}
```

### 添加异步工具（耗时/网络操作）

```csharp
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
        await Task.Delay(1000); // 模拟下载
        return "下载完成";
    }
);
```

> **注意**：`AddAsyncTool` 需要 `using System.Threading.Tasks;`

### 工具函数编写规范

1. **参数**：接收 `string args`（JSON 格式），用 `JsonConvert` 或 `JObject` 解析
2. **返回值**：返回 `string`，描述操作结果（成功/失败原因），AI 据此判断后续操作
3. **错误处理**：始终用 try-catch 包裹，返回友好错误信息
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
├── LLMDataTypes.cs              # 数据模型 (Message, Tool, ToolArguments, ToolProperty...)
├── LLMNetworkClient.cs          # 网络层 (复用 HttpClient)
└── Tool/
    ├── ToolRegister.cs          # 工具注册中心
    ├── SceneTool.cs             # 场景对象管理工具（已注册8个工具）
    └── ComponentTool.cs         # 组件管理工具（已注册1个工具）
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
    ├── 普通文本 → 显示 ✓
    └── tool_calls → ExecuteToolCallAsync()
         ↓
         执行 C# 函数
         ↓
         结果作为 tool 消息追加入对话
         ↓
         递归送回 LLM 继续推理
         ↓
         最终回复 → 显示 ✓
```

### 工具注册机制

```
[InitializeOnLoadMethod]
  → ToolRegister.AddSyncTool/AddAsyncTool()
    → 存入静态列表
      → LLMEditorAssistant.OnEnable()
        → ToolRegister.RegisterEditorTools(window)
          → window.RegisterTool(name, desc, params, func)
            → 加入 _toolFunctionMap + toolList
              → 下次 API 请求时自动包含所有工具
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

- 需在 **Unity Editor** 环境下运行（依赖 `UnityEditor` 命名空间）
- 需网络连接以访问 LLM API
- API Key 请妥善保管，不要提交到版本控制
- 新增工具后需 **重新编译脚本**（保存文件或切换回 Unity 即可自动触发）
- `ToolArguments` 和 `ToolProperty` 位于 `LLMDataTypes.cs`，无需额外 using

---

## 📄 License

MIT
