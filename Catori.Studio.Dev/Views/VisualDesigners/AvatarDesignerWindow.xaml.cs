using Catori.Studio.Dev.Data.Data;
using CatoriUCLibrary.Views.Person;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Text.Json;
using System.IO;
using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Media;
using System.Globalization;
using ViewDesignerTool.Objects;
using ViewDesignerTool.Objects.Data;
using Catori.Studio.Dev.Views.VisualDesigners;
using Catori.Studio.Dev.Data;

namespace ViewDesignerTool.Views;

public partial class AvatarDesignerWindow:Window
{
    private readonly AvatarService _avatar_Service;private readonly string _gameDb;
    private AvatarModel _model=new();private PersonAvatarSettings _settings=PersonAvatarSettings.CreateDefault();
    private int _activityPreviewVersion;
    private CancellationTokenSource? _activityPreviewCancellation;
    private double _activityPreviewSpeed = 1;
    private bool _isDirty;
    private bool _isUpdatingEditor;
    private bool _isPanningPreview;
    private int _editingPartIndex = -1;
    private Point _previewPanStart;
    private double _previewPanStartHorizontal;
    private double _previewPanStartVertical;
    
    public AvatarDesignerWindow(AvatarService service)
    {
        InitializeComponent();
        _avatar_Service = service;
        _gameDb = SqlHelper.GetDatabasePath();
        _parts.SelectedIndex = 0;
        Reload();
        AvatarModel? savedAvatar = (_avatars.ItemsSource as IEnumerable<AvatarModel>)
            ?.FirstOrDefault();
        if (savedAvatar == null)
        {
            NewClick(this, new RoutedEventArgs());
            return;
        }
        _avatars.SelectedItem = savedAvatar;
        SelectPersonRole(_settings.PersonRole);
    }
    private void OpenPartEditorClick(object? sender, RoutedEventArgs e)
    {
        string projectPath = ResolveVisualPartProjectPath();
        if (!string.IsNullOrWhiteSpace(projectPath))
            _settings.VisualPartProjectPath = projectPath;
        var editor = new VisualPartEditorWindow(
            string.IsNullOrWhiteSpace(_name.Text) ? _settings.Name : _name.Text,
            LoadPartFolder,
            Enum.GetNames<AvatarPartType>(),
            visualObjectType: "Avatar",
            initialProjectPath: projectPath,
            projectPathChanged: path => Dispatcher.Invoke(() =>
            {
                _settings.VisualPartProjectPath = path;
                SetDirty(true);
            })
        )
        {
            Owner = this,
        };
        editor.Closed += (_, _) => ReloadVisualPartsAfterEditor();
        editor.Show();
    }

    private void ReloadVisualPartsAfterEditor()
    {
        string projectPath = ResolveVisualPartProjectPath();
        if (string.IsNullOrWhiteSpace(projectPath) || !File.Exists(projectPath))
            return;
        try
        {
            AvatarProject project = AvatarProject.Load(projectPath);
            string folder = project.ExportFolder;
            if (string.IsNullOrWhiteSpace(folder))
                return;
            if (!System.IO.Path.IsPathRooted(folder))
                folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(projectPath) ?? string.Empty, folder));
            if (!File.Exists(System.IO.Path.Combine(folder, "avatar.json")))
                return;
            string avatarName = _name.Text;
            string description = _description.Text;
            LoadPartFolder(folder);
            _settings.VisualPartProjectPath = projectPath;
            _settings.Name = avatarName;
            _settings.Description = description;
            _name.Text = avatarName;
            _description.Text = description;
            LoadPart();
            RefreshPreview();
            SetDirty(true);
        }
        catch (Exception ex)
        {
            StudioMessageBox.Show($"The visual parts were saved, but Avatar Designer could not refresh them.\n\n{ex.Message}",
                Title,MessageBoxButton.OK,MessageBoxImage.Warning);
        }
    }
    private void PartChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_isUpdatingEditor && _editingPartIndex >= 0 && !StorePart(_editingPartIndex))
        {
            _isUpdatingEditor = true;
            try
            {
                _parts.SelectedIndex = _editingPartIndex;
            }
            finally
            {
                _isUpdatingEditor = false;
            }
            return;
        }
        _isUpdatingEditor = true;
        try
        {
            LoadPart();
            _editingPartIndex = _parts.SelectedIndex;
            if (_parts.SelectedIndex >= 0)
                _preview.SelectPart((PersonPartType)_parts.SelectedIndex);
        }
        finally
        {
            _isUpdatingEditor = false;
        }
    }

    private void ApplyPartClick(object? sender, RoutedEventArgs e)
    {
        if (StorePart())
        {
            RefreshPreview();
            SetDirty(true);
        }
    }

    private void PreviewZoomWheel(object sender, MouseWheelEventArgs e)
    {
        double oldZoom = _previewScale.ScaleX;
        double newZoom = Math.Clamp(oldZoom * (e.Delta > 0 ? 1.12 : 1 / 1.12), .25, 5);
        Point pointer = e.GetPosition(_previewScroller);
        double contentX = (_previewScroller.HorizontalOffset + pointer.X) / oldZoom;
        double contentY = (_previewScroller.VerticalOffset + pointer.Y) / oldZoom;
        _previewScale.ScaleX = _previewScale.ScaleY = newZoom;
        _previewScroller.UpdateLayout();
        _previewScroller.ScrollToHorizontalOffset(contentX * newZoom - pointer.X);
        _previewScroller.ScrollToVerticalOffset(contentY * newZoom - pointer.Y);
        e.Handled = true;
    }

    private void PreviewPanStart(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Middle)
            return;
        _isPanningPreview = true;
        _previewPanStart = e.GetPosition(_previewScroller);
        _previewPanStartHorizontal = _previewScroller.HorizontalOffset;
        _previewPanStartVertical = _previewScroller.VerticalOffset;
        _previewScroller.CaptureMouse();
        e.Handled = true;
    }

    private void PreviewPanMove(object sender, MouseEventArgs e)
    {
        if (!_isPanningPreview || e.MiddleButton != MouseButtonState.Pressed)
            return;
        Vector delta = e.GetPosition(_previewScroller) - _previewPanStart;
        _previewScroller.ScrollToHorizontalOffset(_previewPanStartHorizontal - delta.X);
        _previewScroller.ScrollToVerticalOffset(_previewPanStartVertical - delta.Y);
        e.Handled = true;
    }

    private void PreviewPanEnd(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Middle || !_isPanningPreview)
            return;
        _isPanningPreview = false;
        _previewScroller.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void PreviewPartSelected(object? sender, PersonPartSelectedEventArgs e)
    {
        _parts.SelectedIndex = (int)e.Part;
        _currentPartAngle.Text = $"Current pose angle: {e.Angle:0.##}°";
    }

    private void PreviewPartMoved(object? sender, PersonPartSelectedEventArgs e)
    {
        _currentPartAngle.Text = $"Current pose angle: {e.Angle:0.##}°";
    }

    private void UseCurrentPartAngleClick(object sender, RoutedEventArgs e)
    {
        if (_parts.SelectedIndex < 0)
            return;
        AvatarPartSettings part = CurrentPart();
        part.InitialAngle = _preview.SelectedPartAngle;
        _angle.Text = $"{part.InitialAngle:g}";
        RefreshPreview();
        SetDirty(true);
    }
    private void Reload(){_avatars.ItemsSource=_avatar_Service.GetAll();}
    private void NewClick(object? sender, RoutedEventArgs e)
    {
        _isUpdatingEditor = true;
        try
        {
            _model = new AvatarModel();
            _settings = PersonAvatarSettings.CreateDefault();
            _name.Text = "New Avatar";
            _description.Clear();
            SelectPersonRole(_settings.PersonRole);
            _avatars.SelectedItem = null;
            LoadPart();
            RefreshPreview();
        }
        finally
        {
            _isUpdatingEditor = false;
        }
        SetDirty(true);
    }
    private void AvatarChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_avatars.SelectedItem is not AvatarModel avatar)
        {
            return;
        }
        _isUpdatingEditor = true;
        try
        {
            _model = avatar;
            _settings = PersonAvatarSettings.FromJson(avatar.SettingsJson);
            NormalizeSettingsToDesignCanvas(_settings);
            SelectPersonRole(_settings.PersonRole);
            PreparePartBasedActivities(_settings);
            _name.Text = avatar.Name;
            _description.Text = avatar.Description;
            LoadPart();
            RefreshPreview();
        }
        finally
        {
            _isUpdatingEditor = false;
        }
        SetDirty(false);
    }
    private AvatarPartSettings CurrentPart()=>PartAt(_parts.SelectedIndex);
    private AvatarPartSettings PartAt(int index)=>index switch{0=>_settings.Body,1=>_settings.Head,2=>_settings.LeftArm,3=>_settings.LeftForearm,4=>_settings.RightArm,5=>_settings.RightForearm,6=>_settings.LeftLeg,7=>_settings.LeftLowerLeg,8=>_settings.RightLeg,_=>_settings.RightLowerLeg};

    private void ImportPartFolder(object? sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog{Title="Select folder containing avatar.json and part PNG files"};if(dialog.ShowDialog()!=true)return;
        LoadPartFolder(dialog.FolderName);
    }
    private void LoadPartFolder(string folderName)
    {
        string existingProjectPath = ResolveVisualPartProjectPath();
        if (string.IsNullOrWhiteSpace(existingProjectPath))
            existingProjectPath = ProjectPathFromAssetsFolder(folderName);
        Dictionary<AvatarPartType, double> existingOffsets = GetPartOffsets(_settings);
        Dictionary<AvatarPartType, double> existingAngles = GetPartAngles(_settings);
        string metadataPath = System.IO.Path.Combine(folderName, "avatar.json");
        if (!File.Exists(metadataPath))
        {
            StudioMessageBox.Show("avatar.json was not found in that folder.", Title);
            return;
        }
        try
        {
            AvatarExportMetadata metadata = JsonSerializer.Deserialize<AvatarExportMetadata>(
                File.ReadAllText(metadataPath),
                AvatarProject.JsonOptions
            ) ?? throw new InvalidDataException("avatar.json was empty.");
            Dictionary<AvatarPartType, AvatarExportPart> map = metadata
                .Parts
                .GroupBy(part => part.PartType)
                .ToDictionary(group => group.Key, group => group.Last());
            _settings = PersonAvatarSettings.CreateDefault();
            _settings.VisualPartProjectPath = existingProjectPath;
            PreparePartBasedActivities(_settings);
            _settings.Name = string.IsNullOrWhiteSpace(metadata.Name)
                ? System.IO.Path.GetFileName(folderName)
                : metadata.Name;

            List<AvatarExportPart> visibleParts = map
                .Values
                .Where(part => part.Width > 0 && part.Height > 0)
                .ToList();
            double minimumX = visibleParts.Count == 0
                ? 0
                : visibleParts.Min(part => part.OriginalX);
            double minimumY = visibleParts.Count == 0
                ? 0
                : visibleParts.Min(part => part.OriginalY);
            double maximumX = visibleParts.Count == 0
                ? _settings.DesignWidth
                : visibleParts.Max(part => part.OriginalX + part.Width);
            double maximumY = visibleParts.Count == 0
                ? _settings.DesignHeight
                : visibleParts.Max(part => part.OriginalY + part.Height);
            double sourceWidth = Math.Max(1, maximumX - minimumX);
            double sourceHeight = Math.Max(1, maximumY - minimumY);
            const double margin = 10;
            double scale = Math.Min(
                (_settings.DesignWidth - margin * 2) / sourceWidth,
                (_settings.DesignHeight - margin * 2) / sourceHeight
            );
            double offsetX = (_settings.DesignWidth - sourceWidth * scale) / 2;
            double offsetY = (_settings.DesignHeight - sourceHeight * scale) / 2;

            AvatarPartSettings Make(AvatarPartType type)
            {
                if (!map.TryGetValue(type, out AvatarExportPart? part))
                {
                    return new AvatarPartSettings();
                }
                string imagePath = string.IsNullOrWhiteSpace(part.PngFilename)
                    ? string.Empty
                    : System.IO.Path.Combine(folderName, part.PngFilename);
                return new AvatarPartSettings
                {
                    ImagePath = imagePath,
                    X = offsetX + (part.OriginalX - minimumX) * scale,
                    Y = offsetY + (part.OriginalY - minimumY) * scale,
                    Width = Math.Max(1, part.Width * scale),
                    Height = Math.Max(1, part.Height * scale),
                    PivotX = part.Width <= 0 ? .5 : part.PivotX / part.Width,
                    PivotY = part.Height <= 0 ? .5 : part.PivotY / part.Height,
                    EndJointX = part.Width <= 0 ? .5 : part.EndJointX / part.Width,
                    EndJointY = part.Height <= 0 ? .5 : part.EndJointY / part.Height,
                    HasEndJoint = part.HasEndJoint,
                    Offset = part.Offset ?? existingOffsets.GetValueOrDefault(type),
                    InitialAngle = part.InitialAngle
                        ?? existingAngles.GetValueOrDefault(type),
                    ZIndex = part.ZOrder,
                };
            }

            _settings.Body = Make(AvatarPartType.Body);
            _settings.Head = Make(AvatarPartType.Head);
            _settings.LeftArm = Make(AvatarPartType.LeftUpperArm);
            _settings.LeftForearm = Make(AvatarPartType.LeftLowerArm);
            _settings.RightArm = Make(AvatarPartType.RightUpperArm);
            _settings.RightForearm = Make(AvatarPartType.RightLowerArm);
            _settings.LeftLeg = Make(AvatarPartType.LeftUpperLeg);
            _settings.LeftLowerLeg = Make(AvatarPartType.LeftLowerLeg);
            _settings.RightLeg = Make(AvatarPartType.RightUpperLeg);
            _settings.RightLowerLeg = Make(AvatarPartType.RightLowerLeg);
            MakeRelative(_settings.LeftForearm, _settings.LeftArm);
            MakeRelative(_settings.RightForearm, _settings.RightArm);
            MakeRelative(_settings.LeftLowerLeg, _settings.LeftLeg);
            MakeRelative(_settings.RightLowerLeg, _settings.RightLeg);
            _name.Text = _settings.Name;
            _description.Text = $"Imported from {folderName}";
            _parts.SelectedIndex = 0;
            LoadPart();
            RefreshPreview();
        }
        catch (Exception ex)
        {
            StudioMessageBox.Show(ex.Message, Title);
        }
    }

    private string ResolveVisualPartProjectPath()
    {
        if (!string.IsNullOrWhiteSpace(_settings.VisualPartProjectPath)
            && File.Exists(_settings.VisualPartProjectPath))
            return _settings.VisualPartProjectPath;
        AvatarPartSettings[] parts =
        [
            _settings.Body, _settings.Head, _settings.LeftArm, _settings.LeftForearm,
            _settings.RightArm, _settings.RightForearm, _settings.LeftLeg,
            _settings.LeftLowerLeg, _settings.RightLeg, _settings.RightLowerLeg,
        ];
        string? assetFolder = parts.Select(part => part.ImagePath)
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(System.IO.Path.GetDirectoryName)
            .FirstOrDefault(folder => !string.IsNullOrWhiteSpace(folder));
        return ProjectPathFromAssetsFolder(assetFolder);
    }

    private static string ProjectPathFromAssetsFolder(string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            return string.Empty;
        string folderName = System.IO.Path.GetFileName(folder.TrimEnd(
            System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar));
        const string suffix = ".visualparts.assets";
        if (!folderName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            return string.Empty;
        string projectName = folderName[..^".assets".Length] + ".json";
        string candidate = System.IO.Path.Combine(
            System.IO.Path.GetDirectoryName(folder) ?? string.Empty, projectName);
        return File.Exists(candidate) ? candidate : string.Empty;
    }

    private static Dictionary<AvatarPartType, double> GetPartOffsets(
        PersonAvatarSettings settings
    )
    {
        return new Dictionary<AvatarPartType, double>
        {
            [AvatarPartType.Body] = settings.Body.Offset,
            [AvatarPartType.Head] = settings.Head.Offset,
            [AvatarPartType.LeftUpperArm] = settings.LeftArm.Offset,
            [AvatarPartType.LeftLowerArm] = settings.LeftForearm.Offset,
            [AvatarPartType.RightUpperArm] = settings.RightArm.Offset,
            [AvatarPartType.RightLowerArm] = settings.RightForearm.Offset,
            [AvatarPartType.LeftUpperLeg] = settings.LeftLeg.Offset,
            [AvatarPartType.LeftLowerLeg] = settings.LeftLowerLeg.Offset,
            [AvatarPartType.RightUpperLeg] = settings.RightLeg.Offset,
            [AvatarPartType.RightLowerLeg] = settings.RightLowerLeg.Offset,
        };
    }

    private void PersistPartOffsetsToMetadata()
    {
        AvatarPartSettings[] parts =
        [
            _settings.Body,
            _settings.Head,
            _settings.LeftArm,
            _settings.LeftForearm,
            _settings.RightArm,
            _settings.RightForearm,
            _settings.LeftLeg,
            _settings.LeftLowerLeg,
            _settings.RightLeg,
            _settings.RightLowerLeg,
        ];
        string? imagePath = parts
            .Select(part => part.ImagePath)
            .FirstOrDefault(path => !string.IsNullOrWhiteSpace(path));
        string? folder = imagePath == null
            ? null
            : System.IO.Path.GetDirectoryName(imagePath);
        if (string.IsNullOrWhiteSpace(folder))
        {
            return;
        }
        string metadataPath = System.IO.Path.Combine(folder, "avatar.json");
        if (!File.Exists(metadataPath))
        {
            return;
        }
        AvatarExportMetadata metadata = JsonSerializer.Deserialize<AvatarExportMetadata>(
            File.ReadAllText(metadataPath),
            AvatarProject.JsonOptions
        ) ?? throw new InvalidDataException("avatar.json was empty.");
        Dictionary<AvatarPartType, double> offsets = GetPartOffsets(_settings);
        Dictionary<AvatarPartType, double> angles = GetPartAngles(_settings);
        foreach (AvatarExportPart part in metadata.Parts)
        {
            if (offsets.TryGetValue(part.PartType, out double offset))
            {
                part.Offset = offset;
            }
            if (angles.TryGetValue(part.PartType, out double angle))
            {
                part.InitialAngle = angle;
            }
        }
        File.WriteAllText(
            metadataPath,
            JsonSerializer.Serialize(metadata, AvatarProject.JsonOptions)
        );
    }

    private static Dictionary<AvatarPartType, double> GetPartAngles(
        PersonAvatarSettings settings
    )
    {
        return new Dictionary<AvatarPartType, double>
        {
            [AvatarPartType.Body] = settings.Body.InitialAngle,
            [AvatarPartType.Head] = settings.Head.InitialAngle,
            [AvatarPartType.LeftUpperArm] = settings.LeftArm.InitialAngle,
            [AvatarPartType.LeftLowerArm] = settings.LeftForearm.InitialAngle,
            [AvatarPartType.RightUpperArm] = settings.RightArm.InitialAngle,
            [AvatarPartType.RightLowerArm] = settings.RightForearm.InitialAngle,
            [AvatarPartType.LeftUpperLeg] = settings.LeftLeg.InitialAngle,
            [AvatarPartType.LeftLowerLeg] = settings.LeftLowerLeg.InitialAngle,
            [AvatarPartType.RightUpperLeg] = settings.RightLeg.InitialAngle,
            [AvatarPartType.RightLowerLeg] = settings.RightLowerLeg.InitialAngle,
        };
    }
    private static void MakeRelative(AvatarPartSettings child,AvatarPartSettings parent){child.X-=parent.X;child.Y-=parent.Y;}
    private static void NormalizeSettingsToDesignCanvas(PersonAvatarSettings settings)
    {
        AvatarPartSettings[] roots =
        [
            settings.Body,
            settings.Head,
            settings.LeftArm,
            settings.RightArm,
            settings.LeftLeg,
            settings.RightLeg,
        ];
        (AvatarPartSettings Child, AvatarPartSettings Parent)[] children =
        [
            (settings.LeftForearm, settings.LeftArm),
            (settings.RightForearm, settings.RightArm),
            (settings.LeftLowerLeg, settings.LeftLeg),
            (settings.RightLowerLeg, settings.RightLeg),
        ];
        List<(double X, double Y, double Width, double Height)> bounds = roots
            .Where(part => !string.IsNullOrWhiteSpace(part.ImagePath))
            .Select(part => (part.X, part.Y, part.Width, part.Height))
            .ToList();
        bounds.AddRange(
            children
                .Where(pair => !string.IsNullOrWhiteSpace(pair.Child.ImagePath))
                .Select(pair =>
                    (
                        pair.Parent.X + pair.Child.X,
                        pair.Parent.Y + pair.Child.Y,
                        pair.Child.Width,
                        pair.Child.Height
                    )
                )
        );
        if (bounds.Count == 0)
        {
            return;
        }
        double minimumX = bounds.Min(part => part.X);
        double minimumY = bounds.Min(part => part.Y);
        double maximumX = bounds.Max(part => part.X + part.Width);
        double maximumY = bounds.Max(part => part.Y + part.Height);
        if (
            minimumX >= 0
            && minimumY >= 0
            && maximumX <= settings.DesignWidth
            && maximumY <= settings.DesignHeight
        )
        {
            return;
        }
        double sourceWidth = Math.Max(1, maximumX - minimumX);
        double sourceHeight = Math.Max(1, maximumY - minimumY);
        const double margin = 10;
        double scale = Math.Min(
            (settings.DesignWidth - margin * 2) / sourceWidth,
            (settings.DesignHeight - margin * 2) / sourceHeight
        );
        double offsetX = (settings.DesignWidth - sourceWidth * scale) / 2;
        double offsetY = (settings.DesignHeight - sourceHeight * scale) / 2;
        foreach (AvatarPartSettings root in roots)
        {
            root.X = offsetX + (root.X - minimumX) * scale;
            root.Y = offsetY + (root.Y - minimumY) * scale;
            root.Width = Math.Max(1, root.Width * scale);
            root.Height = Math.Max(1, root.Height * scale);
            root.Offset *= scale;
        }
        foreach ((AvatarPartSettings child, _) in children)
        {
            child.X *= scale;
            child.Y *= scale;
            child.Width = Math.Max(1, child.Width * scale);
            child.Height = Math.Max(1, child.Height * scale);
            child.Offset *= scale;
        }
    }

    private static void PreparePartBasedActivities(PersonAvatarSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Body.ImagePath))
        {
            return;
        }
        foreach (PersonActivitySettings activity in settings.Activities.Values)
        {
            activity.FrameImagePaths.Clear();
            activity.ArmVisible = true;
            activity.ArmAngle = 0;
        }
    }
    private async void ActivityPreviewClick(object sender, RoutedEventArgs e)
    {
        if (
            sender is not Button { Tag: string activityName }
            || !Enum.TryParse(activityName, out PersonActivity activity)
        )
        {
            return;
        }
        if (!StorePart())
        {
            return;
        }
        if (!double.TryParse(
                _activityPreviewSecondsTextBox.Text,
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out double previewSeconds
            )
            || previewSeconds <= 0
            || previewSeconds > 3600)
        {
            StudioMessageBox.Show(
                "Enter an animation run time greater than 0 and no more than 3600 seconds.",
                Title
            );
            _activityPreviewSecondsTextBox.Focus();
            _activityPreviewSecondsTextBox.SelectAll();
            return;
        }
        if (!double.TryParse(
                _activityPreviewSpeedTextBox.Text,
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out double previewSpeed
            )
            || previewSpeed < 0.1
            || previewSpeed > 10)
        {
            StudioMessageBox.Show(
                "Enter an animation speed from 0.1 through 10.",
                Title
            );
            _activityPreviewSpeedTextBox.Focus();
            _activityPreviewSpeedTextBox.SelectAll();
            return;
        }
        _activityPreviewSpeed = previewSpeed;
        RefreshPreview();
        _activityPreviewCancellation?.Cancel();
        _activityPreviewCancellation?.Dispose();
        _activityPreviewCancellation = new CancellationTokenSource();
        _activityPreviewCancellation.CancelAfter(TimeSpan.FromSeconds(previewSeconds));
        CancellationToken token = _activityPreviewCancellation.Token;
        int previewVersion = ++_activityPreviewVersion;
        _activityPreviewStatusText.Text = $"Playing {activity} at {previewSpeed:g}×";
        try
        {
            await PreviewActivityAsync(activity, token);
            if (previewVersion == _activityPreviewVersion)
            {
                _activityPreviewStatusText.Text = $"{activity} complete";
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            if (previewVersion == _activityPreviewVersion)
            {
                _preview.ApplySettings(_settings);
                _preview.SetJointAngles(0, 0, 0, 0);
                _activityPreviewStatusText.Text = $"{activity} complete ({previewSeconds:g} seconds)";
            }
        }
        finally
        {
            if (previewVersion == _activityPreviewVersion)
            {
                _activityPreviewCancellation?.Dispose();
                _activityPreviewCancellation = null;
            }
        }
    }

    private void StopActivityPreviewClick(object sender, RoutedEventArgs e)
    {
        ++_activityPreviewVersion;
        _activityPreviewCancellation?.Cancel();
        _activityPreviewCancellation?.Dispose();
        _activityPreviewCancellation = null;
        _preview.ApplySettings(_settings);
        _preview.SetJointAngles(0, 0, 0, 0);
        _activityPreviewStatusText.Text = "Stopped";
    }

    private async Task PreviewActivityAsync(
        PersonActivity activity,
        CancellationToken cancellationToken
    )
    {
        switch (activity)
        {
            case PersonActivity.Idle:
                _preview.ApplySettings(_settings);
                _preview.SetJointAngles(0, 0, 0, 0);
                await _preview.MoveArmToAsync(0, PreviewDuration(250), cancellationToken);
                return;
            case PersonActivity.Sit:
                _preview.SetJointAngles(30, 30, 75, 75);
                await _preview.MoveArmToAsync(20, PreviewDuration(300), cancellationToken);
                return;
            case PersonActivity.Walk:
                await PreviewWalkAsync(cancellationToken);
                return;
            case PersonActivity.Dig:
                await PreviewDigAsync(cancellationToken);
                return;
            case PersonActivity.Work:
                await PreviewWorkAsync(cancellationToken);
                return;
            default:
                await _preview.PlayActivityAsync(activity, cancellationToken);
                return;
        }
    }

    private async Task PreviewWalkAsync(CancellationToken cancellationToken)
    {
        bool alternate = false;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            alternate = !alternate;
            double direction = alternate ? 1 : -1;
            await _preview.MoveWalkPoseToAsync(
                direction,
                PreviewDuration(180),
                cancellationToken
            );
            await Task.Delay(PreviewDuration(70), cancellationToken);
        }
    }

    private async Task PreviewDigAsync(CancellationToken cancellationToken)
    {
        _preview.SetJointAngles(35, 55, 25, 35);
        while (true)
        {
            await _preview.MoveArmToAsync(
                70,
                PreviewDuration(320),
                cancellationToken
            );
            await _preview.MoveArmToAsync(
                15,
                PreviewDuration(260),
                cancellationToken
            );
        }
    }

    private async Task PreviewWorkAsync(CancellationToken cancellationToken)
    {
        _preview.SetJointAngles(45, 45, 0, 0);
        while (true)
        {
            await _preview.MoveArmToAsync(
                50,
                PreviewDuration(260),
                cancellationToken
            );
            await _preview.MoveArmToAsync(
                -10,
                PreviewDuration(260),
                cancellationToken
            );
        }
    }

    private TimeSpan PreviewDuration(double baseMilliseconds)
    {
        return TimeSpan.FromMilliseconds(baseMilliseconds / _activityPreviewSpeed);
    }
    private void LoadPart()
    {
        AvatarPartSettings part = CurrentPart();
        _image.Text = part.ImagePath;
        _x.Text = $"{part.X:g}";
        _y.Text = $"{part.Y:g}";
        _width.Text = $"{part.Width:g}";
        _height.Text = $"{part.Height:g}";
        _pivotX.Text = $"{part.PivotX:g}";
        _pivotY.Text = $"{part.PivotY:g}";
        _angle.Text = $"{part.InitialAngle:g}";
        _offset.Text = $"{part.Offset:g}";
        _z.Text = $"{part.ZIndex}";
    }

    private bool StorePart()=>StorePart(_parts.SelectedIndex);

    private bool StorePart(int partIndex)
    {
        if (
            !double.TryParse(_x.Text, out double x)
            || !double.TryParse(_y.Text, out double y)
            || !double.TryParse(_width.Text, out double width)
            || !double.TryParse(_height.Text, out double height)
            || !double.TryParse(_pivotX.Text, out double pivotX)
            || !double.TryParse(_pivotY.Text, out double pivotY)
            || !double.TryParse(_angle.Text, out double angle)
            || !double.TryParse(_offset.Text, out double offset)
            || !int.TryParse(_z.Text, out int zIndex)
            || width <= 0
            || height <= 0
        )
        {
            StudioMessageBox.Show(
                "Enter valid numeric part settings. Width and height must be positive.",
                Title
            );
            return false;
        }
        AvatarPartSettings part = PartAt(partIndex);
        part.ImagePath = _image.Text.Trim();
        part.X = x;
        part.Y = y;
        part.Width = width;
        part.Height = height;
        part.PivotX = pivotX;
        part.PivotY = pivotY;
        part.InitialAngle = angle;
        part.Offset = offset;
        part.ZIndex = zIndex;
        return true;
    }
    private void BrowseClick(object? s,RoutedEventArgs e){var d=new OpenFileDialog{Filter="Images|*.png;*.jpg;*.jpeg;*.webp;*.bmp|All files|*.*"};if(d.ShowDialog()==true)_image.Text=d.FileName;}
    private void RefreshPreview(){_preview.ApplySettings(_settings);}

    private void EditorTextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingEditor)
        {
            SetDirty(true);
        }
    }

    private void NameTextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingEditor)
        {
            SetDirty(true);
        }
    }

    private void PartOffsetLostFocus(object sender, RoutedEventArgs e)
    {
        if (_isUpdatingEditor)
        {
            return;
        }
        if (StorePart())
        {
            RefreshPreview();
            SetDirty(true);
        }
    }

    private void PartAngleLostFocus(object sender, RoutedEventArgs e)
    {
        if (_isUpdatingEditor)
        {
            return;
        }
        if (StorePart())
        {
            RefreshPreview();
            SetDirty(true);
        }
    }

    private void SetDirty(bool dirty)
    {
        _isDirty = dirty;
        Title = dirty ? "Avatar Visual Designer *" : "Avatar Visual Designer";
    }

    private void WindowClosing(object? sender, CancelEventArgs e)
    {
        if (!_isDirty)
        {
            return;
        }
        MessageBoxResult result = StudioMessageBox.Show(
            "Save changes to this avatar before closing?",
            "Avatar Visual Designer",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question
        );
        if (result == MessageBoxResult.Cancel)
        {
            e.Cancel = true;
            return;
        }
        if (result == MessageBoxResult.No)
        {
            return;
        }
        SaveClick(this, new RoutedEventArgs());
        e.Cancel = _isDirty;
    }
    private void SaveClick(object? sender, RoutedEventArgs e)
    {
        SaveAvatar(true);
    }

    private bool SaveAvatar(bool showConfirmation)
    {
        if (!StorePart() || string.IsNullOrWhiteSpace(_name.Text))
        {
            StudioMessageBox.Show("Avatar name is required.", Title);
            return false;
        }
        try
        {
            _settings.Name = _name.Text;
            _settings.Description = _description.Text.Trim();
            PersistPartOffsetsToMetadata();
            string settingsJson = _settings.ToJson();
            _model.Name = _settings.Name;
            _model.Description = _settings.Description;
            _model.SettingsJson = settingsJson;
            long savedAvatarId = _avatar_Service.Save(_model);
            AvatarModel persistedAvatar = _avatar_Service
                .GetAll()
                .Single(avatar => avatar.AvatarId == savedAvatarId);
            if (!string.Equals(persistedAvatar.SettingsJson, settingsJson, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "The avatar was written, but its saved settings did not match the edited settings."
                );
            }
            if (!string.IsNullOrWhiteSpace(_gameDb))
            {
                _avatar_Service.ExportTo(_gameDb, persistedAvatar);
            }
            Reload();
            _avatars.SelectedItem = ((IEnumerable<AvatarModel>)_avatars.ItemsSource)
                .Single(avatar => avatar.AvatarId == savedAvatarId);
            SetDirty(false);
            if (showConfirmation)
                StudioMessageBox.Show("Avatar saved to Studio and the game database.", Title);
            return true;
        }
        catch (Exception ex)
        {
            StudioMessageBox.Show(ex.Message, Title);
            return false;
        }
    }

    private void PublishAvatarClick(object sender, RoutedEventArgs e)
    {
        if (!SaveAvatar(false))
            return;
        string projectPath = _settings.VisualPartProjectPath;
        if (string.IsNullOrWhiteSpace(projectPath) || !File.Exists(projectPath))
        {
            StudioMessageBox.Show("Open the Avatar Part Editor and save its visual-parts project before publishing.", Title);
            return;
        }
        try
        {
            AvatarProject project = AvatarProject.Load(projectPath);
            string[] requiredAvatarParts = ["Body", "Head", "LeftUpperArm", "RightUpperArm", "LeftUpperLeg", "RightUpperLeg"];
            if (requiredAvatarParts.Any(name => !project.Parts.ContainsKey(name)))
                throw new InvalidDataException("The most recently edited visual-parts project is not an avatar project. Open this avatar's Part Editor and save it first.");
            string metadataPath = System.IO.Path.Combine(project.ExportFolder, "avatar.json");
            if (string.IsNullOrWhiteSpace(project.ExportFolder) || !File.Exists(metadataPath))
                throw new InvalidDataException("The avatar needs an Export Folder containing avatar.json. Open the Part Editor, set the export folder, and save the project.");
            string thumbnail = project.SourceImagePath;
            if (string.IsNullOrWhiteSpace(thumbnail) || !File.Exists(thumbnail))
                thumbnail = _settings.Body.ImagePath;
            if (string.IsNullOrWhiteSpace(thumbnail) || !File.Exists(thumbnail))
                throw new InvalidDataException("The avatar needs a source image before it can be published.");
            var service = new StudioViewComponentService();
            StudioViewComponentModel component = service.GetAll().FirstOrDefault(value =>
                string.Equals(value.Name, _settings.Name, StringComparison.OrdinalIgnoreCase)) ?? new();
            component.Name = _settings.Name;
            component.ImagePath = thumbnail;
            component.Description = string.IsNullOrWhiteSpace(_settings.Description)
                ? "Published articulated avatar" : _settings.Description;
            component.InitialWidth = 120;
            component.InitialHeight = 160;
            component.ComponentKind = "Avatar";
            component.DefinitionPath = projectPath;
            service.Save(component);
            StudioMessageBox.Show($"'{component.Name}' was saved and published to Layout Components.", Title);
        }
        catch (Exception ex)
        {
            StudioMessageBox.Show($"The avatar was saved, but could not be published.\n\n{ex.Message}", Title);
        }
    }
    private void DeleteClick(object? s,RoutedEventArgs e){if(_model.AvatarId==0)return;if(StudioMessageBox.Show($"Delete avatar '{_model.Name}'?",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;_avatar_Service.Delete(_model.AvatarId);Reload();NewClick(this,new RoutedEventArgs());}

    private void _personRole_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingEditor || _personRole.SelectedItem is not ComboBoxItem selectedRole)
        {
            return;
        }
        string? roleName = selectedRole.Content?.ToString();
        if (!Enum.TryParse(roleName, ignoreCase: true, out PersonRole role))
        {
            return;
        }
        _settings.PersonRole = role.ToString();
        _preview.Role = role;
        SetDirty(true);
    }

    private void SelectPersonRole(string? roleName)
    {
        PersonRole role = Enum.TryParse(roleName, ignoreCase: true, out PersonRole parsedRole)
            ? parsedRole
            : PersonRole.Avatar;
        _settings.PersonRole = role.ToString();
        _personRole.SelectedItem = _personRole.Items
            .OfType<ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(item.Content?.ToString(), _settings.PersonRole, StringComparison.OrdinalIgnoreCase));
        _preview.Role = role;
    }
}
