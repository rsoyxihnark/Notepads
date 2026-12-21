// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System.Text;

    public class CodeBlock : MarkdownBlock
    {
        public CodeBlock()
            : base(MarkdownBlockType.Code)
        {
        }

        public string Text { get; set; }

        public string CodeLanguage { get; set; }

        internal static CodeBlock Parse(string markdown, int start, int maxEnd, int quoteDepth, out int actualEnd)
        {
            StringBuilder code = null;
            actualEnd = start;
            bool insideCodeBlock = false;
            string codeLanguage = string.Empty;

            foreach (var lineInfo in Common.ParseLines(markdown, start, maxEnd, quoteDepth))
            {
                int pos = lineInfo.StartOfLine;
                if (pos < maxEnd && markdown[pos] == '`')
                {
                    var backTickCount = 0;
                    while (pos < maxEnd && backTickCount < 3)
                    {
                        if (markdown[pos] == '`')
                        {
                            backTickCount++;
                        }
                        else
                        {
                            break;
                        }

                        pos++;
                    }

                    if (backTickCount == 3)
                    {
                        insideCodeBlock = !insideCodeBlock;

                        if (!insideCodeBlock)
                        {
                            actualEnd = lineInfo.StartOfNextLine;
                            break;
                        }
                        else
                        {
                            while (pos < lineInfo.EndOfLine)
                            {
                                codeLanguage += markdown[pos];
                                pos++;
                            }
                        }
                    }
                }

                if (!insideCodeBlock)
                {
                    if (pos < maxEnd && markdown[pos] == '\t')
                    {
                        pos++;
                    }
                    else
                    {
                        int spaceCount = 0;
                        while (pos < maxEnd && spaceCount < 4)
                        {
                            if (markdown[pos] == ' ')
                            {
                                spaceCount++;
                            }
                            else if (markdown[pos] == '\t')
                            {
                                spaceCount += 4;
                            }
                            else
                            {
                                break;
                            }

                            pos++;
                        }

                        if (spaceCount < 4)
                        {
                            if (lineInfo.IsLineBlank == false)
                            {
                                break;
                            }
                        }
                    }
                }

                if (code == null)
                {
                    code = new StringBuilder();
                }
                else
                {
                    code.AppendLine();
                }

                if (lineInfo.IsLineBlank == false)
                {
                    string lineText = markdown.Substring(pos, lineInfo.EndOfLine - pos);
                    int startOfLinePos = code.Length;
                    for (int i = 0; i < lineText.Length; i++)
                    {
                        char c = lineText[i];
                        if (c == '\t')
                        {
                            code.Append(' ', 4 - ((code.Length - startOfLinePos) % 4));
                        }
                        else
                        {
                            code.Append(c);
                        }
                    }
                }

                actualEnd = lineInfo.StartOfNextLine;
            }

            if (code == null)
            {
                actualEnd = start;
                return null;
            }

            return new CodeBlock()
            {
                Text = code.ToString().Trim('\r', '\n'),
                CodeLanguage = !string.IsNullOrWhiteSpace(codeLanguage) ? codeLanguage.Trim() : null
            };
        }

        public override string ToString()
        {
            return Text;
        }
    }
}