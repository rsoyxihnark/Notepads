// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System;
    using Windows.Devices.Input;
    using Windows.System;
    using Windows.UI;
    using Windows.UI.Core;
    using Windows.UI.Input;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Controls.Primitives;
    using Windows.UI.Xaml.Input;
    using Windows.UI.Xaml.Media;
    using Windows.UI.Xaml.Shapes;

    [TemplatePart(Name = SetCloseButtonName, Type = typeof(ButtonBase))]
    [TemplatePart(Name = SetLeftSideSeparatorName, Type = typeof(Border))]
    [TemplatePart(Name = SetRightSideSeparatorName, Type = typeof(Border))]
    [TemplatePart(Name = SetSelectionIndicatorName, Type = typeof(Rectangle))]
    public partial class SetsViewItem : ListViewItem
    {
        private const string SetCloseButtonName = "CloseButton";

        private const string SetLeftSideSeparatorName = "LeftSideSeparator";

        private const string SetRightSideSeparatorName = "RightSideSeparator";

        private const string SetSelectionIndicatorName = "SelectionIndicator";

        private ButtonBase _setCloseButton;

        private Border _setLeftSideSeparator;

        private Border _setRightSideSeparator;

        private Rectangle _setSelectionIndicator;

        private bool _isMiddleClick;

        public SetsViewItem()
        {
            DefaultStyleKey = typeof(SetsViewItem);
        }

        public event EventHandler<SetClosingEventArgs> Closing;

        public event EventHandler HeaderChanged;

        public void ShowLeftSideSeparator()
        {
            if (_setLeftSideSeparator != null)
            {
                _setLeftSideSeparator.Visibility = Visibility.Visible;
            }
        }

        public void HideLeftSideSeparator()
        {
            if (_setLeftSideSeparator != null)
            {
                _setLeftSideSeparator.Visibility = Visibility.Collapsed;
            }
        }

        public void ShowRightSideSeparator()
        {
            if (_setRightSideSeparator != null)
            {
                _setRightSideSeparator.Visibility = Visibility.Visible;
            }
        }

        public void HideRightSideSeparator()
        {
            if (_setRightSideSeparator != null)
            {
                _setRightSideSeparator.Visibility = Visibility.Collapsed;
            }
        }

        protected override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_setCloseButton != null)
            {
                _setCloseButton.Click -= SetCloseButton_Click;
            }

            _setCloseButton = GetTemplateChild(SetCloseButtonName) as ButtonBase;

            if (_setCloseButton != null)
            {
                _setCloseButton.Click += SetCloseButton_Click;
            }

            _setLeftSideSeparator = GetTemplateChild(SetLeftSideSeparatorName) as Border;
            _setRightSideSeparator = GetTemplateChild(SetRightSideSeparatorName) as Border;
            _setSelectionIndicator = GetTemplateChild(SetSelectionIndicatorName) as Rectangle;
        }

        protected override void OnPointerPressed(PointerRoutedEventArgs e)
        {
            _isMiddleClick = false;

            if (e?.Pointer.PointerDeviceType == PointerDeviceType.Mouse)
            {
                PointerPoint pointerPoint = e.GetCurrentPoint(this);

                if (pointerPoint.Properties.IsMiddleButtonPressed)
                {
                    _isMiddleClick = true;
                }

                if (pointerPoint.Properties.IsLeftButtonPressed)
                {
                    var ctrl = Window.Current.CoreWindow.GetKeyState(VirtualKey.Control);
                    if (ctrl.HasFlag(CoreVirtualKeyStates.Down))
                    {
                        return;
                    }
                }
            }

            base.OnPointerPressed(e);
        }

        protected override void OnPointerReleased(PointerRoutedEventArgs e)
        {
            base.OnPointerReleased(e);

            if (_isMiddleClick)
            {
                SetCloseButton_Click(this, null);
            }

            _isMiddleClick = false;
        }

        public void PrepareForClosing()
        {
            _setSelectionIndicator.Fill = new SolidColorBrush(Colors.Transparent);
        }

        public void Close()
        {
            if (IsClosable)
            {
                Closing?.Invoke(this, new SetClosingEventArgs(Content, this));
            }
        }

        private void SetCloseButton_Click(object sender, RoutedEventArgs e)
        {
            if (IsClosable)
            {
                Closing?.Invoke(this, new SetClosingEventArgs(Content, this));
            }
        }
    }
}