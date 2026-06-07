# UnityEditorAIAssistant 🧠🎮

**Unity 编辑器 AI 助手** — 在 Unity Editor 中集成大语言模型的智能对话插件，支持 **Function Calling**，让 AI 能直接通过工具调用操作编辑器。

## ✨ 功能总览

| 特性 | 说明 |
|------|------|
| **🤖 多模型接入** | 兼容所有 **OpenAI 格式** 的 API（DeepSeek / OpenAI / 通义千问 / Claude 等），只需改 URL 和模型名 |
| **🛠️ Function Calling** | AI 通过工具调用直接操控 Unity 编辑器 —— 创建/修改/删除物体、管理组件、读写文件、高亮资源 |
| **💬 聊天窗口** | 内置 `EditorWindow` 对话界面，用户/AI 消息分色显示，支持多轮上下文 |
| **🧠 思考过程显示** | 支持显示模型的 `reasoning_content`（如 DeepSeek R1），带闪烁光标动画 |
| **🌊 流式输出** | SSE 流式传输，AI 思考与回复内容实时逐 token 显示 |
| **🎨 Markdown 渲染** | 代码块（复制按钮 + 独立滚动）、表格、行内代码、加粗/斜体、标题自动着色，分隔线 |
| **⚡ 工具链自动循环** | AI 可连续调用工具（至多 `maxToolCallTimes` 次），全部执行完再给出最终回复 |
| **↩️ Undo 支持** | 场景操作注册 Undo，误操作一键 **Ctrl+Z** 撤销 |
| **🔍 反射级组件探查** | `GetComponentInfo` 读取组件 public 字段/属性/方法的名称及当前值；`SetComponentProperty` 智能解析 Vector3 / Color / Enum 等 |
| **📂 文件系统操作** | AI 可直接读写项目文件、创建/移动/删除目录，自动创建父目录（写入后需手动停止对话触发 AssetDatabase 刷新） |
| **📦 资产管理** | 资产批量管理工具集：批量读写、创建、移动、删除 |
| **🔊 控制台日志读取** | AI 可直接读取 Unity Console 日志，辅助分析和排查报错 |
| **🎯 资源高亮定位** | 在 Project 面板中高亮选中指定文件或文件夹 |
| **📊 Token 统计** | 实时显示输出/输入/缓存命中/total token 用量及缓存命中率 |
| **🔒 安全保护** | 删除操作弹出确认弹窗；文件系统限定项目根目录内，禁止越界读写 |
| **💾 配置持久化** | API URL/Key、模型名、折叠面板、Token 统计等通过 `EditorPrefs` 自动保存 |
| **🔄 对话持久化** | 对话上下文自动保存到 `Library/LLM_Context.json`，重启 Unity 后仍在 |
| **🔌 一键扩展工具** | `[InitializeOnLoadMethod]` + `ToolRegister.AddSyncTool()` 一行注册自定义工具 |

---

## 🚀 快速开始

### 1️⃣ 安装依赖

通过 **Window → Package Manager** 安装 `Newtonsoft Json`：
- 包名：`com.unity.nuget.newtonsoft-json`
- 或搜索 "Newtonsoft" 后安装

### 2️⃣ 导入脚本

将仓库中所有 `.cs` 文件放入 Unity 项目的 `Assets/Editor/` 目录，保持目录结构不变。
> 如果不是全新项目，注意不要覆盖已有文件。

### 3️⃣ 打开窗口

Unity 顶部菜单栏 → **Tools** → **AI 游戏开发助手**（窗口标题：**AI 助手**）

### 4️⃣ 配置 API

| 配置项 | 说明 | 默认值 |
|--------|------|--------|
| **API URL** | LLM 接口地址（OpenAI 兼容格式） | `https://api.deepseek.com/v1/chat/completions` |
| **API Key** | 认证密钥 | （留空） |
| **模型名称** | 使用的模型名 | `deepseek-v4-flash` |
| **启用流式传输** | SSE 流式输出 | ✅ 开启 |
| **启用思考过程** | 是否显示 `reasoning_content` | ✅ 开启 |
| **思考强度** | 推理强度 | `High`（Low/Medium/High/XHigh） |
| **最大工具调用次数** | 单轮 AI 最多连续调用几次工具 | `10` |

> 💡 **换模型**：改 `API URL` + `模型名称` 即可。
> - **OpenAI**：`https://api.openai.com/v1/chat/completions` + `gpt-4o`
> - **通义千问**：`https://dashscope.aliyuncs.com/compatible-mode/v1/chat/completions` + `qwen-max`
> - **Claude（代理）**：对应代理地址 + 模型名

### 5️⃣ 开始使用

在底部输入框输入需求 → 点击 **发送 (Send)**，AI 会思考并在需要时自动调用工具操作编辑器。正在请求时可点击 **停止 (Stop)** 中断。

> ⚠️ 所有 **删除** 操作（场景物体/组件/文件）都会弹出确认对话框。

### 6️⃣ 清空与重来

点击 **清空对话** 按钮，对话历史、Token 统计全部重置，上下文文件同时清空。

---

## 📂 项目结构

```
Assets/Editor/
├── LLMEditorAssistant.cs              # 核心调度逻辑、工具注册、Token 统计
├── LLMDataTypes.cs                     # 数据模型（Message/LLMRequest/LLMResponse/Tool 等）
├── LLMNetworkClient.cs                 # HTTP/SSE 网络层（复用 HttpClient 单例）
├── UnityEditorAIAssistantWindow.cs     # EditorWindow 窗口 UI
├── MarkdownRenderer.cs                 # 富文本渲染器
│
└── Tool/
    ├── ToolRegister.cs                 # 工具注册中心（AddSyncTool / AddAsyncTool）
    │
    ├── SceneTool/                      # 🎬 场景物体管理
    │   ├── SceneTool.cs                # 注册入口（9 个工具）
    │   ├── GetAllGameObjectsInfo.cs
    │   ├── GetSelectedGameObjectsInfo.cs
    │   ├── GetGameObjectInfo.cs
    │   ├── CreateGameObject.cs
    │   ├── CreatePrimitive.cs
    │   ├── AlterGameObject.cs
    │   ├── DeleteGameObject.cs          # 内部实现（未单独注册为工具，被批量工具调用）
    │   ├── DeleteGameObjects.cs
    │   ├── GetSceneViewVisibleGameObjects.cs
    │   └── GetGameViewVisibleGameObjects.cs
    │
    ├── ComponentTool/                  # 🧩 组件管理
    │   ├── ComponentTool.cs            # 注册入口（5 个工具）
    │   ├── AddComponent.cs
    │   ├── RemoveComponent.cs
    │   ├── GetComponentInfo.cs
    │   ├── SetComponentProperty.cs
    │   └── SetComponentReference.cs
    │
    ├── FileSystemTool/                 # 📁 文件系统操作
    │   ├── FileSystemTool.cs           # 注册入口（8 个工具）
    │   ├── GetAllFilesInDirectory.cs
    │   ├── ReadFile.cs
    │   ├── WriteFile.cs
    │   ├── CreateDirectory.cs          # 注册名为 CreateDictionary（拼写保留）
    │   ├── MoveFile.cs
    │   ├── MoveDirectory.cs
    │   ├── DeleteFile.cs
    │   └── RemoveDirectory.cs
    │
    ├── EditorTool/                     # 🔧 编辑器实用工具
    │   ├── EditorTool.cs               # 注册入口（2 个工具）
    │   ├── GetConsoleMessages.cs
    │   └── HighlightAsset.cs
    │
    └── AssetTool/                      # 📦 资产批量管理
        ├── AssetTool.cs                # 注册入口（8 个工具）
        ├── GetSelectedAssetInfo.cs
        ├── GetAllAssetsInDirectory.cs
        ├── ReadFiles.cs
        ├── WriteFiles.cs
        ├── CreateDirectories.cs
        ├── MoveAssets.cs
        ├── MoveDirectories.cs
        └── DeleteAssets.cs
```

---

## 🛠️ 工具清单（全）

### 🎬 场景查询

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetAllGameObjectsInfo` | 获取场景中**所有**游戏对象完整信息（含 Transform/组件/标签/层/活跃/静态/父对象）。⚠️ 如非必要不要使用，建议用名称查询 | _无_ |
| `GetSelectedGameObjectsInfo` | 获取当前 Hierarchy **选中**的游戏对象信息 | _无_ |
| `GetGameObjectInfo` | 按名称查询指定游戏对象 | `name` |
| `GetSceneViewVisibleGameObjects` | Scene 窗口视锥内可见 + Renderer 的对象（含到摄像机距离） | _无_ |
| `GetGameViewVisibleGameObjects` | Game 窗口视锥内可见 + Renderer 的对象（含到摄像机距离） | _无_ |

> 返回 JSON：`name / transform / position / rotation / scale / layer / tag / active / is_static / components / parent`。视口工具额外含 `renderer_type` + `distance_to_camera`。

### ✏️ 场景创建/修改

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `CreateGameObject` | 创建空白游戏对象（仅 Transform） | `name` **必填** + 可选 `local_position` / `local_rotation` / `local_scale`(Array) / `tag` / `layer`(int) / `parent` |
| `CreatePrimitive` | 创建基础几何体（MeshRenderer + Collider） | `name` + `type` **必填**；type 枚举: `Cube` / `Sphere` / `Cylinder` / `Capsule` / `Plane` / `Quad`；可选参数同上 |
| `AlterGameObject` | 修改对象属性 | `name` **必填** + 可选 `new_name` / `local_position` / `local_rotation` / `local_scale` / `active`(bool) / `tag` / `layer`(int) / `parent`（设为根传 `"null"`） |
| `DeleteGameObjects` | **批量**删除游戏对象（确认弹窗 + Undo） | `names` **必填**（字符串数组） |

> ⚠️ 注意：只有 `DeleteGameObjects` 注册为工具（批量删除），单个删除请传单元素数组。
> 🔄 所有操作通过 `Undo.RegisterCreatedObjectUndo` / `Undo.RecordObject` / `Undo.DestroyObjectImmediate` 注册。

### 🧩 组件管理

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `AddComponent` | 为对象添加组件（自动搜索所有已加载程序集） | `name` + `component` **必填** |
| `RemoveComponent` | 删除组件（确认弹窗 + Undo，Transform 不可删除） | `name` + `component` **必填** |
| `GetComponentInfo` | 反射读取组件完整信息（public 字段/属性名+类型+当前值、方法签名） | `name` + `component` **必填** |
| `SetComponentProperty` | 智能修改组件属性值（自动解析类型，见下方说明） | `name` + `component` + `property` + `value` **必填** |
| `SetComponentReference` | 设置 public 或 [SerializeField] private 的对象引用，支持场景对象和 Project 资产 | 见下方参数表 |

**`SetComponentProperty` 值类型自动解析：**

| 值格式 | 解析目标 | 示例 |
|--------|----------|------|
| 纯数字 | `int` / `float` | `"1.5"` → float，`"42"` → int |
| `"true"` / `"false"` | `bool` | `"true"` |
| 枚举成员名 | `Enum` | `"Directional"` → `LightType.Directional` |
| `[x, y, z]` | `Vector3` | `"[1.0, 2.0, 3.0]"` |
| `[x, y]` | `Vector2` | `"[0.5, 1.0]"` |
| `#RRGGBB` / `#RRGGBBAA` | `Color` | `"#FF0000"` → 红色 |

💡 使用前建议先调 `GetComponentInfo` 确认准确的属性变量名。

**`SetComponentReference` 参数：**

| 参数 | 类型 | 说明 |
|------|------|------|
| `target_name_or_path` | String | 目标对象的名称（场景）或相对路径（Project 资产） |
| `target_is_asset` | Boolean | 目标是否为 Project 资产 |
| `component` | String | 目标组件类型（如 `PlayerController`） |
| `property` | String | 要赋值的变量名 |
| `reference_name_or_path` | String | 引用：场景物体名 / Project 资产相对路径 |
| `reference_is_asset` | Boolean | 引用是否为 Project 资产 |
| `reference_type` | String | 引用具体类型（如 `GameObject`、`Transform`、`Material`、`AudioClip` 等） |

### 📂 文件系统

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetAllFilesInDirectory` | 列出目录下所有文件/文件夹 | `directory`（可选，默认 `Assets`） |
| `ReadFile` | 读取文件内容 | `filePath` + `readType` **必填**；`encoding`（可选: `utf-8` / `utf-16le` / `utf-16be`）；`readType` 枚举: `text` / `line` / `byte` |
| `WriteFile` | 写入文本内容到文件（自动创建父目录）⚠️ 写入完成后需停止当前对话让 Unity 重新加载 | `filePath` + `content` **必填** |
| `CreateDictionary` | 创建文件夹（支持嵌套路径） | `path` **必填** |
| `DeleteFile` | 删除文件（确认弹窗） | `filePath` **必填** |
| `MoveFile` | 移动/重命名文件（AssetDatabase 方式，自动处理 .meta） | `origin_path` + `target_path` **必填** |
| `MoveDirectory` | 移动/重命名文件夹（自动创建目标父目录） | `origin_path` + `target_path` **必填** |
| `RemoveDirectory` | 删除文件夹及其全部内容（确认弹窗 + 自动清理 .meta） | `path` **必填** |

> 🔒 **安全限制**：所有文件操作限定在 Unity 项目根目录内，越界访问返回安全错误。
> 📝 `CreateDictionary` 实际对应创建文件夹功能（代码中注册名保留了 typo）。

### 📦 资产管理（批量操作）

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetSelectedAssetInfo` | 获取 Project 面板当前选中资产的信息 | _无_ |
| `GetAllAssetsInDirectory` | 获取指定目录下所有资产（Unity 工作路径内） | `directory`（可选） |
| `ReadFiles` | 批量读取多个文件内容 | `files` **必填**（字符串数组或对象数组） |
| `WriteFiles` | 批量写入文本内容到多个文件，全部完成后统一刷新 AssetDatabase | `files` **必填**（含 `filePath` + `content`） |
| `CreateDirectories` | 批量创建文件夹 | `paths` **必填**（数组） |
| `MoveAssets` | 批量移动资产 | `assetMoves` **必填**（含 `origin_path` + `target_path`） |
| `MoveDirectories` | 批量移动文件夹 | `folderMoves` **必填**（含 `origin_path` + `target_path`） |
| `DeleteAssets` | 批量删除资产 | `assetPaths` **必填**（数组） |

### 🔧 编辑器实用工具

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetConsoleMessages` | 读取 Unity 控制台日志（兼容 2022 / 6000+） | `limit`（可选 int，默认 20）+ `errors_only`（可选 bool） |
| `HighlightAsset` | 在 Project 面板高亮并选中指定文件或文件夹（PingObject + Selection） | `path` **必填** |

---

## 🧩 架构设计

```
用户输入
  ↓
UnityEditorAIAssistantWindow (EditorWindow)
  └─ OnGUI() → DrawSettingsPanels() / DrawChatHistory() / DrawBottomPanel()
       ↓
LLMEditorAssistant.SendMessageToLLM("user", message)
  └─ MessageList 追加用户消息
       ↓ 异步执行
  LLMNetworkClient.SendChatRequestAsync()
  ├─ 组装 LLMRequest JSON → POST → LLM API
  ├─ 流式模式: SSE 逐行解析，onStreamDelta 回调 → 实时更新 UI
  └─ 非流式: 一次性读取完整响应
       ↓
  解析 response → 提取 tool_calls / reasoning_content / content
       ↓
  ┌─ 有 tool_calls?
  │   ├─ 遍历每个 tool_call
  │   │   ├─ _toolFunctionMap[name] → 执行 C# 函数
  │   │   └─ tool 角色消息加入对话
  │   ├─ finish_reason == "tool_calls" → 递归 GetLLMResponseAsync()（+1 计数）
  │   └─ 超 maxToolCallTimes → 强制停止
  │
  └─ finish_reason == "stop"
      ├─ 解锁 UI
      ├─ 如果 pendingAssetRefresh == true → 统一 AssetDatabase.Refresh()
      └─ 触发 OnLLMResponse 事件
```

### 关键设计

- **工具循环保护**：递归计数超出 `maxToolCallTimes` → 强制停止，防止无限循环
- **延迟刷新**：`pendingAssetRefresh` 布尔标记工具链全部结束后统一 `AssetDatabase.Refresh()`，避免频繁刷新导致卡顿
- **配置持久化**：`EditorPrefs` 保存 API 配置、折叠面板状态、Token 统计
- **对话持久化**：`MessageList` 序列化为 JSON 写入 `Library/LLM_Context.json`，重启 Unity 后自动恢复
- **HttpClient 单例**：复用 `static HttpClient`，避免 TCP 端口耗尽
- **Domain Reload 安全**：`OnEnable` 重置 `IsRequesting = false`，防止重新编译后 UI 锁死
- **Token 统计**：从 API 响应 `usage` 结构中获取 completion/prompt/cache_hit/cache_miss/total tokens
- **取消请求**：`CancellationTokenSource.Cancel()` 可中断正在进行的 API 请求
- **Prefab Stage 兼容**：`FindGameObject` 同时支持普通场景和 Prefab 编辑模式

---

## 🔌 扩展自定义工具

工具系统极简：新建 C# 文件 + `[InitializeOnLoadMethod]` + 一行 `AddSyncTool`。

### 同步工具模板

```csharp
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;
using System.Collections.Generic;
using UnityEditorAIAssistant.Tools;

public static class MyCustomTool
{
    [InitializeOnLoadMethod]
    public static void AutoRegister()
    {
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
            function: (args) =>
            {
                var json = JsonConvert.DeserializeObject<Dictionary<string, object>>(args);
                float scale = Convert.ToSingle(json["scale"]);
                Time.timeScale = scale;
                return $"时间缩放已设置为: {scale}";
            }
        );
    }
}
```

### 参数类型参考

| ToolType | 说明 | 要求 |
|----------|------|------|
| `String` | 文本 | 可选传 `enumValues`（`string[]`）限制 AI 选项 |
| `Number` | 浮点数 | — |
| `Integer` | 整数 | — |
| `Boolean` | 布尔值 | — |
| `Array` | 数组 | **必须传 `items`**（`ToolProperty`） |
| `Object` | 嵌套对象 | **必须传 `properties`**（`Dictionary<string, ToolProperty>`） |

```csharp
// 枚举限制（AI 只能从中选）
new ToolProperty(ToolType.String, "渲染管线", new[] { "Standard", "URP", "HDRP" })

// 数组参数
new ToolProperty(ToolType.Array, "目标对象列表",
    new ToolProperty(ToolType.String, "游戏对象名称"))

// 嵌套对象
new ToolProperty(ToolType.Object, "颜色", null, null, new Dictionary<string, ToolProperty>
{
    { "r", new ToolProperty(ToolType.Number, "红 0-1") },
    { "g", new ToolProperty(ToolType.Number, "绿 0-1") },
    { "b", new ToolProperty(ToolType.Number, "蓝 0-1") },
})

// 无参数工具
ToolRegister.AddSyncTool("ToggleMaximize", "最大化/还原 Game 窗口", null, ToggleMaximize);
```

### 异步工具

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

1. **描述精准** — `description` 越清晰，AI 越少误用
2. **用枚举约束** — 固定选项用 `enumValues`，避免 AI 传无效值
3. **返回有用信息** — 返回值作为 tool 消息发给 AI 辅助决策
4. **使用 Undo** — 修改场景记得 `Undo.RecordObject` / `Undo.RegisterCreatedObjectUndo`
5. **异常处理** — 捕获异常并返回友好信息，AI 可据此调整重试
6. **用 `pendingAssetRefresh`** — 修改了文件的工具设 `LLMEditorAssistant.pendingAssetRefresh = true`
7. **命名空间** — 使用 `UnityEditorAIAssistant.Tools`

---

## 💡 使用场景示例

```
🎯 "帮我建一个场景：地面用 Plane，上面摆 3 个不同颜色的球体排成一行"
  → CreatePrimitive(name="Ground", type="Plane")
  → CreatePrimitive(name="Ball1", type="Sphere", local_position=[-3,0.5,0])
  → ... → AddComponent(name="Ball1", component="Light")
  → SetComponentProperty(name="Ball1", component="Light", property="color", value="#FF0000")

🎯 "给玩家角色添加 Rigidbody，质量设为 10"
  → AddComponent(name="Player", component="Rigidbody")
  → SetComponentProperty(name="Player", component="Rigidbody", property="mass", value="10")

🎯 "把场景里所有 Cube 的缩放改为 (2, 1, 1)"
  → GetAllGameObjectsInfo
  → 筛选 Cube → 逐个 AlterGameObject(name="...", local_scale=[2,1,1])

🎯 "帮我生成一个移动脚本放在 Assets/Scripts/ 下"
  → WriteFile(filePath="Assets/Scripts/PlayerMovement.cs", content="...")

🎯 "看看 Assets 目录下有什么文件"
  → GetAllFilesInDirectory → 返回文件列表

🎯 "这个 Light 的强度调到 2.0，颜色改成暖黄色"
  → SetComponentProperty(name="Directional Light", component="Light", property="intensity", value="2.0")
  → SetComponentProperty(name="Directional Light", component="Light", property="color", value="#FFD700")

🎯 "帮我把 Console 报错读出来分析一下"
  → GetConsoleMessages(limit=30, errors_only=true) → AI 分析并给出修复建议

🎯 "把 Assets/Shaders/ 改名为 Assets/Shaders_Old/"
  → MoveDirectory(origin_path="Assets/Shaders", target_path="Assets/Shaders_Old")

🎯 "高亮选中 Assets/Prefabs/Player.prefab"
  → HighlightAsset(path="Assets/Prefabs/Player.prefab")
```

---

## 📜 系统 Prompt

```text
你是 Unity 引擎的专业 AI 助手。你的核心任务是协助开发者操作编辑器。
只要用户的需求涉及到操控Unity引擎，你必须调用对应的工具(Tools)来完成，
绝对不要仅用文字描述步骤！

【格式严格要求】：由于编辑器UI渲染器的限制，绝对不要在 Markdown 表格（Table）
内部使用多行代码块（```）。如果需要展示代码，请务必将其单独放在表格外部展示。
```

> 这确保了 AI **知行合一**，不会停留在"建议怎么做"的阶段。

---

## ⚙️ 完整配置参数

| 配置项 | 类型 | 默认值 | 存储方式 |
|--------|------|--------|----------|
| API URL | string | `https://api.deepseek.com/v1/chat/completions` | EditorPrefs |
| API Key | string | `""` | EditorPrefs |
| 模型名称 | string | `deepseek-v4-flash` | EditorPrefs |
| 启用流式传输 | bool | `true` | EditorPrefs |
| 启用思考过程 | bool | `true` | EditorPrefs |
| 思考强度 | enum | `High` | EditorPrefs |
| 最大工具调用次数 | int | `10` | EditorPrefs |
| 停止序列 | string[] | `[]` | 运行时 |
| 面板折叠状态 | bool | 展开 | EditorPrefs |
| Token 统计 | int | `0` | EditorPrefs |
| 对话历史 | JSON file | `[]` | `Library/LLM_Context.json` |

---

## 🧪 开发与贡献

### 环境要求

- Unity **2020.3 LTS** 或更高
- 依赖：`com.unity.nuget.newtonsoft-json`
- .NET **4.x** / **NET Standard 2.1**

### 本地开发

```bash
git clone https://github.com/evilai/UnityEditorAIAssistant.git
```

将 `Assets/Editor/` 目录复制到 Unity 项目中即可使用。

### 贡献指南

1. Fork 本仓库
2. 创建特性分支：`git checkout -b feat/amazing-feature`
3. 提交更改：`git commit -m 'feat: 添加某个功能'`
4. 推送分支：`git push origin feat/amazing-feature`
5. 提交 Pull Request

---

## 📋 路线图

- [x] ~~LLM 多模型接入（OpenAI 格式兼容）~~
- [x] ~~Function Calling 工具调用框架~~
- [x] ~~场景物体 CRUD 工具集~~
- [x] ~~组件反射管理工具集（含引用设置）~~
- [x] ~~文件系统操作工具集~~
- [x] ~~编辑器实用工具（日志读取 + 资源高亮）~~
- [x] ~~资产批量管理工具集（批量读写/移动/删除）~~
- [x] ~~SSE 流式输出~~
- [x] ~~自定义工具注册机制（同步/异步）~~
- [x] ~~对话持久化（Library/LLM_Context.json）~~
- [ ] 自定义 Prompt 模板 / 预设角色
- [ ] 多模态输入（截图分析场景）
- [ ] CI 集成：Editor 命令行模式
- [ ] 场景性能分析与优化建议
- [ ] 代码生成增强

---

## 🐛 问题反馈

遇到问题？提交 Issue，附上：

- Unity 版本 & 操作系统
- API 模型与具体配置
- 复现步骤 & 控制台错误日志
- 相关截图

---

## 📄 许可证

本项目基于 MIT License 开源。详见 [LICENSE](LICENSE)。

---

<p align="center">
  Made with ❤️ by evilAI — 把 AI 嵌进 Unity，让编辑器听懂人话。
</p>
