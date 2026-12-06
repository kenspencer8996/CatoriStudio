using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using CatoriInterfaces.Parts;
using Catori.Studio.Dev.Data.Data;
using Microsoft.Win32;
using ModelDesignerSharpDX.Parts;
namespace ViewDesignerTool.Views;
public sealed class ProductBomDesignerController
{
    private const string DragFormat = "CatoriStudio.BomPart";
    private readonly ProductBomDesigner view;
    private readonly ProductBomDesignerService service;
    private readonly Part3DAssetStore store;
    private List<BomPart> parts = new();
    private BomRelationshipNode? selected;
    private FrameworkElement? moving;
    private Point offset;
    private readonly ObservableCollection<Part3DPlacement> placements = new();
    private BomPart Root => view.PartCombo.SelectedItem as BomPart ?? throw new InvalidOperationException("Choose a root part.");
    public ProductBomDesignerController(ProductBomDesigner view, ProductBomDesignerService service, Part3DAssetStore store)
    {
        this.view = view;
        this.service = service;
        this.store = store;
        view.AssemblyPlacementsGrid.ItemsSource = placements;
        Run(Reload);
    }
    public void Reload()
    {
        int? selectedId = (view.PartCombo.SelectedItem as BomPart)?.PartId;
        parts = service.GetParts();
        view.PartCombo.ItemsSource = parts;
        view.PaletteList.ItemsSource = parts;
        view.PartCombo.SelectedItem = parts.FirstOrDefault(part => part.PartId == selectedId) ?? parts.FirstOrDefault();
    }
    public void SelectRoot()
    {
        if (view.PartCombo.SelectedItem is not BomPart root)
        {
            return;
        }
        selected = null;
        var nodes = service.GetBom(root.PartId).Select(item => new BomRelationshipNode(item, parts.Single(part => part.PartId == item.ChildPartId))).ToArray();
        view.BomRelationshipNodes.ItemsSource = nodes;
        view.BomConnectionLines.ItemsSource = nodes;
        view.RootBomGraphName.Text = root.PartName;
        view.SelectedInfo.Text = root.UnitOfMeasure + " | " + root.CostPerUnit.ToString("C", CultureInfo.CurrentCulture);
        placements.Clear();
        if (!string.IsNullOrWhiteSpace(root.Assembly3DJson))
        {
            foreach (var placement in JsonSerializer.Deserialize(root.Assembly3DJson, Part3DJsonContext.Default.ListPart3DPlacement)!)
            {
                placements.Add(placement);
            }
        }
        var catalog = store.Read();
        var recipe = catalog.Recipes.Single(part => part.PartKey == root.PartKey);
        var children = catalog.Recipes.Where(part => !part.IsMeasured && recipe.Requirements.Any(item => item.PartKey == part.PartKey)).ToArray();
        view.AssemblyChildSelector.ItemsSource = children;
        view.AssemblyChildSelector.SelectedIndex = children.Length > 0 ? 0 : -1;
        view.AssemblyPartColumn.ItemsSource = children;
        view.BomDesignerStatus.Text = "Select a child to edit quantity or open its BOM. Assembly placements use local feet.";
    }
    public void EditRoot()
    {
        if (new PartEditWindow(Root, service) { Owner = Window.GetWindow(view) }.ShowDialog() == true)
        {
            Reload();
        }
    }
    public void Export()
    {
        var dialog = new SaveFileDialog { Filter = "3D part catalog|*.parts3d.json", DefaultExt = ".parts3d.json" };
        if (dialog.ShowDialog() == true)
        {
            File.WriteAllText(dialog.FileName, Part3DDocuments.Write(store.Read()));
            view.BomDesignerStatus.Text = "Exported reusable catalog: " + dialog.FileName;
        }
    }
    public void DragPalette(MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed && view.PaletteList.SelectedItem is BomPart part)
        {
            DragDrop.DoDragDrop(view.PaletteList, new DataObject(DragFormat, part.PartId), DragDropEffects.Copy);
        }
    }
    public void DragOver(DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DragFormat) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }
    public void Drop(DragEventArgs e)
    {
        if (e.Data.GetData(DragFormat) is int partId)
        {
            var position = e.GetPosition(view.DesignerCanvas);
            service.AddPart(Root.PartId, partId, Math.Max(0, position.X - 90), Math.Max(140, position.Y - 50));
            SelectRoot();
        }
    }
    public void BeginMove(FrameworkElement element, MouseButtonEventArgs e)
    {
        if (element.DataContext is BomRelationshipNode node)
        {
            selected = node;
            moving = element;
            var position = e.GetPosition(view.DesignerCanvas);
            offset = new Point(position.X - node.X, position.Y - node.Y);
            view.BomQuantityInput.Text = node.Item.Quantity.ToString(CultureInfo.CurrentCulture);
            var recipe = store.Read().Recipes.Single(part => part.PartKey == Root.PartKey);
            view.BomScrapInput.Text = recipe.Requirements.Single(item => item.PartKey == node.Part.PartKey).ScrapFactor.ToString(CultureInfo.CurrentCulture);
            element.CaptureMouse();
            e.Handled = true;
        }
    }
    public void Move(MouseEventArgs e)
    {
        if (moving is not null && selected is not null && e.LeftButton == MouseButtonState.Pressed)
        {
            var point = e.GetPosition(view.DesignerCanvas);
            selected.X = Math.Max(0, point.X - offset.X);
            selected.Y = Math.Max(140, point.Y - offset.Y);
        }
    }
    public void EndCapture()
    {
        moving?.ReleaseMouseCapture();
        moving = null;
    }
    public void EndMove()
    {
        if (moving is not null && selected is not null)
        {
            service.SavePosition(selected.Item.ParentPartId, selected.Item.ChildPartId, selected.X, selected.Y);
        }
        EndCapture();
    }
    public void SaveQuantity()
    {
        var node = selected ?? throw new InvalidOperationException("Select a BOM child first.");
        store.SaveRequirement(node.Item.BomId, decimal.Parse(view.BomQuantityInput.Text, CultureInfo.CurrentCulture), decimal.Parse(view.BomScrapInput.Text, CultureInfo.CurrentCulture));
        SelectRoot();
    }
    public void Remove()
    {
        var node = selected ?? throw new InvalidOperationException("Select a BOM child first.");
        if (StudioMessageBox.Show("Remove " + node.Name + " and its assembly placements?", "Remove BOM child", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
        {
            service.RemovePart(node.Item.BomId, node.Item.ParentPartId, node.Item.ChildPartId);
            SelectRoot();
        }
    }
    public void OpenChild()
    {
        if (selected is { } node)
        {
            view.PartCombo.SelectedItem = parts.Single(part => part.PartId == node.Item.ChildPartId);
        }
    }
    public void AddOccurrence()
    {
        var child = view.AssemblyChildSelector.SelectedItem as Part3DRecipe ?? throw new InvalidOperationException("Add a discrete BOM child first.");
        placements.Add(new Part3DPlacement { ChildPartKey = child.PartKey, Name = child.Name + "Occurrence" + (placements.Count + 1) });
    }
    public void DeleteOccurrence()
    {
        if (view.AssemblyPlacementsGrid.SelectedItem is Part3DPlacement placement)
        {
            placements.Remove(placement);
        }
    }
    public void SaveAssembly()
    {
        Commit();
        Root.Assembly3DJson = JsonSerializer.Serialize(placements.ToList(), Part3DJsonContext.Default.ListPart3DPlacement);
        service.SavePart(Root);
        PreviewAssembly();
    }
    private void Commit()
    {
        if (!view.AssemblyPlacementsGrid.CommitEdit(DataGridEditingUnit.Cell, true) || !view.AssemblyPlacementsGrid.CommitEdit(DataGridEditingUnit.Row, true))
        {
            throw new ArgumentException("Correct invalid assembly values before saving.");
        }
    }
    public void PreviewAssembly()
    {
        Commit();
        var catalog = store.Read();
        var recipe = catalog.Recipes.Single(part => part.PartKey == Root.PartKey);
        recipe.Placements = placements.ToList();
        var models = Part3DInstances.Prepare(catalog, recipe.PartKey, new Point3D());
        view.BomAssemblyPreview.Models.Load(models);
        view.BomAssemblyPreview.FitWorld();
        view.BomDesignerStatus.Text = "3D preview: " + models.Count + " physical occurrences, authored in feet.";
    }
    public void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException or OverflowException or IOException or JsonException or Microsoft.Data.Sqlite.SqliteException)
        {
            view.BomDesignerStatus.Text = error.Message;
        }
    }
}
