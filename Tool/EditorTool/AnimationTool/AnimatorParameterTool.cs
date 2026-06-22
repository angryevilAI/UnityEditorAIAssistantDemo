using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string AnimatorParameter(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string controllerPath = argsJson["controllerPath"]?.ToString();
                string action = argsJson["action"]?.ToString();
                string name = argsJson["name"]?.ToString();
                string typeStr = argsJson["type"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath) || string.IsNullOrEmpty(action)) return Utility.Fail("缺少 controllerPath 或 action");
                if (action != "add" && action != "remove" && action != "set") return Utility.Fail("action 必须为 add/remove/set");
                if (string.IsNullOrEmpty(name)) return Utility.Fail("缺少 name");

                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"找不到 Controller -> {controllerPath}");

                if (action == "add")
                {
                    if (string.IsNullOrEmpty(typeStr)) return Utility.Fail("add 操作需要 type");
                    foreach (var p in controller.parameters) { if (p.name == name) return Utility.Fail($"参数 '{name}' 已存在"); }

                    AnimatorControllerParameterType type;
                    switch (typeStr) { case "Float": type = AnimatorControllerParameterType.Float; break; case "Int": type = AnimatorControllerParameterType.Int; break; case "Bool": type = AnimatorControllerParameterType.Bool; break; case "Trigger": type = AnimatorControllerParameterType.Trigger; break; default: return Utility.Fail($"未知类型 '{typeStr}'"); }

                    if (!Utility.ShowConfirmDialog("添加参数", $"确定添加参数 '{name}' ({typeStr})？", "确定", "取消")) return Utility.Success("已取消。");

                    controller.AddParameter(name, type);

                    // 设置默认值
                    var serialized = new SerializedObject(controller);
                    var paramsProp = serialized.FindProperty("m_AnimatorParameters");
                    if (paramsProp != null)
                    {
                        for (int i = 0; i < paramsProp.arraySize; i++)
                        {
                            var elem = paramsProp.GetArrayElementAtIndex(i);
                            var nProp = elem.FindPropertyRelative("m_Name");
                            if (nProp != null && nProp.stringValue == name)
                            {
                                if (argsJson["defaultFloat"] != null)
                                {
                                    var fProp = elem.FindPropertyRelative("m_DefaultFloat");
                                    if (fProp != null) fProp.floatValue = (float)argsJson["defaultFloat"];
                                }
                                if (argsJson["defaultInt"] != null)
                                {
                                    var iProp = elem.FindPropertyRelative("m_DefaultInt");
                                    if (iProp != null) iProp.intValue = (int)argsJson["defaultInt"];
                                }
                                if (argsJson["defaultBool"] != null)
                                {
                                    var bProp = elem.FindPropertyRelative("m_DefaultBool");
                                    if (bProp != null) bProp.boolValue = (bool)argsJson["defaultBool"];
                                }
                                break;
                            }
                        }
                        serialized.ApplyModifiedProperties();
                    }

                    EditorUtility.SetDirty(controller);
                    AssetTool.AssetModificationTracker.MarkAssetModified();
                    return Utility.Success($"已添加参数 '{name}' ({typeStr})");
                }
                else if (action == "remove")
                {
                    bool found = false;
                    foreach (var p in controller.parameters) { if (p.name == name) { found = true; break; } }
                    if (!found) return Utility.Fail($"找不到参数 '{name}'");

                    if (!Utility.ShowConfirmDialog("删除参数", $"确定删除参数 '{name}'？", "确定删除", "取消")) return Utility.Success("已取消。");

                    foreach (var p in controller.parameters) { if (p.name == name) { controller.RemoveParameter(p); break; } }

                    EditorUtility.SetDirty(controller);
                    AssetTool.AssetModificationTracker.MarkAssetModified();
                    return Utility.Success($"已删除参数 '{name}'");
                }
                else // set
                {
                    string newName = argsJson["newName"]?.ToString();
                    var serialized = new SerializedObject(controller);
                    var paramsProp = serialized.FindProperty("m_AnimatorParameters");
                    if (paramsProp == null) return Utility.Fail("无法获取参数列表");

                    int foundIndex = -1;
                    for (int i = 0; i < paramsProp.arraySize; i++)
                    {
                        var nProp = paramsProp.GetArrayElementAtIndex(i).FindPropertyRelative("m_Name");
                        if (nProp != null && nProp.stringValue == name) { foundIndex = i; break; }
                    }
                    if (foundIndex < 0) return Utility.Fail($"找不到参数 '{name}'");

                    var elem = paramsProp.GetArrayElementAtIndex(foundIndex);
                    string changes = "";

                    if (!string.IsNullOrEmpty(newName) && newName != name)
                    {
                        for (int i = 0; i < paramsProp.arraySize; i++)
                        {
                            if (i == foundIndex) continue;
                            var nProp = paramsProp.GetArrayElementAtIndex(i).FindPropertyRelative("m_Name");
                            if (nProp != null && nProp.stringValue == newName) return Utility.Fail($"已存在同名参数 '{newName}'");
                        }
                        var nameProp = elem.FindPropertyRelative("m_Name");
                        if (nameProp != null) { changes += $"\n  名称: {name} -> {newName}"; nameProp.stringValue = newName; }
                    }

                    var typeProp = elem.FindPropertyRelative("m_Type");
                    if (typeProp != null)
                    {
                        int tv = typeProp.intValue;
                        if (argsJson["defaultFloat"] != null && tv == 1)
                        { var f = elem.FindPropertyRelative("m_DefaultFloat"); if (f != null) { changes += $"\n  Float默认值: {f.floatValue} -> {(float)argsJson["defaultFloat"]}"; f.floatValue = (float)argsJson["defaultFloat"]; } }
                        if (argsJson["defaultInt"] != null && tv == 3)
                        { var i = elem.FindPropertyRelative("m_DefaultInt"); if (i != null) { changes += $"\n  Int默认值: {i.intValue} -> {(int)argsJson["defaultInt"]}"; i.intValue = (int)argsJson["defaultInt"]; } }
                        if (argsJson["defaultBool"] != null && (tv == 4 || tv == 9))
                        { var b = elem.FindPropertyRelative("m_DefaultBool"); if (b != null) { changes += $"\n  Bool默认值: {b.boolValue} -> {(bool)argsJson["defaultBool"]}"; b.boolValue = (bool)argsJson["defaultBool"]; } }
                    }

                    if (string.IsNullOrEmpty(changes)) return Utility.Fail("未指定要修改的属性。");

                    if (!Utility.ShowConfirmDialog("修改参数", $"确定修改参数 '{name}'？{changes}", "确定", "取消")) { serialized.Update(); return Utility.Success("已取消。"); }

                    serialized.ApplyModifiedProperties();
                    AssetTool.AssetModificationTracker.MarkAssetModified();
                    return Utility.Success($"已修改参数:{changes}");
                }
            }
            catch (System.Exception e) { return Utility.Fail($"参数操作时出错: {e.Message}"); }
        }
    }
}
