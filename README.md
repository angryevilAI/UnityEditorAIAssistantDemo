# UnityEditorAIAssistant

在 Unity 编辑器中集成大语言模型（LLM），通过 Function Calling 让 AI 直接操作编辑器。

菜单：**Tools → AI 游戏开发助手** | 窗口标题：**AI 助手**

---

## 功能

- **多模型兼容** — 接入任何 OpenAI 格式的 API（DeepSeek / OpenAI / 通义千问 / Claude 等），只需修改 URL 和模型名
- **Function Calling** — AI 通过工具调用直接操控 Unity 编辑器：创建/修改/删除物体、管理组件、读写文件、高亮资源
- **流式输出（SSE）** — 逐 token 实时显示 AI 回复与思考过程，带闪烁光标动画
- **Markdown 渲染** — 代码块（复制按钮 + 独立滚动）、表格、行内 `code`、加粗/斜体/标题
- **工具链自动循环** — AI 可连续调用多个工具（上限可配），全部执行完再给出最终回复
- **Undo 支持** — 场景操作注册 Undo，Ctrl+Z 一键撤销
- **反射级组件探查** — 读取组件字段/属性/方法的名称与当前值；智能解析 Vector3/Color/Enum
- **批量资产管理** — 在 Project 面板中批量读写、创建、移动、删除资产
- **控制台日志读取** — AI 可直接读取 Unity Console 日志并协助分析
- **资源高亮定位** — 在 Project 面板中 Ping 并选中指定文件或文件夹
- **Token 统计** — 实时显示输出/输入/缓存命中/总计用量与缓存命中率
- **配置持久化** — API URL/Key、模型名、面板状态等通过 EditorPrefs 保存
- **对话持久化** — 自动保存到 `Library/LLM_Context.json`，重启 Unity 后恢复
- **安全保护** — 删除操作弹出确认弹窗；文件操作限定项目根目录内

---

## 快速开始

### 1. 安装依赖

通过 **Window → Package Manager** 安装 `com.unity.nuget.newtonsoft-json`（搜索 "Newtonsoft"）。

### 2. 导入脚本

将仓库全部 `.cs` 文件放入 `Assets/Editor/` 目录，保持目录结构。

### 3. 打开窗口

菜单栏 **Tools → AI 游戏开发助手**。

### 4. 配置 API

在窗口折叠面板中设置：

- **API URL** — LLM 接口地址，默认 `https://api.deepseek.com/v1/chat/completions`
- **API Key** — 认证密钥
- **模型名称** — 默认 `deepseek-v4-flash`
- **启用流式传输** — 默认开启
- **启用思考过程** — 默认开启
- **思考强度** — Low / Medium / High / XHigh
- **最大工具调用次数** — 默认 10

### 5. 开始使用

输入需求 → 发送 (Send)，AI 自动调用工具。请求中可随时停止 (Stop)。删除操作会弹出确认框。

---

## 项目结构

```
Assets/Editor/
├── LLMEditorAssistant.cs              # 核心调度 + 工具注册 + Token 统计
├── LLMDataTypes.cs                     # 数据模型（Message/Request/Response/Tool）
├── LLMNetworkClient.cs                 # HTTP/SSE 网络层
├── UnityEditorAIAssistantWindow.cs     # EditorWindow 窗口 UI
├── MarkdownRenderer.cs                 # Markdown 富文本渲染
│
└── Tool/
    ├── ToolRegister.cs                 # 工具注册中心
    │
    ├── SceneTool/                      # 场景物体管理（9 工具）
    │   ├── SceneTool.cs                #   AutoRegister
    │   ├── GetAllGameObjectsInfo.cs
    │   ├── GetSelectedGameObjectsInfo.cs
    │   ├── GetGameObjectInfo.cs
    │   ├── CreateGameObject.cs
    │   ├── CreatePrimitive.cs
    │   ├── AlterGameObject.cs
    │   ├── DeleteGameObjects.cs
    │   ├── GetSceneViewVisibleGameObjects.cs
    │   └── GetGameViewVisibleGameObjects.cs
    │
    ├── ComponentTool/                  # 组件管理（5 工具）
    │   ├── ComponentTool.cs            #   AutoRegister
    │   ├── AddComponent.cs
    │   ├── RemoveComponent.cs
    │   ├── GetComponentInfo.cs
    │   ├── SetComponentProperty.cs
    │   └── SetComponentReference.cs
    │
    ├── EditorTool/                     # 编辑器实用工具（2 工具）
    │   ├── EditorTool.cs               #   AutoRegister
    │   ├── GetConsoleMessages.cs
    │   └── HighlightAsset.cs
    │
    └── AssetTool/                      # 资产批量管理（8 工具）
        ├── AssetTool.cs                #   AutoRegister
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

## 工具清单

### 场景查询

| 工具 | 功能 | 参数 |
|------|------|------|
| `GetAllGameObjectsInfo` | 获取**所有**游戏对象信息（如有大量对象，建议优先按名查询） | 无 |
| `GetSelectedGameObjectsInfo` | 获取 Hierarchy **选中**的对象信息 | 无 |
| `GetGameObjectInfo` | 按名称查询指定对象 | `name` |
| `GetSceneViewVisibleGameObjects` | Scene 视口内可见 + Renderer 的对象（含到摄像机距离） | 无 |
| `GetGameViewVisibleGameObjects` | Game 视口内可见 + Renderer 的对象（含到摄像机距离） | 无 |

返回 JSON：name、transform、position、rotation、scale、layer、tag、active、is_static、components、parent。视口工具额外包含 renderer_type 和 distance_to_camera。

### 场景创建/修改

| 工具 | 功能 | 参数 |
|------|------|------|
| `CreateGameObject` | 创建空白游戏对象 | `name` 必填 + `local_position`/`local_rotation`/`local_scale`(Array) + `tag`/`layer`(int)/`parent` 可选 |
| `CreatePrimitive` | 创建基础几何体 | `name` + `type` 必填（Cube/Sphere/Cylinder/Capsule/Plane/Quad）+ 可选参数同上 |
| `AlterGameObject` | 修改对象属性 | `name` 必填 + `new_name`/`local_position`/`local_rotation`/`local_scale`/`active`(bool)/`tag`/`layer`/`parent` 可选（父设根传 `"null"`）|
| `DeleteGameObjects` | **批量**删除对象（确认弹窗 + Undo） | `names`（String 数组）必填 |

> 所有操作通过 Undo API 注册，Ctrl+Z 可撤销。无单删工具，删除单个请传 `["name"]`。

### 组件管理

| 工具 | 功能 | 参数 |
|------|------|------|
| `AddComponent` | 添加组件 | `name` + `component` 必填 |
| `RemoveComponent` | 删除组件（确认弹窗 + Undo，Transform 不可删） | `name` + `component` 必填 |
| `GetComponentInfo` | 反射读取组件完整信息（字段/属性名+类型+当前值、方法签名） | `name` + `component` 必填 |
| `SetComponentProperty` | 智能修改组件属性。先调 `GetComponentInfo` 确认变量名 | `name` + `component` + `property` + `value` 必填 |
| `SetComponentReference` | 设置对象引用，支持场景对象和 Project 资产 | 见下方 |

**SetComponentProperty value 格式：**

| 值格式 | 目标类型 | 示例 |
|--------|----------|------|
| 纯数字 | int/float | `"1.5"` |
| `"true"` / `"false"` | bool | `"true"` |
| 枚举名 | Enum | `"Directional"` |
| `[x, y, z]` | Vector3 | `"[1,2,3]"` |
| `[x, y]` | Vector2 | `"[0.5,1]"` |
| `#RRGGBB` / `#RRGGBBAA` | Color | `"#FF0000"` |

**SetComponentReference 参数：**

| 参数 | 类型 | 说明 |
|------|------|------|
| `target_name_or_path` | String | 目标对象名称（场景）或相对路径（资产） |
| `target_is_asset` | Boolean | 目标是否为 Project 资产 |
| `component` | String | 目标组件类型 |
| `property` | String | 要赋值的变量名 |
| `reference_name_or_path` | String | 引用：场景物体名或资产相对路径 |
| `reference_is_asset` | Boolean | 引用是否为 Project 资产 |
| `reference_type` | String | 引用具体类型（GameObject/Transform/Material 等） |

### 编辑器实用工具

| 工具 | 功能 | 参数 |
|------|------|------|
| `GetConsoleMessages` | 读取控制台日志 | `limit`(int 可选) + `errors_only`(bool 可选) |
| `HighlightAsset` | 在 Project 面板高亮选中文件/文件夹 | `path` 必填 |

### 资产管理（批量操作）

| 工具 | 功能 | 参数 |
|------|------|------|
| `GetSelectedAssetInfo` | 获取 Project 面板选中资产信息 | 无 |
| `GetAllAssetsInDirectory` | 列出目录下所有资产 | `directory`(可选) |
| `ReadFiles` | 批量读取多文件 | `files`(Array) 必填 |
| `WriteFiles` | 批量写入多文件（完成后统一刷新 AssetDatabase） | `files`(Object数组) 必填 |
| `CreateDirectories` | 批量创建文件夹 | `paths`(Array) 必填 |
| `MoveAssets` | 批量移动资产 | `assetMoves`(Array) 必填 |
| `MoveDirectories` | 批量移动文件夹 | `folderMoves`(Array) 必填 |
| `DeleteAssets` | 批量删除资产 | `assetPaths`(Array) 必填 |

---

## 架构

```
UnityEditorAIAssistantWindow (EditorWindow)
  └─ OnGUI → DrawSettingsPanels / DrawChatHistory / DrawBottomPanel
       ↓
LLMEditorAssistant.SendMessageToLLM("user", text)
  └─ MessageList 追加 → 异步调用
       ↓
LLMNetworkClient.SendChatRequestAsync()
  ├─ 流式: SSE 逐行 → onStreamDelta 实时更新 UI
  └─ 非流式: 一次性读取
       ↓
  解析 response → tool_calls / reasoning / content
       ↓
  有 tool_calls?
  ├─ 遍历执行 _toolFunctionMap[name](arguments)
  ├─ 结果作为 tool 角色消息加入对话
  ├─ finish_reason=="tool_calls"? → 递归（计数+1，超限停止）
  └─ finish_reason=="stop"? → 解锁 UI + 统一 AssetDatabase.Refresh
```

### 设计要点

- 工具循环保护：递归超过 `maxToolCallTimes` 强制停止
- `pendingAssetRefresh` 静态标记：工具链结束后统一刷新 AssetDatabase
- EditorPrefs 持久化：API 配置、面板状态、Token 统计跨会话保存
- `Library/LLM_Context.json`：MessageList 序列化保存，重启恢复
- 复用 `static HttpClient`：避免 TCP 端口耗尽
- Domain Reload 安全：OnEnable 重置 `IsRequesting = false`
- `CancellationTokenSource`：支持手动取消进行中的请求
- `FindGameObject` 兼容普通场景和 Prefab Stage

---

## 系统 Prompt

```
你是 Unity 引擎的专业 AI 助手。你的核心任务是协助开发者操作编辑器。
只要用户的需求涉及到操控Unity引擎，你必须调用对应的工具(Tools)来完成，
绝对不要仅用文字描述步骤！

【格式严格要求】：由于编辑器UI渲染器的限制，绝对不要在 Markdown 表格（Table）
内部使用多行代码块（```）。如果需要展示代码，请务必将其单独放在表格外部展示。
```

---

## 扩展自定义工具

新建 `.cs` 文件，`[InitializeOnLoadMethod]` + 注册：

```csharp
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;
using System.Collections.Generic;
using UnityEditorAIAssistant.Tools;

public static class MyTool
{
    [InitializeOnLoadMethod]
    public static void AutoRegister()
    {
        ToolRegister.AddSyncTool(
            toolName: "SetTimeScale",
            description: "设置 Time.timeScale",
            parameters: new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    { "scale", new ToolProperty(ToolType.Number, "缩放值，0=暂停，1=正常") }
                },
                required = new[] { "scale" }
            },
            function: (args) =>
            {
                var json = JsonConvert.DeserializeObject<Dictionary<string, object>>(args);
                Time.timeScale = Convert.ToSingle(json["scale"]);
                return $"Time.timeScale = {Time.timeScale}";
            }
        );
    }
}
```

### 参数类型

| ToolType | 说明 | 要求 |
|----------|------|------|
| String | 文本 | 可选 `enumValues` 限制选项 |
| Number | 浮点数 | — |
| Integer | 整数 | — |
| Boolean | 布尔 | — |
| Array | 数组 | **必须传 `items`** |
| Object | 嵌套对象 | **必须传 `properties`** |

异步工具用 `AddAsyncTool`，函数签名 `Func<string, Task<string>>`。

---

## 使用示例

```
"帮我建一个场景：地面用 Plane，上面摆 3 个不同颜色的球体排成一行"
  → CreatePrimitive(name="Ground", type="Plane")
  → CreatePrimitive(name="Ball1", type="Sphere", ...)
  → AddComponent → SetComponentProperty(color)

"给玩家添加 Rigidbody，质量设为 10"
  → AddComponent → SetComponentProperty(mass="10")

"把场景里所有 Cube 缩放改为 (2,1,1)"
  → GetAllGameObjectsInfo → 筛选 → 逐个 AlterGameObject

"生成一个移动脚本放 Assets/Scripts/ 下"
  → WriteFiles(files=[{filePath, content}])

"帮我把 Console 报错读出来分析"
  → GetConsoleMessages(limit=30, errors_only=true)
```

---

## 配置

| 配置项 | 类型 | 默认值 | 存储 |
|--------|------|--------|------|
| API URL | string | `https://api.deepseek.com/v1/chat/completions` | EditorPrefs |
| API Key | string | — | EditorPrefs (PasswordField) |
| 模型名称 | string | `deepseek-v4-flash` | EditorPrefs |
| 启用流式传输 | bool | true | EditorPrefs |
| 启用思考过程 | bool | true | EditorPrefs |
| 思考强度 | enum | High | EditorPrefs |
| 最大工具调用次数 | int | 10 | EditorPrefs |
| 对话历史 | JSON | — | `Library/LLM_Context.json` |

---

## 环境要求

- Unity 2020.3 LTS+
- 依赖：`com.unity.nuget.newtonsoft-json`
- .NET 4.x / NET Standard 2.1

---

## 许可证

MIT
