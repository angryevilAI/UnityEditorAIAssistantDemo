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
        public static void AddAsyncTool(string toolName, string description, ToolArguments parameters, Func<string, Task<string>> function)
        {
            _asyncFunctionList.Add(new AsyncToolArgument
            {
                toolName = toolName,
                description = description,
                parameters = parameters,
                function = function
            });
        }
        public static void AddSyncTool(string toolName, string description, ToolArguments parameters, Func<string, string> function)
        {
            _syncFunctionList.Add(new SyncToolArgument
            {
                toolName = toolName,
                description = description,
                parameters = parameters,
                function = function
            });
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