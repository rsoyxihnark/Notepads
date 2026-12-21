// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;

    [TemplateVisualState(Name = StateContentVisible, GroupName = GroupContent)]
    [TemplateVisualState(Name = StateContentCollapsed, GroupName = GroupContent)]
    [TemplatePart(Name = DismissButtonPart, Type = typeof(Button))]
    public partial class InAppNotification : ContentControl
    {
        private InAppNotificationDismissKind _lastDismissKind;
        private readonly DispatcherTimer _openAnimationTimer = new DispatcherTimer();
        private readonly DispatcherTimer _closingAnimationTimer = new DispatcherTimer();
        private readonly DispatcherTimer _dismissTimer = new DispatcherTimer();
        private Button _dismissButton;
        private readonly List<NotificationOptions> _stackedNotificationOptions = new List<NotificationOptions>();

        public InAppNotification()
        {
            DefaultStyleKey = typeof(InAppNotification);

            _dismissTimer.Tick += DismissTimer_Tick;
            _openAnimationTimer.Tick += OpenAnimationTimer_Tick;
            _closingAnimationTimer.Tick += ClosingAnimationTimer_Tick;
        }

        protected override void OnApplyTemplate()
        {
            if (_dismissButton != null)
            {
                _dismissButton.Click -= DismissButton_Click;
            }

            _dismissButton = (Button)GetTemplateChild(DismissButtonPart);

            if (_dismissButton != null)
            {
                _dismissButton.Visibility = ShowDismissButton ? Visibility.Visible : Visibility.Collapsed;
                _dismissButton.Click += DismissButton_Click;
            }

            if (Visibility == Visibility.Visible)
            {
                VisualStateManager.GoToState(this, StateContentVisible, true);
            }
            else
            {
                VisualStateManager.GoToState(this, StateContentCollapsed, true);
            }

            base.OnApplyTemplate();
        }

        public void Show(int duration = 0)
        {
            lock (_openAnimationTimer)
                lock (_closingAnimationTimer)
                    lock (_dismissTimer)
                    {
                        _openAnimationTimer.Stop();
                        _closingAnimationTimer.Stop();
                        _dismissTimer.Stop();

                        var eventArgs = new InAppNotificationOpeningEventArgs();
                        Opening?.Invoke(this, eventArgs);

                        if (eventArgs.Cancel)
                        {
                            return;
                        }

                        Visibility = Visibility.Visible;
                        VisualStateManager.GoToState(this, StateContentVisible, true);

                        _openAnimationTimer.Interval = AnimationDuration;
                        _openAnimationTimer.Start();

                        if (duration > 0)
                        {
                            _dismissTimer.Interval = TimeSpan.FromMilliseconds(duration);
                            _dismissTimer.Start();
                        }
                    }
        }

        public void Show(string text, int duration = 0)
        {
            var notificationOptions = new NotificationOptions
            {
                Duration = duration,
                Content = text
            };
            Show(notificationOptions);
        }

        public void Show(UIElement element, int duration = 0)
        {
            var notificationOptions = new NotificationOptions
            {
                Duration = duration,
                Content = element
            };
            Show(notificationOptions);
        }

        public void Show(DataTemplate dataTemplate, int duration = 0)
        {
            var notificationOptions = new NotificationOptions
            {
                Duration = duration,
                Content = dataTemplate
            };
            Show(notificationOptions);
        }

        public void Dismiss()
        {
            Dismiss(InAppNotificationDismissKind.Programmatic);
        }

        private void Dismiss(InAppNotificationDismissKind dismissKind)
        {
            lock (_openAnimationTimer)
                lock (_closingAnimationTimer)
                    lock (_dismissTimer)
                    {
                        if (Visibility == Visibility.Visible)
                        {
                            _dismissTimer.Stop();

                            if (_stackedNotificationOptions.Any())
                            {
                                _stackedNotificationOptions.RemoveAt(0);

                                if (_stackedNotificationOptions.Any())
                                {
                                    var notificationOptions = _stackedNotificationOptions[0];

                                    UpdateContent(notificationOptions);

                                    if (notificationOptions.Duration > 0)
                                    {
                                        _dismissTimer.Interval = TimeSpan.FromMilliseconds(notificationOptions.Duration);
                                        _dismissTimer.Start();
                                    }

                                    return;
                                }
                            }

                            _openAnimationTimer.Stop();
                            _closingAnimationTimer.Stop();

                            var closingEventArgs = new InAppNotificationClosingEventArgs(dismissKind);
                            Closing?.Invoke(this, closingEventArgs);

                            if (closingEventArgs.Cancel)
                            {
                                return;
                            }

                            VisualStateManager.GoToState(this, StateContentCollapsed, true);

                            _lastDismissKind = dismissKind;

                            _closingAnimationTimer.Interval = AnimationDuration;
                            _closingAnimationTimer.Start();
                        }
                    }
        }

        private bool ShouldDisplayImmediately()
        {
            return StackMode != StackMode.QueueBehind ||
                (StackMode == StackMode.QueueBehind && _stackedNotificationOptions.Count == 0);
        }

        private void UpdateContent(NotificationOptions notificationOptions)
        {
            switch (notificationOptions.Content)
            {
                case string text:
                    ContentTemplate = null;
                    Content = text;
                    break;
                case UIElement element:
                    ContentTemplate = null;
                    Content = element;
                    break;
                case DataTemplate dataTemplate:
                    ContentTemplate = dataTemplate;
                    Content = null;
                    break;
            }
        }

        private void Show(NotificationOptions notificationOptions)
        {
            bool shouldDisplayImmediately = ShouldDisplayImmediately();

            if (StackMode == StackMode.QueueBehind)
            {
                _stackedNotificationOptions.Add(notificationOptions);
            }

            if (StackMode == StackMode.StackInFront)
            {
                _stackedNotificationOptions.Insert(0, notificationOptions);
            }

            if (shouldDisplayImmediately)
            {
                UpdateContent(notificationOptions);
                Show(notificationOptions.Duration);
            }
        }
    }
}