using System;
using Newtonsoft.Json;

namespace UnityEditorAIAssistant.Tools
{
    public partial class SystemTool
    {
        public static string GetLocalTime(string args)
        {
            try
            {
                DateTime now = DateTime.Now;
                string format = "yyyy-MM-dd HH:mm:ss";          
                string timeStr = now.ToString(format);
                string result = $"Current local time: {timeStr}\n";
                result += $"Date: {now:yyyy-MM-dd}\n";
                result += $"Time: {now:HH:mm:ss}\n";
                result += $"Day: {now:dddd}\n";
                
                return Utility.Success(result);
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error getting local time: {e.Message}");
            }
        }
    }
}
