using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class AssetTool
    {
        /// <summary>
        /// 使用 AssetDatabase API 获取指定目录下的所有资产信息
        /// </summary>
        public static string GetAllAssetsInDirectory(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string directoryPath;

                if (argsJson.ContainsKey("directory"))
                {
                    directoryPath = argsJson["directory"].ToString().Replace("\\", "/");
                    if (!directoryPath.StartsWith("Assets/") && directoryPath != "Assets")
                        return "路径必须以 Assets 开头（相对路径）";

                    if (!AssetDatabase.IsValidFolder(directoryPath))
                        return "目录不存在";
                }
                else
                {
                    directoryPath = "Assets";
                }

                List<string> resultList = new List<string>();

                // 使用 AssetDatabase.GetSubFolders 获取子文件夹
                string[] subFolders = AssetDatabase.GetSubFolders(directoryPath);
                foreach (var folderPath in subFolders)
                {
                    string folderName = Path.GetFileName(folderPath);
                    resultList.Add($"文件名:{folderName},文件类型:文件夹");
                }

                // 使用 AssetDatabase.FindAssets 获取资产文件
                string[] guids = AssetDatabase.FindAssets("", new[] { directoryPath });
                HashSet<string> processedAssets = new HashSet<string>();

                foreach (var guid in guids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    if (assetPath == directoryPath) continue;

                    string relativePath = assetPath.Substring(directoryPath.Length).TrimStart('/');
                    if (relativePath.Contains("/")) continue;

                    if (processedAssets.Contains(relativePath)) continue;
                    processedAssets.Add(relativePath);

                    string fileName = Path.GetFileName(assetPath);
                    string extension = Path.GetExtension(assetPath);

                    if (string.IsNullOrEmpty(extension))
                        continue;

                    resultList.Add($"文件名:{fileName},文件类型:{extension}");
                }

                return JsonConvert.SerializeObject(resultList);
            }
            catch (Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }
    }
}
