# UnityEditorAIAssistant 🧠🎮

**Unity编辑器AI助手** — 在 Unity Editor 中集成大语言模型（LLM）的智能对话插件，支持工具调用（Tool Calling），让 AI 能直接操作编辑器。

---

## ✨ 特性

- 🤖 **接入 LLM API** — 支持任何 OpenAI 兼容的 API（DeepSeek、OpenAI、通义千问等）
- 🛠️ **工具调用（Function Calling）** — AI 可以调用注册好的 Unity 编辑器函数，直接操作场景、物体等
- 💬 **对话式交互** — 内置聊天窗口，支持多轮对话
- 🧠 **思考过程显示** — 支持显示模型的 reasoning/thinking 过程（如 DeepSeek R1）
- 🎨 **Markdown 渲染** — 代码块、加粗、列表等自动着色显示
- 🔌 **可扩展工具系统** — 通过 `ToolRegister` 轻松注册新的编辑器工具

---

## 🚀 快速开始

### 1. 导入项目

将 `LLMEditorAssistant.cs`、`LLMDataTypes.cs`、`LLMNetworkClient.cs` 以及 `Tool/` 目录放入你的 Unity 项目 `Assets/Editor/` 文件夹中。

需要依赖：
- **Newtonsoft.Json** (com.unity.nuget.newtonsoft-json) — 通过 Package Manager 安装

### 2. 打开窗口

在 Unity 顶部菜单栏点击 **Tools → AI 游戏开发助手** 打开对话窗口。

### 3. 配置 API

在窗口顶部填写以下信息：

| 字段 | 说明 | 默认值 |
|------|------|--------|
| **API URL** | LLM 接口地址 | `https://api.deepseek.com/v1/chat/completions` |
| **API Key** | 你的 API 密钥 | （留空） |
| **模型名称** | 使用的模型名 | `deepseek-v4-flash` |
| **启用思考过程** | 是否显示模型推理过程 | ✅ 开启 |
| **思考强度** | low / medium / high | high |
| **最大工具调用次数** | 单轮最多可工具调用次数 | 10 |

> 💡 想用别的模型？切换 API URL 和模型名即可，比如 OpenAI 的 `https://api.openai.com/v1/chat/completions` + `gpt-4o`。

### 4. 开始对话

在输入框中输入你的需求，点击 **「发送 (Send)」**，AI 就会开始思考并执行操作～

---

## 🛠️ 工具系统

### 注册工具

```csharp
// 同步工具（简单操作）
ToolRegister.AddSyncTool(
    toolName: "create_cube",
    description: "在场景中创建一个立方体",
    parameters: new {
        type = "object",
        properties = new {
            position = new { type = "string", description = "位置坐标，格式 'x,y,z'" },
            name = new { type = "string", description = "物体名称" }
        },
        required = new[] { "name" }
    },
    function: (args) => {
        // 解析 args (JSON 字符串) 并执行 Unity API
        return "立方体已创建";
    }
);

// 异步工具（耗时操作、网络请求等）
ToolRegister.AddAsyncTool(
    toolName: "generate_texture",
    description: "生成一张纹理贴图",
    parameters: ...,
    function: async (args) => {
        // 异步操作
        return "纹理已生成";
    }
);
```

### 内置工具

> ⚠️ 当前版本仅包含工具注册中心骨架（`ToolRegister.cs`），尚未注册具体工具。  
> 你可以根据自己的需要注册想要的编辑器操作，例如：
>
> - `create_object` — 创建 GameObject
> - `modify_component` — 修改组件属性
> - `set_material` — 设置材质
> - `run_menu_item` — 执行编辑器菜单项
> - `search_assets` — 搜索资源

---

## 📁 项目结构

```
├── LLMEditorAssistant.cs     # 主窗口：UI 渲染、消息管理、工具调度
├── LLMDataTypes.cs           # 数据模型：Message、Tool、LLMResponse 等
├── LLMNetworkClient.cs       # 网络层：HTTP 请求封装（复用 HttpClient）
├── Tool/
│   └── ToolRegister.cs       # 工具注册中心（注册/收集所有工具函数）
├── README.md
└── LICENSE
```

### 核心流程

```
用户输入 → LLMEditorAssistant.SendMessageToLLM()
             ↓
       构建请求 → LLMNetworkClient.SendChatRequestAsync()
             ↓
       LLM 返回响应（含工具调用请求）
             ↓
       执行工具函数 → ExecuteToolCallAsync()
             ↓
       将工具结果回传给 LLM → 递归调用 GetLLMResponseAsync()
             ↓
       LLM 返回最终回复 → 显示在聊天窗口
```

---

## ⚙️ 配置持久化

窗口关闭时会自动保存以下设置到 `EditorPrefs`：

| Key | 对应字段 |
|-----|----------|
| `LLM_API_URL` | API 地址 |
| `LLM_API_KEY` | API 密钥 |
| `LLM_MODEL_NAME` | 模型名称 |
| `LLM_ENABLE_THINKING` | 启用思考 |
| `LLM_REASONING_EFFORT` | 思考强度 |
| `LLM_MAX_TOOL_CALL_TIMES` | 最大工具调用次数 |

---

## 📌 注意事项

- 需要在 **Unity Editor** 环境下运行（依赖 `UnityEditor` 命名空间）
- 需要网络连接以访问 LLM API
- API Key 请妥善保管，不要提交到版本控制
- 建议将 API Key 配置通过环境变量或外部配置文件注入，避免硬编码

---

## 📄 License

MIT
