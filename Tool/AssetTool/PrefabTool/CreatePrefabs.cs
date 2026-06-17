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
