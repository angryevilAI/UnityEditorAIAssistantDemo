using UnityEngine;
using Newtonsoft.Json.Linq;
using UnityEditor;
using System;

namespace UnityEditorAIAssistant.Tools
{
    public partial class SceneTool
    {
        private string AlterGameObject(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                bool isAlter = false;

                if (!argsJson.ContainsKey("id"))
                {
                    return Utility.Fail("参数错误:必须要传入id");
                }
                int id = int.Parse(argsJson["id"].ToString());
                var obj = Utility.IdToObject(id);
                if (obj == null)
                {
                    return Utility.Fail($"id为{id}的对象不存在");
                }
                if (!(obj is GameObject gameObject))
                {
                    return Utility.Fail($"id为{id}的物体不是GameObject!");
                }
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
                                return Utility.Fail($"id为{parent_id}的父对象不存在");
                            }
                            if (parentObj != null && !(parentObj is GameObject))
                            {
                                return Utility.Fail($"id为{parent_id}的物体不是GameObject");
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
                            return Utility.Fail("游戏对象位置参数错误,格式应为 [x, y, z]");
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
                            return Utility.Fail("游戏对象旋转参数错误,格式应为 [x, y, z]");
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
                            return Utility.Fail("游戏对象缩放参数错误,格式应为 [x, y, z]");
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
                            return Utility.Fail($"active解析发生错误:{e.Message}");
                        }
                    }
                    else
                    {
                        return Utility.Fail("游戏对象激活参数错误");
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
                            return Utility.Fail("游戏对象标签参数错误");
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
                            return Utility.Fail("游戏对象层级参数错误，不是整数或没有该层级");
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
                    return Utility.Success("成功修改游戏对象：" + obj.name);
                }
                else
                {
                    return Utility.Success("游戏对象没有被修改");
                }
            }
            catch (System.Exception e)
            {
                return Utility.Fail("修改游戏对象失败：" + e.Message);
            }
        }
    }
}
