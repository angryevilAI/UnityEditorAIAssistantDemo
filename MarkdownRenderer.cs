using UnityEngine;
using UnityEditor;
using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace UnityEditorAIAssistant
{
    public static class MarkdownRenderer
    {
        public static void DrawSelectableText(string text, GUIStyle style, float width)
        {
            if (string.IsNullOrEmpty(text)) return;
            GUIContent content = new GUIContent(text);
            float height = style.CalcHeight(content, width);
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

                if (trimmed.StartsWith("|") && trimmed.EndsWith("|"))
                {
                    if (!inTable)
                    {
                        FlushTextBuffer();
                        inTable = true;
                    }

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
            GUIStyle codeStyle = new GUIStyle(EditorStyles.textArea)
            {
                wordWrap = false,
                richText = false,
                normal = { textColor = new Color(0.8f, 0.9f, 1f) }
            };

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

            GUILayout.TextArea(codeContent, codeStyle);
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
                    GUIStyle tempStyle = new GUIStyle("box") { wordWrap = true, richText = true, padding = new RectOffset(6, 6, 6, 6) };       
                    tempStyle.normal.textColor = EditorStyles.label.normal.textColor;

                    if (i == 0) tempStyle.fontStyle = FontStyle.Bold;
                    float h = tempStyle.CalcHeight(new GUIContent(cellContent), columnWidth);
                    if (h > maxRowHeight) maxRowHeight = h;
                }

                for (int j = 0; j < maxColumns; j++)
                {
                    string cellContent = j < rows[i].Length ? rows[i][j] : "";
                    GUIStyle cellStyle = new GUIStyle("box")
                    {
                        wordWrap = true,
                        richText = true,
                        alignment = i == 0 ? TextAnchor.MiddleCenter : TextAnchor.UpperLeft,
                        padding = new RectOffset(6, 6, 6, 6),
                        margin = new RectOffset(1, 1, 1, 1)
                    };

                    cellStyle.normal.textColor = EditorStyles.label.normal.textColor;
                    
                    if (i == 0) cellStyle.fontStyle = FontStyle.Bold;
                    EditorGUILayout.SelectableLabel(cellContent, cellStyle, GUILayout.Width(columnWidth), GUILayout.Height(maxRowHeight));
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
        }
    }

}