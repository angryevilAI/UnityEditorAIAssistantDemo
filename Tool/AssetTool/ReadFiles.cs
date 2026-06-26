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
        public async Task<string> ReadFiles(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("files"))
                    return Utility.Fail("Please provide the 'files' parameter (file list).");

                var filesArray = argsJson["files"] as JArray;
                if (filesArray == null || filesArray.Count == 0)
                    return Utility.Fail("The file list cannot be empty.");

                List<object> results = new List<object>();

                foreach (var fileToken in filesArray)
                {
                    try
                    {
                        string filePath, readType;
                        Encoding encoding = Encoding.UTF8;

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
                                results.Add(new { filePath = "?", success = false, error = "Missing filePath" });
                                continue;
                            }
                            filePath = fileObj["filePath"].ToString();
                            readType = fileObj.ContainsKey("readType") ? fileObj["readType"].ToString() : "text";
                            encoding = fileObj.ContainsKey("encoding") ? ParseEncoding(fileObj["encoding"].ToString()) : Encoding.UTF8;
                        }

                        string absoluteFilePath = Utility.GetSafeAbsolutePath(filePath);
                        if (absoluteFilePath == null)
                        {
                            results.Add(new { filePath, success = false, error = "Security restriction: cannot read files outside the project." });
                            continue;
                        }
                        if (!File.Exists(absoluteFilePath))
                        {
                            results.Add(new { filePath, success = false, error = "File does not exist." });
                            continue;
                        }

                        if (readType == "text")
                        {
                            #if UNITY_2021_2_OR_NEWER
                            string content = await File.ReadAllTextAsync(absoluteFilePath, encoding);
                            #else
                            string content = File.ReadAllText(absoluteFilePath, encoding);
                            #endif
                            results.Add(new { filePath, success = true, content });
                        }
                        else if (readType == "line")
                        {
                            #if UNITY_2021_2_OR_NEWER
                            string[] lines = await File.ReadAllLinesAsync(absoluteFilePath, encoding);
                            #else
                            string[] lines = File.ReadAllLines(absoluteFilePath, encoding);
                            #endif
                            results.Add(new { filePath, success = true, content = lines });
                        }
                        else if (readType == "byte")
                        {
                            results.Add(new { filePath, success = false, error = "Byte reading is not yet supported." });
                        }
                        else
                        {
                            results.Add(new { filePath, success = false, error = "Please provide a valid read type." });
                        }
                    }
                    catch (Exception ex)
                    {
                        results.Add(new { filePath = "?", success = false, error = ex.Message });
                    }
                }

                return Utility.Success(JsonConvert.SerializeObject(results, Formatting.Indented));
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error: {e.Message}");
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
