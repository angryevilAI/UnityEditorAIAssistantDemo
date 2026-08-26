using UnityEngine;
using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditorAIAssistant.Localization;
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
                    return Utility.Fail("Parameter error: 'id' is required.");
                }
                int id = int.Parse(argsJson["id"].ToString());
                
                var obj = Utility.IdToObject(id);
                if (obj == null)
                {
                    return Utility.Fail($"Object with id {id} does not exist.");
                }
                if(!(obj is GameObject gameObject))
                {
                    return Utility.Fail($"Object with id {id} exists but is not a GameObject.");
                }
                var componentType = argsJson["component"];
                Type targetType = Utility.FindType(componentType);
                if (targetType == null)
                {
                    return Utility.Fail("Component type does not exist.");
                }
                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_component_add_title"),
                    LocalizationManager.TrFormat("dialog_component_add_msg", gameObject.name, componentType) + "\n\n" +
                    LocalizationManager.Tr("dialog_ask_execute"),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );
                if (!confirm)
                {
                    return Utility.Fail("User cancelled adding the component.");
                }

                var component = Undo.AddComponent(gameObject, targetType);
                return Utility.Success("Successfully added component: " + component.GetType().Name);
            }
            catch (Exception e)
            {
                return Utility.Fail("Failed to add component: " + e.Message);
            }
        }
    }
}
