using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class BuildingBuilderController : IDisposable
{
    public event Action<BuildingDefinition>? Saved;
    private readonly BuildingBuilderWindow view;
    public BuildingOpeningEditingController Openings { get; }
    private readonly BuildingTypeCatalog typeCatalog;
    private readonly List<BuildingSettings> watched = new();
    private Building3D? preview;
    private bool queued;
    private bool disposed;
    private bool showRoof = true;
    public BuildingDefinition Definition
    {
        get;
        private set;
    } = new();
    public BuildingDefinition? Result
    {
        get;
        private set;
    }
    public string FilePath
    {
        get;
        private set;
    } = "";
    public BuildingBuilderController(BuildingBuilderWindow view)
    {
        this.view = view;
        Openings = new BuildingOpeningEditingController(view, () => preview);
        typeCatalog = BuildingTypeCatalog.Read();
        Load(new BuildingDefinition { BuildingType = typeCatalog.Types[0] });
        view.Loaded += OnLoaded;
    }
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Fit();
    }
    public void Load(BuildingDefinition definition, string path = "")
    {
        Openings.End();
        Unwatch();
        Definition = BuildingDocument.Clone(definition);
        FilePath = path;
        view.BuildingTypeSelector.ItemsSource = typeCatalog.Types.Prepend("").Append(Definition.BuildingType).Distinct(StringComparer.Ordinal).ToArray();
        view.BuildingSubtypeSelector.ItemsSource = typeCatalog.GetSubtypes(Definition.BuildingType).Prepend("").Append(Definition.BuildingSubtype).Distinct(StringComparer.Ordinal).ToArray();
        view.DataContext = Definition;
        view.BuildingDoorCount.Text = Definition.Doors.Count.ToString();
        view.BuildingWindowCount.Text = Definition.Windows.Count.ToString();
        Definition.Doors.CollectionChanged += CollectionChanged;
        Definition.Windows.CollectionChanged += CollectionChanged;
        Watch();
        Rebuild();
    }
    private void Unwatch()
    {
        Definition.Doors.CollectionChanged -= CollectionChanged;
        Definition.Windows.CollectionChanged -= CollectionChanged;
        foreach (var settings in watched)
        {
            settings.PropertyChanged -= PropertyChanged;
        }
        watched.Clear();
    }
    private void Watch()
    {
        foreach (var settings in new BuildingSettings[] { Definition, Definition.Site, Definition.Roof, Definition.Front, Definition.Rear, Definition.Left, Definition.Right, Definition.Porch }.Concat(Definition.Doors).Concat(Definition.Windows))
        {
            if (!watched.Contains(settings))
            {
                watched.Add(settings);
                settings.PropertyChanged += PropertyChanged;
            }
        }
    }
    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var settings in watched)
        {
            settings.PropertyChanged -= PropertyChanged;
        }
        watched.Clear();
        Watch();
        QueueRebuild();
    }
    private void PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is BuildingDoorDefinition changedDoor && e.PropertyName == nameof(BuildingDoorDefinition.Type) && changedDoor.Type is BuildingDoorType.Loading or BuildingDoorType.Shipping)
        {
            if(Definition.Site.Enabled) Definition.Site.Loading=true;
            changedDoor.Width = Math.Max(16,changedDoor.Width);
            changedDoor.Height = Math.Min(Definition.Height,Math.Max(10,changedDoor.Height));
        }
        if (ReferenceEquals(sender, Definition) && e.PropertyName == nameof(BuildingDefinition.BuildingType))
        {
            Definition.BuildingSubtype = "";
            view.BuildingSubtypeSelector.ItemsSource = typeCatalog.GetSubtypes(Definition.BuildingType).Prepend("").ToArray();
            return;
        }
        if (ReferenceEquals(sender, Definition) && e.PropertyName == nameof(BuildingDefinition.BuildingSubtype))
        {
            Run(() =>
            {
                Openings.End();
                if (BuildingSubtypePresets.Apply(Definition))
                {
                    view.BuildingDoorCount.Text = Definition.Doors.Count.ToString();
                    view.BuildingWindowCount.Text = Definition.Windows.Count.ToString();
                    Rebuild();
                    Fit();
                }
            });
            return;
        }
        if (sender is BuildingWallDefinition wall && e.PropertyName is nameof(BuildingWallDefinition.Color) or nameof(BuildingWallDefinition.Appearance) or nameof(BuildingWallDefinition.TexturePath))
        {
            if (!ReferenceEquals(wall, Definition.Front))
            {
                wall.InheritFront = false;
            }
            if (e.PropertyName is nameof(BuildingWallDefinition.Color) or nameof(BuildingWallDefinition.Appearance))
            {
                wall.TexturePath = "";
                wall.TextureData = "";
            }
        }
        QueueRebuild();
    }
    private void QueueRebuild()
    {
        if (queued || disposed)
        {
            return;
        }
        queued = true;
        view.Dispatcher.BeginInvoke(() =>
        {
            queued = false;
            if (!disposed)
            {
                Rebuild();
            }
        }, DispatcherPriority.Background);
    }
    public void AddLoadingDoor() => Run(AddLoadingDoorCore);
    private void AddLoadingDoorCore()
    {
        foreach(var wall in Enum.GetValues<BuildingWallSide>())
        {
            double span=BuildingWallCoordinates.Span(Definition,wall);
            double minimum=-span/2+Definition.WallThickness+8,maximum=span/2-Definition.WallThickness-8;
            foreach(double position in Enumerable.Range(0,Math.Max(0,(int)Math.Floor(maximum-minimum)+1)).Select(i=>minimum+i).OrderBy(Math.Abs))
            {
                var door=new BuildingDoorDefinition {Wall=wall,Position=position,Type=BuildingDoorType.Loading,Width=16,Height=Math.Min(10,Definition.Height)};
                var candidate=BuildingDocument.Clone(Definition);candidate.Doors.Add(door);
                try {BuildingValidation.Validate(candidate);}catch(ArgumentException){continue;}
                Definition.Doors.Add(door);if(Definition.Site.Enabled)Definition.Site.Loading=true;view.BuildingDoorsGrid.SelectedItem=door;view.BuildingDoorCount.Text=Definition.Doors.Count.ToString();return;
            }
        }
        view.BuildingStatus.Text="No wall has room for a 16-foot double-wide loading door. Enlarge the building or move an existing opening.";
    }
    public bool Rebuild()
    {
        try
        {
            var replacement = new Building3D(Definition);
            if (preview is not null)
            {
                view.BuildingPreview.RemoveObject(preview);
                preview.Dispose();
            }
            preview = replacement;
            preview.SetRoofVisible(showRoof);
            view.BuildingPreview.AddObject(preview);
            view.BuildingStatus.Text = Definition.Name + " — " + Definition.Width + " × " + Definition.Depth + " × " + Definition.Height + " ft. Front faces -Y. Right drag: rotate; middle drag: pan; wheel: zoom.";
            if (Definition.Site.Enabled)
            {
                var site = BuildingSiteLayout.Create(Definition);
                view.BuildingStatus.Text += " Lot: " + Definition.Site.LotWidth + " × " + Definition.Site.LotDepth + " ft; " + site.ParkingSpaces + " of " + Definition.Site.RequestedSpaces + " parking spaces fit.";
                if (Definition.Width > Definition.Site.LotWidth || Definition.Depth > Definition.Site.LotDepth)
                    view.BuildingStatus.Text += " Building exceeds the lot; surroundings are clipped to available space.";
                if (Definition.Site.Loading && !site.Patches.Any(p => p.Name == "TruckLoading" || p.Name.StartsWith("LoadingApron_")))
                    view.BuildingStatus.Text += " No room for the requested loading bay.";
            }
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException or IOException or FormatException or NotSupportedException)
        {
            view.BuildingStatus.Text = exception.Message + " Preview retains the last valid building.";
            return false;
        }
    }
    public void SetRoofVisible(bool visible)
    {
        showRoof = visible;
        preview?.SetRoofVisible(visible);
    }
    public void Fit()
    {
        if (preview is not null)
        {
            view.BuildingPreview.FitBounds(preview.LocalBounds);
        }
    }
    public void New()
    {
        Load(new BuildingDefinition { BuildingType = typeCatalog.Types[0] });
        Fit();
    }
    public void Duplicate()
    {
        Run(() => Load(BuildingDocument.Clone(Definition, true)));
    }
    public void Open()
    {
        var picker = new OpenFileDialog { Filter = "Building definitions (*.building.json;*.json)|*.building.json;*.json", CheckFileExists = true };
        if (picker.ShowDialog(view) == true)
        {
            Run(() =>
            {
                Load(BuildingDocument.Read(picker.FileName), picker.FileName);
                Fit();
            });
        }
    }
    public void Save(bool saveAs, bool close)
    {
        view.BuildingDoorsGrid.CommitEdit();
        view.BuildingWindowsGrid.CommitEdit();
        view.BuildingDoorsGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row, true);
        view.BuildingWindowsGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row, true);
        if (HasErrors(view))
        {
            view.BuildingStatus.Text = "Correct the highlighted property values before saving.";
            return;
        }
        if (!Rebuild())
        {
            return;
        }
        Run(() =>
        {
            var saved = BuildingDocument.Clone(Definition, saveAs);
            string path = saveAs ? "" : FilePath;
            if (string.IsNullOrWhiteSpace(path))
            {
                var picker = new SaveFileDialog { InitialDirectory = CatoriInterfaces.CatoriDataPaths.StudioRoot, Filter = "Building definitions (*.building.json;*.json)|*.building.json;*.json", DefaultExt = ".building.json", FileName = "Building.building.json", AddExtension = true };
                if (picker.ShowDialog(view) != true)
                {
                    return;
                }
                path = picker.FileName;
            }
            BuildingDocument.Save(path, saved);
            Result = BuildingDocument.Clone(saved);
            Saved?.Invoke(BuildingDocument.Clone(saved));
            if (close)
            {
                view.DialogResult = true;
            }
            else
            {
                Load(saved, path);
                view.BuildingStatus.Text = "Saved " + path;
            }
        });
    }
    private static bool HasErrors(DependencyObject parent)
    {
        if (System.Windows.Controls.Validation.GetHasError(parent))
        {
            return true;
        }
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            if (HasErrors(System.Windows.Media.VisualTreeHelper.GetChild(parent, i)))
            {
                return true;
            }
        }
        return false;
    }
    public void DeleteOpening(System.Windows.Input.KeyEventArgs e)
    {
        if (e.Handled || e.Key != System.Windows.Input.Key.Delete || SceneDeleteInput.IsEditingText())
        {
            return;
        }
        if ((view.BuildingDoorsGrid.IsKeyboardFocusWithin || view.BuildingPreview.IsKeyboardFocusWithin) && view.BuildingDoorsGrid.SelectedItem is BuildingDoorDefinition door)
        {
            Definition.Doors.Remove(door);
        }
        else if ((view.BuildingWindowsGrid.IsKeyboardFocusWithin || view.BuildingPreview.IsKeyboardFocusWithin) && view.BuildingWindowsGrid.SelectedItem is BuildingWindowDefinition window)
        {
            Definition.Windows.Remove(window);
        }
        else
        {
            return;
        }
        view.BuildingDoorCount.Text = Definition.Doors.Count.ToString();
        view.BuildingWindowCount.Text = Definition.Windows.Count.ToString();
        e.Handled = true;
    }
    private void UpdateCounts()
    {
        if (!int.TryParse(view.BuildingDoorCount.Text, out int doors) || !int.TryParse(view.BuildingWindowCount.Text, out int windows) || doors < 0 || windows < 0 || doors + windows > 200)
        {
            throw new ArgumentException("Enter door/window counts from 0 to 200 (200 total maximum).");
        }
        while (Definition.Doors.Count > doors)
        {
            Definition.Doors.RemoveAt(Definition.Doors.Count - 1);
        }
        while (Definition.Doors.Count < doors)
        {
            Definition.Doors.Add(new BuildingDoorDefinition { Position = -Definition.Width / 2 + 4 + Definition.Doors.Count * 5 });
        }
        while (Definition.Windows.Count > windows)
        {
            Definition.Windows.RemoveAt(Definition.Windows.Count - 1);
        }
        while (Definition.Windows.Count < windows)
        {
            Definition.Windows.Add(new BuildingWindowDefinition());
        }
    }
    public void SetCounts()
    {
        DistributeWindows();
    }
    public void DistributeWindows()
    {
        Run(() =>
        {
            UpdateCounts();
            var d = Definition;
            var placements = new List<double>();
            var reserved = d.Doors.Select(door => (Left: door.Position - door.Width / 2 - .25, Right: door.Position + door.Width / 2 + .25, Bottom: d.FoundationHeight, Top: d.FoundationHeight + door.Height)).ToList();
            foreach (var window in d.Windows)
            {
                double first = -d.Width / 2 + d.WallThickness + window.Width / 2 + .1;
                double last = d.Width / 2 - d.WallThickness - window.Width / 2 - .1;
                var candidates = Enumerable.Range(0, 1001).Select(i => first + (last - first) * i / 1000);
                var available = candidates.Where(x => last >= first && !reserved.Any(h => x - window.Width / 2 < h.Right && x + window.Width / 2 > h.Left && window.HeightAboveGround < h.Top + .1 && window.HeightAboveGround + window.Height > h.Bottom - .1)).ToList();
                if (available.Count == 0)
                {
                    throw new ArgumentException("The windows do not fit the available front wall space. Reduce their count or width.");
                }
                double target = -d.Width / 2 + (placements.Count + 1) * d.Width / (d.Windows.Count + 1);
                double chosen = available.MinBy(x => Math.Abs(x - target));
                placements.Add(chosen);
                reserved.Add((chosen - window.Width / 2 - .25, chosen + window.Width / 2 + .25, window.HeightAboveGround, window.HeightAboveGround + window.Height));
            }
            for (int i = 0; i < placements.Count; i++)
            {
                d.Windows[i].Position = placements[i];
            }
            Rebuild();
        });
    }
    public void BrowseTexture()
    {
        var picker = new OpenFileDialog { Filter = "Wall textures (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg" };
        if (picker.ShowDialog(view) == true)
        {
            Definition.Front.TexturePath = picker.FileName;
        }
    }
    private void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or InvalidOperationException or System.Text.Json.JsonException or FormatException or NotSupportedException)
        {
            view.BuildingStatus.Text = exception.Message;
        }
    }
    public void Dispose()
    {
        disposed = true;
        Unwatch();
        view.Loaded -= OnLoaded;
        if (preview is not null)
        {
            view.BuildingPreview.RemoveObject(preview);
            preview.Dispose();
        }
        view.BuildingPreview.Dispose();
    }
}
