namespace Notepads.Controls.GoTo
{
    using System;

    public sealed class GoToEventArgs : EventArgs
    {
        public GoToEventArgs(string searchLine)
        {
            SearchLine = searchLine;
        }

        public string SearchLine { get; }
    }
}