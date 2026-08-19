using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;


namespace UnityEditorAIAssistant
{
    public class MCPServer
    {
        HttpListener _listener;
        bool _isRunning;
        int _port = 8080;
        bool _autoApprove = false;
        private readonly ConcurrentDictionary<string, DateTime> _sessions = new ConcurrentDictionary<string, DateTime>();
        private static readonly HashSet<string> SupportedProtocols = new HashSet<string>
        {
            "2024-11-05",
            "2025-03-26",
            "2025-06-18"
        };
        private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();
        private readonly Func<List<Tool>> _getToolsFunc;
        private readonly Func<string, Func<string, Task<string>>> _getToolFunc;
        private static MCPServer _instanceToStopOnReload;
        private static readonly ConcurrentDictionary<int, MCPServer> _activeServersByPort = new ConcurrentDictionary<int, MCPServer>();
        private readonly ConcurrentDictionary<HttpListenerContext, byte> _activeContexts = new ConcurrentDictionary<HttpListenerContext, byte>();
        private CancellationTokenSource _shutdownCts = new CancellationTokenSource();
        public bool IsRunning => _isRunning;
        public MCPServer(Func<List<Tool>> getToolsFunc, Func<string, Func<string, Task<string>>> getToolFunc)
        {
            _getToolsFunc = getToolsFunc;
            _getToolFunc = getToolFunc;
        }
        private static void OnBeforeAssemblyReload()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            var servers = new List<MCPServer>(_activeServersByPort.Values);
            _activeServersByPort.Clear();
            foreach (var server in servers)
            {
                try
                {
                    server.Stop();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[MCP Server] 停止失败: {ex.Message}");
                }
                EditorApplication.update -= server.OnEditorUpdate;
            }
            var fallbackServer = _instanceToStopOnReload;
            _instanceToStopOnReload = null;
            if (fallbackServer == null) return;
            fallbackServer.Stop();
            EditorApplication.update -= fallbackServer.OnEditorUpdate;
        }
        private void OnEditorUpdate()
        {
            while (_mainThreadQueue.TryDequeue(out var action))
            {
                try { action?.Invoke(); }
                catch (Exception ex) { Debug.LogError($"[MCP MainThread Error] {ex.Message}"); }
            }
        }
        public void Start(int port,bool autoApprove)
        {
            if (_activeServersByPort.TryRemove(port, out var existingServer) &&
                existingServer != null &&
                !ReferenceEquals(existingServer, this))
            {
                existingServer.Stop();
            }

            if (_listener != null && _listener.IsListening)
            {
                _isRunning = true;
                if (_port == port)
                {
                    if (_autoApprove != autoApprove)
                    {
                        _autoApprove = autoApprove;
                    }
                    else
                    {
                        Debug.Log("[MCP Server] 已在运行，无需重复启动。");
                    }
                    return;
                }
            }

            if (_isRunning && _port == port) return;
            Dispose();

            try
            {
                _port = port;
                _autoApprove = autoApprove;
                _shutdownCts?.Dispose();
                _shutdownCts = new CancellationTokenSource();
                _listener = new HttpListener();
                _listener.Prefixes.Add($"http://127.0.0.1:{_port}/");
                _listener.Start();
                _isRunning = true;
                _activeServersByPort[port] = this;
                EditorApplication.update += OnEditorUpdate;
                _instanceToStopOnReload = this;
                AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
                Debug.Log($"<color=#4CAF50>[MCP Server]</color> 启动成功，监听端口: {_port}");
                Task.Run(ListenLoopAsync);
            }
            catch (Exception ex)
            {
                _isRunning = false;
                string message = ex.Message ?? string.Empty;
                if (message.Contains("只允许使用一次") ||
                    message.IndexOf("in use", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    message.IndexOf("already", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Debug.LogWarning($"[MCP Server] 端口 {port} 已被占用，可能已有实例在运行，跳过重复启动。");
                }
                else
                {
                    Debug.LogError($"[MCP Server] 启动失败: {message}");
                }
                try { _listener?.Close(); } catch { }
                _listener = null;
            }
        }

        public void Stop()
        {
            if (!_isRunning && _listener == null) return;
            _isRunning = false;
            _shutdownCts?.Cancel();
            var listener = _listener;
            _listener = null;
            try
            {
                listener?.Stop();
            }
            catch(Exception e)
            {
                Debug.LogError(e.StackTrace);
            }
            try
            {
                listener?.Close();
            }
            catch(Exception e)
            {
                Debug.LogError(e.StackTrace);
            }
            foreach (var context in _activeContexts.Keys)
            {
                try
                {
                    context.Response.Abort();
                }
                catch
                {
                }
                _activeContexts.TryRemove(context, out _);
            }
            _sessions.Clear();
            if (_activeServersByPort.TryGetValue(_port, out var registered) &&
                ReferenceEquals(registered, this))
            {
                _activeServersByPort.TryRemove(_port, out _);
            }
            if (_instanceToStopOnReload == this)
            {
                _instanceToStopOnReload = null;
            }
            EditorApplication.update -= OnEditorUpdate;
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            Debug.Log("<color=#FF9800>[MCP Server]</color> 已停止。");
        }
        private async Task ListenLoopAsync()
        {
            var listener = _listener;
            while (_isRunning && listener != null && listener.IsListening)
            {
                try
                {
                    var context = await listener.GetContextAsync();
                    _activeContexts.TryAdd(context, 0);
                    _ = ProcessHttpContextAsync(context).ContinueWith(
                        ignored => _activeContexts.TryRemove(context, out _),
                        TaskScheduler.Default);
                }
                catch (Exception ex)
                {
                    if (_isRunning && ReferenceEquals(listener, _listener))
                    {
                        Debug.LogError($"[MCP Server] 监听循环异常: {ex.Message}");
                        await Task.Delay(500);
                    }
                }
            }
        }
        private async Task ProcessHttpContextAsync(HttpListenerContext context)
        {
            var req = context.Request;
            var res = context.Response;

            res.Headers.Add("Access-Control-Allow-Origin", "*");
            res.Headers.Add("Access-Control-Allow-Methods", "POST, GET, OPTIONS");
            res.Headers.Add("Access-Control-Allow-Headers", "Content-Type, MCP-Protocol-Version, Mcp-Session-Id");
            res.Headers.Add("Access-Control-Expose-Headers", "Mcp-Session-Id, MCP-Protocol-Version");

            if (req.HttpMethod == "OPTIONS")
            {
                res.StatusCode = 200;
                res.ContentLength64 = 0;
                res.Close();
                return;
            }

            try
            {
                if (req.HttpMethod == "POST")
                {
                    await HandlePostAsync(req, res);
                }
                else if (req.HttpMethod == "GET")
                {
                    await HandleGetAsync(req, res);
                }
                else
                {
                    res.StatusCode = 405;
                    res.ContentLength64 = 0;
                    res.Close();
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MCP Server] 请求处理异常: {ex.Message}");
                try
                {
                    res.StatusCode = 500;
                    res.ContentType = "application/json; charset=utf-8";
                    byte[] errBuffer = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new
                    {
                        jsonrpc = "2.0",
                        id = (object)null,
                        error = new { code = -32603, message = ex.Message }
                    }));
                    res.ContentLength64 = errBuffer.Length;
                    await res.OutputStream.WriteAsync(errBuffer, 0, errBuffer.Length);
                    res.Close();
                }
                catch { }
            }
        }

        private async Task HandlePostAsync(HttpListenerRequest req, HttpListenerResponse res)
        {
            string contentType = req.Headers["Content-Type"] ?? string.Empty;
            if (!contentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase))
            {
                res.StatusCode = 415;
                res.ContentLength64 = 0;
                res.Close();
                return;
            }

            using var reader = new StreamReader(req.InputStream, req.ContentEncoding);
            string jsonBody = await reader.ReadToEndAsync();
            JObject rpcRequest = JObject.Parse(jsonBody);
            string method = rpcRequest["method"]?.ToString();
            bool isInitialize = method == "initialize";
            string sessionId = req.Headers["Mcp-Session-Id"];

            if (isInitialize)
            {
                if (string.IsNullOrEmpty(sessionId))
                {
                    sessionId = Guid.NewGuid().ToString("N");
                }
                _sessions[sessionId] = DateTime.UtcNow;
                CleanupExpiredSessions();
            }
            else if (string.IsNullOrEmpty(sessionId) || !_sessions.ContainsKey(sessionId))
            {
                res.StatusCode = 400;
                res.ContentType = "application/json; charset=utf-8";
                byte[] errBuffer = Encoding.UTF8.GetBytes("{\"jsonrpc\":\"2.0\",\"id\":null,\"error\":{\"code\":-32000,\"message\":\"Missing or invalid Mcp-Session-Id\"}}");
                res.ContentLength64 = errBuffer.Length;
                await res.OutputStream.WriteAsync(errBuffer, 0, errBuffer.Length);
                res.Close();
                return;
            }
            else
            {
                _sessions[sessionId] = DateTime.UtcNow;
            }

            res.Headers["Mcp-Session-Id"] = sessionId;
            JObject responseJson = await HandleRpcMessageAsync(jsonBody, req.Headers["MCP-Protocol-Version"]);
            if (responseJson == null)
            {
                // Notification 消息按 MCP 规范返回 202 空响应
                res.StatusCode = 202;
                res.ContentLength64 = 0;
                res.Close();
                return;
            }

            if (isInitialize)
            {
                string negotiated = responseJson["result"]?["protocolVersion"]?.ToString();
                if (!string.IsNullOrEmpty(negotiated))
                {
                    res.Headers["MCP-Protocol-Version"] = negotiated;
                }
            }

            string accept = req.Headers["Accept"] ?? string.Empty;
            if (accept.Contains("text/event-stream", StringComparison.OrdinalIgnoreCase))
            {
                res.StatusCode = 200;
                res.ContentType = "text/event-stream";
                res.Headers.Add("Cache-Control", "no-cache");
                res.Headers.Add("Connection", "keep-alive");
                res.SendChunked = true;
                byte[] sseBuffer = Encoding.UTF8.GetBytes($"event: message\ndata: {responseJson.ToString(Formatting.None)}\n\n");
                await res.OutputStream.WriteAsync(sseBuffer, 0, sseBuffer.Length);
                await res.OutputStream.FlushAsync();
                res.Close();
            }
            else
            {
                byte[] buffer = Encoding.UTF8.GetBytes(responseJson.ToString(Formatting.None));
                res.StatusCode = 200;
                res.ContentType = "application/json; charset=utf-8";
                res.ContentLength64 = buffer.Length;
                await res.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                res.Close();
            }
        }

        private async Task HandleGetAsync(HttpListenerRequest req, HttpListenerResponse res)
        {
            string sessionId = req.Headers["Mcp-Session-Id"];
            if (string.IsNullOrEmpty(sessionId) || !_sessions.ContainsKey(sessionId))
            {
                res.StatusCode = 400;
                res.ContentType = "application/json; charset=utf-8";
                byte[] errBuffer = Encoding.UTF8.GetBytes("{\"jsonrpc\":\"2.0\",\"id\":null,\"error\":{\"code\":-32000,\"message\":\"Missing or invalid Mcp-Session-Id\"}}");
                res.ContentLength64 = errBuffer.Length;
                await res.OutputStream.WriteAsync(errBuffer, 0, errBuffer.Length);
                res.Close();
                return;
            }

            res.Headers["Mcp-Session-Id"] = sessionId;
            res.StatusCode = 200;
            res.ContentType = "text/event-stream";
            res.Headers.Add("Cache-Control", "no-cache");
            res.Headers.Add("Connection", "keep-alive");
            res.SendChunked = true;

            try
            {
                while (_isRunning && _sessions.ContainsKey(sessionId))
                {
                    byte[] heartbeat = Encoding.UTF8.GetBytes(": ping\n\n");
                    await res.OutputStream.WriteAsync(heartbeat, 0, heartbeat.Length);
                    await res.OutputStream.FlushAsync();
                    await Task.Delay(15000, _shutdownCts.Token);
                }
            }
            catch { }
            finally
            {
                try { res.Close(); }
                catch { }
            }
        }

        private async Task<JObject> HandleRpcMessageAsync(string json, string protocolVersionHeader)
        {
            JObject rpcRequest = JObject.Parse(json);
            var method = rpcRequest["method"]?.ToString();
            var idToken = rpcRequest["id"];
            if (idToken == null || idToken.Type == JTokenType.Null) return null;

            JObject rpcResponse = method switch
            {
                "initialize" => HandleInitialize(idToken, protocolVersionHeader, rpcRequest["params"]),
                "tools/list" => HandleToolsList(idToken),
                "tools/call" => await ExecuteOnMainThreadAsync(() => HandleToolsCall(rpcRequest["params"], idToken)),
                _ => CreateErrorResponse(idToken, -32601, $"Method not found: {method}")
            };

            return rpcResponse;
        }

        private JObject HandleInitialize(JToken id, string protocolVersionHeader, JToken paramsToken)
        {
            string requestedVersion = string.IsNullOrEmpty(protocolVersionHeader)
                ? paramsToken?["protocolVersion"]?.ToString()
                : protocolVersionHeader;
            string protocolVersion = SupportedProtocols.Contains(requestedVersion)
                ? requestedVersion
                : "2025-06-18";

            return new JObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = id,
                ["result"] = new JObject
                {
                    ["protocolVersion"] = protocolVersion,
                    ["capabilities"] = new JObject { ["tools"] = new JObject() },
                    ["serverInfo"] = new JObject { ["name"] = "Unity-Editor-MCP-Server", ["version"] = "1.0.0" }
                }
            };
        }

        private void CleanupExpiredSessions()
        {
            DateTime cutoff = DateTime.UtcNow.AddMinutes(-30);
            foreach (var kvp in _sessions)
            {
                if (kvp.Value < cutoff)
                {
                    _sessions.TryRemove(kvp.Key, out _);
                }
            }
        }

        // 直接使用 Core 注入进来的真实 toolList
        private JObject HandleToolsList(JToken id)
        {
            var toolsArray = new JArray();
            var tools = _getToolsFunc?.Invoke() ?? new List<Tool>();

            foreach (var t in tools)
            {
                if (t?.function == null) continue;
                toolsArray.Add(new JObject
                {
                    ["name"] = t.function.name,
                    ["description"] = t.function.description,
                    ["inputSchema"] = t.function.parameters != null
                        ? JObject.FromObject(t.function.parameters)
                        : new JObject { ["type"] = "object", ["properties"] = new JObject() }
                });
            }

            return new JObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = id,
                ["result"] = new JObject { ["tools"] = toolsArray }
            };
        }

        private async Task<JObject> HandleToolsCall(JToken paramsToken, JToken id)
        {
            string toolName = paramsToken?["name"]?.ToString();
            var argumentsToken = paramsToken?["arguments"];
            string argsJson = argumentsToken != null ? argumentsToken.ToString(Formatting.None) : "{}";

            var toolFunc = _getToolFunc?.Invoke(toolName);
            if (toolFunc == null)
            {
                return CreateErrorResponse(id, -32602, $"Tool not found: {toolName}");
            }

            string executionResult;
            bool isError = false;
            if(_autoApprove)
                Tools.Utility.ConfirmAllRemaining = true;
            try
            {
                executionResult = await toolFunc(argsJson);
            }
            catch (Exception ex)
            {
                executionResult = $"执行工具异常: {ex.Message}";
                isError = true;
            }
            if(_autoApprove)
                Tools.Utility.ResetConfirmAllFlag();
            return new JObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = id,
                ["result"] = new JObject
                {
                    ["content"] = new JArray
                    {
                        new JObject { ["type"] = "text", ["text"] = executionResult }
                    },
                    ["isError"] = isError
                }
            };
        }

        private JObject CreateErrorResponse(JToken id, int code, string message) => new JObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = id,
            ["error"] = new JObject { ["code"] = code, ["message"] = message }
        };

        private Task<T> ExecuteOnMainThreadAsync<T>(Func<Task<T>> asyncFunc)
        {
            var tcs = new TaskCompletionSource<T>();
            _mainThreadQueue.Enqueue(async () =>
            {
                try
                {
                    var res = await asyncFunc();
                    tcs.SetResult(res);
                }
                catch (Exception ex) { tcs.SetException(ex); }
            });
            return tcs.Task;
        }

        public void Dispose()
        {
            Stop();
            EditorApplication.update -= OnEditorUpdate;
            if (_instanceToStopOnReload == this)
            {
                _instanceToStopOnReload = null;
            }
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
        }
    }
}
