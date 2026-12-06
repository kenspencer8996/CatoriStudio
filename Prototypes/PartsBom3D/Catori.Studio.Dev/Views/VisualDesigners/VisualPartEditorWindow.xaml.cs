using CatoriUCLibrary.Views;
using System.IO;
using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using ViewDesignerTool.Objects;
using ViewDesignerTool.Objects.Data;
using Microsoft.Win32;
using CatoriUCLibrary.Views.ConstructionMachine;
using CatoriUCLibrary.Views.Person;
using CatoriUCLibrary.Views.VisualParts;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Views.VisualDesigners;

namespace ViewDesignerTool.Views;

public partial class VisualPartEditorWindow : Window
{
    private enum BitmapToolMode
    {
        Selection,
        Eraser,
        AutoReplace,
        Eyedropper,
        Pencil,
    }

    private sealed record UndoEntry(string? PartJson, string? SourcePath, byte[]? Pixels);

    private readonly AvatarPartExtractionService _extractor = new();
    private AvatarProject _project = new();
    private BitmapSource? _source;
    private string? _projectPath;
    private bool _isDirty;
    private readonly Dictionary<string, BitmapSource> _sources = new(
        StringComparer.OrdinalIgnoreCase
    );
    private readonly Dictionary<string, BitmapSource> _cleanedParts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Action<string>? _exportCompleted;
    private readonly string[] _expectedPartNames;
    private readonly string _visualObjectType;
    private readonly string? _initialProjectPath;
    private readonly Action<string>? _projectPathChanged;
    private readonly Stack<UndoEntry> _undo = new();
    private AvatarPartDefinition? _copiedPartDefinition;
    private BitmapSource? _copiedPartBitmap;
    private bool _setPivot;
    private bool _setEndJoint;
    private bool _showSelection = true;
    private bool _isolateSelectedPart;
    private readonly bool _showExtractedParts;
    private bool _overHandle;
    private int _dragIndex = -1;
    private Point _handleDragCenter;
    private Point _handleFixedOpposite;
    private Point _handleStartPointer;
    private Point _handleStartDisplayPoint;
    private double _handleDragRotation;
    private string CurrentType => _project.SelectedPart;
    private AvatarPartDefinition Current => _project.Parts[CurrentType];
    private BitmapToolMode _toolMode = BitmapToolMode.Selection;
    private WriteableBitmap? _workingBitmap;
    private byte[]? _workingPixels;
    private int _workingStride;
    private string? _workingSourcePath;
    private bool _bitmapStroke;
    private bool _movingSelection;
    private Point _selectionMoveStart;
    private List<Point> _selectionMoveOriginal = [];
    private Point _selectionMovePivot;
    private Point _selectionMoveEndJoint;
    private bool _rotatingSelection;
    private bool _overSelectorManipulation;
    private Point _rotationCenter;
    private double _rotationStartPointerAngle;
    private double _rotationStartSelectionAngle;
    private bool _rotatingPreviewPart;
    private Point _previewRotationCenter;
    private double _previewRotationStartPointerAngle;
    private double _previewRotationStartPartAngle;
    private bool _uiReady;
    private Point _lastBitmapPoint;
    private Color _drawingColor = Colors.Black;

    public VisualPartEditorWindow(
        string? visualObjectName = null,
        Action<string>? exportCompleted = null,
        IEnumerable<string>? expectedPartNames = null,
        bool loadLastProject = true,
        string visualObjectType = "VisualObject",
        string? initialProjectPath = null,
        Action<string>? projectPathChanged = null,
        bool isolateSelectedPart = false,
        bool showExtractedParts = false
    )
    {
        InitializeComponent();
        _uiReady = true;
        _exportCompleted = exportCompleted;
        _expectedPartNames = expectedPartNames?.ToArray() ?? [];
        _visualObjectType = string.IsNullOrWhiteSpace(visualObjectType) ? "VisualObject" : visualObjectType.Trim();
        _project.VisualObjectType = _visualObjectType;
        _initialProjectPath = initialProjectPath;
        _projectPathChanged = projectPathChanged;
        _showExtractedParts = showExtractedParts;
        _isolateSelectedPart = isolateSelectedPart;
        _isolateSelectedPartButton.IsChecked = isolateSelectedPart;
        if (!string.IsNullOrWhiteSpace(visualObjectName))
            _project.Name = visualObjectName;
        _project.EnsureParts(_expectedPartNames);
        RefreshOverlayParts();
        _overlayPart.SelectedIndex = 0;
        _viewMode.ItemsSource = new[] { "Original Image", "Reassembled Visual Object", "Overlay" };
        _viewMode.SelectedIndex = 1;
        _previewBackground.SelectedIndex = 0;
        RefreshPartList();
        SetToolCursor("/Images/PolygonIcon.png");
        if (expectedPartNames != null && loadLastProject)
            Loaded += InitialProjectLoad;
    }

    private void RefreshTestBenchClick(object sender, RoutedEventArgs e) => RefreshTestBench();

    private void PreviewBackgroundChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_previewBackground.SelectedItem is not ComboBoxItem item)
            return;
        Brush background = item.Tag?.ToString() switch
        {
            "Light" => Brushes.White,
            "Gray" => new SolidColorBrush(Color.FromRgb(128, 128, 128)),
            "Dark" => new SolidColorBrush(Color.FromRgb(36, 40, 45)),
            _ => (Brush)FindResource("EditorCheckerboard"),
        };
        if (_editorArea != null) _editorArea.Background = background;
        if (_previewCanvas != null) _previewCanvas.Background = background;
        if (_assembly != null) _assembly.Background = background;
    }

    private void RefreshTestBench()
    {
        _genericTestPart.ItemsSource = _project.Parts.Keys.OrderBy(x => x).ToArray();
        if (_genericTestPart.SelectedIndex < 0 && _genericTestPart.Items.Count > 0)
            _genericTestPart.SelectedIndex = 0;

        VisualPartConfiguration body = PreviewConfiguration("Body")
            ?? new VisualPartConfiguration { Name = "Body", Width = 1, Height = 1 };
        _airplaneTest.ApplySettings(new AirplaneSettings
        {
            Body = body,
            LeftWing = PreviewConfiguration("LeftWing"),
            RightWing = PreviewConfiguration("RightWing"),
            LeftPropeller = PreviewConfiguration("LeftPropeller"),
            RightPropeller = PreviewConfiguration("RightPropeller"),
            Door = PreviewConfiguration("Door"),
            LandingGear = PreviewConfiguration("LandingGear"),
            LandingGearParts = _project.Parts.Keys
                .Where(name => name.StartsWith("LandingGear", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(name, "LandingGear", StringComparison.OrdinalIgnoreCase))
                .Select(PreviewConfiguration)
                .OfType<VisualPartConfiguration>()
                .ToArray(),
        });

        _constructionTest.ApplySettings(new ConstructionMachineSettings
        {
            DesignWidth = _source?.PixelWidth ?? 300,
            DesignHeight = _source?.PixelHeight ?? 220,
            Base = body,
            Boom = PreviewConfiguration("Boom"),
            Arm = PreviewConfiguration("Stick") ?? PreviewConfiguration("Arm"),
            Bucket = PreviewConfiguration("Bucket") ?? PreviewConfiguration("Blade"),
        });

        _avatarTest.ApplySettings(CreateAvatarTestSettings());
        if (_project.Parts.ContainsKey("LeftPropeller") || _project.Parts.ContainsKey("RightPropeller"))
            _controlTestTabs.SelectedItem = _airplaneTestTab;
        else if (_project.Parts.ContainsKey("Head"))
            _controlTestTabs.SelectedItem = _avatarTestTab;
        else if (_project.Parts.ContainsKey("Boom") || _project.Parts.ContainsKey("Bucket"))
            _controlTestTabs.SelectedItem = _constructionTestTab;
    }

    private VisualPartConfiguration? PreviewConfiguration(string name)
    {
        if (!_project.Parts.TryGetValue(name, out AvatarPartDefinition? definition))
            return null;
        BitmapSource? source = GetPartSource(definition);
        ExtractedAvatarPart? extracted = source is null ? null : _extractor.Extract(source, definition);
        if (extracted is null)
            return null;
        BitmapSource bitmap = _cleanedParts.TryGetValue(name, out BitmapSource? cleaned)
            ? cleaned : extracted.Bitmap;
        string imagePath = WriteTestPartImage(name, bitmap);
        return new VisualPartConfiguration
        {
            Name = name,
            ImagePath = imagePath,
            X = extracted.X,
            Y = extracted.Y,
            Width = bitmap.PixelWidth,
            Height = bitmap.PixelHeight,
            PivotX = bitmap.PixelWidth == 0 ? .5 : extracted.PivotX / bitmap.PixelWidth,
            PivotY = bitmap.PixelHeight == 0 ? .5 : extracted.PivotY / bitmap.PixelHeight,
            InitialAngle = definition.InitialAngle,
            ZOrder = definition.ZOrder,
        };
    }

    private string WriteTestPartImage(string name, BitmapSource bitmap)
    {
        string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "CatoriStudio", "VisualPartTestBench");
        Directory.CreateDirectory(folder);
        string safeName = string.Concat(name.Select(c => System.IO.Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        string path = System.IO.Path.Combine(folder, $"{safeName}.png");
        using var stream = File.Create(path);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        encoder.Save(stream);
        return path;
    }

    private PersonAvatarSettings CreateAvatarTestSettings()
    {
        var settings = PersonAvatarSettings.CreateDefault();
        settings.Name = _project.Name;
        settings.DesignWidth = _source?.PixelWidth ?? 300;
        settings.DesignHeight = _source?.PixelHeight ?? 400;
        settings.Body = AvatarSetting("Body");
        settings.Head = AvatarSetting("Head");
        settings.LeftArm = AvatarSetting("LeftUpperArm");
        settings.LeftForearm = AvatarSetting("LeftLowerArm");
        settings.RightArm = AvatarSetting("RightUpperArm");
        settings.RightForearm = AvatarSetting("RightLowerArm");
        settings.LeftLeg = AvatarSetting("LeftUpperLeg");
        settings.LeftLowerLeg = AvatarSetting("LeftLowerLeg");
        settings.RightLeg = AvatarSetting("RightUpperLeg");
        settings.RightLowerLeg = AvatarSetting("RightLowerLeg");
        return settings;
    }

    private AvatarPartSettings AvatarSetting(string name)
    {
        VisualPartConfiguration? part = PreviewConfiguration(name);
        return part is null ? new AvatarPartSettings() : new AvatarPartSettings
        {
            ImagePath = part.ImagePath ?? string.Empty,
            X = part.X, Y = part.Y, Width = part.Width, Height = part.Height,
            PivotX = part.PivotX, PivotY = part.PivotY,
            InitialAngle = part.InitialAngle, ZIndex = part.ZOrder,
        };
    }

    private async void TestSpinPropellersClick(object sender, RoutedEventArgs e) => await _airplaneTest.SpinPropellersAsync(4, TimeSpan.FromSeconds(1));
    private async void TestOpenDoorClick(object sender, RoutedEventArgs e) => await _airplaneTest.SetDoorOpenAsync(true, TimeSpan.FromMilliseconds(500));
    private async void TestCloseDoorClick(object sender, RoutedEventArgs e) => await _airplaneTest.SetDoorOpenAsync(false, TimeSpan.FromMilliseconds(500));
    private async void TestGearDownClick(object sender, RoutedEventArgs e) => await _airplaneTest.SetLandingGearAsync(true, TimeSpan.FromMilliseconds(500));
    private async void TestGearUpClick(object sender, RoutedEventArgs e) => await _airplaneTest.SetLandingGearAsync(false, TimeSpan.FromMilliseconds(500));
    private void TestAirplaneResetClick(object sender, RoutedEventArgs e) => _airplaneTest.Reset();
    private async void TestAvatarIdleClick(object sender, RoutedEventArgs e) => await _avatarTest.PlayActivityAsync(PersonActivity.Idle);
    private async void TestAvatarWalkClick(object sender, RoutedEventArgs e) => await _avatarTest.PlayActivityAsync(PersonActivity.Walk);
    private async void TestAvatarWorkClick(object sender, RoutedEventArgs e) => await _avatarTest.PlayActivityAsync(PersonActivity.Work);
    private async void TestRaiseBoomClick(object sender, RoutedEventArgs e) => await _constructionTest.RaiseBoomAsync(TimeSpan.FromMilliseconds(400));
    private async void TestLowerBoomClick(object sender, RoutedEventArgs e) => await _constructionTest.LowerBoomAsync(TimeSpan.FromMilliseconds(400));
    private async void TestRaiseArmClick(object sender, RoutedEventArgs e) => await _constructionTest.RaiseArmAsync(TimeSpan.FromMilliseconds(400));
    private async void TestLowerArmClick(object sender, RoutedEventArgs e) => await _constructionTest.LowerArmAsync(TimeSpan.FromMilliseconds(400));
    private async void TestOpenAttachmentClick(object sender, RoutedEventArgs e) => await _constructionTest.OpenAttachmentAsync(TimeSpan.FromMilliseconds(400));
    private async void TestCloseAttachmentClick(object sender, RoutedEventArgs e) => await _constructionTest.CloseAttachmentAsync(TimeSpan.FromMilliseconds(400));
    private void TestConstructionResetClick(object sender, RoutedEventArgs e) => _constructionTest.Reset();

    private async void TestGenericAnimationClick(object sender, RoutedEventArgs e)
    {
        if (_genericTestPart.SelectedItem is not string partName)
            return;
        int duration = int.TryParse(_genericTestDuration.Text, out int value) ? Math.Max(0, value) : 500;
        var pose = new VisualPartPose(new Dictionary<string,double> { [partName] = _genericTestAngle.Value });
        VisualPartAnimatorUC? animator = _airplaneTest.Animator.ContainsPart(partName) ? _airplaneTest.Animator
            : _constructionTest.Animator.ContainsPart(partName) ? _constructionTest.Animator
            : _avatarTest.Animator.ContainsPart(partName) ? _avatarTest.Animator : null;
        if (animator is not null)
            await animator.AnimateToPoseAsync(pose, TimeSpan.FromMilliseconds(duration));
    }

    private void InitialProjectLoad(object sender, RoutedEventArgs e)
    {
        Loaded -= InitialProjectLoad;
        string lastProjectPath = _initialProjectPath is not null
            ? _initialProjectPath : GlobalMainItems.AppSettings.LastAvatarProjectPath;
        if (File.Exists(lastProjectPath) && LoadProjectFile(lastProjectPath, false))
            return;

        var dialog = new OpenFileDialog
        {
            Title = "Open an existing visual part project",
            Filter = "Visual part project|*.visualparts.json|Legacy avatar project|*.avatarproj.json|JSON|*.json",
        };
        if (dialog.ShowDialog(this) == true)
            LoadProjectFile(dialog.FileName, true);
    }

    private void AddPartClick(object sender, RoutedEventArgs e)
    {
        AddPartFromInput();
    }

    private void NewPartNameKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }
        AddPartFromInput();
        e.Handled = true;
    }

    private void AddPartFromInput()
    {
        string partName = _newPartNameTextBox.Text;
        if (string.IsNullOrWhiteSpace(partName))
        {
            return;
        }
        if (_project.Parts.ContainsKey(partName))
        {
            StudioMessageBox.Show($"A visual part named '{partName}' already exists.", Title);
            return;
        }
        _project.EnsureParts([partName]);
        _project.SelectedPart = partName;
        _newPartNameTextBox.Clear();
        SetDirty(true);
        RefreshAll();
    }

    private void RefreshOverlayParts()
    {
        string? selected = _overlayPart.SelectedItem?.ToString();
        _overlayPart.ItemsSource = new[] { "None" }
            .Concat(_project.Parts.Keys.OrderBy(name => name))
            .ToArray();
        _overlayPart.SelectedItem = _overlayPart.Items.Contains(selected)
            ? selected
            : "None";
    }

    private static TextBlock Label(string text) =>
        new()
        {
            Text = text,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 5, 0, 2),
        };

    private void SetPivotClick(object sender, RoutedEventArgs e)
    {
        ActivateSelectionTool();
        // Completed parts hide their selection and pivot. Enter visible edit mode
        // before asking for the new pivot so the placement is immediately apparent.
        _showSelection = true;
        _setPivot = true;
        _setEndJoint = false;
        _overHandle = false;
        _overSelectorManipulation = false;
        SetToolCursor("/Images/SetPivotIcon.png");
        RefreshGeometry();
        _surface.CaptureMouse();
    }

    private void SetEndJointClick(object sender, RoutedEventArgs e)
    {
        ActivateSelectionTool();
        _showSelection = true;
        _setEndJoint = true;
        _setPivot = false;
        _overHandle = false;
        _overSelectorManipulation = false;
        SetToolCursor("/Images/SetPivotIcon.png");
        RefreshGeometry();
        _surface.CaptureMouse();
    }

    private void IsolateSelectedPartChanged(object sender, RoutedEventArgs e)
    {
        bool wasDirty = _isDirty;
        _isolateSelectedPart = _isolateSelectedPartButton.IsChecked == true;
        RefreshIsolatedPart();
        SetDirty(wasDirty);
    }

    private void CompletePartClick(object sender, RoutedEventArgs e)
    {
        if (!Current.HasPivot)
        {
            StudioMessageBox.Show("Set the part pivot before completing it.", Title);
            return;
        }
        bool completingFromCleanedAsset = !Current.HasSelection;
        PushUndo();
        if (completingFromCleanedAsset && !TryCreateSelectionFromCleanedAsset(Current))
        {
            _undo.Pop();
            StudioMessageBox.Show(
                "Create a selection first, or add a cleaned part image and set its pivot.",
                Title
            );
            return;
        }
        Current.IsComplete = true;
        if (!completingFromCleanedAsset)
            InvalidateCurrentCleanedPart();
        _showSelection = false;
        SetDirty(true);
        RefreshAll();
    }

    private bool TryCreateSelectionFromCleanedAsset(AvatarPartDefinition definition)
    {
        if (!_cleanedParts.TryGetValue(definition.Name, out BitmapSource? cleaned)
            || !definition.HasPivot
            || cleaned.PixelWidth <= 0
            || cleaned.PixelHeight <= 0)
            return false;

        double pivotRatioX = .5;
        double pivotRatioY = .5;
        string counterpartName = definition.Name.StartsWith("Left", StringComparison.OrdinalIgnoreCase)
            ? $"Right{definition.Name[4..]}"
            : definition.Name.StartsWith("Right", StringComparison.OrdinalIgnoreCase)
                ? $"Left{definition.Name[5..]}"
                : string.Empty;
        if (!string.IsNullOrWhiteSpace(counterpartName)
            && _project.Parts.TryGetValue(counterpartName, out AvatarPartDefinition? counterpart)
            && counterpart.Width > 0
            && counterpart.Height > 0
            && counterpart.HasPivot)
        {
            pivotRatioX = Math.Clamp(
                (counterpart.PivotSourceX - counterpart.OriginalX) / counterpart.Width,
                0,
                1
            );
            pivotRatioY = Math.Clamp(
                (counterpart.PivotSourceY - counterpart.OriginalY) / counterpart.Height,
                0,
                1
            );
        }

        int left = (int)Math.Round(definition.PivotSourceX - cleaned.PixelWidth * pivotRatioX);
        int top = (int)Math.Round(definition.PivotSourceY - cleaned.PixelHeight * pivotRatioY);
        definition.SelectionShape = AvatarSelectionShape.Rectangle;
        definition.SelectionRotationDegrees = 0;
        definition.Polygon =
        [
            new AvatarPoint(left, top),
            new AvatarPoint(left + cleaned.PixelWidth, top + cleaned.PixelHeight),
        ];
        definition.OriginalX = left;
        definition.OriginalY = top;
        definition.Width = cleaned.PixelWidth;
        definition.Height = cleaned.PixelHeight;
        return true;
    }

    private void EditPartClick(object sender, RoutedEventArgs e)
    {
        if (!Current.HasSelection)
        {
            StudioMessageBox.Show("This part does not have a selection yet.", Title);
            return;
        }
        PushUndo();
        Current.IsComplete = false;
        _showSelection = true;
        RefreshAll();
    }

    private void SurfacePreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if ((!_setPivot && !_setEndJoint) || _source == null)
            return;
        Point point = GetSourceImagePoint(e);
        bool wasComplete = Current.IsComplete;
        PushUndo();
        if (_setEndJoint)
        {
            Current.EndJointSourceX = point.X;
            Current.EndJointSourceY = point.Y;
            Current.HasEndJoint = true;
        }
        else
        {
            Current.PivotSourceX = point.X;
            Current.PivotSourceY = point.Y;
            Current.HasPivot = true;
        }
        Current.IsComplete = wasComplete;
        _setPivot = false;
        _setEndJoint = false;
        if (_surface.IsMouseCaptured)
            _surface.ReleaseMouseCapture();
        _showSelection = true;
        ActivateSelectionTool();
        RefreshSelectionVisuals();
        e.Handled = true;
    }

    private void SelectionToolClick(object sender, RoutedEventArgs e)
    {
        ActivateSelectionTool();
        _showSelection = true;
        if (
            sender is Button { Tag: string value }
            && Enum.TryParse(value, out AvatarSelectionShape shape)
        )
            SetSelectionShape(shape);
        RefreshSelectionVisuals();
    }

    private void ActivateSelectionTool()
    {
        _toolMode = BitmapToolMode.Selection;
        _brushCursor.Visibility = Visibility.Collapsed;
        SetToolCursor(
            Current.SelectionShape switch
            {
                AvatarSelectionShape.Rectangle => "/Images/RectangleIcon.png",
                AvatarSelectionShape.Ellipse => "/Images/EllipissIcon.png",
                _ => "/Images/PolygonIcon.png",
            }
        );
        RefreshGeometry();
    }

    private void ZoomChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_uiReady)
            return;
        if (_surface.LayoutTransform is ScaleTransform scale)
            scale.ScaleX = scale.ScaleY = e.NewValue;
    }

    private void EditorPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        double previousZoom = _zoom.Value;
        double zoomStep = e.Delta > 0 ? 1.1 : 1 / 1.1;
        double nextZoom = Math.Clamp(
            previousZoom * zoomStep,
            _zoom.Minimum,
            _zoom.Maximum
        );
        if (Math.Abs(nextZoom - previousZoom) < 0.0001)
        {
            e.Handled = true;
            return;
        }

        Point pointer = e.GetPosition(_editorScrollViewer);
        double sourceX = (_editorScrollViewer.HorizontalOffset + pointer.X) / previousZoom;
        double sourceY = (_editorScrollViewer.VerticalOffset + pointer.Y) / previousZoom;
        _zoom.Value = nextZoom;
        _editorScrollViewer.UpdateLayout();
        _editorScrollViewer.ScrollToHorizontalOffset(sourceX * nextZoom - pointer.X);
        _editorScrollViewer.ScrollToVerticalOffset(sourceY * nextZoom - pointer.Y);
        e.Handled = true;
    }

    private void OverlayChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_uiReady)
            RefreshEditor();
    }

    private void OpacityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_uiReady)
            _neighborImage.Opacity = e.NewValue;
    }

    private void ViewModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_uiReady)
            RefreshAssembly();
    }

    private void PoseChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        _poseValue.Text = $"{e.NewValue:0}°";
        if (!_uiReady)
        {
            return;
        }
        Current.InitialAngle = e.NewValue;
        SetDirty(true);
        RefreshPreview();
        RefreshAssembly();
    }

    private void WindowKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Z && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            Undo(sender, new RoutedEventArgs());
            e.Handled = true;
        }
    }

    private void ColorTextKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ApplyColorText();
            Keyboard.ClearFocus();
        }
    }

    private void ColorTextChanged(object sender, RoutedEventArgs e) => ApplyColorText();

    private void ApplyColorText()
    {
        try
        {
            if (ColorConverter.ConvertFromString(_colorText.Text) is Color color)
            {
                _drawingColor = color;
                _currentColorSwatch.Background = new SolidColorBrush(color);
            }
        }
        catch
        {
            _colorText.Text = $"#{_drawingColor.R:X2}{_drawingColor.G:X2}{_drawingColor.B:X2}";
        }
    }

    private void LoadImage(object? s, RoutedEventArgs e)
    {
        var d = new OpenFileDialog { Filter = "PNG image|*.png", Multiselect = false };
        if (d.ShowDialog() != true)
            return;
        if (_project.Parts.Count == 0)
        {
            StudioMessageBox.Show("Add a visual part before assigning an image.", Title);
            return;
        }
        if (_project.SourceImagePaths.Count == 0)
        {
            if (string.IsNullOrWhiteSpace(_project.Name) || _project.Name == "New Visual Object")
                _project.Name = System.IO.Path.GetFileNameWithoutExtension(d.FileName);
            _project.SourceImagePath = d.FileName;
        }
        _project.SourceImagePaths.Add(d.FileName);
        _project.SourceImagePaths = _project
            .SourceImagePaths.Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        LoadSource(d.FileName);
        if (string.IsNullOrWhiteSpace(Current.SourceImagePath))
            Current.SourceImagePath = d.FileName;
        RefreshSourcePicker();
        _undo.Clear();
        RefreshAll();
    }

    private void LoadSource(string path)
    {
        if (!_sources.TryGetValue(path, out var cached))
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            image.UriSource = new Uri(path);
            image.EndInit();
            image.Freeze();
            cached = ToWritable(image);
            _sources[path] = cached;
        }
        SetWorkingSource(path, cached);
    }

    private void OpenProject(object? s, RoutedEventArgs e)
    {
        var d = new OpenFileDialog { Filter = "Visual part project|*.visualparts.json|Legacy avatar project|*.avatarproj.json|JSON|*.json" };
        if (d.ShowDialog() != true)
            return;
        LoadProjectFile(d.FileName, true);
    }

    private bool LoadProjectFile(string path, bool showErrors)
    {
        try
        {
            AvatarProject loadedProject = AvatarProject.Load(path);
            string detectedType = DetectVisualObjectType(loadedProject);
            if (!string.Equals(_visualObjectType, "VisualObject", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(detectedType)
                && !string.Equals(detectedType, _visualObjectType, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"This is a {detectedType} visual-parts project, not an {_visualObjectType} project.");
            _project = loadedProject;
            _project.VisualObjectType = _visualObjectType;
            _project.EnsureParts(_expectedPartNames);
            _projectPath = path;
            _sources.Clear();
            _cleanedParts.Clear();
            if (!string.IsNullOrWhiteSpace(_project.SourceImagePath))
                LoadSource(_project.SourceImagePath);
            foreach (AvatarPartDefinition definition in _project.Parts.Values)
            {
                if (!TryLoadCleanedAsset(definition))
                    continue;
                if (definition.Polygon.Count == 0
                    && definition.Width > 0 && definition.Height > 0)
                {
                    definition.SelectionShape = AvatarSelectionShape.Rectangle;
                    definition.Polygon =
                    [
                        new AvatarPoint(definition.OriginalX, definition.OriginalY),
                        new AvatarPoint(definition.OriginalX + definition.Width,
                            definition.OriginalY + definition.Height),
                    ];
                    definition.SelectionRotationDegrees = 0;
                    definition.IsComplete = definition.HasPivot;
                }
            }
            RefreshSourcePicker();
            PersistLastProjectPath(path);
            _projectPathChanged?.Invoke(path);
            _undo.Clear();
            SetDirty(false);
            RefreshAll();
            Dispatcher.BeginInvoke(new Action(RefreshTestBench));
            return true;
        }
        catch (Exception ex)
        {
            if (showErrors)
                StudioMessageBox.Show(ex.Message, Title);
            return false;
        }
    }

    private static string DetectVisualObjectType(AvatarProject project)
    {
        if (!string.IsNullOrWhiteSpace(project.VisualObjectType))
            return project.VisualObjectType;
        string[] names = project.Parts.Keys.ToArray();
        if (names.Any(name => name.Contains("Propeller", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Wing", StringComparison.OrdinalIgnoreCase)
            || name.Equals("LandingGear", StringComparison.OrdinalIgnoreCase)))
            return "Airplane";
        if (names.Any(name => name.Equals("Head", StringComparison.OrdinalIgnoreCase))
            && names.Any(name => name.Contains("UpperArm", StringComparison.OrdinalIgnoreCase)
                || name.Contains("UpperLeg", StringComparison.OrdinalIgnoreCase)))
            return "Avatar";
        return string.Empty;
    }

    private void SaveProject(object? s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_projectPath))
        {
            SaveProjectAsCore();
            return;
        }
        SaveProjectCore();
    }

    private void SaveProjectAs(object? s, RoutedEventArgs e)
    {
        SaveProjectAsCore();
    }

    private bool SaveProjectAsCore(bool showConfirmation = true)
    {
        var d = new SaveFileDialog
        {
            Filter = "Visual part project|*.visualparts.json",
            FileName = $"{_project.Name}.visualparts.json",
        };
        if (d.ShowDialog() != true)
            return false;
        _projectPath = d.FileName;
        return SaveProjectCore(showConfirmation);
    }

    private bool SaveProjectCore(bool showConfirmation = true)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_project.ExportFolder)
                && !string.IsNullOrWhiteSpace(_projectPath))
            {
                string projectDirectory = System.IO.Path.GetDirectoryName(_projectPath)
                    ?? AppDomain.CurrentDomain.BaseDirectory;
                string projectName = System.IO.Path.GetFileNameWithoutExtension(_projectPath);
                _project.ExportFolder = System.IO.Path.Combine(projectDirectory, $"{projectName}.assets");
            }
            PersistCleanedParts();
            _project.Save(_projectPath!);
            PersistLastProjectPath(_projectPath!);
            _projectPathChanged?.Invoke(_projectPath!);
            SetDirty(false);
            bool exported = ExportUpdatedAvatar();
            if (showConfirmation)
            {
                string message = exported
                    ? $"Avatar part project saved and avatar exported to\n{_project.ExportFolder}"
                    : "Avatar part project saved. Set an export folder to update the Avatar Designer.";
                StudioMessageBox.Show(message, Title);
            }
            return true;
        }
        catch (Exception ex)
        {
            StudioMessageBox.Show(ex.Message, Title);
            return false;
        }
    }

    private void WindowClosing(object? sender, CancelEventArgs e)
    {
        if (!_isDirty)
            return;
        MessageBoxResult result = StudioMessageBox.Show(
            "Save changes to this avatar project before closing?",
            "Visual Part Editor",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question
        );
        if (result == MessageBoxResult.Cancel)
        {
            e.Cancel = true;
            return;
        }
        if (result == MessageBoxResult.No)
            return;
        bool saved = string.IsNullOrWhiteSpace(_projectPath)
            ? SaveProjectAsCore(false)
            : SaveProjectCore(false);
        e.Cancel = !saved;
    }

    private void SetDirty(bool dirty)
    {
        _isDirty = dirty;
        Title = dirty ? "Visual Part Editor *" : "Visual Part Editor";
    }

    private static void PersistLastProjectPath(string path)
    {
        GlobalMainItems.AppSettings.LastAvatarProjectPath = path;
        string settingsPath = System.IO.Path.Combine(
            CatoriInterfaces.CatoriDataPaths.StudioRoot,
            "appsettings.json"
        );
        JsonObject settings = File.Exists(settingsPath)
            ? JsonNode.Parse(File.ReadAllText(settingsPath)) as JsonObject ?? new JsonObject()
            : new JsonObject();
        settings[nameof(AppSettings.LastAvatarProjectPath)] = path;
        File.WriteAllText(
            settingsPath,
            settings.ToJsonString(new JsonSerializerOptions { WriteIndented = true })
        );
    }

    private void ProjectSettings(object? sender, RoutedEventArgs e)
    {
        string originalProjectJson = JsonSerializer.Serialize(_project, AvatarProject.JsonOptions);
        var name = new TextBox { Text = _project.Name, Margin = new Thickness(0, 3, 0, 8) };
        var sourceImage = new TextBox
        {
            Text = _project.SourceImagePath,
            Margin = new Thickness(0, 3, 0, 8),
        };
        var chooseSourceImage = new Button
        {
            Content = "Choose Main Source Image...",
            Margin = new Thickness(0, 0, 0, 12),
        };
        chooseSourceImage.Click += (_, _) =>
        {
            var dialog = new OpenFileDialog
            {
                Filter = "PNG image|*.png|Image files|*.png;*.jpg;*.jpeg;*.bmp;*.webp",
            };
            if (dialog.ShowDialog() == true)
                sourceImage.Text = dialog.FileName;
        };
        var folder = new TextBox
        {
            Text = _project.ExportFolder,
            Margin = new Thickness(0, 3, 0, 8),
        };
        var choose = new Button
        {
            Content = "Choose Export Folder...",
            Margin = new Thickness(0, 0, 0, 12),
        };
        choose.Click += (_, _) =>
        {
            var d = new OpenFolderDialog();
            if (d.ShowDialog() == true)
                folder.Text = d.FolderName;
        };
        var save = new Button
        {
            Content = "Save",
            Width = 85,
            IsDefault = true,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(Label("Avatar name"));
        panel.Children.Add(name);
        panel.Children.Add(Label("Main source image"));
        panel.Children.Add(sourceImage);
        panel.Children.Add(chooseSourceImage);
        panel.Children.Add(Label("Default export folder"));
        panel.Children.Add(folder);
        panel.Children.Add(choose);
        panel.Children.Add(save);
        var window = new Window
        {
            Title = "Avatar Project Settings",
            Owner = this,
            Width = 480,
            Height = 380,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            Content = panel,
        };
        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(name.Text))
                return;
            string sourcePath = sourceImage.Text.Trim();
            if (!string.IsNullOrWhiteSpace(sourcePath) && !File.Exists(sourcePath))
            {
                StudioMessageBox.Show("The main source image was not found.", window.Title);
                return;
            }
            _project.Name = name.Text;
            _project.ExportFolder = folder.Text.Trim();
            if (!string.IsNullOrWhiteSpace(sourcePath))
            {
                _project.SourceImagePath = sourcePath;
                _project.SourceImagePaths = _project
                    .SourceImagePaths.Append(sourcePath)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                if (string.IsNullOrWhiteSpace(Current.SourceImagePath))
                    Current.SourceImagePath = sourcePath;
                LoadSource(sourcePath);
                RefreshSourcePicker();
                RefreshAll();
            }
            if (
                JsonSerializer.Serialize(_project, AvatarProject.JsonOptions)
                != originalProjectJson
            )
                SetDirty(true);
            window.DialogResult = true;
        };
        window.ShowDialog();
    }

    private void RefreshSourcePicker()
    {
        _sourcePicker.ItemsSource = _project.SourceImagePaths.ToList();
        _sourcePicker.SelectedItem = _workingSourcePath ?? _project.SourceImagePath;
    }

    private void SourceChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_sourcePicker.SelectedItem is string path && File.Exists(path))
        {
            LoadSource(path);
            RefreshGeometry();
            RefreshPreview();
        }
    }

    private void AssignSource(object? sender, RoutedEventArgs e)
    {
        if (_sourcePicker.SelectedItem is not string path)
            return;
        PushUndo();
        Current.SourceImagePath = path;
        InvalidateCurrentCleanedPart();
        Current.Polygon.Clear();
        Current.HasPivot = false;
        LoadSource(path);
        RefreshAll();
    }

    private void SetSelectionShape(AvatarSelectionShape shape)
    {
        if (Current.SelectionShape == shape)
            return;
        PushUndo();
        Current.SelectionShape = shape;
        InvalidateCurrentCleanedPart();
        Current.Polygon.Clear();
        Current.HasPivot = false;
        SetToolCursor(
            shape switch
            {
                AvatarSelectionShape.Rectangle => "/Images/RectangleIcon.png",
                AvatarSelectionShape.Ellipse => "/Images/EllipissIcon.png",
                _ => "/Images/PolygonIcon.png",
            }
        );
        RefreshAll();
    }

    private void ExportParts(object? s, RoutedEventArgs e)
    {
        if (_source == null)
            return;
        string folder = _project.ExportFolder;
        if (string.IsNullOrWhiteSpace(folder))
        {
            var d = new OpenFolderDialog { Title = "Export Avatar Parts" };
            if (d.ShowDialog() != true)
                return;
            folder = d.FolderName;
            _project.ExportFolder = folder;
        }
        try
        {
            foreach (string path in _project.SourceImagePaths)
                if (!_sources.ContainsKey(path))
                    LoadSource(path);
            if (!ExportUpdatedAvatar())
            {
                return;
            }
            StudioMessageBox.Show($"Parts and avatar.json exported to\n{folder}", Title);
        }
        catch (Exception ex)
        {
            StudioMessageBox.Show(ex.Message, Title);
        }
    }

    private void SurfaceClick(object sender, MouseButtonEventArgs e)
    {
        if (
            _source == null
            || (e.OriginalSource != _sourceImage && e.OriginalSource != _surface)
        )
            return;
        // Selection geometry is stored in source-bitmap coordinates. Reading the
        // pointer from the outer canvas can introduce an offset when its layout
        // transform is zoomed inside the ScrollViewer.
        Point point = GetSourceImagePoint(e);
        bool wasComplete = Current.IsComplete;
        PushUndo();
        if (_setPivot)
        {
            Current.PivotSourceX = point.X;
            Current.PivotSourceY = point.Y;
            Current.HasPivot = true;
            Current.IsComplete = wasComplete;
            _setPivot = false;
            _showSelection = true;
        }
        else if (Current.SelectionShape != AvatarSelectionShape.Polygon)
        {
            InvalidateCurrentCleanedPart();
            if (Current.Polygon.Count >= 2)
                Current.Polygon.Clear();
            Current.Polygon.Add(new(point.X, point.Y));
        }
        else if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) && Current.Polygon.Count >= 2)
        {
            InvalidateCurrentCleanedPart();
            Current.Polygon.Insert(NearestSegment(point) + 1, new(point.X, point.Y));
        }
        else
        {
            InvalidateCurrentCleanedPart();
            Current.Polygon.Add(new(point.X, point.Y));
        }
        // Never reassign the Image.Source while entering a point. Even assigning
        // the same bitmap can cause WPF to re-arrange the image within the
        // ScrollViewer between the mouse event and marker rendering.
        RefreshSelectionVisuals();
        e.Handled = true;
    }

    private Point GetSourceImagePoint(MouseEventArgs e)
    {
        Point point=GetSurfacePoint(e);
        double width=_workingBitmap?.PixelWidth??_sourceImage.ActualWidth;
        double height=_workingBitmap?.PixelHeight??_sourceImage.ActualHeight;
        return new Point(
            Math.Clamp(point.X,0,width),
            Math.Clamp(point.Y,0,height)
        );
    }

    private Point GetSurfacePoint(MouseEventArgs e)
    {
        // The surface is no longer reloaded during point edits, so WPF can map
        // directly into its stable local coordinate space. LayoutTransform,
        // scrolling, and monitor DPI are already inverted by GetPosition.
        return e.GetPosition(_surface);
    }

    private void SurfaceMouseDown(object sender, MouseButtonEventArgs e)
    {
        Point point = GetSurfacePoint(e);
        UpdateBrushCursor(point);
        UpdateToolCursor(point);
        if (_toolMode == BitmapToolMode.Selection)
        {
            SurfaceClick(sender, e);
            return;
        }
        if (_workingBitmap == null || _workingPixels == null)
            return;
        if (_toolMode == BitmapToolMode.Eyedropper)
        {
            PickColor(point);
            e.Handled = true;
            return;
        }
        PushBitmapUndo();
        _bitmapStroke = true;
        _lastBitmapPoint = point;
        _surface.CaptureMouse();
        ApplyBitmapLine(point, point);
        e.Handled = true;
    }

    private void SelectionMaskMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_toolMode != BitmapToolMode.Selection || Current.Polygon.Count == 0)
            return;
        PushUndo();
        InvalidateCurrentCleanedPart();
        _movingSelection = true;
        _selectionMoveStart = GetSurfacePoint(e);
        _selectionMoveOriginal = Current
            .Polygon.Select(point => new Point(point.X, point.Y))
            .ToList();
        _selectionMovePivot = new Point(Current.PivotSourceX, Current.PivotSourceY);
        _selectionMoveEndJoint = new Point(Current.EndJointSourceX, Current.EndJointSourceY);
        _surface.CaptureMouse();
        e.Handled = true;
    }

    private void RotationHandleMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (Current.Polygon.Count < 2)
            return;
        PushUndo();
        InvalidateCurrentCleanedPart();
        _rotatingSelection = true;
        _rotationCenter = SelectionCenter();
        _rotationStartPointerAngle = PointerAngle(GetSurfacePoint(e), _rotationCenter);
        _rotationStartSelectionAngle = Current.SelectionRotationDegrees;
        _rotationHandle.CaptureMouse();
        e.Handled = true;
    }

    private void RotationHandleMouseMove(object sender, MouseEventArgs e)
    {
        if (!_rotatingSelection || e.LeftButton != MouseButtonState.Pressed)
            return;
        double currentAngle = PointerAngle(GetSurfacePoint(e), _rotationCenter);
        Current.SelectionRotationDegrees = NormalizeAngle(
            _rotationStartSelectionAngle + currentAngle - _rotationStartPointerAngle
        );
        RefreshGeometry();
        RefreshPreview();
        e.Handled = true;
    }

    private void RotationHandleMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_rotatingSelection)
            return;
        _rotatingSelection = false;
        _rotationHandle.ReleaseMouseCapture();
        RefreshSelectionVisuals();
        e.Handled = true;
    }

    private static double PointerAngle(Point point, Point center) =>
        Math.Atan2(point.Y - center.Y, point.X - center.X) * 180 / Math.PI;

    private static double NormalizeAngle(double angle)
    {
        while (angle > 180)
            angle -= 360;
        while (angle < -180)
            angle += 360;
        return angle;
    }

    private void SurfaceMouseMove(object sender, MouseEventArgs e)
    {
        Point point = GetSurfacePoint(e);
        UpdateBrushCursor(point);
        UpdateToolCursor(point);
        if (_movingSelection)
        {
            Vector delta = point - _selectionMoveStart;
            for (int index = 0; index < Current.Polygon.Count; index++)
            {
                Current.Polygon[index].X = _selectionMoveOriginal[index].X + delta.X;
                Current.Polygon[index].Y = _selectionMoveOriginal[index].Y + delta.Y;
            }
            if (Current.HasPivot)
            {
                Current.PivotSourceX = _selectionMovePivot.X + delta.X;
                Current.PivotSourceY = _selectionMovePivot.Y + delta.Y;
            }
            if (Current.HasEndJoint)
            {
                Current.EndJointSourceX = _selectionMoveEndJoint.X + delta.X;
                Current.EndJointSourceY = _selectionMoveEndJoint.Y + delta.Y;
            }
            RefreshGeometry();
            RefreshPreview();
            e.Handled = true;
            return;
        }
        if (!_bitmapStroke || e.LeftButton != MouseButtonState.Pressed)
            return;
        ApplyBitmapLine(_lastBitmapPoint, point);
        _lastBitmapPoint = point;
        e.Handled = true;
    }

    private void SurfaceMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_movingSelection)
        {
            _movingSelection = false;
            _surface.ReleaseMouseCapture();
            RefreshAll();
            e.Handled = true;
            return;
        }
        if (!_bitmapStroke)
            return;
        _bitmapStroke = false;
        _surface.ReleaseMouseCapture();
        RefreshPreview();
        RefreshAssembly();
        e.Handled = true;
    }

    private void SurfaceMouseLeave(object sender, MouseEventArgs e)
    {
        if (!_bitmapStroke)
            _brushCursor.Visibility = Visibility.Collapsed;
        _toolCursorImage.Visibility = Visibility.Collapsed;
    }

    private void SetToolCursor(string imagePath)
    {
        _toolCursorImage.Source = new BitmapImage(new Uri(imagePath, UriKind.Relative));
        _surface.Cursor = Cursors.None;
    }

    private void SelectorManipulationEnter(object sender, MouseEventArgs e)
    {
        if (_toolMode != BitmapToolMode.Selection || _setPivot)
            return;
        _overSelectorManipulation = true;
        _toolCursorImage.Visibility = Visibility.Collapsed;
        _surface.Cursor = Cursors.None;
        Point point = GetSurfacePoint(e);
        PositionCrosshair(point);
    }

    private void SelectorManipulationLeave(object sender, MouseEventArgs e)
    {
        if (_toolMode != BitmapToolMode.Selection || _setPivot)
            return;
        _overSelectorManipulation = false;
        _surface.Cursor = Cursors.None;
        _crosshairCursor.Visibility = Visibility.Collapsed;
    }

    private void HandleCursorEnter(object sender, MouseEventArgs e)
    {
        if (_toolMode != BitmapToolMode.Selection || _setPivot)
            return;
        _overHandle = true;
        _overSelectorManipulation = true;
        _toolCursorImage.Visibility = Visibility.Collapsed;
        _crosshairCursor.Visibility = Visibility.Collapsed;
    }

    private void HandleCursorLeave(object sender, MouseEventArgs e)
    {
        if (_toolMode != BitmapToolMode.Selection || _setPivot)
            return;
        _overHandle = false;
        _overSelectorManipulation = false;
        _crosshairCursor.Visibility = Visibility.Collapsed;
        UpdateToolCursor(GetSurfacePoint(e));
    }

    private void UpdateToolCursor(Point point)
    {
        if (_setPivot)
        {
            _crosshairCursor.Visibility = Visibility.Collapsed;
            Canvas.SetLeft(_toolCursorImage, point.X - _toolCursorImage.Width / 2);
            Canvas.SetTop(_toolCursorImage, point.Y - _toolCursorImage.Height / 2);
            _toolCursorImage.Visibility = Visibility.Visible;
            return;
        }
        if (_overHandle)
        {
            _toolCursorImage.Visibility = Visibility.Collapsed;
            _crosshairCursor.Visibility = Visibility.Collapsed;
            return;
        }
        if (_overSelectorManipulation)
        {
            _toolCursorImage.Visibility = Visibility.Collapsed;
            PositionCrosshair(point);
            return;
        }
        if (_toolMode == BitmapToolMode.Selection)
        {
            _toolCursorImage.Visibility = Visibility.Collapsed;
            PositionCrosshair(point);
            return;
        }
        _crosshairCursor.Visibility = Visibility.Collapsed;
        Canvas.SetLeft(_toolCursorImage, point.X + 8);
        Canvas.SetTop(_toolCursorImage, point.Y + 8);
        _toolCursorImage.Visibility = Visibility.Visible;
    }

    private void PositionCrosshair(Point point)
    {
        Canvas.SetLeft(_crosshairCursor, point.X - 15);
        Canvas.SetTop(_crosshairCursor, point.Y - 15);
        _crosshairCursor.Visibility = Visibility.Visible;
    }

    private void UpdateBrushCursor(Point point)
    {
        if (
            _toolMode
            is not BitmapToolMode.Eraser
                and not BitmapToolMode.AutoReplace
                and not BitmapToolMode.Pencil
        )
            return;
        double size = _brushSize.Value;
        _brushCursor.Width = size;
        _brushCursor.Height = size;
        Canvas.SetLeft(_brushCursor, point.X - size / 2);
        Canvas.SetTop(_brushCursor, point.Y - size / 2);
        _brushCursor.Visibility = Visibility.Visible;
    }

    private void ApplyBitmapLine(Point from, Point to)
    {
        double distance = (to - from).Length;
        double step = Math.Max(1, _brushSize.Value / 4);
        int count = Math.Max(1, (int)Math.Ceiling(distance / step));
        for (int i = 0; i <= count; i++)
        {
            double t = (double)i / count;
            ApplyBitmapDab(new Point(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t));
        }
        CommitWorkingPixels();
    }

    private void ApplyBitmapDab(Point point)
    {
        if (_workingBitmap == null || _workingPixels == null)
            return;
        int cx = (int)Math.Round(point.X),
            cy = (int)Math.Round(point.Y),
            radius = Math.Max(1, (int)Math.Round(_brushSize.Value / 2));
        int minX = Math.Max(0, cx - radius),
            maxX = Math.Min(_workingBitmap.PixelWidth - 1, cx + radius),
            minY = Math.Max(0, cy - radius),
            maxY = Math.Min(_workingBitmap.PixelHeight - 1, cy + radius);
        int rr = radius * radius;
        for (int y = minY; y <= maxY; y++)
        for (int x = minX; x <= maxX; x++)
        {
            int dx = x - cx,
                dy = y - cy;
            if (dx * dx + dy * dy > rr)
                continue;
            int offset = y * _workingStride + x * 4;
            if (_toolMode == BitmapToolMode.Eraser)
            {
                _workingPixels[offset] =
                    _workingPixels[offset + 1] =
                    _workingPixels[offset + 2] =
                    _workingPixels[offset + 3] =
                        0;
            }
            else if (_toolMode == BitmapToolMode.Pencil)
            {
                _workingPixels[offset] = _drawingColor.B;
                _workingPixels[offset + 1] = _drawingColor.G;
                _workingPixels[offset + 2] = _drawingColor.R;
                _workingPixels[offset + 3] = _drawingColor.A;
            }
            else if (_toolMode == BitmapToolMode.AutoReplace)
                RepairPixel(offset, cx, cy, dx, dy, radius);
        }
    }

    private void RepairPixel(int targetOffset, int cx, int cy, int dx, int dy, int radius)
    {
        if (_workingBitmap == null || _workingPixels == null)
            return;
        double length = Math.Sqrt(dx * dx + dy * dy);
        double ux = length < .5 ? 1 : dx / length,
            uy = length < .5 ? 0 : dy / length;
        int sx = Math.Clamp(
                (int)Math.Round(cx + ux * (radius + 2)),
                0,
                _workingBitmap.PixelWidth - 1
            ),
            sy = Math.Clamp(
                (int)Math.Round(cy + uy * (radius + 2)),
                0,
                _workingBitmap.PixelHeight - 1
            );
        int b = 0,
            g = 0,
            r = 0,
            a = 0,
            count = 0;
        for (int oy = -1; oy <= 1; oy++)
        for (int ox = -1; ox <= 1; ox++)
        {
            int px = Math.Clamp(sx + ox, 0, _workingBitmap.PixelWidth - 1),
                py = Math.Clamp(sy + oy, 0, _workingBitmap.PixelHeight - 1),
                sourceOffset = py * _workingStride + px * 4;
            if (_workingPixels[sourceOffset + 3] == 0)
                continue;
            b += _workingPixels[sourceOffset];
            g += _workingPixels[sourceOffset + 1];
            r += _workingPixels[sourceOffset + 2];
            a += _workingPixels[sourceOffset + 3];
            count++;
        }
        if (count == 0)
            return;
        _workingPixels[targetOffset] = (byte)(b / count);
        _workingPixels[targetOffset + 1] = (byte)(g / count);
        _workingPixels[targetOffset + 2] = (byte)(r / count);
        _workingPixels[targetOffset + 3] = (byte)(a / count);
    }

    private void CommitWorkingPixels()
    {
        if (_workingBitmap == null || _workingPixels == null)
            return;
        _workingBitmap.WritePixels(
            new Int32Rect(0, 0, _workingBitmap.PixelWidth, _workingBitmap.PixelHeight),
            _workingPixels,
            _workingStride,
            0
        );
        _sourceImage.Source = _workingBitmap;
    }

    private void PickColor(Point point)
    {
        if (_workingBitmap == null || _workingPixels == null)
            return;
        int x = Math.Clamp((int)point.X, 0, _workingBitmap.PixelWidth - 1),
            y = Math.Clamp((int)point.Y, 0, _workingBitmap.PixelHeight - 1),
            offset = y * _workingStride + x * 4;
        _drawingColor = Color.FromArgb(
            _workingPixels[offset + 3],
            _workingPixels[offset + 2],
            _workingPixels[offset + 1],
            _workingPixels[offset]
        );
        _currentColorSwatch.Background = new SolidColorBrush(_drawingColor);
        _colorText.Text = $"#{_drawingColor.R:X2}{_drawingColor.G:X2}{_drawingColor.B:X2}";
    }

    private int NearestSegment(Point p)
    {
        double best = double.MaxValue;
        int index = 0;
        for (int i = 0; i < Current.Polygon.Count; i++)
        {
            var a = Current.Polygon[i];
            var b = Current.Polygon[(i + 1) % Current.Polygon.Count];
            double d = DistanceToSegment(p, new(a.X, a.Y), new(b.X, b.Y));
            if (d < best)
            {
                best = d;
                index = i;
            }
        }
        return index;
    }

    private static double DistanceToSegment(Point p, Point a, Point b)
    {
        Vector ab = b - a;
        double length = ab.LengthSquared;
        if (length == 0)
            return (p - a).Length;
        double t = Math.Clamp(Vector.Multiply(p - a, ab) / length, 0, 1);
        return (p - (a + t * ab)).Length;
    }

    private void HandleDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: int index } handle)
            return;
        PushUndo();
        InvalidateCurrentCleanedPart();
        if (
            Current.SelectionShape == AvatarSelectionShape.Polygon
            && Math.Abs(Current.SelectionRotationDegrees) > .001
        )
        {
            Point rotationCenter = SelectionCenter();
            foreach (AvatarPoint point in Current.Polygon)
            {
                Point rotated = RotatePoint(
                    new Point(point.X, point.Y),
                    rotationCenter,
                    Current.SelectionRotationDegrees
                );
                point.X = rotated.X;
                point.Y = rotated.Y;
            }
            Current.SelectionRotationDegrees = 0;
        }
        _dragIndex = index;
        _handleDragCenter = SelectionCenter();
        _handleDragRotation = Current.SelectionRotationDegrees;
        AvatarPoint draggedPoint = Current.Polygon[index];
        Point displayedPoint = RotatePoint(
            new Point(draggedPoint.X, draggedPoint.Y),
            _handleDragCenter,
            _handleDragRotation
        );
        _handleStartPointer = GetSurfacePoint(e);
        _handleStartDisplayPoint = displayedPoint;
        if (Current.Polygon.Count == 2)
        {
            AvatarPoint opposite = Current.Polygon[index == 0 ? 1 : 0];
            _handleFixedOpposite = RotatePoint(
                new Point(opposite.X, opposite.Y),
                _handleDragCenter,
                _handleDragRotation
            );
        }
        handle.CaptureMouse();
        e.Handled = true;
    }

    private void HandleMove(object sender, MouseEventArgs e)
    {
        if (
            sender is not FrameworkElement handle
            || !handle.IsMouseCaptured
            || _dragIndex < 0
            || _dragIndex >= Current.Polygon.Count
            || e.LeftButton != MouseButtonState.Pressed
        )
            return;
        Vector pointerDelta = GetSurfacePoint(e) - _handleStartPointer;
        if (pointerDelta.LengthSquared < 1)
            return;
        Point p = _handleStartDisplayPoint + pointerDelta;
        if (Current.Polygon.Count == 2)
        {
            int oppositeIndex = _dragIndex == 0 ? 1 : 0;
            Point center = new(
                (p.X + _handleFixedOpposite.X) / 2,
                (p.Y + _handleFixedOpposite.Y) / 2
            );
            Vector halfDisplay = (p - _handleFixedOpposite) / 2;
            Vector halfBase = RotateVector(halfDisplay, -_handleDragRotation);
            Point movingBase = center + halfBase;
            Point oppositeBase = center - halfBase;
            Current.Polygon[_dragIndex].X = movingBase.X;
            Current.Polygon[_dragIndex].Y = movingBase.Y;
            Current.Polygon[oppositeIndex].X = oppositeBase.X;
            Current.Polygon[oppositeIndex].Y = oppositeBase.Y;
        }
        else
        {
            p = RotatePoint(p, _handleDragCenter, -_handleDragRotation);
            Current.Polygon[_dragIndex].X = p.X;
            Current.Polygon[_dragIndex].Y = p.Y;
        }
        RefreshGeometry(false);
        Point displayPoint = RotatePoint(
            new Point(Current.Polygon[_dragIndex].X, Current.Polygon[_dragIndex].Y),
            SelectionCenter(),
            Current.SelectionRotationDegrees
        );
        Canvas.SetLeft(handle, displayPoint.X - handle.Width / 2);
        Canvas.SetTop(handle, displayPoint.Y - handle.Height / 2);
        RefreshPreview();
        e.Handled = true;
    }

    private void HandleUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement handle)
            handle.ReleaseMouseCapture();
        _dragIndex = -1;
        RefreshSelectionVisuals();
        e.Handled = true;
    }

    private void HandleRight(object sender, MouseButtonEventArgs e)
    {
        if (
            sender is not FrameworkElement { Tag: int index }
            || index < 0
            || index >= Current.Polygon.Count
        )
            return;
        PushUndo();
        InvalidateCurrentCleanedPart();
        Current.Polygon.RemoveAt(index);
        RefreshSelectionVisuals();
        e.Handled = true;
    }

    private void RefreshSelectionVisuals()
    {
        RefreshGeometry();
        RefreshPreview();
        RefreshAssembly();
    }

    private void InvalidateCurrentCleanedPart()
    {
        _cleanedParts.Remove(CurrentType);
        Current.CleanedImagePath = string.Empty;
    }

    private void PushUndo()
    {
        _undo.Push(new(JsonSerializer.Serialize(Current, AvatarProject.JsonOptions), null, null));
        Current.IsComplete = false;
        SetDirty(true);
    }

    private void PushBitmapUndo()
    {
        if (_workingPixels != null && _workingSourcePath != null)
        {
            _undo.Push(new(null, _workingSourcePath, (byte[])_workingPixels.Clone()));
            Current.IsComplete = false;
            SetDirty(true);
        }
    }

    private void Undo(object? s, RoutedEventArgs e)
    {
        if (_undo.Count == 0)
            return;
        var entry = _undo.Pop();
        if (entry.PartJson != null)
            _project.Parts[CurrentType] = JsonSerializer.Deserialize<AvatarPartDefinition>(
                entry.PartJson,
                AvatarProject.JsonOptions
            )!;
        else if (
            entry.SourcePath != null
            && entry.Pixels != null
            && _sources.TryGetValue(entry.SourcePath, out var source)
        )
        {
            var restored = new WriteableBitmap(
                source.PixelWidth,
                source.PixelHeight,
                source.DpiX,
                source.DpiY,
                PixelFormats.Bgra32,
                null
            );
            int stride = source.PixelWidth * 4;
            restored.WritePixels(
                new Int32Rect(0, 0, source.PixelWidth, source.PixelHeight),
                entry.Pixels,
                stride,
                0
            );
            _sources[entry.SourcePath] = restored;
            if (
                string.Equals(
                    entry.SourcePath,
                    _workingSourcePath,
                    StringComparison.OrdinalIgnoreCase
                )
            )
                SetWorkingSource(entry.SourcePath, restored);
        }
        SetDirty(true);
        _showSelection = !Current.IsComplete;
        RefreshAll();
    }

    private void ResetPartClick(object? sender, RoutedEventArgs e)
    {
        PushUndo();
        string partType = CurrentType;
        int zOrder = Current.ZOrder;
        string sourceImagePath = Current.SourceImagePath;
        _project.Parts[partType] = new AvatarPartDefinition
        {
            Name = partType,
            ZOrder = zOrder,
            SourceImagePath = sourceImagePath,
        };
        _cleanedParts.Remove(partType);
        _showSelection = true;
        _setPivot = false;
        SetDirty(true);
        RefreshAll();
    }

    private void RemoveSelectionClick(object sender, RoutedEventArgs e)
    {
        RemoveCurrentSelection();
    }

    private void RemoveCurrentSelection()
    {
        if (Current.Polygon.Count == 0)
            return;
        PushUndo();
        Current.Polygon.Clear();
        InvalidateCurrentCleanedPart();
        Current.HasPivot = false;
        Current.SelectionRotationDegrees = 0;
        RefreshAll();
    }

    private void ApplyZ(object? s, RoutedEventArgs e)
    {
        if (int.TryParse(_zOrder.Text, out int z))
        {
            PushUndo();
            Current.ZOrder = z;
            RefreshPartList();
            RefreshAssembly();
        }
    }

    private void PartSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_parts.SelectedItem is not PartRow row)
            return;
        _project.SelectedPart = row.Name;
        if (!_cleanedParts.ContainsKey(row.Name) && TryLoadCleanedAsset(Current))
        {
            // A conventionally named asset may have been copied into the assets
            // folder while this project was already open. Adopt it immediately.
            SaveCleanupChanges();
        }
        _showSelection = !Current.IsComplete;
        bool wasReady = _uiReady;
        _uiReady = false;
        _pose.Value = Current.InitialAngle;
        _poseValue.Text = $"{Current.InitialAngle:0}°";
        _uiReady = wasReady;
        if (
            !string.IsNullOrWhiteSpace(Current.SourceImagePath)
            && File.Exists(Current.SourceImagePath)
        )
        {
            LoadSource(Current.SourceImagePath);
            _sourcePicker.SelectedItem = Current.SourceImagePath;
        }
        RefreshEditor();
    }

    private void PartDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_parts.SelectedItem is not PartRow row)
            return;
        AvatarPartDefinition definition = _project.Parts[row.Name];
        if (!definition.IsComplete && !_cleanedParts.ContainsKey(row.Name))
            return;
        BitmapSource? source = GetPartSource(definition);
        ExtractedAvatarPart? extracted = source == null ? null : _extractor.Extract(source, definition);
        if (extracted == null)
            return;

        BitmapSource editBitmap = _cleanedParts.TryGetValue(row.Name, out var cleaned)
            ? cleaned
            : extracted.Bitmap;
        var editor = new VisualPartCleanupWindow(
            row.Name,
            editBitmap,
            extracted.Bitmap,
            _project.CleanupBackground
        )
        {
            Owner = this,
        };
        editor.Closed += (_, _) =>
        {
            bool backgroundChanged = !string.Equals(
                _project.CleanupBackground,
                editor.SelectedBackground,
                StringComparison.OrdinalIgnoreCase
            );
            if (backgroundChanged)
            {
                _project.CleanupBackground = editor.SelectedBackground;
                SetDirty(true);
            }
            if (editor.HasChanges)
            {
                _cleanedParts[definition.Name] = editor.EditedBitmap;
                SetDirty(true);
                RefreshPreview();
                RefreshAssembly();
                ExportUpdatedAvatar();
            }
            if (backgroundChanged || editor.HasChanges)
                SaveCleanupChanges();
        };
        editor.Show();
        e.Handled = true;
    }

    private void CopyPartClick(object sender, RoutedEventArgs e)
    {
        CopySelectedPart();
    }

    private void PastePartClick(object sender, RoutedEventArgs e)
    {
        PasteToSelectedPart();
    }

    private void PartsPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            return;
        }
        if (e.Key == Key.C)
        {
            CopySelectedPart();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.V)
        {
            PasteToSelectedPart();
            e.Handled = true;
        }
    }

    private void CopySelectedPart()
    {
        if (_parts.SelectedItem is not PartRow row)
        {
            return;
        }
        AvatarPartDefinition sourceDefinition = _project.Parts[row.Name];
        string json = JsonSerializer.Serialize(sourceDefinition, AvatarProject.JsonOptions);
        _copiedPartDefinition = JsonSerializer.Deserialize<AvatarPartDefinition>(
            json,
            AvatarProject.JsonOptions
        );
        if (_cleanedParts.TryGetValue(row.Name, out BitmapSource? cleanedBitmap))
        {
            _copiedPartBitmap = new WriteableBitmap(cleanedBitmap);
            return;
        }
        BitmapSource? source = GetPartSource(sourceDefinition);
        ExtractedAvatarPart? extracted = source == null
            ? null
            : _extractor.Extract(source, sourceDefinition);
        _copiedPartBitmap = extracted == null
            ? null
            : new WriteableBitmap(extracted.Bitmap);
    }

    private void PasteToSelectedPart()
    {
        if (_copiedPartDefinition == null || _parts.SelectedItem is not PartRow targetRow)
        {
            return;
        }
        AvatarPartDefinition targetDefinition = _project.Parts[targetRow.Name];
        int targetZOrder = targetDefinition.ZOrder;
        string json = JsonSerializer.Serialize(_copiedPartDefinition, AvatarProject.JsonOptions);
        AvatarPartDefinition pastedDefinition = JsonSerializer.Deserialize<AvatarPartDefinition>(
            json,
            AvatarProject.JsonOptions
        ) ?? throw new InvalidOperationException("The copied avatar part could not be read.");
        pastedDefinition.Name = targetRow.Name;
        pastedDefinition.ZOrder = targetZOrder;
        pastedDefinition.CleanedImagePath = string.Empty;
        _project.Parts[targetRow.Name] = pastedDefinition;
        if (_copiedPartBitmap != null)
        {
            _cleanedParts[targetRow.Name] = new WriteableBitmap(_copiedPartBitmap);
        }
        else
        {
            _cleanedParts.Remove(targetRow.Name);
        }
        _project.SelectedPart = targetRow.Name;
        _showSelection = !pastedDefinition.IsComplete;
        SetDirty(true);
        RefreshAll();
    }

    private void ApplyCleanedPart(
        AvatarPartDefinition definition,
        BitmapSource source,
        ExtractedAvatarPart extracted,
        BitmapSource cleanedPart
    )
    {
        var updated = source as WriteableBitmap ?? ToWritable(source);
        int stride = cleanedPart.PixelWidth * 4;
        byte[] cleanedPixels = new byte[stride * cleanedPart.PixelHeight];
        byte[] originalPartPixels = new byte[cleanedPixels.Length];
        byte[] sourcePixels = new byte[cleanedPixels.Length];
        var targetRect = new Int32Rect(
            extracted.X,
            extracted.Y,
            cleanedPart.PixelWidth,
            cleanedPart.PixelHeight
        );
        cleanedPart.CopyPixels(cleanedPixels, stride, 0);
        extracted.Bitmap.CopyPixels(originalPartPixels, stride, 0);
        updated.CopyPixels(targetRect, sourcePixels, stride, 0);
        for (int offset = 0; offset < cleanedPixels.Length; offset += 4)
        {
            // The extracted bitmap is transparent outside the part's selection. Preserve
            // neighboring artwork that happens to share its rectangular bounds.
            if (originalPartPixels[offset + 3] == 0 && cleanedPixels[offset + 3] == 0)
                continue;
            sourcePixels[offset] = cleanedPixels[offset];
            sourcePixels[offset + 1] = cleanedPixels[offset + 1];
            sourcePixels[offset + 2] = cleanedPixels[offset + 2];
            sourcePixels[offset + 3] = cleanedPixels[offset + 3];
        }
        updated.WritePixels(
            targetRect,
            sourcePixels,
            stride,
            0
        );
        string path = string.IsNullOrWhiteSpace(definition.SourceImagePath)
            ? _project.SourceImagePath
            : definition.SourceImagePath;
        _sources[path] = updated;
        SetWorkingSource(path, updated);
    }

    private bool ExportUpdatedAvatar()
    {
        if (string.IsNullOrWhiteSpace(_project.ExportFolder))
        {
            return false;
        }
        try
        {
            foreach (string path in _project.SourceImagePaths)
                if (!_sources.ContainsKey(path) && File.Exists(path))
                    LoadSourceIntoCache(path);
            _extractor.Export(_project, _sources, _project.ExportFolder);
            foreach (var cleaned in _cleanedParts)
            {
                string path = System.IO.Path.Combine(
                    _project.ExportFolder,
                    $"{cleaned.Key}.png"
                );
                using var stream = File.Create(path);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(cleaned.Value));
                encoder.Save(stream);
            }
            _exportCompleted?.Invoke(_project.ExportFolder);
            return true;
        }
        catch (Exception ex)
        {
            StudioMessageBox.Show($"The part was updated, but the avatar could not be refreshed.\n\n{ex.Message}", Title);
            return false;
        }
    }

    private void PersistCleanedParts()
    {
        if (string.IsNullOrWhiteSpace(_projectPath) || _cleanedParts.Count == 0)
            return;
        string projectDirectory = System.IO.Path.GetDirectoryName(_projectPath)
            ?? AppDomain.CurrentDomain.BaseDirectory;
        string assetsFolder = System.IO.Path.Combine(
            projectDirectory,
            $"{System.IO.Path.GetFileNameWithoutExtension(_projectPath)}.assets"
        );
        Directory.CreateDirectory(assetsFolder);
        foreach (var cleaned in _cleanedParts)
        {
            string path = System.IO.Path.Combine(assetsFolder, $"{cleaned.Key}.cleaned.png");
            using var stream = File.Create(path);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(cleaned.Value));
            encoder.Save(stream);
            _project.Parts[cleaned.Key].CleanedImagePath = path;
        }
    }

    private void SaveCleanupChanges()
    {
        if (string.IsNullOrWhiteSpace(_projectPath))
            return;
        try
        {
            PersistCleanedParts();
            _project.Save(_projectPath);
            PersistLastProjectPath(_projectPath);
            SetDirty(false);
        }
        catch (Exception ex)
        {
            SetDirty(true);
            StudioMessageBox.Show(
                $"The cleanup is still available in this session, but it could not be saved.\n\n{ex.Message}",
                Title
            );
        }
    }

    private static BitmapSource LoadBitmapFile(string path)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
        image.UriSource = new Uri(path, UriKind.Absolute);
        image.EndInit();
        image.Freeze();
        return image;
    }

    private bool TryLoadCleanedAsset(AvatarPartDefinition definition)
    {
        string? path = !string.IsNullOrWhiteSpace(definition.CleanedImagePath)
            && File.Exists(definition.CleanedImagePath)
                ? definition.CleanedImagePath
                : GetConventionalCleanedAssetPath(definition.Name);
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return false;

        definition.CleanedImagePath = path;
        _cleanedParts[definition.Name] = LoadBitmapFile(path);
        return true;
    }

    private string? GetConventionalCleanedAssetPath(string partName)
    {
        if (string.IsNullOrWhiteSpace(_projectPath))
            return null;
        string? projectDirectory = System.IO.Path.GetDirectoryName(_projectPath);
        if (string.IsNullOrWhiteSpace(projectDirectory))
            return null;
        string assetsFolder = System.IO.Path.Combine(
            projectDirectory,
            $"{System.IO.Path.GetFileNameWithoutExtension(_projectPath)}.assets"
        );
        return System.IO.Path.Combine(assetsFolder, $"{partName}.cleaned.png");
    }

    private void RefreshAll()
    {
        RefreshPartList();
        RefreshEditor();
    }

    private void RefreshPartList()
    {
        var selected = _project.SelectedPart;
        _parts.ItemsSource = _project
            .Parts.OrderBy(x => x.Value.ZOrder).ThenBy(x => x.Key)
            .Select(x => new PartRow(x.Key, $"{x.Key, -18}  {x.Value.Status}"))
            .ToList();
        _parts.SelectedItem = ((IEnumerable<PartRow>)_parts.ItemsSource).FirstOrDefault(x =>
            string.Equals(x.Name, selected, StringComparison.OrdinalIgnoreCase)
        );
        RefreshOverlayParts();
    }

    private void RefreshEditor()
    {
        if (_project.Parts.Count == 0 || string.IsNullOrWhiteSpace(_project.SelectedPart))
        {
            return;
        }
        _zOrder.Text = Current.ZOrder.ToString();
        RefreshIsolatedPart();
        RefreshGeometry();
        RefreshPreview();
        RefreshNeighbor();
        RefreshAssembly();
    }

    private void RefreshIsolatedPart()
    {
        _sourceImage.Visibility = Visibility.Visible;
        _neighborImage.Visibility = _isolateSelectedPart
            ? Visibility.Collapsed
            : Visibility.Visible;
        _isolatedPartImage.Source = null;
        _isolatedPartImage.Visibility = Visibility.Collapsed;
        if (_workingBitmap == null)
            return;
        if (!_isolateSelectedPart)
        {
            _sourceImage.Source = _showExtractedParts
                ? VisualPartExtractedPreview.Create(_workingBitmap, _project.Parts.Values, _cleanedParts)
                : _workingBitmap;
            return;
        }

        BitmapSource? bitmap = null;
        int partX = Current.OriginalX;
        int partY = Current.OriginalY;
        if (_cleanedParts.TryGetValue(CurrentType, out BitmapSource? cleaned))
        {
            bitmap = cleaned;
        }
        else
        {
            BitmapSource source = GetPartSource(Current) ?? _workingBitmap;
            ExtractedAvatarPart? extracted = _extractor.Extract(source, Current);
            if (extracted != null)
            {
                bitmap = extracted.Bitmap;
                partX = extracted.X;
                partY = extracted.Y;
            }
        }
        if (bitmap == null)
        {
            _sourceImage.Source = _workingBitmap;
            return;
        }

        BitmapSource converted = bitmap.Format == PixelFormats.Bgra32
            ? bitmap
            : new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
        int partStride = converted.PixelWidth * 4;
        byte[] partPixels = new byte[partStride * converted.PixelHeight];
        converted.CopyPixels(partPixels, partStride, 0);
        int canvasStride = _workingBitmap.PixelWidth * 4;
        byte[] canvasPixels = new byte[canvasStride * _workingBitmap.PixelHeight];
        for (int sourceY = 0; sourceY < converted.PixelHeight; sourceY++)
        {
            int targetY = partY + sourceY;
            if (targetY < 0 || targetY >= _workingBitmap.PixelHeight)
                continue;
            int sourceX = Math.Max(0, -partX);
            int targetX = Math.Max(0, partX);
            int copyWidth = Math.Min(converted.PixelWidth - sourceX,
                _workingBitmap.PixelWidth - targetX);
            if (copyWidth <= 0)
                continue;
            Buffer.BlockCopy(partPixels, sourceY * partStride + sourceX * 4,
                canvasPixels, targetY * canvasStride + targetX * 4, copyWidth * 4);
        }
        BitmapSource isolatedCanvas = BitmapSource.Create(
            _workingBitmap.PixelWidth, _workingBitmap.PixelHeight,
            _workingBitmap.DpiX, _workingBitmap.DpiY,
            PixelFormats.Bgra32, null, canvasPixels, canvasStride
        );
        isolatedCanvas.Freeze();
        _sourceImage.Source = isolatedCanvas;
    }

    private void RefreshGeometry(bool rebuildHandles = true)
    {
        bool placingJointMarker = _setPivot || _setEndJoint;
        _handles.IsHitTestVisible = !placingJointMarker;
        _handles.Visibility = placingJointMarker ? Visibility.Collapsed : Visibility.Visible;
        _polygon.IsHitTestVisible = !placingJointMarker;
        _rectangleMask.IsHitTestVisible = !placingJointMarker;
        _ellipseMask.IsHitTestVisible = !placingJointMarker;
        _rotationHandle.IsHitTestVisible = !placingJointMarker;
        _sourcePivot.Visibility = _showSelection && Current.HasPivot
            ? Visibility.Visible
            : Visibility.Collapsed;
        if (Current.HasPivot)
        {
            Canvas.SetLeft(_sourcePivot, Current.PivotSourceX - _sourcePivot.Width / 2);
            Canvas.SetTop(_sourcePivot, Current.PivotSourceY - _sourcePivot.Height / 2);
        }
        _sourceEndJoint.Visibility = _showSelection && Current.HasEndJoint
            ? Visibility.Visible
            : Visibility.Collapsed;
        if (Current.HasEndJoint)
        {
            Canvas.SetLeft(_sourceEndJoint, Current.EndJointSourceX - _sourceEndJoint.Width / 2);
            Canvas.SetTop(_sourceEndJoint, Current.EndJointSourceY - _sourceEndJoint.Height / 2);
        }
        _polygon.Visibility =
            !placingJointMarker && _showSelection && Current.SelectionShape == AvatarSelectionShape.Polygon
                ? Visibility.Visible
                : Visibility.Collapsed;
        _rectangleMask.Visibility =
            !placingJointMarker
                && _showSelection
                && Current.SelectionShape == AvatarSelectionShape.Rectangle
                && Current.Polygon.Count >= 2
                ? Visibility.Visible
                : Visibility.Collapsed;
        _ellipseMask.Visibility =
            !placingJointMarker
                && _showSelection
                && Current.SelectionShape == AvatarSelectionShape.Ellipse
                && Current.Polygon.Count >= 2
                ? Visibility.Visible
                : Visibility.Collapsed;
        _polygon.Points = new PointCollection(Current.Polygon.Select(x => new Point(x.X, x.Y)));
        Point center = SelectionCenter();
        _polygon.RenderTransform = new RotateTransform(
            Current.SelectionRotationDegrees,
            center.X,
            center.Y
        );
        if (Current.Polygon.Count >= 2)
        {
            double x = Current.Polygon.Min(p => p.X),
                y = Current.Polygon.Min(p => p.Y),
                w = Current.Polygon.Max(p => p.X) - x,
                h = Current.Polygon.Max(p => p.Y) - y;
            foreach (Shape shape in new Shape[] { _rectangleMask, _ellipseMask })
            {
                Canvas.SetLeft(shape, x);
                Canvas.SetTop(shape, y);
                shape.Width = w;
                shape.Height = h;
                shape.RenderTransform = new RotateTransform(
                    Current.SelectionRotationDegrees,
                    w / 2,
                    h / 2
                );
            }
        }
        if (rebuildHandles)
        {
            _handles.Children.Clear();
            for (int i = 0; _showSelection && i < Current.Polygon.Count; i++)
            {
                var point = Current.Polygon[i];
                Point displayPoint = RotatePoint(
                    new Point(point.X, point.Y),
                    center,
                    Current.SelectionRotationDegrees
                );
                var h = new Border
                {
                    Width = 16,
                    Height = 16,
                    CornerRadius = new CornerRadius(8),
                    Background = Brushes.LightYellow,
                    BorderBrush = Brushes.Navy,
                    BorderThickness = new Thickness(2.5),
                    Tag = i,
                    Cursor = Cursors.Cross,
                };
                Canvas.SetLeft(h, displayPoint.X - 8);
                Canvas.SetTop(h, displayPoint.Y - 8);
                h.PreviewMouseLeftButtonDown += HandleDown;
                h.MouseMove += HandleMove;
                h.PreviewMouseLeftButtonUp += HandleUp;
                h.MouseRightButtonDown += HandleRight;
                h.MouseEnter += HandleCursorEnter;
                h.MouseLeave += HandleCursorLeave;
                _handles.Children.Add(h);
            }
        }
        _rotationHandle.Visibility =
            !placingJointMarker
                && _showSelection
                && _toolMode == BitmapToolMode.Selection
                && Current.Polygon.Count >= 2
                ? Visibility.Visible
                : Visibility.Collapsed;
        if (_rotationHandle.Visibility == Visibility.Visible)
        {
            Point corner = RotatePoint(
                new Point(
                    Current.Polygon.Max(point => point.X),
                    Current.Polygon.Min(point => point.Y)
                ),
                center,
                Current.SelectionRotationDegrees
            );
            Vector outward = corner - center;
            if (outward.Length > 0)
                outward.Normalize();
            Point handlePoint = corner + outward * 52;
            Canvas.SetLeft(_rotationHandle, handlePoint.X - 16);
            Canvas.SetTop(_rotationHandle, handlePoint.Y - 16);
        }
    }

    private Point SelectionCenter()
    {
        if (Current.Polygon.Count == 0)
            return new Point();
        if (Current.SelectionShape != AvatarSelectionShape.Polygon)
            return new Point(
                (Current.Polygon.Min(point => point.X) + Current.Polygon.Max(point => point.X)) / 2,
                (Current.Polygon.Min(point => point.Y) + Current.Polygon.Max(point => point.Y)) / 2
            );
        double twiceArea = 0,
            xTotal = 0,
            yTotal = 0;
        for (int index = 0; index < Current.Polygon.Count; index++)
        {
            AvatarPoint first = Current.Polygon[index];
            AvatarPoint second = Current.Polygon[(index + 1) % Current.Polygon.Count];
            double cross = first.X * second.Y - second.X * first.Y;
            twiceArea += cross;
            xTotal += (first.X + second.X) * cross;
            yTotal += (first.Y + second.Y) * cross;
        }
        if (Math.Abs(twiceArea) < .001)
            return new Point(
                Current.Polygon.Average(point => point.X),
                Current.Polygon.Average(point => point.Y)
            );
        return new Point(xTotal / (3 * twiceArea), yTotal / (3 * twiceArea));
    }

    private static Point RotatePoint(Point point, Point center, double angleDegrees)
    {
        double radians = angleDegrees * Math.PI / 180;
        double cosine = Math.Cos(radians);
        double sine = Math.Sin(radians);
        double x = point.X - center.X;
        double y = point.Y - center.Y;
        return new Point(center.X + x * cosine - y * sine, center.Y + x * sine + y * cosine);
    }

    private static Vector RotateVector(Vector vector, double angleDegrees)
    {
        double radians = angleDegrees * Math.PI / 180;
        double cosine = Math.Cos(radians);
        double sine = Math.Sin(radians);
        return new Vector(vector.X * cosine - vector.Y * sine, vector.X * sine + vector.Y * cosine);
    }

    private void PreviewPartMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left || _preview.Source == null || !Current.HasSelection)
            return;

        PushUndo();
        _previewRotationCenter = new Point(
            Canvas.GetLeft(_previewPivot) + _previewPivot.Width / 2,
            Canvas.GetTop(_previewPivot) + _previewPivot.Height / 2
        );
        _previewRotationStartPointerAngle = PointerAngle(
            e.GetPosition(_previewCanvas),
            _previewRotationCenter
        );
        _previewRotationStartPartAngle = Current.InitialAngle;
        _rotatingPreviewPart = true;
        _preview.CaptureMouse();
        e.Handled = true;
    }

    private void PreviewPartMouseMove(object sender, MouseEventArgs e)
    {
        if (!_rotatingPreviewPart || e.LeftButton != MouseButtonState.Pressed)
            return;

        double pointerAngle = PointerAngle(e.GetPosition(_previewCanvas), _previewRotationCenter);
        Current.InitialAngle = NormalizeAngle(
            _previewRotationStartPartAngle
            + pointerAngle
            - _previewRotationStartPointerAngle
        );
        _preview.RenderTransform = new RotateTransform(Current.InitialAngle);
        _poseValue.Text = $"{Current.InitialAngle:0}°";
        SetDirty(true);
        RefreshAssembly();
        e.Handled = true;
    }

    private void PreviewPartMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_rotatingPreviewPart)
            return;

        _rotatingPreviewPart = false;
        _preview.ReleaseMouseCapture();
        _pose.Value = Current.InitialAngle;
        e.Handled = true;
    }

    private void PreviewPartLostMouseCapture(object sender, MouseEventArgs e)
    {
        _rotatingPreviewPart = false;
    }

    private void RefreshPreview()
    {
        if (_source == null)
            return;
        BitmapSource source = GetPartSource(Current) ?? _source;
        var part = _extractor.Extract(source, Current);
        BitmapSource? previewBitmap = _cleanedParts.TryGetValue(CurrentType, out var cleaned)
            ? cleaned
            : part?.Bitmap;
        _preview.Source = previewBitmap;
        if (part == null)
        {
            _previewPivot.Visibility = Visibility.Collapsed;
            _previewEndJoint.Visibility = Visibility.Collapsed;
            return;
        }
        _previewCanvas.Width = previewBitmap!.PixelWidth;
        _previewCanvas.Height = previewBitmap.PixelHeight;
        _preview.Width = previewBitmap.PixelWidth;
        _preview.Height = previewBitmap.PixelHeight;
        _preview.RenderTransformOrigin = new Point(
            part.PivotX / previewBitmap.PixelWidth,
            part.PivotY / previewBitmap.PixelHeight
        );
        _preview.RenderTransform = new RotateTransform(Current.InitialAngle);
        _previewPivot.Visibility = Current.HasPivot ? Visibility.Visible : Visibility.Collapsed;
        Canvas.SetLeft(_previewPivot, part.PivotX - 6);
        Canvas.SetTop(_previewPivot, part.PivotY - 6);
        _previewEndJoint.Visibility = Current.HasEndJoint
            ? Visibility.Visible
            : Visibility.Collapsed;
        Canvas.SetLeft(_previewEndJoint, Current.EndJointSourceX - part.X - 6);
        Canvas.SetTop(_previewEndJoint, Current.EndJointSourceY - part.Y - 6);
    }

    private void RefreshNeighbor()
    {
        _neighborImage.Source = null;
        if (_source == null || _overlayPart.SelectedIndex <= 0)
            return;
        if (
            _overlayPart.SelectedItem is not string type
            || string.Equals(type, CurrentType, StringComparison.OrdinalIgnoreCase)
            || !_project.Parts.ContainsKey(type)
        )
            return;
        var definition = _project.Parts[type];
        var source = GetPartSource(definition);
        if (source == null)
            return;
        var p = _extractor.Extract(source, definition);
        if (p == null)
            return;
        _neighborImage.Source = p.Bitmap;
        _neighborImage.Width = p.Bitmap.PixelWidth;
        _neighborImage.Height = p.Bitmap.PixelHeight;
        Canvas.SetLeft(_neighborImage, p.X);
        Canvas.SetTop(_neighborImage, p.Y);
        _neighborImage.Opacity = _opacity.Value;
    }

    private void RefreshAssembly()
    {
        _assembly.Children.Clear();
        if (_source == null)
            return;
        string mode = _viewMode.SelectedItem?.ToString() ?? "Reassembled Visual Object";
        if (mode is "Original Image" or "Overlay")
            _assembly.Children.Add(
                new Image
                {
                    Source = _source,
                    Width = _source.PixelWidth,
                    Height = _source.PixelHeight,
                    Opacity = mode == "Overlay" ? .45 : 1,
                }
            );
        if (mode == "Original Image")
            return;
        foreach (var definition in _project.Parts.Values.OrderBy(x => x.ZOrder))
        {
            var source = GetPartSource(definition);
            if (source == null)
                continue;
            var p = _extractor.Extract(source, definition);
            if (p == null)
                continue;
            var image = new Image
            {
                Source = _cleanedParts.TryGetValue(definition.Name, out var cleaned)
                    ? cleaned
                    : p.Bitmap,
                Width = p.Bitmap.PixelWidth,
                Height = p.Bitmap.PixelHeight,
                RenderTransformOrigin = new Point(
                    p.PivotX / p.Bitmap.PixelWidth,
                    p.PivotY / p.Bitmap.PixelHeight
                ),
            };
            image.RenderTransform = new RotateTransform(definition.InitialAngle);
            Canvas.SetLeft(image, p.X);
            Canvas.SetTop(image, p.Y);
            Panel.SetZIndex(image, definition.ZOrder);
            _assembly.Children.Add(image);
        }
    }

    private BitmapSource? GetPartSource(AvatarPartDefinition definition)
    {
        string path = string.IsNullOrWhiteSpace(definition.SourceImagePath)
            ? _project.SourceImagePath
            : definition.SourceImagePath;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return null;
        if (!_sources.ContainsKey(path))
            LoadSourceIntoCache(path);
        return _sources[path];
    }

    private void LoadSourceIntoCache(string path)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
        image.UriSource = new Uri(path);
        image.EndInit();
        image.Freeze();
        _sources[path] = ToWritable(image);
    }

    private static WriteableBitmap ToWritable(BitmapSource source)
    {
        BitmapSource converted =
            source.Format == PixelFormats.Bgra32
                ? source
                : new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        return new WriteableBitmap(converted);
    }

    private void SetWorkingSource(string path, BitmapSource source)
    {
        _workingSourcePath = path;
        _workingBitmap = source as WriteableBitmap ?? ToWritable(source);
        _sources[path] = _workingBitmap;
        _source = _workingBitmap;
        _workingStride = _workingBitmap.PixelWidth * 4;
        _workingPixels = new byte[_workingStride * _workingBitmap.PixelHeight];
        _workingBitmap.CopyPixels(_workingPixels, _workingStride, 0);
        _sourceImage.Source = _workingBitmap;
        _surface.Width = _workingBitmap.PixelWidth;
        _surface.Height = _workingBitmap.PixelHeight;
        _handles.Width = _workingBitmap.PixelWidth;
        _handles.Height = _workingBitmap.PixelHeight;
        _sourceImage.Width = _workingBitmap.PixelWidth;
        _sourceImage.Height = _workingBitmap.PixelHeight;
        _assembly.Width = _workingBitmap.PixelWidth;
        _assembly.Height = _workingBitmap.PixelHeight;
    }

    private sealed record PartRow(string Name, string Text)
    {
        public override string ToString() => Text;
    }
}

