using UnityEngine;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using System;


namespace UnityEditorAIAssistant.Tools
{
    public static partial class SceneTool
    {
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

                var obj = FindGameObject(argsJson["name"].ToString());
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
                            var parentObj = FindGameObject(parent.ToString());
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

                if(argsJson.TryGetValue("active",out JToken active))
                {
                    if(active != null)
                    {
                        try
                        {
                            bool isAcitvate=bool.Parse(active.ToString());
                            obj.SetActive(isAcitvate);
                            isAlter=true;
                        }
                        catch(Exception e)
                        {
                            return $"active解析发生错误:{e.Message}";
                        }
                    }
                    else
                    {
                        return "游戏对象激活参数错误";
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
    }
}