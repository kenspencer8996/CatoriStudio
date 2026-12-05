using Microsoft.Win32;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathFileController
{
    private readonly ControlInternalPathEditorUC view;
    public string? Filename {
        get;
        private set;
    }
    public ControlInternalPathFileController(ControlInternalPathEditorUC view)
    {
        this.view = view;
    }
    public void Open()
    {
        var dialog = new OpenFileDialog { Filter = "Internal path definitions (*.internalpaths.json)|*.internalpaths.json|JSON files (*.json)|*.json" };
        if (dialog.ShowDialog() == true)
        {
            Open(dialog.FileName);
        }
    }
    public void Open(string filename)
    {
        var definition = ControlInternalPathPersistence.Open(filename);
        view.Controller.SetControl(definition.Control, definition);
        Filename = filename;
        view.InternalPathStatus.Text = "Opened " + filename;
    }
    public void Save(bool chooseFilename)
    {
        view.SequenceEditor.Controller.Commit();
        string? filename = Filename;
        if (chooseFilename || filename is null)
        {
            var dialog = new SaveFileDialog { Filter = "Internal path definitions (*.internalpaths.json)|*.internalpaths.json", DefaultExt = ".internalpaths.json", FileName = filename ?? "Control.internalpaths.json" };
            if (dialog.ShowDialog() != true)
            {
                return;
            }
            filename = dialog.FileName;
        }
        ControlInternalPathPersistence.Save(filename, view.Controller.Capture());
        Filename = filename;
        view.InternalPathStatus.Text = "Saved " + filename;
    }
    public void NewControl()
    {
        Filename = null;
    }
}
