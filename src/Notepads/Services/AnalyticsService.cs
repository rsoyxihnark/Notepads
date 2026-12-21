namespace Notepads.Services
{
    using System;
    using System.Collections.Generic;

    public static class AnalyticsService
    {
        public static void TrackEvent(string eventName, IDictionary<string, string> properties = null)
        {
        }

        public static void TrackError(Exception exception, IDictionary<string, string> properties = null)
        {
        }
    }
}
