// Start of the program. "--game <folder>" is passed on when the installer restarts itself as administrator.
using System;
using System.Reflection;
using System.Windows;
using ModInstaller.Core;

namespace ModInstaller
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DispatcherUnhandledException += (s, x) => { MessageBox.Show(x.Exception.Message, "Jump Space Mod Installer", MessageBoxButton.OK, MessageBoxImage.Error); x.Handled = true; if (MainWindow == null || !MainWindow.IsVisible) Shutdown(1); };
            int at = Array.IndexOf(e.Args, "--game");
            var game = at >= 0 && at + 1 < e.Args.Length && GameFinder.IsGame(e.Args[at + 1]) ? e.Args[at + 1] : GameFinder.Find();
            MainWindow = new MainWindow(new Setup(Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip")) { Game = game });
            MainWindow.Show();
        }
    }
}
