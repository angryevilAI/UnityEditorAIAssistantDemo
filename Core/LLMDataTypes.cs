using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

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
        public bool EnableImageInput = false;
        public bool EnableWebSearch  = false;
        public ReasoningEffort ReasoningEffort = ReasoningEffort.High;
        public string[] stopSequences = new string[0];
        public int MaxToolCallTimes = 10;
        public int ContextLength = 128000;  // 模型最大上下文长度（默认128K）
    }

    public enum APIFormat { ChatCompletions, Responses };

    /// <summary>
    /// 思考强度，影响 LLM 在 reasoning 阶段投入的计算量。
    /// </summary>
    public enum ReasoningEffort { Low, Medium, High, XHigh, Max }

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
    /// </summary>
    [Serializable]
    public class ToolProperty
    {
        public string type;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string description;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public ToolProperty items;
        [JsonProperty("enum", NullValueHandling = NullValueHandling.Ignore)]
        public string[] @enum;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Dictionary<string, ToolProperty> properties;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string[] required;

        public ToolProperty() { }

        public ToolProperty(ToolType type, string description)
            : this(type, description, null, null, null) { }

        public ToolProperty(ToolType type, string description, ToolProperty items)
            : this(type, description, null, items, null) { }

        public ToolProperty(ToolType type, string description, string[] enumValues = null, ToolProperty items = null, Dictionary<string, ToolProperty> properties = null, string[] required = null)
        {
            this.type = type.ToString().ToLower();
            this.description = description;
            this.items = items;
            this.@enum = enumValues;
            this.properties = properties;
            this.required = required;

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
        public string role;
        public object content; //为了支持向模型发送图片，选择用object而不是string。
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string reasoning_content;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Tool_Call[] tool_calls;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string tool_call_id;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string name;
    }

    [Serializable]
    public class Tool_Call
    {
        public int index;
        public string id;
        public string type;
        public ResponsesFunction function;
    }

    [Serializable]
    public class ResponsesFunction
    {
        public string name;
        public string arguments;
    }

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

    [Serializable]
    public class Thinking
    {
        public string type;
    }

    [Serializable]
    public class Tool
    {
        public string type = "function";
        public RequestFunction function;
    }

    [Serializable]
    public class RequestFunction
    {
        public string description;
        public string name;
        public object parameters;
    }

    [Serializable]
    public class Choice
    {
        public string finish_reason;
        public int index;
        public Message message;
    }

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

    /// <summary>
    /// Token 用量统计信息。
    /// </summary>
    [Serializable]
    public class Usage
    {
        public int completion_tokens;
        public int prompt_tokens;
        public int prompt_cache_hit_tokens;
        public int prompt_cache_miss_tokens;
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

    [Serializable]
    public class ResponsesAPIFormatContentPart
    {
        public string type;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string text;
    }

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
