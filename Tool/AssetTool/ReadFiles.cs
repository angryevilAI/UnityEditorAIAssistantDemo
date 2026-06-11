using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        /// <summary>
        /// 批量读取文件内容
        /// </summary>
        public async Task<string> ReadFiles(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("files"))
                    return "请提供 files 参数（文件列表）";

                var filesArray = argsJson["files"] as JArray;
                if (filesArray == null || filesArray.Count == 0)
                    return "文件列表不能为空";

                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                List<object> results = new List<object>();

                foreach (var fileToken in filesArray)
                {
                    try
                    {
                        string filePath, readType;
                        Encoding encoding = Encoding.UTF8;

                        // 支持两种格式：字符串路径 或 对象{filePath, readType, encoding}
                        if (fileToken.Type == JTokenType.String)
                        {
                            filePath = fileToken.ToString();
                            readType = argsJson.Value<string>("readType") ?? "text";
                            if (argsJson.ContainsKey("encoding"))
                            {
                                encoding = ParseEncoding(argsJson["encoding"].ToString());
                            }
                        }
                        else
                        {
                            var fileObj = fileToken as JObject;
                            if (fileObj == null || !fileObj.ContainsKey("filePath"))
                            {
                                results.Add(new { filePath = "?", success = false, error = "缺少 filePath" });
                                continue;
                            }
                            filePath = fileObj["filePath"].ToString();
                            readType = fileObj.ContainsKey("readType") ? fileObj["readType"].ToString() : "text";
                            encoding = fileObj.ContainsKey("encoding") ? ParseEncoding(fileObj["encoding"].ToString()) : Encoding.UTF8;
                        }

                        string absoluteFilePath = Path.GetFullPath(Path.Combine(projectRoot, filePath));
                        if (!absoluteFilePath.StartsWith(projectRoot))
                        {
                            results.Add(new { filePath, success = false, error = "安全限制：不允许读取项目外部的文件" });
                            continue;
                        }
                        if (!File.Exists(absoluteFilePath))
                        {
                            results.Add(new { filePath, success = false, error = "文件不存在" });
                            continue;
                        }

                        if (readType == "text")
                        {
                            #if UNITY_2021_2_OR_NEWER
                            string content = await File.ReadAllTextAsync(absoluteFilePath, encoding);
                            #else
                            string content = await Task.Run(() => File.ReadAllText(absoluteFilePath, encoding));
                            #endif
                            results.Add(new { filePath, success = true, content });
                        }
                        else if (readType == "line")
                        {
                            #if UNITY_2021_2_OR_NEWER
                            string[] lines = await File.ReadAllLinesAsync(absoluteFilePath, encoding);
                            #else
                            string[] lines = await Task.Run(() => File.ReadAllLines(absoluteFilePath, encoding));
                            #endif
                            results.Add(new { filePath, success = true, content = lines });
                        }
                        else if (readType == "byte")
                        {
                            results.Add(new { filePath, success = false, error = "暂不支持按字节读取" });
                        }
                        else
                        {
                            results.Add(new { filePath, success = false, error = "请提供正确的读取类型" });
                        }
                    }
                    catch (Exception ex)
                    {
                        results.Add(new { filePath = "?", success = false, error = ex.Message });
                    }
                }

                return JsonConvert.SerializeObject(results, Formatting.Indented);
            }
            catch (Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }

        private Encoding ParseEncoding(string encodingStr)
        {
            switch (encodingStr.ToLower())
            {
                case "utf-8": return Encoding.UTF8;
                case "gbk": return Encoding.GetEncoding("gbk");
                case "utf-16le": return Encoding.Unicode;
                case "utf-16be": return Encoding.BigEndianUnicode;
                default: return Encoding.UTF8;
            }
        }
    }
}