using UnityEngine;
using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEditor;
namespace UnityEditorAIAssistant.Tools
{
    public partial class ComponentTool
    {
        private string AddComponent(string args)
        {
            var argsJson = JsonConvert.DeserializeObject<Dictionary<string, string>>(args);
            try
            {
                if(!argsJson.ContainsKey("id"))
                {
                    return Utility.Fail("参数错误：必要要包含参数id");
                }
                int id = int.Parse(argsJson["id"].ToString());
                
                var obj = Utility.IdToObject(id);
                if (obj == null)
                {
                    return Utility.Fail($"id为{id}的对象不存在");
                }
                if(!(obj is GameObject gameObject))
                {
                    return Utility.Fail($"id为{id}的对象存在，但不是GameObject");
                }
                var componentType = argsJson["component"];
                Type targetType = Utility.FindType(componentType);
                if (targetType == null)
                {
                    return Utility.Fail("组件类型不存在");
                }
                // 使用 Undo.AddComponent 替代直接 AddComponent，支持 Ctrl+Z 撤销
                var component = Undo.AddComponent(gameObject, targetType);
                return Utility.Success("成功为游戏对象添加组件：" + component.GetType().Name);
            }
            catch (Exception e)
            {
                return Utility.Fail("添加组件失败：" + e.Message);
            }
        }
    }
}
