using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        public async Task<string> WriteFiles(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("files"))
                    return Utility.Fail("Please provide the 'files' parameter (file list).");

                var filesArray = argsJson["files"] as JArray;
                if (filesArray == null || filesArray.Count == 0)
                    return Utility.Fail("The file list cannot be empty.");

                StringBuilder resultBuilder = new StringBuilder();
                int successCount = 0;
                int failCount = 0;

                StringBuilder confirmMsg = new StringBuilder();
                confirmMsg.AppendLine(LocalizationManager.TrFormat("dialog_asset_write_files_msg", filesArray.Count));
                confirmMsg.AppendLine();
                foreach (var fileToken in filesArray)
                {
                    var fileObj = fileToken as JObject;
                    if (fileObj == null || !fileObj.ContainsKey("file_path")) continue;
                    string fp = fileObj["file_path"].ToString();
                    confirmMsg.AppendLine($"{fp}");
                }
                confirmMsg.AppendLine();
                confirmMsg.Append(LocalizationManager.Tr("dialog_asset_write_files_ask"));

                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_asset_write_files_title"),
                    confirmMsg.ToString(),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );

                if (!confirm)
                    return Utility.Fail("User cancelled the batch write operation.");

                foreach (var fileToken in filesArray)
                {
                    try
                    {
                        var fileObj = fileToken as JObject;
                        if (fileObj == null || !fileObj.ContainsKey("file_path") || !fileObj.ContainsKey("content") || !fileObj.ContainsKey("write_type"))
                        {
                            failCount++;
                            resultBuilder.AppendLine($"Write operation #{successCount + failCount} failed. Missing file_path, content, or write_type parameter.");
                            continue;
                        }

                        var filePath = fileObj["file_path"].ToString();
                        var content = fileObj["content"].ToString();
                        var write_type = fileObj["write_type"].ToString();
                        if (write_type != "replace" && write_type != "overwrite")
                        {
                            failCount++;
                            resultBuilder.AppendLine($"Write operation #{successCount + failCount} failed. write_type must be 'replace' or 'overwrite', got '{write_type}'.");
                            continue;
                        }

                        string absFilePath = Utility.GetSafeAbsolutePath(filePath);
                        if (absFilePath == null)
                        {
                            failCount++;
                            resultBuilder.AppendLine($"Write operation #{successCount + failCount} failed. {filePath} - Not allowed to write outside the project.");
                            continue;
                        }

                        Directory.CreateDirectory(Path.GetDirectoryName(absFilePath));
                        string replaceContent = null;

                        if (write_type == "replace")
                        {
                            if (!fileObj.ContainsKey("replace_content"))
                            {
                                failCount++;
                                resultBuilder.AppendLine($"Write operation #{successCount + failCount} failed. replace mode requires 'replace_content' parameter.");
                                continue;
                            }

                            if (!File.Exists(absFilePath))
                            {
                                failCount++;
                                resultBuilder.AppendLine($"Write operation #{successCount + failCount} failed. {filePath} does not exist. Use 'overwrite' mode to create new files.");
                                continue;
                            }

                            replaceContent = fileObj["replace_content"].ToString();
#if UNITY_2021_2_OR_NEWER
                            string originalText = await File.ReadAllTextAsync(absFilePath);
#else
                            string originalText = File.ReadAllText(absFilePath);
#endif
                            string originalNormText = originalText.Replace("\r\n", "\n");
                            string replaceNormText = replaceContent.Replace("\r\n", "\n");
                            if (!originalNormText.Contains(replaceNormText))
                            {
                                failCount++;
                                resultBuilder.AppendLine($"Write operation #{successCount + failCount} failed. {filePath} - Could not find the specified replace_content block in the original file. Check for indentation mismatches.");
                                continue;
                            }
                            string newText = originalNormText.Replace(replaceNormText, content);
#if UNITY_2021_2_OR_NEWER
                            await File.WriteAllTextAsync(absFilePath, newText);
#else
                            File.WriteAllText(absFilePath, newText);
#endif
                        }
                        else
                        {
#if UNITY_2021_2_OR_NEWER
                            await File.WriteAllTextAsync(absFilePath, content);
#else
                            File.WriteAllText(absFilePath, content);
#endif
                        }
                        successCount++;
                        resultBuilder.AppendLine($"Write operation #{successCount + failCount} succeeded. {filePath}");
                    }
                    catch (Exception ex)
                    {
                        failCount++;
                        resultBuilder.AppendLine($"Write operation #{successCount + failCount} failed. Error: {ex.Message}");
                    }
                }

                if (successCount > 0)
                {
                    _toolEnvironment.NotifyAssetModified();
                }

                return Utility.Success($"Batch write completed: {successCount} succeeded, {failCount} failed.\n{resultBuilder}\nIf C# code was written, you MUST stop this conversation to let Unity refresh assets!");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error: {e.Message}");
            }
        }
    }
}
