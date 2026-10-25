using UnityEngine;
using Newtonsoft.Json.Linq;
using UnityEditor;
using System.IO;
using System;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        /// <summary>
        /// 创建一个预制体。
        /// </summary>
        /// <param name="args"></param>
        /// <returns></returns>
        public string CreatePrefab(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("id"))
                {
                    return Utility.Fail("Parameter error: 'id' is required.");
                }
                if (!argsJson.ContainsKey("save_path"))
                {
                    return Utility.Fail("Parameter error: 'save_path' is required.");
                }
                int id = int.Parse(argsJson["id"].ToString());
                var savePath = argsJson["save_path"].ToString();
                UnityEngine.Object obj = Utility.IdToObject(id);
                if (obj == null) return Utility.Fail($"Object with id {id} does not exist.");
                if(!(obj is GameObject gameObject)) return Utility.Fail($"Object with id {id} is not a GameObject.");

                string absSavePath = Utility.GetSafeAbsolutePath(savePath);
                if (absSavePath == null)
                {
                    return Utility.Fail("Not allowed to write outside the project.");
                }
                if (!savePath.EndsWith(".prefab"))
                {
                    savePath += ".prefab";
                }

                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_asset_create_prefab_title"),
                    $"{LocalizationManager.Tr("dialog_asset_create_prefab_msg")}\n\nObject: {gameObject.name}\nPath: {savePath}",
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );
                if (!confirm)
                    return Utility.Fail("User cancelled the create prefab operation.");

                PrefabUtility.SaveAsPrefabAsset(gameObject, savePath, out bool success);
                if (!success)
                {
                    return Utility.Fail("Failed to save prefab!");
                }
                _toolEnvironment.NotifyAssetModified();
                return Utility.Success($"Prefab saved successfully at {savePath}");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error: {e.Message}");
            }
        }
    }
}
