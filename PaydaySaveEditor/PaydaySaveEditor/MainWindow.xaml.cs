using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PD2.Helpers;
using PD2.Interop;
using PD2.Services;
using PD2.ViewModels;

namespace PD2
{
	public partial class MainWindow : Window
	{
		private readonly MainViewModel vm;
		private readonly string? initialFilePath;

		public MainWindow(string? initialFile = null)
		{
			InitializeComponent();

			initialFilePath = initialFile;
			vm = new MainViewModel();
			DataContext = vm;

			vm.ThemeChanged += OnThemeChanged;
			vm.PageNavigated += OnPageNavigated;
			vm.SaveFileLoaded += OnSaveFileLoaded;

			Loaded += MainWindow_Loaded;
		}

		protected override void OnSourceInitialized(EventArgs e)
		{
			base.OnSourceInitialized(e);
			WindowGlass.Attach(this, vm.IsDarkTheme);
		}

		private void MainWindow_Loaded(object sender, RoutedEventArgs e)
		{
			AosAnimator.AnimateIn(RootGlassSurface, 0, 8, 300);
			AnimatePage("Overview");

			if (!string.IsNullOrWhiteSpace(initialFilePath) && File.Exists(initialFilePath))
			{
				vm.LoadSaveFile(initialFilePath);
			}
		}

		private void OnThemeChanged(bool isDark)
		{
			ThemeService.ApplyTheme(isDark, this);
			AosAnimator.PulseFade(RootGlassSurface, 220);
		}

		private void OnPageNavigated(string page)
		{
			AnimatePage(page);
		}

		private void OnSaveFileLoaded()
		{
			AnimatePage(vm.ActivePage);
		}

		private void AnimatePage(string page)
		{
			switch (page)
			{
				case "Overview":
					if (vm.HasFile)
						AosAnimator.StaggerPanel(OverviewCardsPanel, 55, 16);
					else
						AosAnimator.AnimateIn(EmptyStatePanel, 20, 18);
					break;
				case "Tree":
					AosAnimator.AnimateIn(TreePage, 0, 14, 280);
					break;
				case "Crypto":
					AosAnimator.StaggerPanel(CryptoCardsPanel, 55, 16);
					break;
				case "Guide":
					AosAnimator.StaggerPanel(GuideCardsPanel, 50, 16);
					break;
			}
		}

		private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
		{
			if (e.ClickCount == 2)
			{
				ToggleMaximize();
			}
			else if (e.LeftButton == MouseButtonState.Pressed)
			{
				DragMove();
			}
		}

		private void MinimizeBtn_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
		private void MaximizeBtn_Click(object sender, RoutedEventArgs e) => ToggleMaximize();
		private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

		private void ToggleMaximize()
		{
			WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
		}

		private void Window_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control && vm.HasFile)
			{
				vm.SaveCurrentFile();
				e.Handled = true;
			}
			else if (e.Key == Key.O && Keyboard.Modifiers == ModifierKeys.Control)
			{
				vm.BrowseAndOpenFile();
				e.Handled = true;
			}
		}

		private void Window_DragEnter(object sender, DragEventArgs e)
		{
			if (e.Data.GetDataPresent(DataFormats.FileDrop))
			{
				e.Effects = DragDropEffects.Copy;
				DropOverlay.Visibility = Visibility.Visible;
				AosAnimator.AnimateIn(DropOverlay, 0, 6, 180);
			}
			else
			{
				e.Effects = DragDropEffects.None;
			}
			e.Handled = true;
		}

		private void Window_DragLeave(object sender, DragEventArgs e)
		{
			DropOverlay.Visibility = Visibility.Collapsed;
		}

		private void Window_Drop(object sender, DragEventArgs e)
		{
			DropOverlay.Visibility = Visibility.Collapsed;
			if (e.Data.GetDataPresent(DataFormats.FileDrop) &&
				e.Data.GetData(DataFormats.FileDrop) is string[] files &&
				files.Length > 0)
			{
				vm.LoadSaveFile(files[0]);
			}
		}

		private void OpenFileBtn_Click(object sender, RoutedEventArgs e) => vm.BrowseAndOpenFile();
		private void CloseFileBtn_Click(object sender, RoutedEventArgs e) => vm.CloseCurrentFile();
		private void FindSteamBtn_Click(object sender, RoutedEventArgs e) => vm.FindAndLoadSteamSaves();
		private void SaveBtn_Click(object sender, RoutedEventArgs e) => vm.SaveCurrentFile();
		private void SaveAsBtn_Click(object sender, RoutedEventArgs e) => vm.SaveCurrentFileAs();
		private void ExportDecryptBtn_Click(object sender, RoutedEventArgs e) => vm.ExportDecryptedSave();
		private void ExportEncryptBtn_Click(object sender, RoutedEventArgs e) => vm.ExportEncryptedSave();
		private void ExportJsonBtn_Click(object sender, RoutedEventArgs e) => vm.ExportJsonSnapshot();

		private void ApplyQuickStat_Click(object sender, RoutedEventArgs e)
		{
			if (sender is Button btn && btn.Tag is QuickStatViewModel stat)
			{
				vm.ApplyQuickStat(stat);
			}
		}

		private void RootSectionCard_Click(object sender, RoutedEventArgs e)
		{
			if (sender is Button btn && btn.Tag is string name)
			{
				vm.JumpToSectionInTree(name);
			}
		}

		private void SaveTreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
		{
			if (e.NewValue is SaveTreeNodeViewModel node && !node.IsPlaceholder)
			{
				vm.SelectedNode = node;
			}
		}

		private void ClearSearchBtn_Click(object sender, RoutedEventArgs e) => vm.SearchQuery = string.Empty;
		private void ExpandTopBtn_Click(object sender, RoutedEventArgs e) => vm.ExpandTopLevel();
		private void CollapseAllBtn_Click(object sender, RoutedEventArgs e) => vm.CollapseAll();
		private void ApplyInspectorBtn_Click(object sender, RoutedEventArgs e) => vm.ApplySelectedNodeValue();
		private void ToggleStringEncodingBtn_Click(object sender, RoutedEventArgs e) => vm.ToggleSelectedStringEncoding();
		private void AddEntryBtn_Click(object sender, RoutedEventArgs e) => vm.AddEntryToSelectedDictionary();
		private void DeleteEntryBtn_Click(object sender, RoutedEventArgs e) => vm.DeleteSelectedNode();
	}
}
