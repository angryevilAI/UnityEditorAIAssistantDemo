using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System;
using System.Threading.Tasks;
using System.Net.Http;
using System.Text;
using System.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class SystemTool
    {
        public async Task<string> WebSearch(string args)
        {
            bool canUseWebSearch = EditorPrefs.GetBool("LLM_WEBSEARCH_ENABLE", false);
            if (!canUseWebSearch)
            {
                return Utility.Fail("Web search is not enabled.");
            }
            try
            {
                var argsJson = JObject.Parse(args);
                string query = argsJson["query"]?.ToString();
                if (string.IsNullOrEmpty(query))
                {
                    return Utility.Fail("Search query parameter error.");
                }

                string engine = EditorPrefs.GetString("LLM_WEBSEARCH_ENGINE", "searxng");
                switch (engine)
                {
                    case "tavily":
                        return await SearchTavily(query);
                    case "searxng":
                    default:
                        return await SearchWithSearXNG(argsJson, query);
                }
            }
            catch (Exception e)
            {
                return Utility.Fail($"WebSearch tool execution error: {e.Message}");
            }
        }

        private async Task<string> SearchTavily(string query)
        {
            string apiKey = EditorPrefs.GetString("LLM_WEBSEARCH_TAVILY_KEY", "");
            if (string.IsNullOrEmpty(apiKey))
            {
                return Utility.Fail("Error: Tavily API Key not configured. Please set it in the tool settings.");
            }

            int maxResults = EditorPrefs.GetInt("LLM_WEBSEARCH_TAVILY_MAX", 5);
            string depth = EditorPrefs.GetString("LLM_WEBSEARCH_TAVILY_DEPTH", "basic");

            try
            {
                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);
                    var requestBody = new
                    {
                        api_key = apiKey,
                        query = query,
                        search_depth = depth,
                        include_answer = false,
                        include_images = false,
                        max_results = maxResults
                    };
                    string jsonContent = Newtonsoft.Json.JsonConvert.SerializeObject(requestBody);
                    var response = await client.PostAsync(
                        "https://api.tavily.com/search",
                        new StringContent(jsonContent, Encoding.UTF8, "application/json")
                    );

                    if (!response.IsSuccessStatusCode)
                    {
                        return Utility.Fail($"Tavily request failed: HTTP {(int)response.StatusCode}");
                    }

                    string content = await response.Content.ReadAsStringAsync();
                    var resultJson = JObject.Parse(content);
                    var results = resultJson["results"]?.Children() ?? Enumerable.Empty<JToken>();

                    var resultList = new List<Dictionary<string, string>>();
                    foreach (var r in results)
                    {
                        resultList.Add(new Dictionary<string, string>
                        {
                            {"title", r["title"]?.ToString() ?? ""},
                            {"url", r["url"]?.ToString() ?? ""},
                            {"content", r["content"]?.ToString() ?? ""},
                            {"engine", "tavily"}
                        });
                    }

                    return Utility.Success(JArray.FromObject(resultList).ToString());
                }
            }
            catch (Exception e)
            {
                return Utility.Fail($"Tavily search error: {e.Message}");
            }
        }

        private async Task<string> SearchWithSearXNG(JObject argsJson, string query)
        {
            try
            {
                string categories = argsJson["categories"]?.ToString() ?? "general";
                string language = argsJson["language"]?.ToString() ?? "zh-CN";
                int pageno = argsJson["pageno"]?.ToObject<int>() ?? 1;

                string localUrl = EditorPrefs.GetString("LLM_WEBSEARCH_SEARXNG_URL", null);

                if (string.IsNullOrEmpty(localUrl))
                {
                    return Utility.Fail("Error: SearXNG instance URL not configured. Please set it in the tool settings.");
                }

                using (HttpClient httpClient = new HttpClient())
                {
                    httpClient.Timeout = TimeSpan.FromSeconds(10);
                    string resultJson = await TrySearXNGInstance(httpClient, localUrl, query, categories, language, pageno);
                    return resultJson;
                }
            }
            catch (Exception e)
            {
                return Utility.Fail($"SearXNG search error: {e.Message}");
            }
        }

        private async Task<string> TrySearXNGInstance(HttpClient httpClient, string instance, string query, string categories, string language, int pageno)
        {
            if (string.IsNullOrEmpty(instance))
            {
                return Utility.Fail("Error: SearXNG instance URL not configured.");
            }

            try
            {
                string url = $"{instance.TrimEnd('/')}/search?q={Uri.EscapeDataString(query)}" +
                    $"&categories={categories}" +
                    $"&language={language}" +
                    $"&pageno={pageno}" +
                    $"&format=json";

                Debug.Log($"Attempting SearXNG instance: {instance}");
                var response = await httpClient.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    string content = await response.Content.ReadAsStringAsync();
                    var results = JObject.Parse(content);

                    var searchResults = results["results"]?.Children() ?? Enumerable.Empty<JToken>();
                    var resultList = new List<Dictionary<string, string>>();

                    foreach (var result in searchResults.Take(10))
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
                    Debug.Log($"Search successful ({instance})");
                    return Utility.Success(JArray.FromObject(resultList).ToString());
                }
                else
                {
                    return Utility.Fail($"Error: SearXNG returned HTTP {(int)response.StatusCode}");
                }
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error: {e.Message}");
            }
        }
    }
}
