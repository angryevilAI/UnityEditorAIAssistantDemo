using Codice.Client.BaseCommands;
using UnityEditor;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.IO;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class ComponentTool
    {
        public static string SetComponentReference(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                string targetPath = argsJson["target_name_or_path"].ToString();
                bool targetIsAsset = argsJson["target_is_asset"].Value<bool>();
                string componentName = argsJson["component"].ToString();
                string propertyName = argsJson["property"].ToString();

                string refPath = argsJson["reference_name_or_path"].ToString();
                bool refIsAsset = argsJson["reference_is_asset"].Value<bool>();
                string refTypeStr = argsJson["reference_type"].ToString();

                UnityEngine.Object targetObj = GetObject(targetPath, targetIsAsset);
                if (targetObj == null) return $"找不到目标对象: {targetPath}";

                Type compType = FindType(componentName);
                if (compType == null) return $"找不到组件类型: {componentName}";

                UnityEngine.Object targetComp = null;
                if (targetObj is GameObject targetGo)
                {
                    targetComp = targetGo.GetComponent(compType);
                    if (targetComp == null) return $"对象 '{targetPath}' 上没有组件 '{componentName}'";
                }
                else if (targetObj.GetType() == compType || targetObj.GetType().IsSubclassOf(compType))
                {
                    // 目标本身就是一个资产 (如 ScriptableObject)
                    targetComp = targetObj;
                }
                else
                {
                    return $"目标类型不匹配，无法获取 {componentName}";
                }

                UnityEngine.Object refObj = GetObject(refPath, refIsAsset);
                if (refObj == null) return $"找不到引用对象: {refPath}";

                UnityEngine.Object refValue = null;
                Type refType = FindType(refTypeStr);

                if (refTypeStr == "GameObject" || refObj.GetType() == refType || refObj.GetType().IsSubclassOf(refType))
                {
                    // 如果需要的是 GameObject、Material、AudioClip 等资产本身
                    refValue = refObj;
                }
                else if (refObj is GameObject refGo && refType != null)
                {
                    // 如果需要的是某个预制体或场景对象上的特定组件 (如 Transform, 各种自定义脚本)
                    refValue = refGo.GetComponent(refType);
                    if (refValue == null) return $"引用对象 '{refPath}' 上没有组件 '{refTypeStr}'";
                }

                if (refValue == null) return $"无法将 '{refPath}' 转换为 '{refTypeStr}' 引用。";

                SerializedObject so = new SerializedObject(targetComp);
                SerializedProperty prop = so.FindProperty(propertyName);

                if (prop == null)
                {
                    return $"在 {componentName} 中找不到名为 '{propertyName}' 的序列化字段。";
                }

                if (prop.propertyType != SerializedPropertyType.ObjectReference)
                {
                    return $"字段 '{propertyName}' 不是对象引用类型。当前类型: {prop.propertyType}。";
                }

                prop.objectReferenceValue = refValue;
                so.ApplyModifiedProperties();

                // 5. 如果修改的是 Project 资产，强制保存
                if (targetIsAsset)
                {
                    EditorUtility.SetDirty(targetComp);
                    AssetDatabase.SaveAssets();
                }
                return $"成功将 {targetPath} ({componentName}.{propertyName}) 的引用设置为了 {refPath} ({refTypeStr})";
            }
            catch(Exception e)
            {
                return $"设置组件引用失败: {e.Message}\n{e.StackTrace}";
            }
        }

        private static UnityEngine.Object GetObject(string nameOrPath, bool isAsset)
        {
            if (isAsset)
            {
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string absPath = Path.GetFullPath(Path.Combine(projectRoot, nameOrPath));
                if (!absPath.StartsWith(projectRoot))
                {
                    return null;
                }
                if (!nameOrPath.StartsWith("Assets/") && !nameOrPath.StartsWith("Packages/"))
                {
                    nameOrPath = "Assets/" + nameOrPath;
                }
                return AssetDatabase.LoadMainAssetAtPath(nameOrPath);
            }
            else
            {
                return SceneTool.FindGameObject(nameOrPath);
            }
        }
    }
}