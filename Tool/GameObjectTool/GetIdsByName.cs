using UnityEngine;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Collections.Generic;
using System;

namespace UnityEditorAIAssistant.Tools
{
    public partial class GameObjectTool
    {
        public string GetIdsByName(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("name"))
                {
                    return Utility.Fail("Parameter error: 'name' is required.");
                }
                string name = argsJson["name"].ToString();
                List<GameObject> gameObjectList = FindGameObjects(name);
                List<int> gameObjectIds = new List<int>();
                foreach (var obj in gameObjectList)
                {
                    gameObjectIds.Add(Utility.GetGameObjectId(obj));
                }
                return Utility.Success(JsonConvert.SerializeObject(gameObjectIds));
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error: {e.Message}");
            }
        }
    }
}
