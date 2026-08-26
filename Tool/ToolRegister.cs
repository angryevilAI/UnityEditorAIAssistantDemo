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
            public Func<string, Task<string>> function;
        }
        private class SyncToolArgument
        {
            public string toolName;
            public string description;
            public object parameters;
            public Func<string, string> function;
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
        public void AddAsyncTool(string toolName, string description, ToolArguments parameters, Func<string, Task<string>> function)
        {
            _asyncFunctionList.Add(new AsyncToolArgument
            {
                toolName = toolName,
                description = description,
                parameters = parameters,
                function = function
            });
        }
        public void AddSyncTool(string toolName, string description, ToolArguments parameters, Func<string, string> function)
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