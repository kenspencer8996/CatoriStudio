using ModelDesignerSharpDX.Controls;
using Microsoft.Win32;
using ModelDesignerSharpDX.Models;
using System.Windows;
namespace ControlInternalPathDesigner;
public sealed class MainWindowController : IDisposable
{
    private readonly MainWindow view;
    private bool loaded;
    public MainWindowController(MainWindow view)
    {
        this.view = view;
    }
    public void Load()
    {
        if (loaded)
        {
            return;
        }
        loaded = true;
        view.PreviewAssetSelector.ItemsSource = new[]
        {
            new ControlPreviewAssetChoice("Paint booth", PaintMachine3D.AssetReference, 12),
            new ControlPreviewAssetChoice("Assembly machine", AssemblyMachine3D.AssetReference, 10),
            new ControlPreviewAssetChoice("Conveyor", ConveyorWithRollers.AssetReference, 20),
            new ControlPreviewAssetChoice("Robot arm", Robot3D.AssetReference, 6),
            new ControlPreviewAssetChoice("Delivery drone", DeliveryDrone3D.AssetReference, 6),
            new ControlPreviewAssetChoice("Aircraft", AirlinerModel3D.AssetReference, 40),
            new ControlPreviewAssetChoice("Work table", WorkTable3D.AssetReference, 6)
        };
        view.PreviewAssetSelector.SelectedIndex = 0;
        LoadControl();
        if (Environment.GetCommandLineArgs().Contains("--check"))
        {
            view.Dispatcher.BeginInvoke(() => Application.Current.Shutdown(InternalPathChecks.Run(view.InternalPathEditor)), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        }
    }
    public void LoadControl()
    {
        if (view.PreviewAssetSelector.SelectedItem is ControlPreviewAssetChoice choice)
        {
            view.InternalPathEditor.Controller.Run(() => view.InternalPathEditor.Controller.SetControl(new WorldModelInstance
            {
                Name = choice.Label,
                ModelPath = choice.ModelPath,
                SourceYUp = false
            }, maximumSize: choice.MaximumSize));
        }
    }
    public void BrowseAsset()
    {
        var picker = new OpenFileDialog { Filter = "3D assets (*.obj;*.glb)|*.obj;*.glb", CheckFileExists = true };
        if (picker.ShowDialog(view) == true)
        {
            view.InternalPathEditor.Controller.Run(() => view.InternalPathEditor.Controller.SetControl(new WorldModelInstance
            {
                Name = System.IO.Path.GetFileNameWithoutExtension(picker.FileName),
                ModelPath = picker.FileName,
                SourceYUp = true
            }, maximumSize: 12));
        }
    }
    public void Dispose()
    {
        view.InternalPathEditor.Dispose();
    }
}
