using UnityEngine;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;
using System;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class FileSystemTool
    {
        public static string GetAllFilesInDirectory(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string directoryPath;
                if (argsJson.ContainsKey("directory"))
                {
                    string inputDir = argsJson["directory"].ToString();
                    directoryPath = Path.GetFullPath(Path.Combine(projectRoot, inputDir));
                    if (!directoryPath.StartsWith(projectRoot))
                        return "路径不允许访问项目外部";
                    if (!Directory.Exists(directoryPath))
                        return "目录不存在";
                }
                else
                {
                    directoryPath = Application.dataPath;
                }
                DirectoryInfo directoryInfo = new DirectoryInfo(directoryPath);
                DirectoryInfo[] subDirectoryInfos = directoryInfo.GetDirectories();
                FileInfo[] fileInfos = directoryInfo.GetFiles();
                List<string> fileList = new List<string>();
                foreach (var subDirectoryInfo in subDirectoryInfos)
                {
                    fileList.Add($"文件名:{subDirectoryInfo.Name},文件类型:文件夹");
                }
                foreach (var fileInfo in fileInfos)
                {
                    fileList.Add($"文件名:{fileInfo.Name},文件类型:{fileInfo.Extension }");
                }
                return JsonConvert.SerializeObject(fileList);
            }
            catch (Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }
    }
}