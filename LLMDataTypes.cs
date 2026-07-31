using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace UnityEditorAIAssistant
{
    /// <summary>
    /// LLM 配置信息，包含 API 地址、密钥、模型名称及功能开关等。
    /// </summary>
    [Serializable]
    public class LLMConfig
    {
        public APIFormat ApiFormat = APIFormat.ChatCompletions;
        public string ApiUrl = "https://api.deepseek.com/v1/chat/completions";
        public string ApiKey = "";
        public string ModelName = "deepseek-v4-flash";
        public bool EnableStream = true;
        public bool EnableThinking = true;
        public ReasoningEffort ReasoningEffort = ReasoningEffort.High;
        public string[] stopSequences = new string[0];
        public int MaxToolCallTimes = 10;
        public int ContextLength = 128000;  // 模型最大上下文长度（默认128K）
    }

    public enum APIFormat {ChatCompletions,Responses};

    /// <summary>
    /// 思考强度，影响 LLM 在 reasoning 阶段投入的计算量。
    /// </summary>
    public enum ReasoningEffort { Low, Medium, High, XHigh ,Max}

    /// <summary>
    /// 工具参数支持的基础数据类型枚举。
    /// </summary>
    public enum ToolType { String, Number, Integer, Boolean, Array, Object }

    /// <summary>
    /// 工具调用的参数 JSON Schema 顶层结构，固定为 object 类型。
    /// </summary>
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

    /// <summary>
    /// 对话消息，包含角色、内容、思考过程、工具调用等字段。
    /// </summary>
    [Serializable]
    public class Message
    {
        /// <summary>消息角色（user / assistant / system / tool）</summary>
        public string role;
        /// <summary>消息文本内容</summary>
        public string content;
        /// <summary>模型的思考过程内容（仅 assistant 角色可能有）</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string reasoning_content;
        /// <summary>模型发起的工具调用列表（仅 assistant 角色可能有）</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Tool_Call[] tool_calls;
        /// <summary>工具消息中关联的 tool_call 唯一标识</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string tool_call_id;
        /// <summary>工具消息中对应的函数名称</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string name;
    }

    /// <summary>
    /// 工具调用信息，包含索引、ID、类型及函数调用详情。
    /// </summary>
    [Serializable]
    public class Tool_Call
    {
        /// <summary>流式分块中的索引，用于合并同一次调用的多个分片</summary>
        public int index;
        /// <summary>工具调用唯一标识</summary>
        public string id;
        /// <summary>工具调用类型（通常为 "function"）</summary>
        public string type;
        /// <summary>调用的函数信息</summary>
        public ResponsesFunction function;
    }

    /// <summary>
    /// 工具调用的函数信息，包含函数名和 JSON 格式的参数。
    /// </summary>
    [Serializable]
    public class ResponsesFunction
    {
        /// <summary>函数名称</summary>
        public string name;
        /// <summary>JSON 字符串格式的函数参数</summary>
        public string arguments;
    }

    /// <summary>
    /// 向 LLM API 发送的请求体数据结构。
    /// </summary>
    [Serializable]
    public class LLMRequest
    {
        /// <summary>对话消息列表</summary>
        public Message[] messages;
        /// <summary>模型名称</summary>
        public string model;
        /// <summary>思考过程配置（启用/禁用）</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Thinking thinking;
        /// <summary>思考过程中的努力程度</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string reasoning_effort;
        /// <summary>可用的工具定义列表</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Tool[] tools;
        /// <summary>停止序列列表</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string[] stop;
        /// <summary>是否启用流式输出</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool stream;
    }

    /// <summary>
    /// 思考过程配置，控制 LLM 是否输出 reasoning_content。
    /// </summary>
    [Serializable]
    public class Thinking
    {
        /// <summary>"enabled" 或 "disabled"</summary>
        public string type;
    }

    /// <summary>
    /// 工具定义，描述一个可供 LLM 调用的函数。
    /// </summary>
    [Serializable]
    public class Tool
    {
        /// <summary>固定为 "function"</summary>
        public string type = "function";
        /// <summary>函数的元信息（名称、描述、参数 Schema）</summary>
        public RequestFunction function;
    }

    /// <summary>
    /// 请求中的函数元信息，供 LLM 理解工具用途与参数格式。
    /// </summary>
    [Serializable]
    public class RequestFunction
    {
        /// <summary>函数功能描述</summary>
        public string description;
        /// <summary>函数名称</summary>
        public string name;
        /// <summary>参数 JSON Schema 对象</summary>
        public object parameters;
    }

    /// <summary>
    /// 响应中的候选结果，包含结束原因和生成的消息。
    /// </summary>
    [Serializable]
    public class Choice
    {
        /// <summary>结束原因（stop / tool_calls / length 等）</summary>
        public string finish_reason;
        /// <summary>候选结果索引</summary>
        public int index;
        /// <summary>生成的消息内容</summary>
        public Message message;
    }

    /// <summary>
    /// LLM API 返回的完整响应（非流式）。
    /// </summary>
    [Serializable]
    public class LLMResponse
    {
        /// <summary>请求的唯一标识</summary>
        public string id;
        /// <summary>候选结果数组</summary>
        public Choice[] choices;
        /// <summary>创建时间戳</summary>
        public int created;
        /// <summary>使用的模型名称</summary>
        public string model;
        /// <summary>系统指纹</summary>
        public string system_fingerprint;
        /// <summary>对象类型（通常为 "chat.completion"）</summary>
        public string @object;
        /// <summary>Token 用量统计</summary>
        public Usage usage;
    }

    /// <summary>
    /// 流式响应中的单个 SSE chunk 数据结构。
    /// </summary>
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

    /// <summary>
    /// 流式响应中的单个候选结果，包含增量差异和结束原因。
    /// </summary>
    [Serializable]
    public class StreamChoice
    {
        /// <summary>本次增量数据</summary>
        public Delta delta;
        /// <summary>结束原因（可能为空）</summary>
        public string finish_reason;
        /// <summary>候选结果索引</summary>
        public int index;

    }

    /// <summary>
    /// 流式响应中的增量差异部分，包含内容或工具调用片段。
    /// </summary>
    [Serializable]
    public class Delta
    {
        /// <summary>本次增加的文本内容</summary>
        public string content;
        /// <summary>本次增加的思考过程内容</summary>
        public string reasoning_content;
        /// <summary>角色（一般仅在首 chunk 出现）</summary>
        public string role;
        /// <summary>本次增加的 tool_call 片段</summary>
        public Tool_Call[] tool_calls;
    }

    /// <summary>
    /// Token 用量统计信息。
    /// </summary>
    [Serializable]
    public class Usage
    {
        /// <summary>生成的 Token 数</summary>
        public int completion_tokens;
        /// <summary>提示词的 Token 数</summary>
        public int prompt_tokens;
        /// <summary>缓存命中的 Token 数</summary>
        public int prompt_cache_hit_tokens;
        /// <summary>缓存未命中的 Token 数</summary>
        public int prompt_cache_miss_tokens;
        /// <summary>总 Token 数</summary>
        public int total_tokens;
    }

    [Serializable]
    public class ResponsesAPIFormatRequest
    {
        public string model;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public object input;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string instructions;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ResponsesAPIFormatReasoning reasoning;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? max_output_tokens;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool? stream;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public float? temperature;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public float? top_p;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public object text;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ResponsesAPIFormatTool[] tools;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public object tool_choice;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? top_logprobs;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string user;
    }
    [Serializable]
    public class ResponsesAPIFormatInputItem
    {
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string type;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string role;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string content;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string call_id;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string name;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string arguments;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string output;


    }
    [Serializable]
    public class ResponsesAPIFormatReasoning
    {
        public string effort;
    }
    [Serializable]
    public class ResponsesAPIFormatTool
    {
        public string type;
        public string name;
        public string description;
        public object parameters;
    }

    // ============ Responses API 响应相关类型 ============

    /// <summary>
    /// Responses API 完整响应体。
    /// </summary>
    [Serializable]
    public class ResponsesAPIFormatResponse
    {
        public string id;
        [JsonProperty("object")]
        public string @object;
        public long created_at;
        public string status;
        public string model;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ResponsesAPIFormatOutputItem[] output;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ResponsesAPIFormatUsage usage;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ResponsesAPIFormatError error;
    }

    /// <summary>
    /// Responses API 输出项（message / function_call / reasoning / function_call_output）。
    /// </summary>
    [Serializable]
    public class ResponsesAPIFormatOutputItem
    {
        public string type;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string id;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string status;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string role;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public object content;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string call_id;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string name;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string arguments;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public object summary;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string output;
    }

    /// <summary>
    /// Responses API 内容块（input_text / output_text / reasoning_text / summary_text）。
    /// </summary>
    [Serializable]
    public class ResponsesAPIFormatContentPart
    {
        public string type;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string text;
    }

    /// <summary>
    /// Responses API 的 Token 用量统计。
    /// </summary>
    [Serializable]
    public class ResponsesAPIFormatUsage
    {
        public int input_tokens;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ResponsesAPIFormatInputTokensDetails input_tokens_details;
        public int output_tokens;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ResponsesAPIFormatOutputTokensDetails output_tokens_details;
        public int total_tokens;
    }

    [Serializable]
    public class ResponsesAPIFormatInputTokensDetails
    {
        public int cached_tokens;
    }

    [Serializable]
    public class ResponsesAPIFormatOutputTokensDetails
    {
        public int reasoning_tokens;
    }

    /// <summary>
    /// Responses API 错误信息。
    /// </summary>
    [Serializable]
    public class ResponsesAPIFormatError
    {
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string code;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string message;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string type;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public object param;
    }

    /// <summary>
    /// Responses API 流式 SSE 事件（data: {...} 反序列化目标）。
    /// </summary>
    [Serializable]
    public class ResponsesAPIFormatStreamEvent
    {
        public string type;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string delta;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int output_index;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string item_id;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string sequence_number;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ResponsesAPIFormatOutputItem output;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ResponsesAPIFormatResponse response;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string code;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string message;
    }

}