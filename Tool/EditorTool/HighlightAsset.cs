using Newtonsoft.Json.Linq;
using UnityEngine;
using System.IO;
using UnityEditor;
using System;

namespace UnityEditorAIAssistant.Tools
{
    public partial class EditorTool
    {
        public string HighlightAsset(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("path"))
                {
                    return Utility.Fail("Error: Please provide the path parameter.");
                }
                string path = argsJson["path"].ToString();
                if (!Utility.IsPathInProject(path))
                {
                    return Utility.Fail("Not allowed to highlight files outside the Unity project directory.");
                }
                UnityEngine.Object obj = AssetDatabase.LoadMainAssetAtPath(path);
                if (obj == null)
                {
                    return Utility.Fail($"Highlight failed: Cannot find file/folder at -> {path}. Please check if the file exists.");
                }
                Selection.activeObject = obj;
                EditorGUIUtility.PingObject(obj);
                return Utility.Success($"Successfully highlighted and selected asset: {path}");
            }
            catch(Exception e)
            {
                return Utility.Fail($"Internal error highlighting asset: {e.Message}\n{e.StackTrace}");
            }
        }
    }
}
