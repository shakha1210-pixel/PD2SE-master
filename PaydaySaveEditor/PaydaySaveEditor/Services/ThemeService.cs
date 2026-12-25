using System;
using System.Linq;
using System.Windows;
using PD2.Interop;

namespace PD2.Services
{
	public static class ThemeService
	{
		public static bool IsDark { get; private set; } = true;

		public static void ApplyTheme(bool isDark, Window? window = null)
		{
			IsDark = isDark;
			var app = Application.Current;
			if (app == null) return;

			string fileName = isDark ? "DarkTheme.xaml" : "LightTheme.xaml";
			var uri = new Uri($"pack://application:,,,/PD2SE;component/Themes/{fileName}", UriKind.Absolute);
			var newDict = new ResourceDictionary { Source = uri };

			var existingThemes = app.Resources.MergedDictionaries
				.Where(d => d.Source != null &&
				            (d.Source.OriginalString.EndsWith("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
				             d.Source.OriginalString.EndsWith("LightTheme.xaml", StringComparison.OrdinalIgnoreCase)))
				.ToList();

			foreach (var oldDict in existingThemes)
			{
				app.Resources.MergedDictionaries.Remove(oldDict);
			}

			app.Resources.MergedDictionaries.Insert(0, newDict);

			if (window != null)
			{
				WindowGlass.UpdateTheme(window, isDark);
			}
		}
	}
}
