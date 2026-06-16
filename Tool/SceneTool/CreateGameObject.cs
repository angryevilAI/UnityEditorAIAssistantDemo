using UnityEngine;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace UnityEditorAIAssistant.Tools
{
    public partial class SceneTool
    {
        public string CreateGameObject(string args)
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
                if (argsJson.TryGetValue("parent_id", out JToken parent))
                {
                    if (!string.IsNullOrEmpty(parent.ToString()))
                    {
                        int parent_id = int.Parse(parent.ToString());
                        var parentObj = Utility.IdToObject(parent_id);
                        if(parentObj == null)
                        {
                            return $"id为{parent_id}的父对象不存在";
                        }
                        if(!(parentObj is GameObject))
                        {
                            return $"id为{parent_id}的物体不是GameObject";
                        }
                        GameObject parentGameObject = parentObj as GameObject;
                        obj.transform.SetParent(parentGameObject.transform, false);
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
    }
}
