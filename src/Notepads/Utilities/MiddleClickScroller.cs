namespace Notepads.Utilities
{
    using System;
    using Windows.Devices.Input;
    using Windows.Foundation;
    using Windows.UI.Core;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls;
    using Windows.UI.Xaml.Input;

    public sealed class MiddleClickScroller : IDisposable
    {
        private const double StillDistance = 16;
        private const double SpeedPerPixel = 0.12;
        private const double MaxSpeed = 120;
        private const uint FirstCursorId = 101;

        private static readonly TimeSpan MinTimeBetweenStopAndStart = TimeSpan.FromMilliseconds(150);

        private readonly ScrollViewer _scrollViewer;
        private readonly PointerEventHandler _pointerPressedHandler;
        private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };

        private CoreWindow _coreWindow;
        private Point _startPosition;
        private bool _isScrollingWithoutButton;
        private uint _cursorId;
        private DateTimeOffset _stopTime = DateTimeOffset.MinValue;

        public MiddleClickScroller(ScrollViewer scrollViewer)
        {
            _scrollViewer = scrollViewer;
            _pointerPressedHandler = ScrollViewer_OnPointerPressed;
            _scrollViewer.AddHandler(UIElement.PointerPressedEvent, _pointerPressedHandler, true);
            _scrollViewer.Unloaded += ScrollViewer_OnUnloaded;
            _timer.Tick += Timer_OnTick;
        }

        public bool IsScrolling => _coreWindow != null;

        public void Dispose()
        {
            Stop();
            _scrollViewer.RemoveHandler(UIElement.PointerPressedEvent, _pointerPressedHandler);
            _scrollViewer.Unloaded -= ScrollViewer_OnUnloaded;
            _timer.Tick -= Timer_OnTick;
        }

        private void ScrollViewer_OnPointerPressed(object sender, PointerRoutedEventArgs e)
        {
            if (_coreWindow != null || DateTimeOffset.UtcNow - _stopTime < MinTimeBetweenStopAndStart) return;
            if (e.Pointer.PointerDeviceType != PointerDeviceType.Mouse || !e.GetCurrentPoint(_scrollViewer).Properties.IsMiddleButtonPressed) return;
            if (_scrollViewer.ScrollableHeight <= 0 && _scrollViewer.ScrollableWidth <= 0) return;

            Start();
        }

        private void Start()
        {
            _coreWindow = Window.Current.CoreWindow;
            _startPosition = _coreWindow.PointerPosition;
            _isScrollingWithoutButton = false;
            _cursorId = 0;

            _coreWindow.PointerReleased += CoreWindow_OnPointerReleased;
            _coreWindow.PointerWheelChanged += CoreWindow_OnPointerPressed;
            _coreWindow.KeyDown += CoreWindow_OnKeyDown;
            _coreWindow.Activated += CoreWindow_OnActivated;

            ShowCursor(0, 0);
            _timer.Start();
        }

        private void Stop()
        {
            if (_coreWindow == null) return;

            _timer.Stop();

            _coreWindow.PointerReleased -= CoreWindow_OnPointerReleased;
            _coreWindow.PointerPressed -= CoreWindow_OnPointerPressed;
            _coreWindow.PointerWheelChanged -= CoreWindow_OnPointerPressed;
            _coreWindow.KeyDown -= CoreWindow_OnKeyDown;
            _coreWindow.Activated -= CoreWindow_OnActivated;
            _coreWindow.PointerCursor = new CoreCursor(CoreCursorType.Arrow, 0);
            _coreWindow = null;
            _stopTime = DateTimeOffset.UtcNow;
        }

        private void Timer_OnTick(object sender, object e)
        {
            if (_coreWindow == null) return;

            var position = _coreWindow.PointerPosition;
            var horizontalSpeed = _scrollViewer.ScrollableWidth > 0 ? GetSpeed(position.X - _startPosition.X) : 0;
            var verticalSpeed = _scrollViewer.ScrollableHeight > 0 ? GetSpeed(position.Y - _startPosition.Y) : 0;

            ShowCursor(horizontalSpeed, verticalSpeed);

            if (horizontalSpeed == 0 && verticalSpeed == 0) return;

            _scrollViewer.ChangeView(_scrollViewer.HorizontalOffset + horizontalSpeed, _scrollViewer.VerticalOffset + verticalSpeed, null, true);
        }

        private static double GetSpeed(double distance)
        {
            if (Math.Abs(distance) <= StillDistance) return 0;
            var speed = Math.Min((Math.Abs(distance) - StillDistance) * SpeedPerPixel, MaxSpeed);
            return distance < 0 ? -speed : speed;
        }

        private void ShowCursor(double horizontalSpeed, double verticalSpeed)
        {
            var cursorId = GetCursorId(Math.Sign(horizontalSpeed), Math.Sign(verticalSpeed));

            if (cursorId == _cursorId) return;

            _cursorId = cursorId;

            try
            {
                _coreWindow.PointerCursor = new CoreCursor(CoreCursorType.Custom, cursorId);
            }
            catch (Exception)
            {
                _coreWindow.PointerCursor = new CoreCursor(CoreCursorType.SizeAll, 0);
            }
        }

        private static uint GetCursorId(int horizontalDirection, int verticalDirection)
        {
            if (horizontalDirection == 0 && verticalDirection == 0) return FirstCursorId;
            if (horizontalDirection == 0) return verticalDirection < 0 ? FirstCursorId + 1 : FirstCursorId + 5;
            if (horizontalDirection > 0) return (uint)(FirstCursorId + 3 + verticalDirection);
            return (uint)(FirstCursorId + 7 - verticalDirection);
        }

        private void CoreWindow_OnPointerReleased(CoreWindow sender, PointerEventArgs args)
        {
            if (_isScrollingWithoutButton) return;

            var position = sender.PointerPosition;
            var hasMoved = Math.Abs(position.X - _startPosition.X) > StillDistance || Math.Abs(position.Y - _startPosition.Y) > StillDistance;

            if (hasMoved)
            {
                Stop();
                return;
            }

            _isScrollingWithoutButton = true;
            sender.PointerPressed += CoreWindow_OnPointerPressed;
        }

        private void CoreWindow_OnPointerPressed(CoreWindow sender, PointerEventArgs args)
        {
            Stop();
        }

        private void CoreWindow_OnKeyDown(CoreWindow sender, KeyEventArgs args)
        {
            Stop();
        }

        private void CoreWindow_OnActivated(CoreWindow sender, WindowActivatedEventArgs args)
        {
            if (args.WindowActivationState == CoreWindowActivationState.Deactivated) Stop();
        }

        private void ScrollViewer_OnUnloaded(object sender, RoutedEventArgs e)
        {
            Stop();
        }
    }
}
