using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace UnityEditorAIAssistant
{
    /// <summary>
    /// LLM 配置信息，包含 API 地址、密钥、模型名称及功能开关等。
    /// </summary>
    [Serializable]
    public class LLMConfig
    {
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

        /// <summary>
        /// 消息内容：文字 + 图片。
        /// 旧版本这里是 object，运行时会分别以 string / List&lt;object&gt; / JArray 三种形态出现，
        /// 导致每个消费点都要自己做类型判断；现在统一为 MessageContent，
        /// 新旧 JSON 形态的读写交给 MessageContentConverter，磁盘格式与旧版保持一致。
        /// </summary>
        [JsonConverter(typeof(MessageContentConverter))]
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public MessageContent content;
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
        public FunctionCall function;
    }

    /// <summary>
    /// Chat Completions 的 tool_call.function 结构：模型请求调用的函数名与参数。
    /// 命名历史遗留：早期曾叫 ResponsesFunction；JSON 字段名不受类名影响，历史文件与请求体均不受影响。
    /// </summary>
    [Serializable]
    public class FunctionCall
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

    /// <summary>
    /// 单张图片：以 base64 保存在消息内容里，序列化时再拼成 data URI。
    /// </summary>
    [Serializable]
    public class MessageImage
    {
        public string Base64;
        public string MimeType = "image/png";
        // detail 取值：low(压到 512x512，省 token) / high / original / auto(保留原图，由服务端策略决定)
        public string Detail = "auto";
        public string FileName;

        /// <summary>
        /// 拼成 data URI（OpenAI 兼容接口传图的通用形式：data:image/png;base64,xxxx）。
        /// 只在真正发请求或写历史时才拼接，避免在内存里反复保存这段前缀。
        /// </summary>
        public string ToDataUrl()
        {
            string mimeType = string.IsNullOrEmpty(MimeType) ? "image/png" : MimeType;
            return "data:" + mimeType + ";base64," + Base64;
        }

        /// <summary>
        /// 从 data URI 还原成图片对象；无法解析时返回 null。
        /// </summary>
        public static MessageImage FromDataUrl(string dataUrl, string detail)
        {
            if (string.IsNullOrEmpty(dataUrl)) return null;

            int commaIndex = dataUrl.IndexOf(',');
            if (commaIndex < 0) return null;

            string header = dataUrl.Substring(0, commaIndex);
            string base64 = dataUrl.Substring(commaIndex + 1);

            string mimeType = "image/png";
            if (header.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                string meta = header.Substring(5);
                int semicolon = meta.IndexOf(';');
                string parsed = semicolon >= 0 ? meta.Substring(0, semicolon) : meta;
                if (!string.IsNullOrEmpty(parsed)) mimeType = parsed;
            }

            return new MessageImage
            {
                Base64 = base64,
                MimeType = mimeType,
                Detail = string.IsNullOrEmpty(detail) ? "auto" : detail
            };
        }
    }

    /// <summary>
    /// 消息内容：文字 + 图片。序列化形态由 MessageContentConverter 负责：
    /// 纯文字写回字符串，含图片时写为多模态 part 数组（与旧版文件格式保持一致）。
    /// </summary>
    [Serializable]
    public class MessageContent
    {
        public string Text;
        public List<MessageImage> Images = new List<MessageImage>();

        public bool HasImages => Images != null && Images.Count > 0;

        public MessageContent() { }

        public MessageContent(string text)
        {
            Text = text;
        }

        /// <summary>
        /// 返回去除图片后的内容；本来就没有图片时返回自身（避免无意义的分配）。
        /// 用于「未开启支持图片输入」时剥离图片：返回新实例、不修改原对象，
        /// 因此本地对话历史里的图片不会被破坏。
        /// </summary>
        public MessageContent WithoutImages()
        {
            return HasImages ? new MessageContent(Text) : this;
        }

        /// <summary>方便由字符串构造（仅提供这个方向，读取请显式访问 Text，避免隐式丢掉图片）。</summary>
        public static implicit operator MessageContent(string text)
        {
            return text == null ? null : new MessageContent(text);
        }
    }

    /// <summary>
    /// MessageContent 的 JSON 读写。
    /// 读：兼容字符串、ChatCompletions 的 part 数组（text / image_url）以及 Responses 的 part 数组（input_text / input_image）；
    /// 写：纯文字输出字符串，含图片输出 part 数组。
    /// </summary>
    public class MessageContentConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(MessageContent);
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return null;

            if (reader.TokenType == JsonToken.String)
                return new MessageContent((string)reader.Value);

            if (reader.TokenType == JsonToken.StartArray)
            {
                MessageContent content = new MessageContent();
                foreach (var token in JArray.Load(reader))
                {
                    if (token is JObject part) ApplyPart(content, part);
                }
                return content;
            }

            if (reader.TokenType == JsonToken.StartObject)
            {
                MessageContent content = new MessageContent();
                ApplyPart(content, JObject.Load(reader));
                return content;
            }

            return null;
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            MessageContent content = value as MessageContent;
            if (content == null)
            {
                writer.WriteNull();
                return;
            }

            // 纯文字：输出普通字符串。
            // 不输出 [{"type":"text",...}] 数组有两个原因：部分网关对 content 数组的校验反而更严；
            // 且这样写出的历史文件与旧版本完全一致，老版本插件也能读。
            if (!content.HasImages)
            {
                writer.WriteValue(content.Text ?? string.Empty);
                return;
            }

            // 含图片：输出多模态 part 数组（Chat Completions 的格式，也是本地历史的存储格式）
            writer.WriteStartArray();

            if (!string.IsNullOrEmpty(content.Text))
            {
                writer.WriteStartObject();
                writer.WritePropertyName("type");
                writer.WriteValue("text");
                writer.WritePropertyName("text");
                writer.WriteValue(content.Text);
                writer.WriteEndObject();
            }

            foreach (var image in content.Images)
            {
                if (image == null) continue;

                writer.WriteStartObject();
                writer.WritePropertyName("type");
                writer.WriteValue("image_url");
                writer.WritePropertyName("image_url");
                writer.WriteStartObject();
                writer.WritePropertyName("url");
                writer.WriteValue(image.ToDataUrl());
                writer.WritePropertyName("detail");
                writer.WriteValue(string.IsNullOrEmpty(image.Detail) ? "auto" : image.Detail);
                writer.WriteEndObject();
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        /// <summary>解析单个 part，同时兼容 ChatCompletions 与 Responses 的命名。</summary>
        private static void ApplyPart(MessageContent content, JObject part)
        {
            string type = part["type"]?.ToString();

            // 图片 part：ChatCompletions 叫 image_url，Responses 叫 input_image
            if (type == "image_url" || type == "input_image")
            {
                JToken imageToken = part["image_url"];
                string url;
                string detail;

                if (imageToken is JObject imageObject)
                {
                    // ChatCompletions：image_url 是 { url, detail } 对象
                    url = imageObject["url"]?.ToString();
                    detail = imageObject["detail"]?.ToString();
                }
                else
                {
                    // Responses：input_image 直接把 url 放在 image_url 上（字符串），detail 与它平级
                    url = imageToken?.ToString();
                    detail = part["detail"]?.ToString();
                }

                MessageImage image = MessageImage.FromDataUrl(url, detail);
                if (image != null) content.Images.Add(image);
                return;
            }

            // 文字 part：两种格式的字段名都是 text，因此统一处理；出现多个文字 part 时直接拼接
            string text = part["text"]?.ToString();
            if (string.IsNullOrEmpty(text)) return;

            content.Text = string.IsNullOrEmpty(content.Text) ? text : content.Text + text;
        }
    }
}
