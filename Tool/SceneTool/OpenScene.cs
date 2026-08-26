using UnityEngine;
using UnityEditor;
using System;
using Newtonsoft.Json.Linq;
using UnityEditor.SceneManagement;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class SceneTool
    {
        private string OpenScene(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if(!argsJson.ContainsKey("scene_path"))
                {
                    return Utility.Fail("Parameter error: 'scene_path' is required.");
                }
                string scenePath = argsJson["scene_path"].ToString().Replace('\\','/');
                if(!Utility.IsPathInProject(scenePath))
                {
                    return Utility.Fail("Not allowed to operate on files outside the project.");
                }
                if (!scenePath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                {
                    return Utility.Fail($"The path '{scenePath}' is not a valid Unity scene file (.unity).");
                }
                SceneAsset sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
                if(sceneAsset == null)
                {
                    return Utility.Fail($"Scene not found at path: {scenePath}");
                }
                if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return Utility.Fail("User cancelled scene loading due to unsaved changes.");
                }
                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_scene_open_scene_title"),
                    LocalizationManager.TrFormat("dialog_scene_open_scene_msg",scenePath),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel"));
                if(confirm)
                {
                    EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    return Utility.Success($"Successfully loaded scene: {scenePath}");
                }
                else
                {
                    return Utility.Fail("User cancelled openscene");
                }
            }
            catch(Exception e)
            {
                return Utility.Fail($"Error:{e.Message}");
            }

        }
    }
}