using Catori.Studio.Dev.Data;
using Catori.Studio.Dev.Data.Data;
using ViewDesignerTool.Objects;
using ViewDesignerUserControls.Views;
using System.Windows;

namespace ViewDesignerTool.Views;

public partial class MainWindow : Window
{
    public static readonly DependencyProperty StudioWindowTitleProperty =
        DependencyProperty.Register(
            nameof(StudioWindowTitle),
            typeof(string),
            typeof(MainWindow),
            new PropertyMetadata("Catori Studio")
        );

    string settigsFilePath;

    public string StudioWindowTitle
    {
        get => (string)GetValue(StudioWindowTitleProperty);
        private set => SetValue(StudioWindowTitleProperty, value);
    }

    public MainWindow()
    {
        InitializeComponent();
        StudioStatusService.StatusChanged += StudioStatusService_StatusChanged;
        StudioDesignerSettingsStore.CodeGenerationVersionChanged +=
            StudioDesignerSettingsStore_CodeGenerationVersionChanged;
            UpdateStudioWindowTitle(
            StudioDesignerSettingsStore.Load().CodeGenerationVersion
        );

        settigsFilePath = System.IO.Path.Combine(
            CatoriInterfaces.CatoriDataPaths.StudioRoot,
            "appsettings.json"
        );
        if (System.IO.File.Exists(settigsFilePath))
        {
            string json = System.IO.File.ReadAllText(settigsFilePath);
            var settings = GenericJsonSerializer.Deserialize<AppSettings>(json);
            if (settings != null)
            {
                GlobalUsercontrolItems.AppSettings.LastFileName = settings.LastFileName;
                GlobalUsercontrolItems.AppSettings.LastItemType = settings.LastItemType;
                GlobalMainItems.AppSettings.LogKeyframeExecution = settings.LogKeyframeExecution;
                GlobalMainItems.AppSettings.LastRouteName = settings.LastRouteName;
                GlobalMainItems.AppSettings.LastSceneId = settings.LastSceneId;
                GlobalMainItems.AppSettings.LastAvatarProjectPath = settings.LastAvatarProjectPath;
            }
            else
            {
                StudioMessageBox.Show(
                    "Failed to load settings. Using default configuration.",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }
        else
        {
            StudioMessageBox.Show(
                "Settings file not found. Using default configuration.",
                "Warning",
                MessageBoxButton.OK,
                MessageBoxImage.Warning
            );
        }

     }

  

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        StudioStatusService.StatusChanged -= StudioStatusService_StatusChanged;
        StudioDesignerSettingsStore.CodeGenerationVersionChanged -=
            StudioDesignerSettingsStore_CodeGenerationVersionChanged;
        GlobalMainItems.AppSettings.LastFileName = GlobalUsercontrolItems.AppSettings.LastFileName;
        GlobalMainItems.AppSettings.LastItemType = GlobalUsercontrolItems.AppSettings.LastItemType;

        string? json = GenericJsonSerializer.Serialize(GlobalMainItems.AppSettings);
        if (json != null)
            System.IO.File.WriteAllText(settigsFilePath, json);
    }

    private void StudioStatusService_StatusChanged(object? sender, StudioStatusMessage status)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => StudioStatusService_StatusChanged(sender, status));
            return;
        }
        StudioStatusTitleTextBlock.Text = status.Title;
        var logMatch = System.Text.RegularExpressions.Regex.Match(status.Message,
            @"(?im)(?<=^(?:Run log: |Details: ))C:\\Logs\\Studio\.Dev\\[^\r\n]+\.log(?=\r?$)");
        StudioStatusMessageRun.Text = logMatch.Success ? status.Message[..logMatch.Index] : status.Message;
        StudioStatusLogPathRun.Text = logMatch.Value;
        StudioStatusLogHyperlink.Tag = logMatch.Success ? logMatch.Value : null;
        StudioStatusLogHyperlink.IsEnabled = logMatch.Success;
        StudioStatusMessageSuffixRun.Text = logMatch.Success
            ? status.Message[(logMatch.Index + logMatch.Length)..] : string.Empty;
        StudioStatusBorder.Background = status.Image == MessageBoxImage.Error
            ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(112, 39, 39))
            : status.Image == MessageBoxImage.Warning
                ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(112, 79, 24))
                : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(36, 52, 71));
    }

    private void StudioStatusLogHyperlink_Click(object sender, RoutedEventArgs e)
    {
        if (StudioStatusLogHyperlink.Tag is not string path)
            return;
        try
        {
            if (!System.IO.File.Exists(path))
                throw new System.IO.FileNotFoundException("The generation log is not available.", path);
            var startInfo = new System.Diagnostics.ProcessStartInfo("notepad.exe")
            {
                UseShellExecute = false
            };
            startInfo.ArgumentList.Add(path);
            System.Diagnostics.Process.Start(startInfo)?.Dispose();
        }
        catch (Exception exception)
        {
            StudioFileLogger.WriteException("Open generation log in Notepad", exception);
            StudioStatusService.Report($"Unable to open the log: {exception.Message}\n\nRun log: {path}",
                "Open Generation Log", MessageBoxImage.Error);
        }
        e.Handled = true;
    }

    private void StudioDesignerSettingsStore_CodeGenerationVersionChanged(long version)
    {
        UpdateStudioWindowTitle(version);
    }

    private void UpdateStudioWindowTitle(long version)
    {
        StudioWindowTitle = $"Catori Studio — Generated Code v{version}";
    }

    

   
    private void OpenProductBomDesigner_Click(object sender, RoutedEventArgs e)
    {
        PrepareDataWindow(new ProductBomDesignerWindow()).Show();
    }

    private void OpenAvatarDesigner_Click(object sender, RoutedEventArgs e) =>
        PrepareDataWindow(
                new AvatarDesignerWindow(
                    new AvatarService())
            )
            .ShowDialog();

    private void OpenOutfitBuilder_Click(object sender, RoutedEventArgs e)
    {
        var builder = new Catori.Studio.Dev.Views.VisualDesigners.OutfitBuilderWindow
        {
            Owner = this,
        };
        builder.ShowDialog();
    }

    private void OpenMachineDesigner_Click(object sender,RoutedEventArgs e) =>
        PrepareDataWindow(new MachineDesignerWindow()).ShowDialog();

  
    private ViewDesignerView? GetActiveDesigner() =>
        Application
            .Current.Windows.OfType<Window>()
            .Where(w => w.IsActive)
            .Select(w => w.Content)
            .OfType<ViewDesignerView>()
            .FirstOrDefault()
        ?? Application
            .Current.Windows.OfType<Window>()
            .Select(w => w.Content)
            .OfType<ViewDesignerView>()
            .LastOrDefault();

    private void EditActiveLayoutItems_Click(object sender, RoutedEventArgs e)
    {
        if (GetActiveDesigner() is { } designer)
            designer.OpenLayoutItemMaintenance();
        else
            StudioMessageBox.Show("Open a location designer first.", "Layout Items");
    }

    private void ManageProducts_Click(object sender, RoutedEventArgs e) =>
        PrepareDataWindow(
                new ProductListWindow(
                    new ProductBomDesignerService()
                )
            )
            .ShowDialog();

    private void ManageParts_Click(object sender, RoutedEventArgs e) =>
        PrepareDataWindow(
                new PartListWindow(
                    new ProductBomDesignerService()
                )
            )
            .ShowDialog();

    private void ManageStudioViewComponents_Click(object sender, RoutedEventArgs e) =>
        PrepareDataWindow(
                new StudioViewComponentListWindow(
                    new StudioViewComponentService()
                )
            )
            .ShowDialog();

    private readonly MasterPlaceableItemsStore masterPlaceableItemsStore = new();

    private void ManageMasterPlaceableItems_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            PrepareDataWindow(new MasterPlaceableItemsListWindow(masterPlaceableItemsStore)).ShowDialog();
        }
        catch (Exception exception)
        {
            StudioFileLogger.WriteException("Open master placeable item catalog", exception);
            StudioMessageBox.Show($"Unable to open the master item catalog: {exception.Message}\n\nCatalog: {masterPlaceableItemsStore.FilePath}",
                "Master Placeable Items", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenStreetNetworkDesigner_Click(object sender, RoutedEventArgs e)
    {
        new ViewDesignerTool.Controllers.StreetNetworkLauncherController(this).Open();
    }
    private T PrepareDataWindow<T>(T window)
        where T : Window
    {
        window.Owner = this;
        window.Width = Math.Max(window.MinWidth, SystemParameters.PrimaryScreenWidth - 150);
        window.Height = Math.Max(window.MinHeight, SystemParameters.PrimaryScreenHeight - 150);
        window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        return window;
    }
}

