namespace Notepads.Controls.DiffViewer
{
    using Windows.Foundation;
    using Windows.UI;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Media;

    public sealed class DiffPalette
    {
        public DiffPalette(ElementTheme theme)
        {
            Theme = theme;

            if (theme == ElementTheme.Dark)
            {
                Text = CreateBrush(0xFF, 0xF0, 0xF0, 0xF0);
                LineNumber = CreateBrush(0xFF, 0x8C, 0x8C, 0x8C);
                Divider = CreateBrush(0x24, 0xFF, 0xFF, 0xFF);
                RemovedLine = CreateBrush(0x2E, 0xE5, 0x53, 0x4B);
                RemovedText = CreateBrush(0x85, 0xD0, 0x45, 0x3C);
                RemovedMark = CreateBrush(0xFF, 0xE0, 0x6C, 0x62);
                AddedLine = CreateBrush(0x2E, 0x1F, 0xA8, 0x8F);
                AddedText = CreateBrush(0x85, 0x17, 0x90, 0x7A);
                AddedMark = CreateBrush(0xFF, 0x3D, 0xB8, 0xA0);
                NoLine = CreateHatchBrush(Color.FromArgb(0x16, 0xFF, 0xFF, 0xFF));
                VisiblePart = CreateBrush(0x30, 0xFF, 0xFF, 0xFF);
            }
            else
            {
                Text = CreateBrush(0xFF, 0x1B, 0x1B, 0x1B);
                LineNumber = CreateBrush(0xFF, 0x6E, 0x6E, 0x6E);
                Divider = CreateBrush(0x24, 0x00, 0x00, 0x00);
                RemovedLine = CreateBrush(0x26, 0xE5, 0x53, 0x4B);
                RemovedText = CreateBrush(0x66, 0xF0, 0x7A, 0x6E);
                RemovedMark = CreateBrush(0xFF, 0xC8, 0x40, 0x2F);
                AddedLine = CreateBrush(0x26, 0x1F, 0xA8, 0x8F);
                AddedText = CreateBrush(0x66, 0x4F, 0xC4, 0xAE);
                AddedMark = CreateBrush(0xFF, 0x12, 0x80, 0x6C);
                NoLine = CreateHatchBrush(Color.FromArgb(0x1A, 0x00, 0x00, 0x00));
                VisiblePart = CreateBrush(0x28, 0x00, 0x00, 0x00);
            }
        }

        public ElementTheme Theme { get; }

        public Brush Text { get; }

        public Brush LineNumber { get; }

        public Brush Divider { get; }

        public Brush RemovedLine { get; }

        public Brush RemovedText { get; }

        public Brush RemovedMark { get; }

        public Brush AddedLine { get; }

        public Brush AddedText { get; }

        public Brush AddedMark { get; }

        public Brush NoLine { get; }

        public Brush VisiblePart { get; }

        private static Brush CreateBrush(byte a, byte r, byte g, byte b)
        {
            return new SolidColorBrush(Color.FromArgb(a, r, g, b));
        }

        private static Brush CreateHatchBrush(Color color)
        {
            var transparent = Color.FromArgb(0, color.R, color.G, color.B);

            return new LinearGradientBrush
            {
                MappingMode = BrushMappingMode.Absolute,
                SpreadMethod = GradientSpreadMethod.Repeat,
                StartPoint = new Point(0, 0),
                EndPoint = new Point(5, 5),
                GradientStops =
                {
                    new GradientStop { Color = transparent, Offset = 0 },
                    new GradientStop { Color = transparent, Offset = 0.7 },
                    new GradientStop { Color = color, Offset = 0.8 },
                    new GradientStop { Color = color, Offset = 0.9 },
                    new GradientStop { Color = transparent, Offset = 1 }
                }
            };
        }
    }
}
