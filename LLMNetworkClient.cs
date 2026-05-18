using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace UnityEditorAIAssistant
{
    public static class LLMNetworkClient
    {
        // 复用 HttpClient 以避免端口耗尽和提升性能
        private static readonly HttpClient httpClient = new HttpClient();

        /// <summary>
        /// 发送对话请求到 LLM API
        /// </summary>
        public static async Task<LLMResponse> SendChatRequestAsync(
            string apiUrl,
            string apiKey,
            Message[] messages,
            string modelName,
            bool enableThinking,
            string reasoningEffort,
            Tool[] tools = null,
            string[] stopSequences = null)
        {
            foreach (var msg in messages)
            {
                if (msg.reasoning_content == "") msg.reasoning_content = null;
                if (msg.tool_call_id == "") msg.tool_call_id = null;
                if (msg.name == "") msg.name = null;
                if (msg.tool_calls != null && msg.tool_calls.Length == 0)
                {
                    msg.tool_calls = null;
                }
            }
            // 1. 组装请求数据
            LLMRequest request = new LLMRequest
            {
                messages = messages,
                model = modelName,
                thinking = new Thinking { type = enableThinking ? "enabled" : "disabled" },
                reasoning_effort = reasoningEffort,
                tools = tools != null && tools.Length > 0 ? tools : null,
                stop = stopSequences != null && stopSequences.Length > 0 ? stopSequences : null
            };

            string jsonData = JsonConvert.SerializeObject(request, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

            // 2. 发送 HTTP POST 请求
            using (var requestMessage = new HttpRequestMessage(HttpMethod.Post, apiUrl))
            {
                requestMessage.Headers.Add("Authorization", "Bearer " + apiKey);
                requestMessage.Content = new StringContent(jsonData, Encoding.UTF8, "application/json");

                HttpResponseMessage httpResponse = await httpClient.SendAsync(requestMessage);
                string jsonResponse = await httpResponse.Content.ReadAsStringAsync();

                // 3. 错误处理
                if (!httpResponse.IsSuccessStatusCode)
                {
                    // 如果失败，直接抛出异常，由上层调用者捕获并更新 UI
                    throw new Exception($"HTTP 请求失败: {httpResponse.StatusCode}\n详情: {jsonResponse}");
                }

                // 4. 成功则反序列化为对象并返回
                return JsonConvert.DeserializeObject<LLMResponse>(jsonResponse);
            }
        }
    }
}
