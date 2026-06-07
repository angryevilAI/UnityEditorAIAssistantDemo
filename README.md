# UnityEditorAIAssistant 🧠🎮

**Unity 编辑器 AI 助手** — 在 Unity Editor 中集成大语言模型（LLM）的智能对话插件，支持 **Function Calling（工具调用）**，让 AI 能直接操作编辑器。

[![Unity](https://img.shields.io/badge/Unity-2020.3+-000000?logo=unity)](https://unity.com)
[![C#](https://img.shields.io/badge/C%23-.NET%204.x-239120?logo=dotnet)](https://docs.unity3d.com/Manual/)
[![License](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](#-贡献指南)

---

## 📖 概述

厌倦了在 Unity 编辑器和浏览器之间反复切换？**UnityEditorAIAssistant** 将 LLM 直接嵌入 Unity Editor，通过 Function Calling 让 AI 不仅能聊天，还能**直接操作编辑器**——

- 🔨 创建/修改/删除场景物体
- 🧩 添加/移除/配置组件
- 📂 读写文件、管理项目资产
- 🔍 读取控制台日志并分析错误
- 🎯 高亮定位任意资源

只需在聊天窗口用自然语言描述需求，AI 会自动调用对应工具完成操作，所有修改均支持 **Ctrl+Z Undo**。

---

## ✨ 功能总览

| 特性 | 说明 |
|------|------|
| 🤖 **多模型接入** | 兼容任何 OpenAI 格式 API（DeepSeek、OpenAI、通义千问、Claude 等） |
| 🛠️ **Function Calling** | AI 通过工具调用直接操控 Unity 编辑器 |
| 💬 **聊天窗口** | 内置对话界面，用户/AI 消息分色显示，支持多轮上下文 |
| 🧠 **思考过程显示** | 支持显示模型的 reasoning/thinking 过程 |
| 🎨 **Markdown 渲染** | 代码块（带复制按钮 + 独立滚动）、表格、行内格式渲染 |
| ⚡ **工具链自动循环** | AI 可连续多次调用工具，执行完一系列操作后给出最终回复 |
| ↩️ **Undo 支持** | 默认注册 Undo，误操作一键 Ctrl+Z 撤销 |
| 🔍 **反射级组件探查** | `GetComponentInfo` 读取组件的字段/属性/方法及其当前值 |
| 📂 **文件系统操作** | 读写文件、创建/移动/删除目录，自动创建父目录 |
| 🔊 **控制台日志读取** | 直接读取 Unity Console 日志，辅助分析和排查报错 |
| 🎯 **资源高亮定位** | 在 Project 面板中高亮选中指定文件或文件夹 |
| 📊 **Token 消费统计** | 实时显示 token 用量、缓存命中率、总消耗 |
| 🔒 **安全保护** | 删除操作弹出确认弹窗；文件系统限定项目根目录内 |
| 🔌 **一键扩展工具** | `ToolRegister.AddSyncTool()` 一行注册自定义工具 |
| 💾 **配置持久化** | API URL/Key、模型名、面板状态通过 `EditorPrefs` 自动保存 |
| 🌊 **流式传输** | 支持 SSE 流式输出，实时显示 AI 思考与回复 |

---

## 🚀 快速开始

### 1️⃣ 安装依赖

通过 **Window → Package Manager** 安装 `Newtonsoft Json`：
- 包名：`com.unity.nuget.newtonsoft-json`
- 或搜索 "Newtonsoft" 后安装

### 2️⃣ 导入脚本

将仓库全部 `.cs` 文件放入 Unity 项目的 `Assets/Editor/` 目录，保持目录结构不变。

### 3️⃣ 打开窗口

Unity 顶部菜单栏 → **Tools** → **AI 游戏开发助手**

### 4️⃣ 配置 API

| 字段 | 说明 | 默认值 |
|------|------|--------|
| **API URL** | LLM 接口地址（OpenAI 兼容格式） | `https://api.deepseek.com/v1/chat/completions` |
| **API Key** | 你的 API 密钥 | — |
| **模型名称** | 使用的模型名 | `deepseek-v4-flash` |
| **启用思考过程** | 是否显示推理过程（`reasoning_content`） | ✅ 开启 |
| **思考强度** | Low / Medium / High / XHigh | High |
| **最大工具调用次数** | 单轮中 AI 最多连续调用几次工具 | 10 |
| **启用流式传输** | 是否启用 SSE 流式输出 | ✅ 开启 |

> 💡 **换模型指南：**
> - **OpenAI**：`https://api.openai.com/v1/chat/completions` + `gpt-4o`
> - **通义千问**：`https://dashscope.aliyuncs.com/compatible-mode/v1/chat/completions` + `qwen-max`
> - **Claude（代理）**：对应代理地址 + 模型名

### 5️⃣ 开始使用

在底部输入框输入需求 → 点击 **发送 (Send)**，AI 会思考并在需要时自动调用工具操作编辑器。

> ⚠️ 所有 **删除** 操作（物体/组件/文件）都会弹出确认对话框。

### 6️⃣ 清空与重来

点击 **清空对话** 按钮，对话历史、Token 统计全部重置。

---

## 📂 项目结构

```
Assets/Editor/
├── LLMEditorAssistant.cs              # 核心调度逻辑 + Token 统计
├── LLMDataTypes.cs                     # 数据模型（Message/Request/Response/Tool…）
├── LLMNetworkClient.cs                 # HTTP 网络层（复用 HttpClient 单例，支持流式）
├── LLMEditorAssistantWindow.cs         # 编辑器窗口 UI
├── MarkdownRenderer.cs                 # 富文本渲染器
│
├── Tool/
│   ├── ToolRegister.cs                 # 工具注册中心（AddSyncTool / AddAsyncTool）
│   │
│   ├── SceneTool/                      # 🎬 场景物体管理（10工具）
│   │   ├── SceneTool.cs                # 注册入口
│   │   ├── GetAllGameObjectsInfo.cs    # 获取所有游戏对象信息
│   │   ├── GetSelectedGameObjectsInfo.cs # 获取选中对象信息
│   │   ├── GetGameObjectInfo.cs        # 按名称查询对象
│   │   ├── CreateGameObject.cs         # 创建空白对象
│   │   ├── CreatePrimitive.cs          # 创建基础几何体
│   │   ├── AlterGameObject.cs          # 修改对象属性
│   │   ├── DeleteGameObject.cs         # 删除单个对象
│   │   ├── DeleteGameObjects.cs        # 批量删除对象
│   │   ├── GetSceneViewVisibleGameObjects.cs # Scene 视口可见对象
│   │   └── GetGameViewVisibleGameObjects.cs  # Game 视口可见对象
│   │
│   ├── ComponentTool/                  # 🧩 组件管理（6工具）
│   │   ├── ComponentTool.cs            # 注册入口
│   │   ├── AddComponent.cs             # 添加组件
│   │   ├── RemoveComponent.cs          # 删除组件
│   │   ├── GetComponentInfo.cs         # 反射读取组件完整信息
│   │   ├── SetComponentProperty.cs     # 智能修改组件属性
│   │   └── SetComponentReference.cs    # 设置组件引用/关联资源
│   │
│   ├── FileSystemTool/                 # 📁 文件系统（9工具）
│   │   ├── FileSystemTool.cs           # 注册入口
│   │   ├── GetAllFilesInDirectory.cs   # 列出目录下所有文件/文件夹
│   │   ├── ReadFile.cs                 # 读取文件
│   │   ├── WriteFile.cs                # 写入文件
│   │   ├── CreateDirectory.cs          # 创建文件夹
│   │   ├── MoveFile.cs                 # 移动/重命名文件
│   │   ├── MoveDirectory.cs            # 移动/重命名文件夹
│   │   ├── DeleteFile.cs               # 删除文件
│   │   └── RemoveDirectory.cs          # 删除文件夹
│   │
│   ├── EditorTool/                     # 🔧 编辑器实用工具（3工具）
│   │   ├── EditorTool.cs               # 注册入口
│   │   ├── GetConsoleMessages.cs       # 读取控制台日志
│   │   └── HighlightAsset.cs           # 高亮选中资源
│   │
│   └── AssetTool/                      # 📦 资产批量管理（8工具）
│       ├── AssetTool.cs                # 注册入口
│       ├── GetSelectedAssetInfo.cs     # 获取选中资产信息
│       ├── GetAllAssetsInDirectory.cs  # 列出目录下所有资产
│       ├── ReadFiles.cs                # 批量读取多个文件
│       ├── WriteFiles.cs               # 批量写入多个文件
│       ├── CreateDirectories.cs        # 批量创建文件夹
│       ├── MoveAssets.cs               # 批量移动资产
│       ├── MoveDirectories.cs          # 批量移动文件夹
│       └── DeleteAssets.cs             # 批量删除资产
```

---

## 🛠️ 工具清单（全）

### 🎬 场景查询

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetAllGameObjectsInfo` | 获取场景中**所有**游戏对象完整信息 | 无 |
| `GetSelectedGameObjectsInfo` | 获取 Hierarchy **选中**的游戏对象信息 | 无 |
| `GetGameObjectInfo` | 按名称查询指定游戏对象 | `name` |
| `GetSceneViewVisibleGameObjects` | Scene 窗口视锥体内可见 + Renderer 的对象 | 无 |
| `GetGameViewVisibleGameObjects` | Game 窗口视锥体内可见 + Renderer 的对象 | 无 |

> 返回 JSON：name / transform / position / rotation / scale / layer / tag / active / is_static / components / parent。视口工具额外含 renderer_type + distance_to_camera。

### ✏️ 场景创建/修改

| 工具名 | 功能 | 关键参数 |
|--------|------|----------|
| `CreateGameObject` | 创建空白游戏对象（仅 Transform） | `name`（必填）+ 可选 transform/tag/layer/parent |
| `CreatePrimitive` | 创建基础几何体（MeshRenderer + Collider） | `name` + `type`（必填）；type: Cube/Sphere/Cylinder/Capsule/Plane/Quad |
| `AlterGameObject` | 修改对象（改名/移动/旋转/缩放/标签/层级/父对象） | `name`（必填）；设父对象为场景根传 `"null"` |
| `DeleteGameObject` | 删除单个对象（确认弹窗 + Undo） | `name` |
| `DeleteGameObjects` | 批量删除对象（确认弹窗 + Undo） | `names`（字符串数组） |

> 🔄 所有操作通过 `Undo.RegisterCreatedObjectUndo` / `Undo.RecordObject` / `Undo.DestroyObjectImmediate` 注册。

### 🧩 组件管理

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `AddComponent` | 添加组件（自动搜索所有程序集） | `name` + `component`（如 Rigidbody、Light） |
| `RemoveComponent` | 删除组件（弹窗确认 + Undo，Transform 不可删） | `name` + `component` |
| `GetComponentInfo` | 反射读取组件完整信息（字段/属性名+类型+当前值、方法签名） | `name` + `component` |
| `SetComponentProperty` | 智能修改组件属性值（自动解析类型） | `name` + `component` + `property` + `value` |
| `SetComponentReference` | 设置组件引用/关联资源（场景对象或 asset） | `target_name_or_path` + `component` + `property` + `reference_name_or_path` + `reference_type` + 类型标志 |

**`SetComponentProperty` 值类型自动解析：**

| 值格式 | 解析目标 | 示例 |
|--------|----------|------|
| 纯数字 | `int` / `float` | `"1.5"` → float, `"42"` → int |
| `"true"` / `"false"` | `bool` | `"true"` |
| 枚举成员名 | `Enum` | `"Directional"` → LightType.Directional |
| `[x, y, z]` | `Vector3` | `"[1.0, 2.0, 3.0]"` |
| `[x, y]` | `Vector2` | `"[0.5, 1.0]"` |
| `#RRGGBB` / `#RRGGBBAA` | `Color` | `"#FF0000"` → 红色 |

💡 修改前建议先调 `GetComponentInfo` 确认准确的属性名。

### 📂 文件系统

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetAllFilesInDirectory` | 列出目录下所有文件/文件夹 | `directory`（可选，默认 Assets） |
| `ReadFile` | 读取文件内容（支持 text/line/byte + 编码选择） | `filePath` + `readType`（必填）；`encoding`（可选：utf-8/gbk/utf-16le/utf-16be） |
| `WriteFile` | 写入文件（自动创建父目录） | `filePath` + `content`（必填） |
| `CreateDirectory` | 创建文件夹（支持嵌套路径） | `path`（必填） |
| `MoveFile` | 移动/重命名文件（AssetDatabase，自动处理 .meta） | `origin_path` + `target_path` |
| `MoveDirectory` | 移动/重命名文件夹（自动创建父目录） | `origin_path` + `target_path` |
| `DeleteFile` | 删除文件（确认弹窗） | `filePath` |
| `RemoveDirectory` | 删除文件夹及全部内容（确认弹窗 + 自动清理 .meta） | `path` |

> 🔒 所有文件操作限定在项目根目录内，越界访问返回安全错误。

### 📦 资产管理（批量操作）

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetSelectedAssetInfo` | 获取 Project 面板当前选中资产信息 | 无 |
| `GetAllAssetsInDirectory` | 获取指定目录下所有资产 | `directory`（可选） |
| `ReadFiles` | 批量读取多个文件 | `files`（路径数组或对象数组） |
| `WriteFiles` | 批量写入多个文件（统一刷新） | `files`（对象数组，含 filePath + content） |
| `CreateDirectories` | 批量创建文件夹 | `paths`（路径数组） |
| `MoveAssets` | 批量移动资产 | `assetMoves`（含 origin_path + target_path） |
| `MoveDirectories` | 批量移动文件夹 | `folderMoves`（含 origin_path + target_path） |
| `DeleteAssets` | 批量删除资产 | `assetPaths`（路径数组） |

### 🔧 编辑器实用工具

| 工具名 | 功能 | 参数 |
|--------|------|------|
| `GetConsoleMessages` | 读取控制台日志（支持过滤错误 + 限制条数） | `limit`（默认20）+ `errors_only`（布尔） |
| `HighlightAsset` | 在 Project 面板高亮选中文件或文件夹 | `path` |

> `GetConsoleMessages` 兼容 Unity 2022 和 Unity 6000+ 的 Console API 差异。

---

## 🧩 架构设计

```
用户输入
  ↓
LLMEditorAssistantWindow (EditorWindow)
  ↓ 调用核心
LLMEditorAssistant.SendMessageToLLM()
  ↓
LLMNetworkClient.SendChatRequestAsync()  ──HTTP/SSE──→ LLM API
  ↓
API 返回 → 解析 JSON → 提取 tool_calls / reasoning / content
  ↓
┌─ tool_calls? ───→ ExecuteToolCallAsync()
│                       ↓
│                  _toolFunctionMap → 执行 C# 函数
│                       ↓
│                  结果作为 tool 角色消息加入对话
│                       ↓
│                  递归 GetLLMResponseAsync()（下一轮）
│                       ↓
└─ finish_reason=stop? → 显示 AI 回复 + 解锁 UI + 统一刷新
```

### 关键设计

- **工具循环保护**：超出 `maxToolCallTimes` → 强制停止，防止无限循环
- **延迟刷新**：`pendingAssetRefresh` 标记工具链全部结束后统一 `AssetDatabase.Refresh`
- **配置持久化**：通过 `EditorPrefs` 跨会话保存 API 配置、面板折叠状态、Token 统计
- **HttpClient 单例**：复用 `static HttpClient`，避免 TCP 端口耗尽
- **Domain Reload 安全**：`OnEnable` 重置 `isRequesting = false`，防止重新编译后 UI 锁死
- **流式传输**：SSE 流式解析，实时显示 AI 生成内容
- **取消机制**：`CancellationTokenSource` 支持中断进行中的请求

---

## 🔌 扩展自定义工具

工具系统极简：新建 C# 文件 + 一行注册。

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
| `String` | 文本 | 可选 `enumValues` 限制 AI 选项 |
| `Number` | 浮点数 | — |
| `Integer` | 整数 | — |
| `Boolean` | 布尔值 | — |
| `Array` | 数组 | **必须传 `items`** |
| `Object` | 嵌套对象 | **必须传 `properties`** |

```csharp
// 枚举限制
new ToolProperty(ToolType.String, "渲染管线", new[] { "Standard", "URP", "HDRP" })

// 数组参数
new ToolProperty(ToolType.Array, "目标列表", new ToolProperty(ToolType.String, "对象名"))

// 嵌套对象
new ToolProperty(ToolType.Object, "颜色", null, null, new Dictionary<string, ToolProperty>
{
    { "r", new ToolProperty(ToolType.Number, "红 0-1") },
    { "g", new ToolProperty(ToolType.Number, "绿 0-1") },
    { "b", new ToolProperty(ToolType.Number, "蓝 0-1") },
})
```

### 异步工具

```csharp
ToolRegister.AddAsyncTool(
    toolName: "DownloadAsset",
    description: "从 URL 下载资源",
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

1. **描述精准** — `description` 越清晰，AI 越不会误用
2. **用枚举约束** — 固定选项用 `enumValues` 限制
3. **返回有用信息** — 返回值作为 tool 消息发给 AI 辅助决策
4. **使用 Undo** — 修改场景的操作调用 `Undo.RecordObject`
5. **异常处理** — 捕获异常返回友好信息，AI 可据此重试
6. **命名空间** — 使用 `UnityEditorAIAssistant.Tools`
7. **`pendingAssetRefresh`** — 创建/修改文件的工具设此标记

---

## 💡 使用场景示例

```
🎯 "帮我建一个场景：地面用 Plane，上面摆 3 个不同颜色的球体排成一行"
  → CreatePrimitive(Plane) → CreatePrimitive(Sphere)×3 → AddComponent(Light)→SetComponentProperty(color)

🎯 "给玩家角色添加 Rigidbody 和 BoxCollider，调整质量设为 10"
  → GetGameObjectInfo → AddComponent(Rigidbody) → AddComponent(BoxCollider) → SetComponentProperty(mass=10)

🎯 "把场景里所有 Cube 的缩放改为 (2, 1, 1)"
  → GetAllGameObjectsInfo → 筛选 Cube → 逐个 AlterGameObject

🎯 "帮我生成一个移动脚本放在 Assets/Scripts/ 下"
  → WriteFile(filePath="Assets/Scripts/PlayerMovement.cs", content="...")

🎯 "看看 Assets 目录下有什么文件"
  → GetAllFilesInDirectory → 返回完整文件列表

🎯 "这个 Light 的强度调到 2.0，颜色改成暖黄色"
  → GetComponentInfo → SetComponentProperty(intensity="2.0") → SetComponentProperty(color="#FFD700")

🎯 "帮我把 Console 报错读出来分析一下"
  → GetConsoleMessages(limit=30, errors_only=true) → AI 分析并给出修复建议

🎯 "把 Assets/Shaders/ 改名为 Assets/Shaders_Old/"
  → MoveDirectory(origin_path="Assets/Shaders", target_path="Assets/Shaders_Old")

🎯 "高亮选中 Assets/Prefabs/Player.prefab"
  → HighlightAsset(path="Assets/Prefabs/Player.prefab")

🎯 "批量生成 3 个 UI 脚本放在 Assets/Scripts/UI/ 下"
  → WriteFiles(files=[...]) → 一次写入多个文件，完成后统一刷新
```

---

## ⚙️ 配置参数

| 参数 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `API URL` | string | `https://api.deepseek.com/v1/chat/completions` | LLM 接口地址 |
| `API Key` | string | — | 认证密钥 |
| `Model` | string | `deepseek-v4-flash` | 模型名称 |
| `Enable Thinking` | bool | `true` | 显示推理过程 |
| `Reasoning Effort` | enum | `High` | Low / Medium / High / XHigh |
| `Enable Stream` | bool | `true` | SSE 流式输出 |
| `Max Tool Calls` | int | `10` | 单轮最大工具调用次数 |
| `Stop Sequences` | string[] | `[]` | 停止序列 |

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

将 `Assets/Editor/` 目录复制到你的 Unity 项目即可。

### 贡献指南

1. Fork 本仓库
2. 创建特性分支：`git checkout -b feat/amazing-feature`
3. 提交更改：`git commit -m 'feat: 添加某个功能'`
4. 推送分支：`git push origin feat/amazing-feature`
5. 提交 Pull Request

---

## 📜 系统 Prompt

```text
你是 Unity 引擎的专业 AI 助手。你的核心任务是协助开发者操作编辑器。
只要用户的需求涉及到操控Unity引擎，你必须调用对应的工具(Tools)来完成，
绝对不要仅用文字描述步骤！
```

这确保了 AI **知行合一**，不会停留在"建议怎么做"的阶段。

---

## 📋 路线图

- [x] ~~LLM 多模型接入（OpenAI 格式兼容）~~
- [x] ~~Function Calling 工具调用框架~~
- [x] ~~场景物体 CRUD 工具集~~
- [x] ~~组件反射管理工具集~~
- [x] ~~文件系统操作工具集~~
- [x] ~~编辑器实用工具（日志读取 + 资源高亮）~~
- [x] ~~资产批量管理工具集~~
- [x] ~~流式输出支持~~
- [x] ~~自定义工具注册机制（同步/异步）~~
- [ ] 自定义 Prompt 模板/预设角色
- [ ] 多模态输入（截图分析场景）
- [ ] CI 集成：Editor 命令行模式
- [ ] 脚本生成与代码补全增强
- [ ] 场景性能分析与优化建议

---

## 🐛 问题反馈

遇到问题？[提交 Issue](https://github.com/evilai/UnityEditorAIAssistant/issues/new)，附上：

- Unity 版本 & 操作系统
- API 模型与配置
- 复现步骤 & 错误日志
- 相关截图

---

## 📄 许可证

本项目基于 MIT License 开源。详见 [LICENSE](LICENSE)。

---

<p align="center">
  Made with ❤️ by evilAI — 把 AI 嵌进 Unity，让编辑器听懂人话。
</p>
