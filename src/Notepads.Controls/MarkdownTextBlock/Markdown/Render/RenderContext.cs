// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using Windows.UI.Xaml.Media;

    public abstract class RenderContext : IRenderContext
    {
        public Brush Foreground { get; set; }

        public bool TrimLeadingWhitespace { get; set; }

        public object Parent { get; set; }

        public bool OverrideForeground { get; set; }

        public IRenderContext Clone()
        {
            return (IRenderContext)MemberwiseClone();
        }
    }
}