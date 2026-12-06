using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using ModelDesignerSharpDX.Services;

namespace RoomDesignerSharpDX.Views;

public partial class ModelSceneBackgroundSharpDXUC : UserControl, IDisposable
{
    private ModelBackground? background;
    private bool configuring;
    private bool needsInitialFit = true;
    private bool disposed;
    public StudioRoomSharpDXUC Scene => BackgroundScene;
    public ModelDesignerSharpDX.Views.ModelWorldSharpDXUC WorldEditor => Scene.WorldEditor;
    public ModelScene Models => Scene.Models;
    public SceneComponentScene Components => Scene.Components;
    public ModelBackground? BackgroundModel => background;
    public string Status => BackgroundModelStatusText.Text;
    public event Action<long>? SceneTransitionRequested;

    public static readonly DependencyProperty ModelPathProperty = DependencyProperty.Register(nameof(ModelPath), typeof(string), typeof(ModelSceneBackgroundSharpDXUC), new PropertyMetadata("", ConfigurationChanged));
    public static readonly DependencyProperty SourceYUpProperty = DependencyProperty.Register(nameof(SourceYUp), typeof(bool), typeof(ModelSceneBackgroundSharpDXUC), new PropertyMetadata(true, ConfigurationChanged));
    public static readonly DependencyProperty SceneDefinitionJsonProperty = DependencyProperty.Register(nameof(SceneDefinitionJson), typeof(string), typeof(ModelSceneBackgroundSharpDXUC), new PropertyMetadata("", DefinitionChanged));

    public string ModelPath
    {
        get => (string)GetValue(ModelPathProperty);
        set => SetValue(ModelPathProperty, value);
    }

    public bool SourceYUp
    {
        get => (bool)GetValue(SourceYUpProperty);
        set => SetValue(SourceYUpProperty, value);
    }

    public string SceneDefinitionJson
    {
        get => (string)GetValue(SceneDefinitionJsonProperty);
        set => SetValue(SceneDefinitionJsonProperty, value);
    }

    public ModelSceneBackgroundSharpDXUC()
    {
        InitializeComponent();
        WorldEditor.AttachDesigner(Scene.Designer, Scene.ActionZones);
        Scene.NativeWorldEditor = WorldEditor;
        RoomDesignerSharpDX.Services.SceneWorldPathBinding.Configure(WorldEditor);
        Scene.ShowSampleContent = false;
        Scene.ShowInformationOverlay = false;
        Scene.Designer.Viewport.ShowCoordinateSystem = false;
        Scene.Designer.Viewport.ShowViewCube = false;
        Scene.SceneTransitionRequested += id => SceneTransitionRequested?.Invoke(id);
        Loaded += BackgroundLoaded;
        SizeChanged += (_, _) =>
        {
            if (needsInitialFit)
            {
                FitBackground();
                Scene.RestoreDesignCamera();
            }
        };
    }

    public void SetEditing(bool editing)
    {
        Scene.IsEditing = editing;
        Scene.UsesWorldEditing = editing;
        WorldEditor.IsEditing = editing;
    }

    public void ConfigureDefinition(string json)
    {
        if (SceneDefinitionJson == json)
        {
            ReloadWorldDefinition();
        }
        else
        {
            SceneDefinitionJson = json;
        }
    }

    private void ReloadWorldDefinition()
    {
        Scene.ReloadDefinition();
    }

    public string SaveDefinition()
    {
        return Scene.SaveDefinition();
    }

    public void ConfigureModel(string path, bool sourceYUp)
    {
        configuring = true;
        try
        {
            SetCurrentValue(ModelPathProperty, path);
            SetCurrentValue(SourceYUpProperty, sourceYUp);
        }
        finally
        {
            configuring = false;
        }
        if (IsLoaded)
        {
            ReloadModel();
        }
    }

    private static void ConfigurationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var control = (ModelSceneBackgroundSharpDXUC)sender;
        if (control.IsLoaded && !control.configuring)
        {
            control.ReloadModel();
        }
    }

    private static void DefinitionChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var control = (ModelSceneBackgroundSharpDXUC)sender;
        control.Scene.SceneDefinitionJson = (string)e.NewValue;
        if (!control.Scene.IsLoaded)
        {
            control.ReloadWorldDefinition();
        }
    }

    private void BackgroundLoaded(object sender, RoutedEventArgs e)
    {
        ReloadModel();
        Dispatcher.BeginInvoke(() =>
        {
            FitBackground();
            Scene.RestoreDesignCamera();
        }, DispatcherPriority.Loaded);
    }

    private void ReloadModel()
    {
        needsInitialFit = true;
        ObjectDisposedException.ThrowIf(disposed, this);
        // Clear the previous scene background on failure so another scene's model is never displayed.
        ReleaseBackground();
        try
        {
            background = ModelBackground.Load(ModelPath, SourceYUp);
            Scene.Designer.AddObject(background.Model);
            BackgroundModelStatusText.Text = "";
            BackgroundModelStatusText.Visibility = Visibility.Collapsed;
            FitBackground();
        }
        catch (Exception exception)
        {
            ReleaseBackground();
            BackgroundModelStatusText.Text = exception.Message;
            BackgroundModelStatusText.Visibility = Visibility.Visible;
        }
    }

    public void FitBackground()
    {
        if (!disposed && IsLoaded && background is not null && ActualWidth > 0 && ActualHeight > 0)
        {
            Scene.Designer.FitBounds(background.Bounds);
            needsInitialFit = false;
        }
    }

    private void ReleaseBackground()
    {
        if (background is not null)
        {
            Scene.Designer.RemoveObject(background.Model);
            background.Dispose();
            background = null;
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        Loaded -= BackgroundLoaded;
        ReleaseBackground();
        WorldEditor.Dispose();
        Scene.ActionZones.Dispose();
        Components.Dispose();
        Models.Dispose();
        Scene.Designer.Dispose();
        disposed = true;
        GC.SuppressFinalize(this);
    }
}
