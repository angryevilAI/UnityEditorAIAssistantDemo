using UnityEngine;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class GameObjectTool
    {
        private string CreatePrimitive(string args)
        {
            var argsJson = JObject.Parse(args);
            if (!argsJson.ContainsKey("name"))
            {
                return Utility.Fail("GameObject name parameter error.");
            }
            if (!argsJson.ContainsKey("type"))
            {
                return Utility.Fail("GameObject type parameter error.");
            }
            string name = argsJson["name"].ToString();
            string type = argsJson["type"].ToString();
            JArray posArray = null;
            JArray rotArray = null;
            JArray scaleArray = null;
            string tag = "Untagged";
            int layer = 0;
            GameObject parent = null;
            if (argsJson.TryGetValue("local_position", out JToken localPosition))
            {
                posArray = localPosition.Type == JTokenType.String ? JArray.Parse(localPosition.ToString()) : localPosition as JArray;
                if (posArray == null || posArray.Count != 3)
                {
                    return Utility.Fail("GameObject position parameter error, format should be [x, y, z].");
                }
            }
            if (argsJson.TryGetValue("local_rotation", out JToken localRotation))
            {
                rotArray = localRotation.Type == JTokenType.String ? JArray.Parse(localRotation.ToString()) : localRotation as JArray;
                if (rotArray == null || rotArray.Count != 3)
                {
                    return Utility.Fail("GameObject rotation parameter error, format should be [x, y, z].");
                }
            }
            if (argsJson.TryGetValue("local_scale", out JToken localScale))
            {
                scaleArray = localScale.Type == JTokenType.String ? JArray.Parse(localScale.ToString()) : localScale as JArray;
                if (scaleArray == null || scaleArray.Count != 3)
                {
                    return Utility.Fail("GameObject scale parameter error, format should be [x, y, z].");
                }
            }
            if (argsJson.TryGetValue("tag", out JToken tagToken))
            {
                try
                {
                    tag = tagToken.ToString();
                }
                catch
                {
                    return Utility.Fail("GameObject tag parameter error.");
                }
            }
            if (argsJson.TryGetValue("layer", out JToken layerToken))
            {
                try
                {
                    layer = int.Parse(layerToken.ToString());
                }
                catch
                {
                    return Utility.Fail("GameObject layer parameter error: layer is not an integer or does not exist.");
                }
            }
            if (argsJson.TryGetValue("parent_id", out JToken targetParent))
            {
                if (targetParent != null)
                {
                    if (targetParent.ToString() == "null" || string.IsNullOrEmpty(targetParent.ToString()))
                    {
                        parent = null;
                    }
                    else
                    {
                        int parentId = int.Parse(targetParent.ToString());
                        Object parentObject = Utility.IdToObject(parentId);
                        if (parentObject == null)
                        {
                            return Utility.Fail($"Parent object with id {parentId} does not exist.");
                        }
                        if(!(parentObject is GameObject))
                        {
                            return Utility.Fail($"Object with id {parentId} is not a GameObject.");
                        }
                        parent = parentObject as GameObject;
                    }
                }
            }
            bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                LocalizationManager.Tr("dialog_gameobject_create_primitive_title"),
                LocalizationManager.TrFormat("dialog_gameobject_create_primitive_msg", name, type) + "\n\n" +
                LocalizationManager.Tr("dialog_ask_execute"),
                LocalizationManager.Tr("btn_ok"),
                LocalizationManager.Tr("btn_cancel")
            );
            if (!confirm)
            {
                return Utility.Fail("User cancelled creating the primitive.");
            }

            try
            {
                GameObject obj;
                switch (type)
                {
                    case "Cube":
                        obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        break;
                    case "Sphere":
                        obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        break;
                    case "Cylinder":
                        obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        break;
                    case "Capsule":
                        obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                        break;
                    case "Plane":
                        obj = GameObject.CreatePrimitive(PrimitiveType.Plane);
                        break;
                    case "Quad":
                        obj = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        break;
                    default:
                        return Utility.Fail("Unsupported primitive type.");
                }
                Undo.RegisterCreatedObjectUndo(obj, "AI Create Primitive");
                obj.name = name;
                obj.tag = tag;
                obj.layer = layer;
                if (parent != null)
                {
                    obj.transform.SetParent(parent.transform, false);
                }
                if (posArray != null)
                {
                    obj.transform.localPosition = new Vector3(float.Parse(posArray[0].ToString()), float.Parse(posArray[1].ToString()), float.Parse(posArray[2].ToString()));
                }
                if (rotArray != null)
                {
                    obj.transform.localRotation = Quaternion.Euler(float.Parse(rotArray[0].ToString()), float.Parse(rotArray[1].ToString()), float.Parse(rotArray[2].ToString()));
                }
                if (scaleArray != null)
                {
                    obj.transform.localScale = new Vector3(float.Parse(scaleArray[0].ToString()), float.Parse(scaleArray[1].ToString()), float.Parse(scaleArray[2].ToString()));
                }
                return Utility.Success($"Successfully created GameObject: {name}");
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"Failed to create GameObject: {e.Message}");
            }
        }
    }
}
