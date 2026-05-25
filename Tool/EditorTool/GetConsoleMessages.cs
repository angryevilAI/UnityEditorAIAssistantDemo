using System;
using System.Reflection;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class EditorTool
    {
        public static string GetConsoleMessages(string args)
        {
            try
            {
                int limit = 20;
                bool errorsOnly = false;

                if (!string.IsNullOrEmpty(args) && args != "{}")
                {
                    var argsJson = JObject.Parse(args);
                    if (argsJson["limit"] != null) limit = argsJson.Value<int>("limit");
                    if (argsJson["errors_only"] != null) errorsOnly = argsJson.Value<bool>("errors_only");
                }

                Type logEntriesType = Type.GetType("UnityEditor.LogEntries, UnityEditor.dll");
                Type logEntryType = Type.GetType("UnityEditor.LogEntry, UnityEditor.dll");

                if (logEntriesType == null || logEntryType == null)
                    return "获取日志失败：当前 Unity 版本无法通过反射找到 LogEntries 内部类。";

                MethodInfo getCountMethod = logEntriesType.GetMethod("GetCount", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                MethodInfo getEntryMethod = logEntriesType.GetMethod("GetEntryInternal", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (getEntryMethod == null)
                    getEntryMethod = logEntriesType.GetMethod("GetEntry", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

                MethodInfo startGettingMethod = logEntriesType.GetMethod("StartGettingEntries", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                MethodInfo endGettingMethod = logEntriesType.GetMethod("EndGettingEntries", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

                if (getCountMethod == null || getEntryMethod == null)
                    return "获取日志失败：无法找到 LogEntries 的内部方法。";

                if (startGettingMethod != null)
                    startGettingMethod.Invoke(null, null);

                int totalCount = (int)getCountMethod.Invoke(null, null);

                if (totalCount == 0)
                {
                    if (endGettingMethod != null) endGettingMethod.Invoke(null, null);
                    return "控制台当前为空，没有日志。";
                }

                object logEntryInstance = Activator.CreateInstance(logEntryType);

                // 查找字段：兼容 Unity 2022 (condition) 和 Unity 6000 (message)
                string[] possibleConditionFields = { "condition", "message", "logString", "logMessage", "msg", "text" };
                string[] possibleModeFields = { "mode", "type", "logType", "severity" };

                FieldInfo conditionField = null;
                FieldInfo modeField = null;

                foreach (var name in possibleConditionFields)
                {
                    conditionField = logEntryType.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (conditionField != null && conditionField.FieldType == typeof(string)) break;
                }

                foreach (var name in possibleModeFields)
                {
                    modeField = logEntryType.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (modeField != null && (modeField.FieldType == typeof(int) || modeField.FieldType == typeof(Int32))) break;
                }

                if (conditionField == null)
                    return "获取日志失败：无法找到日志内容字段。";
                if (modeField == null)
                    return "获取日志失败：无法找到日志类型字段。";

                StringBuilder result = new StringBuilder();
                int fetchedCount = 0;

                for (int i = totalCount - 1; i >= 0 && fetchedCount < limit; i--)
                {
                    getEntryMethod.Invoke(null, new object[] { i, logEntryInstance });

                    string message = conditionField.GetValue(logEntryInstance) as string;
                    int mode = (int)modeField.GetValue(logEntryInstance);

                    // 🔄 兼容两种 Unity 版本：
                    // - Unity 2022 及更早：mode 直接使用 LogType 枚举值 (0=Error, 1=Assert, 2=Warning, 3=Log, 4=Exception)
                    // - Unity 6000+：mode 使用位掩码，类型信息在 (mode >> 8) & 0x3F 中
                    bool isError, isWarning;

                    if (mode <= 10)
                    {
                        // 🟢 Unity 2022 模式：直接枚举
                        int logType = mode;
                        isError = (logType == 0 || logType == 1 || logType == 4); // Error, Assert, Exception
                        isWarning = (logType == 2);
                    }
                    else
                    {
                        // 🟢 Unity 6000+ 模式：位掩码
                        int typeBits = (mode >> 8) & 0x3F;
                        isError = (typeBits & (1 << 0)) != 0;
                        isWarning = (typeBits & (1 << 1)) != 0;
                    }

                    if (errorsOnly && !isError) continue;

                    string prefix = isError ? "[错误/异常]" : isWarning ? "[警告]" : "[普通]";

                    if (message != null && message.Length > 500)
                        message = message.Substring(0, 500) + "...(已截断)";

                    result.AppendLine($"{prefix} {message}");
                    fetchedCount++;
                }

                if (endGettingMethod != null)
                    endGettingMethod.Invoke(null, null);

                if (result.Length == 0) return "没有找到符合条件的日志。";

                return result.ToString();
            }
            catch (Exception e)
            {
                return $"获取控制台信息时发生工具内部错误: {e.Message}";
            }
        }
    }
}
