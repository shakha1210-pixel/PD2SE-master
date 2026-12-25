using System;
using System.IO;
using System.Text.Json;

namespace PD2.Services
{
	public class AppSettings
	{
		public bool IsDarkTheme { get; set; } = true;
		public string Language { get; set; } = "uz";
		public bool CreateBackup { get; set; } = true;
		public bool EncryptOnSave { get; set; } = true;
		public string? LastDirectory { get; set; }
	}

	public static class SettingsService
	{
		private static readonly string SettingsDir = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			"PD2SE");

		private static readonly string SettingsFile = Path.Combine(SettingsDir, "settings.json");

		public static AppSettings Load()
		{
			try
			{
				if (File.Exists(SettingsFile))
				{
					string json = File.ReadAllText(SettingsFile);
					return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
				}
			}
			catch
			{
				// Fall back to defaults if settings file is unreadable
			}
			return new AppSettings();
		}

		public static void Save(AppSettings settings)
		{
			try
			{
				Directory.CreateDirectory(SettingsDir);
				string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
				File.WriteAllText(SettingsFile, json);
			}
			catch
			{
				// Non-fatal if user data directory is read-only
			}
		}
	}
}
