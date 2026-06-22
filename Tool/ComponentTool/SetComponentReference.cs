using UnityEditor;
using UnityEngine;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Text;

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
                if (targetObj == null) return Utility.Fail($"找不到目标对象: {targetPath}");

                Type compType = Utility.FindType(componentName);
                if (compType == null) return Utility.Fail($"找不到组件类型: {componentName}");

                UnityEngine.Object targetComp = null;
                if (targetObj is GameObject targetGo)
                {
                    targetComp = targetGo.GetComponent(compType);
                    if (targetComp == null) return Utility.Fail($"对象 '{targetPath}' 上没有组件 '{componentName}'");
                }
                else if (targetObj.GetType() == compType || targetObj.GetType().IsSubclassOf(compType))
                {
                    targetComp = targetObj;
                }
                else
                {
                    return Utility.Fail($"目标类型不匹配，无法获取 {componentName}");
                }

                UnityEngine.Object refObj = GetObject(refPath, refIsAsset);
                if (refObj == null) return Utility.Fail($"找不到引用对象: {refPath}");

                UnityEngine.Object refValue = null;
                Type refType = Utility.FindType(refTypeStr);

                if (refTypeStr == "GameObject" || refObj.GetType() == refType || refObj.GetType().IsSubclassOf(refType))
                {
                    refValue = refObj;
                }
                else if (refObj is GameObject refGo && refType != null)
                {
                    refValue = refGo.GetComponent(refType);
                    if (refValue == null) return Utility.Fail($"引用对象 '{refPath}' 上没有组件 '{refTypeStr}'");
                }

                if (refValue == null) return Utility.Fail($"无法将 '{refPath}' 转换为 '{refTypeStr}' 引用。");

                // 确认弹窗
                string targetDesc = targetIsAsset ? $"资产({targetPath})" : $"场景对象(ID:{targetPath})";
                string refDesc = refIsAsset ? $"资产({refPath})" : $"场景对象(ID:{refPath})";
                bool confirm = Utility.ShowConfirmDialog(
                    "AI 操作确认 - 设置引用",
                    $"确定要将以下引用赋值吗？\n\n目标：{targetDesc}\n组件：{componentName}\n字段：{propertyName}\n引用值：{refDesc} ({refTypeStr})",
                    "确定",
                    "取消"
                );
                if (!confirm)
                    return Utility.Fail("用户取消了设置引用操作");

                // 先记录 Undo，再通过 SerializedObject 修改，支持 Ctrl+Z 撤销
                Undo.RecordObject(targetComp, "AI Set Reference");

                SerializedObject so = new SerializedObject(targetComp);
                SerializedProperty prop = so.FindProperty(propertyName);

                if (prop == null)
                {
                    return Utility.Fail($"在 {componentName} 中找不到名为 '{propertyName}' 的序列化字段。");
                }

                if (prop.propertyType != SerializedPropertyType.ObjectReference)
                {
                    return Utility.Fail($"字段 '{propertyName}' 不是对象引用类型。当前类型: {prop.propertyType}。");
                }

                prop.objectReferenceValue = refValue;
                so.ApplyModifiedProperties();

                if (targetIsAsset)
                {
                    EditorUtility.SetDirty(targetComp);
                    AssetDatabase.SaveAssets();
                }
                return Utility.Success($"成功将 {targetPath} ({componentName}.{propertyName}) 的引用设置为了 {refPath} ({refTypeStr})");
            }
            catch(Exception e)
            {
                return Utility.Fail($"设置组件引用失败: {e.Message}\n{e.StackTrace}");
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
