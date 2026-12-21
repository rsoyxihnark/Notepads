// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using Windows.UI.Text;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Media;

    public partial class MarkdownRenderer
    {
        public Thickness Padding { get; set; }

        public Thickness BorderThickness { get; set; }

        public Thickness CodeBorderThickness { get; set; }

        public Thickness InlineCodeBorderThickness { get; set; }

        public Thickness CodeMargin { get; set; }

        public Thickness CodePadding { get; set; }

        public Thickness InlineCodePadding { get; set; }

        public Thickness InlineCodeMargin { get; set; }

        public double Header1FontSize { get; set; }

        public Thickness Header1Margin { get; set; }

        public double Header2FontSize { get; set; }

        public Thickness Header2Margin { get; set; }

        public double Header3FontSize { get; set; }

        public Thickness Header3Margin { get; set; }

        public double Header4FontSize { get; set; }

        public Thickness Header4Margin { get; set; }

        public double Header5FontSize { get; set; }

        public Thickness Header5Margin { get; set; }

        public double Header6FontSize { get; set; }

        public Thickness Header6Margin { get; set; }

        public Thickness HorizontalRuleMargin { get; set; }

        public double HorizontalRuleThickness { get; set; }

        public Thickness ListMargin { get; set; }

        public double ListGutterWidth { get; set; }

        public double ListBulletSpacing { get; set; }

        public Thickness ParagraphMargin { get; set; }

        public int ParagraphLineHeight { get; set; }

        public Thickness QuoteBorderThickness { get; set; }

        public Thickness QuoteMargin { get; set; }

        public Thickness QuotePadding { get; set; }

        public double TableBorderThickness { get; set; }

        public double YamlBorderThickness { get; set; }

        public Thickness TableCellPadding { get; set; }

        public Thickness TableMargin { get; set; }

        public double FontSize { get; set; }

        public int CharacterSpacing { get; set; }

        public TextWrapping TextWrapping { get; set; }

        public FontStretch FontStretch { get; set; }

        public Stretch ImageStretch { get; set; }

        public double ImageMaxHeight { get; set; }

        public double ImageMaxWidth { get; set; }

        public bool WrapCodeBlock { get; set; }
    }
}