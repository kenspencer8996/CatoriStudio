using System.Text;
using System.Windows;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public sealed class WorldDesignerDiagnosticsController
{
    private readonly ModelWorldSharpDXUC view;
    private string? errorSummary;
    private string? errorDetails;

    public WorldDesignerDiagnosticsController(ModelWorldSharpDXUC view)
    {
        this.view = view;
    }

    public void Report(Exception error, string operation)
    {
        errorSummary = operation + ": " + error.Message;
        errorDetails = Context(errorSummary) + Environment.NewLine + error;
        CatoriShared.Diagnostics.GameSafetyLog.Error("Studio.Designer", operation, error);
        view.WorldStatusText.Text = errorSummary;
    }

    public string Describe(string status)
    {
        return status == errorSummary && errorDetails is not null ? errorDetails : Context(status);
    }

    public void Show()
    {
        var dialog = new DesignerStatusDetailsWindow(Describe(view.WorldStatusText.Text)) { Owner = Window.GetWindow(view) };
        dialog.Show();
    }

    private string Context(string status)
    {
        var result = new StringBuilder();
        result.AppendLine("Studio 3D designer diagnostics");
        result.AppendLine("Time: " + DateTimeOffset.Now.ToString("O"));
        result.AppendLine("Status: " + status);
        result.AppendLine("Models: " + view.Models.Items.Count + "; Paths: " + view.Paths.Items.Count);
        if (view.Models.Selected is { } model)
        {
            result.AppendLine("Selected model: " + model.Name + " [" + model.InstanceId + "]");
            result.AppendLine("Asset: " + model.ModelPath);
            result.AppendLine("Parent: " + model.ParentInstanceId);
            result.AppendLine(FormattableString.Invariant($"Position (feet): {model.X}, {model.Y}, {model.Z}"));
            result.AppendLine(FormattableString.Invariant($"Rotation: {model.RotationX}, {model.RotationY}, {model.RotationZ}"));
            result.AppendLine(FormattableString.Invariant($"Scale: {model.ScaleX}, {model.ScaleY}, {model.ScaleZ}"));
        }
        if (view.SelectedWorldPath is { } path)
        {
            result.AppendLine("Selected path: " + path.Name + " [" + path.PathId + "]");
            result.AppendLine("Path target: " + path.TargetInstanceId);
        }
        return result.ToString();
    }
}
