using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool : IToolProvider
    {
        private IToolEnvironment _toolEnvironment;
        public void RegisterTools(ToolRegister toolRegister)
        {
            _toolEnvironment = toolRegister.ToolEnvironment;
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
            "批量读取文件内容。files可以是字符串数组[\"path1\",\"path2\"]，只支持以text的形式读取，编码格式是UTF-8",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"files", new ToolProperty(ToolType.Array, "文件列表，每个元素是文件路径字符串", items: new ToolProperty(ToolType.String, "文件路径"))}
                },
                required = new string[] { "files" }
            }, ReadFiles);

            //===== 读取图片 =====
            toolRegister.AddSyncTool("ReadImage","读取项目中的图片",new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"path",new ToolProperty(ToolType.String,"图片的相对路径")}
                },
                required = new string[] {"path"}
            },ReadImage);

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
            "批量写入或修改多个文件，所有文件写入完成后需要停止本轮对话让Unity刷新资产。可以用来批量生成脚本、Shader代码或配置文件。如果目标文件夹不存在会自动创建。路径相对于Unity项目根目录。",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"files", new ToolProperty(ToolType.Array, "文件列表，每个元素包含 filePath(相对路径) 和 content(文本内容)",
                    items: new ToolProperty(ToolType.Object, "文件操作对象",
                    properties:new Dictionary<string, ToolProperty>
                    {
                        {"file_path",new ToolProperty(ToolType.String,"【必填】文件相对路径，例如 'Assets/Scripts/Player.cs'")},
                        {"content",new ToolProperty(ToolType.String,"【必填】【新代码内容】。在 overwrite 模式下代表全量新文件内容；在 replace 模式下代表替换进去的【新代码块】。")},
                        {"write_type",new ToolProperty(ToolType.String,"【必填】写入模式。如果是修改现有文件，优先使用 'replace'；如果是创建全新文件，使用 'overwrite'。",new string[] {"replace","overwrite"})},
                        {"replace_content",new ToolProperty(ToolType.String,"【仅在 replace 模式下必填】原文件中的【旧代码块】。必须一字不差地提取原文件中的文本，且包含足够的上下文缩进，以确保能被精确搜索到。"   )}
                    },
                    required: new string[] {"file_path","content","write_type"}
                    ))}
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



            toolRegister.AddSyncTool("CreateMaterial", "创建材质", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"path",new ToolProperty(ToolType.String,"材质的保存路径,要以.mat结尾，比如Assets/Material/NewMaterial.mat")},
                    {"shader",new ToolProperty(ToolType.String,"材质要使用Shader的名字")}
                },
                required = new string[] { "path", "shader" }
            }, CreateMaterial);
            toolRegister.AddSyncTool("AlterMaterial", "修改材质，支持修改游戏对象上挂载的材质或项目中现有的材质球资产", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"target",new ToolProperty(ToolType.String,"材质资产的相对路径（如 'Assets/Mat.mat'）或场景中游戏对象的ID,ID是数组")},
                    {"shader",new ToolProperty(ToolType.String,"可选参数：需要更换的新 Shader 名称。例如 'Universal Render Pipeline/Lit' 或 'Unlit/Color'。如果不换Shader请勿传此参数。")},
                    {"properties",new ToolProperty(ToolType.Array,"可选参数：要批量修改的材质属性列表",new ToolProperty(ToolType.Object,"属性修改的结构体",properties:new Dictionary<string, ToolProperty>
                    {
                        {"property",new ToolProperty(ToolType.String,"Shader中的属性变量名，例如 '_BaseColor', '_Metallic', '_MainTex'")},
                        {"type",new ToolProperty(ToolType.String,"属性的数据类型",new string [] {"float","texture","color","vector"})},
                        {"value",new ToolProperty(ToolType.String,"要修改的目标新值。必须是字符串格式！" +
                                "\n• type为 float/int 时：直接传数字字符串，如 '1.5' 或 '1'" +
                                "\n• type为 color 时：传十六进制颜色字符串，如 '#FF0000'" +
                                "\n• type为 texture 时：传项目内的贴图相对路径，如 'Assets/Textures/Stone_Normal.png'" +
                                "\n• type为 vector 时：用于支持所有 float2/float3/float4 变量，必须传入标准的 JSON 数组格式字符串！" +
                                "\n  - 如果是 float2 (如 Tiling): 传入 '[2.0, 2.0]'" +
                                "\n  - 如果是 float3 (如方向): 传入 '[0.0, 1.0, 0.0]'" +
                                "\n  - 如果是 float4 (如向量): 传入 '[1.0, 2.0, 3.0, 1.0]'")}
                    }))},
                },
                required = new string[] { "target" }
            }, AlterMaterial);
            toolRegister.AddSyncTool("CreatePrefabs", "创建预制体", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"id",new ToolProperty(ToolType.Integer,"要保存为预制体的游戏对象的id")},
                    {"save_path",new ToolProperty(ToolType.String,"保存路径")}
                },
                required = new string[] { "id", "save_path" }
            }, CreatePrefab);

            // ===== 资产名搜索 =====
            toolRegister.AddSyncTool("SearchAssetsByName",
            "通过资产名称在项目中搜索匹配的资产路径。支持同名资产，会返回所有匹配结果。",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"name", new ToolProperty(ToolType.String, "要搜索的资产名称（不包含扩展名），例如 'Player' 会匹配所有名为 Player 的资产（如 Player.prefab、Player.png 等）")}
                },
                required = new string[] { "name" }
            }, SearchAssetsByName);

            // ===== 材质信息查询 =====
            toolRegister.AddSyncTool("GetMaterialInfo",
            "获取材质信息，支持获取场景中的物体上的材质或者在项目中的材质资产的信息。",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"target", new ToolProperty(ToolType.String, "目标材质：可以是材质资产路径（如 'Assets/MyMat.mat'）或场景游戏对象的ID")}
                },
                required = new string[] { "target" }
            }, GetMaterialInfo);

            // ===== 资产重命名 =====
            toolRegister.AddSyncTool("RenameAsset",
            "重命名指定资产（文件或文件夹）。",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"path", new ToolProperty(ToolType.String, "要重命名的资产路径，例如 'Assets/Scripts/OldName.cs'")},
                    {"new_name", new ToolProperty(ToolType.String, "新的资产名称（不含路径和扩展名），例如 'NewName'")}
                },
                required = new string[] { "path", "new_name" }
            }, RenameAsset);
            toolRegister.AddSyncTool("InstantiatePrefab",
            "将指定路径的预制体实例化到当前场景，可指定父游戏对象。",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"path", new ToolProperty(ToolType.String, "预制体相对路径，如 'Assets/Prefabs/Player.prefab'")},
                    {"parent_id", new ToolProperty(ToolType.Integer, "可选：父游戏对象ID；不传则实例化到场景根")}
                },
                required = new string[] { "path" }
            }, InstantiatePrefab);
            toolRegister.AddSyncTool("EnterPrefabMode","进入预制体模式(层级将只显示预制体)",new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"path",new ToolProperty(ToolType.String,"预制体相对路径，如 'Assets/Prefabs/Player.prefab'")}
                },
                required = new string[] {"path"}
            },EnterPrefabMode);
            toolRegister.AddSyncTool("ExitPrefabMode","退出预制体模式(返回主场景)",null,ExitPrefabMode);
        }
    }
}
