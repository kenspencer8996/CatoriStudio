using CommunityDesigner.Models;
using CommunityDesigner.Services;
using CommunityDesigner.Views;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Controllers;
public sealed class StreetSpacingDialogController : IDisposable
{
    private readonly StreetSpacingDialog view;
    private readonly CommunityDesignerWindow owner;
    private readonly CommunitySceneSnapshot source;
    private readonly int rows;
    private readonly int columns;
    public string PreviewDocument { get; private set; } = "";
    public StreetSpacingDialogController(StreetSpacingDialog view, CommunityDesignerWindow owner)
    {
        this.view = view;
        this.owner = owner;
        source = CommunitySceneSnapshots.Capture(owner);
        var rowPositions = CommunitySpacingAxes.Read(source, true);
        var columnPositions = CommunitySpacingAxes.Read(source, false);
        rows = rowPositions.Length;
        columns = columnPositions.Length;
        view.ExistingSpacingEditor.Controller.SetPositions(rowPositions, columnPositions);
        view.SpacingStatus.Text = $"{rows} cross-street rows and {columns} edge-street columns. Current positions are listed under Specific positions.";
        WorldSceneState.Load(view.SpacingPreview, source.Document);
        view.Loaded += (_, _) => CommunitySceneFraming.Frame(view.SpacingPreview);
    }
    public bool Apply()
    {
        string previous = PreviewDocument.Length == 0 ? source.Document : PreviewDocument;
        bool loaded = false;
        try
        {
            if (rows + columns == 0)
            {
                throw new ArgumentException("Add straight street rows or columns first.");
            }
            string preview = CommunitySpacingAdjustment.Apply(source, view.ExistingSpacingEditor.Controller.Read(rows, columns));
            WorldSceneState.Load(view.SpacingPreview, preview);
            loaded = true;
            CommunitySpacingCollisionCheck.Validate(source, view.SpacingPreview);
            CommunitySceneFraming.Frame(view.SpacingPreview);
            PreviewDocument = preview;
            view.SpacingStatus.Text = "Spacing preview updated. Connected geometry, routes and keyframes retained. OK accepts; Cancel leaves the open design unchanged.";
            return true;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException)
        {
            if (loaded)
            {
                WorldSceneState.Load(view.SpacingPreview, previous);
                CommunitySceneFraming.Frame(view.SpacingPreview);
            }
            view.SpacingStatus.Text = error.Message;
            return false;
        }
    }
    public bool Accept()
    {
        if (!Apply())
        {
            return false;
        }
        owner.Controller.Files.Restore(PreviewDocument);
        owner.Controller.Camera.FrameAll();
        return true;
    }
    public void Cancel()
    {
        view.Close();
    }
    public void Dispose()
    {
        view.SpacingPreview.Dispose();
    }
}
