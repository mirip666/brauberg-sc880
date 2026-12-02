using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace SC880.Desktop
{
    public sealed class App : Application
    {
        internal static bool StartIn3D;

        public override void Initialize()
        {
            Name = "Brauberg SC-880";
            RequestedThemeVariant = ThemeVariant.Light;
            Styles.Add(new FluentTheme());
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.MainWindow = new CalculatorWindow(StartIn3D);
            }
            base.OnFrameworkInitializationCompleted();
        }
    }
}
