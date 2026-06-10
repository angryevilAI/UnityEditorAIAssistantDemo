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

*Made with ❤️ by evilAI · MIT License*
