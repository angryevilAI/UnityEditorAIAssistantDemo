# UnityEditorAIAssistant 🧠🎮

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Language](https://img.shields.io/badge/Language-C%23-178600)
![Unity: 2020.3+](https://img.shields.io/badge/Unity-2020.3%2B-000000)
![Stargazers](https://img.shields.io/badge/Stars-2-brightgreen)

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

## 🛠️ 工具清单（29 个）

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
| `CreateMaterial` | 创建材质 |
| `AlterMaterial` | 修改材质属性 |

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

工具系统通过 `IToolProvider` 接口 + `TypeCache` 自动发现机制运作。只需三步添加新工具：

1. 新建一个 C# 类
2. 实现 `IToolProvider` 接口的 `RegisterTools` 方法
3. 在方法内调用 `toolRegister.AddSyncTool` 或 `AddAsyncTool`

---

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
| `type` | `string` | 固定 `"object"` |
| `properties` | `Dictionary<string, ToolProperty>` | 参数名到定义的映射 |
| `required` | `string[]` | 必填参数名列表 |

**注册方法签名：**

```csharp
AddSyncTool(string toolName, string description,
    ToolArguments parameters, Func<string, string> function)

AddAsyncTool(string toolName, string description,
    ToolArguments parameters, Func<string, Task<string>> function)
```

`args` 是 AI 传入的 JSON 字符串，结构由你的 `ToolArguments` 定义决定。

---

### ToolProperty 参数类型表

| ToolType | C# 对应 | 额外要求 |
|----------|---------|----------|
| `String` | `string` | 可选 `enumValues` |
| `Number` | `float` / `double` | — |
| `Integer` | `int` | — |
| `Boolean` | `bool` | — |
| `Array` | `JArray` / `List<T>` | **必须传 `items`** |
| `Object` | `JObject` / `Dictionary` | **必须传 `properties`** |

---

### 场景 1：无参数工具

适合查询状态、获取信息的场景。`parameters` 传 `null`：

```csharp
using UnityEditorAIAssistant.Tools;

public class MyTools : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
        toolRegister.AddSyncTool("GetUnityVersion",
            "获取当前 Unity 编辑器的版本号",
            null,  // 无参数
            (args) => $"Unity {UnityEngine.Application.unityVersion}");
    }
}
```

AI 传参：无

---

### 场景 2：单个基础参数

```csharp
toolRegister.AddSyncTool("SetTimeScale",
    "设置游戏的时间缩放。0=暂停，1=正常，2=两倍速",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"scale", new ToolProperty(ToolType.Number, "时间缩放值")}
        },
        required = new[] { "scale" }
    },
    (args) =>
    {
        var d = Newtonsoft.Json.JsonConvert
            .DeserializeObject<Dictionary<string, object>>(args);
        float scale = System.Convert.ToSingle(d["scale"]);
        UnityEngine.Time.timeScale = scale;
        return $"时间缩放已设置为: {scale}";
    });
```

AI 传参：`{"scale": 2.0}`

---

### 场景 3：字符串 + 枚举约束

用 `enumValues` 限制 AI 只能从指定选项中选择：

```csharp
new ToolProperty(ToolType.String, "渲染管线",
    enumValues: new[] { "Standard", "URP", "HDRP" })
```

完整示例：

```csharp
toolRegister.AddSyncTool("SetRenderPipeline",
    "切换项目的渲染管线",
    new ToolArguments
    {
        properties = new Dictionary<string, ToolProperty>
        {
            {"pipeline", new ToolProperty(ToolType.String, "目标渲染管线",
                enumValues: new[] { "Standard", "URP", "HDRP" })}
        },
        required = new[] { "pipeline" }
    },
    (args) =>
    {
        var d = Newtonsoft.Json.JsonConvert
            .DeserializeObject<Dictionary<string, string>>(args);
        return $"准备切换到: {d["pipeline"]}";
    });
```

AI 传参：`{"pipeline": "URP"}`

---

### 场景 4：多参数 + 错误处理

包含异常捕获、参数验证、Undo 操作的完整写法：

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
            var d = Newtonsoft.Json.JsonConvert
                .DeserializeObject<Dictionary<string, object>>(args);
            string objName = d["objectName"].ToString();
            float intensity = System.Convert.ToSingle(d["intensity"]);

            GameObject go = GameObject.Find(objName);
            if (go == null) return $"未找到对象: {objName}";

            Light light = go.GetComponent<Light>();
            if (light == null) return $"{objName} 上没有 Light 组件";

            Undo.RecordObject(light, "修改光照强度");
            light.intensity = intensity;
            return $"已将 {objName} 光照强度设为 {intensity}";
        }
        catch (System.Exception e)
        {
            return $"执行出错: {e.Message}";
        }
    });
```

AI 传参：`{"objectName": "Directional Light", "intensity": 2.0}`

---

### 场景 5：数组参数

Array 类型**必须指定 `items`**：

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
        var d = Newtonsoft.Json.JsonConvert
            .DeserializeObject<Dictionary<string, object>>(args);
        var names = ((Newtonsoft.Json.Linq.JArray)d["objectNames"])
            .Select(n => n.ToString()).ToArray();
        string prefix = d["prefix"].ToString();

        for (int i = 0; i < names.Length; i++)
        {
            var go = GameObject.Find(names[i]);
            if (go != null) { Undo.RecordObject(go, "Batch Rename"); go.name = $"{prefix}_{i+1}"; }
        }
        return $"已重命名 {names.Length} 个对象";
    });
```

AI 传参：`{"objectNames": ["Cube", "Sphere"], "prefix": "Enemy"}`

---

### 场景 6：嵌套对象参数

Object 类型**必须指定 `properties`**：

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
                },
                required: new[] { "x", "y", "z" })}
        },
        required = new[] { "name", "position" }
    },
    (args) =>
    {
        var d = Newtonsoft.Json.JsonConvert
            .DeserializeObject<Dictionary<string, object>>(args);
        var pos = (Newtonsoft.Json.Linq.JObject)d["position"];
        Vector3 vec = new Vector3((float)pos["x"], (float)pos["y"], (float)pos["z"]);

        var go = new GameObject(d["name"].ToString());
        go.transform.position = vec;
        Undo.RegisterCreatedObjectUndo(go, $"生成 {go.name}");
        return $"已在 ({vec.x}, {vec.y}, {vec.z}) 生成 {go.name}";
    });
```

AI 传参：`{"name": "Player", "position": {"x": 0, "y": 1, "z": 0}}`

---

### 场景 7：异步工具（网络请求）

网络和文件 I/O 必须用 async，避免阻塞主线程：

```csharp
toolRegister.AddAsyncTool("DownloadTexture",
    "从 URL 下载纹理并保存",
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
        try
        {
            var d = Newtonsoft.Json.JsonConvert
                .DeserializeObject<Dictionary<string, string>>(args);
            using var client = new System.Net.Http.HttpClient();
            var bytes = await client.GetByteArrayAsync(d["url"]);

            var fullPath = System.IO.Path.Combine(
                UnityEngine.Application.dataPath, d["savePath"]);
            System.IO.Directory.CreateDirectory(
                System.IO.Path.GetDirectoryName(fullPath));
            await System.IO.File.WriteAllBytesAsync(fullPath, bytes);

            AssetTool.AssetModificationTracker.MarkAssetModified();
            return $"已下载 {bytes.Length} 字节到 {d["savePath"]}";
        }
        catch (System.Exception e) { return $"下载失败: {e.Message}"; }
    });
```

AI 传参：`{"url": "https://...", "savePath": "Textures/tex.png"}`

---

### 场景 8：带确认对话框的工具

危险操作应该弹确认框，取消后 AI 会收到反馈：

```csharp
toolRegister.AddSyncTool("ClearPlayerPrefs",
    "清空所有 PlayerPrefs 数据，不可恢复",
    null,
    (args) =>
    {
        bool ok = UnityEditor.EditorUtility.DisplayDialog(
            "确认操作", "确定要清空所有 PlayerPrefs 吗？不可撤销！",
            "确认清空", "取消");
        if (!ok) return "用户取消了操作";

        UnityEngine.PlayerPrefs.DeleteAll();
        return "已清空所有 PlayerPrefs";
    });
```

---

### 场景 9：读取编辑器状态

读取 Unity Editor 实时状态返回给 AI 辅助决策：

```csharp
toolRegister.AddSyncTool("GetEditorState",
    "获取编辑器当前状态：选中对象、场景名、Build Target",
    null,
    (args) =>
    {
        string sel = UnityEditor.Selection.activeGameObject?.name ?? "（无选中）";
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        string platform = UnityEditor.EditorUserBuildSettings.activeBuildTarget.ToString();
        return $"场景: {scene.name}\n选中: {sel}\n平台: {platform}";
    });
```

---

### 场景 10：一个类注册多个工具

```csharp
using UnityEditorAIAssistant.Tools;

public class UtilityTools : IToolProvider
{
    public void RegisterTools(ToolRegister toolRegister)
    {
        toolRegister.AddSyncTool("GetUnityVersion", "获取 Unity 版本号", null,
            (args) => $"Unity {UnityEngine.Application.unityVersion}");

        toolRegister.AddSyncTool("GetTimeScale", "获取当前时间缩放", null,
            (args) => $"Time.timeScale = {UnityEngine.Time.timeScale}");

        toolRegister.AddSyncTool("GetEditorState", "获取编辑器状态", null,
            (args) =>
            {
                string platform = UnityEditor.EditorUserBuildSettings
                    .activeBuildTarget.ToString();
                var scene = UnityEngine.SceneManagement
                    .SceneManager.GetActiveScene();
                return $"场景: {scene.name} | 平台: {platform}";
            });
    }
}
```

---

### 注意事项

1. **namespace 随意** — 工具类不需要特定 namespace，`IToolProvider` 的引用路径是 `UnityEditorAIAssistant.Tools`
2. **文件位置随意** — `Assets/Editor/` 下任意位置都可以被 TypeCache 发现
3. **参数定义与实际解析要一致** — `Number` 在 JSON 中可能变成 `long` 或 `double`，用 `Convert.ToSingle` / `Convert.ToInt32` 安全转换
4. **同步工具不要做网络请求** — 阻塞主线程会导致 Unity Editor 卡住
5. **修改资源要标记刷新** — 往 `Assets/` 写了文件后调用 `AssetTool.AssetModificationTracker.MarkAssetModified()`
6. **description 决定 AI 会不会用它** — 写清楚什么场景调用、参数含义
7. **返回值会被 LLM 消费** — 返回有用信息让 AI 做后续决策，失败返回原因而不是抛出异常
8. **`required` 遗漏导致 AI 不传参** — 必填参数一定要加 `required`，否则 AI 可能选择性忽略
9. **JSON 参数解析参考：**

```csharp
// 通用解析（值可能是 long/double/string/JArray/JObject）
var d = JsonConvert.DeserializeObject<Dictionary<string, object>>(args);
float f = System.Convert.ToSingle(d["key"]);
int i = System.Convert.ToInt32(d["key"]);
string s = d["key"].ToString();
bool b = (bool)d["key"];

// 数组（JArray）
var items = (Newtonsoft.Json.Linq.JArray)d["names"];
foreach (var item in items) { string name = item.ToString(); }

// 嵌套对象（JObject）
var pos = (Newtonsoft.Json.Linq.JObject)d["position"];
float x = (float)pos["x"];
```

---

### 参数构造速查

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
// 嵌套对象（含必填子字段）
new ToolProperty(ToolType.Object, "颜色",
    properties: new Dictionary<string, ToolProperty> {
        {"r", new ToolProperty(ToolType.Number, "红 0-1")},
        {"g", new ToolProperty(ToolType.Number, "绿 0-1")},
        {"b", new ToolProperty(ToolType.Number, "蓝 0-1")},
    },
    required: new[] { "r", "g", "b" })
// 无参数：null
```

---

*Made with ❤️ by evilAI · MIT License*
