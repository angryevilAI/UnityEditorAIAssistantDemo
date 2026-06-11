using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System;
namespace UnityEditorAIAssistant.Tools
{
    public partial class ComponentTool:IToolProvider
    {
        public void RegisterTools(ToolRegister toolRegister)
        {
            toolRegister.AddSyncTool("AddComponent", "为指定游戏对象添加组件", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"name", new ToolProperty(ToolType.String, "游戏对象的名称")},
                    {"component", new ToolProperty(ToolType.String, "要添加的组件类型")}
                },
                required = new string[] { "name", "component" }
            }, AddComponent);
            toolRegister.AddSyncTool("RemoveComponent", "删除指定游戏对象的组件", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"name", new ToolProperty(ToolType.String, "游戏对象的名称")},
                    {"component", new ToolProperty(ToolType.String, "要删除的组件类型")}
                },
                required = new string[] { "name", "component" }
            }, RemoveComponent);
            toolRegister.AddSyncTool("GetComponentInfo", "获取指定游戏对象的组件信息", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"name", new ToolProperty(ToolType.String, "游戏对象的名称")},
                    {"component", new ToolProperty(ToolType.String, "要获取信息的组件类型")}
                },
                required = new string[] { "name", "component" }
            }, GetComponentInfo);
            toolRegister.AddSyncTool("SetComponentProperty", "修改指定游戏对象上任意组件的特定公开属性或字段值。在使用此工具前，建议先调用 GetComponentInfo 确认准确的 property 变量名。", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"name", new ToolProperty(ToolType.String, "游戏对象的名称")},
                    {"component", new ToolProperty(ToolType.String, "组件类型名称，例如 Light, BoxCollider, Rigidbody 等")},
                    {"property", new ToolProperty(ToolType.String, "要修改的属性或字段的具体代码变量名，例如 intensity, radius, isTrigger 等")},
                    {"value", new ToolProperty(ToolType.String, "新的数值。注意：必须作为字符串传入！基础类型直接传如 '1.5', 'true'；向量(Vector)类型传JSON数组格式如 '[1.0, 2.0, 3.0]'；颜色(Color)传十六进制如 '#FF0000'")}
                },
                required = new string[] { "name", "component", "property", "value" }
            }, SetComponentProperty);
            toolRegister.AddSyncTool("SetComponentReference", "设置 public 或 [SerializeField] private 的引用，支持场景对象和 Project 面板中的资产。设置材质的shader和属性不要用这个方法，用AlterMaterial！！！",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"target_name_or_path", new ToolProperty(ToolType.String, "目标对象的名称(场景) 或 相对路径(Project资产, 例如 Assets/Prefabs/Player.prefab)")},
                    {"target_is_asset", new ToolProperty(ToolType.Boolean, "目标是否为 Project 面板中的资产。true为资产,false为场景对象")},
                    {"component",new ToolProperty(ToolType.String,"目标组件的类型 (如 PlayerController)")},
                    {"property",new ToolProperty(ToolType.String,"要赋值的变量名")},
                    {"reference_name_or_path",new ToolProperty(ToolType.String,"如果引用的是场景中的物体,填入物体的名字。如果是Project面板的Asset,填入相对路径")},
                    {"reference_is_asset",new ToolProperty(ToolType.Boolean,"引用是否为 Project 面板中的资产,true为是,false为场景中的物体")},
                    {"reference_type", new ToolProperty(ToolType.String, "引用的具体类型 (例如 GameObject, Transform, Material, AudioClip 等)")}
                },
                required = new string[] { "target_name_or_path", "target_is_asset","component", "property", "reference_name_or_path","reference_is_asset",  "reference_type" }
            }, SetComponentReference);
        }

        public static Type FindType(string typeName)
        {
            // 先尝试直接查找 (包含命名空间的情况)
            Type type = Type.GetType(typeName);
            if (type != null) return type;

            // 如果找不到，遍历所有加载的程序集
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                // 尝试在每个程序集中查找 (处理带命名空间的情况)
                type = assembly.GetType(typeName);
                if (type != null) return type;

                // 针对 Unity 常见组件的特例：允许不带命名空间查找
                if (!typeName.Contains("."))
                {
                    type = assembly.GetType("UnityEngine." + typeName);
                    if (type != null) return type;

                    type = assembly.GetType("UnityEngine.UI." + typeName);
                    if (type != null) return type;
                }
            }
            return null;
        }
    }
}
