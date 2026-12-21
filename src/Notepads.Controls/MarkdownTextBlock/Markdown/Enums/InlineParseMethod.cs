// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    internal enum InlineParseMethod
    {
        Comment,

        LinkReference,

        Bold,

        BoldItalic,

        Code,

        Italic,

        MarkdownLink,

        AngleBracketLink,

        Url,

        RedditLink,

        PartialLink,

        Email,

        Strikethrough,

        Superscript,

        Subscript,

        Image,

        Emoji
    }
}