# UnityEditorAIAssistant 🧠🎮

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Language](https://img.shields.io/badge/Language-C%23-178600)
![Unity: 2020.3+](https://img.shields.io/badge/Unity-2020.3%2B-000000)

在 Unity Editor 中集成 LLM 的智能对话插件。基于 Function Calling 机制，让 AI 直接操控编辑器——创建场景、修改组件、管理资产、编辑动画控制器、控制光照烘焙……一切通过自然语言完成。

**支持模型：** 所有 OpenAI API 兼容的模型（DeepSeek、OpenAI、通义千问、Claude 等）

---

## 🚀 快速开始

1. **安装依赖** — Package Manager 安装 `com.unity.nuget.newtonsoft-json`
2. **导入脚本** — 全部 `.cs` 放入 `Assets/Editor/`，保持目录结构
3. **打开窗口** — 菜单 **Tools → AI 游戏开发助手**
4. **配置 API** — 填写 API URL / Key / 模型名
5. **开始对话** — 输入需求，点击发送

> 切换模型只需修改 API URL 和模型名。
> 默认 API 指向 DeepSeek：`https://api.deepseek.com/v1/chat/completions`

---

## ✨ 核心特性

| 特性 | 说明 |
|------|------|
| **Function Calling** | 60 个内置工具，覆盖场景/组件/资产/动画/灯光/编辑器全方位操作 |
| **流式传输** | SSE 逐 token 实时显示 AI 回复和思考过程 |
| **深度思考** | 支持模型的 reasoning/thinking 能力，可折叠显示 |
| **网络搜索** | 支持 SearXNG 和 Tavily 两种搜索引擎，让 AI 获取实时信息 |
| **工具扩展** | `[InitializeOnLoadMethod]` + `AddSyncTool`，一行注册，无需手动配置 |
| **对话持久化** | 自动保存会话历史到 `Library/LLM_Context.json`，重启不丢 |
| **Markdown 渲染** | 代码块可复制、表格展示、内联富文本、标题着色高亮 |
| **Token 统计** | 实时显示 Prompt/Completion/Cache 用量及上下文进度条 |
| **Undo 支持** | 关键操作（删除、修改属性等）支持 Unity Undo 撤销 |
| **资产自动刷新** | 工具链全部执行完毕后统一 AssetDatabase.Refresh()，避免频繁卡顿 |
| **本地化** | 内置中文简体、美式英文，UI 自动适配 |
| **取消机制** | 随时点击 Stop 中断进行中的请求，CancellationToken 安全退出 |
| **加载程序集锁** | 请求期间 `EditorApplication.LockReloadAssemblies`，防止编译抖动中断对话 |

---

## 🧩 项目文件结构

```
Assets/Editor/
├── UnityEditorAIAssistantWindow.cs      # 主窗口 UI（EditorWindow）
├── LLMEditorAssistantPresenter.cs       # Presenter 层（View-Model 桥接）
├── LLMEditorAssistant.cs                # 核心调度逻辑 + 工具注册 + Token 统计
├── LLMNetworkClient.cs                  # HTTP/SSE 网络层（复用 HttpClient）
├── LLMDataTypes.cs                      # 数据模型（Message/LLMRequest/LLMResponse/Tool等）
├── MarkdownRenderer.cs                  # Markdown 富文本渲染器
├── ToolsSettingsWindow.cs               # 工具设置窗口（搜索引擎配置）
└── Tool/
    ├── ToolRegister.cs                  # 注册中心 + IToolProvider 接口 + TypeCache 自动发现
    ├── Utility.cs                       # 通用工具（确认对话框 + JSON 序列化 + 类型查找）
    ├── SystemTool/                      # 系统工具
    ├── SceneTool/                       # 场景工具
    ├── ComponentTool/                   # 组件工具
    ├── EditorTool/                      # 编辑器工具
    │   ├── AnimationTool/               # 动画控制器工具（20 个）
    │   └── LightingTool/                # 光照工具（6 个）
    └── AssetTool/                       # 资产管理工具
        ├── MaterialTool/                # 材质工具（3 个）
        └── PrefabTool/                  # 预制体工具（1 个）
```

---

## 🛠️ 工具清单（60 个）

### 系统工具（3 个）

| 工具名 | 功能 |
|--------|------|
| `WebSearch` | 通过 SearXNG / Tavily 搜索引擎获取实时信息 |
| `WebFetch` | 访问网页并获取内容（类似 curl） |
| `GetLocalTime` | 获取计算机本地时间（日期、时间、星期等） |

### 场景工具（10 个）

| 工具名 | 功能 |
|--------|------|
| `GetAllGameObjectsInfo` | 获取场景中所有游戏对象信息（name, transform, layer, tag, active, is_static, components, parent） |
| `GetSelectedGameObjectsInfo` | 获取选中的游戏对象信息 |
| `GetGameObjectDetailInfo` | 按名称获取指定游戏对象的详细信息 |
| `GetIdsByName` | 通过名称获取游戏对象的 ID（支持重名，返回多个 ID） |
| `GetSceneViewVisibleGameObjects` | 获取 Scene 视口视野内可见的含渲染器的游戏对象 |
| `GetGameViewVisibleGameObjects` | 获取 Game 视口视野内可见的含渲染器的游戏对象 |
| `CreateGameObject` | 创建空白游戏对象（仅 Transform 组件） |
| `CreatePrimitive` | 创建基础几何体（Cube/Sphere/Cylinder/Capsule/Plane/Quad） |
| `AlterGameObject` | 修改对象属性（位置/旋转/缩放/父级/激活/标签/层级） |
| `DeleteGameObjects` | 批量删除（确认弹窗 + Undo 支持） |

### 组件工具（5 个）

| 工具名 | 功能 |
|--------|------|
| `AddComponent` | 添加组件（自动搜索所有程序集） |
| `RemoveComponent` | 删除组件（弹窗确认 + Undo） |
| `GetComponentInfo` | 反射读取组件完整字段/属性/方法签名及当前值 |
| `SetComponentProperty` | 智能修改组件属性（自动解析 int/float/bool/Enum/Vector/Color） |
| `SetComponentReference` | 设置组件引用（场景对象或 Project 资产） |

### 编辑器工具（8 个）

| 工具名 | 功能 |
|--------|------|
| `GetConsoleMessages` | 读取编辑器控制台日志（支持筛选 error） |
| `HighlightAsset` | 在 Project 面板高亮并选中指定文件或文件夹 |
| `OpenScene` | 打开一个现有的游戏场景 |

### 🎬 动画控制器工具（19 个）

| 工具名 | 功能 |
|--------|------|
| `CreateAnimatorController` | 创建 Animator Controller 文件 |
| `GetAnimatorControllerInfo` | 获取层/参数/状态/过渡完整数据 |
| `AddAnimatorLayer` | 添加动画层 |
| `SetAnimatorLayerProperties` | 修改图层属性（weight/blending/avatar mask/IK Pass 等） |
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
| `DeleteAnimatorTransition` | 删除过渡（normal/anyState/entry） |
| `SetAnimatorTransitionProperties` | 修改过渡属性（exit time/duration/conditions） |
| `AnimatorParameter` | 参数管理（add/remove/set，支持 Float/Int/Bool/Trigger） |
| `CreateBlendTree` | 创建 Blend Tree（1D/SimpleDirectional2D/Freeform2D） |
| `SetBlendTreeProperties` | 修改已有 Blend Tree 的属性/子动画 |

### ☀️ 光照工具（6 个）

| 工具名 | 功能 |
|--------|------|
| `GetLightingStatus` | 获取光照烘焙状态（是否正在烘焙、进度等） |
| `BakeLighting` | 开始异步烘焙场景光照 |
| `CancelLightingBake` | 取消正在进行的烘焙 |
| `ClearLightingData` | 清除当前场景的所有光照贴图数据 |
| `OpenLightingWindow` | 打开 Lighting 窗口 |
| `SetLightingSetting` | 修改光照设置（分辨率/图集大小/采样数/烘焙器/弹射次数等） |

### 📦 资产管理工具（14 个）

| 工具名 | 功能 |
|--------|------|
| `GetSelectedAssetInfo` | 获取选中资产的信息 |
| `GetAllAssetsInDirectory` | 递归列出目录下所有资产 |
| `SearchAssetsByName` | 按名称搜索资产 |
| `RenameAsset` | 重命名资产文件 |
| `ReadFiles` | 异步批量读取文件 |
| `WriteFiles` | 异步批量写入文件（刷新 AssetDatabase） |
| `CreateDirectories` | 批量创建文件夹 |
| `MoveAssets` | 批量移动资产 |
| `MoveDirectories` | 批量移动文件夹 |
| `DeleteAssets` | 批量删除资产 |
| `CreateMaterial` | 创建材质 |
| `AlterMaterial` | 修改材质（颜色、纹理、shader 属性等） |
| `GetMaterialInfo` | 获取材质的完整信息 |
| `CreatePrefabs` | 创建预制体 |

---

## ⚙️ 配置说明

### API 设置

在窗口的 **API 设置** 折叠面板中配置：

| 字段 | 说明 |
|------|------|
| **API URL** | LLM API 端点（默认 DeepSeek） |
| **API Key** | 你的 API 密钥（密码输入框） |
| **模型名称** | 使用的模型名（如 `deepseek-v4-flash`） |
| **上下文长度** | 模型最大上下文长度（默认 128000） |

### 功能设置

| 字段 | 说明 |
|------|------|
| **流式传输** | 开启后 SSE 实时显示 AI 回复，无需等待完整响应 |
| **深度思考** | 开启后模型会显示 reasoning_content |
| **思考强度** | Low / Medium / High / XHigh |
| **最大工具调用次数** | 限制单轮对话中 AI 调工具的次数（默认 10） |
| **语言切换** | 内置 zh-CN / en-US，下拉即时切换 |

### 网络搜索设置

点击 **工具设置** 按钮打开搜索配置窗口：

- **引擎选择：** SearXNG（自托管）或 Tavily（云服务）
- **SearXNG：** 填写自建实例 URL（默认 `http://127.0.0.1:8080`）
- **Tavily：** 填写 API Key，配置最大结果数（1-10）和搜索深度（basic/advanced）

---

## 💡 使用示例

```
🎯 "帮我建一个场景：地面用 Plane，上面摆 3 个不同颜色的球体"
🎯 "给玩家添加 Rigidbody，质量设为 10"
🎯 "生成一个移动脚本放在 Assets/Scripts/ 下"
🎯 "帮我把 Console 报错读出来分析一下"
🎯 "帮我搜一下 Unity 6 的新特性"
🎯 "创建一个 Blend Tree，用速度控制 Idle->Walk->Run 的混合"
🎯 "烘焙场景光照"
```

---

## 🔧 架构设计

```
用户输入
  ↓
UnityEditorAIAssistantWindow (EditorWindow / View)
  └─ OnGUI()
       ↓
LLMEditorAssistantPresenter (Presenter)
  └─ SendMessageToLLM()
       ↓
LLMEditorAssistant (Model / 核心调度)
  ├─ MessageList 追加用户消息
  └─ GetLLMResponseAsync()
       ↓
LLMNetworkClient.SendChatRequestAsync()  ──HTTP/SSE──→ LLM API
  ├─ 流式: SSE 逐行 → onStreamDelta → 实时更新 UI
  └─ 非流式: 一次性读取完整响应
       ↓
↓ 解析 response → 提取 tool_calls / reasoning / content
├─ tool_calls? → ExecuteToolCallAsync()
│                   ↓
│              _toolFunctionMap[name] → 执行工具函数
│                   ↓
│              工具结果 → 追加为 tool 角色消息
│                   ↓
│              递归下一轮 GetLLMResponseAsync()（直到 finish_reason=stop）
│
└─ finish_reason=stop? → 解锁 UI + AssetDatabase.Refresh()
```

### 关键设计要点

- **MVP 架构**：View（Window）↔ Presenter ↔ Model 清晰分层
- **TypeCache 自动发现**：Unity 编译时缓存反射，启动自动注册所有 `IToolProvider`
- **工具链自动循环**：支持 AI 连续调用多个工具，全部执行完毕后再给出最终回复
- **统一刷新策略**：`pendingAssetRefresh` 标记 → 工具链结束后 `AssetDatabase.Refresh()`
- **Domain Reload 安全**：`OnEnable` 重置 `IsRequesting = false`
- **取消令牌**：`CancellationTokenSource` 安全中断，不残留在途请求
- **安全防护**：文件操作限定项目根目录内；删除操作弹窗确认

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
| `required` | `string[]` | 必填参数名列表（可选） |

**`ToolProperty`** — 描述一个参数：

| 字段 | 类型 | 说明 |
|------|------|------|
| `type` | `string` | 参数类型（string/number/integer/boolean/array/object） |
| `description` | `string` | 【核心提示词】参数含义描述，LLM 完全依赖此字段理解用途 |
| `enum` | `string[]` | （可选）限制 AI 只能从指定值中选择 |
| `items` | `ToolProperty` | （Array 必填）数组元素类型定义 |
| `properties` | `Dictionary<string, ToolProperty>` | （Object 必填）嵌套对象的子属性定义 |
| `required` | `string[]` | （仅 Object 有效）指定子属性中哪些是必填的 |

**构造函数重载：**

```csharp
// 基础类型（string, number, boolean 等）
new ToolProperty(ToolType.String, "文件名")

// 带枚举限制
new ToolProperty(ToolType.String, "渲染管线", new[] { "Standard", "URP", "HDRP" })

// 数组类型 — 必须传 items
new ToolProperty(ToolType.Array, "名称列表",
    items: new ToolProperty(ToolType.String, "名称"))

// 嵌套对象类型 — 必须传 properties
new ToolProperty(ToolType.Object, "颜色", null, null,
    properties: new Dictionary<string, ToolProperty>
    {
        { "r", new ToolProperty(ToolType.Number, "红 0-1") },
        { "g", new ToolProperty(ToolType.Number, "绿 0-1") },
        { "b", new ToolProperty(ToolType.Number, "蓝 0-1") },
    },
    required: new[] { "r", "g", "b" })
```

### 最佳实践

1. **同步工具不要做网络请求** — 阻塞主线程会导致 Unity Editor 卡住
2. **异步工具的任务** — 网络和文件 I/O 必须用 `AddAsyncTool`
3. **修改资源要标记刷新** — 文件写入后调用 `AssetTool.AssetModificationTracker.MarkAssetModified()`
4. **`description` 决定 AI 会不会用它** — 写清楚什么场景调用、参数含义
5. **返回值会被 LLM 消费** — 返回有用信息让 AI 做后续决策，失败返回原因而不是抛出异常
6. **`required` 遗漏导致 AI 不传参** — 必填参数必须加 `required`，否则 AI 可能选择性忽略

---

## 📋 系统 Prompt

```
你是 Unity 引擎的专业 AI 助手。你的核心任务是协助开发者操作编辑器。
只要用户的需求涉及到操控Unity引擎，你必须调用对应的工具(Tools)来完成，
绝对不要仅用文字描述步骤！
```

---

## 📄 许可证

MIT License

---

*Made with ❤️ by evilAI · MIT License*
