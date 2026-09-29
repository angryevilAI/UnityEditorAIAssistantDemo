using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace UnityEditorAIAssistant.Tools
{
    public partial class EditorTool:IToolProvider
    {
        /// <summary>工具环境：提供设置开关（如“支持图片输入”）与确认状态。在 RegisterTools 里注入。</summary>
        private IToolEnvironment _toolEnvironment;

        public void RegisterTools(ToolRegister toolRegister)
        {
            _toolEnvironment = toolRegister.ToolEnvironment;
            toolRegister.AddSyncTool("GetConsoleMessages","获取控制台的信息",new ToolArguments
            {
                properties = new Dictionary<string,ToolProperty>
                {
                    {"limit",new ToolProperty(ToolType.Integer,"默认获取最新的控制台输出的条数，默认20条")},
                    {"errors_only",new ToolProperty(ToolType.Boolean,"是否只显示报错信息.true为只显示报错信息")}
                }
            },GetConsoleMessages);
            toolRegister.AddSyncTool("HighlightAsset","在 Project 面板中高亮并选中指定文件或文件夹",new ToolArguments
            {
                properties=new Dictionary<string,ToolProperty>
                {
                    {"path",new ToolProperty(ToolType.String,"要高光的文件或文件夹的相对路径")}
                },
                required = new string [] {"path"}
            },HighlightAsset);
            toolRegister.AddAsyncTool("CaptureView","截取当前画面交给模型看图：Game 视图、Scene 视图或指定相机（需先在 API 设置里开启“支持图片输入”）",new ToolArguments
            {
                properties=new Dictionary<string,ToolProperty>
                {
                    {"source",new ToolProperty(ToolType.String,"画面来源: game=Game 视图, scene=Scene 视图, camera=指定相机；默认 game")},
                    {"camera",new ToolProperty(ToolType.String,"source 为 camera 时使用的相机名；不填则用 Tag=MainCamera 的相机")},
                    {"max_size",new ToolProperty(ToolType.Integer,"长边最大像素，默认 1024，范围 64-2048")},
                    {"detail",new ToolProperty(ToolType.String,"图片精度: high/original 保留原图细节（看 UI、找问题用），low 更省 token；默认 high")}
                }
            },CaptureView);
        }
    }
}
