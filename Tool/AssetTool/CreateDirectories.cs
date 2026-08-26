using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Text;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        public string CreateDirectories(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("paths"))
                    return Utility.Fail("Please provide the 'paths' parameter (folder path list).");

                var pathsArray = argsJson["paths"] as JArray;
                if (pathsArray == null || pathsArray.Count == 0)
                    return Utility.Fail("The folder path list cannot be empty.");

                StringBuilder resultBuilder = new StringBuilder();
                int successCount = 0;
                int failCount = 0;

                StringBuilder confirmMsg = new StringBuilder();
                confirmMsg.AppendLine(LocalizationManager.TrFormat("dialog_asset_create_dirs_msg", pathsArray.Count));
                confirmMsg.AppendLine();
                foreach (var pathToken in pathsArray)
                {
                    confirmMsg.AppendLine($"  \u2022 {pathToken}");
                }
                confirmMsg.AppendLine();
                confirmMsg.Append(LocalizationManager.Tr("dialog_ask_execute"));

                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_asset_create_dirs_title"),
                    confirmMsg.ToString(),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );

                if (!confirm)
                    return Utility.Fail("User cancelled the batch folder creation operation.");

                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var pathToken in pathsArray)
                    {
                        try
                        {
                            string path = pathToken.ToString().Replace("\\", "/");

                            if (!Utility.IsPathInProject(path))
                            {
                                resultBuilder.AppendLine($"[Skipped] {path} - Can only create folders under Assets.");
                                failCount++;
                                continue;
                            }

                            if (AssetDatabase.IsValidFolder(path))
                            {
                                resultBuilder.AppendLine($"[Skipped] {path} - Already exists.");
                                failCount++;
                                continue;
                            }

                            string parentPath = Path.GetDirectoryName(path).Replace("\\", "/");
                            string folderName = Path.GetFileName(path);

                            if (!AssetDatabase.IsValidFolder(parentPath))
                            {
                                CreateDirectoryRecursive(parentPath);
                            }

                            string guid = AssetDatabase.CreateFolder(parentPath, folderName);
                            if (string.IsNullOrEmpty(guid))
                            {
                                resultBuilder.AppendLine($"[Failed] {path}");
                                failCount++;
                            }
                            else
                            {
                                resultBuilder.AppendLine($"[Success] {path}");
                                successCount++;
                            }
                        }
                        catch (Exception ex)
                        {
                            resultBuilder.AppendLine($"[Failed] {ex.Message}");
                            failCount++;
                        }
                    }
                }
                finally
                {
                    AssetDatabase.StopAssetEditing();
                }

                if (successCount > 0)
                {
                    _toolEnvironment.NotifyAssetModified();
                }

                return Utility.Success($"Batch folder creation completed: {successCount} succeeded, {failCount} failed.\n{resultBuilder.ToString()}");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error: {e.Message}");
            }
        }

        private void CreateDirectoryRecursive(string path)
        {
            if (string.IsNullOrEmpty(path) || path == "Assets")
                return;

            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            if (!AssetDatabase.IsValidFolder(parent))
                CreateDirectoryRecursive(parent);

            string folderName = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }
}
