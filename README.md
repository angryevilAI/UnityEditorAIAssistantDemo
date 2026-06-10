# UnityEditorAIAssistant 🧠🎮

## ✨ 功能

在 Unity Editor 中集成 LLM 的智能对话插件，支持 Function Calling，让 AI 直接操作编辑器。

---

## 🚀 快速开始

1. **安装依赖** — Package Manager 安装 `com.unity.nuget.newtonsoft-json`
2. **导入脚本** — 全部 `.cs` 放入 `Assets/Editor/`
3. **打开窗口** — 菜单 **Tools → AI 游戏开发助手**
4. **配置 API** — 在窗口中填写 API URL / Key / 模型名
5. **开始对话** — 输入需求，点击发送

> 换模型只需修改 API URL 和模型名。
> 可选的网络搜索在 **工具设置** 中配置 SearXNG 实例。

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

工具系统通过 `IToolProvider` 接口 + `TypeCache` 自动发现机制运作。你只需要三步就能添加新工具：

1. 新建一个 C# 类
2. 实现 `IToolProvider` 接口的 `RegisterTools` 方法
3. 调用 `toolRegister.AddSyncTool` 或 `AddAsyncTool`

**不需要**任何 `[InitializeOnLoadMethod]`，也不需要手动注册。TypeCache 在编译时自动扫描所有实现了 `IToolProvider` 的类并调用它们。

### 注册方法

`AddSyncTool` 和 `AddAsyncTool` 的完整签名：

```csharp
AddSyncTool(
    string toolName,       // 工具名，AI 通过这个名字调用
    string description,    // 工具描述，越清晰越好
    ToolArguments parameters,  // 参数定义，null 表示无参数
    Func<string, string> function  // 同步执行函数
)

AddAsyncTool(
    string toolName,
    string description,
    ToolArguments parameters,
    Func<string, Task<string>> function  // 异步执行函数
)
```

### 基础示例：同步工具

```csharp
using UnityEditorAIAssistant.Tools;
using System.Collections.Generic;

public class MyTools : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
        // 注册一个无参数工具
        toolRegister.AddSyncTool(
            "GetUnityVersion",
            "获取当前 Unity 编辑器的版本号",
            null,  // 无参数
            (args) => $"Unity {UnityEngine.Application.unityVersion}"
        );
    }
}
```

### 完整示例：带参数的同步工具

```csharp
public class MyTools : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
        // 注册一个带数字参数的同步工具
        toolRegister.AddSyncTool(
            "SetTimeScale",
            "设置游戏的时间缩放 (Time.timeScale)",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    { "scale", new ToolProperty(ToolType.Number, "时间缩放值，0=暂停，1=正常") }
                },
                required = new[] { "scale" }
            },
            (args) =>
            {
                var json = Newtonsoft.Json.JsonConvert
                    .DeserializeObject<Dictionary<string, object>>(args);
                float scale = System.Convert.ToSingle(json["scale"]);
                UnityEngine.Time.timeScale = scale;
                return $"时间缩放已设置为: {scale}";
            }
        );
    }
}
```

### 异步工具示例

支持网络请求或文件 I/O 的操作应该注册为异步工具：

```csharp
public class MyTools : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
        toolRegister.AddAsyncTool(
            "DownloadTexture",
            "从 URL 下载纹理并保存到指定路径",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    { "url", new ToolProperty(ToolType.String, "下载地址") },
                    { "savePath", new ToolProperty(ToolType.String, "保存路径，相对于 Assets/") }
                },
                required = new[] { "url", "savePath" }
            },
            async (args) =>
            {
                var json = Newtonsoft.Json.JsonConvert
                    .DeserializeObject<Dictionary<string, string>>(args);
                using var client = new System.Net.Http.HttpClient();
                var bytes = await client.GetByteArrayAsync(json["url"]);
                var fullPath = System.IO.Path.Combine(
                    UnityEngine.Application.dataPath, json["savePath"]);
                System.IO.Directory.CreateDirectory(
                    System.IO.Path.GetDirectoryName(fullPath));
                await System.IO.File.WriteAllBytesAsync(fullPath, bytes);
                LLMEditorAssistant.pendingAssetRefresh = true;  // 标记刷新
                return $"已下载 {bytes.Length} 字节到 {json["savePath"]}";
            }
        );
    }
}
```

### ToolProperty 参数类型表

| ToolType | 说明 | 额外要求 |
|----------|------|----------|
| `String` | 文本参数 | 可选 `enumValues` 限制 AI 选项 |
| `Number` | 浮点数 | — |
| `Integer` | 整数 | — |
| `Boolean` | 布尔值 | — |
| `Array` | 数组 | **必须传 `items`** 指定元素类型 |
| `Object` | 嵌套对象 | **必须传 `properties`** 定义子字段 |

### 参数构造速查

```csharp
// 字符串 + 枚举限制（AI 只能从指定选项中选）
new ToolProperty(ToolType.String, "渲染管线",
    new[] { "Standard", "URP", "HDRP" })

// 数组参数（必须指定元素类型）
new ToolProperty(ToolType.Array, "目标对象列表",
    new ToolProperty(ToolType.String, "游戏对象名称"))

// 嵌套对象
new ToolProperty(ToolType.Object, "颜色", null, null,
    new Dictionary<string, ToolProperty>
    {
        { "r", new ToolProperty(ToolType.Number, "红 0-1") },
        { "g", new ToolProperty(ToolType.Number, "绿 0-1") },
        { "b", new ToolProperty(ToolType.Number, "蓝 0-1") },
    })
```

### 最佳实践

1. **描述越具体越好** — `description` 决定了 AI 什么时候该用这个工具。写清楚什么场景下调用、参数含义
2. **正确区分同步/异步** — 网络请求、文件 I/O 用 `AddAsyncTool`；纯计算、简单操作用 `AddSyncTool`
3. **返回值要有用** — 工具返回的字符串会作为 tool 消息发给 AI，辅助它做下一步决策。返回成功/失败信息和关键数据
4. **不要遗忘注册标记** — 修改了项目资产的工具记得设置 `LLMEditorAssistant.pendingAssetRefresh = true`，所有工具链完成后会自动调用 `AssetDatabase.Refresh()`
5. **使用 Undo** — 修改场景对象的操作建议用 `Undo.RecordObject` 注册，方便用户 Ctrl+Z 撤销
6. **捕获异常** — 用 try-catch 包裹功能逻辑，失败返回友好信息，AI 可以据此重试

---

*Made with ❤️ by evilAI · MIT License*
