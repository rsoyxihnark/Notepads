// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Media;

    public partial class MarkdownTextBlock
    {
        public static readonly DependencyProperty InlineCodePaddingProperty =
            DependencyProperty.Register(
                nameof(InlineCodePadding),
                typeof(Thickness),
                typeof(MarkdownTextBlock),
                new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty InlineCodeMarginProperty =
            DependencyProperty.Register(
                nameof(InlineCodeMargin),
                typeof(Thickness),
                typeof(MarkdownTextBlock),
                new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty InlineCodeBorderThicknessProperty =
            DependencyProperty.Register(
                nameof(InlineCodeBorderThickness),
                typeof(Thickness),
                typeof(MarkdownTextBlock),
                new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty ImageStretchProperty = DependencyProperty.Register(
            nameof(ImageStretch),
            typeof(Stretch),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(Stretch.None, OnPropertyChangedStatic));

        public static readonly DependencyProperty CodeBorderThicknessProperty = DependencyProperty.Register(
            nameof(CodeBorderThickness),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty CodeMarginProperty = DependencyProperty.Register(
            nameof(CodeMargin),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty CodePaddingProperty = DependencyProperty.Register(
            nameof(CodePadding),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header1FontSizeProperty = DependencyProperty.Register(
            nameof(Header1FontSize),
            typeof(double),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header1MarginProperty = DependencyProperty.Register(
            nameof(Header1Margin),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header2FontSizeProperty = DependencyProperty.Register(
            nameof(Header2FontSize),
            typeof(double),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header2MarginProperty = DependencyProperty.Register(
            nameof(Header2Margin),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header3FontSizeProperty = DependencyProperty.Register(
            nameof(Header3FontSize),
            typeof(double),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header3MarginProperty = DependencyProperty.Register(
            nameof(Header3Margin),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header4FontSizeProperty = DependencyProperty.Register(
            nameof(Header4FontSize),
            typeof(double),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header4MarginProperty = DependencyProperty.Register(
            nameof(Header4Margin),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header5FontSizeProperty = DependencyProperty.Register(
            nameof(Header5FontSize),
            typeof(double),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header5MarginProperty = DependencyProperty.Register(
            nameof(Header5Margin),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header6MarginProperty = DependencyProperty.Register(
            nameof(Header6Margin),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty Header6FontSizeProperty = DependencyProperty.Register(
            nameof(Header6FontSize),
            typeof(double),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty HorizontalRuleMarginProperty = DependencyProperty.Register(
            nameof(HorizontalRuleMargin),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty HorizontalRuleThicknessProperty = DependencyProperty.Register(
            nameof(HorizontalRuleThickness),
            typeof(double),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty ListMarginProperty = DependencyProperty.Register(
            nameof(ListMargin),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty ListGutterWidthProperty = DependencyProperty.Register(
            nameof(ListGutterWidth),
            typeof(double),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty ListBulletSpacingProperty = DependencyProperty.Register(
            nameof(ListBulletSpacing),
            typeof(double),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty ParagraphMarginProperty = DependencyProperty.Register(
            nameof(ParagraphMargin),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty ParagraphLineHeightProperty = DependencyProperty.Register(
            nameof(ParagraphLineHeight),
            typeof(int),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty QuoteBorderThicknessProperty = DependencyProperty.Register(
            nameof(QuoteBorderThickness),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty QuoteMarginProperty = DependencyProperty.Register(
            nameof(QuoteMargin),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty QuotePaddingProperty = DependencyProperty.Register(
            nameof(QuotePadding),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty YamlBorderThicknessProperty = DependencyProperty.Register(
            nameof(YamlBorderThickness),
            typeof(double),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty TableBorderThicknessProperty = DependencyProperty.Register(
            nameof(TableBorderThickness),
            typeof(double),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty TableCellPaddingProperty = DependencyProperty.Register(
            nameof(TableCellPadding),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty TableMarginProperty = DependencyProperty.Register(
            nameof(TableMargin),
            typeof(Thickness),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty TextWrappingProperty = DependencyProperty.Register(
            nameof(TextWrapping),
            typeof(TextWrapping),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(null, OnPropertyChangedStatic));

        public static readonly DependencyProperty ImageMaxHeightProperty = DependencyProperty.Register(
            nameof(ImageMaxHeight),
            typeof(double),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(0.0, OnPropertyChangedStatic));

        public static readonly DependencyProperty ImageMaxWidthProperty = DependencyProperty.Register(
            nameof(ImageMaxWidth),
            typeof(double),
            typeof(MarkdownTextBlock),
            new PropertyMetadata(0.0, OnPropertyChangedStatic));

        public double ImageMaxWidth
        {
            get => (double)GetValue(ImageMaxWidthProperty);
            set => SetValue(ImageMaxWidthProperty, value);
        }

        public double ImageMaxHeight
        {
            get => (double)GetValue(ImageMaxHeightProperty);
            set => SetValue(ImageMaxHeightProperty, value);
        }

        public Stretch ImageStretch
        {
            get => (Stretch)GetValue(ImageStretchProperty);
            set => SetValue(ImageStretchProperty, value);
        }

        public Thickness CodeBorderThickness
        {
            get => (Thickness)GetValue(CodeBorderThicknessProperty);
            set => SetValue(CodeBorderThicknessProperty, value);
        }

        public Thickness InlineCodeBorderThickness
        {
            get => (Thickness)GetValue(InlineCodeBorderThicknessProperty);
            set => SetValue(InlineCodeBorderThicknessProperty, value);
        }

        public Thickness InlineCodePadding
        {
            get => (Thickness)GetValue(InlineCodePaddingProperty);
            set => SetValue(InlineCodePaddingProperty, value);
        }

        public Thickness InlineCodeMargin
        {
            get => (Thickness)GetValue(InlineCodeMarginProperty);
            set => SetValue(InlineCodeMarginProperty, value);
        }

        public Thickness CodeMargin
        {
            get => (Thickness)GetValue(CodeMarginProperty);
            set => SetValue(CodeMarginProperty, value);
        }

        public Thickness CodePadding
        {
            get => (Thickness)GetValue(CodePaddingProperty);
            set => SetValue(CodePaddingProperty, value);
        }

        public double Header1FontSize
        {
            get => (double)GetValue(Header1FontSizeProperty);
            set => SetValue(Header1FontSizeProperty, value);
        }

        public Thickness Header1Margin
        {
            get => (Thickness)GetValue(Header1MarginProperty);
            set => SetValue(Header1MarginProperty, value);
        }

        public double Header2FontSize
        {
            get => (double)GetValue(Header2FontSizeProperty);
            set => SetValue(Header2FontSizeProperty, value);
        }

        public Thickness Header2Margin
        {
            get => (Thickness)GetValue(Header2MarginProperty);
            set => SetValue(Header2MarginProperty, value);
        }

        public double Header3FontSize
        {
            get => (double)GetValue(Header3FontSizeProperty);
            set => SetValue(Header3FontSizeProperty, value);
        }

        public Thickness Header3Margin
        {
            get => (Thickness)GetValue(Header3MarginProperty);
            set => SetValue(Header3MarginProperty, value);
        }

        public double Header4FontSize
        {
            get => (double)GetValue(Header4FontSizeProperty);
            set => SetValue(Header4FontSizeProperty, value);
        }

        public Thickness Header4Margin
        {
            get => (Thickness)GetValue(Header4MarginProperty);
            set => SetValue(Header4MarginProperty, value);
        }

        public double Header5FontSize
        {
            get => (double)GetValue(Header5FontSizeProperty);
            set => SetValue(Header5FontSizeProperty, value);
        }

        public Thickness Header5Margin
        {
            get => (Thickness)GetValue(Header5MarginProperty);
            set => SetValue(Header5MarginProperty, value);
        }

        public double Header6FontSize
        {
            get => (double)GetValue(Header6FontSizeProperty);
            set => SetValue(Header6FontSizeProperty, value);
        }

        public Thickness Header6Margin
        {
            get => (Thickness)GetValue(Header6MarginProperty);
            set => SetValue(Header6MarginProperty, value);
        }

        public Thickness HorizontalRuleMargin
        {
            get => (Thickness)GetValue(HorizontalRuleMarginProperty);
            set => SetValue(HorizontalRuleMarginProperty, value);
        }

        public double HorizontalRuleThickness
        {
            get => (double)GetValue(HorizontalRuleThicknessProperty);
            set => SetValue(HorizontalRuleThicknessProperty, value);
        }

        public Thickness ListMargin
        {
            get => (Thickness)GetValue(ListMarginProperty);
            set => SetValue(ListMarginProperty, value);
        }

        public double ListGutterWidth
        {
            get => (double)GetValue(ListGutterWidthProperty);
            set => SetValue(ListGutterWidthProperty, value);
        }

        public double ListBulletSpacing
        {
            get => (double)GetValue(ListBulletSpacingProperty);
            set => SetValue(ListBulletSpacingProperty, value);
        }

        public Thickness ParagraphMargin
        {
            get => (Thickness)GetValue(ParagraphMarginProperty);
            set => SetValue(ParagraphMarginProperty, value);
        }

        public int ParagraphLineHeight
        {
            get => (int)GetValue(ParagraphLineHeightProperty);
            set => SetValue(ParagraphLineHeightProperty, value);
        }

        public Thickness QuoteBorderThickness
        {
            get => (Thickness)GetValue(QuoteBorderThicknessProperty);
            set => SetValue(QuoteBorderThicknessProperty, value);
        }

        public Thickness QuoteMargin
        {
            get => (Thickness)GetValue(QuoteMarginProperty);
            set => SetValue(QuoteMarginProperty, value);
        }

        public Thickness QuotePadding
        {
            get => (Thickness)GetValue(QuotePaddingProperty);
            set => SetValue(QuotePaddingProperty, value);
        }

        public double YamlBorderThickness
        {
            get => (double)GetValue(YamlBorderThicknessProperty);
            set => SetValue(YamlBorderThicknessProperty, value);
        }

        public double TableBorderThickness
        {
            get => (double)GetValue(TableBorderThicknessProperty);
            set => SetValue(TableBorderThicknessProperty, value);
        }

        public Thickness TableCellPadding
        {
            get => (Thickness)GetValue(TableCellPaddingProperty);
            set => SetValue(TableCellPaddingProperty, value);
        }

        public Thickness TableMargin
        {
            get => (Thickness)GetValue(TableMarginProperty);
            set => SetValue(TableMarginProperty, value);
        }

        public TextWrapping TextWrapping
        {
            get => (TextWrapping)GetValue(TextWrappingProperty);
            set => SetValue(TextWrappingProperty, value);
        }
    }
}