// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System;
    using System.Collections.Generic;
    using ColorCode.Styling;
    using Windows.Foundation.Metadata;
    using Windows.UI.Text;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Media;
    using Notepads.Controls.Markdown;

    public partial class MarkdownTextBlock
    {
        private static readonly bool _isSvgImageSupported = ApiInformation.IsApiContractPresent("Windows.Foundation.UniversalApiContract", 4);

        private static readonly DependencyProperty HyperlinkUrlProperty =
            DependencyProperty.RegisterAttached("HyperlinkUrl", typeof(string), typeof(MarkdownTextBlock), new PropertyMetadata(null));

        private static readonly DependencyProperty IsHyperlinkProperty =
            DependencyProperty.RegisterAttached("IsHyperLink", typeof(string), typeof(MarkdownTextBlock), new PropertyMetadata(null));

        public static readonly DependencyProperty CodeStylingProperty =
            DependencyProperty.Register(
                nameof(CodeStyling),
                typeof(StyleDictionary),
                typeof(MarkdownTextBlock),
                new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty UseSyntaxHighlightingProperty =
            DependencyProperty.Register(
                nameof(UseSyntaxHighlighting),
                typeof(bool),
                typeof(MarkdownTextBlock),
                new PropertyMetadata(true, OnPropertyChangedStatic));

        public static readonly DependencyProperty WrapCodeBlockProperty =
            DependencyProperty.Register(nameof(WrapCodeBlock), typeof(bool), typeof(MarkdownTextBlock), new PropertyMetadata(false));

        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(string.Empty, OnPropertyChangedStatic));

        public static readonly DependencyProperty InlineCodeBackgroundProperty =
            DependencyProperty.Register(
                nameof(InlineCodeBackground),
                typeof(Brush),
                typeof(MarkdownTextBlock),
                new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty InlineCodeForegroundProperty =
            DependencyProperty.Register(
                nameof(InlineCodeForeground),
                typeof(Brush),
                typeof(MarkdownTextBlock),
                new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty InlineCodeBorderBrushProperty =
            DependencyProperty.Register(
                nameof(InlineCodeBorderBrush),
                typeof(Brush),
                typeof(MarkdownTextBlock),
                new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty IsTextSelectionEnabledProperty = DependencyProperty.Register(
            nameof(IsTextSelectionEnabled),
            typeof(bool),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(true, OnPropertyChangedStatic));

        public static readonly DependencyProperty LinkForegroundProperty = DependencyProperty.Register(
            nameof(LinkForeground),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty CodeBackgroundProperty = DependencyProperty.Register(
            nameof(CodeBackground),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty CodeBorderBrushProperty = DependencyProperty.Register(
            nameof(CodeBorderBrush),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty CodeForegroundProperty = DependencyProperty.Register(
            nameof(CodeForeground),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty CodeFontFamilyProperty = DependencyProperty.Register(
            nameof(CodeFontFamily),
            typeof(FontFamily),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty InlineCodeFontFamilyProperty = DependencyProperty.Register(
            nameof(InlineCodeFontFamily),
            typeof(FontFamily),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty EmojiFontFamilyProperty = DependencyProperty.Register(
            nameof(EmojiFontFamily),
            typeof(FontFamily),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header1FontWeightProperty = DependencyProperty.Register(
            nameof(Header1FontWeight),
            typeof(FontWeight),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header1ForegroundProperty = DependencyProperty.Register(
            nameof(Header1Foreground),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header2FontWeightProperty = DependencyProperty.Register(
            nameof(Header2FontWeight),
            typeof(FontWeight),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header2ForegroundProperty = DependencyProperty.Register(
            nameof(Header2Foreground),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header3FontWeightProperty = DependencyProperty.Register(
            nameof(Header3FontWeight),
            typeof(FontWeight),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header3ForegroundProperty = DependencyProperty.Register(
            nameof(Header3Foreground),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header4FontWeightProperty = DependencyProperty.Register(
            nameof(Header4FontWeight),
            typeof(FontWeight),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header4ForegroundProperty = DependencyProperty.Register(
            nameof(Header4Foreground),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header5FontWeightProperty = DependencyProperty.Register(
            nameof(Header5FontWeight),
            typeof(FontWeight),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header5ForegroundProperty = DependencyProperty.Register(
            nameof(Header5Foreground),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header6FontWeightProperty = DependencyProperty.Register(
            nameof(Header6FontWeight),
            typeof(FontWeight),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header6ForegroundProperty = DependencyProperty.Register(
            nameof(Header6Foreground),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty HorizontalRuleBrushProperty = DependencyProperty.Register(
            nameof(HorizontalRuleBrush),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty QuoteBackgroundProperty = DependencyProperty.Register(
            nameof(QuoteBackground),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty QuoteBorderBrushProperty = DependencyProperty.Register(
            nameof(QuoteBorderBrush),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty QuoteForegroundProperty = DependencyProperty.Register(
            nameof(QuoteForeground),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty TableBorderBrushProperty = DependencyProperty.Register(
            nameof(TableBorderBrush),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty YamlBorderBrushProperty = DependencyProperty.Register(
            nameof(YamlBorderBrush),
            typeof(Brush),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty UriPrefixProperty = DependencyProperty.Register(
            nameof(UriPrefix),
            typeof(string),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(string.Empty, OnPropertyChangedStatic));

        public static readonly DependencyProperty SchemeListProperty = DependencyProperty.Register(
            nameof(SchemeList),
            typeof(string),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(string.Empty, OnPropertyChangedStatic));

        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        public bool UseSyntaxHighlighting
        {
            get => (bool)GetValue(UseSyntaxHighlightingProperty);
            set => SetValue(UseSyntaxHighlightingProperty, value);
        }

        public bool WrapCodeBlock
        {
            get => (bool)GetValue(WrapCodeBlockProperty);
            set => SetValue(WrapCodeBlockProperty, value);
        }

        public StyleDictionary CodeStyling
        {
            get => (StyleDictionary)GetValue(CodeStylingProperty);
            set => SetValue(CodeStylingProperty, value);
        }

        public bool IsTextSelectionEnabled
        {
            get => (bool)GetValue(IsTextSelectionEnabledProperty);
            set => SetValue(IsTextSelectionEnabledProperty, value);
        }

        public Brush LinkForeground
        {
            get => (Brush)GetValue(LinkForegroundProperty);
            set => SetValue(LinkForegroundProperty, value);
        }

        public Brush CodeBackground
        {
            get => (Brush)GetValue(CodeBackgroundProperty);
            set => SetValue(CodeBackgroundProperty, value);
        }

        public Brush CodeBorderBrush
        {
            get => (Brush)GetValue(CodeBorderBrushProperty);
            set => SetValue(CodeBorderBrushProperty, value);
        }

        public Brush CodeForeground
        {
            get => (Brush)GetValue(CodeForegroundProperty);
            set => SetValue(CodeForegroundProperty, value);
        }

        public FontFamily CodeFontFamily
        {
            get => (FontFamily)GetValue(CodeFontFamilyProperty);
            set => SetValue(CodeFontFamilyProperty, value);
        }

        public FontFamily InlineCodeFontFamily
        {
            get => (FontFamily)GetValue(InlineCodeFontFamilyProperty);
            set => SetValue(InlineCodeFontFamilyProperty, value);
        }

        public Brush InlineCodeBackground
        {
            get => (Brush)GetValue(InlineCodeBackgroundProperty);
            set => SetValue(InlineCodeBackgroundProperty, value);
        }

        public Brush InlineCodeForeground
        {
            get => (Brush)GetValue(InlineCodeForegroundProperty);
            set => SetValue(InlineCodeForegroundProperty, value);
        }

        public Brush InlineCodeBorderBrush
        {
            get => (Brush)GetValue(InlineCodeBorderBrushProperty);
            set => SetValue(InlineCodeBorderBrushProperty, value);
        }

        public FontFamily EmojiFontFamily
        {
            get => (FontFamily)GetValue(EmojiFontFamilyProperty);
            set => SetValue(EmojiFontFamilyProperty, value);
        }

        public FontWeight Header1FontWeight
        {
            get => (FontWeight)GetValue(Header1FontWeightProperty);
            set => SetValue(Header1FontWeightProperty, value);
        }

        public Brush Header1Foreground
        {
            get => (Brush)GetValue(Header1ForegroundProperty);
            set => SetValue(Header1ForegroundProperty, value);
        }

        public FontWeight Header2FontWeight
        {
            get => (FontWeight)GetValue(Header2FontWeightProperty);
            set => SetValue(Header2FontWeightProperty, value);
        }

        public Brush Header2Foreground
        {
            get => (Brush)GetValue(Header2ForegroundProperty);
            set => SetValue(Header2ForegroundProperty, value);
        }

        public FontWeight Header3FontWeight
        {
            get => (FontWeight)GetValue(Header3FontWeightProperty);
            set => SetValue(Header3FontWeightProperty, value);
        }

        public Brush Header3Foreground
        {
            get => (Brush)GetValue(Header3ForegroundProperty);
            set => SetValue(Header3ForegroundProperty, value);
        }

        public FontWeight Header4FontWeight
        {
            get => (FontWeight)GetValue(Header4FontWeightProperty);
            set => SetValue(Header4FontWeightProperty, value);
        }

        public Brush Header4Foreground
        {
            get => (Brush)GetValue(Header4ForegroundProperty);
            set => SetValue(Header4ForegroundProperty, value);
        }

        public FontWeight Header5FontWeight
        {
            get => (FontWeight)GetValue(Header5FontWeightProperty);
            set => SetValue(Header5FontWeightProperty, value);
        }

        public Brush Header5Foreground
        {
            get => (Brush)GetValue(Header5ForegroundProperty);
            set => SetValue(Header5ForegroundProperty, value);
        }

        public FontWeight Header6FontWeight
        {
            get => (FontWeight)GetValue(Header6FontWeightProperty);
            set => SetValue(Header6FontWeightProperty, value);
        }

        public Brush Header6Foreground
        {
            get => (Brush)GetValue(Header6ForegroundProperty);
            set => SetValue(Header6ForegroundProperty, value);
        }

        public Brush HorizontalRuleBrush
        {
            get => (Brush)GetValue(HorizontalRuleBrushProperty);
            set => SetValue(HorizontalRuleBrushProperty, value);
        }

        public Brush QuoteBackground
        {
            get => (Brush)GetValue(QuoteBackgroundProperty);
            set => SetValue(QuoteBackgroundProperty, value);
        }

        public Brush QuoteBorderBrush
        {
            get => (Brush)GetValue(QuoteBorderBrushProperty);
            set => SetValue(QuoteBorderBrushProperty, value);
        }

        public Brush QuoteForeground
        {
            get => (Brush)GetValue(QuoteForegroundProperty);
            set => SetValue(QuoteForegroundProperty, value);
        }

        public Brush TableBorderBrush
        {
            get => (Brush)GetValue(TableBorderBrushProperty);
            set => SetValue(TableBorderBrushProperty, value);
        }

        public Brush YamlBorderBrush
        {
            get => (Brush)GetValue(YamlBorderBrushProperty);
            set => SetValue(YamlBorderBrushProperty, value);
        }

        public string UriPrefix
        {
            get => (string)GetValue(UriPrefixProperty);
            set => SetValue(UriPrefixProperty, value);
        }

        public string SchemeList
        {
            get => (string)GetValue(SchemeListProperty);
            set => SetValue(SchemeListProperty, value);
        }

        private readonly List<object> _listeningHyperlinks = new List<object>();

        private Border _rootElement;

        private bool multiClickDetectionTriggered;

        private Type renderertype = typeof(MarkdownRenderer);
    }
}