using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
namespace UnityEditorAIAssistant.Tools
{
    public static partial class FileSystemTool
    {
        [InitializeOnLoadMethod]
        public static void AutoRegister()
        {
            ToolRegister.AddSyncTool("GetAllFilesInDirectory", "获取指定目录下的所有文件，只能获取Unity工作路径下的文件。不填默认为Assets文件夹", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"directory", new ToolProperty(ToolType.String, "目录的相对路径")}
                }
            }, GetAllFilesInDirectory);
            ToolRegister.AddSyncTool("ReadFile", "读取文件内容", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"filePath", new ToolProperty(ToolType.String, "文件的相对路径")},
                    {"readType", new ToolProperty(ToolType.String, "读取方式,可分为按文本读取，按行读取和按字节读取",new string[]{"text","line","byte"})},
                    {"encoding", new ToolProperty(ToolType.String, "编码方式,默认为utf-8,只有readType为text和line有效",new string[]{"utf-8","utf-16le","utf-16be"})}
                },
                required = new string[] { "filePath", "readType" }
            }, ReadFile);
            ToolRegister.AddSyncTool("CreateDictionary", "创建文件夹", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"path",new ToolProperty(ToolType.String,"文件的相对路径")}
                },
                required = new string[] { "path" }
            }, CreateDirectory);
            ToolRegister.AddSyncTool("RemoveDirectory", "删除指定的文件夹及其包含的所有内容。路径相对于Unity项目根目录。", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"path", new ToolProperty(ToolType.String, "要删除的文件夹相对路径，例如 'Assets/OldFolder'")}
                },
                required = new string[] { "path" }
            }, RemoveDirectory);
            ToolRegister.AddSyncTool("MoveDirectory","移动文件夹。路径相对于Unity项目根目录。",new ToolArguments
            {
                properties=new Dictionary<string, ToolProperty>
                {
                    {"origin_path",new ToolProperty(ToolType.String,"要移动文件夹的原相对路径")},
                    {"target_path",new ToolProperty(ToolType.String,"要移动文件夹的目标相对路径")}
                },
                required= new string [] {"origin_path","target_path"}
            },MoveDirectory);
            ToolRegister.AddSyncTool("WriteFile", 
            "写入文本内容到指定文件，写入完成需要先停止与用户对话让Unity重新加载。可以用来生成脚本、Shader代码或配置文件。如果目标文件夹不存在会自动创建。路径相对于Unity项目根目录，例如 'Assets/Scripts/MyScript.cs'", 
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"filePath", new ToolProperty(ToolType.String, "文件的相对路径")},
                    {"content", new ToolProperty(ToolType.String, "要写入的完整文本内容")}
                },
                required = new string[] { "filePath", "content" }
            }, WriteFile);
            ToolRegister.AddSyncTool("DeleteFile","删除指定的文件。路径相对于Unity项目根目录。",new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"filePath",new ToolProperty(ToolType.String,"文件的相对路径")}
                },
                required = new string[] {"filePath"}
            },DeleteFile);
            ToolRegister.AddSyncTool("MoveFile","移动指定文件。路径相对于Unity项目根目录。",new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"origin_path",new ToolProperty(ToolType.String,"要移动文件的原相对路径")},
                    {"target_path",new ToolProperty(ToolType.String,"要移动文件的目的相对路径")}
                },
                required = new string[] {"origin_path","target_path"}
            },MoveFile);
        }
    }
}
