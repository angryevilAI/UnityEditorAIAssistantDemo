using UnityEngine;
using UnityEditor;
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class AssetTool
    {
        public static string GetSelectedAssetInfo(string args)
        {
            try
            {
                var selectedAssets=Selection.GetFiltered<UnityEngine.Object>(SelectionMode.Assets);
                List<object> assetList = new List<object>();
                foreach(var selectedAsset in selectedAssets)
                {
                    string path=AssetDatabase.GetAssetPath(selectedAsset);
                    if(!String.IsNullOrEmpty(path))
                    {
                        assetList.Add(new
                        {
                            name=selectedAsset.name,
                            type=selectedAsset.GetType().Name,
                            path=path,
                            is_folder = AssetDatabase.IsValidFolder(path)
                        });
                    }
                }
                if(assetList.Count == 0)
                {
                    return "当前没有在 Project 面板中选中任何资产。";
                }
                else
                {
                    return JsonConvert.SerializeObject(assetList);
                }
            }
            catch(Exception e)
            {
                return "获取选中资产信息时发生错误：" + e.Message;
            }
        }
    }
}
