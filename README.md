# UnityEditorAIAssistant 🧠🎮

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Language](https://img.shields.io/badge/Language-C%23-178600)
![Unity: 2020.3+](https://img.shields.io/badge/Unity-2020.3%2B-000000)

眨 Unity Editor 中集成 LLM 的智能对话插件。基于 Function Calling 机制，让 AI 直接操控编辑器——创建场景、修改组件、管理资产、搜索网络，一切通过自然语言完成。

**支持模型：** OpenAI API 兼容的任意 LLM（DeepSeek、GPT、Claude、Gemini 等）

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
| **深度思考** | 支持模型的 reasoning/thinking 能力（如 DeepSeek R1），可折叠查看 |
| **网络搜索** | 支持 SearXNG 和 Tavily 两种搜索引擎，让 AI 获取实时信息 |
| **工具扩展** | 基于 `IToolProvider` 接口 + `TypeCache` 自动发现，一行注册 |
| **对话持久化** | 自动保存会话历史到 `Library/LLM_Context.json`，重启不丢 |
| **Markdown 渲染** | 代码块可复制、表格美观展示、内联富文本高亮 |
| **Token 统计** | 实时显示 Prompt/Completion/Cache 用量 |
| **Undo 支持** | 关键操作（删除、修改属性等）支持 Unity Undo 撤销 |
| **资产自动刷新** | 写入文件后自动触发 AssetDatabase 刷新 |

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
| `GetGameObjectInfo` | 按名称查询游戏对象 |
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
| **API Key** | 你的 API 密钥（输入框为密码模式） |
| **模型名称** | 使用的模型名（如 `deepseek-v4-flash`） |
| **上下文长度** | 模型最大上下文长度（默认 128000） |

### 功能设置

| 字段 | 说明 |
|------|------|
| **流式传输** | 开启后实时显示 AI 回复，无需等待完整响应 |
| **深度思考** | 开启后模型会显示推理过程（reasoning_content） |
| *�思考强度** | Low / Medium / High / XHigh，控制推理深度 |
| **未大工具调用次数** | 限制反轭对话中 AI 尃工具的次数（默认 10） |

### 网络搜索设置

点击 **工具设置** 按鑮打开搜索配置窗口：

- **引擎选择：** SearXNG（自托管）或 Tavily（云服务）
- **SearXNG：*) 宀写騱部析级 URL（默袤 http://127.0.0.1:8080）
- **Tavily：** 墙写APIKey，扩展最大结果数和f搜索深度

---

## 💕 使用示例

```���� "帮我建一个场景：地面用 Plane，上面摆 3 个不同颜色的瀑体"
🎯 "给玩家添努 Rigidbody，质量设人 10"🎯 "生成一个移动脚本放在 Assets/Scripts/ 下"
🎯 "帮我把 Console 报错读出来分析一下"
🎯 "帮我搜一下 Unity 6 的新特怫"
```

---

## 🜗️ 项目流果

项目系统 **MVP（Model-View-Presenter）** 枝松：

```
┌────────────────────────────────────────┐
│  UnityEditorAIAssistantWindow (View)    │  ← 编辑器窗口，绘制 UI
├─────────────────────────────────────────┤
│  LLMEditorAssistantPresenter            │  ← 中间层，协调 View 和 Model
├─────────────────────────────────────────┤
│  LLMEditorAssistant (Model)             │  ← 核心逻辑
├─────────────────────────────────────────┤
│  LLMNetworkClient                       │  ← HTTP 当络宗户端
└─────────────────────────────────────────┘
```

### 核心文件一览

的文件而类的路径：

| 文件 | 类/职责 | 说明 |
|------|---------|------|
| `UnityEditorAIAssistantWindow.cs` | EditorWindow | 主窗口 UI，吪设置面板、聊天历史、输入区 |
| `LLMEditorAssistantPresenter.cs` | Presenter | View-Model 桥接层 |
| `LLMEditorAssistant.cs` | 核心模型 | 对话管理、工具注册、流式响应处理、上下文持久化 |
| `LLMNetworkClient.cs` | 网络客户端 | 封装 HTTP 请求，支持 SSE 流式解析 |
| `LLMDataTypes.cs` | 数据模型 | LLMConfig、Message、ToolProperty、ToolArguments 等 |
| `MarkdownRenderer.cs` | 渲染器 | Unity GUI Markdown 解析渲染（代码块/表格/内联样式） |
| `ToolsSettingsWindow.cs` | 设置窗口 | 网络搜索（SearXNG/Tavily）配置面板 |

### Tool 目录

编辑嚨目录：

| 文件/羮m��� | 说明 |
|-----------|------|
| `Tool/ToolRegister.cs` | 工具注册系统：`IToolProvider` 接口、`TypeCache` 自动发现 |
| `Tool/Utility.cs` | 通用工具函数 |
| `Tool/SystemTool/` | 系统工具（WebSearch、WebFetch、GetLocalTime） |
| `Tool/SceneTool/` | 场景工具（GameObject 增删改查、Primitive 创建） |
| `Tool/ComponentTool/` | 组件工具（组件增删、反射读写属性） |
| `Tool/EditorTool/` | 编辑器工具（控制台日志、资产高亮） |
| `Tool/AssetTool/` | 资产管理工具（文件/材质读写、资产树遍历） |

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

**`ToolProperty`** — 描述一个参数：

| 字段 | 类型 | 说明 |
|------|------|------|
| `type` | `ToolType` | 参数类型 |
| `description` | `string` | 【核心提示词】参数含义描述，LLM 完全依赖此字段理解用途 |
| `@enum` | `string[]` | （可选）限制 AI 只能从指定值中选择 |
| `items` | `ToolProperty` | （Array 必填）数组元素类型定义 |
| `properties` | `Dictionary<string, ToolProperty>` | （Object 必填）嵌套对象的子属性定义 |
| `required` | `string[]` | （仅 Object 有效）指定子属性中哪些是必填的 |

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

**架构级防呆校验（构造时触发）：**
- `Array` 类型未传 `items` → 抛出异常
- `Object` 类型未传 `properties` → 抛出异常
- 非 `Object` 类型传入 `required` → 抛出异常

**`ToolArguments`** — 描述工具有哪些参数：

| 字段 | 类型 | 说明 |
|------|------|------|
| `type` | `string` | 固定)�"object"` |
| `properties` | `Dictionary<string, ToolProperty>` | 参数名尋定义的映射 |
| `required` | `string[]` | 必填厂数名列表 |
*��毋ҳn�s�e�#,told format instructions for AI, remember not to use 142.02.04 142.02.04 142.02.04 142.02.04 142.02.04 142.02.04
