using UnityEngine;
using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Net;
using System.Threading.Tasks;
using UnityEditor;
using System.IO;
using System.Text;
using System.Threading;
using System.Linq;

namespace UnityEditorAIAssistant
{
    [Serializable]
    public class MCPServerException : Exception
    {
        public MCPServerException() { }
        public MCPServerException(string message) : base(message) { }
        public MCPServerException(string message, Exception inner) : base(message, inner) { }
        protected MCPServerException(
            System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context) : base(info, context) { }
    }

    public class MCPServer
    {
        public bool IsRunning { get; private set; }
        HttpListener _httpListener;
        int _port = 8080;
        readonly int _sessionKeepAliveMinutes = 10;//单位是分钟
        readonly int _heartBeatTime = 15000;//心跳间隔，单位是毫秒
        readonly List<Tool> _toolList;
<<<<<<< Updated upstream
        readonly Dictionary<string, Func<string, Task<string>>> _toolFunctionMap;
=======
        // 工具返回值统一以 object 承载：JSON 字符串，或含图片的内容块数组
        readonly Dictionary<string, Func<string, Task<object>>> _toolFunctionMap;
>>>>>>> Stashed changes
        readonly Tools.IToolEnvironment _environment;
        ConcurrentDictionary<string, DateTime> _mcpSessionDict = new();
        readonly HashSet<string> _supportMCPVersionSet = new() { "2025-06-18" };
        ConcurrentQueue<Func<Task>> _toolCallQueue = new();
        CancellationTokenSource _cts;

<<<<<<< Updated upstream
        public MCPServer(List<Tool> toolList, Dictionary<string, Func<string, Task<string>>> toolFunctionMap, Tools.IToolEnvironment environment)
=======
        public MCPServer(List<Tool> toolList, Dictionary<string, Func<string, Task<object>>> toolFunctionMap, Tools.IToolEnvironment environment)
>>>>>>> Stashed changes
        {
            _toolList = toolList;
            _toolFunctionMap = toolFunctionMap;
            _environment = environment;
        }
        public void Start(int port, bool autoApprove)
        {
            if(IsRunning) Dispose();
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.update += OnEditorUpdate;
            AssemblyReloadEvents.beforeAssemblyReload -= Dispose;
            AssemblyReloadEvents.beforeAssemblyReload += Dispose;
            try
            {
                if (!HttpListener.IsSupported)
                {
                    EditorApplication.update -= OnEditorUpdate;
                    AssemblyReloadEvents.beforeAssemblyReload -= Dispose;
                    Debug.LogError("当前系统不支持 HttpListener");
                    return;
                }

                _port = port;
                _httpListener = new HttpListener();
                _httpListener.Prefixes.Add($"http://127.0.0.1:{_port}/");
                _httpListener.Prefixes.Add($"http://localhost:{_port}/");
                _httpListener.Prefixes.Add($"http://[::1]:{_port}/");
                _httpListener.Start();
                if (autoApprove)
                {
                    if (_environment != null) _environment.ConfirmAllRemaining = true;
                }
                _cts = new CancellationTokenSource();
                Task.Run(ListenLoopAsync);
                Task.Run(SessionCleanUpLoopAsync);
                IsRunning = true;
                Debug.Log($"<color=#4CAF50>[MCP Server]</color> 启动成功，监听端口: {_port}");
            }
            catch (Exception e)
            {
                Debug.LogError($"MCP服务器初始化失败:{e.Message}\n{e.StackTrace}");
                Dispose();
                throw new MCPServerException();
            }

        }
        public void Dispose()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;

            if (_httpListener != null)
            {
                try { _httpListener.Stop(); }
                catch { }

                try { _httpListener.Abort(); }
                catch { }

                try { _httpListener.Close(); }
                catch  { }
                _httpListener = null;
                Debug.Log("<color=#FF9800>[MCP Server]</color> 已停止。");
            }

            _mcpSessionDict?.Clear();
            _toolCallQueue?.Clear();
            EditorApplication.update -= OnEditorUpdate;
            AssemblyReloadEvents.beforeAssemblyReload -= Dispose;
            if (_environment != null) _environment.ConfirmAllRemaining = false;
            IsRunning = false;
        }

        private async Task ListenLoopAsync()
        {
            while (_httpListener != null && _httpListener.IsListening)
            {
                try
                {
                    var context = await _httpListener.GetContextAsync();
                    _ = HandleHttpRequset(context);
                }
                catch (ObjectDisposedException)
                {

                    break;
                }
                catch (HttpListenerException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"监听循环异常: {ex.Message}");
                }
            }
        }
        private async Task SessionCleanUpLoopAsync()
        {
            while (!_cts.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromMinutes(_sessionKeepAliveMinutes), _cts.Token);
                var cutoff = DateTime.UtcNow.AddMinutes(-_sessionKeepAliveMinutes);
                foreach (var session in _mcpSessionDict.ToList())
                {
                    if (session.Value < cutoff)
                    {
                        _mcpSessionDict.TryRemove(session.Key, out _);
                    }
                }

            }
        }
        private async Task HandleHttpRequset(HttpListenerContext context)
        {
            var req = context.Request;
            var res = context.Response;

            if (req.HttpMethod == "OPTIONS")
            {
                res.StatusCode = 200;
                res.AddHeader("Access-Control-Allow-Origin", "*");
                res.AddHeader("Access-Control-Allow-Methods", "POST, GET, OPTIONS");
                res.AddHeader("Access-Control-Allow-Headers", "Content-Type, MCP-Protocol-Version, Mcp-Session-Id");
                res.AddHeader("Access-Control-Expose-Headers", "Mcp-Session-Id, MCP-Protocol-Version");
                res.ContentLength64 = 0;
                res.Close();
            }
            else if (req.HttpMethod == "POST")
            {
                try
                {
                    string contentType = req.Headers["Content-Type"] ?? string.Empty;
                    if (contentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase))
                    {
                        var reader = new StreamReader(req.InputStream, req.ContentEncoding);
                        string jsonBody = await reader.ReadToEndAsync();
                        JObject rpcRequest = JObject.Parse(jsonBody);
                        string jsonrpcVersion = rpcRequest.ContainsKey("jsonrpc") ? (string)rpcRequest["jsonrpc"] : null;
                        JToken sessionId = rpcRequest.ContainsKey("id") ? rpcRequest["id"] : null;

                        if (string.IsNullOrEmpty(jsonrpcVersion) || jsonrpcVersion != "2.0")
                        {
                            await SendErrorMessageAsync(res, 400, sessionId, -32700, "Parse error");
                            return;
                        }
                        if (rpcRequest.ContainsKey("method"))
                        {
                            string method = rpcRequest["method"].ToString();
                            switch (method)
                            {
                                case "initialize":
                                    await HandleInitializeAsync(res, rpcRequest);
                                    break;
                                case "notifications/initialized":
                                    await HandleInitializedAsync(req, res);
                                    break;
                                case "tools/list":
                                    await HandleToolsListAsync(req, res, sessionId);
                                    break;
                                case "tools/call":
                                    await HandleToolsCallAsync(req, res, sessionId, rpcRequest);
                                    break;
                                case "shutdown":
                                    await HandleShutdownAsync(req, res, sessionId);
                                    break;
                                default:
                                    await SendErrorMessageAsync(res, 404, sessionId, -32601, "Method not found");
                                    return;
                            }
                        }
                        else
                        {
                            await SendErrorMessageAsync(res, 404, sessionId, -32601, "Method not found");
                            return;
                        }
                    }
                    else
                    {
                        res.StatusCode = 415;
                        res.ContentLength64 = 0;
                        res.Close();
                        return;
                    }
                }
                catch (JsonException)
                {
                    await SendErrorMessageAsync(res, 400, null, -32700, "Parse error");
                    return;
                }
                catch (Exception e)
                {
                    Debug.LogError($"{e.Message}\n{e.StackTrace}");
                }
            }
            else if (req.HttpMethod == "GET")
            {
                await HandleGetAsync(req, res);
            }
            else
            {
                res.StatusCode = 405; // Method Not Allowed
                res.AddHeader("Allow", "OPTIONS, POST");
                res.ContentLength64 = 0;
                res.Close();
            }
        }

        private async Task HandleInitializeAsync(HttpListenerResponse res, JObject rpcRequest)
        {

            JToken sessionId = rpcRequest.ContainsKey("id") ? rpcRequest["id"] : null;
            string clientVersion = rpcRequest["params"]?["protocolVersion"]?.ToString();
            if (string.IsNullOrEmpty(clientVersion) || !_supportMCPVersionSet.Contains(clientVersion))
            {
                await SendErrorMessageAsync(res, 400, sessionId, -32000, "Unsupported protocol version");
                return;
            }

            string guid = Guid.NewGuid().ToString();
            while (_mcpSessionDict.ContainsKey(guid))
            {
                guid = Guid.NewGuid().ToString();
            }
            _mcpSessionDict.TryAdd(guid, DateTime.UtcNow);

            res.StatusCode = 200;
            res.AddHeader("Content-Type", "application/json; charset=utf-8");
            res.AddHeader("Mcp-Session-Id", guid);
            res.AddHeader("Access-Control-Expose-Headers", "mcp-session-id");

            object data = new
            {
                jsonrpc = "2.0",
                id = sessionId,
                result = new
                {
                    protocolVersion = clientVersion,
                    capabilities = new
                    {
                        tools = new
                        {
                        }
                    },
                    serverInfo = new
                    {
                        name = "Unity-MCP-Server",
                        version = "1.0.0"
                    }
                }
            };

            byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(data));
            res.ContentLength64 = bytes.Length;
            await res.OutputStream.WriteAsync(bytes, _cts.Token);
            res.Close();
            return;
        }

        private async Task HandleInitializedAsync(HttpListenerRequest req, HttpListenerResponse res)
        {
            string mcpSessionId = req.Headers["Mcp-Session-Id"];
            if (string.IsNullOrEmpty(mcpSessionId) || !_mcpSessionDict.ContainsKey(mcpSessionId))
            {
                await SendErrorMessageAsync(res, 400, null, -32000, "mcp session id is error");
                return;
            }
            _mcpSessionDict[mcpSessionId] = DateTime.UtcNow;

            res.StatusCode = 202;
            res.AddHeader("Mcp-Session-Id", mcpSessionId);
            res.ContentLength64 = 0;
            res.Close();
            return;
        }

        private async Task HandleToolsListAsync(HttpListenerRequest req, HttpListenerResponse res, JToken sessionId)
        {
            string mcpSessionId = req.Headers["Mcp-Session-Id"];
            if (string.IsNullOrEmpty(mcpSessionId) || !_mcpSessionDict.ContainsKey(mcpSessionId))
            {
                await SendErrorMessageAsync(res, 400, sessionId, -32000, "mcp session id is error");
                return;
            }
            _mcpSessionDict[mcpSessionId] = DateTime.UtcNow;

            res.StatusCode = 200;
            res.AddHeader("Mcp-Session-Id", mcpSessionId);
            res.AddHeader("Content-Type", "application/json; charset=utf-8");

            List<object> jsonFormatTools = new();
            foreach (var tool in _toolList)
            {
                jsonFormatTools.Add(new
                {
                    name = tool.function.name,
                    description = tool.function.description,
                    inputSchema = tool.function.parameters
                });
            }
            object data = new
            {
                jsonrpc = "2.0",
                id = sessionId,
                result = new
                {
                    tools = jsonFormatTools
                }
            };
            byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(data));

            res.ContentLength64 = bytes.Length;
            await res.OutputStream.WriteAsync(bytes, _cts.Token);
            res.Close();
            return;
        }

        private async Task HandleToolsCallAsync(HttpListenerRequest req, HttpListenerResponse res, JToken sessionId, JObject rpcRequest)
        {
            string mcpSessionId = req.Headers["Mcp-Session-Id"];
            if (string.IsNullOrEmpty(mcpSessionId) || !_mcpSessionDict.ContainsKey(mcpSessionId))
            {
                await SendErrorMessageAsync(res, 400, sessionId, -32000, "mcp session id is error");
                return;
            }
            _mcpSessionDict[mcpSessionId] = DateTime.UtcNow;

            string toolName = rpcRequest["params"]?["name"]?.ToString() ?? string.Empty;
            JObject toolArguments = rpcRequest["params"]?["arguments"] as JObject;
            if (string.IsNullOrEmpty(toolName) || !_toolFunctionMap.ContainsKey(toolName))
            {
                await SendErrorMessageAsync(res, 200, sessionId, -32602, "Tool not found");
                return;
            }

            var function = _toolFunctionMap[toolName];
            TaskCompletionSource<object> tcs = new();
            _toolCallQueue.Enqueue(async () =>
            {
                try
                {
                    var result = await function(JsonConvert.SerializeObject(toolArguments));
                    tcs.SetResult(result);
                }
                catch (Exception e)
                {
                    tcs.SetException(e);
                }
            });
            try
            {
                Task timeoutTask = Task.Delay(30000, _cts.Token);
                var completedTask = await Task.WhenAny(tcs.Task, timeoutTask);
                if (completedTask == timeoutTask)
                {
                    await SendErrorMessageAsync(res, 200, sessionId, -32000, "Tool execution timeout");
                    return;
                }
                object result = await tcs.Task;

                res.StatusCode = 200;
                res.AddHeader("Content-Type", "application/json; charset=utf-8");
                res.AddHeader("Mcp-Session-Id", mcpSessionId);

                List<object> content = BuildMcpContent(result);
                object data = new
                {
                    jsonrpc = "2.0",
                    id = sessionId,
                    result = new
                    {
                        content = content,
                        isError = false
                    }
                };
                byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(data));
                res.ContentLength64 = bytes.Length;
                await res.OutputStream.WriteAsync(bytes, _cts.Token);
                res.Close();
                return;
            }
            catch (Exception e)
            {
                res.StatusCode = 200;
                res.AddHeader("Content-Type", "application/json; charset=utf-8");
                res.AddHeader("Mcp-Session-Id", mcpSessionId);

                List<object> content = new()
                {
                    new
                    {
                        type = "text",
                        text = e.Message
                    }
                };
                object data = new
                {
                    jsonrpc = "2.0",
                    id = sessionId,
                    result = new
                    {
                        content = content,
                        isError = true
                    }
                };

                byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(data));
                res.ContentLength64 = bytes.Length;
                await res.OutputStream.WriteAsync(bytes, _cts.Token);
                res.Close();
                return;
            }

        }

        private async Task HandleShutdownAsync(HttpListenerRequest req, HttpListenerResponse res, JToken sessionId)
        {
            string mcpSessionId = req.Headers["Mcp-Session-Id"] ?? string.Empty;
            _mcpSessionDict.TryRemove(mcpSessionId, out _);

            res.StatusCode = 200;
            res.AddHeader("Content-Type", "application/json; charset=utf-8");
            res.AddHeader("Mcp-Session-Id", mcpSessionId);
            object data = new
            {
                jsonrpc = "2.0",
                id = sessionId,
                result = new { }
            };
            byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(data));
            res.ContentLength64 = bytes.Length;
            await res.OutputStream.WriteAsync(bytes, _cts.Token);
            res.Close();
            return;
        }

        private async Task HandleGetAsync(HttpListenerRequest req, HttpListenerResponse res)
        {
            string accept = req.Headers["Accept"] ?? string.Empty;
            if (!accept.Contains("text/event-stream"))
            {
                res.StatusCode = 405;
                res.AddHeader("Allow", "OPTIONS, POST, GET");
                res.ContentLength64 = 0;
                res.Close();
                return;
            }

            string mcpSessionId = req.Headers["Mcp-Session-Id"];

            if (string.IsNullOrEmpty(mcpSessionId) || !_mcpSessionDict.ContainsKey(mcpSessionId))
            {
                await SendErrorMessageAsync(res, 400, null, -32000, "Invalid or missing session id");
                return;
            }

            res.StatusCode = 200;
            res.AddHeader("Content-Type", "text/event-stream");
            res.AddHeader("Mcp-Session-Id", mcpSessionId);
            res.AddHeader("Cache-Control", "no-cache");
            res.AddHeader("Connection", "keep-alive");
            res.SendChunked = true;

            try
            {
                while (_httpListener != null && _httpListener.IsListening && _mcpSessionDict.ContainsKey(mcpSessionId))
                {
                    _mcpSessionDict[mcpSessionId] = DateTime.UtcNow;
                    byte[] heartbeat = Encoding.UTF8.GetBytes(": ping\n\n");
                    await res.OutputStream.WriteAsync(heartbeat, 0, heartbeat.Length);
                    await res.OutputStream.FlushAsync();
                    await Task.Delay(_heartBeatTime, _cts.Token);
                }
            }
            catch (OperationCanceledException) { /* 正常取消 */ }
            catch (IOException ex)
            {
                Debug.Log(ex.Message);
            }
            catch (Exception ex)
            {
                Debug.LogError($"SSE 流异常: {ex.Message}");
            }
            finally
            {
                res.Close();
            }
        }
        /// <summary>
        /// 把工具返回值转换为 MCP 的 content 数组：
        /// 字符串按文本返回；工具直接返回的内容块数组（含图片）映射为 MCP 的 text / image 内容类型。
        /// </summary>
        private static List<object> BuildMcpContent(object result)
        {
            List<object> content = new();

            if (result == null)
            {
                content.Add(new { type = "text", text = string.Empty });
                return content;
            }

            if (result is string text)
            {
                content.Add(new { type = "text", text });
                return content;
            }

            if (result is IEnumerable<object> parts)
            {
                foreach (var part in parts)
                {
                    JObject partJson = part as JObject ?? JObject.FromObject(part);
                    string type = partJson["type"]?.ToString();

                    if (type == "image_url")
                    {
                        string url = partJson["image_url"]?["url"]?.ToString();
                        if (TrySplitDataUrl(url, out string mimeType, out string base64))
                            content.Add(new { type = "image", data = base64, mimeType });
                        continue;
                    }

                    string partText = partJson["text"]?.ToString();
                    if (!string.IsNullOrEmpty(partText)) content.Add(new { type = "text", text = partText });
                }
                return content;
            }

            content.Add(new { type = "text", text = JsonConvert.SerializeObject(result) });
            return content;
        }

        /// <summary>拆分 base64 data URL；不是 data URL 时返回 false。</summary>
        private static bool TrySplitDataUrl(string dataUrl, out string mimeType, out string base64)
        {
            mimeType = null;
            base64 = null;
            if (string.IsNullOrEmpty(dataUrl)) return false;

            int commaIndex = dataUrl.IndexOf(',');
            if (commaIndex < 0 || !dataUrl.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return false;

            string header = dataUrl.Substring(5, commaIndex - 5);
            int semicolon = header.IndexOf(';');
            mimeType = semicolon >= 0 ? header.Substring(0, semicolon) : header;
            if (string.IsNullOrEmpty(mimeType)) mimeType = "image/png";
            base64 = dataUrl.Substring(commaIndex + 1);
            return base64.Length > 0;
        }

        private async Task SendErrorMessageAsync(HttpListenerResponse res, int statusCode, JToken errorId, int errorCode, string message)
        {
            res.StatusCode = statusCode;
            res.AddHeader("Content-Type", "application/json; charset=utf-8");
            object data = new
            {
                jsonrpc = "2.0",
                id = errorId,
                error = new
                {
                    code = errorCode,
                    message = message
                }
            };
            byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(data));
            res.ContentLength64 = bytes.Length;
            await res.OutputStream.WriteAsync(bytes, _cts.Token);
            res.Close();
        }

        private void OnEditorUpdate()
        {
            if (_toolCallQueue.TryDequeue(out Func<Task> func))
            {
                _ = ExecuteAsync(func);
            }
        }
        private async Task ExecuteAsync(Func<Task> func)
        {
            try
            {
                await func();
            }
            catch (Exception e)
            {
                Debug.LogError($"工具调用异常: {e.Message}\n{e.StackTrace}");
            }
        }
    }

}
