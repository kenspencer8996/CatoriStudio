using System.Globalization;
using System.IO;
using Microsoft.Win32;
using CommunityDesigner.Models;
using CommunityDesigner.Services;
using CommunityDesigner.Views;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Controllers;
public sealed class CreateCommunityController : IDisposable
{
    private readonly CreateCommunityDialog view;
    private readonly CommunityDesignerWindow owner;
    private bool disposed;
    public CommunityGenerationPlan? Preview { get; private set; }
    public string PreviewDocument { get; private set; } = "";
    public CreateCommunityController(CreateCommunityDialog view, CommunityDesignerWindow owner)
    {
        this.view = view;
        this.owner = owner;
    }
    private CommunityGenerationOptions ReadOptions()
    {
        if (!int.TryParse(view.CrossStreetCountInput.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int cross) || !int.TryParse(view.EdgeStreetCountInput.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int edge) || !int.TryParse(view.IndustrialLotCountInput.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int lots))
        {
            throw new ArgumentException("Street and lot counts must be whole numbers.");
        }
        if (cross < 0 || cross > 8 || edge < 0 || edge > 8)
        {
            throw new ArgumentException("Use 0–8 streets in each direction.");
        }
        var options = new CommunityGenerationOptions(view.CommunityNameInput.Text, cross, edge, lots) { Spacing = view.CreationSpacingEditor.Controller.Read(cross, edge) };
        options.Validate();
        return options;
    }
    public void SyncSpacingCounts()
    {
        if (int.TryParse(view.CrossStreetCountInput.Text, out int rows) && int.TryParse(view.EdgeStreetCountInput.Text, out int columns) && rows >= 0 && rows <= 8 && columns >= 0 && columns <= 8)
        {
            view.CreationSpacingEditor.Controller.Resize(rows, columns);
        }
    }
    public bool Apply()
    {
        try
        {
            var plan = CommunityLayoutGenerator.Generate(ReadOptions());
            string document = plan.ToDocument();
            WorldSceneState.Load(view.CommunityPreview, document);
            CommunitySceneFraming.Frame(view.CommunityPreview);
            Preview = plan;
            PreviewDocument = document;
            view.GenerationStatus.Text = $"Preview: {plan.Options.CrossStreetCount} cross streets, {plan.Options.EdgeStreetCount} edge streets, {plan.Streets.Count(s => s.IsJunction)} intersections, {plan.Options.IndustrialLotCount} industrial lots, {plan.Lots.Count - plan.Options.IndustrialLotCount} residential lots.";
            return true;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException or IOException)
        {
            view.GenerationStatus.Text = error.Message;
            return false;
        }
    }
    public bool Accept(string path)
    {
        try
        {
            if (Preview?.Options != ReadOptions() && !Apply())
            {
                return false;
            }
            owner.Controller.Files.Commit(PreviewDocument, path);
            CommunitySceneFraming.Frame(owner.CommunitySurface);
            return true;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException or IOException or UnauthorizedAccessException)
        {
            view.GenerationStatus.Text = error.Message;
            return false;
        }
    }
    public void Ok()
    {
        if (!Apply())
        {
            return;
        }
        string name = Preview!.Options.Name;
        string fileName = string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        var picker = new SaveFileDialog { Filter = "Community design|*.community.json", DefaultExt = ".community.json", FileName = fileName, AddExtension = true };
        if (picker.ShowDialog(view) == true && Accept(picker.FileName))
        {
            view.DialogResult = true;
        }
    }
    public void Cancel()
    {
        view.Close();
    }
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        view.CommunityPreview.Dispose();
    }
}
