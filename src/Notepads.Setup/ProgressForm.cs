namespace Notepads.Setup
{
    using System;
    using System.Drawing;
    using System.Threading.Tasks;
    using System.Windows.Forms;

    internal sealed class ProgressForm : Form
    {
        private readonly Func<Task> _work;

        public ProgressForm(string title, string message, Func<Task> work)
        {
            _work = work;

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = title;
            Font = SystemFonts.MessageBoxFont;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ControlBox = false;
            ShowInTaskbar = true;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(380, 96);
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

            Controls.Add(new Label
            {
                Text = message,
                AutoSize = false,
                Location = new Point(16, 16),
                Size = new Size(348, 24),
            });

            Controls.Add(new ProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
                Location = new Point(16, 54),
                Size = new Size(348, 20),
            });
        }

        public Exception Error { get; private set; }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);

            try
            {
                await Task.Run(_work);
            }
            catch (Exception exception)
            {
                Error = exception;
            }

            Close();
        }
    }
}
