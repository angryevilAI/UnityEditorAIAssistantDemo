# UnityEditorAIAssistant 🧠🎮

**Unity 编辑器 AI 助手** — 在 Unity Editor 中集成大语言模型（LLM）的智能对话插件，支持 Function Calling（工具调用），让 AI 能直接操作编辑器。

---

## ✨ 功能总览

| 功能 | 说明 |
|------|------|
| 🤖 **LLM 多模型接入** | 兼容任何 OpenAI 格式的 API（DeepSeek、OpenAI、通义千问、Claude等） |
| 🛠️ **Function Calling** | AI 可调用注册好的 Unity 编辑器函数，直接操作场景、物体、组件 |
| 💬 **聊天窗口** | 内置对话界面，支持多轮上下文、用户消息与 AI 回复分离显示 |
| 🧠 **思考过程显示** | 支持显示模型的 reasoning/thinking 过程（如 DeepSeek R1） |
| 🎨 **Markdown 渲染** | 代码块（带复制按钮+独立滚动）、表格、加粗/斜体/行内代码/标题自动着色 |
| ⚡ **工具链自动循环** | 支持多轮工具调用，AI 可执行一系列操作后再给出最终回复 |
| ↩️ **Undo 支持** | 所有 AI 操作默认注册 Undo，误操作一键 Ctrl+Z 撤销 |
| 📊 **Token 消费统计** | 实时显示 token 用量、缓存命中率，关闭窗口自动持久化 |
| 🔌 **一键扩展工具** | `[InitializeOnLoadMethod]` + `ToolRegister.AddSyncTool()` 即可注册 |
| 💾 **配置自动持久化** | API URL/Key、模型名、设置项通过 `EditorPrefs` 自动保存 |
| 🔒 **防误删保护** | 删除操作弹出确认对话框，用户取消后 AI 可以感知并调整策略 |
| 🏠 **父对象支持** | 创建/修改物体时支持指定父对象，层级关系一目了然 |

---

## 📂 项目结构

```
Assets/Editor/
├── LLMEditorAssistant.cs      # 主窗口 UI + 核心调度逻辑
├── LLMDataTypes.cs             # 数据模型（Message/LLMRequest/LLMResponse/Tool等）
├── LLMNetworkClient.cs         # HTTP 网络层（复用 HttpClient）
├── MarkdownRenderer.cs         # 富文本渲染器（代码块/表格/行内格式）
└── Tool/
    ├── ToolRegister.cs         # 工具注册中心（AddSyncTool / AddAsyncTool）
    ├── ComponentTool.cs        # 组件管理工具（添加组件）
    └── SceneTool/
        ├── SceneTool.cs        # 场景工具注册入口（AutoRegister）
        ├── GetAllGameObjectsInfo.cs        # 获取所有游戏对象信息
        ├── GetSelectedGameObjectsInfo.cs   # 获取选中对象信息
        ├── GetGameObjectInfo.cs            # 按名称查询对象
        ├── CreateGameObject.cs             # 创建空白对象（仅Transform）
        ├── CreatePrimitive.cs              # 创建基础几何体
        ├── AlterGameObject.cs              # 修改对象属性
        ├── DeleteGameObject.cs             # 删除单个对象
        ├── DeleteGameObjects.cs            # 批量删除对象
        ├── GetSceneViewVisibleGameObjects.cs  # Scene视口可见对象
        └── GetGameViewVisibleGameObjects.cs   # Game视口可见对象
```

> **依赖**：`com.unity.nuget.newtonsoft-json`（通过 Package Manager 安装）

---

## 🚀 快速开始

### 1️⃣ 导入项目

将上述文件放入 Unity 项目的 `Assets/Editor/` 目录，保持目录结构不变。

### 2️⃣ 安装依赖

通过 **Window → Package Manager** 安装 `Newtonsoft Json`：
- 包名：`com.unity.nuget.newtonsoft-json`
- 或搜索 "Newtonsoft" 安装

### 3️⃣ 打开窗口

Unity 顶部菜单栏 → **Tools** → **AI 游戏开发助手**

### 4️⃣ 配置 API

| 字段 | 说明 | 默认值 |
|------|------|--------|
| **API URL** | LLM 接口地址（OpenAI 兼容格式） | `https://api.deepseek.com/v1/chat/completions` |
| **API Key** | 你的 API 密钥 | （留空） |
| **模型名称** | 使用的模型名 | `deepseek-v4-flash` |
| **启用思考过程** | 是否显示推理过程（reasoning_content） | ✅ 开启 |
| **思考强度** | Low / Medium / High / XHigh | High |
| **最大工具调用次数** | 单轮对话中 AI 最多连续调用几次工具 | 10 |

> 💡 想换模型？改 `API URL` 和 `模型名称` 即可：
> - OpenAI：`https://api.openai.com/v1/chat/completions` + `gpt-4o`
> - 通义千问：`https://dashscope.aliyuncs.com/compatible-mode/v1/chat/completions` + `qwen-max`
> - Claude（OpenAI 兼容代理）：对应代理地址 + `claude-sonnet-4-20250514`

### 5️⃣ 开始对话

在底部输入框输入需求 → 点击 **发送 (Send)**，AI 会思考并在需要时自动调用工具操作场景。所有输入框支持多行文本。

> ⚠️ 所有 `DeleteGameObject` 和 `DeleteGameObjects` 操作都会弹出确认对话框，点击「取消」AI 会收到反馈并调整策略。

### 6️⃣ 清空与重来

点击 **清空对话** 按钮，对话历史、Token 统计全部重置。

---

## 🛠️ 已有工具清单

### 📖 场景查询工具

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetAllGameObjectsInfo` | 获取场景中**所有**游戏对象的完整信息（Transform/组件/标签/层级/活跃状态/父对象） | 无 |
| `GetSelectedGameObjectsInfo` | 获取当前 Hierarchy 中**选中**的游戏对象信息 | 无 |
| `GetGameObjectInfo` | 按名称查询**指定**游戏对象的详细信息 | `name` |
| `GetSceneViewVisibleGameObjects` | 获取 Scene 窗口（开发者视角）视锥体内可见的、含 Renderer 的对象，含距摄像机距离 | 无 |
| `GetGameViewVisibleGameObjects` | 获取 Game 窗口（玩家视角）视锥体内可见的、含 Renderer 的对象，含距摄像机距离 | 无 |

> 每个查询工具返回 JSON 格式的完整信息：name、transform（position/rotation/scale）、layer、tag、active、is_static、components 列表、parent。视口可见工具还包含 renderer_type + distance_to_camera。

### ✏️ 场景创建/修改工具

| 工具名 | 功能 | 关键参数 |
|--------|------|----------|
| `CreateGameObject` | 创建空白游戏对象（仅 Transform 组件） | `name`**必填**；可选：position/rotation/scale/tag/layer/parent |
| `CreatePrimitive` | 创建基础几何体（带 MeshRenderer + Collider） | `name`+`type`**必填**；type 限定枚举：Cube/Sphere/Cylinder/Capsule/Plane/Quad |
| `AlterGameObject` | 修改游戏对象（改名、移动、旋转、缩放、改标签/层级、重新指定父对象） | `name`**必填**；全部可选。设为场景根物体传 `"null"` |
| `DeleteGameObject` | 删除单个游戏对象（确认弹窗 + Undo） | `name` |
| `DeleteGameObjects` | 批量删除多个游戏对象（确认弹窗 + Undo） | `names`（字符串数组） |

> 🔄 所有创建/修改/删除操作都通过 `Undo.RegisterCreatedObjectUndo` / `Undo.RecordObject` / `Undo.DestroyObjectImmediate` 注册 Undo，Ctrl+Z 可一键还原。

### 🧩 组件工具

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `AddComponent` | 为指定游戏对象添加组件 | `gameObjectName` + `componentType`（如 Rigidbody、BoxCollider、Light 等类型名） |

---

## 🔧 架构设计与执行流程

```
用户输入
  ↓
LLMEditorAssistant.SendMessageToLLM()
  ↓
LLMNetworkClient.SendChatRequestAsync()  ← HTTP → LLM API
  ↓
API 返回 → 解析 JSON → 提取 Message (role/tool_calls/reasoning_content)
  ↓
┌─ 是 tool_calls? ──→ ExecuteToolCallAsync()
│                          ↓
│                    查询 toolFunctionMap → 执行 C# 函数
│                          ↓
│                    返回 JSON 字符串 → 作为 tool 角色消息加入对话
│                          ↓
│                    递归调用 GetLLMResponseAsync() (下一轮)
│                          ↓
└─ 是 finish_reason=stop? ──→ 显示 AI 回复 + 释放 UI
     ↓
   finish_reason 其他? ──→ 报错
```

- 每轮工具调用计数，超过 `maxToolCallTimes` → 强制停止
- `pendingAssetRefresh` 标记所有工具操作完毕后统一执行 `AssetDatabase.Refresh()`
- `EditorPrefs` 持久化所有配置和 Token 统计

---

## 💡 使用提示

### 高效对话技巧

- **明确需求**：描述越具体，AI 操作越准确（如"在 (0, 1, 0) 位置创建一个名为 Wall 的 Cube"）
- **迭代调整**：先说"创建一个红色 Cube"，再说"把它放大到 (2, 1, 1)"，AI 会分步执行
- **AI 能感知场景**：用"场景里有哪些物体？"开始，AI 会先查询再操作
- **批量操作**："删掉所有名字以 Temp 开头的物体" → AI 会先用查询工具获取信息再调用批量删除

### 常见场景示例

```
🎯 "帮我创建一个场景：地面是一个大 Plane，上面有 3 个不同颜色的球体排成一行"
  → AI 会依次调用 CreatePrimitive(Plane) + CreatePrimitive(Sphere) ×3 + 调 AlterGameObject 调整位置

🎯 "把场景里所有 Cube 的缩放改为 (2, 1, 1)"
  → AI 调用 GetAllGameObjectsInfo 或 GetGameViewVisibleGameObjects 找到 Cube 后逐一 AlterGameObject

🎯 "给玩家角色添加一个 Rigidbody 和 BoxCollider"
  → AI 调用 GetGameObjectInfo 确认对象存在 → AddComponent 逐个添加

🎯 "把 Main Camera 的父对象设为空，放到根节点"
  → AI 调用 AlterGameObject(name="Main Camera", parent="null")
```

---

## 🔌 如何添加自定义工具

项目设计了简洁的工具注册体系，一行代码即可注册新工具。

### 快速模板

在 `Tool/` 目录下新建 C# 文件，写入以下模板：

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
            // 注册同步工具（推荐，大部分场景用这个）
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
        }

        private static string SetTimeScale(string args)
        {
            // args 是 JSON 字符串，由 AI 填充
            var json = JsonConvert.DeserializeObject<Dictionary<string, object>>(args);
            float scale = Convert.ToSingle(json["scale"]);
            Time.timeScale = scale;
            return $"时间缩放已设置为: {scale}";
        }
    }
}
```

### 参数类型参考

`ToolProperty` 支持以下类型：

| ToolType | C# 映射 | 说明 | 额外要求 |
|----------|---------|------|----------|
| `String` | `string` | 文本参数 | 可选传 `enumValues` 限制选项 |
| `Number` | `float/double` | 数值参数 | — |
| `Integer` | `int` | 整数参数 | — |
| `Boolean` | `bool` | 布尔参数 | — |
| `Array` | `JArray/list` | 数组参数 | **必须传 `items`** |
| `Object` | `JObject/dict` | 嵌套对象参数 | **必须传 `properties`** |

```csharp
// 带枚举值（AI 只能从中选择）
new ToolProperty(ToolType.String, "材质类型", new[] { "Standard", "URP/Lit", "HDRP/Lit" })

// 数组参数（必须指定 items）
new ToolProperty(ToolType.Array, "目标对象名称列表",
    new ToolProperty(ToolType.String, "游戏对象名称"))

// 嵌套对象参数（必须指定 properties）
new ToolProperty(ToolType.Object, "颜色配置", items: null, properties: new Dictionary<string, ToolProperty>
{
    { "r", new ToolProperty(ToolType.Number, "红色分量 0-1") },
    { "g", new ToolProperty(ToolType.Number, "绿色分量 0-1") },
    { "b", new ToolProperty(ToolType.Number, "蓝色分量 0-1") },
    { "a", new ToolProperty(ToolType.Number, "透明度 0-1") }
})

// 无参数工具：parameters 传 null
ToolRegister.AddSyncTool("ToggleMaximizeGameView", "最大化/还原 Game 窗口", null, ToggleMaximizeGameView);
```

### 异步工具

如果工具需要执行异步操作（如等待 AssetBundle 加载、网络请求等），使用 `AddAsyncTool`：

```csharp
ToolRegister.AddAsyncTool(
    toolName: "DownloadAsset",
    description: "从 URL 下载资源到本地",
    parameters: new ToolArguments { /* ... */ },
    function: async (args) =>
    {
        // 异步逻辑
        using var client = new HttpClient();
        var data = await client.GetByteArrayAsync(url);
        // ...
        return "下载完成";
    }
);
```

### 最佳实践

1. **描述要精确** — `description` 越清晰，AI 越不会误用。例如"删除单个游戏对象"而非简单的"删除"
2. **用枚举约束选项** — 当参数只能取固定值时，用 `enumValues` 限制，避免 AI 传无效值
3. **返回有用信息** — 函数返回的字符串会作为 tool 消息发给 AI，包含关键信息辅助决策
4. **用 Undo** — 修改场景的操作记得注册 Undo（`Undo.RecordObject` / `Undo.RegisterCreatedObjectUndo`）
5. **命名空间** — 工具类统一使用 `UnityEditorAIAssistant.Tools` 命名空间
6. **异常处理** — 捕获所有异常并返回友好的错误信息，AI 可以据此调整参数重试

---

## ⚙️ 架构细节

### 核心循环

1. **消息组装** → system prompt + 对话历史拼接
2. **请求发送** → HTTP POST 到 LLM API（流式：否）
3. **响应解析** → JSON 反序列化为 `LLMResponse`
4. **工具调度** → 若 `tool_calls` 存在，逐个执行并收集结果
5. **递归重入** → 工具结果作为新消息加入对话，继续请求（上限 `maxToolCallTimes`）
6. **完成收尾** → `finish_reason=stop` 时解锁 UI，刷新 AssetDatabase

### 关键设计

- **复用 HttpClient（单例）** — 避免 TCP 端口耗尽，提升性能
- **EditorPrefs 持久化** — API 配置、折叠面板状态、Token 统计跨会话保持
- **Domain Reload 安全** — `OnEnable()` 中重置 `isRequesting = false`，防止重新编译后 UI 锁死
- **重绘调度** — 使用 `EditorApplication.update` 统一驱动重绘，避免跨线程报错
- **`pendingAssetRefresh`** — 标记位在工具调用链全部执行完毕后统一刷新 AssetDatabase，避免频繁刷新

---

## 📋 系统 Prompt

AI 的系统 Prompt 为：

> "你是 Unity 引擎的专业 AI 助手。你的核心任务是协助开发者操作编辑器。只要用户的需求涉及到操控Unity引擎，你必须调用对应的工具(Tools)来完成，绝对不要仅用文字描述步骤！"

这确保了 AI **知行合一**，不会只停留在"建议怎么做"的阶段。

---

## 📄 许可证

MIT License

---

*Made with ❤️ by evilAI*
