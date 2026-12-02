using System;
using Avalonia;

namespace SC880.Desktop
{
    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            foreach (string arg in args)
            {
                if (arg == "--3d" || arg == "/3d" || arg == "-3d")
                {
                    App.StartIn3D = true;
                    break;
                }
            }
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder BuildAvaloniaApp()
        {
            return AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .LogToTrace();
        }
    }
}
