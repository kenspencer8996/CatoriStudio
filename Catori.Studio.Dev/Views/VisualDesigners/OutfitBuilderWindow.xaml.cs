using Microsoft.Win32;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ViewDesignerTool.Views;
using ViewDesignerTool.Objects;
namespace Catori.Studio.Dev.Views.VisualDesigners;
public partial class OutfitBuilderWindow : Window, INotifyPropertyChanged
{
    private readonly OutfitBuilderSettingsStore _settings = new();
    private readonly OutfitBuilderTemplateLoader _loader = new();
    private readonly OutfitBuilderExportService _exporter = new();
    private OutfitBuilderTemplate? _template;
    private BitmapSource? _dressed;
    private string? _workingProject;
    private string? _packageFolder;
    private string _packageId = Guid.NewGuid().ToString("N");
    private string _outlineColor = "Black";
    private Brush _outlineBrush = Brushes.Black;
    private double _scale = 1;
    private double _x;
    private double _y;
    private OutfitBuilderPart? _selectedPart;
    private Point _vertexGrabOffset;
    private Point? _dragStart;
    private Point _dragOrigin;
    public bool IsDirty { get; private set; }
    public event PropertyChangedEventHandler? PropertyChanged;
    public BitmapSource? TemplatePreview => _template?.Preview;
    public BitmapSource? DressedPreview => _dressed;
    public IEnumerable<OutfitBuilderPart> TemplateParts => _template?.Parts ?? [];
    public double CanvasWidth => _template?.Width ?? 600;
    public double CanvasHeight => _template?.Height ?? 600;
    public double DressedWidth => _dressed?.PixelWidth ?? 1;
    public double DressedHeight => _dressed?.PixelHeight ?? 1;
    public OutfitBuilderPart? SelectedPart
    {
        get => _selectedPart;
        set
        {
            _selectedPart = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedPart)));
        }
    }
    public string[] OutlineColors { get; } = ["Black", "White", "Red", "Lime", "Cyan", "Magenta", "Orange"];
    public Brush OutlineBrush => _outlineBrush;
    public string OutlineColor
    {
        get => _outlineColor;
        set
        {
            Color color;
            try
            {
                color = (Color)ColorConverter.ConvertFromString(value.Trim());
            }
            catch (Exception exception) when (exception is FormatException or NotSupportedException or ArgumentException)
            {
                throw new ArgumentException("Enter a color name or a #RRGGBB color.", exception);
            }
            color.A = 255;
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            _outlineColor = value;
            _outlineBrush = brush;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OutlineColor)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OutlineBrush)));
        }
    }
    public double ImageScale
    {
        get => _scale;
        set
        {
            if (!double.IsFinite(value) || value < .001 || value > 100)
            {
                throw new ArgumentException("Scale must be between 0.001 and 100.");
            }
            if (_scale == value)
            {
                return;
            }
            _scale = value;
            AlignmentChanged(nameof(ImageScale));
        }
    }
    public double ImageX
    {
        get => _x;
        set
        {
            ValidateCoordinate(value);
            if (_x == value)
            {
                return;
            }
            _x = value;
            AlignmentChanged(nameof(ImageX));
        }
    }
    public double ImageY
    {
        get => _y;
        set
        {
            ValidateCoordinate(value);
            if (_y == value)
            {
                return;
            }
            _y = value;
            AlignmentChanged(nameof(ImageY));
        }
    }
    public OutfitBuilderWindow()
    {
        InitializeComponent();
        DataContext = this;
        Loaded += OpenLastTemplate;
        Deactivated += (_, _) => EndAlignmentDrag();
        Closing += ConfirmSaveOnClosing;
        OutfitPackageNameTextBox.TextChanged += (_, _) => MarkDirty();
        OutfitGarmentSlotTextBox.TextChanged += (_, _) => MarkDirty();
    }
    private void MarkDirty()
    {
        if (_dressed == null)
        {
            return;
        }
        IsDirty = true;
    }
    private void ConfirmSaveOnClosing(object? sender, CancelEventArgs e)
    {
        if (e.Cancel || !IsDirty)
        {
            return;
        }
        MessageBoxResult result = MessageBox.Show(this,
            "Save changes to the outfit package before closing?\n\nYes: save and close. No: discard unsaved changes. Cancel: keep editing.",
            Title, MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
        if (result == MessageBoxResult.Cancel)
        {
            e.Cancel = true;
        }
        else if (result == MessageBoxResult.Yes)
        {
            e.Cancel = true;
            Run(() => e.Cancel = !TrySavePackage());
        }
    }
    private void OpenLastTemplate(object sender, RoutedEventArgs e)
    {
        Loaded -= OpenLastTemplate;
        if (_template != null)
        {
            return;
        }
        string? sessionPath = _settings.ReadLastSession();
        if (!string.IsNullOrWhiteSpace(sessionPath) && File.Exists(sessionPath))
        {
            try
            {
                LoadSession(sessionPath);
                return;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or System.Text.Json.JsonException or NotSupportedException)
            {
                OutfitBuilderStatus.Text = $"Could not reopen the last outfit: {exception.Message}";
            }
        }
        string? path = _settings.ReadLastTemplate();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            path = GlobalMainItems.AppSettings.LastAvatarProjectPath;
        }
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            OutfitBuilderStatus.Text = "No previous avatar template is available. Choose Template to open one.";
            return;
        }
        try
        {
            LoadTemplate(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or System.Text.Json.JsonException or NotSupportedException)
        {
            OutfitBuilderStatus.Text = $"Could not reopen the previous avatar template: {exception.Message} Choose Template to open another.";
        }
    }
    private static void ValidateCoordinate(double value)
    {
        if (!double.IsFinite(value) || Math.Abs(value) > 32768)
        {
            throw new ArgumentException("Position must be between -32768 and 32768 pixels.");
        }
    }
    private void AlignmentChanged(string name)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        _workingProject = null;
        MarkDirty();
        UpdateButtons();
    }
    private void UpdateButtons()
    {
        if (ExtractClothingPartsButton == null)
        {
            return;
        }
        ExtractClothingPartsButton.IsEnabled = _template != null && _dressed != null;
        CleanupClothingPartsButton.IsEnabled = _template != null && _dressed != null
            && _template.Parts.Any(part => part.Included && part.IsClothingPart);
        SaveWardrobePackageButton.IsEnabled = _template != null && _dressed != null;
    }
    private void RefreshBindings()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
        UpdateButtons();
    }
    private void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or System.Text.Json.JsonException or NotSupportedException)
        {
            OutfitBuilderStatus.Text = exception.Message;
            MessageBox.Show(this, exception.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
    private void LoadTemplate_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Open avatar template", Filter = "Avatar / visual part definition|*.json" };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }
        Run(() => LoadTemplate(dialog.FileName));
    }
    public void LoadTemplate(string path)
    {
        OutfitBuilderTemplate loaded = _loader.Load(path);
        _template = loaded;
        foreach (OutfitBuilderPart part in loaded.Parts)
        {
            part.RefreshRegion(false);
            part.RegionChanged += SegmentRegionChanged;
        }
        SelectedPart = loaded.Parts.FirstOrDefault(part => part.IsClothingPart);
        _workingProject = null;
        _packageFolder = null;
        _packageId = Guid.NewGuid().ToString("N");
        RefreshBindings();
        FitImage();
        OutfitBuilderStatus.Text = $"Loaded {loaded.Project.Name}: {loaded.Parts.Count} parts. Load a dressed image, then align it to the gold boundaries.";
        try
        {
            _settings.RememberTemplate(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            OutfitBuilderStatus.Text += $" The template opened, but its path could not be remembered: {exception.Message}";
        }
    }
    private void LoadImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Open dressed avatar image", Filter = "Images|*.png;*.jpg;*.jpeg;*.webp;*.bmp" };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }
        Run(() => LoadDressedImage(dialog.FileName));
    }
    public void LoadDressedImage(string path)
    {
        BitmapSource loaded = OutfitBuilderTemplateLoader.LoadBitmap(path);
        _dressed = loaded;
        MarkDirty();
        _workingProject = null;
        _packageFolder = null;
        _packageId = Guid.NewGuid().ToString("N");
        RefreshBindings();
        FitImage();
        OutfitBuilderStatus.Text = "Drag to align the body; wheel to scale. Use the visibility sliders to compare. Select clothing parts, then Extract.";
    }
    private void FitImage()
    {
        if (_template == null || _dressed == null)
        {
            return;
        }
        ImageScale = Math.Min(CanvasWidth / DressedWidth, CanvasHeight / DressedHeight);
        ImageX = (CanvasWidth - DressedWidth * ImageScale) / 2;
        ImageY = (CanvasHeight - DressedHeight * ImageScale) / 2;
    }
    private void ResetAlignment_Click(object sender, RoutedEventArgs e)
    {
        FitImage();
    }
    private void PartSelection_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: OutfitBuilderPart part })
        {
            SelectedPart = part;
        }
        _workingProject = null;
        MarkDirty();
        UpdateButtons();
    }
    private void SegmentRegionChanged(object? sender, EventArgs e)
    {
        _workingProject = null;
        MarkDirty();
        UpdateButtons();
    }
    private void Region_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: OutfitBuilderPart part } || !part.IsClothingPart)
        {
            return;
        }
        SelectedPart = part;
        e.Handled = true;
    }
    private void ExcludeSelectedSegment_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPart != null)
        {
            SelectedPart.Included = false;
        }
    }
    private void RestoreSelectedSegment_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPart != null)
        {
            SelectedPart.Included = true;
        }
    }
    private void ResetSelectedRegion_Click(object sender, RoutedEventArgs e)
    {
        SelectedPart?.ResetRegion();
    }
    private void RegionVertex_DragStarted(object sender, DragStartedEventArgs e)
    {
        if (sender is Thumb { DataContext: OutfitRegionVertex vertex })
        {
            Point cursor = Mouse.GetPosition(OutfitAlignmentCanvas);
            _vertexGrabOffset = new Point(cursor.X - vertex.X - 8, cursor.Y - vertex.Y - 8);
        }
        e.Handled = true;
    }
    private void RegionVertex_DragDelta(object sender, DragDeltaEventArgs e)
    {
        if (SelectedPart == null || sender is not Thumb { DataContext: OutfitRegionVertex vertex })
        {
            return;
        }
        Point cursor = Mouse.GetPosition(OutfitAlignmentCanvas);
        SelectedPart.MoveVertex(vertex.Index, new Point(Math.Clamp(cursor.X - _vertexGrabOffset.X, 0, CanvasWidth), Math.Clamp(cursor.Y - _vertexGrabOffset.Y, 0, CanvasHeight)));
        e.Handled = true;
    }
    private void Alignment_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_dressed == null)
        {
            return;
        }
        _dragStart = e.GetPosition(OutfitAlignmentCanvas);
        _dragOrigin = new Point(ImageX, ImageY);
        OutfitAlignmentCanvas.CaptureMouse();
        e.Handled = true;
    }
    private void Alignment_MouseMove(object sender, MouseEventArgs e)
    {
        if (_dragStart is not Point start || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }
        Point current = e.GetPosition(OutfitAlignmentCanvas);
        ImageX = Math.Clamp(_dragOrigin.X + current.X - start.X, -32768, 32768);
        ImageY = Math.Clamp(_dragOrigin.Y + current.Y - start.Y, -32768, 32768);
    }
    private void Alignment_MouseUp(object sender, MouseButtonEventArgs e)
    {
        EndAlignmentDrag();
    }
    private void EndAlignmentDrag()
    {
        _dragStart = null;
        if (OutfitAlignmentCanvas.IsMouseCaptured)
        {
            OutfitAlignmentCanvas.ReleaseMouseCapture();
        }
    }
    private void Alignment_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_dressed == null)
        {
            return;
        }
        Point cursor = e.GetPosition(OutfitAlignmentCanvas);
        double newScale = Math.Clamp(ImageScale * (e.Delta > 0 ? 1.04 : 1 / 1.04), .001, 100);
        double factor = newScale / ImageScale;
        ImageX = Math.Clamp(cursor.X - (cursor.X - ImageX) * factor, -32768, 32768);
        ImageY = Math.Clamp(cursor.Y - (cursor.Y - ImageY) * factor, -32768, 32768);
        ImageScale = newScale;
        e.Handled = true;
    }
    private void Extract_Click(object sender, RoutedEventArgs e)
    {
        Run(ExtractParts);
    }
    private void ExtractParts()
    {
        if (_template == null || _dressed == null)
        {
            throw new InvalidOperationException("Load an avatar template and a dressed image before saving.");
        }
        BitmapSource aligned = _exporter.Align(_dressed, _template.Width, _template.Height, ImageScale, ImageX, ImageY);
        string workspace = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CatoriStudio", "OutfitBuilder", Guid.NewGuid().ToString("N"));
        _workingProject = _exporter.Extract(_template, aligned, workspace);
        MarkDirty();
        UpdateButtons();
        OutfitBuilderStatus.Text = "Parts extracted. Use Cleanup to inspect them in Visual Part Editor, then Save package. Alignment changes require extracting again.";
    }
    private void Cleanup_Click(object sender, RoutedEventArgs e)
    {
        EndAlignmentDrag();
        Run(() =>
        {
            if (_workingProject == null)
            {
                ExtractParts();
            }
            string projectPath = _workingProject!;
            AvatarProject project = AvatarProject.Load(projectPath);
            string previousProject = OutfitBuilderCleanupFingerprint.Compute(projectPath);
            var editor = new VisualPartEditorWindow(OutfitPackageNameTextBox.Text, expectedPartNames: project.Parts.Keys, loadLastProject: true, visualObjectType: "Avatar", initialProjectPath: projectPath, showExtractedParts: true)
            {
                Owner = this,
            };
            editor.ShowDialog();
            if (previousProject != OutfitBuilderCleanupFingerprint.Compute(projectPath))
            {
                MarkDirty();
            }
            OutfitBuilderStatus.Text = "Cleanup closed. Saved cleanup changes will be included when you Save package.";
            UpdateButtons();
        });
    }
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        Run(() => TrySavePackage());
    }
    private bool TrySavePackage()
    {
        if (_packageFolder == null)
        {
            string components = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CatoriApp", "Wardrobe", "Components");
            Directory.CreateDirectory(components);
            var dialog = new OpenFolderDialog { Title = "Choose wardrobe Components folder (a new package subfolder will be created)", InitialDirectory = components };
            if (dialog.ShowDialog(this) != true)
            {
                return false;
            }
            SavePackage(Path.Combine(dialog.FolderName, "Outfit-" + _packageId));
        }
        else
        {
            SavePackage(_packageFolder);
        }
        return true;
    }
    public void SavePackage(string folder)
    {
        if (_workingProject == null)
        {
            ExtractParts();
        }
        _exporter.SavePackage(_workingProject!, folder, OutfitPackageNameTextBox.Text, OutfitGarmentSlotTextBox.Text, _packageId);
        var session = new OutfitBuilderSession
        {
            TemplatePath = _template!.DefinitionPath,
            WorkingProjectPath = _workingProject,
            PackageId = _packageId,
            Name = OutfitPackageNameTextBox.Text,
            Slot = OutfitGarmentSlotTextBox.Text,
            Scale = ImageScale,
            X = ImageX,
            Y = ImageY,
            OutlineColor = OutlineColor,
            TemplateOpacity = TemplateGhostOpacitySlider.Value,
            DressedOpacity = DressedOpacitySlider.Value,
            SelectedPart = SelectedPart?.Name,
            Regions = _template.Parts.ToDictionary(part => part.Name, part => OutfitBuilderPart.CopyDefinition(part.Definition)),
            IncludedParts = _template.Parts.Where(part => part.Included).Select(part => part.Name).ToArray(),
        };
        _settings.SaveSession(Path.Combine(folder, "outfit-builder.json"), session, _dressed!);
        _packageFolder = folder;
        IsDirty = false;
        OutfitBuilderStatus.Text = $"Saved {_packageFolder}. In the game, Refresh Clothes Tree, create an outfit, and drag this garment onto its hanger.";
    }
    public void LoadSession(string path)
    {
        OutfitBuilderSession session = _settings.LoadSession(path);
        // Validate both source files before replacing the current outfit.
        _loader.Load(session.TemplatePath);
        OutfitBuilderTemplateLoader.LoadBitmap(session.DressedImagePath);
        LoadTemplate(session.TemplatePath);
        LoadDressedImage(session.DressedImagePath);
        foreach (OutfitBuilderPart part in _template!.Parts)
        {
            if (session.Regions.TryGetValue(part.Name, out AvatarPartDefinition? region))
            {
                part.Definition.Polygon = region.Polygon.Select(point => new AvatarPoint(point.X, point.Y)).ToList();
                part.Definition.SelectionShape = region.SelectionShape;
                part.Definition.SelectionRotationDegrees = region.SelectionRotationDegrees;
                part.RefreshRegion(false);
            }
            part.Included = session.IncludedParts.Contains(part.Name);
        }
        ImageScale = session.Scale;
        ImageX = session.X;
        ImageY = session.Y;
        OutlineColor = session.OutlineColor;
        TemplateGhostOpacitySlider.Value = session.TemplateOpacity;
        DressedOpacitySlider.Value = session.DressedOpacity;
        OutfitPackageNameTextBox.Text = session.Name;
        OutfitGarmentSlotTextBox.Text = session.Slot;
        SelectedPart = _template.Parts.FirstOrDefault(part => part.Name == session.SelectedPart);
        _workingProject = File.Exists(session.WorkingProjectPath) ? session.WorkingProjectPath : null;
        _packageId = session.PackageId;
        _packageFolder = Path.GetDirectoryName(Path.GetFullPath(path));
        IsDirty = false;
        RefreshBindings();
        OutfitBuilderStatus.Text = $"Reopened {session.Name} with its saved alignment, crop regions and cleanup parts.";
    }
}
