using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using System;
using System.Threading.Tasks;
using System.Net.Http;

namespace UnityEditorAIAssistant.Tools
{
    public partial class SystemTool
    {
        public async Task<string> WebFetch(string args)
        {
            bool canUseWebSearch = EditorPrefs.GetBool("LLM_WEBSEARCH_ENABLE", false);
            if(!canUseWebSearch)
            {
                return Utility.Fail("不允许联网搜索。");
            }
            try
            {
                var argsJson = JObject.Parse(args);
                string url = argsJson["url"]?.ToString();
                
                if(string.IsNullOrEmpty(url))
                {
                    return Utility.Fail("错误: 请提供要访问的 URL");
                }

                int timeout = argsJson["timeout"]?.ToObject<int>() ?? 15;
                string userAgent = argsJson["user_agent"]?.ToString() ?? "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36";

                using (HttpClient httpClient = new HttpClient())
                {
                    httpClient.Timeout = TimeSpan.FromSeconds(timeout);
                    httpClient.DefaultRequestHeaders.Add("User-Agent", userAgent);
                    
                    Debug.Log($"正在访问: {url}");
                    var response = await httpClient.GetAsync(url);
                    
                    if (response.IsSuccessStatusCode)
                    {
                        string content = await response.Content.ReadAsStringAsync();
                        
                        int maxLength = argsJson["max_length"]?.ToObject<int>() ?? 5000;
                        if (content.Length > maxLength)
                        {
                            content = content.Substring(0, maxLength) + $"\n\n... (内容过长，已截断，总长度 {content.Length} 字符)";
                        }
                        
                        string result = $"成功访问: {url}\n";
                        result += $"状态码: {(int)response.StatusCode}\n";
                        result += $"内容长度: {content.Length} 字符\n\n";
                        result += content;
                        
                        return Utility.Success(result);
                    }
                    else
                    {
                        return Utility.Fail($"访问失败: HTTP {(int)response.StatusCode} - {response.ReasonPhrase}");
                    }
                }
            }
            catch (TaskCanceledException)
            {
                return Utility.Fail("请求超时，目标网站响应太慢或不响应");
            }
            catch (Exception e)
            {
                return Utility.Fail($"访问网页出错: {e.Message}");
            }
        }
    }
}
