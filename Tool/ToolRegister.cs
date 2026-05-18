using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;
using System.Linq;
using System;
using System.Threading.Tasks;

namespace UnityEditorAIAssistant.Tools
{
    public static class ToolRegister
    {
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
        private static List<AsyncToolArgument> _asyncFunctionList = new List<AsyncToolArgument>();
        private static List<SyncToolArgument> _syncFunctionList = new List<SyncToolArgument>();
        public static void RegisterEditorTools(LLMEditorAssistant window)
        {
            foreach (var tool in _asyncFunctionList)
            {
                window.RegisterTool(tool.toolName, tool.description, tool.parameters, tool.function);
            }
            foreach (var tool in _syncFunctionList)
            {
                window.RegisterTool(tool.toolName, tool.description, tool.parameters, tool.function);
            }
        }
        public static void ClearTools()
        {
            _asyncFunctionList.Clear();
            _syncFunctionList.Clear();
        }
        public static void AddAsyncTool(string toolName, string description, object parameters, Func<string, Task<string>> function)
        {
            _asyncFunctionList.Add(new AsyncToolArgument
            {
                toolName = toolName,
                description = description,
                parameters = parameters,
                function = function
            });
        }
        public static void AddSyncTool(string toolName, string description, object parameters, Func<string, string> function)
        {
            _syncFunctionList.Add(new SyncToolArgument
            {
                toolName = toolName,
                description = description,
                parameters = parameters,
                function = function
            });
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

                // 针对 Unity 常见组件的特例：允许不带 UnityEngine 命名空间查找
                if (!typeName.Contains("."))
                {
                    type = assembly.GetType("UnityEngine." + typeName);
                    if (type != null) return type;
                }
            }
            return null;
        }
        public static int GetSyncToolCount()
        {
            return _syncFunctionList.Count;
        }
        public static int GetAsyncToolCount()
        {
            return _asyncFunctionList.Count;
        }
    }
}