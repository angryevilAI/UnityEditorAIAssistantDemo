using UnityEditor;
using UnityEngine;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Text;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class ComponentTool
    {
        public string SetComponentReference(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                string targetPath = argsJson["target_id_or_path"].ToString();
                bool targetIsAsset = argsJson["target_is_asset"].Value<bool>();
                string componentName = argsJson["component"].ToString();
                string propertyName = argsJson["property"].ToString();

                string refPath = argsJson["reference_id_or_path"].ToString();
                bool refIsAsset = argsJson["reference_is_asset"].Value<bool>();
                string refTypeStr = argsJson["reference_type"].ToString();

                UnityEngine.Object targetObj = GetObject(targetPath, targetIsAsset);
                if (targetObj == null) return Utility.Fail($"Cannot find target object: {targetPath}");

                Type compType = Utility.FindType(componentName);
                if (compType == null) return Utility.Fail($"Cannot find component type: {componentName}");

                UnityEngine.Object targetComp = null;
                if (targetObj is GameObject targetGo)
                {
                    targetComp = targetGo.GetComponent(compType);
                    if (targetComp == null) return Utility.Fail($"Object '{targetPath}' does not have component '{componentName}'.");
                }
                else if (targetObj.GetType() == compType || targetObj.GetType().IsSubclassOf(compType))
                {
                    targetComp = targetObj;
                }
                else
                {
                    return Utility.Fail($"Target type mismatch, cannot get {componentName}.");
                }

                UnityEngine.Object refObj = GetObject(refPath, refIsAsset);
                if (refObj == null) return Utility.Fail($"Cannot find reference object: {refPath}");

                UnityEngine.Object refValue = null;
                Type refType = Utility.FindType(refTypeStr);

                if (refTypeStr == "GameObject" || refObj.GetType() == refType || refObj.GetType().IsSubclassOf(refType))
                {
                    refValue = refObj;
                }
                else if (refObj is GameObject refGo && refType != null)
                {
                    refValue = refGo.GetComponent(refType);
                    if (refValue == null) return Utility.Fail($"Reference object '{refPath}' does not have component '{refTypeStr}'.");
                }

                if (refValue == null) return Utility.Fail($"Cannot convert '{refPath}' to '{refTypeStr}' reference.");

                string targetDesc = targetIsAsset ? LocalizationManager.TrFormat("desc_asset", targetPath) : LocalizationManager.TrFormat("desc_scene_obj", targetPath);
                string refDesc = refIsAsset ? LocalizationManager.TrFormat("desc_asset", refPath) : LocalizationManager.TrFormat("desc_scene_obj", refPath);
                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_component_set_reference_title"),
                    LocalizationManager.Tr("dialog_component_set_reference_msg") + "\n\n" +
                    LocalizationManager.TrFormat("dialog_component_set_reference_target", targetDesc) + "\n" +
                    LocalizationManager.TrFormat("dialog_component_set_reference_component", componentName) + "\n" +
                    LocalizationManager.TrFormat("dialog_component_set_reference_field", propertyName) + "\n" +
                    LocalizationManager.TrFormat("dialog_component_set_reference_value", refDesc, refTypeStr),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );
                if (!confirm)
                    return Utility.Fail("User cancelled the set reference operation.");

                Undo.RecordObject(targetComp, "AI Set Reference");

                SerializedObject so = new SerializedObject(targetComp);
                SerializedProperty prop = so.FindProperty(propertyName);

                if (prop == null)
                {
                    return Utility.Fail($"Cannot find serialized field '{propertyName}' in {componentName}.");
                }

                if (prop.propertyType != SerializedPropertyType.ObjectReference)
                {
                    return Utility.Fail($"Field '{propertyName}' is not an object reference type. Current type: {prop.propertyType}.");
                }

                prop.objectReferenceValue = refValue;
                so.ApplyModifiedProperties();

                if (targetIsAsset)
                {
                    EditorUtility.SetDirty(targetComp);
                    AssetDatabase.SaveAssets();
                }
                return Utility.Success($"Successfully set {targetPath} ({componentName}.{propertyName}) reference to {refPath} ({refTypeStr})");
            }
            catch(Exception e)
            {
                return Utility.Fail($"Failed to set component reference: {e.Message}\n{e.StackTrace}");
            }
        }

        private UnityEngine.Object GetObject(string idOrPath, bool isAsset)
        {
            if (isAsset)
            {
                if (!Utility.IsPathInProject(idOrPath)) return null;
                if (!idOrPath.StartsWith("Assets/") && !idOrPath.StartsWith("Packages/"))
                {
                    idOrPath = "Assets/" + idOrPath;
                }
                return AssetDatabase.LoadMainAssetAtPath(idOrPath);
            }
            else
            {
                int id = int.Parse(idOrPath);
                var obj = Utility.IdToObject(id);
                if(obj == null) return null;
                if(!(obj is GameObject gameObject)) return null;
                return gameObject;
            }
        }
    }
}
