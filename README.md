# UnityEditorAIAssistant 🧠🎮

**Unity 编辑器 AI 助手** — 在 Unity Editor 中集成大语言模型（LLM）的智能对话插件，支持 Function Calling（工具调用），让 AI 能直接操作编辑器。

---

## ✨ 功能总览

| 功能 | 说明 |
|------|------|
| 🤖 **LLM 多模型接入** | 兼容任何 OpenAI 格式的 API（DeepSeek、OpenAI、通义千问、Claude 等） |
| 🛠️ **Function Calling** | AI 通过工具调用直接操作 Unity 编辑器 —— 创建/修改/删除物体、管理组件、读写文件、移动文件、高亮资源 |
| 💬 **聊天窗口** | 内置对话界面，支持多轮上下文，用户与 AI 消息分色显示 |
| 🧠 **思考过程显示** | 支持显示模型的 reasoning/thinking 过程（如 DeepSeek R1） |
| 🎨 **Markdown 渲染** | 代码块（带复制按钮 + 独立滚动）、表格、加粗/斜体/行内代码/标题自动着色 |
| ⚡ **工具链自动循环** | 支持多轮工具调用，AI 可执行一系列操作后再给出最终回复 |
| ↩️ **Undo 支持** | 所有 AI 操作默认注册 Undo，误操作一键 Ctrl+Z 撤销 |
| 🔍 **反射级组件探查** | `GetComponentInfo` 可读取组件的字段/属性/方法及其当前值，`SetComponentProperty` 智能解析 Vector3/Color/Enum 等类型 |
| 📂 **文件系统操作** | AI 可以直接读写项目文件、创建/移动/删除脚本/Shader/配置文件，自动创建目录 |
| 🔊 **控制台日志读取** | AI 可以直接读取 Unity Console 日志，辅助分析和排查报错 |
| 🎯 **资源高亮定位** | AI 可以在 Project 面板中高亮选中指定文件或文件夹 |
| 📊 **Token 消费统计** | 实时显示 token 用量、缓存命中率、总消耗 |
| 🔒 **安全保护** | 删除操作弹出确认弹窗；文件系统限定项目根目录内，禁止越界读写 |
| 🔌 **一键扩展工具** | `[InitializeOnLoadMethod]` + `ToolRegister.AddSyncTool()` 一行注册 |
| 💾 **配置持久化** | API URL/Key、模型名、折叠面板状态、Token 统计通过 `EditorPrefs` 自动保存 |

---

## 📂 项目结构

```
Assets/Editor/
├── LLMEditorAssistant.cs              # 主窗口 UI + 核心调度逻辑
├── LLMDataTypes.cs                     # 数据模型（Message/LLMRequest/LLMResponse/Tool等）
├── LLMNetworkClient.cs                 # HTTP 网络层（复用 HttpClient 单例）
├── MarkdownRenderer.cs                 # 富文本渲染器（代码块/表格/行内格式）
├── Tool/
│   ├── ToolRegister.cs                 # 工具注册中心（AddSyncTool / AddAsyncTool）
│   │
│   ├── SceneTool/                      # 🎬 场景物体管理工具集
│   │   ├── SceneTool.cs                #   注册入口（10个工具）
│   │   ├── GetAllGameObjectsInfo.cs    #   获取所有游戏对象信息
│   │   ├── GetSelectedGameObjectsInfo.cs  # 获取选中对象信息
│   │   ├── GetGameObjectInfo.cs        #   按名称查询对象
│   │   ├── CreateGameObject.cs         #   创建空白对象（仅Transform）
│   │   ├── CreatePrimitive.cs          #   创建基础几何体（Cube/Sphere/Cylinder等）
│   │   ├── AlterGameObject.cs          #   修改对象属性（改名/移动/旋转/缩放/层级/父对象）
│   │   ├── DeleteGameObject.cs         #   删除单个对象（确认弹窗 + Undo）
│   │   ├── DeleteGameObjects.cs        #   批量删除对象（确认弹窗 + Undo）
│   │   ├── GetSceneViewVisibleGameObjects.cs # Scene视口视锥可见对象
│   │   └── GetGameViewVisibleGameObjects.cs  # Game视口视锥可见对象
│   │
│   ├── ComponentTool/                  # 🧩 组件管理工具集
│   │   ├── ComponentTool.cs            #   注册入口
│   │   ├── AddComponent.cs             #   添加组件
│   │   ├── RemoveComponent.cs          #   删除组件（确认弹窗 + Undo，Transform不可删）
│   │   ├── GetComponentInfo.cs         #   反射读取组件完整信息（字段/属性/方法+当前值）
│   │   └── SetComponentProperty.cs     #   智能修改组件属性（支持 Vector3/Color/Enum 自动解析）
│   │
│   ├── FileSystemTool/                 # 📁 文件系统工具集
│   │   ├── FileSystemTool.cs           #   注册入口
│   │   ├── GetAllFilesInDirectory.cs   #   列出目录下所有文件/文件夹
│   │   ├── ReadFile.cs                 #   读取文件（text/line/byte + 编码选择）
│   │   ├── WriteFile.cs                #   写入文件（自动创建目录）
│   │   ├── CreateDirectory.cs          #   创建文件夹
│   │   ├── MoveFile.cs                 #   移动/重命名文件
│   │   ├── MoveDirectory.cs            #   移动/重命名文件夹
│   │   ├── DeleteFile.cs               #   删除文件（确认弹窗）
│   │   └── RemoveDirectory.cs          #   删除文件夹（确认弹窗 + .meta 文件同步清理）
│   │
│   ├── EditorTool/                     # 🔧 编辑器实用工具集
│   │   ├── EditorTool.cs               #   注册入口
│   │   ├── GetConsoleMessages.cs       #   读取控制台日志（支持过滤错误/限制条数）
│   │   └── HighlightAsset.cs           #   在 Project 面板高亮选中文件或文件夹
│   │
│   └── AssetTool/                      # 📦 资源管理工具集（预留，待扩展）
│       └── AssetTool.cs                #   注册入口（当前为空）
```

> **依赖**：`com.unity.nuget.newtonsoft-json`（通过 Package Manager 安装）

---

## 🚀 快速开始

### 1️⃣ 导入项目

将上述文件放入 Unity 项目的 `Assets/Editor/` 目录，保持目录结构不变。

### 2️⃣ 安装依赖

通过 **Window → Package Manager** 安装 `Newtonsoft Json`：
- 包名：`com.unity.nuget.newtonsoft-json`
- 或搜索 "Newtonsoft" 后安装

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
| **最大工具调用次数** | 单轮中 AI 最多连续调用几次工具 | 10 |

> 💡 想换模型？改 `API URL` 和 `模型名称` 即可：
> - **OpenAI**：`https://api.openai.com/v1/chat/completions` + `gpt-4o`
> - **通义千问**：`https://dashscope.aliyuncs.com/compatible-mode/v1/chat/completions` + `qwen-max`
> - **Claude（代理）**：对应代理地址 + `claude-sonnet-4-20250514`

### 5️⃣ 开始对话

在底部输入框输入需求 → 点击 **发送 (Send)**，AI 会思考并在需要时自动调用工具操作编辑器。

> ⚠️ 所有 **删除** 操作（物体/组件/文件）都会弹出确认对话框，取消后 AI 会收到反馈并调整策略。

### 6️⃣ 清空与重来

点击 **清空对话** 按钮，对话历史、Token 统计全部重置。

---

## 🛠️ 已有工具清单

### 📖 场景查询工具

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetAllGameObjectsInfo` | 获取场景中**所有**游戏对象的完整信息（含 Transform/组件列表/标签/层级/活跃/静态/父对象） | 无 |
| `GetSelectedGameObjectsInfo` | 获取当前 Hierarchy **选中**的游戏对象信息 | 无 |
| `GetGameObjectInfo` | 按名称查询**指定**游戏对象 | `name` |
| `GetSceneViewVisibleGameObjects` | Scene 窗口视锥体内可见、含 Renderer 的对象（含到摄像机距离） | 无 |
| `GetGameViewVisibleGameObjects` | Game 窗口视锥体内可见、含 Renderer 的对象（含到摄像机距离） | 无 |

> 全部返回 JSON 格式，含 name/transform/position/rotation/scale/layer/tag/active/is_static/components/parent 等字段。视口可见工具额外包含 renderer_type + distance_to_camera。

### ✏️ 场景创建/修改工具

| 工具名 | 功能 | 关键参数 |
|--------|------|----------|
| `CreateGameObject` | 创建空白游戏对象（仅 Transform） | `name`(必填) + 可选 position/rotation/scale/tag/layer/parent |
| `CreatePrimitive` | 创建基础几何体（带 MeshRenderer + Collider） | `name`+`type`(必填)；type 枚举：Cube/Sphere/Cylinder/Capsule/Plane/Quad |
| `AlterGameObject` | 修改对象（改名/移动/旋转/缩放/标签/层级/父对象） | `name`(必填)，设场景根物体传 `"null"` |
| `DeleteGameObject` | 删除单个对象（确认弹窗 + Undo） | `name` |
| `DeleteGameObjects` | 批量删除对象（确认弹窗 + Undo） | `names`（字符串数组） |

> 🔄 所有操作通过 `Undo.RegisterCreatedObjectUndo` / `Undo.RecordObject` / `Undo.DestroyObjectImmediate` 注册，Ctrl+Z 可一键还原。

### 🧩 组件管理工具

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `AddComponent` | 为对象添加组件（自动搜索 UnityEngine. + 所有程序集） | `name` + `component`（如 Rigidbody、Light） |
| `RemoveComponent` | 删除组件（弹窗确认 + Undo，Transform 不可删） | `name` + `component` |
| `GetComponentInfo` | 反射读取组件完整信息（public 字段/属性名+类型+当前值、方法签名） | `name` + `component` |
| `SetComponentProperty` | 修改组件属性值（智能类型解析，见下文） | `name`+`component`+`property`+`value` |

**`SetComponentProperty` 的智能类型解析：**

| 参数值格式 | 解析目标 | 示例 |
|-----------|----------|------|
| 纯数字文本 | `int` / `float` | `"1.5"` → float, `"42"` → int |
| `"true"` / `"false"` | `bool` | `"true"` |
| 枚举成员名 | `Enum` | `"Directional"` → LightType.Directional |
| `[x, y, z]` | `Vector3` | `"[1.0, 2.0, 3.0]"` |
| `[x, y]` | `Vector2` | `"[0.5, 1.0]"` |
| `#RRGGBB` / `#RRGGBBAA` | `Color` | `"#FF0000"` → 红色, `"[1,0,0,1]"` 也支持 |

> 💡 使用前建议先调 `GetComponentInfo` 确认准确的属性变量名。

### 📂 文件系统工具

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetAllFilesInDirectory` | 列出目录下所有文件/文件夹（不填默认为 Assets） | `directory`（可选，相对路径） |
| `ReadFile` | 读取文件内容，支持 text/line/byte 模式 + 编码选择 | `filePath`+`readType`(必填)；`encoding`(可选：utf-8/gbk/utf-16le/utf-16be) |
| `WriteFile` | 写入文件内容（自动创建不存在的父目录，对话结束后统一刷新资产面板） | `filePath`+`content`(必填) |
| `CreateDirectory` | 创建文件夹（支持嵌套路径） | `path`(必填) |
| `MoveFile` | 移动/重命名文件（使用 AssetDatabase，自动处理 .meta） | `origin_path`+`target_path`(必填) |
| `MoveDirectory` | 移动/重命名文件夹（自动创建目标父目录，Unity 资产目录使用 AssetDatabase） | `origin_path`+`target_path`(必填) |
| `DeleteFile` | 删除文件（确认弹窗） | `filePath`(必填) |
| `RemoveDirectory` | 删除文件夹及其全部内容（确认弹窗 + 自动清理 .meta） | `path`(必填) |

> 🔒 **安全限制**：所有文件操作限定在 Unity 项目根目录内，越界访问会返回安全错误。

### 🔧 编辑器实用工具

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetConsoleMessages` | 读取 Unity 控制台日志，支持过滤和数量限制 | `limit`(可选，默认20) + `errors_only`(可选，布尔值) |
| `HighlightAsset` | 在 Project 面板高亮并选中指定文件或文件夹 | `path`(必填，相对路径) |

> `GetConsoleMessages` 兼容 Unity 2022 和 Unity 6000+ 的 Console 内部 API 差异。
> `HighlightAsset` 结合 `PingObject` 和 `Selection.activeObject` 实现精准定位。

---

## 🔧 架构设计与执行流程

```
用户输入
  ↓
LLMEditorAssistant.SendMessageToLLM()
  ↓
LLMNetworkClient.SendChatRequestAsync()  ← HTTP → LLM API
  ↓
API 返回 → 解析 JSON → 提取 tool_calls / reasoning_content / content
  ↓
┌─ tool_calls? ───→ ExecuteToolCallAsync()
│                        ↓
│                  查询 _toolFunctionMap → 执行 C# 函数
│                        ↓
│                  结果作为 tool 角色消息加入对话
│                        ↓
│                  递归 GetLLMResponseAsync() (下一轮)
│                        ↓
└─ finish_reason=stop? → 显示 AI 回复 + 解锁 UI + 统一刷新 AssetDatabase
     ↓
   其他 finish_reason  → 报错提示
```

**关键设计：**
- 工具调用超出 `maxToolCallTimes` → 强制停止，防止无限循环
- `pendingAssetRefresh` 标记 → 工具链全部结束后统一刷新 AssetDatabase，避免频繁刷新导致卡顿
- `EditorPrefs` 持久化 → 所有 API 配置、折叠面板状态、Token 统计跨会话保存
- 复用 `HttpClient` 单例 → 避免 TCP 端口耗尽
- **Domain Reload 安全** → `OnEnable` 重置 `isRequesting = false`，防止重新编译后 UI 锁死

---

## 💡 使用场景示例

```
🎯 "帮我建一个场景：地面用 Plane，上面摆 3 个不同颜色的球体排成一行"
  → AI 调用 CreatePrimitive(Plane) → CreatePrimitive(Sphere)×3 → AddComponent(Light)→SetComponentProperty(color)

🎯 "把场景里所有 Cube 的缩放改为 (2, 1, 1)"
  → AI 调用 GetAllGameObjectsInfo → 筛选 Cube → 逐个 AlterGameObject

🎯 "给玩家角色添加 Rigidbody 和 BoxCollider，调整质量设为 10"
  → GetGameObjectInfo → AddComponent(Rigidbody) → AddComponent(BoxCollider) → SetComponentProperty(mass=10)

🎯 "帮我生成一个移动脚本放在 Assets/Scripts/ 下"
  → WriteFile(filePath="Assets/Scripts/PlayerMovement.cs", content="...")

🎯 "看看 Assets 目录下有什么文件"
  → GetAllFilesInDirectory → 返回完整文件列表

🎯 "这个 Light 的强度我要调到 2.0，颜色改成暖黄色"
  → GetComponentInfo → SetComponentProperty(Light, intensity, "2.0") → SetComponentProperty(Light, color, "#FFD700")

🎯 "把 Assets/Shaders/ 文件夹改名为 Assets/Shaders_Old/"
  → MoveDirectory(origin_path="Assets/Shaders", target_path="Assets/Shaders_Old")

🎯 "帮我把 Console 报错信息读出来分析一下"
  → GetConsoleMessages(limit=30, errors_only=true) → AI 分析错误原因并给出修复建议

🎯 "高亮选中 Assets/Prefabs/Player.prefab"
  → HighlightAsset(path="Assets/Prefabs/Player.prefab")
```

---

## 🔌 如何添加自定义工具

工具系统设计极简，新建 C# 文件 + 一个注册方法即可。

### 快速模板

在 `Tool/` 下新建文件（或创建自己的工具子目录），写入：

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
            // 推荐：同步工具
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
            // args 是 AI 填充的 JSON 字符串
            var json = JsonConvert.DeserializeObject<Dictionary<string, object>>(args);
            float scale = Convert.ToSingle(json["scale"]);
            Time.timeScale = scale;
            return $"时间缩放已设置为: {scale}";
        }
    }
}
```

### 参数类型参考

| ToolType | 说明 | 额外要求 |
|----------|------|----------|
| `String` | 文本参数 | 可选传 `enumValues` 限制 AI 选项 |
| `Number` | 浮点数 | — |
| `Integer` | 整数 | — |
| `Boolean` | 布尔值 | — |
| `Array` | 数组 | **必须传 `items`** |
| `Object` | 嵌套对象 | **必须传 `properties`** |

```csharp
// 带枚举限制（AI 只能从中选）
new ToolProperty(ToolType.String, "渲染管线", new[] { "Standard", "URP", "HDRP" })

// 数组参数（必须指定 items）
new ToolProperty(ToolType.Array, "目标对象列表",
    new ToolProperty(ToolType.String, "游戏对象名称"))

// 嵌套对象参数（必须指定 properties）
new ToolProperty(ToolType.Object, "颜色", null, null, new Dictionary<string, ToolProperty>
{
    { "r", new ToolProperty(ToolType.Number, "红 0-1") },
    { "g", new ToolProperty(ToolType.Number, "绿 0-1") },
    { "b", new ToolProperty(ToolType.Number, "蓝 0-1") },
})

// 无参数工具传 null
ToolRegister.AddSyncTool("ToggleMaximize", "最大化/还原 Game 窗口", null, ToggleMaximize);
```

### 异步工具

需要异步操作（如网络请求、AssetBundle 加载）时用 `AddAsyncTool`：

```csharp
ToolRegister.AddAsyncTool(
    toolName: "DownloadAsset",
    description: "从 URL 下载资源到本地",
    parameters: new ToolArguments { /* ... */ },
    function: async (args) =>
    {
        using var client = new HttpClient();
        var data = await client.GetByteArrayAsync(url);
        return "下载完成";
    }
);
```

### 最佳实践

1. **描述要精确** — `description` 越清晰，AI 越不会误用
2. **用枚举约束选项** — 固定选项用 `enumValues` 限制，避免 AI 传无效值
3. **返回有用信息** — 函数返回字符串会作为 tool 消息发给 AI，辅助决策
4. **用 Undo** — 修改场景的操作记得 `Undo.RecordObject` / `Undo.RegisterCreatedObjectUndo`
5. **异常处理** — 捕获异常并返回友好错误信息，AI 可据其调整重试
6. **命名空间统一** — 使用 `UnityEditorAIAssistant.Tools`
7. **用 `pendingAssetRefresh`** — 创建/修改文件的工具设此标记，避免频繁刷新

---

## 📋 系统 Prompt

```text
你是 Unity 引擎的专业 AI 助手。你的核心任务是协助开发者操作编辑器。
只要用户的需求涉及到操控Unity引擎，你必须调用对应的工具(Tools)来完成，
绝对不要仅用文字描述步骤！
```

> 这确保了 AI **知行合一**，不会停留在"建议怎么做"的阶段。

---

## 📄 许可证

本项目采用 MIT 许可证。详见 [LICENSE](./LICENSE) 文件。

---

*Made with ❤️ by evilAI*
