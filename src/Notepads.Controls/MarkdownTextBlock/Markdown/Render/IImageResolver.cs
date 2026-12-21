// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System.Threading.Tasks;
    using Windows.UI.Xaml.Media;

    public interface IImageResolver
    {
        Task<ImageSource> ResolveImageAsync(string url, string tooltip);
    }
}