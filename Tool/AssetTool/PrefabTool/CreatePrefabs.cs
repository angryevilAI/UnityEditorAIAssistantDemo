using UnityEngine;
using Newtonsoft.Json.Linq;
using UnityEditor;
using System.IO;
using System;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        public string CreatePrefab(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("id"))
                {
                    return Utility.Fail("参数错误：必须要传入id");
                }
                if (!argsJson.ContainsKey("save_path"))
                {
                    return Utility.Fail("参数错误：必须要传入save_path");
                }
                int id = int.Parse(argsJson["id"].ToString());
                var savePath = argsJson["save_path"].ToString();
                UnityEngine.Object obj = Utility.IdToObject(id);
                if (obj == null) return Utility.Fail($"id为{id}的对象不存在");
                if(!(obj is GameObject gameObject)) return Utility.Fail($"id为{id}的对象不是GameObject");

                string absSavePath = Utility.GetSafeAbsolutePath(savePath);
                if (absSavePath == null)
                {
                    return Utility.Fail("不允许写入项目外部");
                }
                if (!savePath.EndsWith(".prefab"))
                {
                    savePath += ".prefab";
                }

                bool confirm = Utility.ShowConfirmDialog(
                    "AI 操作确认 - 创建预制体",
                    $"确定要创建预制体吗？\n\n对象：{gameObject.name}\n保存路径：{savePath}",
                    "确定",
                    "取消"
                );
                if (!confirm)
                    return Utility.Fail("用户取消了创建预制体操作");

                PrefabUtility.SaveAsPrefabAsset(gameObject, savePath, out bool success);
                if (!success)
                {
                    return Utility.Fail("保存预制体失败！");
                }
                AssetModificationTracker.MarkAssetModified();
                return Utility.Success($"保存预制体成功，保存路径为{savePath}");
            }
            catch (Exception e)
            {
                return Utility.Fail($"发送错误：{e.Message}");
            }
        }
    }
}
