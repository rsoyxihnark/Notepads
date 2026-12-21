// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System.Reflection;
    using Windows.Foundation.Metadata;
    using Windows.UI.Text;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Media;

    public partial class MarkdownRenderer
    {
        private static bool? _textDecorationsSupported = null;

        private static bool TextDecorationsSupported => (bool)(_textDecorationsSupported ??
                        (_textDecorationsSupported = ApiInformation.IsTypePresent("Windows.UI.Text.TextDecorations")));

        private static readonly MethodInfo pointerWheelChanged = typeof(ScrollViewer).GetMethod("OnPointerWheelChanged", BindingFlags.NonPublic | BindingFlags.Instance);

        private FrameworkElement RootElement { get; set; }

        protected ILinkRegister LinkRegister { get; }

        protected IImageResolver ImageResolver { get; }

        protected ICodeBlockResolver CodeBlockResolver { get; }

        protected FontFamily DefaultEmojiFont { get; }

        public Brush Background { get; set; }

        public Brush BorderBrush { get; set; }

        public FlowDirection FlowDirection { get; set; }

        public FontFamily FontFamily { get; set; }

        public FontStyle FontStyle { get; set; }

        public FontWeight FontWeight { get; set; }

        public Brush Foreground { get; set; }

        public bool IsTextSelectionEnabled { get; set; }

        public Brush CodeBackground { get; set; }

        public Brush InlineCodeBackground { get; set; }

        public Brush InlineCodeForeground { get; set; }

        public Brush InlineCodeBorderBrush { get; set; }

        public Brush CodeBorderBrush { get; set; }

        public Brush CodeForeground { get; set; }

        public FontFamily CodeFontFamily { get; set; }

        public FontFamily InlineCodeFontFamily { get; set; }

        public FontFamily EmojiFontFamily { get; set; }

        public FontWeight Header1FontWeight { get; set; }

        public Brush Header1Foreground { get; set; }

        public FontWeight Header2FontWeight { get; set; }

        public Brush Header2Foreground { get; set; }

        public FontWeight Header3FontWeight { get; set; }

        public Brush Header3Foreground { get; set; }

        public FontWeight Header4FontWeight { get; set; }

        public Brush Header4Foreground { get; set; }

        public FontWeight Header5FontWeight { get; set; }

        public Brush Header5Foreground { get; set; }

        public FontWeight Header6FontWeight { get; set; }

        public Brush Header6Foreground { get; set; }

        public Brush HorizontalRuleBrush { get; set; }

        public Brush QuoteBackground { get; set; }

        public Brush QuoteBorderBrush { get; set; }

        public Brush QuoteForeground { get; set; }

        public Brush TableBorderBrush { get; set; }

        public Brush YamlBorderBrush { get; set; }

        public Brush LinkForeground { get; set; }
    }
}