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
        public string GetAllAssetsInDirectory(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string directoryPath;

                if (argsJson.ContainsKey("directory"))
                {
                    directoryPath = argsJson["directory"].ToString().Replace("\\", "/");
                    if (!Utility.IsPathInProject(directoryPath) && directoryPath != "Assets")
                        return Utility.Fail("Path must be inside the project.");

                    if (!AssetDatabase.IsValidFolder(directoryPath))
                        return Utility.Fail("Directory does not exist.");
                }
                else
                {
                    directoryPath = "Assets";
                }

                List<string> resultList = new List<string>();

                string[] subFolders = AssetDatabase.GetSubFolders(directoryPath);
                foreach (var folderPath in subFolders)
                {
                    string folderName = Path.GetFileName(folderPath);
                    resultList.Add($"File name:{folderName},File type:Folder");
                }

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

                    resultList.Add($"File name:{fileName},File type:{extension}");
                }

                return Utility.Success(JsonConvert.SerializeObject(resultList));
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error: {e.Message}");
            }
        }
    }
}
