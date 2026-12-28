namespace Notepads.Controls
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public static class SetsWidthCalculator
    {
        public static double[] GetWidths(IList<double> contentWidths, double availableWidth, double minWidth, double preferredWidth, double maxWidth)
        {
            var neededWidths = contentWidths.Select(width => Math.Max(minWidth, Math.Min(width, maxWidth))).ToArray();
            var neededWidth = neededWidths.Sum();

            if (neededWidth >= availableWidth)
            {
                var highestWidth = FindLevel(level => neededWidths.Sum(width => Math.Min(width, level)), availableWidth, maxWidth);
                return neededWidths.Select(width => Math.Max(minWidth, Math.Min(width, highestWidth))).ToArray();
            }

            var lowestWidth = FindLevel(level => neededWidths.Sum(width => Math.Max(width, level)), availableWidth, preferredWidth);
            return neededWidths.Select(width => Math.Max(width, lowestWidth)).ToArray();
        }

        private static double FindLevel(Func<double, double> getTotalWidth, double availableWidth, double highestLevel)
        {
            if (getTotalWidth(highestLevel) <= availableWidth) return highestLevel;

            var low = 0.0;
            var high = highestLevel;

            for (var i = 0; i < 40; i++)
            {
                var middle = (low + high) / 2;

                if (getTotalWidth(middle) <= availableWidth)
                {
                    low = middle;
                }
                else
                {
                    high = middle;
                }
            }

            return low;
        }
    }
}
