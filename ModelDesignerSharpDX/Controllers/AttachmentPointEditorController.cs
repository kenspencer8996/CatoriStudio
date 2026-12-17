using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public sealed class AttachmentPointEditorController : IDisposable
{
    private readonly AttachmentPointEditorWindow view;
    private readonly WorldModelInstance model;
    public AttachmentPointCollection Points { get; }
    public AttachmentPointPreviewController Preview { get; }
    public string ModelName => model.Name;
    public static IReadOnlyList<AttachmentPointType> PointTypes { get; } = new[] { AttachmentPointType.Source, AttachmentPointType.Target, AttachmentPointType.Both };

    public AttachmentPointEditorController(AttachmentPointEditorWindow view, WorldModelInstance model) : this(view, model, null)
    {
    }

    public AttachmentPointEditorController(AttachmentPointEditorWindow view, WorldModelInstance model, Matrix3D? worldTransform)
    {
        this.view = view;
        this.model = model;
        Points = AttachmentPointDocument.Copy(model.AttachmentPoints);
        Preview = new AttachmentPointPreviewController(view, model, worldTransform, Points);
    }

    public static void Open(ModelWorldSharpDXUC world)
    {
        if (!world.IsEditing || world.Models.Selected is not { } selected)
        {
            world.WorldStatusText.Text = "Select a model in the scene before opening Attachment points.";
            return;
        }
        world.Playback.Stop();
        world.CloseToolPanels();
        try
        {
            var dialog = new AttachmentPointEditorWindow(selected, world.Models.GetControl(selected.InstanceId).Transform.Value) { Owner = Window.GetWindow(world) };
            dialog.ShowDialog();
        }
        catch (Exception error) when (error is ArgumentException or IOException or InvalidOperationException)
        {
            world.WorldStatusText.Text = "Attachment preview: " + error.Message;
        }
    }

    internal bool CommitDraft()
    {
        if (!view.AttachmentPointsGrid.CommitEdit(DataGridEditingUnit.Cell, true)
            || !view.AttachmentPointsGrid.CommitEdit(DataGridEditingUnit.Row, true))
        {
            view.AttachmentEditorStatus.Text = "Correct the highlighted point value first.";
            return false;
        }
        AttachmentPointDocument.Validate(Points);
        return true;
    }

    public void Add()
    {
        if (!CommitDraft())
        {
            return;
        }
        int index = Points.Count + 1;
        while (Points.Any(point => point.Name == "AttachmentPoint" + index))
        {
            index++;
        }
        var point = new AttachmentPointDefinition { Name = "AttachmentPoint" + index };
        Points.Add(point);
        view.AttachmentPointsGrid.SelectedItem = point;
        view.AttachmentPointsGrid.ScrollIntoView(point);
    }

    public void Delete()
    {
        if (CommitDraft() && view.AttachmentPointsGrid.SelectedItem is AttachmentPointDefinition point)
        {
            Points.Remove(point);
        }
    }

    public bool ApplyToModel()
    {
        if (!CommitDraft())
        {
            return false;
        }
        model.AttachmentPoints = AttachmentPointDocument.Copy(Points);
        view.AttachmentEditorStatus.Text = "Applied. Save the Studio view to keep these points.";
        return true;
    }

    public void ApplyAndClose()
    {
        if (ApplyToModel())
        {
            view.DialogResult = true;
        }
    }

    public void SaveDefaults()
    {
        if (!CommitDraft())
        {
            return;
        }
        try
        {
            AttachmentPointDefaults.Save(model.ModelPath, Points);
            view.AttachmentEditorStatus.Text = "Saved defaults for new instances of this model. Apply to update this instance.";
        }
        catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException)
        {
            view.AttachmentEditorStatus.Text = "Could not save attachment defaults: " + error.Message;
        }
    }

    public void Cancel()
    {
        view.Close();
    }
    public void Dispose()
    {
        Preview.Dispose();
    }
}
