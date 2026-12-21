// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Documents;

    public interface ILinkRegister
    {
        void RegisterNewHyperLink(Hyperlink newHyperlink, string linkUrl);

        void RegisterNewHyperLink(Image newImagelink, string linkUrl, bool isHyperLink);
    }
}