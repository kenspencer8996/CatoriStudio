using System.Globalization;
using System.IO;
using System.Windows.Media.Media3D;
using CatoriInterfaces.Parts;
using Microsoft.Win32;
using ModelDesignerSharpDX.InternalPaths;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Parts;
public sealed class WorldPartsWindowController
{
    private readonly WorldPartsWindow view;
    private readonly ModelWorldSharpDXUC world;
    private readonly WorldModelInstance target;
    public WorldPartsWindowController(WorldPartsWindow view, ModelWorldSharpDXUC world, WorldModelInstance target)
    {
        this.view = view;
        this.world = world;
        this.target = target;
        view.PartTargetName.Text = target.Name;
        view.PartProductionLog.ItemsSource = world.Parts.Log;
        if (Part3DCatalog.Current is not null)
        {
            Run(RefreshCatalog);
        }
        Refresh();
        var assignment = world.Parts.Program.Assignments.SingleOrDefault(item => item.ControlInstanceId == target.InstanceId);
        if (assignment is not null)
        {
            view.PartControlCapacityInput.Text = assignment.Capacity.ToString(CultureInfo.CurrentCulture);
            view.PartOutputRecipeSelector.SelectedItem = world.Parts.Program.Recipes.SingleOrDefault(item => item.PartKey == assignment.OutputPartKey);
            view.PartCargoXInput.Text = assignment.OutputX.ToString(CultureInfo.CurrentCulture);
            view.PartCargoYInput.Text = assignment.OutputY.ToString(CultureInfo.CurrentCulture);
            view.PartCargoZInput.Text = assignment.OutputZ.ToString(CultureInfo.CurrentCulture);
            view.AutoProcessPartCheck.IsChecked = assignment.ProcessOnSequenceCompleted;
        }
        if (!string.IsNullOrWhiteSpace(target.InternalPathDefinitionJson))
        {
            var sequences = ControlInternalPathPersistence.Read(target.InternalPathDefinitionJson).Sequences;
            view.PartProcessingSequenceSelector.ItemsSource = sequences;
            view.PartProcessingSequenceSelector.SelectedItem = sequences.FirstOrDefault(item => item.SequenceId == assignment?.SequenceId);
        }
    }
    public void RefreshCatalog()
    {
        world.Parts.RefreshCatalog((Part3DCatalog.Current ?? throw new InvalidOperationException("Open an exported catalog or use this editor within Studio.")).Read());
        Refresh();
    }
    public void OpenCatalog()
    {
        var dialog = new OpenFileDialog { Filter = "3D part catalog|*.parts3d.json|JSON|*.json" };
        if (dialog.ShowDialog(view) == true)
        {
            world.Parts.RefreshCatalog(Part3DDocuments.Read(File.ReadAllText(dialog.FileName)));
            Refresh();
        }
    }
    private void Refresh()
    {
        var physical = world.Parts.Program.Recipes.Where(part => !part.IsMeasured && part.Visual is not null).ToArray();
        view.WorldPartRecipeSelector.ItemsSource = physical;
        view.PartOutputRecipeSelector.ItemsSource = physical;
        view.MeasuredPartSelector.ItemsSource = world.Parts.Program.Recipes.Where(part => part.IsMeasured).ToArray();
        view.WorldPartRecipeSelector.SelectedIndex = physical.Length > 0 ? 0 : -1;
        view.PartOutputRecipeSelector.SelectedIndex = physical.Length > 0 ? 0 : -1;
        view.MeasuredPartSelector.SelectedIndex = view.MeasuredPartSelector.Items.Count > 0 ? 0 : -1;
        view.PhysicalPartInstanceSelector.ItemsSource = world.Models.Items.Where(item => item.InstanceId == item.PartRootInstanceId && item.PartKey != Guid.Empty && item.IsVisible).ToArray();
        view.PhysicalPartInstanceSelector.SelectedIndex = view.PhysicalPartInstanceSelector.Items.Count > 0 ? 0 : -1;
        view.PartMaterialBalancesGrid.ItemsSource = world.Parts.Program.Stock.Where(item => item.ControlInstanceId == target.InstanceId).Select(item => new PartMaterialBalanceRow(world.Parts.Program.Recipes.Single(part => part.PartKey == item.PartKey).Name, world.Parts.Program.Recipes.Single(part => part.PartKey == item.PartKey).Unit, item.Quantity)).ToArray();
        view.PartMaterialBalancesGrid.Items.Refresh();
    }
    private Point3D Offset()
    {
        return new Point3D(double.Parse(view.PartCargoXInput.Text, CultureInfo.CurrentCulture), double.Parse(view.PartCargoYInput.Text, CultureInfo.CurrentCulture), double.Parse(view.PartCargoZInput.Text, CultureInfo.CurrentCulture));
    }
    public void Spawn()
    {
        var recipe = view.WorldPartRecipeSelector.SelectedItem as Part3DRecipe ?? throw new InvalidOperationException("Choose a physical part with a 3D visual.");
        var frame = WorldAttachment.Read(Part3DInstances.ReferenceFrame(target));
        frame.Append(world.Models.GetControl(target.InstanceId).Transform.Value);
        var part = world.Parts.Spawn(recipe.PartKey, frame.Transform(Offset()));
        Refresh();
        view.PhysicalPartInstanceSelector.SelectedItem = part;
        view.WorldPartStatus.Text = "Created " + recipe.Name + ". Load it onto the control to carry it.";
    }
    public void Configure()
    {
        var recipe = view.PartOutputRecipeSelector.SelectedItem as Part3DRecipe;
        var sequence = view.PartProcessingSequenceSelector.SelectedItem as ControlInternalPathSequence;
        var offset = Offset();
        world.Parts.Configure(new Part3DAssignment
        {
            ControlInstanceId = target.InstanceId,
            OutputPartKey = recipe?.PartKey ?? Guid.Empty,
            Capacity = decimal.Parse(view.PartControlCapacityInput.Text, CultureInfo.CurrentCulture),
            SequenceId = sequence?.SequenceId ?? Guid.Empty,
            ProcessOnSequenceCompleted = view.AutoProcessPartCheck.IsChecked == true,
            OutputX = offset.X,
            OutputY = offset.Y,
            OutputZ = offset.Z
        });
        view.WorldPartStatus.Text = "Assignment saved. Save the Studio scene to retain it.";
    }
    private Guid SelectedInstance()
    {
        return (view.PhysicalPartInstanceSelector.SelectedItem as WorldModelInstance)?.InstanceId ?? throw new InvalidOperationException("Choose a physical part instance.");
    }
    public void LoadPart()
    {
        world.Parts.LoadPart(SelectedInstance(), target.InstanceId, Offset());
        view.WorldPartStatus.Text = "Part loaded onto " + target.Name + ".";
    }
    public void Unload()
    {
        world.Parts.UnloadPart(SelectedInstance());
        view.WorldPartStatus.Text = "Part unloaded at its current world pose.";
    }
    public void Process()
    {
        world.Parts.Process(target.InstanceId);
        Refresh();
        view.WorldPartStatus.Text = "BOM processed. See the input/output log.";
    }
    public void Material()
    {
        var recipe = view.MeasuredPartSelector.SelectedItem as Part3DRecipe ?? throw new InvalidOperationException("Choose measured material.");
        world.Parts.AddMaterial(target.InstanceId, recipe.PartKey, decimal.Parse(view.MeasuredPartQuantityInput.Text, CultureInfo.CurrentCulture));
        Refresh();
    }
    public void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException or OverflowException or IOException or System.Text.Json.JsonException)
        {
            view.WorldPartStatus.Text = error.Message;
        }
    }
}
