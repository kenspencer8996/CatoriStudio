using System.Windows;
using System.Windows.Controls;
using RoomDesignerSharpDX.Controllers;
using ModelDesignerSharpDX.Services;
namespace RoomDesignerSharpDX.Views;
public partial class BuildingSceneSharpDXUC : UserControl, IDisposable
{
    public static readonly DependencyProperty ModelPathProperty = DependencyProperty.Register(nameof(ModelPath), typeof(string), typeof(BuildingSceneSharpDXUC), new PropertyMetadata(""));
    public static readonly DependencyProperty SourceYUpProperty = DependencyProperty.Register(nameof(SourceYUp), typeof(bool), typeof(BuildingSceneSharpDXUC), new PropertyMetadata(false));
    public static readonly DependencyProperty SceneDefinitionJsonProperty = DependencyProperty.Register(nameof(SceneDefinitionJson), typeof(string), typeof(BuildingSceneSharpDXUC), new PropertyMetadata(""));
    private readonly BuildingSceneController controller;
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
    public ModelScene Models => BuildingSceneBackground.Models;
    public SceneComponentScene Components => BuildingSceneBackground.Components;
    public StudioRoomSharpDXUC Scene => BuildingSceneBackground.Scene;
    public ModelDesignerSharpDX.Views.ModelWorldSharpDXUC WorldEditor => BuildingSceneBackground.WorldEditor;
    public event Action<long>? SceneTransitionRequested;
    public BuildingSceneSharpDXUC()
    {
        InitializeComponent();
        controller = new BuildingSceneController(this);
        BuildingSceneBackground.SceneTransitionRequested += ForwardTransition;
    }
    private void ForwardTransition(long id)
    {
        SceneTransitionRequested?.Invoke(id);
    }
    public void Dispose()
    {
        BuildingSceneBackground.SceneTransitionRequested -= ForwardTransition;
        controller.Dispose();
    }
}
