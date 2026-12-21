// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Windows.Foundation;
    using Windows.UI.Xaml.Media;

    public class ImageResolvingEventArgs : EventArgs
    {
        private readonly IList<TaskCompletionSource<object>> _deferrals;

        internal ImageResolvingEventArgs(string url, string tooltip)
        {
            _deferrals = new List<TaskCompletionSource<object>>();
            Url = url;
            Tooltip = tooltip;
        }

        public string Url { get; }

        public string Tooltip { get; }

        public bool Handled { get; set; }

        public ImageSource Image { get; set; }

        public Deferral GetDeferral()
        {
            var task = new TaskCompletionSource<object>();
            _deferrals.Add(task);

            return new Deferral(() =>
            {
                task.SetResult(null);
            });
        }

        internal Task WaitForDeferrals()
        {
            return Task.WhenAll(_deferrals.Select(f => f.Task));
        }
    }
}