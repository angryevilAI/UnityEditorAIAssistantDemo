using UnityEngine;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using UnityEditor;
using UnityEditorAIAssistant.Localization;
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
                    return Utility.Fail("Path parameter error: path is required.");
                }
                string absMatPath = Utility.GetSafeAbsolutePath(matPath);
                if (absMatPath == null)
                {
                    return Utility.Fail("Not allowed to write to paths outside the project!");
                }
                if (File.Exists(absMatPath))
                {
                    return Utility.Fail($"Material already exists at {matPath}");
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

                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_asset_create_material_title"),
                    $"{LocalizationManager.Tr("dialog_asset_create_material_msg")}\n\nPath: {matPath}\nShader: {shader.name}",
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );
                if (!confirm)
                    return Utility.Fail("User cancelled the create material operation.");

                Material material = new Material(shader);
                AssetDatabase.CreateAsset(material, matPath);
                _toolEnvironment.NotifyAssetModified();
                return Utility.Success($"Material created and saved to: {matPath} (Shader: {shader.name})");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error: {e.Message}");
            }
        }
    }
}
