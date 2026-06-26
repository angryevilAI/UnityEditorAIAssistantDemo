using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using Newtonsoft.Json;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public static class Utility
    {
        public static bool ConfirmAllRemaining { get; set; } = false;

        public static void ResetConfirmAllFlag()
        {
            ConfirmAllRemaining = false;
        }

        public static bool ShowConfirmDialog(string title, string message, string okText, string cancelText, string allText = null)
        {
            if (ConfirmAllRemaining)
                return true;

            if (string.IsNullOrEmpty(allText))
                allText = LocalizationManager.Tr("confirm_all_operations");

            int result = EditorUtility.DisplayDialogComplex(title, message, okText, cancelText, allText);
            if (result == 0)
                return true;
            else if (result == 2)
            {
                ConfirmAllRemaining = true;
                return true;
            }
            else
                return false;
        }

        public static string Success(string content) => JsonConvert.SerializeObject(new { state = "success", content });

        public static string Fail(string content) => JsonConvert.SerializeObject(new { state = "fail", content });

        public static UnityEngine.Object IdToObject(int id)
        {
#if UNITY_6000_0_OR_NEWER
            return EditorUtility.EntityIdToObject(id);
#else
            return EditorUtility.InstanceIDToObject(id);
#endif
        }

        public static int GetGameObjectId(GameObject gameObject)
        {
#if UNITY_6000_0_OR_NEWER
            return gameObject.GetEntityId();
#else
            return gameObject.GetInstanceID();
#endif
        }

        public static Type FindType(string typeName)
        {
            Type type = Type.GetType(typeName);
            if (type != null) return type;

            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(typeName);
                if (type != null) return type;

                if (!typeName.Contains("."))
                {
                    type = assembly.GetType("UnityEngine." + typeName);
                    if (type != null) return type;

                    type = assembly.GetType("UnityEngine.UI." + typeName);
                    if (type != null) return type;
                }
            }
            return null;
        }

        public static bool IsPathInProject(string relativePath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string absPath = Path.GetFullPath(Path.Combine(projectRoot, relativePath));
            return absPath.StartsWith(projectRoot);
        }

        public static string GetSafeAbsolutePath(string relativePath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string absPath = Path.GetFullPath(Path.Combine(projectRoot, relativePath));
            if (!absPath.StartsWith(projectRoot)) return null;
            return absPath;
        }
    }
}
