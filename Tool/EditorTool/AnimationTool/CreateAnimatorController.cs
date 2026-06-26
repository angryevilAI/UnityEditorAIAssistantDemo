using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string CreateAnimatorController(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                string savePath = argsJson["savePath"]?.ToString();

                if (string.IsNullOrEmpty(savePath))
                    return Utility.Fail("Error: Missing required parameter 'savePath' (Controller save path).");

                if (!savePath.EndsWith(".controller"))
                    savePath += ".controller";

                string saveDir = Path.GetDirectoryName(savePath.Replace('/', '\\'));
                if (!Utility.IsPathInProject(saveDir))
                    return Utility.Fail("Error: Save path is not inside the Unity project directory.");

                string saveDirFull = Utility.GetSafeAbsolutePath(saveDir);
                if (!Directory.Exists(saveDirFull))
                {
                    Directory.CreateDirectory(saveDirFull);
                    AssetTool.AssetModificationTracker.MarkAssetModified();
                }

                bool fileExists = File.Exists(Path.Combine(Directory.GetParent(Application.dataPath).FullName, savePath));
                if (fileExists)
                    return Utility.Fail($"Error: A file already exists at '{savePath}'. Please use a different path or delete the existing file.");

                bool confirmed = Utility.ShowConfirmDialog(
                    LocalizationManager.Tr("dialog_animator_create_controller_title"),
                    LocalizationManager.Tr("dialog_animator_create_controller_msg") + "\n\n" +
                    LocalizationManager.TrFormat("dialog_animator_create_controller_path", savePath),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel"));

                if (!confirmed)
                    return Utility.Fail("User cancelled creating Animator Controller.");

                var controller = AnimatorController.CreateAnimatorControllerAtPath(savePath);
                if (controller == null)
                    return Utility.Fail($"Error: Failed to create Animator Controller at path -> {savePath}");

                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();

                string resultMsg = $"Successfully created Animator Controller!\n" +
                    $" Save path: {savePath}\n" +
                    $" Includes a default Base Layer state machine";

                return Utility.Success(resultMsg);
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"Internal error creating Animator Controller: {e.Message}\n{e.StackTrace}");
            }
        }
    }
}
