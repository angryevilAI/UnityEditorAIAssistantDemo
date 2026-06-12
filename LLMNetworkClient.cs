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
    public static class LLMNetworkClient
    {
        private static readonly HttpClient httpClient = new HttpClient();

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

                HttpResponseMessage httpResponse = await httpClient.SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (!httpResponse.IsSuccessStatusCode)
                {
                    string jsonResponse = await httpResponse.Content.ReadAsStringAsync();
                    throw new Exception($"HTTP 请求失败: {httpResponse.StatusCode}\n详情: {jsonResponse}");
                }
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
                    {
                        DateTime lastYieldTime = DateTime.UtcNow;

                        while (!reader.EndOfStream)
                        {
                            if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException();
                            string line = await reader.ReadLineAsync();
                            if (string.IsNullOrWhiteSpace(line)) continue;
                            if (line.StartsWith("data: "))
                            {
                                string data = line.Substring(6).Trim();
                                if (data == "[DONE]") break;
                                try
                                {
                                    var chunk = JsonConvert.DeserializeObject<LLMStreamResponse>(data);
                                    if (chunk?.choices != null && chunk.choices.Length > 0)
                                    {
                                        Delta delta = chunk.choices[0].delta;

                                        finalResponse.id = !String.IsNullOrEmpty(chunk.id) ? chunk.id : finalResponse.id;
                                        finalResponse.model = !String.IsNullOrEmpty(chunk.model) ? chunk.model : finalResponse.model;
                                        if (!string.IsNullOrEmpty(chunk.choices[0].finish_reason))
                                            finalResponse.choices[0].finish_reason = chunk.choices[0].finish_reason;
                                        if (!string.IsNullOrEmpty(delta?.content) || !string.IsNullOrEmpty(delta?.reasoning_content))
                                        {
                                            string newContent = delta.content ?? "";
                                            string newReasoning = delta.reasoning_content ?? "";

                                            finalResponse.choices[0].message.content += newContent;
                                            finalResponse.choices[0].message.reasoning_content += newReasoning;

                                            onStreamDelta?.Invoke(newContent, newReasoning);
                                        }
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

                                    if (chunk?.usage != null)
                                    {
                                        finalResponse.usage = chunk.usage;
                                    }
                                }
                                catch (Exception)
                                {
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
                else
                {
                    string jsonResponse = await httpResponse.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<LLMResponse>(jsonResponse);
                }
            }
        }
    }
}
