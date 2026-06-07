using UnityEngine;
using UnityEditor;
using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace UnityEditorAIAssistant
{
    public static class MarkdownRenderer
    {
        // 缓存的 GUIStyle（减少每帧 GC）
        private static GUIStyle _codeBlockStyle;
        private static GUIStyle _tableCellStyle;
        private static GUIStyle _tableHeaderStyle;
        // 可复用的 GUIContent，避免每帧 new
        private static GUIContent _sharedContent = new GUIContent();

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

        public static void DrawSelectableText(string text, GUIStyle style, float width)
        {
            if (string.IsNullOrEmpty(text)) return;
            // 复用同一个 GUIContent，避免每帧 new
            _sharedContent.text = text;
            float height = style.CalcHeight(_sharedContent, width);
            EditorGUILayout.SelectableLabel(text, style, GUILayout.Width(width), GUILayout.Height(height));
        }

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

                if (inCodeBlock)
                {
                    currentCodeBlock.Add(line);
                    continue;
                }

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
                    if (inTable)
                    {
                        DrawTable(currentTable);
                        currentTable.Clear();
                        inTable = false;
                    }
                    textBuffer.Add(line);
                }
            }

            FlushTextBuffer();
            if (inTable) DrawTable(currentTable);
            if (inCodeBlock) DrawCodeBlock(currentCodeBlock, codeLanguage, codeBlockScrollStates);
        }

        private static string ParseInlineRichText(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            text = Regex.Replace(text, @"\`([^\`\n]+)\`", "<color=#FF00FF>$1</color>");
            text = Regex.Replace(text, @"\*\*(.*?)\*\*", "<b>$1</b>");
            text = Regex.Replace(text, @"\*(.*?)\*", "<i>$1</i>");
            text = Regex.Replace(text, @"^###\s(.*?)$", "<size=14><b><color=#FCE205>$1</color></b></size>", RegexOptions.Multiline);
            text = Regex.Replace(text, @"^##\s(.*?)$", "<size=16><b><color=#FCE205>$1</color></b></size>", RegexOptions.Multiline);
            text = Regex.Replace(text, @"^\#\s(.*?)$", "<size=18><b><color=#FCE205>$1</color></b></size>", RegexOptions.Multiline);
            return text;
        }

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

            string blockId = codeContent.GetHashCode().ToString();
            if (!codeBlockScrollStates.ContainsKey(blockId))
            {
                codeBlockScrollStates[blockId] = Vector2.zero;
            }

            codeBlockScrollStates[blockId] = GUILayout.BeginScrollView(
              codeBlockScrollStates[blockId],
              GUILayout.MinHeight(codeLines.Count * 15f + 10f),
              GUILayout.MaxHeight(300f)
            );

            GUILayout.TextArea(codeContent, _codeBlockStyle);
            GUILayout.EndScrollView();

            GUILayout.EndVertical();
            GUILayout.Space(5);
        }

        private static void DrawSeparator()
        {
            GUILayout.Space(10);
            Rect rect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Height(1f));
            EditorGUI.DrawRect(rect, Color.gray);
            GUILayout.Space(10);
        }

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