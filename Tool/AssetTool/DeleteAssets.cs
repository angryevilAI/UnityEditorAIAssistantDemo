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
        public string DeleteAssets(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("assetPaths"))
                    return Utility.Fail("Please provide the 'assetPaths' parameter (asset path list).");

                var pathsArray = argsJson["assetPaths"] as JArray;
                if (pathsArray == null || pathsArray.Count == 0)
                    return Utility.Fail("The asset path list cannot be empty.");

                StringBuilder resultBuilder = new StringBuilder();
                int successCount = 0;
                int failCount = 0;

                StringBuilder confirmMsg = new StringBuilder();
                confirmMsg.AppendLine(LocalizationManager.TrFormat("dialog_asset_delete_assets_msg", pathsArray.Count));
                confirmMsg.AppendLine();
                foreach (var pathToken in pathsArray)
                {
                    string path = pathToken.ToString();
                    confirmMsg.AppendLine($" {path}");
                }
                confirmMsg.AppendLine();
                confirmMsg.Append(LocalizationManager.Tr("dialog_asset_delete_assets_warn"));
                confirmMsg.AppendLine();
                confirmMsg.Append(LocalizationManager.Tr("dialog_asset_delete_assets_ask"));

                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_asset_delete_assets_title"),
                    confirmMsg.ToString(),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );

                if (!confirm)
                    return Utility.Fail("User cancelled the batch delete operation.");

                foreach (var pathToken in pathsArray)
                {
                    try
                    {
                        string assetPath = pathToken.ToString().Replace("\\", "/");

                        if (!Utility.IsPathInProject(assetPath))
                        {
                            resultBuilder.AppendLine($"[Skipped] {assetPath} - Not allowed to operate outside the project.");
                            failCount++;
                            continue;
                        }

                        string absPath = Path.GetFullPath(Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath));
                        if (!File.Exists(absPath) && !AssetDatabase.IsValidFolder(assetPath))
                        {
                            resultBuilder.AppendLine($"[Skipped] {assetPath} - Asset does not exist.");
                            failCount++;
                            continue;
                        }

                        bool success = AssetDatabase.MoveAssetToTrash(assetPath);
                        if (success)
                        {
                            resultBuilder.AppendLine($"[Success] {assetPath}");
                            successCount++;
                        }
                        else
                        {
                            resultBuilder.AppendLine($"[Failed] {assetPath}");
                            failCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        resultBuilder.AppendLine($"[Failed] {ex.Message}");
                        failCount++;
                    }
                }

                if (successCount > 0)
                {
                    _toolEnvironment.NotifyAssetModified();
                }

                return Utility.Success($"Batch delete completed: {successCount} succeeded, {failCount} failed.\n{resultBuilder}\nIf C# code was deleted, you MUST stop this conversation to let Unity refresh assets!");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error: {e.Message}");
            }
        }
    }
}
