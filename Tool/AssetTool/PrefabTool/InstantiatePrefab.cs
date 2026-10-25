using UnityEngine;
using Newtonsoft.Json.Linq;
using UnityEditor;
using System;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        /// <summary>
        /// 在场景中实例化一个预制体。
        /// </summary>
        /// <param name="args"></param>
        /// <returns></returns>
        private string InstantiatePrefab(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("path") || string.IsNullOrEmpty(argsJson["path"]?.ToString()))
                {
                    return Utility.Fail("Parameter error: 'path' is required.");
                }
                string path = argsJson["path"].ToString();

                if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                {
                    return Utility.Fail($"'{path}' is not a valid .prefab path.");
                }
                if (!Utility.IsPathInProject(path))
                {
                    return Utility.Fail($"'{path}' is not inside the Unity project.");
                }

                GameObject parentGO = null;
                if (argsJson.ContainsKey("parent_id") && !string.IsNullOrEmpty(argsJson["parent_id"]?.ToString()))
                {
                    if (!int.TryParse(argsJson["parent_id"].ToString(), out int parentId))
                    {
                        return Utility.Fail("parent_id must be an integer.");
                    }
                    UnityEngine.Object obj = Utility.IdToObject(parentId);
                    if (obj == null)
                    {
                        return Utility.Fail($"Object with id {parentId} does not exist.");
                    }
                    if (!(obj is GameObject go))
                    {
                        return Utility.Fail($"Object with id {parentId} exists but is not a GameObject.");
                    }
                    parentGO = go;
                }

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    return Utility.Fail($"Prefab not found at path: {path}");
                }

                if (!Utility.ShowConfirmDialog(_toolEnvironment,
                        LocalizationManager.Tr("dialog_asset_instantiate_prefab_title", "实例化预制体"),
                        LocalizationManager.TrFormat("dialog_asset_instantiate_prefab_msg",
                            path, parentGO != null ? parentGO.name : "Scene Root"),
                        LocalizationManager.Tr("btn_ok"),
                        LocalizationManager.Tr("btn_cancel")))
                {
                    return Utility.Fail("User cancelled instantiating the prefab.");
                }

                GameObject instance;
                if (parentGO != null)
                {
                    instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parentGO.transform);
                }
                else
                {
                    instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);   // 无父物体：挂到场景根
                }
                if (instance == null)
                {
                    return Utility.Fail("Failed to instantiate the prefab.");
                }

                Undo.RegisterCreatedObjectUndo(instance, "AI Instantiate Prefab");
                string where = parentGO != null ? $"parent: {parentGO.name}" : "scene root";
                return Utility.Success($"Prefab instantiated successfully: {instance.name} ({where})");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error: {e.Message}");
            }
        }
    }
}