// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Helpers
{
    using System;
    using System.Threading.Tasks;
    using Windows.Foundation.Metadata;
    using Windows.System;
    using Windows.UI.ViewManagement;
    using Windows.UI.Xaml;

    public delegate void ThemeChangedEvent(ThemeListener sender);

    [AllowForWeb]
    public sealed class ThemeListener : IDisposable
    {
        public string CurrentThemeName => CurrentTheme.ToString();

        public ApplicationTheme CurrentTheme { get; set; }

        public bool IsHighContrast { get; set; }

        public DispatcherQueue DispatcherQueue { get; set; }

        public event ThemeChangedEvent ThemeChanged;

        private readonly AccessibilitySettings _accessible = new AccessibilitySettings();
        private readonly UISettings _settings = new UISettings();

        public ThemeListener(DispatcherQueue dispatcherQueue = null)
        {
            CurrentTheme = Application.Current.RequestedTheme;
            IsHighContrast = _accessible.HighContrast;

            DispatcherQueue = dispatcherQueue ?? DispatcherQueue.GetForCurrentThread();

            _accessible.HighContrastChanged += Accessible_HighContrastChanged;
            _settings.ColorValuesChanged += Settings_ColorValuesChanged;

            if (Window.Current != null)
            {
                Window.Current.CoreWindow.Activated += CoreWindow_Activated;
            }
        }

        private async void Accessible_HighContrastChanged(AccessibilitySettings sender, object args)
        {
            await DispatcherQueue.ExecuteOnUIThreadAsync(UpdateProperties, DispatcherQueuePriority.Normal);
        }

        private async void Settings_ColorValuesChanged(UISettings sender, object args)
        {
            await OnColorValuesChanged();
        }

        internal Task OnColorValuesChanged()
        {
            return DispatcherQueue.ExecuteOnUIThreadAsync(
                () =>
                {
                    if (CurrentTheme != Application.Current.RequestedTheme ||
                        IsHighContrast != _accessible.HighContrast)
                    {
                        UpdateProperties();
                    }
                }, DispatcherQueuePriority.Normal);
        }

        private void CoreWindow_Activated(Windows.UI.Core.CoreWindow sender, Windows.UI.Core.WindowActivatedEventArgs args)
        {
            if (CurrentTheme != Application.Current.RequestedTheme ||
                IsHighContrast != _accessible.HighContrast)
            {
                UpdateProperties();
            }
        }

        private void UpdateProperties()
        {
            if (_accessible.HighContrast && _accessible.HighContrastScheme.IndexOf("white", StringComparison.OrdinalIgnoreCase) != -1)
            {
                IsHighContrast = false;
                CurrentTheme = ApplicationTheme.Light;
            }
            else
            {
                IsHighContrast = _accessible.HighContrast;
                CurrentTheme = Application.Current.RequestedTheme;
            }

            ThemeChanged?.Invoke(this);
        }

        public void Dispose()
        {
            _accessible.HighContrastChanged -= Accessible_HighContrastChanged;
            _settings.ColorValuesChanged -= Settings_ColorValuesChanged;
            if (Window.Current != null)
            {
                Window.Current.CoreWindow.Activated -= CoreWindow_Activated;
            }
        }
    }
}