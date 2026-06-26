using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace UnityEditorAIAssistant.Tools
{
    public partial class SceneTool:IToolProvider
    {
        public void RegisterTools(ToolRegister toolRegister)
        {
            toolRegister.AddSyncTool("OpenScene","打开一个现有的游戏场景。",new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"scene_path",new ToolProperty(ToolType.String,"场景文件的相对路径")}
                },
                required = new string[] {"scene_path"}
            },OpenScene);
        }
    }
}