using UnityEngine;
using UnityEditor;
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        public string GetSelectedAssetInfo(string args)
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
                    return Utility.Success("No asset is currently selected in the Project panel.");
                }
                else
                {
                    return Utility.Success(JsonConvert.SerializeObject(assetList));
                }
            }
            catch(Exception e)
            {
                return Utility.Fail("Error getting selected asset info: " + e.Message);
            }
        }
    }
}
