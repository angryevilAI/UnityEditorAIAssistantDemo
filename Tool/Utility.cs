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
        /// <summary>
        /// 弹出确认框。auto-approve 状态（“本回合全部确认”）由注入的 IToolEnvironment 提供，
        /// Utility 自身不持有任何状态。
        /// </summary>
        /// <param name="env">当前工具环境（提供 ConfirmAllRemaining 审批状态）</param>
        /// <param name="title">对话框标题</param>
        /// <param name="message">对话框内容</param>
        /// <param name="okText">确认按钮文案</param>
        /// <param name="cancelText">取消按钮文案</param>
        /// <param name="allText">“本轮全部确认”按钮文案（默认取本地化文案）</param>
        public static bool ShowConfirmDialog(IToolEnvironment env, string title, string message, string okText, string cancelText, string allText = null)
        {
            if (env == null) return false;
            if (env.ConfirmAllRemaining)
                return true;

            if (string.IsNullOrEmpty(allText))
                allText = LocalizationManager.Tr("confirm_all_operations");

            int result = EditorUtility.DisplayDialogComplex(title, message, okText, cancelText, allText);
            if (result == 0)
                return true;
            else if (result == 2)
            {
                env.ConfirmAllRemaining = true;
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
