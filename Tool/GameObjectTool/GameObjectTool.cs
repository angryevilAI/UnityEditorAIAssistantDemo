using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.SceneManagement;
using UnityEditor;

#if UNITY_2021_2_OR_NEWER
using UnityEditor.SceneManagement;
#else
using UnityEditor.Experimental.SceneManagement;
#endif

namespace UnityEditorAIAssistant.Tools
{
    public partial class GameObjectTool : IToolProvider
    {
        private IToolEnvironment _toolEnvironment;
        public void RegisterTools(ToolRegister toolRegister)
        {
            _toolEnvironment = toolRegister.ToolEnvironment;
            toolRegister.AddSyncTool("GetAllGameObjectsInfo", "获取所有游戏对象的信息,如非必要不要使用该工具，可以先使用按照名字查询的工具", new ToolArguments(), GetAllGameObjectsInfo);

            toolRegister.AddSyncTool("GetSelectedGameObjectsInfo", "获取当前用户选中游戏对象的信息", new ToolArguments(), GetSelectedGameObjectsInfo);

            toolRegister.AddSyncTool("GetGameObjectDetailInfo", "获取指定游戏对象的详细信息,包括name,transform,layer,tag,active,is_static,components和parent", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
            {
                {"id", new ToolProperty(ToolType.Integer, "游戏对象的ID")}
            },
                required = new string[] { "id" }
            }, GetGameObjectDetailInfo);

            toolRegister.AddSyncTool("CreateGameObject", "创建一个新的游戏对象，只有Transform组件", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
            {
                {"name", new ToolProperty(ToolType.String, "游戏对象的名称")},
                {"local_position",new ToolProperty(ToolType.Array, "游戏对象的位置,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象位置坐标分量"))},
                {"local_rotation",new ToolProperty(ToolType.Array, "游戏对象旋转,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象旋转角度分量"))},
                {"local_scale",new ToolProperty(ToolType.Array, "游戏对象缩放,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象缩放分量"))},
                {"tag", new ToolProperty(ToolType.String, "游戏对象的标签")},
                {"layer", new ToolProperty(ToolType.Integer, "游戏对象的层级")},
                {"parent_id", new ToolProperty(ToolType.Integer, "游戏对象的父对象的ID,不传入则会设置为场景根物体")}
            },
                required = new string[] { "name" }
            }, CreateGameObject);
            toolRegister.AddSyncTool("CreatePrimitive", "创建游戏的基础对象，比如立方体、球体、圆柱、胶囊、平面和四边形", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
            {
                {"name", new ToolProperty(ToolType.String, "游戏对象的名称")},
                {"type", new ToolProperty(ToolType.String, "游戏对象类型",new string[] {"Cube","Sphere","Cylinder","Capsule","Plane","Quad"})},
                {"local_position",new ToolProperty(ToolType.Array, "游戏对象位置,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象位置坐标分量"))},
                {"local_rotation",new ToolProperty(ToolType.Array, "游戏对象旋转,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象旋转角度分量"))},
                {"local_scale",new ToolProperty(ToolType.Array, "游戏对象缩放,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象缩放分量"))},
                {"tag", new ToolProperty(ToolType.String, "游戏对象的标签")},
                {"layer", new ToolProperty(ToolType.Integer, "游戏对象的层级")},
                {"parent_id", new ToolProperty(ToolType.Integer, "游戏对象要挂载的父对象ID,不传入则会设置为场景根物体")}
            },
                required = new string[] { "name", "type" }
            }, CreatePrimitive);

            toolRegister.AddSyncTool("AlterGameObject", "修改游戏对象的数据。如果修改父对象的同时修改位置、旋转或缩放，则会先修改父对象再修改位置、旋转或缩放", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
            {
                {"id",new ToolProperty(ToolType.Integer,"游戏对象的ID")},
                {"new_name",new ToolProperty(ToolType.String,"游戏对象修改后的名称")},
                {"local_position",new ToolProperty(ToolType.Array, "游戏对象修改后的位置,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象位置坐标分量"))},
                {"local_rotation",new ToolProperty(ToolType.Array, "游戏对象修改后的旋转,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象旋转角度分量"))},
                {"local_scale",new ToolProperty(ToolType.Array, "游戏对象修改后的缩放,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象缩放分量"))},
                {"active",new ToolProperty(ToolType.Boolean,"设置游戏对象是否激活")},
                {"tag", new ToolProperty(ToolType.String, "游戏对象修改后的标签")},
                {"layer", new ToolProperty(ToolType.Integer, "游戏对象修改后的层级")},
                {"parent_id", new ToolProperty(ToolType.Integer, "游戏对象要挂载的父对象的ID,如果要设置为场景根物体请传入字符串\"null\" ")}
            },
                required = new string[] { "id" }
            }, AlterGameObject);
            toolRegister.AddSyncTool("DeleteGameObjects", "删除单个或多个游戏对象", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
            {
                {"ids",new ToolProperty(ToolType.Array, "游戏对象的id列表",new ToolProperty(ToolType.Number, "游戏对象id"))}
            },
                required = new string[] { "ids" }
            }, DeleteGameObjects);
            toolRegister.AddSyncTool("GetIdsByName","通过游戏对象的名字获取其ID,有重名对象时会返回多个ID",new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"name",new ToolProperty(ToolType.String,"游戏对象的名字")}
                },
                required = new string [] {"name"}
            },GetIdsByName);
            toolRegister.AddSyncTool("GetSceneViewVisibleGameObjects", "获取当前 Scene 窗口（开发者视角）视野内可见的、包含渲染器的所有游戏对象信息", null, GetSceneViewVisibleGameObjects);
            toolRegister.AddSyncTool("GetGameViewVisibleGameObjects", "获取当前 Game 窗口（玩家视角）视野内可见的、包含渲染器的所有游戏对象信息", null, GetGameViewVisibleGameObjects);
        }

        public static List<GameObject> FindGameObjects(string name)
        {
            // 用于存储所有找到的同名物体
            List<GameObject> results = new List<GameObject>();
#if UNITY_EDITOR
            // 1. 预制体编辑模式
            PrefabStage prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null)
            {
                var allTransforms = prefabStage.prefabContentsRoot.GetComponentsInChildren<Transform>(true);
                // 找到所有名字匹配的并加入结果集
                results.AddRange(allTransforms.Where(t => t.name == name).Select(t => t.gameObject));
                return results; // 预制体模式下，通常只在预制体内查找
            }
#endif

            // 2. 遍历所有已加载的场景
            for (int i = 0; i < SceneManager.sceneCount; ++i)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;

                foreach (var obj in scene.GetRootGameObjects())
                {
                    // GetComponentsInChildren(true) 也会包含 obj 自身，所以不需要额外判断 obj.name == name
                    var allTransforms = obj.GetComponentsInChildren<Transform>(true);
                    results.AddRange(allTransforms.Where(t => t.name == name).Select(t => t.gameObject));
                }
            }

            // 3. 处理 DontDestroyOnLoad 场景 (仅限运行模式)
            if (Application.isPlaying)
            {
                GameObject tempGO = null;
                GameObject[] rootObjects = null;
                try
                {
                    tempGO = new GameObject("Temp_Find_DontDestroyOnLoad");
                    Object.DontDestroyOnLoad(tempGO);
                    var dontDestroyOnLoadScene = tempGO.scene;
                    rootObjects = dontDestroyOnLoadScene.GetRootGameObjects();
                }
                finally
                {
                    if (tempGO != null)
                        Object.DestroyImmediate(tempGO);
                }

                if (rootObjects != null)
                {
                    foreach (var obj in rootObjects)
                    {
                        if (obj == null) continue;

                        var allTransforms = obj.GetComponentsInChildren<Transform>(true);
                        results.AddRange(allTransforms.Where(t => t.name == name).Select(t => t.gameObject));
                    }
                }
            }
            return results;
        }
    }
}
