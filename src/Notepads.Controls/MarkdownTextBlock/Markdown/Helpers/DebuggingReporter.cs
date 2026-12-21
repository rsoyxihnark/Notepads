// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System.Diagnostics;

    internal class DebuggingReporter
    {
        public static void ReportCriticalError(string errorText)
        {
            Debug.WriteLine(errorText);
            if (Debugger.IsAttached)
            {
                Debugger.Break();
            }
        }
    }
}