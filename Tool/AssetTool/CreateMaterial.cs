using UnityEngine;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using UnityEditor;
namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        public string CreateMaterial(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string matPath = argsJson["path"].ToString();
                if (String.IsNullOrEmpty(matPath))
                {
                    return "path参数错误，必须要填入path参数";
                }
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string absMatPath = Path.Combine(projectRoot, matPath);
                if (!absMatPath.StartsWith(projectRoot))
                {
                    return "不允许写入外部路径！";
                }
                if (File.Exists(absMatPath))
                {
                    return $"已存在材质{matPath}";
                }
                string shaderName = argsJson["shader"].ToString();
                Shader shader = Shader.Find(shaderName);
                if (shader == null)
                {
                    var currentPipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
                    string pipelineTypeName = currentPipeline.GetType().Name;

                    if (pipelineTypeName.Contains("Universal") || pipelineTypeName.Contains("URP"))
                    {
                        shader = Shader.Find("Universal Render Pipeline/Lit");
                    }
                    else if (pipelineTypeName.Contains("HighDefinition") || pipelineTypeName.Contains("HDRP"))
                    {
                        shader = Shader.Find("HDRP/Lit");
                    }
                }
             ;
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }
                if (shader == null)
                {
                    shader = Shader.Find("Hidden/InternalErrorShader") ?? Shader.Find("Sprites/Default");
                }

                string parentDirectory = Path.GetDirectoryName(matPath).Replace("\\", "/");
                if (!AssetDatabase.IsValidFolder(parentDirectory))
                {
                    CreateDirectoryRecursive(parentDirectory);
                }
                Material material = new Material(shader);
                AssetDatabase.CreateAsset(material, matPath);
                LLMEditorAssistant.pendingAssetRefresh = true;
                return $"材质球已创建并成功保存至: {matPath} (使用的Shader: {shader.name})";
            }
            catch (Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }
    }
}
