# UnityEditorAIAssistant 🧠🎮

**Unity 编辑器 AI 助手** — 在 Unity Editor 中集成大语言模型（LLM）的智能对话插件，支持 Function Calling（工具调用），让 AI 能直接操作编辑器。

---

## ✨ 功能总览

| 功能 | 说明 |
|------|------|
| 🤖 **LLM 多模型接入** | 兼容任何 OpenAI 格式的 API（DeepSeek、OpenAI、通义千问 等） |
| 🛠️ **Function Calling** | AI 通过工具调用直接操作 Unity 编辑器 —— 27 个内置工具覆盖场景/组件/资产/编辑器/网络 |
| 💬 **聊天窗口** | 内置 EditorWindow 对话界面，用户与 AI 消息分色显示，支持多轮上下文 |
| 🌊 **流式输出** | SSE 逐 token 实时显示 AI 回复，60fps 定时刷新，文字流畅无卡顿 |
| 🧠 **思考过程显示** | 支持显示模型的 reasoning/thinking 过程（如 DeepSeek R1），带闪烁光标动画 |
| 🎨 **Markdown 渲染** | 代码块（带复制按钮 + 独立滚动）、表格、加粗/斜体/行内代码/标题自动着色 |
| ⚡ **工具链自动循环** | 支持多轮连续工具调用，AI 执行完一系列操作后再给出最终回复 |
| ↩️ **Undo 支持** | 所有场景操作默认注册 Undo，误操作一键 Ctrl+Z 撤销 |
| 🔍 **反射级组件探查** | `GetComponentInfo` 读取组件的字段/属性/方法及其当前值，`SetComponentProperty` 智能解析 Vector3/Color/Enum |
| 📦 **资产管理** | 批量读取、写入、创建、移动、删除 Project 资产 |
| 🔊 **控制台日志读取** | AI 可以直接读取 Unity Console 日志，辅助排查报错 |
| 🎯 **资源高亮定位** | 在 Project 面板中高亮选中指定文件或文件夹 |
| 📊 **Token 消费统计 + 上下文进度条** | 实时显示 token 用量、缓存命中率、上下文使用率，进度条随填充率变色 |
| 🌐 **网络搜索** | 可选集成 SearXNG 搜索引擎，AI 可联网获取实时信息 |
| 🔒 **安全保护** | 删除操作弹出确认弹窗；文件操作限定项目根目录内 |
| 🔌 **一键扩展工具** | 实现 `IToolProvider` 接口 + `TypeCache` 自动发现，零配置注册 |
| 💾 **配置持久化** | API URL/Key、模型名、面板状态、Token 统计通过 `EditorPrefs` 自动保存 |
| 🔄 **对话持久化** | 对话上下文自动保存到 `Library/LLM_Context.json`，重启 Unity 后仍在 |
| 🏗️ **MVP 架构** | Model-View-Presenter 分层，职责清晰，便于扩展和维护 |

---

## 📂 项目结构

```
Assets/Editor/
├── LLMEditorAssistant.cs              # 核心调度 / 消息管理 / 工具执行 / Token 统计
├── LLMEditorAssistantPresenter.cs      # MVP Presenter 层（桥接 Model 与 View）
├── LLMDataTypes.cs                     # 数据模型（LLMConfig / Message / Tool / Response 等）
├── LLMNetworkClient.cs                 # HTTP/SSE 网络层（复用 HttpClient 单例，60fps 定时刷新）
├── UnityEditorAIAssistantWindow.cs     # EditorWindow 窗口 UI（View 层）
├── MarkdownRenderer.cs                 # 富文本渲染器（代码块/表格/行内格式）
├── ToolsSettingsWindow.cs              # 独立工具设置面板（网络搜索开关 + URL）
│
└── Tool/
    ├── ToolRegister.cs                 # 工具注册中心（实例化，TypeCache 自动发现 IToolProvider）
    │
    ├── SystemTool/                     # 🌐 系统工具（3 工具）
    │   ├── SystemTool.cs               #   注册入口（IToolProvider）
    │   ├── WebSearch.cs                #   SearXNG 网页搜索
    │   ├── WebFetch.cs                 #   网页内容抓取
    │   └── GetLocalTime.cs             #   获取本地时间
    │
    ├── SceneTool/                      # 🎬 场景物体管理（9 工具）
    │   ├── SceneTool.cs                #   注册入口（IToolProvider）
    │   ├── GetAllGameObjectsInfo.cs    #   获取所有游戏对象信息
    │   ├── GetSelectedGameObjectsInfo.cs # 获取选中对象信息
    │   ├── GetGameObjectInfo.cs        #   按名称查询对象
    │   ├── CreateGameObject.cs         #   创建空白对象（仅Transform）
    │   ├── CreatePrimitive.cs          #   创建基础几何体
    │   ├── AlterGameObject.cs          #   修改对象属性
    │   ├── DeleteGameObjects.cs        #   批量删除对象
    │   ├── GetSceneViewVisibleGameObjects.cs # Scene视口可见对象
    │   └── GetGameViewVisibleGameObjects.cs  # Game视口可见对象
    │
    ├── ComponentTool/                  # 🧩 组件管理（5 工具）
    │   ├── ComponentTool.cs            #   注册入口（IToolProvider）
    │   ├── AddComponent.cs             #   添加组件
    │   ├── RemoveComponent.cs          #   删除组件
    │   ├── GetComponentInfo.cs         #   反射读取组件完整信息
    │   ├── SetComponentProperty.cs     #   智能修改组件属性
    │   └── SetComponentReference.cs    #   设置组件引用/关联资源
    │
    ├── EditorTool/                     # 🔧 编辑器实用工具（2 工具）
    │   ├── EditorTool.cs               #   注册入口（IToolProvider）
    │   ├── GetConsoleMessages.cs       #   读取控制台日志
    │   └── HighlightAsset.cs           #   高亮选中资源
    │
    └── AssetTool/                      # 📦 资产批量管理（8 工具）
        ├── AssetTool.cs                #   注册入口（IToolProvider）
        ├── GetSelectedAssetInfo.cs     #   获取选中资产信息
        ├── GetAllAssetsInDirectory.cs  #   列出目录下所有资产
        ├── ReadFiles.cs                #   批量读取多个文件（异步）
        ├── WriteFiles.cs               #   批量写入多个文件（异步）
        ├── CreateDirectories.cs        #   批量创建文件夹
        ├── MoveAssets.cs               #   批量移动资产
        ├── MoveDirectories.cs          #   批量移动文件夹
        └── DeleteAssets.cs             #   批量删除资产
```

> **依赖**：`com.unity.nuget.newtonsoft-json`（通过 Package Manager 安装）

---

## 🚀 快速开始

### 1️⃣ 安装依赖

通过 **Window → Package Manager** 安装 `Newtonsoft Json`：
- 包名：`com.unity.nuget.newtonsoft-json`
- 或搜索 "Newtonsoft" 后安装

### 2️⃣ 导入脚本

将仓库全部 `.cs` 文件放入 Unity 项目的 `Assets/Editor/` 目录，保持目录结构不变。

### 3️⃣ 打开窗口

Unity 顶部菜单栏 → **Tools** → **AI 游戏开发助手**（窗口标题：**AI 助手**）

### 4️⃣ 配置 API

| 配置项 | 说明 | 默认值 |
|--------|------|--------|
| **API URL** | LLM 接口地址（OpenAI 兼容格式） | `https://api.deepseek.com/v1/chat/completions` |
| **API Key** | 你的 API 密钥 | （留空） |
| **模型名称** | 使用的模型名 | `deepseek-v4-flash` |
| **上下文长度** | 模型最大上下文 token 数（用于进度条显示） | 128000 |
| **启用流式传输** | SSE 流式输出 | ✅ 开启 |
| **启用思考过程** | 是否显示推理过程（reasoning_content） | ✅ 开启 |
| **思考强度** | Low / Medium / High / XHigh | High |
| **最大工具调用次数** | 单轮中 AI 最多连续调用几次工具 | 10 |

> 💡 换模型只需改 `API URL` 和 `模型名称`：
> - **OpenAI**：`https://api.openai.com/v1/chat/completions` + `gpt-4o`
> - **通义千问**：`https://dashscope.aliyuncs.com/compatible-mode/v1/chat/completions` + `qwen-max`
> - **Claude（代理）**：对应代理地址 + 模型名

`API Key` 和配置跨会话持久化，关闭窗口不丢失。发送对话后 Token 统计和上下文进度条会自动更新。

### 5️⃣ 开始对话

在底部输入框输入需求 → 点击 **发送 (Send)**，AI 会思考并在需要时自动调用工具操作编辑器。请求中可随时点击 **停止 (Stop)** 中断。

> ⚠️ 所有 **删除** 操作（物体/组件/文件）都会弹出确认对话框，取消后 AI 会收到反馈并调整策略。
> 对话结束后自动保存上下文，重启 Unity 后可继续上次对话。

### 6️⃣ 清空与重来

点击 **清空对话** 按钮，对话历史、Token 统计全部重置。

### 7️⃣ （可选）配置网络搜索

菜单栏 **Tools → 工具设置** 打开设置面板，开启网络搜索并填写 SearXNG 实例 URL。

---

## 🛠️ 工具清单（27 个）

### 系统工具

| 工具名 | 类型 | 功能 | 关键参数 |
|--------|------|------|----------|
| `WebSearch` | 异步 | 通过 SearXNG 搜索引擎获取信息 | `query` **必填**；可选 `categories`/`language`/`pageno` |
| `WebFetch` | 异步 | 访问网页并获取内容（类似 curl） | `url` **必填**；可选 `timeout`/`max_length`/`user_agent` |
| `GetLocalTime` | 同步 | 获取计算机本地时间（日期、时间、星期） | 无参数 |

> 网络搜索需要在 **Tools → 工具设置** 中开启并配置 SearXNG 实例 URL。

### 场景查询

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetAllGameObjectsInfo` | 获取场景中**所有**游戏对象完整信息（Transform/组件/标签/层级/活跃/静态/父对象）。如非必要建议按名查询 | 无 |
| `GetSelectedGameObjectsInfo` | 获取当前 Hierarchy **选中**的游戏对象信息 | 无 |
| `GetGameObjectInfo` | 按名称查询指定游戏对象 | `name` |
| `GetSceneViewVisibleGameObjects` | Scene 窗口视锥体内可见 + Renderer 的对象（含到摄像机距离） | 无 |
| `GetGameViewVisibleGameObjects` | Game 窗口视锥体内可见 + Renderer 的对象（含到摄像机距离） | 无 |

> 全部返回 JSON：name / transform / position / rotation / scale / layer / tag / active / is_static / components / parent。视口工具额外含 renderer_type + distance_to_camera。

### 场景创建/修改

| 工具名 | 功能 | 关键参数 |
|--------|------|----------|
| `CreateGameObject` | 创建空白游戏对象（仅 Transform） | `name` **必填** + 可选 `local_position`/`local_rotation`/`local_scale`(Array) + `tag`/`layer`(int)/`parent` |
| `CreatePrimitive` | 创建基础几何体（MeshRenderer + Collider） | `name` + `type` **必填**；type: Cube/Sphere/Cylinder/Capsule/Plane/Quad |
| `AlterGameObject` | 修改对象（改名/移动/旋转/缩放/激活/标签/层级/父对象） | `name` **必填** + 可选参数全部可选；设根父对象传 `"null"` |
| `DeleteGameObjects` | **批量**删除游戏对象（确认弹窗 + Undo） | `names`（字符串数组）**必填** |

> 🔄 所有操作通过 `Undo.RegisterCreatedObjectUndo` / `Undo.RecordObject` / `Undo.DestroyObjectImmediate` 注册，Ctrl+Z 可一键还原。
> ⚠️ 仅 `DeleteGameObjects` 注册为工具（批量删除），单个删除请传 `["name"]`。

### 组件管理

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `AddComponent` | 为对象添加组件（自动搜索所有程序集） | `name` + `component` **必填** |
| `RemoveComponent` | 删除组件（弹窗确认 + Undo，Transform 不可删） | `name` + `component` **必填** |
| `GetComponentInfo` | 反射读取组件完整信息（字段/属性名+类型+当前值、方法签名） | `name` + `component` **必填** |
| `SetComponentProperty` | 智能修改组件属性值（自动解析类型，见下表） | `name` + `component` + `property` + `value` **必填** |
| `SetComponentReference` | 设置 public 或 [SerializeField] private 的引用，支持场景对象和 Project 资产 | 见下方参数表 |

**`SetComponentProperty` 值类型自动解析：**

| 值格式 | 解析目标 | 示例 |
|--------|----------|------|
| 纯数字文本 | int / float | `"1.5"` → float, `"42"` → int |
| `"true"` / `"false"` | bool | `"true"` |
| 枚举成员名 | Enum | `"Directional"` → LightType.Directional |
| `[x, y, z]` | Vector3 | `"[1.0, 2.0, 3.0]"` |
| `[x, y]` | Vector2 | `"[0.5, 1.0]"` |
| `#RRGGBB` / `#RRGGBBAA` | Color | `"#FF0000"` → 红色 |

> 💡 使用前建议先调 `GetComponentInfo` 确认准确的 property 变量名。

**`SetComponentReference` 参数：**

| 参数 | 类型 | 说明 |
|------|------|------|
| `target_name_or_path` | String | 目标对象的名称（场景）或相对路径（Project 资产） |
| `target_is_asset` | Boolean | 目标是否为 Project 资产 |
| `component` | String | 目标组件类型（如 PlayerController） |
| `property` | String | 要赋值的变量名 |
| `reference_name_or_path` | String | 引用：场景物体名或 Project 资产相对路径 |
| `reference_is_asset` | Boolean | 引用是否为 Project 资产 |
| `reference_type` | String | 引用具体类型（GameObject/Transform/Material/AudioClip 等） |

### 编辑器实用工具

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetConsoleMessages` | 读取 Unity 控制台日志（兼容 2022 / 6000+） | `limit`(int 可选，默认 20) + `errors_only`(bool 可选) |
| `HighlightAsset` | 在 Project 面板高亮并选中指定文件或文件夹 | `path` **必填** |

### 资产管理（批量操作）

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetSelectedAssetInfo` | 获取 Project 面板当前选中资产的信息 | 无 |
| `GetAllAssetsInDirectory` | 获取指定目录下所有资产 | `directory`（可选） |
| `ReadFiles` | 批量读取文件（异步，支持字符串路径数组或对象数组） | `files`（Array）**必填** |
| `WriteFiles` | 批量写入文本到多个文件（异步，完成后需要停止本轮对话让 Unity 刷新资产） | `files`（含 filePath + content）**必填** |
| `CreateDirectories` | 批量创建文件夹 | `paths`（Array）**必填** |
| `MoveAssets` | 批量移动资产 | `assetMoves`（含 origin_path + target_path）**必填** |
| `MoveDirectories` | 批量移动文件夹 | `folderMoves`（含 origin_path + target_path）**必填** |
| `DeleteAssets` | 批量删除资产 | `assetPaths`（Array）**必填** |

> 🔒 所有文件操作限定在 Unity 项目根目录内，越界访问返回安全错误。

---

## 🏗️ 架构设计

### MVP 三层架构

```
┌─────────────────────────────────────────────────────┐
│  View (UnityEditorAIAssistantWindow)                │
│    EditorWindow / OnGUI / EditorApplication.update   │
│    绘制设置面板 / 对话历史 / Token 进度条            │
│    每帧通过 OnEditorUpdate 驱动 Repaint              │
└──────────────┬──────────────────────────────────────┘
               │ 用户交互
               ▼
┌─────────────────────────────────────────────────────┐
│  Presenter (LLMEditorAssistantPresenter)            │
│    桥接 View ↔ Model，事件监听与数据转发             │
│    OnDataChanged → View.RefreshUI()                  │
│    OnErrorOccurred / OnResponseCompleted              │
└──────────────┬──────────────────────────────────────┘
               │ 业务调用
               ▼
┌─────────────────────────────────────────────────────┐
│  Model (LLMEditorAssistant)                         │
│    消息管理 / 工具注册 / 网络调度 / Token 统计      │
│    通过 LLMConfig 管理配置                          │
│    SSE 流响应 + StringBuilder 优化拼接               │
│    响应完成后自动 SaveSettings()                     │
└───────┬──────────────┬──────────────┬───────────────┘
        │              │              │
        ▼              ▼              ▼
   LLMNetworkClient  ToolRegister   EditorPrefs
   (HTTP/SSE网络层)  (IToolProvider  (配置/Token持久化)
                     自动发现)
```

### 执行流程

```
用户输入
  ↓
Presenter.SendUserMessage(text)
  ↓
Model.SendMessageToLLM("user", text)
  └─ MessageList 追加 → 异步调用
       ↓
LLMNetworkClient.SendChatRequestAsync() ──HTTP/SSE──→ LLM API
  ├─ 流式: SSE 逐行解析 → onStreamDelta → StringBuilder → OnDataChanged
  │       每 16ms（≈60fps）Task.Yield() 让 UI 线程刷新
  └─ 非流式: 一次性读取完整响应
       ↓
解析 response → tool_calls / reasoning_content / content
  ↓
┌─ tool_calls? ───→ ExecuteToolCallAsync() → await _toolFunctionMap[name]
│                       ↓
│                  结果作为 tool 角色消息加入对话
│                       ↓
│                  递归 GetLLMResponseAsync()（下一轮）
│                       ↓
└─ finish_reason=stop? → 解锁 UI + 统一 AssetDatabase.Refresh + SaveSettings()
     ↓
   其他 finish_reason → 报错提示
```

### 关键设计

| 机制 | 说明 |
|------|------|
| **MVP 分层** | Model 不感知 View，通过 Presenter 桥接，职责清晰 |
| **IToolProvider + TypeCache** | Unity 编译时缓存反射，自动发现所有工具实现，零配置注册 |
| **60fps 定时刷新** | SSE 流式解析中每 16ms yield 一次，兼顾 UI 流畅与处理吞吐 |
| **EditorApplication.update** | 流式刷新由 Editor 每帧驱动，替代在 SSE 循环内直接调用 Repaint |
| **StringBuilder 拼接** | 流式内容拼接改用 StringBuilder，减少 GC 分配 |
| **异步文件 I/O** | `File.ReadAllTextAsync` / `File.WriteAllTextAsync` 避免工具调用阻塞主线程 |
| **自动保存** | 对话完成后自动 `SaveSettings()`，防止异常退出丢失上下文 |
| **工具循环上限** | 超出 `maxToolCallTimes` 强制停止，防止无限递归 |
| **取消机制** | `CancellationTokenSource` + `httpResponse.Dispose()` 双重保障，中断无残留 |
| **Domain Reload 安全** | `OnEnable` 重置 `IsRequesting = false`，重新编译后 UI 不会锁死 |
| **Prefab Stage 兼容** | `FindGameObject` 同时支持普通场景和 Prefab 编辑模式 |

---

## 💡 使用示例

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
  → GetAllGameObjectsInfo → 筛选 Cube → 逐个 AlterGameObject

🎯 "生成一个移动脚本放在 Assets/Scripts/ 下"
  → WriteFiles(files=[{filePath: "Assets/Scripts/PlayerMovement.cs", content: "..."}])

🎯 "看看 Assets 目录下有什么文件"
  → GetAllAssetsInDirectory → 返回文件列表

🎯 "帮我把 Console 报错读出来分析一下"
  → GetConsoleMessages(limit=30, errors_only=true) → AI 分析并给出修复建议

🎯 "高亮选中 Assets/Prefabs/Player.prefab"
  → HighlightAsset(path="Assets/Prefabs/Player.prefab")

🎯 "现在几点？"
  → GetLocalTime → "当前本地时间: 2026-06-10 22:01:00"

🎯 "帮我搜一下 Unity 6 的新特性"
  → WebSearch(query="Unity 6 new features", language="zh-CN")
```

---

## 🔌 扩展自定义工具

从 2.0 开始，工具注册改用 `IToolProvider` 接口 + `TypeCache` 自动发现，不再需要 `[InitializeOnLoadMethod]`。

### 同步工具模板

```csharp
using UnityEditorAIAssistant.Tools;
using System.Collections.Generic;

public class MyCustomTool : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
        toolRegister.AddSyncTool(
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
                float scale = System.Convert.ToSingle(json["scale"]);
                UnityEngine.Time.timeScale = scale;
                return $"时间缩放已设置为: {scale}";
            }
        );
    }
}
```

> 💡 只需让类实现 `IToolProvider` 接口，放在 `Assets/Editor/` 下即可被自动发现。**不需要**任何 `[InitializeOnLoadMethod]` 或手动注册代码。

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

// 无参数工具：parameters 传 null
new ToolProperty(ToolType.Array, "目标列表",
    new ToolProperty(ToolType.String, "名称"))

// 简洁构造
new ToolProperty(ToolType.String, "渲染管线", enumValues: new[] { "Standard", "URP", "HDRP" })
```

### 异步工具

```csharp
public class NetworkTool : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
        toolRegister.AddAsyncTool(
            toolName: "DownloadAsset",
            description: "从 URL 下载资源到本地",
            parameters: new ToolArguments { /* ... */ },
            function: async (args) =>
            {
                using var client = new System.Net.Http.HttpClient();
                var data = await client.GetByteArrayAsync(url);
                return "下载完成";
            }
        );
    }
}
```

### 最佳实践

1. **描述要精确** — `description` 越清晰，AI 越不会误用
2. **用枚举约束选项** — 固定选项用 `enumValues` 限制
3. **返回有用信息** — 返回值作为 tool 消息发给 AI 辅助决策
4. **使用 Undo** — 修改场景的操作记得 `Undo.RecordObject`
5. **异常处理** — 捕获异常并返回友好信息，AI 可据此重试
6. **全异步化** — 涉及文件 I/O 或网络的操作优先用异步工具，避免阻塞主线程

---

## ⚙️ 配置参数

| 配置项 | 类型 | 默认值 | 存储 |
|--------|------|--------|------|
| API URL | string | `https://api.deepseek.com/v1/chat/completions` | EditorPrefs |
| API Key | string | — | EditorPrefs |
| 模型名称 | string | `deepseek-v4-flash` | EditorPrefs |
| 上下文长度 | int | 128000 | EditorPrefs |
| 启用流式传输 | bool | true | EditorPrefs |
| 启用思考过程 | bool | true | EditorPrefs |
| 思考强度 | enum | High | EditorPrefs |
| 最大工具调用次数 | int | 10 | EditorPrefs |
| 对话历史 | JSON file | — | `Library/LLM_Context.json` |

---

## 📋 系统 Prompt

```
你是 Unity 引擎的专业 AI 助手。你的核心任务是协助开发者操作编辑器。
只要用户的需求涉及到操控Unity引擎，你必须调用对应的工具(Tools)来完成，
绝对不要仅用文字描述步骤！

【格式严格要求】：由于编辑器UI渲染器的限制，绝对不要在 Markdown 表格（Table）
内部使用多行代码块（```）。如果需要展示代码，请务必将其单独放在表格外部展示。
Markdown最多只能使用到三级标题（###）。
当你写入文件后，需要停止对话让Unity编辑器刷新资产。
```

---

## 📄 许可证

MIT License

---

*Made with ❤️ by evilAI*
