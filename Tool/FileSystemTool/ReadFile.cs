using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;
using System;
using System.Text;
namespace UnityEditorAIAssistant.Tools
{
    public static partial class FileSystemTool
    {
        public static string ReadFile(string args)
        {
            try
            {
                JObject argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("filePath"))
                {
                    return "请提供文件路径";
                }
                if (!argsJson.ContainsKey("readType"))
                {
                    return "请提供读取类型";
                }
                var filePath = argsJson["filePath"].ToString();
                var readType = argsJson["readType"].ToString();
                var encoding = Encoding.UTF8;

                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string absoluteFilePath = Path.GetFullPath(Path.Combine(projectRoot, filePath));
                if (!absoluteFilePath.StartsWith(projectRoot))
                {
                    return "安全限制：不允许读取项目外部的文件！";
                }
                if (!File.Exists(absoluteFilePath))
                {
                    return "指定的文件不存在";
                }

                if(argsJson.ContainsKey("encoding"))
                {
                    var newEncoding = argsJson["encoding"].ToString().ToLower();
                    if(newEncoding == "utf-8")
                    {
                        encoding = Encoding.UTF8;
                    }
                    else if(newEncoding == "gbk")
                    {
                        encoding = Encoding.GetEncoding("gbk");
                    }
                    else if(newEncoding == "utf-16le")
                    {
                        encoding = Encoding.Unicode;
                    }
                    else if(newEncoding == "utf-16be")
                    {
                        encoding = Encoding.BigEndianUnicode;
                    }
                    else
                    {
                        return "请提供正确的编码类型";
                    }
                }

                if (readType == "text")
                {
                    return File.ReadAllText(absoluteFilePath,encoding);
                }
                else if (readType == "line")
                {
                    return JsonConvert.SerializeObject(File.ReadAllLines(absoluteFilePath,encoding));
                }
                else if (readType == "byte")
                {
                    return "暂不支持按字节读取";
                }
                else
                {
                    return "请提供正确的读取类型";
                }
            }
            catch (Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }
    }
}