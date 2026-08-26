using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using UnityEditor;
using UnityEditorAIAssistant.Localization;
namespace UnityEditorAIAssistant.Tools
{
    public partial class ComponentTool
    {
        public string RemoveComponent(string args)
        {
            var argsJson = JObject.Parse(args);
            if (!argsJson.ContainsKey("id") || !argsJson.ContainsKey("component"))
            {
                return Utility.Fail("Parameter error: 'id' (GameObject ID) and 'component' (component name) are required.");
            }
            int id = int.Parse(argsJson["id"].ToString());
            var type = argsJson["component"].ToString();
            UnityEngine.Object obj = Utility.IdToObject(id);
            if(obj == null) return Utility.Fail($"Object with id {id} does not exist.");
            if(!(obj is GameObject gameObject)) return Utility.Fail($"Object with id {id} is not a GameObject.");
            if (String.IsNullOrEmpty(type)) return Utility.Fail("Component type parameter is invalid.");

            Type targetType = Utility.FindType(type);
            if (targetType == null) return Utility.Fail("Component type does not exist.");

            Component component = gameObject.GetComponent(type);
            if (component == null) return Utility.Fail("GameObject does not have this component.");
            if (component is Transform)
            {
                return Utility.Fail("Security restriction: Cannot remove the Transform core component.");
            }

            bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                LocalizationManager.Tr("dialog_component_remove_title"),
                LocalizationManager.TrFormat("dialog_component_remove_msg", gameObject.name, type) + "\n\n" +
                LocalizationManager.Tr("dialog_component_remove_ask"),
                LocalizationManager.Tr("btn_ok"),
                LocalizationManager.Tr("btn_cancel")
            );
            if (!confirm)
            {
                return Utility.Fail("User cancelled removing the component.");
            }
            try
            {
                Undo.DestroyObjectImmediate(component);
                return Utility.Success("Successfully removed component.");
            }
            catch (System.Exception e)
            {
                return Utility.Fail("Failed to remove component: " + e.Message);
            }
        }
    }
}
