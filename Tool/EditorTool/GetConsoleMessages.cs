using System;
using System.Reflection;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace UnityEditorAIAssistant.Tools
{
    public partial class EditorTool
    {
        public string GetConsoleMessages(string args)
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
                    return Utility.Fail("Failed to get logs: Unable to find LogEntries internal class via reflection for this Unity version.");

                MethodInfo getCountMethod = logEntriesType.GetMethod("GetCount", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                MethodInfo getEntryMethod = logEntriesType.GetMethod("GetEntryInternal", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (getEntryMethod == null)
                    getEntryMethod = logEntriesType.GetMethod("GetEntry", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

                MethodInfo startGettingMethod = logEntriesType.GetMethod("StartGettingEntries", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                MethodInfo endGettingMethod = logEntriesType.GetMethod("EndGettingEntries", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

                if (getCountMethod == null || getEntryMethod == null)
                    return Utility.Fail("Failed to get logs: Cannot find internal LogEntries methods.");

                if (startGettingMethod != null)
                    startGettingMethod.Invoke(null, null);

                int totalCount = (int)getCountMethod.Invoke(null, null);

                if (totalCount == 0)
                {
                    if (endGettingMethod != null) endGettingMethod.Invoke(null, null);
                    return Utility.Success("Console is currently empty, no logs.");
                }

                object logEntryInstance = Activator.CreateInstance(logEntryType);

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
                    return Utility.Fail("Failed to get logs: Cannot find log content field.");
                if (modeField == null)
                    return Utility.Fail("Failed to get logs: Cannot find log type field.");

                StringBuilder result = new StringBuilder();
                int fetchedCount = 0;

                for (int i = totalCount - 1; i >= 0 && fetchedCount < limit; i--)
                {
                    getEntryMethod.Invoke(null, new object[] { i, logEntryInstance });

                    string message = conditionField.GetValue(logEntryInstance) as string;
                    int mode = (int)modeField.GetValue(logEntryInstance);

                    bool isError, isWarning;

                    if (mode <= 10)
                    {
                        int logType = mode;
                        isError = (logType == 0 || logType == 1 || logType == 4);
                        isWarning = (logType == 2);
                    }
                    else
                    {
                        int typeBits = (mode >> 8) & 0x3F;
                        isError = (typeBits & (1 << 0)) != 0;
                        isWarning = (typeBits & (1 << 1)) != 0;
                    }

                    if (errorsOnly && !isError) continue;

                    string prefix = isError ? "[Error/Exception]" : isWarning ? "[Warning]" : "[Info]";

                    if (message != null && message.Length > 500)
                        message = message.Substring(0, 500) + "...(truncated)";

                    result.AppendLine($"{prefix} {message}");
                    fetchedCount++;
                }

                if (endGettingMethod != null)
                    endGettingMethod.Invoke(null, null);

                if (result.Length == 0) return Utility.Success("No matching logs found.");

                return Utility.Success(result.ToString());
            }
            catch (Exception e)
            {
                return Utility.Fail($"Internal error getting console info: {e.Message}");
            }
        }
    }
}
