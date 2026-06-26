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
                return Utility.Fail("Web search is not enabled.");
            }
            try
            {
                var argsJson = JObject.Parse(args);
                string url = argsJson["url"]?.ToString();
                
                if(string.IsNullOrEmpty(url))
                {
                    return Utility.Fail("Error: Please provide a URL to fetch.");
                }

                int timeout = argsJson["timeout"]?.ToObject<int>() ?? 15;
                string userAgent = argsJson["user_agent"]?.ToString() ?? "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36";

                using (HttpClient httpClient = new HttpClient())
                {
                    httpClient.Timeout = TimeSpan.FromSeconds(timeout);
                    httpClient.DefaultRequestHeaders.Add("User-Agent", userAgent);
                    
                    Debug.Log($"Fetching: {url}");
                    var response = await httpClient.GetAsync(url);
                    
                    if (response.IsSuccessStatusCode)
                    {
                        string content = await response.Content.ReadAsStringAsync();
                        
                        int maxLength = argsJson["max_length"]?.ToObject<int>() ?? 5000;
                        if (content.Length > maxLength)
                        {
                            content = content.Substring(0, maxLength) + $"\n\n... (content too long, truncated. Total length: {content.Length} chars)";
                        }
                        
                        string result = $"Successfully fetched: {url}\n";
                        result += $"Status code: {(int)response.StatusCode}\n";
                        result += $"Content length: {content.Length} chars\n\n";
                        result += content;
                        
                        return Utility.Success(result);
                    }
                    else
                    {
                        return Utility.Fail($"Fetch failed: HTTP {(int)response.StatusCode} - {response.ReasonPhrase}");
                    }
                }
            }
            catch (TaskCanceledException)
            {
                return Utility.Fail("Request timed out. The target website is too slow or not responding.");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error fetching URL: {e.Message}");
            }
        }
    }
}
