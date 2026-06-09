using System;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class SystemTool
    {
        public static string GetLocalTime(string args)
        {
            try
            {
                // 获取本地时间
                DateTime now = DateTime.Now;
                string format = "yyyy-MM-dd HH:mm:ss";          
                string timeStr = now.ToString(format);
                string result = $"当前本地时间: {timeStr}\n";
                result += $"日期: {now:yyyy-MM-dd}\n";
                result += $"时间: {now:HH:mm:ss}\n";
                result += $"星期: {now:dddd}\n";
                
                return result;
            }
            catch (Exception e)
            {
                return $"获取本地时间出错: {e.Message}";
            }
        }
    }
}