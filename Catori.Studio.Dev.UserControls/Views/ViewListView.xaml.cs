using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
using ViewDesignerTool.Objects.Data;
using System.Windows;
using Catori.Studio.Dev.UserControls.Services;
using System.Windows.Controls;
using System.Windows.Input;

namespace ViewDesignerUserControls.Views
{
    public partial class ViewListView : UserControl
    {
        private readonly ViewRepository _locationRepository = new();
        private readonly string _catoriDatabasePath;
        private List<ViewEntity> _locations = new();
        private List<ViewModel> _locationViewModels = new();
        public ViewListView()
            : this("")
        {
        }

        public ViewListView(string catoriDatabasePath)
        {
            _catoriDatabasePath = catoriDatabasePath;
            InitializeComponent();
            LoadViews();
        }

        public List<ViewModel> Views => _locationViewModels;

        private void LoadViews()
        {
            _locations = _locationRepository.GetAll();
            _locationViewModels = _locations.Select(location => new ViewModel(location)).ToList();
            ApplyViewFilter();
            StatusTextBlock.Text = $"Loaded {_locations.Count} location(s).";
        }

        private void ViewSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyViewFilter();
        }

        private void ApplyViewFilter()
        {
            if (ViewsDataGrid == null)
                return;

            string searchText = ViewSearchTextBox?.Text?.Trim() ?? string.Empty;
            List<ViewModel> filteredViews = string.IsNullOrWhiteSpace(searchText)
                ? _locationViewModels
                : _locationViewModels
                    .Where(location => location.ViewName.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                    .ToList();

            ViewsDataGrid.ItemsSource = filteredViews;
        }

        private void NewButton_Click(object sender, RoutedEventArgs e)
        {
            var location = new ViewEntity
            {
                ViewName = "New View"
            };

            var editView = new ViewEditView(location)
            {
                Owner = Window.GetWindow(this)
            };

            if (editView.ShowDialog() != true)
                return;

            _locationRepository.Insert(location);
            _locations.Add(location);
            _locationViewModels.Add(new ViewModel(location));
            ViewsDataGrid.Items.Refresh();
            StatusTextBlock.Text = $"Created location {location.ViewName}.";
        }

        private void EditRowButton_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is ViewModel locationViewModel)
                EditView(locationViewModel.View);
        }

        private void DeleteRowButton_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is not ViewModel viewModel)
                return;
            var location = viewModel.View;
            if (StudioMessageBox.Show(
                    $"Delete location '{location.ViewName}'?\n\nAll Studio layout items, paths, assignments, and production settings for this location will also be deleted.",
                    "Delete View", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            try
            {
                if (!_locationRepository.Delete(location.ViewId))
                    throw new InvalidOperationException("The location was not found in the Studio database.");
                LoadViews();
                StatusTextBlock.Text = $"Deleted location {location.ViewName}.";
            }
            catch (Exception ex)
            {
                StudioMessageBox.Show($"The location could not be deleted.\n\n{ex.Message}", "Delete View",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private IEnumerable<ViewModel> VisibleViews() =>
            ViewsDataGrid.Items.Cast<object>().OfType<ViewModel>();

        private void SelectAllGenerateCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (ViewsDataGrid == null || sender is not CheckBox checkBox)
                return;
            foreach (ViewModel location in VisibleViews())
                location.IsCodeGenerationSelected = checkBox.IsChecked == true;
            ViewsDataGrid.Items.Refresh();
        }

        private void ViewsDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ViewsDataGrid.SelectedItem is ViewModel locationViewModel)
                OpenDesigner(locationViewModel);
        }

        

        private void SyncButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_catoriDatabasePath) || !System.IO.File.Exists(_catoriDatabasePath))
            {
                StatusTextBlock.Text = "Select a valid Catori database path in appsettings.json.";
                return;
            }

            try
            {
                var catoriViewRepository = new ViewRepository();
                var catoriViews = catoriViewRepository.GetAll();
                int syncedCount = 0;

                foreach (var location in catoriViews)
                {
                    _locationRepository.Upsert(location);
                    syncedCount++;
                }

                LoadViews();
                StatusTextBlock.Text = $"Synced {syncedCount} location(s) from Catori.";
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"Sync failed: {ex.Message}";
            }
        }

        private void SyncFromGameButton_Click(object sender, RoutedEventArgs e)
        {
            SyncButton_Click(sender, e);
        }

        private void SyncToHameButton_Click(object sender, RoutedEventArgs e)
        {
            StatusTextBlock.Text = "Sync to game is not implemented yet.";
        }
        private void EditView(ViewEntity location)
        {
            var editView = new ViewEditView(location)
            {
                Owner = Window.GetWindow(this)
            };

            if (editView.ShowDialog() != true)
                return;

            if (location.ViewId == 0)
                _locationRepository.Insert(location);
            else
                _locationRepository.Update(location);

            ViewsDataGrid.Items.Refresh();
            StatusTextBlock.Text = $"Saved location {location.ViewName}.";
        }

        private void OpenDesigner(ViewModel? location)
        {
            var designerView = new ViewDesignerView(location, _catoriDatabasePath);
            var window = new Window
            {
                Content = designerView,
                MinHeight = 600,
                MinWidth = 900,
                Owner = Window.GetWindow(this),
                Title = location == null ? "View Designer" : $"View Designer - {location.ViewName}",
                WindowState = WindowState.Maximized
            };

            window.Show();
        }

        private void CustomImageButton_Click(object sender, RoutedEventArgs e)
        {
            OpenDesigner(null);
        }

        private void MasterGameConfiguration_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                new Catori.Studio.Dev.UserControls.Views.MasterGameConfigurationWindow
                {
                    Owner = Window.GetWindow(this)
                }.ShowDialog();
            }
            catch (Exception exception)
            {
                StudioMessageBox.Show(exception.Message, "Master game configuration", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateCheckedButton_Click(object sender, RoutedEventArgs e)
        {
            ViewsDataGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            ViewsDataGrid.CommitEdit(DataGridEditingUnit.Row, true);
            List<ViewModel> selected = _locationViewModels
                .Where(location => location.IsCodeGenerationSelected)
                .ToList();
            if (selected.Count == 0)
            {
                StudioMessageBox.Show("Check one or more locations first.", "Generate Checked Views",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            bool autoBuildAndRun = AutoBuildAndRunCheckBox.IsChecked == true;
            using var run = GenerationRunLog.Begin();
            GenerateCheckedButton.IsEnabled = false;
            PublishGameButton.IsEnabled = false;
            var completed = new List<string>();
            var failed = new List<string>();
            try
            {
                foreach (ViewModel location in selected)
                {
                    GenerationRunLog.Current?.View(location.View.ViewId, location.ViewName);
                    StatusTextBlock.Text = $"Generating {location.ViewName}...";
                    Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
                    try
                    {
                        //var designer = new ViewDesignerView(location, _catoriDatabasePath);
                        //designer.GenerateCodeForBatch();
                        CodeGeneratorMain codegen = new CodeGeneratorMain(location);
                        codegen.GenerateForView();
                        completed.Add(location.ViewName);
                        location.IsCodeGenerationSelected = false;
                    }
                    catch (Exception ex)
                    {
                        Catori.Studio.Dev.UserControls.Objects.CodeGenerators.CodeGenCommon.LogFailure(
                            $"Batch location {location.View.ViewId} ({location.ViewName})", ex);
                        failed.Add($"{location.ViewName}: {ex.Message}");
                    }
                }
            }
            finally
            {
                GenerateCheckedButton.IsEnabled = true;
                PublishGameButton.IsEnabled = true;
                ViewsDataGrid.Items.Refresh();
            }

            StatusTextBlock.Text = $"Generated {completed.Count} of {selected.Count} checked location(s).";
            if (failed.Count == 0 && autoBuildAndRun)
            {
                StatusTextBlock.Text = "Building game solution...";
                if (!BuildAndRunGame(out string buildFailure))
                    failed.Add(buildFailure);
            }
            run?.Dispose();
            string message = completed.Count > 0
                ? "Generated:\n" + string.Join("\n", completed.Select(name => "  ✓ " + name))
                : "No locations were generated.";
            if (failed.Count > 0)
                message += "\n\nFailed:\n" + string.Join("\n", failed.Select(error => "  ✖ " + error));
            message += $"\n\nRun log: {CodeGenerator.ErrorLogPath}";
            Catori.Studio.Dev.UserControls.Views.GenerationReportWindow.ShowReport(message);
        }

        private async void PublishGameButton_Click(object sender, RoutedEventArgs e)
        {
            PublishGameButton.IsEnabled = false;
            GenerateCheckedButton.IsEnabled = false;
            try
            {
                var progress = new Progress<string>(message => StatusTextBlock.Text = message);
                string log = await StudioPublishService.PublishAsync(StudioPublishService.DefaultProjectFile,
                    StudioPublishService.DefaultOutputFolder, progress);
                StatusTextBlock.Text = "Published game to " + StudioPublishService.DefaultOutputFolder;
                StudioMessageBox.Show("Game published successfully.\n\nOutput: " + StudioPublishService.DefaultOutputFolder
                    + "\nImages and runtime resources are included. Existing saves were preserved.\n\nLog: " + log,
                    "Publish Game", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception exception)
            {
                StatusTextBlock.Text = "Game publish failed.";
                CodeGenCommon.LogFailure("Publishing the game", exception);
                string log = exception.Data["PublishLog"]?.ToString() ?? "Publish log unavailable.";
                StudioMessageBox.Show("Game publish failed: " + exception.Message + "\n\nLog: " + log,
                    "Publish Game", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                PublishGameButton.IsEnabled = true;
                GenerateCheckedButton.IsEnabled = true;
            }
        }

        private static bool BuildAndRunGame(out string failure)
        {
            const string gameRoot = @"C:\Development\Gaming\CatoriApp2027";
            string solution = System.IO.Path.Combine(gameRoot, "CatoriApp2027.App", "CatoriApp2027.App.csproj");
            var startInfo = new System.Diagnostics.ProcessStartInfo("dotnet", $"build \"{solution}\" --no-restore")
            {
                WorkingDirectory = gameRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using System.Diagnostics.Process? build = System.Diagnostics.Process.Start(startInfo);
            if (build == null)
            {
                failure = "Game build could not be started.";
                OpenGameSolution(solution);
                return false;
            }
            string output = build.StandardOutput.ReadToEnd();
            string errors = build.StandardError.ReadToEnd();
            build.WaitForExit();
            if (build.ExitCode != 0)
            {
                failure = "Game build failed. Visual Studio was opened.\n" + LastBuildLines(output + Environment.NewLine + errors);
                OpenGameSolution(solution);
                return false;
            }
            string executable = System.IO.Path.Combine(gameRoot, "CatoriApp2027.App", "bin", "Debug", "net10.0-windows10.0.19041.0", "CatoriApp2027.App.exe");
            if (!System.IO.File.Exists(executable))
            {
                failure = $"Game build succeeded, but the executable was not found at {executable}.";
                return false;
            }
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(executable)
            {
                WorkingDirectory = System.IO.Path.GetDirectoryName(executable)!,
                UseShellExecute = true
            });
            failure = string.Empty;
            return true;
        }

        private static void OpenGameSolution(string solution)
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(solution) { UseShellExecute = true });
        }

        private static string LastBuildLines(string output) => string.Join(Environment.NewLine,
            output.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries).TakeLast(12));
    }
}
