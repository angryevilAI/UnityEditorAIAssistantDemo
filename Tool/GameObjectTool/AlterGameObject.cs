using UnityEngine;
using Newtonsoft.Json.Linq;
using UnityEditor;
using System;
using System.Text;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class GameObjectTool
    {
        private string AlterGameObject(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                bool isAlter = false;

                if (!argsJson.ContainsKey("id"))
                {
                    return Utility.Fail("Parameter error: 'id' is required.");
                }
                int id = int.Parse(argsJson["id"].ToString());
                var obj = Utility.IdToObject(id);
                if (obj == null)
                {
                    return Utility.Fail($"Object with id {id} does not exist.");
                }
                if (!(obj is GameObject gameObject))
                {
                    return Utility.Fail($"Object with id {id} is not a GameObject!");
                }

                StringBuilder summary = new StringBuilder();
                summary.AppendLine(LocalizationManager.TrFormat("dialog_gameobject_alter_go_msg", gameObject.name));
                summary.AppendLine();
                if (argsJson.ContainsKey("new_name")) summary.AppendLine($" Rename: -> {argsJson["new_name"]}");
                if (argsJson.ContainsKey("parent_id")) summary.AppendLine($" Change parent");
                if (argsJson.ContainsKey("local_position")) summary.AppendLine($" Change position");
                if (argsJson.ContainsKey("local_rotation")) summary.AppendLine($" Change rotation");
                if (argsJson.ContainsKey("local_scale")) summary.AppendLine($" Change scale");
                if (argsJson.ContainsKey("active")) summary.AppendLine($" Change active state -> {argsJson["active"]}");
                if (argsJson.ContainsKey("tag")) summary.AppendLine($" Change tag -> {argsJson["tag"]}");
                if (argsJson.ContainsKey("layer")) summary.AppendLine($" Change layer -> {argsJson["layer"]}");

                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_gameobject_alter_go_title"),
                    summary.ToString(),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );
                if (!confirm)
                    return Utility.Fail("User cancelled the alter GameObject operation.");

                Undo.RecordObject(gameObject, "AI Alter GameObject");
                Undo.RecordObject(gameObject.transform, "AI Alter Transform");

                if (argsJson.TryGetValue("parent_id", out JToken parent))
                {
                    if (parent != null)
                    {
                        if (parent.ToString() == "null" || string.IsNullOrEmpty(parent.ToString()))
                        {
                            gameObject.transform.SetParent(null, false);
                            isAlter = true;
                        }
                        else
                        {
                            int parent_id = int.Parse(parent.ToString());
                            var parentObj = Utility.IdToObject(parent_id);
                            if (parentObj == null)
                            {
                                return Utility.Fail($"Parent object with id {parent_id} does not exist.");
                            }
                            if (parentObj != null && !(parentObj is GameObject))
                            {
                                return Utility.Fail($"Object with id {parent_id} is not a GameObject.");
                            }
                            GameObject parentGameObject = parentObj as GameObject;
                            gameObject.transform.SetParent(parentGameObject.transform, false);
                            isAlter = true;
                        }
                    }
                }

                if (argsJson.TryGetValue("local_position", out JToken localPosition))
                {
                    if (localPosition != null)
                    {
                        JArray posArray = localPosition.Type == JTokenType.String ? JArray.Parse(localPosition.ToString()) : localPosition as JArray;
                        if (posArray != null && posArray.Count == 3)
                        {
                            gameObject.transform.localPosition = new Vector3((float)posArray[0], (float)posArray[1], (float)posArray[2]);
                            isAlter = true;
                        }
                        else
                        {
                            return Utility.Fail("GameObject position parameter error, format should be [x, y, z].");
                        }
                    }
                }

                if (argsJson.TryGetValue("local_rotation", out JToken localRotation))
                {
                    if (localRotation != null)
                    {
                        JArray rotArray = localRotation.Type == JTokenType.String ? JArray.Parse(localRotation.ToString()) : localRotation as JArray;
                        if (rotArray != null && rotArray.Count == 3)
                        {
                            gameObject.transform.localRotation = Quaternion.Euler((float)rotArray[0], (float)rotArray[1], (float)rotArray[2]);
                            isAlter = true;
                        }
                        else
                        {
                            return Utility.Fail("GameObject rotation parameter error, format should be [x, y, z].");
                        }
                    }
                }

                if (argsJson.TryGetValue("local_scale", out JToken localScale))
                {
                    if (localScale != null)
                    {
                        JArray scaleArray = localScale.Type == JTokenType.String ? JArray.Parse(localScale.ToString()) : localScale as JArray;
                        if (scaleArray != null && scaleArray.Count == 3)
                        {
                            gameObject.transform.localScale = new Vector3((float)scaleArray[0], (float)scaleArray[1], (float)scaleArray[2]);
                            isAlter = true;
                        }
                        else
                        {
                            return Utility.Fail("GameObject scale parameter error, format should be [x, y, z].");
                        }
                    }
                }

                if (argsJson.TryGetValue("active", out JToken active))
                {
                    if (active != null)
                    {
                        try
                        {
                            bool isAcitvate = bool.Parse(active.ToString());
                            gameObject.SetActive(isAcitvate);
                            isAlter = true;
                        }
                        catch (Exception e)
                        {
                            return Utility.Fail($"Active parse error: {e.Message}");
                        }
                    }
                    else
                    {
                        return Utility.Fail("GameObject active parameter error.");
                    }
                }

                if (argsJson.TryGetValue("tag", out JToken tag))
                {
                    if (tag != null)
                    {
                        try
                        {
                            gameObject.tag = tag.ToString();
                            isAlter = true;
                        }
                        catch
                        {
                            return Utility.Fail("GameObject tag parameter error.");
                        }
                    }
                }

                if (argsJson.TryGetValue("layer", out JToken layer))
                {
                    if (layer != null)
                    {
                        try
                        {
                            gameObject.layer = int.Parse(layer.ToString());
                            isAlter = true;
                        }
                        catch
                        {
                            return Utility.Fail("GameObject layer parameter error: not an integer or layer does not exist.");
                        }
                    }
                }

                if (argsJson.TryGetValue("new_name", out JToken new_name))
                {
                    if (new_name != null)
                    {
                        obj.name = new_name.ToString();
                        isAlter = true;
                    }
                }

                if (isAlter)
                {
                    EditorUtility.SetDirty(obj);
                    return Utility.Success("Successfully modified GameObject: " + obj.name);
                }
                else
                {
                    return Utility.Success("GameObject was not modified.");
                }
            }
            catch (System.Exception e)
            {
                return Utility.Fail("Failed to modify GameObject: " + e.Message);
            }
        }
    }
}
