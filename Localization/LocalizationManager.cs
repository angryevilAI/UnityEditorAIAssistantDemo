using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace UnityEditorAIAssistant.Localization
{
    /// <summary>
    /// 本地化管理器，支持多语言切换。
    /// 翻译文件存储在 Assets/Editor/UnityEditorAIAssistant/Localization/ 下，
    /// 命名规则为 {语言代码}.json，例如 zh-CN.json、en-US.json。
    /// </summary>
    public static class LocalizationManager
    {
        private const string PREFS_LANG = "LLM_LOCALE";
        private static Dictionary<string, string> _translations;
        private static string _currentLocale;
        private static List<string> _availableLocales;

        /// <summary>
        /// 获取当前语言代码，如 "zh-CN"、"en-US"
        /// </summary>
        public static string CurrentLocale
        {
            get
            {
                if (string.IsNullOrEmpty(_currentLocale))
                    _currentLocale = EditorPrefs.GetString(PREFS_LANG, "zh-CN");
                return _currentLocale;
            }
        }

        /// <summary>
        /// 获取所有可用的语言列表（从文件名自动检测）
        /// </summary>
        public static List<string> AvailableLocales
        {
            get
            {
                if (_availableLocales == null)
                    RefreshAvailableLocales();
                return _availableLocales;
            }
        }

        /// <summary>
        /// 扫描 Localization 文件夹，检测所有可用的翻译文件
        /// </summary>
        private static void RefreshAvailableLocales()
        {
            _availableLocales = new List<string>();
            string folderPath = GetLocalizationFolder();
            if (!Directory.Exists(folderPath)) return;

            foreach (var filePath in Directory.GetFiles(folderPath, "*.json"))
            {
                string fileName = Path.GetFileNameWithoutExtension(filePath);
                // 跳过非语言文件（如 LocalizationManager 自身相关的 json 配置）
                if (fileName.Contains("LocalizationManager")) continue;
                if (!string.IsNullOrEmpty(fileName))
                    _availableLocales.Add(fileName);
            }

            // 保底：至少包含当前语言
            if (_availableLocales.Count == 0)
                _availableLocales.Add("zh-CN");
        }

        /// <summary>
        /// 切换语言
        /// </summary>
        public static void SetLocale(string locale)
        {
            if (locale == _currentLocale && _translations != null) return;

            _currentLocale = locale;
            _translations = null; // 强制重新加载
            EditorPrefs.SetString(PREFS_LANG, locale);
        }

        /// <summary>
        /// 获取本地化文本
        /// </summary>
        /// <param name="key">翻译键</param>
        /// <param name="defaultValue">未找到时的备用文本</param>
        public static string Tr(string key, string defaultValue = null)
        {
            EnsureLoaded();

            if (_translations != null && _translations.TryGetValue(key, out string value))
                return value;

            // 未找到时返回默认值或键名本身
            return defaultValue ?? $"{key}";
        }

        /// <summary>
        /// 确保翻译已加载
        /// </summary>
        private static void EnsureLoaded()
        {
            if (_translations != null) return;

            string locale = CurrentLocale;
            string filePath = Path.Combine(GetLocalizationFolder(), $"{locale}.json");

            if (File.Exists(filePath))
            {
                try
                {
                    string json = File.ReadAllText(filePath);
                    _translations = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
                    return;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[Localization] 加载翻译文件失败 ({filePath}): {e.Message}");
                }
            }

            // 加载失败时回退到空字典
            _translations = new Dictionary<string, string>();
        }

        /// <summary>
        /// 获取 Localization 文件夹的绝对路径
        /// </summary>
        private static string GetLocalizationFolder()
        {
            // 相对于项目根目录
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, "Assets", "Editor", "UnityEditorAIAssistant", "Localization").Replace("\\", "/");
        }

        /// <summary>
        /// 刷新翻译（切换语言后调用）
        /// </summary>
        public static void Reload()
        {
            _translations = null;
            _availableLocales = null;
            EnsureLoaded();
        }

        /// <summary>
        /// 格式化字符串（支持 {0} {1} 占位符）
        /// </summary>
        public static string TrFormat(string key, params object[] args)
        {
            string template = Tr(key);
            try { return string.Format(template, args); }
            catch { return template; }
        }
    }
}
