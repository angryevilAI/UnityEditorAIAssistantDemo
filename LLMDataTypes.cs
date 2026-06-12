using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace UnityEditorAIAssistant
{
    [Serializable]
    public class LLMConfig
    {
        public string ApiUrl = "https://api.deepseek.com/v1/chat/completions";
        public string ApiKey = "";
        public string ModelName = "deepseek-v4-flash";
        public bool EnableStream = true;
        public bool EnableThinking = true;
        public ReasoningEffort ReasoningEffort = ReasoningEffort.High;
        public string[] stopSequences = new string[0];
        public int MaxToolCallTimes = 10;
        public int ContextLength = 128000;  // 模型最大上下文长度（默认 DeepSeek 128K）
    }
    public enum ReasoningEffort { Low, Medium, High, XHigh }

    public enum ToolType { String, Number, Integer, Boolean, Array, Object }

    [Serializable]
    public class ToolArguments
    {
        public string type = "object";
        public Dictionary<string, ToolProperty> properties = new Dictionary<string, ToolProperty>();
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string[] required;
    }


    /// <summary>
    /// 定义 AI 工具调用（Tool Calling）中参数的 JSON Schema 结构。
    /// 用于向大语言模型（LLM）精确描述工具的输入参数格式、类型及约束条件。
    /// </summary>
    [Serializable]
    public class ToolProperty
    {
        /// <summary>
        /// 参数的基础数据类型。
        /// 标准值通常为：string, number, integer, boolean, array, object。
        /// </summary>
        public string type;

        /// <summary>
        /// 【核心提示词】对该参数的详细描述。
        /// 大模型完全依赖此描述来理解该参数的用途，建议在此处写明默认值、格式要求或强烈警告。
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string description;

        /// <summary>
        /// 数组元素的类型定义。
        /// 仅当 <see cref="type"/> 为 "array" 时有效且必填。
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ToolProperty items;

        /// <summary>
        /// 可选的枚举值列表。
        /// 提供后，大模型生成的该参数值将被严格限制在这些给定的字符串中。
        /// </summary>
        [JsonProperty("enum", NullValueHandling = NullValueHandling.Ignore)]
        public string[] @enum;

        /// <summary>
        /// 嵌套对象的属性字典。
        /// 仅当 <see cref="type"/> 为 "object" 时有效且必填。Key 为属性名，Value 为属性定义。
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Dictionary<string, ToolProperty> properties;

        /// <summary>
        /// 必填参数的 Key 列表。
        /// 仅当 <see cref="type"/> 为 "object" 时有效。强制要求大模型必须提供这些字段，不可遗漏。
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string[] required;

        /// <summary>
        /// 默认空构造函数，用于 JSON 反序列化。
        /// </summary>
        public ToolProperty() { }

        /// <summary>
        /// 构建一个基础类型（如 string, number, boolean）的参数定义。
        /// </summary>
        /// <param name="type">数据类型</param>
        /// <param name="description">参数的详细说明和约束</param>
        public ToolProperty(ToolType type, string description)
            : this(type, description, null, null, null) { }

        /// <summary>
        /// 构建一个数组类型（array）的参数定义。
        /// </summary>
        /// <param name="type">必须为 ToolType.Array</param>
        /// <param name="description">数组的整体说明</param>
        /// <param name="items">数组内部每个元素的类型定义</param>
        public ToolProperty(ToolType type, string description, ToolProperty items)
            : this(type, description, null, items, null) { }

        /// <summary>
        /// 构建一个全功能、高度定制化的参数定义（通常用于 Object 或带 Enum 的基础类型）。
        /// </summary>
        /// <param name="type">数据类型</param>
        /// <param name="description">参数说明</param>
        /// <param name="enumValues">限定的枚举值列表（可选）</param>
        /// <param name="items">数组元素定义（可选）</param>
        /// <param name="properties">对象内部的子属性定义（可选）</param>
        /// <param name="required">对象内部的必填字段列表（可选）</param>
        /// <exception cref="ArgumentException">当类型与传入参数不匹配时抛出防呆报错</exception>
        public ToolProperty(ToolType type, string description, string[] enumValues = null, ToolProperty items = null, Dictionary<string, ToolProperty> properties = null, string[] required = null)
        {
            this.type = type.ToString().ToLower();
            this.description = description;
            this.items = items;
            this.@enum = enumValues;
            this.properties = properties;
            this.required = required;

            // --- 架构级防呆校验 ---
            if (type == ToolType.Array && items == null)
                throw new ArgumentException("构建 Array 类型的 ToolProperty 时，必须传入 items 参数！");

            if (type == ToolType.Object && properties == null)
                throw new ArgumentException("构建 Object 类型的 ToolProperty 时，必须传入 properties 参数！");

            if (type != ToolType.Object && required != null)
                throw new ArgumentException($"required 字段仅对 Object 类型有效。当前类型为 {type}，不可设置 required！");
        }
    }

    [Serializable]
    public class Message
    {
        public string role;
        public string content;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string reasoning_content;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Tool_Call[] tool_calls;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string tool_call_id;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string name;
    }

    [Serializable] public class Tool_Call { public int index; public string id; public string type; public ResponsesFunction function; }
    [Serializable] public class ResponsesFunction { public string name; public string arguments; }
    [Serializable]
    public class LLMRequest
    {
        public Message[] messages;
        public string model;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Thinking thinking;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string reasoning_effort;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Tool[] tools;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string[] stop;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool stream;
    }
    [Serializable] public class Thinking { public string type; }
    [Serializable] public class Tool { public string type = "function"; public RequestFunction function; }
    [Serializable] public class RequestFunction { public string description; public string name; public object parameters; }
    [Serializable] public class Choice { public string finish_reason; public int index; public Message message; }
    [Serializable]
    public class LLMResponse
    {
        public string id;
        public Choice[] choices;
        public int created;
        public string model;
        public string system_fingerprint;
        public string @object;
        public Usage usage;
    }
    [Serializable]
    public class LLMStreamResponse
    {
        public string id;
        public StreamChoice[] choices;
        public int created;
        public string model;
        public string system_fingerprint;
        public string @object;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Usage usage;
    }
    [Serializable]
    public class StreamChoice
    {
        public Delta delta;
        public string finish_reason;
        public int index;

    }
    [Serializable]
    public class Delta
    {
        public string content;
        public string reasoning_content;
        public string role;
        public Tool_Call[] tool_calls;
    }
    [Serializable]
    public class Usage
    {
        public int completion_tokens;
        public int prompt_tokens;
        public int prompt_cache_hit_tokens;
        public int prompt_cache_miss_tokens;
        public int total_tokens;
    }

}
