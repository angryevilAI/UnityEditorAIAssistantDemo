using UnityEngine;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class GameObjectTool
    {
        public string CreateGameObject(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("name"))
                {
                    return Utility.Fail("GameObject name parameter error.");
                }

                string name = argsJson["name"].ToString();

                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_gameobject_create_title"),
                    LocalizationManager.TrFormat("dialog_gameobject_create_msg", name) + "\n\n" +
                    LocalizationManager.Tr("dialog_ask_execute"),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );
                if (!confirm)
                {
                    return Utility.Fail("User cancelled creating the GameObject.");
                }

                var obj = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(obj, "AI Create GameObject");

                if (argsJson.TryGetValue("parent_id", out JToken parent))
                {
                    if (!string.IsNullOrEmpty(parent.ToString()))
                    {
                        int parent_id = int.Parse(parent.ToString());
                        var parentObj = Utility.IdToObject(parent_id);
                        if(parentObj == null)
                        {
                            return Utility.Fail($"Parent object with id {parent_id} does not exist.");
                        }
                        if(!(parentObj is GameObject))
                        {
                            return Utility.Fail($"Object with id {parent_id} is not a GameObject.");
                        }
                        GameObject parentGameObject = parentObj as GameObject;
                        obj.transform.SetParent(parentGameObject.transform, false);
                    }
                    else
                    {
                        return Utility.Fail("Parent object does not exist.");
                    }
                }

                if (argsJson.TryGetValue("local_position", out JToken localPosition))
                {
                    JArray posArray = localPosition.Type == JTokenType.String ? JArray.Parse(localPosition.ToString()) : localPosition as JArray;
                    if (posArray != null && posArray.Count == 3)
                    {
                        obj.transform.localPosition = new Vector3((float)posArray[0], (float)posArray[1], (float)posArray[2]);
                    }
                    else return Utility.Fail("GameObject position parameter error, format should be [x, y, z].");
                }

                if (argsJson.TryGetValue("local_rotation", out JToken localRotation))
                {
                    JArray rotArray = localRotation.Type == JTokenType.String ? JArray.Parse(localRotation.ToString()) : localRotation as JArray;
                    if (rotArray != null && rotArray.Count == 3)
                    {
                        obj.transform.localRotation = Quaternion.Euler((float)rotArray[0], (float)rotArray[1], (float)rotArray[2]);
                    }
                    else return Utility.Fail("GameObject rotation parameter error, format should be [x, y, z].");
                }

                if (argsJson.TryGetValue("local_scale", out JToken localScale))
                {
                    JArray scaleArray = localScale.Type == JTokenType.String ? JArray.Parse(localScale.ToString()) : localScale as JArray;
                    if (scaleArray != null && scaleArray.Count == 3)
                    {
                        obj.transform.localScale = new Vector3((float)scaleArray[0], (float)scaleArray[1], (float)scaleArray[2]);
                    }
                    else return Utility.Fail("GameObject scale parameter error, format should be [x, y, z].");
                }

                if (argsJson.TryGetValue("tag", out JToken tag))
                {
                    try { obj.tag = tag.ToString(); }
                    catch { return Utility.Fail("GameObject tag parameter error."); }
                }

                if (argsJson.TryGetValue("layer", out JToken layer))
                {
                    try { obj.layer = int.Parse(layer.ToString()); }
                    catch { return Utility.Fail("GameObject layer parameter error, should be an integer."); }
                }

                EditorUtility.SetDirty(obj);
                return Utility.Success("Successfully created GameObject: " + obj.name);
            }
            catch (System.Exception e)
            {
                return Utility.Fail("Failed to create GameObject: " + e.Message);
            }
        }
    }
}
