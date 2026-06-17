using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        /// <summary>
        /// 通过资产名称在项目中搜索匹配的资产路径。
        /// 支持同名资产，会返回所有匹配结果。
        /// </summary>
        public string SearchAssetsByName(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string searchName = argsJson["name"]?.ToString();

                if (string.IsNullOrEmpty(searchName))
                    return Utility.Fail("请提供要搜索的资产名称");

                string[] guids = AssetDatabase.FindAssets(searchName);

                List<object> results = new List<object>();

                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);

                    if (path.StartsWith("Packages/"))
                        continue;

                    string fileName = Path.GetFileNameWithoutExtension(path);

                    if (fileName.Equals(searchName, StringComparison.OrdinalIgnoreCase))
                    {
                        results.Add(new
                        {
                            full_path = path,
                            is_folder = AssetDatabase.IsValidFolder(path)
                        });
                    }
                }

                if (results.Count == 0)
                    return Utility.Success(JsonConvert.SerializeObject(new { message = $"未找到名为 '{searchName}' 的资产", count = 0 }));

                var resultObj = new
                {
                    message = $"找到 {results.Count} 个名为 '{searchName}' 的资产",
                    count = results.Count,
                    results = results
                };

                return Utility.Success(JsonConvert.SerializeObject(resultObj, Formatting.Indented));
            }
            catch (Exception e)
            {
                return Utility.Fail($"搜索资产时发生错误：{e.Message}");
            }
        }
    }
}
