// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using Windows.UI.Xaml.Documents;

    public interface ICodeBlockResolver
    {
        bool ParseSyntax(InlineCollection inlineCollection, string text, string codeLanguage);
    }
}