using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System;
using System.Threading.Tasks;
using System.Net.Http;
using System.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class SystemTool
    {
        public static async Task<string> WebSearch(string args)
        {
            bool canUseWebSearch = EditorPrefs.GetBool("LLM_WEBSEARCH_ENABLE", false);
            if(!canUseWebSearch)
            {
                return "不允许联网搜索。";
            }
            try
            {
                var argsJson = JObject.Parse(args);
                string query = argsJson["query"]?.ToString();
                if(string.IsNullOrEmpty(query))
                {
                    return "搜索查询参数错误";
                }
                return await SearchWithSearXNG(argsJson, query);
            }
            catch(Exception e)
            {
                return $"WebSearch工具执行出错: {e.Message}";
            }
        }

        private static async Task<string> SearchWithSearXNG(JObject argsJson, string query)
        {
            try
            {
                string categories = argsJson["categories"]?.ToString() ?? "general";
                string language = argsJson["language"]?.ToString() ?? "zh-CN";
                int pageno = argsJson["pageno"]?.ToObject<int>() ?? 1;
                
                // 每次搜索都从EditorPrefs读取最新的URL
                string localUrl = EditorPrefs.GetString("LLM_WEBSEARCH_SEARXNG_URL", null);
                
                if(string.IsNullOrEmpty(localUrl))
                {
                    return "错误: 未配置SearXNG实例地址，请设置EditorPrefs中的LLM_WEBSEARCH_SEARXNG_URL";
                }

                using (HttpClient httpClient = new HttpClient())
                {
                    httpClient.Timeout = TimeSpan.FromSeconds(10);
                    string resultJson = await TrySearXNGInstance(httpClient, localUrl, query, categories, language, pageno);
                    return resultJson;
                }
            }
            catch(Exception e)
            {
                return $"SearXNG搜索出错: {e.Message}";
            }
        }

        private static async Task<string> TrySearXNGInstance(HttpClient httpClient, string instance, string query, string categories, string language, int pageno)
        {
            if(string.IsNullOrEmpty(instance))
            {
                return "错误: 未配置SearXNG实例地址";
            }

            try
            {
                // 构建SearXNG请求URL
                string url = $"{instance.TrimEnd('/')}/search?q={Uri.EscapeDataString(query)}" +
                    $"&categories={categories}" +
                    $"&language={language}" +
                    $"&pageno={pageno}" +
                    $"&format=json";

                Debug.Log($"正在尝试SearXNG实例: {instance}");
                var response = await httpClient.GetAsync(url);
                
                if(response.IsSuccessStatusCode)
                {
                    string content = await response.Content.ReadAsStringAsync();
                    var results = JObject.Parse(content);
                    
                    // 解析结果
                    var searchResults = results["results"]?.Children() ?? Enumerable.Empty<JToken>();
                    var resultList = new List<Dictionary<string, string>>();
                    
                    foreach(var result in searchResults.Take(10))
                    {
                        var item = new Dictionary<string, string>
                        {
                            {"title", result["title"]?.ToString() ?? ""},
                            {"url", result["url"]?.ToString() ?? ""},
                            {"content", result["content"]?.ToString() ?? ""},
                            {"engine", result["engine"]?.ToString() ?? ""},
                            {"instance", instance}
                        };
                        resultList.Add(item);
                    }
                    Debug.Log($"搜索成功 ({instance})");
                    return JArray.FromObject(resultList).ToString();
                }
                else
                {
                    return $"错误: SearXNG返回HTTP {(int)response.StatusCode}";
                }
            }
            catch(Exception e)
            {
                return $"错误: {e.Message}";
            }
        }
    }
}
