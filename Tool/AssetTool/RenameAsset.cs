using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        public string RenameAsset(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                if (!argsJson.ContainsKey("path") || !argsJson.ContainsKey("new_name"))
                    return Utility.Fail("Please provide 'path' (asset path) and 'new_name' (new name) parameters.");

                string assetPath = argsJson["path"].ToString().Replace("\\", "/");
                string newName = argsJson["new_name"].ToString();

                if (string.IsNullOrEmpty(assetPath))
                    return Utility.Fail("Asset path cannot be empty.");

                if (string.IsNullOrEmpty(newName))
                    return Utility.Fail("New name cannot be empty.");

                if (!Utility.IsPathInProject(assetPath))
                    return Utility.Fail("Not allowed to operate on files outside the project.");

                UnityEngine.Object obj = AssetDatabase.LoadMainAssetAtPath(assetPath);
                if (obj == null)
                    return Utility.Fail($"Asset not found: {assetPath}");

                if (newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    return Utility.Fail("New name contains invalid characters.");

                string assetType = AssetDatabase.IsValidFolder(assetPath) ? LocalizationManager.Tr("type_folder") : LocalizationManager.Tr("type_file");
                string oldName = Path.GetFileName(assetPath);
                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_asset_rename_title"),
                    LocalizationManager.TrFormat("dialog_asset_rename_msg", assetType) + "\n\n" +
                    LocalizationManager.TrFormat("dialog_asset_rename_detail", oldName, newName, assetPath) + "\n\n" +
                    LocalizationManager.Tr("dialog_asset_rename_ask"),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );

                if (!confirm)
                    return Utility.Fail("User cancelled renaming the asset.");

                string error = AssetDatabase.RenameAsset(assetPath, newName);

                if (!string.IsNullOrEmpty(error))
                    return Utility.Fail($"Rename failed: {error}");

                string parentDir = Path.GetDirectoryName(assetPath).Replace("\\", "/");
                string extension = Path.GetExtension(assetPath);
                string newPath = $"{parentDir}/{newName}{extension}";

                _toolEnvironment.NotifyAssetModified();
                return Utility.Success($"Successfully renamed {assetType}: {oldName} -> {newName} (New path: {newPath})");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error renaming asset: {e.Message}");
            }
        }
    }
}
