using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Threading;
using System.IO;
using System.Collections.Generic;

namespace UnityEditorAIAssistant
{
    /// <summary>
    /// LLM 网络客户端，负责向大语言模型 API 发送 HTTP 请求并处理响应。
    /// 支持普通（一次性）和流式（Server-Sent Events）两种响应模式。
    /// </summary>
    public static class LLMNetworkClient
    {
        // 全局复用的 HttpClient 实例，避免套接字资源耗尽
        private static readonly HttpClient httpClient = new HttpClient();

        /// <summary>
        /// 向 LLM API 发送聊天补全请求，并返回解析后的响应。
        /// </summary>
        /// <param name="apiUrl">API 端点地址</param>
        /// <param name="apiKey">API 密钥（Bearer Token）</param>
        /// <param name="messages">消息数组（已包含系统消息）</param>
        /// <param name="modelName">模型名称</param>
        /// <param name="enableThinking">是否启用思考过程（reasoning）</param>
        /// <param name="enableStream">是否启用流式输出</param>
        /// <param name="reasoningEffort">思考过程的努力程度（low/medium/high）</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <param name="tools">可用的工具定义列表（可选）</param>
        /// <param name="stopSequences">停止序列列表（可选）</param>
        /// <param name="onStreamDelta">流式模式下每收到一个增量块时的回调（可选），参数为 (内容增量, 思考过程增量)</param>
        /// <returns>解析后的 LLM 响应对象</returns>
        public static async Task<LLMResponse> SendChatRequestAsync(
            string apiUrl,
            string apiKey,
            Message[] messages,
            string modelName,
            bool enableThinking,
            bool enableStream,
            string reasoningEffort,
            CancellationToken cancellationToken,
            Tool[] tools = null,
            string[] stopSequences = null,
            Action<string, string> onStreamDelta = null)
        {
            apiUrl = NormalizeApiUrl(apiUrl, APIFormat.ChatCompletions);

            // 将空字符串字段统一转为 null，避免 API 报错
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
                reasoning_effort = enableThinking ? reasoningEffort : null,
                tools = tools != null && tools.Length > 0 ? tools : null,
                stop = stopSequences != null && stopSequences.Length > 0 ? stopSequences : null,
                stream = enableStream
            };

            string jsonData = JsonConvert.SerializeObject(request, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

            // 2. 发送 HTTP POST 请求
            using (var requestMessage = new HttpRequestMessage(HttpMethod.Post, apiUrl))
            {
                requestMessage.Headers.Add("Authorization", "Bearer " + apiKey);
                requestMessage.Content = new StringContent(jsonData, Encoding.UTF8, "application/json");

                using (HttpResponseMessage httpResponse = await httpClient.SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
                using (cancellationToken.Register(() => httpResponse.Dispose()))
                {
                if (!httpResponse.IsSuccessStatusCode)
                {
                    string jsonResponse = await httpResponse.Content.ReadAsStringAsync();
                    throw new Exception($"HTTP 请求失败: {httpResponse.StatusCode}\n详情: {jsonResponse}");
                }

                // 3. 流式模式：逐行读取 Server-Sent Events 并实时拼接
                if (enableStream)
                {
                    LLMResponse finalResponse = new LLMResponse
                    {
                        choices = new Choice[] {
                            new Choice { message = new Message { role = "assistant", content = "", reasoning_content = "" } }
                        }
                    };
                    using (var stream = await httpResponse.Content.ReadAsStreamAsync())
                    using (var reader = new StreamReader(stream))
                    using (cancellationToken.Register(() => stream.Dispose()))
                    {
                        DateTime lastYieldTime = DateTime.UtcNow;
                        bool streamCompleted = false;

                        while (!streamCompleted)
                        {
                            if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException();
                            string line = await reader.ReadLineAsync();
                            if (line == null) break;
                            if (string.IsNullOrWhiteSpace(line)) continue;

                            // 解析 SSE 数据行："data: {...}"
                            if (TryGetSseData(line, out string data))
                            {
                                if (data == "[DONE]")
                                {
                                    streamCompleted = true;
                                    break;
                                }

                                try
                                {
                                    var chunk = JsonConvert.DeserializeObject<LLMStreamResponse>(data);
                                    if (chunk?.choices != null && chunk.choices.Length > 0)
                                    {
                                        Delta delta = chunk.choices[0].delta;

                                        // 累加非空的基础字段
                                        finalResponse.id = !String.IsNullOrEmpty(chunk.id) ? chunk.id : finalResponse.id;
                                        finalResponse.model = !String.IsNullOrEmpty(chunk.model) ? chunk.model : finalResponse.model;
                                        if (!string.IsNullOrEmpty(chunk.choices[0].finish_reason))
                                        {
                                            finalResponse.choices[0].finish_reason = chunk.choices[0].finish_reason;
                                            streamCompleted = true;
                                        }

                                        // 累加内容与思考过程文本
                                        if (!string.IsNullOrEmpty(delta?.content) || !string.IsNullOrEmpty(delta?.reasoning_content))
                                        {
                                            string newContent = delta.content ?? "";
                                            string newReasoning = delta.reasoning_content ?? "";

                                            finalResponse.choices[0].message.content += newContent;
                                            finalResponse.choices[0].message.reasoning_content += newReasoning;

                                            onStreamDelta?.Invoke(newContent, newReasoning);
                                        }

                                        // 累加工具调用分块（按 index 合并到对应的 tool_call 中）
                                        if (delta?.tool_calls != null)
                                        {
                                            if (finalResponse.choices[0].message.tool_calls == null)
                                            {
                                                finalResponse.choices[0].message.tool_calls = delta.tool_calls;
                                            }
                                            else
                                            {
                                                var currentToolCalls = new List<Tool_Call>(finalResponse.choices[0].message.tool_calls);
                                                foreach (var chunkCall in delta.tool_calls)
                                                {
                                                    var target = currentToolCalls.Find(x => x.index == chunkCall.index);
                                                    if (target == null)
                                                    {
                                                        currentToolCalls.Add(chunkCall);
                                                    }
                                                    else
                                                    {
                                                        // 累加片段形式的函数名和参数
                                                        if (chunkCall.function?.name != null)
                                                        {
                                                            target.function.name = (target.function.name ?? "") + chunkCall.function.name;
                                                        }
                                                        if (chunkCall.function?.arguments != null)
                                                        {
                                                            target.function.arguments = (target.function.arguments ?? "") + chunkCall.function.arguments;
                                                        }
                                                    }
                                                }
                                                finalResponse.choices[0].message.tool_calls = currentToolCalls.ToArray();
                                            }
                                        }
                                    }

                                    // 提取 usage 信息（通常在最后一个 chunk 中）
                                    if (chunk?.usage != null)
                                    {
                                        finalResponse.usage = chunk.usage;
                                    }
                                }
                                catch (JsonException)
                                {
                                    // 忽略解析失败的 chunk（如不完整的 JSON 片段）
                                }

                                // 每 16ms（约 60fps）让出一次控制权，兼顾 UI 流畅与处理速度
                                if ((DateTime.UtcNow - lastYieldTime).TotalMilliseconds >= 16)
                                {
                                    lastYieldTime = DateTime.UtcNow;
                                    await Task.Yield();
                                }
                            }
                        }
                    }
                    return finalResponse;
                }
                // 4. 非流式模式：一次性读取完整 JSON 响应
                else
                {
                    string jsonResponse = await httpResponse.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<LLMResponse>(jsonResponse);
                }
                }
            }
        }

        /// <summary>
        /// 向 OpenAI/DeepSeek Responses API 发送请求，并返回原生的 Responses API 响应对象。
        /// 支持普通（一次性）和流式（Server-Sent Events）两种响应模式。
        /// </summary>
        /// <param name="apiUrl">API 端点地址（如 https://api.deepseek.com/v1/responses）</param>
        /// <param name="apiKey">API 密钥（Bearer Token）</param>
        /// <param name="request">Responses API 请求体</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <param name="onStreamDelta">流式模式下每收到一个增量块时的回调（可选），参数为 (内容增量, 思考过程增量)</param>
        /// <returns>原生的 Responses API 响应对象</returns>
        public static async Task<ResponsesAPIFormatResponse> SendResponsesRequestAsync(
            string apiUrl,
            string apiKey,
            ResponsesAPIFormatRequest request,
            CancellationToken cancellationToken,
            Action<string, string> onStreamDelta = null)
        {
            apiUrl = NormalizeApiUrl(apiUrl, APIFormat.Responses);

            string jsonData = JsonConvert.SerializeObject(request, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

            using (var requestMessage = new HttpRequestMessage(HttpMethod.Post, apiUrl))
            {
                requestMessage.Headers.Add("Authorization", "Bearer " + apiKey);
                requestMessage.Content = new StringContent(jsonData, Encoding.UTF8, "application/json");

                using (HttpResponseMessage httpResponse = await httpClient.SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
                using (cancellationToken.Register(() => httpResponse.Dispose()))
                {
                if (!httpResponse.IsSuccessStatusCode)
                {
                    string jsonResponse = await httpResponse.Content.ReadAsStringAsync();
                    throw new Exception($"HTTP 请求失败: {httpResponse.StatusCode}\n详情: {jsonResponse}");
                }

                // 流式模式：逐行读取 Server-Sent Events 事件（最后一个事件为 response.completed / response.incomplete / response.failed，无 [DONE]）
                if (request.stream == true)
                {
                    string id = null, model = null, status = null;
                    StringBuilder contentSb = new StringBuilder();
                    StringBuilder reasoningSb = new StringBuilder();
                    List<ResponsesAPIFormatOutputItem> outputItems = new List<ResponsesAPIFormatOutputItem>();
                    ResponsesAPIFormatUsage usage = null;
                    ResponsesAPIFormatError error = null;

                    using (var stream = await httpResponse.Content.ReadAsStreamAsync())
                    using (var reader = new StreamReader(stream))
                    using (cancellationToken.Register(() => stream.Dispose()))
                    {
                        DateTime lastYieldTime = DateTime.UtcNow;
                        bool streamCompleted = false;

                        while (!streamCompleted)
                        {
                            if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException();
                            string line = await reader.ReadLineAsync();
                            if (line == null) break;
                            if (string.IsNullOrWhiteSpace(line)) continue;

                            // 兼容 "data: {...}" 前缀；"event: xxx" 行直接忽略
                            if (TryGetSseData(line, out string data))
                            {
                                if (string.IsNullOrEmpty(data)) continue;
                                if (data == "[DONE]")
                                {
                                    streamCompleted = true;
                                    break;
                                }

                                try
                                {
                                    var evt = JsonConvert.DeserializeObject<ResponsesAPIFormatStreamEvent>(data);
                                    if (evt == null || string.IsNullOrEmpty(evt.type)) continue;

                                    switch (evt.type)
                                    {
                                        case "response.output_text.delta":
                                            if (!string.IsNullOrEmpty(evt.delta))
                                            {
                                                contentSb.Append(evt.delta);
                                                onStreamDelta?.Invoke(evt.delta, null);
                                            }
                                            break;
                                        case "response.reasoning_text.delta":
                                        case "response.reasoning_summary_text.delta":
                                            if (!string.IsNullOrEmpty(evt.delta))
                                            {
                                                reasoningSb.Append(evt.delta);
                                                onStreamDelta?.Invoke(null, evt.delta);
                                            }
                                            break;
                                        case "response.output_item.done":
                                            if (evt.output != null)
                                                UpsertOutputItem(outputItems, evt.output);
                                            break;
                                        case "response.completed":
                                            if (evt.response != null)
                                            {
                                                id = evt.response.id;
                                                model = evt.response.model;
                                                status = evt.response.status;
                                                if (evt.response.output != null)
                                                {
                                                    outputItems.Clear();
                                                    outputItems.AddRange(evt.response.output);
                                                }
                                                usage = evt.response.usage;
                                            }
                                            streamCompleted = true;
                                            break;
                                        case "response.failed":
                                            status = "failed";
                                            streamCompleted = true;
                                            error = evt.response?.error ?? new ResponsesAPIFormatError { message = evt.message ?? "未知错误" };
                                            break;
                                        case "response.incomplete":
                                            status = "incomplete";
                                            streamCompleted = true;
                                            break;
                                        case "error":
                                            throw new Exception($"Responses API 错误: [{evt.code}] {evt.message}");
                                    }
                                }
                                catch (JsonException)
                                {
                                    // 忽略解析失败的 chunk
                                }

                                // 每 16ms（约 60fps）让出一次控制权
                                if ((DateTime.UtcNow - lastYieldTime).TotalMilliseconds >= 16)
                                {
                                    lastYieldTime = DateTime.UtcNow;
                                    await Task.Yield();
                                }
                            }
                        }
                    }

                    ResponsesAPIFormatResponse final = new ResponsesAPIFormatResponse
                    {
                        id = id,
                        model = model,
                        @object = "response",
                        status = status ?? "completed",
                        output = outputItems.ToArray(),
                        usage = usage,
                        error = error
                    };

                    if (final.status == "failed")
                        throw new Exception("Responses API request failed: " + (final.error?.message ?? "Unknown error"));
                    if (final.status == "incomplete")
                        throw new Exception("Responses API request ended incompletely");

                    // 兜底：若 output 中缺少 message/reasoning 文本项，但增量累积到了内容，则补充输出项
                    if (contentSb.Length > 0 && !HasOutputType(outputItems, "message"))
                    {
                        List<ResponsesAPIFormatOutputItem> list = new List<ResponsesAPIFormatOutputItem>(final.output ?? new ResponsesAPIFormatOutputItem[0]);
                        list.Add(new ResponsesAPIFormatOutputItem
                        {
                            type = "message",
                            role = "assistant",
                            status = "completed",
                            content = new[] { new ResponsesAPIFormatContentPart { type = "output_text", text = contentSb.ToString() } }
                        });
                        final.output = list.ToArray();
                    }
                    if (reasoningSb.Length > 0 && !HasOutputType(outputItems, "reasoning"))
                    {
                        List<ResponsesAPIFormatOutputItem> list = new List<ResponsesAPIFormatOutputItem>(final.output ?? new ResponsesAPIFormatOutputItem[0]);
                        list.Add(new ResponsesAPIFormatOutputItem
                        {
                            type = "reasoning",
                            status = "completed",
                            summary = new[] { new ResponsesAPIFormatContentPart { type = "summary_text", text = reasoningSb.ToString() } }
                        });
                        final.output = list.ToArray();
                    }

                    return final;
                }
                // 非流式模式：一次性读取完整 JSON 响应
                else
                {
                    string jsonResponse = await httpResponse.Content.ReadAsStringAsync();
                    ResponsesAPIFormatResponse resp = JsonConvert.DeserializeObject<ResponsesAPIFormatResponse>(jsonResponse);
                    if (resp == null) throw new Exception("Responses API 响应解析失败");
                    if (resp.status == "failed")
                        throw new Exception("Responses API 请求失败: " + (resp.error?.message ?? jsonResponse));
                    if (resp.status == "incomplete")
                        throw new Exception("Responses API request ended incompletely");
                    return resp;
                }
                }
            }
        }

        /// <summary>
        /// 根据 API 格式补全端点地址：ChatCompletions 自动补 /v1/chat/completions，Responses 自动补 /v1/responses。
        /// 已是当前格式端点的地址保持不变；其它已知端点会按当前格式替换；纯 base URL（含 /v1）自动补全；自定义完整端点不修改。
        /// </summary>
        /// <param name="apiUrl">用户填写的 API 地址</param>
        /// <param name="apiFormat">当前使用的 API 格式</param>
        /// <returns>可用的完整端点地址</returns>
        public static string NormalizeApiUrl(string apiUrl, APIFormat apiFormat)
        {
            if (string.IsNullOrWhiteSpace(apiUrl)) return apiUrl;

            string url = apiUrl.Trim().TrimEnd('/');
            string expectedEndpoint = apiFormat == APIFormat.Responses ? "/v1/responses" : "/v1/chat/completions";

            if (url.EndsWith(expectedEndpoint, StringComparison.OrdinalIgnoreCase))
                return url;

            string[] knownEndpoints = { "/chat/completions", "/responses", "/completions" };
            foreach (string knownEndpoint in knownEndpoints)
            {
                if (!url.EndsWith(knownEndpoint, StringComparison.OrdinalIgnoreCase)) continue;

                string baseUrl = url.Substring(0, url.Length - knownEndpoint.Length).TrimEnd('/');
                if (IsVersionedBaseUrl(baseUrl) || !HasPath(baseUrl))
                    return baseUrl + GetEndpointSuffix(baseUrl, expectedEndpoint);

                return url;
            }

            if (IsVersionedBaseUrl(url))
                return url + GetEndpointSuffix(url, expectedEndpoint);

            if (!HasPath(url))
                return url + expectedEndpoint;

            return url;
        }

        private static bool HasPath(string url)
        {
            int schemeEnd = url.IndexOf("://", StringComparison.Ordinal);
            if (schemeEnd < 0) return true;
            return url.IndexOf('/', schemeEnd + 3) >= 0;
        }

        private static bool IsVersionedBaseUrl(string url)
        {
            int lastSlash = url.LastIndexOf('/');
            if (lastSlash < 0 || lastSlash == url.Length - 1) return false;

            string segment = url.Substring(lastSlash + 1);
            if (segment.Length < 2 || !segment.StartsWith("v", StringComparison.OrdinalIgnoreCase)) return false;
            for (int i = 1; i < segment.Length; i++)
            {
                if (!char.IsDigit(segment[i])) return false;
            }
            return true;
        }

        private static string GetEndpointSuffix(string baseUrl, string expectedEndpoint)
        {
            if (IsVersionedBaseUrl(baseUrl))
            {
                int secondSlash = expectedEndpoint.IndexOf('/', 1);
                return secondSlash >= 0 ? expectedEndpoint.Substring(secondSlash) : expectedEndpoint;
            }
            return expectedEndpoint;
        }

        private static bool TryGetSseData(string line, out string data)
        {
            data = null;
            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                return false;

            data = line.Substring(5).Trim();
            return data.Length > 0;
        }

        /// <summary>
        /// 按 id 追加或更新输出项（用于流式 output_item.done 事件的累积）。
        /// </summary>
        private static void UpsertOutputItem(List<ResponsesAPIFormatOutputItem> list, ResponsesAPIFormatOutputItem item)
        {
            if (item == null) return;
            if (!string.IsNullOrEmpty(item.id))
            {
                int idx = list.FindIndex(x => x != null && x.id == item.id);
                if (idx >= 0) { list[idx] = item; return; }
            }
            list.Add(item);
        }

        /// <summary>
        /// 判断输出项列表中是否已存在指定类型的项。
        /// </summary>
        private static bool HasOutputType(List<ResponsesAPIFormatOutputItem> list, string type)
        {
            if (list == null) return false;
            foreach (var item in list)
            {
                if (item != null && item.type == type) return true;
            }
            return false;
        }

    }
}
