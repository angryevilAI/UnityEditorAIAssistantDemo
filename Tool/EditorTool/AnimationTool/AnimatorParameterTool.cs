using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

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

                if (string.IsNullOrEmpty(controllerPath) || string.IsNullOrEmpty(action)) return Utility.Fail("Missing controllerPath or action");
                if (action != "add" && action != "remove" && action != "set") return Utility.Fail("action must be add/remove/set");
                if (string.IsNullOrEmpty(name)) return Utility.Fail("Missing name");

                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"Cannot find Controller -> {controllerPath}");

                if (action == "add")
                {
                    if (string.IsNullOrEmpty(typeStr)) return Utility.Fail("add operation requires type");
                    foreach (var p in controller.parameters) { if (p.name == name) return Utility.Fail($"Parameter '{name}' already exists"); }

                    AnimatorControllerParameterType type;
                    switch (typeStr) { case "Float": type = AnimatorControllerParameterType.Float; break; case "Int": type = AnimatorControllerParameterType.Int; break; case "Bool": type = AnimatorControllerParameterType.Bool; break; case "Trigger": type = AnimatorControllerParameterType.Trigger; break; default: return Utility.Fail($"Unknown type '{typeStr}'"); }

                    if (!Utility.ShowConfirmDialog(_toolEnvironment,
                        LocalizationManager.Tr("dialog_animator_add_param_title"),
                        LocalizationManager.TrFormat("dialog_animator_add_param_msg", name, typeStr),
                        LocalizationManager.Tr("btn_ok"),
                        LocalizationManager.Tr("btn_cancel"))) return Utility.Fail("User cancelled adding the parameter.");

                    controller.AddParameter(name, type);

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
                    _toolEnvironment.NotifyAssetModified();
                    return Utility.Success($"Added parameter '{name}' ({typeStr})");
                }
                else if (action == "remove")
                {
                    bool found = false;
                    foreach (var p in controller.parameters) { if (p.name == name) { found = true; break; } }
                    if (!found) return Utility.Fail($"Cannot find parameter '{name}'");

                    if (!Utility.ShowConfirmDialog(_toolEnvironment,
                        LocalizationManager.Tr("dialog_animator_delete_param_title"),
                        LocalizationManager.TrFormat("dialog_animator_delete_param_msg", name),
                        LocalizationManager.Tr("btn_ok"),
                        LocalizationManager.Tr("btn_cancel"))) return Utility.Fail("User cancelled deleting the parameter.");

                    foreach (var p in controller.parameters) { if (p.name == name) { controller.RemoveParameter(p); break; } }

                    EditorUtility.SetDirty(controller);
                    _toolEnvironment.NotifyAssetModified();
                    return Utility.Success($"Deleted parameter '{name}'");
                }
                else // set
                {
                    string newName = argsJson["newName"]?.ToString();
                    var serialized = new SerializedObject(controller);
                    var paramsProp = serialized.FindProperty("m_AnimatorParameters");
                    if (paramsProp == null) return Utility.Fail("Cannot access parameter list");

                    int foundIndex = -1;
                    for (int i = 0; i < paramsProp.arraySize; i++)
                    {
                        var nProp = paramsProp.GetArrayElementAtIndex(i).FindPropertyRelative("m_Name");
                        if (nProp != null && nProp.stringValue == name) { foundIndex = i; break; }
                    }
                    if (foundIndex < 0) return Utility.Fail($"Cannot find parameter '{name}'");

                    var elem = paramsProp.GetArrayElementAtIndex(foundIndex);
                    string changes = "";

                    if (!string.IsNullOrEmpty(newName) && newName != name)
                    {
                        for (int i = 0; i < paramsProp.arraySize; i++)
                        {
                            if (i == foundIndex) continue;
                            var nProp = paramsProp.GetArrayElementAtIndex(i).FindPropertyRelative("m_Name");
                            if (nProp != null && nProp.stringValue == newName) return Utility.Fail($"A parameter named '{newName}' already exists");
                        }
                        var nameProp = elem.FindPropertyRelative("m_Name");
                        if (nameProp != null) { changes += $"\n  Name: {name} -> {newName}"; nameProp.stringValue = newName; }
                    }

                    var typeProp = elem.FindPropertyRelative("m_Type");
                    if (typeProp != null)
                    {
                        int tv = typeProp.intValue;
                        if (argsJson["defaultFloat"] != null && tv == 1)
                        { var f = elem.FindPropertyRelative("m_DefaultFloat"); if (f != null) { changes += $"\n  Float default: {f.floatValue} -> {(float)argsJson["defaultFloat"]}"; f.floatValue = (float)argsJson["defaultFloat"]; } }
                        if (argsJson["defaultInt"] != null && tv == 3)
                        { var i = elem.FindPropertyRelative("m_DefaultInt"); if (i != null) { changes += $"\n  Int default: {i.intValue} -> {(int)argsJson["defaultInt"]}"; i.intValue = (int)argsJson["defaultInt"]; } }
                        if (argsJson["defaultBool"] != null && (tv == 4 || tv == 9))
                        { var b = elem.FindPropertyRelative("m_DefaultBool"); if (b != null) { changes += $"\n  Bool default: {b.boolValue} -> {(bool)argsJson["defaultBool"]}"; b.boolValue = (bool)argsJson["defaultBool"]; } }
                    }

                    if (string.IsNullOrEmpty(changes)) return Utility.Fail("No properties specified to modify.");

                    if (!Utility.ShowConfirmDialog(_toolEnvironment,
                        LocalizationManager.Tr("dialog_animator_set_param_title"),
                        LocalizationManager.TrFormat("dialog_animator_set_param_msg", name) + changes,
                        LocalizationManager.Tr("btn_ok"),
                        LocalizationManager.Tr("btn_cancel"))) { serialized.Update(); return Utility.Fail("User cancelled modifying the parameter."); }

                    serialized.ApplyModifiedProperties();
                    _toolEnvironment.NotifyAssetModified();
                    return Utility.Success($"Modified parameter:{changes}");
                }
            }
            catch (System.Exception e) { return Utility.Fail($"Parameter operation error: {e.Message}"); }
        }
    }
}
