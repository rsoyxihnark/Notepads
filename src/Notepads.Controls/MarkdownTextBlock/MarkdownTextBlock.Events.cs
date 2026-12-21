// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Documents;

    public partial class MarkdownTextBlock
    {
        private static void OnPropertyChangedStatic(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var instance = d as MarkdownTextBlock;

            instance?.OnPropertyChanged(d, e.Property);
        }

        private void OnPropertyChanged(DependencyObject d, DependencyProperty prop)
        {
            RenderMarkdown();
        }

        private void Hyperlink_Click(Hyperlink sender, HyperlinkClickEventArgs args)
        {
            LinkHandled((string)sender.GetValue(HyperlinkUrlProperty), true);
        }

        private void NewImagelink_Tapped(object sender, Windows.UI.Xaml.Input.TappedRoutedEventArgs e)
        {
            string hyperLink = (string)(sender as Image).GetValue(HyperlinkUrlProperty);
            bool isHyperLink = (bool)(sender as Image).GetValue(IsHyperlinkProperty);
            LinkHandled(hyperLink, isHyperLink);
        }

        public event EventHandler<MarkdownRenderedEventArgs> MarkdownRendered;

        public event EventHandler<LinkClickedEventArgs> LinkClicked;

        public event EventHandler<LinkClickedEventArgs> ImageClicked;

        public event EventHandler<ImageResolvingEventArgs> ImageResolving;

        public event EventHandler<CodeBlockResolvingEventArgs> CodeBlockResolving;
    }
}