using Newtonsoft.Json.Linq;
using System.IO;
namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        public object ReadImage(string args)
        {
            JObject argsJson = JObject.Parse(args);
            string path = argsJson["path"].ToString();
            if(string.IsNullOrEmpty(path))
            {
                return Utility.Fail("parameter \"path\" does not exist");
            }
            if(!Utility.IsPathInProject(path))
            {
                return Utility.Fail("Security restriction: cannot read files outside the project.");
            }
            string absPath = Utility.GetSafeAbsolutePath(path);
            string extension = Path.GetExtension(absPath);
            string mimeType;
            if(extension == ".jpg" || extension == ".jpeg")
            {
                mimeType = "image/jpeg";
            }
            else if(extension == ".png")
            {
                mimeType = "image/png";
            }
            else
            {
                return Utility.Fail("no support file type");
            }
            string imageUrl = Utility.ToDataUrl(File.ReadAllBytes(absPath),mimeType);
            return Utility.SuccessWithImages("read image success",new string[] {imageUrl});
        }
    }
}
