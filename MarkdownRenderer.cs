using UnityEngine;
using UnityEditor;
using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace UnityEditorAIAssistant
{
    /// <summary>
    /// Markdown 渲染器，在 Unity Editor GUI 中渲染 Markdown 文本内容，
    /// 支持代码块、表格、行内富文本（加粗、斜体、行内代码、标题）以及分隔线。
    /// </summary>
    public static class MarkdownRenderer
    {
        // 缓存的 GUIStyle（减少每帧 GC）
        private static GUIStyle _codeBlockStyle;
        private static GUIStyle _tableCellStyle;
        private static GUIStyle _tableHeaderStyle;
        // 可复用的 GUIContent，避免每帧 new
        private static GUIContent _sharedContent = new GUIContent();

        /// <summary>
        /// 初始化所有 GUIStyle（懒加载，仅首次调用时创建）。
        /// </summary>
        private static void InitStyles()
        {
            if (_codeBlockStyle != null) return;

            _codeBlockStyle = new GUIStyle(EditorStyles.textArea)
            {
                wordWrap = false,
                richText = false,
                normal = { textColor = new Color(0.8f, 0.9f, 1f) }
            };

            _tableCellStyle = new GUIStyle("box")
            {
                wordWrap = true,
                richText = true,
                alignment = TextAnchor.UpperLeft,
                padding = new RectOffset(6, 6, 6, 6),
                margin = new RectOffset(1, 1, 1, 1)
            };
            _tableCellStyle.normal.textColor = EditorStyles.label.normal.textColor;

            _tableHeaderStyle = new GUIStyle(_tableCellStyle)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }

        /// <summary>
        /// 绘制一段可选中（复制）的纯文本，自动计算高度换行。
        /// </summary>
        /// <param name="text">要显示的文本</param>
        /// <param name="style">文本样式</param>
        /// <param name="width">可用宽度</param>
        public static void DrawSelectableText(string text, GUIStyle style, float width)
        {
            if (string.IsNullOrEmpty(text)) return;
            // 复用同一个 GUIContent，避免每帧 new
            _sharedContent.text = text;
            float height = style.CalcHeight(_sharedContent, width);
            EditorGUILayout.SelectableLabel(text, style, GUILayout.Width(width), GUILayout.Height(height));
        }

        /// <summary>
        /// 绘制完整的 Markdown 内容（入口方法），逐行解析并分发到对应的渲染函数。
        /// 支持：代码块、分隔线、表格、普通文本（含行内富文本）。
        /// </summary>
        /// <param name="markdown">Markdown 源文本</param>
        /// <param name="chatStyle">普通文本样式</param>
        /// <param name="chatWidth">可用宽度</param>
        /// <param name="codeBlockScrollStates">代码块滚动状态字典</param>
        public static void DrawMarkdownContent(string markdown, GUIStyle chatStyle, float chatWidth, Dictionary<string, Vector2> codeBlockScrollStates)
        {
            if (string.IsNullOrEmpty(markdown)) return;
            string[] lines = markdown.Split('\n');
            List<string> textBuffer = new List<string>();
            List<string[]> currentTable = new List<string[]>();
            List<string> currentCodeBlock = new List<string>();
            bool inTable = false;
            bool inCodeBlock = false;
            string codeLanguage = "";

            // 将累积的文本缓冲区一次性渲染为富文本
            void FlushTextBuffer()
            {
                if (textBuffer.Count > 0)
                {
                    string combinedText = string.Join("\n", textBuffer).TrimEnd('\r', '\n');
                    if (!string.IsNullOrEmpty(combinedText))
                    {
                        DrawSelectableText(ParseInlineRichText(combinedText), chatStyle, chatWidth);
                    }
                    textBuffer.Clear();
                }
            }

            foreach (string line in lines)
            {
                string trimmed = line.Trim();

                // 检测代码块开始/结束标记 ```
                if (trimmed.StartsWith("```"))
                {
                    if (!inCodeBlock)
                    {
                        FlushTextBuffer();
                        inCodeBlock = true;
                        codeLanguage = trimmed.Length > 3 ? trimmed.Substring(3).Trim() : "Code";
                    }
                    else
                    {
                        DrawCodeBlock(currentCodeBlock, codeLanguage, codeBlockScrollStates);
                        currentCodeBlock.Clear();
                        inCodeBlock = false;
                    }
                    continue;
                }

                // 代码块内的行直接收集
                if (inCodeBlock)
                {
                    currentCodeBlock.Add(line);
                    continue;
                }

                // 检测分隔线 --- 或 ***
                if (trimmed == "---" || trimmed == "***")
                {
                    FlushTextBuffer();
                    DrawSeparator();
                    continue;
                }

                // 修复：处理表格行时，确保字符串长度足够
                if (trimmed.StartsWith("|") && trimmed.EndsWith("|") && trimmed.Length >= 2)
                {
                    if (!inTable)
                    {
                        FlushTextBuffer();
                        inTable = true;
                    }

                    // 跳过分隔行如 |---|---|
                    if (Regex.IsMatch(trimmed, @"^\|[\s\-:|]+\|$")) continue;

                    string content = trimmed.Substring(1, trimmed.Length - 2);
                    string[] cells = content.Split('|');

                    for (int i = 0; i < cells.Length; i++)
                    {
                        cells[i] = ParseInlineRichText(cells[i].Trim());
                    }
                    currentTable.Add(cells);
                }
                else
                {
                    // 退出表格状态时渲染表格
                    if (inTable)
                    {
                        DrawTable(currentTable);
                        currentTable.Clear();
                        inTable = false;
                    }
                    textBuffer.Add(line);
                }
            }

            // 处理末尾残留的缓冲区
            FlushTextBuffer();
            if (inTable) DrawTable(currentTable);
            if (inCodeBlock) DrawCodeBlock(currentCodeBlock, codeLanguage, codeBlockScrollStates);
        }

        /// <summary>
        /// 解析行内富文本标记，将 Markdown 语法转换为 Unity 富文本标签。
        /// 支持：行内代码（``）、加粗（**）、斜体（*）、三级标题（###/##/#）。
        /// </summary>
        /// <param name="text">原始文本</param>
        /// <returns>转换后的富文本字符串</returns>
        private static string ParseInlineRichText(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            // 行内代码：反引号包裹的内容
            text = Regex.Replace(text, @"\`([^\`\n]+)\`", "<color=#FF00FF>$1</color>");
            // 加粗：**文本**
            text = Regex.Replace(text, @"\*\*(.*?)\*\*", "<b>$1</b>");
            // 斜体：*文本*
            text = Regex.Replace(text, @"\*(.*?)\*", "<i>$1</i>");
            // 三级标题 ###
            text = Regex.Replace(text, @"^###\s(.*?)$", "<size=14><b><color=#FCE205>$1</color></b></size>", RegexOptions.Multiline);
            // 二级标题 ##
            text = Regex.Replace(text, @"^##\s(.*?)$", "<size=16><b><color=#FCE205>$1</color></b></size>", RegexOptions.Multiline);
            // 一级标题 #
            text = Regex.Replace(text, @"^\#\s(.*?)$", "<size=18><b><color=#FCE205>$1</color></b></size>", RegexOptions.Multiline);
            return text;
        }

        /// <summary>
        /// 绘制代码块（带语言标签、复制按钮和滚动视图）。
        /// </summary>
        /// <param name="codeLines">代码行列表</param>
        /// <param name="language">代码语言名称</param>
        /// <param name="codeBlockScrollStates">各代码块的滚动位置状态</param>
        private static void DrawCodeBlock(List<string> codeLines, string language, Dictionary<string, Vector2> codeBlockScrollStates)
        {
            InitStyles();

            GUILayout.Space(5);
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label(string.IsNullOrEmpty(language) ? "Code" : language, EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("复制 (Copy)", EditorStyles.miniButton, GUILayout.Width(80)))
            {
                string fullCode = string.Join("\n", codeLines);
                GUIUtility.systemCopyBuffer = fullCode;
                Debug.Log("代码已复制到剪贴板！");
            }
            GUILayout.EndHorizontal();

            string codeContent = string.Join("\n", codeLines);

            // 用代码内容哈希值作为唯一标识，存储各代码块的滚动位置
            string blockId = codeContent.GetHashCode().ToString();
            if (!codeBlockScrollStates.ContainsKey(blockId))
            {
                codeBlockScrollStates[blockId] = Vector2.zero;
            }

            codeBlockScrollStates[blockId] = GUILayout.BeginScrollView(
              codeBlockScrollStates[blockId],
              GUILayout.MinHeight(codeLines.Count * 15f + 30f),
              GUILayout.MaxHeight(300f)
            );

            GUILayout.TextArea(codeContent, _codeBlockStyle);
            GUILayout.EndScrollView();

            GUILayout.EndVertical();
            GUILayout.Space(5);
        }

        /// <summary>
        /// 绘制一条灰色的水平分隔线。
        /// </summary>
        private static void DrawSeparator()
        {
            GUILayout.Space(10);
            Rect rect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Height(1f));
            EditorGUI.DrawRect(rect, Color.gray);
            GUILayout.Space(10);
        }

        /// <summary>
        /// 绘制 Markdown 表格，首行作为表头加粗居中显示。
        /// 自动根据窗口宽度均分列宽。
        /// </summary>
        /// <param name="rows">表格行数据，每行为字符串数组</param>
        private static void DrawTable(List<string[]> rows)
        {
            InitStyles();

            if (rows == null || rows.Count == 0) return;
            int maxColumns = 0;
            foreach (var row in rows)
            {
                if (row.Length > maxColumns) maxColumns = row.Length;
            }
            if (maxColumns == 0) return;

            float availableWidth = EditorGUIUtility.currentViewWidth - 50f;
            float columnWidth = availableWidth / maxColumns;

            GUILayout.BeginVertical(GUI.skin.box);
            for (int i = 0; i < rows.Count; i++)
            {
                GUILayout.BeginHorizontal();
                float maxRowHeight = 0f;
                for (int j = 0; j < maxColumns; j++)
                {
                    string cellContent = j < rows[i].Length ? rows[i][j] : "";
                    // 复用同一个 GUIContent，避免每帧 new
                    _sharedContent.text = cellContent;
                    float h = _tableCellStyle.CalcHeight(_sharedContent, columnWidth);
                    if (h > maxRowHeight) maxRowHeight = h;
                }

                for (int j = 0; j < maxColumns; j++)
                {
                    string cellContent = j < rows[i].Length ? rows[i][j] : "";
                    // 表头用加粗样式，表体用普通样式
                    GUIStyle cellStyle = i == 0 ? _tableHeaderStyle : _tableCellStyle;
                    EditorGUILayout.SelectableLabel(cellContent, cellStyle, GUILayout.Width(columnWidth), GUILayout.Height(maxRowHeight));
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
        }
    }

}