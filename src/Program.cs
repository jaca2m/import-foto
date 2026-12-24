using System;
using System.Reflection;
using System.Windows;

[assembly: AssemblyTitle(VideoImporter.AppInfo.Name)]
[assembly: AssemblyVersion(VideoImporter.AppInfo.AssemblyVersion)]
[assembly: AssemblyFileVersion(VideoImporter.AppInfo.AssemblyVersion)]

namespace VideoImporter
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            Application app = new Application();
            ThemeManager.ApplyTheme(false);
            MainWindow window = new MainWindow();
            app.Run(window);
        }
    }
}
