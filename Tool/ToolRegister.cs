using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System;
using System.Threading.Tasks;

namespace UnityEditorAIAssistant.Tools
{
    public interface IToolProvider
    {
        void RegisterTools(ToolRegister toolRegister);
    }
    public class ToolRegister
    {
        public IToolEnvironment ToolEnvironment { get; private set; }
        private class AsyncToolArgument
        {
            public string toolName;
            public string description;
            public object parameters;
            // 返回值用 object：普通工具返回 JSON 字符串，需要回传图片的工具返回内容块数组
            public Func<string, Task<object>> function;
        }
        private class SyncToolArgument
        {
            public string toolName;
            public string description;
            public object parameters;
            public Func<string, object> function;
        }
        private List<AsyncToolArgument> _asyncFunctionList = new List<AsyncToolArgument>();
        private List<SyncToolArgument> _syncFunctionList = new List<SyncToolArgument>();
        private void AutoRegisterAll()
        {
            // TypeCache 是 Unity 专属的高性能反射，编译时就做好了缓存，速度极快
            var toolTypes = TypeCache.GetTypesDerivedFrom<IToolProvider>();

            foreach (var type in toolTypes)
            {
                // 过滤掉接口本身和抽象类
                if (type.IsInterface || type.IsAbstract) continue;

                try
                {
                    // 实例化工具类
                    IToolProvider provider = (IToolProvider)Activator.CreateInstance(type);
                    // 调用它的注册方法，把当前的 ToolRegister 传进去
                    provider.RegisterTools(this);
                }
                catch (Exception e)
                {
                    Debug.LogError($"自动注册工具 [{type.Name}] 时发生错误: {e.Message}");
                }
            }
        }
        public void RegisterEditorTools(EditorAssistantCore core)
        {
            ToolEnvironment = core;
            ClearTools();
            AutoRegisterAll();
            foreach (var tool in _asyncFunctionList)
            {
                core.RegisterTool(tool.toolName, tool.description, tool.parameters, tool.function);
            }
            foreach (var tool in _syncFunctionList)
            {
                core.RegisterTool(tool.toolName, tool.description, tool.parameters, tool.function);
            }
        }
        public void ClearTools()
        {
            _asyncFunctionList.Clear();
            _syncFunctionList.Clear();
        }
        /// <summary>
        /// 注册异步工具。方法返回 Task&lt;string&gt;（普通工具）或 Task&lt;object&gt;（需要带图片）都可以。
        /// </summary>
        public void AddAsyncTool(string toolName, string description, ToolArguments parameters, Func<string, Task<object>> function)
        {
            _asyncFunctionList.Add(new AsyncToolArgument
            {
                toolName = toolName,
                description = description,
                parameters = parameters,
                function = function
            });
        }

        /// <summary>
        /// 兼容写法：Task&lt;string&gt; 无法协变到 Task&lt;object&gt;（Task&lt;T&gt; 是不变的），所以这里包一层。
        /// </summary>
        public void AddAsyncTool(string toolName, string description, ToolArguments parameters, Func<string, Task<string>> function)
        {
            AddAsyncTool(toolName, description, parameters, async (input) => (object)await function(input));
        }

        /// <summary>
        /// 注册同步工具。方法返回 string 可直接传（返回值协变），返回 object 则说明它要回传图片。
        /// </summary>
        public void AddSyncTool(string toolName, string description, ToolArguments parameters, Func<string, object> function)
        {
            _syncFunctionList.Add(new SyncToolArgument
            {
                toolName = toolName,
                description = description,
                parameters = parameters,
                function = function
            });
        }
        public int GetSyncToolCount()
        {
            return _syncFunctionList.Count;
        }
        public int GetAsyncToolCount()
        {
            return _asyncFunctionList.Count;
        }
    }
}