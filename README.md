# UnityEditorAIAssistant 🧠🎮

在 Unity Editor 中集成 LLM 的智能对话插件，支持 Function Calling，让 AI 直接操作编辑器。

---

## ✨ 功能

LLM 多模型接入 · Function Calling（27 工具） · SSE 流式输出（60fps 平滑刷新） · 思考过程显示 · Markdown 渲染 · 多轮工具链循环 · Undo 支持 · 反射级组件探查 · 批量资产管理 · 控制台日志读取 · Token 统计 + 上下文进度条 · 网络搜索（SearXNG） · MVP 架构

---

## 🚀 快速开始

1. **安装依赖** — Package Manager 安装 `com.unity.nuget.newtonsoft-json`
2. **导入脚本** — 全部 `.cs` 放入 `Assets/Editor/`
3. **打开窗口** — 菜单 **Tools → AI 游戏开发助手**
4. **配置 API** — 在窗口中填写 API URL / Key / 模型名
5. **开始对话** — 输入需求，点击发送

> 换模型只需修改 API URL 和模型名：DeepSeek / OpenAI / 通义千问 / Claude 均可。
> 可选的网络搜索在 **Tools → 工具设置** 中配置 SearXNG 实例。

---

## 🛠️ 工具清单（27 个）

### 系统工具

| 工具名 | 功能 |
|--------|------|
| `WebSearch` | 通过 SearXNG 搜索引擎获取信息 |
| `WebFetch` | 访问网页并获取内容 |
| `GetLocalTime` | 获取本地时间 |

### 场景工具

| 工具名 | 功能 |
|--------|------|
| `GetAllGameObjectsInfo` | 获取所有游戏对象信息 |
| `GetSelectedGameObjectsInfo` | 获取选中的游戏对象信息 |
| `GetGameObjectInfo` | 按名称查询游戏对象 |
| `GetSceneViewVisibleGameObjects` | Scene 视口可见对象 |
| `GetGameViewVisibleGameObjects` | Game 视口可见对象 |
| `CreateGameObject` | 创建空白对象 |
| `CreatePrimitive` | 创建基础几何体（Cube/Sphere/Cylinder/...） |
| `AlterGameObject` | 修改对象属性（位置/旋转/缩放/父级等） |
| `DeleteGameObjects` | 批量删除（弹窗确认 + Undo） |

### 组件工具

| 工具名 | 功能 |
|--------|------|
| `AddComponent` | 添加组件 |
| `RemoveComponent` | 删除组件 |
| `GetComponentInfo` | 反射读取组件字段/属性/方法 |
| `SetComponentProperty` | 修改组件属性（自动解析 int/float/bool/Enum/Vector/Color） |
| `SetComponentReference` | 设置组件引用（场景对象或 Project 资产） |

### 编辑器工具

| 工具名 | 功能 |
|--------|------|
| `GetConsoleMessages` | 读取控制台日志 |
| `HighlightAsset` | 在 Project 面板高亮文件或文件夹 |

### 资产管理工具

| 工具名 | 功能 |
|--------|------|
| `GetSelectedAssetInfo` | 获取选中资产信息 |
| `GetAllAssetsInDirectory` | 列出目录下所有资产 |
| `ReadFiles` | 异步批量读取文件 |
| `WriteFiles` | 异步批量写入文件 |
| `CreateDirectories` | 批量创建文件夹 |
| `MoveAssets` | 批量移动资产 |
| `MoveDirectories` | 批量移动文件夹 |
| `DeleteAssets` | 批量删除资产 |

---

## 🏗️ 架构

```
View (UnityEditorAIAssistantWindow)
  │ EditorApplication.update 每帧驱动 Repaint
  ▼
Presenter (LLMEditorAssistantPresenter)
  │ 事件桥接 View ↔ Model
  ▼
Model (LLMEditorAssistant)
  ├─ LLMNetworkClient  — HTTP/SSE，每 16ms yield 刷新 UI
  ├─ ToolRegister       — 通过 IToolProvider + TypeCache 自动发现工具
  └─ EditorPrefs        — 配置/Token 持久化
```

**关键机制：** MVP 分层 · `IToolProvider` 零配置注册 · `StringBuilder` 流式拼接 · 异步文件 I/O · `CancellationTokenSource` + 流关闭双重取消 · 对话完成自动 `SaveSettings()`

---

## 💡 使用示例

```
🎯 "帮我建一个场景：地面用 Plane，上面摆 3 个不同颜色的球体"
🎯 "给玩家添加 Rigidbody，质量设为 10"
🎯 "生成一个移动脚本放在 Assets/Scripts/ 下"
🎯 "帮我把 Console 报错读出来分析一下"
🎯 "帮我搜一下 Unity 6 的新特性"
```

---

## 🔌 扩展自定义工具

实现 `IToolProvider` 接口后放在 `Assets/Editor/` 下即可被自动发现：

```csharp
public class MyTool : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
        toolRegister.AddSyncTool("SetTimeScale",
            "设置游戏时间缩放",
            new ToolArguments { properties = new Dictionary<string, ToolProperty> {
                { "scale", new ToolProperty(ToolType.Number, "缩放值，0=暂停，1=正常") }
            }, required = new[] { "scale" } },
            (args) => { /* 实现逻辑 */ return "ok"; });
    }
}
```

> 异步工具用 `AddAsyncTool`。参数类型：`String` / `Number` / `Integer` / `Boolean` / `Array`（需 `items`）/ `Object`（需 `properties`）。枚举用 `enumValues` 约束。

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

*Made with ❤️ by evilAI · MIT License*
