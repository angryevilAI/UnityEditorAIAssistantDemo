using System;
using Newtonsoft.Json.Linq;
using UnityEditor.SceneManagement;
using UnityEditor;
namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        private string EnterPrefabMode(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string path =  argsJson["path"]?.ToString();
                if(string.IsNullOrEmpty(path))
                {
                    return Utility.Fail("Parameter error: 'path' is required.");
                }
                if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                {
                    return Utility.Fail($"'{path}' is not a valid .prefab path.");
                }
                if(!Utility.IsPathInProject(path))
                {
                    return Utility.Fail($"'{path}' is not inside the Unity project.");
                }
                if(EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    return Utility.Fail("Cannot open Prefab Mode while in Play Mode.");
                }
                var currentStage = StageUtility.GetCurrentStage();
                if(currentStage is PrefabStage currentPrefabStage)
                {
                    if(currentPrefabStage.scene.isDirty)
                    {
                        bool saved = EditorSceneManager.SaveScene(currentPrefabStage.scene);
                        if(!saved)
                        {
                            return Utility.Fail($"Failed to save Prefab Stage for '{currentPrefabStage.assetPath}'.");
                        }
                    }
                    StageUtility.GoToMainStage();
                }
                var prefabStage = PrefabStageUtility.OpenPrefab(path);
                if(prefabStage == null || prefabStage.assetPath != path)
                {
                    return Utility.Fail($"Failed to open Prefab Mode for '{path}'.");
                }
                return Utility.Success("Enter Prefab Mode Success.");
            }
            catch(Exception e)
            {
                return Utility.Fail($"Error: {e.Message}");
            }
        }
    }
}
