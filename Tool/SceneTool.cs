using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Linq;

public static class SceneTool
{
    [InitializeOnLoadMethod]
    public static void AutoRegister()
    {
        ToolRegister.AddSyncTool("GetAllGameObjectsInfo", "获取所有游戏对象的信息,如非必要不要使用该工具，可以先使用按照名字查询的工具", new ToolArguments(), GetAllGameObjectsInfo);
        
        ToolRegister.AddSyncTool("GetSelectedGameObjectsInfo", "获取当前用户选中游戏对象的信息", new ToolArguments(), GetSelectedGameObjectsInfo);
        
        ToolRegister.AddSyncTool("GetGameObjectInfo", "获取指定游戏对象的信息", new ToolArguments
        {
            properties = new Dictionary<string, ToolProperty>
            {
                {"name", new ToolProperty(ToolType.String, "游戏对象的名称")}
            },
            required = new string[] { "name" }
        }, GetGameObjectInfo);

        ToolRegister.AddSyncTool("CreateGameObject", "创建一个新的游戏对象，只有Transform组件", new ToolArguments
        {
            properties = new Dictionary<string, ToolProperty>
            {
                {"name", new ToolProperty(ToolType.String, "游戏对象的名称")},
                {"local_position",new ToolProperty(ToolType.Array, "游戏对象的位置,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象位置坐标分量"))},
                {"local_rotation",new ToolProperty(ToolType.Array, "游戏对象旋转,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象旋转角度分量"))},
                {"local_scale",new ToolProperty(ToolType.Array, "游戏对象缩放,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象缩放分量"))},
                {"tag", new ToolProperty(ToolType.String, "游戏对象的标签")},
                {"layer", new ToolProperty(ToolType.Integer, "游戏对象的层级")},
                {"parent", new ToolProperty(ToolType.String, "游戏对象的父对象名称,不传入则会设置为场景根物体")}
            },
            required = new string[] { "name" }
        }, CreateGameObject);
        ToolRegister.AddSyncTool("CreatePrimitive","创建游戏的基础对象，比如立方体、球体、圆柱、胶囊、平面和四边形",new ToolArguments
        {
            properties = new Dictionary<string, ToolProperty>
            {
                {"name", new ToolProperty(ToolType.String, "游戏对象的名称")},
                {"type", new ToolProperty(ToolType.String, "游戏对象类型",new string[] {"Cube","Sphere","Cylinder","Capsule","Plane","Quad"})},
                {"local_position",new ToolProperty(ToolType.Array, "游戏对象位置,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象位置坐标分量"))},
                {"local_rotation",new ToolProperty(ToolType.Array, "游戏对象旋转,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象旋转角度分量"))},
                {"local_scale",new ToolProperty(ToolType.Array, "游戏对象缩放,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象缩放分量"))},
                {"tag", new ToolProperty(ToolType.String, "游戏对象的标签")},
                {"layer", new ToolProperty(ToolType.Integer, "游戏对象的层级")},
                {"parent", new ToolProperty(ToolType.String, "游戏对象要挂载的父对象名称,不传入则会设置为场景根物体")}
            },
            required=new string[] {"name","type"}
        },CreatePrimitive);

        ToolRegister.AddSyncTool("AlterGameObject", "修改游戏对象的数据。如果修改父对象的同时修改位置、旋转或缩放，则会先修改父对象再修改位置、旋转或缩放", new ToolArguments
        {
            properties = new Dictionary<string, ToolProperty>
            {
                {"name",new ToolProperty(ToolType.String,"游戏对象的名称")},
                {"new_name",new ToolProperty(ToolType.String,"游戏对象修改后的名称")},
                {"local_position",new ToolProperty(ToolType.Array, "游戏对象修改后的位置,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象位置坐标分量"))},
                {"local_rotation",new ToolProperty(ToolType.Array, "游戏对象修改后的旋转,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象旋转角度分量"))},
                {"local_scale",new ToolProperty(ToolType.Array, "游戏对象修改后的缩放,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象缩放分量"))},
                {"tag", new ToolProperty(ToolType.String, "游戏对象修改后的标签")},
                {"layer", new ToolProperty(ToolType.Integer, "游戏对象修改后的层级")},
                {"parent", new ToolProperty(ToolType.String, "游戏对象要挂载的父对象名称,如果要设置为场景根物体请传入字符串\"null\" ")}
            },
            required = new string[] { "name" }
        }, AlterGameObject);
        ToolRegister.AddSyncTool("DeleteGameObject","删除单个游戏对象",new ToolArguments
        {
            properties = new Dictionary<string, ToolProperty>
            {
                {"name",new ToolProperty(ToolType.String,"游戏对象的名称")}
            },
            required = new string [] {"name"}
        },DeleteGameObject);
        ToolRegister.AddSyncTool("DeleteGameObjects","删除多个游戏对象",new ToolArguments
        {
            properties = new Dictionary<string, ToolProperty>
            {
                {"names",new ToolProperty(ToolType.Array, "游戏对象的名称列表",new ToolProperty(ToolType.String, "游戏对象名称"))}
            },
            required = new string [] {"names"}
        },DeleteGameObjects);
    }

    private static string GetAllGameObjectsInfo(string args)
    {
        var allObjects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        List<object> objectList = new List<object>();
        try
        {
            foreach (var obj in allObjects)
            {
                objectList.Add(new
                {
                    name = obj.name,
                    transform = new
                    {
                        position = obj.transform.position.ToString(),
                        rotation = obj.transform.rotation.eulerAngles.ToString(),
                        scale = obj.transform.localScale.ToString()
                    },
                    layer = obj.layer.ToString(),
                    tag = obj.tag.ToString(),
                    active = obj.activeSelf.ToString(),
                    is_static = obj.isStatic.ToString(),
                    components = new List<string>(obj.GetComponents<Component>().Select(c => c != null ? c.GetType().Name : "Missing Script")),
                    parent = obj.transform.parent != null ? obj.transform.parent.name : "null"
                });
            }
            return JsonConvert.SerializeObject(objectList);
        }
        catch (System.Exception e)
        {
            return "获取对象信息失败：" + e.Message;
        }
    }

    private static string GetSelectedGameObjectsInfo(string args)
    {
        var selectedObjects = UnityEditor.Selection.gameObjects;
        List<object> objectList = new List<object>();
        try
        {
            foreach (var obj in selectedObjects)
            {
                objectList.Add(new
                {
                    name = obj.name,
                    transform = new
                    {
                        position = obj.transform.position.ToString(),
                        rotation = obj.transform.rotation.eulerAngles.ToString(),
                        scale = obj.transform.localScale.ToString()
                    },
                    layer = obj.layer.ToString(),
                    tag = obj.tag.ToString(),
                    active = obj.activeSelf.ToString(),
                    is_static = obj.isStatic.ToString(),
                    components = new List<string>(obj.GetComponents<Component>().Select(c => c != null ? c.GetType().Name : "Missing Script"))
                });
            }
            return JsonConvert.SerializeObject(objectList);
        }
        catch (System.Exception e)
        {
            return "获取对象信息失败：" + e.Message;
        }
    }

    private static string GetGameObjectInfo(string args)
    {
        try
        {
            var argsJson = JObject.Parse(args);
            if (!argsJson.ContainsKey("name"))
            {
                return "游戏对象名称参数错误";
            }
            var name = argsJson["name"].ToString();
            var obj = GameObject.Find(name);
            if (obj == null)
            {
                return "游戏对象不存在";
            }
            var objectInfo = new
            {
                name = obj.name,
                transform = new
                {
                    position = obj.transform.position.ToString(),
                    rotation = obj.transform.rotation.eulerAngles.ToString(),
                    scale = obj.transform.localScale.ToString()
                },
                layer = obj.layer.ToString(),
                tag = obj.tag.ToString(),
                active = obj.activeSelf.ToString(),
                is_static = obj.isStatic.ToString(),
                components = new List<string>(obj.GetComponents<Component>().Select(c => c != null ? c.GetType().Name : "Missing Script"))
            };
            return JsonConvert.SerializeObject(objectInfo);
        }
        catch (System.Exception e)
        {
            return "获取对象信息失败：" + e.Message;
        }
    }

    private static string CreateGameObject(string args)
    {
        try
        {
            var argsJson = JObject.Parse(args);
            if (!argsJson.ContainsKey("name"))
            {
                return "游戏对象名称参数错误";
            }
            
            string name = argsJson["name"].ToString();
            var obj = new GameObject(name);
            
            // 加入 Undo 支持：AI 乱建东西可以一键撤销
            Undo.RegisterCreatedObjectUndo(obj, "AI Create GameObject");

            // 先处理父对象，避免坐标偏移
            if (argsJson.TryGetValue("parent", out JToken parent))
            {
                if (!string.IsNullOrEmpty(parent.ToString()))
                {
                    var parentObj = GameObject.Find(parent.ToString());
                    if (parentObj != null)
                    {
                        obj.transform.SetParent(parentObj.transform, false);
                    }
                    else
                    {
                        return $"父对象 '{parent}' 不存在";
                    }
                }
                else
                {
                    return "父对象不存在";
                }
            }

            if (argsJson.TryGetValue("local_position", out JToken localPosition))
            {
                JArray posArray = localPosition.Type == JTokenType.String ? JArray.Parse(localPosition.ToString()) : localPosition as JArray;
                if (posArray != null && posArray.Count == 3)
                {
                    obj.transform.localPosition = new Vector3((float)posArray[0], (float)posArray[1], (float)posArray[2]);
                }
                else return "游戏对象位置参数错误,格式应为 [x, y, z]";
            }

            if (argsJson.TryGetValue("local_rotation", out JToken localRotation))
            {
                JArray rotArray = localRotation.Type == JTokenType.String ? JArray.Parse(localRotation.ToString()) : localRotation as JArray;
                if (rotArray != null && rotArray.Count == 3)
                {
                    obj.transform.localRotation = Quaternion.Euler((float)rotArray[0], (float)rotArray[1], (float)rotArray[2]);
                }
                else return "游戏对象旋转参数错误,格式应为 [x, y, z]";
            }

            if (argsJson.TryGetValue("local_scale", out JToken localScale))
            {
                JArray scaleArray = localScale.Type == JTokenType.String ? JArray.Parse(localScale.ToString()) : localScale as JArray;
                if (scaleArray != null && scaleArray.Count == 3)
                {
                    obj.transform.localScale = new Vector3((float)scaleArray[0], (float)scaleArray[1], (float)scaleArray[2]);
                }
                else return "游戏对象缩放参数错误,格式应为 [x, y, z]";
            }

            if (argsJson.TryGetValue("tag", out JToken tag))
            {
                try { obj.tag = tag.ToString(); }
                catch { return "游戏对象标签参数错误"; }
            }

            if (argsJson.TryGetValue("layer", out JToken layer))
            {
                try { obj.layer = int.Parse(layer.ToString()); }
                catch { return "游戏对象层级参数错误,应为整数"; }
            }

            EditorUtility.SetDirty(obj);
            return "成功创建游戏对象：" + obj.name;
        }
        catch (System.Exception e)
        {
            return "创建游戏对象失败：" + e.Message;
        }
    }
    private static string CreatePrimitive(string args)
    {
        var argsJson = JObject.Parse(args);
        if(!argsJson.ContainsKey("name"))
        {
            return "游戏对象名称参数错误";
        }
        if(!argsJson.ContainsKey("type"))
        {
            return "游戏对象类型参数错误";
        }
        string name = argsJson["name"].ToString();
        string type = argsJson["type"].ToString();
        JArray posArray = null;
        JArray rotArray = null;
        JArray scaleArray = null;
        string tag = "Untagged";
        int layer = 0;
        GameObject parent = null; 
        if(argsJson.TryGetValue("local_position", out JToken localPosition))
        {
            posArray = localPosition.Type == JTokenType.String ? JArray.Parse(localPosition.ToString()) : localPosition as JArray;
            if(posArray == null || posArray.Count != 3)
            {
                return "游戏对象位置参数错误,格式应为 [x, y, z]";
            }
        }
        if(argsJson.TryGetValue("local_rotation", out JToken localRotation))
        {
            rotArray = localRotation.Type == JTokenType.String ? JArray.Parse(localRotation.ToString()) : localRotation as JArray;
            if(rotArray == null || rotArray.Count != 3)
            {
                return "游戏对象旋转参数错误,格式应为 [x, y, z]";
            }
        }
        if(argsJson.TryGetValue("local_scale", out JToken localScale))
        {
            scaleArray = localScale.Type == JTokenType.String ? JArray.Parse(localScale.ToString()) : localScale as JArray;
            if(scaleArray == null || scaleArray.Count != 3)
            {
                return "游戏对象缩放参数错误,格式应为 [x, y, z]";
            }
        }
        if(argsJson.TryGetValue("tag", out JToken tagToken))
        {
            try
            {
                tag = tagToken.ToString();
            }
            catch
            {
                return "游戏对象标签参数错误";

            }
        }
        if(argsJson.TryGetValue("layer", out JToken layerToken))
        {
            try
            {
                layer = int.Parse(layerToken.ToString());
            }
            catch
            {
                return "游戏对象层级参数错误,游戏对象层级不存在或不是整数";
            }
        }
        if(argsJson.TryGetValue("parent", out JToken targetParent))
        {
            if(targetParent != null)
            {
                if(targetParent.ToString() == "null" || string.IsNullOrEmpty(targetParent.ToString()))
                {
                    parent = null;
                }
                else
                {
                    parent = GameObject.Find(targetParent.ToString());
                    if(parent == null)
                    {
                        return "该父对象不存在";
                    }
                }
            }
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
                    return "不支持的基元类型";
            }
            Undo.RegisterCreatedObjectUndo(obj, "AI Create Primitive");
            obj.name = name;
            obj.tag = tag;
            obj.layer = layer;
            if(parent != null)
            {
                obj.transform.SetParent(parent.transform, false);
            }
            if(posArray != null)
            {
                obj.transform.localPosition = new Vector3(float.Parse(posArray[0].ToString()), float.Parse(posArray[1].ToString()), float.Parse(posArray[2].ToString()));
            }
            if(rotArray != null)
            {
                obj.transform.localRotation = Quaternion.Euler(float.Parse(rotArray[0].ToString()), float.Parse(rotArray[1].ToString()), float.Parse(rotArray[2].ToString()));
            }
            if(scaleArray != null)
            {
                obj.transform.localScale = new Vector3(float.Parse(scaleArray[0].ToString()), float.Parse(scaleArray[1].ToString()), float.Parse(scaleArray[2].ToString()));
            }
            return $"成功创建了游戏对象: {name}";
        }
        catch (System.Exception e)
        {
            return $"创建游戏对象失败: {e.Message}";
        }

    }

    private static string AlterGameObject(string args)
    {
        try
        {
            var argsJson = JObject.Parse(args);
            bool isAlter = false;
            
            if (!argsJson.ContainsKey("name"))
            {
                return "游戏对象名称参数错误";
            }
            
            var obj = GameObject.Find(argsJson["name"].ToString());
            if (obj == null)
            {
                return "游戏对象不存在";
            }

            Undo.RecordObject(obj, "AI Alter GameObject");
            Undo.RecordObject(obj.transform, "AI Alter Transform");

            if (argsJson.TryGetValue("parent", out JToken parent))
            {
                if (parent != null)
                {
                    if (parent.ToString() == "null" || string.IsNullOrEmpty(parent.ToString()))
                    {
                        obj.transform.SetParent(null, false);
                        isAlter = true;
                    }
                    else
                    {
                        var parentObj = GameObject.Find(parent.ToString());
                        if (parentObj != null)
                        {
                            obj.transform.SetParent(parentObj.transform, false);
                            isAlter = true;
                        }
                        else
                        {
                            return "该父对象不存在";
                        }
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
                        obj.transform.localPosition = new Vector3((float)posArray[0], (float)posArray[1], (float)posArray[2]);
                        isAlter = true;
                    }
                    else
                    {
                        return "游戏对象位置参数错误,格式应为 [x, y, z]";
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
                        obj.transform.localRotation = Quaternion.Euler((float)rotArray[0], (float)rotArray[1], (float)rotArray[2]);
                        isAlter = true;
                    }
                    else
                    {
                        return "游戏对象旋转参数错误,格式应为 [x, y, z]";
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
                        obj.transform.localScale = new Vector3((float)scaleArray[0], (float)scaleArray[1], (float)scaleArray[2]);
                        isAlter = true;
                    }
                    else
                    {
                        return "游戏对象缩放参数错误,格式应为 [x, y, z]";
                    }
                }
            }

            if (argsJson.TryGetValue("tag", out JToken tag))
            {
                if (tag != null)
                {
                    try
                    {
                        obj.tag = tag.ToString();
                        isAlter = true;
                    }
                    catch
                    {
                        return "游戏对象标签参数错误";
                    }
                }
            }

            if (argsJson.TryGetValue("layer", out JToken layer))
            {
                if (layer != null)
                {
                    try
                    {
                        obj.layer = int.Parse(layer.ToString());
                        isAlter = true;
                    }
                    catch
                    {
                        return "游戏对象层级参数错误，不是整数或没有该层级";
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
                return "成功修改游戏对象：" + obj.name;
            }
            else
            {
                return "游戏对象没有被修改";
            }
        }
        catch (System.Exception e)
        {
            return "修改游戏对象失败：" + e.Message;
        }
    }
    
    private static string DeleteGameObject(string args)
    {
        var argsJson = JObject.Parse(args);
        if (!argsJson.ContainsKey("name"))
        {
            return "游戏对象名称参数错误";
        }
        var name = argsJson["name"].ToString();
        var obj = GameObject.Find(name);
        if (obj == null)
        {
            return "游戏对象不存在";
        }
        bool confirm = EditorUtility.DisplayDialog(
            "AI 操作确认", 
            $"AI 助手请求删除游戏对象: '{name}'\n\n你确定要删除它吗？", 
            "确定删除", 
            "取消"
        );
        // 如果用户点击了“取消”，则拦截操作并返回提示给大模型
        if (!confirm)
        {
            return "用户在弹窗中取消了删除操作";
        }
        try
        {
            Undo.DestroyObjectImmediate(obj);
            return "成功删除游戏对象：" + name;
        }
        catch (System.Exception e)
        {
            return "删除游戏对象失败：" + e.Message;
        }
    }
    private static string DeleteGameObjects(string args)
    {
        var argsJson = JObject.Parse(args);
        if (!argsJson.ContainsKey("names"))
        {
            return "游戏对象名称参数错误";
        }
        var names = JArray.Parse(argsJson["names"].ToString());
        string success = "";
        string fail = "";
        bool comfirm = EditorUtility.DisplayDialog(
            "AI 操作确认", 
            $"AI 助手请求删除游戏对象: '{names}'\n\n你确定要删除它吗？", 
            "确定删除", 
            "取消"
        );
        if (!comfirm)
        {
            return "用户在弹窗中取消了删除操作";
        }
        try
        {
            foreach(var name in names)
            {
                GameObject obj =GameObject.Find(name.ToString());
                if(obj == null)
                {
                    fail += name.ToString() + " ";
                }
                else
                {
                    Undo.DestroyObjectImmediate(obj);
                    success += name.ToString() + " ";
                }
            }
            return "成功删除游戏对象：" + success + "\n失败游戏对象：" + fail;
        }
        catch(System.Exception e)
        {
            return "删除游戏对象失败：" + e.Message;
        }
    }
}