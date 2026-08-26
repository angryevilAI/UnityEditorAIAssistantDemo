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
        public string MoveDirectories(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("folderMoves"))
                    return Utility.Fail("Please provide the 'folderMoves' parameter (move operation list).");

                var movesArray = argsJson["folderMoves"] as JArray;
                if (movesArray == null || movesArray.Count == 0)
                    return Utility.Fail("The move operation list cannot be empty.");

                StringBuilder resultBuilder = new StringBuilder();
                int successCount = 0;
                int failCount = 0;

                StringBuilder confirmMsg = new StringBuilder();
                confirmMsg.AppendLine(LocalizationManager.TrFormat("dialog_asset_move_dirs_msg", movesArray.Count));
                confirmMsg.AppendLine();
                foreach (var moveToken in movesArray)
                {
                    var moveObj = moveToken as JObject;
                    if (moveObj == null) continue;
                    string from = moveObj.Value<string>("origin_path") ?? "?";
                    string to = moveObj.Value<string>("target_path") ?? "?";
                    confirmMsg.AppendLine($"  \u2022 {from} \u2192 {to}");
                }
                confirmMsg.AppendLine();
                confirmMsg.Append(LocalizationManager.Tr("dialog_ask_execute"));

                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_asset_move_dirs_title"),
                    confirmMsg.ToString(),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );

                if (!confirm)
                    return Utility.Fail("User cancelled the batch folder move operation.");

                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var moveToken in movesArray)
                    {
                        try
                        {
                            var moveObj = moveToken as JObject;
                            if (moveObj == null)
                            {
                                resultBuilder.AppendLine($"[Failed] Invalid move operation format.");
                                failCount++;
                                continue;
                            }

                            string originPath = moveObj.Value<string>("origin_path")?.Replace("\\", "/");
                            string targetPath = moveObj.Value<string>("target_path")?.Replace("\\", "/");

                            if (string.IsNullOrEmpty(originPath) || string.IsNullOrEmpty(targetPath))
                            {
                                resultBuilder.AppendLine($"[Skipped] Missing origin_path or target_path.");
                                failCount++;
                                continue;
                            }

                            if (!Utility.IsPathInProject(originPath))
                            {
                                resultBuilder.AppendLine($"[Skipped] {originPath} - Not allowed to operate outside the project.");
                                failCount++;
                                continue;
                            }

                            if (!AssetDatabase.IsValidFolder(originPath))
                            {
                                resultBuilder.AppendLine($"[Skipped] {originPath} - Folder does not exist.");
                                failCount++;
                                continue;
                            }

                            if (AssetDatabase.IsValidFolder(targetPath))
                            {
                                resultBuilder.AppendLine($"[Skipped] {targetPath} - Target folder already exists.");
                                failCount++;
                                continue;
                            }

                            string absTargetPath = Path.GetFullPath(Path.Combine(Directory.GetParent(Application.dataPath).FullName, targetPath));
                            if (File.Exists(absTargetPath))
                            {
                                resultBuilder.AppendLine($"[Skipped] {targetPath} - Target is occupied by a file.");
                                failCount++;
                                continue;
                            }

                            string targetParent = Path.GetDirectoryName(targetPath).Replace("\\", "/");
                            if (!string.IsNullOrEmpty(targetParent) && !AssetDatabase.IsValidFolder(targetParent))
                            {
                                string absTargetParent = Path.GetFullPath(Path.Combine(Directory.GetParent(Application.dataPath).FullName, targetParent));
                                Directory.CreateDirectory(absTargetParent);
                            }

                            string error = AssetDatabase.MoveAsset(originPath, targetPath);
                            if (!string.IsNullOrEmpty(error))
                            {
                                resultBuilder.AppendLine($"[Failed] {originPath} \u2192 {targetPath}: {error}");
                                failCount++;
                            }
                            else
                            {
                                resultBuilder.AppendLine($"[Success] {originPath} \u2192 {targetPath}");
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

                return Utility.Success($"Batch folder move completed: {successCount} succeeded, {failCount} failed.\n{resultBuilder.ToString()}");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error: {e.Message}");
            }
        }
    }
}
