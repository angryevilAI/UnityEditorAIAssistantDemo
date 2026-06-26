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
        public string SearchAssetsByName(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string searchName = argsJson["name"]?.ToString();

                if (string.IsNullOrEmpty(searchName))
                    return Utility.Fail("Please provide the asset name to search for.");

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
                    return Utility.Success(JsonConvert.SerializeObject(new { message = $"No assets found named '{searchName}'.", count = 0 }));

                var resultObj = new
                {
                    message = $"Found {results.Count} asset(s) named '{searchName}'.",
                    count = results.Count,
                    results = results
                };

                return Utility.Success(JsonConvert.SerializeObject(resultObj, Formatting.Indented));
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error searching for assets: {e.Message}");
            }
        }
    }
}
