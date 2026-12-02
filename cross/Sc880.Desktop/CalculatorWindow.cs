using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;

namespace SC880.Desktop
{
    public sealed class CalculatorWindow : Window
    {
        private readonly CalculatorView view;
        private ThreeDWindow threeD;
        private bool exiting;
        private bool startIn3D;

        public CalculatorWindow()
            : this(false)
        {
        }

        public CalculatorWindow(bool startIn3D)
        {
            this.startIn3D = startIn3D;
            Title = "BRAUBERG SC-880";
            CanResize = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = new SolidColorBrush(Palette.FormBack);

            view = new CalculatorView();
            Content = view;
            view.ThreeDRequested += OpenThreeD;

            try
            {
                Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://BraubergSC880/Assets/icon-256.png")));
            }
            catch
            {
                try
                {
                    Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://BraubergSC880/Assets/icon.ico")));
                }
                catch
                {
                }
            }

            KeyDown += async delegate(object sender, KeyEventArgs e)
            {
                await view.ProcessKeyAsync(e);
            };

            Opened += delegate
            {
                if (startIn3D)
                {
                    startIn3D = false;
                    Dispatcher.UIThread.Post(delegate { OpenThreeD(); }, DispatcherPriority.Background);
                    return;
                }
                view.Focus();
            };

            Closed += delegate
            {
                exiting = true;
                if (threeD != null)
                {
                    ThreeDWindow open = threeD;
                    threeD = null;
                    try
                    {
                        open.Close();
                    }
                    catch
                    {
                    }
                }
            };
        }

        private void OpenThreeD()
        {
            if (threeD != null)
            {
                threeD.SetActive();
                return;
            }

            ThreeDWindow window = new ThreeDWindow(view);
            threeD = window;
            window.ExitRequested += delegate
            {
                exiting = true;
                Close();
            };
            window.Closed += delegate
            {
                if (threeD == window) threeD = null;
                view.SetDialogOwner(null);
                if (exiting) return;
                try
                {
                    Show();
                    Activate();
                    view.Focus();
                }
                catch
                {
                }
            };
            view.SetDialogOwner(window);
            Hide();
            window.Show();
            window.SetActive();
        }
    }
}
