// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    public static class ParseHelpers
    {
        public static bool IsMarkdownBlankOrWhiteSpace(string str)
        {
            for (int i = 0; i < str.Length; i++)
            {
                if (!IsMarkdownWhiteSpace(str[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool IsMarkdownWhiteSpace(char c)
        {
            return c == ' ' || c == '\t' || c == '\r' || c == '\n';
        }
    }
}