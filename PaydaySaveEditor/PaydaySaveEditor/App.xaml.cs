using System;
using System.IO;
using System.Windows;
using PD2.Services;

namespace PD2
{
	public partial class App : Application
	{
		public string? InitialFilePath { get; set; }

		protected override void OnStartup(StartupEventArgs e)
		{
			base.OnStartup(e);

			var settings = SettingsService.Load();
			ThemeService.ApplyTheme(settings.IsDarkTheme);

			var mainWindow = new MainWindow(InitialFilePath);
			MainWindow = mainWindow;
			mainWindow.Show();
		}
	}
}
