using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class EditorTool
    {
        [InitializeOnLoadMethod]
        public static void AutoRegister()
        {
            ToolRegister.AddSyncTool("GetConsoleMessages","获取控制台的信息",new ToolArguments
            {
                properties = new Dictionary<string,ToolProperty>
                {
                    {"limit",new ToolProperty(ToolType.Integer,"默认获取最新的控制台输出的条数，默认20条")},
                    {"errors_only",new ToolProperty(ToolType.Boolean,"是否只显示报错信息.true为只显示报错信息")}
                }
            },GetConsoleMessages);
            ToolRegister.AddSyncTool("HighlightAsset","在 Project 面板中高亮并选中指定文件或文件夹",new ToolArguments
            {
                properties=new Dictionary<string,ToolProperty>
                {
                    {"path",new ToolProperty(ToolType.String,"要高光的文件或文件夹的相对路径")}
                },
                required = new string [] {"path"}
            },HighlightAsset);
        }
    }
}