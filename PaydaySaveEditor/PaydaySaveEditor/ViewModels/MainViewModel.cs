using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using Microsoft.Win32;
using PD2.GameSave;
using PD2.Services;

namespace PD2.ViewModels
{
	public class MainViewModel : INotifyPropertyChanged
	{
		private SaveFile? currentSave;
		private SaveTreeNodeViewModel? selectedNode;
		private string activePage = "Overview";
		private string searchQuery = string.Empty;
		private string typeFilter = "ALL";
		private bool hasUnsavedChanges;
		private bool isDarkTheme;
		private string currentLanguage;
		private bool createBackup;
		private bool encryptOnSave;
		private string inspectorEditText = string.Empty;
		private string inspectorTypeCode = "STR";
		private string newEntryKey = string.Empty;
		private string newEntryValue = string.Empty;
		private string newEntryType = "STR";
		private string toastMessage = string.Empty;
		private string toastKind = "Info";
		private bool isToastVisible;
		private int totalNodesCount;
		private int searchMatchCount;
		private CancellationTokenSource? toastCts;

		private static readonly (string Manager, string[] Keys, string Hint)[] KnownQuickManagers =
		{
			("MoneyManager", new[] { "total", "offshore", "spendable", "total_collected", "total_spent" }, "Economy"),
			("ExperienceManager", new[] { "total", "xp_gained", "level", "rank" }, "Progression"),
			("SkillTreeManager", new[] { "points", "specializations" }, "Skill Points"),
			("InfamyManager", new[] { "points", "rank" }, "Infamy"),
			("CustomSafehouseManager", new[] { "total", "coins" }, "Safehouse")
		};

		public LocalizationService Loc => LocalizationService.Instance;

		public ObservableCollection<SaveTreeNodeViewModel> TreeRoots { get; } = new();
		public ObservableCollection<QuickStatViewModel> QuickStats { get; } = new();
		public ObservableCollection<RootSectionCardViewModel> RootSections { get; } = new();
		public ObservableCollection<DiscoveredSaveFile> DiscoveredSteamSaves { get; } = new();

		public string[] AvailableScalarTypes { get; } = { "STR", "ENC", "FLT", "INT16", "BYTE", "BOOL", "NULL" };
		public string[] AvailableAddTypes { get; } = { "STR", "ENC", "FLT", "INT16", "BYTE", "BOOL", "DICT", "NULL" };

		public event PropertyChangedEventHandler? PropertyChanged;
		public event Action<string>? PageNavigated;
		public event Action? SaveFileLoaded;
		public event Action<bool>? ThemeChanged;

		public MainViewModel()
		{
			var settings = SettingsService.Load();
			isDarkTheme = settings.IsDarkTheme;
			currentLanguage = settings.Language == "en" ? "en" : "uz";
			createBackup = settings.CreateBackup;
			encryptOnSave = settings.EncryptOnSave;

			Loc.CurrentLanguage = currentLanguage;
		}

		public bool HasFile => currentSave != null;
		public bool NoFile => currentSave == null;

		public string FileNameDisplay => currentSave != null
			? Path.GetFileName(currentSave.FilePath)
			: Loc["StatusNoFile"];

		public string FilePathDisplay => currentSave?.FilePath ?? string.Empty;

		public string FileEncryptionBadge => currentSave == null
			? Loc["StatusNoFile"]
			: (currentSave.WasEncryptedOnLoad ? Loc["StatusEncrypted"] : Loc["StatusDecrypted"]);

		public bool IsLoadedEncrypted => currentSave?.WasEncryptedOnLoad ?? false;
		public int SaveVersion => currentSave?.SaveVersion ?? 0;
		public string FileSizeDisplay => currentSave != null ? FormatBytes(currentSave.OriginalFileBytes) : "-";
		public int TotalNodesCount => totalNodesCount;
		public int RootSectionCount => currentSave?.GameData.Count ?? 0;
		public bool HasQuickStats => QuickStats.Count > 0;
		public bool NoQuickStats => HasFile && QuickStats.Count == 0;
		public bool IsHeaderValid => currentSave?.IsHeaderChecksumValid ?? false;
		public bool IsGameDataValid => currentSave?.IsGameDataChecksumValid ?? false;
		public bool IsFooterValid => currentSave?.IsFooterChecksumValid ?? false;
		public bool IsMasterHashValid => currentSave?.IsMasterHashValid ?? false;

		public string ActivePage
		{
			get => activePage;
			set
			{
				if (activePage == value) return;
				activePage = value;
				OnPropertyChanged();
				PageNavigated?.Invoke(value);
			}
		}

		public bool IsDarkTheme
		{
			get => isDarkTheme;
			set
			{
				if (isDarkTheme == value) return;
				isDarkTheme = value;
				OnPropertyChanged();
				OnPropertyChanged(nameof(IsLightTheme));
				SaveSettings();
				ThemeChanged?.Invoke(value);
			}
		}

		public bool IsLightTheme
		{
			get => !isDarkTheme;
			set => IsDarkTheme = !value;
		}

		public string CurrentLanguage
		{
			get => currentLanguage;
			set
			{
				string norm = value == "en" ? "en" : "uz";
				if (currentLanguage == norm) return;
				currentLanguage = norm;
				Loc.CurrentLanguage = norm;
				OnPropertyChanged();
				OnPropertyChanged(nameof(IsUzbek));
				OnPropertyChanged(nameof(IsEnglish));
				OnPropertyChanged(nameof(FileNameDisplay));
				OnPropertyChanged(nameof(FileEncryptionBadge));
				SaveSettings();
			}
		}

		public bool IsUzbek
		{
			get => currentLanguage == "uz";
			set { if (value) CurrentLanguage = "uz"; }
		}

		public bool IsEnglish
		{
			get => currentLanguage == "en";
			set { if (value) CurrentLanguage = "en"; }
		}

		public bool CreateBackup
		{
			get => createBackup;
			set
			{
				if (createBackup == value) return;
				createBackup = value;
				OnPropertyChanged();
				SaveSettings();
			}
		}

		public bool EncryptOnSave
		{
			get => encryptOnSave;
			set
			{
				if (encryptOnSave == value) return;
				encryptOnSave = value;
				OnPropertyChanged();
				SaveSettings();
			}
		}

		public bool HasUnsavedChanges
		{
			get => hasUnsavedChanges;
			set
			{
				if (hasUnsavedChanges == value) return;
				hasUnsavedChanges = value;
				OnPropertyChanged();
			}
		}

		public string SearchQuery
		{
			get => searchQuery;
			set
			{
				if (searchQuery == value) return;
				searchQuery = value ?? string.Empty;
				OnPropertyChanged();
				RebuildTreeView();
			}
		}

		public string TypeFilter
		{
			get => typeFilter;
			set
			{
				if (typeFilter == value) return;
				typeFilter = value ?? "ALL";
				OnPropertyChanged();
				RebuildTreeView();
			}
		}

		public int SearchMatchCount
		{
			get => searchMatchCount;
			private set
			{
				searchMatchCount = value;
				OnPropertyChanged();
				OnPropertyChanged(nameof(HasSearchResultsBadge));
			}
		}

		public bool HasSearchResultsBadge => !string.IsNullOrWhiteSpace(SearchQuery) || TypeFilter != "ALL";

		public SaveTreeNodeViewModel? SelectedNode
		{
			get => selectedNode;
			set
			{
				if (selectedNode == value) return;
				selectedNode = value;
				OnPropertyChanged();
				OnPropertyChanged(nameof(HasSelectedNode));
				OnPropertyChanged(nameof(NoSelectedNode));

				if (value != null)
				{
					InspectorEditText = value.EditableText;
					InspectorTypeCode = value.IsDictionary ? "STR" : value.TypeCode;
				}
			}
		}

		public bool HasSelectedNode => SelectedNode != null && !SelectedNode.IsPlaceholder;
		public bool NoSelectedNode => !HasSelectedNode;

		public string InspectorEditText
		{
			get => inspectorEditText;
			set
			{
				if (inspectorEditText == value) return;
				inspectorEditText = value;
				OnPropertyChanged();
			}
		}

		public string InspectorTypeCode
		{
			get => inspectorTypeCode;
			set
			{
				if (inspectorTypeCode == value) return;
				inspectorTypeCode = value;
				OnPropertyChanged();
			}
		}

		public string NewEntryKey
		{
			get => newEntryKey;
			set { newEntryKey = value; OnPropertyChanged(); }
		}

		public string NewEntryValue
		{
			get => newEntryValue;
			set { newEntryValue = value; OnPropertyChanged(); }
		}

		public string NewEntryType
		{
			get => newEntryType;
			set { newEntryType = value; OnPropertyChanged(); }
		}

		public string ToastMessage
		{
			get => toastMessage;
			private set { toastMessage = value; OnPropertyChanged(); }
		}

		public string ToastKind
		{
			get => toastKind;
			private set { toastKind = value; OnPropertyChanged(); }
		}

		public bool IsToastVisible
		{
			get => isToastVisible;
			private set { isToastVisible = value; OnPropertyChanged(); }
		}

		public void BrowseAndOpenFile()
		{
			var settings = SettingsService.Load();
			var dlg = new OpenFileDialog
			{
				Title = Loc["OpenFile"],
				Filter = "PAYDAY 2 Save (*.sav)|*.sav|All Files (*.*)|*.*",
				InitialDirectory = Directory.Exists(settings.LastDirectory) ? settings.LastDirectory : string.Empty
			};

			if (dlg.ShowDialog() == true)
			{
				LoadSaveFile(dlg.FileName);
			}
		}

		public void LoadSaveFile(string path)
		{
			try
			{
				var loaded = new SaveFile(path);
				currentSave = loaded;
				HasUnsavedChanges = false;
				SelectedNode = null;
				totalNodesCount = GameData.CountNodes(loaded.GameData);

				var settings = SettingsService.Load();
				settings.LastDirectory = Path.GetDirectoryName(path);
				SettingsService.Save(settings);

				BuildRootSectionCards();
				ScanQuickManagers();
				RebuildTreeView();

				NotifyFileStateChanged();
				SaveFileLoaded?.Invoke();
				ShowToast($"{Loc["ToastOpened"]}: {Path.GetFileName(path)}", "Success");
			}
			catch (Exception ex)
			{
				ShowToast($"{Loc["ErrOpenFailed"]}: {ex.Message}", "Error");
			}
		}

		public void CloseCurrentFile()
		{
			currentSave = null;
			SelectedNode = null;
			TreeRoots.Clear();
			QuickStats.Clear();
			RootSections.Clear();
			HasUnsavedChanges = false;
			totalNodesCount = 0;
			NotifyFileStateChanged();
		}

		public void FindAndLoadSteamSaves()
		{
			var found = SteamSaveLocator.FindLocalSaves();
			DiscoveredSteamSaves.Clear();
			foreach (var item in found)
			{
				DiscoveredSteamSaves.Add(item);
			}

			if (found.Count == 0)
			{
				ShowToast(Loc["ToastNoSteamSave"], "Warning");
				return;
			}

			// Prefer save098.sav if present, otherwise load newest
			var preferred = found.FirstOrDefault(f => f.DisplayName.Equals("save098.sav", StringComparison.OrdinalIgnoreCase)) ?? found[0];
			LoadSaveFile(preferred.FullPath);
			ShowToast($"{Loc["ToastSteamFound"]} ({preferred.DisplayName})", "Success");
		}

		public void SaveCurrentFile()
		{
			if (currentSave == null) return;
			WriteSaveToPath(currentSave.FilePath, EncryptOnSave, CreateBackup);
		}

		public void SaveCurrentFileAs()
		{
			if (currentSave == null) return;
			var dlg = new SaveFileDialog
			{
				Title = Loc["SaveAs"],
				Filter = "PAYDAY 2 Save (*.sav)|*.sav|All Files (*.*)|*.*",
				FileName = Path.GetFileName(currentSave.FilePath),
				InitialDirectory = Path.GetDirectoryName(currentSave.FilePath) ?? string.Empty
			};

			if (dlg.ShowDialog() == true)
			{
				WriteSaveToPath(dlg.FileName, EncryptOnSave, CreateBackup);
			}
		}

		public void ExportDecryptedSave()
		{
			if (currentSave == null) return;
			string baseName = Path.GetFileNameWithoutExtension(currentSave.FilePath);
			var dlg = new SaveFileDialog
			{
				Title = Loc["BtnDecryptSave"],
				Filter = "Decrypted Save (*.sav)|*.sav|All Files (*.*)|*.*",
				FileName = $"{baseName}_decrypted.sav",
				InitialDirectory = Path.GetDirectoryName(currentSave.FilePath) ?? string.Empty
			};

			if (dlg.ShowDialog() == true)
			{
				WriteSaveToPath(dlg.FileName, encrypt: false, backupIfExists: CreateBackup, updateActivePath: false);
			}
		}

		public void ExportEncryptedSave()
		{
			if (currentSave == null) return;
			string baseName = Path.GetFileNameWithoutExtension(currentSave.FilePath);
			var dlg = new SaveFileDialog
			{
				Title = Loc["BtnEncryptSave"],
				Filter = "PAYDAY 2 Save (*.sav)|*.sav|All Files (*.*)|*.*",
				FileName = $"{baseName}_encrypted.sav",
				InitialDirectory = Path.GetDirectoryName(currentSave.FilePath) ?? string.Empty
			};

			if (dlg.ShowDialog() == true)
			{
				WriteSaveToPath(dlg.FileName, encrypt: true, backupIfExists: CreateBackup, updateActivePath: false);
			}
		}

		public void ExportJsonSnapshot()
		{
			if (currentSave == null) return;
			string baseName = Path.GetFileNameWithoutExtension(currentSave.FilePath);
			var dlg = new SaveFileDialog
			{
				Title = Loc["BtnExportJson"],
				Filter = "JSON File (*.json)|*.json",
				FileName = $"{baseName}.json",
				InitialDirectory = Path.GetDirectoryName(currentSave.FilePath) ?? string.Empty
			};

			if (dlg.ShowDialog() == true)
			{
				try
				{
					string json = GameData.ExportJson(currentSave.GameData);
					File.WriteAllText(dlg.FileName, json);
					ShowToast($"{Loc["ToastJsonExported"]}: {Path.GetFileName(dlg.FileName)}", "Success");
				}
				catch (Exception ex)
				{
					ShowToast(ex.Message, "Error");
				}
			}
		}

		public void ApplySelectedNodeValue()
		{
			if (SelectedNode == null || SelectedNode.IsDictionary) return;

			var (ok, errKey) = SelectedNode.UpdateValue(InspectorEditText, InspectorTypeCode);
			if (!ok)
			{
				ShowToast(Loc[errKey ?? "ErrInvalidValue"], "Error");
				return;
			}

			HasUnsavedChanges = true;
			ScanQuickManagers();
			ShowToast(Loc["ToastUpdated"], "Success");
		}

		public void ToggleSelectedStringEncoding()
		{
			if (SelectedNode == null || !SelectedNode.IsStringLike) return;

			var (ok, errKey) = SelectedNode.ToggleStringEncoding();
			if (!ok)
			{
				ShowToast(Loc[errKey ?? "ErrInvalidValue"], "Error");
				return;
			}

			InspectorTypeCode = SelectedNode.TypeCode;
			HasUnsavedChanges = true;
			ShowToast(Loc["ToastUpdated"], "Success");
		}

		public void AddEntryToSelectedDictionary()
		{
			if (SelectedNode == null || !SelectedNode.IsDictionary) return;

			var (ok, errKey, created) = SelectedNode.AddChildEntry(NewEntryKey, NewEntryValue, NewEntryType);
			if (!ok)
			{
				ShowToast(Loc[errKey ?? "ErrInvalidValue"], "Error");
				return;
			}

			NewEntryKey = string.Empty;
			NewEntryValue = string.Empty;
			HasUnsavedChanges = true;
			totalNodesCount = GameData.CountNodes(currentSave?.GameData);
			OnPropertyChanged(nameof(TotalNodesCount));
			BuildRootSectionCards();
			if (created != null) SelectedNode = created;
			ShowToast(Loc["ToastAdded"], "Success");
		}

		public void DeleteSelectedNode()
		{
			if (SelectedNode == null || !SelectedNode.CanDelete) return;
			var parent = SelectedNode.ParentNode;

			if (SelectedNode.DeleteSelf())
			{
				if (parent == null) TreeRoots.Remove(SelectedNode);
				SelectedNode = parent;
				HasUnsavedChanges = true;
				totalNodesCount = GameData.CountNodes(currentSave?.GameData);
				OnPropertyChanged(nameof(TotalNodesCount));
				BuildRootSectionCards();
				ScanQuickManagers();
				ShowToast(Loc["ToastDeleted"], "Success");
			}
		}

		public void ApplyQuickStat(QuickStatViewModel stat)
		{
			var (ok, errKey) = stat.Apply();
			if (!ok)
			{
				ShowToast(Loc[errKey ?? "ErrInvalidValue"], "Error");
				return;
			}

			HasUnsavedChanges = true;
			RebuildTreeView();
			ShowToast($"{stat.ManagerName}.{stat.KeyName}: {Loc["ToastUpdated"]}", "Success");
		}

		public void JumpToSectionInTree(string sectionName)
		{
			SearchQuery = sectionName;
			TypeFilter = "ALL";
			ActivePage = "Tree";
		}

		public void ExpandTopLevel()
		{
			foreach (var node in TreeRoots)
			{
				if (node.IsDictionary) node.IsExpanded = true;
			}
		}

		public void CollapseAll()
		{
			foreach (var node in TreeRoots)
			{
				CollapseRecursive(node);
			}
		}

		private static void CollapseRecursive(SaveTreeNodeViewModel node)
		{
			node.IsExpanded = false;
			foreach (var child in node.Children)
			{
				if (!child.IsPlaceholder) CollapseRecursive(child);
			}
		}

		private void WriteSaveToPath(string targetPath, bool encrypt, bool backupIfExists, bool updateActivePath = true)
		{
			if (currentSave == null) return;
			try
			{
				if (backupIfExists && File.Exists(targetPath))
				{
					string backupPath = targetPath + $".{DateTime.Now:yyyyMMdd_HHmmss}.bak";
					File.Copy(targetPath, backupPath, overwrite: true);
				}

				if (updateActivePath)
				{
					currentSave.Save(targetPath, encrypt);
					HasUnsavedChanges = false;
					NotifyFileStateChanged();
				}
				else
				{
					byte[] bytes = currentSave.ToArray(encrypt);
					File.WriteAllBytes(targetPath, bytes);
				}

				ShowToast($"{Loc["ToastSaved"]}: {Path.GetFileName(targetPath)}", "Success");
			}
			catch (Exception ex)
			{
				ShowToast(ex.Message, "Error");
			}
		}

		private void BuildRootSectionCards()
		{
			RootSections.Clear();
			if (currentSave == null) return;

			foreach (var pair in currentSave.GameData.OrderBy(p => GameData.FormatKey(p.Key), StringComparer.OrdinalIgnoreCase))
			{
				RootSections.Add(new RootSectionCardViewModel(pair.Key, pair.Value));
			}
			OnPropertyChanged(nameof(RootSectionCount));
		}

		private void ScanQuickManagers()
		{
			QuickStats.Clear();
			if (currentSave == null) return;

			foreach (var (mgrName, priorityKeys, hint) in KnownQuickManagers)
			{
				var match = currentSave.GameData.FirstOrDefault(p =>
					string.Equals(GameData.FormatKey(p.Key), mgrName, StringComparison.OrdinalIgnoreCase));

				if (match.Value is not Dictionary<object, object> mgrDict) continue;

				foreach (string targetKey in priorityKeys)
				{
					var leaf = mgrDict.FirstOrDefault(p =>
						string.Equals(GameData.FormatKey(p.Key), targetKey, StringComparison.OrdinalIgnoreCase));

					if (leaf.Key != null && leaf.Value != null && leaf.Value is not Dictionary<object, object>)
					{
						QuickStats.Add(new QuickStatViewModel(
							GameData.FormatKey(match.Key),
							GameData.FormatKey(leaf.Key),
							hint,
							mgrDict,
							leaf.Key,
							leaf.Value));
					}
				}
			}

			OnPropertyChanged(nameof(HasQuickStats));
			OnPropertyChanged(nameof(NoQuickStats));
		}

		private void RebuildTreeView()
		{
			TreeRoots.Clear();
			SearchMatchCount = 0;
			if (currentSave == null) return;

			bool isFiltering = !string.IsNullOrWhiteSpace(SearchQuery) || TypeFilter != "ALL";
			if (!isFiltering)
			{
				foreach (var pair in currentSave.GameData.OrderBy(p => GameData.FormatKey(p.Key), StringComparer.OrdinalIgnoreCase))
				{
					TreeRoots.Add(new SaveTreeNodeViewModel(pair.Key, pair.Value, currentSave.GameData, null));
				}
				return;
			}

			int matches = 0;
			const int maxMatches = 600;
			string q = SearchQuery.Trim();

			foreach (var pair in currentSave.GameData.OrderBy(p => GameData.FormatKey(p.Key), StringComparer.OrdinalIgnoreCase))
			{
				if (matches >= maxMatches) break;
				var node = BuildFilteredBranch(pair.Key, pair.Value, currentSave.GameData, null, q, TypeFilter, ref matches, maxMatches);
				if (node != null)
				{
					TreeRoots.Add(node);
				}
			}

			SearchMatchCount = matches;
		}

		private static SaveTreeNodeViewModel? BuildFilteredBranch(
			object key,
			object? value,
			Dictionary<object, object> parentDict,
			SaveTreeNodeViewModel? parentNode,
			string query,
			string filter,
			ref int matchCounter,
			int maxMatches)
		{
			if (matchCounter >= maxMatches) return null;

			string keyStr = GameData.FormatKey(key);
			bool typeMatch = filter switch
			{
				"ALL" => true,
				"ENC" => value is UnencodedString,
				"STR" => value is string,
				"NUM" => value is float or short or byte,
				"BOOL" => value is bool,
				_ => true
			};

			string valStr = value is Dictionary<object, object> ? string.Empty : (value?.ToString() ?? "null");
			bool queryMatch = string.IsNullOrEmpty(query)
				|| keyStr.Contains(query, StringComparison.OrdinalIgnoreCase)
				|| valStr.Contains(query, StringComparison.OrdinalIgnoreCase);

			bool directMatch = typeMatch && queryMatch && (value is not Dictionary<object, object> || filter == "ALL");

			if (value is Dictionary<object, object> dict)
			{
				var branch = new SaveTreeNodeViewModel(key, value, parentDict, parentNode, isFilteredBranch: true);
				branch.MarkChildrenPreloaded();

				foreach (var childPair in dict.OrderBy(p => GameData.FormatKey(p.Key), StringComparer.OrdinalIgnoreCase))
				{
					if (matchCounter >= maxMatches) break;
					var childBranch = BuildFilteredBranch(childPair.Key, childPair.Value, dict, branch, query, filter, ref matchCounter, maxMatches);
					if (childBranch != null)
					{
						branch.Children.Add(childBranch);
					}
				}

				if (directMatch)
				{
					branch.IsHighlighted = true;
					matchCounter++;
				}

				if (branch.Children.Count > 0 || directMatch)
				{
					branch.IsExpanded = branch.Children.Count > 0;
					return branch;
				}
				return null;
			}

			if (directMatch)
			{
				matchCounter++;
				var leaf = new SaveTreeNodeViewModel(key, value, parentDict, parentNode, isFilteredBranch: true)
				{
					IsHighlighted = true
				};
				return leaf;
			}

			return null;
		}

		public async void ShowToast(string message, string kind = "Info")
		{
			toastCts?.Cancel();
			toastCts = new CancellationTokenSource();
			var token = toastCts.Token;

			ToastMessage = message;
			ToastKind = kind;
			IsToastVisible = true;

			try
			{
				await System.Threading.Tasks.Task.Delay(3400, token);
				if (!token.IsCancellationRequested)
				{
					IsToastVisible = false;
				}
			}
			catch (OperationCanceledException) { }
		}

		private void NotifyFileStateChanged()
		{
			OnPropertyChanged(nameof(HasFile));
			OnPropertyChanged(nameof(NoFile));
			OnPropertyChanged(nameof(FileNameDisplay));
			OnPropertyChanged(nameof(FilePathDisplay));
			OnPropertyChanged(nameof(FileEncryptionBadge));
			OnPropertyChanged(nameof(IsLoadedEncrypted));
			OnPropertyChanged(nameof(SaveVersion));
			OnPropertyChanged(nameof(FileSizeDisplay));
			OnPropertyChanged(nameof(TotalNodesCount));
			OnPropertyChanged(nameof(RootSectionCount));
			OnPropertyChanged(nameof(IsHeaderValid));
			OnPropertyChanged(nameof(IsGameDataValid));
			OnPropertyChanged(nameof(IsFooterValid));
			OnPropertyChanged(nameof(IsMasterHashValid));
		}

		private void SaveSettings()
		{
			var s = SettingsService.Load();
			s.IsDarkTheme = IsDarkTheme;
			s.Language = CurrentLanguage;
			s.CreateBackup = CreateBackup;
			s.EncryptOnSave = EncryptOnSave;
			SettingsService.Save(s);
		}

		private static string FormatBytes(long bytes)
		{
			if (bytes < 1024) return $"{bytes} B";
			if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.0} KB";
			return $"{bytes / (1024.0 * 1024.0):0.00} MB";
		}

		protected void OnPropertyChanged([CallerMemberName] string? name = null)
			=> PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}
}
