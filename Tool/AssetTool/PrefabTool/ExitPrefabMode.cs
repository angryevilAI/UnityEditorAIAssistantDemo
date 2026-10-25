using System;
using UnityEditor.SceneManagement;
using UnityEditor;
namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        private string ExitPrefabMode(string args)
        {
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    return Utility.Fail("Cannot exit Prefab Mode while in Play Mode.");

                var currentStage = StageUtility.GetCurrentStage();
                if (currentStage is not PrefabStage currentPrefabStage)
                    return Utility.Fail("Not currently in Prefab Mode.");

                if (currentPrefabStage.scene.isDirty)
                {
                    bool saved = EditorSceneManager.SaveScene(currentPrefabStage.scene);
                    if (!saved)
                        return Utility.Fail($"Failed to save Prefab Stage for '{currentPrefabStage.assetPath}'.");
                }

                StageUtility.GoToMainStage();

                return Utility.Success($"Exited Prefab Mode from '{currentPrefabStage.assetPath}'.");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error: {e.Message}");
            }
        }
    }
}
