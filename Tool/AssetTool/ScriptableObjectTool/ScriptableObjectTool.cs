using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace UnityEditorAIAssistant.Tools
{
    public partial class ScriptableObjectTool : IToolProvider
    {
        private IToolEnvironment _toolEnvironment;
        public void RegisterTools(ToolRegister toolRegister)
        {
            _toolEnvironment = toolRegister.ToolEnvironment;
            toolRegister.AddSyncTool("GetScriptableObjectInfo",
            "获取 ScriptableObject 资产的序列化字段信息，包括所有字段名、类型和当前值。",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"path", new ToolProperty(ToolType.String, "SO 资产路径，例如 'Assets/Resources/MissionData/MyMission.asset'")}
                },
                required = new string[] { "path" }
            }, GetScriptableObjectInfo);

            toolRegister.AddSyncTool("CreateScriptableObject",
            "创建 ScriptableObject 资产文件。根据指定的类型名称（完整类名）在指定路径创建 .asset 文件。",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"typeName", new ToolProperty(ToolType.String, "要创建的 ScriptableObject 类型名称（完整类名），例如 'MissionDataSO'、'GunDataSO' 等")},
                    {"savePath", new ToolProperty(ToolType.String, "保存路径，例如 'Assets/Resources/MissionData/NewMission.asset'")}
                },
                required = new string[] { "typeName", "savePath" }
            }, CreateScriptableObject);

            toolRegister.AddSyncTool("SetScriptableObjectProperty",
            "修改 ScriptableObject 资产中的序列化字段值。支持 string/int/float/bool/vector2/vector3/enum/object/array 类型。数组用 [index] 访问元素，如 phases[0].field。使用 SerializedObject 安全修改。",
            new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"path", new ToolProperty(ToolType.String, "SO 资产路径，例如 'Assets/Resources/MissionData/MyMission.asset'")},
                    {"property", new ToolProperty(ToolType.String, "要修改的字段名。数组用 [index] 语法，如 missionPhases[0].phaseDescription")},
                    {"value", new ToolProperty(ToolType.String, "要设置的新值。string直接传文本；int/float传数字；bool传'true'/'false'；vector传JSON数组如'[1,2,3]'；enum传枚举名或索引；object传资产路径；array传数组大小数字")},
                    {"type", new ToolProperty(ToolType.String, "值类型：string/int/float/bool/vector2/vector3/enum/object/array，默认 string")}
                },
                required = new string[] { "path", "property", "value" }
            }, SetScriptableObjectProperty);
        }
    }
}
