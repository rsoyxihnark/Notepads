// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;

    public partial class SetsView
    {
        public object SetsStartHeader
        {
            get => GetValue(SetsStartHeaderProperty);
            set => SetValue(SetsStartHeaderProperty, value);
        }

        public static readonly DependencyProperty SetsStartHeaderProperty =
            DependencyProperty.Register(nameof(SetsStartHeader), typeof(object), typeof(SetsView), new PropertyMetadata(null, OnLayoutEffectingPropertyChanged));

        public DataTemplate SetsStartHeaderTemplate
        {
            get => (DataTemplate)GetValue(SetsStartHeaderTemplateProperty);
            set => SetValue(SetsStartHeaderTemplateProperty, value);
        }

        public static readonly DependencyProperty SetsStartHeaderTemplateProperty =
            DependencyProperty.Register(nameof(SetsStartHeaderTemplate), typeof(DataTemplate), typeof(SetsView), new PropertyMetadata(null, OnLayoutEffectingPropertyChanged));

        public object SetsActionHeader
        {
            get => GetValue(SetsActionHeaderProperty);
            set => SetValue(SetsActionHeaderProperty, value);
        }

        public static readonly DependencyProperty SetsActionHeaderProperty =
            DependencyProperty.Register(nameof(SetsActionHeader), typeof(object), typeof(SetsView), new PropertyMetadata(null, OnLayoutEffectingPropertyChanged));

        public DataTemplate SetsActionHeaderTemplate
        {
            get => (DataTemplate)GetValue(SetsActionHeaderTemplateProperty);
            set => SetValue(SetsActionHeaderTemplateProperty, value);
        }

        public static readonly DependencyProperty SetsActionHeaderTemplateProperty =
            DependencyProperty.Register(nameof(SetsActionHeaderTemplate), typeof(DataTemplate), typeof(SetsView), new PropertyMetadata(null, OnLayoutEffectingPropertyChanged));

        public object SetsContentHeader
        {
            get => GetValue(SetsContentHeaderProperty);
            set => SetValue(SetsContentHeaderProperty, value);
        }

        public static readonly DependencyProperty SetsContentHeaderProperty =
            DependencyProperty.Register(nameof(SetsContentHeader), typeof(object), typeof(SetsView), new PropertyMetadata(null, OnLayoutEffectingPropertyChanged));

        public object SetsPaddingHeader
        {
            get => GetValue(SetsPaddingHeaderProperty);
            set => SetValue(SetsPaddingHeaderProperty, value);
        }

        public static readonly DependencyProperty SetsPaddingHeaderProperty =
            DependencyProperty.Register(nameof(SetsPaddingHeader), typeof(object), typeof(SetsView), new PropertyMetadata(null, OnLayoutEffectingPropertyChanged));

        public DataTemplate SetsPaddingHeaderTemplate
        {
            get => (DataTemplate)GetValue(SetsPaddingHeaderTemplateProperty);
            set => SetValue(SetsPaddingHeaderTemplateProperty, value);
        }

        public static readonly DependencyProperty SetsPaddingHeaderTemplateProperty =
            DependencyProperty.Register(nameof(SetsPaddingHeaderTemplate), typeof(DataTemplate), typeof(SetsView), new PropertyMetadata(null, OnLayoutEffectingPropertyChanged));

        public object SetsEndHeader
        {
            get => GetValue(SetsEndHeaderProperty);
            set => SetValue(SetsEndHeaderProperty, value);
        }

        public static readonly DependencyProperty SetsEndHeaderProperty =
            DependencyProperty.Register(nameof(SetsEndHeader), typeof(object), typeof(SetsView), new PropertyMetadata(null, OnLayoutEffectingPropertyChanged));

        public DataTemplate SetsEndHeaderTemplate
        {
            get => (DataTemplate)GetValue(SetsEndHeaderTemplateProperty);
            set => SetValue(SetsEndHeaderTemplateProperty, value);
        }

        public static readonly DependencyProperty SetsEndHeaderTemplateProperty =
            DependencyProperty.Register(nameof(SetsEndHeaderTemplate), typeof(DataTemplate), typeof(SetsView), new PropertyMetadata(null, OnLayoutEffectingPropertyChanged));

        public DataTemplate ItemHeaderTemplate
        {
            get => (DataTemplate)GetValue(ItemHeaderTemplateTemplateProperty);
            set => SetValue(ItemHeaderTemplateTemplateProperty, value);
        }

        public static readonly DependencyProperty ItemHeaderTemplateTemplateProperty =
            DependencyProperty.Register(nameof(ItemHeaderTemplate), typeof(DataTemplate), typeof(SetsView), new PropertyMetadata(null, OnLayoutEffectingPropertyChanged));

        public bool CanCloseSets
        {
            get => (bool)GetValue(CanCloseSetsProperty);
            set => SetValue(CanCloseSetsProperty, value);
        }

        public static readonly DependencyProperty CanCloseSetsProperty =
            DependencyProperty.Register(nameof(CanCloseSets), typeof(bool), typeof(SetsView), new PropertyMetadata(false, OnLayoutEffectingPropertyChanged));

        public bool IsCloseButtonOverlay
        {
            get => (bool)GetValue(IsCloseButtonOverlayProperty);
            set => SetValue(IsCloseButtonOverlayProperty, value);
        }

        public static readonly DependencyProperty IsCloseButtonOverlayProperty =
            DependencyProperty.Register(nameof(IsCloseButtonOverlay), typeof(bool), typeof(SetsView), new PropertyMetadata(false, OnLayoutEffectingPropertyChanged));

        public double SelectedSetWidth
        {
            get => (double)GetValue(SelectedSetWidthProperty);
            set => SetValue(SelectedSetWidthProperty, value);
        }

        public static readonly DependencyProperty SelectedSetWidthProperty =
            DependencyProperty.Register(nameof(SelectedSetWidth), typeof(double), typeof(SetsView), new PropertyMetadata(double.NaN, OnLayoutEffectingPropertyChanged));

        public SetsWidthMode SetsWidthBehavior
        {
            get => (SetsWidthMode)GetValue(SetsWidthBehaviorProperty);
            set => SetValue(SetsWidthBehaviorProperty, value);
        }

        public static readonly DependencyProperty SetsWidthBehaviorProperty =
            DependencyProperty.Register(nameof(SetsWidthBehavior), typeof(SetsWidthMode), typeof(SetsView), new PropertyMetadata(SetsWidthMode.Actual, OnLayoutEffectingPropertyChanged));

        public static bool GetIgnoreColumn(ColumnDefinition obj)
        {
            return (bool)obj.GetValue(IgnoreColumnProperty);
        }

        public static void SetIgnoreColumn(ColumnDefinition obj, bool value)
        {
            obj?.SetValue(IgnoreColumnProperty, value);
        }

        public static readonly DependencyProperty IgnoreColumnProperty =
            DependencyProperty.RegisterAttached("IgnoreColumn", typeof(bool), typeof(SetsView), new PropertyMetadata(false));

        public static bool GetConstrainColumn(ColumnDefinition obj)
        {
            return (bool)obj.GetValue(ConstrainColumnProperty);
        }

        public static void SetConstrainColumn(ColumnDefinition obj, bool value)
        {
            obj?.SetValue(ConstrainColumnProperty, value);
        }

        public static readonly DependencyProperty ConstrainColumnProperty =
            DependencyProperty.RegisterAttached("ConstrainColumn", typeof(bool), typeof(SetsView), new PropertyMetadata(false));
    }
}