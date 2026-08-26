using UnityEngine;
using Newtonsoft.Json.Linq;
using UnityEditor;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class GameObjectTool
    {
        private string DeleteGameObjects(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("ids"))
                {
                    return Utility.Fail("GameObject name parameter error.");
                }
                var ids = JArray.Parse(argsJson["ids"].ToString());
                StringBuilder success = new StringBuilder();
                StringBuilder fail = new StringBuilder();
                List<GameObject> gameObjectList = new List<GameObject>();
                foreach (var id in ids)
                {
                    Object obj = Utility.IdToObject((int)id);
                    if (obj == null)
                    {
                        fail.AppendLine($"Object with id {(int)id} does not exist.");
                        continue;
                    }
                    if (!(obj is GameObject))
                    {
                        fail.AppendLine($"Object with id {(int)id} is not a GameObject.");
                        continue;
                    }
                    GameObject gameObject = obj as GameObject;
                    gameObjectList.Add(gameObject);
                }
                string namesString = string.Join(", ", gameObjectList.Select(t => t.name));
                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_gameobject_delete_go_title"),
                    LocalizationManager.TrFormat("dialog_gameobject_delete_go_msg", namesString) + "\n\n" +
                    LocalizationManager.Tr("dialog_gameobject_delete_go_ask"),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );
                if (!confirm)
                {
                    return Utility.Fail("User cancelled deleting the GameObject(s).");
                }
                else
                {
                    foreach (var gameObject in gameObjectList)
                    {
                        success.AppendLine(gameObject.name);
                        Undo.DestroyObjectImmediate(gameObject);
                    }
                    return Utility.Success($"Delete operation succeeded. Success: {success}\nFailed: {fail}");
                }
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"Error: {e.Message}");
            }
        }
    }
}
