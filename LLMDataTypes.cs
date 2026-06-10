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

        public ToolProperty() { }
        public ToolProperty(ToolType type, string description) : this(type, description, null, null, null) { }
        public ToolProperty(ToolType type, string description, ToolProperty items) : this(type, description, null, items, null) { }
        public ToolProperty(ToolType type, string description, string[] enumValues = null, ToolProperty items = null, Dictionary<string, ToolProperty> properties = null)
        {
            this.type = type.ToString().ToLower();
            this.description = description;
            this.items = items;
            this.@enum = enumValues;
            this.properties = properties;

            if (type == ToolType.Array && items == null)
                throw new ArgumentException($"数组类型必须传入 items。");
            if (type == ToolType.Object && properties == null)
                throw new ArgumentException($"对象类型必须传入 properties。");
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
