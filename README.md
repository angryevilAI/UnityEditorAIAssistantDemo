# UnityEditorAIAssistant 🧠🎮

> 在 Unity Editor 中深度集成 LLM（大语言模型），支持 Function Calling / Tool Calling，让 AI 直接操作编辑器的智能插件。

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Language](https://img.shields.io/badge/Language-C%23-178600)
![Unity: 2020.3+](https://img.shields.io/badge/Unity-2020.3%2B-000000)
![Stargazers](https://img.shields.io/badge/Stars-2-brightgreen)

---

## 📦 项目概览

**UnityEditorAIAssistant** 是一个 Unity Editor 扩展，将 LLM 能力无缝嵌入 Unity 编辑器开发流程。AI 不再是"建议你做什么"，而是**直接动手操作**——创建游戏对象、修改组件属性、读写脚本、管理资产、搜索信息，一切通过对话框完成。

### 核心设计

| 层级 | 模块 | 职责 |
|------|------|------|
| **Model** | `LLMEditorAssistant.cs` | 核心引擎：对话管理、工具注册/调用、LLM API 通信、上下文持久化 |
| **View** | `UnityEditorAIAssistantWindow.cs` | 编辑器窗口 GUI：设置面板、对话历史、Markdown 渲染、Token 统计 |
| **Presenter** | `LLMEditorAssistantPresenter.cs` | MVP 桥接层，隔离 View 与 Model 的耦合 |
| **Network** | `LLMNetworkClient.cs` | HTTP 客户端，支持流式/非流式 API 调用 |
| **DataTypes** | `LLMDataTypes.cs` | 所有数据结构定义（Message、Tool、ToolProperty、LLMRequest/Response 等） |
| **Renderer** | `MarkdownRenderer.cs` | 自定义 Markdown 渲染器，支持代码块、表格、行内格式 |

### 工具系统

| 类别 | 数量 | 存放位置 |
|------|------|----------|
| `SystemTool` | 3 个 | `Tool/SystemTool/` |
| `SceneTool` | 10 个 | `Tool/SceneTool/` |
| `ComponentTool` | 6 个 | `Tool/ComponentTool/` |
| `EditorTool` | 2 个 | `Tool/EditorTool/` |
| `AssetTool` | 11 个 | `Tool/AssetTool/` |
| **合计** | **32 个** | `Tool/ToolRegister.cs` (自动注册) |

---

## 🚀 快速开始

### 安装

1. **安装依赖** — 通过 Package Manager 安装 `com.unity.nuget.newtonsoft-json`
2. **导入脚本** — 将本项目所有 `.cs` 文件放入 `Assets/Editor/` 任意位置
3. **打开窗口** — 菜单 **Tools → AI 游戏开发助手**
4. **配置 API** — 在窗口中填写 API URL / API Key / 模型名称
5. **开始对话** — 输入需求，点击发送

### 配置说明

| 配置项 | 说明 | 默认值 |
|--------|------|--------|
| API URL | LLM 的 API 端点 | `https://api.deepseek.com/v1/chat/completions` |
| API Key | API 认证密钥 | （空） |
| 模型名称 | 使用的模型标识 | `deepseek-v4-flash` |
| 上下文长度 | 模型最大上下文 token 数 | 128000 |
| 流式传输 | 是否启用流式显示 | ✅ 启用 |
| 深度思考 | 是否启用推理过程展示 | ✅ 启用 |
| 思考强度 | 推理强度（Low/Medium/High/XHigh） | High |
| 最大工具调用次数 | 单轮对话最大工具调用链长度 | 10 |

> 💡 切换模型只需修改 API URL 和模型名即可。

---

## 🛠️ 工具清单（32 个）

### 系统工具 — `Tool/SystemTool/`

| 工具名 | 类型 | 功能 | 所需参数 |
|--------|------|------|----------|
| `WebSearch` | 异步 | 通过 SearXNG 搜索引擎获取网络信息 | `query`(必填), `categories`, `language`, `pageno |
| `WebFetch` | 异步 | 访问网页并获取内容（类似 curl） | `url`(必填), `timeout`, `max_length`, `user_agent` |
| `GetLocalTime` | 同步 | 获取计算机本地日期、时间、星期 | 无参数 |

### 场景工具 — `Tool/SceneTool/`

| 工具名 | 类型 | 功能 | 所需参数 |
|--------|------|------|----------|
| `GetAllGameObjectsInfo` | 同步 | 获取场景中所有游戏对象信息 | 无参数（慎用，对象多时 token 消耗大） |
| `GetSelectedGameObjectsInfo` | 同步 | 获取当前选中的游戏对象信息 | 无参数 |
| `GetGameObjectInfo` | 同步 | 按名称查询单个游戏对象的详细信息 | `name`(必填) |
| `GetSceneViewVisibleGameObjects` | 同步 | 获取 Scene 视口视野内可见含渲染器的对象 | 无参数 |
| `GetGameViewVisibleGameObjects` | 同步 | 获取 Game 视口视野内可见含渲染器的对象 | 无参数 |
| `CreateGameObject` | 同步 | 创建空游戏对象（仅 Transform） | `name`(必填), `local_position`, `local_rotation`, `local_scale`, `tag`, `layer`, `parent` |
| `CreatePrimitive` | 同步 | 创建基础几何体（Cube/Sphere/Cylinder/Capsule/Plane/Quad） | `name`(必填), `type`(必填枚举), 可选位置/旋转/缩放/父级 |
| `AlterGameObject` | 同步 | 修改对象属性（位置/旋转/缩放/父级/名称/标签/层级/激活状态） | `name`(必填), `new_name`, `local_position`, `local_rotation`, `local_scale`, `active`, `tag`, `layer`, `parent` |
| `DeleteGameObjects` | 同步 | 批量删除游戏对象（弹窗确认 + Undo 支持） | `names`(必填数组) |

### 组件工具 — `Tool/ComponentTool/`

| 工具名 | 类型 | 功能 | 所需参数 |
|--------|------|------|----------|
| `AddComponent` | 同步 | 为指定游戏对象添加组件 | `name`(必填), `component`(必填) |
| `RemoveComponent` | 同步 | 删除指定游戏对象的组件（弹窗确认，禁止删除 Transform） | `name`(必填), `component`(必填) |
| `GetComponentInfo` | 同步 | 反射读取组件的字段/属性/方法及其当前值 | `name`(必填), `component`(必填) |
| `SetComponentProperty` | 同步 | 修改组件属性（自动解析 int/float/bool/Enum/Vector/Color 等类型） | `name`(必填), `component`(必填), `property`(必填), `value`(必填) |
| `SetComponentReference` | 同步 | 设置组件引用（支持场景对象和 Project 资产） | 7 个必填参数，详见代码 |

### 编辑器工具 — `Tool/EditorTool/`

| 工具名 | 类型 | 功能 | 所需参数 |
|--------|------|------|----------|
| `GetConsoleMessages` | 同步 | 读取控制台日志（兼容 Unity 2022 / Unity 6000+ 的反射 API） | `limit`, `errors_only` |
| `HighlightAsset` | 同步 | 在 Project 面板高亮并选中文件或文件夹 | `path`(必填) |

### 资产管理工具 — `Tool/AssetTool/`

| 工具名 | 类型 | 功能 | 所需参数 |
|--------|------|------|----------|
| `GetSelectedAssetInfo` | 同步 | 获取 Project 面板中选中的资产信息 | 无参数 |
| `GetAllAssetsInDirectory` | 同步 | 列出指定目录下所有资产 | `directory` |
| `ReadFiles` | 异步 | 批量读取文件（支持 text/line 模式，多种字符编码） | `files`(必填数组) |
| `WriteFiles` | 异步 | 批量写入/替换文件（弹窗确认，支持 overwrite/replace 模式） | `files`(必填数组，含 file_path/content/write_type/replace_content) |
| `CreateDirectories` | 同步 | 批量创建文件夹 | `paths`(必填数组) |
| `MoveAssets` | 同步 | 批量移动资产文件 | `assetMoves`(必填数组) |
| `MoveDirectories` | 同步 | 批量移动文件夹 | `folderMoves`(必填数组) |
| `DeleteAssets` | 同步 | 批量删除资产 | `assetPaths`(必填数组) |
| `CreateMaterial` | 同步 | 创建材质球 | `path`(必填), `shader`(必填) |
| `AlterMaterial` | 同步 | 修改材质属性（支持更换 Shader、修改 float/color/texture/vector 类型属性） | `target`(必填), `shader`, `properties` |

---

## 🏗️ 架构详解

### MVP 模式

```
┌────────────────────────────────────────────────────────┐
│  UnityEditorAIAssistantWindow  (View)                   │
│  - 设置面板：API 配置、功能开关                           │
│  - 对话历史：Markdown 渲染、思考过程折叠                    │
│  - 底部输入：发送/停止/清空                               │
│  底层 Token 进度条                                       │
└───────────────────────┬────────────────────────────────┘
                        │ 回调：RefreshUI()
┌───────────────────────▼────────────────────────────────┐
│  LLMEditorAssistantPresenter  (Presenter)               │
│  - 事件代理（OnDataChanged / OnError / OnResponseEnd）  │
│  - 只读数据通道（IsRequesting / Token 统计 / Message）  │
└───────────────────────┬────────────────────────────────┘
                        │ 调用
┌───────────────────────▼────────────────────────────────┐
│  LLMEditorAssistant  (Model / 核心引擎)                  │
│                                                         │
│  ┌─────────────┐  ┌──────────────┐  ┌───────────────┐  │
│  │ 工具注册系统  │  │ 消息管理     │  │ LLM 请求循环  │  │
│  │ 32 个工具    │  │ 上下文持久化  │  │ 流式/非流式   │  │
│  │ TypeCache    │  │ EditorPrefs  │  │ 自动工具调用  │  │
│  │ 自动发现     │  │ JSON 文件    │  │ 递归执行链   │  │
│  └──────┬───────┘  └──────────────┘  └───────┬──────────┘  │
│         │                                     │            │
│  ┌──────▼─────────────────────────────────────▼────────┐  │
│  │  LLMNetworkClient  (网络层)                          │  │
│  │  - HTTP POST + SSE 流式解析                          │  │
│  │  - 60fps 帧率控制（每 16ms yield）                   │  │
│  │  - 支持 thinking / reasoning_effort                  │  │
│  └─────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────┘
```

### 工具注册流程

```
[TypeCache.GetTypesDerivedFrom<IToolProvider>()]
                     │
                     ▼
[自动发现所有实现 IToolProvider 的类]
                     │
                     ▼
[实例化 → 调用 RegisterTools(ToolRegister)]
                     │
         ┌───────────┴───────────┐
         ▼                       ▼
[AddSyncTool()]          [AddAsyncTool()]
  (同步工具)               (异步工具)
         │                       │
         └───────────┬───────────┘
                     ▼
[LLMEditorAssistant.RegisterTool()]
                     │
                     ▼
[注册到 _toolFunctionMap + toolList]
                   
→ 每次对话请求时，toolList 随 API 请求发送给 LLM
→ LLM 选择调用工具 → 返回 tool_calls
→ 引擎自动递归执行 → 结果反馈给 LLM 继续推理
```

### 关键设计决策

#### 1. 工具初始化时一次性注册
`ToolRegister.RegisterEditorTools()` 在 `LLMEditorAssistant` 构造函数中被调用，使用 Unity 的 `TypeCache`（编译期缓存，零运行时开销）自动发现所有实现 `IToolProvider` 的类，避免手动维护工具列表。

#### 2. 流式传输 + 帧率控制
`LLMNetworkClient` 在解析 SSE 流式响应时，每 16ms（约 60fps）调用 `Task.Yield()` 让出控制权，确保 UI 线程不会卡死。同时在 `UnityEditorAIAssistantWindow.OnEditorUpdate()` 中持续调用 `Repaint()` 刷新对话界面。

#### 3. 自动工具调用循环
当 LLM 返回 `finish_reason == "tool_calls"` 时，引擎会自动递归调用 `GetLLMResponseAsync()`，将工具结果传给 LLM 继续推理，直至 `finish_reason == "stop"` 或超出 `MaxToolCallTimes`。

#### 4. 上下文持久化
对话历史通过 `EditorPrefs` + JSON 文件（`Library/LLM_Context.json`）持久化，重启 Unity 后对话记录保持。Token 统计也持久化到 `EditorPrefs`。

#### 5. 编译后自动续接
脚本重新编译（Domain Reload）后，`OnEnable()` 检测 `SessionState` 中的标记位，自动发送系统消息给 AI 告知"编译已完成，可以继续"。

#### 6. 思考过程的"阅后即焚"
当 AI 在思考过程中，推理内容是展开显示的；思考结束后（开始输出正文或触发工具调用），`_autoCollapsedMessages` HashSet 记录已折叠的消息索引，**同一消息只自动折叠一次**，之后再展开/折叠完全由用户手动控制。

#### 7. 危险操作的确认弹窗
所有修改性操作（删除对象/组件、写文件、批量操作）都通过 `EditorUtility.DisplayDialog()` 弹窗确认，AI 无法绕过。支持 `Undo` 的操作（创建/修改 GameObjec、添加组件）都会注册 Undo 记录。

---

## 💡 使用示例

```
🎯 "帮我建一个场景：地面用 Plane，上面摆 3 个不同颜色的球体"
🎯 "给玩家添加 Rigidbody，质量设为 10"
🎯 "生成一个移动脚本放在 Assets/Scripts/ 下"
🎯 "帮我把 Console 报错读出来分析一下"
🎯 "帮我搜一下 Unity 6 的新特性"
🎯 "把场景中所有立方体的颜色改成红色"
🎯 "创建一个材质球，用 URP/Lit Shader，设置 _BaseColor 为 #00FF00"
```

---

## 🔌 扩展自定义工具

工具系统通过 `IToolProvider` 接口 + `TypeCache` 自动发现机制运作。只需三步：

1. **新建 C# 类**，在 `Assets/Editor/` 下任意位置
2. **实现 `IToolProvider` 接口**的 `RegisterTools` 方法
3. **在方法内**调用 `AddSyncTool` / `AddAsyncTool` 注册工具

### 数据模型

**`ToolProperty`** — 描述一个参数：

| 构造参数 | 类型 | 说明 |
|----------|------|------|
| `type` | `ToolType` | 参数类型（String/Number/Integer/Boolean/Array/Object） |
| `description` | `string` | 参数含义描述 |
| `enumValues` | `string[]` | （可选）限制 AI 只能从指定值中选择 |
| `items` | `ToolProperty` | （Array 必填）数组元素类型 |
| `properties` | `Dictionary<string, ToolProperty>` | （Object 必填）嵌套字段定义 |

**`ToolArguments`** — 描述工具有哪些参数：

| 字段 | 类型 | 说明 |
|------|------|------|
| `type` | `string` | 固定 `"object"` |
| `properties` | `Dictionary<string, ToolProperty>` | 参数名到定义的映射 |
| `required` | `string[]` | 必填参数名列表 |

### 注册方法

```csharp
// 同步工具（不阻塞主线程的操作）
toolRegister.AddSyncTool("工具名", "工具描述", parameters, (args) => { ... return "结果"; });

// 异步工具（网络/文件 I/O）
toolRegister.AddAsyncTool("工具名", "工具描述", parameters, async (args) => { ... return "结果"; });
```

### 完整示例：10 种场景

#### 场景 1：无参数工具
```csharp
using UnityEditorAIAssistant.Tools;
public class MyTools : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
        toolRegister.AddSyncTool("GetUnityVersion",
            "获取当前 Unity 编辑器的版本号",
            null,
            (args) => $"Unity {UnityEngine.Application.unityVersion}");
    }
}
```

#### 场景 2：单个基础参数
```csharp
toolRegister.AddSyncTool("SetTimeScale",
    "设置游戏的时间缩放。0=暂停，1=正常，2=两倍速",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"scale", new ToolProperty(ToolType.Number, "时间缩放值，0-10")}
        },
        required = new[] { "scale" }
    },
    (args) =>
    {
        var d = JsonConvert.DeserializeObject<Dictionary<string, object>>(args);
        float scale = Convert.ToSingle(d["scale"]);
        Time.timeScale = scale;
        return $"时间缩放已设置为: {scale}";
    });
```

#### 场景 3：字符串 + 枚举约束
```csharp
new ToolProperty(ToolType.String, "渲染管线",
    enumValues: new[] { "Standard", "URP", "HDRP" })
```

#### 场景 4：多参数 + 错误处理
```csharp
toolRegister.AddSyncTool("SetLightIntensity",
    "修改场景中指定灯光组件的 Intensity 属性",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"objectName", new ToolProperty(ToolType.String, "游戏对象名称")},
            {"intensity", new ToolProperty(ToolType.Number, "光照强度，0-8")}
        },
        required = new[] { "objectName", "intensity" }
    },
    (args) =>
    {
        try
        {
            var d = JsonConvert.DeserializeObject<Dictionary<string, object>>(args);
            string objName = d["objectName"].ToString();
            float intensity = Convert.ToSingle(d["intensity"]);
            GameObject go = GameObject.Find(objName);
            if (go == null) return $"未找到对象: {objName}";
            Light light = go.GetComponent<Light>();
            if (light == null) return $"{objName} 上没有 Light 组件";
            Undo.RecordObject(light, "修改光照强度");
            light.intensity = intensity;
            return $"已将 {objName} 光照强度设为 {intensity}";
        }
        catch (Exception e) { return $"执行出错: {e.Message}"; }
    });
```

#### 场景 5：数组参数
```csharp
toolRegister.AddSyncTool("BatchRename",
    "批量重命名多个游戏对象为 prefix_1, prefix_2, ...",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"objectNames", new ToolProperty(ToolType.Array, "要重命名的对象",
                items: new ToolProperty(ToolType.String, "对象名称"))},
            {"prefix", new ToolProperty(ToolType.String, "新名称前缀")}
        },
        required = new[] { "objectNames", "prefix" }
    },
    (args) =>
    {
        var d = JsonConvert.DeserializeObject<Dictionary<string, object>>(args);
        var names = ((JArray)d["objectNames"]).Select(n => n.ToString()).ToArray();
        string prefix = d["prefix"].ToString();
        for (int i = 0; i < names.Length; i++)
        {
            var go = GameObject.Find(names[i]);
            if (go != null) { Undo.RecordObject(go, "Batch Rename"); go.name = $"{prefix}_{i+1}"; }
        }
        return $"已重命名 {names.Length} 个对象";
    });
```

#### 场景 6：嵌套对象参数
```csharp
toolRegister.AddSyncTool("SpawnObjectAt",
    "在指定世界坐标生成游戏对象",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"name", new ToolProperty(ToolType.String, "对象名称")},
            {"position", new ToolProperty(ToolType.Object, "世界坐标",
                properties: new Dictionary<string, ToolProperty>
                {
                    {"x", new ToolProperty(ToolType.Number, "X")},
                    {"y", new ToolProperty(ToolType.Number, "Y")},
                    {"z", new ToolProperty(ToolType.Number, "Z")}
                })}
        },
        required = new[] { "name", "position" }
    },
    (args) =>
    {
        var d = JsonConvert.DeserializeObject<Dictionary<string, object>>(args);
        var pos = (JObject)d["position"];
        var go = new GameObject(d["name"].ToString());
        go.transform.position = new Vector3((float)pos["x"], (float)pos["y"], (float)pos["z"]);
        Undo.RegisterCreatedObjectUndo(go, $"生成 {go.name}");
        return $"已在 ({pos["x"]}, {pos["y"]}, {pos["z"]}) 生成 {go.name}";
    });
```

#### 场景 7：异步工具
```csharp
toolRegister.AddAsyncTool("DownloadTexture",
    "从 URL 下载纹理并保存到 Assets/",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"url", new ToolProperty(ToolType.String, "下载地址")},
            {"savePath", new ToolProperty(ToolType.String, "保存路径，相对 Assets/")}
        },
        required = new[] { "url", "savePath" }
    },
    async (args) =>
    {
        var d = JsonConvert.DeserializeObject<Dictionary<string, string>>(args);
        using var client = new System.Net.Http.HttpClient();
        var bytes = await client.GetByteArrayAsync(d["url"]);
        var fullPath = Path.Combine(Application.dataPath, d["savePath"]);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
        await File.WriteAllBytesAsync(fullPath, bytes);
        AssetModificationTracker.MarkAssetModified();
        return $"已下载 {bytes.Length} 字节到 {d["savePath"]}";
    });
```

#### 场景 8：带确认对话框
```csharp
toolRegister.AddSyncTool("ClearPlayerPrefs",
    "清空所有 PlayerPrefs 数据，不可恢复",
    null,
    (args) =>
    {
        bool ok = EditorUtility.DisplayDialog("确认操作",
            "确定要清空所有 PlayerPrefs 吗？不可撤销！",
            "确认清空", "取消");
        if (!ok) return "用户取消了操作";
        PlayerPrefs.DeleteAll();
        return "已清空所有 PlayerPrefs";
    });
```

#### 场景 9：读取编辑器状态
```csharp
toolRegister.AddSyncTool("GetEditorState", "获取编辑器当前状态", null, (args) =>
{
    string sel = Selection.activeGameObject?.name ?? "（无选中）";
    var scene = SceneManager.GetActiveScene();
    string platform = EditorUserBuildSettings.activeBuildTarget.ToString();
    return $"场景: {scene.name}\n选中: {sel}\n平台: {platform}";
});
```

#### 场景 10：一个类注册多个工具
```csharp
public class UtilityTools : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
        toolRegister.AddSyncTool("GetUnityVersion", "获取 Unity 版本号", null,
            (args) => $"Unity {Application.unityVersion}");
        toolRegister.AddSyncTool("GetTimeScale", "获取时间缩放", null,
            (args) => $"Time.timeScale = {Time.timeScale}");
        toolRegister.AddSyncTool("GetEditorState", "获取编辑器状态", null,
            (args) => $"场景: {SceneManager.GetActiveScene().name} | 平台: {EditorUserBuildSettings.activeBuildTarget}");
    }
}
```

### ToolProperty 参数类型速查

```csharp
// 字符串
new ToolProperty(ToolType.String, "文件名")
// 字符串 + 枚举限制
new ToolProperty(ToolType.String, "渲染管线",
    enumValues: new[] { "Standard", "URP", "HDRP" })
// 浮点数
new ToolProperty(ToolType.Number, "缩放值")
// 整数
new ToolProperty(ToolType.Integer, "最大数量")
// 布尔值
new ToolProperty(ToolType.Boolean, "是否开启")
// 字符串数组
new ToolProperty(ToolType.Array, "名称列表",
    items: new ToolProperty(ToolType.String, "名称"))
// 整数数组
new ToolProperty(ToolType.Array, "ID 列表",
    items: new ToolProperty(ToolType.Integer, "ID"))
// 嵌套对象
new ToolProperty(ToolType.Object, "颜色",
    properties: new Dictionary<string, ToolProperty> {
        {"r", new ToolProperty(ToolType.Number, "红 0-1")},
        {"g", new ToolProperty(ToolType.Number, "绿 0-1")},
        {"b", new ToolProperty(ToolType.Number, "蓝 0-1")}
    })
// 无参数：null
```

### 注意事项

1. **namespace 随意** — 工具类不需要特定 namespace，`IToolProvider` 的引用路径是 `UnityEditorAIAssistant.Tools`
2. **文件位置随意** — `Assets/Editor/` 下任意位置都可以被 `TypeCache` 发现
3. **参数定义与实际解析要一致** — `Number` 在 JSON 中可能变成 `long` 或 `double`，用 `Convert.ToSingle` / `Convert.ToInt32` 安全转换
4. **同步工具不要做网络请求** — 阻塞主线程会导致 Unity Editor 卡死
5. **修改资源要标记刷新** — 往 `Assets/` 写了文件后调用 `AssetModificationTracker.MarkAssetModified()`
6. **description 决定 AI 会不会用它** — 写清楚什么场景调用、参数含义
7. **返回值会被 LLM 消费** — 返回有用信息让 AI 做后续决策，失败返回原因而不是抛出异常
8. **`required` 遗漏导致 AI 不传参** — 必填参数一定要加 `required`，否则 AI 可能选择性忽略
9. **JSON 参数解析参考** — 见下方代码段

```csharp
// 通用解析
var d = JsonConvert.DeserializeObject<Dictionary<string, object>>(args);
float f = Convert.ToSingle(d["key"]);
int i = Convert.ToInt32(d["key"]);
string s = d["key"].ToString();
bool b = (bool)d["key"];

// 数组 (JArray)
var items = (JArray)d["names"];
foreach (var item in items) { string name = item.ToString(); }

// 嵌套对象 (JObject)
var pos = (JObject)d["position"];
float x = (float)pos["x"];
```

---

## 🔬 技术亮点

- **TypeCache 编译期缓存** — Unity 专属高性能反射，零运行时开销自动发现所有工具类
- **流式 SSE 解析** — 实时增量显示 AI 回复内容，配合 60fps 帧率控制保证 UI 流畅
- **自动工具调用链** — AI 一次可以调用多个工具，结果自动传入下一轮推理，递归执行
- **预制体编辑支持** — `PrefabStage` 模式检测，所有场景工具在预制体编辑模式下正常工作
- **DontDestroyOnLoad 兼容** — 运行时场景中也能查找游戏对象
- **Unity 版本兼容** — 支持 Unity 2020 / 2022 / 6000+，Console 日志读取和场景遍历均有版本适配
- **Undo 全面覆盖** — 创建/修改/删除操作全部注册 Undo 记录
- **Markdown 渲染器** — 自定义 Editor GUI Markdown 渲染，代码块可折叠 + 一键复制
- **Token 用量可视化** — 上下文进度条 + 缓存命中率统计

---

## ❓ 常见问题

**Q: 支持的 LLM 有哪些？**
A: 兼容 OpenAI 兼容格式的任意 LLM API（DeepSeek、OpenAI、Claude 等）。只需修改 API URL 和模型名。

**Q: 流式传输有什么好处？**
A: AI 回复实时逐字显示，无需等待完整响应；思考过程与正文分离展示，提升交互体验。

**Q: 如何启用网络搜索？**
A: 需要自建 SearXNG 实例。在 **工具设置** 窗口中填入实例地址并启用开关。

**Q: AI 做危险操作怎么办？**
A: 所有修改性操作（删除对象/文件、写文件等）都会弹出确认对话框。同时支持 Undo 撤销。

**Q: 对话历史会丢失吗？**
A: 对话历史保存在 `Library/LLM_Context.json`，重启 Unity 后依然保留。使用"清空对话"按钮可以手动清除。

---

## 📂 项目结构

```
UnityEditorAIAssistant/
├── LLMDataTypes.cs                 # 数据结构定义（Message, Tool, ToolProperty 等）
├── LLMEditorAssistant.cs           # 核心引擎（上下文管理、工具注册、请求循环）
├── LLMEditorAssistantPresenter.cs  # MVP Presenter 层
├── LLMNetworkClient.cs             # HTTP 客户端（流式/非流式 API 通信）
├── MarkdownRenderer.cs             # Unity Editor 自定义 Markdown 渲染器
├── UnityEditorAIAssistantWindow.cs # 编辑器窗口 UI
├── ToolsSettingsWindow.cs          # SearXNG 搜索配置窗口
├── Tool/
│   ├── ToolRegister.cs             # 工具注册器（TypeCache 自动发现）
│   ├── SystemTool/                 # 系统工具（WebSearch, WebFetch, GetLocalTime）
│   ├── SceneTool/                  # 场景工具（GameObject CRUD 等 10 个）
│   ├── ComponentTool/              # 组件工具（Add/Remove/SetProperty 等 6 个）
│   ├── EditorTool/                 # 编辑器工具（Console, HighlightAsset）
│   └── AssetTool/                  # 资产管理工具（Read/Write/Delete/Material 等 11 个）
├── .gitignore
├── LICENSE (MIT)
└── README.md
```

---

## 📜 许可证

MIT License © 2026 evilai

---

*Made with ❤️ by evilAI*
