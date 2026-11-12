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
            bool canUseWebSearch = _toolEnvironment.Config.EnableWebSearch;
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
                        return await SearchTavily(argsJson, query);
                    case "searxng":
                        return await SearchWithSearXNG(argsJson, query);
                    case "deepseek":
                        return Utility.Fail("Not suuport this method yet.");
                    default:
                        return Utility.Fail("Unsupport search method.");
                }
            }
            catch (Exception e)
            {
                return Utility.Fail($"WebSearch tool execution error: {e.Message}");
            }
        }

        private async Task<string> SearchTavily(JObject argsJson, string query)
        {
            string apiKey = EditorPrefs.GetString("LLM_WEBSEARCH_TAVILY_KEY", "");
            if (string.IsNullOrEmpty(apiKey))
            {
                return Utility.Fail("Error: Tavily API Key not configured. Please set it in the tool settings.");
            }

            int maxResults = EditorPrefs.GetInt("LLM_WEBSEARCH_TAVILY_MAX", 5);
            string depth = EditorPrefs.GetString("LLM_WEBSEARCH_TAVILY_DEPTH", "basic");
            bool includeImages = argsJson["include_images"]?.ToObject<bool>() ?? false;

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
                        include_images = includeImages,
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

                    // 图片结果：Tavily 的 images 字段是图片 URL 字符串数组
                    if (includeImages)
                    {
                        var images = resultJson["images"]?.Children() ?? Enumerable.Empty<JToken>();
                        foreach (var img in images.Take(10))
                        {
                            string imgUrl = img?.ToString() ?? "";
                            resultList.Add(new Dictionary<string, string>
                            {
                                {"title", imgUrl},
                                {"url", imgUrl},
                                {"content", "image"},
                                {"engine", "tavily-image"}
                            });
                        }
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

                    // 图片搜索（categories=images）：SearXNG 的图片结果就在 results 数组中（元素带 img_src / template=images.html）
                    if (categories == "images")
                    {
                        // 取图片结果：优先 images 数组（个别版本），否则用 results 数组
                        var imageResults = results["images"]?.Children() ?? Enumerable.Empty<JToken>();
                        if (!imageResults.Any())
                        {
                            imageResults = results["results"]?.Children() ?? Enumerable.Empty<JToken>();
                        }

                        var imageList = new List<Dictionary<string, string>>();
                        foreach (var img in imageResults.Take(20))
                        {
                            string imgSrc = img["img_src"]?.ToString() ?? "";
                            if (string.IsNullOrEmpty(imgSrc)) continue; // 跳过非图片结果
                            imageList.Add(new Dictionary<string, string>
                            {
                                { "title", img["title"]?.ToString() ?? "" },
                                { "url", img["url"]?.ToString() ?? "" },
                                { "img_src", imgSrc },
                                { "thumbnail_src", img["thumbnail_src"]?.ToString() ?? "" },
                                { "resolution", img["resolution"]?.ToString() ?? "" },
                                { "engine", img["engine"]?.ToString() ?? "" },
                                { "instance", instance }
                            });
                        }
                        Debug.Log($"Image search successful ({instance}), found {imageList.Count} images");
                        return Utility.Success(JArray.FromObject(imageList).ToString());
                    }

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
