using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace UnityEditorAIAssistant.Tools
{
    public partial class SystemTool:IToolProvider
    {
        private IToolEnvironment _toolEnvironment;
        public void RegisterTools(ToolRegister toolRegister)
        {
            _toolEnvironment = toolRegister.ToolEnvironment;
            toolRegister.AddAsyncTool("WebSearch","通过SearXNG/Tavily搜索引擎获取信息，支持图片搜索",new ToolArguments
            {
                properties=new Dictionary<string,ToolProperty>
                {
                    {"query", new ToolProperty(ToolType.String,"主要的搜索查询字符串")},
                    {"categories",new ToolProperty(ToolType.String,"搜索内容类别，如 general、news、social_media、images（图片搜索）等，默认 general")},
                    {"language",new ToolProperty(ToolType.String,"搜索结果的语言，如 zh-CN、en等，默认 zh-CN")},
                    {"pageno",new ToolProperty(ToolType.Integer,"要返回的结果页码，默认为1")},
                    {"include_images",new ToolProperty(ToolType.Boolean,"仅 Tavily 引擎生效：是否同时返回图片结果，默认 false")}
                },
                required = new string [] {"query"}
            },WebSearch);
            
            toolRegister.AddAsyncTool("WebFetch","访问网页并获取内容（类似curl）",new ToolArguments
            {
                properties=new Dictionary<string,ToolProperty>
                {
                    {"url", new ToolProperty(ToolType.String,"要访问的网页URL")},
                    {"timeout", new ToolProperty(ToolType.Integer,"超时时间（秒），默认15")},
                    {"max_length", new ToolProperty(ToolType.Integer,"返回内容最大长度，默认5000")},
                    {"user_agent", new ToolProperty(ToolType.String,"自定义User-Agent，可选")}
                },
                required = new string [] {"url"}
            },WebFetch);

            toolRegister.AddSyncTool("GetLocalTime","获取计算机本地时间（日期、时间、星期等）",null,GetLocalTime);
        }
    }
}