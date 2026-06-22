using UnityEngine;
using Newtonsoft.Json.Linq;
using UnityEditor;
using System;
using System.Text;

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

                // 构建修改摘要
                StringBuilder summary = new StringBuilder();
                summary.AppendLine($"确定要修改游戏对象 '{gameObject.name}' 吗？");
                summary.AppendLine();
                if (argsJson.ContainsKey("new_name")) summary.AppendLine($"• 重命名: -> {argsJson["new_name"]}");
                if (argsJson.ContainsKey("parent_id")) summary.AppendLine($"• 修改父对象");
                if (argsJson.ContainsKey("local_position")) summary.AppendLine($"• 修改位置");
                if (argsJson.ContainsKey("local_rotation")) summary.AppendLine($"• 修改旋转");
                if (argsJson.ContainsKey("local_scale")) summary.AppendLine($"• 修改缩放");
                if (argsJson.ContainsKey("active")) summary.AppendLine($"• 修改激活状态 -> {argsJson["active"]}");
                if (argsJson.ContainsKey("tag")) summary.AppendLine($"• 修改标签 -> {argsJson["tag"]}");
                if (argsJson.ContainsKey("layer")) summary.AppendLine($"• 修改层级 -> {argsJson["layer"]}");

                bool confirm = Utility.ShowConfirmDialog(
                    "AI 操作确认 - 修改游戏对象",
                    summary.ToString(),
                    "确定修改",
                    "取消"
                );
                if (!confirm)
                    return Utility.Fail("用户取消了修改游戏对象操作");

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
