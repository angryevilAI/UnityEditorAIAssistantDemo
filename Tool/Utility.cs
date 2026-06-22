using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using Newtonsoft.Json;

namespace UnityEditorAIAssistant.Tools
{
    public static class Utility
    {
        /// <summary>
        /// 是否已确认本轮所有操作（跳过后续弹窗确认）
        /// </summary>
        public static bool ConfirmAllRemaining { get; set; } = false;

        /// <summary>
        /// 重置确认全部标记（每轮新对话开始时调用）
        /// </summary>
        public static void ResetConfirmAllFlag()
        {
            ConfirmAllRemaining = false;
        }

        /// <summary>
        /// 显示带有"确认本轮所有操作"选项的弹窗。
        /// 如果 ConfirmAllRemaining 为 true，则直接返回 true 不弹窗。
        /// </summary>
        /// <param name="title">弹窗标题</param>
        /// <param name="message">弹窗消息</param>
        /// <param name="okText">确认按钮文本</param>
        /// <param name="cancelText">取消按钮文本</param>
        /// <param name="allText">"确认本轮所有操作"按钮文本</param>
        /// <returns>true=确认执行, false=取消</returns>
        public static bool ShowConfirmDialog(string title, string message, string okText, string cancelText, string allText = "确认本轮所有操作")
        {
            if (ConfirmAllRemaining)
                return true;

            int result = EditorUtility.DisplayDialogComplex(title, message, okText, cancelText, allText);
            // DisplayDialogComplex 返回值: 0=第一个按钮(确定), 1=第二个按钮(取消), 2=第三个按钮(附加)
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

        /// <summary>
        /// 返回成功状态的 JSON 结果
        /// </summary>
        public static string Success(string content) => JsonConvert.SerializeObject(new { state = "success", content });

        /// <summary>
        /// 返回失败状态的 JSON 结果
        /// </summary>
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
