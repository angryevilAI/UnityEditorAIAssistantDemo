using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class ScriptableObjectTool
    {
        public string CreateScriptableObject(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string typeName = argsJson["typeName"]?.ToString();
                string savePath = argsJson["savePath"]?.ToString();

                if (string.IsNullOrEmpty(typeName))
                    return Utility.Fail("Parameter error: 'typeName' is required. Provide the full class name (e.g. 'MissionDataSO').");

                if (string.IsNullOrEmpty(savePath))
                    return Utility.Fail("Parameter error: 'savePath' is required.");

                string absPath = Utility.GetSafeAbsolutePath(savePath);
                if (absPath == null)
                    return Utility.Fail("Not allowed to write to paths outside the project!");

                if (!savePath.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                    savePath += ".asset";

                if (File.Exists(absPath))
                    return Utility.Fail($"Asset already exists at {savePath}");

                Type targetType = Utility.FindType(typeName);
                if (targetType == null)
                    return Utility.Fail($"Cannot find type '{typeName}'. Make sure the class name is correct and the script is compiled.");

                if (!typeof(ScriptableObject).IsAssignableFrom(targetType))
                    return Utility.Fail($"'{typeName}' is not a ScriptableObject. Only ScriptableObject types can be created.");

                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    "AI Operation Confirmation - Create ScriptableObject",
                    $"Are you sure you want to create a ScriptableObject?\n\nType: {typeName}\nPath: {savePath}",
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );
                if (!confirm)
                    return Utility.Fail("User cancelled the create ScriptableObject operation.");

                ScriptableObject instance = ScriptableObject.CreateInstance(targetType);
                if (instance == null)
                    return Utility.Fail($"Failed to create instance of '{typeName}'.");

                AssetDatabase.CreateAsset(instance, savePath);
                AssetDatabase.SaveAssets();

                _toolEnvironment.NotifyAssetModified();

                return Utility.Success($"ScriptableObject created successfully!\nType: {typeName}\nPath: {savePath}");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error creating ScriptableObject: {e.Message}");
            }
        }
    }
}
