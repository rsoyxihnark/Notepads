namespace Notepads.Views.MainPage
{
    using System;
    using Windows.UI.ViewManagement;
    using Windows.UI.Xaml;
    using Notepads.Services;
    using Windows.Foundation;

    public sealed partial class NotepadsMainPage
    {
        private const int TitleBarReservedAreaDefaultWidth = 180;

        private const int TitleBarReservedAreaCompactOverlayWidth = 100;

        private readonly DispatcherTimer _editorWidthHoldTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };

        private FrameworkElement _editorWithHeldWidth;

        private void InitializeViewModes()
        {
            _editorWidthHoldTimer.Tick += (sender, args) => ReleaseEditorWidth();
            Window.Current.SizeChanged += WindowSizeChanged;
        }

        private void WindowSizeChanged(object sender, Windows.UI.Core.WindowSizeChangedEventArgs e)
        {
            RestartEditorWidthHoldTimer();
            ApplyViewModeToLayout();
        }

        private void ApplyViewModeToLayout()
        {
            var isCompactOverlay = ApplicationView.GetForCurrentView().ViewMode == ApplicationViewMode.CompactOverlay;
            var isCompactOverlayLayout = ExitCompactOverlayButton.Visibility == Visibility.Visible;

            if (isCompactOverlay == isCompactOverlayLayout) return;

            var defaultLayoutVisibility = isCompactOverlay ? Visibility.Collapsed : Visibility.Visible;

            TitleBarReservedArea.Width = isCompactOverlay ? TitleBarReservedAreaCompactOverlayWidth : TitleBarReservedAreaDefaultWidth;
            ExitCompactOverlayButton.Visibility = isCompactOverlay ? Visibility.Visible : Visibility.Collapsed;
            MainMenuButton.Visibility = defaultLayoutVisibility;
            ToolBar.Visibility = defaultLayoutVisibility;

            if (StatusBar != null) StatusBar.Visibility = defaultLayoutVisibility;
            if (!isCompactOverlay && AppSettingsService.ShowStatusBar != (StatusBar != null)) ShowHideStatusBar(AppSettingsService.ShowStatusBar);
        }

        private void HoldEditorWidth()
        {
            ReleaseEditorWidth();

            if (NotepadsCore.GetSelectedTextEditor() is FrameworkElement editor && editor.ActualWidth > 0)
            {
                editor.HorizontalAlignment = HorizontalAlignment.Left;
                editor.Width = editor.ActualWidth;
                _editorWithHeldWidth = editor;
            }
        }

        private void RestartEditorWidthHoldTimer()
        {
            if (_editorWithHeldWidth == null) return;
            _editorWidthHoldTimer.Stop();
            _editorWidthHoldTimer.Start();
        }

        private void ReleaseEditorWidth()
        {
            _editorWidthHoldTimer.Stop();

            if (_editorWithHeldWidth == null) return;

            _editorWithHeldWidth.ClearValue(FrameworkElement.WidthProperty);
            _editorWithHeldWidth.ClearValue(FrameworkElement.HorizontalAlignmentProperty);
            _editorWithHeldWidth = null;
        }

        private async void EnterExitCompactOverlayMode()
        {
            if (App.IsGameBarWidget) return;

            var viewMode = ApplicationView.GetForCurrentView().ViewMode;

            HoldEditorWidth();

            try
            {
                if (viewMode == ApplicationViewMode.Default)
                {
                    var compactOverlayViewModePreferences = ViewModePreferences.CreateDefault(ApplicationViewMode.Default);
                    compactOverlayViewModePreferences.CustomSize = new Size(1000, 1000);
                    var modeSwitched = await ApplicationView.GetForCurrentView()
                        .TryEnterViewModeAsync(ApplicationViewMode.CompactOverlay, compactOverlayViewModePreferences);
                    if (!modeSwitched)
                    {
                        LoggingService.LogError($"[{nameof(NotepadsMainPage)}] Failed to enter CompactOverlay view mode.");
                        AnalyticsService.TrackEvent("FailedToEnterCompactOverlayViewMode");
                    }
                }
                else if (viewMode == ApplicationViewMode.CompactOverlay)
                {
                    var modeSwitched = await ApplicationView.GetForCurrentView()
                        .TryEnterViewModeAsync(ApplicationViewMode.Default);
                    if (!modeSwitched)
                    {
                        LoggingService.LogError($"[{nameof(NotepadsMainPage)}] Failed to enter Default view mode.");
                        AnalyticsService.TrackEvent("FailedToEnterDefaultViewMode");
                    }
                }
            }
            finally
            {
                ApplyViewModeToLayout();
                RestartEditorWidthHoldTimer();
            }
        }

        private void EnterExitFullScreenMode()
        {
            if (App.IsGameBarWidget) return;

            if (ApplicationView.GetForCurrentView().IsFullScreenMode)
            {
                LoggingService.LogInfo($"[{nameof(NotepadsMainPage)}] Existing full screen view mode.", consoleOnly: true);
                ApplicationView.GetForCurrentView().ExitFullScreenMode();
            }
            else
            {
                if (ApplicationView.GetForCurrentView().TryEnterFullScreenMode())
                {
                    LoggingService.LogInfo($"[{nameof(NotepadsMainPage)}] Entered full screen view mode.", consoleOnly: true);
                    NotificationCenter.Instance.PostNotification(
                        _resourceLoader.GetString("TextEditor_NotificationMsg_ExitFullScreenHint"), 3000);
                }
                else
                {
                    LoggingService.LogError($"[{nameof(NotepadsMainPage)}] Failed to enter full screen view mode.");
                    AnalyticsService.TrackEvent("FailedToEnterFullScreenViewMode");
                }
            }
        }

        private void ExitCompactOverlayButton_OnClick(object sender, RoutedEventArgs e)
        {
            if (ApplicationView.GetForCurrentView().ViewMode == ApplicationViewMode.CompactOverlay)
            {
                EnterExitCompactOverlayMode();
            }
        }
    }
}