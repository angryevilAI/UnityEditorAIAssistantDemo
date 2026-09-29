using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using Newtonsoft.Json;
using UnityEditorAIAssistant.Localization;
using System.Collections.Generic;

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

        /// <summary>
        /// 工具执行成功的返回值（纯文本）。
        /// 需要同时把图片交给模型时用 SuccessWithImages。
        /// 注意：本方法必须保持返回 string——绝大多数工具方法的声明就是 public string Xxx(string args)。
        /// </summary>
        public static string Success(string content)
        {
            return JsonConvert.SerializeObject(new { state = "success", content });
        }

        /// <summary>
        /// 工具执行成功、并且要把图片一起交给模型的返回值。
        /// 返回的是 Chat Completions 的内容块数组：文本块沿用 {"state","content"} 结构
        /// （对话区的工具折叠面板仍能正常解析），图片块为 image_url，
        /// 由 Core 拆成 MessageContent 的图片部分，随该条 tool 消息发给模型。
        /// </summary>
        /// <param name="content">给模型的文字说明</param>
        /// <param name="imageDataUrls">图片：完整 data URL（data:image/png;base64,...）或 http(s) 链接；传裸 base64 会按 PNG 补前缀</param>
        /// <param name="detail">图片精度：high/original 保留原图（截图排查用），low 会压到 512x512 更省 token</param>
        public static object SuccessWithImages(string content, string[] imageDataUrls, string detail = "high")
        {
            List<object> toolResults = new List<object>();

            if (!string.IsNullOrEmpty(content))
            {
                toolResults.Add(new
                {
                    type = "text",
                    text = JsonConvert.SerializeObject(new { state = "success", content })
                });
            }

            if (imageDataUrls != null)
            {
                foreach (var url in imageDataUrls)
                {
                    if (string.IsNullOrEmpty(url)) continue;

                    toolResults.Add(new
                    {
                        type = "image_url",
                        image_url = new
                        {
                            url = NormalizeImageUrl(url),
                            detail = string.IsNullOrEmpty(detail) ? "high" : detail
                        }
                    });
                }
            }

            return toolResults;
        }

        /// <summary>
        /// 补齐图片地址：裸 base64 按 PNG 补上 data URL 前缀。
        /// 服务端只认 http(s) 链接或 data URL；裸 base64 会被拒，而且本地解析时这张图会被静默丢弃。
        /// </summary>
        private static string NormalizeImageUrl(string imageUrl)
        {
            if (imageUrl.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return imageUrl;
            if (imageUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) return imageUrl;
            if (imageUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return imageUrl;

            return "data:image/png;base64," + imageUrl;
        }

        /// <summary>把字节数组转成 data URL（截图等场景可直接用）。</summary>
        public static string ToDataUrl(byte[] bytes, string mimeType = "image/png")
        {
            return "data:" + mimeType + ";base64," + Convert.ToBase64String(bytes);
        }

        public static string Fail(object content) => JsonConvert.SerializeObject(new { state = "fail", content });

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
