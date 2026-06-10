using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool:IToolProvider
    {
        public void RegisterTools(ToolRegister toolRegister)
        {
            // ===== 资产信息查询 =====
            toolRegister.AddSyncTool("GetSelectedAssetInfo",
            "获取用户当前在 Project 面板中选中的资产（包括文件、脚本、预制体、文件夹等）的信息。",
            null,
            GetSelectedAssetInfo);

            // ===== 资产目录遍历 =====
            toolRegister.AddSyncTool("GetAllAssetsInDirectory",
            "获取指定目录下的所有资产，只能获取Unity工作路径下的资产。不填默认为Assets文件夹",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"directory", new ToolProperty(ToolType.String, "目录的相对路径")}
                }
            }, GetAllAssetsInDirectory);

            // ===== 批量文件读取 =====
            toolRegister.AddAsyncTool("ReadFiles",
            "批量读取文件内容。files可以是字符串数组[\"path1\",\"path2\"]，或对象数组[{filePath, readType, encoding}]",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"files", new ToolProperty(ToolType.Array, "文件列表，每个元素可以是文件路径字符串，或包含 filePath/readType/encoding 的对象", items: new ToolProperty(ToolType.String, "文件路径或文件对象"))}
                },
                required = new string[] { "files" }
            }, ReadFiles);

            // ===== 批量创建文件夹 =====
            toolRegister.AddSyncTool("CreateDirectories",
            "批量创建文件夹。路径相对于Unity项目根目录，例如 ['Assets/MyFolder', 'Assets/MyFolder2']",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"paths", new ToolProperty(ToolType.Array, "文件夹路径列表", items: new ToolProperty(ToolType.String, "文件夹相对路径"))}
                },
                required = new string[] { "paths" }
            }, CreateDirectories);

            // ===== 批量移动文件夹 =====
            toolRegister.AddSyncTool("MoveDirectories",
            "批量移动文件夹。路径相对于Unity项目根目录。",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"folderMoves", new ToolProperty(ToolType.Array, "移动操作列表，每个元素包含 origin_path(原路径) 和 target_path(目标路径)", items: new ToolProperty(ToolType.String, "移动操作"))}
                },
                required = new string[] { "folderMoves" }
            }, MoveDirectories);

            // ===== 批量文件写入 =====
            toolRegister.AddAsyncTool("WriteFiles",
            "批量写入文本内容到多个文件，所有文件写入完成后需要停止本轮对话让Unity刷新资产。可以用来批量生成脚本、Shader代码或配置文件。如果目标文件夹不存在会自动创建。路径相对于Unity项目根目录。",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"files", new ToolProperty(ToolType.Array, "文件列表，每个元素包含 filePath(相对路径) 和 content(文本内容)", items: new ToolProperty(ToolType.String, "文件对象"))}
                },
                required = new string[] { "files" }
            }, WriteFiles);

            // ===== 批量资产删除 =====
            toolRegister.AddSyncTool("DeleteAssets",
            "批量删除指定资产（文件或文件夹）。路径相对于Unity项目根目录。",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"assetPaths", new ToolProperty(ToolType.Array, "要删除的资产路径列表", items: new ToolProperty(ToolType.String, "资产相对路径"))}
                },
                required = new string[] { "assetPaths" }
            }, DeleteAssets);

            // ===== 批量资产移动 =====
            toolRegister.AddSyncTool("MoveAssets",
            "批量移动指定资产（文件或文件夹）。路径相对于Unity项目根目录。",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"assetMoves", new ToolProperty(ToolType.Array, "移动操作列表，每个元素包含 origin_path(原路径) 和 target_path(目标路径)", items: new ToolProperty(ToolType.String, "移动操作"))}
                },
                required = new string[] { "assetMoves" }
            }, MoveAssets);
        }
    }
}