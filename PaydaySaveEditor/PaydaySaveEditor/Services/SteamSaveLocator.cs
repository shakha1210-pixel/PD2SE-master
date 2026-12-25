using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace PD2.Services
{
	public record DiscoveredSaveFile(string FullPath, string DisplayName, string SteamAccountId, long SizeBytes, DateTime ModifiedUtc);

	public static class SteamSaveLocator
	{
		private const string Payday2AppId = "218620";

		public static List<DiscoveredSaveFile> FindLocalSaves()
		{
			var results = new List<DiscoveredSaveFile>();
			var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			foreach (string steamRoot in GetSteamCandidateRoots())
			{
				string userdataDir = Path.Combine(steamRoot, "userdata");
				if (!Directory.Exists(userdataDir)) continue;

				try
				{
					foreach (string accountDir in Directory.GetDirectories(userdataDir))
					{
						string remoteDir = Path.Combine(accountDir, Payday2AppId, "remote");
						if (!Directory.Exists(remoteDir)) continue;

						string accountId = Path.GetFileName(accountDir);
						foreach (string savFile in Directory.GetFiles(remoteDir, "*.sav"))
						{
							if (!seenPaths.Add(savFile)) continue;
							var fi = new FileInfo(savFile);
							results.Add(new DiscoveredSaveFile(
								savFile,
								fi.Name,
								accountId,
								fi.Length,
								fi.LastWriteTimeUtc));
						}
					}
				}
				catch
				{
					// Skip inaccessible Steam folders
				}
			}

			results.Sort((a, b) => b.ModifiedUtc.CompareTo(a.ModifiedUtc));
			return results;
		}

		private static IEnumerable<string> GetSteamCandidateRoots()
		{
			var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			try
			{
				if (OperatingSystem.IsWindows())
				{
					using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
					if (key?.GetValue("SteamPath") is string regPath && !string.IsNullOrWhiteSpace(regPath))
					{
						candidates.Add(regPath.Replace('/', '\\'));
					}
				}
			}
			catch { }

			string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
			string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
			if (!string.IsNullOrEmpty(pf86)) candidates.Add(Path.Combine(pf86, "Steam"));
			if (!string.IsNullOrEmpty(pf)) candidates.Add(Path.Combine(pf, "Steam"));

			return candidates;
		}
	}
}
