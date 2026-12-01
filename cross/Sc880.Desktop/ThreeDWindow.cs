using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;

namespace SC880.Desktop
{
    internal sealed class ThreeDWindow : Window
    {
        private readonly CalculatorView source;
        private readonly ThreeDView view;
        private DispatcherTimer topmostTimer;

        internal event Action ExitRequested;

        public ThreeDWindow(CalculatorView source)
        {
            this.source = source;

            Title = "BRAUBERG SC-880 \u00b7 3D";
            SystemDecorations = SystemDecorations.None;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = new SolidColorBrush(Color.FromRgb(10, 25, 45));
            Topmost = true;

            double h = 900;
            double w = 720;
            try
            {
                var screen = Screens.Primary;
                if (screen != null)
                {
                    double sh = screen.WorkingArea.Height / screen.Scaling;
                    double sw = screen.WorkingArea.Width / screen.Scaling;
                    h = Math.Min(840, sh - 80);
                    if (h < 560) h = Math.Max(420, sh - 20);
                    w = Math.Round(h * 0.8);
                    if (w > sw - 50)
                    {
                        w = Math.Max(360, sw - 50);
                        h = Math.Round(w / 0.8);
                    }
                }
            }
            catch
            {
            }
            Width = w;
            Height = h;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            view = new ThreeDView(source);
            Content = view;

            try
            {
                Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://BraubergSC880/Assets/icon-256.png")));
            }
            catch
            {
            }

            view.ReturnRequested += Close;
            view.CloseRequested += delegate
            {
                if (ExitRequested != null)
                {
                    ExitRequested();
                }
                else
                {
                    Close();
                }
            };

            KeyDown += async delegate(object sender, KeyEventArgs e)
            {
                if (Topmost) Topmost = false;
                if (e.Key == Key.Escape || e.Key == Key.F4)
                {
                    Close();
                    e.Handled = true;
                    return;
                }
                await source.ProcessKeyAsync(e);
            };

            Opened += delegate
            {
                try
                {
                    var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
                    if (screen != null)
                    {
                        PixelRect area = screen.WorkingArea;
                        double scaling = RenderScaling > 0 ? RenderScaling : screen.Scaling;
                        int pw = (int)Math.Round(Bounds.Width * scaling);
                        int ph = (int)Math.Round(Bounds.Height * scaling);
                        int px = area.X + Math.Max(0, (area.Width - pw) / 2);
                        int py = area.Y + Math.Max(0, (area.Height - ph) / 2);
                        Position = new PixelPoint(px, py);
                    }
                }
                catch
                {
                }

                try
                {
                    view.Focus();
                }
                catch
                {
                }

                topmostTimer = new DispatcherTimer();
                topmostTimer.Interval = TimeSpan.FromMilliseconds(700);
                topmostTimer.Tick += delegate
                {
                    topmostTimer.Stop();
                    Topmost = false;
                };
                topmostTimer.Start();
            };

            Closed += delegate
            {
                if (topmostTimer != null) topmostTimer.Stop();
                view.SetActive(false);
            };
        }

        internal void SetActive()
        {
            view.SetActive(true);
            Activate();
            try
            {
                view.Focus();
            }
            catch
            {
            }
        }
    }
}
