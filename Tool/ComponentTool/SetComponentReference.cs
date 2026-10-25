using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Reflection;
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

                // 先解析目标类型：贴图/模型这类文件的主资产未必是所需类型
                // （Sprite 模式的 PNG，LoadMainAssetAtPath 返回的是 Texture2D），
                // 必须带着类型去取子资产，否则可用资产会被误判成 "Cannot convert"。
                Type refType = Utility.FindType(refTypeStr);

                UnityEngine.Object refObj = GetObject(refPath, refIsAsset, refType);
                if (refObj == null) return Utility.Fail($"Cannot find reference object: {refPath}");

                UnityEngine.Object refValue = null;

                if (refTypeStr == "GameObject")
                {
                    refValue = refObj;
                }
                else if (refType != null && refType.IsInstanceOfType(refObj))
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
                SerializedProperty prop = FindReferenceProperty(so, propertyName);

                if (prop != null)
                {
                    if (prop.propertyType != SerializedPropertyType.ObjectReference)
                    {
                        return Utility.Fail($"Field '{propertyName}' is not an object reference type. Current type: {prop.propertyType}.");
                    }

                    prop.objectReferenceValue = refValue;
                    so.ApplyModifiedProperties();
                }
                else
                {
                    // SerializedObject 找不到时回退到反射。属性名与序列化字段名并非总是一一对应
                    // （例如 TMP 的 font 属性对应的字段其实是 m_fontAsset），这条兜底覆盖这类情况。
                    if (!TrySetMemberByReflection(targetComp, propertyName, refValue, out string reflectError))
                    {
                        return Utility.Fail($"{reflectError} (component: {componentName})");
                    }
                }

                if (targetIsAsset)
                {
                    EditorUtility.SetDirty(targetComp);
                    AssetDatabase.SaveAssets();
                }
                else
                {
                    // 场景对象：标记场景已修改，否则引用改动不会写盘
                    var sceneComp = targetComp as Component;
                    if (sceneComp != null) EditorSceneManager.MarkSceneDirty(sceneComp.gameObject.scene);
                }

                return Utility.Success($"Successfully set {targetPath} ({componentName}.{propertyName}) reference to {refPath} ({refTypeStr})");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Failed to set component reference: {e.Message}\n{e.StackTrace}");
            }
        }

        /// <summary>
        /// 查找序列化字段。调用方（包括 GetComponentInfo 的输出）通常传的是 C# 属性名，
        /// 例如 Image 的 'sprite'；而 SerializedObject 只认序列化字段名，
        /// Unity 内置组件几乎都是 m_ + PascalCase（'m_Sprite'）。
        /// 这里依次尝试：原名 -> m_+Pascal -> 全量遍历模糊匹配。
        /// </summary>
        private static SerializedProperty FindReferenceProperty(SerializedObject so, string propertyName)
        {
            if (string.IsNullOrEmpty(propertyName)) return null;

            var prop = so.FindProperty(propertyName);
            if (prop != null) return prop;

            string prefixed = "m_" + char.ToUpperInvariant(propertyName[0]) + propertyName.Substring(1);
            prop = so.FindProperty(prefixed);
            if (prop != null) return prop;

            var iterator = so.GetIterator();
            while (iterator.NextVisible(true))
            {
                string fieldName = iterator.name;

                if (string.Equals(fieldName, propertyName, StringComparison.OrdinalIgnoreCase))
                    return iterator.Copy();

                if (fieldName.StartsWith("m_") && fieldName.Length > 2)
                {
                    string normalized = char.ToLowerInvariant(fieldName[2]) + fieldName.Substring(3);
                    if (string.Equals(normalized, propertyName, StringComparison.OrdinalIgnoreCase))
                        return iterator.Copy();
                }
            }

            return null;
        }

        /// <summary>
        /// 反射兜底：某些属性的名字跟序列化字段完全不同（TMP 的 font -> m_fontAsset），
        /// SerializedObject 按名字找不到时，直接找同名可写属性/字段赋值。
        /// </summary>
        private static bool TrySetMemberByReflection(UnityEngine.Object target, string propertyName, UnityEngine.Object value, out string error)
        {
            error = null;
            if (target == null || value == null)
            {
                error = $"Cannot find a writable member named '{propertyName}'.";
                return false;
            }

            Type type = target.GetType();
            const BindingFlags publicInstance = BindingFlags.Public | BindingFlags.Instance;
            const BindingFlags allInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

            var propInfo = type.GetProperty(propertyName, publicInstance);
            if (propInfo != null && propInfo.CanWrite && propInfo.PropertyType.IsInstanceOfType(value))
            {
                propInfo.SetValue(target, value);
                EditorUtility.SetDirty(target);
                return true;
            }

            var fieldInfo = type.GetField(propertyName, allInstance);
            if (fieldInfo != null && fieldInfo.FieldType.IsInstanceOfType(value))
            {
                fieldInfo.SetValue(target, value);
                EditorUtility.SetDirty(target);
                return true;
            }

            error = $"Cannot find a writable member named '{propertyName}' on {type.Name}.";
            return false;
        }

        private UnityEngine.Object GetObject(string idOrPath, bool isAsset, Type hintType = null)
        {
            if (isAsset)
            {
                if (!Utility.IsPathInProject(idOrPath)) return null;
                if (!idOrPath.StartsWith("Assets/") && !idOrPath.StartsWith("Packages/"))
                {
                    idOrPath = "Assets/" + idOrPath;
                }

                // 一个文件里带多个子资产的资源（Sprite 模式的 PNG、模型等），
                // 主资产类型通常不是目标类型：先按 hintType 精确加载，
                // 再退回所有子资产里查找，最后才用主资产兜底。
                if (hintType != null)
                {
                    var typedAsset = AssetDatabase.LoadAssetAtPath(idOrPath, hintType);
                    if (typedAsset != null) return typedAsset;

                    var subAssets = AssetDatabase.LoadAllAssetsAtPath(idOrPath);
                    if (subAssets != null)
                    {
                        foreach (var subAsset in subAssets)
                        {
                            if (subAsset != null && hintType.IsInstanceOfType(subAsset)) return subAsset;
                        }
                    }
                }

                return AssetDatabase.LoadMainAssetAtPath(idOrPath);
            }
            else
            {
                int id = int.Parse(idOrPath);
                var obj = Utility.IdToObject(id);
                if (obj == null) return null;
                if (!(obj is GameObject gameObject)) return null;
                return gameObject;
            }
        }
    }
}
