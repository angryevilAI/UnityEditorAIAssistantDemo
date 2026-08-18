using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditorAIAssistant.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditorAIAssistant
{
    /// <summary>
    /// UIToolkit markdown renderer. Builds VisualElements in C# only, no UXML/USS.
    /// Supports code blocks, tables, separators, headings and inline rich text.
    /// </summary>
    public static class MarkdownVisualElementBuilder
    {
        private static readonly Color CodeBackground = new Color(0.12f, 0.14f, 0.18f, 1f);
        private static readonly Color CodeBorder = new Color(0.24f, 0.28f, 0.34f, 1f);
        private static readonly Color TableBackground = new Color(0.14f, 0.14f, 0.14f, 0.45f);
        private static readonly Color TableBorder = new Color(0.35f, 0.35f, 0.35f, 0.8f);
        private static readonly Color HeadingColor = new Color(1f, 0.95f, 0.02f, 1f);

        /// <summary>
        /// Parses markdown and returns a ready-to-use VisualElement tree.
        /// </summary>
        public static VisualElement Build(string markdown)
        {
            var root = new VisualElement();
            if (string.IsNullOrEmpty(markdown)) return root;

            string[] lines = markdown.Split('\n');
            var textBuffer = new List<string>();
            var currentTable = new List<string[]>();
            var currentCodeBlock = new List<string>();
            bool inTable = false;
            bool inCodeBlock = false;
            string codeLanguage = "";

            void FlushTextBuffer()
            {
                if (textBuffer.Count == 0) return;
                string combined = string.Join("\n", textBuffer).TrimEnd('\r', '\n');
                if (!string.IsNullOrEmpty(combined)) root.Add(BuildParagraph(combined));
                textBuffer.Clear();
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
                        root.Add(BuildCodeBlock(currentCodeBlock, codeLanguage));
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
                    root.Add(BuildSeparator());
                    continue;
                }

                if (trimmed.StartsWith("|") && trimmed.EndsWith("|") && trimmed.Length >= 2)
                {
                    if (!inTable)
                    {
                        FlushTextBuffer();
                        inTable = true;
                    }

                    if (Regex.IsMatch(trimmed, @"^\|[\s\-:|]+\|$")) continue;

                    string content = trimmed.Substring(1, trimmed.Length - 2);
                    string[] cells = content.Split('|');
                    for (int i = 0; i < cells.Length; i++) cells[i] = cells[i].Trim();
                    currentTable.Add(cells);
                    continue;
                }

                if (inTable)
                {
                    root.Add(BuildTable(currentTable));
                    currentTable.Clear();
                    inTable = false;
                }

                Match heading = Regex.Match(line, @"^\s*(#{1,3})\s+(.*)$");
                if (heading.Success)
                {
                    FlushTextBuffer();
                    root.Add(BuildHeading(heading.Groups[1].Value.Length, heading.Groups[2].Value));
                    continue;
                }

                textBuffer.Add(line);
            }

            FlushTextBuffer();
            if (inTable) root.Add(BuildTable(currentTable));
            if (inCodeBlock) root.Add(BuildCodeBlock(currentCodeBlock, codeLanguage));
            return root;
        }

        private static VisualElement BuildParagraph(string text)
        {
            var label = new Label { enableRichText = true, text = ParseInline(text) };
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.color = EditorGUIUtility.isProSkin ? new Color(0.92f, 0.92f, 0.92f) : new Color(0.15f, 0.15f, 0.15f);
            label.style.marginBottom = 4f;
            label.style.flexShrink = 0f;
            label.selection.isSelectable = true;
            return label;
        }

        private static VisualElement BuildHeading(int level, string text)
        {
            var label = new Label { enableRichText = true, text = ParseInline(text) };
            label.style.fontSize = level == 1 ? 18f : level == 2 ? 16f : 14f;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.color = HeadingColor;
            label.style.marginTop = 6f;
            label.style.marginBottom = 2f;
            label.selection.isSelectable = true;
            return label;
        }

        private static VisualElement BuildSeparator()
        {
            var separator = new VisualElement();
            separator.style.height = 1f;
            separator.style.marginTop = 8f;
            separator.style.marginBottom = 8f;
            separator.style.backgroundColor = new Color(0.5f, 0.5f, 0.5f, 0.7f);
            return separator;
        }

        private static VisualElement BuildCodeBlock(List<string> codeLines, string language)
        {
            string code = string.Join("\n", codeLines);

            var box = new VisualElement();
            box.style.backgroundColor = CodeBackground;
            box.style.borderTopWidth = 1f;
            box.style.borderBottomWidth = 1f;
            box.style.borderLeftWidth = 1f;
            box.style.borderRightWidth = 1f;
            box.style.borderTopColor = CodeBorder;
            box.style.borderBottomColor = CodeBorder;
            box.style.borderLeftColor = CodeBorder;
            box.style.borderRightColor = CodeBorder;
            box.style.borderTopLeftRadius = 2f;
            box.style.borderTopRightRadius = 2f;
            box.style.borderBottomLeftRadius = 2f;
            box.style.borderBottomRightRadius = 2f;
            box.style.paddingTop = 6f;
            box.style.paddingBottom = 6f;
            box.style.paddingLeft = 6f;
            box.style.paddingRight = 6f;
            box.style.marginTop = 6f;
            box.style.marginBottom = 6f;

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.marginBottom = 4f;

            var langLabel = new Label(string.IsNullOrEmpty(language) ? "Code" : language);
            langLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            langLabel.style.fontSize = 11f;
            langLabel.style.color = new Color(0.8f, 0.9f, 1f);

            var copyButton = new Button(() =>
            {
                GUIUtility.systemCopyBuffer = code;
                Debug.Log(LocalizationManager.Tr("msg_code_copied", "Code copied to clipboard!"));
            })
            {
                text = LocalizationManager.Tr("btn_copy", "Copy")
            };
            copyButton.style.width = 70f;
            copyButton.style.height = 20f;
            copyButton.style.fontSize = 11f;

            header.Add(langLabel);
            header.Add(copyButton);
            box.Add(header);

            var codeField = new TextField
            {
                multiline = true,
                isReadOnly = true,
                value = code
            };
            codeField.style.minHeight = Mathf.Max(30f, codeLines.Count * 16f + 20f);
            codeField.style.maxHeight = 300f;
            box.Add(codeField);

            return box;
        }

        private static VisualElement BuildTable(List<string[]> rows)
        {
            var box = new VisualElement();
            box.style.backgroundColor = TableBackground;
            box.style.borderTopWidth = 1f;
            box.style.borderBottomWidth = 1f;
            box.style.borderLeftWidth = 1f;
            box.style.borderRightWidth = 1f;
            box.style.borderTopColor = TableBorder;
            box.style.borderBottomColor = TableBorder;
            box.style.borderLeftColor = TableBorder;
            box.style.borderRightColor = TableBorder;
            box.style.paddingTop = 2f;
            box.style.paddingBottom = 2f;
            box.style.marginTop = 6f;
            box.style.marginBottom = 6f;

            if (rows == null || rows.Count == 0) return box;

            int maxColumns = 0;
            foreach (var row in rows) maxColumns = System.Math.Max(maxColumns, row.Length);
            if (maxColumns == 0) return box;

            for (int i = 0; i < rows.Count; i++)
            {
                var rowElement = new VisualElement();
                rowElement.style.flexDirection = FlexDirection.Row;

                for (int j = 0; j < maxColumns; j++)
                {
                    string cellText = j < rows[i].Length ? rows[i][j] : "";
                    var cell = new Label { enableRichText = true, text = ParseInline(cellText) };
                    cell.selection.isSelectable = true;
                    cell.style.flexGrow = 1f;
                    cell.style.flexBasis = 0f;
                    cell.style.whiteSpace = WhiteSpace.Normal;
                    cell.style.unityTextAlign = TextAnchor.MiddleLeft;
                    cell.style.paddingLeft = 5f;
                    cell.style.paddingRight = 5f;
                    cell.style.paddingTop = 3f;
                    cell.style.paddingBottom = 3f;
                    cell.style.borderRightWidth = j < maxColumns - 1 ? 1f : 0f;
                    cell.style.borderBottomWidth = i < rows.Count - 1 ? 1f : 0f;
                    cell.style.borderRightColor = TableBorder;
                    cell.style.borderBottomColor = TableBorder;
                    if (i == 0) cell.style.unityFontStyleAndWeight = FontStyle.Bold;
                    rowElement.Add(cell);
                }

                box.Add(rowElement);
            }

            return box;
        }

        private static string ParseInline(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return text ?? "";

            // 1. 将原文本中裸露的 HTML/XML 符号替换为全角字符，防止与 TextCore 标签冲突
            text = text.Replace("&", "＆")
                       .Replace("<", "＜")
                       .Replace(">", "＞");

            // 2. 依次按严格规则解析替换 Markdown 行内标记
            // 粗斜体 ***text***
            text = Regex.Replace(text, @"\*\*\*([^\*\r\n]+)\*\*\*", "<b><i>$1</i></b>");
            
            // 行内代码 `code`
            text = Regex.Replace(text, @"`([^`\r\n]+)`", "<color=#FF00FF>$1</color>");

            // 粗体 **text**
            text = Regex.Replace(text, @"\*\*([^\*\r\n]+)\*\*", "<b>$1</b>");

            // 斜体 *text* （使用负向断言避免破坏残留的 *）
            text = Regex.Replace(text, @"(?<!\*)\*([^\*\r\n]+)\*(?!\*)", "<i>$1</i>");

            // 3. 标签安全性校验与自动闭合，杜绝流式输出未闭合导致的 TextCore 越界
            return SanitizeRichText(text);
        }

        /// <summary>
        /// 校验并自动修复富文本标签。若标签存在错乱或未对称闭合，进行自动补全或剥离。
        /// </summary>
        private static string SanitizeRichText(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;

            var tagStack = new Stack<string>();
            var tagRegex = new Regex(@"<\/?([a-zA-Z0-9]+)(=[^>]*)?>");
            var matches = tagRegex.Matches(input);

            bool hasError = false;

            foreach (Match match in matches)
            {
                string fullTag = match.Value;
                string tagName = match.Groups[1].Value.ToLower();

                if (fullTag.StartsWith("</"))
                {
                    if (tagStack.Count> 0 && tagStack.Peek() == tagName)
                    {
                        tagStack.Pop();
                    }
                    else
                    {
                        hasError = true;
                        break;
                    }
                }
                else
                {
                    tagStack.Push(tagName);
                }
            }

            // 若流式输出中存在未闭合的标签，自动补齐闭合标签
            if (!hasError && tagStack.Count > 0)
            {
                var sb = new StringBuilder(input);
                while (tagStack.Count > 0)
                {
                    sb.Append($"</{tagStack.Pop()}>");
                }
                return sb.ToString();
            }

            // 若标签产生非法嵌套/错乱，剥离全部标签退化为纯文本
            if (hasError)
            {
                return tagRegex.Replace(input, "");
            }

            return input;
        }
    }
}